using System;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 숙고의 선택지가 어느 쪽 마음에 기대는가 (GameConcept.md 4.4). 플레이어의 개입은 선택지를 직접 고르지 않고 이 방향을 기울인다 —
    /// 용기의 꿈 → 과감, 두려움 → 신중, 분노 → 공격, 평온 → 화평. 믿음 내용도 이 방향에 편향을 준다(BeliefContentDefinition.LeanBias).
    /// 여러 개를 함께 붙일 수 있어서 [Flags].
    /// </summary>
    [Flags]
    public enum DeliberationLean
    {
        None = 0,
        Bold = 1 << 0,       // 과감 — 멀리, 크게, 위험을 무릅씀
        Cautious = 1 << 1,   // 신중 — 지키고, 기다림
        Aggressive = 1 << 2, // 공격 — 힘으로 해결
        Peaceful = 1 << 3,   // 화평 — 달래고, 함께함
        Change = 1 << 4,     // 변화 — 새것을 받아들임
        Tradition = 1 << 5,  // 전통 — 하던 대로
    }

    public static class DeliberationLeanText
    {
        public static string DisplayName(DeliberationLean lean)
        {
            switch (lean)
            {
                case DeliberationLean.Bold: return "과감";
                case DeliberationLean.Cautious: return "신중";
                case DeliberationLean.Aggressive: return "공격";
                case DeliberationLean.Peaceful: return "화평";
                case DeliberationLean.Change: return "변화";
                case DeliberationLean.Tradition: return "전통";
                default: return "";
            }
        }
    }
}
