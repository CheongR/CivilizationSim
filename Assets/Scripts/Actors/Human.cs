using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Actors
{
    [Serializable]
    public class Human
    {
        public int Id;
        public Vector2Int Position;
        public int Health;
        public int Hunger;
        public int TribeId;
        public int CurrentJobId;
        public Vector2Int MoveTarget;
        public bool HasMoveTarget;
        public HumanState State;

        public bool IsAlive => Health > 0;
        public bool IsHungry => Hunger >= 60;
        public bool HasTribe => SimulationIds.IsAssigned(TribeId);
        public bool HasJob => SimulationIds.IsAssigned(CurrentJobId);

        public Human(int id, Vector2Int spawnPosition)
        {
            Id = id;
            Position = spawnPosition;
            Health = 100;
            Hunger = 20;
            TribeId = SimulationIds.None;
            CurrentJobId = SimulationIds.None;
            MoveTarget = spawnPosition;
            HasMoveTarget = false;
            State = HumanState.Idle;
        }

        public void AssignJob(int jobId)
        {
            CurrentJobId = jobId;
            State = HumanState.WorkingJob;
        }

        public void ClearJob()
        {
            CurrentJobId = SimulationIds.None;

            if (State == HumanState.WorkingJob)
            {
                State = HumanState.Idle;
            }
        }

        public void SetMoveTarget(Vector2Int target, HumanState state)
        {
            MoveTarget = target;
            HasMoveTarget = true;
            State = state;
        }

        public void ClearMoveTarget()
        {
            MoveTarget = Position;
            HasMoveTarget = false;
        }

        public void TickNeeds(int hungerIncrease)
        {
            Hunger = Mathf.Clamp(Hunger + hungerIncrease, 0, 100);

            if (Hunger >= 100)
            {
                Health = Mathf.Max(0, Health - 1);
            }
        }

        public void Eat(int foodValue)
        {
            Hunger = Mathf.Clamp(Hunger - foodValue, 0, 100);
            State = HumanState.Eating;
        }
    }
}
