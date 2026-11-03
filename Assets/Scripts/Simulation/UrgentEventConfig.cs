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
        [SerializeField] private string[] urgentDeliberationTopics = { "succession", "challenge", "split", "crossroads", "rival" };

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
