using System;
using CivilizationSim.Core;
using CivilizationSim.Society;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 시련 — 플레이어에게 주어지는 기한 있는 과제 (GameConcept.md 4.11). M0는 관문 시련 하나뿐:
    /// "사람들이 처음으로 무언가를 함께 믿게 하라"(2026-10-21 v2.3 — 이전 "누군가 당신을 알아차리게 하라").
    /// 조건은 사람들이 스스로 하는 일(원칙 15)이고, 판정은 믿음 내용의 탄생(BeliefSystem.BeliefBorn)으로 한다.
    /// 플레이어의 개입에서 생긴 믿음만 센다(BeliefContentDefinition.BornFromIntervention) — 굶주림을 넘겨 저절로 생긴 믿음으로는 끝나지 않는다.
    ///
    /// - 성공: 믿음 보상, 기록. M0의 종료 조건(첫 믿음)이기도 하다(M0 확정 사항 10번).
    /// - 실패(기한 초과): 믿음을 조금 잃고, 같은 시련이 다른 형태로 다시 주어진다 — 실패해도 게임은 끝나지 않는다.
    /// 시련의 출처(누가 플레이어를 시험하는가)는 미확정이라 "세계가 묻는다"로만 표현한다.
    /// </summary>
    public class TrialSystem : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private static readonly string[] Titles =
        {
            "사람들이 처음으로 무언가를 함께 믿게 하라",
            "다시, 사람들이 무언가를 함께 믿게 하라",
            "세 번째로 묻는다 — 이 사람들은 무엇을 믿는가",
        };

        public bool HasTrial { get; private set; }
        public bool IsCompleted { get; private set; }
        public int Attempt { get; private set; }
        public int DeadlineDay { get; private set; }
        public string Title => Titles[Mathf.Clamp(Attempt - 1, 0, Titles.Length - 1)];
        public string Description => "당신이 이끈 일이 사람들 사이에서 함께 믿는 이야기가 되게 하라. 명령할 수는 없다 — 빙의와 꿈으로 기울일 뿐이다.";
        public int DaysLeft => HasTrial && clock != null ? Mathf.Max(0, DeadlineDay - clock.CurrentDay) : 0;

        /// <summary>새 시련 시작(첫 제시 또는 실패 후 재제시).</summary>
        public event Action TrialStarted;
        public event Action TrialSucceeded;
        public event Action TrialFailed;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (beliefSystem != null)
            {
                beliefSystem.BeliefBorn += HandleBeliefBorn;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (beliefSystem != null)
            {
                beliefSystem.BeliefBorn -= HandleBeliefBorn;
            }
        }

        // 첫 시련은 플레이어 부족이 정해진 순간 시작한다(부족 고르기 — 고르기 전에는 시련이 없다)
        private void Update()
        {
            // GodConfig.FirstTrialEnabled가 꺼져 있으면 시련을 내지 않는다(설정이 없으면 예전처럼 낸다)
            bool enabledByConfig = godManager == null || godManager.Config == null || godManager.Config.FirstTrialEnabled;

            if (enabledByConfig && !HasTrial && godManager != null && godManager.PlayerTribe != null)
            {
                StartTrial();
            }
        }

        private int Duration => godManager != null && godManager.Config != null ? godManager.Config.TrialDurationDays : 40;
        private int Today => clock != null ? clock.CurrentDay : 1;

        private void StartTrial()
        {
            Attempt++;
            HasTrial = true;
            DeadlineDay = Today + Duration;
            TrialStarted?.Invoke();
        }

        private void HandleDayAdvanced(int day)
        {
            if (!HasTrial || IsCompleted || day <= DeadlineDay)
            {
                return;
            }

            int loss = godManager != null && godManager.Config != null ? Mathf.Min(godManager.Belief, godManager.Config.TrialFailureBeliefLoss) : 0;
            godManager?.TrySpend(loss);
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.TrialFailed,
                $"시련 실패: {Title}. 사람들은 아직 아무것도 함께 믿지 않는다. 믿음 -{loss}.",
                changes: new[] { new SimulationEventChange("Belief", -loss) }));
            TrialFailed?.Invoke();
            StartTrial();
        }

        private void HandleBeliefBorn(Tribe tribe, BeliefContent content, Unit.Human by)
        {
            if (!HasTrial || IsCompleted || !tribe.IsPlayerControlled || !content.Definition.BornFromIntervention)
            {
                return;
            }

            IsCompleted = true;
            int reward = godManager != null && godManager.Config != null ? godManager.Config.TrialRewardBelief : 0;
            godManager?.AddBelief(reward);
            simulationManager?.RecordEvent(new SimulationEvent(Today, SimulationEventType.TrialSucceeded,
                $"시련 달성: {Title}. 사람들은 처음으로 \"{content.Name}\"고 함께 믿게 되었다. 믿음 +{reward}.",
                tribeId: tribe.Id, humanId: by != null ? by.Id : SimulationIds.None,
                interpretation: content.Name,
                changes: new[] { new SimulationEventChange("Belief", reward) }));
            TrialSucceeded?.Invoke();
        }
    }
}
