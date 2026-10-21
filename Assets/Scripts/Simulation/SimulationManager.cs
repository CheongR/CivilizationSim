using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    public class SimulationManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private FederationManager federationManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private ToolProgressionSystem toolProgressionSystem;
        [SerializeField] private EventQueueManager eventQueueManager;
        [SerializeField] private LeadershipSystem leadershipSystem;
        [SerializeField] private BeliefSystem beliefSystem;

        [Header("v2 M0")]
        [Tooltip("M0 동안 꺼둔다(M0 확정 사항 4번). v1의 '플레이어가 수락/거절하는 모달'이라 v2 원칙(사람에게 직접 명령 금지)과 충돌한다 — M1에서 부족의 숙고 방식으로 다시 만든다.")]
        [SerializeField] private bool enableGrainDiscoveryModal = false;

        [Header("Prototype Start")]
        [SerializeField, Min(0)] private int startingHumans = 5;
        [SerializeField] private int startingHumanSeed = 9911;

        [Header("Config")]
        [SerializeField] private SimulationEventLogConfig eventLogConfig;

        private static readonly Human[] EmptyHumans = new Human[0];
        private static readonly Tribe[] EmptyTribes = new Tribe[0];
        private static readonly Federation[] EmptyFederations = new Federation[0];

        private readonly SimulationEventLog eventLog = new SimulationEventLog();

        public IReadOnlyList<Human> Humans => humanManager != null ? humanManager.Humans : EmptyHumans;
        public IReadOnlyList<Tribe> Tribes => tribeManager != null ? tribeManager.Tribes : EmptyTribes;
        public IReadOnlyList<Federation> Federations => federationManager != null ? federationManager.Federations : EmptyFederations;
        public IReadOnlyList<SimulationEvent> Events => eventLog.Events;
        public int CurrentDay => clock != null ? clock.CurrentDay : 1;
        public int TotalPopulation => humanManager != null ? humanManager.TotalPopulation : 0;

        /// <summary>다른 시스템(꿈·빙의·알아차림·시련)이 구조화 이벤트 로그에 기록할 때 쓴다. 로그는 여기 하나뿐이다.</summary>
        public void RecordEvent(SimulationEvent simulationEvent)
        {
            eventLog.Add(simulationEvent);
        }

        private void Awake()
        {
            ResolveReferences();

            if (eventLogConfig != null)
            {
                eventLog.MaxEntries = eventLogConfig.MaxEntries;
            }
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (tribeManager != null)
            {
                tribeManager.FoodShortageDetected += HandleFoodShortageDetected;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced += HandleToolTierAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (tribeManager != null)
            {
                tribeManager.FoodShortageDetected -= HandleFoodShortageDetected;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced -= HandleToolTierAdvanced;
            }
        }

        /// <summary>
        /// 필수 16 "이벤트 발생기"의 첫 실제 사례 — "야생 곡물 발견". 선택지 둘 다 결과를
        /// 이벤트 로그에 Decision 필드로 남긴다(수락/거절 모두 "발견"은 했으므로 GrainDiscovered).
        /// ⚠ v2: <see cref="enableGrainDiscoveryModal"/>로 M0 동안 꺼져 있다 — 그동안 농경은 해금되지 않는다.
        /// </summary>
        private void HandleFoodShortageDetected(Tribe tribe)
        {
            if (!enableGrainDiscoveryModal || eventQueueManager == null)
            {
                return;
            }

            var choices = new List<CivilizationSim.Core.PendingEventChoice>
            {
                new CivilizationSim.Core.PendingEventChoice("농경을 시작한다", () =>
                {
                    tribe.FarmingUnlocked = true;
                    eventLog.Add(CurrentDay, SimulationEventType.GrainDiscovered, $"{tribe.Name} began farming grain.",
                        tribeId: tribe.Id, decision: "accept");
                }),
                new CivilizationSim.Core.PendingEventChoice("수렵채집을 유지한다", () =>
                {
                    eventLog.Add(CurrentDay, SimulationEventType.GrainDiscovered, $"{tribe.Name} chose to keep foraging instead of farming.",
                        tribeId: tribe.Id, decision: "reject");
                }),
            };

            eventQueueManager.Enqueue(new CivilizationSim.Core.PendingEvent(
                "야생 곡물 발견",
                $"{tribe.Name}의 식량 창고가 바닥났다. 사냥터 근처에서 야생 곡물이 자라는 것을 발견했다 — 땅을 갈아 곡물을 기르기 시작할 것인가?",
                choices));
        }

        private void HandleToolTierAdvanced(Tribe tribe, ToolTier newTier)
        {
            eventLog.Add(CurrentDay, SimulationEventType.ToolTierAdvanced, $"{tribe.Name} advanced to {newTier} tools.",
                tribeId: tribe.Id);
        }

        private void Start()
        {
            EnsureWorldGenerated();
            EnsureStartingHumans();
            EnsurePlayerTribe();
            // 시작 부족에 시작 믿음(작은 부족이 공유하는 몇 가지 생각 정도)을 준다 — 신은 이걸 빌려 개입한다.
            if (beliefSystem != null)
            {
                for (int i = 0; i < Tribes.Count; i++)
                {
                    beliefSystem.InitializeTribe(Tribes[i]);
                }
            }

            // 첫날부터 지도자가 있게 — 사람과 부족이 생긴 직후 재능·신뢰를 정하고 지도자를 세운다.
            leadershipSystem?.EvaluateNow();
            TryFoundSettlements(CurrentDay);
        }

        private void ResolveReferences()
        {
            if (worldGenerator == null)
            {
                worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
            }

            if (humanManager == null)
            {
                humanManager = UnityEngine.Object.FindAnyObjectByType<HumanManager>();
            }

            if (settlementManager == null)
            {
                settlementManager = UnityEngine.Object.FindAnyObjectByType<SettlementManager>();
            }

            if (tribeManager == null)
            {
                tribeManager = UnityEngine.Object.FindAnyObjectByType<TribeManager>();
            }

            if (federationManager == null)
            {
                federationManager = UnityEngine.Object.FindAnyObjectByType<FederationManager>();
            }

            if (toolProgressionSystem == null)
            {
                toolProgressionSystem = UnityEngine.Object.FindAnyObjectByType<ToolProgressionSystem>();
            }

            if (eventQueueManager == null)
            {
                eventQueueManager = UnityEngine.Object.FindAnyObjectByType<EventQueueManager>();
            }

            if (clock == null)
            {
                clock = UnityEngine.Object.FindAnyObjectByType<SimulationClock>();
            }

            if (leadershipSystem == null)
            {
                leadershipSystem = UnityEngine.Object.FindAnyObjectByType<LeadershipSystem>();
            }

            if (beliefSystem == null)
            {
                beliefSystem = UnityEngine.Object.FindAnyObjectByType<BeliefSystem>();
            }
        }

        private void EnsureWorldGenerated()
        {
            if (worldGenerator != null && !worldGenerator.HasGeneratedWorld)
            {
                worldGenerator.Generate();
            }
        }

        private void EnsureStartingHumans()
        {
            if (humanManager == null || humanManager.Humans.Count > 0)
            {
                return;
            }

            List<Human> spawnedHumans = humanManager.SpawnRandomHumans(worldGenerator, startingHumans, startingHumanSeed);

            if (spawnedHumans.Count > 0)
            {
                eventLog.Add(CurrentDay, SimulationEventType.Generic, $"Created {spawnedHumans.Count} humans.",
                    changes: new[] { new SimulationEventChange("Population", spawnedHumans.Count) });
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (tribeManager != null)
            {
                tribeManager.TickTribeNeeds();
            }

            TryFoundSettlements(day);
        }

        /// <summary>
        /// 게임 시작 시 시작 유닛들을 담을 플레이어 부족을 만든다.
        /// 5번 "확정된 설계 결정": 부족(게임 시작부터 존재) → 유닛 소속 → 정착지 건설.
        /// 정착지가 없어도 부족은 이미 존재한다 — 정착지는 <see cref="TryFoundSettlements"/>에서
        /// 나중에 조건이 맞으면 붙는다.
        /// </summary>
        private void EnsurePlayerTribe()
        {
            if (tribeManager == null || humanManager == null || tribeManager.Tribes.Count > 0)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            if (humans.Count == 0)
            {
                return;
            }

            Tribe playerTribe = tribeManager.CreateTribe(isPlayerControlled: true);
            // 플레이어 부족은 플레이어 신을 섬긴다(5번 "섬기는 대상"). 섬긴다고 믿는 건 아니다 —
            // 개인의 믿음(Human.Belief)은 0에서 시작하고, 사람들은 아직 신을 모른다.
            playerTribe.WorshipTargetId = GodManager.PlayerGodId;

            for (int i = 0; i < humans.Count; i++)
            {
                tribeManager.AssignHumanToTribe(playerTribe, humans[i]);
            }

            eventLog.Add(CurrentDay, SimulationEventType.TribeFormed, $"{playerTribe.Name} formed with {playerTribe.Population} members.",
                tribeId: playerTribe.Id,
                changes: new[] { new SimulationEventChange("Population", playerTribe.Population) });
        }

        /// <summary>
        /// 아직 정착지가 없는 부족마다, 그 부족원 중 한 명의 위치를 기준으로
        /// 정착지를 세울 수 있는지 검사한다. 정착지가 부족을 만드는 게 아니라
        /// 이미 있는 부족에 정착지가 붙는 방향이다 (5번 참고).
        /// </summary>
        private void TryFoundSettlements(int day)
        {
            if (worldGenerator == null || humanManager == null || settlementManager == null || tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (SimulationIds.IsAssigned(tribe.SettlementId))
                {
                    continue; // 이미 정착지가 있다
                }

                Vector2Int? candidatePosition = FindFirstMemberPosition(tribe, humans);

                if (candidatePosition == null)
                {
                    continue;
                }

                if (!settlementManager.CanFoundSettlement(tribe, candidatePosition.Value, humans, worldGenerator, out List<Human> founders))
                {
                    continue;
                }

                string settlementName = $"Settlement {settlementManager.Settlements.Count + 1}";
                Settlement settlement = settlementManager.CreateSettlement(candidatePosition.Value, settlementName, founders);
                tribeManager.AttachSettlement(tribe, settlement);

                if (worldGenerator.TryGetTileData(settlement.Position, out TileData tile))
                {
                    tile.OwnerTribeId = tribe.Id;
                }

                eventLog.Add(day, SimulationEventType.SettlementFounded, $"{tribe.Name} founded {settlement.Name}.",
                    tribeId: tribe.Id);
            }
        }

        private static Vector2Int? FindFirstMemberPosition(Tribe tribe, IReadOnlyList<Human> humans)
        {
            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id)
                {
                    return human.Position;
                }
            }

            return null;
        }
    }
}
