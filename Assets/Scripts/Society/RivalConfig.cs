using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 타 부족(수치 시뮬레이션)·관계도·회유/정복·흡수(필수 11~13, 27) 튜닝 수치 한곳. **전부 임시값**
    /// (6번 "관계도 수치 범위와 증감 규칙, 회유 성공 조건", 설계안 9장 "도주 여지 반경, 흡수/도주 비율" 미확정).
    /// </summary>
    [CreateAssetMenu(fileName = "RivalConfig", menuName = "CivilizationSim/Config/Rival Tribes")]
    public class RivalConfig : ScriptableObject
    {
        [Header("생성")]
        [SerializeField, Range(3, 5)] private int rivalCount = 4;
        [SerializeField, Min(1)] private int startPopulationMin = 6;
        [SerializeField, Min(1)] private int startPopulationMax = 14;
        [Tooltip("플레이어 정착지에서 이 거리 범위에 놓는다 — 정착지 시야(30칸) 밖이라 찾으려면 정찰(빙의)이 필요하다.")]
        [SerializeField, Min(1)] private int distanceMin = 38;
        [SerializeField, Min(1)] private int distanceMax = 70;
        [Tooltip("타 부족이 시작 때 믿는 내용 후보. 부족마다 2개를 뽑는다.")]
        [SerializeField] private List<BeliefContentDefinition> beliefPool = new List<BeliefContentDefinition>();
        [SerializeField] private string[] names = { "붉은 돌", "물안개", "늑대 이빨", "검은 숲", "갈대밭" };

        [Header("수치 시뮬레이션")]
        [Tooltip("켜면 이웃 부족은 해마다 연 단위 함수(BandYearModel)로 산다 — 자기 터 둘레의 식생·사슴이 먹여 살릴 수 있는 만큼 늘거나 줄고, 사냥·벌목이 땅에 남는다(재설계 계획 3.3). 끄면 아래 하루 비율로 늘기만 한다.")]
        [SerializeField] private bool useBandYearModel = true;
        [Tooltip("하루마다 인구가 이 비율만큼 는다(소수점은 쌓아 둔다). 연 단위 함수를 끈 때만 쓴다.")]
        [SerializeField, Min(0f)] private float growthPerDay = 0.01f;
        [Tooltip("이 날이 지나면 가장 가까운 타 부족이 먼저 찾아온다(정찰하지 않아도).")]
        [SerializeField, Min(1)] private int autoContactDay = 70;

        [Header("관계")]
        [Tooltip("알게 된 타 부족과 이 날 수마다 관계를 숙고한다.")]
        [SerializeField, Min(1)] private int interactionIntervalDays = 12;
        [SerializeField, Min(0)] private int giftFood = 20;
        [SerializeField, Min(0)] private int giftRelation = 25;
        [Tooltip("관계가 이 이상이고 그 부족이 더 작으면 회유로 합류한다.")]
        [SerializeField, Range(0, 100)] private int joinRelation = 60;
        [SerializeField, Min(0)] private int watchRelation = 5;

        [Header("정복")]
        [Tooltip("도구 단계 하나마다 무력 배율에 더함.")]
        [SerializeField, Min(0f)] private float toolPowerPerTier = 0.5f;
        [SerializeField, Min(1f)] private float valorBlessingPower = 1.3f;
        [Tooltip("이기면 어른 중 이 비율이, 지면 아래 비율이 죽는다.")]
        [SerializeField, Range(0f, 1f)] private float winCasualtyRate = 0.1f;
        [SerializeField, Range(0f, 1f)] private float loseCasualtyRate = 0.25f;
        [SerializeField, Min(0f)] private float conquestAuthorityCost = 3f;
        [Tooltip("도주 여지(정착지 둘레 BFS로 닿는 땅의 칸 수)가 이만큼이면 절반이 달아난다(Carneiro 제한 이론).")]
        [SerializeField, Min(1)] private int escapeRadius = 10;
        [SerializeField, Min(1f)] private float escapeHalf = 200f;
        [Tooltip("흡수한 사람 하나마다 믿음(자원)이 이만큼 준다 — 다른 믿음을 가진 사람들의 대거 흡수(4.6).")]
        [SerializeField, Min(0f)] private float beliefLossPerAbsorbed = 1.5f;
        [Tooltip("흡수한 사람들이 가져온 믿음의 강도 배율.")]
        [SerializeField, Range(0f, 1f)] private float importedBeliefStrength = 0.6f;

        public int RivalCount => rivalCount;
        public int StartPopulationMin => startPopulationMin;
        public int StartPopulationMax => startPopulationMax;
        public int DistanceMin => distanceMin;
        public int DistanceMax => distanceMax;
        public IReadOnlyList<BeliefContentDefinition> BeliefPool => beliefPool;
        public string GetName(int i) => names.Length > 0 ? names[i % names.Length] : $"타 부족 {i + 1}";
        public float GrowthPerDay => growthPerDay;
        public bool UseBandYearModel => useBandYearModel;
        public int AutoContactDay => autoContactDay;
        public int InteractionIntervalDays => interactionIntervalDays;
        public int GiftFood => giftFood;
        public int GiftRelation => giftRelation;
        public int JoinRelation => joinRelation;
        public int WatchRelation => watchRelation;
        public float ToolPowerPerTier => toolPowerPerTier;
        public float ValorBlessingPower => valorBlessingPower;
        public float WinCasualtyRate => winCasualtyRate;
        public float LoseCasualtyRate => loseCasualtyRate;
        public float ConquestAuthorityCost => conquestAuthorityCost;
        public int EscapeRadius => escapeRadius;
        public float EscapeHalf => escapeHalf;
        public float BeliefLossPerAbsorbed => beliefLossPerAbsorbed;
        public float ImportedBeliefStrength => importedBeliefStrength;
    }
}
