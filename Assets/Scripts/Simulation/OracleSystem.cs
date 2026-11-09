using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 해석자·신탁·해석 (GameConcept.md 4.3, 4.5, 4.7).
    ///
    /// **해석자 탄생**: 부족이 믿는 내용이 쌓이면(InterpreterMinBeliefs) 그 믿음을 가장 깊이 가진 사람이 "신호를 읽는 자"가 된다
    /// (숨은 재능 '신호 읽기'가 있으면 앞선다, 지도자는 제외). 방식은 부족의 믿음이 정한다 — 꿈 태그 믿음이 짐승·하늘 태그보다 강하면
    /// 무당(목소리형), 아니면 점술가(징후형). 플레이어는 해석자를 정하지 못한다(3번 원칙 5).
    ///
    /// **신탁**: 플레이어는 상징 두 개를 보낸다(믿음 소모). 해석자가 해석 테이블(<see cref="OracleConfig.GetCandidates"/>)의 뜻 후보 중 하나를 읽는다 —
    /// 가중치 = 기본 + 부족 믿음 내용의 태그 일치 + 해석자 방식. 플레이어는 뜻을 고르지 못하고, **왜 그렇게 읽혔는지가 기록된다**(4.5).
    /// 읽힌 뜻은 숙고 중이면 그 방향으로 기울이고, 효과 기간 동안 부족 전체의 행동 점수에 얹힌다.
    ///
    /// **예언의 실현**: 효과 기간이 끝날 때 뜻이 이루어졌는지 본다(사냥하라 → 사냥 성공, 거두어라 → 식량, 견뎌라 → 굶주리지 않음 …).
    /// 이루어지면 믿음 ↑·해석자 신뢰 ↑, 그리고 공이 돌아가는 곳(조상/지도자/영/하늘)은 부족이 이미 믿는 것이 정한다. 처음이면
    /// 해석자 방식에 맞는 믿음 내용이 생긴다. 빗나가면 믿음의 배신.
    /// </summary>
    public class OracleSystem : MonoBehaviour, IBehaviorModifier
    {
        [SerializeField] private OracleConfig config;
        [SerializeField] private GodManager godManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private int randomSeed = 777;

        private System.Random random;
        // 부족별 지금 신탁의 실현 판정 재료
        private readonly Dictionary<int, bool> huntSince = new Dictionary<int, bool>();
        private readonly Dictionary<int, int> foodSince = new Dictionary<int, int>();

        /// <summary>해석자가 나타남 (부족, 그 사람).</summary>
        public event Action<Tribe, Human> InterpreterBorn;
        /// <summary>신탁이 읽힘 (부족, 해석자, 뜻, 왜 그렇게 읽혔는가).</summary>
        public event Action<Tribe, Human, OracleIntent, string> OracleInterpreted;
        /// <summary>예언의 결과 (부족, 뜻, 이루어졌나, 공이 돌아간 곳).</summary>
        public event Action<Tribe, OracleIntent, bool, string> ProphecyResolved;

        public OracleConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            random = new System.Random(randomSeed);
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded += HandleHuntSucceeded;
                jobAssignmentSystem.ResourceHarvested += HandleResourceHarvested;
                jobAssignmentSystem.AddBehaviorModifier(this);
            }
        }

        /// <summary>해석자가 읽은 뜻이 효과 기간 동안 부족 전체의 행동 점수에 얹힌다.</summary>
        public float GetWeight(Human human, JobType job, int targetId)
        {
            Tribe tribe = config != null && tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            return tribe != null && tribe.ActiveOracle != OracleIntent.None
                ? config.GetJobBonus(tribe.ActiveOracle, job) * tribe.OracleStrength
                : 0f;
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.RemoveBehaviorModifier(this);
                jobAssignmentSystem.HuntSucceeded -= HandleHuntSucceeded;
                jobAssignmentSystem.ResourceHarvested -= HandleResourceHarvested;
            }
        }

        public Human GetInterpreter(Tribe tribe)
        {
            if (tribe == null || humanManager == null)
            {
                return null;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id && humans[i].IsInterpreter)
                {
                    return humans[i];
                }
            }

            return null;
        }

        public BeliefTag GetTags(OracleSymbol a, OracleSymbol b, Human interpreter)
        {
            BeliefTag styleTag = interpreter != null && interpreter.InterpreterStyle == InterpreterStyle.Shaman ? BeliefTag.Dream : BeliefTag.Sky;
            return OracleText.SymbolTags(a) | OracleText.SymbolTags(b) | styleTag;
        }

        public int GetCost(OracleSymbol a, OracleSymbol b)
        {
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;
            return godManager != null && config != null ? godManager.GetCost(config.Cost, GetTags(a, b, GetInterpreter(tribe))) : 0;
        }

        /// <summary>보낼 수 없는 이유. 보낼 수 있으면 null.</summary>
        public string GetBlockReason(OracleSymbol a, OracleSymbol b)
        {
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;

            if (config == null || tribe == null)
            {
                return "신탁을 보낼 수 없다";
            }

            DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();

            if (divinity != null && !divinity.AtLeast(DivinityRank.TribalGod))
            {
                return "신탁은 신격 '부족신'부터 — 시련을 넘기고 믿음 내용을 쌓아라";
            }

            if (GetInterpreter(tribe) == null)
            {
                return "아직 신호를 읽는 자가 없다 — 사람들이 더 많은 것을 함께 믿어야 한다";
            }

            if (tribe.ActiveOracle != OracleIntent.None)
            {
                return $"사람들은 아직 지난 신탁('{OracleText.Intent(tribe.ActiveOracle)}')을 따르고 있다";
            }

            if (!godManager.CanAfford(GetCost(a, b)))
            {
                return "믿음이 모자란다";
            }

            return null;
        }

        public bool TrySend(OracleSymbol a, OracleSymbol b)
        {
            int cost = GetCost(a, b);

            if (GetBlockReason(a, b) != null || !godManager.TrySpend(cost))
            {
                return false;
            }

            Tribe tribe = godManager.PlayerTribe;
            Human interpreter = GetInterpreter(tribe);
            OracleIntent intent = Interpret(tribe, interpreter, a, b, out string why);
            float strength = godManager.GetEffectMultiplier(GetTags(a, b, interpreter))
                * (tribe.TotalFood >= tribe.Population * config.SurplusFoodPerPerson ? 1f : config.NoSurplusStrength);

            tribe.ActiveOracle = intent;
            tribe.OracleDaysLeft = config.EffectDays;
            tribe.OracleStrength = strength;
            huntSince[tribe.Id] = false;
            foodSince[tribe.Id] = 0;

            string symbols = a == b ? $"{OracleText.Symbol(a)} 둘을" : $"{KoreanText.WaGwa(OracleText.Symbol(a))} {KoreanText.EulReul(OracleText.Symbol(b))}";
            string message = $"{KoreanText.EunNeun(interpreter.Name)} {symbols} 보았다. \"{OracleText.Intent(intent)}\" — {why}.";
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Oracle, message,
                tribeId: tribe.Id, humanId: interpreter.Id,
                intervention: DivineInterventionType.Oracle, interventionTargetId: interpreter.Id,
                interpretation: $"{OracleText.Intent(intent)} ({why})",
                changes: new[] { new SimulationEventChange("Belief", -cost) }));

            deliberationSystem?.AddTilt(tribe, OracleText.IntentLean(intent), config.DeliberationTilt * strength,
                $"{OracleText.Style(interpreter.InterpreterStyle)} {KoreanText.IGa(interpreter.Name)} \"{OracleText.Intent(intent)}\"라고 전했다",
                interpreter, DivineInterventionType.Oracle);

            OracleInterpreted?.Invoke(tribe, interpreter, intent, why);
            return true;
        }

        /// <summary>해석 테이블 + 부족 믿음 + 해석자 방식 → 뜻 하나(가중치 무작위). why = 사람이 읽는 이유.</summary>
        public OracleIntent Interpret(Tribe tribe, Human interpreter, OracleSymbol a, OracleSymbol b, out string why)
        {
            List<KeyValuePair<OracleIntent, float>> candidates = OracleConfig.GetCandidates(a, b);
            var weights = new float[candidates.Count];
            var reasons = new string[candidates.Count];
            float total = 0f;
            int best = 0;

            for (int i = 0; i < candidates.Count; i++)
            {
                OracleIntent intent = candidates[i].Key;
                float weight = candidates[i].Value;
                float topBelief = 0f;
                reasons[i] = "상징이 그렇게 말했다";

                for (int c = 0; c < tribe.BeliefContents.Count; c++)
                {
                    BeliefContent content = tribe.BeliefContents[c];

                    if (!content.Definition.Matches(OracleText.IntentTags(intent)))
                    {
                        continue;
                    }

                    float add = content.Strength / 100f * config.BeliefWeight;
                    weight += add;

                    if (add > topBelief)
                    {
                        topBelief = add;
                        reasons[i] = $"사람들이 \"{content.Name}\"고 믿기 때문이다";
                    }
                }

                if (StyleLikes(interpreter.InterpreterStyle, intent))
                {
                    weight += config.StyleBonus;

                    if (topBelief <= 0f)
                    {
                        reasons[i] = $"{OracleText.Style(interpreter.InterpreterStyle)}는 그런 뜻을 먼저 듣는다";
                    }
                }

                weights[i] = weight;

                if (weight > weights[best])
                {
                    best = i;
                }
            }

            // '신호 읽기' 재능이 있으면 가장 그럴듯한 뜻을 더 자주 고른다.
            if (interpreter.Talent == HumanTalent.SignReading)
            {
                weights[best] *= config.SignReadingFocus * (interpreter.TalentGrade == TalentGrade.Outstanding ? 1.5f : 1f);
            }

            // 권능 "또렷한 징조"
            DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();

            if (divinity != null && divinity.HasPower(DivinePower.ClearSigns))
            {
                weights[best] *= divinity.Config.OracleFocusBonus;
            }

            for (int i = 0; i < weights.Length; i++)
            {
                total += weights[i];
            }

            double roll = random.NextDouble() * total;

            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];

                if (roll <= 0d)
                {
                    why = reasons[i];
                    return candidates[i].Key;
                }
            }

            why = reasons[weights.Length - 1];
            return candidates[weights.Length - 1].Key;
        }

        private static bool StyleLikes(InterpreterStyle style, OracleIntent intent)
        {
            switch (style)
            {
                case InterpreterStyle.Shaman: return intent == OracleIntent.Wait || intent == OracleIntent.Unite;
                case InterpreterStyle.Diviner: return intent == OracleIntent.Hunt || intent == OracleIntent.Gather || intent == OracleIntent.Seek;
                default: return false;
            }
        }

        // ---------- 실현 판정 재료 ----------

        private void HandleHuntSucceeded(Human hunter, Animal animal, int meat)
        {
            if (hunter.HasTribe && huntSince.ContainsKey(hunter.TribeId))
            {
                huntSince[hunter.TribeId] = true;
                foodSince[hunter.TribeId] += meat;
            }
        }

        private void HandleResourceHarvested(Human human, JobType type, int amount)
        {
            if ((type == JobType.GatherFood || type == JobType.Farm) && human.HasTribe && foodSince.ContainsKey(human.TribeId))
            {
                foodSince[human.TribeId] += amount;
            }
        }

        // ---------- 하루 ----------

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                CheckInterpreterBirth(tribe);

                if (tribe.ActiveOracle != OracleIntent.None && --tribe.OracleDaysLeft <= 0)
                {
                    ResolveProphecy(tribe);
                }
            }
        }

        private void CheckInterpreterBirth(Tribe tribe)
        {
            if (humanManager == null || tribe.BeliefContents.Count < config.InterpreterMinBeliefs || GetInterpreter(tribe) != null)
            {
                return;
            }

            Human best = null;
            float bestScore = float.MinValue;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.TribeId != tribe.Id || human.Id == tribe.LeaderId)
                {
                    continue;
                }

                float score = human.Belief + human.StrangeExperience + human.Trust * 0.2f;

                if (human.Talent == HumanTalent.SignReading)
                {
                    score += config.SignReadingBonus * (human.TalentGrade == TalentGrade.Outstanding ? 2f : 1f);
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = human;
                }
            }

            if (best == null)
            {
                return;
            }

            best.Role = HumanRole.Interpreter;
            best.InterpreterStyle = ChooseStyle(tribe);
            best.ChangeBelief(Mathf.Max(0, 60 - best.Belief));

            string style = OracleText.Style(best.InterpreterStyle);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.InterpreterBorn,
                $"사람들은 {KoreanText.IGa(best.Name)} 신호를 읽는다고 말하기 시작했다. 그들은 {KoreanText.EulReul(best.Name)} {KoreanText.IRa(style)} 불렀다.",
                tribeId: tribe.Id, humanId: best.Id, interpretation: style));
            InterpreterBorn?.Invoke(tribe, best);
        }

        /// <summary>꿈 태그 믿음이 짐승·하늘 태그 믿음보다 강하면 무당, 아니면 점술가.</summary>
        private static InterpreterStyle ChooseStyle(Tribe tribe)
        {
            float dream = 0f;
            float signs = 0f;

            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                BeliefContent content = tribe.BeliefContents[i];

                if (content.Definition.Matches(BeliefTag.Dream))
                {
                    dream += content.Strength;
                }

                if (content.Definition.Matches(BeliefTag.Animal | BeliefTag.Bird | BeliefTag.Deer | BeliefTag.Sky))
                {
                    signs += content.Strength;
                }
            }

            return dream > signs ? InterpreterStyle.Shaman : InterpreterStyle.Diviner;
        }

        private void ResolveProphecy(Tribe tribe)
        {
            OracleIntent intent = tribe.ActiveOracle;
            tribe.ActiveOracle = OracleIntent.None;
            tribe.OracleDaysLeft = 0;
            Human interpreter = GetInterpreter(tribe);
            huntSince.TryGetValue(tribe.Id, out bool hunted);
            foodSince.TryGetValue(tribe.Id, out int food);
            huntSince.Remove(tribe.Id);
            foodSince.Remove(tribe.Id);

            bool fulfilled;

            switch (intent)
            {
                case OracleIntent.Hunt:
                case OracleIntent.Fight:
                case OracleIntent.Seek:
                    fulfilled = hunted;
                    break;
                case OracleIntent.Gather:
                    fulfilled = food >= config.GatherFulfillFood;
                    break;
                default: // 견뎌라 · 함께하라 — 굶주리지 않고 기간을 넘겼다
                    fulfilled = tribe.TotalFood >= tribe.Population * 2;
                    break;
            }

            BeliefTag styleTag = interpreter != null && interpreter.InterpreterStyle == InterpreterStyle.Shaman ? BeliefTag.Dream : BeliefTag.Animal;
            string credit = fulfilled ? GiveCredit(tribe, interpreter) : "";

            if (fulfilled)
            {
                beliefSystem?.AddBelief(tribe, config.FulfilledBelief);
                interpreter?.ChangeTrust(config.FulfilledTrust);
                simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.ProphecyFulfilled,
                    $"\"{OracleText.Intent(intent)}\" — 말한 대로 되었다. 사람들은 공을 {credit}에게 돌렸다.",
                    tribeId: tribe.Id, humanId: interpreter != null ? interpreter.Id : SimulationIds.None,
                    intervention: DivineInterventionType.Oracle, interpretation: credit,
                    changes: new[] { new SimulationEventChange("Belief", config.FulfilledBelief) }));

                beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.OracleFulfilled, styleTag,
                    $"{(interpreter != null ? KoreanText.IGa(interpreter.Name) : "해석자가")} 전한 \"{OracleText.Intent(intent)}\"가 이루어졌다", interpreter);

                // 거듭 이루어지면(그 믿음이 한 번 이상 확인됨) 해석자 자체를 믿게 된다 — 해석자 통치(사회 체제 갈림길)의 바탕
                BeliefContent oracleBelief = tribe.FindBeliefByOrigin(BeliefOrigin.OracleFulfilled);

                if (oracleBelief != null && oracleBelief.ConfirmCount >= 1)
                {
                    beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.InterpreterTrusted,
                        $"{(interpreter != null ? interpreter.Name : "해석자")}의 말이 또 맞았다", interpreter);
                }
            }
            else
            {
                interpreter?.ChangeTrust(-config.FailedTrustLoss);
                beliefSystem?.Betray(tribe, BeliefOrigin.OracleFulfilled, config.FailedBeliefStrengthLoss, config.FailedBeliefLoss,
                    $"\"{OracleText.Intent(intent)}\" — 말한 일은 일어나지 않았다. 사람들은 {(interpreter != null ? interpreter.Name : "해석자")}의 말을 의심했다.",
                    interpreter);
            }

            ProphecyResolved?.Invoke(tribe, intent, fulfilled, credit);
        }

        /// <summary>
        /// 공이 돌아가는 곳(4.5) — 부족이 이미 믿는 것이 정한다. 조상 믿음 → 조상, 통치 믿음 → 지도자(권위 ↑), 무당 → 영, 그 밖 → 하늘.
        /// </summary>
        private string GiveCredit(Tribe tribe, Human interpreter)
        {
            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                if (tribe.BeliefContents[i].Definition.Matches(BeliefTag.Ancestor))
                {
                    return "조상";
                }
            }

            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                if (tribe.BeliefContents[i].Definition.Matches(BeliefTag.Rule))
                {
                    Human leader = tribeManager.GetLeader(tribe);
                    leader?.ChangeAuthority(2f);
                    return leader != null ? $"지도자 {leader.Name}" : "지도자";
                }
            }

            return interpreter != null && interpreter.InterpreterStyle == InterpreterStyle.Shaman ? "영" : "하늘";
        }
    }
}
