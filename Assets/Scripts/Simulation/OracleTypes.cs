using CivilizationSim.Core;
using CivilizationSim.Unit;

namespace CivilizationSim.Simulation
{
    /// <summary>신탁에 담는 상징 (GameConcept.md 4.3 "신탁 — 상징 조합"). M1 첫 버전은 네 가지(임시).</summary>
    public enum OracleSymbol
    {
        Beast, // 짐승
        Fire,  // 불
        Water, // 물
        Sky,   // 하늘
    }

    /// <summary>
    /// 해석자가 상징 조합에서 읽어내는 뜻. 플레이어는 뜻을 고르지 못한다 — 상징을 보낼 뿐이고, 무엇으로 읽힐지는 해석 테이블이 정한다(4.5).
    /// </summary>
    public enum OracleIntent
    {
        None,
        Hunt,   // 사냥하라
        Fight,  // 맞서라
        Seek,   // 멀리 찾아라
        Wait,   // 견뎌라
        Gather, // 거두어라
        Unite,  // 함께하라
    }

    public static class OracleText
    {
        public static string Symbol(OracleSymbol symbol)
        {
            switch (symbol)
            {
                case OracleSymbol.Beast: return "짐승";
                case OracleSymbol.Fire: return "불";
                case OracleSymbol.Water: return "물";
                case OracleSymbol.Sky: return "하늘";
                default: return "";
            }
        }

        public static string Intent(OracleIntent intent)
        {
            switch (intent)
            {
                case OracleIntent.Hunt: return "사냥하라";
                case OracleIntent.Fight: return "맞서라";
                case OracleIntent.Seek: return "멀리 찾아라";
                case OracleIntent.Wait: return "견뎌라";
                case OracleIntent.Gather: return "거두어라";
                case OracleIntent.Unite: return "함께하라";
                default: return "";
            }
        }

        public static string Style(InterpreterStyle style)
        {
            switch (style)
            {
                case InterpreterStyle.Shaman: return "무당";
                case InterpreterStyle.Diviner: return "점술가";
                default: return "";
            }
        }

        /// <summary>상징이 플레이어의 개입 태그로서 갖는 것 — 부족이 이런 태그를 믿으면 신탁이 싸진다(4.2).</summary>
        public static BeliefTag SymbolTags(OracleSymbol symbol)
        {
            switch (symbol)
            {
                case OracleSymbol.Beast: return BeliefTag.Animal;
                case OracleSymbol.Fire: return BeliefTag.Crisis;
                case OracleSymbol.Water: return BeliefTag.Land;
                case OracleSymbol.Sky: return BeliefTag.Sky;
                default: return BeliefTag.None;
            }
        }

        /// <summary>뜻이 지지하는 믿음 태그(해석 가중치)와 숙고 방향.</summary>
        public static BeliefTag IntentTags(OracleIntent intent)
        {
            switch (intent)
            {
                case OracleIntent.Hunt: return BeliefTag.Hunt | BeliefTag.Deer | BeliefTag.Bird;
                case OracleIntent.Fight: return BeliefTag.Rule | BeliefTag.Crisis;
                case OracleIntent.Seek: return BeliefTag.Bird | BeliefTag.Animal;
                case OracleIntent.Wait: return BeliefTag.Crisis | BeliefTag.Community;
                case OracleIntent.Gather: return BeliefTag.Land | BeliefTag.Sharing;
                case OracleIntent.Unite: return BeliefTag.Community | BeliefTag.Ancestor;
                default: return BeliefTag.None;
            }
        }

        public static DeliberationLean IntentLean(OracleIntent intent)
        {
            switch (intent)
            {
                case OracleIntent.Hunt: return DeliberationLean.Bold | DeliberationLean.Tradition;
                case OracleIntent.Fight: return DeliberationLean.Aggressive | DeliberationLean.Bold;
                case OracleIntent.Seek: return DeliberationLean.Bold | DeliberationLean.Change;
                case OracleIntent.Wait: return DeliberationLean.Cautious;
                case OracleIntent.Gather: return DeliberationLean.Cautious | DeliberationLean.Change;
                case OracleIntent.Unite: return DeliberationLean.Peaceful;
                default: return DeliberationLean.None;
            }
        }
    }
}
