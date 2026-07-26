using System.Collections.Generic;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class TribeManager : MonoBehaviour
    {
        private readonly List<Tribe> tribes = new List<Tribe>();
        private readonly string[] defaultNames =
        {
            "Blue Forest",
            "Red River",
            "Stone Hill",
            "Green Plain",
            "Dawn Coast"
        };

        private int nextTribeId;

        public IReadOnlyList<Tribe> Tribes => tribes;

        public bool TryCreateTribeForSettlement(Settlement settlement, IReadOnlyList<Human> founders, out Tribe tribe, bool isPlayerControlled = false)
        {
            tribe = null;

            if (settlement == null || founders == null || founders.Count == 0)
            {
                return false;
            }

            string tribeName = GetNextTribeName();
            tribe = new Tribe(nextTribeId, tribeName, settlement.Id, settlement.Position, isPlayerControlled);
            nextTribeId++;

            settlement.TribeId = tribe.Id;

            for (int i = 0; i < founders.Count; i++)
            {
                Human founder = founders[i];
                founder.TribeId = tribe.Id;
                settlement.AddResident(founder.Id);
            }

            tribe.RecalculateFromSettlement(settlement);
            InitializeRelationsForNewTribe(tribe);
            tribes.Add(tribe);
            return true;
        }

        public Tribe GetTribe(int tribeId)
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                if (tribes[i].Id == tribeId)
                {
                    return tribes[i];
                }
            }

            return null;
        }

        public void TickTribeNeeds()
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.Population <= 0)
                {
                    continue;
                }

                int foodNeed = tribe.Population;
                tribe.StoredFood = Mathf.Max(0, tribe.StoredFood - foodNeed);

                if (tribe.StoredFood >= tribe.Population * 2)
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction + 1, 0, 100);
                }
                else
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction - 2, 0, 100);
                }

                if (tribe.Population > 8)
                {
                    tribe.Control = Mathf.Clamp(tribe.Control - 1, 0, 100);
                }
            }
        }

        private void InitializeRelationsForNewTribe(Tribe newTribe)
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe existingTribe = tribes[i];
                existingTribe.SetRelationTo(newTribe.Id, 0);
                newTribe.SetRelationTo(existingTribe.Id, 0);
            }
        }

        private string GetNextTribeName()
        {
            if (nextTribeId < defaultNames.Length)
            {
                return defaultNames[nextTribeId];
            }

            return $"Tribe {nextTribeId + 1}";
        }
    }
}
