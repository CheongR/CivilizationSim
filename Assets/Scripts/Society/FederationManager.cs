using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class FederationManager : MonoBehaviour
    {
        [SerializeField, Range(-100, 100)] private int requiredRelation = 80;
        [SerializeField, Range(0, 100)] private int requiredSatisfaction = 50;
        [SerializeField, Range(0, 100)] private int requiredControl = 40;
        [SerializeField, Min(1)] private int requiredFriendlyDays = 5;

        private readonly List<Federation> federations = new List<Federation>();
        private int nextFederationId;

        public IReadOnlyList<Federation> Federations => federations;

        public bool TryCreateFederation(Tribe first, Tribe second, int friendlyDays, out Federation federation)
        {
            federation = null;

            if (first == null || second == null || first.Id == second.Id)
            {
                return false;
            }

            if (SimulationIds.IsAssigned(first.FederationId) || SimulationIds.IsAssigned(second.FederationId))
            {
                return false;
            }

            if (friendlyDays < requiredFriendlyDays)
            {
                return false;
            }

            if (first.GetRelationTo(second.Id) < requiredRelation || second.GetRelationTo(first.Id) < requiredRelation)
            {
                return false;
            }

            if (first.Satisfaction < requiredSatisfaction || second.Satisfaction < requiredSatisfaction)
            {
                return false;
            }

            if (first.Control < requiredControl || second.Control < requiredControl)
            {
                return false;
            }

            federation = new Federation(nextFederationId, $"{first.Name}-{second.Name} Federation", first.Id);
            nextFederationId++;
            federation.AddTribe(second.Id);

            first.FederationId = federation.Id;
            second.FederationId = federation.Id;
            federations.Add(federation);
            return true;
        }
    }
}
