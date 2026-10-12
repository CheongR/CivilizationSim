using CivilizationSim.Simulation;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 필수 20 "농경(밭) — 유닛 배치 시 곡물 생산"의 생산 절반. 완공된 Farm 건물이 차지한
    /// 타일마다 하루에 한 번씩 곡물을 채워 넣는다(MaxGrainPerTile까지). 실제로 그 곡물을
    /// 걷어 부족 창고로 옮기는 쪽은 기존 Job 파이프라인(JobType.Farm, JobAssignmentSystem)이
    /// 맡는다 — 이 시스템은 "밭이 자라는" 절반만 담당한다.
    ///
    /// "유닛 배치"는 의도적으로 "건물이 완공되어 있으면 자동 생산"으로 단순화했다. 밭에 유닛을
    /// 상시 배치해야 생산되는 더 엄격한 버전(놀고 있으면 생산 중단)은 범위 밖으로 남겨뒀다 —
    /// 지금 Job 시스템은 "자원이 있으면 누군가 와서 수확" 패턴(GatherFood 등과 동일)이라
    /// 이 방식이 기존 구조와 가장 자연스럽게 맞물린다.
    /// </summary>
    public class FarmProductionSystem : MonoBehaviour
    {
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private FarmingConfig config;

        private void Awake()
        {
            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }

            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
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
            if (buildingManager == null || worldGenerator == null || config == null)
            {
                return;
            }

            var buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (building.Type != BuildingType.Farm || !building.IsComplete)
                {
                    continue;
                }

                foreach (Vector2Int tilePosition in building.GetOccupiedTiles())
                {
                    if (!worldGenerator.TryGetTileData(tilePosition, out TileData tile))
                    {
                        continue;
                    }

                    int room = config.MaxGrainPerTile - tile.GrainAmount;

                    if (room > 0)
                    {
                        tile.AddGrain(Mathf.Min(room, config.GrainPerDayPerTile));
                    }
                }
            }
        }
    }
}
