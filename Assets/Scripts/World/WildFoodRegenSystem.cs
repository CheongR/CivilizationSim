using CivilizationSim.Simulation;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 야생 식량이 자라고 줄어드는 것을 게임의 하루에 맞춰 돌린다 (N4, 재설계 계획 R2).
    ///
    /// 지역 코어가 있으면 구역별 풍부도(<see cref="RegionZones"/>)가 계산한다: 하루마다 구역의 식량이 그 계절·식생·그해 수분만큼 자라고
    /// 거두지 않은 것은 조금씩 상한다. 구역의 양에 맞춰 열매 달린 칸이 늘거나 줄고, 그 칸의 TileData.FoodAmount와 식량 아이콘을 맞춘다.
    /// 사람이 열매를 거둘 때는 <see cref="TakeFood"/>로 구역에서 덜어 간다.
    ///
    /// 지역 코어가 없으면(예전 노이즈 지형) 예전 방식으로 돈다: 고갈된 칸(FoodAmount &lt; MaxFoodAmount)을 계절 표(WildFoodConfig)만큼 채운다.
    /// </summary>
    public class WildFoodRegenSystem : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private ResourceOverlayManager resourceOverlayManager;
        [Tooltip("지역 코어가 없을 때만 쓰는 계절별 재생량. 지역 코어가 있으면 RegionCoreConfig의 구역 값이 쓰인다.")]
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

        /// <summary>
        /// 사람이 이 칸의 열매를 거둔다. 거둔 양을 돌려준다. 지역 코어가 있으면 구역의 양에서 덜어 내고,
        /// 없으면 그 칸에 있던 식량을 전부 걷는다.
        /// </summary>
        public int TakeFood(TileData tile)
        {
            if (tile == null)
            {
                return 0;
            }

            RegionZones zones = GetZones();

            if (zones == null)
            {
                return tile.HarvestFood(tile.FoodAmount);
            }

            int taken = zones.TakeFruit(tile.Position.y * worldGenerator.Width + tile.Position.x);
            ApplyFruitChanges(zones);
            return taken;
        }

        private RegionZones GetZones()
        {
            return worldGenerator != null && worldGenerator.HasGeneratedWorld && worldGenerator.Region != null ? worldGenerator.Region.Zones : null;
        }

        private void HandleDayAdvanced(int day)
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            RegionZones zones = GetZones();

            if (zones != null)
            {
                int daysPerSeason = clock != null && clock.Config != null ? Mathf.Max(1, clock.Config.DaysPerSeason) : 10;
                int season = clock != null ? (int)clock.CurrentSeason : 0;
                zones.Grow(season, 1.0 / daysPerSeason);
                ApplyFruitChanges(zones);
                return;
            }

            RegenerateTiles();
        }

        /// <summary>열매가 달리거나 없어진 칸을 타일 데이터와 식량 아이콘에 옮긴다.</summary>
        private void ApplyFruitChanges(RegionZones zones)
        {
            var changed = zones.ChangedTiles;

            if (changed.Count == 0)
            {
                return;
            }

            int width = worldGenerator.Width;
            int portion = Mathf.Max(1, worldGenerator.Region.Settings.ZoneFoodPortion);

            for (int i = 0; i < changed.Count; i++)
            {
                int index = changed[i];
                TileData tile = worldGenerator.GetTileData(index % width, index / width);
                bool fruit = zones.HasFruit[index];
                tile.FoodAmount = fruit ? portion : 0;

                if (fruit)
                {
                    resourceOverlayManager?.ShowFood(tile.Position);
                }
                else
                {
                    resourceOverlayManager?.ClearFood(tile.Position);
                }
            }

            changed.Clear();
        }

        /// <summary>지역 코어가 없을 때의 예전 방식: 고갈된 칸을 계절 표만큼 채운다.</summary>
        private void RegenerateTiles()
        {
            if (config == null)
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
