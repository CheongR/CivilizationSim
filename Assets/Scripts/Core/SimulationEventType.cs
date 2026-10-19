namespace CivilizationSim.Core
{
    /// <summary>
    /// 이벤트 로그 항목의 종류. M4 "문명의 연대기"가 이 값으로 사건을 분류해 서술형으로 엮는다.
    /// 아직 구현되지 않은 시스템(질병/계승/정복/분열 등)의 항목은 해당 시스템을 만들 때 추가한다 —
    /// 지금 전부 미리 만들어두지 않는다 (10번 규칙: 범위를 넘는 선반영 금지).
    /// </summary>
    public enum SimulationEventType
    {
        Generic,
        TribeFormed,
        SettlementFounded,
        GrainDiscovered,
        ToolTierAdvanced,
        // v2 M0 (2026-10-19)
        Possession,         // 신이 동물에 빙의함 / 빙의한 동물이 사냥당함
        Dream,              // 누군가 신이 보낸 꿈을 꿈
        Hunt,               // 사냥 성공
        StrangeExperience,  // 개입의 결과로 누군가 "이상한 일"을 겪음 (알아차림 전 단계)
        Noticed,            // 누군가 신을 알아차림 = 첫 믿음
        TrialSucceeded,
        TrialFailed,
    }
}
