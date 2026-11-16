using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 꿈 — 한 사람에게 감정을 심는다 (GameConcept.md 4.3, M0 확정 사항 7번. M0는 감정 4종만, 기억·착상은 M1).
    ///
    /// 흐름: 플레이어가 꿈을 보낸다(믿음 소모 — "꿈은 뜻이 있다"를 믿는 부족이면 싸다) → 그날 밤 <see cref="Human.PendingDream"/> → 다음날 아침
    /// <see cref="Human.ActiveDream"/>이 되어 DreamDurationDays 동안 행동 점수에 가중치를 얹는다(JobAssignmentSystem).
    /// "꿈은 다음날 결과가 보인다"(4.3) — 하루가 실제 15초라 개입 후 30초 안에 변화가 보인다(공통 위험 신호 기준).
    ///
    /// 꿈은 명령이 아니다. 꾼 사람은 자기 상황대로 행동한다 — 용기의 꿈을 꿔도 근처에 사냥감이 없으면 사냥하지 않는다.
    /// 그 결과가 좋았는지는 AwarenessSystem이 본다.
    /// </summary>
    public class DreamSystem : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        /// <summary>꿈이 실제로 꿔진 순간(다음날 아침). UI 연출과 알아차림(꿈 하나당 보상 한 번)이 쓴다.</summary>
        public event Action<Human> DreamReceived;
        /// <summary>플레이어가 꿈을 보낸 순간(그날 밤에 심음) — 기록창·연출이 "개입이 들어갔다"를 바로 보여 준다.</summary>
        public event Action<Human, DreamEmotion> DreamSent;

        private void Awake()
        {
            if (godManager == null)
            {
                godManager = FindAnyObjectByType<GodManager>();
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }

            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }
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
        }

        /// <summary>지금 꿈 한 번의 비용 — 기본 비용에 "꿈" 태그 믿음 내용의 할인이 붙는다(GameConcept.md 4.2).</summary>
        public int Cost
        {
            get
            {
                if (godManager == null || godManager.Config == null)
                {
                    return 0;
                }

                int cost = godManager.GetCost(godManager.Config.DreamCost, BeliefTag.Dream);
                DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();
                return divinity != null && divinity.HasPower(DivinePower.GentleDreams)
                    ? Mathf.Max(1, Mathf.RoundToInt(cost * (1f - divinity.Config.DreamCostReduction)))
                    : cost;
            }
        }

        /// <summary>보낼 수 없는 이유. 보낼 수 있으면 null.</summary>
        public string GetBlockReason(Human human, DreamEmotion emotion)
        {
            if (human == null || !human.IsAlive)
            {
                return "꿈을 보낼 사람을 먼저 고르세요";
            }

            if (emotion == DreamEmotion.None)
            {
                return "꿈의 내용을 고르세요";
            }

            if (human.PendingDream != DreamEmotion.None)
            {
                return $"{KoreanText.EunNeun(human.Name)} 이미 오늘 밤 꿀 꿈이 있다";
            }

            if (godManager == null || !godManager.CanAfford(Cost))
            {
                return "믿음이 모자란다";
            }

            return null;
        }

        public bool TrySendDream(Human human, DreamEmotion emotion)
        {
            int cost = Cost;

            if (GetBlockReason(human, emotion) != null || !godManager.TrySpend(cost))
            {
                return false;
            }

            human.PendingDream = emotion;
            simulationManager?.RecordEvent(new SimulationEvent(simulationManager.CurrentDay, SimulationEventType.DreamSent,
                $"당신은 오늘 밤 {human.Name}의 꿈에 {KoreanText.EulReul(DreamEmotionText.DisplayName(emotion))} 심었다. 내일 아침 깨어난다.",
                tribeId: human.TribeId, humanId: human.Id,
                intervention: DivineInterventionType.Dream, interventionTargetId: human.Id,
                interpretation: DreamEmotionText.DisplayName(emotion),
                changes: new[] { new SimulationEventChange("Belief", -cost) }));
            DreamSent?.Invoke(human, emotion);
            return true;
        }

        private void HandleDayAdvanced(int day)
        {
            if (humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive)
                {
                    continue;
                }

                // 어제 꿈의 효과가 먼저 줄어들고, 그다음 오늘 밤 꿈이 새로 시작된다 — 새 꿈이 하루를 온전히 갖도록.
                if (human.ActiveDream != DreamEmotion.None && --human.DreamDaysLeft <= 0)
                {
                    human.ActiveDream = DreamEmotion.None;
                    human.DreamDaysLeft = 0;
                }

                if (human.PendingDream == DreamEmotion.None)
                {
                    continue;
                }

                human.ActiveDream = human.PendingDream;
                human.PendingDream = DreamEmotion.None;
                human.DreamDaysLeft = godManager != null && godManager.Config != null ? godManager.Config.DreamDurationDays : 1;

                simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.Dream,
                    $"{KoreanText.EunNeun(human.Name)} 이상한 꿈을 꾸었다 — {DreamEmotionText.Scene(human.ActiveDream)}.",
                    tribeId: human.TribeId, humanId: human.Id,
                    intervention: DivineInterventionType.Dream, interventionTargetId: human.Id,
                    interpretation: DreamEmotionText.DisplayName(human.ActiveDream)));

                DreamReceived?.Invoke(human);
            }
        }
    }
}
