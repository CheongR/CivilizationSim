using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    [Serializable]
    public class Job
    {
        public int Id;
        public JobType Type;
        public JobStatus Status;
        public Vector2Int TargetTile;
        public int AssignedHumanId;
        public int WorkRequired;
        public int WorkDone;
        public int ProducedFood;
        public int ProducedWood;
        public int ProducedStone;
        public int ProducedOre;
        public int ProducedGrain;

        public bool IsAvailable => Status == JobStatus.Open && !SimulationIds.IsAssigned(AssignedHumanId);
        public bool IsComplete => Status == JobStatus.Complete;

        public Job(int id, JobType type, Vector2Int targetTile, int workRequired)
        {
            Id = id;
            Type = type;
            TargetTile = targetTile;
            WorkRequired = Mathf.Max(1, workRequired);
            WorkDone = 0;
            ProducedFood = 0;
            ProducedWood = 0;
            AssignedHumanId = SimulationIds.None;
            Status = JobStatus.Open;
        }

        public bool TryReserve(int humanId)
        {
            if (!IsAvailable)
            {
                return false;
            }

            AssignedHumanId = humanId;
            Status = JobStatus.Reserved;
            return true;
        }

        public void StartWork()
        {
            if (Status == JobStatus.Reserved)
            {
                Status = JobStatus.InProgress;
            }
        }

        public bool AddWork(int amount)
        {
            if (Status != JobStatus.InProgress && Status != JobStatus.Reserved)
            {
                return false;
            }

            WorkDone = Mathf.Clamp(WorkDone + amount, 0, WorkRequired);

            if (WorkDone >= WorkRequired)
            {
                Status = JobStatus.Complete;
                return true;
            }

            Status = JobStatus.InProgress;
            return false;
        }

        public void Cancel()
        {
            Status = JobStatus.Cancelled;
            AssignedHumanId = SimulationIds.None;
        }
    }
}
