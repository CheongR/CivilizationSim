using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 집단 내 신뢰도와 지도자 선정 튜닝 수치 한곳 (GameConcept.md 4.13, 7.9). 7번 원칙대로 코드에 상수로 박지 않는다.
    /// **전부 임시값**(13장 "지도자와 주요 인물" 미확정) — Play로 감을 보며 이 에셋만 고치면 된다.
    /// </summary>
    [CreateAssetMenu(fileName = "TrustConfig", menuName = "CivilizationSim/Config/Trust & Leadership")]
    public class TrustConfig : ScriptableObject
    {
        [Header("재능 배정 (처음 볼 때 한 번)")]
        [Tooltip("재능·초기 신뢰도를 정하는 난수 시드. 같은 시드면 같은 사람이 같은 재능을 받는다.")]
        [SerializeField] private int talentSeed = 4242;
        [Tooltip("재능이 '뛰어남' 등급으로 나올 확률. '대부분은 평범하고 드물게 뛰어나다'(7.9).")]
        [SerializeField, Range(0f, 1f)] private float outstandingChance = 0.15f;

        [Header("초기 신뢰도")]
        [SerializeField, Range(0f, 100f)] private float initialTrustMin = 15f;
        [SerializeField, Range(0f, 100f)] private float initialTrustMax = 35f;
        [Tooltip("지도력·언변 재능이 있으면 시작 신뢰도에 더한다(뛰어남이면 x OutstandingEffectScale). 사람을 이끄는 재능은 처음부터 눈에 띈다.")]
        [SerializeField, Min(0f)] private float socialTalentInitialBonus = 8f;

        [Header("행적 — 오르는 것")]
        [Tooltip("사냥 성공.")]
        [SerializeField, Min(0f)] private float huntSuccess = 5f;
        [Tooltip("부족이 굶주릴 때 사냥 성공하면 위 값 대신 이 값. 위기에서 공을 세운 사람이 눈에 띈다(7.9 '기회').")]
        [SerializeField, Min(0f)] private float huntSuccessWhileStarving = 12f;
        [Tooltip("굶주릴 때 먹을 것을 채집·수확해 오면 한 번마다.")]
        [SerializeField, Min(0f)] private float feedWhileStarving = 1f;
        [Tooltip("위 '굶주릴 때 채집'으로 하루에 오를 수 있는 최대치(한 사람당). 잦은 채집 한 번 한 번이 사냥만큼 크지 않게.")]
        [SerializeField, Min(0f)] private float feedWhileStarvingDailyCap = 3f;

        [Header("행적 — 플레이어의 개입이 만든 결과 (플레이어가 지도자를 기울이는 길)")]
        [Tooltip("플레이어가 빙의했던 무리를 그 사람이 사냥하면 추가로. 사람들은 '짐승이 그를 이끌었다'고 본다.")]
        [SerializeField, Min(0f)] private float ledByGodHuntBonus = 8f;
        [Tooltip("용기의 꿈을 꾼 사람이 사냥에 성공하면 추가로. '꿈을 따라 멀리 가서 해냈다'.")]
        [SerializeField, Min(0f)] private float courageDreamHuntBonus = 5f;

        [Header("행적 — 내려가는 것")]
        [Tooltip("쫓던 사냥감을 놓침(추격 시간 초과). 용기의 꿈으로 무리하게 멀리 나가면 이것도 늘어난다.")]
        [SerializeField, Min(0f)] private float huntFailed = 3f;
        [Tooltip("지도자는 부족이 굶주리는 날마다 신뢰를 잃는다 — 결과에 책임을 진다.")]
        [SerializeField, Min(0f)] private float leaderStarvingLossPerDay = 1f;
        [Tooltip("아무 일이 없으면 하루마다 이 값만큼 DecayFloor 쪽으로 내려간다. 행적은 시간이 지나면 잊힌다.")]
        [SerializeField, Min(0f)] private float dailyDecay = 0.2f;
        [SerializeField, Range(0f, 100f)] private float decayFloor = 20f;

        [Header("재능 효과 (신뢰가 오를 때 곱함)")]
        [Tooltip("지도력: 모든 행적에서 오르는 신뢰에 곱한다.")]
        [SerializeField, Min(1f)] private float leadershipGainMultiplier = 1.5f;
        [Tooltip("언변: 모든 행적에서 오르는 신뢰에 곱한다. 한 일을 사람들에게 잘 전한다.")]
        [SerializeField, Min(1f)] private float speechGainMultiplier = 1.25f;
        [Tooltip("사냥: 사냥 행적에서 오르는 신뢰에만 곱한다.")]
        [SerializeField, Min(1f)] private float huntingHuntGainMultiplier = 1.25f;
        [Tooltip("'뛰어남' 등급이면 재능 효과의 초과분을 이만큼 키운다. 예: 지도력 1.5 x 2 → 2.0배.")]
        [SerializeField, Min(1f)] private float outstandingEffectScale = 2f;

        [Header("지도자 교체 (⚠ 임시 — M1에서 계승·숙고 사건으로 바뀜)")]
        [Tooltip("지도자가 아닌 사람이 지도자보다 이만큼 이상 신뢰가 높으면 '도전'이 시작된다.")]
        [SerializeField, Min(0f)] private float challengeMargin = 10f;
        [Tooltip("도전이 이 날 수만큼 이어지면 그 사람이 새 지도자가 된다. 하루 반짝 앞선 것으로는 바뀌지 않게.")]
        [SerializeField, Min(1)] private int challengeDays = 5;

        public int TalentSeed => talentSeed;
        public float OutstandingChance => outstandingChance;

        public float InitialTrustMin => Mathf.Min(initialTrustMin, initialTrustMax);
        public float InitialTrustMax => Mathf.Max(initialTrustMin, initialTrustMax);
        public float SocialTalentInitialBonus => socialTalentInitialBonus;

        public float HuntSuccess => huntSuccess;
        public float HuntSuccessWhileStarving => huntSuccessWhileStarving;
        public float FeedWhileStarving => feedWhileStarving;
        public float FeedWhileStarvingDailyCap => feedWhileStarvingDailyCap;
        public float LedByGodHuntBonus => ledByGodHuntBonus;
        public float CourageDreamHuntBonus => courageDreamHuntBonus;

        public float HuntFailed => huntFailed;
        public float LeaderStarvingLossPerDay => leaderStarvingLossPerDay;
        public float DailyDecay => dailyDecay;
        public float DecayFloor => decayFloor;

        public float ChallengeMargin => challengeMargin;
        public int ChallengeDays => challengeDays;

        /// <summary>이 사람의 재능이 신뢰 상승에 곱하는 배율. <paramref name="isHuntDeed"/>면 사냥 재능도 반영한다.</summary>
        public float GetGainMultiplier(Human human, bool isHuntDeed)
        {
            float baseMultiplier;

            switch (human.Talent)
            {
                case HumanTalent.Leadership: baseMultiplier = leadershipGainMultiplier; break;
                case HumanTalent.Speech: baseMultiplier = speechGainMultiplier; break;
                case HumanTalent.Hunting: baseMultiplier = isHuntDeed ? huntingHuntGainMultiplier : 1f; break;
                default: baseMultiplier = 1f; break;
            }

            return human.TalentGrade == TalentGrade.Outstanding
                ? 1f + (baseMultiplier - 1f) * outstandingEffectScale
                : baseMultiplier;
        }

        /// <summary>시작 신뢰도에 더할 재능 보너스(지도력·언변만).</summary>
        public float GetInitialBonus(Human human)
        {
            if (human.Talent != HumanTalent.Leadership && human.Talent != HumanTalent.Speech)
            {
                return 0f;
            }

            return human.TalentGrade == TalentGrade.Outstanding ? socialTalentInitialBonus * outstandingEffectScale : socialTalentInitialBonus;
        }
    }
}
