using System;
using UnityEngine;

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
    /// 4번 스펙 17항 "이벤트 로그". 최소 필드(GameConcept.md 9.8):
    /// 시점(=지금은 Day, 6번 미확정), 이벤트 종류, 관련 Tribe/씨족/인물,
    /// 플레이어의 개입 종류와 대상, 해석 결과, 부족의 결정, 결과 수치 변화.
    ///
    /// 값이 아직 비어 있는 필드: ClanId(씨족 시스템 전), Interpretation(해석 시스템 전).
    /// Decision은 v1의 "플레이어가 고른 선택지(Choice)"를 v2 "부족의 결정"으로 바꾼 것이다(2026-10-19).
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
        public DivineInterventionType Intervention;
        /// <summary>개입 대상의 id. 꿈이면 Human id, 빙의면 동물 id. 개입이 없으면 None.</summary>
        public int InterventionTargetId;
        /// <summary>사람들이 그 개입을 어떻게 해석했는가 (예: "사슴이 사냥감으로 이끌었다").</summary>
        public string Interpretation;
        /// <summary>부족(또는 지도자)이 내린 결정. 결정이 없는 사건이면 빈 문자열.</summary>
        public string Decision;
        public SimulationEventChange[] Changes;
        /// <summary>사건이 일어난 타일(건물·정착지 등 자리가 분명한 사건). 없으면 HasPosition = false — 기록창이 사람·정착지 위치로 대신 찾는다.</summary>
        public bool HasPosition;
        public Vector2Int Position;

        public SimulationEvent(
            int day,
            SimulationEventType type,
            string message,
            int tribeId = SimulationIds.None,
            int clanId = SimulationIds.None,
            int humanId = SimulationIds.None,
            DivineInterventionType intervention = DivineInterventionType.None,
            int interventionTargetId = SimulationIds.None,
            string interpretation = null,
            string decision = null,
            SimulationEventChange[] changes = null,
            Vector2Int? position = null)
        {
            Day = day;
            Type = type;
            Message = message;
            TribeId = tribeId;
            ClanId = clanId;
            HumanId = humanId;
            Intervention = intervention;
            InterventionTargetId = interventionTargetId;
            Interpretation = interpretation ?? string.Empty;
            Decision = decision ?? string.Empty;
            Changes = changes ?? Array.Empty<SimulationEventChange>();
            HasPosition = position.HasValue;
            Position = position ?? Vector2Int.zero;
        }
    }
}
