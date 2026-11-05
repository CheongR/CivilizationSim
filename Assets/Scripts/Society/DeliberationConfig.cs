using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족의 숙고(GameConcept.md 4.4) 튜닝 수치 한곳. **전부 임시값**(13장 "숙고 시간 길이, 숙고 중 자동 일시정지 여부" 미확정).
    /// 자동 일시정지는 하지 않는다(Claude 임시 결정) — 플레이어가 지켜보다 끼어드는 감각을 살리려고. 배너와 숙고 창으로만 알린다.
    /// </summary>
    [CreateAssetMenu(fileName = "DeliberationConfig", menuName = "CivilizationSim/Config/Deliberation")]
    public class DeliberationConfig : ScriptableObject
    {
        [Header("숙고 기간")]
        [Tooltip("사건이 일어나고 부족이 정하기까지의 날 수(하루 = SimulationClock.realSecondsPerDay, 15초).")]
        [SerializeField, Min(1)] private int defaultDays = 3;

        [Header("자연 점수")]
        [Tooltip("믿음 내용이 선택지의 믿음 태그와 맞을 때: 강도/100 x 이 값.")]
        [SerializeField, Min(0f)] private float beliefTagWeight = 2f;
        [Tooltip("믿음 내용의 LeanBias가 선택지의 방향과 맞을 때: 강도/100 x 이 값.")]
        [SerializeField, Min(0f)] private float beliefLeanWeight = 1.5f;

        [Header("플레이어의 기울기")]
        [Tooltip("숙고 중 누군가 꿈을 꾸면 그 감정 방향으로 더하는 양(꿈 세기를 곱함).")]
        [SerializeField, Min(0f)] private float dreamTilt = 1f;
        [Tooltip("지도자의 꿈·가호는 이만큼 곱한다 — 숙고에서 지도자의 의견이 가장 무겁다(4.13).")]
        [SerializeField, Min(1f)] private float leaderTiltMultiplier = 2.5f;
        [Tooltip("숙고 중 지도자에게 가호를 내리면 그 가호의 방향으로 더하는 양(가호 세기를 곱함).")]
        [SerializeField, Min(0f)] private float blessingTilt = 1.5f;

        [Header("지도자의 권위")]
        [Tooltip("플레이어의 기울기 때문에 결과가 부족의 자연스러운 뜻과 달라지면, 지도자가 이만큼 권위를 써서 밀어붙인다. 모자라면 부족은 따르지 않는다(6.2).")]
        [SerializeField, Min(0f)] private float overrideAuthorityCost = 3f;

        [Header("야생 곡물 발견 (첫 숙고 주제)")]
        [Tooltip("첫 시련을 넘긴 뒤, 부족 식량이 인구 x 이 값 미만이면 사람들이 야생 곡물을 눈여겨본다.")]
        [SerializeField, Min(0f)] private float grainDiscoveryFoodPerPerson = 4f;
        [Tooltip("농경을 받아들이지 않았으면 이 날 수가 지난 뒤 다시 야생 곡물을 눈여겨본다 — 한 번의 결정으로 농경이 영영 닫히지 않게(필수 20 '둘 다 끝까지 유효한 길').")]
        [SerializeField, Min(1)] private int grainRediscoveryDays = 30;

        [Header("숙고 창 — 마음의 해상도")]
        [Tooltip("부족 어른 가운데 믿음을 나눈 사람(Human.IsBeliever)이 이 비율 이상이면 선택지마다 기울기를 말로 보여 준다. " +
                 "모자라면 가장 기운 쪽만 흐릿하게 보인다. 정확한 비율(%)은 어느 경우에도 보여 주지 않는다.")]
        [SerializeField, Range(0f, 1f)] private float clearViewBelieverShare = 0.5f;
        [Tooltip("1·2위 선택지의 몫 차이가 이보다 작으면 '의견이 팽팽하다'로 보여 준다.")]
        [SerializeField, Range(0f, 0.5f)] private float closeRaceShare = 0.08f;

        public float ClearViewBelieverShare => clearViewBelieverShare;
        public float CloseRaceShare => closeRaceShare;
        public int DefaultDays => defaultDays;
        public float BeliefTagWeight => beliefTagWeight;
        public float BeliefLeanWeight => beliefLeanWeight;
        public float DreamTilt => dreamTilt;
        public float LeaderTiltMultiplier => leaderTiltMultiplier;
        public float BlessingTilt => blessingTilt;
        public float OverrideAuthorityCost => overrideAuthorityCost;
        public float GrainDiscoveryFoodPerPerson => grainDiscoveryFoodPerPerson;
        public int GrainRediscoveryDays => grainRediscoveryDays;
    }
}
