namespace CivilizationSim.Core
{
    public static class SimulationIds
    {
        public const int None = -1;

        public static bool IsAssigned(int id)
        {
            return id != None;
        }
    }
}
