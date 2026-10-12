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

        public int MaxEntries => maxEntries;
    }
}
