using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 1단계 시간 제한 위기 "맹수(늑대) 무리의 습격" 수치(구현 계획 1단계 "위기 1종, 시간 제한 + 예고").
    /// **위기 종류(늑대/첫 겨울)는 사용자 결정 사항 — 지금은 Claude 임시안 "늑대 무리"**(Docs/ReviewList.md "1단계").
    /// 하루 = SimulationClock.realSecondsPerDay(15초). 전부 임시값.
    /// </summary>
    [CreateAssetMenu(fileName = "CrisisConfig", menuName = "CivilizationSim/Config/Crisis")]
    public class CrisisConfig : ScriptableObject
    {
        [Header("언제")]
        [Tooltip("첫 위기가 시작되는 날. 8일 = 40초 — 부족이 스스로 사는 모습을 먼저 보여준다(검증 질문 ①).")]
        [SerializeField, Min(1)] private int firstCrisisDay = 8;
        [Tooltip("위기가 끝난 뒤(막았든 못 막았든) 다음 위기까지의 날. 20일 = 100초 — '10분에 개입이 필요한 위기 2회 이상'(공통 위험 신호)을 넘기게.")]
        [SerializeField, Min(1)] private int daysBetweenCrises = 20;
        [Tooltip("켜면 날수만으로 오지 않는다(임시안): 겨울이고 지역의 사슴이 늑대 한 마리에 deerPerWolfBelow마리보다 적을 때만 무리가 마을로 온다 — "
                 + "가뭄이 든 해나 사슴을 많이 잡은 해의 겨울에 온다. 앞 위기에서 daysBetweenCrises가 지난 뒤여야 한다. 끄면 날수마다 온다.")]
        [SerializeField] private bool triggerByHungryWolves = true;
        [SerializeField, Min(0f)] private float deerPerWolfBelow = 6f;

        [Header("다가옴 (위기 시계)")]
        [Tooltip("예고부터 습격까지의 날. 6일 = 30초.")]
        [SerializeField, Min(1)] private int daysToStrike = 6;
        [Tooltip("늑대 무리가 처음 나타나는 거리(정착지에서, 타일). 정착지 시야(30)보다 조금 밖 — 첫날에는 울음만 들리고, 다가오며 보이기 시작한다.")]
        [SerializeField, Min(5)] private int startDistance = 34;
        [Tooltip("이 거리까지 오면 습격이다(마지막 날 무리가 여기에 닿도록 날마다 다가온다).")]
        [SerializeField, Min(0)] private int strikeDistance = 3;
        [SerializeField, Min(1)] private int wolfCount = 4;

        [Header("막기")]
        [Tooltip("플레이어가 무리의 늑대에 빙의해 무리를 정착지에서 이 거리 이상 데려가면 무리는 마을을 비켜 간다.")]
        [SerializeField, Min(1)] private int avertDistance = 40;
        [Tooltip("위기의 늑대에는 신격과 상관없이 깃들 수 있다(평소 늑대는 정령부터). 끄면 신격 규칙을 그대로 따른다.")]
        [SerializeField] private bool allowPossessionRegardlessOfRank = true;

        [Header("습격")]
        [Tooltip("두려움의 꿈을 꾼 사람이 하나라도 있으면 사람들이 불가에 모여 있어 아무도 죽지 않는다(식량 손실은 foodLossWhenGuarded). 대가는 꿈을 보낼 때 쓴 믿음뿐이다.")]
        [SerializeField] private bool fearDreamPreventsDeath = true;
        [SerializeField, Min(0)] private int deathsOnStrike = 1;
        [Tooltip("습격 때 잃는 창고 식량(야생·곡물 각각) 비율.")]
        [SerializeField, Range(0f, 1f)] private float foodLossOnStrike = 0.5f;
        [Tooltip("두려움의 꿈으로 막은 습격에서 잃는 식량 비율. 0 = 피해 없음(사용자 결정).")]
        [SerializeField, Range(0f, 1f)] private float foodLossWhenGuarded = 0f;
        [Tooltip("습격·회피 뒤 무리가 물러가는 거리.")]
        [SerializeField, Min(5)] private int retreatDistance = 50;
        [Tooltip("물러간 무리가 이 날 수 뒤에 사라진다(위기마다 늑대가 쌓이지 않게).")]
        [SerializeField, Min(1)] private int despawnAfterDays = 6;

        [Header("믿음")]
        [Tooltip("위기를 막았을 때 오르는 믿음(함께 넘긴 위기, 4.6).")]
        [SerializeField, Min(0f)] private float avertedBelief = 10f;

        [Header("사건 기록(Outcome) — 1층 N11 ⚠ 임시값")]
        [Tooltip("습격으로 피해를 입은 Outcome의 중요도(0~1).")]
        [SerializeField, Range(0f, 1f)] private float struckStakes = 1f;
        [Tooltip("위기가 피해 없이 지나간 Outcome(막음, 불가를 지켜 피해 없음)의 중요도(0~1).")]
        [SerializeField, Range(0f, 1f)] private float avertedStakes = 0.8f;

        [Header("켜고 끄기")]
        [Tooltip("꺼 두면 늑대 무리 위기가 시작되지 않는다. R7의 임시안(굶주린 늑대 — triggerByHungryWolves)으로 켜 두었다.")]
        [SerializeField] private bool crisisEnabled = true;

        public bool CrisisEnabled => crisisEnabled;
        public float StruckStakes => struckStakes;
        public float AvertedStakes => avertedStakes;
        public int FirstCrisisDay => firstCrisisDay;
        public int DaysBetweenCrises => daysBetweenCrises;
        public bool TriggerByHungryWolves => triggerByHungryWolves;
        public float DeerPerWolfBelow => deerPerWolfBelow;
        public int DaysToStrike => daysToStrike;
        public int StartDistance => startDistance;
        public int StrikeDistance => strikeDistance;
        public int WolfCount => wolfCount;
        public int AvertDistance => avertDistance;
        public bool AllowPossessionRegardlessOfRank => allowPossessionRegardlessOfRank;
        public bool FearDreamPreventsDeath => fearDreamPreventsDeath;
        public int DeathsOnStrike => deathsOnStrike;
        public float FoodLossOnStrike => foodLossOnStrike;
        public float FoodLossWhenGuarded => foodLossWhenGuarded;
        public int RetreatDistance => retreatDistance;
        public int DespawnAfterDays => despawnAfterDays;
        public float AvertedBelief => avertedBelief;
    }
}
