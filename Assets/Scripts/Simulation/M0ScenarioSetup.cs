using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// M0 신 PoC의 시작 상황을 한 번 깐다 — 월드와 시작 부족민이 생긴 직후(SimulationManager.Start 다음 프레임).
    /// 1. 신이 깃든 땅 = 시작 부족민의 중심 (GodManager.SetSanctum, 안개의 첫 시야)
    /// 2. 초반 위기 "굶주림": 그 주변 야생 식량을 대부분 없앤다(재생 상한도 0으로 — 기다린다고 돌아오지 않는다)
    /// 3. 동물 배치: 새는 가까이(정찰용), 사슴 무리는 사냥꾼이 스스로 못 찾을 만큼 멀리, 늑대는 더 멀리
    /// 4. 카메라를 신이 깃든 땅으로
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
        [SerializeField] private CameraController cameraController;
        [SerializeField] private int randomSeed = 2026;

        private bool isSetUp;
        private System.Random random;

        private void Awake()
        {
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            resourceOverlayManager = resourceOverlayManager != null ? resourceOverlayManager : FindAnyObjectByType<ResourceOverlayManager>();
            cameraController = cameraController != null ? cameraController : FindAnyObjectByType<CameraController>();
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
            Vector2Int center = FindHumanCenter(humanManager.Humans);

            godManager?.SetSanctum(center);
            DepleteFood(center);
            SpawnAnimals(center);
            cameraController?.FocusOn(new Vector2(center.x + 0.5f, center.y + 0.5f));
            Debug.Log($"[M0ScenarioSetup] 신이 깃든 땅 {center}, 굶주림 반경 {config.FoodDepletionRadius}, 동물 {animalManager?.Animals.Count}마리 배치.");
        }

        private static Vector2Int FindHumanCenter(IReadOnlyList<Human> humans)
        {
            Vector2 sum = Vector2.zero;
            int count = 0;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive)
                {
                    sum += humans[i].Position;
                    count++;
                }
            }

            return count > 0 ? Vector2Int.RoundToInt(sum / count) : Vector2Int.zero;
        }

        private void DepleteFood(Vector2Int center)
        {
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
                SpawnAt(bird, center, config.BirdMinDistance, config.BirdMaxDistance, 1, canFly: true);
            }

            for (int i = 0; i < config.DeerHerdCount && deer >= 0; i++)
            {
                SpawnAt(deer, center, config.DeerMinDistance, config.DeerMaxDistance, config.DeerPerHerd, canFly: false);
            }

            for (int i = 0; i < config.WolfCount && wolf >= 0; i++)
            {
                SpawnAt(wolf, center, config.WolfMinDistance, config.WolfMaxDistance, 1, canFly: false);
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

                if (animalManager.SpawnHerd(speciesIndex, spot, count) > 0)
                {
                    return;
                }
            }
        }
    }
}
