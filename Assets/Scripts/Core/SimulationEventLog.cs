using System.Collections.Generic;

namespace CivilizationSim.Core
{
    public class SimulationEventLog
    {
        private readonly List<SimulationEvent> events = new List<SimulationEvent>();

        public IReadOnlyList<SimulationEvent> Events => events;
        public int MaxEntries { get; set; } = 100;

        public void Add(SimulationEvent simulationEvent)
        {
            events.Add(simulationEvent);

            while (events.Count > MaxEntries)
            {
                events.RemoveAt(0);
            }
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
        }
    }
}
