using System.Collections.Generic;

namespace CivilizationSim.Core
{
    public class SimulationEventLog
    {
        private readonly List<SimulationEvent> events = new List<SimulationEvent>();

        public IReadOnlyList<SimulationEvent> Events => events;
        public int MaxEntries { get; set; } = 100;

        public void Add(int day, string message)
        {
            events.Add(new SimulationEvent(day, message));

            while (events.Count > MaxEntries)
            {
                events.RemoveAt(0);
            }
        }

        public void Clear()
        {
            events.Clear();
        }
    }
}
