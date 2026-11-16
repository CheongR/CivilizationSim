using System;
using System.Collections.Generic;

namespace CivilizationSim.Core
{
    public class SimulationEventLog
    {
        private readonly List<SimulationEvent> events = new List<SimulationEvent>();
        private readonly List<SimulationEvent> chronicle = new List<SimulationEvent>();

        public IReadOnlyList<SimulationEvent> Events => events;
        public int MaxEntries { get; set; } = 100;

        /// <summary>
        /// 연대기용 큰 사건(첫 믿음·지도자·인물·정복·분열·신격·숙고 결정…). 일반 로그(MaxEntries)가 밀어내도 남는다 —
        /// 갈림길 결과 화면과 "문명의 연대기"가 이것을 읽는다. 상한 MaxChronicleEntries.
        /// </summary>
        public IReadOnlyList<SimulationEvent> Chronicle => chronicle;
        public int MaxChronicleEntries { get; set; } = 400;

        /// <summary>기록이 하나 추가될 때마다(플레이어 기록창 EventFeedUI가 받는다).</summary>
        public event Action<SimulationEvent> Added;

        public static bool IsMilestone(SimulationEventType type)
        {
            switch (type)
            {
                case SimulationEventType.TribeFormed:
                case SimulationEventType.TribeChosen:
                case SimulationEventType.SettlementFounded:
                case SimulationEventType.ToolTierAdvanced:
                case SimulationEventType.Noticed:
                case SimulationEventType.LeaderChosen:
                case SimulationEventType.LeaderReplaced:
                case SimulationEventType.LeaderDied:
                case SimulationEventType.LeaderChallenged:
                case SimulationEventType.Starved:
                case SimulationEventType.TribeWipedOut:
                case SimulationEventType.CrisisAverted:
                case SimulationEventType.CrisisStruck:
                case SimulationEventType.BeliefBorn:
                case SimulationEventType.BeliefForgotten:
                case SimulationEventType.BeliefBetrayed:
                case SimulationEventType.CrisisOvercome:
                case SimulationEventType.BlessingSucceeded:
                case SimulationEventType.DeliberationResolved:
                case SimulationEventType.InterpreterBorn:
                case SimulationEventType.ProphecyFulfilled:
                case SimulationEventType.ClanFormed:
                case SimulationEventType.FigureRecognized:
                case SimulationEventType.RivalDiscovered:
                case SimulationEventType.Conquest:
                case SimulationEventType.Absorption:
                case SimulationEventType.TribeSplit:
                case SimulationEventType.RankUp:
                case SimulationEventType.SocialSystemChosen:
                    return true;
                default:
                    return false;
            }
        }

        public void Add(SimulationEvent simulationEvent)
        {
            events.Add(simulationEvent);

            if (IsMilestone(simulationEvent.Type))
            {
                chronicle.Add(simulationEvent);

                while (chronicle.Count > MaxChronicleEntries)
                {
                    chronicle.RemoveAt(0);
                }
            }

            while (events.Count > MaxEntries)
            {
                events.RemoveAt(0);
            }

            Added?.Invoke(simulationEvent);
        }

        public void Add(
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
            SimulationEventChange[] changes = null)
        {
            Add(new SimulationEvent(day, type, message, tribeId, clanId, humanId,
                intervention, interventionTargetId, interpretation, decision, changes));
        }

        public void Clear()
        {
            events.Clear();
            chronicle.Clear();
        }
    }
}
