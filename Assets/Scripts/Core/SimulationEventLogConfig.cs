using UnityEngine;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 7번 "튜닝 수치 관리" 원칙에 따른 첫 Config ScriptableObject.
    /// 이후 생계/부패/질병 등 새 시스템의 튜닝 수치도 각자 이런 Config SO로 관리한다.
    /// </summary>
    [CreateAssetMenu(fileName = "SimulationEventLogConfig", menuName = "CivilizationSim/Config/Simulation Event Log")]
    public class SimulationEventLogConfig : ScriptableObject
    {
        [Tooltip("이벤트 로그에 남기는 최대 항목 수 — 넘으면 오래된 것부터 지워진다.")]
        [SerializeField, Min(10)] private int maxEntries = 100;

        [Tooltip("1층 사건 기록(Outcome·Clue)을 Console에 한 줄씩 남긴다(3계층 1층 완료 확인 '로그가 Console에서 문장으로 읽힌다'). 점검이 끝나면 끈다.")]
        [SerializeField] private bool logOutcomesToConsole = true;

        [Header("사건 기록(Outcome) — 1층 N11 ⚠ 임시값")]
        [Tooltip("일이 일어난 자리에서 이 거리(직선) 안에 있던 같은 부족 사람을 목격자로 센다. GodConfig.witnessRadius(알아차림용)와 같은 값으로 시작했다.")]
        [SerializeField, Min(0)] private int outcomeWitnessRadius = 6;
        [Tooltip("사람이 죽은 Outcome의 중요도(0~1). 위기 습격으로 죽은 사람은 위기 Outcome에 들어가므로 따로 세지 않는다.")]
        [SerializeField, Range(0f, 1f)] private float deathStakes = 1f;

        [Tooltip("Outcome 직전 이 시간(초) 안에 겪은 사람·본 사람이 본 것을 '직전에 본 것'으로 묶는다. 30초 = 2일.")]
        [SerializeField, Min(0f)] private float outcomeClueWindowSeconds = 30f;

        public float OutcomeClueWindowSeconds => outcomeClueWindowSeconds;
        public int MaxEntries => maxEntries;
        public bool LogOutcomesToConsole => logOutcomesToConsole;
        public int OutcomeWitnessRadius => outcomeWitnessRadius;
        public float DeathStakes => deathStakes;
    }
}
