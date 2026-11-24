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
        // FederationManager는 휴면(CLAUDE.md 4번 제외) — 참조하지 않는다. 복수 정착지(구현 계획 6단계) 때 재사용 여부를 판단한다.
        [SerializeField] private SimulationClock clock;
        [SerializeField] private ToolProgressionSystem toolProgressionSystem;
        [SerializeField] private EventQueueManager eventQueueManager;
        [SerializeField] private LeadershipSystem leadershipSystem;
        [SerializeField] private BeliefSystem beliefSystem;

        [Header("Prototype Start")]
        [SerializeField, Min(0)] private int startingHumans = 5;
        [SerializeField] private int startingHumanSeed = 9911;

        [Header("Config")]
        [SerializeField] private SimulationEventLogConfig eventLogConfig;

        private static readonly Human[] EmptyHumans = new Human[0];
        private static readonly Tribe[] EmptyTribes = new Tribe[0];

        private readonly SimulationEventLog eventLog = new SimulationEventLog();
        private readonly OutcomeLog outcomeLog = new OutcomeLog();
        private readonly List<DeadRecord> deadRecords = new List<DeadRecord>();
        private readonly HashSet<int> deadIds = new HashSet<int>();

        /// <summary>죽은 사람의 기록(N8). 게임 내내 남는다.</summary>
        public IReadOnlyList<DeadRecord> DeadRecords => deadRecords;

        /// <summary>1층 사건 기록(Outcome·Clue) — 1층이 넣고 2층이 구독한다(3계층 개발 세부내역 N11). 연대기 로그(Events)와 따로다.</summary>
        public OutcomeLog Outcomes => outcomeLog;

        /// <summary>지금 지형 지도의 지역 코어(물·토양·식생). WorldGenerator에 RegionCoreConfig가 없으면 null.</summary>
        public RegionSimulation Region => worldGenerator != null ? worldGenerator.Region : null;

        // 지역 코어를 마지막으로 돌린 게임 해. 해가 바뀌면 한 해를 돌린다.
        private int lastRegionYear = 1;

        public IReadOnlyList<Human> Humans => humanManager != null ? humanManager.Humans : EmptyHumans;
        public IReadOnlyList<Tribe> Tribes => tribeManager != null ? tribeManager.Tribes : EmptyTribes;
        public IReadOnlyList<SimulationEvent> Events => eventLog.Events;
        /// <summary>연대기용 큰 사건 — 일반 로그 상한에 밀려나지 않는다(SimulationEventLog.Chronicle).</summary>
        public IReadOnlyList<SimulationEvent> Chronicle => eventLog.Chronicle;

        /// <summary>기록이 추가될 때마다 — 플레이어 기록창(EventFeedUI)이 받는다. 이 매니저를 거치지 않고 로그에 직접 쓴 것도 포함.</summary>
        public event System.Action<SimulationEvent> EventRecorded
        {
            add => eventLog.Added += value;
            remove => eventLog.Added -= value;
        }
        public int CurrentDay => clock != null ? clock.CurrentDay : 1;
        public int TotalPopulation => humanManager != null ? humanManager.TotalPopulation : 0;

        /// <summary>다른 시스템(꿈·빙의·알아차림·시련)이 구조화 이벤트 로그에 기록할 때 쓴다. 로그는 여기 하나뿐이다.</summary>
        public void RecordEvent(SimulationEvent simulationEvent)
        {
            eventLog.Add(simulationEvent);
        }

        /// <summary>
        /// Outcome 하나를 기록한다(N11). 일이 일어난 자리(at) 둘레의 같은 부족 사람을 목격자로 채우고, 날짜·시각을 넣는다.
        /// 겪은 사람(Involved)은 호출하는 쪽이 먼저 넣는다 — 목격자에서 빠진다.
        /// </summary>
        public void RecordOutcome(Outcome outcome, Vector2Int at)
        {
            if (outcome == null)
            {
                return;
            }

            outcome.Day = CurrentDay;
            outcome.Time = Time.time;

            IReadOnlyList<Human> humans = Humans;
            int radius = eventLogConfig != null ? eventLogConfig.OutcomeWitnessRadius : 0;

            for (int i = 0; i < humans.Count; i++)
            {
                Human other = humans[i];

                if (other.IsAlive && other.TribeId == outcome.TribeId && !outcome.Involved.Contains(other.Id)
                    && Vector2Int.Distance(other.Position, at) <= radius)
                {
                    outcome.Witnesses.Add(other.Id);
                }
            }

            outcomeLog.FillClues(outcome);
            outcomeLog.Record(outcome);
        }

        /// <summary>
        /// 죽은 사람을 기록에 남긴다(N8). 부모·배우자·자녀의 id를 함께 적고, 살아 있는 짝의 연결을 끊는다. 같은 사람은 한 번만 적는다.
        /// </summary>
        public event System.Action<DeadRecord> DeathRegistered;

        public void RegisterDeath(Human human, DeathCause cause)
        {
            if (human == null || !deadIds.Add(human.Id))
            {
                return;
            }

            DeadRecord record = new DeadRecord
            {
                HumanId = human.Id,
                Name = human.Name,
                TribeId = human.TribeId,
                ClanId = human.ClanId,
                Day = CurrentDay,
                Position = human.Position,
                Cause = cause,
                MotherId = human.MotherId,
                FatherId = human.FatherId,
                SpouseId = human.SpouseId,
            };

            IReadOnlyList<Human> humans = Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human other = humans[i];

                if (other.MotherId == human.Id || other.FatherId == human.Id)
                {
                    record.ChildIds.Add(other.Id);
                }

                if (other.SpouseId == human.Id)
                {
                    other.SpouseId = SimulationIds.None;
                }
            }

            human.SpouseId = SimulationIds.None;
            deadRecords.Add(record);
            DeathRegistered?.Invoke(record);
        }

        /// <summary>사람 하나의 죽음을 기록하고 Outcome으로 남긴다. sentence는 "굶주림을 이기지 못했다." 처럼 문장 뒷부분이다.</summary>
        public void RecordDeathOutcome(Human human, OutcomeDomain domain, DeathCause cause, string sentence)
        {
            if (human == null)
            {
                return;
            }

            RegisterDeath(human, cause);

            Outcome outcome = new Outcome
            {
                Domain = domain,
                Good = false,
                Stakes = eventLogConfig != null ? eventLogConfig.DeathStakes : 1f,
                TribeId = human.TribeId,
                Summary = $"{CurrentDay}일째, {KoreanText.EunNeun(human.Name)} {sentence}",
            };
            outcome.Involved.Add(human.Id);
            RecordOutcome(outcome, human.Position);
        }

        private void Awake()
        {
            ResolveReferences();

            if (eventLogConfig != null)
            {
                eventLog.MaxEntries = eventLogConfig.MaxEntries;
                outcomeLog.MaxEntries = eventLogConfig.MaxEntries;
                outcomeLog.LogToConsole = eventLogConfig.LogOutcomesToConsole;
                outcomeLog.ClueWindowSeconds = eventLogConfig.OutcomeClueWindowSeconds;
            }
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
                clock.SeasonChanged += HandleSeasonChanged;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced += HandleToolTierAdvanced;
            }

            if (tribeManager != null)
            {
                tribeManager.StarvedToDeath += HandleStarvedToDeath;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
                clock.SeasonChanged -= HandleSeasonChanged;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced -= HandleToolTierAdvanced;
            }

            if (tribeManager != null)
            {
                tribeManager.StarvedToDeath -= HandleStarvedToDeath;
            }
        }

        private void HandleStarvedToDeath(Tribe tribe, Human human)
        {
            eventLog.Add(new SimulationEvent(CurrentDay, SimulationEventType.Starved, $"{KoreanText.EunNeun(human.Name)} 굶주림을 이기지 못했다.",
                tribeId: tribe.Id, humanId: human.Id, position: human.Position,
                changes: new[] { new SimulationEventChange("Population", -1) }));
            RecordDeathOutcome(human, OutcomeDomain.Health, DeathCause.Starvation, "굶주림을 이기지 못했다.");
        }

        private void HandleSeasonChanged(Season season)
        {
            eventLog.Add(CurrentDay, SimulationEventType.SeasonChanged, SeasonText.ArrivalLine(season));
        }

        private void HandleToolTierAdvanced(Tribe tribe, ToolTier newTier)
        {
            eventLog.Add(CurrentDay, SimulationEventType.ToolTierAdvanced, $"{KoreanText.EunNeun(tribe.Name)} 처음으로 {ToolTierText.Name(newTier)} 도구를 만들었다.",
                tribeId: tribe.Id);
        }

        private void Start()
        {
            EnsureWorldGenerated();

            // 부족 고르기(M0ScenarioConfig): 한 지역에 부족 여럿을 만들고, 플레이어 부족은 TribeSelectionSystem에서 플레이어가 고른다.
            // 설정이 없으면 예전처럼 한 부족을 플레이어 부족으로 시작한다.
            if (!EnsureCandidateTribes())
            {
                EnsureStartingHumans();
                EnsurePlayerTribe();
            }

            // 시작 부족에 시작 믿음(작은 부족이 공유하는 몇 가지 생각 정도)을 준다 — 플레이어는 이걸 빌려 개입한다.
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
            StepRegionIfYearChanged();
        }

        /// <summary>시대 전환이 건너뛴 해는 EraTransition이 이미 계산했다 — 그 해들을 다시 돌리지 않게 맞춘다.</summary>
        public void SyncRegionYear()
        {
            if (clock != null)
            {
                lastRegionYear = clock.Year;
            }
        }

        /// <summary>게임의 해가 바뀌면 지역 코어를 한 해 돌린다(강수 → 물 수지 → 식생). 바뀐 식생은 WorldGenerator가 타일에 반영한다.</summary>
        private void StepRegionIfYearChanged()
        {
            if (clock == null || worldGenerator == null || worldGenerator.Region == null)
            {
                return;
            }

            while (lastRegionYear < clock.Year)
            {
                lastRegionYear++;
                worldGenerator.StepRegionYear();
            }
        }

        /// <summary>
        /// 시작 부족 여럿을 만든다(부족 고르기). 무리마다 부족 하나 — 아무도 플레이어 부족이 아니다(IsPlayerControlled = false).
        /// 플레이어는 짐승에 깃들어 부족들을 살핀 뒤 하나에 머문다(TribeSelectionSystem). 만들었으면 true.
        /// </summary>
        private bool EnsureCandidateTribes()
        {
            M0ScenarioSetup scenario = FindAnyObjectByType<M0ScenarioSetup>();
            M0ScenarioConfig config = scenario != null ? scenario.Config : null;

            if (config == null || tribeManager == null || humanManager == null || tribeManager.Tribes.Count > 0 || humanManager.Humans.Count > 0)
            {
                return false;
            }

            System.Random random = new System.Random(startingHumanSeed);
            int count = random.Next(config.CandidateTribeMin, config.CandidateTribeMax + 1);
            int groupSize = config.CandidateTribeSize;

            // 먼 땅에서 옮겨 온 판: 부족을 고르지 않고, 옮겨 온 무리 하나만 이 땅에 선다(WorldMapSystem이 플레이어 부족으로 삼는다)
            Vector2Int? center = null;

            if (WorldSession.Arrival != null)
            {
                count = 1;
                groupSize = Mathf.Max(1, WorldSession.Arrival.Population);

                // 떠났다 돌아온 땅이면 옛 터에 선다
                if (WorldSession.Arrival.HasSite)
                {
                    center = WorldSession.Arrival.Site;
                }
            }

            List<List<Human>> groups = humanManager.SpawnHumanGroups(worldGenerator, count, groupSize,
                config.CandidateMinSpacing, config.CandidateRegionRadius, startingHumanSeed, center);

            if (groups.Count == 0)
            {
                return false;
            }

            int spread = config.CandidateTraitSpread;

            for (int g = 0; g < groups.Count; g++)
            {
                Tribe tribe = tribeManager.CreateTribe(isPlayerControlled: false);
                // 부족마다 성향이 조금씩 다르다 — 고를 때 땅 말고도 사람들의 기질이 다르게
                tribe.ChangeMilitancy(random.Next(0, spread * 2 + 1));
                tribe.ChangeCohesion(random.Next(0, spread * 2 + 1));
                tribe.ChangeTradition(random.Next(0, spread * 2 + 1));

                for (int i = 0; i < groups[g].Count; i++)
                {
                    tribeManager.AssignHumanToTribe(tribe, groups[g][i]);
                }

                eventLog.Add(CurrentDay, SimulationEventType.TribeFormed, $"{tribe.Population}명이 모여 {KoreanText.IGa(tribe.Name)} 되었다.",
                    tribeId: tribe.Id,
                    changes: new[] { new SimulationEventChange("Population", tribe.Population) });
            }

            return true;
        }

        /// <summary>
        /// 게임 시작 시 시작 유닛들을 담을 플레이어 부족을 만든다(부족 고르기 설정이 없을 때).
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
            // 플레이어 부족은 플레이어를 섬긴다(5번 "섬기는 대상"). 섬긴다고 믿는 건 아니다 —
            // 개인의 믿음(Human.Belief)은 0에서 시작하고, 사람들은 아직 플레이어를 모른다.
            playerTribe.WorshipTargetId = GodManager.PlayerGodId;

            for (int i = 0; i < humans.Count; i++)
            {
                tribeManager.AssignHumanToTribe(playerTribe, humans[i]);
            }

            eventLog.Add(CurrentDay, SimulationEventType.TribeFormed, $"{playerTribe.Population}명이 모여 {KoreanText.IGa(playerTribe.Name)} 되었다.",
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

                eventLog.Add(new SimulationEvent(day, SimulationEventType.SettlementFounded, $"{KoreanText.IGa(tribe.Name)} 이곳에 불을 피우고 머물기 시작했다.",
                    tribeId: tribe.Id, position: tribe.SettlementPosition));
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
