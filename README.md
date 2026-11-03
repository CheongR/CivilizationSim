# CivilizationSim

사람들에게 직접 명령하지 못하는 신이, 한 문명이 함께 믿는 것을 자원 삼아 꿈과 빙의와 신탁과 가호로 그 문명을 이끄는 2D 문명 시뮬레이션 게임 (개인 게임 프로젝트).

> "이 사람들이 믿는 것을 이렇게 써왔더니, 이런 문명이 되었다" — 신의 개입은 사람들의 해석을 거쳐 그들 스스로의 결정이 되고, 그 결과가 믿음으로 쌓여 다음 결정을 바꾼다.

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
| F4 | 기록창 펼치기 |

## 구현 범위

기획은 부족에서 세계적 영향력까지이고, 구현은 **구현 계획 0~6단계**로 나눠 단계마다 가설 하나를 플레이로 검증한다.

| 단계 | 이름 | 상태 |
|---|---|---|
| 0 | 기존 프로토타입 점검 | 완료 |
| **1** | 부족이 살아 움직이는 최소 순환 | 구현 완료 — 사람 검증 플레이 전 |
| 2 | 믿음과 현실의 상호작용 (핵심 재미 검증) | 일부 구현 |
| 3 | 가시적 성장 | 일부 구현 |
| 4 | 지도자와 집단 운영 | 일부 구현 |
| 5 | 다른 집단과의 교류와 갈등 | 일부 구현 |
| 6 | 국가 이후 | 일부(갈림길·신격) 구현 |

모든 수치는 임시값이고, 지금까지의 확인은 Unity MCP로 한 Play 확인이다.

👉 체크리스트: [`Docs/Progress.md`](Docs/Progress.md)

## 문서

| 문서 | 내용 |
|---|---|
| [`Docs/Design/CivilizationVision.md`](Docs/Design/CivilizationVision.md) | 게임 기획서 v3 — 무엇을 만드는가 (최상위 기준) |
| [`Docs/Design/StateTransitionPlan.md`](Docs/Design/StateTransitionPlan.md) | 구현 계획 — 0~6단계, 단계별 검증 질문 |
| [`Docs/Design/GameConcept.md`](Docs/Design/GameConcept.md) | 세부 설계 보관 (v2) |
| [`Docs/Design/UIControls.md`](Docs/Design/UIControls.md) | UI 구성 · 단축키 설계, 현재 화면 배치 |
| [`Docs/Progress.md`](Docs/Progress.md) | 단계별 체크리스트, 다음 할 일 |
| [`Docs/ReviewList.md`](Docs/ReviewList.md) | 임시안·임시값 확인 목록 |
| [`Docs/TechNotes.md`](Docs/TechNotes.md) | 개발 철학, 시스템별 설계 의도 · 구현 방식 · 사용 기술 |
| [`Docs/DevLog.md`](Docs/DevLog.md) | 개발 로그(시간순) — 왜 이 구조를 택했는가, 무엇이 안 돼서 바꿨는가 |
| `CLAUDE.md` | 개발 규칙, 범위, 현재 상태(씬 구성·구현된 시스템) |

## 폴더 구조 요약

```
프로젝트루트/
├── Docs/              DevLog, Progress, ReviewList, TechNotes, Design/
└── Assets/
    ├── Scenes/        SampleScene.unity
    ├── Config/        ScriptableObject 튜닝 값 (+ Beliefs/ 믿음 내용)
    ├── Scripts/
    │   ├── Core/        이벤트 로그, 믿음 태그, ID
    │   ├── Simulation/  시계·속도, 신의 개입(빙의·꿈·가호·신탁), 위기, 시련·신격
    │   ├── Jobs/        작업 AI (Utility 점수)
    │   ├── Society/     Tribe·정착지·건물, 믿음, 지도자·숙고, 씨족·인구·인물, 타 부족, 갈림길
    │   ├── Unit/        사람·동물 (데이터 / 이동 / 뷰)
    │   ├── World/       맵 생성, 안개, 카메라, A*, 월드 연출
    │   └── UI/          패널, 공통 스타일
    ├── Sprites/
    ├── Palletes/      (타일 팔레트 및 타일 에셋)
    ├── Settings/      (URP 설정)
    └── Tilemap/
```

새 스크립트는 위 7개 폴더 중 성격에 맞는 곳에 만든다. 자세한 규칙은 `CLAUDE.md` 13번.
