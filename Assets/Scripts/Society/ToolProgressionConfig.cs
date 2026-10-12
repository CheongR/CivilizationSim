using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 필수 9·23 "도구 3단계 + 청동기 해금 조건" 튜닝 수치. 해금 조건(작업장 보유 + 식량 잉여)의
    /// 잉여 기준과, 단계별 작업 속도 보정을 한곳에 모았다. 둘 다 6번 "미확정 사항"의 임시값이다.
    /// </summary>
    [CreateAssetMenu(fileName = "ToolProgressionConfig", menuName = "CivilizationSim/Config/Tool Progression")]
    public class ToolProgressionConfig : ScriptableObject
    {
        [Tooltip("석기 → 청동기 해금에 필요한 식량 잉여 배수. 창고 식량(야생+곡물 합산)이 인구 x 이 값 이상이어야 한다. 작업장 보유도 함께 필요.")]
        [SerializeField, Min(1f)] private float bronzeFoodSurplusMultiplier = 3f;

        [Tooltip("청동기 → 철기 해금에 필요한 식량 잉여 배수. 청동기보다 더 큰 잉여를 요구해 '더 자리 잡은 부족만' 도달하게 한다.")]
        [SerializeField, Min(1f)] private float ironFoodSurplusMultiplier = 5f;

        [Header("작업 속도 보정 (Tick당 진척도 — JobAssignmentSystem이 참고)")]
        [SerializeField, Min(1)] private int stoneWorkPerTick = 1;
        [SerializeField, Min(1)] private int bronzeWorkPerTick = 2;
        [SerializeField, Min(1)] private int ironWorkPerTick = 3;

        public float BronzeFoodSurplusMultiplier => bronzeFoodSurplusMultiplier;
        public float IronFoodSurplusMultiplier => ironFoodSurplusMultiplier;

        public int GetWorkPerTick(ToolTier tier)
        {
            switch (tier)
            {
                case ToolTier.Bronze: return bronzeWorkPerTick;
                case ToolTier.Iron: return ironWorkPerTick;
                default: return stoneWorkPerTick;
            }
        }
    }
}
