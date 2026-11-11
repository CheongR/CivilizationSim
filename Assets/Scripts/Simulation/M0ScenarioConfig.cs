using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// M0 PoC 시작 상황 튜닝 수치 — 시작 부족 고르기, 초반 위기 "굶주림"(M0 확정 사항 5번)과 동물 배치. 전부 임시값.
    /// 목표: 시작 지점 주변엔 먹을 것이 적고, 사슴 무리는 사냥꾼이 스스로는 못 찾을 만큼 멀리 있다 —
    /// 플레이어가 새로 정찰하고 사슴에 빙의해 무리를 이끌어야 굶주림을 넘길 수 있게.
    /// </summary>
    [CreateAssetMenu(fileName = "M0ScenarioConfig", menuName = "CivilizationSim/Config/M0 Scenario")]
    public class M0ScenarioConfig : ScriptableObject
    {
        [Header("부족 고르기 — 시작할 때 한 지역에 부족 여럿, 플레이어가 짐승에 깃들어 살핀 뒤 하나를 고른다")]
        [Tooltip("시작 부족 수의 범위(시드로 정함). 고르지 않은 부족은 수치만 남는 이웃 부족이 된다.")]
        [SerializeField, Min(1)] private int candidateTribeMin = 2;
        [SerializeField, Min(1)] private int candidateTribeMax = 4;
        [Tooltip("부족 하나의 시작 인원.")]
        [SerializeField, Min(1)] private int candidateTribeSize = 5;
        [Tooltip("시작 부족끼리 떨어진 최소 거리(타일). 굶주림 반경의 두 배보다 커야 서로의 굶주림 지대가 겹치지 않는다.")]
        [SerializeField, Min(1)] private int candidateMinSpacing = 50;
        [Tooltip("시작 부족들이 모이는 지역의 반지름(타일) — 첫 부족 자리를 중심으로.")]
        [SerializeField, Min(1)] private int candidateRegionRadius = 75;
        [Tooltip("깃든 짐승이 정착지에서 이 거리(타일) 안에 있으면 그 부족에 머물 수 있다.")]
        [SerializeField, Min(1)] private int chooseRadius = 8;
        [Tooltip("시작 부족 성향(무력·결속·전통, 0에서 시작)에 더하는 무작위 값의 범위는 0 ~ 이 값의 두 배.")]
        [SerializeField, Min(0)] private int candidateTraitSpread = 20;

        [Header("특이 개체 — 지역 전체에 둘 영묘한 짐승 수(종마다). 이름·색은 AnimalSpeciesConfig")]
        [SerializeField, Min(0)] private int sacredDeerCount = 1;
        [SerializeField, Min(0)] private int sacredBirdCount = 1;
        [SerializeField, Min(0)] private int sacredWolfCount = 1;
        [Tooltip("특이 개체는 모든 시작 부족에서 이 거리(칸)보다 멀리 둔다 — 사람의 평소 활동 범위(사냥감 찾기 12칸, 용기의 꿈 22칸) 밖. 그런 개체가 없으면 그 자리에 한 마리를 따로 낳는다.")]
        [SerializeField, Min(0)] private int sacredMinTribeDistance = 35;

        [Header("굶주림")]
        [Tooltip("시작 지점에서 이 반경 안의 야생 식량을 줄인다. 채집 탐색 반경(JobAssignmentSystem, 기본 8)보다 크고, 용기의 꿈을 받은 반경(8+6)보다는 작게 — 꿈을 꾼 사람만 굶주림 지대 밖 식량에 닿는다.")]
        [SerializeField, Min(0)] private int foodDepletionRadius = 12;
        [Tooltip("그 반경 안에서 식량이 남는 칸의 비율(나머지는 식량이 없고 재생도 안 된다).")]
        [SerializeField, Range(0f, 1f)] private float foodKeepRatio = 0.12f;

        [Header("사슴 무리 (사냥감)")]
        [SerializeField, Min(0)] private int deerHerdCount = 2;
        [Tooltip("시작 지점에서 사슴 무리까지의 거리 범위. 사냥꾼 감지 반경(BehaviorConfig, 기본 7)보다 멀어야 '플레이어가 이끌어야' 한다.")]
        [SerializeField, Min(1)] private int deerMinDistance = 19;
        [SerializeField, Min(1)] private int deerMaxDistance = 25;

        [Header("늑대")]
        [SerializeField, Min(0)] private int wolfCount = 2;
        [SerializeField, Min(1)] private int wolfMinDistance = 22;
        [SerializeField, Min(1)] private int wolfMaxDistance = 30;

        [Header("새 (정찰용 — 시작 지점 가까이)")]
        [SerializeField, Min(0)] private int birdCount = 2;
        [SerializeField, Min(1)] private int birdMinDistance = 3;
        [SerializeField, Min(1)] private int birdMaxDistance = 5;

        public int CandidateTribeMin => candidateTribeMin;
        public int CandidateTribeMax => Mathf.Max(candidateTribeMin, candidateTribeMax);
        public int CandidateTribeSize => candidateTribeSize;
        public int CandidateMinSpacing => candidateMinSpacing;
        public int CandidateRegionRadius => candidateRegionRadius;
        public int ChooseRadius => chooseRadius;
        public int CandidateTraitSpread => candidateTraitSpread;
        public int SacredDeerCount => sacredDeerCount;
        public int SacredBirdCount => sacredBirdCount;
        public int SacredWolfCount => sacredWolfCount;
        public int SacredMinTribeDistance => sacredMinTribeDistance;
        public int FoodDepletionRadius => foodDepletionRadius;
        public float FoodKeepRatio => foodKeepRatio;
        public int DeerHerdCount => deerHerdCount;
        public int DeerMinDistance => deerMinDistance;
        public int DeerMaxDistance => deerMaxDistance;
        public int WolfCount => wolfCount;
        public int WolfMinDistance => wolfMinDistance;
        public int WolfMaxDistance => wolfMaxDistance;
        public int BirdCount => birdCount;
        public int BirdMinDistance => birdMinDistance;
        public int BirdMaxDistance => birdMaxDistance;
    }
}
