using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// M0 PoC의 시작 상황을 한 번 깐다 — 월드와 시작 부족민이 생긴 직후(SimulationManager.Start 다음 프레임). 시작 부족마다 같은 조건이다.
    /// 1. 초반 위기 "굶주림": 각 부족 주변 야생 식량을 대부분 없앤다(재생 상한도 0으로 — 기다린다고 돌아오지 않는다)
    /// 2. 동물 배치: 새는 가까이(정찰용), 사슴 무리는 사냥꾼이 스스로 못 찾을 만큼 멀리, 늑대는 더 멀리
    /// 3. 플레이어의 거점(성소)은 플레이어가 부족을 고르면 그 정착지에 선다(TribeSelectionSystem). 부족이 하나면 바로 그 자리
    ///
    /// M0 전용 시나리오라 M1에서 정식 시작 흐름(시나리오·난이도 선택 등)이 생기면 대체된다.
    /// </summary>
    public class M0ScenarioSetup : MonoBehaviour
    {
        [SerializeField] private M0ScenarioConfig config;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private GodManager godManager;
        [SerializeField] private ResourceOverlayManager resourceOverlayManager;
        [SerializeField] private int randomSeed = 2026;

        private bool isSetUp;
        private System.Random random;

        public M0ScenarioConfig Config => config;

        private void Awake()
        {
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            resourceOverlayManager = resourceOverlayManager != null ? resourceOverlayManager : FindAnyObjectByType<ResourceOverlayManager>();
            random = new System.Random(randomSeed);
        }

        private void Update()
        {
            if (isSetUp || config == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld
                || humanManager == null || humanManager.Humans.Count == 0)
            {
                return;
            }

            isSetUp = true;
            // 지역 코어가 있으면 사슴·늑대는 구역 개체 수에서 나온다 — 특이 개체를 고르기 전에 먼저 둔다
            animalManager?.EnsureFaunaPopulated();
            List<Vector2Int> centers = FindTribeCenters(humanManager.Humans);
            Vector2Int regionCenter = Average(centers);

            // 시작 부족마다 같은 조건을 깐다 — 고르기 전에 어느 부족도 유리하지 않게. 땅의 차이(굶주림 반경 밖)는 그대로 남는다
            for (int i = 0; i < centers.Count; i++)
            {
                DepleteFood(centers[i]);
                SpawnAnimals(centers[i]);
            }

            worldGenerator.AddLandmarksNear(regionCenter);
            MakeSacred(AnimalShape.Deer, config.SacredDeerCount, centers);
            MakeSacred(AnimalShape.Bird, config.SacredBirdCount, centers);
            MakeSacred(AnimalShape.Wolf, config.SacredWolfCount, centers);

            // 부족이 하나뿐이면(부족 고르기 설정 없음) 그 자리가 곧 플레이어의 거점이다. 여럿이면 고른 부족에 성소가 선다(TribeSelectionSystem)
            if (centers.Count == 1 && godManager != null && godManager.PlayerTribe != null)
            {
                godManager.SetSanctum(centers[0]);
            }

            // 시작 카메라는 CameraController가 맞춘다(플레이어 부족이 있으면 그 정착지, 고르는 중이면 시작 부족들 가운데)
            Debug.Log($"[M0ScenarioSetup] 시작 부족 {centers.Count}곳, 굶주림 반경 {config.FoodDepletionRadius}, 동물 {animalManager?.Animals.Count}마리 배치.");
        }

        /// <summary>
        /// 그 종의 자연 개체 가운데 count마리를 특이 개체(영묘한 짐승)로 정한다 — 모든 시작 부족에서 SacredMinTribeDistance보다 먼 개체만.
        /// 그런 개체가 모자라면 먼 자리에 한 마리짜리 무리를 낳아 특이 개체로 삼는다. 그 종에 특이 개체 이름이 없으면 하지 않는다.
        /// </summary>
        private void MakeSacred(AnimalShape shape, int count, List<Vector2Int> tribeCenters)
        {
            if (animalManager == null || animalManager.SpeciesConfig == null || count <= 0)
            {
                return;
            }

            int index = animalManager.SpeciesConfig.IndexOf(shape);

            if (index < 0 || string.IsNullOrEmpty(animalManager.SpeciesConfig.Get(index).SacredName))
            {
                return;
            }

            int minDistance = config.SacredMinTribeDistance;
            List<Animal> candidates = new List<Animal>();

            foreach (Animal animal in animalManager.Animals)
            {
                if (animal.IsAlive && animal.SpeciesIndex == index && !animal.IsSacred && FarFromTribes(animal.Tile, tribeCenters, minDistance)
                    && (!animalManager.SpeciesConfig.Get(index).SacredLivesInHerd || CountHerd(animal.HerdId) > 1))
                {
                    candidates.Add(animal);
                }
            }

            AnimalSpecies species = animalManager.SpeciesConfig.Get(index);

            for (int i = 0; i < count; i++)
            {
                if (candidates.Count > 0)
                {
                    int pick = random.Next(candidates.Count);
                    candidates[pick].IsSacred = true;
                    candidates[pick].IsAlpha = species.SacredIsAlpha;
                    candidates.RemoveAt(pick);
                    continue;
                }

                // 흰 사슴·은빛 늑대처럼 무리에 섞여 사는 특이 개체는 무리 전체를 낳고 그중 한 마리를 고른다
                int herdSize = species.SacredLivesInHerd ? Mathf.Max(1, species.SacredHerdSize > 0 ? species.SacredHerdSize : species.HerdSize) : 1;
                Animal born = SpawnFarFromTribes(index, species.CanFly, tribeCenters, minDistance, herdSize);

                if (born != null)
                {
                    born.IsSacred = true;
                    born.IsAlpha = species.SacredIsAlpha; // 은빛 늑대는 그 무리의 우두머리
                }
            }
        }

        private int CountHerd(int herdId)
        {
            int count = 0;

            foreach (Animal animal in animalManager.Animals)
            {
                if (animal.IsAlive && animal.HerdId == herdId)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool FarFromTribes(Vector2Int tile, List<Vector2Int> tribeCenters, int minDistance)
        {
            for (int i = 0; i < tribeCenters.Count; i++)
            {
                if ((tribeCenters[i] - tile).sqrMagnitude < minDistance * minDistance)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>어느 시작 부족 둘레 [minDistance, minDistance + 15] 거리, 다른 부족에서도 minDistance보다 먼 자리에 herdSize마리 무리를 낳고 그중 한 마리를 돌려준다.</summary>
        private Animal SpawnFarFromTribes(int speciesIndex, bool canFly, List<Vector2Int> tribeCenters, int minDistance, int herdSize)
        {
            if (tribeCenters.Count == 0)
            {
                return null;
            }

            for (int attempt = 0; attempt < 80; attempt++)
            {
                Vector2Int center = tribeCenters[random.Next(tribeCenters.Count)];
                double angle = random.NextDouble() * Mathf.PI * 2.0;
                int distance = random.Next(minDistance, minDistance + 16);
                Vector2Int spot = center + new Vector2Int(
                    Mathf.RoundToInt((float)System.Math.Cos(angle) * distance),
                    Mathf.RoundToInt((float)System.Math.Sin(angle) * distance));

                if (!worldGenerator.TryGetTileData(spot, out TileData _) || (!canFly && !worldGenerator.IsWalkable(spot))
                    || !FarFromTribes(spot, tribeCenters, minDistance))
                {
                    continue;
                }

                if (animalManager.SpawnHerd(speciesIndex, spot, herdSize, natural: true) <= 0)
                {
                    continue;
                }

                int herdId = animalManager.LastSpawnedHerdId;
                List<Animal> members = new List<Animal>();

                foreach (Animal animal in animalManager.Animals)
                {
                    if (animal.HerdId == herdId)
                    {
                        members.Add(animal);
                    }
                }

                if (members.Count > 0)
                {
                    return members[random.Next(members.Count)];
                }
            }

            return null;
        }

        /// <summary>부족마다 살아 있는 사람들의 중심. 부족이 없는 사람들은 한 무리로 친다.</summary>
        private static List<Vector2Int> FindTribeCenters(IReadOnlyList<Human> humans)
        {
            Dictionary<int, Vector2> sums = new Dictionary<int, Vector2>();
            Dictionary<int, int> counts = new Dictionary<int, int>();
            List<int> order = new List<int>();

            for (int i = 0; i < humans.Count; i++)
            {
                if (!humans[i].IsAlive)
                {
                    continue;
                }

                int key = humans[i].TribeId;

                if (!counts.ContainsKey(key))
                {
                    counts[key] = 0;
                    sums[key] = Vector2.zero;
                    order.Add(key);
                }

                counts[key]++;
                sums[key] += humans[i].Position;
            }

            List<Vector2Int> centers = new List<Vector2Int>();

            for (int i = 0; i < order.Count; i++)
            {
                centers.Add(Vector2Int.RoundToInt(sums[order[i]] / counts[order[i]]));
            }

            return centers;
        }

        private static Vector2Int Average(List<Vector2Int> points)
        {
            if (points.Count == 0)
            {
                return Vector2Int.zero;
            }

            Vector2 sum = Vector2.zero;

            for (int i = 0; i < points.Count; i++)
            {
                sum += points[i];
            }

            return Vector2Int.RoundToInt(sum / points.Count);
        }

        private void DepleteFood(Vector2Int center)
        {
            if (worldGenerator.Region != null)
            {
                return; // 지역 코어가 있으면 먹을 것의 많고 적음은 땅(식생·수분)이 정한다 — 시작 지점을 따로 비우지 않는다
            }

            int radius = config.FoodDepletionRadius;

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    Vector2Int tile = new Vector2Int(x, y);

                    if (!worldGenerator.TryGetTileData(tile, out TileData data) || data.MaxFoodAmount <= 0 && data.FoodAmount <= 0)
                    {
                        continue;
                    }

                    if (random.NextDouble() < config.FoodKeepRatio)
                    {
                        continue;
                    }

                    data.FoodAmount = 0;
                    data.MaxFoodAmount = 0;
                    resourceOverlayManager?.ClearFood(tile);
                }
            }
        }

        private void SpawnAnimals(Vector2Int center)
        {
            if (animalManager == null || animalManager.SpeciesConfig == null)
            {
                return;
            }

            AnimalSpeciesConfig species = animalManager.SpeciesConfig;
            int deer = species.IndexOf(AnimalShape.Deer);
            int wolf = species.IndexOf(AnimalShape.Wolf);
            int bird = species.IndexOf(AnimalShape.Bird);

            for (int i = 0; i < config.BirdCount && bird >= 0; i++)
            {
                SpawnAt(bird, center, config.BirdMinDistance, config.BirdMaxDistance, species.Get(bird).HerdSize, canFly: true);
            }

            if (animalManager.HasFauna)
            {
                return; // 사슴·늑대가 어디에 얼마나 사는지는 땅(풀)이 정한다 — 시작 부족 둘레에 따로 놓지 않는다
            }

            for (int i = 0; i < config.DeerHerdCount && deer >= 0; i++)
            {
                SpawnAt(deer, center, config.DeerMinDistance, config.DeerMaxDistance, species.Get(deer).HerdSize, canFly: false);
            }

            for (int i = 0; i < config.WolfCount && wolf >= 0; i++)
            {
                SpawnAt(wolf, center, config.WolfMinDistance, config.WolfMaxDistance, species.Get(wolf).HerdSize, canFly: false);
            }
        }

        /// <summary>center에서 [minDistance, maxDistance] 거리의 무작위 방향, 갈 수 있는 칸에 무리를 만든다.</summary>
        private void SpawnAt(int speciesIndex, Vector2Int center, int minDistance, int maxDistance, int count, bool canFly)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                double angle = random.NextDouble() * Mathf.PI * 2.0;
                int distance = random.Next(minDistance, maxDistance + 1);
                Vector2Int spot = center + new Vector2Int(
                    Mathf.RoundToInt((float)System.Math.Cos(angle) * distance),
                    Mathf.RoundToInt((float)System.Math.Sin(angle) * distance));

                if (!canFly && !worldGenerator.IsWalkable(spot))
                {
                    continue;
                }

                if (animalManager.SpawnHerd(speciesIndex, spot, count, natural: true) > 0)
                {
                    return;
                }
            }
        }
    }
}
