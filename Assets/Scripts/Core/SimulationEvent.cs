using System;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 이벤트 하나의 결과로 바뀐 수치 하나. 예: ("Population", 5) = 인구 +5.
    /// M4 "문명의 연대기"가 이벤트를 서술형으로 바꿀 때 같이 읽는다.
    /// </summary>
    [Serializable]
    public struct SimulationEventChange
    {
        public string StatName;
        public float Delta;

        public SimulationEventChange(string statName, float delta)
        {
            StatName = statName;
            Delta = delta;
        }
    }

    /// <summary>
    /// 4번 스펙 17항 "이벤트 로그". 설계안(StateTransitionPlan.md 4.2) 최소 필드를 따른다:
    /// Tick(=지금은 Day, 6번 미확정), 이벤트 종류, 관련 Tribe/씨족/인물, 선택한 선택지, 결과 수치 변화.
    ///
    /// 씨족(ClanId)과 선택지가 있는 이벤트(Choice)는 아직 그 시스템 자체가 없어서 값이 항상
    /// 비어있다(ClanId=SimulationIds.None, Choice="") — 필드는 지금 만들어두고, 값은 해당
    /// 시스템(씨족 25번, 이벤트 발생기 16번)이 생길 때 채워진다.
    /// </summary>
    [Serializable]
    public struct SimulationEvent
    {
        public int Day;
        public SimulationEventType Type;
        public string Message;
        public int TribeId;
        public int ClanId;
        public int HumanId;
        public string Choice;
        public SimulationEventChange[] Changes;

        public SimulationEvent(
            int day,
            SimulationEventType type,
            string message,
            int tribeId = SimulationIds.None,
            int clanId = SimulationIds.None,
            int humanId = SimulationIds.None,
            string choice = null,
            SimulationEventChange[] changes = null)
        {
            Day = day;
            Type = type;
            Message = message;
            TribeId = tribeId;
            ClanId = clanId;
            HumanId = humanId;
            Choice = choice ?? string.Empty;
            Changes = changes ?? Array.Empty<SimulationEventChange>();
        }
    }
}
