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
        Possession,         // 플레이어가 동물에 빙의함 / 빙의한 동물이 사냥당함
        Dream,              // 누군가 플레이어가 보낸 꿈을 꿈
        DreamSent,          // 플레이어가 오늘 밤 누군가의 꿈에 감정을 심음(꿈은 다음날 아침 — 플레이어 행동의 즉시 확인, 2026-10-28)
        Hunt,               // 사냥 성공
        StrangeExperience,  // 개입의 결과로 누군가 "이상한 일"을 겪음 (알아차림 전 단계)
        Noticed,            // 누군가 플레이어를 알아차림("무언가 있다"). 2026-10-21부터 첫 믿음 내용은 BeliefBorn
        TrialSucceeded,
        TrialFailed,
        // 지도자 (2026-10-21)
        Deed,               // 행적 — 집단 내 신뢰도가 오르거나 내려간 일(사냥 성공·실패)
        LeaderChosen,       // 부족의 첫 지도자
        LeaderReplaced,     // 지도자가 바뀜(죽음·신뢰 역전). ⚠ M1에서 계승 사건으로 바뀜
        // 공통된 믿음 (2026-10-21)
        BeliefBorn,         // 믿음 내용이 생겨남 — 첫 믿음은 M0의 종료 조건
        BeliefConfirmed,    // 같은 일이 다시 일어나 믿음이 확인됨
        BeliefForgotten,    // 오래 확인되지 않아 잊힘
        CrisisOvercome,     // 며칠의 굶주림을 함께 넘김
        // 부족 자율 건설 (2026-10-28)
        BuildingPlanned,    // 부족이 무언가를 짓기로 정함(나무가 모자라 모으는 중)
        BuildingStarted,    // 공사 시작
        BuildingCompleted,  // 건물이 섬
        // 가호 (2026-10-28)
        Blessing,           // 플레이어가 한 사람에게 가호를 내림
        BlessingSucceeded,  // 가호를 받은 사람이 눈에 띄게 성공함
        BlessingFailed,     // 가호가 아무 성공 없이 끝남 / 가호를 받은 채 죽음
        BeliefBetrayed,     // 믿음의 배신 — 기대가 어긋나 믿음이 깎임
        // 부족의 숙고 (2026-10-28)
        DeliberationStarted,  // 사건이 일어나 부족이 의논하기 시작함(기본 결정으로 기욺)
        DeliberationResolved, // 부족이 정함 — Decision에 고른 선택지 키, Interpretation에 플레이어의 개입 기록
        // 해석자·신탁 (2026-10-28)
        InterpreterBorn,    // 신호를 읽는 자(무당·점술가)가 나타남
        Oracle,             // 신탁이 해석됨 — Interpretation에 뜻과 그렇게 읽힌 이유
        ProphecyFulfilled,  // 신탁이 이루어짐 — Interpretation에 공이 돌아간 곳 (빗나가면 BeliefBetrayed)
        // 인구 (2026-10-28)
        Birth,              // 아이가 태어남
        // 씨족·질병·계승 (2026-10-28)
        ClanFormed,         // 부족이 씨족으로 나뉨 / 새 씨족이 생김
        FellSick,           // 병에 걸림
        DiedOfSickness,     // 병으로 죽음
        LeaderDied,         // 지도자가 죽어 계승 숙고가 시작됨
        // 인물 (2026-10-28)
        FigureRecognized,   // 사회가 누군가를 주요 인물로 인정함
        // 타 부족 (2026-10-28)
        RivalDiscovered,    // 타 부족을 알게 됨
        Conciliation,       // 선물·회유
        Conquest,           // 정복 — Decision에 win/lose
        Absorption,         // 다른 부족 사람들이 들어옴(새 씨족)
        TribeSplit,         // 씨족이 떠나 새 부족이 됨
        // 신격·시련 확장 (2026-10-28)
        RankUp,             // 신격이 오름
        PowerChosen,        // 권능을 고름
        TrialStarted,       // 새 시련(관문/위기/선택)이 생김
        // 사회 체제 갈림길 (2026-10-28, 추장사회 입구)
        CrossroadsOpened,   // 갈림길이 열려 체제 숙고가 시작됨
        SocialSystemChosen, // 부족이 체제를 정함 — Decision에 체제 키
        // 지도자 도전 (2026-10-30, GameConcept.md 4.14 ①)
        LeaderChallenged,   // 도전 사건이 끝남 — Decision에 success/fail
        // 1단계 최소 순환 (2026-10-30)
        Starved,            // 굶어 죽음
        TribeWipedOut,      // 플레이어 부족이 전멸함 — 게임 오버
        CrisisWarned,       // 시간 제한 위기의 첫 징후(예고)
        CrisisAverted,      // 위기를 막음 — Interpretation에 어떻게
        CrisisStruck,       // 위기가 닥침 — Changes에 피해
        DeliberationTilted, // 플레이어의 개입(꿈·가호·신탁)이 숙고를 기울임 — Intervention에 개입 종류, Decision에 지금 앞선 선택지 키
        SeasonChanged,      // 계절이 바뀜
        TribeChosen,        // 플레이어가 시작 부족 가운데 하나에 머물기로 함(부족 고르기) — TribeId에 그 부족
        Scouting,           // 부족의 정찰꾼이 사냥감 무리를 봄 / 사냥패가 그쪽으로 떠남
    }
}
