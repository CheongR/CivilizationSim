using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>눈에 띄는 장소의 종류 (3계층 개발 세부내역 N2).</summary>
    public enum LandmarkKind
    {
        Spring,
        Cave,
        GreatTree,
        GreatRock,
        /// <summary>죽은 이를 두는 자리. 땅이 만든 곳이 아니라 부족이 관습에 따라 잡은 곳이다 — 지도를 만들 때는 놓지 않는다.</summary>
        Grave,
    }

    /// <summary>
    /// 맵의 눈에 띄는 장소 하나. 의미를 담지 않는다 — 사람이 보면 Clue가 되고, 무엇을 뜻하는지는 2층이 정한다.
    /// Id는 게임 내내 유지된다(이후 성소·신전이 이 자리를 물려받을 수 있다).
    /// </summary>
    public class Landmark
    {
        public int Id;
        public LandmarkKind Kind;
        public string Name;
        public Vector2Int Position;
    }
}
