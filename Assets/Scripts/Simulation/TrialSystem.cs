using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 시련 — 신에게 주어지는 기한 있는 과제 (GameConcept.md 4.11). M0는 관문 시련 하나뿐:
    /// "누군가 당신을 알아차리게 하라". 조건은 사람들이 스스로 하는 일(원칙 14)이고, 판정은 알아차림 사건으로 한다.
    ///
    /// - 성공: 신력 보상, 기록. M0의 종료 조건(첫 신도)이기도 하다(M0 확정 사항 10번).
    /// - 실패(기한 초과): 신력을 조금 잃고, 같은 시련이 다른 형태로 다시 주어진다 — 실패해도 게임은 끝나지 않는다.
    /// 시련의 출처(누가 신을 시험하는가)는 미확정이라 "세계가 묻는다"로만 표현한다.
    /// </summary>
    public class TrialSystem : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private static readonly string[] Titles =
        {
            "누군가 당신을 알아차리게 하라",
            "다시, 누군가 당신을 알아차리게 하라",
            "세 번째로 묻는다 — 누가 당신을 아는가",
        };

        public bool HasTrial { get; private set; }
        public bool IsCompleted { get; private set; }
        public int Attempt { get; private set; }
        public int DeadlineDay { get; private set; }
        public string Title => Titles[Mathf.Clamp(Attempt - 1, 0, Titles.Length - 1)];
        public string Description => "부족민 한 사람이 당신의 존재를 느끼게 하라. 명령할 수는 없다 — 빙의와 꿈으로 기울일 뿐이다.";
        public int DaysLeft => HasTrial && clock != null ? Mathf.Max(0, DeadlineDay - clock.CurrentDay) : 0;

        /// <summary>새 시련 시작(첫 제시 또는 실패 후 재제시).</summary>
        public event Action TrialStarted;
        public event Action TrialSucceeded;
        public event Action TrialFailed;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.HumanNoticedGod += HandleNoticed;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.HumanNoticedGod -= HandleNoticed;
            }
        }

        private void Start()
        {
            StartTrial();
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

            int loss = godManager != null && godManager.Config != null ? Mathf.Min(godManager.DivinePower, godManager.Config.TrialFailurePowerLoss) : 0;
            godManager?.TrySpend(loss);
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.TrialFailed,
                $"시련 실패: {Title}. 아무도 신을 알아차리지 못했다. 신력 -{loss}.",
                changes: new[] { new SimulationEventChange("DivinePower", -loss) }));
            TrialFailed?.Invoke();
            StartTrial();
        }

        private void HandleNoticed(Unit.Human human, string reason)
        {
            if (!HasTrial || IsCompleted)
            {
                return;
            }

            IsCompleted = true;
            int reward = godManager != null && godManager.Config != null ? godManager.Config.TrialRewardPower : 0;
            godManager?.AddDivinePower(reward);
            simulationManager?.RecordEvent(new SimulationEvent(Today, SimulationEventType.TrialSucceeded,
                $"시련 달성: {Title}. {KoreanText.EunNeun(human.Name)} 첫 신도가 되었다. 신력 +{reward}.",
                tribeId: human.TribeId, humanId: human.Id,
                changes: new[] { new SimulationEventChange("DivinePower", reward) }));
            TrialSucceeded?.Invoke();
        }
    }
}
