# CivilizationSim

세계는 스스로 돌아가고, 플레이어는 지형과 환경을 읽어 원시 사회의 터전과 살아갈 방식을 정하며, 시대가 지난 뒤 후손의 세계에서 자신의 흔적을 발견하는 2D 문명 시뮬레이션 게임 (개인 게임 프로젝트).

## Unity 버전

`6000.5.2f1`

## 실행 방법

1. 저장소를 Clone한다.
2. Unity Hub에서 "프로젝트 추가" → Clone한 폴더를 선택해 연다.
3. Unity가 자동으로 지정된 에디터 버전을 설치하거나 찾도록 한다.
4. `Assets/Scenes/SampleScene.unity`를 열고 Play.

## 조작

| 입력 | 동작 |
|---|---|
| WASD / 방향키, 화면 가장자리, 휠 | 카메라 이동·줌 |
| Space / 1·2·3 | 일시정지 / 속도 1×·2×·3× |
| 화면 아래 개입 바 | 빙의(동물 클릭) · 꿈(사람 클릭 → 감정) · 가호 · 신탁 |
| 빙의 중 WASD, 오른쪽 클릭·Esc | 동물 이동, 빙의 해제 |
| 빙의 중 정착지 곁에서 Enter | 그 부족에 머문다 (시작 부족 고르기) |
| F4 | 기록창 펼치기 |

## 진행 상황

기준은 게임 의도 문서이고, 재설계 계획의 R0~R7 단계로 진행한다.

| 단계 | 내용 | 상태 |
|---|---|---|
| R0 | 문서 정리 | 완료 |
| **R1** | 지역 코어(물·토양·식생)를 게임 맵에 연결 | 다음 — 지역 코어와 식생은 headless로 구현됨 |
| R2 | 구역별 풍부도 | |
| R3 | 동물 개체 수와 계절 이동 | |
| R4 | 무리와 명령 (터·의존·땅에 손대기·살피기) | |
| R5 | 시대 전환과 흔적 발견 | |
| R6 | 세계 지도, 정찰, 이주, 분파 | |
| R7 | 사회 제도와 신앙(믿음·지도자·숙고) 다시 열기 | 9~10월 기획으로 만든 시스템이 켜진 채 동결돼 있음 |

모든 수치는 임시값이고, 지금까지의 확인은 Unity MCP로 한 Play 확인과 headless 실행이다.

## 문서

| 문서 | 내용 |
|---|---|
| [`Docs/Design/GameIntent.md`](Docs/Design/GameIntent.md) | 게임 의도 문서 — 무엇을 왜 만드는가 (최상위 기준) |
| [`Docs/Design/RedesignPlan.md`](Docs/Design/RedesignPlan.md) | 재설계 계획 — 목표 구조, 층 사이 약속, 작업 순서 R0~R7 |
| [`Docs/Progress.md`](Docs/Progress.md) | 현재 상태 — 다음 할 일, 씬 구성, 구현된 시스템, 확인 목록(임시안·임시값) |
| [`Docs/TechNotes.md`](Docs/TechNotes.md) | 시스템별 설계 의도 · 구현 방식 · 사용 기술 |
| [`Docs/DevLog.md`](Docs/DevLog.md) | 개발 기록(시간순) — 왜 이 구조를 택했는가, 무엇이 안 돼서 바꿨는가 |
| [`Docs/Design/UIControls.md`](Docs/Design/UIControls.md) | UI 구성 · 단축키 설계, 현재 화면 배치 |
| [`Docs/Design/SignPerception.md`](Docs/Design/SignPerception.md) | 징조 알아채기 규칙 |
| `Docs/Archive/` | 보관 — 기획서 v3, 구현 계획 0~6단계, 세부 설계 v2, 3계층 개발 세부내역 |
| `CLAUDE.md` | 역할, 설계 원칙, 결정 사항, 작업 규칙 |

## 폴더 구조 요약

```
프로젝트루트/
├── Docs/              Progress, TechNotes, DevLog, Design/, Archive/
└── Assets/
    ├── Scenes/        SampleScene.unity
    ├── Config/        ScriptableObject 튜닝 값 (+ Beliefs/ 믿음 내용)
    ├── Scripts/
    │   ├── Core/        이벤트 로그, 사건 기록, 믿음 태그, ID
    │   ├── Simulation/  시계·속도, 플레이어 개입(빙의·꿈·가호·신탁), 시작 부족 고르기, 위기, 시련·신격
    │   ├── Jobs/        작업 AI (Utility 점수), 지각
    │   ├── Society/     Tribe·정착지·건물, 믿음, 지도자·숙고, 씨족·인구·인물, 타 부족, 갈림길
    │   ├── Unit/        사람·동물 (데이터 / 이동 / 뷰)
    │   ├── World/       지역 코어(물·토양·식생), 맵 생성, 안개, 카메라, A*, 월드 연출
    │   └── UI/          패널, 공통 스타일
    ├── Sprites/
    ├── Palletes/      (타일 팔레트 및 타일 에셋)
    ├── Settings/      (URP 설정)
    └── Tilemap/
```

새 스크립트는 위 7개 폴더 중 성격에 맞는 곳에 만든다. 자세한 규칙은 `CLAUDE.md` 13번.
