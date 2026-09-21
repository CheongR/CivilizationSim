# CivilizationSim

부족 → 도시 → 국가로 이어지는 인류사 발전을 재연하는 2D 문명 시뮬레이션 게임 (개인 포트폴리오 프로젝트).

## Unity 버전

`6000.5.2f1`

## 실행 방법

1. 저장소를 Clone한다.
2. Unity Hub에서 "프로젝트 추가" → Clone한 폴더를 선택해 연다.
3. Unity가 자동으로 지정된 에디터 버전을 설치하거나 찾도록 한다.

## 현재 개발 단계

3개월 프로토타입(부족 파트) 진행 중. 아래는 `CLAUDE.md` 4번 필수 구현 목록 19항목 기준 체크리스트다. (마지막 갱신: 2026-09-19)

### ✅ 완료 (씬 연결 + Play 확인됨)

- [x] 타일 기반 랜덤 맵 생성 — `WorldGenerator`, 지형 7종
- [x] Tick 기반 자율 작업 AI — `JobAssignmentSystem`
- [x] 작업 우선순위 시스템 + UI — `WorkPriorityManager`/`WorkPriorityUI`
- [x] 자원 운반 및 창고 — 채집한 자원이 `Tribe.StoredFood`/`StoredWood`로 적립

### 🟡 부분 완료

- [ ] 부족민 유닛 생성 및 이동(경로 탐색) — 생성·이동은 됨, 단 **직선 이동만** 구현. 물/산이 통행 불가가 되는 시점에 A* 도입 예정
- [ ] 자원 수집(식량, 나무, 돌, 광석) — 식량/나무만 구현. 돌/광석과 "채광" 작업 종류는 미착수
- [ ] 이벤트 로그 / 현재 상황 확인 UI — `SimulationHud.cs` 코드는 작성됐지만 씬에 연결 안 됨(Play 확인 전)

### ⬜ 미착수

- [ ] 안개(미탐색 지역) 및 시야 확장
- [ ] 건물 3종 설치(거주지/창고/작업장)
- [ ] 도구 3단계(석기→청동기→철기)
- [ ] 인구 성장 — 보류 중(늘어나는 조건 미정, 아래 참고)
- [ ] 타 부족 3~5개(수치 시뮬레이션)
- [ ] 부족 간 관계도
- [ ] 회유 / 정복
- [ ] 성향 3축 + 신앙 1종
- [ ] 권위(Authority)
- [ ] 이벤트 발생기
- [ ] 사회 체제 선택 전환 화면(엔딩) — **일정이 밀려도 절대 자르지 않는 부분**

### ➕ 스펙엔 없지만 이미 구현된 부가 기능

개별 유닛 선택/직접 명령, 배회 구역 지정, 카메라 엣지 스크롤/줌, 정착지 마커, 나무 자원 시각화

### 결정이 필요한 것

- Tick 주기(0.5초 검토 중)
- 인구 성장 방식(늘어나는 조건 — 만족도? 식량 여유? 거주지 유무?)
- 관계도 수치 범위와 증감 규칙
- 회유의 구체적 성공 조건
- 부족 파트 종료 조건(인구? 흡수 부족 수? 도구 단계?)
- 사회 체제 종류와 해금 조건
- 성향 증감 수치 밸런스
- 기후·지형별 건축 양식을 플레이어가 고르는지 환경이 자동 결정하는지

자세한 설계 방향과 진행 기록은 `CLAUDE.md`와 `Docs/DevLog.md` 참고.

## 폴더 구조 요약

```
프로젝트루트/
├── Docs/
│   ├── DevLog.md
│   └── Design/
└── Assets/
    ├── Scenes/
    ├── Scripts/
    │   ├── Core/         SimulationEvent, SimulationEventLog, SimulationIds
    │   ├── Simulation/   SimulationClock, SimulationManager
    │   ├── Jobs/         Job, JobManager, JobStatus, JobType
    │   ├── Society/      Tribe, TribeManager, TribeRelationState,
    │   │                 Settlement, SettlementManager, Federation, FederationManager
    │   ├── Unit/         Human, HumanManager, HumanState
    │   ├── World/        TileData, TileType, WorldGenerator
    │   └── UI/           SimulationHud
    ├── Sprites/
    ├── Palletes/         (타일 팔레트 및 타일 에셋)
    ├── Settings/         (URP 설정 — Unity 템플릿 생성물, 건드리지 않음)
    └── Tilemap/
```

> 2026-07-25 이전에 존재했던 `Assets/_Project/` 구조는 폐기됐다. 새 스크립트는 위 7개 폴더(`Core`/`Simulation`/`Jobs`/`Society`/`Unit`/`World`/`UI`) 중 성격에 맞는 곳에 만든다. 자세한 규칙은 `CLAUDE.md` 13번 참고.
