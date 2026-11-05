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
    /// 가호 — 한 사람(지금은 지도자)의 능력을 기간 한정으로 올린다 (GameConcept.md 4.3, 4.13, 6.2).
    ///
    /// 흐름: 플레이어가 가호를 내린다(믿음 소모 — 부족이 "통치"·"사냥" 태그 믿음을 믿으면 싸고 세다) → 즉시 효과
    /// (<see cref="BlessingConfig"/>의 Get* — JobAssignmentSystem·TribeManager가 읽는다) → DurationDays 동안 그 사람이 가져온
    /// 식량을 센다 → SuccessFood를 넘으면 **눈에 띄는 성공**: 신뢰·권위 ↑, "하늘이 지도자를 택한다"가 생기거나 확인된다.
    /// 성공 없이 끝나면 **믿음의 배신**: 믿음 ↓, 신뢰·권위 ↓, 그 믿음이 약해진다. 가호를 받은 채 죽으면 더 크게 흔들린다.
    ///
    /// 가호는 명령이 아니다. 받은 사람은 더 잘하게 될 뿐 무엇을 할지는 스스로 정한다 — 용맹의 가호를 받아도
    /// 근처에 사냥감이 없으면 사냥하지 않고, 그러면 가호는 실패로 끝난다. 그 위험을 보고 내리는 것이 플레이어의 판단이다.
    /// 플레이어가 가호로 지도자를 정하는 경로는 없다(3번 원칙 5) — 이미 사람들이 따르는 지도자에게만 내릴 수 있다.
    /// </summary>
    public class BlessingSystem : MonoBehaviour
    {
        [SerializeField] private BlessingConfig config;
        [SerializeField] private GodManager godManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private DeliberationSystem deliberationSystem;

        /// <summary>가호를 내림 (받은 사람).</summary>
        public event Action<Human> BlessingGranted;
        /// <summary>가호를 받은 사람이 눈에 띄게 성공함 (그 사람).</summary>
        public event Action<Human> BlessingSucceeded;
        /// <summary>가호가 실패로 끝남 (그 사람, 죽어서인가).</summary>
        public event Action<Human, bool> BlessingFailed;

        public const string NotEnoughBelief = "믿음이 모자란다";

        public BlessingConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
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
                jobAssignmentSystem.HuntSucceeded -= HandleHuntSucceeded;
                jobAssignmentSystem.ResourceHarvested -= HandleResourceHarvested;
            }
        }

        /// <summary>신격이 생기기 전까지의 임시 해금 — 첫 시련(첫 믿음)을 넘겼는가.</summary>
        /// <summary>신격 "정령"부터(4.9). 신격 시스템이 없으면 예전 임시 규칙(첫 시련 통과).</summary>
        public bool IsUnlocked
        {
            get
            {
                if (config == null)
                {
                    return false;
                }

                DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();

                if (divinity != null)
                {
                    return divinity.AtLeast(DivinityRank.Spirit);
                }

                return !config.RequireFirstTrial || (trialSystem != null && trialSystem.IsCompleted);
            }
        }

        /// <summary>이 가호 한 번의 비용 — 부족이 이미 믿는 것과 맞으면 싸다(4.2).</summary>
        public int GetCost(BlessingKind kind)
        {
            return godManager != null && config != null ? godManager.GetCost(config.Cost, BlessingConfig.GetTags(kind)) : 0;
        }

        /// <summary>내릴 수 없는 이유. 내릴 수 있으면 null.</summary>
        public string GetBlockReason(Human human, BlessingKind kind)
        {
            if (config == null)
            {
                return "가호를 내릴 수 없다";
            }

            if (!IsUnlocked)
            {
                return "아직 가호를 내릴 수 없다 — 신격 '정령'부터";
            }

            if (human == null || !human.IsAlive)
            {
                return "가호를 내릴 사람을 먼저 고르세요";
            }

            // 계승 숙고 중에는 후보에게도 내릴 수 있다 — 플레이어는 계승자를 정하지 못하고 기울일 뿐이다(4.13, 7.7)
            bool candidate = deliberationSystem != null && deliberationSystem.IsCandidate(human);

            // 주요 인물(사회가 인정한 사람)에게도 내릴 수 있다(4.3 "이후 주요 인물로 넓힌다", 7.9)
            if (config.LeaderOnly && !candidate && !human.IsMajorFigure && (tribeManager == null || !tribeManager.IsLeader(human)))
            {
                return "가호는 지도자·주요 인물(계승 중이면 후보)에게만 내릴 수 있다";
            }

            if (kind == BlessingKind.None)
            {
                return "가호의 종류를 고르세요";
            }

            if (human.HasBlessing)
            {
                return $"{KoreanText.EunNeun(human.Name)} 이미 {BlessingKindText.DisplayName(human.ActiveBlessing)}의 가호를 받고 있다";
            }

            if (godManager == null || !godManager.CanAfford(GetCost(kind)))
            {
                return NotEnoughBelief;
            }

            return null;
        }

        public bool TryGrant(Human human, BlessingKind kind)
        {
            int cost = GetCost(kind);

            if (GetBlockReason(human, kind) != null || !godManager.TrySpend(cost))
            {
                return false;
            }

            human.ClearBlessing();
            human.ActiveBlessing = kind;
            DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();
            human.BlessingDaysLeft = config.DurationDays
                + (divinity != null && divinity.HasPower(DivinePower.LastingBlessing) ? divinity.Config.BlessingDaysBonus : 0);
            human.BlessingStrength = godManager.GetEffectMultiplier(BlessingConfig.GetTags(kind))
                * (divinity != null && divinity.AtLeast(DivinityRank.TribalGod) ? divinity.Config.TribalGodBlessingMultiplier : 1f);

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Blessing,
                $"{KoreanText.EunNeun(human.Name)} 몸 안에서 {BlessingKindText.DisplayName(kind)}의 기운이 차오르는 것을 느꼈다.",
                tribeId: human.TribeId, humanId: human.Id,
                intervention: DivineInterventionType.Blessing, interventionTargetId: human.Id,
                interpretation: BlessingKindText.DisplayName(kind),
                changes: new[] { new SimulationEventChange("Belief", -cost) }));

            BlessingGranted?.Invoke(human);
            return true;
        }

        // ---------- 가호 동안 가져온 식량 ----------

        private void HandleHuntSucceeded(Human hunter, Animal animal, int meat)
        {
            AddFoodBrought(hunter, meat, "사냥감을 쓰러뜨렸다");
        }

        private void HandleResourceHarvested(Human human, JobType type, int amount)
        {
            if (type == JobType.GatherFood || type == JobType.Farm)
            {
                AddFoodBrought(human, amount, "먹을 것을 넉넉히 거두어 왔다");
            }
        }

        private void AddFoodBrought(Human human, int amount, string deed)
        {
            if (config == null || !human.HasBlessing || human.BlessingSucceeded || amount <= 0)
            {
                return;
            }

            human.BlessingFoodBrought += amount;

            if (human.BlessingFoodBrought >= config.SuccessFood)
            {
                Succeed(human, deed);
            }
        }

        /// <summary>
        /// 눈에 띄는 성공 — 사람들은 그가 특별하다고 믿게 된다(4.3). 신뢰·권위가 오르고 "하늘이 지도자를 택한다"가 생기거나 확인된다.
        /// 사람들이 플레이어를 몰라도 상관없다 — 공은 "하늘"로 돌아간다(공이 돌아가는 곳은 해석 테이블(M1)이 생기면 믿음에 따라 바뀐다).
        /// </summary>
        private void Succeed(Human human, string deed)
        {
            human.BlessingSucceeded = true;
            human.ChangeTrust(config.SuccessTrust);
            human.ChangeAuthority(config.SuccessAuthority);
            Tribe tribe = GetTribe(human);

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BlessingSucceeded,
                $"{BlessingKindText.DisplayName(human.ActiveBlessing)}의 기운을 입은 {KoreanText.IGa(human.Name)} {deed}. 사람들은 {KoreanText.EulReul(human.Name)} 다시 보았다.",
                tribeId: human.TribeId, humanId: human.Id,
                intervention: DivineInterventionType.Blessing, interventionTargetId: human.Id,
                interpretation: "하늘이 그를 택했다",
                changes: new[]
                {
                    new SimulationEventChange("Trust", config.SuccessTrust),
                    new SimulationEventChange("Authority", config.SuccessAuthority),
                }));

            beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.BlessedLeaderSucceeded, BlessingConfig.GetTags(human.ActiveBlessing),
                $"{BlessingKindText.DisplayName(human.ActiveBlessing)}의 기운을 입은 {KoreanText.IGa(human.Name)} {deed}", human);
            BlessingSucceeded?.Invoke(human);
        }

        // ---------- 하루 ----------

        private void HandleDayAdvanced(int day)
        {
            if (config == null || humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.HasBlessing)
                {
                    continue;
                }

                if (!human.IsAlive)
                {
                    Fail(human, died: true);
                    continue;
                }

                if (--human.BlessingDaysLeft > 0)
                {
                    continue;
                }

                if (!human.BlessingSucceeded)
                {
                    Fail(human, died: false);
                }
                else
                {
                    human.ClearBlessing(); // 성공한 가호는 조용히 끝난다 — 공은 이미 그 사람과 믿음에 남았다
                }
            }
        }

        /// <summary>믿음의 배신 — 가호를 받고도 아무것도 해내지 못했거나, 가호를 받은 채 죽었다(4.3 "위험", 4.13).</summary>
        private void Fail(Human human, bool died)
        {
            Tribe tribe = GetTribe(human);
            string blessing = BlessingKindText.DisplayName(human.ActiveBlessing);
            BeliefTag tags = BlessingConfig.GetTags(human.ActiveBlessing);
            float beliefLoss = died ? config.DeathBeliefLoss : config.FailureBeliefLoss;
            float strengthLoss = died ? config.DeathBeliefStrengthLoss : config.FailureBeliefStrengthLoss;

            string message = died
                ? $"{blessing}의 기운을 입었던 {KoreanText.IGa(human.Name)} 쓰러졌다. 사람들은 하늘이 그를 버렸다고 수군거렸다."
                : $"{KoreanText.IGa(human.Name)} 입었던 {blessing}의 기운이 다했다. 아무 일도 없었다. 사람들의 기대는 실망이 되었다.";

            if (!died)
            {
                human.ChangeTrust(-config.FailureTrustLoss);
                human.ChangeAuthority(-config.FailureAuthorityLoss);
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BlessingFailed, message,
                tribeId: human.TribeId, humanId: human.Id,
                intervention: DivineInterventionType.Blessing, interventionTargetId: human.Id,
                interpretation: died ? "하늘이 그를 버렸다" : "기대가 어긋났다",
                changes: died ? null : new[]
                {
                    new SimulationEventChange("Trust", -config.FailureTrustLoss),
                    new SimulationEventChange("Authority", -config.FailureAuthorityLoss),
                }));

            beliefSystem?.Betray(tribe, tags & BeliefTag.Rule, strengthLoss, beliefLoss,
                died ? $"가호를 받은 {KoreanText.IGa(human.Name)} 죽었다. 믿음이 흔들렸다." : $"가호를 받은 {KoreanText.IGa(human.Name)} 아무것도 해내지 못했다. 믿음이 흔들렸다.",
                human);

            human.ClearBlessing();
            BlessingFailed?.Invoke(human, died);
        }

        private Tribe GetTribe(Human human)
        {
            return tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
        }
    }
}
