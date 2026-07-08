using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    [Serializable]
    public class Settlement
    {
        public int Id;
        public string Name;
        public int TribeId;
        public Vector2Int Position;
        public int StoredFood;
        public int StoredWood;
        public List<int> ResidentHumanIds;

        public int Population => ResidentHumanIds.Count;

        public Settlement(int id, string name, Vector2Int position)
        {
            Id = id;
            Name = name;
            TribeId = SimulationIds.None;
            Position = position;
            StoredFood = 0;
            StoredWood = 0;
            ResidentHumanIds = new List<int>();
        }

        public void AddResident(int humanId)
        {
            if (!ResidentHumanIds.Contains(humanId))
            {
                ResidentHumanIds.Add(humanId);
            }
        }
    }
}
