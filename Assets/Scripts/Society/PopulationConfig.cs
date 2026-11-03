using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 인구 성장 튜닝 수치 한곳. **인구 성장 방식 자체가 미확정**(CLAUDE.md 6번)이라 전부 Claude 임시안이다 —
    /// "식량 여유 + 거처가 있으면 아이가 태어난다". 사용자 확인 목록(Docs/ReviewList.md 4단계)에 올라 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "PopulationConfig", menuName = "CivilizationSim/Config/Population")]
    public class PopulationConfig : ScriptableObject
    {
        [Header("출생")]
        [Tooltip("조건을 채운 날마다 쌓이는 출생 진척. 1이 되면 아이 하나. 0.25 = 넉넉하면 나흘에 한 명.")]
        [SerializeField, Min(0f)] private float growthPerDay = 0.25f;
        [Tooltip("식량이 인구 x 이 값 이상이어야 아이가 태어난다(식량 여유).")]
        [SerializeField, Min(0f)] private float foodPerPerson = 3f;
        [Tooltip("아이가 태어나면 부족 식량에서 빠지는 양.")]
        [SerializeField, Min(0)] private int birthFoodCost = 10;

        [Header("거처")]
        [Tooltip("거주지 하나에 사는 사람 수(BuildingPlannerConfig.ResidenceCapacity와 같게 두는 것이 좋다).")]
        [SerializeField, Min(1)] private int housingPerResidence = 3;
        [Tooltip("거주지 없이도 버티는 사람 수(동굴·움막).")]
        [SerializeField, Min(0)] private int baseShelter = 6;
        [Tooltip("거처가 모자라면 출생 진척에 곱한다.")]
        [SerializeField, Range(0f, 1f)] private float overcrowdedMultiplier = 0.3f;

        [Header("상한·나이")]
        [Tooltip("개별 유닛 상한(6번 확정값 100). 넘는 인구의 통계 처리는 M3 LOD.")]
        [SerializeField, Min(1)] private int maxIndividuals = 100;
        [Tooltip("이 날 수가 지나야 어른 — 그 전에는 일하지 않는다(하루 = 15초).")]
        [SerializeField, Min(0)] private int adultAgeDays = 20;
        [Tooltip("시작 사람들의 나이(일) 범위 — 연장자 계승에 쓴다.")]
        [SerializeField, Min(0)] private int startAgeMin = 200;
        [SerializeField, Min(0)] private int startAgeMax = 600;

        public float GrowthPerDay => growthPerDay;
        public float FoodPerPerson => foodPerPerson;
        public int BirthFoodCost => birthFoodCost;
        public int HousingPerResidence => housingPerResidence;
        public int BaseShelter => baseShelter;
        public float OvercrowdedMultiplier => overcrowdedMultiplier;
        public int MaxIndividuals => maxIndividuals;
        public int AdultAgeDays => adultAgeDays;
        public int StartAgeMin => startAgeMin;
        public int StartAgeMax => startAgeMax;
    }
}
