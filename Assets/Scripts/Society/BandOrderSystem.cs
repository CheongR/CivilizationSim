using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 무리 명령을 실행하고 흔적을 기록하는 곳 (1층, 재설계 계획 3.4·3.5).
    /// - 터 옮기기(<see cref="TryMoveSettlement"/>): 정착지의 자리를 새 칸으로 옮긴다. 지은 것은 옛 터에 두고(버려진 건물로 남는다),
    ///   들고 갈 수 있는 만큼만 가져간다. 사람들은 새 모닥불 자리로 스스로 걸어간다 — 개인에게 이동을 명령하지 않는다.
    /// - 불 놓기(<see cref="TryOrderFire"/>): 정한 칸에 불 놓기 작업을 걸어 둔다. 사람이 가서 불을 놓으면 불이 풀·덤불·숲을 따라
    ///   한 겹씩 번지고, 물·강·습지·산·맨땅에서 멎는다. 탄 칸은 맨땅이 되어 풀부터 돌아온다(RegionVegetation) — 그동안 지도에 탄 자리가 보인다.
    /// - 흔적 기록(<see cref="Trace"/>): 정착지가 머문 자리와 날, 사람이 다닌 칸, 불 놓은 자리를 쌓는다.
    /// 모든 부족이 같은 함수를 쓴다(플레이어 부족은 BandOrdersUI가 부른다).
    /// </summary>
    public class BandOrderSystem : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [Tooltip("탄 자리의 색(임시값). 풀이 돌아오면 사라진다.")]
        [SerializeField] private Color scorchColor = new Color(0.1f, 0.08f, 0.06f, 0.6f);
        [Tooltip("불이 붙어 있는 칸의 색(임시값).")]
        [SerializeField] private Color flameColor = new Color(1f, 0.55f, 0.15f, 0.85f);
        [SerializeField] private int scorchSortingOrder = 1;
        [Tooltip("시대가 넘어간 뒤 길로 남은 칸의 색(임시값).")]
        [SerializeField] private Color pathColor = new Color(0.62f, 0.52f, 0.36f, 0.55f);
        [Tooltip("사람이 다닌 칸을 세는 간격(초).")]
        [SerializeField, Min(0.1f)] private float footfallInterval = 0.5f;

        private TraceLog trace;
        private readonly Dictionary<int, Vector2Int> lastTiles = new Dictionary<int, Vector2Int>();
        private float footfallTimer;

        // 불: 지금 번지는 불 하나(앞쪽 칸들)와 탄 자리 표시
        private readonly List<Vector2Int> fireFront = new List<Vector2Int>();
        private readonly List<Vector2Int> fireNext = new List<Vector2Int>();
        private readonly HashSet<Vector2Int> fireSeen = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, SpriteRenderer> scorchViews = new Dictionary<Vector2Int, SpriteRenderer>();
        private readonly List<Vector2Int> scorchRemove = new List<Vector2Int>();
        private System.Random fireRandom;
        private float fireTimer;
        private int fireBurned;
        private int fireTribeId;
        private Vector2Int fireOrigin;
        private Sprite scorchSprite;
        private static readonly Vector2Int[] Neighbors = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>지금 불이 번지고 있는가.</summary>
        public bool IsFireSpreading => fireFront.Count > 0;
        /// <summary>지도에 보이는 탄 자리의 칸 수.</summary>
        public int ScorchedTileCount => scorchViews.Count;

        /// <summary>흔적 기록. 맵이 만들어진 뒤에 생긴다(그 전에는 null).</summary>
        public TraceLog Trace => trace;

        /// <summary>정착지가 옮겨졌다(부족, 옛 자리, 새 자리).</summary>
        public event Action<Tribe, Vector2Int, Vector2Int> SettlementMoved;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            settlementManager = settlementManager != null ? settlementManager : FindAnyObjectByType<SettlementManager>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            jobManager = jobManager != null ? jobManager : FindAnyObjectByType<JobManager>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.FireLit += HandleFireLit;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.FireLit -= HandleFireLit;
            }
        }

        private void Update()
        {
            if (fireFront.Count > 0)
            {
                fireTimer -= Time.deltaTime;

                if (fireTimer <= 0f)
                {
                    fireTimer = behaviorConfig != null ? behaviorConfig.FireStepSeconds : 0.35f;
                    StepFire();
                }
            }

            if (!EnsureTrace() || humanManager == null)
            {
                return;
            }

            footfallTimer -= Time.deltaTime;

            if (footfallTimer > 0f)
            {
                return;
            }

            footfallTimer = footfallInterval;
            KeepFireJobs();
            KeepClearJobs();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || !human.HasTribe)
                {
                    continue;
                }

                // 칸이 바뀐 때에만 센다 — 한자리에서 일하는 동안은 쌓이지 않는다
                if (!lastTiles.TryGetValue(human.Id, out Vector2Int last) || last != human.Position)
                {
                    lastTiles[human.Id] = human.Position;
                    trace.AddFootfall(human.Position);
                }
            }
        }

        private bool EnsureTrace()
        {
            if (trace == null && worldGenerator != null && worldGenerator.HasGeneratedWorld)
            {
                trace = new TraceLog(worldGenerator.Width, worldGenerator.Height);
                NoteSettlements();
            }

            return trace != null;
        }

        private void HandleDayAdvanced(int day)
        {
            if (EnsureTrace())
            {
                NoteSettlements();
            }

            FillOtherTribeOrders();

            // 풀이 돌아온 칸의 탄 자리 표시를 지운다
            if (scorchViews.Count > 0 && fireFront.Count == 0 && worldGenerator != null)
            {
                scorchRemove.Clear();

                foreach (KeyValuePair<Vector2Int, SpriteRenderer> pair in scorchViews)
                {
                    if (worldGenerator.BurnableStage(pair.Key) > 0)
                    {
                        scorchRemove.Add(pair.Key);
                    }
                }

                for (int i = 0; i < scorchRemove.Count; i++)
                {
                    if (scorchViews[scorchRemove[i]] != null)
                    {
                        Destroy(scorchViews[scorchRemove[i]].gameObject);
                    }

                    scorchViews.Remove(scorchRemove[i]);
                }
            }
        }

        /// <summary>
        /// 플레이어가 이끌지 않는 부족(사람 유닛으로 사는 동안 — 부족을 고르기 전)의 무리 명령을 간단한 규칙으로 채운다:
        /// 사냥감 무리를 아는 부족(본 무리, 무리가 있다고 기억하는 방향)은 사냥 쪽으로, 모르는 부족은 채집 쪽으로 기운다. 터 옮기기·불·개간·살피기는 내리지 않는다.
        /// 같은 BandOrders 구조를 쓴다(CLAUDE.md 3번 원칙 2).
        /// </summary>
        private void FillOtherTribeOrders()
        {
            if (tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.IsPlayerControlled || tribe.IsNumeric || tribe.Dissolved || tribe.Orders == null)
                {
                    continue;
                }

                tribe.Orders.SetHuntLean(KnowsHerd(tribe) ? 1 : -1);
            }
        }

        /// <summary>그 부족이 사냥감 무리를 알고 있는가 — 지금 본 무리가 있거나, 무리가 있다고 기억하는 방향이 있다.</summary>
        private static bool KnowsHerd(Tribe tribe)
        {
            if (tribe.HasHerdSighting)
            {
                return true;
            }

            bool[] known = tribe.HerdKnownInDirection;

            for (int i = 0; known != null && i < known.Length; i++)
            {
                if (known[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 칸에 불을 놓으라고 명령할 수 있는가. 안 되면 화면에 보일 이유를 돌려준다. 불이 어디까지 번질지는 알려 주지 않는다.</summary>
        public bool CanOrderFire(Tribe tribe, Vector2Int target, out string reason)
        {
            reason = null;

            if (tribe == null || worldGenerator == null || jobManager == null || tribe.IsNumeric || !SimulationIds.IsAssigned(tribe.SettlementId))
            {
                reason = "불을 놓을 사람이 없다";
                return false;
            }

            if (!worldGenerator.TryGetTileData(target, out TileData tile) || !tile.IsWalkable || tile.HasBuilding)
            {
                reason = "사람이 설 수 없는 자리다";
                return false;
            }

            if (worldGenerator.BurnableStage(target) <= 0)
            {
                reason = "탈 것이 없는 땅이다";
                return false;
            }

            int maxDistance = behaviorConfig != null ? behaviorConfig.FireMaxDistance : 45;

            if (Mathf.Abs(target.x - tribe.SettlementPosition.x) + Mathf.Abs(target.y - tribe.SettlementPosition.y) > maxDistance)
            {
                reason = "터에서 너무 멀다";
                return false;
            }

            if (!worldGenerator.CanWalkBetween(tribe.SettlementPosition, target))
            {
                reason = "걸어서 닿을 수 없는 곳이다";
                return false;
            }

            return true;
        }

        /// <summary>그 칸에 불을 놓으라고 명령한다 — 불 놓기 작업을 걸어 두면 부족의 한 사람이 간다. 앞서 정한 칸이 있으면 바꾼다.</summary>
        public bool TryOrderFire(Tribe tribe, Vector2Int target, out string reason)
        {
            if (!CanOrderFire(tribe, target, out reason))
            {
                return false;
            }

            CancelFireOrder(tribe);
            Job job = jobManager.CreateJob(JobType.SetFire, target, behaviorConfig != null ? behaviorConfig.FireWorkRequired : 4);
            tribe.Orders.HasFireTarget = true;
            tribe.Orders.FireTarget = target;
            tribe.Orders.FireJobId = job.Id;
            return true;
        }

        /// <summary>
        /// 불 놓기 작업은 가던 사람이 지치거나 밤이 되어 내려놓으면 취소되어 사라진다 — 명령이 남아 있는 동안은 다시 걸어 둔다.
        /// </summary>
        private void KeepFireJobs()
        {
            if (tribeManager == null || jobManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                BandOrders orders = tribes[i].Orders;

                if (orders == null || !orders.HasFireTarget)
                {
                    continue;
                }

                Job job = jobManager.GetJob(orders.FireJobId);

                if (job == null || job.Status == JobStatus.Cancelled)
                {
                    orders.FireJobId = jobManager.CreateJob(JobType.SetFire, orders.FireTarget,
                        behaviorConfig != null ? behaviorConfig.FireWorkRequired : 4).Id;
                }
            }
        }

        // 개간: 부족마다 아직 베지 않은 칸(y * Width + x)과 벤 칸 수
        private readonly Dictionary<int, HashSet<int>> clearRemaining = new Dictionary<int, HashSet<int>>();
        private readonly Dictionary<int, int> clearDone = new Dictionary<int, int>();
        private readonly List<int> clearScratch = new List<int>();

        /// <summary>그 자리를 개간하라고 명령할 수 있는가. 안 되면 화면에 보일 이유를 돌려준다.</summary>
        public bool CanOrderClear(Tribe tribe, Vector2Int target, out string reason)
        {
            reason = null;

            if (tribe == null || worldGenerator == null || jobManager == null || tribe.IsNumeric || !SimulationIds.IsAssigned(tribe.SettlementId))
            {
                reason = "나무를 벨 사람이 없다";
                return false;
            }

            if (!worldGenerator.TryGetTileData(target, out TileData tile) || !tile.IsWalkable)
            {
                reason = "사람이 설 수 없는 자리다";
                return false;
            }

            int maxDistance = behaviorConfig != null ? behaviorConfig.ClearMaxDistance : 30;

            if (Mathf.Abs(target.x - tribe.SettlementPosition.x) + Mathf.Abs(target.y - tribe.SettlementPosition.y) > maxDistance)
            {
                reason = "터에서 너무 멀다";
                return false;
            }

            if (!worldGenerator.CanWalkBetween(tribe.SettlementPosition, target))
            {
                reason = "걸어서 닿을 수 없는 곳이다";
                return false;
            }

            if (CollectWooded(target, null) == 0)
            {
                reason = "벨 나무가 없는 땅이다";
                return false;
            }

            return true;
        }

        /// <summary>그 자리를 개간하라고 명령한다 — 둘레의 덤불·숲에 벌목 작업을 걸어 두면 부족의 사람들이 가서 벤다. 앞서 정한 자리가 있으면 바꾼다.</summary>
        public bool TryOrderClear(Tribe tribe, Vector2Int target, out string reason)
        {
            if (!CanOrderClear(tribe, target, out reason))
            {
                return false;
            }

            CancelClearOrder(tribe);
            HashSet<int> remaining = new HashSet<int>();
            CollectWooded(target, remaining);
            clearRemaining[tribe.Id] = remaining;
            clearDone[tribe.Id] = 0;
            tribe.Orders.HasClearTarget = true;
            tribe.Orders.ClearTarget = target;
            KeepClearJobs();
            return true;
        }

        /// <summary>개간 명령을 거둔다. 이미 벤 칸은 그대로 풀밭이다.</summary>
        public void CancelClearOrder(Tribe tribe)
        {
            if (tribe == null || tribe.Orders == null || !tribe.Orders.HasClearTarget)
            {
                return;
            }

            FinishClearing(tribe, false);
        }

        /// <summary>그 자리 둘레(BehaviorConfig.ClearRadius)에서 사람이 설 수 있는 덤불·숲 칸을 센다(into가 있으면 담는다).</summary>
        private int CollectWooded(Vector2Int center, HashSet<int> into)
        {
            int radius = behaviorConfig != null ? behaviorConfig.ClearRadius : 4;
            int count = 0;

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    Vector2Int tile = new Vector2Int(x, y);

                    if (worldGenerator.BurnableStage(tile) < RegionVegetation.StageShrub
                        || !worldGenerator.TryGetTileData(tile, out TileData data) || !data.IsWalkable || data.HasBuilding)
                    {
                        continue;
                    }

                    count++;
                    into?.Add(y * worldGenerator.Width + x);
                }
            }

            return count;
        }

        /// <summary>
        /// 개간 명령이 있는 동안: 벤 칸을 흔적 기록에 적고, 아직 베지 않은 칸에 벌목 작업을 몇 개씩 걸어 둔다.
        /// 다 베면 명령이 꺼지고 기록창에 한 줄 남는다.
        /// </summary>
        private void KeepClearJobs()
        {
            if (tribeManager == null || jobManager == null || worldGenerator == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.Orders == null || !tribe.Orders.HasClearTarget)
                {
                    continue;
                }

                if (!clearRemaining.TryGetValue(tribe.Id, out HashSet<int> remaining))
                {
                    tribe.Orders.HasClearTarget = false; // 불러온 판처럼 목록이 없으면 명령을 내려놓는다
                    continue;
                }

                // 벤 칸(덤불·숲이 아니게 된 칸)을 적는다
                clearScratch.Clear();

                foreach (int index in remaining)
                {
                    Vector2Int tile = new Vector2Int(index % worldGenerator.Width, index / worldGenerator.Width);

                    if (worldGenerator.BurnableStage(tile) < RegionVegetation.StageShrub)
                    {
                        clearScratch.Add(index);

                        if (EnsureTrace())
                        {
                            trace.AddClearedTile(tile);
                        }
                    }
                }

                for (int k = 0; k < clearScratch.Count; k++)
                {
                    remaining.Remove(clearScratch[k]);
                }

                clearDone[tribe.Id] = clearDone[tribe.Id] + clearScratch.Count;

                if (remaining.Count == 0)
                {
                    FinishClearing(tribe, true);
                    continue;
                }

                // 열려 있는 벌목 작업이 모자라면 가까운 칸부터 더 걸어 둔다
                int open = 0;
                int wanted = behaviorConfig != null ? behaviorConfig.ClearOpenJobs : 3;
                clearScratch.Clear();

                foreach (int index in remaining)
                {
                    Vector2Int tile = new Vector2Int(index % worldGenerator.Width, index / worldGenerator.Width);

                    if (worldGenerator.TryGetTileData(tile, out TileData data) && data.HasReservedJob)
                    {
                        open++;
                    }
                    else
                    {
                        clearScratch.Add(index);
                    }
                }

                Vector2Int origin = tribe.SettlementPosition;
                clearScratch.Sort((a, b) =>
                    (Mathf.Abs(a % worldGenerator.Width - origin.x) + Mathf.Abs(a / worldGenerator.Width - origin.y))
                    .CompareTo(Mathf.Abs(b % worldGenerator.Width - origin.x) + Mathf.Abs(b / worldGenerator.Width - origin.y)));

                for (int k = 0; k < clearScratch.Count && open < wanted; k++)
                {
                    Vector2Int tile = new Vector2Int(clearScratch[k] % worldGenerator.Width, clearScratch[k] / worldGenerator.Width);

                    if (!worldGenerator.TryGetTileData(tile, out TileData data) || !data.HasWood)
                    {
                        continue; // 나무 양이 없는 덤불 칸은 벌목 작업으로 벨 수 없다 — 다른 칸부터
                    }

                    Job job = jobManager.CreateJob(JobType.ChopWood, tile, behaviorConfig != null ? behaviorConfig.ClearWorkRequired : 3);
                    data.ReserveJob(job.Id);
                    open++;
                }

                // 남은 칸에 벨 나무가 하나도 없으면(나무 양 없는 덤불뿐) 여기서 끝낸다
                if (open == 0)
                {
                    FinishClearing(tribe, true);
                }
            }
        }

        private void FinishClearing(Tribe tribe, bool completed)
        {
            int done = clearDone.TryGetValue(tribe.Id, out int value) ? value : 0;
            Vector2Int target = tribe.Orders.ClearTarget;
            tribe.Orders.HasClearTarget = false;
            clearRemaining.Remove(tribe.Id);
            clearDone.Remove(tribe.Id);

            if (done <= 0)
            {
                return;
            }

            int today = clock != null ? clock.CurrentDay : 1;

            if (EnsureTrace())
            {
                trace.AddClearing(tribe.Id, target, today, done);
            }

            if (completed)
            {
                simulationManager?.RecordEvent(new SimulationEvent(today, SimulationEventType.Scouting,
                    $"{KoreanText.EunNeun(tribe.Name)} 숲을 베어 풀밭을 열었다.", tribeId: tribe.Id, position: target));
            }
        }

        /// <summary>불 놓기 명령을 거둔다(아직 불을 놓지 않았을 때).</summary>
        public void CancelFireOrder(Tribe tribe)
        {
            if (tribe == null || tribe.Orders == null || !tribe.Orders.HasFireTarget)
            {
                return;
            }

            if (jobManager != null)
            {
                IReadOnlyList<Job> jobs = jobManager.Jobs;

                for (int i = 0; i < jobs.Count; i++)
                {
                    if (jobs[i].Id == tribe.Orders.FireJobId && jobs[i].Status != JobStatus.Complete)
                    {
                        jobs[i].Status = JobStatus.Cancelled;
                    }
                }
            }

            tribe.Orders.HasFireTarget = false;
            tribe.Orders.FireJobId = -1;
        }

        /// <summary>사람이 명령받은 칸에 불을 놓았다 — 그 칸부터 불이 번지기 시작한다.</summary>
        private void HandleFireLit(Human human, Vector2Int tile)
        {
            Tribe tribe = tribeManager != null && human != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;

            if (tribe != null && tribe.Orders != null && tribe.Orders.HasFireTarget && tribe.Orders.FireTarget == tile)
            {
                tribe.Orders.HasFireTarget = false;
                tribe.Orders.FireJobId = -1;
            }

            if (worldGenerator == null || fireFront.Count > 0 || worldGenerator.BurnableStage(tile) <= 0)
            {
                return; // 이미 다른 불이 번지는 중이거나, 그사이 탈 것이 없어졌다
            }

            int today = clock != null ? clock.CurrentDay : 1;
            fireRandom = new System.Random(today * 7919 + tile.x * 31 + tile.y);
            fireSeen.Clear();
            fireSeen.Add(tile);
            fireFront.Add(tile);
            fireBurned = 0;
            fireTribeId = tribe != null ? tribe.Id : SimulationIds.None;
            fireOrigin = tile;
            fireTimer = 0f;

            simulationManager?.RecordEvent(new SimulationEvent(today, SimulationEventType.Scouting,
                $"{KoreanText.IGa(human.Name)} 들에 불을 놓았다.", tribeId: fireTribeId, position: tile));
        }

        /// <summary>불이 한 겹 번진다: 앞쪽 칸들이 타고, 그 이웃 가운데 탈 수 있는 칸에 확률로 옮겨붙는다.</summary>
        private void StepFire()
        {
            int season = clock != null ? (int)clock.CurrentSeason : 1;
            int maxTiles = behaviorConfig != null ? behaviorConfig.FireMaxTiles : 220;
            fireNext.Clear();

            for (int i = 0; i < fireFront.Count; i++)
            {
                Vector2Int tile = fireFront[i];

                if (!worldGenerator.BurnVegetation(tile))
                {
                    continue;
                }

                fireBurned++;
                ShowScorch(tile, scorchColor);

                if (EnsureTrace())
                {
                    trace.AddBurnedTile(tile);
                }

                for (int n = 0; n < Neighbors.Length; n++)
                {
                    Vector2Int next = tile + Neighbors[n];

                    if (fireSeen.Contains(next) || fireBurned + fireNext.Count >= maxTiles)
                    {
                        continue;
                    }

                    int stage = worldGenerator.BurnableStage(next);

                    if (stage <= 0 || (worldGenerator.TryGetTileData(next, out TileData data) && data.HasBuilding))
                    {
                        continue;
                    }

                    fireSeen.Add(next); // 한 번 비켜 간 칸은 이 불에 다시 붙지 않는다
                    float chance = behaviorConfig != null ? behaviorConfig.GetFireSpreadChance(stage, season) : 0.5f;

                    if (fireRandom.NextDouble() < chance)
                    {
                        fireNext.Add(next);
                        ShowScorch(next, flameColor);
                    }
                }
            }

            fireFront.Clear();
            fireFront.AddRange(fireNext);

            if (fireFront.Count == 0)
            {
                int today = clock != null ? clock.CurrentDay : 1;

                if (EnsureTrace())
                {
                    trace.AddBurn(fireTribeId, fireOrigin, today, fireBurned);
                }

                simulationManager?.RecordEvent(new SimulationEvent(today, SimulationEventType.Scouting,
                    "불이 번지다 멎었다. 탄 자리가 검게 남았다.", tribeId: fireTribeId, position: fireOrigin));
            }
        }

        /// <summary>
        /// 흔적 기록을 땅에 남긴다(시대 전환이 건너뛴 해의 끝에 부른다).
        /// - 사람이 많이 다닌 칸: 나무·덤불이 서지 않은 길로 남는다(칸마다 길 표시).
        /// - 불 놓은 자리: 후손이 풀밭으로 두어 숲으로 돌아가지 않았다.
        /// 길로 남긴 칸 수를 돌려준다. 목록이나 점수로 보여 주지 않는다 — 지도에만 남는다.
        /// </summary>
        public int ApplyTracesToLand(int minFootfalls, float shareOfMax, int maxTiles)
        {
            if (!EnsureTrace() || worldGenerator == null)
            {
                return 0;
            }

            // 탄 자리 표시는 지운다(풀이 돌아온 지 오래다)
            foreach (KeyValuePair<Vector2Int, SpriteRenderer> pair in scorchViews)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value.gameObject);
                }
            }

            scorchViews.Clear();

            foreach (int index in trace.BurnedTiles)
            {
                worldGenerator.CutVegetation(new Vector2Int(index % trace.Width, index / trace.Width));
            }

            // 개간한 자리도 후손이 풀밭으로 두었다
            foreach (int index in trace.ClearedTiles)
            {
                worldGenerator.CutVegetation(new Vector2Int(index % trace.Width, index / trace.Width));
            }

            int max = 0;

            for (int i = 0; i < trace.Footfalls.Length; i++)
            {
                max = Mathf.Max(max, trace.Footfalls[i]);
            }

            int threshold = Mathf.Max(minFootfalls, Mathf.CeilToInt(max * shareOfMax));
            List<KeyValuePair<int, int>> walked = new List<KeyValuePair<int, int>>();

            for (int i = 0; i < trace.Footfalls.Length; i++)
            {
                if (trace.Footfalls[i] >= threshold)
                {
                    walked.Add(new KeyValuePair<int, int>(trace.Footfalls[i], i));
                }
            }

            walked.Sort((a, b) => b.Key.CompareTo(a.Key));
            int paths = 0;

            for (int i = 0; i < walked.Count && paths < maxTiles; i++)
            {
                Vector2Int tile = new Vector2Int(walked[i].Value % trace.Width, walked[i].Value / trace.Width);

                if (!worldGenerator.TryGetTileData(tile, out TileData data) || !data.IsWalkable || data.HasBuilding)
                {
                    continue;
                }

                worldGenerator.CutVegetation(tile);
                ShowMark(pathViews, tile, pathColor, "Path_");
                paths++;
            }

            return paths;
        }

        /// <summary>지도에 보이는 길 칸의 수.</summary>
        public int PathTileCount => pathViews.Count;

        /// <summary>지도에 보이는 길 칸(떠난 땅의 기록에 남긴다).</summary>
        public IEnumerable<Vector2Int> PathTiles => pathViews.Keys;

        /// <summary>
        /// 떠났다 돌아온 땅의 흔적 기록을 잇는다(새로 쌓던 기록은 버린다 — 돌아온 직후라 거의 없다).
        /// 길로 남았던 칸은 다시 길로 보이고, 아직 맨땅인 탄 자리는 다시 검게 보인다.
        /// </summary>
        public void RestoreTrace(TraceLog restored, IEnumerable<Vector2Int> paths)
        {
            if (restored == null || worldGenerator == null || restored.Width != worldGenerator.Width || restored.Height != worldGenerator.Height)
            {
                return;
            }

            trace = restored;
            lastTiles.Clear();
            trace.CloseAllSites(clock != null ? clock.CurrentDay : 1); // 이어 가는 터는 오늘부터 새 기록으로 연다
            NoteSettlements();

            if (paths != null)
            {
                foreach (Vector2Int tile in paths)
                {
                    if (worldGenerator.TryGetTileData(tile, out TileData data) && data.IsWalkable && !data.HasBuilding)
                    {
                        worldGenerator.CutVegetation(tile); // 지나간 해 동안 덤불이 섰어도 길은 사람이 다니며 다시 연다
                        ShowMark(pathViews, tile, pathColor, "Path_");
                    }
                }
            }

            RegionSimulation region = worldGenerator.Region;

            if (region != null)
            {
                foreach (int index in trace.BurnedTiles)
                {
                    if (region.Vegetation.Stage[index] == RegionVegetation.StageBare && region.Vegetation.Cause[index] == RegionVegetationCause.Human)
                    {
                        ShowScorch(new Vector2Int(index % trace.Width, index / trace.Width), scorchColor);
                    }
                }
            }
        }

        private readonly Dictionary<Vector2Int, SpriteRenderer> pathViews = new Dictionary<Vector2Int, SpriteRenderer>();

        private void ShowScorch(Vector2Int tile, Color color)
        {
            ShowMark(scorchViews, tile, color, "Scorch_");
        }

        private void ShowMark(Dictionary<Vector2Int, SpriteRenderer> views, Vector2Int tile, Color color, string prefix)
        {
            if (!views.TryGetValue(tile, out SpriteRenderer view) || view == null)
            {
                if (scorchSprite == null)
                {
                    scorchSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                }

                GameObject go = new GameObject(prefix + tile.x + "_" + tile.y);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f, 0f);
                view = go.AddComponent<SpriteRenderer>();
                view.sprite = scorchSprite;
                view.sortingOrder = scorchSortingOrder;
                views[tile] = view;
            }

            view.color = color;
        }

        /// <summary>사람 유닛으로 사는 부족의 정착지 자리를 흔적 기록에 적는다(자리가 바뀌었으면 앞 기록이 닫힌다).</summary>
        private void NoteSettlements()
        {
            if (tribeManager == null)
            {
                return;
            }

            int today = clock != null ? clock.CurrentDay : 1;
            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.IsNumeric || tribe.Dissolved || !SimulationIds.IsAssigned(tribe.SettlementId))
                {
                    trace.CloseSite(tribe.Id, today);
                }
                else
                {
                    trace.NoteSettlement(tribe.Id, tribe.SettlementPosition, today);
                }
            }
        }

        /// <summary>그 칸으로 터를 옮길 수 있는가. 안 되면 화면에 보일 이유를 돌려준다. 땅이 좋은지는 판정하지 않는다 — 플레이어가 지도를 읽고 정한다.</summary>
        public bool CanMoveSettlement(Tribe tribe, Vector2Int target, out string reason)
        {
            reason = null;

            if (tribe == null || worldGenerator == null || settlementManager == null || tribe.IsNumeric
                || !SimulationIds.IsAssigned(tribe.SettlementId) || settlementManager.GetSettlement(tribe.SettlementId) == null)
            {
                reason = "옮길 터가 없다";
                return false;
            }

            if (!worldGenerator.TryGetTileData(target, out TileData tile))
            {
                reason = "지도 밖이다";
                return false;
            }

            if (!tile.IsWalkable || !worldGenerator.IsDryGround(target))
            {
                reason = "물이나 산, 젖은 땅에는 터를 잡을 수 없다";
                return false;
            }

            if (tile.HasBuilding || tile.HasOwner)
            {
                reason = "이미 무언가 서 있는 자리다";
                return false;
            }

            int minDistance = behaviorConfig != null ? behaviorConfig.MoveMinDistance : 6;

            if (Mathf.Abs(target.x - tribe.SettlementPosition.x) + Mathf.Abs(target.y - tribe.SettlementPosition.y) < minDistance)
            {
                reason = "지금 터와 너무 가깝다";
                return false;
            }

            if (!worldGenerator.CanWalkBetween(tribe.SettlementPosition, target))
            {
                reason = "걸어서 닿을 수 없는 곳이다";
                return false;
            }

            return true;
        }

        /// <summary>
        /// 터를 옮긴다. 옛 터의 다 지은 건물은 버려진 채 남고(짓던 것은 사라진다), 창고의 것은 사람 수 × 들 수 있는 양까지만 가져간다.
        /// 정찰로 알던 무리의 방향은 새 터 기준으로 다시 살핀다.
        /// </summary>
        public bool TryMoveSettlement(Tribe tribe, Vector2Int target, out string reason)
        {
            if (!CanMoveSettlement(tribe, target, out reason))
            {
                return false;
            }

            Settlement settlement = settlementManager.GetSettlement(tribe.SettlementId);
            Vector2Int from = settlement.Position;
            int today = clock != null ? clock.CurrentDay : 1;

            if (worldGenerator.TryGetTileData(from, out TileData oldTile) && oldTile.OwnerTribeId == tribe.Id)
            {
                oldTile.OwnerTribeId = SimulationIds.None;
            }

            int abandoned = buildingManager != null ? buildingManager.AbandonBuildingsOfTribe(tribe.Id, worldGenerator) : 0;
            int left = LeaveWhatCannotBeCarried(tribe);

            settlement.Position = target;
            tribeManager.AttachSettlement(tribe, settlement);

            if (worldGenerator.TryGetTileData(target, out TileData newTile))
            {
                newTile.OwnerTribeId = tribe.Id;
            }

            // 정찰 기억은 옛 터 기준의 방향이라 지운다
            tribe.HasHerdSighting = false;
            tribe.ScoutDirectionIndex = -1;
            Array.Clear(tribe.ScoutReach, 0, tribe.ScoutReach.Length);
            Array.Clear(tribe.HerdKnownInDirection, 0, tribe.HerdKnownInDirection.Length);

            if (EnsureTrace())
            {
                trace.NoteSettlement(tribe.Id, target, today);
            }

            if (simulationManager != null)
            {
                string leftText = abandoned > 0 || left > 0
                    ? $" 지은 것 {abandoned}채와 들지 못한 것 {left}을 두고 갔다."
                    : string.Empty;
                simulationManager.RecordEvent(new SimulationEvent(today, SimulationEventType.SettlementFounded,
                    $"{KoreanText.IGa(tribe.Name)} 옛 터를 떠나 새 터에 불을 피웠다.{leftText}",
                    tribeId: tribe.Id, position: target));
            }

            SettlementMoved?.Invoke(tribe, from, target);
            return true;
        }

        /// <summary>들고 갈 수 있는 양(사람 수 × BehaviorConfig.MoveCarryPerPerson)을 넘는 것을 두고 간다. 먹을 것부터 챙긴다. 두고 간 양을 돌려준다.</summary>
        private int LeaveWhatCannotBeCarried(Tribe tribe)
        {
            int people = 0;

            if (humanManager != null)
            {
                IReadOnlyList<Human> humans = humanManager.Humans;

                for (int i = 0; i < humans.Count; i++)
                {
                    if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                    {
                        people++;
                    }
                }
            }

            int capacity = people * (behaviorConfig != null ? behaviorConfig.MoveCarryPerPerson : 30);
            int before = tribe.StoredFood + tribe.StoredMeat + tribe.StoredGrain + tribe.StoredWood + tribe.StoredStone + tribe.StoredOre;

            tribe.StoredGrain = Take(tribe.StoredGrain, ref capacity);
            tribe.StoredFood = Take(tribe.StoredFood, ref capacity);
            tribe.StoredMeat = Take(tribe.StoredMeat, ref capacity);
            tribe.StoredWood = Take(tribe.StoredWood, ref capacity);
            tribe.StoredStone = Take(tribe.StoredStone, ref capacity);
            tribe.StoredOre = Take(tribe.StoredOre, ref capacity);

            int after = tribe.StoredFood + tribe.StoredMeat + tribe.StoredGrain + tribe.StoredWood + tribe.StoredStone + tribe.StoredOre;
            return before - after;
        }

        private static int Take(int amount, ref int capacity)
        {
            int taken = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, capacity));
            capacity -= taken;
            return taken;
        }
    }
}
