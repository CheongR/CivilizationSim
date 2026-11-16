using UnityEngine;
using UnityEngine.Serialization;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 플레이어의 시스템(M0) 튜닝 수치 한곳 — 개입 비용, 시야, 알아차림, 시련 (GameConcept.md 4장).
    /// 2026-10-21: 플레이어의 자원 "신력"(시작·상한·하루 획득)은 문명의 믿음으로 바뀌어 Society/BeliefConfig로 옮겼다.
    /// 아래 비용·손실은 모두 그 믿음에서 나간다.
    /// 7번 원칙대로 코드에 상수로 박지 않는다. **전부 임시값**(13장 미확정) — Play로 감을 보며 이 에셋만 고치면 된다.
    /// 꿈이 행동에 주는 가중치는 사람 행동 쪽 수치라 Jobs/BehaviorConfig에 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "GodConfig", menuName = "CivilizationSim/Config/God")]
    public class GodConfig : ScriptableObject
    {
        [Header("빙의 (비용은 믿음 — 그 문명의 믿음 내용과 맞으면 싸진다)")]
        [SerializeField, Min(0)] private int possessionStartCost = 5;
        [Tooltip("빙의 중 이 초마다 믿음 1씩 든다(시간당 소모, 4.2).")]
        [FormerlySerializedAs("possessionSecondsPerPower")]
        [SerializeField, Min(0.1f)] private float possessionSecondsPerBelief = 3f;
        [SerializeField, Min(1f)] private float possessionMaxSeconds = 30f;
        [Tooltip("빙의한 동물이 사냥당했을 때 잃는 믿음.")]
        [FormerlySerializedAs("possessedDeathPowerLoss")]
        [SerializeField, Min(0)] private int possessedDeathBeliefLoss = 10;

        [Header("꿈")]
        [SerializeField, Min(0)] private int dreamCost = 8;
        [Tooltip("꿈의 효과가 이어지는 날 수. 하루가 짧으면 하던 일을 끝내기도 전에 꿈이 끝나 효과가 거의 안 보인다(하루 5초·1일에서 확인).")]
        [SerializeField, Min(1)] private int dreamDurationDays = 3;

        [Header("시야 (안개)")]
        [Tooltip("플레이어의 거점(시작 지점) 주변 시야 반경.")]
        [SerializeField, Min(1)] private int sanctumSightRadius = 9;
        [Tooltip("믿는 자 주변 시야 = 이 값 + 믿음 x BelieverSightPerBelief.")]
        [SerializeField, Min(0)] private int believerSightBase = 3;
        [SerializeField, Min(0f)] private float believerSightPerBelief = 0.05f;
        [Tooltip("플레이어 부족 정착지 중심으로 늘 보이는 반경. 0이면 끔. " +
                 "2026-10-20 사용자 결정: 시간에 따른 변화 없이 정착지 기준으로 넓게(30칸) 본다. 믿지 않는 정착민 개인 시야는 없음.")]
        [FormerlySerializedAs("earlySettlementSightRadius")]
        [SerializeField, Min(0)] private int settlementSightRadius = 30;
        [Tooltip("지도자 주변 시야 반경. 지도자는 믿든 안 믿든 항상 시야의 근원이다(GameConcept.md 4.8, 4.13). 0이면 끔. ⚠ 임시값")]
        [SerializeField, Min(0)] private int leaderSightRadius = 8;

        [Header("알아차림 (결과 기반, M0 확정 사항 8번)")]
        [Tooltip("이상한 경험이 이 값 이상이면 그 사람이 플레이어를 알아차린다 — 그 일이 첫 믿음 내용이 된다(BeliefSystem). 이끈 사냥(40)을 세 번 겪으면 넘도록 100(사용자 결정 2026-11-11).")]
        [SerializeField, Min(1)] private int awarenessThreshold = 100;
        [Tooltip("알아차린 순간 그 사람의 믿음 공유 깊이(Human.Belief).")]
        [SerializeField, Range(1, 100)] private int initialBelief = 30;
        [Tooltip("플레이어가 이끈(빙의한) 무리를 사냥한 사람·목격자가 얻는 이상한 경험.")]
        [SerializeField, Min(0)] private int experienceLedHunt = 40;
        [Tooltip("용기의 꿈을 꾼 사람이 사냥에 성공했을 때.")]
        [SerializeField, Min(0)] private int experienceDreamHunt = 40;
        [Tooltip("꿈을 꾼 사람이 굶주린 부족을 위해 먹을 것을 구했을 때(꿈 하나당 한 번).")]
        [SerializeField, Min(0)] private int experienceDreamFood = 25;
        [Tooltip("이 반경 안에서 사냥을 본 사람도 목격자로 이상한 경험을 얻는다.")]
        [SerializeField, Min(0)] private int witnessRadius = 6;
        [Header("특이 개체(영묘한 짐승) — 흰 사슴·금빛 새·은빛 늑대")]
        [Tooltip("사람이 특이 개체를 처음 마주쳤을 때 얻는 이상한 경험(한 사람이 한 개체에 한 번). 이것만으로는 알아차리지 않을 만큼 작게.")]
        [SerializeField, Min(0)] private int experienceSacredSight = 15;
        [Tooltip("이 거리(칸) 안에서 특이 개체를 보면 마주친 것으로 본다.")]
        [SerializeField, Min(1)] private int sacredSightRadius = 5;
        [Tooltip("플레이어가 특이 개체에 깃들어 이끈 사냥이면 이상한 경험에 곱하는 값.")]
        [SerializeField, Min(1f)] private float sacredLedMultiplier = 2f;
        [Tooltip("사람이 특이 개체를 사냥했을 때 그 부족의 믿음(자원)이 줄어드는 양 — 흉조로 여긴다.")]
        [SerializeField, Min(0)] private int sacredKillBeliefLoss = 15;
        [Tooltip("빙의가 끝나고 이 초 안에 그 무리가 사냥당하면 '플레이어가 이끈 무리'로 본다.")]
        [SerializeField, Min(0f)] private float possessionAttributionSeconds = 25f;

        [Header("첫 시련")]
        [Tooltip("첫 시련 기한(날). 하루 = SimulationClock.realSecondsPerDay. '첫 알아차림은 5분 안에'(보관 문서 4.7)를 기준으로 잡는다.")]
        [SerializeField, Min(1)] private int trialDurationDays = 40;
        [Tooltip("꺼 두면 첫 시련이 시작되지 않는다. 재설계 동안 꺼 둔다(사용자 결정 2026-11-11) — 2층을 다시 여는 R7에서 다시 켠다.")]
        [SerializeField] private bool firstTrialEnabled = false;
        [FormerlySerializedAs("trialRewardPower")]
        [SerializeField, Min(0)] private int trialRewardBelief = 20;
        [FormerlySerializedAs("trialFailurePowerLoss")]
        [SerializeField, Min(0)] private int trialFailureBeliefLoss = 5;

        public int PossessionStartCost => possessionStartCost;
        public float PossessionSecondsPerBelief => possessionSecondsPerBelief;
        public float PossessionMaxSeconds => possessionMaxSeconds;
        public int PossessedDeathBeliefLoss => possessedDeathBeliefLoss;

        public int DreamCost => dreamCost;
        public int DreamDurationDays => dreamDurationDays;

        public int SanctumSightRadius => sanctumSightRadius;
        public int BelieverSightBase => believerSightBase;
        public float BelieverSightPerBelief => believerSightPerBelief;
        public int SettlementSightRadius => settlementSightRadius;
        public int LeaderSightRadius => leaderSightRadius;

        public int AwarenessThreshold => awarenessThreshold;
        public int InitialBelief => initialBelief;
        public int ExperienceLedHunt => experienceLedHunt;
        public int ExperienceSacredSight => experienceSacredSight;
        public int SacredSightRadius => sacredSightRadius;
        public float SacredLedMultiplier => sacredLedMultiplier;
        public int SacredKillBeliefLoss => sacredKillBeliefLoss;
        public int ExperienceDreamHunt => experienceDreamHunt;
        public int ExperienceDreamFood => experienceDreamFood;
        public int WitnessRadius => witnessRadius;
        public float PossessionAttributionSeconds => possessionAttributionSeconds;

        public int TrialDurationDays => trialDurationDays;
        public bool FirstTrialEnabled => firstTrialEnabled;
        public int TrialRewardBelief => trialRewardBelief;
        public int TrialFailureBeliefLoss => trialFailureBeliefLoss;
    }
}
