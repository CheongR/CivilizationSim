using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 알아차림 — 사람들이 플레이어를 느끼기 시작하는 순간 (GameConcept.md 4.6~4.7, M0 확정 사항 8번 "결과 기반").
    ///
    /// **개입의 횟수는 세지 않는다.** 개입 뒤에 좋은 결과가 생겼을 때만 그 사람에게 "이상한 경험"이 쌓인다:
    /// - 플레이어가 빙의했던 무리를 사냥함 → 사냥한 사람 + 목격자: "사슴이 우리를 이끄는 것 같았다"
    /// - 용기의 꿈을 꾼 사람이 사냥에 성공함 → "꿈에서 본 그대로였다"
    /// - 꿈을 꾼 사람이 굶주린 부족을 위해 먹을 것을 구함(꿈 하나당 한 번)
    /// 이상한 경험이 임계값을 넘으면 그 사람은 플레이어를 알아차린다(<see cref="HumanNoticedGod"/>) — 그 순간 BeliefSystem이
    /// 그 일을 부족이 함께 믿는 문장(믿음 내용)으로 만든다(2026-10-21 v2.3: M0의 끝은 "첫 신도"가 아니라 "첫 믿음").
    /// 이미 믿음을 나눈 사람(Human.Belief > 0)이 같은 일을 겪으면 공유 깊이가 깊어진다.
    ///
    /// 특이 개체(영묘한 짐승 — 흰 사슴·금빛 새·은빛 늑대):
    /// - 사람이 처음 마주치면 작은 이상한 경험을 얻는다(플레이어가 개입하지 않아도 생기는 믿음의 씨앗, Clue도 남김). 이것만으로는 알아차리지 않는다.
    /// - 플레이어가 특이 개체에 깃들어 이끈 사냥이면 이상한 경험이 GodConfig.SacredLedMultiplier배.
    /// - 사람이 특이 개체를 사냥하면(굶주릴 때만 쫓는다) 흉조로 여겨 그 부족의 믿음이 준다.
    ///
    /// 해석은 지금은 고정 문장이다 — 신탁의 상징 해석 테이블(M1)이 생기면 그쪽으로 옮긴다.
    /// </summary>
    public class AwarenessSystem : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private DreamSystem dreamSystem;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private BehaviorConfig behaviorConfig;

        // 꿈 하나당 "먹을 것을 구했다" 보상은 한 번만 — 새 꿈을 꾸면 다시 받을 수 있다.
        private readonly HashSet<int> dreamFoodRewarded = new HashSet<int>();
        // 특이 개체를 이미 마주친 (사람, 짐승) — 한 사람이 한 개체에 한 번만 이상하게 여긴다
        private readonly HashSet<long> sacredSeen = new HashSet<long>();
        private float sacredCheckTimer;

        /// <summary>누군가 처음으로 플레이어를 알아차림(사람, 계기 문장). UI 연출·시련 판정이 쓴다.</summary>
        public event Action<Human, string> HumanNoticedGod;
        /// <summary>이상한 경험이 쌓임(사람, 계기 문장). UI 알림용.</summary>
        public event Action<Human, string> StrangeExperienceGained;
        /// <summary>
        /// 플레이어의 개입이 좋은 결과를 냄(사람, 계기 문장, 개입 종류, 이 일로 그 사람이 처음 알아차렸는가).
        /// BeliefSystem이 믿음 내용을 낳거나(알아차린 순간) 확인하는 데 쓴다.
        /// </summary>
        /// 마지막 BeliefTag는 그 개입의 태그(새가 이끈 사냥 = 새, 꿈 = 꿈) — 어떤 믿음 내용이 생길지 고르는 데 쓴다.
        public event Action<Human, string, DivineInterventionType, bool, BeliefTag> ExperienceGained;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            dreamSystem = dreamSystem != null ? dreamSystem : FindAnyObjectByType<DreamSystem>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded += HandleHuntSucceeded;
                jobAssignmentSystem.ResourceHarvested += HandleResourceHarvested;
                jobAssignmentSystem.Talked += HandleTalked;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived += HandleDreamReceived;
            }
        }

        private void OnDisable()
        {
            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded -= HandleHuntSucceeded;
                jobAssignmentSystem.ResourceHarvested -= HandleResourceHarvested;
                jobAssignmentSystem.Talked -= HandleTalked;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived -= HandleDreamReceived;
            }
        }

        private GodConfig Config => godManager != null ? godManager.Config : null;
        private int Day => simulationManager != null ? simulationManager.CurrentDay : 0;

        private void HandleDreamReceived(Human human)
        {
            dreamFoodRewarded.Remove(human.Id);
        }

        // 특이 개체를 처음 마주친 사람을 0.5초마다 찾는다(게임 시간 — 멈추면 멈춘다)
        private void Update()
        {
            sacredCheckTimer -= Time.deltaTime;

            if (sacredCheckTimer > 0f || Config == null || animalManager == null || humanManager == null)
            {
                return;
            }

            sacredCheckTimer = 0.5f;
            CheckSacredSightings();
        }

        private void CheckSacredSightings()
        {
            int radius = Config.SacredSightRadius;
            IReadOnlyList<Animal> animals = animalManager.Animals;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int a = 0; a < animals.Count; a++)
            {
                Animal animal = animals[a];

                if (!animal.IsAlive || !animal.IsSacred)
                {
                    continue;
                }

                for (int h = 0; h < humans.Count; h++)
                {
                    Human human = humans[h];

                    if (!human.IsAlive || !human.HasTribe || Vector2.Distance(human.Position, animal.Position) > radius)
                    {
                        continue;
                    }

                    long key = (long)human.Id * 1000000L + animal.Id;

                    if (!sacredSeen.Add(key))
                    {
                        continue;
                    }

                    string name = animalManager.GetDisplayName(animal);
                    AnimalSpecies species = animalManager.GetSpecies(animal);

                    if (!human.KnownSacredAnimals.Contains(animal.Id))
                    {
                        human.KnownSacredAnimals.Add(animal.Id); // 본 사람은 그 짐승을 안다 — 밤 모임 이야기로 퍼진다
                    }

                    simulationManager?.Outcomes.RecordClue(human.Id, new Clue
                    {
                        Kind = ClueKind.Animal,
                        RefId = "sacred:" + animal.Id,
                        Name = name,
                        Salience = 1f,
                        Day = Day,
                        Time = Time.time,
                    });
                    AddExperience(human, Config.ExperienceSacredSight, $"{KoreanText.EulReul(name)} 보았다. 여느 짐승과 달랐다",
                        DivineInterventionType.None, animal.Id, species != null ? species.BeliefTags : BeliefTag.Animal);
                }
            }
        }

        /// <summary>
        /// 소문 — 밤 모임에서 두 사람이 이야기하면 서로 아는 특이 개체를 전한다(본 사람 → 들은 사람 → 또 다른 사람).
        /// 그 부족에서 처음으로 이야기가 퍼진 순간만 기록한다(사람마다 쓰면 기록창이 넘친다). 들은 것만으로는 이상한 경험이 생기지 않는다.
        /// </summary>
        private void HandleTalked(Human a, Human b)
        {
            if (animalManager == null)
            {
                return;
            }

            ShareRumors(a, b);
            ShareRumors(b, a);
        }

        private void ShareRumors(Human speaker, Human listener)
        {
            for (int i = 0; i < speaker.KnownSacredAnimals.Count; i++)
            {
                int id = speaker.KnownSacredAnimals[i];

                if (listener.KnownSacredAnimals.Contains(id))
                {
                    continue;
                }

                bool firstInTribe = CountKnowers(listener.TribeId, id) <= 1; // 아직 말한 사람만 안다
                listener.KnownSacredAnimals.Add(id);

                if (firstInTribe)
                {
                    Animal animal = animalManager.GetAnimal(id);
                    string name = animal != null ? animalManager.GetDisplayName(animal) : "영묘한 짐승";
                    Tribe tribe = tribeManager != null ? tribeManager.GetTribe(listener.TribeId) : null;
                    simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Generic,
                        $"모닥불 곁에서 {KoreanText.IGa(speaker.Name)} {name} 이야기를 꺼냈다. {(tribe != null ? tribe.Name : "부족")} 사람들 사이에 소문이 돌기 시작했다.",
                        tribeId: listener.TribeId, humanId: speaker.Id, interventionTargetId: id));
                }
            }
        }

        private int CountKnowers(int tribeId, int animalId)
        {
            int count = 0;
            IReadOnlyList<Human> humans = humanManager != null ? humanManager.Humans : null;

            if (humans == null)
            {
                return 0;
            }

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribeId && humans[i].KnownSacredAnimals.Contains(animalId))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>이 사냥을 이끈 것이 특이 개체인가 — 길잡이가 특이 개체이거나, 빙의했던 특이 개체의 무리를 잡았다.</summary>
        private bool LedBySacred(Animal guide, Animal prey)
        {
            if (guide != null && guide.IsSacred)
            {
                return true;
            }

            if (animalManager == null || prey == null)
            {
                return false;
            }

            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal member = animals[i];

                if (member.IsSacred && member.HerdId == prey.HerdId
                    && (member.IsPossessed || member.WasPossessedWithin(Config.PossessionAttributionSeconds)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>사람이 특이 개체를 잡았다 — 흉조. 그 부족의 믿음(자원)이 준다.</summary>
        private void HandleSacredKilled(Human hunter, Animal animal)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetTribe(hunter.TribeId) : null;

            if (tribe == null)
            {
                return;
            }

            int loss;

            if (tribe.IsPlayerControlled && godManager != null)
            {
                loss = Mathf.Min(godManager.Belief, Config.SacredKillBeliefLoss);
                godManager.TrySpend(loss);
            }
            else
            {
                loss = Mathf.Min(Mathf.FloorToInt(tribe.BeliefPool), Config.SacredKillBeliefLoss);
                tribe.BeliefPool = Mathf.Max(0f, tribe.BeliefPool - loss);
            }

            string name = animalManager.GetDisplayName(animal);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefBetrayed,
                $"{KoreanText.IGa(hunter.Name)} {KoreanText.EulReul(name)} 잡았다. 사람들은 불길한 기분에 말이 없었다. 믿음 -{loss}.",
                tribeId: tribe.Id, humanId: hunter.Id, interpretation: "흉조",
                changes: new[] { new SimulationEventChange("Belief", -loss) }));
        }

        /// <summary>
        /// 이 사냥이 플레이어의 개입 덕분인가 — 징조를 따라가 찾은 사냥감·빙의했던 무리(Possession)가 먼저, 다음이 용기의 꿈(Dream, 대상 = 사냥꾼).
        /// 알아차림과 집단 내 신뢰도(LeadershipSystem)가 같은 판정을 쓰도록 여기 하나에 둔다.
        /// </summary>
        public DivineInterventionType ClassifyHunt(Human hunter, Animal animal, out int targetId)
        {
            if (Config == null)
            {
                targetId = SimulationIds.None;
                return DivineInterventionType.None;
            }

            // 1) 플레이어가 빙의한 짐승을 따라가다 찾은 사냥감 (2026-10-21 — 이게 "플레이어가 이끈 사냥"의 본래 모습, 대상 = 이끈 짐승)
            if (Time.time - hunter.LastFollowedSignTime <= Config.PossessionAttributionSeconds && SimulationIds.IsAssigned(hunter.LastSignAnimalId))
            {
                targetId = hunter.LastSignAnimalId;
                return DivineInterventionType.Possession;
            }

            // 2) 플레이어가 이끌고 온 무리(빙의한 짐승의 무리)를 마을 근처에서 사냥
            bool ledHerd = animal.WasPossessedWithin(Config.PossessionAttributionSeconds)
                || (animalManager != null && animalManager.WasHerdPossessedWithin(animal.HerdId, Config.PossessionAttributionSeconds));

            if (ledHerd)
            {
                targetId = animal.Id;
                return DivineInterventionType.Possession;
            }

            if (hunter.ActiveDream == DreamEmotion.Courage)
            {
                targetId = hunter.Id;
                return DivineInterventionType.Dream;
            }

            // 3) 가호를 입은 사냥꾼 (2026-10-28) — 기록용. 성공 판정·믿음은 BlessingSystem이 따로 본다.
            if (hunter.ActiveBlessing == BlessingKind.Valor || hunter.ActiveBlessing == BlessingKind.Hunting)
            {
                targetId = hunter.Id;
                return DivineInterventionType.Blessing;
            }

            targetId = SimulationIds.None;
            return DivineInterventionType.None;
        }

        private void HandleHuntSucceeded(Human hunter, Animal animal, int meat)
        {
            AnimalSpecies species = animalManager != null ? animalManager.GetSpecies(animal) : null;
            string animalName = animalManager != null ? animalManager.GetDisplayName(animal) : "짐승";

            // 사냥 기록 자체에도 플레이어의 개입을 남긴다 — 연대기가 "플레이어가 이끈 사냥"을 사냥 사건에서 바로 읽을 수 있게.
            DivineInterventionType intervention = ClassifyHunt(hunter, animal, out int interventionTargetId);
            bool ledByGod = intervention == DivineInterventionType.Possession;
            bool courageDream = hunter.ActiveDream == DreamEmotion.Courage;

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Hunt,
                $"{KoreanText.IGa(hunter.Name)} {KoreanText.EulReul(animalName)} 잡았다. 식량 +{meat}.",
                tribeId: hunter.TribeId, humanId: hunter.Id,
                intervention: intervention, interventionTargetId: interventionTargetId,
                changes: new[] { new SimulationEventChange("Food", meat) }));

            if (Config == null)
            {
                return;
            }

            if (animal.IsSacred)
            {
                HandleSacredKilled(hunter, animal);
            }

            if (ledByGod)
            {
                // 이끈 짐승 — 길잡이(새)를 따라가 찾은 사냥이면 그 길잡이, 플레이어가 몰고 온 무리면 잡힌 짐승의 무리.
                Animal guide = animalManager != null ? animalManager.GetAnimal(interventionTargetId) : null;
                AnimalSpecies guideSpecies = guide != null ? animalManager.GetSpecies(guide) : species;
                string guideName = guide != null ? animalManager.GetDisplayName(guide) : animalName;
                BeliefTag tags = guideSpecies != null ? guideSpecies.BeliefTags : BeliefTag.Animal;
                string reason = guide != null && guide != animal
                    ? $"{KoreanText.IGa(guideName)} 사냥감 있는 곳으로 우리를 이끄는 것 같았다"
                    : $"{KoreanText.IGa(animalName)} 우리를 찾아온 것 같았다";
                // 특이 개체가 이끈 사냥이면 더 크게 느낀다 — 영묘한 짐승에 무언가 깃든 것 같았다
                bool sacred = LedBySacred(guide, animal);
                int amount = sacred ? Mathf.RoundToInt(Config.ExperienceLedHunt * Config.SacredLedMultiplier) : Config.ExperienceLedHunt;

                if (sacred)
                {
                    reason += ". 그 짐승에게 무언가 깃들어 있었다";
                }

                ForEachWitness(animal.Tile, hunter, witness =>
                    AddExperience(witness, amount, reason, DivineInterventionType.Possession, interventionTargetId, tags));
            }

            if (courageDream)
            {
                AddExperience(hunter, Config.ExperienceDreamHunt, "꿈에서 본 그대로, 멀리 달려가 사냥에 성공했다",
                    DivineInterventionType.Dream, hunter.Id, BeliefTag.Dream);
            }
        }

        private void HandleResourceHarvested(Human human, JobType type, int amount)
        {
            if (Config == null || amount <= 0 || human.ActiveDream == DreamEmotion.None || dreamFoodRewarded.Contains(human.Id))
            {
                return;
            }

            if ((type != JobType.GatherFood && type != JobType.Farm) || !IsTribeStarving(human))
            {
                return;
            }

            dreamFoodRewarded.Add(human.Id);
            AddExperience(human, Config.ExperienceDreamFood, "꿈을 꾼 뒤 굶주린 사람들을 위해 먹을 것을 찾았다",
                DivineInterventionType.Dream, human.Id, BeliefTag.Dream);
        }

        /// <summary>사냥한 사람 + 그 근처(WitnessRadius)에 있던 같은 부족 사람 모두.</summary>
        private void ForEachWitness(Vector2Int place, Human hunter, Action<Human> action)
        {
            action(hunter);

            if (humanManager == null)
            {
                return;
            }

            int radius = Config.WitnessRadius;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human == hunter || !human.IsAlive || human.TribeId != hunter.TribeId)
                {
                    continue;
                }

                if (Mathf.Abs(human.Position.x - place.x) + Mathf.Abs(human.Position.y - place.y) <= radius)
                {
                    action(human);
                }
            }
        }

        private void AddExperience(Human human, int amount, string reason, DivineInterventionType intervention, int targetId, BeliefTag tags)
        {
            if (amount <= 0)
            {
                return;
            }

            if (human.IsBeliever)
            {
                // 이미 믿는 사람: 믿음이 깊어진다(결과로 얻는 믿음, 4.6)
                human.ChangeBelief(Mathf.Max(1, amount / 2));
                simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.StrangeExperience,
                    $"{KoreanText.EunNeun(human.Name)} 다시 느꼈다 — {reason}. 믿음 {human.Belief}.",
                    tribeId: human.TribeId, humanId: human.Id, intervention: intervention, interventionTargetId: targetId,
                    interpretation: reason));
                StrangeExperienceGained?.Invoke(human, reason);
                ExperienceGained?.Invoke(human, reason, intervention, false, tags);
                return;
            }

            human.AddStrangeExperience(amount);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.StrangeExperience,
                $"{KoreanText.EunNeun(human.Name)} 이상한 일을 겪었다 — {reason}.",
                tribeId: human.TribeId, humanId: human.Id, intervention: intervention, interventionTargetId: targetId,
                interpretation: reason));

            if (human.StrangeExperience < Config.AwarenessThreshold)
            {
                StrangeExperienceGained?.Invoke(human, reason);
                ExperienceGained?.Invoke(human, reason, intervention, false, tags);
                return;
            }

            human.ChangeBelief(Config.InitialBelief);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Noticed,
                $"{KoreanText.EunNeun(human.Name)} 하늘을 올려다보았다. 무언가가 있다.",
                tribeId: human.TribeId, humanId: human.Id, intervention: intervention, interventionTargetId: targetId,
                interpretation: reason,
                changes: new[] { new SimulationEventChange("Belief", human.Belief) }));
            HumanNoticedGod?.Invoke(human, reason);
            ExperienceGained?.Invoke(human, reason, intervention, true, tags);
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
    }
}
