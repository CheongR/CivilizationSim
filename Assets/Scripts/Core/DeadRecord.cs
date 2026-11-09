using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Core
{
    /// <summary>사람이 죽은 까닭 (3계층 개발 세부내역 N8).</summary>
    public enum DeathCause
    {
        Starvation,
        Sickness,
        War,
        WolfAttack,
    }

    /// <summary>
    /// 죽은 사람의 기록 (N8). 사람이 죽은 뒤에도 남아, 이후 조상·무덤·전승의 재료가 된다. 의미를 담지 않는다.
    /// 족보 시스템은 만들지 않는다(CLAUDE.md 4번 제외) — 부모·배우자·자녀의 id만 적어 둔다.
    /// </summary>
    public class DeadRecord
    {
        public int HumanId;
        public string Name;
        public int TribeId;
        public int ClanId;
        public int Day;
        public Vector2Int Position;
        public DeathCause Cause;
        public int MotherId;
        public int FatherId;
        public int SpouseId;
        public readonly List<int> ChildIds = new List<int>();
    }
}
