using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 타 부족 3~5개 (필수 11~13, 27 — GameConcept.md 5장, 8장). 개별 유닛 없이 수치(인구·식량·도구·무력·믿음 크기와 내용)로만 존재하고,
    /// 플레이어 부족과 **같은 Tribe 클래스**를 쓴다(원칙 2, <see cref="Tribe.IsNumeric"/>).
    ///
    /// - **알게 됨**: 플레이어의 시야(안개)에 그 정착지가 한 번이라도 들어오면(빙의한 새로 정찰) 알게 된다. 모르면 정보가 흐릿하다.
    ///   AutoContactDay가 지나면 가장 가까운 부족이 먼저 찾아온다.
    /// - **관계 숙고**: 알게 된 부족과 InteractionIntervalDays마다 부족이 숙고한다 — 선물로 달랜다 / 쳐들어간다 / 지켜본다.
    ///   플레이어는 꿈·가호·신탁으로 기울일 뿐, 결정은 지도자와 부족이 한다(8장).
    /// - **정복**: 수치 비교(어른 수 x 도구 x 무력 x 용맹의 가호 x 거리). 이기면 그 부족 사람 중 **도주 여지**(BFS)만큼은
    ///   달아나고 나머지는 **새 씨족**으로 흡수된다. 지면 사람을 잃는다. 어느 쪽이든 지도자 권위를 쓴다.
    /// - **회유**: 선물로 관계를 올리고, 관계가 JoinRelation 이상이고 그 부족이 작으면 스스로 합류한다(달아나는 사람 없음).
    /// - **흡수**: 들어온 사람들은 다른 믿음 내용을 가져온다(공유 범위 = 그 씨족, 강도 x0.6). 믿음(자원)은 사람 수만큼 줄고("다른 믿음을 가진 사람들의 대거 흡수"),
    ///   새로 온 사람들은 공유 깊이 0이라 플레이어의 시야 밖이다 — 잠금 방지 탈출구 1(희석).
    /// </summary>
    public class RivalTribeSystem : MonoBehaviour
    {
        [SerializeField] private RivalConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private ClanSystem clanSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private int randomSeed = 1357;

        private System.Random random;
        private bool spawned;
        private readonly Dictionary<int, float> growth = new Dictionary<int, float>();
        /// <summary>플레이어 부족이 마지막으로 관계 숙고를 연 날 — 상대가 여럿이어도 숙고 간격은 부족 기준(2026-10-28 M1 빌드 검증).</summary>
        private int lastInteractionDay = -999;

        public event Action<Tribe> Discovered;
        /// <summary>흡수가 일어남 (플레이어 부족, 그 부족, 평화로웠나).</summary>
        public event Action<Tribe, Tribe, bool> Absorbed;
        /// <summary>관계·정복·흡수 결과 (타 부족, 결과 문장).</summary>
        public event Action<Tribe, string> Outcome;

        public RivalConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            clanSystem = clanSystem != null ? clanSystem : FindAnyObjectByType<ClanSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            random = new System.Random(randomSeed);
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;
        }

        public IEnumerable<Tribe> Rivals
        {
            get
            {
                if (tribeManager == null) yield break;

                for (int i = 0; i < tribeManager.Tribes.Count; i++)
                {
                    if (tribeManager.Tribes[i].IsNumeric && !tribeManager.Tribes[i].Dissolved)
                    {
                        yield return tribeManager.Tribes[i];
                    }
                }
            }
        }

        private Tribe PlayerTribe
        {
            get
            {
                for (int i = 0; i < tribeManager.Tribes.Count; i++)
                {
                    if (tribeManager.Tribes[i].IsPlayerControlled)
                    {
                        return tribeManager.Tribes[i];
                    }
                }

                return null;
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            Tribe player = PlayerTribe;

            if (player == null || !SimulationIds.IsAssigned(player.SettlementId))
            {
                return;
            }

            if (!spawned)
            {
                SpawnRivals(player);
                spawned = true;
            }

            StepRivalYearsIfYearChanged();

            foreach (Tribe rival in new List<Tribe>(Rivals))
            {
                Simulate(rival);
                CheckDiscovery(player, rival);
            }

            TryStartInteraction(player);
        }

        // ---------- 생성 ----------

        private void SpawnRivals(Tribe player)
        {
            // 시작 부족 가운데 고르지 않은 부족이 이미 이웃 부족이 되어 있으면(부족 고르기) 그만큼 덜 만든다 — 타 부족 수는 RivalCount
            int existing = 0;

            foreach (Tribe _ in Rivals)
            {
                existing++;
            }

            for (int i = existing; i < config.RivalCount; i++)
            {
                if (!TryFindSite(player.SettlementPosition, out Vector2Int site))
                {
                    continue;
                }

                Tribe rival = tribeManager.CreateTribe(false, config.GetName(i));
                rival.IsNumeric = true;
                rival.SettlementPosition = site;
                rival.Population = random.Next(config.StartPopulationMin, config.StartPopulationMax + 1);
                rival.StoredFood = rival.Population * 5;
                rival.ToolTier = ToolTier.Stone;
                rival.ChangeMilitancy(random.Next(10, 70));
                rival.ChangeCohesion(random.Next(10, 70));
                rival.ChangeTradition(random.Next(10, 70));
                rival.BeliefPool = 20f + rival.Population;
                rival.EscapeRoom = CountEscapeRoom(site);
                rival.LastInteractionDay = Day;

                for (int b = 0; b < 2 && config.BeliefPool.Count > 0; b++)
                {
                    BeliefContentDefinition definition = config.BeliefPool[random.Next(config.BeliefPool.Count)];

                    if (definition != null && rival.FindBelief(definition) == null)
                    {
                        rival.BeliefContents.Add(new BeliefContent(definition, Day, $"{rival.Name}의 오랜 믿음") { Strength = random.Next(30, 70) });
                    }
                }
            }
        }

        private bool TryFindSite(Vector2Int center, out Vector2Int site)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                double angle = random.NextDouble() * Math.PI * 2d;
                int distance = random.Next(config.DistanceMin, config.DistanceMax + 1);
                Vector2Int candidate = center + new Vector2Int(Mathf.RoundToInt((float)Math.Cos(angle) * distance), Mathf.RoundToInt((float)Math.Sin(angle) * distance));

                if (!worldGenerator.TryGetTileData(candidate, out TileData tile) || !tile.IsWalkable)
                {
                    continue;
                }

                bool tooClose = false;

                foreach (Tribe other in Rivals)
                {
                    if ((other.SettlementPosition - candidate).sqrMagnitude < 15 * 15)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    site = candidate;
                    return true;
                }
            }

            site = default;
            return false;
        }

        /// <summary>도주 여지(설계안 3.9) — 정착지에서 EscapeRadius 안에서 걸어서 닿는 땅의 칸 수. 맵 생성 뒤 부족마다 1회.</summary>
        private int CountEscapeRoom(Vector2Int start)
        {
            var visited = new HashSet<Vector2Int> { start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (queue.Count > 0)
            {
                Vector2Int tile = queue.Dequeue();

                for (int i = 0; i < steps.Length; i++)
                {
                    Vector2Int next = tile + steps[i];

                    if (visited.Contains(next) || Mathf.Abs(next.x - start.x) > config.EscapeRadius || Mathf.Abs(next.y - start.y) > config.EscapeRadius)
                    {
                        continue;
                    }

                    if (worldGenerator.TryGetTileData(next, out TileData data) && data.IsWalkable)
                    {
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            return visited.Count;
        }

        /// <summary>
        /// 분열(필수 28) — 떠난 씨족이 수치 부족이 된다. 플레이어 정착지에서 떨어진 곳에 자리 잡고, 가지고 간 믿음을 믿는다.
        /// 처음부터 알고 있는 부족이다(우리에게서 나갔으니).
        /// </summary>
        /// <summary>
        /// 사람 유닛으로 살던 부족을 수치 부족(이웃)으로 바꾼다 — 부족 고르기에서 플레이어가 고르지 않은 부족.
        /// 이름·성향·믿음 내용·도구·관계는 그대로 두고, 인구와 정착지 자리를 수치로 옮긴다. 사람 유닛을 빼는 일은 부르는 쪽이 한다.
        /// 플레이어가 고르면서 이미 본 부족이라 처음부터 알려진 상태다.
        /// </summary>
        public void AdoptAsNeighbor(Tribe tribe, int population, Vector2Int site)
        {
            tribe.IsNumeric = true;
            tribe.Known = true;
            tribe.Population = population;
            tribe.StoredFood = population * 5;
            tribe.SettlementId = SimulationIds.None;
            tribe.SettlementPosition = site;
            tribe.EscapeRoom = CountEscapeRoom(site);
            tribe.LastInteractionDay = Day;

            if (tribe.BeliefPool < population)
            {
                tribe.BeliefPool = 20f + population;
            }
        }

        public Tribe CreateSplinterTribe(Tribe parent, string name, int population, List<BeliefContent> beliefs)
        {
            Tribe splinter = tribeManager.CreateTribe(false, name);
            splinter.IsNumeric = true;
            splinter.Known = true;
            splinter.Population = population;
            splinter.StoredFood = population * 5;
            splinter.ToolTier = parent.ToolTier;
            splinter.ChangeMilitancy(parent.Militancy);
            splinter.ChangeCohesion(parent.Cohesion + 10);
            splinter.ChangeTradition(parent.Tradition);
            splinter.BeliefPool = population * 3f;
            splinter.LastInteractionDay = Day;
            splinter.BeliefContents.AddRange(beliefs);
            splinter.SettlementPosition = TryFindSite(parent.SettlementPosition, out Vector2Int site) ? site : parent.SettlementPosition + new Vector2Int(30, 0);
            splinter.EscapeRoom = CountEscapeRoom(splinter.SettlementPosition);
            return splinter;
        }

        // ---------- 수치 시뮬레이션 ----------

        private readonly Dictionary<int, BandYearModel.State> yearStates = new Dictionary<int, BandYearModel.State>();
        private BandYearModel yearModel;
        private int lastRivalYear = -1;

        private bool UsesYearModel => config != null && config.UseBandYearModel && worldGenerator != null && worldGenerator.Region != null
            && EraModelSettings != null;

        private EraTransition eraTransition;

        /// <summary>연 단위 함수의 값 — 시대 넘기기와 같은 값(EraConfig.Model)을 쓴다.</summary>
        private BandYearModel.Settings EraModelSettings
        {
            get
            {
                eraTransition = eraTransition != null ? eraTransition : FindAnyObjectByType<EraTransition>();
                return eraTransition != null && eraTransition.Config != null ? eraTransition.Config.Model : null;
            }
        }

        /// <summary>
        /// 게임의 해가 바뀌면 이웃 부족마다 연 단위 함수(BandYearModel)로 한 해를 보낸다 — 자기 터 둘레의 식물성 식량과 사슴이
        /// 먹여 살릴 수 있는 만큼 늘거나 줄고, 사냥은 구역의 사슴을 줄이며 나무는 터 가까이부터 벤다(재설계 계획 3.3).
        /// 아무도 남지 않으면 그 부족은 흩어진다.
        /// </summary>
        private void StepRivalYearsIfYearChanged()
        {
            if (!UsesYearModel || clock == null)
            {
                return;
            }

            if (lastRivalYear < 0)
            {
                lastRivalYear = clock.Year;
                return;
            }

            if (clock.Year == lastRivalYear)
            {
                return;
            }

            int years = Mathf.Clamp(clock.Year - lastRivalYear, 1, 5); // 시대 넘기기 같은 큰 건너뛰기는 여기서 다 돌리지 않는다
            lastRivalYear = clock.Year;
            yearModel = yearModel ?? new BandYearModel(worldGenerator.Region, EraModelSettings);

            foreach (Tribe rival in new List<Tribe>(Rivals))
            {
                if (rival.Population <= 0)
                {
                    continue;
                }

                if (!yearStates.TryGetValue(rival.Id, out BandYearModel.State state))
                {
                    state = new BandYearModel.State { Population = rival.Population };
                    yearStates[rival.Id] = state;
                }

                // 사람 수는 소수로 이어 간다(한 해에 1명이 안 되게 느는 것도 쌓인다). 정복·흡수·분열로 바뀌었으면 그 수에서 다시 시작한다
                if (Mathf.RoundToInt((float)state.Population) != rival.Population)
                {
                    state.Population = rival.Population;
                }

                state.SiteX = rival.SettlementPosition.x;
                state.SiteY = rival.SettlementPosition.y;
                state.HuntLean = rival.Orders != null ? rival.Orders.HuntLean : 0;

                for (int y = 0; y < years; y++)
                {
                    yearModel.StepYear(state);
                }

                rival.Population = Mathf.Max(0, Mathf.RoundToInt((float)state.Population));

                if (rival.Population <= 0)
                {
                    rival.Dissolved = true;

                    if (rival.Known)
                    {
                        Tribe player = PlayerTribe;
                        simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.RivalDiscovered,
                            $"{rival.Name} 사람들의 연기가 더는 오르지 않는다.", tribeId: player != null ? player.Id : SimulationIds.None,
                            position: rival.SettlementPosition));
                    }
                }
            }
        }

        private void Simulate(Tribe rival)
        {
            if (UsesYearModel)
            {
                rival.StoredFood = rival.Population * 5; // 사람 수는 해마다 연 단위 함수가 정한다
                return;
            }

            growth.TryGetValue(rival.Id, out float value);
            value += rival.Population * config.GrowthPerDay;
            int whole = Mathf.FloorToInt(value);
            rival.Population += whole;
            growth[rival.Id] = value - whole;
            rival.StoredFood = rival.Population * 5; // 수치 부족은 굶지 않는 것으로 단순화(⚠ 임시)
        }

        private void CheckDiscovery(Tribe player, Tribe rival)
        {
            if (rival.Known)
            {
                return;
            }

            bool seen = fogOfWar != null && fogOfWar.WasReached(rival.SettlementPosition);
            bool cameToUs = Day >= config.AutoContactDay && rival == FindNearestUnknown(player);

            if (!seen && !cameToUs)
            {
                return;
            }

            rival.Known = true;
            rival.LastInteractionDay = Day;
            string message = seen
                ? $"멀리 {rival.Name} 사람들의 연기가 보였다."
                : $"{rival.Name} 사람들이 먼저 찾아왔다. 낯선 얼굴들이 정착지 가장자리에 섰다.";
            Record(player, SimulationEventType.RivalDiscovered, message, rival.Name);
            Discovered?.Invoke(rival);
        }

        private Tribe FindNearestUnknown(Tribe player)
        {
            Tribe best = null;

            foreach (Tribe rival in Rivals)
            {
                if (!rival.Known && (best == null || (rival.SettlementPosition - player.SettlementPosition).sqrMagnitude
                    < (best.SettlementPosition - player.SettlementPosition).sqrMagnitude))
                {
                    best = rival;
                }
            }

            return best;
        }

        // ---------- 관계 숙고 ----------

        private void TryStartInteraction(Tribe player)
        {
            if (deliberationSystem == null || (trialSystem != null && !trialSystem.IsCompleted) || deliberationSystem.HasTopic(player, "rival")
                || Day - lastInteractionDay < config.InteractionIntervalDays)
            {
                return;
            }

            Tribe target = null;

            foreach (Tribe rival in Rivals)
            {
                if (rival.Known && Day - rival.LastInteractionDay >= config.InteractionIntervalDays
                    && (target == null || rival.LastInteractionDay < target.LastInteractionDay))
                {
                    target = rival;
                }
            }

            if (target == null)
            {
                return;
            }

            target.LastInteractionDay = Day;
            lastInteractionDay = Day;
            Tribe rivalTarget = target;
            int relation = player.GetRelationTo(target.Id);
            Deliberation deliberation = new Deliberation
            {
                Topic = "rival",
                Title = $"{target.Name} 사람들을 어떻게 할 것인가",
                Description = $"{target.Name} — 사람 {target.Population}명쯤, 관계 {relation}. 선물을 보내 달랠 것인가, 쳐들어갈 것인가, 지켜볼 것인가.",
            };

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "gift",
                Label = "선물을 보내 달랜다",
                Leans = DeliberationLean.Peaceful | DeliberationLean.Change,
                BaseScore = 1f,
                BeliefTags = BeliefTag.Community | BeliefTag.Sharing,
                CohesionWeight = 1f,
                OnChosen = t => Conciliate(t, rivalTarget),
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "raid",
                Label = "쳐들어간다",
                Leans = DeliberationLean.Aggressive | DeliberationLean.Bold,
                BaseScore = 0.6f,
                BeliefTags = BeliefTag.Rule | BeliefTag.Crisis,
                MilitancyWeight = 2f,
                OnChosen = t => Conquer(t, rivalTarget),
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "watch",
                Label = "지켜본다",
                Leans = DeliberationLean.Cautious | DeliberationLean.Tradition,
                BaseScore = 1.2f,
                TraditionWeight = 1f,
                OnChosen = t =>
                {
                    t.ChangeRelationTo(rivalTarget.Id, config.WatchRelation);
                    rivalTarget.ChangeRelationTo(t.Id, config.WatchRelation);
                },
            });

            deliberationSystem.TryStart(player, deliberation);
        }

        private void Conciliate(Tribe player, Tribe rival)
        {
            // 먹을 것(인구 x 2)은 남기고 나눈다 — 굶으면서 선물하다 잉여가 영영 생기지 않던 문제(2026-10-28 M1 빌드 검증)
            int gift = Mathf.Clamp(player.StoredFood - player.Population * 2, 0, config.GiftFood);
            player.StoredFood -= gift;
            int gain = Mathf.RoundToInt(config.GiftRelation * (gift > 0 ? 1f : 0.4f));
            player.ChangeRelationTo(rival.Id, gain);
            rival.ChangeRelationTo(player.Id, gain);
            int relation = player.GetRelationTo(rival.Id);

            if (relation >= config.JoinRelation && rival.Population < player.Population)
            {
                string joined = $"{rival.Name} 사람들이 함께 살기를 청했다. {rival.Population}명이 정착지로 들어왔다.";
                Absorb(player, rival, rival.Population, peaceful: true);
                Record(player, SimulationEventType.Absorption, joined, "join");
                Outcome?.Invoke(rival, joined);
                return;
            }

            string message = $"{rival.Name}에게 먹을 것 {gift}을 보냈다. 관계 {relation}.";
            Record(player, SimulationEventType.Conciliation, message, "gift");
            Outcome?.Invoke(rival, message);
        }

        /// <summary>정복 — 수치 비교(전술 전투 없음, 4번 제외).</summary>
        private void Conquer(Tribe player, Tribe rival)
        {
            List<Human> adults = GetAdults(player);
            // 믿음은 군사력을 대신하지 않는다(기획서 v3 원칙 6) — 전쟁을 정당화하는 믿음은 "쳐들어갈지"(숙고의 LeanBias·태그)만 기울이고 힘에는 들어가지 않는다.
            float power = adults.Count * PowerMultiplier(player) * DistanceFactor(player, rival);
            Human leader = tribeManager.GetLeader(player);

            if (leader != null && leader.ActiveBlessing == BlessingKind.Valor)
            {
                power *= config.ValorBlessingPower;
            }

            float enemy = rival.Population * PowerMultiplier(rival);
            bool win = power * (0.8f + (float)random.NextDouble() * 0.4f) > enemy * (0.8f + (float)random.NextDouble() * 0.4f);
            leader?.ChangeAuthority(-config.ConquestAuthorityCost);
            int dead = Kill(adults, win ? config.WinCasualtyRate : config.LoseCasualtyRate);
            player.ChangeRelationTo(rival.Id, -60);
            rival.ChangeRelationTo(player.Id, -60);
            string message;

            if (win)
            {
                float flee = rival.EscapeRoom / (rival.EscapeRoom + config.EscapeHalf);
                int absorbed = Mathf.RoundToInt(rival.Population * (1f - flee));
                int fled = rival.Population - absorbed;
                player.ChangeMilitancy(5);
                message = $"{KoreanText.EulReul(rival.Name)} 쳤다. {dead}명을 잃고 이겼다. {absorbed}명을 데려왔고 {fled}명은 달아났다.";
                Record(player, SimulationEventType.Conquest, message, "win");
                Absorb(player, rival, absorbed, peaceful: false);
            }
            else
            {
                rival.ChangeMilitancy(5);
                message = $"{KoreanText.EulReul(rival.Name)} 쳤으나 밀려났다. {dead}명이 돌아오지 못했다.";
                Record(player, SimulationEventType.Conquest, message, "lose");
            }

            Outcome?.Invoke(rival, message);
        }

        private float PowerMultiplier(Tribe tribe)
        {
            return (1f + (int)tribe.ToolTier * config.ToolPowerPerTier) * (1f + tribe.Militancy / 100f);
        }

        private static float DistanceFactor(Tribe player, Tribe rival)
        {
            return Mathf.Clamp(1f - Vector2Int.Distance(player.SettlementPosition, rival.SettlementPosition) / 200f, 0.4f, 1f);
        }

        private List<Human> GetAdults(Tribe tribe)
        {
            var adults = new List<Human>();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id && (populationGrowthSystem == null || !populationGrowthSystem.IsChild(human)))
                {
                    adults.Add(human);
                }
            }

            return adults;
        }

        private int Kill(List<Human> adults, float rate)
        {
            int count = Mathf.Min(adults.Count - 1, Mathf.RoundToInt(adults.Count * rate));
            int killed = 0;

            // 지도자는 살려 둔다(단순화 — 지도자의 전사는 계승 사건이 되겠지만 지금은 넣지 않는다)
            for (int attempt = 0; attempt < count * 4 && killed < count; attempt++)
            {
                Human victim = adults[random.Next(adults.Count)];

                if (victim.IsAlive && victim.Id != tribeManager.GetLeader(GetTribe(victim))?.Id)
                {
                    victim.Health = 0;
                    killed++;
                    simulationManager?.RecordDeathOutcome(victim, OutcomeDomain.Safety, DeathCause.War, "싸움에서 돌아오지 못했다.");
                }
            }

            return killed;
        }

        /// <summary>흡수 — 새 씨족으로 들어오고, 그들의 믿음이 씨족 범위로 섞인다(믿음 희석, 탈출구 1).</summary>
        private void Absorb(Tribe player, Tribe rival, int count, bool peaceful)
        {
            count = Mathf.Max(0, Mathf.Min(count, (populationGrowthSystem != null ? populationGrowthSystem.Config.MaxIndividuals : 100) - humanManager.TotalPopulation));
            rival.Population -= count;

            if (rival.Population < 3)
            {
                rival.Dissolved = true;
                rival.Population = 0;
            }

            if (count == 0)
            {
                return;
            }

            Clan clan = clanSystem != null ? clanSystem.CreateClan(player, true, $"{rival.Name} 씨족") : null;

            for (int i = 0; i < count; i++)
            {
                Vector2Int tile = player.SettlementPosition + new Vector2Int(random.Next(-3, 4), random.Next(-3, 4));

                if (!worldGenerator.TryGetTileData(tile, out TileData data) || !data.IsWalkable)
                {
                    tile = player.SettlementPosition;
                }

                Human person = humanManager.CreateHuman(tile);
                person.ClanId = clan != null ? clan.Id : SimulationIds.None;
                person.BirthDay = Day - random.Next(200, 500);
                person.BirthDayAssigned = true;
                tribeManager.AssignHumanToTribe(player, person);
            }

            // 다른 믿음을 가진 사람들의 대거 흡수 — 공통된 믿음이 엷어진다(4.6)
            player.BeliefPool = Mathf.Max(0f, player.BeliefPool - count * config.BeliefLossPerAbsorbed);

            for (int i = 0; i < rival.BeliefContents.Count; i++)
            {
                BeliefContent theirs = rival.BeliefContents[i];
                BeliefContent ours = player.FindBelief(theirs.Definition);

                if (ours != null)
                {
                    ours.ChangeStrength(5f); // 같은 것을 믿는 사람들이 왔다
                    continue;
                }

                player.BeliefContents.Add(new BeliefContent(theirs.Definition, Day, $"{rival.Name}에서 온 사람들이 가져온 믿음", theirs.Id)
                {
                    Strength = theirs.Strength * config.ImportedBeliefStrength,
                    Scope = BeliefScope.Clan,
                    ClanId = clan != null ? clan.Id : SimulationIds.None,
                });
            }

            Record(player, SimulationEventType.ClanFormed, $"{count}명이 {(clan != null ? clan.Name : "새 씨족")}으로 들어왔다.", rival.Name);
            Absorbed?.Invoke(player, rival, peaceful);
        }

        private Tribe GetTribe(Human human)
        {
            return human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
        }

        private void Record(Tribe tribe, SimulationEventType type, string message, string decision)
        {
            simulationManager?.RecordEvent(new SimulationEvent(Day, type, message, tribeId: tribe.Id, decision: decision));
        }
    }
}
