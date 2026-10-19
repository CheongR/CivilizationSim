using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 신의 시스템(M0) 튜닝 수치 한곳 — 신력, 개입 비용, 시야, 알아차림, 시련 (GameConcept.md 4장).
    /// 7번 원칙대로 코드에 상수로 박지 않는다. **전부 임시값**(13장 미확정) — Play로 감을 보며 이 에셋만 고치면 된다.
    /// 꿈이 행동에 주는 가중치는 사람 행동 쪽 수치라 Jobs/BehaviorConfig에 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "GodConfig", menuName = "CivilizationSim/Config/God")]
    public class GodConfig : ScriptableObject
    {
        [Header("신력")]
        [Tooltip("게임 시작 시 신력. '땅에 깃든 기운 정도로, 작은 개입 몇 번이 가능한 수준'(4.2).")]
        [SerializeField, Min(0)] private int startingDivinePower = 30;

        [Tooltip("하루마다 믿는 자 한 명당 얻는 신력 = 이 값 x (그 사람의 믿음/100). 믿는 자가 많고 깊을수록 빨리 쌓인다.")]
        [SerializeField, Min(0f)] private float divinePowerPerBelieverPerDay = 5f;

        [Tooltip("믿는 자가 없어도 하루마다 들어오는 신력('신이 깃든 땅'의 기운). ⚠ v2 원문에는 없는 값 — 초반에 신력이 바닥나 아무것도 못 하는 막힌 상태를 막으려는 임시 안전장치. 0이면 끈다.")]
        [SerializeField, Min(0f)] private float baseDivinePowerPerDay = 1f;

        [Tooltip("신력 상한. 쌓아두기만 하는 플레이를 막는다.")]
        [SerializeField, Min(1)] private int maxDivinePower = 200;

        [Header("빙의")]
        [SerializeField, Min(0)] private int possessionStartCost = 5;
        [Tooltip("빙의 중 이 초마다 신력 1씩 든다(시간당 소모, 4.2).")]
        [SerializeField, Min(0.1f)] private float possessionSecondsPerPower = 3f;
        [SerializeField, Min(1f)] private float possessionMaxSeconds = 30f;
        [Tooltip("빙의한 동물이 사냥당했을 때 잃는 신력.")]
        [SerializeField, Min(0)] private int possessedDeathPowerLoss = 10;

        [Header("꿈")]
        [SerializeField, Min(0)] private int dreamCost = 8;
        [Tooltip("꿈의 효과가 이어지는 날 수. 2026-10-19 Play 확인: 1일(실제 5초)은 하던 일을 끝내기도 전에 꿈이 끝나 효과가 거의 안 보였다.")]
        [SerializeField, Min(1)] private int dreamDurationDays = 3;

        [Header("시야 (안개)")]
        [Tooltip("신이 깃든 땅(시작 지점) 주변 시야 반경.")]
        [SerializeField, Min(1)] private int sanctumSightRadius = 9;
        [Tooltip("믿는 자 주변 시야 = 이 값 + 믿음 x BelieverSightPerBelief.")]
        [SerializeField, Min(0)] private int believerSightBase = 3;
        [SerializeField, Min(0f)] private float believerSightPerBelief = 0.05f;
        [Tooltip("게임 초반에만 믿지 않는 정착민 주변도 이 반경만큼 보인다. 0이면 안 보임. " +
                 "2026-10-20 사용자 결정: 첫 신도 전에는 성소 밖으로 나간 사람이 화면에서 사라져 관찰할 수가 없었다.")]
        [SerializeField, Min(0)] private int earlyNonBelieverSightRadius = 2;
        [Tooltip("이 날(포함)까지가 '게임 초반'. 이 날이 지나면 믿는 자만 시야를 준다.")]
        [SerializeField, Min(0)] private int earlyNonBelieverSightLastDay = 20;

        [Header("알아차림 (결과 기반, M0 확정 사항 8번)")]
        [Tooltip("이상한 경험이 이 값 이상이면 그 사람이 신을 알아차린다 = 첫 믿음.")]
        [SerializeField, Min(1)] private int awarenessThreshold = 60;
        [Tooltip("알아차린 순간의 믿음.")]
        [SerializeField, Range(1, 100)] private int initialBelief = 30;
        [Tooltip("신이 이끈(빙의한) 무리를 사냥한 사람·목격자가 얻는 이상한 경험.")]
        [SerializeField, Min(0)] private int experienceLedHunt = 40;
        [Tooltip("용기의 꿈을 꾼 사람이 사냥에 성공했을 때.")]
        [SerializeField, Min(0)] private int experienceDreamHunt = 40;
        [Tooltip("꿈을 꾼 사람이 굶주린 부족을 위해 먹을 것을 구했을 때(꿈 하나당 한 번).")]
        [SerializeField, Min(0)] private int experienceDreamFood = 25;
        [Tooltip("이 반경 안에서 사냥을 본 사람도 목격자로 이상한 경험을 얻는다.")]
        [SerializeField, Min(0)] private int witnessRadius = 6;
        [Tooltip("빙의가 끝나고 이 초 안에 그 무리가 사냥당하면 '신이 이끈 무리'로 본다.")]
        [SerializeField, Min(0f)] private float possessionAttributionSeconds = 25f;

        [Header("첫 시련")]
        [Tooltip("⚠ 결정은 '5일 안에'였지만 하루 = 실제 5초라 5일은 25초다 — 플레이가 불가능해서 기한만 늘렸다(v2 '첫 알아차림은 5분 안에'에 맞춤).")]
        [SerializeField, Min(1)] private int trialDurationDays = 40;
        [SerializeField, Min(0)] private int trialRewardPower = 20;
        [SerializeField, Min(0)] private int trialFailurePowerLoss = 5;

        public int StartingDivinePower => startingDivinePower;
        public float DivinePowerPerBelieverPerDay => divinePowerPerBelieverPerDay;
        public float BaseDivinePowerPerDay => baseDivinePowerPerDay;
        public int MaxDivinePower => maxDivinePower;

        public int PossessionStartCost => possessionStartCost;
        public float PossessionSecondsPerPower => possessionSecondsPerPower;
        public float PossessionMaxSeconds => possessionMaxSeconds;
        public int PossessedDeathPowerLoss => possessedDeathPowerLoss;

        public int DreamCost => dreamCost;
        public int DreamDurationDays => dreamDurationDays;

        public int SanctumSightRadius => sanctumSightRadius;
        public int BelieverSightBase => believerSightBase;
        public float BelieverSightPerBelief => believerSightPerBelief;
        public int EarlyNonBelieverSightRadius => earlyNonBelieverSightRadius;
        public int EarlyNonBelieverSightLastDay => earlyNonBelieverSightLastDay;

        public int AwarenessThreshold => awarenessThreshold;
        public int InitialBelief => initialBelief;
        public int ExperienceLedHunt => experienceLedHunt;
        public int ExperienceDreamHunt => experienceDreamHunt;
        public int ExperienceDreamFood => experienceDreamFood;
        public int WitnessRadius => witnessRadius;
        public float PossessionAttributionSeconds => possessionAttributionSeconds;

        public int TrialDurationDays => trialDurationDays;
        public int TrialRewardPower => trialRewardPower;
        public int TrialFailurePowerLoss => trialFailurePowerLoss;
    }
}
