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

        /// <summary>연출 문장("다온은 이상한 꿈을 꾸었다")과 연대기에 쓰는 이름. HumanManager가 생성 시 붙인다.</summary>
        public string Name;

        /// <summary>
        /// 신에 대한 믿음의 깊이(0~100). 0이면 믿지 않는 자. 믿음은 개입의 횟수가 아니라 결과로 오르내린다
        /// (GameConcept.md 4.6). 사회적 속성은 부족 레벨에 두는 게 원칙(CLAUDE.md 7번)이지만, 시야·마음의 해상도·
        /// 알아차림이 사람 단위로 결정되므로 믿음은 예외적으로 개인에 둔다.
        /// </summary>
        public int Belief;

        /// <summary>
        /// 아직 믿기 전의 "이상한 경험" 누적치. 개입 뒤 좋은 결과가 생길 때만 오르고(결과 기반 알아차림),
        /// 임계값을 넘으면 첫 믿음이 생긴다. 판정 로직은 M0 "알아차림" 단계에서 붙는다.
        /// </summary>
        public int StrangeExperience;

        /// <summary>오늘 밤 꿀 꿈(신이 보낸 직후). 다음날 아침 <see cref="ActiveDream"/>이 된다 — 꿈은 "다음날" 효과(4.3).</summary>
        public DreamEmotion PendingDream;
        /// <summary>지금 효과가 있는 꿈. <see cref="DreamDaysLeft"/>가 0이 되면 사라진다.</summary>
        public DreamEmotion ActiveDream;
        public int DreamDaysLeft;

        public bool IsAlive => Health > 0;
        public bool IsHungry => Hunger >= 60;
        public bool HasTribe => SimulationIds.IsAssigned(TribeId);
        public bool HasJob => SimulationIds.IsAssigned(CurrentJobId);
        public bool IsBeliever => Belief > 0;

        public void ChangeBelief(int delta)
        {
            Belief = Mathf.Clamp(Belief + delta, 0, 100);
        }

        public void AddStrangeExperience(int amount)
        {
            StrangeExperience = Mathf.Max(0, StrangeExperience + amount);
        }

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
