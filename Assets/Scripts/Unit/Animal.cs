using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// 야생 동물 한 마리의 순수 데이터 (Human과 같은 데이터/뷰 분리 — 그리는 건 AnimalViewManager).
    /// Position은 타일 좌표계의 실수 위치(정수 = 타일 한 칸, 화면에는 +0.5로 칸 중앙에 그린다 — Human과 동일).
    ///
    /// 빙의(<see cref="IsPossessed"/>) 중에는 AI 대신 플레이어 입력이 이동을 정한다.
    /// 사람(Human)에는 이런 입력 경로가 없다 — 직접 조작은 동물에만 허용된다(CLAUDE.md 3번 원칙 3).
    /// </summary>
    public class Animal
    {
        public int Id;
        public int SpeciesIndex;
        public int HerdId;
        public Vector2 Position;
        public bool IsAlive = true;

        public bool HasTarget;
        public Vector2Int Target;
        public bool IsFleeing;
        /// <summary>활동 시간이 아니라 쉬는 중(N5).</summary>
        public bool IsResting;
        /// <summary>자는 중 — 활동 시간대가 아닌 동안의 가운데 짧은 구간(AnimalSpeciesConfig.offPeriodSleepShare).</summary>
        public bool IsSleeping;
        /// <summary>먹이를 쫓는 중(N5).</summary>
        public bool IsHunting;

        /// <summary>특이 개체 — 영묘한 짐승(AnimalSpecies.SacredName). 사람들이 보기만 해도 이상하게 여기고, 굶주릴 때만 사냥한다.</summary>
        public bool IsSacred;
        /// <summary>무리의 우두머리 — 다른 무리 짐승이 이 짐승 곁을 따라다닌다(은빛 늑대).</summary>
        public bool IsAlpha;

        public bool IsPossessed;
        /// <summary>빙의 중 플레이어가 누르고 있는 방향(정규화 전). PossessionSystem이 매 프레임 넣는다.</summary>
        public Vector2 PossessInput;
        /// <summary>마지막으로 빙의가 끝난 시각(Time.time). "플레이어가 이끌던 무리였다"를 판정할 때 쓴다.</summary>
        public float LastPossessedTime = float.NegativeInfinity;

        public Vector2Int Tile => new Vector2Int(Mathf.RoundToInt(Position.x), Mathf.RoundToInt(Position.y));

        public Animal(int id, int speciesIndex, int herdId, Vector2 position)
        {
            Id = id;
            SpeciesIndex = speciesIndex;
            HerdId = herdId;
            Position = position;
        }

        public bool WasPossessedWithin(float seconds)
        {
            return IsPossessed || Time.time - LastPossessedTime <= seconds;
        }
    }
}
