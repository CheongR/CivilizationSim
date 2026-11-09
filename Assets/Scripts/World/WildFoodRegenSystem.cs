using CivilizationSim.Simulation;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 필수 20 "야생 식량 고갈·재생". 하루가 지날 때마다 맵 전체 타일을 돌면서
    /// 고갈된 칸(FoodAmount &lt; MaxFoodAmount)을 조금씩 채운다. 식량이 처음부터 없던
    /// 칸(MaxFoodAmount=0, WorldGenerator의 foodPatchDensity 필터로 제외된 칸)은 건드리지 않는다.
    ///
    /// 0에서 양수로 다시 채워진 칸은 ResourceOverlayManager에게 알려 식량 아이콘을 되살린다 —
    /// 안 그러면 "채집은 되는데 눈에는 안 보이는" 상태가 된다.
    /// </summary>
    public class WildFoodRegenSystem : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private ResourceOverlayManager resourceOverlayManager;
        [SerializeField] private WildFoodConfig config;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }

            if (resourceOverlayManager == null)
            {
                resourceOverlayManager = FindAnyObjectByType<ResourceOverlayManager>();
            }
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld || config == null)
            {
                return;
            }

            int regen = config.GetRegenPerDay(clock != null ? clock.CurrentSeason : CivilizationSim.Core.Season.Spring);

            if (regen <= 0)
            {
                return; // 겨울 — 다시 자라지 않는다
            }

            var tiles = worldGenerator.Tiles;

            for (int i = 0; i < tiles.Count; i++)
            {
                TileData tile = tiles[i];

                if (tile.MaxFoodAmount <= 0 || tile.FoodAmount >= tile.MaxFoodAmount)
                {
                    continue;
                }

                bool wasEmpty = tile.FoodAmount <= 0;
                tile.RegenerateFood(regen);

                if (wasEmpty && tile.FoodAmount > 0)
                {
                    resourceOverlayManager?.ShowFood(tile.Position);
                }
            }
        }
    }
}
