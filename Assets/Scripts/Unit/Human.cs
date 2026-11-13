using System;
using System.Collections.Generic;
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
        /// <summary>피로(0~100, 1단계). 일하면 오르고 쉬면 내린다 — 수치는 SurvivalConfig.</summary>
        public float Fatigue;
        /// <summary>정착지로 쉬러 가는 중이거나 쉬는 중. JobAssignmentSystem이 켜고 끈다.</summary>
        public bool Resting;
        /// <summary>밤이 되어 정착지 모닥불 곁에 모이는 중(또는 모여 있음). 아침이 되면 풀린다.</summary>
        public bool NightGathering;
        /// <summary>지금 이야기하는 상대. 없으면 SimulationIds.None.</summary>
        public int TalkPartnerId = CivilizationSim.Core.SimulationIds.None;
        public int TalkTicksLeft;
        /// <summary>이야기를 먼저 건 쪽인가 — 이야기가 끝날 때 이 사람이 Talked 이벤트를 낸다(한 쌍에 한 번).</summary>
        public bool TalkInitiator;
        public int TalkCooldownTicks;
        /// <summary>알고 있는 특이 개체(짐승 id) — 직접 봤거나 이야기로 들었다. 소문이 퍼지는 단위.</summary>
        public readonly List<int> KnownSacredAnimals = new List<int>();
        public int TribeId;
        public int CurrentJobId;
        public Vector2Int MoveTarget;
        public bool HasMoveTarget;
        public HumanState State;

        /// <summary>연출 문장("다온은 이상한 꿈을 꾸었다")과 연대기에 쓰는 이름. HumanManager가 생성 시 붙인다.</summary>
        public string Name;

        /// <summary>
        /// 공통된 믿음을 공유하는 깊이(0~100). 0이면 믿지 않는 자. 믿음은 개입의 횟수가 아니라 결과로 오르내린다
        /// (GameConcept.md 4.6). 사회적 속성은 부족 레벨에 두는 게 원칙(CLAUDE.md 7번)이지만, 시야·마음의 해상도·
        /// 알아차림이 사람 단위로 결정되므로 믿음은 예외적으로 개인에 둔다.
        /// </summary>
        public int Belief;

        /// <summary>
        /// 아직 믿기 전의 "이상한 경험" 누적치. 개입 뒤 좋은 결과가 생길 때만 오르고(결과 기반 알아차림),
        /// 임계값을 넘으면 첫 믿음이 생긴다. 판정 로직은 M0 "알아차림" 단계에서 붙는다.
        /// </summary>
        public int StrangeExperience;

        /// <summary>오늘 밤 꿀 꿈(플레이어가 보낸 직후). 다음날 아침 <see cref="ActiveDream"/>이 된다 — 꿈은 "다음날" 효과(4.3).</summary>
        public DreamEmotion PendingDream;
        /// <summary>지금 효과가 있는 꿈. <see cref="DreamDaysLeft"/>가 0이 되면 사라진다.</summary>
        public DreamEmotion ActiveDream;
        public int DreamDaysLeft;

        /// <summary>
        /// 집단 내 신뢰도(0~100) — 같은 부족 사람들이 이 사람을 따를 만하다고 여기는 정도. 부족에서 가장 높은 사람이
        /// 지도자가 된다(LeadershipSystem). 행적(굶주림 속 사냥 성공 등)으로 오르고 실패로 내려간다.
        /// 플레이어는 이 값을 직접 정하지 못한다 — 꿈·빙의가 만든 **결과**로만 오른다(CLAUDE.md 3번 원칙 5).
        /// 하루에 소수점 단위로 움직여서 float로 둔다. 사회적 속성이지만 "그 사람이 집단 안에서 갖는 위치"라
        /// 믿음처럼 개인에 둔다. ⚠ 컨셉 7.9의 "명성"과 합칠지 따로 둘지는 M1 인물 시스템에서 정한다.
        /// </summary>
        public float Trust;

        /// <summary>
        /// 권위(GameConcept.md 6.2) — 결정을 밀어붙일 수 있는 힘. **지도자(이후 중앙·주요 인물) 개인의 수치**라 사람에 둔다
        /// (2026-10-28, 예전 Tribe.Authority에서 옮김). 지도자인 동안 잉여·인구 만족도로 쌓이고(TribeManager), 가호를 받고
        /// 눈에 띄게 성공하면 오르고 실패하면 깎인다(BlessingSystem). 지도자가 바뀌어도 새 지도자에게 넘어가지 않는다 —
        /// "지도자에게 들인 공은 죽으면 대부분 사라진다"(4.13).
        /// </summary>
        public float Authority;

        /// <summary>지금 받고 있는 가호(4.3). <see cref="BlessingDaysLeft"/>가 0이 되면 끝나고 성공·실패가 판정된다(BlessingSystem).</summary>
        public BlessingKind ActiveBlessing;
        public int BlessingDaysLeft;
        /// <summary>가호를 내린 순간의 세기 — 부족이 이미 믿는 것과 맞으면 세다(GodManager.GetEffectMultiplier).</summary>
        public float BlessingStrength = 1f;
        /// <summary>이번 가호 동안 이 사람이 가져온 식량 — "눈에 띄는 성공" 판정용.</summary>
        public int BlessingFoodBrought;
        /// <summary>이번 가호에서 이미 성공이 인정됐는가(한 가호에 한 번).</summary>
        public bool BlessingSucceeded;

        public bool HasBlessing => ActiveBlessing != BlessingKind.None;

        /// <summary>특수 유닛 역할(해석자 등). 지도자는 Tribe.LeaderId. 사회가 정한다 — 플레이어가 지정하지 않는다.</summary>
        public HumanRole Role;
        /// <summary>해석자일 때의 방식(무당/점술가).</summary>
        public InterpreterStyle InterpreterStyle;
        public bool IsInterpreter => Role == HumanRole.Interpreter;

        /// <summary>태어난 날(SimulationClock 일 기준). 시작 사람들은 음수(이미 어른). 나이 = 오늘 - BirthDay. 연장자 계승·아이 판정에 쓴다.</summary>
        public int BirthDay;
        /// <summary>나이를 이미 정했는가(시작 사람들은 PopulationGrowthSystem이 처음 볼 때 정한다).</summary>
        public bool BirthDayAssigned;
        /// <summary>부모(없으면 None). 씨족 상속·혈통 믿음에 쓴다 — 족보 시스템은 만들지 않는다(4번 제외 목록).</summary>
        public int MotherId = SimulationIds.None;
        public int FatherId = SimulationIds.None;
        /// <summary>함께 아이를 낳은 사람(N8). 살아 있는 동안만 이어지고, 혼인·연애 시스템은 만들지 않는다(4번 제외 목록).</summary>
        public int SpouseId = SimulationIds.None;
        /// <summary>씨족(필수 24) — "몸·소속" 정보라 개인에 둔다(7번). 출생 시 어머니의 씨족을 잇는다. None이면 씨족 없음.</summary>
        public int ClanId = SimulationIds.None;
        public bool HasClan => SimulationIds.IsAssigned(ClanId);

        /// <summary>질병(필수 25) — 앓는 동안은 일하지 않고 쉰다(작업 속도 저하를 단순화). 치료 미세관리는 없다.</summary>
        public bool Sick;
        public int SickDaysLeft;

        /// <summary>명성(0~100, 7.9) — 행적으로 쌓이고 잊힌다. 기준을 넘으면 사회가 주요 인물로 인정한다(FigureSystem). 신뢰(지도자 선정)와는 따로.</summary>
        public float Fame;
        /// <summary>사회가 인정한 주요 인물(특수 유닛, 역할). 플레이어가 정하지 않는다.</summary>
        public bool IsMajorFigure;
        /// <summary>사회가 붙인 이름("사냥꾼 미르").</summary>
        public string Epithet;

        /// <summary>숨은 재능(7.9). 마음의 해상도가 깊을 때만 플레이어에게 보인다. LeadershipSystem이 처음 볼 때 정한다.</summary>
        public HumanTalent Talent;
        public TalentGrade TalentGrade;
        /// <summary>재능·초기 신뢰도를 이미 정했는지. 나중에 태어나거나 흡수된 사람도 같은 경로로 정해진다.</summary>
        public bool TalentAssigned;

        /// <summary>
        /// 마지막으로 플레이어가 빙의한 짐승을 따라간 시각(Time.time)과 그 짐승. 따라가다 찾은 사냥감을 잡으면
        /// "플레이어가 이끈 사냥"으로 본다(AwarenessSystem.ClassifyHunt). 행동 기억이라 저장하지 않는다.
        /// </summary>
        [NonSerialized] public float LastFollowedSignTime = float.NegativeInfinity;
        [NonSerialized] public int LastSignAnimalId = SimulationIds.None;
        /// <summary>사냥에 실패한 뒤 이 시각(Time.time)까지는 사냥에 나서지 않는다. 행동 기억이라 저장하지 않는다.</summary>
        [NonSerialized] public float HuntBlockedUntil = float.NegativeInfinity;

        /// <summary>부족의 정찰꾼으로 나가 있는가(JobAssignmentSystem의 정찰). 사냥감 무리를 보거나 끝까지 가 보거나 BehaviorConfig.ForayMaxDays가 지나면 끝난다.</summary>
        [NonSerialized] public bool OnScout;
        /// <summary>오늘 부족의 사냥패로 나가 있는가 — 어제 정찰꾼이 본 무리 쪽으로 간다. 한 마리를 잡거나 밤이 되면 끝난다.</summary>
        [NonSerialized] public bool OnHuntTrip;
        /// <summary>정찰·사냥패가 향하는 칸.</summary>
        [NonSerialized] public Vector2Int ForayTarget;
        /// <summary>사냥패가 쫓는 무리 id.</summary>
        [NonSerialized] public int ForayHerdId;
        /// <summary>목적지로 길을 다시 잡아 본 횟수 — 길이 없으면 그만둔다.</summary>
        [NonSerialized] public int ForayTries;
        /// <summary>정찰·사냥패로 떠난 날 — BehaviorConfig.ForayMaxDays가 지나면 돌아간다.</summary>
        [NonSerialized] public int ForayDay;
        /// <summary>정찰꾼이 나간 방향(8방향 가운데 몇 번째) — 무리를 못 보고 돌아오면 부족이 그 방향의 정찰 거리를 늘린다.</summary>
        [NonSerialized] public int ForayDirection;

        /// <summary>부족을 떠나 수치 부족이 된 사람(분열) — 개별 유닛으로는 더 이상 시뮬레이션하지 않는다. 죽음과 구분한다.</summary>
        public bool Departed;
        public bool IsAlive => Health > 0 && !Departed;
        public bool IsHungry => Hunger >= 60;
        public bool HasTribe => SimulationIds.IsAssigned(TribeId);
        public bool HasJob => SimulationIds.IsAssigned(CurrentJobId);
        public bool IsBeliever => Belief > 0;

        public void ChangeBelief(int delta)
        {
            Belief = Mathf.Clamp(Belief + delta, 0, 100);
        }

        public void ChangeTrust(float delta)
        {
            Trust = Mathf.Clamp(Trust + delta, 0f, 100f);
        }

        public void ChangeAuthority(float delta)
        {
            Authority = Mathf.Max(0f, Authority + delta);
        }

        public void ClearBlessing()
        {
            ActiveBlessing = BlessingKind.None;
            BlessingDaysLeft = 0;
            BlessingStrength = 1f;
            BlessingFoodBrought = 0;
            BlessingSucceeded = false;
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

        public void TickNeeds(int hungerIncrease, int starvingHealthLoss = 1)
        {
            Hunger = Mathf.Clamp(Hunger + hungerIncrease, 0, 100);

            if (Hunger >= 100)
            {
                Health = Mathf.Max(0, Health - starvingHealthLoss);
            }
        }

        public void Eat(int foodValue)
        {
            Hunger = Mathf.Clamp(Hunger - foodValue, 0, 100);
            State = HumanState.Eating;
        }
    }
}
