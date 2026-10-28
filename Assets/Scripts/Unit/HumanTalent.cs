namespace CivilizationSim.Unit
{
    /// <summary>
    /// 숨은 재능 (GameConcept.md 7.9). 누구나 하나쯤 가지고 태어나고, 재능만으로는 인물이 되지 않는다 —
    /// 재능을 쓸 기회(위기)를 만나 행적이 쌓여야 드러난다.
    /// 종류는 컨셉 문서 목록 그대로 두되, 지금(M0) 효과가 있는 것은 지도력·언변·사냥 셋뿐이다(TrustConfig).
    /// 나머지는 해당 시스템(전투·착상·신탁·질병)이 생길 때 효과를 붙인다.
    /// </summary>
    public enum HumanTalent
    {
        None,
        Hunting,     // 사냥
        Fighting,    // 싸움
        Crafting,    // 손재주
        Speech,      // 언변
        Insight,     // 통찰
        Leadership,  // 지도력
        SignReading, // 신호 읽기
        Healing,     // 치유
    }

    /// <summary>재능의 등급. 대부분은 평범하고, 드물게 뛰어난 사람이 태어난다(7.9).</summary>
    public enum TalentGrade
    {
        Ordinary,
        Outstanding,
    }

    public static class HumanTalentText
    {
        public static string DisplayName(HumanTalent talent)
        {
            switch (talent)
            {
                case HumanTalent.Hunting: return "사냥";
                case HumanTalent.Fighting: return "싸움";
                case HumanTalent.Crafting: return "손재주";
                case HumanTalent.Speech: return "언변";
                case HumanTalent.Insight: return "통찰";
                case HumanTalent.Leadership: return "지도력";
                case HumanTalent.SignReading: return "신호 읽기";
                case HumanTalent.Healing: return "치유";
                default: return "없음";
            }
        }

        public static string DisplayName(HumanTalent talent, TalentGrade grade)
        {
            if (talent == HumanTalent.None)
            {
                return DisplayName(talent);
            }

            return grade == TalentGrade.Outstanding ? $"{DisplayName(talent)} (뛰어남)" : DisplayName(talent);
        }
    }
}
