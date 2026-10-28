namespace CivilizationSim.Core
{
    /// <summary>
    /// 이름 뒤에 붙는 조사(은/는, 이/가, 을/를)를 받침 유무로 고른다.
    /// 연출 문장("다온은 이상한 꿈을 꾸었다", "한결은 ...")이 이름마다 어색하지 않게 하려는 용도.
    /// 한글 음절이 아닌 글자(숫자 등)로 끝나면 받침 없음으로 취급한다.
    /// </summary>
    public static class KoreanText
    {
        public static bool HasFinalConsonant(string word)
        {
            if (string.IsNullOrEmpty(word))
            {
                return false;
            }

            char last = word[word.Length - 1];

            if (last < 0xAC00 || last > 0xD7A3)
            {
                return false;
            }

            return (last - 0xAC00) % 28 != 0;
        }

        public static string EunNeun(string word) => word + (HasFinalConsonant(word) ? "은" : "는");
        public static string IGa(string word) => word + (HasFinalConsonant(word) ? "이" : "가");
        public static string EulReul(string word) => word + (HasFinalConsonant(word) ? "을" : "를");
        public static string WaGwa(string word) => word + (HasFinalConsonant(word) ? "과" : "와");
        /// <summary>(으)로 — 받침이 없거나 ㄹ 받침이면 "로", 그 밖의 받침이면 "으로".</summary>
        public static string EuRo(string word)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            bool rieul = last >= 0xAC00 && last <= 0xD7A3 && (last - 0xAC00) % 28 == 8;
            return word + (HasFinalConsonant(word) && !rieul ? "으로" : "로");
        }
        /// <summary>"~이라/~라" — "아이를 솔이라 불렀다", "아라라 불렀다".</summary>
        public static string IRa(string word) => word + (HasFinalConsonant(word) ? "이라" : "라");
    }
}
