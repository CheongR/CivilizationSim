using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// 부족민 행동 점수(가벼운 Utility, M0 확정 사항 1번)와 꿈 가중치(7번) 튜닝 수치. 전부 임시값.
    ///
    /// 점수 = 기본 점수(WorkPriorityManager 우선순위: 1→3점, 2→2점, 3→1점, 사냥은 HuntBaseScore)
    ///      + 굶주림 보정(부족이 굶주리면 먹을 것을 구하는 일 ↑)
    ///      + 신의 가중치(꿈: 용기 → 사냥 ↑, 두려움 → 사냥 ↓).
    /// 점수가 높은 일부터 시도한다. 꿈은 명령이 아니라 이 점수에 얹히는 가중치일 뿐이라, 근처에 사냥감이 없으면
    /// 용기의 꿈을 꾼 사람도 결국 다른 일을 한다 — "신은 기울일 뿐, 결정은 사람이 한다".
    /// </summary>
    [CreateAssetMenu(fileName = "BehaviorConfig", menuName = "CivilizationSim/Config/Behavior")]
    public class BehaviorConfig : ScriptableObject
    {
        [Header("행동 점수")]
        [Tooltip("채집(우선순위 1 = 3점)보다 조금 높게 — 감지 반경 안에 사냥감이 보이면 사냥에 나선다. " +
                 "2026-10-19 Play 확인: 2점이었을 때는 사슴을 마을 5칸 앞까지 데려와도 나무 베기에 밀려 아무도 사냥하지 않았다.")]
        [SerializeField] private float huntBaseScore = 3.5f;
        [Tooltip("부족 식량이 인구 x StarvingFoodPerPerson 미만이면 '굶주림'으로 보고 먹을 것을 구하는 일(채집·사냥·농경)에 더하는 점수.")]
        [SerializeField] private float hungerFoodBonus = 2f;
        [SerializeField, Min(0f)] private float starvingFoodPerPerson = 2f;

        [Header("탐색 반경")]
        [Tooltip("정착지에서 이 거리(직선) 안의 동물만 사냥감으로 알아챈다. 사슴 무리가 이보다 멀면 사냥꾼은 모른다 — 신이 이끌어야 한다. " +
                 "M0ScenarioConfig의 사슴 거리(최소) - 사슴 배회 반경보다 작아야 개입 없는 사냥이 안 생긴다. " +
                 "2026-10-20 Play 확인: 사람 위치 기준 7칸이었을 때는 나무하러 나간 사람이 그 자리에서 7칸을 더 봐서 Day 16에 개입 없이 사슴을 잡았다.")]
        [SerializeField, Min(1)] private int huntDetectRadius = 12;
        [Tooltip("이만큼(틱) 쫓아도 못 잡으면 포기한다. 틱 = JobAssignmentSystem.tickInterval(0.5초).")]
        [SerializeField, Min(1)] private int huntChaseTimeoutTicks = 40;

        [Header("꿈 — 용기")]
        [SerializeField] private float courageHuntBonus = 3f;
        [Tooltip("채집 탐색 반경에 더한다(먼 곳으로 나선다).")]
        [SerializeField] private int courageRadiusBonus = 6;
        [Tooltip("사냥감 감지 반경에 더한다. 사슴 무리(정착지에서 19~25칸)에 닿을 만큼 커야 용기의 꿈이 사냥으로 이어진다.")]
        [SerializeField] private int courageHuntRadiusBonus = 10;

        [Header("꿈 — 두려움")]
        [SerializeField] private float fearHuntPenalty = 3f;
        [SerializeField] private int fearRadiusPenalty = 4;

        [Header("꿈 — 분노")]
        [Tooltip("Tick당 작업 진척도에 더한다.")]
        [SerializeField, Min(0)] private int angerWorkBonus = 1;

        [Header("꿈 — 평온 / 굶주림")]
        [Tooltip("하루 식량을 못 먹은 사람의 배고픔 증가량.")]
        [SerializeField, Min(0)] private int starvingHungerIncrease = 25;
        [Tooltip("먹은 사람의 배고픔 감소량.")]
        [SerializeField, Min(0)] private int fedHungerRecovery = 30;
        [Tooltip("평온의 꿈을 꾼 사람은 배고픔 증가에 이 배율을 곱한다.")]
        [SerializeField, Range(0f, 1f)] private float calmHungerMultiplier = 0.5f;

        public float HuntBaseScore => huntBaseScore;
        public float HungerFoodBonus => hungerFoodBonus;
        public float StarvingFoodPerPerson => starvingFoodPerPerson;
        public int HuntDetectRadius => huntDetectRadius;
        public int HuntChaseTimeoutTicks => huntChaseTimeoutTicks;
        public float CourageHuntBonus => courageHuntBonus;
        public int CourageRadiusBonus => courageRadiusBonus;
        public int CourageHuntRadiusBonus => courageHuntRadiusBonus;
        public float FearHuntPenalty => fearHuntPenalty;
        public int FearRadiusPenalty => fearRadiusPenalty;
        public int AngerWorkBonus => angerWorkBonus;
        public int StarvingHungerIncrease => starvingHungerIncrease;
        public int FedHungerRecovery => fedHungerRecovery;
        public float CalmHungerMultiplier => calmHungerMultiplier;
    }
}
