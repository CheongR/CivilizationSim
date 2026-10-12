# CivilizationSim

작은 부족에서 시작해 추장사회를 거쳐 국가로 전환하기까지의 인류사 발전을 재연하는 2D 문명 시뮬레이션 게임 (개인 게임 프로젝트).

> "내가 이런 선택들을 해왔더니 이런 문명이 되었다" — 플레이어의 선택이 성향으로 쌓이고, 쌓인 성향이 이후 선택지를 바꾼다.

## Unity 버전

`6000.5.2f1`

## 실행 방법

1. 저장소를 Clone한다.
2. Unity Hub에서 "프로젝트 추가" → Clone한 폴더를 선택해 연다.
3. Unity가 자동으로 지정된 에디터 버전을 설치하거나 찾도록 한다.

## 구현 범위

`부족 → 추장사회 → 국가 전환(종료)` — 국가 이후(제국·문명권)는 구현하지 않는다.
각 마일스톤 끝에서 처음부터 끝까지 플레이 가능한 빌드를 유지한다.

| 마일스톤 | 목표 | 종료 시 플레이 가능한 상태 | 상태 |
|---|---|---|---|
| **M1 부족 완성** | 부족 한 판이 사회 체제 선택까지 돌아간다 | 부족 성장 → 정복/흡수 → 사회 체제 선택 화면 | 🟡 진행 중 |
| **M2 추장사회** | 고른 체제로 정착지를 넓힌다 | 추장사회 운영 → 정착지 확장 | ⬜ |
| **M3 LOD 전환** | 개별 유닛과 통계가 섞여도 끊기지 않는다 | 개별 유닛 → 통계 혼합 운영 | ⬜ |
| **M4 국가 전환** | 국가가 되고, 그 문명의 역사를 읽는다 | 국가 체제 선택 + 문명의 연대기 | ⬜ |

## 현재 개발 단계 (2026-10-07)

**M1 진행 중.** 유닛이 스스로 일하는 기반은 완성됐고, 이제 이 게임의 핵심인 성향·권위·이벤트와 생계(수렵채집/농경) 시스템을 올리는 단계다.

**완료 (씬 연결 + Play 확인)**
- 타일 기반 랜덤 맵 (지형 7종), 자원 4종(식량/나무/돌/광석) 분포와 아이콘 표시
- Tick 기반 자율 작업 AI + 작업 우선순위 UI
- 부족 우선 구조 (부족 → 유닛 소속 → 정착지), 채집 자원의 부족 창고 적립
- 건물 3종(거주지/창고/작업장) 배치 · 공사 · 완공
- 유닛 선택 · 직접 명령, 배회 구역 지정, 카메라 엣지 스크롤/줌

**다음 순서**
구조화된 이벤트 로그 → 성향 3축 + 권위 → 생계 구분(수렵채집/농경) + 잉여 → 권위 → 식량 부패 → 도구 3단계 → 이벤트 발생기 → …

👉 전체 체크리스트: [`Docs/Progress.md`](Docs/Progress.md)

## 문서

| 문서 | 내용 |
|---|---|
| [`Docs/Progress.md`](Docs/Progress.md) | 마일스톤별 진행 체크리스트, 다음 할 일, 결정이 필요한 것 |
| [`Docs/TechNotes.md`](Docs/TechNotes.md) | 개발 철학, 시스템별 설계 의도 · 구현 방식 · 사용 기술 |
| [`Docs/DevLog.md`](Docs/DevLog.md) | 개발 로그(시간순) — 왜 이 구조를 택했는가, 무엇이 안 돼서 바꿨는가 |
| [`Docs/Design/StateTransitionPlan.md`](Docs/Design/StateTransitionPlan.md) | 국가 전환까지의 시스템 설계 (M1~M4) |
| [`Docs/Design/CivilizationVision.md`](Docs/Design/CivilizationVision.md) | 장기 비전과 설계 철학 |
| [`Docs/Design/UIControls.md`](Docs/Design/UIControls.md) | UI 구성 · 단축키 설계 |
| `CLAUDE.md` | 개발 규칙, 범위 정의, 상세 진행 기록 |

## 폴더 구조 요약

```
프로젝트루트/
├── Docs/
│   ├── DevLog.md
│   ├── Progress.md
│   ├── TechNotes.md
│   └── Design/        CivilizationVision, StateTransitionPlan, UIControls
└── Assets/
    ├── Scenes/
    ├── Scripts/
    │   ├── Core/         이벤트 로그, ID
    │   ├── Simulation/   SimulationClock, SimulationManager
    │   ├── Jobs/         Job, JobManager, JobAssignmentSystem, WorkPriorityManager
    │   ├── Society/      Tribe, Settlement, Building 계열 (+ 휴면 중인 Federation)
    │   ├── Unit/         Human, HumanManager, HumanMovementSystem, HumanViewManager
    │   ├── World/        WorldGenerator, TileData, ResourceOverlayManager,
    │   │                 CameraController, UnitSelector, UnitCommandController,
    │   │                 WanderAreaDesignator, BuildingPlacementController
    │   └── UI/           WorkPriorityUI, UnitInfoUI, BuildMenuUI, MapModeToggleUI, SimulationHud
    ├── Sprites/
    ├── Palletes/         (타일 팔레트 및 타일 에셋)
    ├── Settings/         (URP 설정 — Unity 템플릿 생성물, 건드리지 않음)
    └── Tilemap/
```

> 2026-07-25 이전에 존재했던 `Assets/_Project/` 구조는 폐기됐다. 새 스크립트는 위 7개 폴더(`Core`/`Simulation`/`Jobs`/`Society`/`Unit`/`World`/`UI`) 중 성격에 맞는 곳에 만든다. 자세한 규칙은 `CLAUDE.md` 13번 참고.
