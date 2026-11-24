using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 건물 배치/완공을 관리한다. 4번 스펙 8항목("건물 3종 설치")의 백엔드.
    /// 배치 시점에 재료 비용(지금은 나무만)을 부족 창고에서 바로 빼고, 그만큼의 공사량이
    /// 필요한 Build Job을 하나 만든다 — 이후 JobAssignmentSystem이 유휴 인원에게
    /// 그 Job을 배정해 진행시키고, 다 채워지면 TryCompleteBuildingAt으로 완공 처리한다.
    /// </summary>
    public class BuildingManager : MonoBehaviour
    {
        [SerializeField] private JobManager jobManager;

        private readonly List<Building> buildings = new List<Building>();
        private int nextBuildingId;

        public IReadOnlyList<Building> Buildings => buildings;

        /// <summary>건물을 놓고 공사를 시작함(나무는 이미 빠짐).</summary>
        public event Action<Building> BuildingPlaced;
        /// <summary>공사가 끝나 건물이 섬.</summary>
        public event Action<Building> BuildingCompleted;

        private void Awake()
        {
            if (jobManager == null)
            {
                jobManager = FindAnyObjectByType<JobManager>();
            }
        }

        private float keepJobsTimer;

        private void Update()
        {
            keepJobsTimer -= Time.deltaTime;

            if (keepJobsTimer <= 0f)
            {
                keepJobsTimer = 1f;
                KeepBuildJobs();
            }
        }

        /// <summary>
        /// 짓던 사람이 지치거나 밤이 되어 내려놓으면 건설 작업은 취소되어 사라진다 — 아직 다 짓지 못한 건물에 작업이 없으면 다시 걸어 둔다.
        /// (걸어 두지 않으면 그 건물은 끝까지 지어지지 않는다.)
        /// </summary>
        private void KeepBuildJobs()
        {
            if (jobManager == null)
            {
                return;
            }

            IReadOnlyList<Job> jobs = jobManager.Jobs;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (building.IsComplete || building.Abandoned)
                {
                    continue;
                }

                bool hasJob = false;

                for (int j = 0; j < jobs.Count && !hasJob; j++)
                {
                    hasJob = jobs[j].Type == JobType.Build && jobs[j].TargetTile == building.Position
                        && jobs[j].Status != JobStatus.Cancelled && jobs[j].Status != JobStatus.Complete;
                }

                if (!hasJob)
                {
                    jobManager.CreateJob(JobType.Build, building.Position, building.WorkRequired);
                }
            }
        }

        /// <summary>
        /// 배치 가능 여부만 검사한다(자원 소모 없음) — 배치 미리보기용. Position은 건물이
        /// 차지할 사각형의 왼쪽 아래 모서리이고, type의 크기(<see cref="Building.GetFootprint"/>)
        /// 만큼 차지하는 타일 전부가 조건을 만족해야 한다(2x2 이상인 작업장 등).
        /// </summary>
        public bool CanPlaceBuilding(Tribe tribe, BuildingType type, Vector2Int position, WorldGenerator world, out string failReason)
        {
            failReason = null;

            if (tribe == null)
            {
                failReason = "부족 없음";
                return false;
            }

            if (world == null)
            {
                failReason = "맵 범위 밖";
                return false;
            }

            Vector2Int size = Building.GetFootprint(type);

            for (int dx = 0; dx < size.x; dx++)
            {
                for (int dy = 0; dy < size.y; dy++)
                {
                    Vector2Int tilePosition = new Vector2Int(position.x + dx, position.y + dy);

                    if (!world.TryGetTileData(tilePosition, out TileData tile))
                    {
                        failReason = "맵 범위 밖";
                        return false;
                    }

                    if (!tile.IsWalkable)
                    {
                        failReason = "지을 수 없는 타일이 포함됨";
                        return false;
                    }

                    if (tile.HasBuilding)
                    {
                        failReason = "이미 건물이 있는 타일이 포함됨";
                        return false;
                    }

                    if (tribe.WanderArea.width > 0 && !tribe.WanderArea.Contains(tilePosition))
                    {
                        failReason = "부족 영역을 벗어남";
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// 자원(나무)을 즉시 소모하고 건물을 배치한다. 아직 완공은 아니고(IsComplete=false),
        /// 그만큼 공사량이 필요한 Build Job을 만든다 — 실제 진행은 JobAssignmentSystem이 맡는다.
        /// </summary>
        public bool TryPlaceBuilding(Tribe tribe, BuildingType type, Vector2Int position, WorldGenerator world, out Building building, out string failReason)
        {
            building = null;

            if (!CanPlaceBuilding(tribe, type, position, world, out failReason))
            {
                return false;
            }

            Building candidate = new Building(nextBuildingId, type, tribe.Id, position);

            if (tribe.StoredWood < candidate.WoodCost)
            {
                failReason = $"나무 부족 (필요 {candidate.WoodCost}, 보유 {tribe.StoredWood})";
                return false;
            }

            tribe.AddWood(-candidate.WoodCost);
            nextBuildingId++;
            buildings.Add(candidate);

            foreach (Vector2Int tilePosition in candidate.GetOccupiedTiles())
            {
                if (world.TryGetTileData(tilePosition, out TileData tile))
                {
                    tile.BuildingId = candidate.Id;
                }
            }

            // 일꾼은 Position(왼쪽 아래 모서리) 한 칸으로 이동해서 건물 전체를 짓는다 —
            // 부품별로 다른 위치에서 작업하는 건 프로토타입 범위 밖.
            jobManager?.CreateJob(JobType.Build, position, candidate.WorkRequired);

            building = candidate;
            BuildingPlaced?.Invoke(candidate);
            return true;
        }

        /// <summary>
        /// 한 부족의 건물을 모두 없앤다 — 그 부족이 사람 유닛 없이 수치 부족이 될 때(부족 고르기). 타일의 건물 표시를 지우고, 남은 공사 작업은 취소한다.
        /// </summary>
        public int RemoveBuildingsOfTribe(int tribeId, WorldGenerator world)
        {
            int removed = 0;

            for (int i = buildings.Count - 1; i >= 0; i--)
            {
                Building building = buildings[i];

                if (building.TribeId != tribeId)
                {
                    continue;
                }

                foreach (Vector2Int tilePosition in building.GetOccupiedTiles())
                {
                    if (world != null && world.TryGetTileData(tilePosition, out TileData tile) && tile.BuildingId == building.Id)
                    {
                        tile.BuildingId = SimulationIds.None;
                    }
                }

                if (jobManager != null)
                {
                    IReadOnlyList<Job> jobs = jobManager.Jobs;

                    for (int j = 0; j < jobs.Count; j++)
                    {
                        if (jobs[j].Type == JobType.Build && jobs[j].TargetTile == building.Position
                            && jobs[j].Status != JobStatus.Complete)
                        {
                            jobs[j].Status = JobStatus.Cancelled;
                        }
                    }
                }

                buildings.RemoveAt(i);
                removed++;
            }

            return removed;
        }

        /// <summary>
        /// 다 지어진 건물을 바로 세운다(나무를 쓰지 않고 공사 작업도 없다) — 시대 전환 뒤 후손의 마을을 세울 때 쓴다.
        /// </summary>
        public bool TryPlaceFinishedBuilding(Tribe tribe, BuildingType type, Vector2Int position, WorldGenerator world)
        {
            if (!CanPlaceBuilding(tribe, type, position, world, out _))
            {
                return false;
            }

            Building building = new Building(nextBuildingId, type, tribe.Id, position) { IsComplete = true };
            nextBuildingId++;
            buildings.Add(building);

            foreach (Vector2Int tilePosition in building.GetOccupiedTiles())
            {
                if (world.TryGetTileData(tilePosition, out TileData tile))
                {
                    tile.BuildingId = building.Id;
                }
            }

            return true;
        }

        /// <summary>
        /// 버려진 건물을 그 자리에 바로 세운다(어느 부족의 것도 아니다) — 떠났다 돌아온 땅에 옛 건물을 다시 놓을 때 쓴다.
        /// 물·산이거나 이미 무언가 서 있으면 세우지 않는다.
        /// </summary>
        public bool PlaceRuin(BuildingType type, Vector2Int position, WorldGenerator world)
        {
            if (world == null)
            {
                return false;
            }

            Building building = new Building(nextBuildingId, type, SimulationIds.None, position) { IsComplete = true, Abandoned = true };

            foreach (Vector2Int tilePosition in building.GetOccupiedTiles())
            {
                if (!world.TryGetTileData(tilePosition, out TileData tile) || !tile.IsWalkable || tile.HasBuilding)
                {
                    return false;
                }
            }

            nextBuildingId++;
            buildings.Add(building);

            foreach (Vector2Int tilePosition in building.GetOccupiedTiles())
            {
                if (world.TryGetTileData(tilePosition, out TileData tile))
                {
                    tile.BuildingId = building.Id;
                }
            }

            return true;
        }

        /// <summary>
        /// 한 부족이 터를 옮길 때 건물을 두고 간다 — 다 지은 건물은 버려진 채 그 자리에 남고(어느 부족의 것도 아님), 짓던 것은 사라진다.
        /// 버려진 건물의 수를 돌려준다.
        /// </summary>
        public int AbandonBuildingsOfTribe(int tribeId, WorldGenerator world)
        {
            int abandoned = 0;

            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].TribeId == tribeId && buildings[i].IsComplete)
                {
                    buildings[i].Abandoned = true;
                    buildings[i].TribeId = SimulationIds.None;
                    abandoned++;
                }
            }

            RemoveBuildingsOfTribe(tribeId, world); // 남은 것은 짓던 건물뿐이다
            return abandoned;
        }

        /// <summary>주어진 위치의 미완공 건물을 완공 처리한다. Build Job이 끝나면 JobAssignmentSystem이 호출.</summary>
        public bool TryCompleteBuildingAt(Vector2Int position, out Building building)
        {
            building = GetBuildingAt(position);

            if (building == null || building.IsComplete)
            {
                return false;
            }

            building.IsComplete = true;
            BuildingCompleted?.Invoke(building);
            return true;
        }

        public Building GetBuildingAt(Vector2Int position)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].Position == position)
                {
                    return buildings[i];
                }
            }

            return null;
        }
    }
}
