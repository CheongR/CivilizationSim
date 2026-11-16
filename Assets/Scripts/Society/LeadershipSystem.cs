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
    /// 집단 내 신뢰도(<see cref="Human.Trust"/>)와 지도자 선정 (GameConcept.md 4.13, 7.7, 7.9).
    ///
    /// **지도자는 부족에서 신뢰가 가장 높은 사람이다.** 신뢰는 행적으로 오른다:
    /// - 재능: 지도력·언변은 시작 신뢰가 높고, 오르는 양에 배율이 붙는다(사냥 재능은 사냥 행적에만).
    /// - 위기의 공: 부족이 굶주릴 때 사냥에 성공하거나 먹을 것을 구해 오면 크게 오른다.
    /// - 플레이어의 개입이 만든 결과: 빙의한 무리를 사냥하거나 용기의 꿈대로 사냥에 성공하면 추가로 오른다.
    ///   플레이어는 지도자를 지정할 수 없다(CLAUDE.md 3번 원칙 5) — 누군가를 도와 공을 세우게 할 수 있을 뿐이고,
    ///   그 공을 보고 사람들이 따르기로 한다. 무리하게 멀리 보낸 사냥이 실패하면 오히려 신뢰가 깎인다.
    /// 지도자는 부족이 굶주리는 날마다 신뢰를 잃고, 다른 사람이 ChallengeMargin 이상 앞선 상태가
    /// ChallengeDays 동안 이어지면 지도자가 바뀐다.
    ///
    /// ⚠ 임시: 교체는 지금 자동이다. M1에서 계승 사건·부족의 숙고(4.4, 7.7)로 바꾼다.
    /// 지도자 효과(시야의 근원, 꿈 효과 배율, 숙고에서 의견 가중치)는 이 시스템 밖에서 <see cref="IsLeader"/>로 붙인다.
    /// </summary>
    public class LeadershipSystem : MonoBehaviour
    {
        [SerializeField] private TrustConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;

        private System.Random random;
        private static readonly int TalentKindCount = Enum.GetValues(typeof(HumanTalent)).Length;

        // 사람별 오늘 "굶주릴 때 채집"으로 오른 신뢰 — 하루 상한용
        private readonly Dictionary<int, float> feedGainToday = new Dictionary<int, float>();
        // 부족별 지금 도전 중인 사람과 이어진 날 수
        private readonly Dictionary<int, int> challengerByTribe = new Dictionary<int, int>();
        private readonly Dictionary<int, int> challengeDaysByTribe = new Dictionary<int, int>();

        /// <summary>지도자가 정해지거나 바뀜: (부족, 새 지도자, 이전 지도자 — 처음이면 null).</summary>
        public event Action<Tribe, Human, Human> LeaderChanged;

        public TrustConfig Config => config;

        private void Awake()
        {
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            random = new System.Random(config != null ? config.TalentSeed : 0);
        }

        /// <summary>
        /// 권위 획득: 인구 × 만족도에 비례해 날마다 쌓이고, 창고에 먹을 것이 남으면 더 쌓인다. 권위는 지도자 개인의 수치라 지도자에게 쌓인다.
        /// 1층(TribeManager)이 하루치 필요를 치른 뒤 보내는 신호(NeedsTicked)를 받아 2층에서 올린다.
        /// </summary>
        private void ApplyAuthorityGain(Tribe tribe)
        {
            TraitsAuthorityConfig authority = tribeManager != null ? tribeManager.AuthorityConfig : null;
            Human leader = tribeManager != null ? tribeManager.GetLeader(tribe) : null;

            if (authority == null || leader == null)
            {
                return;
            }

            leader.ChangeAuthority(authority.AuthorityGainPerPopulationPerDay * tribe.Population * (tribe.Satisfaction / 100f));

            if (tribe.TotalFood >= tribe.Population * authority.FoodSurplusMultiplier)
            {
                leader.ChangeAuthority(authority.AuthorityBonusOnSurplusPerDay);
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
                tribeManager.NeedsTicked += ApplyAuthorityGain;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded += HandleHuntSucceeded;
                jobAssignmentSystem.HuntFailed += HandleHuntFailed;
                jobAssignmentSystem.ResourceHarvested += HandleResourceHarvested;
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
                tribeManager.NeedsTicked -= ApplyAuthorityGain;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded -= HandleHuntSucceeded;
                jobAssignmentSystem.HuntFailed -= HandleHuntFailed;
                jobAssignmentSystem.ResourceHarvested -= HandleResourceHarvested;
            }
        }

        private int Day => simulationManager != null ? simulationManager.CurrentDay : 0;

        public Human GetLeader(Tribe tribe)
        {
            return tribe != null && tribe.HasLeader && humanManager != null ? humanManager.GetHuman(tribe.LeaderId) : null;
        }

        public bool IsLeader(Human human)
        {
            return tribeManager != null && tribeManager.IsLeader(human);
        }

        /// <summary>
        /// 재능이 없는 사람에게 재능·초기 신뢰를 주고, 지도자가 없는 부족에 지도자를 세운다.
        /// SimulationManager가 시작 유닛과 부족을 만든 직후 부른다 — 첫날부터 지도자가 있게.
        /// </summary>
        public void EvaluateNow()
        {
            AssignMissingTalents();

            if (tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                EnsureLeader(tribes[i]);
            }
        }

        private void HandleDayAdvanced(int day)
        {
            feedGainToday.Clear();
            AssignMissingTalents();
            DecayTrust();

            if (tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                Human leader = GetLeader(tribe);

                if (config != null && leader != null && leader.IsAlive && IsStarving(tribe, 0))
                {
                    leader.ChangeTrust(-config.LeaderStarvingLossPerDay);
                }

                EnsureLeader(tribe);
                UpdateChallenge(tribe);
            }
        }

        private void AssignMissingTalents()
        {
            if (humanManager == null || config == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.TalentAssigned || !human.IsAlive)
                {
                    continue;
                }

                // HumanTalent.None(0)은 빼고 고른다 — 누구나 숨은 재능 하나는 있다(7.9, M0는 한 사람당 하나).
                human.Talent = (HumanTalent)random.Next(1, TalentKindCount);
                human.TalentGrade = random.NextDouble() < config.OutstandingChance ? TalentGrade.Outstanding : TalentGrade.Ordinary;
                float initial = config.InitialTrustMin + (float)random.NextDouble() * (config.InitialTrustMax - config.InitialTrustMin);
                human.Trust = 0f;
                human.ChangeTrust(initial + config.GetInitialBonus(human));
                human.TalentAssigned = true;
            }
        }

        /// <summary>행적은 시간이 지나면 잊힌다 — DecayFloor 위에 있는 신뢰만 천천히 내려간다.</summary>
        private void DecayTrust()
        {
            if (humanManager == null || config == null || config.DailyDecay <= 0f)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.Trust > config.DecayFloor)
                {
                    human.Trust = Mathf.Max(config.DecayFloor, human.Trust - config.DailyDecay);
                }
            }
        }

        /// <summary>
        /// 지도자가 죽으면 부를 계승 처리(SuccessionSystem). true를 돌려주면 계승 숙고가 시작된 것이라 여기서는 지도자를 세우지 않는다.
        /// 비어 있으면 예전처럼 신뢰가 가장 높은 사람이 바로 잇는다.
        /// </summary>
        public Func<Tribe, Human, bool> SuccessionHandler;

        /// <summary>계승 숙고가 정한 사람을 지도자로 세운다.</summary>
        public void SetLeaderBySuccession(Tribe tribe, Human newLeader, Human previous, string message)
        {
            tribe.SuccessionPending = false;
            SetLeader(tribe, newLeader, previous, SimulationEventType.LeaderReplaced, message);
        }

        /// <summary>지도자가 없거나 죽었거나 부족을 떠났으면 신뢰가 가장 높은 사람을 세운다(계승 숙고가 있으면 그쪽으로 넘긴다).</summary>
        private void EnsureLeader(Tribe tribe)
        {
            Human leader = GetLeader(tribe);

            if (tribe.SuccessionPending || (leader != null && leader.IsAlive && leader.TribeId == tribe.Id))
            {
                return;
            }

            if (leader != null && SuccessionHandler != null && SuccessionHandler(tribe, leader))
            {
                tribe.SuccessionPending = true;
                tribe.LeaderId = SimulationIds.None;
                return;
            }

            Human best = FindMostTrusted(tribe, SimulationIds.None);

            if (best == null)
            {
                tribe.LeaderId = SimulationIds.None;
                return;
            }

            string message = leader == null
                ? $"사람들은 {KoreanText.EulReul(best.Name)} 따르기 시작했다. {KoreanText.EunNeun(best.Name)} {tribe.Name}의 첫 지도자다."
                : $"{KoreanText.IGa(leader.Name)} 떠난 자리를 {KoreanText.IGa(best.Name)} 이었다.";
            SetLeader(tribe, best, leader, leader == null ? SimulationEventType.LeaderChosen : SimulationEventType.LeaderReplaced, message);
        }

        /// <summary>
        /// 지도자에 대한 도전을 처리(SuccessionSystem). (부족, 지도자, 도전자) — true면 도전 사건(숙고)을 맡은 것이라 여기서는 바꾸지 않는다.
        /// 비어 있으면 예전처럼 바로 교체한다.
        /// </summary>
        public Func<Tribe, Human, Human, bool> ChallengeHandler;

        /// <summary>도전 사건이 고른 도전자를 지도자로 세운다.</summary>
        public void SetLeaderByChallenge(Tribe tribe, Human challenger, Human previous, string message)
        {
            SetLeader(tribe, challenger, previous, SimulationEventType.LeaderReplaced, message);
        }

        /// <summary>
        /// 지도자보다 ChallengeMargin 이상 신뢰가 높은 사람이 ChallengeDays 동안 같은 사람으로 이어지면 **도전 사건**이 일어난다
        /// (GameConcept.md 4.14 ① 경쟁자를 키운다 — 플레이어는 도전자에게 꿈·가호를 몰아줄 수 있을 뿐, 끌어내리지는 못한다). 2026-10-30: 자동 교체에서 바꿈.
        /// </summary>
        private void UpdateChallenge(Tribe tribe)
        {
            Human leader = GetLeader(tribe);

            if (config == null || leader == null || tribe.SuccessionPending)
            {
                return;
            }

            Human challenger = FindMostTrusted(tribe, leader.Id);

            if (challenger == null || challenger.Trust < leader.Trust + config.ChallengeMargin)
            {
                challengerByTribe.Remove(tribe.Id);
                challengeDaysByTribe.Remove(tribe.Id);
                return;
            }

            int days = challengerByTribe.TryGetValue(tribe.Id, out int previousChallenger) && previousChallenger == challenger.Id
                ? challengeDaysByTribe[tribe.Id] + 1
                : 1;
            challengerByTribe[tribe.Id] = challenger.Id;
            challengeDaysByTribe[tribe.Id] = days;

            if (days < config.ChallengeDays)
            {
                return;
            }

            challengerByTribe.Remove(tribe.Id);
            challengeDaysByTribe.Remove(tribe.Id);

            if (ChallengeHandler != null && ChallengeHandler(tribe, leader, challenger))
            {
                return;
            }

            SetLeader(tribe, challenger, leader, SimulationEventType.LeaderReplaced,
                $"사람들은 이제 {KoreanText.EulReul(leader.Name)} 두고 {KoreanText.EulReul(challenger.Name)} 따른다.");
        }

        /// <summary>신뢰가 가장 높은 살아있는 부족원(같으면 id가 작은 사람). <paramref name="excludeId"/>는 뺀다.</summary>
        private Human FindMostTrusted(Tribe tribe, int excludeId)
        {
            if (humanManager == null)
            {
                return null;
            }

            Human best = null;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.TribeId != tribe.Id || human.Id == excludeId
                    || (populationGrowthSystem != null && populationGrowthSystem.IsChild(human)))
                {
                    continue; // 아이는 지도자가 될 수 없다
                }

                if (best == null || human.Trust > best.Trust)
                {
                    best = human;
                }
            }

            return best;
        }

        private void SetLeader(Tribe tribe, Human newLeader, Human previous, SimulationEventType type, string message)
        {
            tribe.LeaderId = newLeader.Id;
            simulationManager?.RecordEvent(new SimulationEvent(Day, type, message,
                tribeId: tribe.Id, humanId: newLeader.Id,
                changes: new[] { new SimulationEventChange("Trust", Mathf.RoundToInt(newLeader.Trust)) }));
            LeaderChanged?.Invoke(tribe, newLeader, previous);
        }

        private void HandleHuntSucceeded(Human hunter, Animal animal, int meat)
        {
            if (config == null)
            {
                return;
            }

            // 고기는 이 이벤트 전에 이미 창고에 들어갔다 — "사냥 전에 굶주리고 있었나"를 본다.
            bool starving = IsStarving(GetTribe(hunter), meat);
            float gain = starving ? config.HuntSuccessWhileStarving : config.HuntSuccess;
            string reason = starving ? "굶주린 사람들에게 고기를 가져왔다" : "사냥에 성공했다";

            int targetId = SimulationIds.None;
            DivineInterventionType intervention = awarenessSystem != null
                ? awarenessSystem.ClassifyHunt(hunter, animal, out targetId)
                : DivineInterventionType.None;

            if (intervention == DivineInterventionType.Possession)
            {
                gain += config.LedByGodHuntBonus;
                reason += " — 짐승이 그를 이끈 것 같았다";
            }
            else if (intervention == DivineInterventionType.Dream)
            {
                gain += config.CourageDreamHuntBonus;
                reason += " — 꿈을 따라 멀리 가서 해냈다";
            }

            ApplyDeed(hunter, gain * config.GetGainMultiplier(hunter, isHuntDeed: true), reason, intervention, targetId);
        }

        private void HandleHuntFailed(Human hunter, Animal animal)
        {
            if (config == null || config.HuntFailed <= 0f)
            {
                return;
            }

            // 실패에는 재능 배율을 곱하지 않는다 — 재능은 공을 더 빛나게 할 뿐 실패를 덮지 않는다.
            DivineInterventionType intervention = hunter.ActiveDream == DreamEmotion.Courage ? DivineInterventionType.Dream : DivineInterventionType.None;
            ApplyDeed(hunter, -config.HuntFailed, "쫓던 짐승을 놓쳤다", intervention,
                intervention == DivineInterventionType.Dream ? hunter.Id : SimulationIds.None);
        }

        private void HandleResourceHarvested(Human human, JobType type, int amount)
        {
            if (config == null || amount <= 0 || (type != JobType.GatherFood && type != JobType.Farm))
            {
                return;
            }

            if (!IsStarving(GetTribe(human), amount))
            {
                return;
            }

            feedGainToday.TryGetValue(human.Id, out float gainedToday);
            float gain = Mathf.Min(config.FeedWhileStarving * config.GetGainMultiplier(human, isHuntDeed: false),
                config.FeedWhileStarvingDailyCap - gainedToday);

            if (gain <= 0f)
            {
                return;
            }

            feedGainToday[human.Id] = gainedToday + gain;
            human.ChangeTrust(gain); // 작은 행적이라 로그에는 남기지 않는다(사냥만 기록)
        }

        private void ApplyDeed(Human human, float delta, string reason, DivineInterventionType intervention, int targetId)
        {
            if (Mathf.Approximately(delta, 0f))
            {
                return;
            }

            float before = human.Trust;
            human.ChangeTrust(delta);
            int shown = Mathf.RoundToInt(human.Trust - before);
            string message = delta > 0f
                ? $"사람들은 {KoreanText.EulReul(human.Name)} 더 믿게 되었다 — {reason}. 신뢰 {human.Trust:0}."
                : $"{KoreanText.EunNeun(human.Name)} 체면을 잃었다 — {reason}. 신뢰 {human.Trust:0}.";

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Deed, message,
                tribeId: human.TribeId, humanId: human.Id, intervention: intervention, interventionTargetId: targetId,
                interpretation: reason,
                changes: new[] { new SimulationEventChange("Trust", shown) }));
        }

        private Tribe GetTribe(Human human)
        {
            return tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
        }

        /// <summary>
        /// 부족이 굶주리는가 — JobAssignmentSystem·AwarenessSystem과 같은 기준(BehaviorConfig.StarvingFoodPerPerson).
        /// <paramref name="justAdded"/>는 방금 창고에 들어간 양: 그걸 빼고 "들어오기 전"을 본다.
        /// </summary>
        private bool IsStarving(Tribe tribe, int justAdded)
        {
            if (tribe == null || behaviorConfig == null)
            {
                return false;
            }

            return tribe.TotalFood - justAdded < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
        }
    }
}
