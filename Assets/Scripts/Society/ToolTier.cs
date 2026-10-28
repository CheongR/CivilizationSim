namespace CivilizationSim.Society
{
    /// <summary>필수 9 "도구 3단계" — 직선 구조(분기 없음). 숫자 순서가 진행 순서와 같다.</summary>
    public enum ToolTier
    {
        Stone,
        Bronze,
        Iron
    }

    public static class ToolTierText
    {
        public static string Name(ToolTier tier)
        {
            switch (tier)
            {
                case ToolTier.Bronze: return "청동";
                case ToolTier.Iron: return "쇠";
                default: return "돌";
            }
        }
    }
}
