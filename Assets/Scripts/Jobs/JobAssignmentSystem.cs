using System.Collections.Generic;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// Tick 기반 작업 AI 뼈대.
    /// 유휴(Idle) 상태인 사람을 찾아 근처 자원 타일에 채집 Job(GatherFood/ChopWood)을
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
        }

        private void Update()
        {
            if (humanManager == null || jobManager == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld)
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

            human.State = HumanState.Gathering;
            job.StartWork();
            bool finished = job.AddWork(1);

            if (finished)
            {
                HarvestJob(human, job);
                human.ClearJob();
            }
        }

        private void TryAssignJob(Human human)
        {
            if (!jobManager.TryReserveNearestJob(human.Position, human.Id, out Job job))
            {
                job = TryCreateNearbyResourceJob(human.Position);

                if (job == null)
                {
                    WarnNoJobFound(human);
                    return; // 반경 안에 채집할 자원이 없다
                }

                job.TryReserve(human.Id);
            }

            human.AssignJob(job.Id);
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} assigned job {job.Id} ({job.Type}) at {job.TargetTile} (current position {human.Position}).");

            if (human.Position != job.TargetTile)
            {
                human.SetMoveTarget(job.TargetTile, HumanState.Moving);
            }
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

        private Job TryCreateNearbyResourceJob(Vector2Int origin)
        {
            Vector2Int bestPosition = new Vector2Int(int.MinValue, int.MinValue);
            JobType bestType = JobType.GatherFood;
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

                    if (!tile.HasFood && !tile.HasWood)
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
                    bestType = tile.HasFood ? JobType.GatherFood : JobType.ChopWood;
                }
            }

            if (bestPosition.x == int.MinValue)
            {
                return null;
            }

            Job job = jobManager.CreateJob(bestType, bestPosition, jobWorkRequired);
            Debug.Log($"[JobAssignmentSystem] Created job {job.Id} ({bestType}) at {bestPosition} (distance {bestDistance} from {origin}).");

            if (worldGenerator.TryGetTileData(bestPosition, out TileData reservedTile))
            {
                reservedTile.ReserveJob(job.Id);
            }

            return job;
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
        }
    }
}
