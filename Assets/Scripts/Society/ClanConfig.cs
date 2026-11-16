using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>씨족·질병·계승(필수 24~26) 튜닝 수치 한곳. **전부 임시값**(설계안 9장 "씨족 수, 씨족 권력 계산, 질병 확률·사망 확률·기간" 미확정).</summary>
    [CreateAssetMenu(fileName = "ClanConfig", menuName = "CivilizationSim/Config/Clan, Disease & Succession")]
    public class ClanConfig : ScriptableObject
    {
        [Header("씨족")]
        [Tooltip("게임 시작 때 부족을 나누는 씨족 수(설계안: 2~4).")]
        [SerializeField, Range(1, 4)] private int initialClans = 2;
        [SerializeField] private string[] clanNames = { "곰 씨족", "매 씨족", "버들 씨족", "돌 씨족", "여울 씨족", "솔 씨족", "노을 씨족", "바람 씨족" };
        [Tooltip("지도자가 다른 씨족이면 하루 불만 +, 같은 씨족이면 −.")]
        [SerializeField, Min(0f)] private float outOfPowerDiscontent = 0.5f;
        [SerializeField, Min(0f)] private float inPowerRelief = 1f;
        [Tooltip("씨족 평균 믿음 공유 깊이가 부족 평균보다 낮은 만큼(/100) x 이 값을 하루 불만에 더한다 — 믿음의 차이가 질투가 된다.")]
        [SerializeField, Min(0f)] private float beliefGapDiscontent = 3f;
        [Tooltip("굶주리는 날 모든 씨족 불만 +.")]
        [SerializeField, Min(0f)] private float starvingDiscontent = 1f;

        [Header("질병")]
        [Tooltip("하루마다 새 병이 도는 기본 확률.")]
        [SerializeField, Range(0f, 1f)] private float outbreakChance = 0.01f;
        [Tooltip("인구가 거처를 넘을 때(밀도) 더하는 확률 — 밀도 → 역병(3장 인과).")]
        [SerializeField, Range(0f, 1f)] private float crowdedOutbreakBonus = 0.02f;
        [SerializeField, Range(0f, 1f)] private float starvingOutbreakBonus = 0.02f;
        [Tooltip("앓는 사람 하나가 하루에 다른 사람에게 옮길 확률.")]
        [SerializeField, Range(0f, 1f)] private float spreadChance = 0.15f;
        [SerializeField, Min(1)] private int sickDays = 6;
        [SerializeField, Range(0f, 1f)] private float deathChancePerDay = 0.02f;
        [Tooltip("격리를 택하면 옮을 확률에 곱한다.")]
        [SerializeField, Range(0f, 1f)] private float isolationSpreadMultiplier = 0.3f;
        [Tooltip("의식을 택하면 사망 확률에 곱한다(믿음의 힘). 의식은 지도자·해석자의 권위를 쓴다.")]
        [SerializeField, Range(0f, 1f)] private float ritualDeathMultiplier = 0.6f;
        [SerializeField, Min(0f)] private float ritualAuthorityCost = 2f;

        [Header("분열 (필수 28)")]
        [Tooltip("씨족 분열 압력 = 불만 + (1 − 묶는 힘) x BindingPressureWeight. 이 값을 넘으면 그 씨족이 떠나려 한다(숙고).")]
        [SerializeField, Min(0f)] private float splitThreshold = 60f;
        [SerializeField, Min(0f)] private float bindingPressureWeight = 40f;
        [Tooltip("막기 — 지도자가 이만큼 권위를 쓴다. 모자라면 막지 못하고 씨족이 떠난다.")]
        [SerializeField, Min(0f)] private float blockAuthorityCost = 5f;
        [SerializeField, Min(0f)] private float blockDiscontentRelief = 40f;
        [Tooltip("분열 숙고가 끝난 뒤 같은 부족이 다시 분열 숙고를 열기까지의 날 수.")]
        [SerializeField, Min(1)] private int splitCooldownDays = 15;
        [Tooltip("보내 준 씨족과의 관계.")]
        [SerializeField] private int splinterRelation = 30;

        [Header("계승")]
        [Tooltip("후보 수 상한(씨족마다 가장 믿음받는 사람, 신뢰 순).")]
        [SerializeField, Range(2, 5)] private int maxCandidates = 3;
        [SerializeField, Min(1)] private int successionDays = 3;

        [Header("도전 (GameConcept.md 4.14 ① — ⚠ 임시값, 2026-10-30)")]
        [Tooltip("도전 사건의 숙고 기간.")]
        [SerializeField, Min(1)] private int challengeDeliberationDays = 3;
        [Tooltip("지도자 자리를 지키는 쪽의 점수 — 지도자 권위 1당 이만큼.")]
        [SerializeField, Min(0f)] private float incumbentScorePerAuthority = 0.1f;
        [Tooltip("도전이 실패하면 도전자 씨족의 불만이 이만큼 오른다(추방·분열의 씨앗).")]
        [SerializeField, Min(0f)] private float failedChallengeDiscontent = 25f;
        [Tooltip("도전이 실패하면 도전자의 신뢰가 이만큼 깎인다.")]
        [SerializeField, Min(0f)] private float failedChallengeTrustLoss = 10f;
        [Tooltip("도전이 성공하면 쫓겨난 지도자 씨족의 불만이 이만큼 오른다(원한).")]
        [SerializeField, Min(0f)] private float deposedClanDiscontent = 15f;

        public int InitialClans => initialClans;
        public float SplitThreshold => splitThreshold;
        public float BindingPressureWeight => bindingPressureWeight;
        public float BlockAuthorityCost => blockAuthorityCost;
        public float BlockDiscontentRelief => blockDiscontentRelief;
        public int SplitCooldownDays => splitCooldownDays;
        public int SplinterRelation => splinterRelation;
        public string GetClanName(int index) => clanNames.Length > 0 ? clanNames[index % clanNames.Length] : $"씨족 {index + 1}";
        public float OutOfPowerDiscontent => outOfPowerDiscontent;
        public float InPowerRelief => inPowerRelief;
        public float BeliefGapDiscontent => beliefGapDiscontent;
        public float StarvingDiscontent => starvingDiscontent;
        public float OutbreakChance => outbreakChance;
        public float CrowdedOutbreakBonus => crowdedOutbreakBonus;
        public float StarvingOutbreakBonus => starvingOutbreakBonus;
        public float SpreadChance => spreadChance;
        public int SickDays => sickDays;
        public float DeathChancePerDay => deathChancePerDay;
        public float IsolationSpreadMultiplier => isolationSpreadMultiplier;
        public float RitualDeathMultiplier => ritualDeathMultiplier;
        public float RitualAuthorityCost => ritualAuthorityCost;
        public int MaxCandidates => maxCandidates;
        public int SuccessionDays => successionDays;
        public int ChallengeDeliberationDays => challengeDeliberationDays;
        public float IncumbentScorePerAuthority => incumbentScorePerAuthority;
        public float FailedChallengeDiscontent => failedChallengeDiscontent;
        public float FailedChallengeTrustLoss => failedChallengeTrustLoss;
        public float DeposedClanDiscontent => deposedClanDiscontent;
    }
}
