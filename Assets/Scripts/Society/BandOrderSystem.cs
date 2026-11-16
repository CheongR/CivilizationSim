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
    /// - 흔적 기록(<see cref="Trace"/>): 정착지가 머문 자리와 날, 사람이 다닌 칸을 쌓는다.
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
        [Tooltip("사람이 다닌 칸을 세는 간격(초).")]
        [SerializeField, Min(0.1f)] private float footfallInterval = 0.5f;

        private TraceLog trace;
        private readonly Dictionary<int, Vector2Int> lastTiles = new Dictionary<int, Vector2Int>();
        private float footfallTimer;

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

        private void Update()
        {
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
