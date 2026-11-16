using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 몸의 필요 — 피로·휴식과 굶주림 피해(구현 계획 1단계 "필요(배고픔, 피로)에 따른 작업 선택 — 휴식", "생존: 굶주림, 휴식").
    /// **전부 임시값**(2026-10-30, Docs/ReviewList.md "1단계"). 틱 = JobAssignmentSystem.tickInterval(0.5초), 하루 = 5초 = 10틱.
    /// </summary>
    [CreateAssetMenu(fileName = "SurvivalConfig", menuName = "CivilizationSim/Config/Survival")]
    public class SurvivalConfig : ScriptableObject
    {
        [Header("피로")]
        [Tooltip("일하거나 일하러 걷는 동안 틱마다 오르는 피로(0~100). 2.5면 쉬지 않고 40틱(=4일) 일하면 100.")]
        [SerializeField, Min(0f)] private float workFatiguePerTick = 2.5f;
        [Tooltip("일 없이 서성일 때 틱마다 오르는 피로.")]
        [SerializeField, Min(0f)] private float idleFatiguePerTick = 0.3f;
        [Tooltip("쉬는 동안 틱마다 줄어드는 피로.")]
        [SerializeField, Min(0f)] private float restRecoveryPerTick = 6f;

        [Header("휴식 — 행동 점수")]
        [Tooltip("피로가 이 값 이상이어야 휴식을 일의 하나로 고려한다.")]
        [SerializeField, Range(0f, 100f)] private float restMinFatigue = 45f;
        [Tooltip("휴식 점수 = 피로 x 이 값. 0.05면 피로 60 → 3점(굶주리지 않을 때의 채집과 같음), 100 → 5점(굶주릴 때의 채집과 같음).")]
        [SerializeField, Min(0f)] private float restScorePerFatigue = 0.05f;
        [Tooltip("피로가 이 값 아래로 내려가면 다시 일어난다.")]
        [SerializeField, Range(0f, 100f)] private float restEndFatigue = 10f;
        [Tooltip("피로가 이 값 이상이면 하던 일을 내려놓고 쉬러 간다(탈진).")]
        [SerializeField, Range(0f, 100f)] private float exhaustedFatigue = 95f;
        [Tooltip("쉴 곳 — 정착지에서 이 거리(타일) 안의 칸.")]
        [SerializeField, Min(0)] private int restSpotRadius = 1;

        [Header("굶주림 피해")]
        [Tooltip("배고픔이 100인 날마다 깎이는 체력(체력 100). 0단계 점검: 1이었을 때는 굶어 죽기까지 약 100일(8분) — 1단계 '전멸 시 게임 오버'가 성립하지 않았다. 8이면 13일(약 1분).")]
        [SerializeField, Min(0)] private int starvingHealthLossPerDay = 8;
        [Tooltip("배고픔이 100 미만이고 이 값 이하인 날에는 체력이 이만큼 돌아온다.")]
        [SerializeField, Range(0, 100)] private int recoverBelowHunger = 50;
        [SerializeField, Min(0)] private int healthRecoveryPerDay = 2;

        public float WorkFatiguePerTick => workFatiguePerTick;
        public float IdleFatiguePerTick => idleFatiguePerTick;
        public float RestRecoveryPerTick => restRecoveryPerTick;
        public float RestMinFatigue => restMinFatigue;
        public float RestScorePerFatigue => restScorePerFatigue;
        public float RestEndFatigue => restEndFatigue;
        public float ExhaustedFatigue => exhaustedFatigue;
        public int RestSpotRadius => restSpotRadius;
        public int StarvingHealthLossPerDay => starvingHealthLossPerDay;
        public int RecoverBelowHunger => recoverBelowHunger;
        public int HealthRecoveryPerDay => healthRecoveryPerDay;
    }
}
