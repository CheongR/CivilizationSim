using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족 자율 건설(<see cref="BuildingPlannerSystem"/>) 튜닝 수치 한곳. 7번 원칙대로 코드에 상수로 박지 않는다.
    /// **전부 임시값** — Play로 감을 보며 이 에셋만 고치면 된다.
    ///
    /// 필요 점수 = 그 건물이 지금 부족에게 얼마나 아쉬운가. 하루에 한 번 가장 높은 것 하나를 짓기로 정한다.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingPlannerConfig", menuName = "CivilizationSim/Config/Building Planner")]
    public class BuildingPlannerConfig : ScriptableObject
    {
        [Header("언제 짓는가")]
        [Tooltip("부족 식량이 인구 x 이 값 미만이면 짓기로 정하지 않는다(먹을 것이 먼저다). BehaviorConfig.StarvingFoodPerPerson 이상이어야 굶주림 중에 공사가 시작되지 않는다.")]
        [SerializeField, Min(0f)] private float minFoodPerPersonToBuild = 3f;

        [Header("필요 점수 — 창고")]
        [Tooltip("창고가 없고 식량이 이만큼 이상 쌓이면 창고가 아쉬워진다(창고 밖 식량은 빨리 썩는다 — FoodDecayConfig).")]
        [SerializeField, Min(0)] private int warehouseMinFood = 10;
        [SerializeField, Min(0f)] private float warehouseScore = 3f;

        [Header("필요 점수 — 거주지")]
        [Tooltip("거주지 하나에 사는 사람 수. ⚠ 거주지 자체의 효과는 아직 없다 — 여기서는 '지을 이유'로만 쓴다.")]
        [SerializeField, Min(1)] private int residenceCapacity = 3;
        [Tooltip("집 없는 사람의 비율(0~1)에 곱한다. 아무도 집이 없으면 이 값 그대로.")]
        [SerializeField, Min(0f)] private float residenceScore = 2f;

        [Header("필요 점수 — 작업장")]
        [Tooltip("완공된 창고가 있고 식량이 인구 x 이 값 이상일 때(여유가 있을 때)만 작업장을 생각한다.")]
        [SerializeField, Min(0f)] private float workshopFoodPerPerson = 4f;
        [SerializeField, Min(0f)] private float workshopScore = 1.5f;

        [Header("필요 점수 — 밭 (농경이 해금된 부족만)")]
        [Tooltip("밭 하나가 먹여 살리는 사람 수. 밭이 인구 / 이 값(올림)보다 적으면 밭이 아쉬워진다.")]
        [SerializeField, Min(1)] private int peoplePerFarm = 3;
        [SerializeField, Min(0f)] private float farmScore = 2.5f;

        [Header("어디에 짓는가")]
        [Tooltip("정착지 중심에서 이 거리(체비셰프) 안쪽으로는 짓지 않는다 — 정착지 마커 자리.")]
        [SerializeField, Min(1)] private int minDistanceFromCenter = 2;
        [Tooltip("정착지 중심에서 이 거리까지 빈자리를 찾는다(부족 배회 구역 밖은 BuildingManager가 막는다).")]
        [SerializeField, Min(1)] private int maxDistanceFromCenter = 8;

        public float MinFoodPerPersonToBuild => minFoodPerPersonToBuild;
        public int WarehouseMinFood => warehouseMinFood;
        public float WarehouseScore => warehouseScore;
        public int ResidenceCapacity => residenceCapacity;
        public float ResidenceScore => residenceScore;
        public float WorkshopFoodPerPerson => workshopFoodPerPerson;
        public float WorkshopScore => workshopScore;
        public int PeoplePerFarm => peoplePerFarm;
        public float FarmScore => farmScore;
        public int MinDistanceFromCenter => minDistanceFromCenter;
        public int MaxDistanceFromCenter => maxDistanceFromCenter;
    }
}
