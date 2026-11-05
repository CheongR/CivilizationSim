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

        public int MaxEntries => maxEntries;
        public bool LogOutcomesToConsole => logOutcomesToConsole;
    }
}
