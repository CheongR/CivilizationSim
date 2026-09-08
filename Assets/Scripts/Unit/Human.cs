using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Unit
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

            if (State == HumanState.WorkingJob || State == HumanState.Gathering)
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

            // 도착 후 State가 Moving에 그대로 남아있던 버그 수정 (CLAUDE.md 2026-09-07 기록).
            // JobAssignmentSystem이 이 시점의 State를 보고 "다음에 뭘 할지" 판단하므로
            // 여기서 Idle로 되돌려놔야 한다.
            if (State == HumanState.Moving)
            {
                State = HumanState.Idle;
            }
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
