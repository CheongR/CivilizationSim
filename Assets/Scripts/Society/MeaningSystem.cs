using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족이 어떤 대상에 돌린 공(또는 탓) 하나 (2B, S2). 플레이어가 개입하지 않아도 생기는 믿음의 씨앗이다.
    /// 문화 요소라 출처(어떤 종류의 일에서 생겼는가)와 부모 ID를 남긴다.
    /// </summary>
    [Serializable]
    public class Attribution
    {
        public int Id;
        /// <summary>이 생각이 갈라져 나온 생각의 ID. 처음 생긴 것이면 없음.</summary>
        public int ParentId = SimulationIds.None;
        public ClueKind Kind;
        public string RefId;
        public string Name;
        /// <summary>쌓인 공(양수) 또는 탓(음수).</summary>
        public float Credit;
        public int Count;
        public int FirstDay;
        public int LastDay;
        /// <summary>처음 공이 돌아간 일의 영역(먹을 것·몸·안전).</summary>
        public OutcomeDomain SourceDomain;
        /// <summary>부족이 이것을 입에 올리기 시작했는가(기록창에 한 번 적힌다).</summary>
        public bool Formed;
        public int FormedDay;
    }

    /// <summary>의미 슬롯의 답이 어디서 왔는가 (S8): 이미 있는 믿음 / 터 둘레의 땅 / 믿음이 없어도 늘 있는 답.</summary>
    public enum AnswerOrigin
    {
        Belief,
        Environment,
        Practical,
    }

    /// <summary>죽은 이를 두는 방식 — 장례 슬롯의 답이 굳으면 부족에 남는 값.</summary>
    public enum FuneralKind
    {
        NearHome,
        Water,
        High,
        Trees,
        Place,
    }

    /// <summary>의미 슬롯의 후보 답 하나 (S8).</summary>
    [Serializable]
    public class SlotAnswer
    {
        public string Id;
        public string Label;
        public AnswerOrigin Origin;
        /// <summary>이 답을 떠받치는 생각(Attribution)의 ID. 없으면 None.</summary>
        public int BeliefId = SimulationIds.None;
        /// <summary>사람들이 기우는 정도.</summary>
        public float Support;
        public FuneralKind Funeral;
        /// <summary>답이 가리키는 눈에 띄는 장소(Place일 때).</summary>
        public int LandmarkId = SimulationIds.None;
    }

    /// <summary>
    /// 의미 슬롯 (S8): 큰 일이 던지는 물음 하나와 후보 답들. 시한 동안 답의 지지도가 오르내리다 하나로 굳는다.
    /// 지금은 사건형 한 가지다 — 부족의 첫 죽음이 "죽은 이를 어디에 둘 것인가"를 연다.
    /// </summary>
    [Serializable]
    public class MeaningSlot
    {
        public int Id;
        /// <summary>이 물음을 연 일("death:사람 id").</summary>
        public string SourceId;
        public string Question;
        public readonly List<SlotAnswer> Answers = new List<SlotAnswer>();
        public int OpenDay;
        public int CloseDay;
        /// <summary>물음이 열려 있는 동안 죽은 사람(굳은 뒤 한꺼번에 옮긴다).</summary>
        public readonly List<string> WaitingDead = new List<string>();
    }

    /// <summary>
    /// 굳은 관습 하나 (S7 문화 요소). 언제, 어떤 물음에서, 어떤 생각을 부모로 생겼는지 남긴다.
    /// </summary>
    [Serializable]
    public class Custom
    {
        public int Id;
        /// <summary>이 관습을 떠받친 생각(Attribution)의 ID. 땅이나 실용에서 나온 답이면 None.</summary>
        public int ParentId = SimulationIds.None;
        public string SourceId;
        public AnswerOrigin Origin;
        public string Name;
        public FuneralKind Funeral;
        public int LandmarkId = SimulationIds.None;
        public int FormedDay;
        /// <summary>지금 죽은 이를 두는 자리(눈에 띄는 장소로 지도에 선다). 아직 없으면 None.</summary>
        public int GroundLandmarkId = SimulationIds.None;
        public string GroundName;
        /// <summary>그 자리를 잡았을 때의 정착지 자리 — 터를 멀리 옮기면 새 자리를 잡는다.</summary>
        public Vector2Int GroundHome;
        public int DeadCount;
    }

    /// <summary>
    /// 2층의 뜻 붙이기 (2B — 3계층 개발 세부내역 S1~S5·S8). 1층이 내보내는 일(Outcome)과 죽음 신호만 받고, 1층에는 행동 가중치로만 돌려준다.
    /// - S1 기대: 부족마다 먹을 것·몸·안전에 대한 기대(0~1)를 갖고, 일이 일어날 때마다 그 결과 쪽으로 조금 움직인다.
    /// - S2 공 돌리기: 기대와 크게 어긋난 중요한 일이 생기면, 그 직전에 사람들이 본 것(Clue) 가운데 가장 눈에 띈 것에 공(좋은 일)이나
    ///   탓(나쁜 일)을 돌린다. 본 것이 없으면 "까닭을 알 수 없었다"로 남는다.
    /// - S3 함께 본 일: 겪은 사람과 본 사람이 많을수록 더 크게 쌓인다. 쌓인 값이 기준을 넘으면 부족이 그것을 입에 올리기 시작한다(기록창).
    /// - S4 규범: 입에 올린 짐승은 잡지 않고, 좋게 여기는 길잡이 짐승은 더 따르며 꺼리는 길잡이 짐승은 덜 따른다(행동 가중치 슬롯).
    /// - S5 시험: 같은 대상이 다시 본 것으로 들어온 일이 그 생각을 키우거나 줄인다(S2와 같은 경로).
    /// - S8 의미 슬롯: 부족의 첫 죽음이 "죽은 이를 어디에 둘 것인가"를 열고, 시한이 끝나면 지지도가 가장 높은 답이 관습으로 굳는다.
    ///   그 뒤 죽은 이는 그 관습의 자리(지도에 서는 눈에 띄는 장소)로 간다.
    /// 믿음 내용 18종(BeliefContent)과는 따로 둔다 — 그쪽은 정해 둔 목록이고, 여기는 사람들이 본 대상마다 생긴다.
    /// </summary>
    public class MeaningSystem : MonoBehaviour, IBehaviorModifier
    {
        [SerializeField] private MeaningConfig config;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private WorldGenerator worldGenerator;

        private readonly Dictionary<int, float[]> hopes = new Dictionary<int, float[]>();
        private readonly Dictionary<int, List<Attribution>> attributions = new Dictionary<int, List<Attribution>>();
        private readonly Dictionary<int, MeaningSlot> openSlots = new Dictionary<int, MeaningSlot>();
        private readonly Dictionary<int, Custom> funeralCustoms = new Dictionary<int, Custom>();
        private readonly List<int> closing = new List<int>();
        private int nextId;
        private bool subscribed;

        /// <summary>까닭을 찾지 못한 일의 수(확인용).</summary>
        public int UnexplainedCount { get; private set; }
        /// <summary>공이나 탓이 돌아간 횟수(확인용).</summary>
        public int AttributedCount { get; private set; }

        /// <summary>부족이 어떤 대상을 입에 올리기 시작했다(부족, 그 생각).</summary>
        public event Action<Tribe, Attribution> Formed;
        /// <summary>물음이 열렸다(부족, 슬롯).</summary>
        public event Action<Tribe, MeaningSlot> SlotOpened;
        /// <summary>물음의 답이 관습으로 굳었다(부족, 관습).</summary>
        public event Action<Tribe, Custom> CustomFormed;

        private void Awake()
        {
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (simulationManager != null)
            {
                simulationManager.DeathRegistered += HandleDeath;
            }

            jobAssignmentSystem?.AddBehaviorModifier(this);
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (simulationManager != null)
            {
                simulationManager.DeathRegistered -= HandleDeath;
            }

            if (subscribed && simulationManager != null && simulationManager.Outcomes != null)
            {
                simulationManager.Outcomes.OutcomeRecorded -= HandleOutcome;
            }

            jobAssignmentSystem?.RemoveBehaviorModifier(this);
            subscribed = false;
        }

        private void Update()
        {
            // 사건 기록 창구는 SimulationManager가 Awake에서 만든다 — 준비된 뒤에 한 번 건다
            if (!subscribed && simulationManager != null && simulationManager.Outcomes != null)
            {
                simulationManager.Outcomes.OutcomeRecorded += HandleOutcome;
                subscribed = true;
            }
        }

        /// <summary>그 부족의 기대(0~1). 아직 겪은 일이 없으면 처음 값.</summary>
        public float GetHope(int tribeId, OutcomeDomain domain)
        {
            return hopes.TryGetValue(tribeId, out float[] values) ? values[(int)domain] : config != null ? config.StartHope : 0.5f;
        }

        /// <summary>그 부족이 공이나 탓을 돌린 대상들.</summary>
        public IReadOnlyList<Attribution> GetAttributions(int tribeId)
        {
            return attributions.TryGetValue(tribeId, out List<Attribution> list) ? list : (IReadOnlyList<Attribution>)Array.Empty<Attribution>();
        }

        /// <summary>그 부족에 지금 열려 있는 물음. 없으면 null.</summary>
        public MeaningSlot GetOpenSlot(int tribeId)
        {
            return openSlots.TryGetValue(tribeId, out MeaningSlot slot) ? slot : null;
        }

        /// <summary>그 부족의 굳은 장례 관습. 없으면 null.</summary>
        public Custom GetFuneralCustom(int tribeId)
        {
            return funeralCustoms.TryGetValue(tribeId, out Custom custom) ? custom : null;
        }

        /// <summary>
        /// 그 부족이 입에 올리는 것들을 말로 적는다(정보 창용 — 수치 없음). 없으면 빈 문자열.
        /// </summary>
        public string Describe(int tribeId)
        {
            var parts = new List<string>();
            IReadOnlyList<Attribution> list = GetAttributions(tribeId);

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Formed)
                {
                    parts.Add(list[i].Credit > 0f ? $"{KoreanText.EulReul(list[i].Name)} 좋게 여긴다" : $"{KoreanText.EulReul(list[i].Name)} 꺼린다");
                }
            }

            if (openSlots.TryGetValue(tribeId, out MeaningSlot slot))
            {
                parts.Add(slot.Question);
            }

            if (funeralCustoms.TryGetValue(tribeId, out Custom custom))
            {
                parts.Add(custom.Name);
            }

            return string.Join(" · ", parts);
        }

        // ── S4 규범 (2층 → 1층 행동 가중치) ─────────────────────────────────

        /// <summary>
        /// 입에 올린 짐승에 대한 규범. 길잡이 짐승(새)을 좋게 여기면 더 따르고 꺼리면 덜 따른다.
        /// 사냥 대상이 정해진 판단에서는, 입에 올린 짐승이면 그 대상을 고르지 않게 한다(좋게 여기면 해치지 않고, 꺼리면 피한다).
        /// </summary>
        public float GetWeight(Human human, JobType job, int targetId)
        {
            if (config == null || human == null || !human.HasTribe
                || !attributions.TryGetValue(human.TribeId, out List<Attribution> list) || animalManager == null)
            {
                return 0f;
            }

            if (job == JobType.FollowSign)
            {
                float sum = 0f;
                AnimalSpeciesConfig species = animalManager.SpeciesConfig;

                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Formed && list[i].Kind == ClueKind.Animal && IsGuideSpeciesName(species, list[i].RefId))
                    {
                        sum += Mathf.Sign(list[i].Credit) * config.NormFollowWeight;
                    }
                }

                return sum;
            }

            if (job == JobType.Hunt && SimulationIds.IsAssigned(targetId))
            {
                Animal animal = animalManager.GetAnimal(targetId);

                if (animal == null)
                {
                    return 0f;
                }

                AnimalSpecies kind = animalManager.GetSpecies(animal);
                string sacredKey = "sacred:" + animal.Id;

                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Formed && list[i].Kind == ClueKind.Animal
                        && (list[i].RefId == sacredKey || (!animal.IsSacred && kind != null && list[i].RefId == kind.DisplayName)))
                    {
                        return float.NegativeInfinity;
                    }
                }
            }

            return 0f;
        }

        private static bool IsGuideSpeciesName(AnimalSpeciesConfig species, string refId)
        {
            if (species == null)
            {
                return false;
            }

            for (int i = 0; i < species.Count; i++)
            {
                AnimalSpecies entry = species.Get(i);

                if (entry != null && entry.LeadsPeople && entry.DisplayName == refId)
                {
                    return true;
                }
            }

            return false;
        }

        // ── S1·S2·S3·S5 기대와 공 돌리기 ────────────────────────────────────

        private void HandleOutcome(Outcome outcome)
        {
            if (config == null || outcome == null || !SimulationIds.IsAssigned(outcome.TribeId))
            {
                return;
            }

            if (!hopes.TryGetValue(outcome.TribeId, out float[] values))
            {
                values = new[] { config.StartHope, config.StartHope, config.StartHope };
                hopes[outcome.TribeId] = values;
            }

            int domain = (int)outcome.Domain;
            float actual = outcome.Good ? 1f : 0f;
            float surprise = Mathf.Abs(actual - values[domain]) * Mathf.Clamp01(outcome.Stakes);

            // S1: 기대가 결과 쪽으로 움직인다
            values[domain] = Mathf.Clamp01(values[domain] + (actual - values[domain]) * config.HopeLearnRate * Mathf.Clamp01(outcome.Stakes));

            if (surprise < config.SurpriseThreshold)
            {
                return;
            }

            // S2: 직전에 본 것 가운데 (눈에 띈 정도 × 해석 틀)이 가장 큰 것에 공을 돌린다
            int best = -1;
            float bestScore = 0f;

            for (int i = 0; i < outcome.Clues.Count; i++)
            {
                float score = outcome.Clues[i].Salience * config.Frame((int)outcome.Clues[i].Kind);

                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            bool divineSkipped = outcome.DivineInvolved && !config.IncludeDivineOutcomes;

            if (best < 0)
            {
                if (!divineSkipped)
                {
                    UnexplainedCount++; // 까닭을 알 수 없었다
                }

                return;
            }

            // S3: 함께 겪고 본 사람이 많을수록 크게 쌓인다
            int people = Mathf.Max(0, outcome.Involved.Count + outcome.Witnesses.Count - 1);
            float amount = surprise * Mathf.Min(config.WitnessMaxScale, 1f + people * config.WitnessScalePerPerson);

            // 열려 있는 물음의 답은 플레이어가 관여한 일로도 움직인다(3층이 답을 바꾸는 길 — 후보와 단서를 넣을 뿐 답을 고르지 않는다)
            MoveSlotSupport(outcome, outcome.Clues[best], amount);

            if (!divineSkipped)
            {
                Credit(outcome, outcome.Clues[best], amount);
            }
        }

        private void Credit(Outcome outcome, Clue clue, float amount)
        {
            if (!attributions.TryGetValue(outcome.TribeId, out List<Attribution> list))
            {
                list = new List<Attribution>();
                attributions[outcome.TribeId] = list;
            }

            Attribution entry = list.Find(a => a.Kind == clue.Kind && a.RefId == clue.RefId);

            if (entry == null)
            {
                entry = new Attribution
                {
                    Id = nextId++,
                    Kind = clue.Kind,
                    RefId = clue.RefId,
                    Name = clue.Name,
                    FirstDay = outcome.Day,
                    SourceDomain = outcome.Domain,
                };
                list.Add(entry);
            }

            entry.Credit += outcome.Good ? amount : -amount;
            entry.Count++;
            entry.LastDay = outcome.Day;
            AttributedCount++;
            Tribe tribe = tribeManager != null ? tribeManager.GetTribe(outcome.TribeId) : null;

            if (tribe == null)
            {
                return;
            }

            if (!entry.Formed && Mathf.Abs(entry.Credit) >= config.FormThreshold)
            {
                entry.Formed = true;
                entry.FormedDay = outcome.Day;
                beliefSystem?.AddBelief(tribe, config.BeliefGainOnForm);
                string sentence = entry.Credit > 0f
                    ? $"{tribe.Name} 사람들은 {KoreanText.IGa(entry.Name)} 좋은 일을 가져온다고 말하기 시작했다."
                    : $"{tribe.Name} 사람들은 {KoreanText.EulReul(entry.Name)} 꺼리기 시작했다.";
                simulationManager?.RecordEvent(new SimulationEvent(outcome.Day, SimulationEventType.BeliefBorn, sentence,
                    tribeId: tribe.Id, interpretation: entry.Name));
                Formed?.Invoke(tribe, entry);
            }
            else if (entry.Formed)
            {
                beliefSystem?.AddBelief(tribe, config.BeliefGainOnConfirm);
            }
        }

        // ── S8 의미 슬롯: 죽은 이를 어디에 둘 것인가 ────────────────────────

        private void HandleDeath(DeadRecord record)
        {
            Tribe tribe = tribeManager != null && record != null ? tribeManager.GetTribe(record.TribeId) : null;

            if (config == null || tribe == null || tribe.IsNumeric || !SimulationIds.IsAssigned(tribe.SettlementId) || worldGenerator == null)
            {
                return;
            }

            if (funeralCustoms.TryGetValue(tribe.Id, out Custom custom))
            {
                Bury(tribe, custom, record.Name);
                return;
            }

            if (!openSlots.TryGetValue(tribe.Id, out MeaningSlot slot))
            {
                slot = OpenFuneralSlot(tribe, record);
            }

            slot.WaitingDead.Add(record.Name);
        }

        private MeaningSlot OpenFuneralSlot(Tribe tribe, DeadRecord record)
        {
            int day = clock != null ? clock.CurrentDay : record.Day;
            MeaningSlot slot = new MeaningSlot
            {
                Id = nextId++,
                SourceId = "death:" + record.HumanId,
                Question = "죽은 이를 어디에 둘지 정하지 못했다",
                OpenDay = day,
                CloseDay = day + config.SlotDays,
            };

            // 믿음이 없어도 늘 있는 답
            slot.Answers.Add(new SlotAnswer { Id = "near_home", Label = "죽은 이를 터 곁에 묻는다", Origin = AnswerOrigin.Practical,
                Support = config.PracticalSupport, Funeral = FuneralKind.NearHome });

            // 터 둘레의 땅에서 오는 답 — 그 땅이 많을수록 기운다
            CountSurroundings(tribe.SettlementPosition, out float water, out float high, out float trees);
            AddEnvironmentAnswer(slot, "water", "죽은 이를 물가에서 떠나보낸다", FuneralKind.Water, water);
            AddEnvironmentAnswer(slot, "high", "죽은 이를 높은 곳에 두고 돌을 쌓는다", FuneralKind.High, high);
            AddEnvironmentAnswer(slot, "trees", "죽은 이를 숲의 나무 아래 둔다", FuneralKind.Trees, trees);

            // 이미 좋게 여기는 장소가 있으면 그 곁이 답으로 들어온다
            IReadOnlyList<Attribution> list = GetAttributions(tribe.Id);

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Formed && list[i].Credit > 0f && list[i].Kind == ClueKind.Place)
                {
                    SlotAnswer answer = FindOrAddPlaceAnswer(slot, list[i].RefId, list[i].Name);

                    if (answer != null)
                    {
                        answer.BeliefId = list[i].Id;
                        answer.Support += config.BeliefSupportBase + list[i].Credit;
                    }
                }
            }

            openSlots[tribe.Id] = slot;
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.BeliefBorn,
                $"{tribe.Name} 사람들은 {KoreanText.EulReul(record.Name)} 어디에 둘지 정하지 못하고 며칠째 이야기한다.", tribeId: tribe.Id));
            SlotOpened?.Invoke(tribe, slot);
            return slot;
        }

        private void AddEnvironmentAnswer(MeaningSlot slot, string id, string label, FuneralKind kind, float share)
        {
            if (share < config.EnvironmentMinShare)
            {
                return;
            }

            slot.Answers.Add(new SlotAnswer { Id = id, Label = label, Origin = AnswerOrigin.Environment,
                Support = config.EnvironmentSupportBase + share * config.EnvironmentSupportPerShare, Funeral = kind });
        }

        private SlotAnswer FindOrAddPlaceAnswer(MeaningSlot slot, string refId, string placeName)
        {
            const string prefix = "place:";

            if (string.IsNullOrEmpty(refId) || !refId.StartsWith(prefix) || !int.TryParse(refId.Substring(prefix.Length), out int landmarkId))
            {
                return null;
            }

            SlotAnswer answer = slot.Answers.Find(a => a.Id == refId);

            if (answer == null)
            {
                answer = new SlotAnswer { Id = refId, Label = $"죽은 이를 {placeName} 곁에 둔다", Origin = AnswerOrigin.Belief,
                    Funeral = FuneralKind.Place, LandmarkId = landmarkId };
                slot.Answers.Add(answer);
            }

            return answer;
        }

        /// <summary>물음이 열려 있는 동안 일어난 일의 공이 장소로 가면, 그 장소 곁에 두자는 답의 지지도가 움직인다.</summary>
        private void MoveSlotSupport(Outcome outcome, Clue clue, float amount)
        {
            if (clue.Kind != ClueKind.Place || !openSlots.TryGetValue(outcome.TribeId, out MeaningSlot slot))
            {
                return;
            }

            SlotAnswer answer = FindOrAddPlaceAnswer(slot, clue.RefId, clue.Name);

            if (answer != null)
            {
                answer.Support += (outcome.Good ? amount : -amount) * config.SlotOutcomeScale;
            }
        }

        private void CloseSlot(Tribe tribe, MeaningSlot slot, int day)
        {
            SlotAnswer chosen = slot.Answers[0];

            for (int i = 1; i < slot.Answers.Count; i++)
            {
                if (slot.Answers[i].Support > chosen.Support)
                {
                    chosen = slot.Answers[i];
                }
            }

            Custom custom = new Custom
            {
                Id = nextId++,
                ParentId = chosen.BeliefId,
                SourceId = slot.SourceId,
                Origin = chosen.Origin,
                Name = chosen.Label,
                Funeral = chosen.Funeral,
                LandmarkId = chosen.LandmarkId,
                FormedDay = day,
            };
            funeralCustoms[tribe.Id] = custom;
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.BeliefBorn,
                $"{tribe.Name} 사람들은 이제 {custom.Name}.", tribeId: tribe.Id, interpretation: custom.Name));
            CustomFormed?.Invoke(tribe, custom);

            for (int i = 0; i < slot.WaitingDead.Count; i++)
            {
                Bury(tribe, custom, slot.WaitingDead[i]);
            }
        }

        /// <summary>죽은 이를 관습의 자리로 옮긴다. 자리가 아직 없거나 터를 멀리 옮겼으면 새 자리를 잡아 지도에 세운다.</summary>
        private void Bury(Tribe tribe, Custom custom, string deadName)
        {
            Vector2Int home = tribe.SettlementPosition;
            bool moved = (custom.GroundHome - home).sqrMagnitude > config.FuneralSearchRadius * config.FuneralSearchRadius;

            if (!SimulationIds.IsAssigned(custom.GroundLandmarkId) || moved)
            {
                if (!TryFindGround(custom, home, out Vector2Int tile, out string groundName))
                {
                    return;
                }

                Landmark ground = worldGenerator.AddLandmark(LandmarkKind.Grave, groundName, tile);
                custom.GroundLandmarkId = ground.Id;
                custom.GroundName = groundName;
                custom.GroundHome = home;
            }

            custom.DeadCount++;
            int day = clock != null ? clock.CurrentDay : 1;
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.BeliefBorn,
                $"{tribe.Name} 사람들은 {KoreanText.EulReul(deadName)} {custom.GroundName}에 데려갔다.", tribeId: tribe.Id));
        }

        private bool TryFindGround(Custom custom, Vector2Int home, out Vector2Int tile, out string groundName)
        {
            FuneralKind kind = custom.Funeral;
            groundName = "무덤 터";

            if (kind == FuneralKind.Place)
            {
                Landmark place = FindLandmark(custom.LandmarkId);

                if (place != null && TryFindTile(place.Position, 2, 4, FuneralKind.NearHome, out tile))
                {
                    groundName = place.Name + " 곁 무덤 터";
                    return true;
                }

                kind = FuneralKind.NearHome;
            }

            if (kind != FuneralKind.NearHome && TryFindTile(home, config.GroundMinDistance, config.FuneralSearchRadius, kind, out tile))
            {
                groundName = kind == FuneralKind.Water ? "떠나보내는 물가" : kind == FuneralKind.High ? "돌무지" : "나무 아래 무덤 터";
                return true;
            }

            return TryFindTile(home, config.GroundMinDistance, config.FuneralSearchRadius, FuneralKind.NearHome, out tile);
        }

        /// <summary>center에서 min~max칸 사이의 걸을 수 있는 칸 가운데 그 방식에 맞는 가장 가까운 칸.</summary>
        private bool TryFindTile(Vector2Int center, int min, int max, FuneralKind kind, out Vector2Int tile)
        {
            tile = center;
            int bestDistance = int.MaxValue;

            for (int dy = -max; dy <= max; dy++)
            {
                for (int dx = -max; dx <= max; dx++)
                {
                    int distance = dx * dx + dy * dy;

                    if (distance < min * min || distance > max * max || distance >= bestDistance)
                    {
                        continue;
                    }

                    Vector2Int at = new Vector2Int(center.x + dx, center.y + dy);

                    if (!worldGenerator.TryGetTileData(at, out TileData data) || !data.IsWalkable || IsLandmarkAt(at) || !Suits(kind, at, data.TerrainType))
                    {
                        continue;
                    }

                    bestDistance = distance;
                    tile = at;
                }
            }

            return bestDistance != int.MaxValue;
        }

        private bool Suits(FuneralKind kind, Vector2Int at, TileType type)
        {
            switch (kind)
            {
                case FuneralKind.Water:
                    return IsWater(at + Vector2Int.up) || IsWater(at + Vector2Int.down) || IsWater(at + Vector2Int.left) || IsWater(at + Vector2Int.right);
                case FuneralKind.High:
                    return type == TileType.Hill;
                case FuneralKind.Trees:
                    return type == TileType.Forest;
                default:
                    return true;
            }
        }

        private bool IsWater(Vector2Int at)
        {
            return worldGenerator.TryGetTileData(at, out TileData data)
                && (data.TerrainType == TileType.Water || data.TerrainType == TileType.River || data.TerrainType == TileType.Coast);
        }

        private bool IsLandmarkAt(Vector2Int at)
        {
            IReadOnlyList<Landmark> landmarks = worldGenerator.Landmarks;

            for (int i = 0; i < landmarks.Count; i++)
            {
                if (landmarks[i].Position == at)
                {
                    return true;
                }
            }

            return false;
        }

        private Landmark FindLandmark(int id)
        {
            IReadOnlyList<Landmark> landmarks = worldGenerator.Landmarks;

            for (int i = 0; i < landmarks.Count; i++)
            {
                if (landmarks[i].Id == id)
                {
                    return landmarks[i];
                }
            }

            return null;
        }

        /// <summary>터 둘레에서 물·높은 땅·숲이 차지하는 비율(0~1).</summary>
        private void CountSurroundings(Vector2Int home, out float water, out float high, out float trees)
        {
            int radius = config.FuneralSearchRadius;
            int total = 0;
            int waterCount = 0;
            int highCount = 0;
            int treeCount = 0;

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy > radius * radius || !worldGenerator.TryGetTileData(new Vector2Int(home.x + dx, home.y + dy), out TileData data))
                    {
                        continue;
                    }

                    total++;

                    switch (data.TerrainType)
                    {
                        case TileType.Water:
                        case TileType.River:
                        case TileType.Coast:
                            waterCount++;
                            break;
                        case TileType.Hill:
                        case TileType.Mountain:
                            highCount++;
                            break;
                        case TileType.Forest:
                            treeCount++;
                            break;
                    }
                }
            }

            water = total > 0 ? (float)waterCount / total : 0f;
            high = total > 0 ? (float)highCount / total : 0f;
            trees = total > 0 ? (float)treeCount / total : 0f;
        }

        /// <summary>시한이 끝난 물음을 굳히고, 오래 공이 돌아가지 않은 생각을 옅게 한다(다 옅어지면 잊힌다).</summary>
        private void HandleDayAdvanced(int day)
        {
            if (config == null)
            {
                return;
            }

            closing.Clear();

            foreach (KeyValuePair<int, MeaningSlot> pair in openSlots)
            {
                if (day >= pair.Value.CloseDay)
                {
                    closing.Add(pair.Key);
                }
            }

            for (int i = 0; i < closing.Count; i++)
            {
                MeaningSlot slot = openSlots[closing[i]];
                openSlots.Remove(closing[i]);
                Tribe tribe = tribeManager != null ? tribeManager.GetTribe(closing[i]) : null;

                if (tribe != null && !tribe.IsNumeric && worldGenerator != null)
                {
                    CloseSlot(tribe, slot, day);
                }
            }

            foreach (KeyValuePair<int, List<Attribution>> pair in attributions)
            {
                List<Attribution> list = pair.Value;

                for (int i = list.Count - 1; i >= 0; i--)
                {
                    Attribution entry = list[i];

                    if (day - entry.LastDay <= config.ForgetAfterDays)
                    {
                        continue;
                    }

                    entry.Credit = Mathf.MoveTowards(entry.Credit, 0f, config.ForgetPerDay);

                    if (Mathf.Approximately(entry.Credit, 0f))
                    {
                        list.RemoveAt(i);
                    }
                }
            }
        }
    }
}
