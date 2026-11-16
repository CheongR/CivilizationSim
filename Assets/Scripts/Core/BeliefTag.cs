using System;

namespace CivilizationSim.Core
{
    /// <summary>
    /// 믿음 내용과 플레이어의 개입에 붙는 태그 (GameConcept.md 6.3). 개입의 태그가 그 문명이 믿는 내용의 태그와 맞을수록
    /// 싸고 강하다(4.2 효율 규칙). 여러 개를 함께 붙일 수 있어서 [Flags].
    ///
    /// 정체성·제도 계열(기원~시민)은 M1에서 쓰지 않지만 컨셉 10.2 "지금 구조에서 미리 열어둘 것" 2번대로 자리만 둔다.
    /// </summary>
    [Flags]
    public enum BeliefTag
    {
        None = 0,
        Animal = 1 << 0,    // 동물
        Deer = 1 << 1,      // 사슴
        Hunt = 1 << 2,      // 사냥
        Dream = 1 << 3,     // 꿈
        Sky = 1 << 4,       // 하늘
        Ancestor = 1 << 5,  // 조상
        Land = 1 << 6,      // 땅
        Sickness = 1 << 7,  // 병
        Rule = 1 << 8,      // 통치
        Sharing = 1 << 9,   // 분배
        Crisis = 1 << 10,   // 위기
        Community = 1 << 11, // 함께함
        Bird = 1 << 12,     // 새 (2026-10-21)
        Wolf = 1 << 13,     // 늑대 (2026-10-30, 1단계 위기)
        // 정체성·제도 계열 (국가 이후, 자리만)
        Origin = 1 << 16,   // 기원
        Lineage = 1 << 17,  // 혈통
        Virtue = 1 << 18,   // 덕
        Law = 1 << 19,      // 법
        Citizen = 1 << 20,  // 시민
    }
}
