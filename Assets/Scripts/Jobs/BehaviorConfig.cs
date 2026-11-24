using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// 부족민 행동 점수(가벼운 Utility, M0 확정 사항 1번)와 꿈 가중치(7번) 튜닝 수치. 전부 임시값.
    ///
    /// 점수 = 기본 점수(WorkPriorityManager 우선순위: 1→3점, 2→2점, 3→1점, 사냥은 HuntBaseScore)
    ///      + 굶주림 보정(부족이 굶주리면 먹을 것을 구하는 일 ↑)
    ///      + 플레이어의 가중치(꿈: 용기 → 사냥 ↑, 두려움 → 사냥 ↓).
    /// 점수가 높은 일부터 시도한다. 꿈은 명령이 아니라 이 점수에 얹히는 가중치일 뿐이라, 근처에 사냥감이 없으면
    /// 용기의 꿈을 꾼 사람도 결국 다른 일을 한다 — "플레이어는 기울일 뿐, 결정은 사람이 한다".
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

        [Header("채집 난이도")]
        [Tooltip("야생 식량 채집 한 번에 드는 작업량(Tick당 도구 단계만큼 진척 — 석기 1). 나무·돌·광석은 JobAssignmentSystem.jobWorkRequired(3)를 쓴다. " +
                 "하루가 길수록(SimulationClock.realSecondsPerDay) 하루에 할 수 있는 채집 횟수가 늘어 굶주림 압박이 약해지므로, 하루 길이와 함께 맞춘다.")]
        [SerializeField, Min(1)] private int gatherFoodWorkRequired = 21;

        [Header("밤 모임·대화 — 밤이 되면 정착지 모닥불 곁에 모여 쉬거나 이야기한다. 소문은 이야기로 퍼진다")]
        [Tooltip("모닥불에서 이 거리(칸) 안의 빈 칸으로 모인다.")]
        [SerializeField, Min(0)] private int nightGatherRadius = 2;
        [Tooltip("이 거리(칸) 안에 모여 있는 같은 부족 사람과 이야기한다. 모닥불 양쪽에 앉은 사람끼리도 닿도록 모이는 반경의 두 배 넘게.")]
        [SerializeField, Min(1)] private int talkPartnerRadius = 6;
        [Tooltip("이야기 한 번의 길이(Tick, 0.5초).")]
        [SerializeField, Min(1)] private int talkTicks = 4;
        [Tooltip("이야기를 마치고 다음 이야기를 시작하기까지 쉬는 Tick.")]
        [SerializeField, Min(0)] private int talkCooldownTicks = 2;
        [Tooltip("모닥불 곁에서 쉬는 동안 Tick마다 풀리는 피로. 이야기하는 동안은 이 값의 절반.")]
        [SerializeField, Min(0f)] private float nightRestRecoveryPerTick = 4f;
        [Tooltip("밤의 이 지점(0~1)부터 모닥불 곁에서 잔다. 그 전에는 모여서 이야기한다. 0.55면 밤 9초 가운데 뒤쪽 4초쯤. 1이면 자지 않는다. ⚠ 임시값")]
        [SerializeField, Range(0f, 1f)] private float nightSleepStart = 0.55f;
        [Tooltip("자는 동안 피로가 풀리는 속도(nightRestRecoveryPerTick에 곱함). ⚠ 임시값")]
        [SerializeField, Min(0f)] private float sleepRecoveryMultiplier = 1.5f;

        [Header("정찰과 사냥패 (부족의 자율 행동) ⚠ 임시값")]
        [Tooltip("켜면 부족마다 하루에 한 사람이 정착지 둘레의 한 방향으로 정찰을 다녀오고, 사냥감 무리를 보면 다음 날 사냥패가 그쪽으로 간다.")]
        [SerializeField] private bool scoutEnabled = true;
        [Tooltip("정찰꾼이 어떤 방향으로 처음 나갈 때의 거리(칸). 사람은 1초에 2칸쯤 가고 낮은 21초다 — 24칸이면 가는 데 12초.")]
        [SerializeField, Min(4)] private int scoutDistance = 24;
        [Tooltip("어떤 방향을 끝까지 가 봤는데 사냥감 무리가 없었으면, 부족이 그것을 기억하고 다음에 그 방향으로 갈 때 이만큼(칸) 더 멀리 간다.")]
        [SerializeField, Min(0)] private int scoutDistanceStep = 12;
        [Tooltip("정찰 거리의 상한(칸). 먼 정찰은 하루 낮에 다녀올 수 없어 정찰꾼이 밤에도 걷고 다음 날 돌아온다 — 60칸이면 오가는 데 이틀.")]
        [SerializeField, Min(4)] private int scoutDistanceMax = 60;
        [Tooltip("정찰꾼·사냥패가 나가 있는 최대 날수(떠난 날 포함). 넘으면 돌아온다. 사람은 쉬지 않고 34칸쯤 걷고 지치면 그 자리에서 쉬었다 간다 — 60칸을 가는 데 이틀째 아침까지 걸린다.")]
        [SerializeField, Min(1)] private int forayMaxDays = 3;
        [Tooltip("사냥패가 한 번 떠난 뒤 다시 떠나기까지의 날수. 길수록 사냥감이 천천히 준다. 15면 한 해(40일)에 두세 번.")]
        [SerializeField, Min(0)] private int huntPartyCooldownDays = 15;
        [Tooltip("본 무리의 살아 있는 짐승이 이 수보다 적으면 사냥패를 보내지 않는다 — 작은 무리는 남겨 둔다.")]
        [SerializeField, Min(1)] private int huntPartyMinHerd = 4;
        [Tooltip("부족이 본 무리의 자리를 기억하는 날수. 기억하는 동안은 정찰꾼을 보내지 않고 사냥패 차례를 기다린다. 지나면 잊고 다시 살피러 나간다.")]
        [SerializeField, Min(1)] private int herdSightingKeepDays = 30;
        [Tooltip("무리를 본 방향이 있는 부족은 다음 사냥패를 보낼 수 있는 날의 이 날수 전부터만 정찰꾼을 보낸다 — 먼 무리는 다녀오는 데 이틀쯤 걸린다.")]
        [SerializeField, Min(0)] private int scoutLeadDays = 3;
        [Tooltip("정찰꾼이 사냥감 무리를 알아보는 거리(칸).")]
        [SerializeField, Min(1)] private int scoutSightRadius = 10;
        [Tooltip("일할 수 있는 어른이 이 수보다 적은 부족은 정찰을 보내지 않는다.")]
        [SerializeField, Min(1)] private int scoutMinAdults = 4;
        [Tooltip("사냥패의 사람 수(최대).")]
        [SerializeField, Min(1)] private int huntPartySize = 3;
        [Tooltip("사냥패가 부족의 일할 수 있는 어른 가운데 차지할 수 있는 최대 비율.")]
        [SerializeField, Range(0.1f, 1f)] private float huntPartyMaxShare = 0.5f;
        [Tooltip("사냥패가 본 자리에서 이 거리(칸) 안에 닿으면 둘레의 사냥감을 찾아 쫓는다.")]
        [SerializeField, Min(1)] private int huntTripArriveRadius = 6;

        [Header("짓기 (부족 자율 건설, 2026-10-28)")]
        [Tooltip("부족이 무언가를 짓기로 정했는데 나무가 모자라면 나무 베기에 더하는 점수. 나무 베기(2점)가 굶주리지 않을 때의 채집(3점)을 넘게.")]
        [SerializeField] private float plannedBuildingWoodBonus = 1.5f;
        [Tooltip("부족 창고의 나무가 이 값 이상이면 나무를 베러 가지 않는다(짓기로 정한 건물의 나무가 모자랄 때는 벤다). 벤 자리는 풀밭이 되므로, 쓸 곳 없는 나무를 계속 베면 정착지 둘레의 숲·덤불과 열매가 사라진다. 0이면 제한 없이 벤다. ⚠ 임시값")]
        [SerializeField, Min(0)] private int woodStockTarget = 60;
        [Tooltip("공사(Build)에 더하는 점수. 공사 Job은 부족이 짓기로 정했을 때만 생긴다 — 굶주리지 않을 때의 채집(3점)보다 높게, 굶주릴 때의 채집(5점)보다는 낮게.")]
        [SerializeField] private float buildWorkBonus = 1.5f;

        [Header("탐색 반경")]
        [Tooltip("정착지에서 이 거리(직선) 안의 동물만 사냥감으로 알아챈다. 사슴 무리가 이보다 멀면 사냥꾼은 모른다 — 플레이어가 이끌어야 한다. " +
                 "M0ScenarioConfig의 사슴 거리(최소) - 사슴 배회 반경보다 작아야 개입 없는 사냥이 안 생긴다. " +
                 "2026-10-20 Play 확인: 사람 위치 기준 7칸이었을 때는 나무하러 나간 사람이 그 자리에서 7칸을 더 봐서 Day 16에 개입 없이 사슴을 잡았다.")]
        [SerializeField, Min(1)] private int huntDetectRadius = 12;
        [Tooltip("이만큼(틱) 쫓아도 못 잡으면 포기한다. 틱 = JobAssignmentSystem.tickInterval(0.5초).")]
        [SerializeField, Min(1)] private int huntChaseTimeoutTicks = 40;

        [Header("징조 알아채기 — 사람은 움직임만 본다 (Docs/Design/SignPerception.md)")]
        [Tooltip("사람이 길잡이 종 짐승(새)의 움직임을 지켜보는 반경(타일). 이 밖의 짐승은 이상함 값이 줄기만 한다.")]
        [SerializeField, Min(1)] private int signObserveRadius = 8;
        [Tooltip("다가옴 사건 한 번에 더하는 값: 짐승이 그 종의 도주 거리(FleeRadius) 안에 달아나지 않고 나타남. 보통 새는 그 거리에서 달아난다.")]
        [SerializeField, Min(0f)] private float signApproachScore = 60f;
        [Tooltip("따라붙음 사건 한 번에 더하는 값: 사람이 걷는 동안 짐승이 이 반경 안에서 함께 움직임.")]
        [SerializeField, Min(0f)] private float signTrailScore = 52f;
        [Tooltip("신호가 이 Tick만큼 이어져야 사건이다. 동물이 다음 판단(AnimalManager.aiInterval)을 내릴 시간보다 길어야 보통 새를 사건으로 치지 않는다.")]
        [SerializeField, Min(1)] private int signCueConfirmTicks = 2;
        [Tooltip("따라붙음이 이 Tick만큼 이어져야 사건이다. 보통 새가 우연히 사람과 같은 쪽으로 잠깐 움직인 것은 사건이 아니다. 6 = 3초.")]
        [SerializeField, Min(1)] private int signTrailConfirmTicks = 6;
        [Tooltip("같은 사람·같은 짐승의 사건 사이에 둘 최소 간격(Tick). 6 = 3초.")]
        [SerializeField, Min(0)] private int signEventCooldownTicks = 6;
        [Tooltip("사건이 거듭될 때마다 세기에 곱한다(습관화).")]
        [SerializeField, Range(0.05f, 1f)] private float signHabituationFactor = 0.8f;
        [Tooltip("같은 사람·같은 짐승에게서 이 횟수를 넘는 사건은 일어나지 않는다.")]
        [SerializeField, Min(1)] private int signHabituationMaxRepeats = 4;
        [Tooltip("짐승이 이 Tick 동안 신호를 보이지 않으면 습관화가 풀린다. 40 = 20초.")]
        [SerializeField, Min(1)] private int signHabituationRecoverTicks = 40;
        [Tooltip("사건이 만드는 Clue의 눈에 띔(0~1). 습관화 세기가 곱해진다.")]
        [SerializeField, Range(0f, 1f)] private float signClueSalience = 0.8f;
        [SerializeField, Min(1f)] private float signTrailRadius = 4f;
        [Tooltip("따라붙음을 보는 구간(Tick). 4 = 2초.")]
        [SerializeField, Min(1)] private int signTrailWindowTicks = 4;
        [Tooltip("따라붙음 구간 동안 사람이 이만큼(타일) 넘게 움직여야 '걷는 중'이다. 짐승은 그 절반 이상을 같은 쪽으로 움직여야 한다.")]
        [SerializeField, Min(0.5f)] private float signTrailMinMove = 2f;
        [Tooltip("신호가 끊긴 Tick마다 뺀다. 신호가 이어지는 동안에는 값이 그대로다.")]
        [SerializeField, Min(0f)] private float signSuspicionDecay = 4f;
        [Tooltip("이 값 이상이면 의심 — 머리 위 '?'. 따라가던 사람은 이 아래로 떨어지면 그만둔다.")]
        [SerializeField, Min(0f)] private float signSuspectThreshold = 30f;
        [Tooltip("이 값 이상이면 알아챔 — 그 짐승 따라가기가 작업 후보에 오른다. 따라갈지는 작업 점수가 정한다(플레이어는 사람을 움직이지 못한다).")]
        [SerializeField, Min(1f)] private float signNoticeThreshold = 100f;
        [Tooltip("굶주린 부족 사람의 이상함 배율 — 먹을 것으로 이끄는 무언가를 찾는다.")]
        [SerializeField, Min(0f)] private float signStarvingMultiplier = 1.5f;
        [Tooltip("믿음을 나눈 사람(Human.IsBeliever)의 이상함 배율 — 이상한 일을 겪은 사람은 다음 징조를 더 빨리 본다.")]
        [SerializeField, Min(0f)] private float signBelieverMultiplier = 1.5f;

        [Header("징조 — 알아챈 짐승을 따라감 (2026-10-21)")]
        [Tooltip("징조를 따라가는 일의 기본 점수. 먹을 것을 구하는 일로 쳐서 굶주리면 HungerFoodBonus가 붙는다 — 배고픈 사람일수록 '저 짐승이 먹을 것으로 이끈다'고 읽는다. " +
                 "2026-10-21 Play 확인: 2.5였을 때는 굶주려도 채집(3+2=5)이 이겨 아무도 따라가지 않았다 — 사냥과 같은 3.5.")]
        [SerializeField] private float followSignBaseScore = 3.5f;
        [Tooltip("용기의 꿈을 꾼 사람은 따라가기 쉽고, 두려움의 꿈을 꾼 사람은 피한다.")]
        [SerializeField] private float courageFollowBonus = 2f;
        [SerializeField] private float fearFollowPenalty = 3f;
        [Tooltip("짐승과 이 직선 거리까지 다가가면 멈춰서 지켜본다(짐승을 덮치지 않는다). 새의 도주 거리(2)와 같게 둔다 — 그 거리에서 달아나지 않는 새는 '다가옴' 신호를 계속 주고, 달아나는 보통 새는 신호를 잃는다.")]
        [SerializeField, Min(1)] private int followKeepDistance = 2;
        [Tooltip("따라가는 사람이 자기 주변 이 거리 안에서 다른 사냥감을 보면 사냥에 나선다.")]
        [SerializeField, Min(1)] private int followPreyDetectRadius = 7;
        [Tooltip("빙의가 끝난 뒤 그 짐승 발밑의 빛이 사그라드는 시간(플레이어의 화면 표시, HuntSignViewManager). 사람이 따라가기를 그만두는 때는 이상함 값이 정한다.")]
        [SerializeField, Min(0f)] private float followLingerSeconds = 6f;
        [Tooltip("빙의가 끝난 짐승도 이 초 동안은 사냥하지 않는다 — 방금까지 징조였다. 2026-10-21 Play 확인: 빙의가 끝나자마자 그 사슴이 사냥당해 '빙의했던 사슴을 잡았다'로 보였다.")]
        [SerializeField, Min(0f)] private float signSparedSeconds = 20f;
        [Tooltip("이만큼(틱) 따라가도 사냥감을 못 찾으면 그만둔다.")]
        [SerializeField, Min(1)] private int followMaxTicks = 80;
        [Tooltip("다른 일을 하던 사람이 징조를 보고 따를지 다시 고민하기까지의 간격(초). 매 틱 일을 바꾸며 흔들리지 않게.")]
        [SerializeField, Min(0f)] private float signReconsiderSeconds = 4f;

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

        [Header("꿈 — 지도자")]
        [Tooltip("지도자가 꾼 꿈은 효과가 이 배율만큼 세다(GameConcept.md 4.13 '꿈과 가호의 효과가 일반 부족민보다 크다'). 1이면 차이 없음. ⚠ 임시값")]
        [SerializeField, Min(1f)] private float leaderDreamMultiplier = 1.5f;

        [Header("성공 확률 — 1층 N7 ⚠ 임시값")]
        [Tooltip("사냥감에 따라붙었을 때 잡을 확률.")]
        [SerializeField, Range(0f, 1f)] private float huntSuccessChance = 0.7f;
        [Tooltip("야생 식량을 채집하러 가서 거둘 확률. 실패하면 빈손이고 그 자리의 식량은 남는다.")]
        [SerializeField, Range(0f, 1f)] private float gatherFoodSuccessChance = 0.85f;
        [Tooltip("사냥에 실패한 사람이 다시 사냥에 나서기까지 걸리는 시간(초). 15초 = 하루.")]
        [SerializeField, Min(0f)] private float huntRetryCooldownSeconds = 15f;

        public float HuntSuccessChance => huntSuccessChance;
        public float GatherFoodSuccessChance => gatherFoodSuccessChance;
        public float HuntRetryCooldownSeconds => huntRetryCooldownSeconds;

        [Header("사건 기록(Outcome) — 1층 N11 ⚠ 임시값")]
        [Tooltip("사냥 Outcome의 중요도(0~1) — 부족이 굶주리지 않을 때.")]
        [SerializeField, Range(0f, 1f)] private float huntStakes = 0.4f;
        [Tooltip("사냥 Outcome의 중요도(0~1) — 부족이 굶주릴 때.")]
        [SerializeField, Range(0f, 1f)] private float huntStakesStarving = 0.8f;
        [Tooltip("채집·수확 Outcome의 중요도(0~1) — 부족이 굶주리지 않을 때. 자주 일어나는 일이라 낮게 둔다.")]
        [SerializeField, Range(0f, 1f)] private float gatherStakes = 0.1f;
        [Tooltip("채집·수확 Outcome의 중요도(0~1) — 부족이 굶주릴 때.")]
        [SerializeField, Range(0f, 1f)] private float gatherStakesStarving = 0.5f;

        public float GetHuntStakes(bool starving) => starving ? huntStakesStarving : huntStakes;
        public float GetGatherStakes(bool starving) => starving ? gatherStakesStarving : gatherStakes;

        public float HuntBaseScore => huntBaseScore;
        public float PlannedBuildingWoodBonus => plannedBuildingWoodBonus;
        public int WoodStockTarget => woodStockTarget;
        public float BuildWorkBonus => buildWorkBonus;
        public int SignObserveRadius => signObserveRadius;
        public float SignApproachScore => signApproachScore;
        public float SignTrailScore => signTrailScore;
        public int SignCueConfirmTicks => signCueConfirmTicks;
        public int SignTrailConfirmTicks => signTrailConfirmTicks;
        public int SignEventCooldownTicks => signEventCooldownTicks;
        public float SignHabituationFactor => signHabituationFactor;
        public int SignHabituationMaxRepeats => signHabituationMaxRepeats;
        public int SignHabituationRecoverTicks => signHabituationRecoverTicks;
        public float SignClueSalience => signClueSalience;
        public float SignTrailRadius => signTrailRadius;
        public int SignTrailWindowTicks => signTrailWindowTicks;
        public float SignTrailMinMove => signTrailMinMove;
        public float SignSuspicionDecay => signSuspicionDecay;
        public float SignSuspectThreshold => signSuspectThreshold;
        public float SignNoticeThreshold => signNoticeThreshold;
        public float SignStarvingMultiplier => signStarvingMultiplier;
        public float SignBelieverMultiplier => signBelieverMultiplier;
        public float FollowSignBaseScore => followSignBaseScore;
        public float CourageFollowBonus => courageFollowBonus;
        public float FearFollowPenalty => fearFollowPenalty;
        public int FollowKeepDistance => followKeepDistance;
        public int FollowPreyDetectRadius => followPreyDetectRadius;
        public float FollowLingerSeconds => followLingerSeconds;
        public float SignSparedSeconds => signSparedSeconds;
        public int FollowMaxTicks => followMaxTicks;
        public float SignReconsiderSeconds => signReconsiderSeconds;
        public float HungerFoodBonus => hungerFoodBonus;
        public float StarvingFoodPerPerson => starvingFoodPerPerson;
        public int GatherFoodWorkRequired => gatherFoodWorkRequired;
        public int NightGatherRadius => nightGatherRadius;
        public int TalkPartnerRadius => talkPartnerRadius;
        public int TalkTicks => talkTicks;
        public int TalkCooldownTicks => talkCooldownTicks;
        public float NightRestRecoveryPerTick => nightRestRecoveryPerTick;
        [Header("무리 명령 — 의존 (BandOrders.HuntLean −2 ~ +2)")]
        [Tooltip("의존을 한 칸 기울일 때마다 사냥 점수에 더하는 값(임시값, 채집 쪽이면 뺀다). 사냥 기본 3.5, 채집 기본 3 — 채집 쪽으로 한 칸이면 채집이 먼저가 된다.")]
        [SerializeField, Min(0f)] private float orderLeanScorePerStep = 0.75f;
        [Tooltip("의존 다섯 칸(채집에 기댄다 → 사냥에 기댄다)마다 사냥패를 다시 보내기까지의 날수(임시값). 가운데 칸은 huntPartyCooldownDays와 같게 둔다.")]
        [SerializeField] private int[] orderLeanPartyCooldownDays = { 40, 24, 15, 10, 6 };
        [Tooltip("의존 칸마다 사냥패를 보내는 무리의 최소 마릿수(임시값) — 채집에 기댄다 ~ 사냥에 기댄다. 사냥에 기대면 작은 무리도 쫓아 그 터의 사슴이 빨리 준다.")]
        [SerializeField] private int[] orderLeanPartyMinHerd = { 6, 5, 4, 3, 2 };
        [Tooltip("의존 다섯 칸마다 사냥패의 사람 수(최대)에 더하는 값(임시값).")]
        [SerializeField] private int[] orderLeanPartySizeBonus = { -1, 0, 0, 1, 2 };

        [Header("무리 명령 — 터 옮기기")]
        [Tooltip("터를 옮길 때 한 사람이 들고 가는 양(임시값). 사람 수 × 이 값을 넘는 창고의 것은 옛 터에 두고 간다. 먹을 것부터 챙긴다.")]
        [SerializeField, Min(0)] private int moveCarryPerPerson = 30;
        [Tooltip("지금 터에서 이 거리(칸)보다 가까운 곳으로는 옮기지 않는다(임시값).")]
        [SerializeField, Min(1)] private int moveMinDistance = 6;

        [Header("무리 명령 — 땅에 손대기(불)")]
        [Tooltip("불을 놓으라는 명령이 있을 때 불 놓기 작업의 점수(임시값). 채집 기본 3, 굶주릴 때의 먹을 것 구하기보다는 낮게.")]
        [SerializeField] private float fireOrderScore = 4.5f;
        [Tooltip("불 놓기 작업의 작업량(Tick).")]
        [SerializeField, Min(1)] private int fireWorkRequired = 4;
        [Tooltip("정착지에서 이 거리(칸)보다 먼 곳에는 불을 놓으라고 명령할 수 없다(임시값).")]
        [SerializeField, Min(1)] private int fireMaxDistance = 45;
        [Tooltip("불이 이웃 칸으로 옮겨붙을 확률 — 풀밭, 덤불, 숲 순서(임시값). 물·강·습지·산·맨땅·건물은 타지 않는다.")]
        [SerializeField] private float[] fireSpreadByVegetation = { 0.7f, 0.8f, 0.72f };
        [Tooltip("계절(봄·여름·가을·겨울)마다 옮겨붙을 확률에 곱하는 값(임시값). 마른 가을에 멀리 번진다.")]
        [SerializeField] private float[] fireSeasonMultiplier = { 0.85f, 1f, 1.15f, 0.6f };
        [Tooltip("불 한 번에 탈 수 있는 칸의 상한(임시값).")]
        [SerializeField, Min(1)] private int fireMaxTiles = 220;
        [Tooltip("불이 한 겹 번지는 데 걸리는 시간(초, 게임 시간).")]
        [SerializeField, Min(0.01f)] private float fireStepSeconds = 0.35f;

        [Header("무리 명령 — 땅에 손대기(개간)")]
        [Tooltip("개간하라는 명령이 있을 때 그 자리의 나무를 베는 작업의 점수(임시값). 불 놓기보다 낮고 채집 기본 3보다 높게.")]
        [SerializeField] private float clearOrderScore = 3.6f;
        [Tooltip("개간할 자리의 반경(칸) — 고른 칸을 가운데로 한 (2r+1)×(2r+1) 안의 덤불·숲을 벤다(임시값).")]
        [SerializeField, Min(1)] private int clearRadius = 4;
        [Tooltip("정착지에서 이 거리(칸)보다 먼 곳은 개간하라고 명령할 수 없다(임시값).")]
        [SerializeField, Min(1)] private int clearMaxDistance = 30;
        [Tooltip("개간 자리에 한 번에 걸어 두는 벌목 작업의 수(임시값) — 여러 사람이 함께 벤다.")]
        [SerializeField, Min(1)] private int clearOpenJobs = 3;
        [Tooltip("개간 벌목 한 칸의 작업량(Tick).")]
        [SerializeField, Min(1)] private int clearWorkRequired = 3;

        public float ClearOrderScore => clearOrderScore;
        public int ClearRadius => clearRadius;
        public int ClearMaxDistance => clearMaxDistance;
        public int ClearOpenJobs => clearOpenJobs;
        public int ClearWorkRequired => clearWorkRequired;

        public float FireOrderScore => fireOrderScore;
        public int FireWorkRequired => fireWorkRequired;
        public int FireMaxDistance => fireMaxDistance;
        public int FireMaxTiles => fireMaxTiles;
        public float FireStepSeconds => fireStepSeconds;

        /// <summary>식생 단계(1 풀밭, 2 덤불, 3 숲)와 계절에 따른 옮겨붙을 확률.</summary>
        public float GetFireSpreadChance(int vegetationStage, int seasonIndex)
        {
            int v = vegetationStage - 1;
            float chance = fireSpreadByVegetation != null && v >= 0 && v < fireSpreadByVegetation.Length ? fireSpreadByVegetation[v] : 0f;
            float season = fireSeasonMultiplier != null && seasonIndex >= 0 && seasonIndex < fireSeasonMultiplier.Length ? fireSeasonMultiplier[seasonIndex] : 1f;
            return Mathf.Clamp01(chance * season);
        }

        public int MoveCarryPerPerson => moveCarryPerPerson;
        public int MoveMinDistance => moveMinDistance;
        public float OrderLeanScorePerStep => orderLeanScorePerStep;

        /// <summary>의존 칸(0~4)에 따른 사냥패 간격(날). 표가 비어 있으면 huntPartyCooldownDays.</summary>
        public int GetHuntPartyCooldownDays(int leanIndex)
        {
            return orderLeanPartyCooldownDays != null && leanIndex >= 0 && leanIndex < orderLeanPartyCooldownDays.Length
                ? Mathf.Max(0, orderLeanPartyCooldownDays[leanIndex]) : huntPartyCooldownDays;
        }

        /// <summary>의존 칸(0~4)에 따른 사냥패의 사람 수(최대). 1명 아래로 내려가지 않는다.</summary>
        public int GetHuntPartySize(int leanIndex)
        {
            int bonus = orderLeanPartySizeBonus != null && leanIndex >= 0 && leanIndex < orderLeanPartySizeBonus.Length
                ? orderLeanPartySizeBonus[leanIndex] : 0;
            return Mathf.Max(1, huntPartySize + bonus);
        }

        public float NightSleepStart => nightSleepStart;
        public bool ScoutEnabled => scoutEnabled;
        public int ScoutDistance => scoutDistance;
        public int ScoutDistanceStep => scoutDistanceStep;
        public int ScoutDistanceMax => Mathf.Max(scoutDistance, scoutDistanceMax);
        public int ScoutSightRadius => scoutSightRadius;
        public int ScoutMinAdults => scoutMinAdults;
        public int HuntPartySize => huntPartySize;
        public float HuntPartyMaxShare => huntPartyMaxShare;
        public int HuntTripArriveRadius => huntTripArriveRadius;
        public int ForayMaxDays => forayMaxDays;
        public int HerdSightingKeepDays => herdSightingKeepDays;
        public int ScoutLeadDays => scoutLeadDays;
        public int HuntPartyCooldownDays => huntPartyCooldownDays;
        public int HuntPartyMinHerd => huntPartyMinHerd;

        /// <summary>의존 칸(0~4)에 따른 "사냥패를 보낼 만한 무리"의 최소 마릿수. 사냥에 기댈수록 작은 무리에도 간다. 표가 비어 있으면 huntPartyMinHerd.</summary>
        public int GetHuntPartyMinHerd(int leanIndex)
        {
            return orderLeanPartyMinHerd != null && leanIndex >= 0 && leanIndex < orderLeanPartyMinHerd.Length
                ? Mathf.Max(1, orderLeanPartyMinHerd[leanIndex]) : huntPartyMinHerd;
        }
        public float SleepRecoveryMultiplier => sleepRecoveryMultiplier;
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
        public float LeaderDreamMultiplier => leaderDreamMultiplier;

        /// <summary>꿈 효과의 세기 배율 — 지도자면 LeaderDreamMultiplier, 아니면 1.</summary>
        public float GetDreamStrength(bool isLeader) => isLeader ? leaderDreamMultiplier : 1f;

        /// <summary>평온의 꿈 배고픔 배율에 꿈 세기를 반영한 값. 줄어드는 몫(1 - 배율)이 세기만큼 커지고, 0 아래로는 안 간다.</summary>
        public float GetCalmHungerMultiplier(float dreamStrength)
        {
            return Mathf.Clamp01(1f - (1f - calmHungerMultiplier) * dreamStrength);
        }
    }
}
