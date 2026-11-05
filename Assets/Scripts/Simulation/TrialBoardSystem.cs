using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>시련의 종류(4.11) — 동시에 관문 1 + 위기 0~1 + 선택 ≤2.</summary>
    public enum TrialKind { Gate, Crisis, Choice }

    /// <summary>무엇이 일어나면 시련을 넘기는가. 판정은 구조화 이벤트(시스템 이벤트)로 한다.</summary>
    public enum TrialGoal
    {
        BlessedLeaderSucceeds, // 가호를 받은 사람이 눈에 띄게 해냄
        ProphecyFulfilled,     // 예언이 이루어짐(목표 횟수)
        SocialSystemChosen,    // 사회 체제 갈림길에서 체제를 정함 (10단계가 보고)
        CrisisOvercome,        // 굶주림을 함께 넘김
        DiseasePassed,         // 병이 그침(사망 상한 이하)
        PeacefulAbsorption,    // 다른 부족을 평화롭게 받아들임
        FigureRecognized,      // 평민 가운데서 인물이 남
    }

    public class Trial
    {
        public TrialKind Kind;
        public TrialGoal Goal;
        public string Title;
        public string Description;
        public int DeadlineDay;
        public int Target = 1;
        public int Progress;
        public int Reward;
        /// <summary>질병 시련: 그동안 병으로 죽은 사람 수.</summary>
        public int Deaths;
    }

    /// <summary>
    /// 시련 확장 (4.11). M0의 첫 시련(TrialSystem) 뒤로, **지금 세계에서** 시련이 생긴다:
    /// - 관문(신격마다): 정령 → "가호를 받은 지도자가 해내게 하라", 부족신 → "신탁이 두 번 이루어지게 하라" → "부족이 갈림길에서 체제를 택하게 하라"
    /// - 위기: 굶주림이 이어지면 "굶주림을 함께 넘기게 하라", 병이 돌면 "병을 넘기게 하라 — 많이 죽지 않게"
    /// - 선택: 무력이 높거나 "강한 자가 먼저 갖는다"를 믿으면 **"다음 부족을 평화롭게 받아들이게 하라"**(성향과 충돌 — 잠금 방지 탈출구 3, 보상 큼),
    ///   인물이 없으면 "평민 가운데서 인물이 나게 하라"
    /// 넘기면 믿음 보상(관문이면 권능 선택 + 신격 진척), 기한을 넘기면 믿음을 조금 잃는다 — 실패해도 게임은 끝나지 않는다.
    /// "누가 플레이어를 시험하는가"는 미정(6번) — 지금은 "세계 자체의 시험".
    /// </summary>
    public class TrialBoardSystem : MonoBehaviour
    {
        [SerializeField] private DivinityConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private GodManager godManager;
        [SerializeField] private DivinitySystem divinitySystem;
        [SerializeField] private TrialSystem firstTrial;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BlessingSystem blessingSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DiseaseSystem diseaseSystem;
        [SerializeField] private FigureSystem figureSystem;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private readonly List<Trial> trials = new List<Trial>();
        private readonly HashSet<TrialGoal> passedGates = new HashSet<TrialGoal>();
        private int starvingStreak;

        public IReadOnlyList<Trial> Trials => trials;
        public event Action<Trial> TrialStarted;
        public event Action<Trial, bool> TrialEnded;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            divinitySystem = divinitySystem != null ? divinitySystem : FindAnyObjectByType<DivinitySystem>();
            firstTrial = firstTrial != null ? firstTrial : FindAnyObjectByType<TrialSystem>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            blessingSystem = blessingSystem != null ? blessingSystem : FindAnyObjectByType<BlessingSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            diseaseSystem = diseaseSystem != null ? diseaseSystem : FindAnyObjectByType<DiseaseSystem>();
            figureSystem = figureSystem != null ? figureSystem : FindAnyObjectByType<FigureSystem>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;
            if (blessingSystem != null) blessingSystem.BlessingSucceeded += HandleBlessingSucceeded;
            if (oracleSystem != null) oracleSystem.ProphecyResolved += HandleProphecy;
            if (beliefSystem != null) { beliefSystem.BeliefBorn += HandleBeliefBorn; beliefSystem.BeliefConfirmed += HandleBeliefConfirmed; }
            if (diseaseSystem != null) diseaseSystem.DiedOfSickness += HandleSicknessDeath;
            if (figureSystem != null) figureSystem.FigureRecognized += HandleFigure;
            if (rivalTribeSystem != null) rivalTribeSystem.Absorbed += HandleAbsorbed;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;
            if (blessingSystem != null) blessingSystem.BlessingSucceeded -= HandleBlessingSucceeded;
            if (oracleSystem != null) oracleSystem.ProphecyResolved -= HandleProphecy;
            if (beliefSystem != null) { beliefSystem.BeliefBorn -= HandleBeliefBorn; beliefSystem.BeliefConfirmed -= HandleBeliefConfirmed; }
            if (diseaseSystem != null) diseaseSystem.DiedOfSickness -= HandleSicknessDeath;
            if (figureSystem != null) figureSystem.FigureRecognized -= HandleFigure;
            if (rivalTribeSystem != null) rivalTribeSystem.Absorbed -= HandleAbsorbed;
        }

        /// <summary>다른 시스템이 목표 달성을 알린다(예: 사회 체제 갈림길 — 10단계).</summary>
        public void Report(TrialGoal goal)
        {
            for (int i = trials.Count - 1; i >= 0; i--)
            {
                Trial trial = trials[i];

                if (trial.Goal == goal && ++trial.Progress >= trial.Target)
                {
                    End(trial, true);
                }
            }
        }

        // ---------- 이벤트 → 진척 ----------

        private void HandleBlessingSucceeded(Human human) => Report(TrialGoal.BlessedLeaderSucceeds);

        private void HandleProphecy(Tribe tribe, OracleIntent intent, bool fulfilled, string credit)
        {
            if (fulfilled && tribe.IsPlayerControlled) Report(TrialGoal.ProphecyFulfilled);
        }

        private void HandleBeliefBorn(Tribe tribe, BeliefContent content, Human by) => CheckCrisisBelief(tribe, content);
        private void HandleBeliefConfirmed(Tribe tribe, BeliefContent content) => CheckCrisisBelief(tribe, content);

        private void CheckCrisisBelief(Tribe tribe, BeliefContent content)
        {
            if (tribe.IsPlayerControlled && content.Definition.Origin == BeliefOrigin.CrisisOvercome) Report(TrialGoal.CrisisOvercome);
        }

        private void HandleSicknessDeath(Tribe tribe, Human human)
        {
            Trial disease = Find(TrialGoal.DiseasePassed);

            if (disease != null && tribe.IsPlayerControlled && ++disease.Deaths > config.DiseaseMaxDeaths)
            {
                End(disease, false);
            }
        }

        private void HandleFigure(Tribe tribe, Human human)
        {
            if (tribe.IsPlayerControlled) Report(TrialGoal.FigureRecognized);
        }

        private void HandleAbsorbed(Tribe player, Tribe rival, bool peaceful)
        {
            if (peaceful) Report(TrialGoal.PeacefulAbsorption);
        }

        // ---------- 하루: 생성 · 기한 ----------

        private void HandleDayAdvanced(int day)
        {
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;

            if (config == null || tribe == null || firstTrial == null || !firstTrial.IsCompleted)
            {
                return; // M0 첫 시련이 끝나기 전에는 TrialSystem 하나만
            }

            for (int i = trials.Count - 1; i >= 0; i--)
            {
                if (trials[i].Goal == TrialGoal.DiseasePassed && !AnyoneSick(tribe))
                {
                    End(trials[i], true);
                }
                else if (day > trials[i].DeadlineDay)
                {
                    End(trials[i], false);
                }
            }

            bool starving = behaviorConfig != null && tribe.TotalFood < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
            starvingStreak = starving ? starvingStreak + 1 : 0;
            Generate(tribe);
        }

        private void Generate(Tribe tribe)
        {
            // 관문 — 신격마다 차례로
            if (Count(TrialKind.Gate) == 0 && divinitySystem != null)
            {
                if (divinitySystem.Rank >= DivinityRank.Spirit && !passedGates.Contains(TrialGoal.BlessedLeaderSucceeds))
                {
                    Add(TrialKind.Gate, TrialGoal.BlessedLeaderSucceeds, "가호를 받은 지도자가 해내게 하라", "지도자에게 가호를 내리고, 그가 눈에 띄는 일을 해내게 하라.", config.GateDays, 1, config.GateReward);
                }
                else if (divinitySystem.Rank >= DivinityRank.Spirit && passedGates.Contains(TrialGoal.BlessedLeaderSucceeds) && !passedGates.Contains(TrialGoal.ProphecyFulfilled))
                {
                    Add(TrialKind.Gate, TrialGoal.ProphecyFulfilled, "신탁이 두 번 이루어지게 하라", "신호를 읽는 자가 전한 말이 두 번 맞게 하라.", config.GateDays + 20, 2, config.GateReward);
                }
                else if (divinitySystem.Rank >= DivinityRank.TribalGod && !passedGates.Contains(TrialGoal.SocialSystemChosen)
                    && tribe.SocialSystem == SocialSystem.None) // 부족신이 되기 전에 이미 체제를 정했으면 이 관문은 없다
                {
                    Add(TrialKind.Gate, TrialGoal.SocialSystemChosen, "부족이 갈림길에서 체제를 택하게 하라", "부족이 무엇으로 다스려질지 스스로 정하게 하라.", config.GateDays * 3, 1, config.GateReward);
                }
            }

            // 위기 — 0~1
            if (Count(TrialKind.Crisis) == 0)
            {
                if (starvingStreak >= config.CrisisStarvingDays)
                {
                    Add(TrialKind.Crisis, TrialGoal.CrisisOvercome, "굶주림을 함께 넘기게 하라", "굶주림이 길어진다. 사람들이 함께 견뎌 내게 하라.", config.CrisisDays, 1, config.CrisisReward);
                }
                else if (AnyoneSick(tribe))
                {
                    Add(TrialKind.Crisis, TrialGoal.DiseasePassed, "병을 넘기게 하라", $"병이 돈다. {config.DiseaseMaxDeaths}명 넘게 죽지 않고 병이 그치게 하라.", config.CrisisDays, 1, config.CrisisReward);
                }
            }

            // 선택 — ≤2
            if (Count(TrialKind.Choice) < 2)
            {
                bool warlike = tribe.Militancy >= 50 || tribe.FindBeliefByOrigin(BeliefOrigin.ConquestVictory) != null;

                if (warlike && HasKnownRival() && Find(TrialGoal.PeacefulAbsorption) == null)
                {
                    Add(TrialKind.Choice, TrialGoal.PeacefulAbsorption, "다음 부족을 평화롭게 받아들이게 하라",
                        "칼을 믿는 사람들이 손을 내밀게 하라 — 어려운 만큼 보상이 크다.", config.ChoiceDays, 1, config.AgainstNatureReward);
                }
                else if (figureSystem != null && figureSystem.CountFigures(tribe) == 0 && Find(TrialGoal.FigureRecognized) == null && Count(TrialKind.Choice) < 2)
                {
                    Add(TrialKind.Choice, TrialGoal.FigureRecognized, "평민 가운데서 인물이 나게 하라", "누군가 공을 세워 사람들이 그 이름을 부르게 하라.", config.ChoiceDays, 1, config.ChoiceReward);
                }
            }
        }

        private void Add(TrialKind kind, TrialGoal goal, string title, string description, int days, int target, int reward)
        {
            var trial = new Trial { Kind = kind, Goal = goal, Title = title, Description = description, DeadlineDay = Day + days, Target = target, Reward = reward };
            trials.Add(trial);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.TrialStarted, $"세계가 묻는다 — {title}", interpretation: kind.ToString()));
            TrialStarted?.Invoke(trial);
        }

        private void End(Trial trial, bool success)
        {
            trials.Remove(trial);

            if (success)
            {
                godManager?.AddBelief(trial.Reward);

                if (trial.Kind == TrialKind.Gate)
                {
                    passedGates.Add(trial.Goal);
                }

                divinitySystem?.ReportTrialSucceeded(trial.Kind == TrialKind.Gate);
            }
            else
            {
                godManager?.TrySpend(Mathf.Min(config.FailureLoss, godManager.Belief));
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, success ? SimulationEventType.TrialSucceeded : SimulationEventType.TrialFailed,
                $"{(success ? "시련을 넘겼다" : "시련을 넘기지 못했다")} — {trial.Title}",
                changes: new[] { new SimulationEventChange("Belief", success ? trial.Reward : -config.FailureLoss) }));
            TrialEnded?.Invoke(trial, success);
        }

        private Trial Find(TrialGoal goal)
        {
            for (int i = 0; i < trials.Count; i++)
            {
                if (trials[i].Goal == goal) return trials[i];
            }

            return null;
        }

        private int Count(TrialKind kind)
        {
            int count = 0;

            for (int i = 0; i < trials.Count; i++)
            {
                if (trials[i].Kind == kind) count++;
            }

            return count;
        }

        private bool AnyoneSick(Tribe tribe)
        {
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id && humans[i].Sick) return true;
            }

            return false;
        }

        private bool HasKnownRival()
        {
            if (rivalTribeSystem == null) return false;

            foreach (Tribe rival in rivalTribeSystem.Rivals)
            {
                if (rival.Known) return true;
            }

            return false;
        }
    }
}
