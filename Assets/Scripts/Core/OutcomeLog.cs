using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 1층의 사건 기록 창구 (3계층 개발 세부내역 N11, 층 사이 약속의 "OnOutcomeRecorded"·"OnClueRecorded").
    /// 1층 시스템은 일어난 일을 여기 넣기만 하고, 2층은 이벤트를 구독해 받는다 — 1층은 누가 받는지 모른다.
    /// 받는 쪽이 없어도 기록은 쌓이고 게임은 그대로 돈다.
    /// MonoBehaviour가 아니다 — SimulationManager가 SimulationEventLog처럼 하나 갖는다(씬 배선 없음).
    /// </summary>
    public class OutcomeLog
    {
        private readonly List<Outcome> outcomes = new List<Outcome>();

        /// <summary>최근 Outcome(디버그·점검용). 오래된 것부터 밀려난다.</summary>
        public IReadOnlyList<Outcome> Outcomes => outcomes;
        public int MaxEntries { get; set; } = 100;
        /// <summary>true면 기록할 때마다 Console에 한 줄 남긴다(1층 완료 확인 "로그가 Console에서 문장으로 읽힌다").</summary>
        public bool LogToConsole { get; set; }

        /// <summary>Outcome 하나가 기록됨 (1층 → 2층).</summary>
        public event Action<Outcome> OutcomeRecorded;
        /// <summary>사람 하나가 Clue 하나를 봄 (사람 id, Clue). 1층 지각(N10)이 발행한다.</summary>
        public event Action<int, Clue> ClueRecorded;

        public void Record(Outcome outcome)
        {
            if (outcome == null)
            {
                return;
            }

            outcomes.Add(outcome);

            while (outcomes.Count > MaxEntries)
            {
                outcomes.RemoveAt(0);
            }

            if (LogToConsole)
            {
                Debug.Log("[Outcome] " + Describe(outcome));
            }

            OutcomeRecorded?.Invoke(outcome);
        }

        public void RecordClue(int humanId, Clue clue)
        {
            if (LogToConsole)
            {
                Debug.Log("[Clue] 사람 " + humanId + " — " + clue.Kind + " '" + clue.Name + "' (눈에 띔 " + clue.Salience.ToString("0.00") + ")");
            }

            ClueRecorded?.Invoke(humanId, clue);
        }

        /// <summary>Summary + 좋음/나쁨·중요도·목격자·직전에 본 것 — Console 한 줄.</summary>
        public static string Describe(Outcome outcome)
        {
            string clues = outcome.Clues.Count == 0 ? "없음" : string.Join(", ", outcome.Clues.ConvertAll(c => c.Name));
            return outcome.Summary
                + " [" + outcome.Domain + " " + (outcome.Good ? "좋음" : "나쁨")
                + ", 중요도 " + outcome.Stakes.ToString("0.0")
                + ", 목격 " + outcome.Witnesses.Count + "명"
                + (outcome.DivineInvolved ? ", 개입 관여" : "")
                + "] 직전에 본 것: " + clues;
        }
    }
}
