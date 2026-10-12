using System;
using System.Collections.Generic;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 필수 16 "이벤트 발생기"의 선택지 하나. Label은 모달 버튼에 그대로 표시되는
    /// 플레이어용 텍스트(한국어)고, OnSelected는 그 선택을 실제로 반영하는 콜백이다.
    /// </summary>
    public class PendingEventChoice
    {
        public string Label;
        public Action OnSelected;

        public PendingEventChoice(string label, Action onSelected)
        {
            Label = label;
            OnSelected = onSelected;
        }
    }

    /// <summary>
    /// 필수 16 "이벤트 발생기"가 큐에 넣는 선택형 이벤트 하나. 발생 즉시 자동 일시정지 +
    /// 모달로 표시된다(`Docs/Design/UIControls.md` 4번 "이벤트 자동 일시정지"). 알림성
    /// 이벤트(선택지 없이 정보만 전달)는 이 타입을 쓰지 않고 SimulationEventLog에 바로 기록한다
    /// — 지금은 선택지가 있는 이벤트만 이 구조가 필요하다.
    /// </summary>
    public class PendingEvent
    {
        public string Title;
        public string Description;
        public List<PendingEventChoice> Choices;

        public PendingEvent(string title, string description, List<PendingEventChoice> choices)
        {
            Title = title;
            Description = description;
            Choices = choices;
        }
    }
}
