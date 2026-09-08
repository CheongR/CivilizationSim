using System.Collections.Generic;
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
    /// debugAssignRandomTargets는 이동 로직 검증을 위한 임시 기능이다.
    /// JobManager가 실제 작업 목적지를 배정하기 시작하면 이 옵션은 꺼야 한다.
    /// </summary>
    public class HumanMovementSystem : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField, Min(0.1f)] private float tilesPerSecond = 2f;

        [Header("Debug / 검증용 (JobAssignmentSystem 연결 후 꺼야 함 — 새로 놓는 컴포넌트는 기본 false)")]
        [SerializeField] private bool debugAssignRandomTargets = false;
        [SerializeField, Min(0.5f)] private float retargetInterval = 3f;
        [SerializeField] private int randomSeed = 777;

        private readonly Dictionary<int, Vector2> precisePositions = new Dictionary<int, Vector2>();
        private System.Random random;
        private float retargetTimer;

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

            random = new System.Random(randomSeed);
        }

        private void Update()
        {
            if (humanManager == null)
            {
                return;
            }

            if (debugAssignRandomTargets)
            {
                UpdateDebugTargets();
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

        private void UpdateDebugTargets()
        {
            retargetTimer -= Time.deltaTime;

            if (retargetTimer > 0f)
            {
                return;
            }

            retargetTimer = retargetInterval;

            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.HasMoveTarget || human.HasJob)
                {
                    continue;
                }

                Vector2Int target = FindRandomWalkableTile();

                if (target.x >= 0)
                {
                    human.SetMoveTarget(target, HumanState.Moving);
                }
            }
        }

        private Vector2Int FindRandomWalkableTile()
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int x = random.Next(0, worldGenerator.Width);
                int y = random.Next(0, worldGenerator.Height);
                Vector2Int candidate = new Vector2Int(x, y);

                if (worldGenerator.IsWalkable(candidate))
                {
                    return candidate;
                }
            }

            return new Vector2Int(-1, -1);
        }

        private void MoveHumans()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;
            float step = tilesPerSecond * Time.deltaTime;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || !human.HasMoveTarget)
                {
                    continue;
                }

                Vector2 current = GetPrecisePosition(human);
                Vector2 target = human.MoveTarget;
                Vector2 moved = Vector2.MoveTowards(current, target, step);

                if (moved == target)
                {
                    human.Position = human.MoveTarget;
                    human.ClearMoveTarget();
                    precisePositions.Remove(human.Id);
                }
                else
                {
                    precisePositions[human.Id] = moved;
                }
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
