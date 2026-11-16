namespace CivilizationSim.Core
{
    /// <summary>
    /// 플레이어의 개입 수단 (GameConcept.md 4.3). 이벤트 로그에 "어떤 개입이 이 사건과 관련되어 있는가"를
    /// 남기는 데 쓰인다 — 신앙 형성(개입 패턴 → 해석)과 문명의 연대기가 이 기록을 읽는다.
    /// None은 플레이어가 관여하지 않은 사건(부족 결성, 정착지 건설 등).
    /// </summary>
    public enum DivineInterventionType
    {
        None,
        Possession, // 빙의 — 동물
        Dream,      // 꿈 — 한 사람
        Oracle,     // 신탁 — 샤먼·신관을 통해 부족 전체 (M1)
        Blessing,   // 가호 — 한 사람의 능력을 기간 한정으로 올림 (M1, 2026-10-28)
    }
}
