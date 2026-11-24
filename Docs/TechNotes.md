# 기술 노트 — 개발 철학 · 구현 방식 · 기술

> `Docs/DevLog.md`가 **시간순** 기록(그날 무엇을 했고 왜 바꿨나)이라면, 이 문서는 **시스템별** 정리다.
> "이 시스템은 어떤 생각으로 설계했고, 어떻게 구현했고, 어떤 기술을 썼고, 무엇과 맞바꿨나"를 한곳에서 읽을 수 있게 한다.
> 시스템이 완성되거나 구조가 바뀔 때마다 해당 항목을 **덮어써서 최신 상태로 유지**한다 (경위는 DevLog에 남는다).
>
> 기록 규칙은 `CLAUDE.md` 10번 10항 참고. 각 항목의 내용은 `Docs/Progress.md`에서 Play로 확인된 것만 적는다.

---

## 1. 개발 철학

### 1.1 게임 설계 철학

> 지금의 기준은 `Docs/Design/GameIntent.md`(게임 의도 문서)다: 세계는 스스로 돌아가고, 플레이어는 지형과 환경을 읽어 터전과 살아갈 방식을 무리 단위로 정하며, 시대가 지난 뒤 자신의 흔적을 발견한다. 깊이는 요소끼리 맞물리는 정도(강수 → 토양 수분 → 식생 → 동물 → 무리의 식량 → 사람의 손 → 다시 땅)로 본다.
> 아래 항목은 9~10월 기획(보관 문서)의 철학이고, 동결된 2층·3층 시스템(믿음·지도자·숙고·개입)이 이 생각으로 만들어졌다. 2층을 다시 여는 R7에서 고친다.
> 원문: `Docs/Archive/CivilizationVision.md`(기획서 v3). 괄호 속 절 번호 중 "기획서" 표시가 없는 것은 세부 설계 보관 `Docs/Archive/GameConcept.md`의 절이다.

- **핵심 순환을 먼저 증명한다.** `플레이어의 개입 → 해석과 행동 변화 → 사회적 결과 → 새로운 상황 → 다음 개입`. 이 순환이 플레이로 성립하지 않으면(개입 뒤 사람들의 해석과 행동 변화가 화면에서 읽히지 않으면) 믿음을 수십 개 늘리고 정치를 정교하게 해도 그 문제는 풀리지 않는다 — 그래서 구현은 0~6단계로 쪼개 한 번에 가설 하나씩 검증한다. **기획은 세계까지, 구현은 단계적으로.** (기획서 3장, 원칙 19)
- **세 층이 서로 주고받는다.** 1층 인간과 환경 / 2층 사회와 문명 / 3층 플레이어의 개입. 믿음이 현실을 바꾸는 만큼 현실(식량난·환경)도 믿음을 시험하고 만든다. **믿음은 식량·자원·인구·군사력을 대신하지 않는다** — 그것들을 어떻게 쓰고 무엇을 우선하는지를 바꿀 뿐이다. (기획서 4장, 원칙 5·6)
- **초반은 플레이어가 필요하고, 후반은 방관도 좋은 선택이다.** 예고된 시간 제한 위기가 개입을 요구하고, 자립도가 개입의 대가(의존)와 방관의 보상(인물·예상 못 한 문화)을 만든다. 응답하지 않는 것도 선택이다. (기획서 5.8, 원칙 16)
- **소유감은 통제가 아니라 흔적에서 나온다.** 초창기의 선택이 메아리로 변형되어 돌아오고 기원을 추적할 수 있어야 한다 → 문화 요소는 **부모 ID 계보**로 기록한다(소급 불가라 이른 단계부터). 민족은 문화적 정체성이며 생물학적 인종 값을 두지 않는다. (기획서 5.6, 5.7, 원칙 14·15)
- **계산 단위와 표현 단위는 다르다.** 계산은 집계해도 화면의 사람과 도시는 사라지지 않는다. (기획서 6장, 원칙 11)

- **"이 사람들이 믿는 것을 이렇게 써왔더니, 이런 문명이 되었다."** 플레이어는 사람에게 직접 명령하지 못한다. 그 문명이 함께 믿는 것을 빌려 신호(빙의·꿈·가호·신탁)를 보내면 사람들이 **해석**해 스스로 결정하고, 그 해석이 **믿음 내용**으로 쌓여 이후 결정의 방향과 개입 비용을 바꾸는 순환 구조. (`GameConcept.md` 2, 3, 4.5, 6.3)
- **믿음은 문명의 것이다.** 플레이어의 자원(믿음)은 플레이어를 믿는 힘이 아니라 구성원들이 함께 믿는 것의 힘이다. 사람들이 플레이어를 끝내 몰라도 플레이어는 움직일 수 있고, 그 문명이 이미 믿는 것과 **맞게 쓰면 싸고 강하고 쓴 것보다 많이 돌아오며**, 어긋나게 쓰면 비싸고 믿음을 갉아먹는다. 플레이 실력은 그 문명이 이미 믿는 내용(예: 흰 사슴, 북쪽 숲)에 맞는 수단·대상을 골라 개입하는지로 갈린다. (4.2, 4.6, 원칙 13)
- **믿음에는 분류가 없다.** 토테미즘 같은 카테고리 대신 역사에서 생긴 구체적인 믿음 내용("흰 사슴은 굶주림에서 사람을 구한다")이 출처와 함께 쌓인다. 믿음은 출처를 보여야 한다. (6.3, 원칙 14)
- **플레이어도 문명을 결정하지 않는다.** 플레이어는 결정 점수에 가중치를 더할 뿐이고, 부족 결정에서 의견 가중치를 높게 받는 사람은 **지도자**다. 지도자도 직접 조종할 수 없다(꿈·가호로만). 지도자의 권위가 모자라면 부족은 따르지 않는다. (4.4, 4.13)
- **인물은 플레이어가 만들지 않는다.** 평민 가운데서 재능·기회·명성으로 인물이 나타나고, 플레이어는 발견하고 키울 뿐이다. 플레이어가 아무것도 안 해도 인물은 나와야 한다. (7.9, 원칙 16)
- **믿음은 묶는 힘이다.** 공통된 믿음이 클수록 더 큰 집단을 묶는다 — 씨족을 넘어 공유되는 믿음이 추장사회의, 정착지를 넘어 공유되는 믿음이 국가의 조건이다. 믿음은 시야와 정보 해상도이기도 하다. (6.3, 4.8, 9.1)
- **환경은 결과를 강제하지 않고 가능성과 제약만 준다.** 같은 지형에서도 개입과 결정에 따라 다른 문명이 나와야 한다.
- **정답 문명은 없다.** 수렵채집/농경, 정복/회유가 모두 끝까지 유효한 길이어야 한다. 시련 실패도 게임을 끝내지 않는다.
- **해석의 어긋남은 이해할 수 있어야 한다.** 신호가 잘못 읽혔을 때 왜 그렇게 읽혔는지(해석자의 성격, 이미 믿는 것, 상황)가 보여야 하고, 플레이어가 원인을 짚을 수 없는 결과로 보이면 안 된다. (12장 게임적 허용 기준)
- **새 시스템의 판단 기준**: "단순 수치 보너스인가, 아니면 다른 시스템과 인과관계를 만드는가?" (기획서 4.2 양방향 인과) + "믿음이 현실을 대신하고 있지 않은가, 문화 요소가 출처·부모 ID를 남기는가?"(기획서 원칙 6·14) + "플레이어의 개입이 해석을 거쳐 결과로 이어지는가, 사람에게 직접 명령하는 경로를 만들고 있지 않은가?" + "그 문명의 믿음 내용과 연결되는가, 플레이어가 인물이나 믿음을 직접 정하는 경로를 만들고 있지 않은가?" (`GameConcept.md` 12장 원칙 11~16)

### 1.2 아키텍처 원칙
- **좌표계 불변** — 지형 지도 안에서는 타일 좌표가 유일한 기준이고, 정착지·건물·흔적은 이 위에 레이어를 얹는다. 세계 지도는 별개의 좌표(육각 타일 격자)를 갖고 세계 타일 한 칸이 지형 지도 한 장에 대응한다(지형 지도 256×256 — 코드는 R1에서 바꾼다).
- **Tribe 구조 통일** — 플레이어 부족과 타 부족은 같은 `Tribe` 클래스, 차이는 `IsPlayerControlled` 플래그 하나. 이 덕분에 부족 분열(유닛 → 수치 Tribe), LOD 전환(개별 유닛 → 통계)이 "새 시스템"이 아니라 "같은 구조 안에서 표현 방식만 바꾸기"가 된다.
- **시뮬레이션 해상도(LOD) 분리** — 사회적 속성(자원·성향·관계도)은 부족 레벨, 개인은 "몸" 정보만. 그래서 개인을 통계로 바꿔도 사회 상태는 잃지 않는다.
- **단순함 우선, 그러나 막다른 임시 코드는 피한다** — 디자인 패턴을 미리 쌓지 않되, 다음 단계를 막는 가정(단일 정착지 하드코딩 등)은 넣지 않는다.

### 1.3 개발 프로세스
- **씬 배선은 한 번에 하나씩** — 스크립트 하나를 연결하고 눈/Console로 확인한 뒤 다음 것을 연결한다. 컴파일 성공은 동작을 보장하지 않는다. "이동이 안 되는 원인이 경로 탐색인지 작업 AI인지" 헷갈리지 않으려고 직선 이동 → A* 순서도 지킨다.
- **문서를 공유 상태로 사용** — 여러 PC·여러 세션이 같은 프로젝트를 다루므로 `Docs/Progress.md` + `Progress.md`가 진행 상태의 단일 출처다. 문서는 현재 상태만 적고 경위는 DevLog에 남긴다. 문서와 실제 씬이 어긋나 컴포넌트가 중복 연결된 적이 있어, 씬 연결 지시 전에 `.unity` 파일을 먼저 검색한다.
- **단계마다 가설 하나를 플레이로 검증** — 각 단계는 검증 질문과 공통 위험 신호(5분 지루함 / 30초 피드백 / 10분에 위기·결정 2회)를 갖고, 설명 없이 2~3명에게 5분간 보여주고 관찰한다. 가설이 검증되면 다음 단계를 병렬로 준비할 수 있고, 2단계의 개입 → 해석 → 믿음 → 행동 변화 순환이 플레이로 성립하지 않으면 앞으로 가지 않고 방식을 바꾼다. 세부 시스템은 보관해 두고 **최소 형태로만** 꺼낸다.

---

## 2. 시스템별 노트

> 템플릿: **설계 의도** / **구현 방식** / **사용 기술** / **트레이드오프·대안** / **관련 파일** / **DevLog**

### 2.1 Tick 기반 자율 작업 AI
- **설계 의도**: 모든 유닛이 매 프레임 판단하지 않는다. 유닛이 100명으로 늘어나도 판단 비용이 프레임에 묶이지 않게 한다.
- **구현 방식**: `JobAssignmentSystem`이 `tickInterval`마다 할 일 없는 유닛에게 작업을 정한다(무엇을 할지는 2.8 Utility 점수). `JobManager`가 Job을 생성·예약해 같은 자원에 두 명이 몰리지 않게 하고, 고른 작업 종류에서 가장 가까운 대상을 잡는다. 작업 종류별 기본 점수는 `WorkPriorityManager`(씬에 저장된 부족 기본값, 플레이어가 편집하지 않음)에서 온다.
- **사용 기술**: Tick 루프(MonoBehaviour `Update` + 누적 시간), 상태 머신(`HumanState`), Job 예약 방식
- **트레이드오프**: Tick 주기는 미확정 — 값이 `tickInterval` 한 곳에만 있어 나중에 바꾸는 비용이 작게 만들어 뒀다.
- **관련 파일**: `Jobs/JobAssignmentSystem.cs`, `Jobs/JobManager.cs`, `Jobs/WorkPriorityManager.cs`
- **DevLog**: 2026-09-08, 2026-09-09("안 움직인다" = 버그가 아니라 밸런스 문제), 2026-09-11

### 2.2 데이터와 뷰 분리 (Human / HumanViewManager)
- **설계 의도**: 시뮬레이션 데이터(`Human`)를 Unity GameObject와 분리해, 나중에 개인을 통계로 바꾸거나(LOD) 화면 밖 유닛을 그리지 않을 때 시뮬레이션을 건드리지 않게 한다.
- **구현 방식**: `Human`은 순수 C# 데이터(좌표·체력·배고픔·소속·작업). `HumanViewManager`가 이를 읽어 `SpriteRenderer` GameObject를 만들고 위치를 동기화. `Human.Position`(타일 좌표)은 **도착 시에만** 갱신하고, 이동 중 보간 좌표는 뷰가 따로 읽어 부드럽게 그린다 — 시뮬레이션은 언제나 정수 타일 좌표 기준.
- **사용 기술**: 데이터-뷰 분리(MVC의 Model/View), 보간 이동
- **관련 파일**: `Unit/Human.cs`, `Unit/HumanViewManager.cs`, `Unit/HumanMovementSystem.cs`

### 2.3 결정론적 자원 분포 (노이즈 영역 + 타일 해시)
- **설계 의도**: "환경이 선택지를 만든다"가 성립하려면 자원이 뭉쳐 있어야 한다(광맥 근처에 정착할지가 의미 있는 선택). 같은 시드면 같은 맵이 나와야 한다.
- **구현 방식**: 2단계. ① fractal noise로 "영역"(숲, 광맥 지대)을 먼저 정하고 ② 그 영역 안에서만 타일 좌표 해시로 듬성듬성 자원을 배치. 자원마다 해시 salt를 달리해 식량/나무 패턴이 겹치지 않게 했다. 광석은 돌과 같은 노이즈에 더 높은 임계값을 적용해 "큰 광맥의 노다지 구역"에만 나온다. 지역 코어가 연결돼 있으면 이 방식은 돌·광석에만 쓰이고, 식량·나무는 식생에서 나온다(2.22).
- **사용 기술**: Perlin 기반 fractal noise, 좌표 해시(결정론적 난수), 임계값 계층화
- **트레이드오프**: 밀도만 낮추는 방식은 이미 시도했지만, 위치가 전역에 고르게 무작위라는 문제는 그대로였다 → 영역을 먼저 뭉치는 방식으로 바꿈.
- **관련 파일**: `World/WorldGenerator.cs`, `World/TileData.cs`, `World/ResourceOverlayManager.cs`
- **DevLog**: 2026-09-11, 2026-09-22(광맥 분포, 씬 직렬화 값 함정)

### 2.4 부족 우선 구조 (Tribe-first)
- **설계 의도**: 성향·권위·자원·관계도가 붙을 곳이 정착 전부터 필요하고, 타 부족은 정착지 없이 수치로만 존재해야 하며, 정착지를 다 잃어도 부족은 남아야 한다.
- **구현 방식**: `부족 생성(게임 시작) → 유닛 소속 → 정착지 부착` 순서. `TribeManager.CreateTribe` / `AssignHumanToTribe` / `AttachSettlement`. 채집한 자원은 사람의 소속 부족 창고에 적립.
- **트레이드오프**: 정착지가 부족을 만들던 예전 방식(`TryCreateTribeForSettlement`)을 삭제. 플레이어 부족은 시작할 때 플레이어가 고른다(2.19 부족 고르기). 부족 고르기 설정(`M0ScenarioConfig`)이 없으면 처음 만든 부족이 플레이어 부족이다.
- **관련 파일**: `Society/Tribe.cs`, `Society/TribeManager.cs`, `Society/SettlementManager.cs`, `Simulation/SimulationManager.cs`
- **DevLog**: 2026-07-25, 2026-09-08

### 2.5 건물: 부품 × 재료 구조
- **설계 의도**: 건물 비용을 고정값으로 두지 않고, 재료가 늘어나도 같은 구조를 재사용할 수 있게 한다.
- **구현 방식**: 부품(기초/골조/벽/지붕)별 재료 조합이 비용·공사량·내구도·화재저항을 결정. 크기는 `Building.GetFootprint` 한 곳에서 정의(거주지·창고·밭 1×1, 작업장 2×2) — 비용·공사량은 차지 타일 수에 비례, 내구도·화재저항은 단위 면적당 값. 짓는 주체는 부족이다: `BuildingPlannerSystem`이 하루에 한 번 건물 종류별 필요 점수를 매겨 하나를 고르고, 정착지 곁 빈자리에 놓는다(재료 차감 + Build Job 생성 → 완공 처리). 나무가 모자라면 계획을 두고 나무 베기 점수를 올린다.
- **사용 기술**: 데이터 카탈로그(`BuildingMaterialCatalog`), 필요 점수 비교(`BuildingPlannerConfig`), Job 시스템 재사용
- **트레이드오프**: 지금 재료는 나무 하나뿐이라 과한 구조처럼 보일 수 있지만, 사용자가 확장형을 직접 선택. 플레이어는 건물을 설계·배치하지 않으므로(`CLAUDE.md` 3번 원칙 3) 배치 UI는 없다. 한 번에 하나만 짓고, 자유 건설·부품별 UI는 범위 밖이다.
- **관련 파일**: `Society/Building*.cs`, `Society/BuildingPlannerSystem.cs`, `Society/BuildingPlannerConfig.cs`
- **DevLog**: 2026-09-22

### 2.6 코드로 만드는 UI·아이콘
- **설계 의도**: Editor에서 손으로 만든 UI 오브젝트를 드래그로 연결하는 방식이 실제 버그 두 건(패널 크기 오입력, 토글 중복 생성)을 낳았다. 연결 지점을 줄인다.
- **구현 방식**: 빈 Panel 하나만 씬에 두고 버튼·텍스트는 코드가 생성(`SimulationHud`, `UnitInfoUI`, `EventModalUI`). 자원·건물 아이콘도 이미지 파일 없이 16×16 텍스처를 코드로 그린다(아트는 로직 완성 후 교체).
- **사용 기술**: uGUI 런타임 생성, `Texture2D` 픽셀 생성, 별도 Tilemap 레이어 오버레이
- **관련 파일**: `UI/*.cs`, `World/ResourceOverlayManager.cs`, `Society/BuildingViewManager.cs`

### 2.7 믿음 — 문명의 자원과 믿음 내용
- **설계 의도**: 믿음은 플레이어의 것이 아니라 문명의 것이다(원칙 13). 사람들이 무언가를 함께 믿는 힘이 플레이어의 유일한 행동 자원이고, 플레이어는 그것을 빌려 쓴다 — 사람들이 플레이어를 몰라도 쓸 수 있다. 믿음에는 분류가 없고(원칙 14) 역사에서 생긴 문장(믿음 내용)이 출처와 함께 쌓인다. 그 문명이 이미 믿는 것과 맞게 쓰면 싸고 강하다(4.2).
- **구현 방식**: 크기는 `Tribe.BeliefPool`(float), 내용은 `Tribe.BeliefContents`(`BeliefContent` = SO 정의 + 강도·생긴 날·이유·마지막 확인 날). `GodManager`는 플레이어 부족의 믿음을 빌려 쓰는 창구 — `GetCost(기본 비용, BeliefTag)`가 태그가 맞는 믿음 중 가장 싼 배율(강도 비례 보간)을 곱한다. 어떤 믿음이 생길지는 계기 + 개입 태그로 고른다(`BeliefConfig.FindByOrigin(계기, 태그)` — 새가 이끈 사냥이면 새의 믿음, 플레이어가 몰고 온 사슴 무리면 사슴의 믿음). `BeliefSystem`이 증감을 맡는다: 하루마다 땅의 기운 + 믿음 내용별 전승(강도 비례) + 위기 극복 판정 + 망각(오래 확인 안 되면 약해지다 사라짐), `AwarenessSystem.ExperienceGained`를 받아 알아차린 순간 믿음 내용 탄생, 이미 있으면 확인(강도·믿음 ↑, 하루 한 번). 첫 시련은 `BeliefBorn`(플레이어의 개입에서 생긴 믿음만)으로 판정.
- **사용 기술**: ScriptableObject(정의 1개 = 에셋 1개, `BeliefConfig`가 목록), [Flags] enum 태그 교집합, C# 이벤트 체인, 구조화 로그(`BeliefBorn`/`BeliefConfirmed`/`BeliefForgotten`/`CrisisOvercome`)
- **트레이드오프**: 믿음 내용 18종은 손으로 만든 SO 목록이다(절차적 문장 생성 없음). 믿음이 생기는 길은 플레이어 개입의 결과와 숙고의 결정 두 가지뿐이다 — 어떤 일이 생기기만 하면 붙던 이정표형 믿음 13종은 화면 정보만 늘리고 이유가 보이지 않아 없앴다. `BeliefOrigin`은 에셋에 정수로 저장되므로 남은 항목에 번호를 명시해 두었다. 행동 효과(`jobBonusType/jobBonus`), 충돌(`conflictsWith`), 확산(공유 깊이), 씨족 범위(`BeliefContent.ClanId`), 계보(`Id`/`ParentId` — 흡수·분열로 옮겨 간 믿음이 원래 믿음을 부모로 남김)가 있고, 변형(메아리)은 없다. 처음 강도·망각은 정의마다 따로 둔다 — 스스로 겪은 일에서 생긴 믿음이 신탁에서 생긴 믿음보다 강하고 덜 잊히도록(GameConcept.md 4.3), 신탁 계기(`OracleFulfilled`) 2종만 처음 강도·망각 값을 낮췄다. 계기별 공통 규칙을 코드에 두지 않고 에셋 값으로 둔 것은 믿음마다 따로 조정할 수 있게 하기 위해서다. 묶는 힘은 믿음 자원이 아니라 믿음 내용(강도 × 공유 깊이)으로 센다 — 믿음(자원)은 3층에만 쓰기 위해서다. 신탁의 해석은 `OracleSystem`의 해석 테이블이 맡는다. 개인의 `Human.Belief`는 "공통된 믿음을 공유하는 깊이"로 시야·마음의 해상도·알아차림의 기준으로 쓴다. 다른 신 대비용 `Tribe.WorshipTargetId`는 유지 여부 미정.
- **관련 파일**: `Society/BeliefSystem.cs`, `Society/BeliefConfig.cs`, `Society/BeliefContentDefinition.cs`, `Society/BeliefContent.cs`, `Core/BeliefTag.cs`, `Society/Tribe.cs`, `Simulation/GodManager.cs`, `Simulation/AwarenessSystem.cs`, `Simulation/TrialSystem.cs`, `Assets/Config/Beliefs/`
- **DevLog**: 2026-10-19, 2026-10-21

### 2.8 행동 점수 + 플레이어의 가중치 (가벼운 Utility)
- **설계 의도**: 플레이어는 사람에게 명령하지 못한다(원칙 3). 개입은 "무엇을 할지"를 정하지 않고 각 선택지의 매력을 기울일 뿐이다 — 용기의 꿈을 꿔도 사냥감이 없으면 사냥하지 않는다.
- **구현 방식**: `JobAssignmentSystem`이 유휴인 사람마다 작업 종류별 점수 = 기본 점수(`WorkPriorityManager` 우선순위 1→3, 2→2, 3→1, 사냥은 `HuntBaseScore`) + 굶주림 보정 + 꿈 가중치(`GetScoreModifier`)를 매기고 높은 순으로 시도한다. 꿈은 점수뿐 아니라 탐색 반경도 바꾼다(용기 +, 두려움 −). 채집 기준점은 정착지라서 사람들이 마을 밖으로 흘러가지 않는다 — 멀리 나가는 건 꿈이 할 일. 사냥감 감지도 같은 기준점(정착지)에서 직선 거리로 잰다(`HuntDetectRadius` 12, 용기의 꿈 +`CourageHuntRadiusBonus` 10). 사람 위치 기준이면 나무하러 나간 사람이 그 자리에서 반경만큼 더 봐서, 플레이어가 이끌지 않아도 먼 사슴 무리에 닿는다. 조건: `HuntDetectRadius` < 사슴 최소 거리(19) − 사슴 배회 반경(4).
- **사용 기술**: 점수 정렬(안정 정렬로 동점은 원래 순서 유지), ScriptableObject `BehaviorConfig`
- **트레이드오프**: 행동 트리·GOAP 대신 점수 합산만 쓴다. 작업 종류가 열 가지 안팎인 지금은 충분하고, 플레이어의 가중치를 "점수 하나 더하기"로 표현할 수 있어 해석 계층을 붙이기 쉽다. 작업이 늘면 고려 요소별 곡선(Response Curve)으로 확장.
- **관련 파일**: `Jobs/JobAssignmentSystem.cs`, `Jobs/BehaviorConfig.cs`, `Jobs/WorkPriorityManager.cs`, `Simulation/DreamSystem.cs`
- **DevLog**: 2026-10-19, 2026-10-20

### 2.9 믿음 기반 시야 (3단계 안개)
- **설계 의도**: 플레이어는 믿는 자를 통해서만 본다(원칙 4). 누군가 믿기 시작하면 세상이 넓어진다 — 시야 자체가 믿음의 보상이다. 단 **플레이어 정착지 중심 30칸(임시)은 늘 보인다** — 그렇지 않으면 첫 믿음 전에는 성소 밖으로 나간 사람이 화면에서 사라져 누구에게 꿈을 보낼지 관찰조차 할 수 없다. 믿지 않는 정착민 개인은 시야를 주지 않는다.
- **구현 방식**: 맵 크기 텍스처 한 장(픽셀 1 = 타일 1)을 `SpriteRenderer`로 덮고, `refreshInterval`마다 "지금 보임"을 "본 적 있음"으로 내린 뒤 시야 근원(성소·정착지·빙의 동물·믿는 자) 주변만 다시 찍어 `SetPixels32` 한 번으로 반영한다. 유닛·동물 뷰는 안개 위에 그려지지 않고 각 뷰 매니저가 `FogOfWar.IsVisible`로 숨긴다. `UnitSelector`도 안 보이는 사람은 고르지 못한다.
- **사용 기술**: `Texture2D` + `Color32[]` 버퍼, Point 필터
- **트레이드오프**: Tilemap 4만 칸 대신 텍스처 한 장이라 싸다. 지금은 모든 근원을 주기마다 다시 계산한다 — 7번 원칙("이동한 근원만 갱신")은 믿는 자가 늘어 비용이 보일 때 적용.
- **관련 파일**: `World/FogOfWar.cs`, `Simulation/GodConfig.cs`(시야 반경, `SettlementSightRadius`), `Unit/HumanViewManager.cs`, `Unit/AnimalViewManager.cs`
- **지도자**: 플레이어 부족의 지도자는 믿든 안 믿든 항상 시야의 근원(`GodConfig.LeaderSightRadius` 8, 믿는 자이기도 하면 넓은 쪽). "믿는 자"는 "공통된 믿음을 깊이 공유하는 사람"(`Human.Belief`)이다.
- **DevLog**: 2026-10-19, 2026-10-20

### 2.10 빙의 — 동물 AI를 플레이어 입력으로 갈아끼우기
- **설계 의도**: 유일한 직접 조작이자 즉시 결과가 보이는 개입. 사람에게는 이런 입력 경로를 만들지 않는다.
- **구현 방식**: `Animal`은 `Human`과 같은 데이터/뷰 분리. `AnimalManager`가 배회·무리·도주 AI를 돌리다가 빙의 중인 동물만 AI 대신 WASD 입력으로 움직이고, 같은 무리는 빙의된 동물을 따라온다. `PossessionSystem`이 시작 비용·시간당 소모·종료 조건(시간·믿음 부족·우클릭/Esc)을 맡는다. "이 사냥이 플레이어 덕분인가"는 빙의 기록(`WasPossessedWithin`)을 `AwarenessSystem`이 읽어 판단한다.
- **징조 따라가기**: 플레이어가 빙의 중인(·빙의를 끝낸 지 20초 안 된) 짐승은 사냥하지 않는다. 길잡이는 **새**(`AnimalSpecies.LeadsPeople`) — 사슴·늑대에 깃들면 사람은 따라오지 않고 무리만 뒤따른다. 사람은 짐승에 플레이어가 빙의했는지(`IsPossessed`)를 읽지 않는다 — `SignPerception`이 사람마다 짐승별 이상함 값을 두고 눈에 보이는 움직임(다가옴: 도주 거리 안에서 달아나지 않음 / 따라붙음: 걷는 사람 곁에서 함께 움직임)으로 쌓으며, 알아챔 임계값을 넘은 사람만 자기 Utility 점수(`FollowSign`: 기본 + 굶주림 + 꿈, 짐승 믿음 배율)로 따라갈지 정하고(`Docs/Design/SignPerception.md`), 따라가다 7칸 안 사냥감을 보면 스스로 사냥한다. 이 사냥은 사람 쪽 기억(`Human.LastFollowedSignTime`)으로 "플레이어가 이끈 사냥"이 된다. 뷰 `HuntSignViewManager`가 고리·점선·머리 위 표시·떠오르는 말로 "알아챔 → 따라감 → 발견 → 사냥 → 결과"를 단계마다 보여준다.
- **사용 기술**: 직선 이동(동물은 A* 없음 — 막히면 다음 판단에 다른 목적지), `MapInteractionMode.Possess`, `CameraController` 추적, `LineRenderer`(흐르는 점선), `TextMesh`(떠오르는 말)
- **관련 파일**: `Unit/Animal.cs`, `Unit/AnimalManager.cs`, `Unit/AnimalSpeciesConfig.cs`, `Simulation/PossessionSystem.cs`, `Jobs/JobAssignmentSystem.cs`(FollowSign), `Jobs/SignPerception.cs`, `Unit/HuntSignViewManager.cs`
- **DevLog**: 2026-10-19, 2026-11-04

### 2.11 결과 기반 알아차림 → 첫 믿음 + 첫 시련
- **설계 의도**: 믿음은 개입 횟수가 아니라 결과로 얻는다(원칙 13). 시련의 조건은 사람들이 스스로 하는 일이다(원칙 14).
- **구현 방식**: `AwarenessSystem`이 작업 AI의 이벤트(`HuntSucceeded`, `ResourceHarvested`)와 꿈 이벤트를 구독해, 개입 직후 좋은 결과가 나오면 목격자·당사자의 `StrangeExperience`를 올린다. 임계값을 넘는 순간 `ExperienceGained(…, noticed: true)`를 받은 `BeliefSystem`이 그 개입에 맞는 믿음 내용을 만든다(2.7). 사냥 기록 자체에도 `Intervention`(빙의/꿈/가호)을 남겨 연대기가 "플레이어가 이끈 사냥"을 바로 읽을 수 있다(`AwarenessSystem.ClassifyHunt`). `TrialSystem`은 `BeliefBorn`(플레이어의 개입에서 생긴 믿음만)으로 첫 시련을 판정하고, 실패하면 형태를 바꿔 다시 제시한다.
- **사용 기술**: C# 이벤트로 작업 AI와 해석 계층 분리, 구조화 이벤트 로그(`SimulationEvent.Intervention/InterventionTargetId`)
- **트레이드오프**: "플레이어 덕분" 판정은 시간 창(`PossessionAttributionSeconds`)과 사람 쪽 기억(`Human.LastFollowedSignTime`) 기반의 단순 규칙이다. 같은 결과를 사람·문화에 따라 다르게 해석하는 것은 신탁(`OracleSystem`)에만 있다.
- **관련 파일**: `Simulation/AwarenessSystem.cs`, `Simulation/TrialSystem.cs`, `Simulation/GodConfig.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-10-19, 2026-10-20

### 2.12 미니맵
- **설계 의도**: 넓은 맵(200x200)에서 정착지·동물·시야 경계를 한눈에 보고 카메라를 빨리 옮긴다. 메인 화면과 같은 안개 규칙을 따라 플레이어가 볼 수 없는 것은 미니맵에도 없다(원칙 4).
- **구현 방식**: 맵 크기 텍스처 한 장(픽셀 1 = 타일 1)을 `RawImage`로 보여준다. 지형 색은 시작 때 한 번 계산해 두고, 주기마다 안개 상태로 어둡게/검게 만든 뒤 정착지·사람·동물 점과 카메라 범위 테두리를 덮어 `SetPixels32` 한 번으로 반영. 클릭은 `IPointerDownHandler`/`IDragHandler` → 이미지 안 위치(0~1) → 월드 좌표 → `CameraController.FocusOn`.
- **사용 기술**: `Texture2D` + `Color32[]` 버퍼, Point 필터, `RectTransformUtility.ScreenPointToLocalPointInRectangle`
- **트레이드오프**: 안개(2.9)와 같은 "텍스처 한 장" 방식이라 싸다. 4만 칸을 0.25초마다 다시 칠하지만 정수 연산뿐이라 부담이 작다 — 무거워지면 안개가 바뀐 칸만 갱신.
- **관련 파일**: `UI/MinimapUI.cs`, `World/FogOfWar.cs`, `World/CameraController.cs`
- **DevLog**: 2026-10-20

### 2.13 지도자 선정 — 집단 내 신뢰도
- **설계 의도**: 지도자는 플레이어가 정하지 않는다(원칙 16). 부족은 가장 믿을 만한 사람을 따르고, 그 믿음은 위기 속 행적에서 생긴다. 플레이어가 할 수 있는 것은 누군가 공을 세우게 돕는 것뿐이고, 사람들이 그 공을 어떻게 보는지(빙의 유도 사냥 = "짐승이 그를 이끌었다")가 신뢰 보너스가 된다. 재능은 출발점과 속도를 바꿀 뿐 결과를 정하지 않는다.
- **구현 방식**: `LeadershipSystem`이 사냥 성공·실패·채집 이벤트를 받아 `Human.Trust`를 움직이고(재능 배율, 굶주림 여부, `AwarenessSystem.ClassifyHunt`로 플레이어의 개입 판정), 하루마다 감소·지도자 책임(굶주림)·사망·도전(차이 x 연속 일수) 순서로 확인한다. 지도자가 죽으면 `SuccessionHandler`로, 신뢰가 역전되면 `ChallengeHandler`로 넘겨 `SuccessionSystem`이 계승·도전 숙고를 연다(처리자가 없으면 바로 교체). 첫 지도자는 `SimulationManager.Start`가 `EvaluateNow()`를 불러 첫날부터 세운다.
- **사용 기술**: C# 이벤트 구독, `System.Random` 시드 고정 재능 배정, ScriptableObject `TrustConfig`, 구조화 로그(`Deed`/`LeaderChosen`/`LeaderReplaced`, 개입 종류 포함)
- **트레이드오프**: 교체는 숙고(도전·계승)를 거치지만 사회 분위기(보관 문서 6.5)는 아직 없어 교체의 위험도가 사회마다 다르지 않다. 신뢰와 컨셉의 "명성"(7.9)은 하나로 합치지 않았다(명성은 `FigureSystem`).
- **관련 파일**: `Society/LeadershipSystem.cs`, `Society/SuccessionSystem.cs`, `Society/TrustConfig.cs`, `Unit/HumanTalent.cs`, `Unit/Human.cs`, `Society/Tribe.cs`, `Simulation/AwarenessSystem.cs`(`ClassifyHunt`)
- **DevLog**: 2026-10-21

### 2.14 시간 속도 — Time.timeScale 하나로
- **설계 의도**: 일시정지·배속이 날짜만이 아니라 화면의 모든 움직임(이동·작업·동물·빙의)에 함께 걸려야 한다(1단계 "속도 조절"). 플레이어의 멈춤과 화면이 거는 멈춤(갈림길 결과, 게임 오버)은 서로 풀지 않아야 한다.
- **구현 방식**: `TimeControl`이 `Time.timeScale`을 정한다 = (플레이어 멈춤 또는 정지 키가 하나라도 있으면 0) 아니면 1/2/3. 시뮬레이션은 원래 `Time.deltaTime`/`Time.time`을 쓰고 있어 그대로 따라온다. 멈춘 동안에도 돌아야 하는 카메라 이동과 UI 갱신 타이머만 `Time.unscaledDeltaTime`.
- **사용 기술**: `Time.timeScale`, `Time.unscaledDeltaTime`, `HashSet<string>` 정지 키, 옛 Input Manager(`Input.GetKeyDown`)
- **트레이드오프**: 시스템마다 일시정지 플래그를 두는 방식보다 손댈 곳이 적다. 대신 새 UI를 만들 때 타이머를 `unscaledDeltaTime`으로 써야 한다는 규칙이 생긴다(안 그러면 멈춘 동안 화면이 갱신되지 않는다). 연출(떠오르는 말·고리)은 일부러 scaled로 둬서 멈추면 같이 멈춘다.
- **낮밤·계절**: `SimulationClock`이 날짜와 하루 진행도에서 계산해 내준다(`CurrentSeason`, `NightAmount`, `SeasonChanged`). 수치는 `TimeConfig`. 저장하는 상태가 따로 없어 날짜만 맞으면 계절도 맞다. 지금은 표시에만 쓰이고 시뮬레이션 규칙은 읽지 않는다.
- **관련 파일**: `Simulation/TimeControl.cs`, `Simulation/SimulationClock.cs`, `Simulation/TimeConfig.cs`, `Core/Season.cs`, `World/WorldEffectsManager.cs`, `UI/ResourceBarUI.cs`, `UI/CrossroadsUI.cs`, `UI/GameOverUI.cs`
- **DevLog**: 2026-10-30, 2026-11-10

### 2.15 시간 제한 위기 — 늑대 무리 (1단계)
- **설계 의도**: "부족은 스스로 살지만 위기 앞에서는 플레이어가 필요하다"(1단계 가설). 위기는 예고되고(울음·시계), 기한이 있고, 개입하지 않으면 사람과 식량을 잃는다. 막는 길은 기존 개입 수단(빙의)이고 덜어 주는 길은 꿈(두려움 = 정착지 가까이 머묾)이다. 피해는 현실 자원에서 나가고 믿음은 막았을 때 오른다 — 믿음이 피해를 대신 막지 않는다(v3 원칙 6).
- **구현 방식**: `CrisisSystem`이 날마다 상태를 진행(대기 → 다가옴 → 습격/막음 → 대기). 무리 이동은 `AnimalManager`의 무리 중심점만 옮기고(남은 거리 ÷ 남은 날), 늑대들은 기존 배회 AI로 그 근처를 돈다. 빙의 중에는 기존 코드가 중심점을 빙의한 늑대 위치로 덮어써서 "플레이어가 무리를 데려간다"가 새 코드 없이 된다. 막음은 Update에서 거리로 즉시 판정. 위기 늑대는 신격 예외로 깃들 수 있다.
- **사용 기술**: C# 이벤트(`CrisisWarned/Approached/Averted/Struck`) → 기록·맵 연출·위기 시계가 따로 구독, ScriptableObject `CrisisConfig`, 구조화 로그(개입 종류·해석 포함)
- **트레이드오프**: 위기는 한 종류가 20일마다 반복된다(1단계 "위기 1종"). 습격은 전투 없이 수치 결과. 위기 시계가 막는 방법을 문장으로 알려 준다 — 설명 없는 검증과 충돌할 수 있어 확인 목록에 올림. 위기 종류(늑대 vs 첫 겨울)는 사용자 결정 대기.
- **관련 파일**: `Simulation/CrisisSystem.cs`, `Simulation/CrisisConfig.cs`, `UI/CrisisClockUI.cs`, `Unit/AnimalManager.cs`, `Simulation/PossessionSystem.cs`, `World/WorldEffectsManager.cs`
- **DevLog**: 2026-10-30

### 2.16 층 사이 약속 — 1층 쪽 뼈대 (Outcome·Clue·IBehaviorModifier)
- **설계 의도**: 3계층 개발 세부내역의 "층 사이의 약속". 1층은 **일어난 일**만 내보내고 의미를 붙이지 않는다. 2층은 그것을 받아 의미를 붙이고, 1층에는 행동 가중치로만 돌려준다. 이 경계를 먼저 코드로 두면 2·3층을 나중에 붙여도 1층을 다시 뜯지 않고, 1층을 2·3층 없이 시험할 수 있다.
- **구현 방식**: `Core/Outcome`(영역·좋음/나쁨·중요도·겪은 사람·목격자·직전에 본 것·개입 관여·한 줄 요약)과 `Clue`(대상 종류·ID·이름·눈에 띔·시각). `Core/OutcomeLog`는 일반 C# 클래스로 `SimulationManager.Outcomes`가 하나 갖는다(`SimulationEventLog`와 같은 방식, 씬 배선 없음). `Record`/`RecordClue`가 `OutcomeRecorded`/`ClueRecorded` 이벤트를 낸다. `Jobs/IBehaviorModifier.GetWeight(사람, 일, 대상)`을 2층이 구현해 `JobAssignmentSystem.AddBehaviorModifier`로 걸면 `GetScoreModifier` 끝에서 합산된다(믿음 내용 `BeliefSystem`, 신탁 `OracleSystem`). 곱하는 값(꿈 세기, 짐승에 대한 믿음, 믿음을 나눈 사람의 눈썰미)은 `IBehaviorScale` 하나로 받고 `TribeManager`가 건다. 슬롯이 비면 1층은 기본 점수·배율 1로 돈다. 발행처는 사냥 성공·실패, 채집·수확(`RecordGatherOutcome`), 위기(`CrisisSystem.Avert`, `RecordStrikeOutcome`), 죽음(`SimulationManager.RecordDeathOutcome` — 굶주림·열병·전쟁). 모두 `SimulationManager.RecordOutcome(outcome, 자리)`을 거치고, 여기서 날짜·시각과 목격자(그 자리에서 `SimulationEventLogConfig.outcomeWitnessRadius` 안의 같은 부족 사람, 겪은 사람 제외), 직전 창 안에 그 사람들이 본 Clue(`OutcomeLog.FillClues`, 같은 대상은 가장 눈에 띈 하나)를 채운다. Clue는 `SignPerception`의 지각 사건에서 나온다 — 신호가 나타나 2 Tick 이어지면 사건 한 번이고, 쿨다운과 습관화로 같은 짐승이 만드는 사건 수가 제한된다.
- **사용 기술**: C# 이벤트, 인터페이스 슬롯(받는 쪽 1층이 정의 → 의존 방향 2층 → 1층), ScriptableObject Config
- **트레이드오프**: 문서는 `Outcome`을 struct로 적었지만 목록 필드가 있어 class로 뒀다(구독자끼리 복사본이 갈라지지 않게). `DivineInvolved`는 문서상 3층이 남기는 표시인데, 그 경로가 없어 임시로 1층(`IsDivineInvolvedInHunt`)이 꿈·빙의 흔적을 보고 정한다 — 1층 판단에는 쓰지 않는다. 기존 연대기 로그(`SimulationEventLog`)와 따로 둬서, 연대기 문장과 2층 입력이 서로 묶이지 않게 했다. 습격으로 죽은 사람은 위기 Outcome 하나에 넣어, 2층이 같은 일을 두 번 받지 않게 했다. 가산과 배율을 슬롯 둘로 나눈 것은 `GetWeight`(더하는 값) 하나로 배율을 표현하면 기본 점수를 2층이 알아야 하기 때문이다. 가호 수치는 3층이 사람의 몸에 닿는 경로라 슬롯으로 옮기지 않았다.
- **관련 파일**: `Core/Outcome.cs`, `Core/OutcomeLog.cs`, `Jobs/IBehaviorModifier.cs`, `Jobs/JobAssignmentSystem.cs`, `Jobs/BehaviorConfig.cs`, `Simulation/SimulationManager.cs`, `Simulation/CrisisSystem.cs`, `Simulation/CrisisConfig.cs`, `Society/DiseaseSystem.cs`, `Society/RivalTribeSystem.cs`, `Core/SimulationEventLogConfig.cs`
- **DevLog**: 2026-11-06, 2026-11-09

---

### 2.17 지역 코어 — 물 흐름과 계절 수지
- **설계 의도**: 플레이어가 지도에서 범람원·언덕·습지를 읽을 수 있도록, 고도에서 강과 범람 범위가 나오고 계절마다 물이 실제 양으로 움직이게 한다(`Docs/Design/GameIntent.md` 6장). 화면 없이 돌려 안정성을 숫자로 검증한다.
- **구현 방식**: 고도는 노이즈 뒤에 물이 땅을 깎는 과정(스트림 파워 음해법 30회)을 거치고, 강 가까이의 낮은 땅을 눌러 범람원 띠를 만들고, 호수·습지 분지를 판다(바닥은 둘레의 가장 낮은 곳보다 낮게). `RegionTerrain`은 시작할 때 한 번 Priority-Flood로 웅덩이를 메우고(epsilon 추가) D8 흐름, 유역 면적, 강, HAND를 구한다. `RegionHydrology.StepSeason`은 칸마다 눈·증발·토양·지하수를 계산한 뒤 위쪽 칸부터 물을 내려보낸다. 물길에서 웅덩이가 먼저 차고, 메마른 땅이 일부를 머금고, 강은 둑 위로 올라간 수위만큼 HAND가 낮은 땅부터 넘긴다.
- **사용 기술**: 배열 중심 데이터, 최소 힙(Priority-Flood), 위상 순서 라우팅(큐에서 나온 순서를 뒤집어 사용), 버킷 모델
- **트레이드오프**: 계절 단위 한 번의 라우팅이라 강에 머무는 물이 없다 — 저장소가 단순해 물 수지가 정확히 닫힌다. 계절 평균 유량을 큰물 배수로 키워 수위를 낸다. 8방향 흐름이라 비탈에 평행한 줄이 생기고 평평한 땅에서는 강이 곧게 뻗는다. 한 분지의 물은 칸마다 깊이에 비례해 같은 비율로 차서 수면을 계산하지 않는다. 지역 밖 유입 강은 세계 지도 단계로 미뤘다.
- **관련 파일**: `World/RegionTerrain.cs`, `RegionHydrology.cs`, `RegionClimate.cs`, `RegionLand.cs`, `RegionCoreSettings.cs`, `RegionCoreConfig.cs`, `RegionCoreValidator.cs`, `RegionDebugView.cs`
- **DevLog**: 2026-11-10

### 2.18 지역 식생과 해마다의 강수
- **설계 의도**: 플레이어가 지도에서 숲·덤불·풀의 자리를 보고 땅의 수분을 읽고, 그 위에 사람이 남긴 변화와 가뭄의 흔적을 구분해 볼 수 있게 한다(`Docs/Design/GameIntent.md` 7장 2단계). 원래 식생은 땅이 정하고 스스로 바뀌지 않으며, 사람과 심한 가뭄만 바꾼다. 바뀐 곳은 천천히 돌아간다. 강수에는 장기 추세가 없고 가뭄이 있다.
- **구현 방식**: `RegionWeather`가 시드로 해마다 강수 배율을 차례로 만든다(보통 해는 삼각 분포, 가뭄은 시작 확률·길이·배율). 가뭄 해의 비율과 평균 배율로 보통 해의 배율을 맞춰 기대 평균이 1이 된다. `RegionHydrology.StepSeason`은 이 배율을 강수에 곱한다. `RegionVegetation`은 사전 실행의 기준 기간(100년) 동안 칸별 연평균 토양 수분과 계절별 평균을 모으고, 주변 3칸 안 땅의 평균 수분으로 원래 식생(숲·덤불·풀·성긴 풀, 강·호수 = 물, 자주 고이는 땅 = 습지)을 정한다. 지금 식생은 단계(0 맨땅 ~ 3 숲)로 들고, 원래 식생의 최대 단계까지만 해마다 돌아간다. 가뭄 해에 크게 마른 가장자리 땅은 2년 이어지면 한 단계 내려간다. 식량은 식생 표 × 계절 표 × 그 계절이 평소 대비 얼마나 젖었나로 낸다. `RegionSimulation`이 날씨 → 물 수지 4계절 → 식생을 한 해로 묶고 사전 실행(30 + 100 + 150년)을 맡는다.
- **사용 기술**: 배열 중심 데이터, 고정 시드 난수 수열 캐시, 상자 평균(제외 칸이 있는 이웃 평균), 단계형 상태 기계
- **트레이드오프**: 식생 상태를 피복률 같은 연속값이 아니라 4단계로 둬 지도와 식량 표가 단순하다 — 대신 단계가 바뀌는 해에 식량이 계단처럼 뛴다. 원래 식생을 주변 평균으로 정해 8방향 흐름의 줄무늬를 없앴지만, 평균 수분 분포가 좁아져 기준값에 민감하다. 가뭄 피해를 "가장자리 땅"으로 한정해 가뭄이 지도를 다시 그리지 않게 했다(넓게 마르게 했을 때는 숲이 원래 자리의 3분의 1만 남았다). 토양 수분이 해마다 거의 새로 차서 여러 해 가뭄의 누적 효과는 단계 하락으로만 나타난다.
- **관련 파일**: `World/RegionWeather.cs`, `RegionVegetation.cs`, `RegionSimulation.cs`, `RegionHydrology.cs`(강수 배율), `RegionCoreSettings.cs`, `RegionCoreValidator.cs`(`CheckWeather`·`CheckVegetation`·`ForecastSite`), `RegionDebugView.cs`(`RenderVegetation`)
- **DevLog**: 2026-11-11

### 2.19 시작 부족 고르기
- **설계 의도**: 플레이어가 시작할 때 땅과 부족들을 살피고 머물 부족을 고르게 해, 첫 선택의 이유가 지형과 부족의 모습에서 나오게 한다(게임 의도 문서 2장 "터를 고를 때 땅을 읽고 고민한다"). 고르는 동작은 빙의(짐승에 깃들어 찾아감)로 해서 사람에게 직접 명령하지 않는 원칙(3번 원칙 3)을 지킨다.
- **구현 방식**: `SimulationManager.EnsureCandidateTribes`가 `HumanManager.SpawnHumanGroups`로 서로 떨어진 무리를 만들고 무리마다 `IsPlayerControlled = false` 부족을 만든다. 플레이어 부족을 찾는 코드는 원래 플래그만 보므로, 고르기 전에는 위기·긴급 멈춤·숙고 창·첫 시련이 저절로 돌지 않는다. `PossessionSystem`은 플레이어 부족이 없으면 비용·소모·시간 제한을 건너뛴다. `TribeSelectionSystem`이 깃든 짐승 근처 부족을 찾고 Enter에 플래그를 켠 뒤, 나머지 부족은 사람에 `Departed`를 켜고 정착지·건물을 지운 다음 `RivalTribeSystem.AdoptAsNeighbor`로 수치 부족으로 바꾼다(부족 분열이 쓰는 방식과 같다). 위기와 시련은 플레이어 부족이 처음 보이는 프레임에 날짜를 잡는다.
- **사용 기술**: 플래그 전환, 기존 C# 이벤트 없이 폴링(위기·시련이 고르기 시스템을 몰라도 됨), 지워진 정착지·건물의 표시 정리
- **트레이드오프**: 고르기 전에는 모든 시작 부족이 사람 유닛으로 모든 시스템(작업·건설·씨족·숙고 결정)을 돈다 — 고른 뒤 수치로 바꿀 때 씨족·믿음 내용은 그대로 남는다. 위기·시련이 매 프레임 플레이어 부족을 찾지만 정해지면 멈춘다. 고르지 않은 부족의 정착지·건물을 지워 이웃 부족 표시 하나만 남긴다.
- **화면**: 정착지(모닥불)·이웃 부족 표시를 클릭하면 `UnitSelector.SelectedTribeId` → `UnitInfoUI`가 부족 정보를 보여 준다(사람 → 정착지 → 동물 순서로 찾음). 부족 색은 `WorldVisualConfig.GetTribeColor(tribeId)` 하나에서 나오고, 사람 몸은 회색 바탕 스프라이트에 부족 색을 곱해 칠한다.
- **관련 파일**: `Simulation/TribeSelectionSystem.cs`, `SimulationManager.cs`, `World/UnitSelector.cs`, `UI/UnitInfoUI.cs`, `World/WorldVisualConfig.cs`, `Unit/HumanViewManager.cs`, `Society/RivalTribeViewManager.cs`, `M0ScenarioSetup.cs`, `M0ScenarioConfig.cs`, `PossessionSystem.cs`, `CrisisSystem.cs`, `TrialSystem.cs`, `Unit/HumanManager.cs`, `Society/RivalTribeSystem.cs`, `SettlementManager.cs`, `BuildingManager.cs`, `SettlementViewManager.cs`, `BuildingViewManager.cs`, `World/CameraController.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-11-11

### 2.20 특이 개체 (영묘한 짐승)
- **설계 의도**: 플레이어가 화면에서 바로 알아보고 깃들고 싶어지는 짐승을 두고, 세계 안에서는 사람들이 그 짐승에 무언가 깃들었다고 느끼게 한다. 플레이어가 개입하지 않아도 마주침이 믿음의 씨앗이 되고, 깃들어 이끌면 더 빨리 믿는다. 굶주림이 사람들을 흉조를 무릅쓴 사냥으로 몰 수 있다(믿음과 현실의 충돌).
- **구현 방식**: `Animal.IsSacred` 플래그 하나와 종별 이름·색(`AnimalSpecies.SacredName/SacredColor`). `M0ScenarioSetup.MakeSacred`가 부족에서 먼 자연 개체를 고르거나 따로 낳는다. `AwarenessSystem`이 0.5초마다 마주침을 찾아 이상한 경험·Clue를 남기고, 이끈 사냥의 길잡이(또는 빙의했던 무리)가 특이 개체면 배율을 곱하고, 특이 개체가 사냥되면 흉조를 처리한다. `JobAssignmentSystem.SparesSacred`가 굶주리지 않으면 사냥 대상에서 뺀다. 뷰는 몸 색 + 부드러운 타원 빛을 `unscaledTime`으로 숨 쉬게 한다.
- **사용 기술**: 플래그 + Config 표, (사람 id, 짐승 id) 해시셋으로 한 번만 세기, 기존 알아차림 경로(`AddExperience`) 재사용
- **트레이드오프**: 특이 개체를 별도 종으로 만들지 않아 행동(무리·활동 시간·도망)은 같은 종과 같다. 흉조는 2층 해석 없이 1층에서 믿음을 바로 깎는다.
- **관련 파일**: `Unit/Animal.cs`, `AnimalSpeciesConfig.cs`, `AnimalManager.cs`, `AnimalViewManager.cs`, `Simulation/M0ScenarioSetup.cs`, `M0ScenarioConfig.cs`, `AwarenessSystem.cs`, `GodConfig.cs`, `PossessionSystem.cs`, `Jobs/JobAssignmentSystem.cs`, `UI/UnitInfoUI.cs`, `UI/GodUI.cs`
- **DevLog**: 2026-11-11

### 2.21 밤 모임·대화·소문
- **설계 의도**: 하루에 낮(일)과 밤(정착지 모임)의 리듬을 두고, 사람끼리 정보를 주고받는 첫 통로(대화)를 만든다. 특이 개체처럼 평소에는 만나기 어려운 것이 본 사람의 이야기로 부족에 알려지는 과정을 플레이어가 기록창과 정착지 정보에서 본다.
- **구현 방식**: `JobAssignmentSystem.Tick`이 밤(`SimulationClock.NightAmount > 0`)이면 `ProcessNight`로 먼저 처리한다 — 하던 일을 취소하고 모닥불 2칸 안으로 걸어가, 닿으면 쉬면서(피로 회복) 6칸 안의 모인 같은 부족 사람과 무작위로 짝을 지어 이야기한다(`Human.TalkPartnerId`, 4틱). 이야기를 건 사람이 끝날 때(또는 아침에) `Talked`를 낸다. `AwarenessSystem.HandleTalked`가 두 사람이 아는 특이 개체(`Human.KnownSacredAnimals`)를 서로 전하고, 그 부족에서 처음 퍼질 때 기록한다. 본 사람은 `CheckSacredSightings`에서 알게 된다. 아침이 되면 `EndNight`로 풀고 다시 일한다.
- **사용 기술**: Tick 상태 기계(모임 → 걷기 → 쉼/대화 → 아침), C# 이벤트로 1층(대화)과 소문 처리 분리, 사람 단위 지식 목록
- **트레이드오프**: 대화를 Job으로 만들지 않고 사람의 상태로만 둔다(작업 우선순위 목록에 없음). 소문은 정확하다(틀리거나 바뀌지 않는다). 지식은 특이 개체만 담는다 — 다른 정보(사냥터·위험)를 실을 자리는 같은 목록 구조로 늘린다.
- **관련 파일**: `Jobs/JobAssignmentSystem.cs`, `JobType.cs`, `BehaviorConfig.cs`, `Unit/Human.cs`, `HumanState.cs`, `HumanActivityLabelManager.cs`, `Simulation/AwarenessSystem.cs`, `SimulationClock.cs`, `UI/UnitInfoUI.cs`
- **DevLog**: 2026-11-11

### 2.22 구역별 풍부도 (식생 → 식량·나무, 벌목 → 식생)
- **설계 의도**: 터 둘레의 식생과 수분이 그 터에서 거둘 수 있는 식량과 나무의 양을 정하게 해, 플레이어가 지도의 숲·덤불·풀과 물을 보고 터를 견주게 한다. 가뭄 해에는 같은 땅에서도 열매가 줄고, 나무를 벤 자리는 풀밭이 되어 지도에 남는다(재설계 계획 R2, `강수 → 토양 수분 → 식생 → 무리의 식량 → 벌목 → 다시 식생`). 구역의 양은 숫자로 보여 주지 않고 열매 달린 칸의 수로 보인다(3번 원칙 4).
- **구현 방식**: `RegionZones`(순수 C#, `RegionSimulation.Zones`)가 지역을 8×8칸 구역으로 나눠 구역마다 식량의 양(`Food`)을 든다. 하루마다 `Grow(계절, 1/계절 일수)`가 구역 안 칸들의 `RegionVegetation.PlantFood` 합 × `ZoneFoodScale`만큼 더하고, 거두지 않은 양은 한 계절에 `ZoneFoodKeepPerSeason`만 남는 속도로 줄인다 — 구역의 양은 대략 한 계절 치에서 멈추고 겨울에 줄어든다. 구역마다 칸 좌표 해시로 "열매 자리"(`IsPatch`, 칸의 25%)를 정해 두고, 양 ÷ 한 번 거둘 양(`ZoneFoodPortion`)만큼의 자리에 열매가 달린다(`HasFruit`). `WildFoodRegenSystem`이 하루마다 `Grow`를 부르고 바뀐 칸(`ChangedTiles`)을 `TileData.FoodAmount`와 식량 아이콘에 옮긴다 — 채집 작업의 대상 찾기·정착지의 주변 자원 집계·건물 자리 찾기는 `TileData`를 그대로 읽는다. 사람이 열매를 거두면 `WildFoodRegenSystem.TakeFood` → `RegionZones.TakeFruit`가 구역에서 덜어 낸다. 나무는 쌓아 두는 값이 없다: 숲·덤불 칸의 `TileData.WoodAmount`를 식생 표(`WoodByType`)에서 읽고, 벌목을 마치면 `WorldGenerator.CutVegetation`이 `RegionVegetation.Cut`을 불러 그 칸을 풀밭으로 바꾸고 타일을 다시 칠한다. 부족 창고의 나무가 `BehaviorConfig.WoodStockTarget` 이상이면 사람들은 나무를 베러 가지 않는다. 식생이 바뀐 칸은 `WorldGenerator.TileTerrainChanged` 이벤트로 나무 아이콘이 따라간다. 해 넘김·벌목 뒤에는 `Zones.MarkDirty()`로 구역 산출량을 다시 읽는다.
- **사용 기술**: 배열 중심 데이터, 구역 산출량 캐시(계절·식생이 바뀔 때만 다시 계산), 칸 좌표 해시(시드 재현), 변경 목록으로 화면 갱신(바뀐 칸만 `SetTile`), C# 이벤트
- **트레이드오프**: 구역의 양을 칸의 열매로 옮기는 층을 둬 `JobAssignmentSystem`은 두 줄만 바꿨다(거두는 곳, 벤 뒤 식생) — 대신 양이 열매 자리 수 × 한 번 거둘 양을 넘는 구역은 화면에서 더 넉넉해 보이지 않는다. 식량이 상하는 속도를 하나의 비율로 둬 "한 계절 치에서 멈춤"과 "겨울에 줄어듦"이 같은 값에 묶여 있다. 나무는 한 번 베면 그 칸(100m)의 나무를 전부 얻고 칸 전체가 풀밭이 된다. 지역 코어의 한 해는 게임의 해가 바뀌는 날에 한꺼번에 계산해서, 그해의 강수와 가뭄에 따른 식생 변화가 해의 첫날에 정해진다.
- **검증**: `RegionCoreValidator.CheckZones`(headless) — 200년 안정성·같은 시드 재현, 가뭄 해의 가을 식량, 예측이 다른 세 터의 거둔 양과 굶은 날, 20년 벌목과 20년 쉼의 식생·나무·식량. 터 예측은 `SiteFoodForecast`(둘레 구역의 `NormalYearYield` 합 — 평소 해 기준).
- **관련 파일**: `World/RegionZones.cs`, `RegionSimulation.cs`, `RegionVegetation.cs`(`PlantFoodNormal`), `RegionCoreSettings.cs`(`Zone*`), `RegionCoreValidator.cs`, `WorldGenerator.cs`(`BuildRegionZones`·`CutVegetation`·`RegionWood`·`TileTerrainChanged`), `WildFoodRegenSystem.cs`, `ResourceOverlayManager.cs`, `Jobs/JobAssignmentSystem.cs`(`HarvestJob`), `Simulation/M0ScenarioSetup.cs`(`DepleteFood`)
- **DevLog**: 2026-11-11

### 2.23 구역별 동물 개체 수 (풀 → 사슴 → 늑대, 사냥 → 개체 수)
- **설계 의도**: 플레이어가 지도에서 사슴 무리가 어디에 있고 계절마다 어디로 옮기는지를 보고 터와 사냥 의존을 판단하게 한다. 한 곳에서 사냥을 많이 하면 그 둘레의 사슴이 줄고, 쉬면 몇 해 뒤 돌아온다. 가뭄과 벌목은 풀을 줄여 사슴 수로 이어진다(재설계 계획 R3, 3.9 D "먹이사슬").
- **구현 방식**: `RegionFauna`(순수 C#, `RegionSimulation.Fauna`)가 구역(8×8칸)마다 사슴·늑대 수를 실수로 든다. 사슴의 상한은 구역의 풀(`RegionVegetation.Forage`) × 영양 단계 효율 ÷ 한 마리가 드는 양이고, 늑대의 상한은 구역의 사슴 ÷ `PredatorNeedHerbivores`다. 하루마다 `Step`이 가장자리 유입 → 봄 번식 → 이웃 구역으로 이동 → 포식 → 굶주림 순서로 돌고, 종마다 지역 전체가 `FaunaMaxPerSpecies`(120)를 넘으면 같은 비율로 줄인다. 사슴의 상한은 구역 사이에 고르게 두지 않고 무리의 터에 몰아 준다: 처음 한 번(`PickGrounds`) 둘레 5×5구역의 한 해 풀이 많은 구역부터 서로 6구역 넘게 떨어진 12곳을 고르고, 구역의 상한 = 그 계절의 풀 × (터 밖 비율 + Σ exp(−거리² ÷ 2σ²))를 지역 전체의 합이 "풀의 합 × 효율 ÷ 한 마리가 드는 양"이 되게 다시 맞춘다. 그래서 지역 전체의 수는 풀(가뭄·벌목)을 따르고, 어디에 사는지는 터가 정한다. 이동은 이웃 구역 사이에 (수a × 상한b − 수b × 상한a) ÷ (상한a + 상한b)에 비례해 옮겨 "수 ÷ 상한"이 같아지는 쪽으로 흐른다. 겨울에는 식생별 풀 표가 달라(`ForageWinterByType`) 여름에는 풀밭, 겨울에는 숲·덤불로 모인다. 화면 쪽은 `AnimalManager.SyncFauna`가 하루에 한 번 맞춘다: 구역을 묶음(사슴은 가장 가까운 무리의 터 `GroundOfZone`, 늑대는 16×16구역 격자)으로 나눠 묶음마다 무리 하나를 두고, 지역 전체 수(반올림)를 묶음에 나눠(소수점 아래가 큰 묶음부터) 남는 짐승은 이웃 묶음의 무리로 걸어가게 하고 그래도 남으면 없애고 모자라면 낳는다. 무리는 묶음에서 설 수 있는 칸이 있는 구역 가운데 수가 가장 많은 구역에 머문다. 사람이나 늑대가 짐승을 잡으면 `AnimalManager.Kill`이 그 구역의 수에서 1을 뺀다.
- **사용 기술**: 배열 중심 데이터, 계절별 구역 풀 캐시(식생·해가 바뀔 때만 다시 계산), 보존되는 이웃 교환(작은 단계로 나눠 안정), 큰 나머지 방식 배분, 죽은 개체 정리 이벤트(`AnimalRemoved`), 걸을 수 있는 땅 덩어리 번호(`WorldGenerator.CanWalkBetween`)
- **트레이드오프**: 구역 수는 실수이고 화면은 정수라서 하루 한 번 맞출 때 짐승이 생기거나 사라지는 것이 보일 수 있다. 플레이 중의 포식은 화면의 늑대가 잡는 것으로만 세고(`PredationByField` 끔) 건너뛰는 시간·headless는 구역 계산이 포식한다 — 두 계산의 포식량이 같다는 보장은 없다. 동물은 직선으로 움직여 무리의 자리가 강 건너로 바뀌면 따라가지 못한다. 종의 역할(초식·포식)은 Config 칸 없이 종의 성질로 정한다. 무리의 터를 계절마다(또는 해마다) 다시 고르는 방식은 버렸다 — 터가 멀리 바뀌면 이웃 구역으로 옮기는 속도로는 따라가지 못해 굶었다(headless에서 지역 전체가 절반으로 줄었다). 풀의 양에 지수를 주어 몰리게 하는 방식도 버렸다 — 지도의 풀이 40칸 규모에서는 비슷해 거의 모이지 않았다. 터는 한 번 고르면 옮기지 않으므로 벌목·불로 터 둘레의 풀이 줄면 그 터의 상한만 줄고 다른 곳에 새 터가 생기지는 않는다.
- **활동 시간대와 취침**: 종마다 활동 시간대(낮·밤·늘)가 있고, 그 밖의 시간대에는 가운데 `offPeriodSleepShare`만큼만 자고(`Animal.IsSleeping`) 나머지는 깨어서 낮은 확률로 좁게 움직인다(`IsResting`, 사냥 안 함). 시간대의 진행도는 `SimulationClock.DayPartProgress`(낮이면 낮의, 밤이면 밤의 0~1), 밤의 기준은 `IsNightPart`(어두워지기 시작한 때부터). 사람은 밤 모임(`JobAssignmentSystem.ProcessNight`)에서 `DayPartProgress`가 `nightSleepStart`를 넘으면 하던 이야기를 마치고 `HumanState.Sleeping`이 된다. 자는 유닛의 표시는 `WorldSprites.SleepMark`(사람·짐승 뷰가 자식 스프라이트로 띄움, 멈춘 동안에도 움직이게 `Time.unscaledTime`).
- **정찰과 사냥패**: 사냥감 고르기는 정착지에서 12칸 안만 보므로(`TryAssignHuntJob`), 무리의 터가 그보다 멀면 사냥이 일어나지 않는다. 그래서 부족 단위의 두 단계를 둔다 — ① 아침에 `BeginForays`가 부족마다 정찰꾼 한 사람(`Human.OnScout`, 목적지 `ForayTarget` = 정착지 + 이번 방향 × 그 방향의 정찰 거리)을 정하고, `ProcessForay`가 걷는 동안 `FindPreyNear`(10칸)로 무리를 찾으면 `Tribe.HerdSighting*`에 적고 돌아온다. 정찰 거리는 방향마다 따로 기억한다(`Tribe.ScoutReach[8]`): 처음 가는 방향은 `scoutDistance`(24칸)이고, 끝까지 가서 무리를 못 봤으면 `RememberEmptyDirection`이 그 방향을 `scoutDistanceStep`(12칸)만큼 늘려(`scoutDistanceMax` 60칸까지) 다음에 그 방향 차례가 오면 더 멀리 간다. 무리를 본 방향은 늘지 않는다. 사람은 쉬지 않고 34칸쯤 걸으면 탈진하므로(피로 Tick당 2.5, 기준 95) 정찰꾼·사냥패는 탈진하면 그 자리에서 쉬었다가 이어 가고, 밤 모임에도 돌아오지 않는다. 떠난 지 `forayMaxDays`(3일)가 지나면 돌아온다. 나가 있는 정찰꾼이 있는 동안은 새 정찰꾼을 보내지 않는다. 무리를 찾은 뒤에는 정찰이 준다: 정찰꾼이 무리를 보면 부족이 그 방향과 칸을 기억하고(`HerdKnownInDirection`·`HerdKnownTile`), `NextScoutDirection`이 아는 방향만 돌며 목적지는 마지막으로 본 칸이 된다. 사냥패가 갈 무리를 기억하는 동안(`HasHerdSighting`, `herdSightingKeepDays` 30일까지)과, 아는 방향이 있으면서 마지막 사냥패(`LastHuntPartyDay`)나 "무리가 작다"는 보고(`LastSmallHerdDay`)로부터 `huntPartyCooldownDays − scoutLeadDays`일이 지나지 않은 동안은 정찰꾼을 보내지 않는다. 가 봤는데 무리가 없으면 `RememberEmptyDirection`이 그 방향을 잊고, 아는 방향이 모두 비면 다시 여덟 방향을 돈다. 방향의 끝점 대신 본 칸으로 가게 한 것은, 무리가 경로 끝에서 10칸쯤 벗어나 있으면 같은 방향을 다시 가도 못 보고 잊는 일이 되풀이됐기 때문이다. ② 아침에 본 것이 있고, 지난 사냥패가 떠난 지 `huntPartyCooldownDays`(15일)가 지났고, 그 무리가 `huntPartyMinHerd`(4마리) 이상이면 사냥패(`OnHuntTrip`)가 그 무리가 지금 있는 자리로 가고, 6칸 안에 닿으면 `TryAssignHuntJob(fromForayTarget)`이 그 자리를 기준점으로 사냥감을 고른다(이후는 평소의 Hunt 작업). Job을 새로 만들지 않고 사람의 표시(`OnScout`·`OnHuntTrip`)와 이동 목표만 쓴다 — 쉼·밤 모임과 같은 방식. 정찰 기억은 저장하지 않는 행동 기억이다. 대안으로 사냥 범위 자체를 넓히는 방법은 버렸다: 채집과 같은 기준점을 쓰는 까닭(사람들이 정착지 둘레에 머물게)이 무너지고, 24칸을 쫓다가 추격 시간 초과로 끝났다.
- **검증**: `RegionCoreValidator.CheckFauna`(headless) — 200년 안정성·같은 시드 재현, 풀밭 구역과 숲·덤불 구역의 여름·겨울 수, 가뭄 해의 겨울 수, 터 둘레 사냥 15년과 쉼 15년.
- **관련 파일**: `World/RegionFauna.cs`, `RegionSimulation.cs`, `RegionVegetation.cs`(`Forage`), `RegionCoreSettings.cs`(동물 개체 수 값), `RegionCoreValidator.cs`(`CheckFauna`), `WorldGenerator.cs`(`CanWalkBetween`), `Unit/AnimalManager.cs`(`SyncFauna`·`Kill`·`EnsureFaunaPopulated`), `AnimalSpeciesConfig.cs`(묶음 크기), `AnimalViewManager.cs`, `Simulation/M0ScenarioSetup.cs`, `Jobs/JobAssignmentSystem.cs`(사냥감 고르기)
- **DevLog**: 2026-11-13

### 2.24 무리 명령과 흔적 기록 (3층 → 1층)

- **설계 의도**: 플레이어가 사람 개인이 아니라 무리에게 명령한다 — 무엇에 기댈지(의존), 어디에 살지(터), 땅을 어떻게 바꿀지(불·개간), 어느 쪽을 살필지. 명령은 목표와 비중만 정하고 누가 할지는 작업 AI의 점수가 정한다. 명령의 결과(버려진 터, 탄 자리, 연 풀밭, 준 사슴 무리)가 지도에 남아 다음 판단의 재료가 된다.
- **구현 방식**: `BandOrders`는 `Tribe.Orders`에 붙은 데이터(의존 칸, 불 놓을 칸, 개간할 자리, 살필 방향). `BandOrderSystem`이 터 옮기기(`TryMoveSettlement` — 정착지 자리·타일 소유·배회 범위를 새 칸으로, 건물은 `BuildingManager.AbandonBuildingsOfTribe`, 창고는 사람 수 × 드는 양까지), 불(`TryOrderFire` → `JobType.SetFire` 작업 → `JobAssignmentSystem.FireLit` → 한 겹씩 번지는 너비 우선 탐색, 칸마다 `WorldGenerator.BurnVegetation`), 개간(`TryOrderClear` — 둘레의 덤불·숲 칸 목록을 들고, 0.5초마다 벤 칸을 `TraceLog.ClearedTiles`에 옮기고 아직 안 벤 칸에 `JobType.ChopWood` 작업을 몇 개씩 걸어 둔다. 작업 AI는 개간 명령이 있으면 벌목에 점수를 더하고 나무가 넉넉해도 벤다)을 실행한다. 의존과 살피기는 작업 AI가 `tribe.Orders`를 직접 읽는다(사냥 점수, 사냥패 간격·사람 수, 다음 정찰 방향). 플레이어가 이끌지 않는 사람 유닛 부족의 의존은 `FillOtherTribeOrders`가 날마다 채운다(무리를 알면 사냥 쪽, 모르면 채집 쪽). `TraceLog`는 화면과 분리된 순수 데이터로 `BandOrderSystem.Trace`가 들고 있고, 저장과 떠난 땅의 기록에 이진으로 들어간다(`Write`/`Read`).
- **사용 기술**: C# 이벤트(`FireLit`, `SettlementMoved`), 시드가 있는 `System.Random`(같은 날 같은 칸의 불은 같은 모양), 칸마다 `SpriteRenderer` 하나인 탄 자리 표시. 개간은 새 작업 종류 없이 기존 벌목 작업을 미리 걸어 두는 방식이다.
- **트레이드오프·대안**: 터 옮기기는 이동 중 상태가 없어 단순하지만, 명령하는 순간 시야·성소가 먼저 새 터로 간다. 불 놓기·개간 작업은 부족을 가리지 않고 가장 가까운 사람이 예약한다(지금은 플레이어 부족만 땅에 손대기를 명령한다). 개간의 벌목은 나무를 창고에 계속 쌓는다(81칸에 760) — 쌓인 나무를 쓰는 곳이 생기기 전까지는 숫자만 커진다. 개간을 "벌목 작업 + 점수"로 만들어 작업 AI에 새 규칙을 거의 더하지 않았다(4번 구현 원칙 2). 탄 자리 표시는 칸마다 오브젝트라 큰 불이 여러 번이면 수백 개가 된다 — 늘어나면 텍스처 한 장으로 바꾼다.
- **관련 파일**: `Society/BandOrders.cs`, `Society/BandOrderSystem.cs`, `World/TraceLog.cs`, `UI/BandOrdersUI.cs`, `Jobs/JobAssignmentSystem.cs`(의존·살피기·불 놓기·개간), `Jobs/BehaviorConfig.cs`("무리 명령"), `World/WorldGenerator.cs`(`BurnVegetation`·`BurnableStage`·`CutVegetation`), `Society/BuildingManager.cs`(`AbandonBuildingsOfTribe`)
- **DevLog**: 2026-11-16, 2026-11-23

### 2.25 연 단위 함수와 시대 넘기기

- **설계 의도**: 플레이어가 한 터에서 살아 본 뒤 먼 뒷날로 넘어가, 자기가 남긴 것(불 놓은 자리, 다닌 길, 벤 숲, 사냥당한 사슴 무리, 커진 마을)을 지도에서 찾게 한다. 건너뛴 시간도 같은 땅 계산 위에서 흐른다 — 따로 꾸며 낸 결과를 붙이지 않는다.
- **구현 방식**: `EraTransition.SkipRoutine`(코루틴)이 시간을 멈추고(`TimeControl.AddHold`) 해마다 `WorldGenerator.StepRegionYear`(강수·물·식생 + 타일 다시 칠하기) → `BandYearModel.StepFaunaYear`(사슴·늑대) → `BandYearModel.StepYear`(사람 수·사냥·벌목)를 돌린다. 끝나면 `BandOrderSystem.ApplyTracesToLand`(불 자리 → 풀밭, 많이 다닌 칸 → 길), 날짜 넘김(`SimulationClock.JumpToDay` + `SimulationManager.SyncRegionYear`), 사람 바꾸기(옛 사람 `Departed`, 새 사람 `HumanManager.CreateHuman`), 마을 세우기(`BuildingManager.TryPlaceFinishedBuilding`) 순서다. `BandYearModel`은 Unity를 참조하지 않는 순수 C#이고 상태(`State`)와 값(`Settings`)을 밖에서 받는다.
- **사용 기술**: 코루틴(해마다 한 프레임), `[Serializable]` 설정 클래스를 ScriptableObject(`EraConfig`)에 넣어 Inspector에서 조절.
- **같은 함수를 쓰는 곳**: 이웃 부족(수치)은 게임의 해가 바뀔 때 `RivalTribeSystem.StepRivalYearsIfYearChanged`가 부족마다 `State`(사람 수는 소수로 이어 감)를 들고 한 해씩 돌린다. 떠나온 땅에 남은 갈래는 그 땅으로 돌아올 때 따라잡기(`WorldMapSystem.HandleRegionPrerunDone`) 안에서 돈다.
- **트레이드오프·대안**: 연 단위 함수의 값은 사람 유닛 계산에 맞춘 것이 아니라 두 계산이 다른 사람 수를 낼 수 있다(재설계 계획 3.3의 비교가 남았다). 날짜를 건너뛰는 동안 `DayAdvanced`를 부르지 않아 날마다 도는 시스템(믿음·숙고·질병 등 동결된 것 포함)은 100년을 겪지 않는다. 이웃 부족은 한 번에 5년까지만 돌려, 시대 넘기기의 100년은 이웃에게 지나가지 않는다.
- **관련 파일**: `Simulation/EraTransition.cs`, `Simulation/EraConfig.cs`, `Society/BandYearModel.cs`, `Society/BandOrderSystem.cs`(`ApplyTracesToLand`), `Society/RivalTribeSystem.cs`, `World/TraceLog.cs`, `UI/BandOrdersUI.cs`
- **DevLog**: 2026-11-16, 2026-11-23

### 2.26 세계 지도 (육각 타일)와 먼 땅으로 떠나기

- **설계 의도**: 플레이어가 지금 사는 땅 밖의 지형과 기후를 세계 지도에서 읽고, 살피러 보낸 뒤 떠날지 버틸지, 모두 갈지 일부만 갈지를 정하게 한다. 세계 타일 한 칸이 지형 지도 한 장이고, 그 타일의 기후가 지형 지도의 식생·사슴 수를 바꾼다.
- **구현 방식**: `HexWorld`(순수 C#)가 시드에서 대륙·고도 → 기온(위도 + 고도) → 강수(위도 곡선 × 바다에서 먼 정도 × 산 뒤편) → 큰 강(웅덩이 메우기 → 흐름 누적) → 기반암 → 바이옴 이름표(`Classify`)를 만든다. 좌표는 뾰족한 쪽이 위인 육각 타일의 (열, 줄)이고 홀수 줄을 반 칸 민다(`Neighbor`). `ToRegionClimate`가 타일의 연 강수 비율과 기온 차이를 기준 기후에 입혀 지역 코어에 넘기고, 지형 지도의 시드는 `RegionSeed`(세계 시드 + 타일 번호)다. `WorldSession`(정적)이 지금 타일·살핀 타일(`Reveal` — 살핀 타일의 이웃은 멀리서 본 타일)·남은 갈래·들고 가는 것(`Arrival`)을 갖는다. `WorldMapSystem.TryScout`는 정해 둔 날수 뒤에 맞닿은 타일을 살핀 것으로 바꾸고, `TryMigrate`는 `Arrival`을 채운 뒤 씬을 다시 연다 — 새 씬의 `WorldGenerator`가 `WorldSession.CurrentRegionSeed`·`CurrentClimate`로 지형 지도를 만들고, 떠나온 무리가 그 땅에 서서 플레이어 부족이 된다. `WorldMapUI`는 열려 있는 동안 시간을 멈추고(`TimeControl.AddHold`), 타일 정보를 말로만 보여 준다.
- **사용 기술**: 육각 격자의 offset 좌표, priority-flood 방식의 웅덩이 메우기와 흐름 누적, 씬 다시 열기 너머로 남는 정적 상태, `[Serializable]` 설정을 ScriptableObject(`WorldMapConfig`)에 넣기.
- **두 지도 잇기(R6-4)**: 떠날 때 `RegionMemory.Capture`가 사람이 바꿀 수 있는 것만 복사한다 — 식생(`RegionVegetation.CopyChangeableState`: 단계·까닭·까닭의 해·회복 진행·가뭄 압박), 구역별 사슴·늑대 수, 지역 코어의 해, 그리고 `WorldMapSystem`이 채우는 흔적 기록·길·다 지은 건물·무덤 터·마지막 터. 땅의 나머지(고도·물·원래 식생)는 같은 시드로 다시 만들면 같아서 적지 않는다. 돌아오면 `WorldGenerator.RegionPrerunDone`(사전 실행 직후, 타일을 칠하기 전) 이벤트에서 `RestoreLand`로 덮고 흐른 해만큼 `RegionSimulation.StepYear` → `BandYearModel.StepFaunaYear` → 남은 갈래의 `BandYearModel.StepYear`를 돌린다. 그래서 첫 화면부터 따라잡은 땅으로 칠해진다. 건물·장소·흔적은 무리가 선 뒤(`TryApplyArrival`)에 놓는다. 세계 지도 정보 창은 기록이 있는 타일에 말 두 줄을 더한다(살다 떠난 땅, 떠날 때 숲이 성겼는지).
- **타일 값 → 지형 지도(R6-2 일부)**: 타일의 지형 종류는 기복(`ReliefMeters` 배율)을, 기반암은 돌·광석 광맥의 노이즈 기준을 바꾼다. 둘 다 시작 타일 값으로 나눈(뺀) 상대값이라 시작 타일은 예전 그대로다(`WorldSession.CurrentReliefFactor`·`CurrentDepositShift`).
- **트레이드오프·대안**: 씬을 다시 여는 방식이라 사람 이름·2층 상태가 이어지지 않는다. 땅을 통째로 저장하는 대신 시드 + 바뀐 값으로 두어 한 장의 기록이 약 1.2MB다(칸마다 단계·까닭 1바이트씩, 까닭의 해·가뭄 압박 4바이트, 회복 진행 8바이트). 남은 갈래는 세계 지도에서 보이는 수(강수 상한 규칙)와 돌아왔을 때 합쳐지는 수(땅 위의 연 단위 함수)가 따로 계산된다 — 땅이 로드되지 않은 타일에서 연 단위 함수를 돌릴 수 없어서다. 타일 가장자리 맞춤, 큰 강이 지형 지도로 들어오고 나가는 자리, 1차 생산을 기온·비옥도로 다시 계산하는 것은 만들지 않았다(가장자리는 재설계 계획 5장의 남은 결정, 1차 생산은 사용자가 확인한 R2 값을 바꾼다).
- **곁들여 고친 것**: 씬이 열릴 때 `SimulationManager.Start`와 `WorldGenerator.Start`가 둘 다 `Generate`를 불러 사전 실행이 두 번 돌던 것을, `WorldGenerator.Start`가 이미 만든 땅이면 건너뛰게 했다(Start 순서는 정해져 있지 않다).
- **관련 파일**: `World/HexWorld.cs`, `World/WorldSession.cs`, `World/WorldGenerator.cs`, `World/RegionMemory.cs`, `World/RegionVegetation.cs`, `Simulation/WorldMapSystem.cs`, `World/WorldMapConfig.cs`, `UI/WorldMapUI.cs`
- **DevLog**: 2026-11-16, 2026-11-23

### 2.28 저장 최소형

- **설계 의도**: 플레이어가 판을 끊었다가 이어 가게 한다. 게임 의도 문서의 "저장: 시드 + 시뮬레이션 상태 + 흔적"을 가장 작은 형태로 만든다 — 땅을 읽고 남긴 것이 이어지는 것을 먼저 지키고, 사람 개개인과 2층 상태는 뒤로 미룬다.
- **구현 방식**: `SaveSystem`(씬의 `SaveSystem` 오브젝트)이 F5/F9를 받는다. 저장은 `BinaryWriter`로 한 파일(`Application.persistentDataPath/save1.civ`)에 적는다: 머리(매직·판 번호) → 세계(세계 시드, 지금 타일, 아는 타일, 남은 갈래, 떠나온 땅의 기록들) → 지금 땅(`WorldMapSystem.CaptureCurrentLand` — 떠날 때와 같은 `RegionMemory`) → 플레이어 부족 수치 → 이웃 부족 수치. 임시 파일에 다 쓴 뒤 바꿔 넣는다. 불러오기는 파일을 읽어 `WorldSession.PrepareRestore`(다음에 세계를 만들 때 지금 타일·아는 타일을 되돌림), `WorldSession.Arrival`(`FromSave` 표시), 지금 땅을 떠난 땅의 기록 자리에 넣고 씬을 다시 연다 — 그 뒤는 먼 땅에서 돌아올 때와 같은 길(따라잡을 해 0)이다. 이웃 부족은 플레이어 부족이 선 다음 프레임에 `TribeManager.CreateTribe` + `RivalTribeSystem.AdoptAsNeighbor`로 세운다.
- **사용 기술**: `System.IO.BinaryWriter/BinaryReader`, 씬 다시 열기 너머로 남는 정적 상태, `Time.unscaledDeltaTime`으로 사라지는 알림 글자.
- **트레이드오프·대안**: JSON 대신 이진으로 적었다 — 칸마다 값이 6만 5천 개라 JSON이면 몇 배 커진다. 사람 개개인·2층 상태를 적지 않아 불러온 판은 같은 수의 새 사람과 빈 믿음에서 시작한다(R7 결정과 함께 넣는다). 판 번호(`Version`)가 다르면 읽지 않는다 — 판 번호를 올리면 이전 저장은 버려진다.
- **관련 파일**: `Simulation/SaveSystem.cs`, `World/WorldSession.cs`, `World/RegionMemory.cs`, `World/TraceLog.cs`, `Simulation/WorldMapSystem.cs`
- **DevLog**: 2026-11-23

### 2.27 뜻 붙이기 (2층 — 기대·공 돌리기·규범·의미 슬롯), 위기 임시안

- **설계 의도**: 플레이어가 개입하지 않아도 부족이 겪은 일에서 믿음의 씨앗이 생기게 한다. 어떤 일이 생기기만 하면 붙던 이정표형 믿음 대신, "기대와 어긋난 중요한 일 → 그 직전에 본 것에 공이나 탓"이라는 한 가지 규칙에서 나온다. 1층은 일어난 일만 내보내고, 뜻은 2층이 붙인다.
- **구현 방식**: `MeaningSystem`이 `SimulationManager.Outcomes.OutcomeRecorded`를 구독한다(창구가 `Awake`에서 만들어져 `Update`에서 한 번 건다). 부족마다 영역 셋(먹을 것·몸·안전)의 기대(0~1)를 갖고, 일이 올 때마다 `기대 += (결과 − 기대) × 배우는 비율 × 중요도`로 움직인다. `|결과 − 기대| × 중요도`가 기준을 넘으면 그 Outcome의 `Clues` 가운데 `눈에 띈 정도 × 해석 틀(종류별 값)`이 가장 큰 것을 골라 `Attribution`(대상 종류·ID·이름, 쌓인 값, 횟수, 처음·마지막 날, 출처 영역, 부모 ID)에 좋은 일이면 더하고 나쁜 일이면 뺀다. 본 것이 없으면 세기만 한다(`UnexplainedCount`). 쌓인 값의 크기가 기준을 넘으면 한 번 `Formed` 이벤트 + 기록창 한 줄(`SimulationEventType.BeliefBorn`) + `BeliefSystem.AddBelief`. 마지막으로 공이 돌아간 지 오래된 것은 날마다 0 쪽으로 옅어지다 지워진다. 규범(S4)은 `MeaningSystem`이 `IBehaviorModifier`로 건다 — `FollowSign`에는 입에 올린 길잡이 짐승마다 ±값을, 대상이 정해진 `Hunt`에는 입에 올린 짐승이면 음의 무한대를 돌려주고, 1층은 그 값을 받은 대상을 고르지 않는다(`JobAssignmentSystem.IsForbiddenTarget`). 의미 슬롯(S8)은 `SimulationManager.DeathRegistered`(1층 신호)가 연다: `MeaningSlot`에 후보 답(`SlotAnswer` — 실용·땅·믿음)을 넣고, 시한 동안 장소에 돌아간 공이 그 장소의 답을 올리며(`MoveSlotSupport`), 시한이 끝나면 `Custom`(부모 = 답을 떠받친 생각의 ID)으로 굳는다. 죽은 이를 둘 자리는 `WorldGenerator.AddLandmark(LandmarkKind.Grave, …)`로 세워서, 그리기(`ResourceOverlayManager`)와 지각(`PlacePerception`)이 다른 장소와 같은 길로 돈다. 굶주린 늑대는 `CrisisSystem.WolvesAreHungry`(겨울 + 지역의 사슴 < 늑대 × 기준)가 위기의 시작 조건이다. 굶주림은 `UrgentEventSystem.HandleDayAdvanced`가 플레이어 부족의 창고가 빈 날을 세어, 정해 둔 날수에 Outcome(먹을 것·나쁜 일)을 내고 `Raise`로 멈춘다. 권위가 쌓이는 계산은 `TribeManager.NeedsTicked`(1층 신호)를 받은 `LeadershipSystem.ApplyAuthorityGain`(2층)이 한다.
- **사용 기술**: C# 이벤트 구독(1층 → 2층 한 방향), 지수 이동 평균 꼴의 기대 갱신, ScriptableObject Config(`MeaningConfig`, `UrgentEventConfig`).
- **트레이드오프·대안**: 믿음 내용 18종(`BeliefContent`)에 태워 넣지 않고 따로 둔다 — 18종은 정해 둔 목록이고 여기는 본 대상마다 생겨서 한 구조에 넣으면 동결된 코드를 고쳐야 한다. 무덤 터를 새 구조 대신 눈에 띄는 장소의 한 종류로 둔 것은 그리기·이름표·지각을 다시 만들지 않기 위해서다 — 대신 땅이 만든 장소의 종류 수를 상수(`NaturalLandmarkKinds`)로 고정해 지도 생성 결과가 달라지지 않게 했다. 잡지 않는 대상을 음의 무한대로 알리는 것은 슬롯 인터페이스를 늘리지 않는 방법이다. 기대는 부족 단위다(사람마다 두지 않음 — 사회적 값은 부족 레벨). 같은 쪽 일이 거듭되면 기대가 따라가 어긋난 정도가 줄어, 늘 좋은 터에서는 좋은 일에 공이 돌아가지 않는다. 플레이어가 관여한 일은 Config로 빼 두었다(알아차림과 두 번 세지 않게).
- **관련 파일**: `Society/MeaningSystem.cs`, `Society/MeaningConfig.cs`, `Simulation/UrgentEventSystem.cs`, `Simulation/UrgentEventConfig.cs`, `Society/LeadershipSystem.cs`, `Society/TribeManager.cs`, `Society/DiseaseResponse.cs`, `Simulation/CrisisSystem.cs`, `World/Landmark.cs`, `Jobs/IBehaviorModifier.cs`, `Core/Outcome.cs`, `Core/OutcomeLog.cs`
- **DevLog**: 2026-11-16

### 2.29 화면 구성 — 지도가 먼저, 무리 명령 바, 땅의 일로 멈춤

- **설계 의도**: 플레이어가 화면에서 지도를 먼저 보고, 계절마다 터·의존·땅에 손대기를 다시 정할 이유를 만나게 한다. 글자 패널(지도자·씨족·믿음·진행 막대)은 접어 두고, 플레이어가 실제로 쓰는 무리 명령을 화면 아래 가운데에 둔다. 정보는 문장보다 아이콘과 지도 위 표시로 보인다.
- **구현 방식**: `BandOrdersUI`가 폭 900의 가로 바를 코드로 만든다 — 묶음마다 아이콘 버튼(`UIIcons`의 열매·화살·움막·도끼·불꽃·나침반·모래시계), 설명은 맨 아래 한 줄(`Say`가 적고 몇 초 뒤 평소 문구로). 자리 고르기(터·불·개간)는 `Picking` 열거형 하나로 다룬다. 개입 바는 `GodUI.SetInterventionDock(높이, 보임)`으로 무리 명령 바 위에 올리고 [권능] 버튼으로 여닫는다(고르기 창도 같이 올라간다). `SimulationHud`는 접힌 동안 머리 줄만 남기고 나머지 자식을 끈다. 글꼴과 색은 `UIStyleConfig`(font·boldFont·titleFont, 색·모서리)에서 읽고 `UITheme.StyleText`가 굵은 역할에 따로 그린 글꼴을 쓴다. 멈춤은 `UrgentEventSystem`이 낸다: 계절(`SimulationClock.SeasonChanged`), 가뭄(지역 코어의 해가 넘어간 날 `RegionWeather.IsDrought`), 터 둘레 5×5구역의 열매 비율(`RegionZones.FruitCount / PatchCount`), 무리를 알게 된 날(`Tribe.HerdKnownInDirection`). 멈춘 까닭은 `BandOrdersUI`가 위 띠 아래에 한 줄로 띄운다. `HerdTrackView`는 플레이어 부족이 기억하는 무리의 칸에 발굽 자국 스프라이트를 놓고, 카메라를 멀리 빼면 자국을 키운다. 사냥패의 최소 마릿수는 의존 칸마다 다르다(`BehaviorConfig.GetHuntPartyMinHerd`).
- **사용 기술**: 코드로 그린 32×32 아이콘 스프라이트, 동적 글꼴(TTF)을 ScriptableObject로 연결, `Time.unscaledDeltaTime`으로 도는 알림 타이머.
- **트레이드오프·대안**: 캔버스가 1920×1080 기준으로 늘어나 픽셀 글꼴이 화면 픽셀에 정확히 맞지 않는다(맞추려면 정수 배율 캔버스가 필요하다). 리치 텍스트의 `<b>`는 엔진이 굵게 그려 따로 그린 굵은 글꼴과 모양이 다르다. 개입 바를 접어 두면 그 안의 상태 줄(빙의 안내 등)이 안 보여, 깃들어 있는 동안은 스스로 보이게 했다. 계절마다 멈추는 것은 한 해에 네 번 플레이어를 부르는 가장 단순한 방법이다 — 자주 끊긴다고 느끼면 `UrgentEventConfig`에서 끈다.
- **관련 파일**: `UI/BandOrdersUI.cs`, `UI/GodUI.cs`(`SetInterventionDock`), `UI/SimulationHud.cs`, `UI/ResourceBarUI.cs`, `UI/UITheme.cs`, `UI/UIStyleConfig.cs`, `UI/UIIcons.cs`, `Simulation/UrgentEventSystem.cs`, `Simulation/UrgentEventConfig.cs`, `World/HerdTrackView.cs`, `Jobs/BehaviorConfig.cs`, `Assets/Fonts/`
- **DevLog**: 2026-11-23

## 3. 앞으로 기록할 주제

구현돼 있지만 아직 이 문서에 정리하지 않은 시스템이다. 구조가 굳으면 위 템플릿으로 추가한다.

- 부족의 숙고 — 자연 점수 + 플레이어의 기울기, 지도자 권위로 강행, 숙고 주제(곡물·질병·계승·도전·관계·분열·갈림길) (`DeliberationSystem`)
- 해석자·신탁·해석 테이블 — 상징 조합 → 뜻 후보 → 믿음 태그 가중치, 공이 돌아가는 곳, 예언 실현 (`OracleSystem`)
- 가호 — 기간 한정 능력 보정, 성공 → 믿음 / 실패 → 배신 (`BlessingSystem`)
- 인물의 출현 — 명성·인정·별칭, 믿음이 정하는 출세 난이도 (`FigureSystem`)
- 씨족·질병·분열 — 불만과 묶는 힘으로 계산하는 분열 압력 (`ClanSystem`, `DiseaseSystem`, `SplitSystem`)
- 타 부족 — 같은 `Tribe` 구조의 수치 부족, 도주 여지 BFS, 흡수 시 믿음 유입 (`RivalTribeSystem`)
- 신격·권능·시련판 (`DivinitySystem`, `TrialBoardSystem`)
- 사회 체제 갈림길 — 판정과 표시가 같은 조건 목록(`CrossroadsSystem.GetConditions`)
- 구조화 이벤트 로그 → 기록창·연대기
- ScriptableObject Config — 튜닝 수치를 씬 직렬화에서 분리한 이유, 저장값 함정
- UI 스타일 Config — `UITheme`이 상수 대신 `UIStyleConfig`를 읽는 구조
- Input System 전환 — Action Map 분리로 키 충돌 해결 (아직 구 Input Manager)
