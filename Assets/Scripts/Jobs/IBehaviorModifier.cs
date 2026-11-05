using CivilizationSim.Unit;

namespace CivilizationSim.Jobs
{
    /// <summary>
    /// 행동 가중치 슬롯 (2층 → 1층, 3계층 개발 세부내역 "층 사이의 약속"·코드 구조 규칙 2).
    /// 1층(작업 AI)은 이 인터페이스만 알고, 2층(규범·분배 규칙 등)이 구현해 JobAssignmentSystem에 등록한다.
    /// 등록된 것이 없으면 가중치는 0이고 1층은 기본 점수로 돈다.
    /// </summary>
    public interface IBehaviorModifier
    {
        /// <summary>
        /// 이 사람이 이 일을 할 때 점수에 더할 값(음수면 피함). targetId는 대상(짐승 id 등)이 정해진 판단일 때만 쓰고,
        /// 일 종류만 고를 때는 SimulationIds.None이다.
        /// </summary>
        float GetWeight(Human human, JobType job, int targetId);
    }
}
