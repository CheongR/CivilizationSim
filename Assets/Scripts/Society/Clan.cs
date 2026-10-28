using System;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 씨족 (필수 24, GameConcept.md 7.5) — 부족 안의 혈연 묶음. 사람은 <c>Human.ClanId</c>로 소속되고 출생 시 어머니의 씨족을 잇는다.
    /// 결혼·족보·연애는 없다(4번 제외). 불만은 분열(필수 28)의 재료다.
    /// </summary>
    [Serializable]
    public class Clan
    {
        public int Id;
        public int TribeId;
        public string Name;
        /// <summary>불만(0~100). 지도자가 다른 씨족이면 오르고, 같은 씨족이면 내린다. 믿음 공유 깊이가 부족 평균보다 얕아도 오른다.</summary>
        public float Discontent;
        /// <summary>흡수로 들어온 씨족인가(다른 믿음을 가져왔다).</summary>
        public bool Absorbed;

        public Clan(int id, int tribeId, string name)
        {
            Id = id;
            TribeId = tribeId;
            Name = name;
        }
    }
}
