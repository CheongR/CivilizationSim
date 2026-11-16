using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 필수 21 "식량 부패" 튜닝 수치. 개별 아이템을 추적하지 않고 자원 종류별 비율로만 줄인다.
    /// 저장 기술(도구 단계)로 부패를 줄이는 부분은 아직 미구현 — 도구 3단계(M1 진행 순서 5번,
    /// 아직 미착수)가 생기면 이 Config에 배율을 하나 더 추가해 연결한다.
    /// </summary>
    [CreateAssetMenu(fileName = "FoodDecayConfig", menuName = "CivilizationSim/Config/Food Decay")]
    public class FoodDecayConfig : ScriptableObject
    {
        [Tooltip("야생 식량(StoredFood)이 하루에 부패하는 비율.")]
        [SerializeField, Range(0f, 1f)] private float wildFoodDecayRatePercent = 0.05f;

        [Tooltip("고기(StoredMeat)가 하루에 상하는 비율. ⚠ 임시값")]
        [SerializeField, Range(0f, 1f)] private float meatDecayRatePercent = 0.15f;

        [Tooltip("곡물(StoredGrain)이 하루에 부패하는 비율 — 곡물이 야생 식량보다 저장성이 좋다고 보고 더 낮게 잡았다.")]
        [SerializeField, Range(0f, 1f)] private float grainDecayRatePercent = 0.02f;

        [Tooltip("완공된 창고가 하나도 없으면(\"창고 밖\") 부패율에 곱해지는 배수.")]
        [SerializeField, Min(1f)] private float noWarehouseDecayMultiplier = 2f;

        public float WildFoodDecayRatePercent => wildFoodDecayRatePercent;
        public float MeatDecayRatePercent => meatDecayRatePercent;
        public float GrainDecayRatePercent => grainDecayRatePercent;
        public float NoWarehouseDecayMultiplier => noWarehouseDecayMultiplier;
    }
}
