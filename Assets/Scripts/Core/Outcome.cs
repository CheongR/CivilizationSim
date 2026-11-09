using System.Collections.Generic;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 일어난 일이 어느 영역의 일인가 (3계층 개발 세부내역 N11). 2층의 기대(S1)가 영역별로 갱신된다.
    /// </summary>
    public enum OutcomeDomain
    {
        Food,
        Health,
        Safety,
    }

    /// <summary>Clue가 가리키는 대상의 종류 (N10·S2의 해석 틀이 이 종류마다 하나씩 있다).</summary>
    public enum ClueKind
    {
        Animal,
        Place,
        Dead,
        Object,
    }

    /// <summary>
    /// 사람이 본 사건 하나 (1층 → 2층, 3계층 개발 세부내역 "층 사이의 약속").
    /// 의미를 붙이지 않는다 — "무엇을 봤다"만 담고, 그것이 믿음이 되는지는 2B(S2)가 정한다.
    /// Salience는 사건 단위로만 매긴다(머문 시간을 쓰지 않는다 — N10).
    /// </summary>
    public struct Clue
    {
        public ClueKind Kind;
        /// <summary>종·장소·인물을 가리키는 ID 문자열(예: 동물이면 종 이름, 장소면 장소 ID).</summary>
        public string RefId;
        /// <summary>사람이 부르는 이름("흰 사슴", "동쪽 샘").</summary>
        public string Name;
        /// <summary>0~1, 이 사건이 얼마나 눈에 띄었나.</summary>
        public float Salience;
        public int Day;
        /// <summary>본 시각(Time.time). Outcome 직전 짧은 창을 고를 때 쓴다.</summary>
        public float Time;
    }

    /// <summary>
    /// 1층이 만든 "일어난 일" 하나 (1층 → 2층, N11). 좋았나 나빴나, 얼마나 중요했나, 누가 겪고 누가 봤나만 담는다.
    /// 2층은 이것을 받아 기대(S1)를 갱신하고 공을 돌릴 대상을 고른다(S2). 1층은 이 값으로 믿음을 직접 만들지 않는다.
    /// 3계층 문서는 struct로 적었지만 목록 필드가 있어 class로 둔다 — 구독자 사이에서 복사본이 갈라지지 않게.
    /// </summary>
    public class Outcome
    {
        public OutcomeDomain Domain;
        public bool Good;
        /// <summary>0~1, 얼마나 중요한 일이었나.</summary>
        public float Stakes;
        public int TribeId = SimulationIds.None;
        /// <summary>그 일을 겪은 사람(사냥꾼 등).</summary>
        public readonly List<int> Involved = new List<int>();
        /// <summary>그 일을 본 사람(겪은 사람 제외).</summary>
        public readonly List<int> Witnesses = new List<int>();
        /// <summary>직전 짧은 창 안에 겪은 사람·본 사람이 본 것(N10). 같은 대상은 하나만 남는다.</summary>
        public readonly List<Clue> Clues = new List<Clue>();
        /// <summary>
        /// 빙의 동물·꿈이 관여했는가 — 3층이 남긴 표시. 2층은 이 값으로 개입 여부를 알고(H5 자립도),
        /// 1층은 이 값을 판단에 쓰지 않는다.
        /// </summary>
        public bool DivineInvolved;
        public int Day;
        public float Time;
        /// <summary>사람이 읽는 한 줄("2일째, 다온이 사슴 사냥에 실패했다.") — Console·디버그용.</summary>
        public string Summary;
    }
}
