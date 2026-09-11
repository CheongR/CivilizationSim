using System.Collections.Generic;
using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 목표 지점(Human.MoveTarget)으로 직선 이동시키는 가장 단순한 이동 시스템.
    /// 장애물(물/산)은 무시한다 — A* 경로탐색은 나중에 도입한다 (CLAUDE.md 7번,
    /// "먼저 직선 이동으로 로직 검증 → 나중에 A*").
    ///
    /// Human.Position(타일 좌표)은 이동 중에는 바뀌지 않고 도착했을 때만 갱신된다.
    /// 이동 중의 부드러운 화면 표시는 TryGetPrecisePosition으로 노출되는
    /// 보간 좌표를 HumanViewManager가 읽어서 처리한다.
    ///
    /// 유휴 배회: Job이 없고 공식 이동(Human.MoveTarget)도 없는 사람에게 일정 주기로
    /// 자기 부족의 배회 구역(Tribe.WanderArea) 안 무작위 타일을 목적지로 준다. 이 배회 목적지는
    /// Human.MoveTarget이 아니라 이 스크립트 안의 별도 딕셔너리(wanderTargets)에만 저장한다 —
    /// JobAssignmentSystem은 Human.HasMoveTarget만 보고 "일 줄 수 있는 사람"을 고르기 때문에,
    /// 배회 중이던 사람도 일이 생기면 그 즉시(다음 Job 틱에) 배회를 멈추고 일하러 가야 한다.
    /// </summary>
    public class HumanMovementSystem : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField, Min(0.1f)] private float tilesPerSecond = 2f;

        [Header("유휴 배회 (미확정 밸런스 값 — 여기서 바꾸면 됨)")]
        [Tooltip("Job이 없는 사람이 자유롭게 돌아다니게 할지 여부.")]
        [SerializeField] private bool enableIdleWander = true;
        [SerializeField, Min(0.5f)] private float wanderRetargetInterval = 3f;
        [SerializeField] private int randomSeed = 777;

        private readonly Dictionary<int, Vector2> precisePositions = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, Vector2Int> wanderTargets = new Dictionary<int, Vector2Int>();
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

                if (!human.IsAlive || human.HasJob || human.HasMoveTarget || human.State != HumanState.Idle)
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
                    StepTowards(human, human.MoveTarget, step, isWander: false);
                }
                else if (wanderTargets.TryGetValue(human.Id, out Vector2Int wanderTarget))
                {
                    StepTowards(human, wanderTarget, step, isWander: true);
                }
            }
        }

        private void StepTowards(Human human, Vector2Int targetTile, float step, bool isWander)
        {
            Vector2 current = GetPrecisePosition(human);
            Vector2 target = targetTile;
            Vector2 moved = Vector2.MoveTowards(current, target, step);

            if (moved == target)
            {
                human.Position = targetTile;
                precisePositions.Remove(human.Id);

                if (isWander)
                {
                    wanderTargets.Remove(human.Id);
                }
                else
                {
                    human.ClearMoveTarget();
                }
            }
            else
            {
                precisePositions[human.Id] = moved;
            }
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
