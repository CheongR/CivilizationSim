using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    [Serializable]
    public class Tribe
    {
        public int Id;
        public string Name;
        public bool IsPlayerControlled;
        public int Population;
        public int SettlementId;
        public Vector2Int SettlementPosition;
        public int StoredFood;
        public int StoredWood;
        public int Satisfaction;
        public int Control;
        public int FederationId;
        public Dictionary<int, int> Relations;

        public Tribe(int id, string name, int settlementId, Vector2Int settlementPosition, bool isPlayerControlled = false)
        {
            Id = id;
            Name = name;
            IsPlayerControlled = isPlayerControlled;
            SettlementId = settlementId;
            SettlementPosition = settlementPosition;
            Population = 0;
            StoredFood = 0;
            StoredWood = 0;
            Satisfaction = 50;
            Control = 60;
            FederationId = SimulationIds.None;
            Relations = new Dictionary<int, int>();
        }

        public int GetRelationTo(int otherTribeId)
        {
            if (Relations.TryGetValue(otherTribeId, out int relation))
            {
                return relation;
            }

            return 0;
        }

        public void SetRelationTo(int otherTribeId, int value)
        {
            Relations[otherTribeId] = Mathf.Clamp(value, -100, 100);
        }

        public void ChangeRelationTo(int otherTribeId, int delta)
        {
            SetRelationTo(otherTribeId, GetRelationTo(otherTribeId) + delta);
        }

        public TribeRelationState GetRelationState(int otherTribeId)
        {
            int relation = GetRelationTo(otherTribeId);

            if (relation <= -50)
            {
                return TribeRelationState.Hostile;
            }

            if (relation >= 50)
            {
                return TribeRelationState.Friendly;
            }

            return TribeRelationState.Neutral;
        }

        public void RecalculateFromSettlement(Settlement settlement)
        {
            if (settlement == null)
            {
                return;
            }

            Population = settlement.Population;
            StoredFood = settlement.StoredFood;
            StoredWood = settlement.StoredWood;
            SettlementPosition = settlement.Position;
        }
    }
}
