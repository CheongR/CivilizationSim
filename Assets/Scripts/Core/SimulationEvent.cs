using System;

namespace CivilizationSim.Core
{
    [Serializable]
    public struct SimulationEvent
    {
        public int Day;
        public string Message;

        public SimulationEvent(int day, string message)
        {
            Day = day;
            Message = message;
        }
    }
}
