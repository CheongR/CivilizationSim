using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 필수 16 "이벤트 발생기" 중 큐 + 자동 일시정지를 담당한다. 모달 그리기 자체는
    /// UI.EventModalUI가 이 클래스의 CurrentEvent를 읽어서 한다(역할 분리).
    ///
    /// `Docs/Design/UIControls.md` 4번 확정 사항을 그대로 따른다: 선택지가 있는 이벤트가
    /// 생기면 자동 일시정지, 선택 후 이벤트 직전 상태로 자동 복귀(원래 정지였다면 정지 유지),
    /// 동시 발생 이벤트는 큐에 쌓아 하나씩 표시.
    ///
    /// Input System 전환(`UIControls.md` 5번 "구현 메모")은 하지 않았다 — 이 프로젝트에는
    /// 아직 Space/1~3 같은 시간 제어 키 자체가 구현돼 있지 않아서 "모달 중 키 충돌"이 생길
    /// 여지가 없다. 나중에 시간 제어 키를 넣을 때 `HasPendingEvent`를 확인해 무시하게만 하면
    /// 충분하다 — 문서가 제시한 "가장 단순한 방법"을 그대로 택했다.
    /// </summary>
    public class EventQueueManager : MonoBehaviour
    {
        [SerializeField] private SimulationClock clock;

        private readonly Queue<PendingEvent> queue = new Queue<PendingEvent>();
        private bool pausedByEvents;
        private bool wasRunningBeforeEvents;

        public PendingEvent CurrentEvent { get; private set; }
        public bool HasPendingEvent => CurrentEvent != null;

        private void Awake()
        {
            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }
        }

        public void Enqueue(PendingEvent pendingEvent)
        {
            if (pendingEvent == null)
            {
                return;
            }

            queue.Enqueue(pendingEvent);

            if (CurrentEvent == null)
            {
                ShowNext();
            }
        }

        /// <summary>플레이어가 현재 모달의 선택지 하나를 골랐을 때 EventModalUI가 호출한다.</summary>
        public void ChooseOption(int choiceIndex)
        {
            if (CurrentEvent == null || choiceIndex < 0 || choiceIndex >= CurrentEvent.Choices.Count)
            {
                return;
            }

            PendingEventChoice choice = CurrentEvent.Choices[choiceIndex];
            choice.OnSelected?.Invoke();
            CurrentEvent = null;
            ShowNext();
        }

        private void ShowNext()
        {
            if (queue.Count == 0)
            {
                if (pausedByEvents && clock != null)
                {
                    clock.SetRunning(wasRunningBeforeEvents);
                    pausedByEvents = false;
                }

                return;
            }

            if (!pausedByEvents && clock != null)
            {
                wasRunningBeforeEvents = clock.IsRunning;
                clock.SetRunning(false);
                pausedByEvents = true;
            }

            CurrentEvent = queue.Dequeue();
        }
    }
}
