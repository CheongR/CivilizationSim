using System.Collections.Generic;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// Tick 기반 작업 AI 뼈대.
    /// 유휴(Idle) 상태인 사람을 찾아 WorkPriorityManager가 정한 우선순위 순서대로
    /// 작업 종류를 하나씩 시도해 근처 자원 타일에 채집 Job(GatherFood/ChopWood)을
    /// 만들어 배정하고, 도착하면 몇 틱에 걸쳐 일한 뒤 자원을 타일에서 걷어간다.
    ///
    /// 걷어간 자원은 사람이 소속된 부족의 창고(Tribe.StoredFood/StoredWood)로 들어간다
    /// ("창고 운반" — 5번 "확정된 설계 결정"대로 자원은 정착지가 아니라 부족 레벨에 쌓인다).
    /// 아직 부족이 없는 사람(예: 게임 시작 직후 한 틱)의 경우를 대비해
    /// TotalFoodGathered/TotalWoodGathered에도 별도로 항상 누적해 전체 채집량을 디버그용으로 보여준다.
    /// </summary>
    public class JobAssignmentSystem : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private ResourceOverlayManager resourceOverlayManager;
        [SerializeField] private WorkPriorityManager workPriorityManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private ToolProgressionConfig toolProgressionConfig;

        [Header("Tick 주기 (미확정 값 — CLAUDE.md 6번. 바꿀 곳은 여기 하나뿐)")]
        [SerializeField, Min(0.1f)] private float tickInterval = 0.5f;

        [Header("채집 Job 설정 (임시 밸런스 값)")]
        [SerializeField, Min(1)] private int jobSearchRadius = 8;
        [SerializeField, Min(1)] private int jobWorkRequired = 3;
        // 큰 값을 넣어서 "한 번 채집하면 그 타일의 그 자원은 다 걷어간다"로 만들었다 (2026-09-09).
        // 기존 4였을 때는 Plain(식량 6)처럼 적은 타일도 다 비우기까지 여러 번 걸려서,
        // 자기가 서있는 타일에서만 몇 번이고 계속 채집하느라 "사람이 안 움직인다"고
        // 보일 정도였다 — 실제로는 멈춰있던 게 아니라 자기 발밑 자원을 다 캘 때까지
        // 안 움직인 것뿐이었다. HarvestFood/HarvestWood가 남은 양으로 알아서 clamp하므로
        // 이 값을 크게 잡아도 자원이 음수가 되거나 하지 않는다.
        [SerializeField, Min(1)] private int harvestAmountPerJob = 999;

        [Header("진단용 (2026-09-09: '유닛이 안 움직인다' 디버깅용으로 추가)")]
        [SerializeField, Min(1f)] private float noJobWarningCooldown = 5f;

        private float tickTimer;
        private float noJobWarningTimer;

        public int TotalFoodGathered { get; private set; }
        public int TotalWoodGathered { get; private set; }

        private void Awake()
        {
            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (jobManager == null)
            {
                jobManager = FindAnyObjectByType<JobManager>();
            }

            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            if (resourceOverlayManager == null)
            {
                resourceOverlayManager = FindAnyObjectByType<ResourceOverlayManager>();
            }

            if (workPriorityManager == null)
            {
                workPriorityManager = FindAnyObjectByType<WorkPriorityManager>();
            }

            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }
        }

        private void Update()
        {
            if (humanManager == null || jobManager == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld || workPriorityManager == null)
            {
                return;
            }

            tickTimer -= Time.deltaTime;

            if (tickTimer > 0f)
            {
                return;
            }

            tickTimer = tickInterval;
            Tick();
        }

        private void Tick()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                if (human.HasJob)
                {
                    ProcessWorkingHuman(human);
                }
                else if (human.State == HumanState.Idle && !human.HasMoveTarget)
                {
                    TryAssignJob(human);
                }
            }

            jobManager.RemoveFinishedJobs();
        }

        /// <summary>필수 9 "도구 3단계" 효과 — 도구가 좋을수록 Tick당 진척도가 더 붙는다(노동 효율).</summary>
        private int GetWorkPerTick(Human human)
        {
            if (toolProgressionConfig == null || tribeManager == null || !human.HasTribe)
            {
                return 1;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);
            return tribe != null ? toolProgressionConfig.GetWorkPerTick(tribe.ToolTier) : 1;
        }

        private void ProcessWorkingHuman(Human human)
        {
            Job job = jobManager.GetJob(human.CurrentJobId);

            if (job == null || job.Status == JobStatus.Cancelled)
            {
                human.ClearJob();
                return;
            }

            if (human.HasMoveTarget)
            {
                return; // 아직 작업 위치로 이동 중
            }

            if (human.Position != job.TargetTile)
            {
                // 이동은 끝났는데 위치가 다른 예외 상황 — 다시 이동시킨다.
                human.SetMoveTarget(job.TargetTile, HumanState.Moving);
                return;
            }

            if (job.Status == JobStatus.Reserved)
            {
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} arrived at {job.TargetTile}, starting job {job.Id} ({job.Type}).");
            }

            human.State = job.Type == JobType.Build ? HumanState.WorkingJob : HumanState.Gathering;
            job.StartWork();
            bool finished = job.AddWork(GetWorkPerTick(human));

            if (finished)
            {
                HarvestJob(human, job);
                human.ClearJob();
            }
        }

        /// <summary>
        /// WorkPriorityManager가 정한 순서(우선순위 숫자가 작은 것부터)대로 작업 종류를 하나씩 시도한다.
        /// 예: 식량 채집이 최우선(1)이고 나무 채집이 보통(2)이면, 근처에 채집할 식량이 남아있는 한
        /// 나무 채집 Job은 아예 만들지 않는다 — 플레이어가 우선순위를 낮추거나 끄면(0) 그 즉시 반영된다.
        /// </summary>
        private void TryAssignJob(Human human)
        {
            List<JobType> orderedTypes = workPriorityManager.GetEnabledTypesOrderedByPriority();

            for (int i = 0; i < orderedTypes.Count; i++)
            {
                if (TryAssignJobOfType(human, orderedTypes[i]))
                {
                    return;
                }
            }

            WarnNoJobFound(human); // 켜진 작업 종류 전부 둘러봐도 반경 안에 할 일이 없다
        }

        private bool TryAssignJobOfType(Human human, JobType type)
        {
            if (!jobManager.TryReserveNearestJobOfType(human.Position, human.Id, type, out Job job))
            {
                job = TryCreateNearbyResourceJob(human.Position, type);

                if (job == null)
                {
                    return false;
                }

                job.TryReserve(human.Id);
            }

            human.AssignJob(job.Id);
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} assigned job {job.Id} ({job.Type}) at {job.TargetTile} (current position {human.Position}).");

            if (human.Position != job.TargetTile)
            {
                human.SetMoveTarget(job.TargetTile, HumanState.Moving);
            }

            return true;
        }

        /// <summary>
        /// 반경 안에 채집할 자원이 없어서 사람이 계속 Idle로 남을 때 Console에 신호를 준다.
        /// 원래는 완전히 조용히 실패했는데(사람이 왜 안 움직이는지 알 방법이 없었음),
        /// "유닛이 안 움직인다" 문제를 진단하려고 추가했다. 스팸 방지로 쿨다운을 둔다.
        /// </summary>
        private void WarnNoJobFound(Human human)
        {
            noJobWarningTimer -= tickInterval;

            if (noJobWarningTimer > 0f)
            {
                return;
            }

            noJobWarningTimer = noJobWarningCooldown;
            Debug.LogWarning($"[JobAssignmentSystem] Human {human.Id} 근처(반경 {jobSearchRadius}타일, 위치 {human.Position})에 채집할 자원이 없습니다 — Idle 상태로 남습니다.");
        }

        /// <summary>
        /// 주어진 작업 종류(type)에 맞는 자원이 있는 타일만 반경 안에서 찾는다.
        /// 예전에는 식량/나무를 한 번에 스캔해서 더 가까운 쪽을 무조건 골랐지만,
        /// 그러면 우선순위를 반영할 수 없어서 타입 하나로 한정해 찾도록 바꿨다.
        /// </summary>
        private Job TryCreateNearbyResourceJob(Vector2Int origin, JobType type)
        {
            Vector2Int bestPosition = new Vector2Int(int.MinValue, int.MinValue);
            int bestDistance = int.MaxValue;

            for (int y = origin.y - jobSearchRadius; y <= origin.y + jobSearchRadius; y++)
            {
                for (int x = origin.x - jobSearchRadius; x <= origin.x + jobSearchRadius; x++)
                {
                    Vector2Int candidate = new Vector2Int(x, y);

                    if (!worldGenerator.TryGetTileData(candidate, out TileData tile) || !tile.IsWalkable || tile.HasReservedJob)
                    {
                        continue;
                    }

                    if (!TileHasResourceFor(type, tile))
                    {
                        continue;
                    }

                    int distance = Mathf.Abs(candidate.x - origin.x) + Mathf.Abs(candidate.y - origin.y);

                    if (distance >= bestDistance)
                    {
                        continue;
                    }

                    bestDistance = distance;
                    bestPosition = candidate;
                }
            }

            if (bestPosition.x == int.MinValue)
            {
                return null;
            }

            Job job = jobManager.CreateJob(type, bestPosition, jobWorkRequired);
            Debug.Log($"[JobAssignmentSystem] Created job {job.Id} ({type}) at {bestPosition} (distance {bestDistance} from {origin}).");

            if (worldGenerator.TryGetTileData(bestPosition, out TileData reservedTile))
            {
                reservedTile.ReserveJob(job.Id);
            }

            return job;
        }

        private static bool TileHasResourceFor(JobType type, TileData tile)
        {
            switch (type)
            {
                case JobType.GatherFood: return tile.HasFood;
                case JobType.ChopWood: return tile.HasWood;
                case JobType.MineStone: return tile.HasStone;
                case JobType.MineOre: return tile.HasOre;
                case JobType.Farm: return tile.HasGrain;
                default: return false;
            }
        }

        private void HarvestJob(Human human, Job job)
        {
            if (!worldGenerator.TryGetTileData(job.TargetTile, out TileData tile))
            {
                return;
            }

            tile.ClearReservation(job.Id);
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;

            if (job.Type == JobType.GatherFood)
            {
                int harvested = tile.HarvestFood(harvestAmountPerJob);
                job.ProducedFood = harvested;
                TotalFoodGathered += harvested;
                tribe?.AddFood(harvested);

                if (tile.FoodAmount <= 0)
                {
                    resourceOverlayManager?.ClearFood(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 food: {tribe.StoredFood}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} gathered {harvested} food at {job.TargetTile} (total food: {TotalFoodGathered}{tribeInfo}).");
            }
            else if (job.Type == JobType.ChopWood)
            {
                int harvested = tile.HarvestWood(harvestAmountPerJob);
                job.ProducedWood = harvested;
                TotalWoodGathered += harvested;
                tribe?.AddWood(harvested);

                if (tile.WoodAmount <= 0)
                {
                    resourceOverlayManager?.ClearTree(job.TargetTile); // 다 베었으니 나무 표시도 지운다
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 wood: {tribe.StoredWood}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} chopped {harvested} wood at {job.TargetTile} (total wood: {TotalWoodGathered}{tribeInfo}).");
            }
            else if (job.Type == JobType.MineStone)
            {
                int harvested = tile.HarvestStone(harvestAmountPerJob);
                job.ProducedStone = harvested;
                tribe?.AddStone(harvested);

                if (tile.StoneAmount <= 0)
                {
                    resourceOverlayManager?.ClearStone(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 stone: {tribe.StoredStone}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} mined {harvested} stone at {job.TargetTile}{tribeInfo}.");
            }
            else if (job.Type == JobType.MineOre)
            {
                int harvested = tile.HarvestOre(harvestAmountPerJob);
                job.ProducedOre = harvested;
                tribe?.AddOre(harvested);

                if (tile.OreAmount <= 0)
                {
                    resourceOverlayManager?.ClearOre(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 ore: {tribe.StoredOre}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} mined {harvested} ore at {job.TargetTile}{tribeInfo}.");
            }
            else if (job.Type == JobType.Farm)
            {
                int harvested = tile.HarvestGrain(harvestAmountPerJob);
                job.ProducedGrain = harvested;
                tribe?.AddGrain(harvested);

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 grain: {tribe.StoredGrain}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} harvested {harvested} grain at {job.TargetTile}{tribeInfo}.");
            }
            else if (job.Type == JobType.Build)
            {
                if (buildingManager != null && buildingManager.TryCompleteBuildingAt(job.TargetTile, out Building building))
                {
                    Debug.Log($"[JobAssignmentSystem] Human {human.Id} completed building {building.Id} ({building.Type}) at {job.TargetTile}.");
                }
            }
        }
    }
}
