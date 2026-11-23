using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 긴급 이벤트(UrgentEventSystem) — 게임을 멈추고 카메라를 사건 쪽으로 돌릴 사건의 범위. 전부 임시값.
    /// 사용자 결정(CLAUDE.md 6.1): 위기 예고·습격 직전, 큰 숙고의 시작. 멈춤은 플레이어가 풀 때까지.
    /// </summary>
    [CreateAssetMenu(fileName = "UrgentEventConfig", menuName = "CivilizationSim/Config/Urgent Event")]
    public class UrgentEventConfig : ScriptableObject
    {
        [Header("위기")]
        [Tooltip("시간 제한 위기의 첫 예고(늑대 울음)에서 멈춘다.")]
        [SerializeField] private bool pauseOnCrisisWarning = true;
        [Tooltip("습격까지 이 날 수가 남았을 때 한 번 더 멈춘다. 0이면 멈추지 않는다.")]
        [SerializeField, Min(0)] private int pauseDaysBeforeStrike = 1;

        [Header("큰 숙고")]
        [Tooltip("이 주제의 숙고가 시작되면 멈춘다(Deliberation.Topic). succession = 계승, challenge = 지도자 도전, split = 분열, crossroads = 갈림길, rival = 이웃 부족과의 관계. " +
                 "곡물 발견(grain)·질병(disease)은 넣지 않았다.")]
        [SerializeField] private string[] urgentDeliberationTopics = { };

        [Header("땅의 일 — 터·의존을 다시 정할 때")]
        [Tooltip("계절이 바뀌면 멈춘다(한 해에 네 번).")]
        [SerializeField] private bool pauseOnSeasonChange = true;
        [Tooltip("가뭄이 시작된 해의 첫날에 멈춘다.")]
        [SerializeField] private bool pauseOnDrought = true;
        [Tooltip("터 둘레(5×5구역)의 열매 달린 칸이 열매 자리의 이 비율 아래로 떨어지면 멈춘다(임시값). 0이면 멈추지 않는다.")]
        [SerializeField, Range(0f, 1f)] private float fruitLowShare = 0.08f;
        [Tooltip("열매가 이 비율 위로 돌아온 뒤에야 다음에 또 멈춘다(임시값).")]
        [SerializeField, Range(0f, 1f)] private float fruitRecoverShare = 0.3f;
        [Tooltip("정찰꾼이 사냥감 무리를 처음 보고 돌아왔을 때 멈춘다.")]
        [SerializeField] private bool pauseOnFirstHerd = true;

        public bool PauseOnSeasonChange => pauseOnSeasonChange;
        public bool PauseOnDrought => pauseOnDrought;
        public float FruitLowShare => fruitLowShare;
        public float FruitRecoverShare => fruitRecoverShare;
        public bool PauseOnFirstHerd => pauseOnFirstHerd;

        [Header("굶주림 (땅에서 오는 위기 — 임시안)")]
        [Tooltip("플레이어 부족의 창고에 먹을 것이 하나도 없는 날이 이만큼 이어지면 멈춘다. 0이면 멈추지 않는다. 먹을 것이 다시 생긴 뒤에야 다음에 또 멈춘다.")]
        [SerializeField, Min(0)] private int pauseAfterHungryDays = 3;
        [Tooltip("그때 1층 사건 기록(Outcome)에 남기는 굶주림의 중요도(0~1).")]
        [SerializeField, Range(0f, 1f)] private float hungerStakes = 0.9f;

        public int PauseAfterHungryDays => pauseAfterHungryDays;
        public float HungerStakes => hungerStakes;
        public bool PauseOnCrisisWarning => pauseOnCrisisWarning;
        public int PauseDaysBeforeStrike => pauseDaysBeforeStrike;

        public bool IsUrgentTopic(string topic)
        {
            if (string.IsNullOrEmpty(topic) || urgentDeliberationTopics == null)
            {
                return false;
            }

            for (int i = 0; i < urgentDeliberationTopics.Length; i++)
            {
                if (urgentDeliberationTopics[i] == topic)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
