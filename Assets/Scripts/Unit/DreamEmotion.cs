namespace CivilizationSim.Unit
{
    /// <summary>
    /// 플레이어가 꿈으로 한 사람에게 심을 수 있는 감정 (GameConcept.md 4.3 "꿈", M0 확정 사항 7번).
    /// 효과 수치는 Jobs/BehaviorConfig에 있다 — 꿈은 명령이 아니라 행동 점수에 얹히는 가중치다.
    /// </summary>
    public enum DreamEmotion
    {
        None,
        Courage, // 용기: 먼 곳·위험한 일(사냥, 먼 채집) 점수 ↑, 탐색 반경 ↑
        Fear,    // 두려움: 정착지 근처에 머묾, 사냥 점수 ↓, 탐색 반경 ↓
        Anger,   // 분노: 작업 속도 ↑ (다툼은 M0에서는 연출만 — 아직 없음)
        Calm,    // 평온: 굶주림 증가 ↓
    }

    public static class DreamEmotionText
    {
        public static string DisplayName(DreamEmotion emotion)
        {
            switch (emotion)
            {
                case DreamEmotion.Courage: return "용기";
                case DreamEmotion.Fear: return "두려움";
                case DreamEmotion.Anger: return "분노";
                case DreamEmotion.Calm: return "평온";
                default: return "없음";
            }
        }

        /// <summary>꿈을 꾼 사람이 겪는 장면 — 연출 문장용.</summary>
        public static string Scene(DreamEmotion emotion)
        {
            switch (emotion)
            {
                case DreamEmotion.Courage: return "멀리 달려가는 사슴의 등을 쫓는 꿈";
                case DreamEmotion.Fear: return "어둠 속에서 무언가가 지켜보는 꿈";
                case DreamEmotion.Anger: return "타오르는 불 앞에서 주먹을 쥐는 꿈";
                case DreamEmotion.Calm: return "따뜻한 물에 몸을 담그는 꿈";
                default: return "";
            }
        }

        /// <summary>플레이어가 꿈을 고를 때 보는 효과 설명.</summary>
        public static string EffectHint(DreamEmotion emotion)
        {
            switch (emotion)
            {
                case DreamEmotion.Courage: return "먼 곳·위험한 일(사냥)에 나선다";
                case DreamEmotion.Fear: return "마을 근처에 머문다, 사냥을 피한다";
                case DreamEmotion.Anger: return "일을 거칠게, 빠르게 한다";
                case DreamEmotion.Calm: return "굶주림을 덜 느낀다";
                default: return "";
            }
        }
    }
}
