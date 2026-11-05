namespace CivilizationSim.Unit
{
    /// <summary>
    /// 특수 유닛의 역할 (GameConcept.md 4.13 "특수 유닛은 역할이다", CLAUDE.md 7번). 지도자는 부족당 한 자리라 Tribe.LeaderId에 두고,
    /// 여러 명일 수 있는 역할은 여기 둔다. 플레이어가 역할을 지정하는 입력 경로는 없다(3번 원칙 5) — 사회가 정한다.
    /// </summary>
    public enum HumanRole
    {
        None,
        Interpreter, // 해석자 — 신호를 읽는 자(무당·점술가)
    }

    /// <summary>해석자의 방식 (4.3). 문명의 믿음이 정한다 — 꿈을 믿는 부족은 목소리를 듣는 무당, 징조를 믿는 부족은 징후를 읽는 점술가.</summary>
    public enum InterpreterStyle
    {
        None,
        Shaman,  // 목소리형 — 영의 말을 전한다
        Diviner, // 징후형 — 하늘과 짐승의 징후를 읽는다
    }
}
