using CivilizationSim.Core;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 가호 튜닝 수치 한곳 (GameConcept.md 4.3, 4.13, 6.2). 7번 원칙대로 코드에 상수로 박지 않는다.
    /// **전부 임시값**(13장 "가호 종류·지속 시간·실패 시 손실" 미확정) — Play로 감을 보며 이 에셋만 고치면 된다.
    ///
    /// 효과 수치는 "세기 1"일 때 값이다. 실제로는 가호를 내린 순간의 세기(<see cref="Human.BlessingStrength"/> — 부족이 이미 믿는 것과
    /// 맞으면 세다)를 곱한다. 효과를 쓰는 쪽(JobAssignmentSystem·TribeManager)은 아래 Get* 메서드만 부른다.
    /// </summary>
    [CreateAssetMenu(fileName = "BlessingConfig", menuName = "CivilizationSim/Config/Blessing")]
    public class BlessingConfig : ScriptableObject
    {
        [Header("내리기")]
        [SerializeField, Min(0)] private int cost = 15;
        [SerializeField, Min(1)] private int durationDays = 5;
        [Tooltip("지도자에게만 내릴 수 있다(M1 '지도자 가호'). 끄면 아무 부족민에게나 — 후계자 후보·주요 인물 가호(7.7, 7.9)를 열 때.")]
        [SerializeField] private bool leaderOnly = true;
        [Tooltip("⚠ 임시 해금: 첫 시련(첫 믿음)을 넘긴 뒤에만. 원래는 신격 '정령'에서 열린다(4.9) — 신격이 생기면 바꾼다.")]
        [SerializeField] private bool requireFirstTrial = true;

        [Header("효과 — 용맹")]
        [SerializeField] private float valorHuntScoreBonus = 2f;
        [Tooltip("사냥감 감지 반경에 더한다(먼 사냥감도 노린다).")]
        [SerializeField] private int valorHuntRadiusBonus = 8;
        [SerializeField] private float valorFollowSignBonus = 1f;

        [Header("효과 — 사냥 솜씨")]
        [Tooltip("추격 시간 배율 — 오래 쫓아도 지치지 않는다.")]
        [SerializeField, Min(1f)] private float huntingChaseMultiplier = 2f;
        [Tooltip("잡은 고기 배율.")]
        [SerializeField, Min(1f)] private float huntingMeatMultiplier = 1.5f;
        [SerializeField] private int huntingRadiusBonus = 3;

        [Header("효과 — 건강")]
        [SerializeField] private int vitalityWorkBonus = 1;
        [Tooltip("굶주릴 때 배고픔 증가 배율(작을수록 덜 배고프다).")]
        [SerializeField, Range(0f, 1f)] private float vitalityHungerMultiplier = 0.5f;

        [Header("결과 — 눈에 띄는 성공")]
        [Tooltip("가호 동안 이만큼 식량(고기·채집·수확)을 가져오면 성공으로 본다. 사슴 한 마리 = 25.")]
        [SerializeField, Min(1)] private int successFood = 25;
        [SerializeField, Min(0f)] private float successTrust = 8f;
        [SerializeField, Min(0f)] private float successAuthority = 5f;

        [Header("결과 — 믿음의 배신 (4.6: 가호를 받은 지도자의 실패)")]
        [Tooltip("가호가 끝날 때까지 아무 성공도 없었다 — 기대가 실망이 된다.")]
        [SerializeField, Min(0f)] private float failureBeliefLoss = 8f;
        [SerializeField, Min(0f)] private float failureTrustLoss = 5f;
        [SerializeField, Min(0f)] private float failureAuthorityLoss = 3f;
        [Tooltip("실패하면 '가호받은 지도자' 계열 믿음 내용(통치 태그)의 강도가 이만큼 줄어든다.")]
        [SerializeField, Min(0f)] private float failureBeliefStrengthLoss = 15f;
        [Tooltip("가호를 받은 채 죽음 — 한 사람에게 들인 기대가 한꺼번에 무너진다(4.13).")]
        [SerializeField, Min(0f)] private float deathBeliefLoss = 15f;
        [SerializeField, Min(0f)] private float deathBeliefStrengthLoss = 25f;

        public int Cost => cost;
        public int DurationDays => durationDays;
        public bool LeaderOnly => leaderOnly;
        public bool RequireFirstTrial => requireFirstTrial;
        public int SuccessFood => successFood;
        public float SuccessTrust => successTrust;
        public float SuccessAuthority => successAuthority;
        public float FailureBeliefLoss => failureBeliefLoss;
        public float FailureTrustLoss => failureTrustLoss;
        public float FailureAuthorityLoss => failureAuthorityLoss;
        public float FailureBeliefStrengthLoss => failureBeliefStrengthLoss;
        public float DeathBeliefLoss => deathBeliefLoss;
        public float DeathBeliefStrengthLoss => deathBeliefStrengthLoss;

        /// <summary>
        /// 가호의 개입 태그. 지도자에게 내리는 가호라 모두 "통치"이고, 용맹·사냥 솜씨는 "사냥"도 붙는다.
        /// 부족이 "하늘이 지도자를 택한다"(하늘·통치)를 믿게 되면 다음 가호가 싸고 세진다(4.2 효율 규칙).
        /// </summary>
        public static BeliefTag GetTags(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Valor:
                case BlessingKind.Hunting:
                    return BeliefTag.Rule | BeliefTag.Hunt;
                case BlessingKind.Vitality:
                    return BeliefTag.Rule;
                default:
                    return BeliefTag.None;
            }
        }

        public float GetHuntScoreBonus(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Valor ? valorHuntScoreBonus * human.BlessingStrength : 0f;
        }

        public float GetFollowSignBonus(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Valor ? valorFollowSignBonus * human.BlessingStrength : 0f;
        }

        public int GetHuntRadiusBonus(Human human)
        {
            switch (human.ActiveBlessing)
            {
                case BlessingKind.Valor: return Mathf.RoundToInt(valorHuntRadiusBonus * human.BlessingStrength);
                case BlessingKind.Hunting: return Mathf.RoundToInt(huntingRadiusBonus * human.BlessingStrength);
                default: return 0;
            }
        }

        public float GetChaseMultiplier(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Hunting ? 1f + (huntingChaseMultiplier - 1f) * human.BlessingStrength : 1f;
        }

        public float GetMeatMultiplier(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Hunting ? 1f + (huntingMeatMultiplier - 1f) * human.BlessingStrength : 1f;
        }

        public int GetWorkBonus(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Vitality ? Mathf.RoundToInt(vitalityWorkBonus * human.BlessingStrength) : 0;
        }

        public float GetHungerMultiplier(Human human)
        {
            return human.ActiveBlessing == BlessingKind.Vitality
                ? Mathf.Clamp01(1f - (1f - vitalityHungerMultiplier) * human.BlessingStrength)
                : 1f;
        }
    }
}
