namespace CivilizationSim.Unit
{
    /// <summary>
    /// 부족민 이름 목록. 연출 문장과 연대기가 "유닛 #3" 대신 이름으로 사람을 부르게 한다(M0 확정 사항 11번).
    /// 아직 씨족·출생이 없어 같은 이름이 겹치지 않게만 한다 — 목록을 다 쓰면 뒤에 숫자를 붙인다.
    /// 이름은 튜닝 수치가 아니라 콘텐츠라 Config 대신 여기 둔다. 문화권별 이름은 타 부족이 생길 때 다시 본다.
    /// </summary>
    public static class HumanNames
    {
        private static readonly string[] Names =
        {
            "다온", "아라", "누리", "한결", "미르", "가람", "솔", "하늬", "도담", "라온",
            "여울", "나래", "온새", "시내", "보라", "단비", "마루", "이솔", "별하", "바다",
        };

        public static string ForId(int id)
        {
            int index = id % Names.Length;
            int round = id / Names.Length;
            return round == 0 ? Names[index] : Names[index] + (round + 1);
        }
    }
}
