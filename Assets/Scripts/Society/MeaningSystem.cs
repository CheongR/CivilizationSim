using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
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

    /// <summary>
    /// 기대와 공 돌리기 (2B — 3계층 개발 세부내역 S1·S2). 1층이 내보내는 일(Outcome)만 받아 2층의 뜻을 만든다 — 1층을 부르지 않는다.
    /// - S1 기대: 부족마다 먹을 것·몸·안전에 대한 기대(0~1)를 갖고, 일이 일어날 때마다 그 결과 쪽으로 조금 움직인다.
    /// - S2 공 돌리기: 기대와 크게 어긋난 중요한 일이 생기면, 그 직전에 사람들이 본 것(Clue) 가운데 가장 눈에 띈 것에 공(좋은 일)이나
    ///   탓(나쁜 일)을 돌린다. 본 것이 없으면 "까닭을 알 수 없었다"로 남는다. 한 대상에 공이 거듭 쌓이면 부족이 그것을 입에 올리기 시작하고
    ///   (기록창), 부족의 믿음 자원이 는다.
    /// 믿음 내용 18종(BeliefContent)과는 따로 둔다 — 그쪽은 정해 둔 목록이고, 여기는 사람들이 본 대상마다 생긴다.
    /// </summary>
    public class MeaningSystem : MonoBehaviour
    {
        [SerializeField] private MeaningConfig config;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SimulationClock clock;

        private readonly Dictionary<int, float[]> hopes = new Dictionary<int, float[]>();
        private readonly Dictionary<int, List<Attribution>> attributions = new Dictionary<int, List<Attribution>>();
        private int nextId;
        private bool subscribed;

        /// <summary>까닭을 찾지 못한 일의 수(확인용).</summary>
        public int UnexplainedCount { get; private set; }
        /// <summary>공이나 탓이 돌아간 횟수(확인용).</summary>
        public int AttributedCount { get; private set; }

        /// <summary>부족이 어떤 대상을 입에 올리기 시작했다(부족, 그 생각).</summary>
        public event Action<Tribe, Attribution> Formed;

        private void Awake()
        {
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (subscribed && simulationManager != null && simulationManager.Outcomes != null)
            {
                simulationManager.Outcomes.OutcomeRecorded -= HandleOutcome;
            }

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

            if (surprise < config.SurpriseThreshold || (outcome.DivineInvolved && !config.IncludeDivineOutcomes))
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

            if (best < 0)
            {
                UnexplainedCount++; // 까닭을 알 수 없었다
                return;
            }

            Credit(outcome, outcome.Clues[best], surprise);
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

        /// <summary>오래 공이 돌아가지 않은 생각은 옅어지고, 다 옅어지면 잊힌다.</summary>
        private void HandleDayAdvanced(int day)
        {
            if (config == null)
            {
                return;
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
