using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 야생 동물을 만들고, 단순한 자율 AI(배회·무리·도주)로 움직인다 (GameConcept.md 5장 "동물").
    ///
    /// - 배회: 무리마다 중심점(anchor)이 있고, 각자 그 반경 안 무작위 칸을 목적지로 잡는다.
    /// - 무리: 같은 무리의 누군가가 빙의 중이면 나머지는 그 동물을 따라간다 — 플레이어가 사슴 한 마리에 빙의하면
    ///   무리 전체를 사냥꾼 쪽으로 이끌 수 있다("스스로 예언을 실현시키는 플레이어"의 M0 버전).
    /// - 도주: FleeRadius 안에 사람이 있으면 반대 방향으로 빠르게 달아난다(사람보다는 느리다).
    /// - 빙의 중: AI 대신 <see cref="Animal.PossessInput"/>대로 움직인다.
    ///
    /// 경로 탐색은 쓰지 않는다 — 동물은 직선으로 가다가 통행 불가 칸 앞에서 멈추고 다음 판단 때
    /// 다른 목적지를 고른다. 사람용 A*를 동물 수만큼 돌릴 이유가 없고(7번 성능), 막히는 모습도 자연스럽다.
    /// AI 판단은 매 프레임이 아니라 aiInterval마다 한다(7번 "Tick 단위 AI").
    /// </summary>
    public class AnimalManager : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalSpeciesConfig speciesConfig;
        [SerializeField, Min(0.1f)] private float aiInterval = 0.4f;
        [SerializeField] private int randomSeed = 4242;

        private readonly List<Animal> animals = new List<Animal>();
        private readonly Dictionary<int, Vector2Int> herdAnchors = new Dictionary<int, Vector2Int>();
        // 자연 무리(무리 id → 종). 쉬기·사냥·봄 번식은 여기 있는 무리만 한다 — 위기 무리는 위기 시계대로 움직여야 한다.
        private readonly Dictionary<int, int> naturalHerds = new Dictionary<int, int>();
        private readonly Dictionary<int, float> herdNextHuntTime = new Dictionary<int, float>();
        private SimulationClock clock;
        private System.Random random;
        private int nextAnimalId;
        private int nextHerdId = 1;
        private float aiTimer;

        // 구역 개체 수(R3)를 화면에 옮긴 무리: 무리 id → 어느 구역 묶음의 무리인가
        private sealed class FaunaHerd
        {
            public bool Predator;
            public int Block;
            public int AnchorZone = -1;
        }

        private readonly Dictionary<int, FaunaHerd> faunaHerds = new Dictionary<int, FaunaHerd>();
        private readonly Dictionary<int, int> herbivoreHerdByBlock = new Dictionary<int, int>();
        private readonly Dictionary<int, int> predatorHerdByBlock = new Dictionary<int, int>();
        private readonly List<Animal> deadLastSync = new List<Animal>();
        private readonly List<Animal> predatorsNow = new List<Animal>();
        private bool faunaPopulated;
        private bool silentKill;

        /// <summary>죽은 짐승을 목록에서 뺐다 — 그리는 쪽이 그 짐승의 오브젝트를 치운다.</summary>
        public event Action<Animal> AnimalRemoved;
        /// <summary>구역 개체 수(지역 코어)를 화면의 동물로 옮기고 있는가.</summary>
        public bool HasFauna => faunaPopulated;

        public IReadOnlyList<Animal> Animals => animals;
        /// <summary>마지막 SpawnHerd가 만든 무리 id(위기가 자기 무리를 기억할 때).</summary>
        public int LastSpawnedHerdId { get; private set; }
        public AnimalSpeciesConfig SpeciesConfig => speciesConfig;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            clock = FindAnyObjectByType<SimulationClock>();
            random = new System.Random(randomSeed);
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.SeasonChanged += HandleSeasonChanged;
                clock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.SeasonChanged -= HandleSeasonChanged;
                clock.DayAdvanced -= HandleDayAdvanced;
            }
        }

        /// <summary>봄이면 자연 무리가 HerdSize까지 늘어난다.</summary>
        private void HandleSeasonChanged(Season season)
        {
            if (season != Season.Spring)
            {
                return;
            }

            foreach (KeyValuePair<int, int> herd in naturalHerds)
            {
                AnimalSpecies species = speciesConfig != null ? speciesConfig.Get(herd.Value) : null;

                // 구역 개체 수를 옮긴 무리는 지역 코어가 늘린다(SyncFauna)
                if (species == null || species.SpringBirths <= 0 || faunaHerds.ContainsKey(herd.Key) || !herdAnchors.TryGetValue(herd.Key, out Vector2Int anchor))
                {
                    continue;
                }

                int births = Mathf.Min(species.SpringBirths, species.HerdSize - CountAlive(herd.Key));

                if (births > 0)
                {
                    AddToHerd(herd.Key, herd.Value, species, anchor, births);
                }
            }
        }

        private int CountAlive(int herdId)
        {
            int alive = 0;

            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].IsAlive && animals[i].HerdId == herdId)
                {
                    alive++;
                }
            }

            return alive;
        }

        public AnimalSpecies GetSpecies(Animal animal)
        {
            return speciesConfig != null && animal != null ? speciesConfig.Get(animal.SpeciesIndex) : null;
        }

        /// <summary>화면·기록에 쓰는 이름 — 특이 개체면 그 이름(흰 사슴 등), 아니면 종 이름.</summary>
        public string GetDisplayName(Animal animal)
        {
            AnimalSpecies species = animal != null ? GetSpecies(animal) : null;

            if (species == null)
            {
                return "짐승";
            }

            return animal.IsSacred && !string.IsNullOrEmpty(species.SacredName) ? species.SacredName : species.DisplayName;
        }

        public Animal GetAnimal(int id)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].Id == id)
                {
                    return animals[i];
                }
            }

            return null;
        }

        /// <summary>center 근처 갈 수 있는 칸에 한 무리를 만든다. 실제로 만든 수를 돌려준다. natural이면 쉬기·사냥·봄 번식을 한다.</summary>
        public int SpawnHerd(int speciesIndex, Vector2Int center, int count, bool natural = false)
        {
            AnimalSpecies species = speciesConfig != null ? speciesConfig.Get(speciesIndex) : null;

            if (species == null || worldGenerator == null)
            {
                return 0;
            }

            int herdId = nextHerdId++;
            LastSpawnedHerdId = herdId;
            herdAnchors[herdId] = center;

            if (natural)
            {
                naturalHerds[herdId] = speciesIndex;
            }

            return AddToHerd(herdId, speciesIndex, species, center, count);
        }

        private int AddToHerd(int herdId, int speciesIndex, AnimalSpecies species, Vector2Int center, int count)
        {
            int spawned = 0;

            for (int attempt = 0; attempt < count * 20 && spawned < count; attempt++)
            {
                Vector2Int tile = center + new Vector2Int(random.Next(-2, 3), random.Next(-2, 3));

                if (!CanStand(species, tile))
                {
                    continue;
                }

                animals.Add(new Animal(nextAnimalId++, speciesIndex, herdId, tile));
                spawned++;
            }

            return spawned;
        }

        /// <summary>worldPoint(타일 좌표계)에서 radius 안의 가장 가까운 살아있는 동물. 클릭으로 빙의할 대상을 고를 때 쓴다.</summary>
        public Animal FindNearestAnimal(Vector2 worldPoint, float radius)
        {
            Animal best = null;
            float bestSq = radius * radius;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive)
                {
                    continue;
                }

                float sq = (animal.Position - worldPoint).sqrMagnitude;

                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = animal;
                }
            }

            return best;
        }

        /// <summary>사냥당함. 빙의 중이었으면 PossessionSystem이 다음 프레임에 IsAlive=false를 보고 빙의를 끝낸다.</summary>
        public void Kill(Animal animal)
        {
            if (animal == null)
            {
                return;
            }

            // 구역 개체 수를 옮긴 무리의 짐승이 잡혔으면(사람의 사냥·늑대의 사냥) 그 구역의 수에서 뺀다 — 사냥 압력이 땅에 남는 길
            if (animal.IsAlive && !silentKill && !animal.IsSacred && faunaHerds.TryGetValue(animal.HerdId, out FaunaHerd herd)
                && worldGenerator != null && worldGenerator.Region != null)
            {
                RegionSimulation region = worldGenerator.Region;
                Vector2Int tile = animal.Tile;
                int zone = region.Zones.ZoneAt(Mathf.Clamp(tile.x, 0, worldGenerator.Width - 1), Mathf.Clamp(tile.y, 0, worldGenerator.Height - 1));

                if (herd.Predator)
                {
                    region.Fauna.RemovePredators(zone, 1.0);
                }
                else
                {
                    region.Fauna.RemoveHerbivores(zone, 1.0);
                }
            }

            animal.IsAlive = false;
            animal.HasTarget = false;
        }

        // ───────── 구역 개체 수 → 화면의 동물 (재설계 계획 R3) ─────────

        /// <summary>
        /// 지역 코어의 구역 개체 수만큼 지도 전체에 사슴·늑대 무리를 둔다(처음 한 번). 지역 코어가 없으면 아무것도 하지 않는다.
        /// 시작 시나리오(M0ScenarioSetup)가 동물을 놓기 전에 부른다 — 특이 개체는 이 무리들 가운데서 고른다.
        /// </summary>
        public void EnsureFaunaPopulated()
        {
            if (faunaPopulated || worldGenerator == null || !worldGenerator.HasGeneratedWorld || worldGenerator.Region == null || speciesConfig == null)
            {
                return;
            }

            faunaPopulated = true;
            // 플레이 중에는 화면의 늑대가 사슴을 잡는 것이 포식이다 — 구역 계산의 포식은 끈다(건너뛰는 시간·검증에서는 켠 채로 돈다)
            worldGenerator.Region.Fauna.PredationByField = false;
            SyncFauna(true);
            Debug.Log($"[AnimalManager] 구역 개체 수에서 동물 {animals.Count}마리를 두었다 (무리 {faunaHerds.Count}).");
        }

        private void HandleDayAdvanced(int day)
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld || worldGenerator.Region == null)
            {
                return;
            }

            EnsureFaunaPopulated();
            int daysPerSeason = clock != null && clock.Config != null ? Mathf.Max(1, clock.Config.DaysPerSeason) : 10;
            int season = clock != null ? (int)clock.CurrentSeason : 0;
            worldGenerator.Region.Fauna.Step(season, 1.0 / daysPerSeason);
            SyncFauna(false);
        }

        /// <summary>풀을 먹고 사람이 사냥하는 종(사슴). ⚠ 종의 역할을 Config 칸 대신 성질로 정한다 — 종이 늘면 칸을 둔다.</summary>
        private int FindHerbivoreSpecies()
        {
            for (int i = 0; i < speciesConfig.Count; i++)
            {
                AnimalSpecies species = speciesConfig.Get(i);

                if (species.Huntable && !species.CanFly && (species.Prey == null || species.Prey.Length == 0))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>다른 짐승을 잡아먹는 종(늑대).</summary>
        private int FindPredatorSpecies()
        {
            for (int i = 0; i < speciesConfig.Count; i++)
            {
                AnimalSpecies species = speciesConfig.Get(i);

                if (species.Prey != null && species.Prey.Length > 0)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>화면의 동물 수를 구역 개체 수에 맞춘다. 하루에 한 번.</summary>
        private void SyncFauna(bool initial)
        {
            PruneDead();
            RegionFauna fauna = worldGenerator.Region.Fauna;

            // 사슴: 지역 코어가 고른 무리의 터마다 무리 하나(터가 없으면 구역 묶음마다). 늑대: 구역 묶음마다 무리 하나.
            if (fauna.GroundZones.Length > 0)
            {
                SyncFaunaRole(false, FindHerbivoreSpecies(), fauna.GroundOfZone, fauna.GroundZones.Length, 0, fauna.Herbivores, herbivoreHerdByBlock, initial);
            }
            else
            {
                int[] herbivoreBlocks = GridBlocks(fauna, speciesConfig.HerbivoreBlockZones, out int herbivoreBlocksX, out int herbivoreBlockCount);
                SyncFaunaRole(false, FindHerbivoreSpecies(), herbivoreBlocks, herbivoreBlockCount, herbivoreBlocksX, fauna.Herbivores, herbivoreHerdByBlock, initial);
            }

            int[] predatorBlocks = GridBlocks(fauna, speciesConfig.PredatorBlockZones, out int predatorBlocksX, out int predatorBlockCount);
            SyncFaunaRole(true, FindPredatorSpecies(), predatorBlocks, predatorBlockCount, predatorBlocksX, fauna.Predators, predatorHerdByBlock, initial);
        }

        /// <summary>구역을 blockZones×blockZones개씩 묶는다: 구역 번호 → 묶음 번호.</summary>
        private static int[] GridBlocks(RegionFauna fauna, int blockZones, out int blocksX, out int blockCount)
        {
            int size = Mathf.Max(1, blockZones);
            blocksX = (fauna.ZonesX + size - 1) / size;
            blockCount = blocksX * ((fauna.ZonesY + size - 1) / size);
            int[] blockOf = new int[fauna.ZoneCount];

            for (int z = 0; z < blockOf.Length; z++)
            {
                blockOf[z] = z / fauna.ZonesX / size * blocksX + z % fauna.ZonesX / size;
            }

            return blockOf;
        }

        /// <summary>
        /// 구역을 묶고(blockOf: 구역 → 묶음 — 사슴은 무리의 터, 늑대는 구역 격자), 묶음마다 무리 하나를 둔다. 무리의 수는 그 묶음의 구역 개체 수 합(반올림)이고,
        /// 무리가 머무는 곳은 묶음 안에서 수가 가장 많은 구역이다 — 계절에 따라 그 구역이 바뀌면 무리가 걸어서 옮긴다.
        /// 격자 묶음(blocksX > 0)이면 수가 남는 묶음의 짐승이 모자란 이웃 묶음의 무리로 옮겨 가고(걸어간다), 그래도 남으면 사라지고 모자라면 태어난다.
        /// 특이 개체와 플레이어가 빙의한 짐승은 세지도 없애지도 않는다.
        /// </summary>
        private void SyncFaunaRole(bool predator, int speciesIndex, int[] blockOf, int blockCount, int blocksX, double[] values, Dictionary<int, int> herdByBlock, bool initial)
        {
            AnimalSpecies species = speciesConfig.Get(speciesIndex);

            if (species == null)
            {
                return;
            }

            RegionSimulation region = worldGenerator.Region;
            RegionFauna fauna = region.Fauna;
            int blocksY = blocksX > 0 ? blockCount / blocksX : 0;
            double[] target = new double[blockCount];
            int[] bestZone = new int[blockCount];
            double[] bestValue = new double[blockCount];
            List<Animal>[] members = new List<Animal>[blockCount];

            for (int b = 0; b < blockCount; b++)
            {
                bestZone[b] = -1;
                members[b] = new List<Animal>();
            }

            for (int z = 0; z < fauna.ZoneCount; z++)
            {
                int b = blockOf[z];
                target[b] += values[z];

                // 무리가 머물 구역은 설 수 있는 칸이 있는 구역 가운데서 고른다 — 수가 가장 많은 구역이 습지·물뿐이면 무리를 둘 자리가 없다
                if ((bestZone[b] < 0 || values[z] > bestValue[b]) && TryFindStandableInZone(species, region.Zones, z, out _))
                {
                    bestZone[b] = z;
                    bestValue[b] = values[z];
                }
            }

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (animal.IsAlive && !animal.IsSacred && faunaHerds.TryGetValue(animal.HerdId, out FaunaHerd herd) && herd.Predator == predator)
                {
                    members[herd.Block].Add(animal);
                }
            }

            // 묶음마다 둘 마릿수: 지역 전체의 수(반올림)를 묶음에 나눈다 — 묶음의 수에서 소수점을 버린 만큼 먼저 주고,
            // 남은 마릿수는 소수점 아래가 큰 묶음부터 한 마리씩 준다. 지역 전체가 수십 마리라서 묶음마다 따로 반올림하면 합이 어긋난다.
            int[] desired = new int[blockCount];
            double sum = 0.0;
            int given = 0;

            for (int b = 0; b < blockCount; b++)
            {
                sum += target[b];
                desired[b] = (int)Math.Floor(target[b]);
                given += desired[b];
            }

            int left = (int)Math.Round(sum) - given;
            float keep = initial ? 0f : speciesConfig.FaunaCountDeadband;

            while (left > 0)
            {
                int pick = -1;
                double pickScore = double.MinValue;

                for (int b = 0; b < blockCount; b++)
                {
                    if (desired[b] > (int)Math.Floor(target[b]))
                    {
                        continue; // 이미 한 마리 더 받았다
                    }

                    // 지금 그 수만큼 살고 있는 묶음을 먼저 채운다 — 날마다 다른 묶음으로 옮겨 다니지 않게
                    double score = target[b] - Math.Floor(target[b]) + (members[b].Count > desired[b] ? keep : 0.0);

                    if (score > pickScore)
                    {
                        pickScore = score;
                        pick = b;
                    }
                }

                if (pick < 0)
                {
                    break;
                }

                desired[pick]++;
                left--;
            }

            for (int b = 0; b < blockCount; b++)
            {
                int alive = members[b].Count;

                if (desired[b] <= 0 && alive <= 0)
                {
                    continue;
                }

                if (!herdByBlock.TryGetValue(b, out int herdId))
                {
                    herdId = nextHerdId++;
                    herdByBlock[b] = herdId;
                    naturalHerds[herdId] = speciesIndex;
                    faunaHerds[herdId] = new FaunaHerd { Predator = predator, Block = b };
                }

                FaunaHerd info = faunaHerds[herdId];

                // 플레이어가 데려간 무리는 한동안 데려간 곳에 머문다
                if (bestZone[b] >= 0 && bestValue[b] > 0.0 && info.AnchorZone != bestZone[b] && !WasHerdPossessedWithin(herdId, speciesConfig.FaunaHoldSeconds)
                    && TryFindStandableInZone(species, region.Zones, bestZone[b], out Vector2Int anchor))
                {
                    info.AnchorZone = bestZone[b];
                    herdAnchors[herdId] = anchor;
                }
                else if (!herdAnchors.ContainsKey(herdId) && bestZone[b] >= 0 && TryFindStandableInZone(species, region.Zones, bestZone[b], out Vector2Int first))
                {
                    herdAnchors[herdId] = first;
                }
            }

            if (!initial && blocksX > 0)
            {
                // 남는 묶음 → 모자란 이웃 묶음: 짐승이 무리를 바꿔 걸어간다
                for (int b = 0; b < blockCount; b++)
                {
                    if (!herdByBlock.ContainsKey(b))
                    {
                        continue;
                    }

                    for (int dy = -1; dy <= 1 && members[b].Count < desired[b]; dy++)
                    {
                        for (int dx = -1; dx <= 1 && members[b].Count < desired[b]; dx++)
                        {
                            int nx = b % blocksX + dx;
                            int ny = b / blocksX + dy;

                            if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= blocksX || ny >= blocksY)
                            {
                                continue;
                            }

                            int n = ny * blocksX + nx;

                            while (members[b].Count < desired[b] && members[n].Count > desired[n])
                            {
                                Animal mover = TakeFreeMember(members[n]);

                                if (mover == null)
                                {
                                    break;
                                }

                                mover.HerdId = herdByBlock[b];
                                mover.HasTarget = false;
                                members[b].Add(mover);
                            }
                        }
                    }
                }
            }

            for (int b = 0; b < blockCount; b++)
            {
                while (members[b].Count > desired[b])
                {
                    Animal gone = TakeFreeMember(members[b]);

                    if (gone == null)
                    {
                        break;
                    }

                    silentKill = true;
                    Kill(gone);
                    silentKill = false;
                }

                int missing = desired[b] - members[b].Count;

                if (missing > 0 && animals.Count < speciesConfig.FaunaMaxAnimals && herdByBlock.TryGetValue(b, out int herdId) && herdAnchors.TryGetValue(herdId, out Vector2Int anchor))
                {
                    AddToHerd(herdId, speciesIndex, species, anchor, missing);
                }
            }
        }

        /// <summary>목록에서 플레이어가 빙의하지 않은 짐승 하나를 꺼낸다(뒤에서부터).</summary>
        private static Animal TakeFreeMember(List<Animal> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!list[i].IsPossessed)
                {
                    Animal animal = list[i];
                    list.RemoveAt(i);
                    return animal;
                }
            }

            return null;
        }

        /// <summary>구역 안에서 이 종이 설 수 있는 칸(가운데에서 가까운 순서).</summary>
        private bool TryFindStandableInZone(AnimalSpecies species, RegionZones zones, int zone, out Vector2Int tile)
        {
            int size = zones.ZoneSize;
            Vector2Int center = new Vector2Int(zone % zones.ZonesX * size + size / 2, zone / zones.ZonesX * size + size / 2);

            for (int radius = 0; radius <= size / 2; radius++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius)
                        {
                            continue;
                        }

                        Vector2Int candidate = center + new Vector2Int(dx, dy);

                        if (CanStand(species, candidate))
                        {
                            tile = candidate;
                            return true;
                        }
                    }
                }
            }

            tile = center;
            return false;
        }

        /// <summary>
        /// 죽은 짐승을 목록에서 뺀다 — 지난번 맞춤 때 이미 죽어 있던 것만(그 사이에 사냥 기록·작업이 끝난다).
        /// 특이 개체와 플레이어가 빙의한 적 있는 짐승은 기록이 가리킬 수 있어 남긴다.
        /// </summary>
        private void PruneDead()
        {
            for (int i = 0; i < deadLastSync.Count; i++)
            {
                if (animals.Remove(deadLastSync[i]))
                {
                    AnimalRemoved?.Invoke(deadLastSync[i]);
                }
            }

            deadLastSync.Clear();

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive && !animal.IsSacred && !animal.IsPossessed && float.IsNegativeInfinity(animal.LastPossessedTime))
                {
                    deadLastSync.Add(animal);
                }
            }
        }

        /// <summary>무리가 머무는 중심점. 빙의한 짐승이 있으면 그 짐승을 따라 바뀐다.</summary>
        public bool TryGetHerdAnchor(int herdId, out Vector2Int anchor)
        {
            return herdAnchors.TryGetValue(herdId, out anchor);
        }

        /// <summary>무리가 머물 곳을 옮긴다 — 위기(CrisisSystem)가 늑대 무리를 마을 쪽으로 움직일 때 쓴다. 빙의 중에는 빙의한 짐승이 다시 덮어쓴다.</summary>
        public void SetHerdAnchor(int herdId, Vector2Int anchor)
        {
            herdAnchors[herdId] = anchor;
        }

        /// <summary>이 무리의 살아 있는 짐승 중 빙의 중인 것이 있는가.</summary>
        public bool IsHerdPossessed(int herdId)
        {
            return FindPossessedHerdMember(herdId) != null;
        }

        /// <summary>이 무리에서 seconds 안에 빙의된 동물이 있었는가 — "플레이어가 이끈 무리"였는지 판정.</summary>
        public bool WasHerdPossessedWithin(int herdId, float seconds)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].HerdId == herdId && animals[i].WasPossessedWithin(seconds))
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld || speciesConfig == null)
            {
                return;
            }

            aiTimer -= Time.deltaTime;

            if (aiTimer <= 0f)
            {
                aiTimer = aiInterval;
                DecideTargets();
            }

            MoveAnimals(Time.deltaTime);
        }

        private void DecideTargets()
        {
            // 먹이가 달아날 상대(포식자)만 따로 모아 둔다 — 짐승 수가 수백이라 모든 짐승끼리 견주지 않는다
            predatorsNow.Clear();

            for (int i = 0; i < animals.Count; i++)
            {
                AnimalSpecies s = animals[i].IsAlive ? speciesConfig.Get(animals[i].SpeciesIndex) : null;

                if (s != null && s.Prey != null && s.Prey.Length > 0)
                {
                    predatorsNow.Add(animals[i]);
                }
            }

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive || animal.IsPossessed)
                {
                    animal.IsSleeping = false;
                    continue;
                }

                AnimalSpecies species = speciesConfig.Get(animal.SpeciesIndex);

                if (species == null)
                {
                    continue;
                }

                animal.IsResting = false;
                animal.IsSleeping = false;
                animal.IsHunting = false;
                // 활동 시간대에는 판단 한 번에 0.35의 확률로 새 목적지를 잡는다. 활동 시간대가 아니면 덜, 좁게 움직인다
                float moveChance = 0.35f;
                int wanderRadius = species.WanderRadius;

                if (TryFlee(animal, species))
                {
                    continue;
                }

                animal.IsFleeing = false;
                Animal leader = FindPossessedHerdMember(animal.HerdId);

                if (leader != null)
                {
                    herdAnchors[animal.HerdId] = leader.Tile; // 빙의가 끝나도 무리는 데려간 곳에 머문다
                    SetTargetNear(animal, species, leader.Tile, 2);
                    continue;
                }

                if (naturalHerds.ContainsKey(animal.HerdId))
                {
                    if (!IsActiveNow(species))
                    {
                        // 활동 시간대가 아닐 때: 가운데 짧은 구간만 자고, 나머지는 깨어서 조금씩 움직인다(사냥은 하지 않는다)
                        if (IsSleepTime(animal))
                        {
                            animal.IsSleeping = true;
                            animal.HasTarget = false;
                            continue;
                        }

                        animal.IsResting = true;
                        moveChance = speciesConfig.OffPeriodMoveChance;
                        wanderRadius = Mathf.Max(1, Mathf.RoundToInt(species.WanderRadius * speciesConfig.OffPeriodWanderScale));
                    }
                    else if (TryHunt(animal, species))
                    {
                        continue;
                    }
                }

                bool reached = !animal.HasTarget || (animal.Position - (Vector2)animal.Target).sqrMagnitude < 0.05f;

                // 우두머리가 있는 무리: 다른 짐승은 우두머리 곁을 따라다닌다(멀어지면 바로, 아니면 가끔). 우두머리는 무리 중심(영역) 둘레를 돈다
                Animal alpha = FindAlpha(animal.HerdId);

                if (alpha != null && alpha != animal)
                {
                    if ((animal.Position - alpha.Position).sqrMagnitude > AlphaFollowDistance * AlphaFollowDistance || (reached && random.NextDouble() < moveChance))
                    {
                        SetTargetNear(animal, species, alpha.Tile, 2);
                    }

                    continue;
                }

                if (reached && random.NextDouble() < moveChance)
                {
                    Vector2Int anchor = herdAnchors.TryGetValue(animal.HerdId, out Vector2Int a) ? a : animal.Tile;
                    SetTargetNear(animal, species, anchor, wanderRadius);
                }
            }
        }

        /// <summary>무리 짐승이 우두머리에게서 이 거리(칸)보다 멀어지면 바로 따라간다.</summary>
        private const float AlphaFollowDistance = 3f;

        /// <summary>그 무리의 살아 있는 우두머리. 없으면 null.</summary>
        public Animal FindAlpha(int herdId)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].IsAlive && animals[i].IsAlpha && animals[i].HerdId == herdId)
                {
                    return animals[i];
                }
            }

            return null;
        }

        private bool IsActiveNow(AnimalSpecies species)
        {
            if (clock == null || species.Active == AnimalActivePeriod.Always)
            {
                return true;
            }

            return species.Active == AnimalActivePeriod.Night ? clock.IsNightPart : !clock.IsNightPart;
        }

        /// <summary>
        /// 활동 시간대가 아닌 지금이 자는 구간인가. 그 시간대의 가운데 OffPeriodSleepShare만큼만 잔다 —
        /// 낮에 사는 종은 한밤에, 밤에 사는 종은 한낮에 잠깐 자고 그 앞뒤로는 깨어 있다. 짐승마다 조금씩 어긋나게 잠든다.
        /// </summary>
        private bool IsSleepTime(Animal animal)
        {
            float share = speciesConfig.OffPeriodSleepShare;

            if (clock == null || share <= 0f)
            {
                return false;
            }

            float offset = ((animal.Id * 37) % 11 - 5) * 0.01f;
            return Mathf.Abs(clock.DayPartProgress - 0.5f - offset) < share * 0.5f;
        }

        /// <summary>
        /// 먹이를 쫓는다. 시야(SightRadius) 안의 먹이를 노리고, 잡으면 HuntIntervalSeconds 동안 쉰다.
        /// 플레이어가 빙의한 짐승은 잡지 않는다(CLAUDE.md 6.1). 찾은 먹이가 없으면 false.
        /// </summary>
        private bool TryHunt(Animal animal, AnimalSpecies species)
        {
            if (species.Prey == null || species.Prey.Length == 0
                || (herdNextHuntTime.TryGetValue(animal.HerdId, out float next) && Time.time < next))
            {
                return false;
            }

            Animal prey = null;
            float bestSq = species.SightRadius * species.SightRadius;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal candidate = animals[i];
                // 특이 개체는 포식자가 잡지 않는다 — 그 땅에 오래 남아 사람들이 마주칠 수 있게
                AnimalSpecies candidateSpecies = candidate.IsAlive && !candidate.IsPossessed && !candidate.IsSacred ? speciesConfig.Get(candidate.SpeciesIndex) : null;

                if (candidateSpecies == null || !species.Eats(candidateSpecies.Shape))
                {
                    continue;
                }

                float sq = (candidate.Position - animal.Position).sqrMagnitude;

                if (sq <= bestSq)
                {
                    bestSq = sq;
                    prey = candidate;
                }
            }

            if (prey == null)
            {
                return false;
            }

            if (bestSq <= 1f)
            {
                Kill(prey);
                herdNextHuntTime[animal.HerdId] = Time.time + species.HuntIntervalSeconds;
                animal.HasTarget = false;
                return true;
            }

            animal.IsHunting = true;
            animal.Target = prey.Tile;
            animal.HasTarget = true;
            return true;
        }

        private bool TryFlee(Animal animal, AnimalSpecies species)
        {
            // 특이 개체는 사람을 멀리서부터 피한다 — 평소 활동으로는 만나기 어렵게
            int humanFleeRadius = animal.IsSacred ? Mathf.Max(species.FleeRadius, species.SacredFleeRadius) : species.FleeRadius;

            if (humanFleeRadius <= 0 || humanManager == null)
            {
                return false;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;
            Vector2 away = Vector2.zero;
            bool threatened = false;

            // 자기를 잡아먹는 짐승에게서도 달아난다
            for (int i = 0; i < predatorsNow.Count; i++)
            {
                Animal other = predatorsNow[i];
                AnimalSpecies otherSpecies = other != animal && other.IsAlive ? speciesConfig.Get(other.SpeciesIndex) : null;

                if (otherSpecies == null || !otherSpecies.Eats(species.Shape))
                {
                    continue;
                }

                Vector2 delta = animal.Position - other.Position;

                if (delta.sqrMagnitude <= species.FleeRadius * species.FleeRadius)
                {
                    threatened = true;
                    away += delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.right;
                }
            }

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                Vector2 delta = animal.Position - (Vector2)human.Position;

                if (delta.sqrMagnitude <= humanFleeRadius * humanFleeRadius)
                {
                    threatened = true;
                    away += delta.sqrMagnitude > 0.01f ? delta.normalized : Vector2.right;
                }
            }

            if (!threatened)
            {
                return false;
            }

            Vector2 direction = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up;
            Vector2Int fleeTile = Vector2Int.RoundToInt(animal.Position + direction * 4f);

            if (!CanStand(species, fleeTile))
            {
                // 정면이 막혔으면 옆으로라도 튄다
                Vector2 side = new Vector2(-direction.y, direction.x) * (random.NextDouble() < 0.5 ? 1f : -1f);
                fleeTile = Vector2Int.RoundToInt(animal.Position + side * 3f);
            }

            animal.Target = fleeTile;
            animal.HasTarget = true;
            animal.IsFleeing = true;
            return true;
        }

        private void SetTargetNear(Animal animal, AnimalSpecies species, Vector2Int center, int radius)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2Int candidate = center + new Vector2Int(random.Next(-radius, radius + 1), random.Next(-radius, radius + 1));

                if (CanStand(species, candidate))
                {
                    animal.Target = candidate;
                    animal.HasTarget = true;
                    return;
                }
            }
        }

        private Animal FindPossessedHerdMember(int herdId)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].IsAlive && animals[i].IsPossessed && animals[i].HerdId == herdId)
                {
                    return animals[i];
                }
            }

            return null;
        }

        private void MoveAnimals(float deltaTime)
        {
            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive)
                {
                    continue;
                }

                AnimalSpecies species = speciesConfig.Get(animal.SpeciesIndex);

                if (species == null)
                {
                    continue;
                }

                if (animal.IsPossessed)
                {
                    MovePossessed(animal, species, deltaTime);
                    continue;
                }

                if (!animal.HasTarget)
                {
                    continue;
                }

                float speed = species.TilesPerSecond * (animal.IsFleeing ? species.FleeSpeedMultiplier : animal.IsHunting ? species.ChaseSpeedMultiplier : 1f);
                Vector2 next = Vector2.MoveTowards(animal.Position, animal.Target, speed * deltaTime);

                if (!CanStand(species, Vector2Int.RoundToInt(next)))
                {
                    animal.HasTarget = false; // 막혔다 — 다음 판단 때 다른 곳을 고른다
                    continue;
                }

                animal.Position = next;

                if ((animal.Position - (Vector2)animal.Target).sqrMagnitude < 0.0025f)
                {
                    animal.Position = animal.Target;
                    animal.HasTarget = false;
                }
            }
        }

        private void MovePossessed(Animal animal, AnimalSpecies species, float deltaTime)
        {
            // 플레이어가 빙의한 짐승은 달아나지 않는다 — 달아나던 중에 빙의해도 그 상태를 지운다(사람은 "달아나는 중"을 보고 보통 짐승으로 여긴다)
            animal.IsFleeing = false;

            if (animal.PossessInput.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector2 delta = animal.PossessInput.normalized * species.PossessedTilesPerSecond * deltaTime;

            // 축별로 따로 시도해서, 벽에 비스듬히 부딪혀도 미끄러지듯 움직이게 한다.
            Vector2 tryX = animal.Position + new Vector2(delta.x, 0f);

            if (CanStand(species, Vector2Int.RoundToInt(tryX)))
            {
                animal.Position = tryX;
            }

            Vector2 tryY = animal.Position + new Vector2(0f, delta.y);

            if (CanStand(species, Vector2Int.RoundToInt(tryY)))
            {
                animal.Position = tryY;
            }
        }

        private bool CanStand(AnimalSpecies species, Vector2Int tile)
        {
            if (tile.x < 0 || tile.y < 0 || tile.x >= worldGenerator.Width || tile.y >= worldGenerator.Height)
            {
                return false;
            }

            return species.CanFly || worldGenerator.IsWalkable(tile);
        }
    }
}
