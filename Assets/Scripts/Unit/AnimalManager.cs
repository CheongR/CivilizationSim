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
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.SeasonChanged -= HandleSeasonChanged;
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

                if (species == null || species.SpringBirths <= 0 || !herdAnchors.TryGetValue(herd.Key, out Vector2Int anchor))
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

            animal.IsAlive = false;
            animal.HasTarget = false;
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
            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive || animal.IsPossessed)
                {
                    continue;
                }

                AnimalSpecies species = speciesConfig.Get(animal.SpeciesIndex);

                if (species == null)
                {
                    continue;
                }

                animal.IsResting = false;
                animal.IsHunting = false;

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
                        animal.IsResting = true;
                        animal.HasTarget = false;
                        continue;
                    }

                    if (TryHunt(animal, species))
                    {
                        continue;
                    }
                }

                bool reached = !animal.HasTarget || (animal.Position - (Vector2)animal.Target).sqrMagnitude < 0.05f;

                // 우두머리가 있는 무리: 다른 짐승은 우두머리 곁을 따라다닌다(멀어지면 바로, 아니면 가끔). 우두머리는 무리 중심(영역) 둘레를 돈다
                Animal alpha = FindAlpha(animal.HerdId);

                if (alpha != null && alpha != animal)
                {
                    if ((animal.Position - alpha.Position).sqrMagnitude > AlphaFollowDistance * AlphaFollowDistance || (reached && random.NextDouble() < 0.35))
                    {
                        SetTargetNear(animal, species, alpha.Tile, 2);
                    }

                    continue;
                }

                if (reached && random.NextDouble() < 0.35)
                {
                    Vector2Int anchor = herdAnchors.TryGetValue(animal.HerdId, out Vector2Int a) ? a : animal.Tile;
                    SetTargetNear(animal, species, anchor, species.WanderRadius);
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

            return species.Active == AnimalActivePeriod.Night ? clock.IsNight : !clock.IsNight;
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
            for (int i = 0; i < animals.Count; i++)
            {
                Animal other = animals[i];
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
