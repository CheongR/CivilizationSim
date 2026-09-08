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

        /// <summary>
        /// 정착지가 새로 생기거나 위치가 바뀌었을 때 Tribe가 참조할 위치 정보만 동기화한다.
        /// 인구·자원은 5번 "확정된 설계 결정"(부족이 정착지보다 먼저 존재)에 따라
        /// Tribe가 직접 소유하므로, 여기서 Settlement 값으로 덮어쓰지 않는다.
        /// 인구는 <see cref="AddPopulation"/>, 자원은 <see cref="AddFood"/>/<see cref="AddWood"/> 참고.
        /// </summary>
        public void RecalculateFromSettlement(Settlement settlement)
        {
            if (settlement == null)
            {
                return;
            }

            SettlementId = settlement.Id;
            SettlementPosition = settlement.Position;
        }

        public void AddPopulation(int amount)
        {
            Population = Mathf.Max(0, Population + amount);
        }

        public void AddFood(int amount)
        {
            StoredFood = Mathf.Max(0, StoredFood + amount);
        }

        public void AddWood(int amount)
        {
            StoredWood = Mathf.Max(0, StoredWood + amount);
        }
    }
}
