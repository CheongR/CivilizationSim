using System;
using System.Collections.Generic;
using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 사회 체제 갈림길 (추장사회 입구, CLAUDE.md 5번 — 구현 계획 6단계 세부안을 앞당긴 것. 종료 지점이 아니다).
    ///
    /// 열리는 조건(전부, ⚠ 임시): 잉여가 며칠 이어짐(정주 → 잉여) + 지도자 권위(잉여 → 권력) + 인구 +
    /// **씨족을 넘어 공유되는 믿음**(부족 범위 믿음 하나가 강하고, 모든 씨족이 그 믿음을 깊이 나눔 — 6.3 묶는 힘).
    ///
    /// 열리면 숙고 "무엇으로 다스려질 것인가". 체제는 그 사회가 **어떤 믿음 위에서 다스려지는가**라서, 바탕 믿음이 있는 길만 열린다
    /// (바탕 믿음이 없어도 연결 성향이 높으면 열림, 아무 길도 없으면 성향이 가장 높은 길 하나 — 갈림길이 영영 막히지 않게).
    /// 잠긴 길도 조건과 함께 설명에 보여 준다. 부족이 정하고 신은 꿈·가호·신탁으로 기울일 뿐이다(원칙 3).
    /// 정해지면 Tribe.SocialSystem + 로그 + 시련 보고 + <see cref="SystemChosen"/>(갈림길 결과 화면).
    /// </summary>
    public class CrossroadsSystem : MonoBehaviour
    {
        public const string Topic = "crossroads";

        [SerializeField] private CrossroadsConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private ClanSystem clanSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private TrialBoardSystem trialBoardSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private readonly Dictionary<int, int> surplusStreak = new Dictionary<int, int>();
        private readonly HashSet<int> opened = new HashSet<int>();

        /// <summary>부족이 체제를 정함 (부족, 체제) — 갈림길 결과 화면이 받는다.</summary>
        public event Action<Tribe, SocialSystem> SystemChosen;

        public CrossroadsConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            clanSystem = clanSystem != null ? clanSystem : FindAnyObjectByType<ClanSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            trialBoardSystem = trialBoardSystem != null ? trialBoardSystem : FindAnyObjectByType<TrialBoardSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;
        }

        public bool IsOpened(Tribe tribe) => tribe != null && opened.Contains(tribe.Id);
        public int GetSurplusStreak(Tribe tribe) => tribe != null && surplusStreak.TryGetValue(tribe.Id, out int days) ? days : 0;

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || deliberationSystem == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                // 수치 부족은 숙고하지 않는다(그들의 결정은 수치) — 갈림길도 개별 유닛 부족만
                if (tribe.IsNumeric || tribe.Dissolved || tribe.SocialSystem != SocialSystem.None)
                {
                    continue;
                }

                bool surplus = tribe.Population > 0 && tribe.TotalFood >= tribe.Population * config.SurplusFoodPerPerson;
                surplusStreak[tribe.Id] = surplus ? GetSurplusStreak(tribe) + 1 : 0;

                if (!opened.Contains(tribe.Id) && !deliberationSystem.HasTopic(tribe, Topic) && ConditionsMet(tribe))
                {
                    Open(tribe);
                }
            }
        }

        // ---------- 조건 ----------

        /// <summary>갈림길 조건을 사람이 읽는 줄로 — HUD에 보여 준다. 조건이 다 차면 true.</summary>
        public bool DescribeConditions(Tribe tribe, StringBuilder builder)
        {
            if (config == null || tribe == null)
            {
                return false;
            }

            Human leader = tribeManager != null ? tribeManager.GetLeader(tribe) : null;
            float authority = leader != null ? leader.Authority : 0f;
            BeliefContent shared = FindStrongestTribeBelief(tribe);
            float minDepth = MinClanDepth(tribe);
            bool all = true;

            all &= Line(builder, GetSurplusStreak(tribe) >= config.SurplusDays, $"잉여 {GetSurplusStreak(tribe)}/{config.SurplusDays}일");
            all &= Line(builder, authority >= config.LeaderAuthority, $"지도자 권위 {authority:0}/{config.LeaderAuthority:0}");
            all &= Line(builder, tribe.Population >= config.Population, $"인구 {tribe.Population}/{config.Population}");
            all &= Line(builder, shared != null && shared.Strength >= config.SharedBeliefStrength,
                $"함께 믿는 것 {(shared != null ? shared.Strength : 0f):0}/{config.SharedBeliefStrength:0}");
            all &= Line(builder, minDepth >= config.ClanDepth, $"씨족마다 믿음 깊이 {minDepth:0}/{config.ClanDepth:0}");
            return all;
        }

        private static bool Line(StringBuilder builder, bool met, string text)
        {
            builder?.Append(met ? " ✓" : " ·").Append(text);
            return met;
        }

        private bool ConditionsMet(Tribe tribe) => DescribeConditions(tribe, null);

        private BeliefContent FindStrongestTribeBelief(Tribe tribe)
        {
            BeliefContent best = null;

            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                BeliefContent content = tribe.BeliefContents[i];

                if (content.Scope == BeliefScope.Tribe && (best == null || content.Strength > best.Strength))
                {
                    best = content;
                }
            }

            return best;
        }

        /// <summary>가장 얕게 믿는 씨족의 평균 믿음 공유 깊이. 씨족이 없으면 부족 평균.</summary>
        private float MinClanDepth(Tribe tribe)
        {
            if (clanSystem == null)
            {
                return 0f;
            }

            if (tribe.Clans.Count == 0)
            {
                return clanSystem.AverageDepth(tribe, SimulationIds.None);
            }

            float min = float.MaxValue;

            for (int i = 0; i < tribe.Clans.Count; i++)
            {
                if (clanSystem.GetMembers(tribe.Clans[i]).Count > 0)
                {
                    min = Mathf.Min(min, clanSystem.AverageDepth(tribe, tribe.Clans[i].Id));
                }
            }

            return min == float.MaxValue ? 0f : min;
        }

        // ---------- 체제 ----------

        /// <summary>이 체제의 바탕 믿음 중 가장 강한 것(없으면 null).</summary>
        public BeliefContent GetBasis(Tribe tribe, SocialSystemDefinition definition)
        {
            BeliefContent best = null;

            for (int i = 0; i < definition.basisOrigins.Count; i++)
            {
                BeliefContent content = tribe.FindBeliefByOrigin(definition.basisOrigins[i]);

                if (content != null && (best == null || content.Strength > best.Strength))
                {
                    best = content;
                }
            }

            return best;
        }

        private bool IsUnlocked(Tribe tribe, SocialSystemDefinition definition)
        {
            if (definition.requiresInterpreter && (oracleSystem == null || oracleSystem.GetInterpreter(tribe) == null))
            {
                return false;
            }

            BeliefContent basis = GetBasis(tribe, definition);
            return (basis != null && basis.Strength >= config.BasisUnlockStrength)
                || (definition.trait != TraitAxis.None && SocialSystemText.TraitValue(tribe, definition.trait) >= config.TraitUnlock);
        }

        private float NaturalScore(Tribe tribe, SocialSystemDefinition definition)
        {
            BeliefContent basis = GetBasis(tribe, definition);
            return (basis != null ? basis.Strength / config.BasisScoreDivisor : 0f)
                + SocialSystemText.TraitValue(tribe, definition.trait) / 100f;
        }

        private void Open(Tribe tribe)
        {
            var unlocked = new List<SocialSystemDefinition>();
            var locked = new List<SocialSystemDefinition>();

            for (int i = 0; i < config.Systems.Count; i++)
            {
                (IsUnlocked(tribe, config.Systems[i]) ? unlocked : locked).Add(config.Systems[i]);
            }

            if (unlocked.Count == 0)
            {
                // 아무 길도 열리지 않았다 — 사람들이 아는 유일한 길(연결 성향이 가장 높은 것)로. 갈림길이 영영 막히지 않게.
                SocialSystemDefinition fallback = null;

                for (int i = 0; i < locked.Count; i++)
                {
                    if (locked[i].requiresInterpreter) continue;

                    if (fallback == null || SocialSystemText.TraitValue(tribe, locked[i].trait) > SocialSystemText.TraitValue(tribe, fallback.trait))
                    {
                        fallback = locked[i];
                    }
                }

                if (fallback == null)
                {
                    return;
                }

                locked.Remove(fallback);
                unlocked.Add(fallback);
            }

            opened.Add(tribe.Id);

            var description = new StringBuilder("무엇으로 다스려질 것인가.");

            if (locked.Count > 0)
            {
                description.Append("\n닫힌 길: ");

                for (int i = 0; i < locked.Count; i++)
                {
                    SocialSystemDefinition definition = locked[i];
                    description.Append(i > 0 ? " / " : "").Append(SocialSystemText.Name(definition.system))
                        .Append("(\"").Append(definition.basisText).Append("\"");

                    if (definition.trait != TraitAxis.None)
                    {
                        description.Append(" 또는 ").Append(SocialSystemText.Trait(definition.trait)).Append(' ').Append(config.TraitUnlock);
                    }

                    if (definition.requiresInterpreter)
                    {
                        description.Append(" + 해석자");
                    }

                    description.Append(')');
                }
            }

            var deliberation = new Deliberation
            {
                Topic = Topic,
                Title = "갈림길",
                Description = description.ToString(),
            };

            for (int i = 0; i < unlocked.Count; i++)
            {
                SocialSystemDefinition definition = unlocked[i];
                deliberation.Options.Add(new DeliberationOption
                {
                    Key = definition.system.ToString(),
                    Label = definition.label,
                    Leans = definition.leans,
                    BaseScore = 1f,
                    ExtraScore = t => NaturalScore(t, definition),
                    OnChosen = t => Choose(t, definition),
                });
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.CrossroadsOpened,
                $"{KoreanText.EunNeun(tribe.Name)} 갈림길에 섰다 — 이제 무엇으로 다스려질지 정해야 한다.", tribeId: tribe.Id));
            deliberationSystem.TryStart(tribe, deliberation, config.DeliberationDays);
        }

        private void Choose(Tribe tribe, SocialSystemDefinition definition)
        {
            tribe.SocialSystem = definition.system;

            switch (definition.trait)
            {
                case TraitAxis.Militancy: tribe.ChangeMilitancy(config.ChosenTraitBonus); break;
                case TraitAxis.Cohesion: tribe.ChangeCohesion(config.ChosenTraitBonus); break;
                case TraitAxis.Tradition: tribe.ChangeTradition(config.ChosenTraitBonus); break;
            }

            // 체제는 바탕 믿음 위에 선다 — 그 믿음이 확인된다(없던 경우엔 첫 계기의 믿음이 생긴다)
            BeliefContent basis = GetBasis(tribe, definition);
            BeliefOrigin origin = basis != null ? basis.Definition.Origin : definition.basisOrigins.Count > 0 ? definition.basisOrigins[0] : BeliefOrigin.CrisisOvercome;

            if (definition.basisOrigins.Count > 0)
            {
                beliefSystem?.BirthOrConfirm(tribe, origin, $"{KoreanText.EulReul(SocialSystemText.Name(definition.system))} 세웠다", tribeManager?.GetLeader(tribe));
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.SocialSystemChosen,
                $"{KoreanText.EunNeun(tribe.Name)} {KoreanText.EuRo(SocialSystemText.Name(definition.system))} 다스려지기로 했다.", tribeId: tribe.Id, decision: definition.system.ToString()));

            if (tribe.IsPlayerControlled)
            {
                trialBoardSystem?.Report(TrialGoal.SocialSystemChosen);
            }

            SystemChosen?.Invoke(tribe, definition.system);
        }
    }
}
