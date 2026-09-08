using System.Collections.Generic;
using CivilizationSim.Core;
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

        /// <summary>
        /// 정착지 없이 부족만 먼저 만든다 (5번 "확정된 설계 결정": 부족 → 유닛 소속 → 정착지 건설).
        /// 정착지는 나중에 <see cref="AttachSettlement"/>로 붙인다.
        /// </summary>
        public Tribe CreateTribe(bool isPlayerControlled = false, string name = null)
        {
            string tribeName = string.IsNullOrEmpty(name) ? GetNextTribeName() : name;
            Tribe tribe = new Tribe(nextTribeId, tribeName, SimulationIds.None, Vector2Int.zero, isPlayerControlled);
            nextTribeId++;

            InitializeRelationsForNewTribe(tribe);
            tribes.Add(tribe);
            return tribe;
        }

        /// <summary>사람을 부족에 소속시키고 인구를 1 늘린다. 이미 다른 부족 소속이면 실패.</summary>
        public bool AssignHumanToTribe(Tribe tribe, Human human)
        {
            if (tribe == null || human == null || human.HasTribe)
            {
                return false;
            }

            human.TribeId = tribe.Id;
            tribe.AddPopulation(1);
            return true;
        }

        /// <summary>이미 존재하는 부족에 정착지를 붙인다.</summary>
        public bool AttachSettlement(Tribe tribe, Settlement settlement)
        {
            if (tribe == null || settlement == null)
            {
                return false;
            }

            settlement.TribeId = tribe.Id;
            tribe.RecalculateFromSettlement(settlement);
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
