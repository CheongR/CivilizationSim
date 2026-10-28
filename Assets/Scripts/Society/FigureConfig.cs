using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>인물의 출현(필수 29, GameConcept.md 7.9) 튜닝 수치 한곳. **전부 임시값**(13장 "재능·명성·승격 기준·동시 상한" 미확정).</summary>
    [CreateAssetMenu(fileName = "FigureConfig", menuName = "CivilizationSim/Config/Figures")]
    public class FigureConfig : ScriptableObject
    {
        [Header("명성 — 행적")]
        [SerializeField, Min(0f)] private float huntFame = 3f;
        [Tooltip("부족이 굶주릴 때 세운 공 — 위기가 기회다(7.9).")]
        [SerializeField, Min(0f)] private float huntFameWhileStarving = 7f;
        [SerializeField, Min(0f)] private float feedFameWhileStarving = 1f;
        [SerializeField, Min(0f)] private float blessingSuccessFame = 6f;
        [SerializeField, Min(0f)] private float prophecyFame = 5f;
        [Tooltip("행적이 그 사람의 재능과 맞으면 곱한다(뛰어남이면 한 번 더 x1.5).")]
        [SerializeField, Min(1f)] private float talentMatchMultiplier = 2f;
        [Tooltip("하루마다 잊히는 명성.")]
        [SerializeField, Min(0f)] private float dailyDecay = 0.2f;

        [Header("인정")]
        [Tooltip("명성이 이만큼 넘으면 사회가 인정한다(주요 인물).")]
        [SerializeField, Min(1f)] private float recognitionFame = 35f;
        [Tooltip("'공을 세운 자가 높아진다'(강도 100)면 기준이 이만큼 낮아지고, '신분은 타고난다'면 이만큼 높아진다 — 출세 난이도는 믿음이 정한다.")]
        [SerializeField, Min(0f)] private float beliefThresholdShift = 15f;
        [Tooltip("부족에 동시에 있을 수 있는 주요 인물 수(지도자 제외, 임시 3~5).")]
        [SerializeField, Min(1)] private int maxFigures = 3;
        [Tooltip("주요 인물의 아이가 처음부터 갖는 명성 — 기대를 안고 태어난다.")]
        [SerializeField, Min(0f)] private float heirStartFame = 15f;

        public float HuntFame => huntFame;
        public float HuntFameWhileStarving => huntFameWhileStarving;
        public float FeedFameWhileStarving => feedFameWhileStarving;
        public float BlessingSuccessFame => blessingSuccessFame;
        public float ProphecyFame => prophecyFame;
        public float TalentMatchMultiplier => talentMatchMultiplier;
        public float DailyDecay => dailyDecay;
        public float RecognitionFame => recognitionFame;
        public float BeliefThresholdShift => beliefThresholdShift;
        public int MaxFigures => maxFigures;
        public float HeirStartFame => heirStartFame;
    }
}
