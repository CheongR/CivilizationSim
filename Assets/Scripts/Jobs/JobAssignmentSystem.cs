using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// Tick 기반 작업 AI 뼈대.
    /// 유휴(Idle) 상태인 사람을 찾아 WorkPriorityManager가 정한 우선순위 순서대로
    /// 작업 종류를 하나씩 시도해 근처 자원 타일에 채집 Job(GatherFood/ChopWood)을
    /// 만들어 배정하고, 도착하면 몇 틱에 걸쳐 일한 뒤 자원을 타일에서 걷어간다.
    ///
    /// 걷어간 자원은 사람이 소속된 부족의 창고(Tribe.StoredFood/StoredWood)로 들어간다
    /// ("창고 운반" — 5번 "확정된 설계 결정"대로 자원은 정착지가 아니라 부족 레벨에 쌓인다).
    /// 아직 부족이 없는 사람(예: 게임 시작 직후 한 틱)의 경우를 대비해
    /// TotalFoodGathered/TotalWoodGathered에도 별도로 항상 누적해 전체 채집량을 디버그용으로 보여준다.
    ///
    /// v2 M0 (2026-10-19): 일을 고르는 방식을 "우선순위 순서대로"에서 **가벼운 Utility**로 바꿨다 —
    /// 작업 종류마다 점수(기본 + 굶주림 보정 + 꿈 가중치)를 매겨 높은 순으로 시도한다(<see cref="BehaviorConfig"/>).
    /// 사냥(Hunt)은 움직이는 동물을 쫓는 Job이라 매 틱 목표 칸을 갱신하고, 잡으면 <see cref="HuntSucceeded"/>를 알린다.
    /// "이 사냥이 플레이어의 개입 덕분이었나"(해석·알아차림)는 여기서 판단하지 않는다 — AwarenessSystem이 이벤트를 받아 판단한다.
    /// </summary>
    public class JobAssignmentSystem : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private ResourceOverlayManager resourceOverlayManager;
        [SerializeField] private WorkPriorityManager workPriorityManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private ToolProgressionConfig toolProgressionConfig;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private AnimalManager animalManager;
        [Tooltip("가호 효과 수치(2026-10-28). 비어 있으면 가호 효과가 없다.")]
        [SerializeField] private BlessingConfig blessingConfig;
        [Tooltip("사냥·채집 성공 판정의 시드.")]
        [SerializeField] private int outcomeSeed = 4127;
        [Tooltip("아이(어른 나이 전)는 일하지 않는다(2026-10-28 인구 성장).")]
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [Tooltip("피로·휴식 수치(1단계, 2026-10-30). 비어 있으면 피로가 쌓이지 않는다.")]
        [SerializeField] private SurvivalConfig survivalConfig;
        [Tooltip("1층 사건 기록(Outcome)을 넣을 곳. 비어 있으면 찾고, 없으면 기록하지 않는다.")]
        [SerializeField] private SimulationManager simulationManager;

        /// <summary>2층이 등록하는 행동 가중치(IBehaviorModifier). 비어 있으면 기본 점수로 돈다.</summary>
        private readonly List<IBehaviorModifier> behaviorModifiers = new List<IBehaviorModifier>();
        private IBehaviorScale behaviorScale;
        // 열매를 거두는 창구(구역별 풍부도). 없으면 타일의 식량을 그대로 걷는다.
        private WildFoodRegenSystem wildFood;
        private System.Random outcomeRandom;

        [Header("Tick 주기 (미확정 값 — CLAUDE.md 6번. 바꿀 곳은 여기 하나뿐)")]
        [SerializeField, Min(0.1f)] private float tickInterval = 0.5f;

        [Header("채집 Job 설정 (임시 밸런스 값)")]
        [SerializeField, Min(1)] private int jobSearchRadius = 8;
        [SerializeField, Min(1)] private int jobWorkRequired = 3;
        // 큰 값을 넣어서 "한 번 채집하면 그 타일의 그 자원은 다 걷어간다"로 만들었다 (2026-09-09).
        // 기존 4였을 때는 Plain(식량 6)처럼 적은 타일도 다 비우기까지 여러 번 걸려서,
        // 자기가 서있는 타일에서만 몇 번이고 계속 채집하느라 "사람이 안 움직인다"고
        // 보일 정도였다 — 실제로는 멈춰있던 게 아니라 자기 발밑 자원을 다 캘 때까지
        // 안 움직인 것뿐이었다. HarvestFood/HarvestWood가 남은 양으로 알아서 clamp하므로
        // 이 값을 크게 잡아도 자원이 음수가 되거나 하지 않는다.
        [SerializeField, Min(1)] private int harvestAmountPerJob = 999;

        [Header("진단용 (2026-09-09: '유닛이 안 움직인다' 디버깅용으로 추가)")]
        [SerializeField, Min(1f)] private float noJobWarningCooldown = 5f;

        private float tickTimer;
        private float noJobWarningTimer;

        public int TotalFoodGathered { get; private set; }

        /// <summary>사냥 성공: (사냥한 사람, 잡힌 동물, 얻은 고기).</summary>
        public event Action<Human, Animal, int> HuntSucceeded;
        /// <summary>사냥 실패: 쫓던 사냥감을 추격 시간 안에 못 잡음 (사냥한 사람, 놓친 동물). 다른 이유로 사냥감이 사라진 경우는 아니다.</summary>
        public event Action<Human, Animal> HuntFailed;
        /// <summary>누군가 플레이어가 빙의한 짐승(징조)을 알아채고 따라가기 시작함 (사람, 그 짐승).</summary>
        public event Action<Human, Animal> FollowStarted;
        /// <summary>스스로 사냥감을 보고 사냥에 나섬 (사람, 사냥감). 징조를 따라가다 찾은 경우는 <see cref="SignLedToPrey"/>.</summary>
        public event Action<Human, Animal> HuntStarted;
        /// <summary>징조를 따라가던 사람이 사냥감을 보고 사냥에 나섬 (사람, 이끈 짐승, 사냥감).</summary>
        public event Action<Human, Animal, Animal> SignLedToPrey;

        /// <summary>
        /// 사람이 길잡이 짐승의 움직임에서 신호를 보고 이상함 값이 알아챔 임계값을 넘은 순간 (사람, 짐승, 그때 본 신호).
        /// 알아챘다고 바로 따라가지는 않는다 — 따라갈지는 작업 점수가 정한다.
        /// </summary>
        public event Action<Human, Animal, SignCue> SignNoticed;

        // 다른 일을 하던 사람이 징조를 다시 고민할 수 있는 시각(사람 id → Time.time)
        private readonly Dictionary<int, float> nextSignConsiderTime = new Dictionary<int, float>();

        // 사람이 짐승의 움직임을 보고 쌓는 이상함 값 (Docs/Design/SignPerception.md) — 사람은 IsPossessed를 읽지 않는다
        private readonly SignPerception signPerception = new SignPerception();
        private Func<Animal, AnimalSpecies> getSpeciesFunc;
        private Func<Human, AnimalSpecies, float> perceptionMultiplierFunc;
        private Action<Human, Animal, SignCue> signNoticedFunc;
        private Action<Human, Animal, SignCue, float> signCueEventFunc;
        private readonly PlacePerception placePerception = new PlacePerception();
        private Action<Human, Landmark> placeSeenFunc;

        /// <summary>사람마다 짐승별 이상함 값 — 뷰(머리 위 "?")가 읽는다.</summary>
        public SignPerception SignPerception => signPerception;
        /// <summary>지친 사람이 쉬러 감 (사람, 탈진해서 하던 일을 내려놓았나).</summary>
        public event Action<Human, bool> RestStarted;
        /// <summary>밤 모임에서 두 사람이 이야기를 마쳤다(먼저 건 사람, 상대). 소문(AwarenessSystem)이 이것으로 퍼진다.</summary>
        public event Action<Human, Human> Talked;
        /// <summary>자원 채집 완료: (사람, 작업 종류, 얻은 양). 식량 채집·농경 결과를 알아차림 판정에 쓴다.</summary>
        public event Action<Human, JobType, int> ResourceHarvested;
        /// <summary>무리 명령으로 정한 칸에 사람이 불을 놓았다(사람, 칸). 번짐은 BandOrderSystem이 맡는다.</summary>
        public event Action<Human, Vector2Int> FireLit;

        private readonly List<KeyValuePair<JobType, float>> scoredTypes = new List<KeyValuePair<JobType, float>>();
        public int TotalWoodGathered { get; private set; }

        private void Awake()
        {
            nightClock = FindAnyObjectByType<SimulationClock>();

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (jobManager == null)
            {
                jobManager = FindAnyObjectByType<JobManager>();
            }

            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            if (resourceOverlayManager == null)
            {
                resourceOverlayManager = FindAnyObjectByType<ResourceOverlayManager>();
            }

            if (workPriorityManager == null)
            {
                workPriorityManager = FindAnyObjectByType<WorkPriorityManager>();
            }

            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }

            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (populationGrowthSystem == null)
            {
                populationGrowthSystem = FindAnyObjectByType<PopulationGrowthSystem>();
            }

            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            wildFood = FindAnyObjectByType<WildFoodRegenSystem>();
            outcomeRandom = new System.Random(outcomeSeed);
        }

        /// <summary>2층이 곱하는 값의 출처를 건다. null이면 배율 없이 돈다.</summary>
        public void SetBehaviorScale(IBehaviorScale scale)
        {
            behaviorScale = scale;
        }

        /// <summary>2층이 행동 가중치를 건다(3계층 "2A → 1층"). 같은 것을 두 번 걸지 않는다.</summary>
        public void AddBehaviorModifier(IBehaviorModifier modifier)
        {
            if (modifier != null && !behaviorModifiers.Contains(modifier))
            {
                behaviorModifiers.Add(modifier);
            }
        }

        public void RemoveBehaviorModifier(IBehaviorModifier modifier)
        {
            behaviorModifiers.Remove(modifier);
        }

        /// <summary>등록된 행동 가중치의 합. 등록된 것이 없으면 0.</summary>
        private float GetBehaviorModifierWeight(Human human, JobType type, int targetId)
        {
            float sum = 0f;

            for (int i = 0; i < behaviorModifiers.Count; i++)
            {
                sum += behaviorModifiers[i].GetWeight(human, type, targetId);
            }

            return sum;
        }

        private void Update()
        {
            if (humanManager == null || jobManager == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld || workPriorityManager == null)
            {
                return;
            }

            tickTimer -= Time.deltaTime;

            if (tickTimer > 0f)
            {
                return;
            }

            tickTimer = tickInterval;
            Tick();
        }

        private SimulationClock nightClock;

        /// <summary>지금이 밤인가 — 하루의 뒤쪽(TimeConfig.nightStart부터)에 어두워지기 시작하면 밤이다.</summary>
        private bool IsNight => nightClock != null && nightClock.NightAmount > 0f;

        private void Tick()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;
            bool night = IsNight;

            // 먼저 사람들이 본 것을 갱신한다 — 이번 Tick의 일 고르기가 그 결과를 쓴다
            if (animalManager != null && behaviorConfig != null)
            {
                getSpeciesFunc ??= animalManager.GetSpecies;
                perceptionMultiplierFunc ??= GetSignPerceptionMultiplier;
                signNoticedFunc ??= HandleSignNoticed;
                signCueEventFunc ??= HandleSignCueEvent;
                signPerception.Tick(humans, animalManager.Animals, behaviorConfig, getSpeciesFunc, perceptionMultiplierFunc, signCueEventFunc, signNoticedFunc);
            }

            if (worldGenerator.LandmarkConfig != null)
            {
                placeSeenFunc ??= HandlePlaceSeen;
                placePerception.Tick(humans, worldGenerator.Landmarks, worldGenerator.LandmarkConfig.PerceptionRadius, placeSeenFunc);
            }

            if (!night && nightClock != null && nightClock.CurrentDay != lastForayDay)
            {
                lastForayDay = nightClock.CurrentDay;
                BeginForays(humans);
            }

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                // 앓는 사람은 쉰다 — 하던 일은 내려놓는다(필수 25 "작업 속도 저하"의 단순화)
                if (human.Sick)
                {
                    if (human.HasJob)
                    {
                        Job sickJob = jobManager.GetJob(human.CurrentJobId);

                        if (sickJob != null)
                        {
                            CancelJob(human, sickJob);
                        }
                        else
                        {
                            human.ClearJob();
                        }
                    }

                    continue;
                }

                // 밤 모임: 밤이 되면 하던 일을 내려놓고 정착지 모닥불 곁에 모여 쉬거나 이야기한다. 아침이 되면 다시 일한다
                if (night && ProcessNight(human))
                {
                    continue;
                }

                if (!night && human.NightGathering)
                {
                    EndNight(human);
                }

                // 피로·휴식(1단계): 쉬는 사람은 피로가 다 풀릴 때까지 다른 일을 하지 않는다. 탈진하면 하던 일을 내려놓는다.
                if (survivalConfig != null)
                {
                    if (human.Resting)
                    {
                        ProcessRest(human);
                        continue;
                    }

                    human.Fatigue = Mathf.Min(100f, human.Fatigue
                        + (human.HasJob || human.HasMoveTarget ? survivalConfig.WorkFatiguePerTick : survivalConfig.IdleFatiguePerTick));

                    if (human.Fatigue >= survivalConfig.ExhaustedFatigue)
                    {
                        Job tiredJob = human.HasJob ? jobManager.GetJob(human.CurrentJobId) : null;
                        bool dropped = human.HasJob;

                        if (tiredJob != null)
                        {
                            CancelJob(human, tiredJob);
                        }
                        else
                        {
                            human.ClearJob();
                            human.ClearMoveTarget();
                        }

                        // 정찰꾼·사냥패는 지치면 그 자리에서 쉬었다가 이어 간다(사람은 쉬지 않고 34칸쯤 걷는다 — 먼 정찰은 도중에 쉬어야 닿는다)
                        if (human.OnScout || human.OnHuntTrip)
                        {
                            human.ForayTries = Mathf.Max(0, human.ForayTries - 1); // 쉬느라 멈춘 것은 길을 못 찾은 횟수로 세지 않는다
                            human.Resting = true;
                            human.State = HumanState.Resting;
                            RestStarted?.Invoke(human, true);
                            continue;
                        }

                        StartRest(human, dropped);
                        continue;
                    }
                }

                if (human.HasJob)
                {
                    if (!TryInterruptForSign(human))
                    {
                        ProcessWorkingHuman(human);
                    }
                }
                else if ((human.OnScout || human.OnHuntTrip) && ProcessForay(human))
                {
                    // 정찰꾼·사냥패는 목적지에 닿을 때까지 다른 일을 고르지 않는다
                }
                else if (human.State == HumanState.Idle && !human.HasMoveTarget
                    && (populationGrowthSystem == null || !populationGrowthSystem.IsChild(human)))
                {
                    TryAssignJob(human);
                }
            }

            jobManager.RemoveFinishedJobs();
        }

        /// <summary>
        /// 밤 모임 한 Tick. 이 사람을 밤 모임으로 처리했으면 true. 플레이어가 이끄는 짐승을 따라가는 사람과 정착지가 없는 부족은 빼고(false).
        /// 쉬던 사람도 모닥불 곁으로 합류한다(모닥불 곁에서도 피로가 풀린다).
        /// 모닥불 곁에 닿으면 같은 부족 사람과 이야기하거나(Talk) 쉰다. 둘 다 피로가 풀린다.
        /// 밤의 뒤쪽(BehaviorConfig.NightSleepStart부터)에는 하던 이야기를 마치고 그 자리에서 잔다 — 아침에 깬다.
        /// </summary>
        private bool ProcessNight(Human human)
        {
            if (behaviorConfig == null || tribeManager == null || !human.HasTribe)
            {
                return false;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);

            if (tribe == null || !SimulationIds.IsAssigned(tribe.SettlementId))
            {
                return false;
            }

            Job job = human.HasJob ? jobManager.GetJob(human.CurrentJobId) : null;

            if (job != null && job.Type == JobType.FollowSign)
            {
                return false; // 플레이어가 이끄는 짐승을 따라가는 중이면 밤에도 따라간다
            }

            if (human.OnHuntTrip || human.OnScout)
            {
                return false; // 정찰꾼과 사냥패는 밤에도 돌아오지 않는다(먼 곳은 하루 낮에 다녀올 수 없다) — 일을 마치거나 지치거나 ForayMaxDays가 지나면 돌아온다
            }

            if (!human.NightGathering)
            {
                human.Resting = false; // 쉬던 사람도 모닥불 곁에서 쉰다

                if (job != null)
                {
                    CancelJob(human, job);
                }
                else if (human.HasJob)
                {
                    human.ClearJob();
                }

                human.NightGathering = true;
                EndForay(human);
                Vector2Int spot = FindGatherSpot(tribe.SettlementPosition);

                if (spot != human.Position)
                {
                    human.SetMoveTarget(spot, HumanState.Moving);
                }

                return true;
            }

            if (human.HasMoveTarget)
            {
                return true; // 모닥불로 돌아가는 중
            }

            if (human.TalkCooldownTicks > 0)
            {
                human.TalkCooldownTicks--;
            }

            if (SimulationIds.IsAssigned(human.TalkPartnerId))
            {
                human.State = HumanState.Talking;
                human.Fatigue = Mathf.Max(0f, human.Fatigue - behaviorConfig.NightRestRecoveryPerTick * 0.5f);
                human.TalkTicksLeft--;

                if (human.TalkTicksLeft <= 0)
                {
                    Human partner = humanManager.GetHuman(human.TalkPartnerId);
                    bool initiator = human.TalkInitiator;
                    EndTalk(human);

                    if (partner != null && partner.TalkPartnerId == human.Id)
                    {
                        EndTalk(partner);
                    }

                    if (initiator && partner != null)
                    {
                        Talked?.Invoke(human, partner);
                    }
                }

                return true;
            }

            // 밤이 깊으면 잔다(사람마다 조금씩 어긋나게 잠든다). 새 이야기는 꺼내지 않는다
            if (nightClock != null && nightClock.IsNightPart
                && nightClock.DayPartProgress >= behaviorConfig.NightSleepStart + human.Id % 4 * 0.03f)
            {
                human.State = HumanState.Sleeping;
                human.Fatigue = Mathf.Max(0f, human.Fatigue - behaviorConfig.NightRestRecoveryPerTick * behaviorConfig.SleepRecoveryMultiplier);
                return true;
            }

            human.State = HumanState.Resting;
            human.Fatigue = Mathf.Max(0f, human.Fatigue - behaviorConfig.NightRestRecoveryPerTick);

            if (human.TalkCooldownTicks <= 0)
            {
                Human partner = FindTalkPartner(human);

                if (partner != null)
                {
                    human.TalkPartnerId = partner.Id;
                    human.TalkTicksLeft = behaviorConfig.TalkTicks;
                    human.TalkInitiator = true;
                    partner.TalkPartnerId = human.Id;
                    partner.TalkTicksLeft = behaviorConfig.TalkTicks;
                    partner.TalkInitiator = false;
                    human.State = HumanState.Talking;
                    partner.State = HumanState.Talking;
                }
            }

            return true;
        }

        private void EndTalk(Human human)
        {
            human.TalkPartnerId = SimulationIds.None;
            human.TalkTicksLeft = 0;
            human.TalkInitiator = false;
            human.TalkCooldownTicks = behaviorConfig != null ? behaviorConfig.TalkCooldownTicks : 0;
            human.State = HumanState.Resting;
        }

        /// <summary>아침 — 밤 모임을 풀고 다시 일할 수 있게 한다. 하던 이야기는 나눈 것으로 친다(이야기를 건 사람이 Talked를 낸다).</summary>
        private void EndNight(Human human)
        {
            if (human.TalkInitiator && SimulationIds.IsAssigned(human.TalkPartnerId))
            {
                Human partner = humanManager.GetHuman(human.TalkPartnerId);

                if (partner != null)
                {
                    Talked?.Invoke(human, partner);
                }
            }

            human.NightGathering = false;
            human.TalkPartnerId = SimulationIds.None;
            human.TalkTicksLeft = 0;
            human.TalkInitiator = false;
            human.TalkCooldownTicks = 0;
            human.ClearMoveTarget();
            human.State = HumanState.Idle;
        }

        /// <summary>모닥불에서 NightGatherRadius 안의 걸을 수 있는 칸. 못 찾으면 모닥불 칸.</summary>
        private Vector2Int FindGatherSpot(Vector2Int fire)
        {
            int radius = behaviorConfig.NightGatherRadius;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2Int candidate = fire + new Vector2Int(UnityEngine.Random.Range(-radius, radius + 1), UnityEngine.Random.Range(-radius, radius + 1));

                if (candidate != fire && worldGenerator.IsWalkable(candidate))
                {
                    return candidate;
                }
            }

            return fire;
        }

        private readonly List<Human> talkCandidates = new List<Human>();

        /// <summary>모닥불 곁에 모여 있고, 이야기하지 않고, 쉬는 틈이 끝난 같은 부족 사람 가운데 무작위 한 사람 — 늘 같은 짝끼리만 이야기하지 않게.</summary>
        private Human FindTalkPartner(Human human)
        {
            float maxSq = behaviorConfig.TalkPartnerRadius * behaviorConfig.TalkPartnerRadius + 0.1f;
            IReadOnlyList<Human> humans = humanManager.Humans;
            talkCandidates.Clear();

            for (int i = 0; i < humans.Count; i++)
            {
                Human other = humans[i];

                if (other == human || !other.IsAlive || other.TribeId != human.TribeId || !other.NightGathering || other.HasMoveTarget
                    || other.State == HumanState.Sleeping
                    || SimulationIds.IsAssigned(other.TalkPartnerId) || other.TalkCooldownTicks > 0 || other.Sick)
                {
                    continue;
                }

                if ((other.Position - human.Position).sqrMagnitude <= maxSq)
                {
                    talkCandidates.Add(other);
                }
            }

            return talkCandidates.Count > 0 ? talkCandidates[UnityEngine.Random.Range(0, talkCandidates.Count)] : null;
        }

        /// <summary>필수 9 "도구 3단계" 효과 — 도구가 좋을수록 Tick당 진척도가 더 붙는다(노동 효율).</summary>
        private int GetWorkPerTick(Human human)
        {
            if (toolProgressionConfig == null || tribeManager == null || !human.HasTribe)
            {
                return 1;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);
            int work = tribe != null ? toolProgressionConfig.GetWorkPerTick(tribe.ToolTier) : 1;

            // 분노의 꿈: 일을 거칠게, 빠르게 한다
            if (human.ActiveDream == DreamEmotion.Anger && behaviorConfig != null)
            {
                work += Mathf.RoundToInt(behaviorConfig.AngerWorkBonus * GetDreamStrength(human));
            }

            // 건강의 가호
            if (blessingConfig != null)
            {
                work += blessingConfig.GetWorkBonus(human);
            }

            return work;
        }

        private void ProcessWorkingHuman(Human human)
        {
            Job job = jobManager.GetJob(human.CurrentJobId);

            if (job == null || job.Status == JobStatus.Cancelled)
            {
                human.ClearJob();
                return;
            }

            if (job.Type == JobType.Hunt)
            {
                ProcessHunt(human, job);
                return;
            }

            if (job.Type == JobType.FollowSign)
            {
                ProcessFollowSign(human, job);
                return;
            }

            if (human.HasMoveTarget)
            {
                return; // 아직 작업 위치로 이동 중
            }

            if (human.Position != job.TargetTile)
            {
                // 이동은 끝났는데 위치가 다른 예외 상황 — 다시 이동시킨다.
                human.SetMoveTarget(job.TargetTile, HumanState.Moving);
                return;
            }

            if (job.Status == JobStatus.Reserved)
            {
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} arrived at {job.TargetTile}, starting job {job.Id} ({job.Type}).");
            }

            human.State = job.Type == JobType.Build ? HumanState.WorkingJob : HumanState.Gathering;
            job.StartWork();
            bool finished = job.AddWork(GetWorkPerTick(human));

            if (finished)
            {
                HarvestJob(human, job);
                human.ClearJob();
            }
        }

        /// <summary>
        /// 가벼운 Utility(M0 확정 사항 1번): 작업 종류마다 점수를 매겨 높은 것부터 시도한다.
        /// 기본 점수는 WorkPriorityManager 우선순위(1→3점, 2→2점, 3→1점, 0=안 함)를 그대로 쓰고,
        /// 굶주림과 꿈(플레이어의 가중치)이 그 위에 더해진다 — 자세한 수치는 BehaviorConfig.
        /// 점수가 같으면 원래 목록 순서를 유지한다.
        /// </summary>
        private void TryAssignJob(Human human)
        {
            scoredTypes.Clear();
            bool starving = IsTribeStarving(human);
            List<JobType> trackedTypes = workPriorityManager.GetTrackedTypes();

            for (int i = 0; i < trackedTypes.Count; i++)
            {
                JobType type = trackedTypes[i];
                int priority = workPriorityManager.GetPriority(type);

                if (priority <= WorkPriorityManager.PriorityOff)
                {
                    continue;
                }

                float baseScore = WorkPriorityManager.PriorityMax + 1 - priority;
                scoredTypes.Add(new KeyValuePair<JobType, float>(type, baseScore + GetScoreModifier(human, type, starving)));
            }

            if (behaviorConfig != null && animalManager != null)
            {
                scoredTypes.Add(new KeyValuePair<JobType, float>(JobType.Hunt,
                    behaviorConfig.HuntBaseScore + GetScoreModifier(human, JobType.Hunt, starving)));

                Animal sign = FindNoticedSign(human);

                if (sign != null)
                {
                    scoredTypes.Add(new KeyValuePair<JobType, float>(JobType.FollowSign, GetFollowSignScore(human, sign, starving)));
                }
            }

            // 무리 명령(땅에 손대기): 부족이 불을 놓기로 정한 칸이 있으면 한 사람이 간다(작업은 BandOrderSystem이 걸어 둔다)
            if (behaviorConfig != null && tribeManager != null && human.HasTribe)
            {
                Tribe fireTribe = tribeManager.GetTribe(human.TribeId);

                if (fireTribe != null && fireTribe.Orders != null && fireTribe.Orders.HasFireTarget)
                {
                    scoredTypes.Add(new KeyValuePair<JobType, float>(JobType.SetFire, behaviorConfig.FireOrderScore));
                }

                // 개간: 부족이 풀밭으로 열기로 정한 자리가 있으면 그 자리의 나무를 벤다(벌목 작업은 BandOrderSystem이 걸어 둔다)
                if (fireTribe != null && fireTribe.Orders != null && fireTribe.Orders.HasClearTarget)
                {
                    scoredTypes.Add(new KeyValuePair<JobType, float>(JobType.ChopWood, behaviorConfig.ClearOrderScore));
                }
            }

            // 휴식 — 피로가 쌓일수록 점수가 오른다. 굶주릴 때는 먹을 것을 구하는 일(+HungerFoodBonus)과 겨룬다.
            if (survivalConfig != null && human.Fatigue >= survivalConfig.RestMinFatigue)
            {
                scoredTypes.Add(new KeyValuePair<JobType, float>(JobType.Rest, human.Fatigue * survivalConfig.RestScorePerFatigue));
            }

            // 안정 정렬(점수가 같으면 원래 순서 유지) — List.Sort는 안정 정렬이 아니라 삽입 정렬로 직접 한다(항목 7개뿐).
            for (int i = 1; i < scoredTypes.Count; i++)
            {
                KeyValuePair<JobType, float> current = scoredTypes[i];
                int j = i - 1;

                while (j >= 0 && scoredTypes[j].Value < current.Value)
                {
                    scoredTypes[j + 1] = scoredTypes[j];
                    j--;
                }

                scoredTypes[j + 1] = current;
            }

            for (int i = 0; i < scoredTypes.Count; i++)
            {
                bool assigned = scoredTypes[i].Key == JobType.Rest ? StartRest(human, false)
                    : scoredTypes[i].Key == JobType.Hunt ? TryAssignHuntJob(human)
                    : scoredTypes[i].Key == JobType.FollowSign ? TryAssignFollowSign(human, FindNoticedSign(human))
                    : TryAssignJobOfType(human, scoredTypes[i].Key);

                if (assigned)
                {
                    return;
                }
            }

            WarnNoJobFound(human); // 전부 둘러봐도 반경 안에 할 일이 없다
        }

        private float GetScoreModifier(Human human, JobType type, bool starving)
        {
            if (behaviorConfig == null)
            {
                return 0f;
            }

            float modifier = 0f;
            bool isFoodWork = type == JobType.GatherFood || type == JobType.Hunt || type == JobType.Farm || type == JobType.FollowSign;

            if (starving && isFoodWork)
            {
                modifier += behaviorConfig.HungerFoodBonus;
            }

            // 부족이 짓기로 정한 것 — 나무가 모자라면 나무를 베고, 공사가 시작되면 짓는다(BuildingPlannerSystem)
            if (type == JobType.Build)
            {
                modifier += behaviorConfig.BuildWorkBonus;
            }
            else if (type == JobType.ChopWood && IsTribeWaitingForWood(human))
            {
                modifier += behaviorConfig.PlannedBuildingWoodBonus;
            }

            if (type == JobType.Hunt)
            {
                if (blessingConfig != null)
                {
                    modifier += blessingConfig.GetHuntScoreBonus(human); // 용맹의 가호
                }

                if (human.ActiveDream == DreamEmotion.Courage)
                {
                    modifier += behaviorConfig.CourageHuntBonus * GetDreamStrength(human);
                }
                else if (human.ActiveDream == DreamEmotion.Fear)
                {
                    modifier -= behaviorConfig.FearHuntPenalty * GetDreamStrength(human);
                }
            }
            else if (type == JobType.FollowSign)
            {
                if (blessingConfig != null)
                {
                    modifier += blessingConfig.GetFollowSignBonus(human); // 용맹의 가호
                }

                if (human.ActiveDream == DreamEmotion.Courage)
                {
                    modifier += behaviorConfig.CourageFollowBonus * GetDreamStrength(human);
                }
                else if (human.ActiveDream == DreamEmotion.Fear)
                {
                    modifier -= behaviorConfig.FearFollowPenalty * GetDreamStrength(human);
                }
            }

            // 무리 명령(의존): 사냥 쪽으로 기울이면 사냥 점수가 오르고, 채집 쪽으로 기울이면 내려 채집(기본 3)이 먼저가 된다.
            // 채집 점수는 건드리지 않는다 — 내리면 벌목·채광(2)보다 뒤로 밀려 먹을 것을 구하지 않게 된다
            if (type == JobType.Hunt)
            {
                Tribe orderTribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;

                if (orderTribe != null && orderTribe.Orders != null)
                {
                    modifier += orderTribe.Orders.HuntLean * behaviorConfig.OrderLeanScorePerStep;
                }
            }

            // 2층이 건 행동 가중치(믿음 내용, 신탁 등 IBehaviorModifier) — 등록된 것이 없으면 0
            modifier += GetBehaviorModifierWeight(human, type, SimulationIds.None);

            return modifier;
        }

        /// <summary>
        /// 채집할 곳을 찾는 기준점. 정착지가 있으면 정착지(마을에서 나갔다 돌아오는 채집), 없으면 지금 위치.
        /// 2026-10-19 Play 확인: 예전처럼 "지금 위치" 기준이면 채집할 때마다 조금씩 밖으로 밀려나
        /// 15초 만에 마을에서 20칸 가까이 퍼졌다 — 굶주림(마을 주변 식량 부족)이 성립하지 않고,
        /// 사람들이 플레이어의 시야(플레이어의 거점) 밖으로 사라졌다. 먼 곳으로 나서는 건 용기의 꿈(반경 +)이 할 일이다.
        /// </summary>
        private Vector2Int GetForageOrigin(Human human)
        {
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            return tribe != null && SimulationIds.IsAssigned(tribe.SettlementId) ? tribe.SettlementPosition : human.Position;
        }

        /// <summary>꿈에 따라 넓어지거나(용기) 좁아지는(두려움) 탐색 반경.</summary>
        private int GetRadiusBonus(Human human, bool forHunt = false)
        {
            if (behaviorConfig == null)
            {
                return 0;
            }

            float strength = GetDreamStrength(human);
            // 용맹·사냥 솜씨의 가호는 사냥감 감지 반경을 넓힌다
            int blessingBonus = forHunt && blessingConfig != null ? blessingConfig.GetHuntRadiusBonus(human) : 0;

            switch (human.ActiveDream)
            {
                case DreamEmotion.Courage: return blessingBonus + Mathf.RoundToInt((forHunt ? behaviorConfig.CourageHuntRadiusBonus : behaviorConfig.CourageRadiusBonus) * strength);
                case DreamEmotion.Fear: return blessingBonus - Mathf.RoundToInt(behaviorConfig.FearRadiusPenalty * strength);
                default: return blessingBonus;
            }
        }

        /// <summary>꿈 효과 세기. 지도자·믿음에 따른 차이는 2층(IBehaviorScale)이 정한다.</summary>
        private float GetDreamStrength(Human human)
        {
            if (behaviorConfig == null)
            {
                return 1f;
            }

            return behaviorScale != null ? behaviorScale.GetDreamStrength(human, behaviorConfig) : behaviorConfig.GetDreamStrength(false);
        }

        private bool IsTribeWaitingForWood(Human human)
        {
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            return tribe != null && tribe.PlannedBuilding.HasValue;
        }

        /// <summary>부족 창고의 나무가 목표(BehaviorConfig.WoodStockTarget) 이상이고, 짓기로 정한 건물에 들 나무도 모자라지 않는가.</summary>
        private bool IsTribeClearing(Human human)
        {
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            return tribe != null && tribe.Orders != null && tribe.Orders.HasClearTarget;
        }

        private bool HasEnoughWood(Human human)
        {
            if (behaviorConfig == null || behaviorConfig.WoodStockTarget <= 0 || tribeManager == null || !human.HasTribe)
            {
                return false;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);

            if (tribe == null || tribe.StoredWood < behaviorConfig.WoodStockTarget)
            {
                return false;
            }

            // 짓기로 정한 건물이 있어도, 그 건물에 들 나무가 이미 모였으면 더 베지 않는다
            return !tribe.PlannedBuilding.HasValue
                || tribe.StoredWood >= new Building(SimulationIds.None, tribe.PlannedBuilding.Value, tribe.Id, tribe.SettlementPosition).WoodCost;
        }

        private bool IsTribeStarving(Human human)
        {
            if (behaviorConfig == null || tribeManager == null || !human.HasTribe)
            {
                return false;
            }

            Tribe tribe = tribeManager.GetTribe(human.TribeId);
            return tribe != null && tribe.TotalFood < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
        }

        private bool TryAssignJobOfType(Human human, JobType type)
        {
            if (type == JobType.ChopWood && HasEnoughWood(human) && !IsTribeClearing(human))
            {
                return false; // 쓸 만큼 쌓였으면 더 베지 않는다 — 벤 자리는 풀밭이 된다(개간 명령이 있으면 계속 벤다)
            }

            if (!jobManager.TryReserveNearestJobOfType(human.Position, human.Id, type, out Job job))
            {
                if (type == JobType.SetFire)
                {
                    return false; // 불 놓기 작업은 명령이 걸어 둔 것만 한다(다른 사람이 이미 가고 있다)
                }

                job = TryCreateNearbyResourceJob(GetForageOrigin(human), type, Mathf.Max(2, jobSearchRadius + GetRadiusBonus(human)));

                if (job == null)
                {
                    return false;
                }

                job.TryReserve(human.Id);
            }

            human.AssignJob(job.Id);
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} assigned job {job.Id} ({job.Type}) at {job.TargetTile} (current position {human.Position}).");

            if (human.Position != job.TargetTile)
            {
                human.SetMoveTarget(job.TargetTile, HumanState.Moving);
            }

            return true;
        }

        /// <summary>
        /// 반경 안에 채집할 자원이 없어서 사람이 계속 Idle로 남을 때 Console에 신호를 준다.
        /// 원래는 완전히 조용히 실패했는데(사람이 왜 안 움직이는지 알 방법이 없었음),
        /// "유닛이 안 움직인다" 문제를 진단하려고 추가했다. 스팸 방지로 쿨다운을 둔다.
        /// </summary>
        private void WarnNoJobFound(Human human)
        {
            noJobWarningTimer -= tickInterval;

            if (noJobWarningTimer > 0f)
            {
                return;
            }

            noJobWarningTimer = noJobWarningCooldown;
            Debug.LogWarning($"[JobAssignmentSystem] Human {human.Id} 근처(반경 {jobSearchRadius}타일, 위치 {human.Position})에 채집할 자원이 없습니다 — Idle 상태로 남습니다.");
        }

        /// <summary>
        /// 주어진 작업 종류(type)에 맞는 자원이 있는 타일만 반경 안에서 찾는다.
        /// 예전에는 식량/나무를 한 번에 스캔해서 더 가까운 쪽을 무조건 골랐지만,
        /// 그러면 우선순위를 반영할 수 없어서 타입 하나로 한정해 찾도록 바꿨다.
        /// </summary>
        private Job TryCreateNearbyResourceJob(Vector2Int origin, JobType type, int searchRadius)
        {
            Vector2Int bestPosition = new Vector2Int(int.MinValue, int.MinValue);
            int bestDistance = int.MaxValue;

            for (int y = origin.y - searchRadius; y <= origin.y + searchRadius; y++)
            {
                for (int x = origin.x - searchRadius; x <= origin.x + searchRadius; x++)
                {
                    Vector2Int candidate = new Vector2Int(x, y);

                    if (!worldGenerator.TryGetTileData(candidate, out TileData tile) || !tile.IsWalkable || tile.HasReservedJob)
                    {
                        continue;
                    }

                    if (!TileHasResourceFor(type, tile))
                    {
                        continue;
                    }

                    int distance = Mathf.Abs(candidate.x - origin.x) + Mathf.Abs(candidate.y - origin.y);

                    if (distance >= bestDistance)
                    {
                        continue;
                    }

                    bestDistance = distance;
                    bestPosition = candidate;
                }
            }

            if (bestPosition.x == int.MinValue)
            {
                return null;
            }

            // 야생 식량 채집만 작업량을 따로 둔다(채집 난이도 — BehaviorConfig.GatherFoodWorkRequired).
            int workRequired = type == JobType.GatherFood && behaviorConfig != null ? behaviorConfig.GatherFoodWorkRequired : jobWorkRequired;
            Job job = jobManager.CreateJob(type, bestPosition, workRequired);
            Debug.Log($"[JobAssignmentSystem] Created job {job.Id} ({type}) at {bestPosition} (distance {bestDistance} from {origin}).");

            if (worldGenerator.TryGetTileData(bestPosition, out TileData reservedTile))
            {
                reservedTile.ReserveJob(job.Id);
            }

            return job;
        }

        private static bool TileHasResourceFor(JobType type, TileData tile)
        {
            switch (type)
            {
                case JobType.GatherFood: return tile.HasFood;
                case JobType.ChopWood: return tile.HasWood;
                case JobType.MineStone: return tile.HasStone;
                case JobType.MineOre: return tile.HasOre;
                case JobType.Farm: return tile.HasGrain;
                default: return false;
            }
        }

        private void HarvestJob(Human human, Job job)
        {
            if (!worldGenerator.TryGetTileData(job.TargetTile, out TileData tile))
            {
                return;
            }

            tile.ClearReservation(job.Id);
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;

            if (job.Type == JobType.GatherFood)
            {
                // 가도 못 찾는 날이 있다(N7). 빈손이면 그 자리의 식량은 그대로 남는다.
                bool found = behaviorConfig == null || outcomeRandom.NextDouble() < behaviorConfig.GatherFoodSuccessChance;
                int harvested = !found ? 0 : wildFood != null ? wildFood.TakeFood(tile) : tile.HarvestFood(harvestAmountPerJob);
                job.ProducedFood = harvested;
                TotalFoodGathered += harvested;
                tribe?.AddFood(harvested);

                if (tile.FoodAmount <= 0)
                {
                    resourceOverlayManager?.ClearFood(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 food: {tribe.StoredFood}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} gathered {harvested} food at {job.TargetTile} (total food: {TotalFoodGathered}{tribeInfo}).");

                if (found)
                {
                    ResourceHarvested?.Invoke(human, job.Type, harvested);
                }

                RecordGatherOutcome(human, job.TargetTile, harvested, "열매");
            }
            else if (job.Type == JobType.ChopWood)
            {
                int harvested = tile.HarvestWood(harvestAmountPerJob);

                if (harvested > 0)
                {
                    worldGenerator.CutVegetation(job.TargetTile); // 벤 자리는 풀밭이 된다(지역 코어가 있을 때)
                }

                job.ProducedWood = harvested;
                TotalWoodGathered += harvested;
                tribe?.AddWood(harvested);

                if (tile.WoodAmount <= 0)
                {
                    resourceOverlayManager?.ClearTree(job.TargetTile); // 다 베었으니 나무 표시도 지운다
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 wood: {tribe.StoredWood}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} chopped {harvested} wood at {job.TargetTile} (total wood: {TotalWoodGathered}{tribeInfo}).");
            }
            else if (job.Type == JobType.SetFire)
            {
                FireLit?.Invoke(human, job.TargetTile);
            }
            else if (job.Type == JobType.MineStone)
            {
                int harvested = tile.HarvestStone(harvestAmountPerJob);
                job.ProducedStone = harvested;
                tribe?.AddStone(harvested);

                if (tile.StoneAmount <= 0)
                {
                    resourceOverlayManager?.ClearStone(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 stone: {tribe.StoredStone}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} mined {harvested} stone at {job.TargetTile}{tribeInfo}.");
            }
            else if (job.Type == JobType.MineOre)
            {
                int harvested = tile.HarvestOre(harvestAmountPerJob);
                job.ProducedOre = harvested;
                tribe?.AddOre(harvested);

                if (tile.OreAmount <= 0)
                {
                    resourceOverlayManager?.ClearOre(job.TargetTile);
                }

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 ore: {tribe.StoredOre}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} mined {harvested} ore at {job.TargetTile}{tribeInfo}.");
            }
            else if (job.Type == JobType.Farm)
            {
                int harvested = tile.HarvestGrain(harvestAmountPerJob);
                job.ProducedGrain = harvested;
                tribe?.AddGrain(harvested);

                string tribeInfo = tribe != null ? $", {tribe.Name} 창고 grain: {tribe.StoredGrain}" : ", 소속 부족 없음";
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} harvested {harvested} grain at {job.TargetTile}{tribeInfo}.");
                ResourceHarvested?.Invoke(human, job.Type, harvested);
                RecordGatherOutcome(human, job.TargetTile, harvested, "곡물");
            }
            else if (job.Type == JobType.Build)
            {
                if (buildingManager != null && buildingManager.TryCompleteBuildingAt(job.TargetTile, out Building building))
                {
                    Debug.Log($"[JobAssignmentSystem] Human {human.Id} completed building {building.Id} ({building.Type}) at {job.TargetTile}.");
                }
            }
        }

        /// <summary>
        /// 감지 반경 안의 가장 가까운 사냥감을 쫓는 Job을 만든다. 같은 동물을 여러 명이 쫓을 수 있다(무리 사냥).
        /// 사냥꾼은 플레이어와 달리 자기 눈으로 본다 — 안개(플레이어의 시야)와 무관하게 반경 안이면 알아챈다.
        /// </summary>
        private bool TryAssignHuntJob(Human human, bool fromForayTarget = false)
        {
            if (animalManager == null || behaviorConfig == null || Time.time < human.HuntBlockedUntil)
            {
                return false;
            }

            // 채집과 같은 기준점(정착지)에서 직선 거리로 잰다 — 사람 위치 기준이면 나무하러 멀리 나간 사람이
            // 거기서 또 반경만큼 더 봐서, 플레이어가 이끌지 않아도 먼 사슴 무리에 닿았다(2026-10-20 Play 확인).
            // 사냥패는 정찰꾼이 무리를 본 자리를 기준으로 찾는다
            Vector2Int origin = fromForayTarget ? human.ForayTarget : GetForageOrigin(human);
            int radius = Mathf.Max(2, behaviorConfig.HuntDetectRadius + GetRadiusBonus(human, forHunt: true));
            Animal best = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];
                AnimalSpecies species = animalManager.GetSpecies(animal);

                // 플레이어가 빙의한(또는 빙의가 방금 끝난) 짐승은 사냥하지 않는다 — 사람들에게 그것은 사냥감이 아니라 징조다(2026-10-21 사용자 피드백).
                if (!animal.IsAlive || species == null || !species.Huntable || IsSign(animal) || SparesSacred(animal, human) || IsForbiddenTarget(human, animal))
                {
                    continue;
                }

                Vector2Int tile = animal.Tile;

                if ((tile - origin).sqrMagnitude > radius * radius)
                {
                    continue;
                }

                // 강 건너편처럼 걸어서 닿을 수 없는 짐승은 쫓지 않는다 — 쫓다가 포기하기를 되풀이해 다른 일을 못 한다
                if (worldGenerator != null && !worldGenerator.CanWalkBetween(human.Position, tile))
                {
                    continue;
                }

                // 감지 범위 안이면 그중 사냥꾼에게 가장 가까운 것을 쫓는다.
                int distance = Mathf.Abs(tile.x - human.Position.x) + Mathf.Abs(tile.y - human.Position.y);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = animal;
                }
            }

            if (best == null)
            {
                return false;
            }

            Job job = jobManager.CreateJob(JobType.Hunt, best.Tile, 1);
            job.TargetAnimalId = best.Id;
            job.TryReserve(human.Id);
            human.AssignJob(job.Id);
            human.SetMoveTarget(best.Tile, HumanState.Moving);
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} starts hunting animal {best.Id} at {best.Tile} (distance {bestDistance}).");
            HuntStarted?.Invoke(human, best);
            return true;
        }

        /// <summary>사냥감은 움직이므로 매 틱 목표 칸을 갱신하고, 바로 옆 칸까지 따라붙으면 잡는다.</summary>
        private void ProcessHunt(Human human, Job job)
        {
            Animal animal = animalManager != null ? animalManager.GetAnimal(job.TargetAnimalId) : null;
            job.ChaseTicks++;

            // 사냥 솜씨의 가호: 오래 쫓아도 지치지 않는다
            float chaseMultiplier = blessingConfig != null ? blessingConfig.GetChaseMultiplier(human) : 1f;
            bool timedOut = behaviorConfig != null && job.ChaseTicks > behaviorConfig.HuntChaseTimeoutTicks * chaseMultiplier;

            // 쫓던 짐승에 플레이어가 빙의하면 사냥을 멈춘다 — 징조를 해치지 않는다.
            if (animal == null || !animal.IsAlive || timedOut || IsSign(animal))
            {
                job.Cancel();
                human.ClearJob();
                human.ClearMoveTarget();

                if (timedOut && animal != null && animal.IsAlive)
                {
                    ReportHuntFailed(human, animal);
                }

                return;
            }

            Vector2Int animalTile = animal.Tile;
            int distance = Mathf.Abs(animalTile.x - human.Position.x) + Mathf.Abs(animalTile.y - human.Position.y);

            if (distance <= 1)
            {
                // 따라붙어도 잡는다는 보장은 없다(N7). 놓친 짐승은 다음 판단에서 달아난다.
                if (behaviorConfig == null || outcomeRandom.NextDouble() < behaviorConfig.HuntSuccessChance)
                {
                    CompleteHunt(human, job, animal);
                }
                else
                {
                    job.Cancel();
                    human.ClearJob();
                    human.ClearMoveTarget();
                    ReportHuntFailed(human, animal);
                }

                return;
            }

            job.TargetTile = animalTile;

            if (!human.HasMoveTarget || human.MoveTarget != animalTile)
            {
                human.SetMoveTarget(animalTile, HumanState.Moving);
            }
        }

        /// <summary>사냥 실패를 알린다. 실패한 사람은 잠시 사냥에 나서지 않는다 — 바로 다시 쫓으면 실패가 금세 성공으로 덮인다.</summary>
        private void ReportHuntFailed(Human human, Animal animal)
        {
            if (behaviorConfig != null)
            {
                human.HuntBlockedUntil = Time.time + behaviorConfig.HuntRetryCooldownSeconds;
            }

            HuntFailed?.Invoke(human, animal);
            RecordHuntOutcome(human, animal, false, 0);
        }

        // ---------- 정찰과 사냥패 (부족의 자율 행동) ----------
        // 부족마다 하루에 한 사람이 정착지 둘레의 한 방향(날마다 다음 방향)으로 정찰을 다녀온다. 가는 길에 사냥감 무리를 보면
        // 부족이 그 자리를 기억하고(Tribe.HerdSighting*), 다음 날 아침 여러 사람이 사냥패를 이뤄 그쪽으로 간다.
        // 플레이어가 시키는 것이 아니라 부족이 스스로 한다 — 개인에게 명령하는 경로가 아니다(CLAUDE.md 3번 원칙 3).

        private int lastForayDay = -1;
        private readonly List<Human> forayCandidates = new List<Human>();

        private static readonly Vector2Int[] ScoutDirections =
        {
            new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(0, 1), new Vector2Int(-1, 1),
            new Vector2Int(-1, 0), new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1),
        };

        /// <summary>아침: 부족마다 어제 본 무리가 있으면 사냥패를 보내고, 정찰꾼 한 사람을 다음 방향으로 보낸다.</summary>
        private void BeginForays(IReadOnlyList<Human> humans)
        {
            if (behaviorConfig == null || !behaviorConfig.ScoutEnabled || tribeManager == null || animalManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int t = 0; t < tribes.Count; t++)
            {
                Tribe tribe = tribes[t];

                if (tribe.IsNumeric || !SimulationIds.IsAssigned(tribe.SettlementId))
                {
                    continue;
                }

                forayCandidates.Clear();
                bool scoutOut = false;
                int today = nightClock.CurrentDay;

                for (int i = 0; i < humans.Count; i++)
                {
                    Human human = humans[i];

                    if (!human.IsAlive || human.TribeId != tribe.Id)
                    {
                        continue;
                    }

                    // 아직 나가 있는 정찰꾼·사냥패는 그대로 둔다(ForayMaxDays가 지나면 스스로 돌아온다)
                    if (human.OnScout)
                    {
                        scoutOut = true;
                        continue;
                    }

                    if (human.OnHuntTrip)
                    {
                        continue;
                    }

                    if (!human.Sick && !human.Resting && !human.HasJob
                        && (populationGrowthSystem == null || !populationGrowthSystem.IsChild(human)))
                    {
                        forayCandidates.Add(human);
                    }
                }

                if (forayCandidates.Count < behaviorConfig.ScoutMinAdults)
                {
                    continue;
                }

                // 본 무리가 사라졌거나 본 지 오래됐으면 잊는다(다시 살피러 나간다)
                if (tribe.HasHerdSighting && (today - tribe.HerdSightingDay > behaviorConfig.HerdSightingKeepDays
                    || !TryFindHerdMember(tribe.HerdSightingHerdId, tribe.HerdSightingTile, out _)))
                {
                    tribe.HasHerdSighting = false;
                }

                // 덜 지친 사람부터 나선다
                forayCandidates.Sort((a, b) => a.Fatigue.CompareTo(b.Fatigue));
                int used = 0;

                // 사냥패: 지난번에 떠난 뒤 HuntPartyCooldownDays가 지났고, 본 무리가 HuntPartyMinHerd마리 이상일 때만 — 사냥감이 천천히 줄게
                // 간격과 사람 수는 무리 명령(의존)에 따라 달라진다 — 사냥에 기댈수록 자주, 여럿이 간다
                int leanIndex = tribe.Orders != null ? tribe.Orders.LeanIndex : -1;
                int partyCooldown = behaviorConfig.GetHuntPartyCooldownDays(leanIndex);

                if (tribe.HasHerdSighting && today - tribe.LastHuntPartyDay >= partyCooldown
                    && CountHerd(tribe.HerdSightingHerdId) >= behaviorConfig.GetHuntPartyMinHerd(leanIndex))
                {
                    tribe.HasHerdSighting = false;
                    tribe.LastHuntPartyDay = today;
                    int party = Mathf.Min(behaviorConfig.GetHuntPartySize(leanIndex), Mathf.FloorToInt(forayCandidates.Count * behaviorConfig.HuntPartyMaxShare));
                    Vector2Int target = tribe.HerdSightingTile;

                    if (party > 0 && TryFindHerdMember(tribe.HerdSightingHerdId, target, out Animal seen))
                    {
                        target = seen.Tile; // 무리가 밤사이 옮겼으면 지금 있는 곳으로
                    }

                    for (; used < party; used++)
                    {
                        Human hunter = forayCandidates[used];
                        hunter.OnHuntTrip = true;
                        hunter.ForayTarget = target;
                        hunter.ForayHerdId = tribe.HerdSightingHerdId;
                        hunter.ForayTries = 0;
                        hunter.ForayDay = nightClock.CurrentDay;
                    }

                    if (party > 0)
                    {
                        simulationManager?.RecordEvent(new SimulationEvent(nightClock.CurrentDay, SimulationEventType.Scouting,
                            $"{tribe.Name} 사람 {party}명이 정찰꾼이 본 짐승 무리를 쫓아 {DirectionName(tribe.SettlementPosition, target)}으로 떠났다.",
                            tribeId: tribe.Id));
                    }
                }

                // 정찰: 나가 있는 정찰꾼이 없으면 한 사람. 사냥패를 기다리는 무리를 이미 알고 있으면 보내지 않는다 — 무리를 찾은 뒤에는 정찰이 준다
                // 무리를 본 방향이 있는 부족은 다음 사냥패를 보낼 수 있는 날의 ScoutLeadDays 전부터만 살핀다(사냥패 간격에 한 번쯤).
                // 가 봤더니 무리가 작았으면 그날부터 같은 날수를 다시 기다린다
                bool waitingForPartyDay = KnowsHerdDirection(tribe)
                    && today - Mathf.Max(tribe.LastHuntPartyDay, tribe.LastSmallHerdDay) < partyCooldown - behaviorConfig.ScoutLeadDays;

                // 무리 명령(살피기): 방향을 정해 두었으면 기다리는 중이어도 다음 아침에 그 방향으로 한 사람이 간다
                bool scoutOrdered = tribe.Orders != null && tribe.Orders.ScoutDirection >= 0 && tribe.Orders.ScoutDirection < ScoutDirections.Length;

                if (!scoutOut && (scoutOrdered || (!tribe.HasHerdSighting && !waitingForPartyDay)) && used < forayCandidates.Count)
                {
                    Human scout = forayCandidates[used];

                    if (scoutOrdered)
                    {
                        tribe.ScoutDirectionIndex = tribe.Orders.ScoutDirection;
                        tribe.Orders.ScoutDirection = -1; // 한 번 쓰는 명령
                    }
                    else
                    {
                        tribe.ScoutDirectionIndex = NextScoutDirection(tribe);
                    }

                    if (TryFindScoutTarget(tribe, scout, out Vector2Int scoutTarget))
                    {
                        scout.OnScout = true;
                        scout.ForayTarget = scoutTarget;
                        scout.ForayTries = 0;
                        scout.ForayDay = today;
                        scout.ForayDirection = tribe.ScoutDirectionIndex;
                    }
                }
            }
        }

        /// <summary>
        /// 다음 정찰 방향: 8방향을 차례로 돈다. 사냥감 무리를 본 방향이 하나라도 있으면(Tribe.HerdKnownInDirection) 그 방향들만 돈다 —
        /// 무리를 찾은 부족은 다른 방향의 먼 정찰을 그만둔다. 아는 방향이 모두 비면 다시 여덟 방향을 돈다.
        /// </summary>
        private static int NextScoutDirection(Tribe tribe)
        {
            int count = ScoutDirections.Length;

            if (tribe.ScoutDirectionIndex < 0)
            {
                return tribe.Id % count;
            }

            bool anyKnown = KnowsHerdDirection(tribe);

            for (int step = 1; step <= count; step++)
            {
                int direction = (tribe.ScoutDirectionIndex + step) % count;

                if (!anyKnown || tribe.HerdKnownInDirection[direction])
                {
                    return direction;
                }
            }

            return (tribe.ScoutDirectionIndex + 1) % count;
        }

        /// <summary>정찰꾼이 사냥패를 보낼 만한 무리를 본 방향이 하나라도 있는가.</summary>
        private static bool KnowsHerdDirection(Tribe tribe)
        {
            for (int d = 0; d < tribe.HerdKnownInDirection.Length; d++)
            {
                if (tribe.HerdKnownInDirection[d])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 정찰 목적지: 정착지에서 이번 방향으로 그 방향의 정찰 거리만큼. 무리를 본 적이 있는 방향이면 마지막으로 본 칸. 처음 가는 방향은 ScoutDistance칸이고,
        /// 지난번에 끝까지 가서 무리를 못 본 방향은 더 멀리 간다(Tribe.ScoutReach). 걸어서 닿을 수 없으면 거리를 줄여 본다.
        /// </summary>
        private bool TryFindScoutTarget(Tribe tribe, Human scout, out Vector2Int target)
        {
            // 무리를 본 적이 있는 방향이면 마지막으로 본 칸으로 간다
            if (tribe.HerdKnownInDirection[tribe.ScoutDirectionIndex])
            {
                Vector2Int known = tribe.HerdKnownTile[tribe.ScoutDirectionIndex];

                if (worldGenerator.IsWalkable(known) && worldGenerator.CanWalkBetween(scout.Position, known))
                {
                    target = known;
                    return true;
                }
            }

            Vector2 direction = ((Vector2)ScoutDirections[tribe.ScoutDirectionIndex]).normalized;
            int reach =Mathf.Clamp(tribe.ScoutReach[tribe.ScoutDirectionIndex], behaviorConfig.ScoutDistance, behaviorConfig.ScoutDistanceMax);

            for (int distance = reach; distance >= 6; distance -= 3)
            {
                Vector2Int candidate = tribe.SettlementPosition + Vector2Int.RoundToInt(direction * distance);

                if (worldGenerator.IsWalkable(candidate) && worldGenerator.CanWalkBetween(scout.Position, candidate))
                {
                    target = candidate;
                    return true;
                }
            }

            target = scout.Position;
            return false;
        }

        /// <summary>정찰꾼·사냥패의 한 Tick. 이 사람을 여기서 처리했으면 true(다른 일을 고르지 않는다).</summary>
        private bool ProcessForay(Human human)
        {
            if (behaviorConfig == null || animalManager == null)
            {
                EndForay(human);
                return false;
            }

            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;

            if (tribe == null)
            {
                EndForay(human);
                return false;
            }

            bool overdue = nightClock != null && nightClock.CurrentDay >= human.ForayDay + behaviorConfig.ForayMaxDays;

            if (human.OnScout)
            {
                if (overdue)
                {
                    RememberEmptyDirection(human, tribe);
                    ReturnFromForay(human, tribe);
                    return true;
                }

                Animal seen = FindPreyNear(human.Position, behaviorConfig.ScoutSightRadius, human);

                if (seen != null)
                {
                    // 부족이 무리를 본 방향과 칸을 기억한다 — 그 뒤로는 그 방향만, 사냥패 간격에 한 번쯤 살핀다.
                    // 사냥패를 보낼 만한 무리(HuntPartyMinHerd마리 이상)면 사냥패가 갈 자리로도 적는다. 작은 무리는 불어날 때까지 두고 다음에 다시 본다
                    bool worthHunting = CountHerd(seen.HerdId) >= behaviorConfig.GetHuntPartyMinHerd(tribe.Orders != null ? tribe.Orders.LeanIndex : -1);
                    int today = nightClock != null ? nightClock.CurrentDay : 0;

                    if (human.ForayDirection >= 0 && human.ForayDirection < tribe.HerdKnownInDirection.Length)
                    {
                        tribe.HerdKnownInDirection[human.ForayDirection] = true;
                        tribe.HerdKnownTile[human.ForayDirection] = seen.Tile;
                    }

                    if (worthHunting)
                    {
                        tribe.HasHerdSighting = true;
                        tribe.HerdSightingTile = seen.Tile;
                        tribe.HerdSightingHerdId = seen.HerdId;
                        tribe.HerdSightingDay = today;
                    }
                    else
                    {
                        tribe.LastSmallHerdDay = today;
                    }

                    simulationManager?.RecordEvent(new SimulationEvent(today, SimulationEventType.Scouting,
                        $"정찰을 나간 {KoreanText.IGa(human.Name)} {DirectionName(tribe.SettlementPosition, seen.Tile)}에서 {(worthHunting ? "" : "작은 ")}{animalManager.GetDisplayName(seen)} 무리를 보았다.",
                        tribeId: tribe.Id, humanId: human.Id));
                    ReturnFromForay(human, tribe);
                    return true;
                }

                if (human.HasMoveTarget)
                {
                    return true;
                }

                if ((human.Position - human.ForayTarget).sqrMagnitude <= 4 || human.ForayTries >= 3)
                {
                    RememberEmptyDirection(human, tribe);
                    ReturnFromForay(human, tribe); // 끝까지 가 봤지만 아무것도 없었다
                    return true;
                }

                human.ForayTries++;
                human.SetMoveTarget(human.ForayTarget, HumanState.Moving);
                return true;
            }

            // 사냥패: 본 자리 가까이 가면 둘레의 사냥감을 쫓는다(쫓는 동안은 Hunt 작업이 처리한다)
            if (overdue)
            {
                EndForay(human); // 끝내 잡지 못했다 — 돌아간다
                return false;
            }

            int arrive = behaviorConfig.HuntTripArriveRadius;

            if ((human.Position - human.ForayTarget).sqrMagnitude <= arrive * arrive)
            {
                human.ClearMoveTarget();

                if (TryAssignHuntJob(human, fromForayTarget: true))
                {
                    return true;
                }

                // 둘레에 없다 — 그 무리가 옮겨 갔으면 따라가고, 사라졌으면 돌아간다
                if (Time.time >= human.HuntBlockedUntil && TryFindHerdMember(human.ForayHerdId, human.Position, out Animal moved)
                    && (moved.Tile - human.ForayTarget).sqrMagnitude > arrive * arrive && human.ForayTries < 6
                    && worldGenerator.CanWalkBetween(human.Position, moved.Tile))
                {
                    human.ForayTries++;
                    human.ForayTarget = moved.Tile;
                    return true;
                }

                if (Time.time < human.HuntBlockedUntil)
                {
                    return true; // 놓친 뒤 숨을 고르는 중
                }

                EndForay(human);
                return false;
            }

            if (human.HasMoveTarget)
            {
                return true;
            }

            if (human.ForayTries >= 6)
            {
                EndForay(human);
                return false;
            }

            human.ForayTries++;
            human.SetMoveTarget(human.ForayTarget, HumanState.Moving);
            return true;
        }

        /// <summary>정찰꾼이 간 방향에 무리가 없었다 — 부족이 기억하고 다음에 그 방향으로 갈 때 ScoutDistanceStep만큼 더 멀리 간다(ScoutDistanceMax까지).</summary>
        private void RememberEmptyDirection(Human scout, Tribe tribe)
        {
            int direction = scout.ForayDirection;

            if (direction < 0 || direction >= tribe.ScoutReach.Length)
            {
                return;
            }

            tribe.HerdKnownInDirection[direction] = false; // 전에 무리를 본 방향이었어도 이제는 없다
            int reached = Mathf.Max(tribe.ScoutReach[direction], behaviorConfig.ScoutDistance);
            tribe.ScoutReach[direction] = Mathf.Min(reached + behaviorConfig.ScoutDistanceStep, behaviorConfig.ScoutDistanceMax);
        }

        /// <summary>그 무리의 살아 있는 짐승 가운데 from에서 가장 가까운 것.</summary>
        private bool TryFindHerdMember(int herdId, Vector2Int from, out Animal nearest)
        {
            nearest = null;
            int best = int.MaxValue;
            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (!animal.IsAlive || animal.HerdId != herdId || animal.IsSacred)
                {
                    continue;
                }

                int distance = (animal.Tile - from).sqrMagnitude;

                if (distance < best)
                {
                    best = distance;
                    nearest = animal;
                }
            }

            return nearest != null;
        }

        /// <summary>그 무리의 살아 있는 짐승 수(특이 개체 제외).</summary>
        private int CountHerd(int herdId)
        {
            int count = 0;
            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].IsAlive && animals[i].HerdId == herdId && !animals[i].IsSacred)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>정찰·사냥패를 끝낸다(탈진·사냥 성공·목적지에 아무것도 없음·ForayMaxDays 지남).</summary>
        private static void EndForay(Human human)
        {
            human.OnScout = false;
            human.OnHuntTrip = false;
            human.ForayTries = 0;
        }

        /// <summary>정찰을 마치고 정착지로 돌아간다 — 닿으면 평소처럼 일을 고른다.</summary>
        private void ReturnFromForay(Human human, Tribe tribe)
        {
            EndForay(human);
            Vector2Int home = FindGatherSpot(tribe.SettlementPosition);

            if (home != human.Position)
            {
                human.SetMoveTarget(home, HumanState.Moving);
            }
        }

        private static string DirectionName(Vector2Int from, Vector2Int to)
        {
            Vector2 d = to - from;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            string[] names = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };
            return names[Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8] + "쪽";
        }

        // ---------- 징조 따라가기 (2026-10-21) ----------
        // 플레이어는 사람을 움직이지 못한다. 사람은 짐승의 움직임이 그 종답지 않을 때 그것을 "알아채고"(SignPerception),
        // 따라갈지는 자기 점수로 정한다(배고픔·꿈·부족의 믿음). 따라가다 사냥감을 보면 스스로 사냥에 나선다 —
        // 그게 "플레이어가 이끈 사냥"이다(GameConcept.md 4.3). 사람은 짐승에 플레이어가 빙의했는지(IsPossessed)를 읽지 않는다.
        // 예외: 플레이어가 빙의한 짐승을 사냥하지 않는 것(IsSign)과 "플레이어가 이끈 사냥"의 기록(LastFollowedSignTime)은 게임 규칙·판정이라 그대로 읽는다.

        /// <summary>이 사람이 이 종의 신호를 쌓는 배율 — 굶주림, 믿음을 나눈 사람, 그 종에 맞는 믿음 내용 (SignPerception.md 5.3).</summary>
        private float GetSignPerceptionMultiplier(Human human, AnimalSpecies species)
        {
            float multiplier = 1f;

            if (IsTribeStarving(human))
            {
                multiplier *= behaviorConfig.SignStarvingMultiplier;
            }

            if (behaviorScale != null)
            {
                multiplier *= behaviorScale.GetSignAttention(human, behaviorConfig) * behaviorScale.GetAnimalRegard(human, species);
            }

            return multiplier;
        }

        /// <summary>지각 사건 하나를 Clue로 내보낸다(N10) — 무엇을 봤는지만 담고 의미는 붙이지 않는다.</summary>
        private void HandleSignCueEvent(Human human, Animal animal, SignCue cue, float strength)
        {
            if (simulationManager == null)
            {
                return;
            }

            AnimalSpecies species = animalManager.GetSpecies(animal);
            string name = species != null ? species.DisplayName : "짐승";

            simulationManager.Outcomes.RecordClue(human.Id, new Clue
            {
                Kind = ClueKind.Animal,
                RefId = name,
                Name = name,
                Salience = behaviorConfig.SignClueSalience * strength,
                Day = simulationManager.CurrentDay,
                Time = Time.time,
            });
        }

        /// <summary>사람이 장소를 처음 본 일을 Clue로 내보낸다(N10·N2).</summary>
        private void HandlePlaceSeen(Human human, Landmark landmark)
        {
            if (simulationManager == null)
            {
                return;
            }

            simulationManager.Outcomes.RecordClue(human.Id, new Clue
            {
                Kind = ClueKind.Place,
                RefId = "place:" + landmark.Id,
                Name = landmark.Name,
                Salience = worldGenerator.LandmarkConfig.ClueSalience,
                Day = simulationManager.CurrentDay,
                Time = Time.time,
            });
        }

        private void HandleSignNoticed(Human human, Animal animal, SignCue cue)
        {
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} noticed animal {animal.Id} ({cue}).");
            SignNoticed?.Invoke(human, animal, cue);
        }

        /// <summary>특이 개체(영묘한 짐승)는 부족이 굶주릴 때만 쫓는다 — 평소에는 건드리지 않는다.</summary>
        private bool SparesSacred(Animal animal, Human human)
        {
            return animal.IsSacred && !IsTribeStarving(human);
        }

        /// <summary>2층의 규범이 이 짐승을 잡지 못하게 하는가(행동 가중치 슬롯이 이 대상에 음의 무한대를 돌려줌). 슬롯이 비면 늘 false.</summary>
        private bool IsForbiddenTarget(Human human, Animal animal)
        {
            return float.IsNegativeInfinity(GetBehaviorModifierWeight(human, JobType.Hunt, animal.Id));
        }

        /// <summary>징조인 짐승 — 플레이어가 지금 빙의하고 있거나 빙의가 끝난 지 SignSparedSeconds가 안 됐다. 사냥하지 않는다.</summary>
        private bool IsSign(Animal animal)
        {
            return animal.IsPossessed
                || (behaviorConfig != null && Time.time - animal.LastPossessedTime < behaviorConfig.SignSparedSeconds);
        }

        /// <summary>
        /// 이 사람이 알아챈 길잡이 짐승(AnimalSpecies.LeadsPeople — 지금은 새) — 이상함 값이 알아챔 임계값 이상인 것 가운데 가장 큰 것. 없으면 null.
        /// 2026-10-21 사용자 결정: 사슴이 아니라 새가 사슴이 있는 곳을 알려준다 — 플레이어가 빙의한 사슴은 따라가지 않는다(무리만 뒤따른다).
        /// </summary>
        private Animal FindNoticedSign(Human human)
        {
            if (animalManager == null || behaviorConfig == null
                || !signPerception.TryGetStrongest(human.Id, out int animalId, out float value)
                || value < behaviorConfig.SignNoticeThreshold)
            {
                return null;
            }

            Animal animal = animalManager.GetAnimal(animalId);
            return animal != null && animal.IsAlive ? animal : null;
        }

        /// <summary>징조를 따라갈 점수 = 기본 + 굶주림·꿈 보정, 그 짐승에 맞는 믿음 내용("사슴이 굶주린 사람을 이끈다")이 있으면 배율.</summary>
        private float GetFollowSignScore(Human human, Animal sign, bool starving)
        {
            float score = behaviorConfig.FollowSignBaseScore + GetScoreModifier(human, JobType.FollowSign, starving);
            AnimalSpecies species = animalManager.GetSpecies(sign);

            if (behaviorScale != null && species != null && score > 0f)
            {
                score *= behaviorScale.GetAnimalRegard(human, species);
            }

            return score;
        }

        private bool TryAssignFollowSign(Human human, Animal sign)
        {
            if (sign == null)
            {
                return false;
            }

            Job job = jobManager.CreateJob(JobType.FollowSign, sign.Tile, 1);
            job.TargetAnimalId = sign.Id;
            job.TryReserve(human.Id);
            human.AssignJob(job.Id);
            human.SetMoveTarget(sign.Tile, HumanState.Moving);
            human.LastFollowedSignTime = Time.time;
            human.LastSignAnimalId = sign.Id;
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} noticed the possessed animal {sign.Id} and follows it.");
            FollowStarted?.Invoke(human, sign);
            return true;
        }

        /// <summary>
        /// 다른 일을 하던 사람도 징조를 보면 고민한다 — 지금 하는 일의 점수보다 따라가는 점수가 높으면 일을 내려놓는다.
        /// 사냥·따라가기 중에는 고민하지 않고, 한 번 고민하면 SignReconsiderSeconds 동안은 다시 묻지 않는다.
        /// </summary>
        private bool TryInterruptForSign(Human human)
        {
            Job job = jobManager.GetJob(human.CurrentJobId);

            if (job == null || job.Type == JobType.Hunt || job.Type == JobType.FollowSign || behaviorConfig == null)
            {
                return false;
            }

            if (nextSignConsiderTime.TryGetValue(human.Id, out float next) && Time.time < next)
            {
                return false;
            }

            Animal sign = FindNoticedSign(human);

            if (sign == null)
            {
                return false;
            }

            nextSignConsiderTime[human.Id] = Time.time + behaviorConfig.SignReconsiderSeconds;
            bool starving = IsTribeStarving(human);
            int priority = workPriorityManager.GetPriority(job.Type);
            float currentScore = priority > WorkPriorityManager.PriorityOff
                ? WorkPriorityManager.PriorityMax + 1 - priority + GetScoreModifier(human, job.Type, starving)
                : 0f;

            if (GetFollowSignScore(human, sign, starving) <= currentScore)
            {
                return false; // 알아챘지만 하던 일을 계속한다
            }

            CancelJob(human, job);
            return TryAssignFollowSign(human, sign);
        }

        /// <summary>하던 일을 내려놓는다 — 자원 칸의 예약도 풀어서 다른 사람이 쓸 수 있게.</summary>
        /// <summary>정착지 옆 빈 칸으로 쉬러 간다. 정착지가 없으면 그 자리에서 쉰다. Job을 만들지 않는다 — Human.Resting과 상태만.</summary>
        private bool StartRest(Human human, bool exhausted)
        {
            Vector2Int home = GetForageOrigin(human);
            int radius = survivalConfig.RestSpotRadius;
            Vector2Int spot = human.Position;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector2Int candidate = home + new Vector2Int(UnityEngine.Random.Range(-radius, radius + 1), UnityEngine.Random.Range(-radius, radius + 1));

                if (worldGenerator.IsWalkable(candidate))
                {
                    spot = candidate;
                    break;
                }
            }

            human.Resting = true;

            if (spot != human.Position)
            {
                human.SetMoveTarget(spot, HumanState.Moving);
            }
            else
            {
                human.State = HumanState.Resting;
            }

            RestStarted?.Invoke(human, exhausted);
            return true;
        }

        private void ProcessRest(Human human)
        {
            if (human.HasMoveTarget)
            {
                return; // 쉴 곳으로 걸어가는 중
            }

            human.State = HumanState.Resting;
            human.Fatigue = Mathf.Max(0f, human.Fatigue - survivalConfig.RestRecoveryPerTick);

            if (human.Fatigue <= survivalConfig.RestEndFatigue)
            {
                human.Resting = false;
                human.State = HumanState.Idle;
            }
        }

        private void CancelJob(Human human, Job job)
        {
            if (worldGenerator != null && worldGenerator.TryGetTileData(job.TargetTile, out TileData tile))
            {
                tile.ClearReservation(job.Id);
            }

            job.Cancel();
            human.ClearJob();
            human.ClearMoveTarget();
        }

        /// <summary>
        /// 징조를 따라간다: 짐승 쪽으로 걷되 FollowKeepDistance까지만 다가가고, 주변에 다른 사냥감이 보이면 그쪽을 사냥한다.
        /// 그 짐승의 이상함 값이 의심 임계값 아래로 떨어지면(보통 짐승처럼 움직이면 — 빙의가 끝난 새는 따라오는 사람에게서 달아난다) 그만둔다.
        /// </summary>
        private void ProcessFollowSign(Human human, Job job)
        {
            Animal sign = animalManager != null ? animalManager.GetAnimal(job.TargetAnimalId) : null;
            job.ChaseTicks++;

            bool lostInterest = sign == null || !sign.IsAlive
                || signPerception.Get(human.Id, sign.Id) < behaviorConfig.SignSuspectThreshold;

            if (lostInterest || job.ChaseTicks > behaviorConfig.FollowMaxTicks)
            {
                CancelJob(human, job);
                return;
            }

            if (sign.IsPossessed)
            {
                human.LastFollowedSignTime = Time.time;
            }

            Animal prey = FindPreyNear(human.Position, behaviorConfig.FollowPreyDetectRadius, human);

            if (prey != null)
            {
                CancelJob(human, job);
                Job hunt = jobManager.CreateJob(JobType.Hunt, prey.Tile, 1);
                hunt.TargetAnimalId = prey.Id;
                hunt.TryReserve(human.Id);
                human.AssignJob(hunt.Id);
                human.SetMoveTarget(prey.Tile, HumanState.Moving);
                Debug.Log($"[JobAssignmentSystem] Human {human.Id} followed the sign {sign.Id} and spotted prey {prey.Id}.");
                SignLedToPrey?.Invoke(human, sign, prey);
                return;
            }

            Vector2Int signTile = sign.Tile;
            // 직선 거리 — SignPerception의 다가옴(도주 거리)과 같은 잣대여야 멈춘 자리에서 신호가 이어지거나 끊긴다
            float distance = (sign.Position - (Vector2)human.Position).magnitude;

            if (distance <= behaviorConfig.FollowKeepDistance)
            {
                if (human.HasMoveTarget)
                {
                    human.ClearMoveTarget();
                }

                return;
            }

            job.TargetTile = signTile;

            if (!human.HasMoveTarget || human.MoveTarget != signTile)
            {
                human.SetMoveTarget(signTile, HumanState.Moving);
            }
        }

        /// <summary>이 위치 주변 반경 안에서 가장 가까운 사냥감(플레이어가 빙의한 짐승 제외).</summary>
        private Animal FindPreyNear(Vector2Int center, int radius, Human human)
        {
            Animal best = null;
            int bestDistance = int.MaxValue;
            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];
                AnimalSpecies species = animalManager.GetSpecies(animal);

                if (!animal.IsAlive || IsSign(animal) || species == null || !species.Huntable || SparesSacred(animal, human) || IsForbiddenTarget(human, animal))
                {
                    continue;
                }

                Vector2Int tile = animal.Tile;

                if ((tile - center).sqrMagnitude > radius * radius)
                {
                    continue;
                }

                if (worldGenerator != null && !worldGenerator.CanWalkBetween(human.Position, tile))
                {
                    continue; // 걸어서 닿을 수 없는 짐승(강 건너편)
                }

                int distance = Mathf.Abs(tile.x - human.Position.x) + Mathf.Abs(tile.y - human.Position.y);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = animal;
                }
            }

            return best;
        }

        private void CompleteHunt(Human human, Job job, Animal animal)
        {
            AnimalSpecies species = animalManager.GetSpecies(animal);
            int meat = species != null ? species.Meat : 0;

            if (blessingConfig != null)
            {
                meat = Mathf.RoundToInt(meat * blessingConfig.GetMeatMultiplier(human)); // 사냥 솜씨의 가호
            }
            animalManager.Kill(animal);

            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            tribe?.AddMeat(meat);
            TotalFoodGathered += meat;
            job.ProducedFood = meat;
            job.AddWork(job.WorkRequired);

            human.ClearJob();
            human.ClearMoveTarget();
            EndForay(human); // 사냥패는 한 마리를 잡으면 돌아간다
            Debug.Log($"[JobAssignmentSystem] Human {human.Id} hunted animal {animal.Id} (+{meat} food).");
            HuntSucceeded?.Invoke(human, animal, meat);
            RecordHuntOutcome(human, animal, true, meat);
        }

        // ---------- 1층 사건 기록 (3계층 N11) ----------

        /// <summary>
        /// 사냥 성공·실패를 Outcome으로 남긴다 — 의미는 붙이지 않는다(누가 겪었고 누가 봤고 얼마나 중요했나만).
        /// 직전에 본 것(Clue)은 지각(N10)이 발행하게 되면 채운다. 지금은 비어 있다.
        /// </summary>
        private void RecordHuntOutcome(Human hunter, Animal animal, bool good, int meat)
        {
            if (simulationManager == null || behaviorConfig == null)
            {
                return;
            }

            AnimalSpecies species = animalManager != null ? animalManager.GetSpecies(animal) : null;
            string animalName = species != null ? species.DisplayName : "짐승";
            int day = simulationManager.CurrentDay;
            bool starving = IsTribeStarving(hunter);

            Outcome outcome = new Outcome
            {
                Domain = OutcomeDomain.Food,
                Good = good,
                Stakes = behaviorConfig.GetHuntStakes(starving),
                TribeId = hunter.TribeId,
                DivineInvolved = IsDivineInvolvedInHunt(hunter, animal),
                Summary = good
                    ? $"{day}일째, {KoreanText.IGa(hunter.Name)} {animalName} 사냥에 성공했다(고기 +{meat})."
                    : $"{day}일째, {KoreanText.IGa(hunter.Name)} {animalName} 사냥에 실패했다.",
            };
            outcome.Involved.Add(hunter.Id);
            simulationManager.RecordOutcome(outcome, animal.Tile);
        }

        /// <summary>
        /// 채집·수확을 Outcome으로 남긴다. 빈손이면 나쁨이다.
        /// 사냥과 마찬가지로 꿈을 꾸는 중이면 개입 관여로 표시한다.
        /// </summary>
        private void RecordGatherOutcome(Human human, Vector2Int at, int amount, string resourceName)
        {
            if (simulationManager == null || behaviorConfig == null || !human.HasTribe)
            {
                return;
            }

            int day = simulationManager.CurrentDay;

            Outcome outcome = new Outcome
            {
                Domain = OutcomeDomain.Food,
                Good = amount > 0,
                Stakes = behaviorConfig.GetGatherStakes(IsTribeStarving(human)),
                TribeId = human.TribeId,
                DivineInvolved = human.ActiveDream != DreamEmotion.None,
                Summary = amount > 0
                    ? $"{day}일째, {KoreanText.IGa(human.Name)} {KoreanText.EulReul(resourceName)} 거뒀다(+{amount})."
                    : $"{day}일째, {KoreanText.IGa(human.Name)} {KoreanText.EulReul(resourceName)} 찾으러 갔지만 빈손이었다.",
            };
            outcome.Involved.Add(human.Id);
            simulationManager.RecordOutcome(outcome, at);
        }

        /// <summary>
        /// 빙의 동물·꿈이 이 사냥에 관여했는가 — 2층에 넘기는 표시일 뿐 1층 판단에는 쓰지 않는다.
        /// ⚠ 임시: 3계층 문서는 이 표시를 3층이 남기는 것으로 둔다(D2·D10). 그 경로가 생기면 여기서 판정하지 않고 3층 표시를 읽는다.
        /// </summary>
        private bool IsDivineInvolvedInHunt(Human hunter, Animal animal)
        {
            float window = behaviorConfig.SignSparedSeconds;

            if (hunter.ActiveDream != DreamEmotion.None || animal.WasPossessedWithin(window))
            {
                return true;
            }

            if (animalManager != null && animalManager.WasHerdPossessedWithin(animal.HerdId, window))
            {
                return true;
            }

            return SimulationIds.IsAssigned(hunter.LastSignAnimalId) && Time.time - hunter.LastFollowedSignTime <= window;
        }
    }
}
