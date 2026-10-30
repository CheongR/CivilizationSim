using System.Collections.Generic;
using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 목표 지점(Human.MoveTarget)까지 물/산을 피해서 A*(AStarPathfinder)로 찾은 경로를
    /// 한 칸씩 따라가는 이동 시스템 (CLAUDE.md 7번, "먼저 직선 이동으로 로직 검증 → 나중에 A*"의
    /// 두 번째 단계로 전환, 2026-10-13).
    ///
    /// 경로는 목적지가 바뀔 때만 다시 계산한다(7번 "경로를 매 Tick 재계산하지 않는다") —
    /// pathTargets에 "이 목적지로 경로를 구했다"를 기록해두고, Human.MoveTarget/배회 목적지가
    /// 그 값과 달라지면 그때만 새로 큐에 넣는다. 경로 계산 요청은 큐에 쌓아 프레임당
    /// maxPathRequestsPerFrame개만 처리한다(7번 "프레임당 경로 요청 처리 수를 제한한다").
    ///
    /// Human.Position(타일 좌표)은 경로의 다음 칸에 도착할 때마다(한 칸씩) 갱신된다.
    /// 이동 중의 부드러운 화면 표시는 TryGetPrecisePosition으로 노출되는
    /// 보간 좌표를 HumanViewManager가 읽어서 처리한다.
    ///
    /// 유휴 배회: Job이 없고 공식 이동(Human.MoveTarget)도 없는 사람에게 일정 주기로
    /// 자기 부족의 배회 구역(Tribe.WanderArea) 안 무작위 타일을 목적지로 준다. 이 배회 목적지는
    /// Human.MoveTarget이 아니라 이 스크립트 안의 별도 딕셔너리(wanderTargets)에만 저장한다 —
    /// JobAssignmentSystem은 Human.HasMoveTarget만 보고 "일 줄 수 있는 사람"을 고르기 때문에,
    /// 배회 중이던 사람도 일이 생기면 그 즉시(다음 Job 틱에) 배회를 멈추고 일하러 가야 한다.
    /// 배회 목적지도 같은 경로 시스템을 타므로 호수 건너편 같은 곳이 뽑혀도 안전하게 돌아간다.
    /// </summary>
    public class HumanMovementSystem : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField, Min(0.1f)] private float tilesPerSecond = 2f;

        [Header("경로 탐색 (CLAUDE.md 7번 — 프레임당 요청 수 제한)")]
        [SerializeField, Min(1)] private int maxPathRequestsPerFrame = 5;

        [Header("유휴 배회 (미확정 밸런스 값 — 여기서 바꾸면 됨)")]
        [Tooltip("Job이 없는 사람이 자유롭게 돌아다니게 할지 여부.")]
        [SerializeField] private bool enableIdleWander = true;
        [SerializeField, Min(0.5f)] private float wanderRetargetInterval = 3f;
        [SerializeField] private int randomSeed = 777;

        private readonly Dictionary<int, Vector2> precisePositions = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, Vector2Int> wanderTargets = new Dictionary<int, Vector2Int>();

        // 경로 탐색 상태 — 전부 humanId로 묶는다.
        private readonly Dictionary<int, List<Vector2Int>> paths = new Dictionary<int, List<Vector2Int>>();
        private readonly Dictionary<int, int> pathIndices = new Dictionary<int, int>();
        private readonly Dictionary<int, Vector2Int> pathTargets = new Dictionary<int, Vector2Int>();
        private readonly Queue<int> pathRequestQueue = new Queue<int>();
        private readonly HashSet<int> queuedForPath = new HashSet<int>();

        private System.Random random;
        private float wanderRetargetTimer;

        private void Awake()
        {
            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            random = new System.Random(randomSeed);
        }

        private void Update()
        {
            if (humanManager == null)
            {
                return;
            }

            if (enableIdleWander)
            {
                UpdateIdleWander();
            }

            MoveHumans();
        }

        /// <summary>
        /// 이동 중인 사람의 보간된(타일 사이) 위치. 이동 중이 아니면 false.
        /// HumanViewManager가 부드러운 표시를 위해 사용한다.
        /// </summary>
        public bool TryGetPrecisePosition(int humanId, out Vector2 position)
        {
            return precisePositions.TryGetValue(humanId, out position);
        }

        private void UpdateIdleWander()
        {
            wanderRetargetTimer -= Time.deltaTime;

            if (wanderRetargetTimer > 0f)
            {
                return;
            }

            wanderRetargetTimer = wanderRetargetInterval;

            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.HasJob || human.HasMoveTarget || human.State != HumanState.Idle || human.Resting)
                {
                    continue; // 일이 있거나 공식 이동 중이면 배회 대상이 아니다
                }

                if (wanderTargets.ContainsKey(human.Id))
                {
                    continue; // 이미 배회 목적지로 이동 중
                }

                Vector2Int target = FindRandomWanderTile(human);

                if (target.x >= 0)
                {
                    wanderTargets[human.Id] = target;
                }
            }
        }

        private Vector2Int FindRandomWanderTile(Human human)
        {
            RectInt? area = GetWanderArea(human);

            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector2Int candidate = area.HasValue
                    ? new Vector2Int(random.Next(area.Value.xMin, area.Value.xMax), random.Next(area.Value.yMin, area.Value.yMax))
                    : new Vector2Int(random.Next(0, worldGenerator.Width), random.Next(0, worldGenerator.Height));

                if (worldGenerator.IsWalkable(candidate))
                {
                    return candidate;
                }
            }

            return new Vector2Int(-1, -1);
        }

        /// <summary>
        /// 부족의 배회 구역을 돌려준다. 아직 구역이 안 잡혔으면(정착 전 등) null을 돌려주고,
        /// 이 경우 FindRandomWanderTile은 맵 전체에서 목적지를 고른다.
        /// </summary>
        private RectInt? GetWanderArea(Human human)
        {
            if (tribeManager == null || !human.HasTribe)
            {
                return null;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);

            if (tribe == null || tribe.WanderArea.width <= 0 || tribe.WanderArea.height <= 0)
            {
                return null;
            }

            return tribe.WanderArea;
        }

        private void MoveHumans()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;
            float step = tilesPerSecond * Time.deltaTime;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                if (human.HasMoveTarget)
                {
                    // 공식 이동(Job 등)이 우선이다 — 배회 목적지가 남아있었다면 버린다.
                    wanderTargets.Remove(human.Id);
                    EnsurePathRequested(human, human.MoveTarget);
                }
                else if (wanderTargets.TryGetValue(human.Id, out Vector2Int wanderTarget))
                {
                    EnsurePathRequested(human, wanderTarget);
                }
                else
                {
                    ClearPathState(human.Id);
                }
            }

            ProcessPathRequests();

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                if (human.HasMoveTarget)
                {
                    StepAlongPath(human, step, isWander: false);
                }
                else if (wanderTargets.ContainsKey(human.Id))
                {
                    StepAlongPath(human, step, isWander: true);
                }
            }
        }

        /// <summary>target으로 가는 경로를 이미 구했거나 요청 중이면 아무것도 안 한다 — 목적지가
        /// 실제로 바뀌었을 때만(또는 처음 목적지가 생겼을 때만) 새로 큐에 넣는다.</summary>
        private void EnsurePathRequested(Human human, Vector2Int target)
        {
            if (pathTargets.TryGetValue(human.Id, out Vector2Int existingTarget) && existingTarget == target)
            {
                return;
            }

            pathTargets[human.Id] = target;
            paths.Remove(human.Id);
            pathIndices.Remove(human.Id);

            if (queuedForPath.Add(human.Id))
            {
                pathRequestQueue.Enqueue(human.Id);
            }
        }

        private void ClearPathState(int humanId)
        {
            paths.Remove(humanId);
            pathIndices.Remove(humanId);
            pathTargets.Remove(humanId);
        }

        /// <summary>대기열에서 프레임당 최대 maxPathRequestsPerFrame명만 A*를 돌린다.</summary>
        private void ProcessPathRequests()
        {
            int processed = 0;

            while (processed < maxPathRequestsPerFrame && pathRequestQueue.Count > 0)
            {
                int humanId = pathRequestQueue.Dequeue();
                queuedForPath.Remove(humanId);
                processed++;

                if (!pathTargets.TryGetValue(humanId, out Vector2Int target))
                {
                    continue; // 그 사이 목적지가 취소됐다
                }

                Human human = humanManager.GetHuman(humanId);

                if (human == null || !human.IsAlive)
                {
                    continue;
                }

                Vector2Int start = Vector2Int.FloorToInt(GetPrecisePosition(human));

                if (AStarPathfinder.TryFindPath(worldGenerator, start, target, out List<Vector2Int> path))
                {
                    paths[humanId] = path;
                    pathIndices[humanId] = 0;
                }
                else
                {
                    // 길이 없다(섬·호수 건너편 등) — 이 목적지를 포기시킨다.
                    ClearPathState(humanId);

                    if (human.HasMoveTarget && human.MoveTarget == target)
                    {
                        human.ClearMoveTarget();
                    }

                    wanderTargets.Remove(humanId);
                }
            }
        }

        private void StepAlongPath(Human human, float step, bool isWander)
        {
            if (!paths.TryGetValue(human.Id, out List<Vector2Int> path) || !pathIndices.TryGetValue(human.Id, out int index))
            {
                return; // 아직 경로 계산 대기 중 — 이번 프레임은 제자리
            }

            if (index >= path.Count)
            {
                return; // 안전장치, 정상적으로는 도착 시점에 이미 정리됨
            }

            Vector2Int waypoint = path[index];
            Vector2 current = GetPrecisePosition(human);
            Vector2 moved = Vector2.MoveTowards(current, waypoint, step);

            if (moved != (Vector2)waypoint)
            {
                precisePositions[human.Id] = moved;
                return;
            }

            human.Position = waypoint;
            index++;

            if (index >= path.Count)
            {
                // 경로의 마지막 칸 = 최종 목적지 도착
                precisePositions.Remove(human.Id);
                ClearPathState(human.Id);

                if (isWander)
                {
                    wanderTargets.Remove(human.Id);
                }
                else
                {
                    human.ClearMoveTarget();
                }

                return;
            }

            pathIndices[human.Id] = index;
            precisePositions[human.Id] = waypoint;
        }

        private Vector2 GetPrecisePosition(Human human)
        {
            if (precisePositions.TryGetValue(human.Id, out Vector2 position))
            {
                return position;
            }

            Vector2 initial = human.Position;
            precisePositions[human.Id] = initial;
            return initial;
        }
    }
}
