using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족 자율 건설 (M0 확정 사항 2번 — "플레이어는 건물을 설계·배치하지 않는다", GameConcept.md 10.1).
    ///
    /// 하루에 한 번, 부족마다 "지금 무엇이 가장 아쉬운가"를 건물 종류별 필요 점수로 매겨(<see cref="BuildingPlannerConfig"/>)
    /// 가장 높은 것 하나를 짓기로 정한다. 나무가 있으면 정착지 곁 빈자리에 놓고(<see cref="BuildingManager.TryPlaceBuilding"/>),
    /// 실제 공사는 기존 Build Job 파이프라인(JobAssignmentSystem)이 맡는다. 나무가 모자라면 계획만 세워 두고
    /// (<see cref="Tribe.PlannedBuilding"/>) 사람들이 나무를 더 베게 한다 — 창고가 아쉬움 → 나무를 모음 → 짓는다.
    ///
    /// - 굶주리는 동안은 짓기로 정하지 않는다(먹을 것이 먼저).
    /// - 한 번에 하나만 짓는다 — 공사 중인 건물이 있으면 새로 정하지 않는다.
    /// - 플레이어가 이 결정에 끼어드는 입력 경로는 없다(3번 원칙 3). 플레이어는 사람들이 잘 먹게 도울 뿐이고, 여유가 생기면 사람들이 스스로 짓는다.
    ///
    /// ⚠ 임시: 믿음 내용과는 아직 연결되지 않는다. 성소(믿음 내용이 짓게 만드는 건축)를 만들 때 믿음 태그가 필요 점수에 붙는다.
    /// </summary>
    public class BuildingPlannerSystem : MonoBehaviour
    {
        [SerializeField] private BuildingPlannerConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private static readonly BuildingType[] AllTypes = (BuildingType[])Enum.GetValues(typeof(BuildingType));
        private readonly List<Vector2Int> siteOffsets = new List<Vector2Int>();
        private int siteOffsetsKey = -1;

        /// <summary>부족이 무엇을 짓기로 정함(나무가 모자라 아직 시작 못 함).</summary>
        public event Action<Tribe, BuildingType> BuildingPlanned;
        /// <summary>부족이 공사를 시작함.</summary>
        public event Action<Tribe, Building> BuildingStarted;
        /// <summary>부족의 건물이 섬.</summary>
        public event Action<Tribe, Building> BuildingCompleted;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (buildingManager != null)
            {
                buildingManager.BuildingCompleted += HandleBuildingCompleted;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (buildingManager != null)
            {
                buildingManager.BuildingCompleted -= HandleBuildingCompleted;
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || buildingManager == null || worldGenerator == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                PlanFor(tribes[i]);
            }
        }

        /// <summary>
        /// 한 부족의 하루치 결정. 정착지가 없는 부족(타 부족 수치 시뮬레이션 포함)은 지을 자리가 없어 건너뛴다.
        /// </summary>
        private void PlanFor(Tribe tribe)
        {
            if (!SimulationIds.IsAssigned(tribe.SettlementId) || tribe.Population <= 0)
            {
                return;
            }

            if (HasUnfinishedBuilding(tribe))
            {
                return;
            }

            BuildingType type;

            if (tribe.TotalFood < tribe.Population * config.MinFoodPerPersonToBuild)
            {
                // 굶주릴 때는 쉬지만, 밭은 굶주림을 끝낼 수단이라 짓는다(2026-10-28 M1 빌드 검증: 농경을 택하고도 굶주림 때문에 29일 동안 밭이 안 섰다).
                if (GetNeedScore(tribe, BuildingType.Farm) <= 0f)
                {
                    return;
                }

                type = BuildingType.Farm;
            }
            else if (!TryChooseNeed(tribe, out type))
            {
                tribe.PlannedBuilding = null;
                return;
            }

            int woodCost = new Building(SimulationIds.None, type, tribe.Id, tribe.SettlementPosition).WoodCost;

            if (tribe.StoredWood < woodCost)
            {
                if (tribe.PlannedBuilding != type)
                {
                    tribe.PlannedBuilding = type;
                    BuildingPlanned?.Invoke(tribe, type);
                    Record(tribe, SimulationEventType.BuildingPlanned,
                        $"{tribe.Name} 사람들은 {KoreanText.EulReul(BuildingTypeText.Name(type))} 지으려 나무를 모으기 시작했다.",
                        decision: type.ToString());
                }

                return;
            }

            tribe.PlannedBuilding = null;

            if (!TryFindSite(tribe, type, out Vector2Int site))
            {
                Debug.LogWarning($"[BuildingPlannerSystem] {tribe.Name}: {type}을(를) 지을 빈자리가 정착지 {config.MaxDistanceFromCenter}칸 안에 없습니다.");
                return;
            }

            if (!buildingManager.TryPlaceBuilding(tribe, type, site, worldGenerator, out Building building, out string failReason))
            {
                Debug.LogWarning($"[BuildingPlannerSystem] {tribe.Name}: {type} 배치 실패 — {failReason}");
                return;
            }

            BuildingStarted?.Invoke(tribe, building);
            Record(tribe, SimulationEventType.BuildingStarted,
                $"{tribe.Name} 사람들은 정착지 곁에 {KoreanText.EulReul(BuildingTypeText.Name(type))} 짓기 시작했다.",
                decision: type.ToString(),
                changes: new[] { new SimulationEventChange("Wood", -building.WoodCost) },
                position: building.Position);
        }

        private void HandleBuildingCompleted(Building building)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetTribe(building.TribeId) : null;

            if (tribe == null)
            {
                return;
            }

            BuildingCompleted?.Invoke(tribe, building);
            Record(tribe, SimulationEventType.BuildingCompleted,
                $"{tribe.Name}의 {KoreanText.IGa(BuildingTypeText.Name(building.Type))} 섰다.",
                decision: building.Type.ToString(),
                position: building.Position);
        }

        /// <summary>건물 종류별 필요 점수 중 가장 높은 것(0보다 커야 함). 점수가 같으면 enum 순서가 앞선 것.</summary>
        public bool TryChooseNeed(Tribe tribe, out BuildingType best)
        {
            best = BuildingType.Residence;
            float bestScore = 0f;

            for (int i = 0; i < AllTypes.Length; i++)
            {
                float score = GetNeedScore(tribe, AllTypes[i]);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = AllTypes[i];
                }
            }

            return bestScore > 0f;
        }

        public float GetNeedScore(Tribe tribe, BuildingType type)
        {
            int count = CountBuildings(tribe, type, completedOnly: false);

            switch (type)
            {
                case BuildingType.Warehouse:
                    return count == 0 && tribe.TotalFood >= config.WarehouseMinFood ? config.WarehouseScore : 0f;

                case BuildingType.Residence:
                    int unhoused = tribe.Population - count * config.ResidenceCapacity;
                    return unhoused > 0 ? config.ResidenceScore * unhoused / tribe.Population : 0f;

                case BuildingType.Workshop:
                    bool hasWarehouse = CountBuildings(tribe, BuildingType.Warehouse, completedOnly: true) > 0;
                    return count == 0 && hasWarehouse && tribe.TotalFood >= tribe.Population * config.WorkshopFoodPerPerson
                        ? config.WorkshopScore : 0f;

                case BuildingType.Farm:
                    int farmsWanted = Mathf.CeilToInt(tribe.Population / (float)config.PeoplePerFarm);
                    return tribe.FarmingUnlocked && count < farmsWanted ? config.FarmScore : 0f;

                default:
                    return 0f;
            }
        }

        private int CountBuildings(Tribe tribe, BuildingType type, bool completedOnly)
        {
            int count = 0;
            IReadOnlyList<Building> buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (building.TribeId == tribe.Id && building.Type == type && (!completedOnly || building.IsComplete))
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasUnfinishedBuilding(Tribe tribe)
        {
            IReadOnlyList<Building> buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].TribeId == tribe.Id && !buildings[i].IsComplete)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 정착지 중심에서 가까운 빈자리부터 찾는다. 첫 번째로는 자원(나무·식량·돌·광석)이 없는 칸만 보고
        /// — 먹을 것과 나무를 밀어내고 짓지 않는다 — 밭은 평원을 고른다. 그런 자리가 없으면 조건을 풀어 다시 찾는다.
        /// 건물끼리는 한 칸씩 띄운다(사람이 지나다닐 길, 마을처럼 보이게).
        /// </summary>
        private bool TryFindSite(Tribe tribe, BuildingType type, out Vector2Int site)
        {
            EnsureSiteOffsets();

            for (int pass = 0; pass < 2; pass++)
            {
                bool strict = pass == 0;

                for (int i = 0; i < siteOffsets.Count; i++)
                {
                    Vector2Int candidate = tribe.SettlementPosition + siteOffsets[i];

                    if (IsGoodSite(tribe, type, candidate, strict))
                    {
                        site = candidate;
                        return true;
                    }
                }
            }

            site = default;
            return false;
        }

        private bool IsGoodSite(Tribe tribe, BuildingType type, Vector2Int position, bool strict)
        {
            if (!buildingManager.CanPlaceBuilding(tribe, type, position, worldGenerator, out _))
            {
                return false;
            }

            Vector2Int size = Building.GetFootprint(type);

            for (int dx = -1; dx <= size.x; dx++)
            {
                for (int dy = -1; dy <= size.y; dy++)
                {
                    Vector2Int tilePosition = new Vector2Int(position.x + dx, position.y + dy);

                    if (tilePosition == tribe.SettlementPosition)
                    {
                        return false;
                    }

                    if (!worldGenerator.TryGetTileData(tilePosition, out TileData tile))
                    {
                        continue;
                    }

                    if (tile.HasBuilding)
                    {
                        return false; // 건물 사이 한 칸 띄우기
                    }

                    bool inFootprint = dx >= 0 && dy >= 0 && dx < size.x && dy < size.y;

                    if (!inFootprint)
                    {
                        continue;
                    }

                    if (tile.HasReservedJob)
                    {
                        return false;
                    }

                    if (tile.TerrainType == TileType.River || tile.TerrainType == TileType.Wetland)
                    {
                        return false; // 건널 수 있는 얕은 물줄기와 습지에는 짓지 않는다
                    }

                    if (strict)
                    {
                        if (tile.HasFood || tile.MaxFoodAmount > 0 || tile.HasWood || tile.HasStone || tile.HasOre)
                        {
                            return false;
                        }

                        if (type == BuildingType.Farm && tile.TerrainType != TileType.Plain && tile.TerrainType != TileType.Floodplain)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>정착지 중심 기준 후보 칸 목록 — 가까운 순(같은 거리면 각도 순)으로 정렬해 두어 매번 같은 결과가 나온다.</summary>
        private void EnsureSiteOffsets()
        {
            int key = config.MaxDistanceFromCenter * 1000 + config.MinDistanceFromCenter;

            if (siteOffsetsKey == key)
            {
                return;
            }

            siteOffsets.Clear();
            int max = config.MaxDistanceFromCenter;
            int min = config.MinDistanceFromCenter;

            for (int x = -max; x <= max; x++)
            {
                for (int y = -max; y <= max; y++)
                {
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) >= min)
                    {
                        siteOffsets.Add(new Vector2Int(x, y));
                    }
                }
            }

            siteOffsets.Sort((a, b) =>
            {
                int byDistance = a.sqrMagnitude.CompareTo(b.sqrMagnitude);
                return byDistance != 0 ? byDistance : Mathf.Atan2(a.y, a.x).CompareTo(Mathf.Atan2(b.y, b.x));
            });

            siteOffsetsKey = key;
        }

        private void Record(Tribe tribe, SimulationEventType type, string message, string decision = null, SimulationEventChange[] changes = null,
            Vector2Int? position = null)
        {
            simulationManager?.RecordEvent(new SimulationEvent(Day, type, message, tribeId: tribe.Id, decision: decision, changes: changes, position: position));
        }
    }
}
