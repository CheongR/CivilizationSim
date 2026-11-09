namespace CivilizationSim.Core
{
    /// <summary>계절 4개 (3계층 개발 세부내역 N3). 순서가 곧 흐름이다.</summary>
    public enum Season
    {
        Spring,
        Summer,
        Autumn,
        Winter,
    }

    /// <summary>계절 이름과 계절이 바뀔 때의 문장.</summary>
    public static class SeasonText
    {
        public const int Count = 4;

        public static string Name(Season season)
        {
            switch (season)
            {
                case Season.Spring: return "봄";
                case Season.Summer: return "여름";
                case Season.Autumn: return "가을";
                default: return "겨울";
            }
        }

        public static string ArrivalLine(Season season)
        {
            switch (season)
            {
                case Season.Spring: return "눈이 녹고 봄이 왔다.";
                case Season.Summer: return "볕이 길어졌다. 여름이다.";
                case Season.Autumn: return "풀이 마르기 시작했다. 가을이다.";
                default: return "찬바람이 분다. 겨울이 왔다.";
            }
        }
    }
}
