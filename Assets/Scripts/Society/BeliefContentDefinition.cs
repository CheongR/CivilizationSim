using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>믿음 내용이 생겨나는 계기. M0는 세 가지, M1 가호에서 하나 더 — M1에서 질병·전승·외부 접촉 등이 붙는다.</summary>
    public enum BeliefOrigin
    {
        /// <summary>플레이어가 빙의한 무리를 따라간 사냥이 누군가의 "알아차림"으로 이어짐.</summary>
        PossessionLedHunt,
        /// <summary>꿈을 꾼 사람이 좋은 결과를 내고 "알아차림"으로 이어짐.</summary>
        DreamPaidOff,
        /// <summary>부족이 며칠 동안의 굶주림을 함께 넘김 — 플레이어가 개입하지 않아도 생긴다.</summary>
        CrisisOvercome,
        /// <summary>가호를 받은 지도자가 눈에 띄게 성공함 — "하늘이 그를 택했다"(4.3, 2026-10-28).</summary>
        BlessedLeaderSucceeded,
        /// <summary>해석자가 전한 신탁이 이루어짐 — 무당이면 "영이 무당의 입을 빌려 말한다", 점술가면 "징후를 읽으면 길이 보인다".</summary>
        OracleFulfilled,
        // ---- 2026-10-28 믿음 내용 확장(M1 30개 안팎). 각 계기는 그 시스템이 BeliefSystem.BirthOrConfirm으로 부른다 ----
        FarmingChosen,        // 숙고에서 농경을 택함
        ForagingChosen,       // 숙고에서 수렵채집을 지킴
        StorehouseBuilt,      // 첫 창고가 섬
        HearthBuilt,          // 첫 거주지가 섬
        FirstDeath,           // 부족에서 처음 사람이 죽음 (이후 죽음은 확인)
        ToolAdvanced,         // 도구 단계가 오름
        LeaderReplaced,       // 지도자가 바뀜(신뢰 역전)
        DiseaseIsolated,      // 질병 숙고 — 격리
        DiseaseRitual,        // 질병 숙고 — 의식
        DiseaseEndured,       // 질병 숙고 — 견딘다
        SuccessionByStrength, // 계승 — 힘겨루기
        SuccessionByAge,      // 계승 — 연장자
        SuccessionByOmen,     // 계승 — 징조
        ClanBond,             // 씨족이 생김
        ConquestVictory,      // 정복에 이김
        PeacefulAbsorption,   // 회유로 흡수
        ForeignBelief,        // 흡수한 사람들이 가져온 생각
        MeritRecognized,      // 평민이 공을 세워 인정받음
        BirthRight,           // 인물의 자식이 지위를 이음
        SplitPrevented,       // 분열 숙고 — 막음
        SplitAllowed,         // 분열 숙고 — 보내 줌
        InterpreterTrusted,   // 해석자의 신탁이 거듭 이루어짐
        PlentyShared,         // 잉여가 며칠 이어짐
        WolvesTurnedAway,     // 다가오던 늑대 무리가 마을을 비켜 감(1단계 위기를 막음, 2026-10-30)
    }

    /// <summary>
    /// 믿음 내용 하나의 정의 (GameConcept.md 6.3 "손으로 만든 목록(ScriptableObject)"). 에셋 하나 = 믿음 하나.
    /// 이 에셋은 "무엇을 믿을 수 있는가"이고, 실제로 부족이 믿게 되면 <see cref="BeliefContent"/>(강도·생긴 날·이유)가 생긴다.
    /// 절차적 문장 생성은 하지 않는다. 이름은 기본 이름이고, 플레이어 지정 이름 칸은 명칭 기능을 만들 때 붙인다.
    /// 수치는 전부 임시값(13장 "믿음" 미확정).
    /// </summary>
    [CreateAssetMenu(fileName = "BeliefContent", menuName = "CivilizationSim/Belief Content")]
    public class BeliefContentDefinition : ScriptableObject
    {
        [Tooltip("기본 이름 — 사람들이 믿는 문장 그대로. 예: \"사슴이 굶주린 사람을 이끈다\"")]
        [SerializeField] private string displayName = "믿음";
        [SerializeField] private BeliefTag tags;
        [SerializeField] private BeliefOrigin origin;
        [Tooltip("플레이어의 개입에서 생긴 믿음인가. 첫 시련('사람들이 처음으로 무언가를 함께 믿게 하라')은 이런 믿음만 센다 — 플레이어가 개입하지 않아도 생기는 믿음으로 시련이 저절로 끝나지 않게.")]
        [SerializeField] private bool bornFromIntervention = true;

        [Header("강도 (0~100)")]
        [SerializeField, Range(1f, 100f)] private float initialStrength = 40f;
        [Tooltip("같은 일이 다시 일어나 믿음이 확인될 때마다 오르는 강도.")]
        [SerializeField, Min(0f)] private float confirmStrengthGain = 10f;
        [Tooltip("이 날 수 동안 한 번도 확인되지 않으면 잊히기 시작한다.")]
        [SerializeField, Min(1)] private int forgetAfterDays = 30;
        [Tooltip("잊히기 시작한 뒤 하루마다 줄어드는 강도. 0이 되면 사라진다(망각).")]
        [SerializeField, Min(0f)] private float forgetPerDay = 0.5f;

        [Header("효과")]
        [Tooltip("태그가 맞는 개입의 비용 배율(강도 100일 때). 강도에 비례해 1에서 이 값으로 내려간다.")]
        [SerializeField, Range(0.1f, 1f)] private float matchingCostMultiplier = 0.5f;
        [Tooltip("태그가 맞는 개입의 효과 배율(강도 100일 때). 예: \"꿈은 뜻이 있다\"면 꿈의 행동 가중치가 세진다.")]
        [SerializeField, Min(1f)] private float matchingEffectMultiplier = 1.3f;
        [Tooltip("하루마다 믿음(자원)에 보태는 양 x 강도/100. 함께 믿고 전하는 것 자체가 힘이다(4.6 '전승').")]
        [SerializeField, Min(0f)] private float dailyBeliefGain = 1.5f;
        [Tooltip("확인될 때 믿음(자원)이 한 번에 오르는 양 — '믿음대로 했더니 맞았다'(4.6).")]
        [SerializeField, Min(0f)] private float confirmBeliefGain = 6f;
        [Tooltip("생겨날 때 성향에 주는 편향(6.1 '믿음 내용이 성향에 편향을 준다').")]
        [SerializeField] private int militancyBias;
        [SerializeField] private int cohesionBias;
        [SerializeField] private int traditionBias;
        [Tooltip("숙고에서 이 방향의 선택지를 지지한다(4.4 '부족은 믿음 내용에 따라 기본 결정으로 기운다'). 세기 = 강도/100 x DeliberationConfig.BeliefLeanWeight.")]
        [SerializeField] private DeliberationLean leanBias;
        [Tooltip("이 믿음을 가진 부족은 이 일을 더 한다(4.4/6.3 '행동 가중치'). 점수 = JobBonus x 강도/100. 0이면 효과 없음.")]
        [SerializeField] private CivilizationSim.Jobs.JobType jobBonusType;
        [SerializeField] private float jobBonus;
        [Tooltip("함께 믿기 어려운 믿음 — 이 믿음이 생기거나 확인되면 이 목록의 믿음이 약해진다(6.3 '충돌').")]
        [SerializeField] private System.Collections.Generic.List<BeliefContentDefinition> conflictsWith = new System.Collections.Generic.List<BeliefContentDefinition>();

        public string DisplayName => displayName;
        public BeliefTag Tags => tags;
        public BeliefOrigin Origin => origin;
        public bool BornFromIntervention => bornFromIntervention;
        public float InitialStrength => initialStrength;
        public float ConfirmStrengthGain => confirmStrengthGain;
        public int ForgetAfterDays => forgetAfterDays;
        public float ForgetPerDay => forgetPerDay;
        public float MatchingCostMultiplier => matchingCostMultiplier;
        public float MatchingEffectMultiplier => matchingEffectMultiplier;
        public float DailyBeliefGain => dailyBeliefGain;
        public float ConfirmBeliefGain => confirmBeliefGain;
        public int MilitancyBias => militancyBias;
        public int CohesionBias => cohesionBias;
        public int TraditionBias => traditionBias;
        public DeliberationLean LeanBias => leanBias;
        public CivilizationSim.Jobs.JobType JobBonusType => jobBonusType;
        public float JobBonus => jobBonus;
        public System.Collections.Generic.IReadOnlyList<BeliefContentDefinition> ConflictsWith => conflictsWith;

        /// <summary>두 믿음이 서로 충돌하는가(어느 쪽 목록에 있든).</summary>
        public bool ConflictsWithDefinition(BeliefContentDefinition other)
        {
            return other != null && (conflictsWith.Contains(other) || other.conflictsWith.Contains(this));
        }

        public bool Matches(BeliefTag interventionTags) => (tags & interventionTags) != 0;
    }
}
