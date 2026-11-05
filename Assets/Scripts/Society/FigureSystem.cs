using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 인물의 출현 (필수 29, GameConcept.md 7.9): 숨은 재능 → 기회(위기) → 행적 → **명성** → 사회의 인정 → 주요 인물(특수 유닛, 역할).
    ///
    /// 명성은 행적으로 쌓인다 — 사냥(굶주릴 때 더 크게), 굶주릴 때 먹을 것 구하기, 가호를 받고 해낸 일, 이루어진 예언. 행적이 재능과 맞으면 더 빛난다.
    /// 명성이 기준을 넘으면 사회가 그를 부른다("사냥꾼 미르"). 기준은 믿음 내용이 움직인다 — "공을 세운 자가 높아진다"면 낮고, "신분은 타고난다"면 높다.
    /// 주요 인물의 아이는 기대(명성)를 안고 태어나고, 그것이 "신분은 타고난다"를 키운다 — 가문·신분(M2)의 씨앗.
    ///
    /// 플레이어는 인물을 **임명할 수 없다**(3번 원칙 5). 꿈·가호·빙의로 기회를 만들 뿐이고, 인정은 사회가 한다.
    /// 신뢰(지도자 선정)와 명성(인정)은 따로 둔다 — 합칠지는 사용자 확인 목록.
    /// </summary>
    public class FigureSystem : MonoBehaviour
    {
        [SerializeField] private FigureConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField] private BlessingSystem blessingSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        // 사람별 행적 종류(재능 분류)마다 쌓인 명성 — 무엇으로 이름을 얻었는지가 별칭이 된다
        private readonly Dictionary<int, Dictionary<HumanTalent, float>> fameByDeed = new Dictionary<int, Dictionary<HumanTalent, float>>();

        /// <summary>사회가 누군가를 주요 인물로 인정함 (부족, 그 사람).</summary>
        public event Action<Tribe, Human> FigureRecognized;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            blessingSystem = blessingSystem != null ? blessingSystem : FindAnyObjectByType<BlessingSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded += HandleHunt;
                jobAssignmentSystem.ResourceHarvested += HandleHarvest;
            }

            if (blessingSystem != null) blessingSystem.BlessingSucceeded += HandleBlessingSucceeded;
            if (oracleSystem != null) oracleSystem.ProphecyResolved += HandleProphecy;
            if (populationGrowthSystem != null) populationGrowthSystem.Born += HandleBorn;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.HuntSucceeded -= HandleHunt;
                jobAssignmentSystem.ResourceHarvested -= HandleHarvest;
            }

            if (blessingSystem != null) blessingSystem.BlessingSucceeded -= HandleBlessingSucceeded;
            if (oracleSystem != null) oracleSystem.ProphecyResolved -= HandleProphecy;
            if (populationGrowthSystem != null) populationGrowthSystem.Born -= HandleBorn;
        }

        // ---------- 행적 ----------

        private void HandleHunt(Human hunter, Animal animal, int meat)
        {
            AddFame(hunter, IsStarving(hunter, meat) ? config.HuntFameWhileStarving : config.HuntFame, HumanTalent.Hunting);
        }

        private void HandleHarvest(Human human, JobType type, int amount)
        {
            if ((type == JobType.GatherFood || type == JobType.Farm) && IsStarving(human, amount))
            {
                AddFame(human, config.FeedFameWhileStarving, HumanTalent.Insight);
            }
        }

        private void HandleBlessingSucceeded(Human human)
        {
            AddFame(human, config.BlessingSuccessFame, HumanTalent.Fighting);
        }

        private void HandleProphecy(Tribe tribe, OracleIntent intent, bool fulfilled, string credit)
        {
            Human interpreter = fulfilled && oracleSystem != null ? oracleSystem.GetInterpreter(tribe) : null;

            if (interpreter != null)
            {
                AddFame(interpreter, config.ProphecyFame, HumanTalent.SignReading);
            }
        }

        /// <summary>주요 인물의 아이는 기대를 안고 태어난다 — "신분은 타고난다"의 씨앗(7.10).</summary>
        private void HandleBorn(Tribe tribe, Human child, Human mother)
        {
            Human father = humanManager.GetHuman(child.FatherId);
            Human figureParent = mother.IsMajorFigure ? mother : father != null && father.IsMajorFigure ? father : null;

            if (config == null || figureParent == null)
            {
                return;
            }

            child.Fame = config.HeirStartFame;
            beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.BirthRight, $"{figureParent.Epithet}의 아이 {KoreanText.EunNeun(child.Name)} 태어날 때부터 눈길을 받았다", child);
        }

        private void AddFame(Human human, float amount, HumanTalent fittingTalent)
        {
            if (config == null || human == null || amount <= 0f)
            {
                return;
            }

            if (human.Talent == fittingTalent)
            {
                amount *= config.TalentMatchMultiplier * (human.TalentGrade == TalentGrade.Outstanding ? 1.5f : 1f);
            }

            human.Fame = Mathf.Clamp(human.Fame + amount, 0f, 100f);

            if (!fameByDeed.TryGetValue(human.Id, out Dictionary<HumanTalent, float> byDeed))
            {
                byDeed = new Dictionary<HumanTalent, float>();
                fameByDeed[human.Id] = byDeed;
            }

            byDeed.TryGetValue(fittingTalent, out float sum);
            byDeed[fittingTalent] = sum + amount;
        }

        /// <summary>가장 많은 명성을 준 행적의 종류. 기록이 없으면 그 사람의 재능.</summary>
        private HumanTalent GetMainDeed(Human human)
        {
            HumanTalent best = human.Talent;
            float bestSum = 0f;

            if (fameByDeed.TryGetValue(human.Id, out Dictionary<HumanTalent, float> byDeed))
            {
                foreach (KeyValuePair<HumanTalent, float> pair in byDeed)
                {
                    if (pair.Value > bestSum)
                    {
                        bestSum = pair.Value;
                        best = pair.Key;
                    }
                }
            }

            return best;
        }

        // ---------- 하루: 잊힘 · 인정 ----------

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && !humans[i].IsMajorFigure)
                {
                    humans[i].Fame = Mathf.Max(0f, humans[i].Fame - config.DailyDecay);
                }
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                TryRecognize(tribes[i]);
            }
        }

        /// <summary>출세 기준 — 믿음이 정한다.</summary>
        public float GetThreshold(Tribe tribe)
        {
            BeliefContent merit = tribe.FindBeliefByOrigin(BeliefOrigin.MeritRecognized);
            BeliefContent birth = tribe.FindBeliefByOrigin(BeliefOrigin.BirthRight);
            float shift = ((birth != null ? birth.Strength : 0f) - (merit != null ? merit.Strength : 0f)) / 100f * config.BeliefThresholdShift;
            return config.RecognitionFame + shift;
        }

        public int CountFigures(Tribe tribe)
        {
            int count = 0;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id && humans[i].IsMajorFigure)
                {
                    count++;
                }
            }

            return count;
        }

        private void TryRecognize(Tribe tribe)
        {
            if (CountFigures(tribe) >= config.MaxFigures)
            {
                return;
            }

            float threshold = GetThreshold(tribe);
            Human best = null;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id && !human.IsMajorFigure && human.Fame >= threshold
                    && (best == null || human.Fame > best.Fame))
                {
                    best = human;
                }
            }

            if (best == null)
            {
                return;
            }

            best.IsMajorFigure = true;
            best.Epithet = MakeEpithet(best, GetMainDeed(best));
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.FigureRecognized,
                $"사람들은 이제 {KoreanText.EulReul(best.Name)} '{best.Epithet}'{(EndsWithConsonant(best.Epithet) ? "이라" : "라")} 부른다.",
                tribeId: tribe.Id, humanId: best.Id, interpretation: best.Epithet,
                changes: new[] { new SimulationEventChange("Fame", Mathf.RoundToInt(best.Fame)) }));
            beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.MeritRecognized, $"평범하던 {KoreanText.IGa(best.Name)} 공을 세워 '{best.Epithet}'{KoreanText.IGa(best.Epithet).Substring(best.Epithet.Length)} 되었다", best);
            FigureRecognized?.Invoke(tribe, best);
        }

        private static bool EndsWithConsonant(string word)
        {
            return KoreanText.IRa(word).EndsWith("이라");
        }

        /// <summary>행적으로 부르는 이름(7.9 "골짜기의 미르"처럼 사회가 붙이는 별칭) — 무엇으로 이름을 얻었는가.</summary>
        private static string MakeEpithet(Human human, HumanTalent deed)
        {
            switch (deed)
            {
                case HumanTalent.Hunting: return $"사냥꾼 {human.Name}";
                case HumanTalent.Fighting: return $"용사 {human.Name}";
                case HumanTalent.Crafting: return $"손이 귀한 {human.Name}";
                case HumanTalent.Speech: return $"말 잘하는 {human.Name}";
                case HumanTalent.Insight: return $"눈 밝은 {human.Name}";
                case HumanTalent.Leadership: return $"앞장서는 {human.Name}";
                case HumanTalent.SignReading: return $"징조를 보는 {human.Name}";
                case HumanTalent.Healing: return $"병을 다스리는 {human.Name}";
                default: return $"이름난 {human.Name}";
            }
        }

        private bool IsStarving(Human human, int justAdded)
        {
            Tribe tribe = tribeManager != null && human.HasTribe ? tribeManager.GetTribe(human.TribeId) : null;
            return behaviorConfig != null && tribe != null && tribe.TotalFood - justAdded < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
        }
    }
}
