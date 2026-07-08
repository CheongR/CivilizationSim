using System;
using System.Collections.Generic;
using CivilizationSim.Core;

namespace CivilizationSim.Society
{
    [Serializable]
    public class Federation
    {
        public int Id;
        public string Name;
        public List<int> TribeIds;
        public int CenterTribeId;
        public int TotalPopulation;
        public int AverageSatisfaction;
        public int AverageControl;

        public Federation(int id, string name, int centerTribeId)
        {
            Id = id;
            Name = name;
            CenterTribeId = centerTribeId;
            TotalPopulation = 0;
            AverageSatisfaction = 0;
            AverageControl = 0;
            TribeIds = new List<int>();
            TribeIds.Add(centerTribeId);
        }

        public void AddTribe(int tribeId)
        {
            if (!TribeIds.Contains(tribeId))
            {
                TribeIds.Add(tribeId);
            }
        }

        public void Recalculate(IReadOnlyList<Tribe> tribes)
        {
            TotalPopulation = 0;
            AverageSatisfaction = 0;
            AverageControl = 0;

            if (TribeIds.Count == 0)
            {
                CenterTribeId = SimulationIds.None;
                return;
            }

            int matchedTribes = 0;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (!TribeIds.Contains(tribe.Id))
                {
                    continue;
                }

                matchedTribes++;
                TotalPopulation += tribe.Population;
                AverageSatisfaction += tribe.Satisfaction;
                AverageControl += tribe.Control;
            }

            if (matchedTribes > 0)
            {
                AverageSatisfaction /= matchedTribes;
                AverageControl /= matchedTribes;
            }
        }
    }
}
