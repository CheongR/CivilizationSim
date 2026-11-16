using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족의 숙고 (GameConcept.md 4.4) — v1의 "플레이어가 선택지를 누르는 모달"을 대체한다.
    ///
    /// 흐름: 사건 → 부족이 자연 점수(기본 + 성향 + 믿음 내용)로 기본 결정에 기운다("부족은 '견디자'로 기울고 있다")
    /// → 숙고 기간 동안 플레이어가 개입한다(꿈 → 감정 방향, 지도자에게 가호, 해석자에게 신탁) → 기간이 끝나면 부족이 정한다.
    /// 플레이어의 기울기 때문에 결과가 부족의 자연스러운 뜻과 달라지면 **지도자가 권위를 써서 밀어붙인다** — 권위가 모자라면
    /// 부족은 따르지 않고 원래 뜻대로 정한다(6.2 "권위가 부족하면 플레이어가 지도자를 통해 기울여도 부족은 따르지 않는다").
    ///
    /// 부족마다 한 번에 하나만 숙고한다. 다른 사건은 줄을 서서 기다린다. 자동 일시정지는 하지 않는다(DeliberationConfig).
    /// 주제(선택지 묶음)는 각 시스템이 만들어 <see cref="TryStart"/>로 넣는다 — 이 시스템은 "어떻게 정하는가"만 맡는다.
    /// </summary>
    public class DeliberationSystem : MonoBehaviour
    {
        [SerializeField] private DeliberationConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private DreamSystem dreamSystem;
        [SerializeField] private BlessingSystem blessingSystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private BeliefSystem beliefSystem;

        private readonly Dictionary<int, Deliberation> active = new Dictionary<int, Deliberation>();
        private readonly Dictionary<int, Queue<Deliberation>> waiting = new Dictionary<int, Queue<Deliberation>>();
        private int nextId = 1;

        /// <summary>숙고 시작 (부족, 숙고).</summary>
        public event Action<Tribe, Deliberation> Started;
        /// <summary>플레이어의 개입이 숙고를 기울임 (부족, 숙고, 설명 문장).</summary>
        public event Action<Tribe, Deliberation, string> Tilted;
        /// <summary>
        /// 플레이어의 개입이 숙고를 기울임 — 화면 연출용 자세한 정보(부족, 숙고, 기울기 정보).
        /// 꿈이 다음날 아침에 숙고를 바꾸는 순간을 플레이어가 놓치지 않게 맵·숙고 창·알림이 이 이벤트를 받는다.
        /// </summary>
        public event Action<Tribe, Deliberation, DeliberationTiltInfo> TiltApplied;
        /// <summary>부족이 정함 (부족, 숙고, 고른 선택지, 결과 문장 — 지도자가 밀어붙였는지/부족이 따르지 않았는지 포함).</summary>
        public event Action<Tribe, Deliberation, DeliberationOption, string> Resolved;

        public DeliberationConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            dreamSystem = dreamSystem != null ? dreamSystem : FindAnyObjectByType<DreamSystem>();
            blessingSystem = blessingSystem != null ? blessingSystem : FindAnyObjectByType<BlessingSystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived += HandleDreamReceived;
            }

            if (blessingSystem != null)
            {
                blessingSystem.BlessingGranted += HandleBlessingGranted;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived -= HandleDreamReceived;
            }

            if (blessingSystem != null)
            {
                blessingSystem.BlessingGranted -= HandleBlessingGranted;
            }
        }

        public Deliberation GetActive(Tribe tribe)
        {
            return tribe != null && active.TryGetValue(tribe.Id, out Deliberation deliberation) ? deliberation : null;
        }

        /// <summary>이 주제로 숙고 중이거나 기다리는 중인가 — 같은 사건이 겹쳐 들어오지 않게.</summary>
        public bool HasTopic(Tribe tribe, string topic)
        {
            if (tribe == null)
            {
                return false;
            }

            if (active.TryGetValue(tribe.Id, out Deliberation current) && current.Topic == topic)
            {
                return true;
            }

            if (waiting.TryGetValue(tribe.Id, out Queue<Deliberation> queue))
            {
                foreach (Deliberation d in queue)
                {
                    if (d.Topic == topic)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>숙고를 시작한다(이미 숙고 중이면 줄을 선다). days가 0 이하면 기본 기간.</summary>
        public void TryStart(Tribe tribe, Deliberation deliberation, int days = 0)
        {
            if (tribe == null || deliberation == null || deliberation.Options.Count == 0)
            {
                return;
            }

            deliberation.Id = nextId++;
            deliberation.TribeId = tribe.Id;
            int duration = days > 0 ? days : (config != null ? config.DefaultDays : 3);
            deliberation.EndDay = duration; // 시작할 때 실제 날짜로 바꾼다

            if (active.ContainsKey(tribe.Id))
            {
                if (!waiting.TryGetValue(tribe.Id, out Queue<Deliberation> queue))
                {
                    queue = new Queue<Deliberation>();
                    waiting[tribe.Id] = queue;
                }

                queue.Enqueue(deliberation);
                return;
            }

            Begin(tribe, deliberation);
        }

        private void Begin(Tribe tribe, Deliberation deliberation)
        {
            deliberation.StartDay = Day;
            deliberation.EndDay = Day + deliberation.EndDay;
            active[tribe.Id] = deliberation;
            Recalculate(tribe, deliberation);

            DeliberationOption leaning = deliberation.GetLeading(naturalOnly: false);
            Record(tribe, deliberation, SimulationEventType.DeliberationStarted,
                $"{deliberation.Title} — 사람들이 모여 의논하기 시작했다. 부족은 '{leaning.Label}' 쪽으로 기울고 있다.", null);
            Started?.Invoke(tribe, deliberation);
        }

        /// <summary>
        /// 플레이어의 개입이 숙고를 기울인다 — leans 방향과 겹치는 선택지마다 amount를 더한다. 숙고 중이 아니면 아무 일도 없다.
        /// 해석자의 신탁(해석 결과의 방향)도 이 경로로 들어온다.
        /// </summary>
        public bool AddTilt(Tribe tribe, DeliberationLean leans, float amount, string note,
            Human source = null, DivineInterventionType via = DivineInterventionType.None)
        {
            Deliberation deliberation = GetActive(tribe);

            if (deliberation == null || leans == DeliberationLean.None || amount <= 0f)
            {
                return false;
            }

            DeliberationOption leadingBefore = deliberation.GetLeading(naturalOnly: false);
            bool any = false;

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                if ((deliberation.Options[i].Leans & leans) != 0)
                {
                    deliberation.Options[i].Tilt += amount;
                    any = true;
                }
            }

            if (!any)
            {
                return false;
            }

            deliberation.TiltNotes.Add(note);
            DeliberationOption leading = deliberation.GetLeading(naturalOnly: false);
            Tilted?.Invoke(tribe, deliberation, $"{note} — 이제 '{leading.Label}' 쪽으로 기운다.");
            NotifyTilt(tribe, deliberation, note, source, via, leadingBefore, leading);
            return true;
        }

        // ---------- 플레이어의 개입 → 기울기 ----------

        private void HandleDreamReceived(Human human)
        {
            Tribe tribe = GetTribe(human);

            if (config == null || tribe == null || GetActive(tribe) == null)
            {
                return;
            }

            TiltCandidate(tribe, human, config.DreamTilt * config.LeaderTiltMultiplier, $"{KoreanText.EunNeun(human.Name)} 꿈에서 본 것을 이야기했다", DivineInterventionType.Dream);
            DeliberationLean lean = DreamToLean(human.ActiveDream);
            float strength = tribeManager != null && behaviorConfig != null ? tribeManager.GetDreamStrength(human, behaviorConfig) : 1f;
            bool leader = tribeManager != null && tribeManager.IsLeader(human);
            float amount = config.DreamTilt * strength * (leader ? config.LeaderTiltMultiplier : 1f);
            AddTilt(tribe, lean, amount,
                $"{KoreanText.EunNeun(human.Name)} {DreamEmotionText.DisplayName(human.ActiveDream)}의 꿈 이야기를 했다{(leader ? " (지도자의 말은 무겁다)" : "")}",
                human, DivineInterventionType.Dream);
        }

        private void HandleBlessingGranted(Human human)
        {
            Tribe tribe = GetTribe(human);

            if (config == null || tribe == null || GetActive(tribe) == null)
            {
                return;
            }

            TiltCandidate(tribe, human, config.BlessingTilt * config.LeaderTiltMultiplier * human.BlessingStrength,
                $"{BlessingKindText.DisplayName(human.ActiveBlessing)}의 기운을 입은 {KoreanText.IGa(human.Name)} 사람들 앞에 섰다", DivineInterventionType.Blessing);
            bool leader = tribeManager != null && tribeManager.IsLeader(human);
            float amount = config.BlessingTilt * human.BlessingStrength * (leader ? config.LeaderTiltMultiplier : 1f);
            AddTilt(tribe, BlessingToLean(human.ActiveBlessing), amount,
                $"{BlessingKindText.DisplayName(human.ActiveBlessing)}의 기운을 입은 {KoreanText.IGa(human.Name)} 목소리를 높였다",
                human, DivineInterventionType.Blessing);
        }

        /// <summary>사람을 고르는 숙고(계승)에서, 플레이어가 꿈·가호를 내린 후보의 선택지를 기울인다.</summary>
        private void TiltCandidate(Tribe tribe, Human human, float amount, string note, DivineInterventionType via)
        {
            Deliberation deliberation = GetActive(tribe);

            if (deliberation == null)
            {
                return;
            }

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                if (deliberation.Options[i].CandidateHumanId == human.Id)
                {
                    DeliberationOption leadingBefore = deliberation.GetLeading(false);
                    deliberation.Options[i].Tilt += amount;
                    deliberation.TiltNotes.Add(note);
                    DeliberationOption leading = deliberation.GetLeading(false);
                    Tilted?.Invoke(tribe, deliberation, $"{note} — 이제 '{leading.Label}' 쪽으로 기운다.");
                    NotifyTilt(tribe, deliberation, note, human, via, leadingBefore, leading);
                }
            }
        }

        /// <summary>
        /// 기울기를 화면에 알리고 기록한다. 앞선 선택지가 바뀌었으면(Flipped) 큰 알림 대상이다.
        /// </summary>
        private void NotifyTilt(Tribe tribe, Deliberation deliberation, string note, Human source, DivineInterventionType via,
            DeliberationOption leadingBefore, DeliberationOption leading)
        {
            var info = new DeliberationTiltInfo
            {
                Note = note,
                Source = source,
                Via = via,
                Leading = leading,
                Flipped = leadingBefore != null && leading != null && leadingBefore != leading,
            };

            string message = info.Flipped
                ? $"{note} — 부족의 뜻이 '{leadingBefore.Label}'에서 '{leading.Label}' 쪽으로 돌아섰다."
                : $"{note} — 부족은 '{leading.Label}' 쪽으로 더 기울었다.";

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.DeliberationTilted, message,
                tribeId: tribe.Id, humanId: source != null ? source.Id : SimulationIds.None,
                intervention: via, interventionTargetId: source != null ? source.Id : SimulationIds.None,
                interpretation: deliberation.Title,
                decision: leading != null ? leading.Key : null));

            TiltApplied?.Invoke(tribe, deliberation, info);
        }

        /// <summary>지금 사람을 고르는 숙고의 후보인가(계승) — 가호는 지도자 대신 후보에게도 내릴 수 있다.</summary>
        public bool IsCandidate(Human human)
        {
            Deliberation deliberation = human != null ? GetActive(GetTribe(human)) : null;

            if (deliberation == null)
            {
                return false;
            }

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                if (deliberation.Options[i].CandidateHumanId == human.Id)
                {
                    return true;
                }
            }

            return false;
        }

        public static DeliberationLean DreamToLean(DreamEmotion emotion)
        {
            switch (emotion)
            {
                case DreamEmotion.Courage: return DeliberationLean.Bold;
                case DreamEmotion.Fear: return DeliberationLean.Cautious;
                case DreamEmotion.Anger: return DeliberationLean.Aggressive;
                case DreamEmotion.Calm: return DeliberationLean.Peaceful;
                default: return DeliberationLean.None;
            }
        }

        public static DeliberationLean BlessingToLean(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Valor: return DeliberationLean.Bold | DeliberationLean.Aggressive;
                case BlessingKind.Hunting: return DeliberationLean.Bold;
                case BlessingKind.Vitality: return DeliberationLean.Cautious | DeliberationLean.Peaceful;
                default: return DeliberationLean.None;
            }
        }

        // ---------- 하루 ----------

        private void HandleDayAdvanced(int day)
        {
            if (tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                CheckGrainDiscovery(tribe);

                Deliberation deliberation = GetActive(tribe);

                if (deliberation == null)
                {
                    continue;
                }

                Recalculate(tribe, deliberation);

                if (day >= deliberation.EndDay)
                {
                    Resolve(tribe, deliberation);
                }
            }
        }

        /// <summary>자연 점수 = 기본 + 성향 + 믿음 내용(태그·방향). 매일 다시 센다 — 숙고 중에 믿음이 바뀌면 기울기도 바뀐다.</summary>
        public void Recalculate(Tribe tribe, Deliberation deliberation)
        {
            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                DeliberationOption option = deliberation.Options[i];
                float score = option.BaseScore
                    + tribe.Militancy / 100f * option.MilitancyWeight
                    + tribe.Cohesion / 100f * option.CohesionWeight
                    + tribe.Tradition / 100f * option.TraditionWeight;

                if (config != null)
                {
                    for (int c = 0; c < tribe.BeliefContents.Count; c++)
                    {
                        BeliefContent content = tribe.BeliefContents[c];
                        float weight = content.Strength / 100f;

                        if (option.BeliefTags != BeliefTag.None && content.Definition.Matches(option.BeliefTags))
                        {
                            score += weight * config.BeliefTagWeight;
                        }

                        if ((content.Definition.LeanBias & option.Leans) != 0)
                        {
                            score += weight * config.BeliefLeanWeight;
                        }
                    }
                }

                if (option.ExtraScore != null)
                {
                    score += option.ExtraScore(tribe);
                }

                option.NaturalScore = score;
            }
        }

        private void Resolve(Tribe tribe, Deliberation deliberation)
        {
            active.Remove(tribe.Id);
            Recalculate(tribe, deliberation);

            DeliberationOption natural = deliberation.GetLeading(naturalOnly: true);
            DeliberationOption tilted = deliberation.GetLeading(naturalOnly: false);
            DeliberationOption chosen = tilted;
            string outcome;
            Human leader = tribeManager.GetLeader(tribe);

            if (tilted == natural || deliberation.TiltDecidesDirectly)
            {
                outcome = $"부족은 '{chosen.Label}'(으)로 정했다.";
            }
            else if (leader != null && config != null && leader.Authority >= config.OverrideAuthorityCost)
            {
                // 플레이어가 기울인 쪽이 사람들의 원래 뜻과 다르다 — 지도자가 권위를 써서 밀어붙인다.
                leader.ChangeAuthority(-config.OverrideAuthorityCost);
                outcome = $"{KoreanText.IGa(leader.Name)} 사람들을 설득했다. 부족은 '{chosen.Label}'(으)로 정했다. (권위 -{config.OverrideAuthorityCost:0})";
            }
            else
            {
                chosen = natural;
                outcome = leader != null
                    ? $"{KoreanText.EunNeun(leader.Name)} 다른 길을 말했지만 사람들은 따르지 않았다. 부족은 '{chosen.Label}'(으)로 정했다."
                    : $"이끄는 사람이 없었다. 부족은 '{chosen.Label}'(으)로 정했다.";
            }

            chosen.OnChosen?.Invoke(tribe);
            Record(tribe, deliberation, SimulationEventType.DeliberationResolved, $"{deliberation.Title} — {outcome}", chosen.Key);
            Resolved?.Invoke(tribe, deliberation, chosen, outcome);

            if (waiting.TryGetValue(tribe.Id, out Queue<Deliberation> queue) && queue.Count > 0)
            {
                Begin(tribe, queue.Dequeue());
            }
        }

        // ---------- 첫 주제: 야생 곡물 발견 ----------

        /// <summary>
        /// "압박이 새로운 생계 수단을 찾게 만든다"(7.1). 첫 시련(M0)을 넘긴 뒤 식량이 넉넉하지 않으면 사람들이 야생 곡물을 눈여겨본다.
        /// 받아들일지는 부족이 숙고한다 — 사냥·짐승 믿음이 강하면 수렵채집에, 땅·함께함 믿음이 강하면 농경에 기운다.
        /// </summary>
        private void CheckGrainDiscovery(Tribe tribe)
        {
            bool rediscovery = tribe.FarmingDiscoveryOffered;

            if (config == null || tribe.FarmingUnlocked || !tribe.IsPlayerControlled || HasTopic(tribe, "grain")
                || (rediscovery && Day - tribe.FarmingDiscoveryDay < config.GrainRediscoveryDays)
                || trialSystem == null || !trialSystem.IsCompleted
                || tribe.TotalFood >= tribe.Population * config.GrainDiscoveryFoodPerPerson)
            {
                return;
            }

            tribe.FarmingDiscoveryOffered = true;
            tribe.FarmingDiscoveryDay = Day;
            Deliberation deliberation = new Deliberation
            {
                Topic = "grain",
                Title = rediscovery ? "다시 본 이삭" : "야생 곡물 발견",
                Description = rediscovery
                    ? "굶주림이 다시 찾아오자 사람들은 예전에 지나친 이삭을 떠올렸다. 이번에는 땅을 갈 것인가."
                    : "사냥터 가장자리에서 이삭이 여무는 풀을 보았다. 땅을 갈아 기를 것인가, 하던 대로 짐승을 쫓을 것인가.",
            };

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "farm",
                Label = "땅을 갈아 곡물을 기른다",
                Leans = DeliberationLean.Change | DeliberationLean.Cautious | DeliberationLean.Peaceful,
                BaseScore = 1f,
                BeliefTags = BeliefTag.Land | BeliefTag.Community,
                CohesionWeight = 1f,
                OnChosen = t =>
                {
                    t.FarmingUnlocked = true;
                    t.ChangeCohesion(5);
                    t.ChangeTradition(3);
                    beliefSystem?.BirthOrConfirm(t, BeliefOrigin.FarmingChosen, "야생 곡물을 보고 땅을 갈기로 했다");
                },
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "forage",
                Label = "하던 대로 사냥하고 거둔다",
                Leans = DeliberationLean.Tradition | DeliberationLean.Bold,
                BaseScore = 1.2f,
                BeliefTags = BeliefTag.Hunt | BeliefTag.Deer | BeliefTag.Bird,
                MilitancyWeight = 1f,
                TraditionWeight = 1f,
                OnChosen = t =>
                {
                    t.ChangeMilitancy(5);
                    beliefSystem?.BirthOrConfirm(t, BeliefOrigin.ForagingChosen, "곡물 대신 하던 대로 짐승을 쫓기로 했다");
                },
            });

            TryStart(tribe, deliberation);
        }

        private void Record(Tribe tribe, Deliberation deliberation, SimulationEventType type, string message, string decision)
        {
            simulationManager?.RecordEvent(new SimulationEvent(Day, type, message,
                tribeId: tribe.Id, humanId: deliberation.SubjectHumanId,
                interpretation: deliberation.TiltNotes.Count > 0 ? string.Join(" / ", deliberation.TiltNotes) : null,
                decision: decision));
        }

        private Tribe GetTribe(Human human)
        {
            return tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
        }
    }
}
