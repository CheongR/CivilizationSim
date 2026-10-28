# 기술 노트 — 개발 철학 · 구현 방식 · 기술

> `Docs/DevLog.md`가 **시간순** 기록(그날 무엇을 했고 왜 바꿨나)이라면, 이 문서는 **시스템별** 정리다.
> "이 시스템은 어떤 생각으로 설계했고, 어떻게 구현했고, 어떤 기술을 썼고, 무엇과 맞바꿨나"를 한곳에서 읽을 수 있게 한다.
> 시스템이 완성되거나 구조가 바뀔 때마다 해당 항목을 **덮어써서 최신 상태로 유지**한다 (경위는 DevLog에 남는다).
>
> 기록 규칙은 `CLAUDE.md` 10번 10항 참고. 각 항목의 내용은 `CLAUDE.md` 8번에서 Play로 확인된 것만 적는다.

---

## 1. 개발 철학

### 1.1 게임 설계 철학
> 2026-10-19 v2(신의 시점)로 갱신, 2026-10-21 v2 2·3차 개정(믿음·지도자 / 인물·체제·국가 이후)으로 다시 갱신. 원문 `Docs/Design/GameConcept.md`.

- **"이 사람들이 믿는 것을 이렇게 써왔더니, 이런 문명이 되었다."** 플레이어는 사람에게 직접 명령하지 못하는 신이다. 그 문명이 함께 믿는 것을 빌려 신호(빙의·꿈·가호·신탁)를 보내면 사람들이 **해석**해 스스로 결정하고, 그 해석이 **믿음 내용**으로 쌓여 이후 결정의 방향과 개입 비용을 바꾸는 순환 구조. (`GameConcept.md` 2, 3, 4.5, 6.3)
- **믿음은 문명의 것이다.** 신의 자원(믿음)은 신을 믿는 힘이 아니라 구성원들이 함께 믿는 것의 힘이다. 사람들이 신을 끝내 몰라도 신은 움직일 수 있고, 그 문명이 이미 믿는 것과 **맞게 쓰면 싸고 강하고 쓴 것보다 많이 돌아오며**, 어긋나게 쓰면 비싸고 믿음을 갉아먹는다. 신의 실력은 "그 문명의 믿음의 언어로 말하는 것"이다. (4.2, 4.6, 원칙 13)
- **믿음에는 분류가 없다.** 토테미즘 같은 카테고리 대신 역사에서 생긴 구체적인 믿음 내용("흰 사슴은 굶주림에서 사람을 구한다")이 출처와 함께 쌓인다. 믿음은 출처를 보여야 한다. (6.3, 원칙 14)
- **신도 문명을 결정하지 않는다.** 신은 결정을 기울일 뿐이고, 결정의 무게가 가장 큰 사람은 **지도자**다. 지도자도 직접 조종할 수 없다(꿈·가호로만). 지도자의 권위가 모자라면 부족은 따르지 않는다. (4.4, 4.13)
- **인물은 신이 만들지 않는다.** 평민 가운데서 재능·기회·명성으로 인물이 나타나고, 신은 발견하고 키울 뿐이다. 신이 아무것도 안 해도 인물은 나와야 한다. (7.9, 원칙 16)
- **믿음은 묶는 힘이다.** 공통된 믿음이 클수록 더 큰 집단을 묶는다 — 씨족을 넘어 공유되는 믿음이 추장사회의, 정착지를 넘어 공유되는 믿음이 국가의 조건이다. 믿음은 시야와 정보 해상도이기도 하다. (6.3, 4.8, 9.1)
- **환경은 결과를 강제하지 않고 가능성과 제약만 준다.** 같은 지형에서도 개입과 결정에 따라 다른 문명이 나와야 한다.
- **정답 문명은 없다.** 수렵채집/농경, 정복/회유가 모두 끝까지 유효한 길이어야 한다. 시련 실패도 게임을 끝내지 않는다.
- **해석의 어긋남은 이해할 수 있어야 한다.** 신호가 잘못 읽혔을 때 왜 그렇게 읽혔는지(해석자의 성격, 이미 믿는 것, 상황)가 보여야 하고, 무작위처럼 느껴지면 안 된다. (12장 게임적 허용 기준)
- **새 시스템의 판단 기준**: "단순 수치 보너스인가, 아니면 다른 시스템과 인과관계를 만드는가?" (`Docs/Design/CivilizationVision.md` 11번) + "신의 개입이 해석을 거쳐 결과로 이어지는가, 사람에게 직접 명령하는 경로를 만들고 있지 않은가?" + "그 문명의 믿음 내용과 연결되는가, 신이 인물이나 믿음을 직접 정하는 경로를 만들고 있지 않은가?" (`GameConcept.md` 12장 원칙 11~16)

### 1.2 아키텍처 원칙
- **좌표계 불변** — 200×200 타일 좌표가 세계의 유일한 기준. 도시·영토·국가는 이 위에 레이어를 얹는다. 단계가 바뀌어도 맵은 하나다.
- **Tribe 구조 통일** — 플레이어 부족과 타 부족은 같은 `Tribe` 클래스, 차이는 `IsPlayerControlled` 플래그 하나. 이 덕분에 부족 분열(유닛 → 수치 Tribe), LOD 전환(개별 유닛 → 통계)이 "새 시스템"이 아니라 "같은 구조 안에서 표현 방식만 바꾸기"가 된다.
- **시뮬레이션 해상도(LOD) 분리** — 사회적 속성(자원·성향·관계도)은 부족 레벨, 개인은 "몸" 정보만. 그래서 개인을 통계로 바꿔도 사회 상태는 잃지 않는다.
- **단순함 우선, 그러나 막다른 임시 코드는 피한다** — 디자인 패턴을 미리 쌓지 않되, 다음 단계를 막는 가정(단일 정착지 하드코딩 등)은 넣지 않는다.

### 1.3 개발 프로세스
- **씬 배선은 한 번에 하나씩** — 스크립트 하나를 연결하고 눈/Console로 확인한 뒤 다음 것을 연결한다. 컴파일 성공은 동작을 보장하지 않는다. "이동이 안 되는 원인이 경로 탐색인지 작업 AI인지" 헷갈리지 않으려고 직선 이동 → A* 순서도 지킨다.
- **문서를 공유 상태로 사용** — 여러 PC·여러 세션(Claude Code / Claude web)이 같은 프로젝트를 다루므로 `CLAUDE.md` 8번 + `Progress.md`가 진행 상태의 단일 출처다. 문서와 실제 씬이 어긋났을 때 실제로 버그가 났고(2026-09-14 컴포넌트 중복 연결), 이후 씬 연결 지시 전에 `.unity` 파일을 먼저 검색하는 규칙을 만들었다.
- **마일스톤마다 끝까지 플레이 가능한 빌드** — 기능을 넓게 펼치기보다 매 단계에서 시작~결말이 닫힌 루프를 유지한다.

---

## 2. 시스템별 노트

> 템플릿: **설계 의도** / **구현 방식** / **사용 기술** / **트레이드오프·대안** / **관련 파일** / **DevLog**

### 2.1 Tick 기반 자율 작업 AI
- **설계 의도**: 모든 유닛이 매 프레임 판단하지 않는다. 유닛이 100명으로 늘어나도 판단 비용이 프레임에 묶이지 않게 한다.
- **구현 방식**: `JobAssignmentSystem`이 `tickInterval`마다 할 일 없는 유닛에게 Job을 배정. `JobManager`가 Job을 생성·예약(같은 자원에 두 명이 몰리지 않게)하고, 작업 우선순위 순서대로 작업 종류를 하나씩 시도해 가장 가까운 대상을 고른다. 우선순위가 꺼진 작업 종류는 Job 자체를 만들지 않는다. (v1의 플레이어 직접 명령 오버라이드와 우선순위 편집 UI는 2026-10-19 v2로 삭제 — 지금 우선순위는 씬에 저장된 부족 기본값)
- **사용 기술**: Tick 루프(MonoBehaviour `Update` + 누적 시간), 상태 머신(`HumanState`), Job 예약 방식
- **트레이드오프**: Tick 주기는 미확정 — 값이 `tickInterval` 한 곳에만 있어 나중에 바꾸는 비용이 작게 만들어 뒀다.
- **▶ v2**: 다음 단계에서 "기본 점수 + 신의 가중치" 합산 후 정렬하는 가벼운 Utility로 바꾼다(2026-10-19 결정).
- **관련 파일**: `Jobs/JobAssignmentSystem.cs`, `Jobs/JobManager.cs`, `Jobs/WorkPriorityManager.cs`
- **DevLog**: 2026-09-08, 2026-09-09("안 움직인다" = 버그가 아니라 밸런스 문제), 2026-09-11

### 2.2 데이터와 뷰 분리 (Human / HumanViewManager)
- **설계 의도**: 시뮬레이션 데이터(`Human`)를 Unity GameObject와 분리해, 나중에 개인을 통계로 바꾸거나(LOD) 화면 밖 유닛을 그리지 않을 때 시뮬레이션을 건드리지 않게 한다.
- **구현 방식**: `Human`은 순수 C# 데이터(좌표·체력·배고픔·소속·작업). `HumanViewManager`가 이를 읽어 `SpriteRenderer` GameObject를 만들고 위치를 동기화. `Human.Position`(타일 좌표)은 **도착 시에만** 갱신하고, 이동 중 보간 좌표는 뷰가 따로 읽어 부드럽게 그린다 — 시뮬레이션은 언제나 정수 타일 좌표 기준.
- **사용 기술**: 데이터-뷰 분리(MVC의 Model/View), 보간 이동
- **관련 파일**: `Unit/Human.cs`, `Unit/HumanViewManager.cs`, `Unit/HumanMovementSystem.cs`

### 2.3 결정론적 자원 분포 (노이즈 영역 + 타일 해시)
- **설계 의도**: "환경이 선택지를 만든다"가 성립하려면 자원이 뭉쳐 있어야 한다(광맥 근처에 정착할지가 의미 있는 선택). 같은 시드면 같은 맵이 나와야 한다.
- **구현 방식**: 2단계. ① fractal noise로 "영역"(숲, 광맥 지대)을 먼저 정하고 ② 그 영역 안에서만 타일 좌표 해시로 듬성듬성 자원을 배치. 자원마다 해시 salt를 달리해 식량/나무 패턴이 겹치지 않게 했다. 광석은 돌과 같은 노이즈에 더 높은 임계값을 적용해 "큰 광맥의 노다지 구역"에만 나온다.
- **사용 기술**: Perlin 기반 fractal noise, 좌표 해시(결정론적 난수), 임계값 계층화
- **트레이드오프**: 밀도만 낮추는 방식은 이미 시도했지만, 위치가 전역에 고르게 무작위라는 문제는 그대로였다 → 영역을 먼저 뭉치는 방식으로 바꿈.
- **관련 파일**: `World/WorldGenerator.cs`, `World/TileData.cs`, `World/ResourceOverlayManager.cs`
- **DevLog**: 2026-09-11, 2026-09-22(광맥 분포, 씬 직렬화 값 함정)

### 2.4 부족 우선 구조 (Tribe-first)
- **설계 의도**: 성향·권위·자원·관계도가 붙을 곳이 정착 전부터 필요하고, 타 부족은 정착지 없이 수치로만 존재해야 하며, 정착지를 다 잃어도 부족은 남아야 한다.
- **구현 방식**: `부족 생성(게임 시작) → 유닛 소속 → 정착지 부착` 순서. `TribeManager.CreateTribe` / `AssignHumanToTribe` / `AttachSettlement`. 채집한 자원은 사람의 소속 부족 창고에 적립.
- **트레이드오프**: 정착지가 부족을 만들던 예전 방식(`TryCreateTribeForSettlement`)을 삭제. 플레이어 부족 판정은 아직 "처음 만든 부족"이라는 임시 규칙(타 부족 도입 시 교체 예정).
- **관련 파일**: `Society/Tribe.cs`, `Society/TribeManager.cs`, `Society/SettlementManager.cs`, `Simulation/SimulationManager.cs`
- **DevLog**: 2026-07-25, 2026-09-08

### 2.5 건물: 부품 × 재료 구조
- **설계 의도**: 건물 비용을 고정값으로 두지 않고, 재료가 늘어나도 같은 구조를 재사용할 수 있게 한다.
- **구현 방식**: 부품(기초/골조/벽/지붕)별 재료 조합이 비용·공사량·내구도·화재저항을 결정. 크기는 `Building.GetFootprint` 한 곳에서 정의(거주지·창고 1×1, 작업장 2×2) — 비용·공사량은 차지 타일 수에 비례, 내구도·화재저항은 단위 면적당 값. 배치 시 재료 차감 + Build Job 생성 → 완공 처리.
- **사용 기술**: 데이터 카탈로그(`BuildingMaterialCatalog`), 배치 미리보기(가능/불가 색 표시), Job 시스템 재사용
- **트레이드오프**: 지금 재료는 나무 하나뿐이라 과한 구조처럼 보일 수 있지만, 사용자가 확장형을 직접 선택. 자유 건설·부품별 UI는 범위 밖으로 미룸. 배치 가능 범위는 타일 소유권 대신 기존 배회 구역을 재사용.
- **관련 파일**: `Society/Building*.cs`, `World/BuildingPlacementController.cs`, `UI/BuildMenuUI.cs`
- **DevLog**: 2026-09-22

### 2.6 코드로 만드는 UI·아이콘
- **설계 의도**: Editor에서 손으로 만든 UI 오브젝트를 드래그로 연결하는 방식이 실제 버그 두 건(패널 크기 오입력, 토글 중복 생성)을 낳았다. 연결 지점을 줄인다.
- **구현 방식**: 빈 Panel 하나만 씬에 두고 버튼·텍스트는 코드가 생성(`SimulationHud`, `UnitInfoUI`, `EventModalUI`). 자원·건물 아이콘도 이미지 파일 없이 16×16 텍스처를 코드로 그린다(아트는 로직 완성 후 교체).
- **사용 기술**: uGUI 런타임 생성, `Texture2D` 픽셀 생성, 별도 Tilemap 레이어 오버레이
- **관련 파일**: `UI/*.cs`, `World/ResourceOverlayManager.cs`, `Society/BuildingViewManager.cs`

### 2.7 믿음 — 문명의 자원과 믿음 내용 (2026-10-21 v2.3로 다시 씀)
- **설계 의도**: 믿음은 신의 것이 아니라 문명의 것이다(원칙 13). 사람들이 무언가를 함께 믿는 힘이 신의 유일한 행동 자원이고, 신은 그것을 빌려 쓴다 — 사람들이 신을 몰라도 쓸 수 있다. 믿음에는 분류가 없고(원칙 14) 역사에서 생긴 문장(믿음 내용)이 출처와 함께 쌓인다. 그 문명이 이미 믿는 것과 맞게 쓰면 싸고 강하다(4.2).
- **구현 방식**: 크기는 `Tribe.BeliefPool`(float), 내용은 `Tribe.BeliefContents`(`BeliefContent` = SO 정의 + 강도·생긴 날·이유·마지막 확인 날). `GodManager`는 플레이어 부족의 믿음을 빌려 쓰는 창구 — `GetCost(기본 비용, BeliefTag)`가 태그가 맞는 믿음 중 가장 싼 배율(강도 비례 보간)을 곱한다. 어떤 믿음이 생길지는 계기 + 개입 태그로 고른다(`BeliefConfig.FindByOrigin(계기, 태그)` — 새가 이끈 사냥이면 새의 믿음, 신이 몰고 온 사슴 무리면 사슴의 믿음). `BeliefSystem`이 증감을 맡는다: 하루마다 땅의 기운 + 믿음 내용별 전승(강도 비례) + 위기 극복 판정 + 망각(오래 확인 안 되면 약해지다 사라짐), `AwarenessSystem.ExperienceGained`를 받아 알아차린 순간 믿음 내용 탄생, 이미 있으면 확인(강도·믿음 ↑, 하루 한 번). 첫 시련은 `BeliefBorn`(신의 개입에서 생긴 믿음만)으로 판정.
- **사용 기술**: ScriptableObject(정의 1개 = 에셋 1개, `BeliefConfig`가 목록), [Flags] enum 태그 교집합, C# 이벤트 체인, 구조화 로그(`BeliefBorn`/`BeliefConfirmed`/`BeliefForgotten`/`CrisisOvercome`)
- **트레이드오프**: 무엇이 생길지는 지금 개입 종류 → 믿음 내용 1:1이다 — 해석 테이블(M1)이 생기면 해석자·문화·상황 가중치로 바꾼다. 확산·충돌·변형과 공유 범위(씨족·정착지)는 아직 없다. 개인의 `Human.Belief`는 "공통된 믿음을 공유하는 깊이"로 의미가 바뀌어 시야·마음의 해상도·알아차림의 기준으로만 쓴다. 다른 신 대비용 `Tribe.WorshipTargetId`는 유지 여부 미정.
- **관련 파일**: `Society/BeliefSystem.cs`, `Society/BeliefConfig.cs`, `Society/BeliefContentDefinition.cs`, `Society/BeliefContent.cs`, `Core/BeliefTag.cs`, `Society/Tribe.cs`, `Simulation/GodManager.cs`, `Simulation/AwarenessSystem.cs`, `Simulation/TrialSystem.cs`, `Assets/Config/Beliefs/`
- **DevLog**: 2026-10-19, 2026-10-21

### 2.8 행동 점수 + 신의 가중치 (가벼운 Utility)
- **설계 의도**: 신은 사람에게 명령하지 못한다(원칙 3). 개입은 "무엇을 할지"를 정하지 않고 각 선택지의 매력을 기울일 뿐이다 — 용기의 꿈을 꿔도 사냥감이 없으면 사냥하지 않는다.
- **구현 방식**: `JobAssignmentSystem`이 유휴인 사람마다 작업 종류별 점수 = 기본 점수(`WorkPriorityManager` 우선순위 1→3, 2→2, 3→1, 사냥은 `HuntBaseScore`) + 굶주림 보정 + 꿈 가중치(`GetScoreModifier`)를 매기고 높은 순으로 시도한다. 꿈은 점수뿐 아니라 탐색 반경도 바꾼다(용기 +, 두려움 −). 채집 기준점은 정착지라서 사람들이 마을 밖으로 흘러가지 않는다 — 멀리 나가는 건 꿈이 할 일. 사냥감 감지도 같은 기준점(정착지)에서 직선 거리로 잰다(`HuntDetectRadius` 12, 용기의 꿈 +`CourageHuntRadiusBonus` 10). 사람 위치 기준이면 나무하러 나간 사람이 그 자리에서 반경만큼 더 봐서, 신이 이끌지 않아도 먼 사슴 무리에 닿는다. 조건: `HuntDetectRadius` < 사슴 최소 거리(19) − 사슴 배회 반경(4).
- **사용 기술**: 점수 정렬(안정 정렬로 동점은 원래 순서 유지), ScriptableObject `BehaviorConfig`
- **트레이드오프**: 행동 트리·GOAP 대신 점수 합산만 쓴다. 작업 종류가 적은 M0~M1에는 충분하고, 신의 가중치를 "점수 하나 더하기"로 표현할 수 있어 해석 계층을 붙이기 쉽다. 작업이 늘면 고려 요소별 곡선(Response Curve)으로 확장.
- **관련 파일**: `Jobs/JobAssignmentSystem.cs`, `Jobs/BehaviorConfig.cs`, `Jobs/WorkPriorityManager.cs`, `Simulation/DreamSystem.cs`
- **DevLog**: 2026-10-19, 2026-10-20

### 2.9 믿음 기반 시야 (3단계 안개)
- **설계 의도**: 신은 믿는 자를 통해서만 본다(원칙 4). 누군가 믿기 시작하면 세상이 넓어진다 — 시야 자체가 믿음의 보상이다. 단 **플레이어 정착지 중심 30칸(임시)은 늘 보인다**(2026-10-20 사용자 결정) — 첫 신도 전에는 성소 밖으로 나간 사람이 화면에서 사라져 누구에게 꿈을 보낼지 관찰조차 할 수 없었다. 같은 날 "초반에만 정착민 주변 2칸 / 정착지 14칸"을 거쳐, 시간 변화 없는 정착지 기준 시야로 정리했다. 믿지 않는 정착민 개인은 시야를 주지 않는다.
- **구현 방식**: 맵 크기 텍스처 한 장(픽셀 1 = 타일 1)을 `SpriteRenderer`로 덮고, `refreshInterval`마다 "지금 보임"을 "본 적 있음"으로 내린 뒤 시야 근원(성소·정착지·빙의 동물·믿는 자) 주변만 다시 찍어 `SetPixels32` 한 번으로 반영한다. 유닛·동물 뷰는 안개 위에 그려지지 않고 각 뷰 매니저가 `FogOfWar.IsVisible`로 숨긴다. `UnitSelector`도 안 보이는 사람은 고르지 못한다.
- **사용 기술**: `Texture2D` + `Color32[]` 버퍼, Point 필터
- **트레이드오프**: Tilemap 4만 칸 대신 텍스처 한 장이라 싸다. 지금은 모든 근원을 주기마다 다시 계산한다 — 7번 원칙("이동한 근원만 갱신")은 믿는 자가 늘어 비용이 보일 때 적용.
- **관련 파일**: `World/FogOfWar.cs`, `Simulation/GodConfig.cs`(시야 반경, `SettlementSightRadius`), `Unit/HumanViewManager.cs`, `Unit/AnimalViewManager.cs`
- **지도자 (2026-10-21)**: 플레이어 부족의 지도자는 믿든 안 믿든 항상 시야의 근원(`GodConfig.LeaderSightRadius` 8, 믿는 자이기도 하면 넓은 쪽). "믿는 자"는 이제 "공통된 믿음을 깊이 공유하는 사람"(`Human.Belief`)으로 읽는다.
- **DevLog**: 2026-10-19, 2026-10-20

### 2.10 빙의 — 동물 AI를 플레이어 입력으로 갈아끼우기
- **설계 의도**: 유일한 직접 조작이자 즉시 결과가 보이는 개입. 사람에게는 이런 입력 경로를 만들지 않는다.
- **구현 방식**: `Animal`은 `Human`과 같은 데이터/뷰 분리. `AnimalManager`가 배회·무리·도주 AI를 돌리다가 빙의 중인 동물만 AI 대신 WASD 입력으로 움직이고, 같은 무리는 빙의된 동물을 따라온다(사슴 무리를 사냥꾼 쪽으로 유도). `PossessionSystem`이 시작 비용·시간당 소모·종료 조건(시간·신력·우클릭/Esc·사냥당함)을 맡는다. "이 사냥이 신 덕분인가"는 빙의 기록(`WasPossessedWithin`)을 `AwarenessSystem`이 읽어 판단한다.
- **징조 따라가기 (2026-10-21)**: 신이 깃든(·떠난 지 20초 안 된) 짐승은 사냥하지 않는다. 길잡이는 **새**(`AnimalSpecies.LeadsPeople`) — 사슴·늑대에 깃들면 사람은 따라오지 않고 무리만 뒤따른다. 새가 5칸 안에 오면 사람이 알아채 자기 Utility 점수(`FollowSign`: 기본 + 굶주림 + 꿈, 짐승 믿음 배율)로 따라갈지 정하고, 따라가다 7칸 안 사냥감을 보면 스스로 사냥한다. 이 사냥은 사람 쪽 기억(`Human.LastFollowedSignTime`)으로 "신이 이끈 사냥"이 된다. 뷰 `HuntSignViewManager`가 고리·점선·머리 위 표시·떠오르는 말로 "알아챔 → 따라감 → 발견 → 사냥 → 결과"를 단계마다 보여준다.
- **사용 기술**: 직선 이동(동물은 A* 없음 — 막히면 다음 판단에 다른 목적지), `MapInteractionMode.Possess`, `CameraController` 추적, `LineRenderer`(흐르는 점선), `TextMesh`(떠오르는 말)
- **관련 파일**: `Unit/Animal.cs`, `Unit/AnimalManager.cs`, `Unit/AnimalSpeciesConfig.cs`, `Simulation/PossessionSystem.cs`, `Jobs/JobAssignmentSystem.cs`(FollowSign), `Unit/HuntSignViewManager.cs`
- **DevLog**: 2026-10-19

### 2.11 결과 기반 알아차림 + 첫 시련
- **설계 의도**: 믿음은 개입 횟수가 아니라 결과로 얻는다(원칙 13). 시련의 조건은 사람들이 스스로 하는 일이다(원칙 14).
- **구현 방식**: `AwarenessSystem`이 작업 AI의 이벤트(`HuntSucceeded`, `ResourceHarvested`)와 꿈 이벤트를 구독해, 개입 직후 좋은 결과가 나오면 목격자·당사자의 `StrangeExperience`를 올린다. 임계값을 넘으면 첫 신도(믿음 부여 + 연출). 사냥 기록 자체에도 `Intervention`(빙의/꿈)을 남겨 연대기가 "신이 이끈 사냥"을 바로 읽을 수 있다. `TrialSystem`은 알아차림 사건으로 시련을 판정하고, 실패하면 형태를 바꿔 다시 제시한다.
- **사용 기술**: C# 이벤트로 작업 AI와 해석 계층 분리, 구조화 이벤트 로그(`SimulationEvent.Intervention/InterventionTargetId`)
- **트레이드오프**: "신 덕분" 판정은 지금 시간 창(`PossessionAttributionSeconds`) 기반의 단순 규칙이다. M1의 해석 테이블이 생기면 같은 결과도 사람·문화에 따라 다르게 해석되도록 확장한다.
- **관련 파일**: `Simulation/AwarenessSystem.cs`, `Simulation/TrialSystem.cs`, `Simulation/GodConfig.cs`, `UI/GodUI.cs`
- **v2.3 (2026-10-21 반영)**: 알아차림의 끝이 "첫 신도"에서 **첫 믿음 내용의 탄생**으로 바뀌었다 — 누적·임계값 구조는 그대로, 임계값을 넘는 순간 `ExperienceGained(…, noticed: true)`를 받은 `BeliefSystem`이 그 개입에 맞는 믿음 내용을 만든다(2.7). 시련 판정도 `BeliefBorn`으로.
- **DevLog**: 2026-10-19, 2026-10-20

### 2.12 미니맵
- **설계 의도**: 넓은 맵(200x200)에서 정착지·동물·시야 경계를 한눈에 보고 카메라를 빨리 옮긴다. 메인 화면과 같은 안개 규칙을 따라 신이 볼 수 없는 것은 미니맵에도 없다(원칙 4).
- **구현 방식**: 맵 크기 텍스처 한 장(픽셀 1 = 타일 1)을 `RawImage`로 보여준다. 지형 색은 시작 때 한 번 계산해 두고, 주기마다 안개 상태로 어둡게/검게 만든 뒤 정착지·사람·동물 점과 카메라 범위 테두리를 덮어 `SetPixels32` 한 번으로 반영. 클릭은 `IPointerDownHandler`/`IDragHandler` → 이미지 안 위치(0~1) → 월드 좌표 → `CameraController.FocusOn`.
- **사용 기술**: `Texture2D` + `Color32[]` 버퍼, Point 필터, `RectTransformUtility.ScreenPointToLocalPointInRectangle`
- **트레이드오프**: 안개(2.9)와 같은 "텍스처 한 장" 방식이라 싸다. 4만 칸을 0.25초마다 다시 칠하지만 정수 연산뿐이라 부담이 작다 — 무거워지면 안개가 바뀐 칸만 갱신.
- **관련 파일**: `UI/MinimapUI.cs`, `World/FogOfWar.cs`, `World/CameraController.cs`
- **DevLog**: 2026-10-20

### 2.13 지도자 선정 — 집단 내 신뢰도
- **설계 의도**: 지도자는 신이 정하지 않는다(원칙 16). 부족은 가장 믿을 만한 사람을 따르고, 그 믿음은 위기 속 행적에서 생긴다. 신이 할 수 있는 것은 누군가 공을 세우게 돕는 것뿐이고, 사람들이 그 공을 어떻게 보는지(빙의 유도 사냥 = "짐승이 그를 이끌었다")가 신뢰 보너스가 된다. 재능은 출발점과 속도를 바꿀 뿐 결과를 정하지 않는다.
- **구현 방식**: `LeadershipSystem`이 사냥 성공·실패·채집 이벤트를 받아 `Human.Trust`를 움직이고(재능 배율, 굶주림 여부, `AwarenessSystem.ClassifyHunt`로 신의 개입 판정), 하루마다 감소·지도자 책임(굶주림)·사망 계승·도전(차이 x 연속 일수) 순서로 `Tribe.LeaderId`를 갱신한다. 첫 지도자는 `SimulationManager.Start`가 `EvaluateNow()`를 불러 첫날부터 세운다.
- **사용 기술**: C# 이벤트 구독, `System.Random` 시드 고정 재능 배정, ScriptableObject `TrustConfig`, 구조화 로그(`Deed`/`LeaderChosen`/`LeaderReplaced`, 개입 종류 포함)
- **트레이드오프**: 교체를 지금은 자동 규칙으로 했다 — 숙고 시스템이 없어서. M1에서 계승 사건(믿음 내용이 계승 방식을 정함)으로 바꾼다. 신뢰와 컨셉의 "명성"(7.9)은 아직 하나로 합치지 않았다.
- **관련 파일**: `Society/LeadershipSystem.cs`, `Society/TrustConfig.cs`, `Unit/HumanTalent.cs`, `Unit/Human.cs`, `Society/Tribe.cs`, `Simulation/AwarenessSystem.cs`(`ClassifyHunt`)
- **DevLog**: 2026-10-21

### 2.14 부족 자율 건설
- **설계 의도**: 신은 건물을 설계·배치하지 않는다(GameConcept 10.1). 부족은 무엇이 아쉬운지(식량이 썩는다 → 창고, 집 없는 사람 → 거주지, 여유 → 작업장, 농경 → 밭) 스스로 보고 짓는다. 신이 할 수 있는 건 사람들이 먹고 남을 만큼 돕는 것뿐이고, 여유가 생기면 마을이 자란다.
- **구현 방식**: `BuildingPlannerSystem`이 하루에 한 번 부족마다 건물 종류별 필요 점수를 매겨 최고 하나를 정한다. 굶주리거나 공사 중이면 쉰다 — 단 굶주릴 때도 **밭은** 짓는다(굶주림을 끝낼 건물, 2026-10-28 빌드 검증에서 밭이 29일 동안 안 서던 문제). 나무가 있으면 정착지 근처 빈자리(가까운 순, 자원 칸·건물 옆 회피, 밭은 평원)에 `BuildingManager.TryPlaceBuilding`, 없으면 `Tribe.PlannedBuilding`을 두고 `JobAssignmentSystem`이 나무 베기 점수를 올린다. 공사 자체는 기존 Build Job.
- **사용 기술**: 일 단위 이벤트 구독, Utility식 필요 점수, 결정론적 후보 정렬(거리 → 각도), ScriptableObject `BuildingPlannerConfig`, C# 이벤트(`BuildingPlaced`/`BuildingCompleted`)
- **트레이드오프**: 한 번에 하나만 짓는다(동시 공사 없음). 믿음 내용과는 아직 연결되지 않는다 — 성소(믿음이 짓게 하는 건축)를 만들 때 믿음 태그가 필요 점수에 붙는다. 거주지는 여전히 효과가 없어 "지을 이유"로만 쓰인다.
- **관련 파일**: `Society/BuildingPlannerSystem.cs`, `Society/BuildingPlannerConfig.cs`, `Society/BuildingManager.cs`, `Society/BuildingType.cs`, `Society/Tribe.cs`, `Jobs/JobAssignmentSystem.cs`, `Jobs/BehaviorConfig.cs`
- **DevLog**: 2026-10-28

### 2.15 가호와 믿음의 배신
- **설계 의도**: 가호는 한 사람을 더 잘하게 할 뿐 무엇을 할지는 그 사람이 정한다(4.3). 그래서 결과가 보장되지 않고, 결과가 믿음으로 돌아온다 — 성공하면 "하늘이 지도자를 택한다"가 생겨 다음 가호가 싸지고, 실패하면 그 믿음이 깎이고 믿음(자원)을 잃는다. 한 고리가 양쪽으로 돈다(효율 규칙 + 잠금 방지 탈출구 4).
- **구현 방식**: `BlessingSystem`이 비용(태그 할인)·조건(해금·지도자·중복)을 보고 `Human.ActiveBlessing`/`BlessingStrength`를 세운다. 효과는 `JobAssignmentSystem`·`TribeManager`가 `BlessingConfig.Get*`로 읽는다(꿈과 같은 모양). 가호 중 가져온 식량을 이벤트로 세다가 기준을 넘으면 성공(신뢰·권위, `BeliefSystem.BirthOrConfirm`), 만료 시 성공이 없거나 죽었으면 `BeliefSystem.Betray`(태그로 범위 한정). 권위는 `Human.Authority`(지도자 개인).
- **사용 기술**: C# 이벤트 구독, ScriptableObject `BlessingConfig`, [Flags] 태그 매칭, 코드 생성 빛무리 스프라이트
- **트레이드오프**: 성공 기준이 식량 하나뿐(전쟁·숙고 전). 해금은 첫 시련(신격 대용). 지도자에게만. 공은 늘 "하늘"로(해석 테이블 전). 권위를 쓰는 결정이 아직 없다.
- **관련 파일**: `Simulation/BlessingSystem.cs`, `Simulation/BlessingConfig.cs`, `Unit/BlessingKind.cs`, `Unit/Human.cs`, `Society/BeliefSystem.cs`(`BirthOrConfirm`/`Betray`), `Society/TribeManager.cs`(`GetLeader`, 권위), `Jobs/JobAssignmentSystem.cs`, `Unit/HumanViewManager.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-10-28

### 2.16 부족의 숙고
- **설계 의도**: 플레이어는 선택지를 고르지 않는다. 부족이 믿음·성향으로 기본 결정에 기울고, 신은 그 기울기를 바꿀 뿐이며, 지도자의 권위가 받쳐줘야 사람들이 따른다(4.4, 6.2).
- **구현 방식**: `Deliberation`(선택지 = 기본 점수·성향 가중치·믿음 태그·방향·결과 액션) → `DeliberationSystem`이 매일 자연 점수를 다시 세고, 꿈·가호 이벤트를 방향(`DeliberationLean`) 기울기로 더한다. 만료 시 자연 1위와 전체 1위가 다르면 지도자 권위 판정. 주제는 각 시스템이 `TryStart`로 넣는다.
- **사용 기술**: [Flags] 방향 태그, C# 이벤트, 큐, 코드 생성 UI
- **트레이드오프**: 선택지 결과가 `Action<Tribe>` 람다라 저장(세이브)이 안 된다 — 세이브 기능이 생기면 키 기반으로 바꿔야 한다. 정확한 비율을 보여준다(마음의 해상도 전).
- **관련 파일**: `Society/DeliberationSystem.cs`, `Society/Deliberation.cs`, `Society/DeliberationConfig.cs`, `Core/DeliberationLean.cs`, `UI/DeliberationUI.cs`
- **DevLog**: 2026-10-28

### 2.17 해석자·신탁·해석
- **설계 의도**: 신은 상징을 보낼 뿐 뜻을 고르지 못한다. 해석자가 부족이 이미 믿는 것으로 읽고, 그 이유가 보인다. 실현되면 공이 돌아가는 곳도 부족의 믿음이 정한다(4.3, 4.5).
- **구현 방식**: `OracleConfig.GetCandidates`(상징 쌍 → 뜻 후보) → 믿음 태그 일치·해석자 방식 가중치 → 가중 무작위. 결과는 `Tribe.ActiveOracle`(행동 점수)과 `DeliberationSystem.AddTilt`(숙고)로 들어가고, 기간이 끝나면 이벤트로 모은 사냥·식량으로 실현을 판정한다.
- **사용 기술**: 가중 무작위(시드 고정 `System.Random`), C# 이벤트, [Flags] 태그 매칭, 계기 기반 배신(`Betray(BeliefOrigin)`)
- **트레이드오프**: 해석 테이블이 코드에 있다(표 하나). 해석자는 부족당 1명. 실현 판정이 단순(사냥/식량/굶주림).
- **관련 파일**: `Simulation/OracleSystem.cs`, `Simulation/OracleConfig.cs`, `Simulation/OracleTypes.cs`, `Unit/HumanRole.cs`, `Society/BeliefSystem.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-10-28

### 2.18 믿음 내용 30개 — 효과·충돌·확산·묶는 힘
- **설계 의도**: 믿음은 문장이 아니라 작동하는 규칙이어야 한다(6.3 "하는 일" ①~④). 행동 가중치, 숙고 방향(`leanBias`), 개입 효율(태그), 성향 편향을 모두 정의 하나에 둔다.
- **구현 방식**: `BeliefContentDefinition`(SO) 30개. 계기(`BeliefOrigin`)마다 그 시스템이 `BeliefSystem.BirthOrConfirm`을 부른다. 생기거나 확인될 때 충돌 목록의 믿음이 약해진다. 하루마다 공유 깊이 확산, 묶는 힘 = 믿음/인구/5.
- **사용 기술**: ScriptableObject 목록, MCP `execute_code`로 에셋 일괄 생성(표 → SerializedObject, enum은 `Enum.Parse`)
- **트레이드오프**: 절차적 문장 생성 없음(5번 원칙). 변형 없음. 공유 범위는 부족 전체만(씨족은 5단계).
- **관련 파일**: `Society/BeliefContentDefinition.cs`, `Society/BeliefSystem.cs`, `Society/BeliefConfig.cs`, `Society/Tribe.cs`, `Assets/Config/Beliefs/*.asset`
- **DevLog**: 2026-10-28

### 2.19 인구 성장 (임시 방식)
- **설계 의도**: 인구는 생계(식량 잉여)와 거처(자율 건설)의 결과다. 늘어난 사람은 아이로 시작해 나중에 노동력이 되고, 부모의 씨족을 잇는다.
- **구현 방식**: 하루마다 부족별 출생 진척을 쌓아 1이 되면 `HumanManager.CreateHuman` + `TribeManager.AssignHumanToTribe`. 개별 유닛 부족은 인구를 살아 있는 사람 수로 다시 센다.
- **트레이드오프**: 방식 자체가 사용자 미결정 — 확인 목록 4단계. 출생의 징조(신의 개입)는 6단계 인물과 함께.
- **관련 파일**: `Society/PopulationGrowthSystem.cs`, `Society/PopulationConfig.cs`, `Unit/Human.cs`, `Jobs/JobAssignmentSystem.cs`
- **DevLog**: 2026-10-28

### 2.20 씨족·질병·계승
- **설계 의도**: 부족 안의 균열(씨족 불만), 밀도의 대가(질병), 권력의 이음(계승)을 모두 부족의 숙고와 믿음으로 처리한다. 신은 기울이고, 고른 대로 믿음이 된다.
- **구현 방식**: `ClanSystem`(시작 분할·불만), `DiseaseSystem`(발병·옮김·사망, 대응 숙고 → `DiseasePolicy`·믿음), `SuccessionSystem`(`LeadershipSystem.SuccessionHandler` 훅으로 사망 시 후보 숙고, 선택지마다 `ExtraScore`=방식별 점수, `CandidateHumanId`로 꿈·가호 기울기).
- **트레이드오프**: 씨족 수 고정(2), 결혼·족보 없음. 질병은 한 종류. 살아 있는 지도자 교체는 자동(임시).
- **관련 파일**: `Society/ClanSystem.cs`, `Society/Clan.cs`, `Society/DiseaseSystem.cs`, `Society/DiseasePolicy.cs`, `Society/SuccessionSystem.cs`, `Society/ClanConfig.cs`, `Society/LeadershipSystem.cs`, `Society/DeliberationSystem.cs`
- **DevLog**: 2026-10-28

### 2.21 인물의 출현
- **설계 의도**: 인물은 신이 만들지 않는다. 행적 → 명성 → 사회의 인정. 출세의 문은 그 문명이 믿는 것(공적/혈통)이 연다.
- **구현 방식**: `FigureSystem`이 사냥·채집·가호 성공·예언 이벤트로 `Human.Fame`을 올리고(행적 종류별 합도 기록), 하루마다 잊힘·인정 판정. 인정 시 `IsMajorFigure`·별칭, 믿음 계기 `MeritRecognized`, 인물의 아이 출생 시 `BirthRight`.
- **트레이드오프**: 재능 1개(설계 1~2개), 출생의 징조 없음, 신뢰와 명성 분리.
- **관련 파일**: `Society/FigureSystem.cs`, `Society/FigureConfig.cs`, `Unit/Human.cs`, `Simulation/BlessingSystem.cs`
- **DevLog**: 2026-10-28

### 2.22 타 부족 — 수치 시뮬레이션·회유/정복·흡수
- **설계 의도**: 타 부족은 개별 유닛 없이 수치로만 존재하고 플레이어 부족과 같은 구조다. 결정은 부족의 숙고, 결과는 믿음의 희석·배신으로 돌아온다.
- **구현 방식**: `RivalTribeSystem` — 생성(거리·도주 여지 BFS·믿음 2개), 하루 성장, 안개 탐색으로 `Known`, 관계 숙고(`TryStart`), `Conquer`(수치 비교·사상·흡수/배신), `Conciliate`(관계·합류), `Absorb`(CreateHuman + 새 Clan + 씨족 범위 BeliefContent).
- **트레이드오프**: 타 부족끼리 상호작용 없음, 공납·편입 없음(M2), 수치 부족은 굶지 않음.
- **관련 파일**: `Society/RivalTribeSystem.cs`, `Society/RivalConfig.cs`, `Society/RivalTribeViewManager.cs`, `Society/Tribe.cs`, `Society/BeliefContent.cs`
- **DevLog**: 2026-10-28

### 2.23 부족 분열
- **설계 의도**: 공통된 믿음이 모자라거나 씨족이 소외되면 사회가 흩어진다. 막으려면 지도자가 권위를 써야 한다.
- **구현 방식**: `SplitSystem`이 하루마다 씨족 압력(불만 + 묶는 힘 부족) 검사 → 숙고 → `Block`(권위) / `Release`(구성원 `Departed`, 씨족 범위 믿음 이동, `CreateSplinterTribe`).
- **트레이드오프**: 지도자 씨족은 떠나지 않음, 남은 부족의 성향은 결속 +5만 바뀜(씨족별 성향이 없어서).
- **관련 파일**: `Society/SplitSystem.cs`, `Society/ClanConfig.cs`, `Society/RivalTribeSystem.cs`, `Unit/Human.cs`, `Society/BeliefSystem.cs`
- **DevLog**: 2026-10-28

### 2.24 신격·권능·시련판
- **설계 의도**: 신의 성장(신격)이 개입 수단을 연다. 시련은 지금 세계에서 생기고, 넘기면 신이 자라며, 실패해도 게임은 계속된다.
- **구현 방식**: `DivinitySystem`(시련 수·믿음·믿음 내용·해석자로 신격 판정, 관문 통과 시 권능 후보) → 다른 시스템은 `AtLeast`/`HasPower`만 읽는다. `TrialBoardSystem`이 하루마다 슬롯(관문 1·위기 1·선택 2)을 채우고 이벤트로 진척, `Report(TrialGoal)`로 외부 보고.
- **트레이드오프**: 다른 시스템이 `FindAnyObjectByType<DivinitySystem>()`으로 찾는다(직렬화 참조 대신, 붙이는 순서 부담을 줄이려고 — 호출이 잦은 곳은 아님).
- **관련 파일**: `Simulation/DivinitySystem.cs`, `Simulation/TrialBoardSystem.cs`, `Simulation/DivinityConfig.cs`, `Simulation/PossessionSystem.cs`, `Simulation/BlessingSystem.cs`, `Simulation/OracleSystem.cs`, `Simulation/DreamSystem.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-10-28

### 2.25 사회 체제 갈림길 + M1 종료 화면
- **설계 의도**: 체제는 그 사회가 **어떤 믿음 위에서 다스려지는가**다. 잉여·권위·인구·씨족을 넘어 공유되는 믿음이 갖춰지면 갈림길이 열리고, 부족이 숙고해 정한다 — 신은 꿈·가호·신탁으로 기울일 뿐이다. 정해지면 M1이 끝나고 연대기와 "그 문명이 믿은 것"을 보여 준다.
- **구현 방식**: `CrossroadsSystem`이 하루마다 조건을 보고(`DescribeConditions`는 HUD 표시와 판정을 같은 코드로) 숙고를 연다. 체제 정의는 `CrossroadsConfig.systems`(바탕 믿음 계기 목록·연결 성향·숙고 방향·해석자 필요) — 선택지마다 `ExtraScore`로 바탕 믿음 강도를 매일 다시 센다. 결과는 `Tribe.SocialSystem` + `SocialSystemChosen` 로그 + `TrialBoardSystem.Report` + `SystemChosen` 이벤트 → `CrossroadsUI`(전용 Canvas sortingOrder 1100, 시간 정지).
- **사용 기술**: 연대기 원재료는 `SimulationEventLog.Chronicle` — 일반 로그(100줄 상한)와 별도로 "큰 사건" 종류만 400줄까지 보관(`IsMilestone`). 잊힌 믿음은 `BeliefSystem.BeliefForgotten`을 UI가 받아 모은다.
- **트레이드오프·대안**: 바탕 믿음만으로 길을 열면 그런 믿음이 하나도 없는 부족은 M1을 끝낼 수 없다 → 연결 성향(40)으로도 열리고, 아무 길도 없으면 성향이 가장 높은 길 하나를 열어 준다. 체제의 실제 효과는 M2.
- **관련 파일**: `Society/CrossroadsSystem.cs`, `Society/CrossroadsConfig.cs`, `Society/SocialSystem.cs`, `UI/CrossroadsUI.cs`, `UI/SimulationHud.cs`, `Core/SimulationEventLog.cs`, `Simulation/TrialBoardSystem.cs`
- **DevLog**: 2026-10-28

### 2.26 플레이어 기록창 + 맵 연출
- **설계 의도**: 플레이어가 한 개입이 "들어갔다"는 것과, 그 뒤 사람들이 한 일(건설·출생·결정)을 놓치지 않게. 배너는 한 번에 하나라 지나가면 끝이었다 — 기록창은 남고, 맵 연출은 "어디서" 일어났는지 보여 준다. 사람에게 명령하는 입력은 없다(줄 클릭 = 카메라 이동).
- **구현 방식**: 이벤트 로그 하나(`SimulationEventLog`)에 `Added` 이벤트를 달아 `SimulationManager.EventRecorded`로 내보내고, `EventFeedUI`가 받아 분류(유형 → 신/믿음/사람/마을/의논/바깥)·중요도(숨김/사소/보통/큼)를 매겨 줄을 만든다. 무엇을 보여 줄지는 기록창이 정한다(플레이어 부족 + 부족 없는 신의 일 + 아는 타 부족과의 바깥 일). 맵 연출(`WorldEffectsManager`)은 위치가 필요해서 각 시스템의 C# 이벤트(빙의·꿈·가호·신탁·건설·출생·병…)를 직접 받는다. 신의 개입 기록은 이제 쓴 믿음을 `Changes`("Belief")로 남기고, 꿈은 보낸 순간 `DreamSent`로 기록한다.
- **사용 기술**: uGUI를 코드로 생성 — `ScrollRect` + `RectMask2D` + `VerticalLayoutGroup`/`ContentSizeFitter`, 줄마다 `HorizontalLayoutGroup`(칩 + 줄바꿈 Text), 새 줄은 `SetAsFirstSibling`. 연출은 코드로 만든 흰 스프라이트 5종(고리·점·별·빛기둥·먼지, Bilinear)에 색을 곱한 `SpriteRenderer` 풀 + `TextMesh` 떠오르는 말. 난수는 시뮬레이션과 섞이지 않게 따로(`System.Random`). `SimulationEvent`에 선택적 `Position`(건물·정착지).
- **트레이드오프·대안**: Unity ParticleSystem 대신 직접 움직이는 스프라이트 — URP 2D 재질 설정 없이 기존 뷰 코드(HuntSignViewManager)와 같은 방식으로 맞췄다. 기록창 줄은 최대 150개까지만 UI로 둔다(레이아웃 비용). 마음의 해상도(믿음이 얕은 사람의 일은 흐릿하게)는 아직 없다.
- **관련 파일**: `UI/EventFeedUI.cs`, `World/WorldEffectsManager.cs`, `Core/SimulationEvent.cs`, `Core/SimulationEventLog.cs`, `Simulation/SimulationManager.cs`, `Simulation/DreamSystem.cs`, `PossessionSystem.cs`, `BlessingSystem.cs`, `OracleSystem.cs`, `Society/BuildingPlannerSystem.cs`, `World/CameraController.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-10-28

---

## 3. 앞으로 기록할 주제 (M1 예정)

구현이 끝나면 위 템플릿으로 추가한다.

- 구조화된 이벤트 로그 → 문명 연대기의 원재료
- 성향 3축 + 권위 — "결과이자 원인"인 순환 구조, 고착 방지 탈출구(씨족 희석·분열)
- 생계 구분과 식량 부패 — 개별 아이템 대신 종류별 감소율로 처리한 이유
- ScriptableObject Config — 튜닝 수치를 씬 직렬화에서 분리한 이유
- 도주 여지(Carneiro 제한 이론) — 맵 생성 시 BFS 1회 계산
- Input System 전환 — Action Map 분리로 모달 키 충돌 해결

v2(신의 시점, M0~) 추가 예정 주제:

- ~~행동 점수 / 믿음 기반 시야 / 빙의~~ → 2.8~2.10에 기록 (2026-10-20)
- 해석 테이블 — 상징 조합 → 의도 후보 → 가중치 선택 (어긋남을 "설명 가능하게")
- 부족의 숙고 — 기본 결정 + 숙고 시간 + 개입에 의한 기울기, 지도자 권위로 관철 여부 판정
- 시련 판정 — 구조화 이벤트 로그 위의 조건 검사

v2 2·3차 개정(2026-10-21) 추가 예정 주제:

- 특수 유닛 = 역할 — 해석자·씨족장 등 여러 명일 수 있는 역할을 `Human` 값으로 (지도자는 2.13, `Tribe.LeaderId`)
- 가호 — 기간 한정 능력 보정, "무엇을 할지는 그 사람이 정한다"
- 인물의 출현 — 숨은 재능·명성, 이벤트 로그에서 행적 판정, 주요 인물 수 상한
