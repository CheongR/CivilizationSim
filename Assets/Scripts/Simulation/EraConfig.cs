using CivilizationSim.Society;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 시대 전환(EraTransition)과 연 단위 함수(BandYearModel)의 값. 전부 임시값 —
    /// 건너뛰기 조건과 단위는 재설계 계획 5장의 남은 결정이다(Docs/Progress.md 확인 목록).
    /// </summary>
    [CreateAssetMenu(fileName = "EraConfig", menuName = "CivilizationSim/Config/Era")]
    public class EraConfig : ScriptableObject
    {
        [Header("건너뛰기")]
        [Tooltip("한 번에 건너뛰는 햇수(임시값).")]
        [SerializeField, Min(1)] private int skipYears = 100;
        [Tooltip("플레이어 부족을 고른 뒤 이 날수가 지나야 시대를 넘길 수 있다(임시값 — 한 해 40일).")]
        [SerializeField, Min(0)] private int minDaysBeforeSkip = 40;
        [Tooltip("시대를 넘길 수 있는 횟수(임시값). 처음에는 2시대 1전환만 만든다.")]
        [SerializeField, Min(1)] private int maxSkips = 1;
        [Tooltip("한 프레임에 계산하는 햇수. 1이면 해마다 지도가 바뀌는 것이 보인다.")]
        [SerializeField, Min(1)] private int yearsPerFrame = 1;

        [Header("건너뛴 뒤의 무리")]
        [Tooltip("화면에 사람 유닛으로 세우는 수의 상한(넘는 인구는 수로만 남는다).")]
        [SerializeField, Min(1)] private int unitCap = 100;
        [Tooltip("거주지 한 채에 사는 사람 수(임시값) — 건너뛴 뒤 마을의 집 수를 정한다.")]
        [SerializeField, Min(1)] private int peoplePerResidence = 4;
        [Tooltip("창고 한 채가 맡는 사람 수(임시값).")]
        [SerializeField, Min(1)] private int peoplePerWarehouse = 20;
        [Tooltip("건너뛴 뒤 창고에 든 먹을 것(한 사람 몫, 날수).")]
        [SerializeField, Min(0)] private int foodDaysAfterSkip = 6;
        [Tooltip("건너뛴 뒤 창고에 든 나무.")]
        [SerializeField, Min(0)] private int woodAfterSkip = 20;

        [Header("흔적이 땅에 남는 방식")]
        [Tooltip("사람이 이 횟수 넘게 들어선 칸은 건너뛴 뒤 길로 남는다(임시값). 가장 많이 다닌 칸의 pathShareOfMax 비율보다도 많아야 한다.")]
        [SerializeField, Min(1)] private int pathMinFootfalls = 30;
        [SerializeField, Range(0f, 1f)] private float pathShareOfMax = 0.2f;
        [Tooltip("길로 남기는 칸 수의 상한.")]
        [SerializeField, Min(0)] private int pathMaxTiles = 600;

        [Header("연 단위 함수")]
        [SerializeField] private BandYearModel.Settings model = new BandYearModel.Settings();

        public int SkipYears => skipYears;
        public int MinDaysBeforeSkip => minDaysBeforeSkip;
        public int MaxSkips => maxSkips;
        public int YearsPerFrame => yearsPerFrame;
        public int UnitCap => unitCap;
        public int PeoplePerResidence => peoplePerResidence;
        public int PeoplePerWarehouse => peoplePerWarehouse;
        public int FoodDaysAfterSkip => foodDaysAfterSkip;
        public int WoodAfterSkip => woodAfterSkip;
        public int PathMinFootfalls => pathMinFootfalls;
        public float PathShareOfMax => pathShareOfMax;
        public int PathMaxTiles => pathMaxTiles;
        public BandYearModel.Settings Model => model;
    }
}
