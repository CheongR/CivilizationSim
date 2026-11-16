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
        /// 일 종류만 고를 때는 SimulationIds.None이다. 대상이 정해진 판단에서 float.NegativeInfinity를 돌려주면 1층은 그 대상을 고르지 않는다.
        /// </summary>
        float GetWeight(Human human, JobType job, int targetId);
    }

    /// <summary>
    /// 사람의 몸짓에 곱해지는 값의 출처 (2층 → 1층). 점수에 더하는 값은 IBehaviorModifier, 곱하는 값은 이 슬롯으로 받는다.
    /// 지도자인지, 무엇을 믿는지는 2층의 일이라 1층은 이 인터페이스만 안다. 등록된 것이 없으면 1층은 배율 없이 돈다.
    /// </summary>
    public interface IBehaviorScale
    {
        /// <summary>이 사람이 꾼 꿈의 효과 세기.</summary>
        float GetDreamStrength(Human human, BehaviorConfig config);
        /// <summary>이 사람이 이 종의 짐승을 어떻게 여기는가 — 따라갈 점수와 신호를 쌓는 속도에 곱한다.</summary>
        float GetAnimalRegard(Human human, AnimalSpecies species);
        /// <summary>이 사람이 짐승의 신호를 얼마나 잘 보는가.</summary>
        float GetSignAttention(Human human, BehaviorConfig config);
    }
}
