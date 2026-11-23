# 개발 로그

## 2026-07-25 — 프로젝트 폴더 구조 및 Git 설정 초기화
**한 일:**
`Assets/_Project` 아래에 Art / Data / Prefabs / Scenes / Scripts / Tilemaps 폴더 트리를 만들고, `Docs/` 폴더와 `.gitignore`, `.gitattributes`, `README.md`를 정비했다.

**왜 이렇게 했는가:**
Unity 프로젝트가 커지기 전에 파일이 놓일 자리를 미리 정해두면 이후 스크립트·아트를 추가할 때 위치 고민 없이 바로 작업할 수 있다. 서드파티 에셋과 내 코드를 구분하기 위해 `_Project`로 감쌌고, `Resources` 폴더는 Unity가 빌드에 강제 포함시키므로 피하고 대신 `Nodes`를 사용했다.

**막힌 점 / 해결:**

## 2026-07-25 — Tribe에 IsPlayerControlled 플래그 추가 (원칙 위반 수정)
**한 일:**
기존 코드 전수 점검 중 `Tribe` 클래스(`Assets/Scripts/Society/Tribe.cs`)에 `isPlayerControlled` 플래그가 없다는 것을 발견했다. `Tribe`에 `public bool IsPlayerControlled` 필드를 추가하고, `TribeManager.TryCreateTribeForSettlement`와 `SimulationManager.TryFoundSettlements`가 시뮬레이션에서 가장 먼저 만들어지는 부족을 플레이어 부족으로 표시하도록 수정했다.

**왜 이렇게 했는가:**
CLAUDE.md 3번 "절대 어기면 안 되는 설계 원칙" — 플레이어 부족과 타 부족은 같은 `Tribe` 클래스를 쓰고 플래그 하나로만 구분한다는 규칙을 어기고 있었다. 지금 당장은 이 게임에 "타 부족(수치 시뮬레이션)"을 생성하는 코드가 없어서(사람은 시작 유닛 5명뿐) "가장 먼저 만들어진 부족 = 플레이어 부족"이라는 발생 순서 기반 판정으로 충분했다. 2개월차에 타 부족 생성기를 만들 때는 이 판정 방식을 명시적인 플레이어 지정 방식으로 바꿔야 한다.

**막힌 점 / 해결:**

## 2026-07-25 — Assets/_Project 폐기, 평평한 구조로 회귀
**한 일:**
`Assets/_Project/` 폴더 전체(빈 `.gitkeep`뿐)를 삭제했다. `CivilizationSim.slnx`를 `.gitignore`에 추가하고 Git 추적에서 제외했다(디스크 파일은 유지). `CLAUDE.md`에 13번 "폴더 구조" 섹션을 신설해 실제 `Assets/Scripts/` 구조를 기준으로 다시 썼고, 4번에 `Federation`/`FederationManager` 휴면 처리, 5번에 "Tribe가 최상위 개체" 설계 결정(미구현), 7번에 씬 배선 규칙, 10번에 범위 검증 규칙을 각각 추가했다.

**왜 이렇게 했는가:**
`_Project` 구조는 "아직 작성된 코드가 없다"는 전제로 설계했지만, 실제로는 `Assets/Scripts/`에 이미 23개 스크립트가 자리잡고 있었다. 이건 **잘못 만든 것이 아니라 전제가 틀렸던 것**이다. 검증되지 않은(씬에 한 번도 연결된 적 없는) 코드를 새 구조로 옮기는 위험이, 서드파티 에셋과 내 코드를 분리한다는 이점보다 크다고 판단해 문서를 코드에 맞추는 쪽을 택했다. 씬 배선 규칙을 새로 추가한 이유도 같은 맥락 — 컴파일이 된다고 동작이 검증된 건 아니므로, 앞으로는 스크립트를 하나씩만 씬에 연결하고 눈으로 확인하며 진행한다.

**막힌 점 / 해결:**

## 2026-09-07 — 씬 배선 1~4단계: Tick → 지형 생성 → 사람 표시 → 이동

**한 일:**
7번 씬 배선 규칙대로 `SimulationClock` → `WorldGenerator`(+Tilemap) → `HumanManager`/`SimulationManager` → Human 뷰 계층 → 이동 순으로 하나씩 연결하고 Play로 확인했다. 기존 `WorldGenerator.cs`(노이즈 기반 랜덤 지형, 지형 7종)는 코드 수정 없이 그대로 채택했다. 없던 것 두 개를 새로 작성했다: `Assets/Scripts/Unit/HumanViewManager.cs`(Human 데이터를 읽어 SpriteRenderer로 표시), `Assets/Scripts/Unit/HumanMovementSystem.cs`(직선 이동, 장애물 무시). 타일 스프라이트 7종과 사람 스프라이트를 임시 픽셀아트로 직접 생성해 `Assets/Sprites/`에 넣었다.

**왜 이렇게 했는가:**
`WorldGenerator`는 이미 3개월차 범위("랜덤 맵 + 안개")에 해당하는 지형 7종 노이즈 생성을 구현해둔 상태였다. 1개월차 스펙은 "단일 타일 맵"이라 원래는 Inspector 파라미터를 극단값으로 맞춰 평지만 나오게 임시로 눌러 쓰자고 제안했으나, 사용자가 지금 단계에서 7종을 그대로 쓰기로 결정했다. 그 결정에 따라 CLAUDE.md 6번 "확정된 값" 표의 "초기 지형 3~4종"을 7종으로 갱신했다 — 이후 세션이 예전 3~4종 스펙을 기준으로 판단하지 않도록.

이동은 CLAUDE.md 7번 원칙대로 A* 없이 직선 이동부터 검증했다. `Human.Position`(타일 좌표, Vector2Int)은 도착 시에만 갱신하고, 이동 "중"의 부드러운 화면 표시는 `HumanMovementSystem`이 별도로 들고 있는 보간 좌표를 `HumanViewManager`가 읽어 처리하도록 분리했다 — 시뮬레이션 데이터(타일 좌표)와 화면 표시(보간 좌표)를 섞지 않기 위해서다. 아직 JobManager가 없어 이동을 검증할 목적지 배정 주체가 없었으므로, `debugAssignRandomTargets` 옵션으로 임시 랜덤 목적지 배정을 넣었다 — JobManager 연결 시 꺼야 하는 임시 기능임을 코드 주석과 CLAUDE.md에 남겼다.

**막힌 점 / 해결:**
씬에 오브젝트를 다 만들고 Play로 확인했는데도 `git status`에 `SampleScene.unity` 변경 사항이 안 잡히는 문제가 있었다 — Edit 모드에서 씬을 저장(Ctrl+S)하지 않은 상태였다. Play 모드 테스트만으로는 씬 파일이 디스크에 저장되지 않는다는 점을 다시 확인. 커밋 전에는 항상 씬 저장 여부를 `git status`/파일 내용으로 직접 확인하기로 함.

## 2026-09-08 — Tick 기반 작업 AI 뼈대(JobAssignmentSystem) 작성, 이동/작업 State 버그 수정

**한 일:**
7번 씬 배선 권장 순서의 마지막 단계인 `JobManager` 차례가 되어, 새 스크립트 `Assets/Scripts/Jobs/JobAssignmentSystem.cs`를 작성했다. 유휴(Idle) 상태인 사람을 찾아 근처(반경 `jobSearchRadius`, 기본 8타일) 자원 타일에 채집 Job(`GatherFood`/`ChopWood`)을 만들어 배정하고, 도착 후 몇 틱(`jobWorkRequired`, 기본 3틱)에 걸쳐 일한 뒤 `TileData.HarvestFood`/`HarvestWood`로 자원을 걷어가는 최소 단위 Tick AI다. 걷어간 양은 아직 부족 창고가 아니라 `JobAssignmentSystem.TotalFoodGathered`/`TotalWoodGathered`에 임시로만 쌓이고 Console 로그로 확인한다.

이 작업 중 CLAUDE.md 8번에 기록해둔 두 임시 항목을 같이 고쳤다: `Human.ClearMoveTarget()`이 `State`를 `Idle`로 되돌리지 않던 버그, 그리고 이번에 새로 쓰기 시작한 `Gathering` 상태에서도 같은 문제가 생길 수 있어 `Human.ClearJob()`도 같이 손봤다. `HumanMovementSystem.debugAssignRandomTargets`는 기본값을 `false`로 바꿨다(기존 씬 오브젝트는 Inspector에서 사용자가 직접 꺼야 함 — Editor 값은 코드로 못 건드림).

**왜 이렇게 했는가:**
9번 마일스톤의 1개월차 목표가 "Tick AI 뼈대 → 자원 채집 → 창고 운반" 세 단계인데, 이 중 "창고 운반"은 5번에 미구현으로 기록해둔 "Tribe가 정착지보다 먼저 존재해야 한다"는 구조 변경이 선행돼야 의미가 있다(지금 구조는 정착지가 있어야 Tribe가 생기고, `TribeManager`/`SettlementManager`도 아직 씬에 연결 안 됨). 그 구조 변경까지 한 번에 하려면 손댈 파일이 너무 넓어지고 "한 번에 하나만 연결·확인" 규칙에도 어긋나므로, 이번 단계는 창고 없이 "Job이 만들어지고 → 사람이 찾아가고 → 몇 틱 일하고 → 자원이 줄어드는" 것까지만 눈으로 확인하는 데 그친다. 창고 운반은 `TribeManager`/`SettlementManager` 씬 연결 + Tribe-first 리팩터링을 하는 다음 단계에서 이어서 만든다.

두 State 버그는 CLAUDE.md에 "JobManager 연결 단계에서 같이 고치기로" 이미 기록해둔 부채였고, 실제로 Job 로직이 이 State들을 제어 흐름에 쓰기 시작하면서 고치지 않으면 사람이 일을 마친 뒤에도 계속 `Gathering`으로 멈춰 있는 형태로 바로 드러나는 상황이라 지금 같이 처리했다.

**막힌 점 / 해결:**
1차로 씬 연결 후 확인했을 때는 "사람이 더 이상 제자리에 안 서 있다"는 보고만 있고 Console 로그가 하나도 안 찍혀서 원인을 좁히려고 `TryAssignJob`/`TryCreateNearbyResourceJob`/`ProcessWorkingHuman`(일 시작 시점) 세 곳에 진단용 `Debug.Log`를 추가했다. 그런데도 로그가 "아예" 안 뜬다는 답이 와서 원인이 로직이 아니라 **씬 연결 자체가 안 되어 있었다는 것**으로 좁혀졌다 — 실제로 사용자가 `JobManager`/`JobAssignmentSystem` GameObject를 씬에 만드는 걸 빼먹은 상태였다(그때 보였던 "이동"은 Job 시스템이 아니라 아직 남아있던 다른 동작이었을 가능성이 크다). GameObject를 만들어 두 컴포넌트를 연결한 뒤에는 `Created job → assigned → arrived/starting → gathered/chopped` 로그가 순서대로 정상적으로 찍혔다.

**교훈**: 내가(Claude) 작성하는 건 스크립트 "파일"뿐이고, Unity Editor 조작(GameObject 생성, 컴포넌트 부착)은 매번 사용자가 직접 해야 반영된다 — 이번처럼 그 단계가 빠지면 코드는 멀쩡한데 아무 로그도 안 뜨는 상태가 되고, 증상만 보면 로직 버그처럼 보일 수 있다. 앞으로 "로그가 전혀 안 뜬다"는 보고를 받으면 로직보다 먼저 "그 컴포넌트가 씬에 실제로 붙어있는지"부터 확인하기로 한다. 진단용 로그 3종(`TryAssignJob`/`TryCreateNearbyResourceJob`/작업 시작 시점)은 디버깅에 유용했으므로 코드에 그대로 남겨뒀다.

## 2026-09-08 — Tribe-first 리팩터링 + 창고 운반 (코드, 씬 연결 전)

**한 일:**
5번에 "미구현"으로 기록해뒀던 "Tribe가 최상위 개체, Settlement는 Tribe가 소유한다"는 설계 결정을 실제 코드에 반영했다. `TribeManager`에 `CreateTribe`(정착지 없이 부족만 생성)/`AssignHumanToTribe`(사람을 부족에 소속)/`AttachSettlement`(이미 있는 부족에 정착지를 붙임) 세 메서드를 새로 만들고, 정착지가 부족을 만들던 예전 `TryCreateTribeForSettlement`는 삭제했다. `SettlementManager.CanFoundSettlement`는 이제 특정 `Tribe`를 받아서 그 부족 소속 인원이 모였는지만 검사한다. `SimulationManager`는 `Start()`에서 `EnsurePlayerTribe()`로 시작 유닛 5명을 담을 플레이어 부족을 곧바로 만들고, `TryFoundSettlements`는 "아직 정착지 없는 부족마다 부족원이 모이면 정착지를 붙이는" 방향으로 다시 짰다. `Tribe`에는 `AddPopulation`/`AddFood`/`AddWood`를 추가해 인구·자원을 Tribe가 직접 소유하게 했고(예전에는 `RecalculateFromSettlement`가 Settlement 값으로 덮어썼음), 이 메서드는 이제 위치 정보만 동기화한다.

같이 "창고 운반"도 만들었다 — `JobAssignmentSystem.HarvestJob`이 채집한 양을 사람의 소속 부족(`Tribe.StoredFood`/`StoredWood`)에 바로 더한다.

**왜 이렇게 했는가:**
1개월차 마지막 조각인 "창고 운반"이 의미를 가지려면 걷은 자원이 어딘가에 쌓여야 하는데, 예전 구조(정착지가 부족을 만듦)에서는 정착지가 생기기 전까지 자원을 담을 곳이 없었다. 5번에 이미 "정착지 없이도 부족이 먼저 있어야 한다"는 이유(성향·권위·자원·관계도가 전부 Tribe에 붙는데 정착 전엔 담을 곳이 없다, 타 부족은 정착지 없이 수치로만 존재해야 한다, 정착지를 잃어도 부족은 존속해야 한다)가 적혀 있었고 "씬에 연결하는 단계에서 함께 수행한다"고 못박아뒀던 것을 그대로 실행한 것이다. 미루면 미룰수록 창고 운반 같은 이후 기능이 계속 예전 구조에 얹혀 더 손대기 어려워질 것이라 지금 처리했다.

**막힌 점 / 해결:**
`SocietySystem` GameObject에 `TribeManager`+`SettlementManager`를 연결하고 Play로 확인한 결과, `JobAssignmentSystem`의 채집 로그에 부족 창고 수치(`... 창고 food: N`)가 실제로 올라가는 것을 확인했다 — 창고 운반까지 정상 동작. 정착지 형성(`CanFoundSettlement`)은 시작 유닛 5명이 맵 전역에 완전 무작위로 흩어져 스폰되는 구조상(`HumanManager.SpawnRandomHumans`) 서로를 향해 모이는 로직이 없어 우연에 크게 좌우될 수 있다는 한계를 CLAUDE.md에 기록해뒀다. 실제로 정착지가 계속 안 생기는 게 확인되면 그때 스폰 방식이나 founding 조건을 다시 본다.

## 2026-09-08 — 정착지 형성 확인용: 스폰 뭉치기 + 정착지 마커 (코드, Play 확인 전)

**한 일:**
바로 위에서 기록한 한계("시작 유닛이 완전 무작위로 흩어져서 정착지가 잘 안 생길 수 있다")를 실제로 확인하기 위해 두 가지를 추가했다. `HumanManager.SpawnRandomHumans`는 이제 맵에서 자원(식량+나무)이 좋은 지점을 40개 후보 중 골라, 그 주변 `spawnClusterRadius`(기본 1타일, 3x3 범위) 안에서만 5명을 스폰한다 — 반경을 1로 잡은 건 `SettlementManager`의 기본 `foundingRadius`(4타일)와 정확히 맞아떨어지는 값이라서(3x3 안에서는 어떤 두 점도 맨해튼 거리 4를 넘지 않는다), "인원이 모였는가" 조건은 항상 통과하도록 계산해서 골랐다. 그리고 신규 `Assets/Scripts/Society/SettlementViewManager.cs`를 만들어 정착지가 생기면 그 위치에 금색 사각 마커를 띄우도록 했다 — 이미지 파일 없이 코드에서 8x8 단색 텍스처를 만들어 스프라이트로 쓴다(`HumanViewManager`와 같은 뷰 전용 패턴).

**왜 이렇게 했는가:**
사용자가 "정착지 형성을 육안으로 확인하고 싶다"고 명확히 요청했고, 그러려면 (1) 애초에 정착지 조건이 실제로 성립해야 하고 (2) 성립했을 때 화면에서 보여야 한다는 두 가지가 필요했다. 마커는 원래 Tilemap에 새 타일 종류를 추가하는 방법도 있었지만, 그러려면 스프라이트 이미지 제작 + Tile Palette 등록이라는 추가 Editor 작업이 필요했다. 반대로 7번 LOD 설계에는 이미 "정착지는 아이콘 하나로 표시한다"고 방향이 잡혀 있었으므로, `HumanViewManager`와 같은 방식(코드로 스프라이트 생성)을 그대로 재사용하는 쪽이 Editor 작업도 덜 들고 나중에 실제로 필요한 방향과도 맞아서 이 방법을 택했다.

**막힌 점 / 해결:**
아직 Play로 확인 전이다. 다음 턴에 씬 저장 여부부터 확인하고(지난 두 번 다 이 문제가 있었다), `SettlementViewManager`를 씬에 연결한 뒤 실제로 정착지 마커가 뜨는지 봐야 한다.

## 2026-09-09 — "유닛이 안 움직인다" 진단: 버그 아니고 밸런스 문제였음

**한 일:**
정착지 마커까지는 정상적으로 뜨는데 사람이 안 움직인다는 보고를 받고, 먼저 `JobAssignmentSystem`에 `WarnNoJobFound`(반경 안에 채집할 자원이 없으면 경고 로그)를 추가해 원인을 좁혔다. 재현해보니 "Created job → assigned → arrived, starting"까지는 로그가 정상적으로 계속 찍히는데 위치는 안 바뀌는 패턴(B)이었다.

원인은 버그가 아니라 밸런스였다: `TryCreateNearbyResourceJob`이 "가장 가까운" 자원 타일을 고르는데, 사람이 서 있는 타일 자체도 기본 식량/나무를 갖고 있어서(예: Plain은 식량 6·나무 2) 항상 거리 0으로 뽑힌다. 그런데 기존 `harvestAmountPerJob`이 4였고 Job은 한 번에 한 자원 종류만 걷어가므로, Plain 한 칸을 완전히 비우는 데만 식량 2번 + 나무 1번, 총 3번의 Job 사이클(약 5~6초)이 걸렸다. 즉 사람은 멈춘 게 아니라 "자기 발밑 자원을 다 캘 때까지" 그 자리에서 반복 채집하고 있었던 것이다. `harvestAmountPerJob`을 999로 올려 한 번의 Job이 그 타일의 그 자원을 통째로 걷어가게 바꿨다 — 이제 타일 하나당 최대 2번(식량 1번, 나무 1번)이면 바닥나서 훨씬 빨리 옆 타일로 움직인다.

**왜 이렇게 했는가:**
"유닛이 움직이는지" 자체를 눈으로 확인하는 게 이번 검증의 목적이었는데, 밸런스 값 때문에 그 확인까지 걸리는 시간이 너무 길어서 버그처럼 보였다. `harvestAmountPerJob`을 크게 잡아도 `TileData.HarvestFood`/`HarvestWood`가 남은 양으로 알아서 clamp하기 때문에 음수가 되거나 하는 부작용이 없다.

**막힌 점 / 해결:**
`JobSystem` GameObject의 `Job Assignment System` 컴포넌트는 이미 씬에 저장되어 있어서 Inspector에 예전 값(`harvestAmountPerJob: 4`)이 그대로 남아있다 — 코드 기본값을 바꿔도 기존 씬 오브젝트에는 자동 반영이 안 된다는 걸 `debugAssignRandomTargets` 때 이미 한 번 겪었는데 또 같은 패턴이 나왔다. 다음부터는 SerializeField 기본값을 바꿀 때마다 "기존 씬에 이미 놓인 컴포넌트는 직접 값을 갱신해야 한다"는 걸 사용자에게 매번 명시하기로 한다.

Inspector 값을 999로 수정하고 재확인한 결과, 진단이 맞았음을 확인 — 사람이 자기 타일에서 많아야 2번 정도 채집하고 바로 옆 타일로 이동했다.

## 2026-09-09 — 나무 자원 시각화 (ResourceOverlayManager, 코드, Play 확인 전)

**한 일:**
"지형에 자원 정보를 넣은 거냐, 나무 같은 오브젝트로 만들어서 배치해달라"는 요청에 신규 `Assets/Scripts/World/ResourceOverlayManager.cs`를 작성했다. Forest 타일 위에 별도 Tilemap을 하나 더 만들어(지형 Tilemap은 그대로 두고) 나무 모양을 겹쳐 그린다. 나무 모양은 코드에서 16x16 텍스처를 직접 그려 만들었다(줄기+삼각형 잎, 이미지 파일 없음, `HumanViewManager`/`SettlementViewManager`와 같은 패턴). 시작할 때 `SetTilesBlock`으로 전체를 한 번에 칠하고, 이후 `JobAssignmentSystem`이 나무를 다 베면(`WoodAmount`가 0이 되면) `ClearTree`를 호출해 그 칸 하나만 지운다. 부수적으로 `WorldGenerator`에 `Origin` 프로퍼티를 추가했다(기존엔 private라 다른 스크립트가 참조 못 함).

**왜 이렇게 했는가:**
"나무 오브젝트"를 문자 그대로 해석해서 자원이 있는 타일마다 GameObject를 하나씩 만들면, 맵이 200x200(4만 타일)이고 기본 지형 대부분이 식량이나 나무를 조금씩은 갖고 있어서(Plain도 나무 2) 수천~수만 개의 GameObject가 생길 수 있었다. 이건 `HumanViewManager`가 사람 5~100명 정도만 관리하는 것과는 다른 규모라, 같은 SpriteRenderer 방식을 그대로 쓰면 성능 문제가 생긴다. Tilemap의 `SetTile`/`SetTilesBlock`은 이런 대량 타일 표시에 최적화돼 있어서 그쪽을 택했고, 표시 대상도 "나무"라는 요청에 맞춰 Forest 타일로만 좁혔다(Plain/Hill의 자투리 나무 2~3까지 다 그리면 초원에 나무가 흩뿌려진 것처럼 보여서 오히려 헷갈린다).

**막힌 점 / 해결:**
`Grid` 아래 `ResourceTilemap`을 새로 만들고(`Order in Layer`를 지형 Tilemap보다 높게) `ResourceOverly`(오브젝트 이름에 오타가 있지만 동작엔 지장 없음) GameObject에 `ResourceOverlayManager`를 연결, 씬에 저장 완료.

## 2026-09-14 — "우선순위로만 개입" 원칙 수정 + 개별 유닛 직접 명령 추가

**한 일:**
CLAUDE.md 4번 "플레이 방식(RimWorld식)"이 "플레이어는 우선순위 조정으로만 개입한다"고 너무 엄격하게 적혀 있었는데, 사용자가 실제로는 개별 유닛에게 이동이나 특정 작업을 직접 명령할 수 있어야 한다고 정정했다. 문서를 "우선순위는 평소 자율 행동 규칙, 직접 명령은 그에 대한 예외적 오버라이드"로 고치고, 코드로 실제 기능을 만들었다: `UnitSelector`에 `SelectedHumanIds` 프로퍼티를 추가해 선택된 유닛 id 목록을 밖에서 읽을 수 있게 했고, 신규 `Assets/Scripts/UI/UnitInfoUI.cs`(선택한 유닛의 상태/체력/배고픔/소속 부족/현재 작업을 보여주는 패널)와 신규 `Assets/Scripts/World/UnitCommandController.cs`(Select 모드에서 오른쪽 클릭 → 선택된 유닛에게 이동 또는 자원 채집을 강제로 지정, 우선순위 설정과 무관하게 즉시 적용, 기존에 하던 Job은 취소하고 예약된 자원 타일도 반납)를 작성했다.

**왜 이렇게 했는가:**
2번 "핵심 정체성"의 "플레이어는 통제하지만 완전히 통제할 수는 없다"는 장기적으로 성향·만족도에 따라 반란처럼 통제를 벗어나는 일이 생긴다는 상위 개념이고, 개별 유닛에게 지금 당장 무엇을 하라고 지시하는 것과는 다른 층위의 이야기다. 4번 문서가 이 둘을 구분하지 않고 "우선순위로만 개입"이라고 써서 실제 의도보다 더 좁게 읽혔다. 구현은 기존 Job 시스템 위에 얹었다 — 새 Job을 만들어 그 사람에게 바로 예약해주는 방식이라 JobAssignmentSystem의 나머지 흐름(도착 → 작업 → 수확)을 그대로 재사용할 수 있고, 명령이 끝나(Job이 없어지면) 자동으로 다시 자율 행동으로 복귀한다. 반면 "우선순위 없는 순수 이동 명령"만 따로 만드는 건 미뤘다 — 자원 타일에 대한 강제 지정이 있으면 "가서 캐라"로 대부분 대체되고, 굳이 분리하면 조작 체계가 하나 더 생겨 복잡해지기만 한다.

**막힌 점 / 해결:**
씬 연결 과정에서 오브젝트 중복 문제가 있었다. Claude가 8번 "현재 진행 상황"의 오래된 "미연결" 기록만 보고, `WanderAreaDesignator`/`UnitSelector`/`MapInteractionModeController`/`MapModeToggleUI`가 이미 2026-09-11에 `WanderAreaTool` 오브젝트 하나에 다 붙어있었다는 걸 모른 채 `MapInteractionTool`이라는 새 오브젝트에 앞 3개(모드 컨트롤러/선택/구역 지정)를 또 만들라고 안내했다. 토글 버튼도 `Canvas` 아래에 새로 만들게 했는데, 하필 `MapModeToggleUI`는 자기 전용 Canvas를 직접 코드로 만드는 스크립트라 기존 `Canvas` 안에 중첩되면서 위치가 화면 중앙에 눌러앉는 부작용까지 겹쳤다.

결과적으로 같은 역할을 하는 컴포넌트 두 세트가 서로 다른 `MapInteractionModeController` 인스턴스를 따로 참조하며 동시에 존재하게 됐다 — 우상단 버튼(`WanderAreaTool`)은 눌러도 화면에 아무 반영이 없는 "죽은" 세트를, 중앙의 체크박스 잔재(`MapmodeToggle`)는 `HumanViewManager`가 실제로 참조하는 "살아있는" 세트(`MapInteractionTool`)를 조작하고 있었다. `WanderAreaTool`과 `MapmodeToggle`을 삭제하고 `MapInteractionTool` 하나에 `MapModeToggleUI`+`UnitCommandController`까지 몰아서 붙인 뒤 Play로 정상 동작(유닛 선택, 정보 패널, 직접 이동/작업 명령, 모드 토글)을 확인했다.

**교훈**: `Assets/Scripts/`가 아니라 **문서(CLAUDE.md 8번)** 때문에 잘못된 지시를 내린 첫 사례다. 8번은 다른 세션과 진행 상황을 공유하는 유일한 수단이라고 10번 규칙에 적어뒀지만, 그 기록 자체가 실제 씬 상태보다 뒤처져 있을 수 있다는 걸 놓쳤다. 앞으로 씬에 뭔가를 "만들라"고 지시하기 전에는 8번 기록을 그대로 믿지 말고, 먼저 `SampleScene.unity`에서 관련 스크립트 클래스 이름이나 오브젝트 이름을 검색해 실제로 이미 있는지 확인한 뒤 안내하기로 한다.

## 2026-09-14 — 인구 성장 착수했다가 보류

**한 일:**
타 부족 없이 갈 다음 로드맵(건물/도구/성향·신앙·권위/이벤트/엔딩)의 첫 단추로 "인구 성장"을 골라 구현했다: `Tribe.GrowthProgress`(0~100 누적치), `TribeManager.TickTribeNeeds`가 만족도 60 이상일 때 매일 누적치를 채우고 `TryConsumeGrowth`로 소모, `SimulationManager`가 그걸 받아 플레이어 부족이면 실제 `Human`을 스폰하고 타 부족이면 통계 숫자만 올리는 구조였다. 그런데 사용자가 "인구를 늘리는 방식에 대해 아직 생각을 안 해봤다"고 해서 세 파일(`Tribe.cs`/`TribeManager.cs`/`SimulationManager.cs`)의 변경을 전부 되돌렸다.

같이 작업하던 `SimulationHud.cs`(Day/인구/부족 상태/이벤트 로그를 보여주는 디버그 HUD)는 남겨뒀다 — 성장 방식과 무관한 순수 표시 기능이고, 원래 이 파일이 Text 3개를 Editor에서 수동으로 만들어 드래그 연결해야 하는 구조였던 걸 `WorkPriorityUI`/`UnitInfoUI`처럼 코드가 직접 UI를 만드는 방식으로 다시 썼다 — 바로 앞 두 커밋에서 겪은 버그(패널 크기 오입력, 토글 버튼 중복 생성)가 전부 "Editor에서 UI를 손으로 만들고 드래그로 연결하는" 단계에서 났기 때문에, 그 실수 유형 자체를 줄이는 김에 같이 고쳤다.

**왜 이렇게 했는가:**
CLAUDE.md 6번 규칙 "미확정 사항은 확정된 것처럼 가정하고 코드를 작성하지 말 것"을 어긴 사례다. "인구 성장"이라는 로드맵 항목 이름만 보고 만족도 기반 자동 증가라는 특정 방식을 임의로 정해 구현했는데, 실제로는 방식 자체가 미확정이었다. 되돌리는 대신 값만 조정 가능하게 만드는 정도로는 부족했다 — 만족도 기반이 아니라 완전히 다른 조건(예: 거주지 건물 유무, 이벤트로만 증가 등)일 수도 있어서 구조 자체가 다시 짜여야 할 수 있었다.

**막힌 점 / 해결:**
없음 — git 변경 파일 목록으로 되돌림이 깨끗하게 됐는지 확인(`GrowthProgress`/`TryGrowPopulation`/`TryConsumeGrowth` 등 검색 결과 0건). CLAUDE.md 6번 "미확정 사항"에 "인구 성장 방식" 항목을 추가해, 다음에 이걸 재개하기 전에 먼저 방식을 정하고 넘어가도록 남겨뒀다.

## 2026-09-19 — 장기 비전 기획안 최종본을 CLAUDE.md에 반영 (문서만, 코드 변경 없음)

**한 일:**
사용자가 장기 비전 기획안 최종본(문명 형성 철학 14개 항목)을 전달해, 이를 `Docs/Design/CivilizationVision.md`에 원문 그대로 저장하고 CLAUDE.md 네 곳을 갱신했다: (1) 2번 "게임의 최종 비전"에 "핵심 설계 철학" 절을 새로 추가 — 환경→선택→사회 변화 인과관계 한 줄 요약, "정답 문명 없음", 신앙은 버프가 아니라 사회적 가치의 원천, 전쟁도 문명적 결과, 인구 증가에 따른 관리 단위(개인→집단→사회) 이동 다섯 가지를 정리. (2) 5번 신앙 항목에 장기 방향 교차 참조 한 줄 추가(프로토타입 범위는 변경 없음, "이름표 + 보정치 하나" 그대로). (3) 6번 "인구 성장 방식" 미확정 항목에 "조건은 여전히 미정이지만 표현 방식은 방향이 생겼다"는 메모 추가. (4) 10번 작업 방식 규칙 4에 "이 시스템이 문명 형성에 인과관계를 만드는가?"라는 새 기능 평가 기준을 추가.

**왜 이렇게 했는가:**
이 기획안은 기존 CLAUDE.md 2번(비전)과 모순되지 않고, 오히려 "왜 이렇게 만드는가"를 구체화한 상위 문서였다. 특히 6번 "미확정 사항"에 오래 걸려있던 "인구 성장 방식"(2026-09-14 보류)에 실질적인 힌트를 줬다 — 다만 이 기획안도 "무엇을 조건으로 늘어나는가"는 정하지 않았으므로, 그 부분은 여전히 미확정으로 남기고 "늘어난 인구를 어떻게 표현할지"만 방향으로 반영했다. 원문 전체(14개 항목, 핵심 한 문장 포함)는 CLAUDE.md에 그대로 옮기면 문서가 과도하게 길어지므로 `Docs/Design/CivilizationVision.md`로 분리하고, CLAUDE.md에는 요약 + 링크만 남겼다. 10번 규칙 4에 인과관계 평가 기준을 추가한 것은, 앞으로 새 시스템(건물/도구/이벤트 등)을 제안할 때마다 "수치 보너스로 끝나지 않는가"를 스스로 점검하게 하려는 목적이다.

**막힌 점 / 해결:**
없음. 코드 변경 없이 문서만 수정했으므로 `git status`로 `CLAUDE.md`/`Docs/DevLog.md`/`Docs/Design/CivilizationVision.md`(신규) 세 파일만 바뀌었는지 확인하고 커밋 여부는 사용자 판단에 맡긴다.

## 2026-09-22 — 건물 시스템: 고정 비용 대신 "부품 + 재료" 구조로 착수

**한 일:**
사용자가 "고정 비용 건물" 대신 부품(기초/골조/벽/지붕)별로 재료를 고르고 그 조합이 건물의 최종 성능(비용/공사량/내구도/화재저항)을 만드는 확장형 건축 시스템 기획안을 제시했다. 4번 스펙 8항목("건물 3종")을 이 구조로 구현하기로 하되, 재료는 지금 당장 `Wood` 하나로 제한해 실제 플레이 난이도는 "고정 비용" 버전과 다르지 않게 유지했다.

신규: `BuildingType.cs`/`BuildingMaterial.cs`/`BuildingMaterialCatalog.cs`/`Building.cs`(부품 4개의 재료 스탯을 합산/평균해 비용·공사량·내구도·화재저항을 계산, Society), `BuildingManager.cs`(배치 시 나무 즉시 차감 + `JobType.Build` Job 생성, 완공 시 `TryCompleteBuildingAt`, Society), `BuildingViewManager.cs`(공사중/완공 마커, Society), `BuildingPlacementController.cs`(배치 모드 미리보기+클릭 배치, World), `BuildMenuUI.cs`(건물 3종 선택 버튼, UI). 기존 파일 수정: `MapInteractionMode`에 `PlaceBuilding` 추가, `WorkPriorityManager` 기본 목록에 `Build` 항목 추가, `JobAssignmentSystem`이 `Build` Job 완료 시 `BuildingManager.TryCompleteBuildingAt`을 호출하도록 `HarvestJob`에 분기 추가.

**왜 이렇게 했는가:**
10번 규칙 4항("필수/여유 있으면/이후로 미룸" 분류 + 인과관계 평가)에 따라 제안 전체를 검토한 결과: (1) 부품별 재료 선택 UI, 재료 4종 이상 확장, 정복지 건축 전통 충돌은 4번 "제외" 목록의 "자유 건설"과 겹치고, 9번 마일스톤상 건설은 일정이 밀리면 가장 먼저 잘리는 항목이라 지금 투자하기엔 리스크가 컸다 — 이후로 미룸. (2) 반면 "부품+재료" **데이터 구조** 자체(Building이 4개 필드를 갖고 재료 표에서 스탯을 찾아 계산)는 재료가 1종뿐이어도 추가 공수가 거의 없고, 나중에 재료가 늘어나도 이 구조는 그대로 재사용된다 — 여유 있으면 채택. 사용자가 AskUserQuestion으로 이 "확장 가능한 구조" 안을 직접 선택했다.

건물 배치 반경은 타일 소유권(`TileData.OwnerTribeId`)이 아직 정착지 타일 하나에만 찍히는 수준이라 그대로 쓰면 사실상 배치 불가에 가까워서, 대신 이미 있는 `Tribe.WanderArea`(배회 구역)를 "부족이 통제하는 영역"으로 재사용해 배치 가능 범위로 삼았다 — 새 영역 개념을 만들지 않기 위해서다.

**막힌 점 / 해결:**
`WorkPriorityManager.priorities`는 `SocietySystem`이 아니라 `JobSystem`의 컴포넌트로 이미 씬에 직렬화되어 있어서, 코드의 기본값 리스트에 `Build` 항목을 추가해도 씬에 저장된 기존 2개짜리 리스트에는 자동 반영되지 않는다 — Inspector에서 수동으로 리스트 크기를 3으로 늘리고 세 번째 항목을 `Build`/`2`로 채워야 한다. `Docs/DevLog.md` 2026-09-14 항목에서 봤던 "Editor 수동 작업이 버그의 근원" 패턴과 비슷해서, Editor 체크리스트에 이 부분을 굵게 강조했다.

Play로 아직 검증 전이다 — CLAUDE.md 8번에는 "씬 연결 전(코드만)"으로 기록했다.

## 2026-09-22 — 건물 크기(타일 점유) 추가

**한 일:**
사용자가 "건물 사이즈도 조정하자"고 해서, 마커 크기만 다르게 보이는 시각적 변경이 아니라 **실제로 여러 타일을 차지**하는 쪽으로 구현했다(AskUserQuestion으로 확인). `Building.GetFootprint(BuildingType)`을 추가해 거주지/창고는 1x1, 작업장은 2x2로 확정. `Building.Position`은 차지 사각형의 왼쪽 아래 모서리로 재정의하고 `GetOccupiedTiles()`로 전체 타일 목록을 얻을 수 있게 했다. `WoodCost`/`WorkRequired`는 재료 스탯 합계에 차지 타일 수를 곱해서 커지고(작업장은 4배), `Durability`/`FireResistance`는 "단위 면적당" 값이라 그대로 뒀다. `BuildingManager.CanPlaceBuilding`/`TryPlaceBuilding`이 footprint의 모든 타일에 대해 조건(걸을 수 있음/건물 없음/부족 영역 안)을 검사하고 전부에 `BuildingId`를 찍도록 바꿨고, `BuildingViewManager`/`BuildingPlacementController`의 마커·미리보기도 크기만큼 늘려서 표시하도록 고쳤다.

**왜 이렇게 했는가:**
"단순 시각 효과"와 "실제 게임플레이 크기" 중 어느 쪽인지 명확하지 않아 AskUserQuestion으로 먼저 물었다 — 후자는 배치 검사/점유 로직 전체를 건드려야 하는 더 큰 변경이라 잘못 짚으면 되돌리는 비용이 컸기 때문이다. 크기가 커질수록 비용도 같이 늘게 한 건, "큰 건물 = 더 큰 투자"라는 최소한의 인과관계를 넣기 위해서다(10번 규칙 4항 평가 기준).

**막힌 점 / 해결:**
없음. 이전 턴에서 만든 건물 시스템을 사용자가 이미 Editor에 전부 연결해뒀다는 걸 `git status`로 확인했다(`SampleScene.unity` 변경분 검토) — `BuildingManager`→`SocietySystem`, `BuildingViewManager`→`SettlementView`, `BuildingPlacementController`+`BuildMenuUI`→`MapInteractionTool`, `WorkPriorityManager.priorities`에 `Build` 항목까지 전부 지시한 그대로 되어 있었다. 이번 크기 변경은 기존 필드 구조를 안 건드리고 메서드 시그니처(`CanPlaceBuilding`에 `type` 매개변수 추가)만 바뀌었으므로 Editor 재작업은 필요 없다.

## 2026-09-22 — 건물 마커를 색 사각형 → 용도별 픽셀아트 아이콘으로 교체

**한 일:**
"지금 구분이 안 가네"라는 사용자 피드백에 따라, 건물 3종이 전부 같은 정사각형에 색만 다른 마커였던 걸 `ResourceOverlayManager`의 나무 아이콘과 같은 방식(이미지 파일 없이 코드로 16x16 픽셀 텍스처 생성)으로 용도별 모양을 그리도록 바꿨다 — 거주지는 삼각 지붕+문이 있는 집, 창고는 평지붕 널빤지 상자, 작업장은 모루(받침대+몸통+넓은 윗면)+불꽃. 공사 중/완공 구분은 색 자체를 바꾸던 것에서 투명도(반투명↔불투명)로 바꿔서, 짓는 도중에도 어떤 건물인지 바로 보이게 했다. `BuildingViewManager`의 `pendingColor`/`residenceColor`/`warehouseColor`/`workshopColor` 필드를 지우고 `pendingAlpha` 하나로 정리했다.

**왜 이렇게 했는가:**
10번 규칙 8항 "아트는 로직 완성 후"에 따라 지금까지는 진짜 아트(스프라이트 파일)를 미뤄왔지만, 이건 최종 아트가 아니라 `ResourceOverlayManager`/`SettlementViewManager`가 이미 쓰고 있던 "코드로 그린 placeholder" 패턴을 건물에도 그대로 적용한 것이다 — Tile Palette나 Sprite Import 설정 같은 Editor 작업이 전혀 필요 없어서, 로직이 아직 Play 검증 전인 지금 단계에서도 안전하게 끼워 넣을 수 있었다.

**막힌 점 / 해결:**
없음. `BuildingViewManager`에 남아있던 4개 색 필드가 씬에 이미 직렬화돼 있었지만, 필드를 지워도 Unity가 컴파일 에러 없이 조용히 무시하므로(직렬화된 값이 고아 데이터로 남을 뿐) 별도 조치가 필요 없다.

## 2026-09-22 — 자원 4종(식량/나무/돌/광석) 전체 배선 + 가시화

**한 일:**
4번 스펙 6항목 "자원 수집(식량/나무/돌/광석)"을 완성했다. 지금까지 식량/나무만 있었는데 돌/광석을 새로 추가했다: `TileData`에 `StoneAmount`/`OreAmount`(+`HasStone`/`HasOre`/`HarvestStone`/`HarvestOre`) 추가, 기본값은 둘 다 **언덕(Hill)에서만** 남(산은 아직 `IsWalkable=false`라 아무도 못 캐는 죽은 데이터가 되므로 의도적으로 뺐다). `WorldGenerator`가 나무/식량과 같은 타일별 해시 방식으로 `stonePatchDensity`(0.5)/`orePatchDensity`(0.2, 돌보다 희귀)만큼만 남기고 듬성듬성하게 만든다. `JobType`에 `MineStone`/`MineOre` 추가, `Tribe`에 `StoredStone`/`StoredOre`/`AddStone`/`AddOre` 추가, `JobAssignmentSystem`이 두 Job을 채집·창고 적립까지 처리하도록 확장, `WorkPriorityManager` 기본 목록에도 추가해 우선순위 UI에 자동으로 줄이 생기게 했다. `UnitCommandController`(개별 유닛 직접 명령)도 돌/광석 타일에 반응하도록 확장.

가시화는 `ResourceOverlayManager`를 4종 전부 지원하도록 다시 짰다 — 자원마다 별도 Tilemap(나무는 기존 `ResourceTilemap` 재사용, 식량/돌/광석은 신규)에 16x16 코드 픽셀아트 아이콘을 그린다. 한 타일에 자원이 여러 개 겹칠 수 있어서(예: 언덕에 식량+돌+광석) 식량/돌/광석 아이콘은 타일의 서로 다른 구석(왼쪽아래/오른쪽아래/오른쪽위)에 작게 그려 겹쳐도 구분되게 했다. 나무 아이콘은 기존처럼 타일 전체를 채운다(숲에서만 그려지므로 겹칠 상대가 적음).

**왜 이렇게 했는가:**
자원마다 GameObject를 만드는 대신 Tilemap 방식을 그대로 재사용한 건 2026-09-09 나무 아이콘 때 이미 확립한 성능상의 이유(7번 규칙, 수천 개 GameObject 회피)가 그대로 적용되기 때문이다. 자원 하나당 Tilemap 하나가 필요해서(한 Tilemap 셀에는 타일 하나만 들어갈 수 있어 여러 자원을 한 셀에 겹쳐 그릴 수 없다) Editor에서 Tilemap 3개를 더 만들어야 하는 비용이 생겼지만, 기존 `ResourceTilemap`을 복제하면 컴포넌트 설정까지 그대로 복사되므로 최소한으로 줄였다. 기존 `overlayTilemap` 필드는 `[FormerlySerializedAs]`로 `woodOverlayTilemap`에 매핑해서, 이미 연결되어 있던 참조가 필드 이름을 바꿔도 끊기지 않게 했다(재드래그 안 해도 됨).

돌/광석을 산이 아니라 언덕에만 둔 건 임시 결정이다 — 산이 통행 가능해지거나 "인접 타일에서 채굴" 같은 메커니즘이 생기면 재검토해야 한다.

**막힌 점 / 해결:**
없음.

## 2026-09-22 — 돌/광석이 "아무 데나" 흩어져 보이는 문제 수정

**한 일:**
사용자가 Play로 확인 후 "광석이랑 돌 자원이 너무 아무데나 생성되는 거 같다"고 리포트했다. 원인은 `WorldGenerator.BuildTileData`가 돌/광석을 나무·식량과 똑같이 "언덕 타일 하나하나마다 독립적으로 50%/20% 확률" 방식(타일별 해시)으로 넣었기 때문 — 나무는 숲(Forest)이라는 지형 자체가 이미 `AddForests`의 뭉친 노이즈로 몇 군데 군락을 이루고 있어서 그 안에서 듬성듬성해도 "숲"으로 보이지만, 언덕은 지형 생성 특성상 맵 전체에 흩어진 채로 생기기 때문에 그 위에 독립 확률을 얹으면 전역에 무작위 점처럼 보인다.

`AddForests`와 같은 방식(뭉친 fractal noise로 "영역"을 먼저 정하고, 그 영역 안에서만 타일별 해시로 듬성듬성)으로 바꿨다. 새 필드: `mineralScale`(광맥이 뭉치는 정도, 숲의 `forestScale`과 대응), `stoneDepositLevel`/`oreDepositLevel`(이 노이즈 값 이상인 언덕에만 광맥 형성). 광석은 돌보다 더 높은 임계값을 써서, 돌 광맥 중에서도 노이즈 값이 특히 높은 "노다지" 구역에만 광석이 섞이도록 했다(광석이 돌의 부분집합처럼 나옴 — 별도 노이즈 채널을 쓰지 않고 하나의 mineralNoise 값에 임계값만 다르게 적용해서 얻은 부수 효과인데, "큰 광맥일수록 귀금속도 섞여 있다"는 그럴듯한 결과라 그대로 유지했다).

**왜 이렇게 했는가:**
"지형 자체가 뭉쳐 있어야 그 위의 희소 자원도 뭉쳐 보인다"는 게 핵심이었다 — 자원 밀도(density)만 낮추는 건 이미 시도한 접근이고 그걸로는 해결이 안 된다(밀도를 낮춰도 위치가 전역에 고르게 무작위인 건 똑같음). `Docs/Design/CivilizationVision.md`의 "환경이 가능성과 제약을 준다" 철학과도 맞다 — 광물 자원이 몇 군데 뭉쳐 있어야 "여기 정착하면 채석장을 낀다" 같은 입지 선택이 의미를 가진다.

**막힌 점 / 해결:**
없음. 사용자가 Play로 재확인해주면 CLAUDE.md 8번을 갱신한다.

## 2026-09-22 — 식량 밀도 하향 + "이미 씬에 저장된 필드" 재확인

**한 일:**
"식량(채집)자원도 너무 많다"는 리포트에 따라 `WorldGenerator.foodPatchDensity` 기본값을 0.4→0.18로 낮췄다. 식량은 돌/광석과 달리 지형 4종(평원/숲/해안/언덕)에 걸쳐 있어서 애초에 광맥처럼 "뭉쳐서 희귀하게" 만들 대상이 아니라, 단순히 밀도(타일당 확률)만 낮추는 게 맞는 방향이라고 판단했다.

이 값을 코드에서 고쳐도 씬에는 반영되지 않는다 — `SampleScene.unity`를 직접 확인해보니 `foodPatchDensity: 0.4`가 이미 저장돼 있었다(2026-09-11에 이 필드를 처음 추가하면서 씬에 값이 굳어짐). 지난번 `WorkPriorityManager.priorities` 리스트에서 겪은 것과 같은 문제라 Inspector에서 수동으로 0.18로 바꿔야 한다고 안내했다. 겸사겸사 지난 턴에 `orePatchDensity` 기본값을 0.2→0.4로 바꿨던 것도 똑같이 씬 값(0.2)에 안 먹힌다는 걸 발견해서, 실제로 안 쓰이는 "0.4"라는 잘못된 기본값을 남겨두지 않으려고 코드를 다시 0.2로 되돌렸다(오행성 rarity는 이제 `oreDepositLevel`이 주로 담당하므로 되돌려도 문제없음).

**왜 이렇게 했는가:**
코드의 필드 초기값과 씬에 저장된 실제 값이 다를 수 있다는 걸 매번 놓치기 쉽다(8번 규칙의 "8번 기록은 씬보다 뒤처질 수 있다" 교훈과 같은 종류의 함정, 대상만 CLAUDE.md 문서 → 씬 직렬화 필드로 바뀐 것). 이번엔 미리 `grep`으로 씬 파일의 실제 값을 확인하고 나서 안내해서, 사용자가 "코드는 고쳤다는데 왜 그대로지"를 겪지 않도록 했다.

**막힌 점 / 해결:**
없음.

## 2026-10-07 — UI·단축키 설계안 저장 (`Docs/Design/UIControls.md`)

**한 일:**
사용자가 작성한 텐키리스 기준 UI 구성·단축키 설계 초안을 `CLAUDE.md` 기준으로 검토한 뒤 수정 3건을 반영해 `Docs/Design/UIControls.md`로 저장했다. 구현은 하지 않았다(설계 문서만).

**왜 이렇게 했는가:**
1. 초안은 성향 수치를 F2 창 안에만 두었는데, `CLAUDE.md` 5번 "현재 성향 수치가 항상 보여야 한다"(체제 역산 플레이)와 충돌해서 상단 HUD에 무력·결속·전통 + 추세를 상시 표시하도록 바꿨다.
2. F1 "부족민 × 작업 종류" 표는 현재 `WorkPriorityManager`(부족 공용 우선순위)와 구조가 다르고, 비전 문서의 "관리 단위가 개인 → 집단으로 이동" 방향과 충돌할 수 있어 프로토타입에서는 부족 단위 표로 두고 사람별 표는 "여유 있으면"으로 미뤘다.
3. 초안은 Input Action Asset을 전제로 했지만 현재 입력 코드 5개 파일이 구 Input Manager를 쓴다. 지금 전부 옮기면 이미 Play로 검증된 조작을 다시 깨뜨릴 위험만 생기고 이득은 작아서, 1~3 키 충돌이 실제로 생기는 **이벤트 모달 구현 시점**에 한 번에 전환하기로 했다.

**막힌 점 / 해결:**
없음.

## 2026-10-07 — 설계 변경: 국가 전환까지 범위 확장 (문서만, 코드 변경 없음)

**한 일:**
Claude(web) 설계 세션에서 정한 "설계 변경 종합(국가 전환 목표)"을 `Docs/Design/StateTransitionPlan.md`로 저장하고, 그 8장 "컨셉 문서 수정 사항"을 저장소 문서에 반영했다. 원문이 가리키는 "컨셉 문서"는 저장소에 없는 웹 문서라 `CLAUDE.md` 해당 섹션에 대응시켰다(대응표는 설계안 맨 위). `CLAUDE.md` 4번(범위·단계·마일스톤·포함 20~28·제외), 5번(권위 획득에 잉여 추가, 잠금 방지 탈출구로 씨족 흡수·분열 명시, 엔딩 화면 → M1 사회 체제 선택 / M4 국가 체제 + 연대기), 6번(추가 미확정 항목), 7번(LOD 혼합 방향, ScriptableObject Config 규칙), 9번(3개월 → M1~M4)을 고쳤고, `Docs/Progress.md`를 M1~M4 기준으로 다시 썼다.

**설계안과 현재 코드의 차이 (설계안 0장 1번 "작업 전 차이 기록"):**
| 설계안 | 현재 코드 | 영향 |
|---|---|---|
| 식량 = 고기/야생 식량 + 곡물 | `Tribe.StoredFood` 단일 int, `TileData.FoodAmount` 단일 | 생계 구분 시 Tribe·TileData·JobType·`ResourceOverlayManager` 수정 |
| 야생 식량 고갈 → 재생 | 고갈만 있고 재생 없음 (나무도 마찬가지) | 재생 Tick 처리 신규 |
| 밭 = 건물 + 유닛 배치 | 건물은 공사(Build Job)만 있고 "완공 후 유닛 배치" 개념 없음 | `Building`에 배치 인원 개념 추가 필요 |
| 권위: 잉여로 획득 | `Tribe`에 Authority 필드 없음 (`Satisfaction`/`Control`은 있음 — `Control`은 Federation 초안 잔재로 추정, 용도 확인 필요) | 성향·권위 데이터 신설 |
| 구조화된 이벤트 로그 (Tick, 종류, 관련 주체, 선택지, 수치 변화) | `SimulationEvent`는 `Day` + `Message` 문자열뿐 | M1 맨 앞에서 확장 (연대기의 원재료) |
| `Human.clanId`, `Sick` | `Human`은 Id/Position/Health/Hunger/TribeId/Job/MoveTarget/State | 필드 추가 (몸·소속 정보라 개인에 둠) |
| 튜닝 수치는 ScriptableObject Config | Config 0개. 수치는 MonoBehaviour Inspector 필드(씬에 직렬화) | 새 시스템부터 Config 사용, 기존 필드는 해당 파일 수정 시 이전 |
| 인구 ~50/150으로 단계 전환, 출생 시 씨족 상속 | 인구 성장 자체가 보류(2026-09-14 되돌림) | 씨족 전에 인구 성장 방식 결정 필요 |
| Federation 재검토(M2) | 휴면, 씬 미연결 | M2까지 그대로 둠 |
| 유닛 상한 100 (기존 확정값) | — | M3 LOD 혼합 방식과 겹쳐 재검토 표시 |

**왜 이렇게 했는가:**
- 설계안의 M1 권장 순서는 신규 시스템만 다뤄서, 아직 미착수인 기존 핵심(성향·권위, 이벤트 발생기, 타 부족)과 의존 관계가 어긋났다 — 잉여→권위는 권위가 있어야 하고, 곡물 발견·질병·분열·계승은 전부 이벤트 발생기가 있어야 한다. 그래서 `Progress.md`에 둘을 합친 "M1 진행 순서"를 따로 두고, 설계안 원문에는 그 사실만 주석으로 남겼다(원문 내용은 바꾸지 않음).
- 이벤트 발생기를 "일정이 밀리면 자를 순서"에서 뺐다. 이제 질병·분열·곡물 발견·계승이 모두 기대는 기반이 되었기 때문.
- 기존 Inspector 튜닝 필드를 지금 Config로 일괄 이전하지 않았다. 이미 Play로 검증된 값(예: `foodPatchDensity` 0.18)을 다시 흔드는 위험에 비해 지금 얻는 것이 없다.

**막힌 점 / 해결:**
범위가 크게 넓어졌다(M1만으로 기존 3개월 범위 + 신규 9개 시스템). 포트폴리오가 1차 목표라는 점을 고려해, `CLAUDE.md` 9번에 "M1 종료 빌드가 곧 포트폴리오용 첫 완결 빌드"라고 명시했다.

## 2026-10-07 — 프로젝트 우선순위 변경: 포트폴리오 → 게임 제작

**한 일:**
사용자 요청으로 `CLAUDE.md`와 `README.md`에서 "취업용 포트폴리오" 관련 문구를 삭제했다. `CLAUDE.md` 0번 목표를 "게임 자체의 완성도와 재미 최우선, 장기적으로 상용 출시"로 바꾸고, 10번 작업 규칙의 "포트폴리오 가치 평가"를 "게임 경험에 대한 기여도 평가"로, 9번의 "M1 종료 빌드 = 포트폴리오용 첫 완결 빌드"를 "첫 완결 빌드"로 고쳤다.

**왜 이렇게 했는가:**
기능 제안·범위 판단 기준이 "보여주기 좋은가"에서 "게임 경험에 기여하는가"로 바뀐다. 이 로그의 이전 항목에 남아 있는 포트폴리오 언급(예: 바로 위 "설계 변경" 항목)은 당시 판단 기록이라 고치지 않고 그대로 둔다.

**막힌 점 / 해결:**
없음.

## 2026-10-13 — Unity MCP 연결, 광맥 분포 버그 수정, 구조화된 이벤트 로그 + 첫 Config SO

**한 일:**
이번 세션부터 Unity MCP(Unity Editor를 직접 조작하는 MCP 서버)가 연결되어, 지금까지 "Editor 작업은 사용자가 체크리스트대로 수동으로" 하던 방식 대신 GameObject 생성·컴포넌트 연결·Play 진입·스크린샷까지 직접 수행할 수 있게 됐다. `Docs/Progress.md`의 "M1 진행 순서" 0번(짧은 마무리)과 1번(구조화된 이벤트 로그)을 처리했다.

1. **광맥 분포 버그 발견 및 수정**: `execute_code`로 `WorldGenerator`가 만든 `TileData`를 직접 순회해 돌/광석 클러스터링을 통계로 확인했다. 돌은 78% 클러스터링으로 정상이었지만, 기본 시드(12345)에서 **광석(Ore) 타일이 맵 전체에 0개**였다. 시드 15개를 반복 생성해보니 3개(20%)가 광석 0개, 나머지도 대부분 10개 안팎으로 너무 희박했다. 원인은 `oreDepositLevel`(0.72)이 광맥 노이즈의 실제 최댓값(~0.73~0.88)에 거의 붙어있어 후보 타일이 맵당 7개 안팎뿐이었고, 거기에 `orePatchDensity`(0.2) 필터가 한 번 더 걸리면서 전멸할 확률이 높았기 때문. `oreDepositLevel`을 0.63으로 낮추고 `orePatchDensity`를 0.35로 올려(코드 기본값 + 씬에 저장된 값 둘 다) 재시뮬레이션한 결과 20개 시드 중 0개 광석 맵이 1개로 줄었다. `WorldGenerator.cs`만 수정, `TileData`/다른 시스템은 손대지 않았다(이미 `OreAmount>0` 기준으로 동작해서 자동으로 맞춰짐).
2. **`SimulationHud` 씬 연결 — 이미 되어 있었음 확인**: `CLAUDE.md` 8번·`Progress.md`에 "미연결"로 기록돼 있었지만, 실제 씬(`Canvas/SimulationHudPanel`)에는 이미 연결돼 있었고 Play로 정상 동작(Day/인구/부족 수치 표시)도 확인됐다. 문서가 실제 씬보다 뒤처진 또 다른 사례 — 8번의 "교훈"(2026-09-14 항목)이 다시 한번 들어맞았다.
3. **구조화된 이벤트 로그**: `SimulationEvent`를 `Day`+`Message` 두 필드에서 설계안(`StateTransitionPlan.md` 4.2) 최소 필드대로 확장했다 — `Type`(새 `SimulationEventType` enum), `TribeId`/`ClanId`/`HumanId`, `Choice`, `Changes`(`SimulationEventChange[]`, 수치 변화 목록). 씨족·이벤트 선택지는 아직 시스템 자체가 없어서 필드만 만들어두고 항상 빈 값(`ClanId=SimulationIds.None`, `Choice=""`)이다. `SimulationEventLog.Add`도 이 시그니처로 바꾸고, `SimulationManager`의 기존 3개 호출 지점(사람 생성/부족 결성/정착지 건설)을 전부 새 시그니처로 옮겼다. `SimulationHud`는 `Day`/`Message`만 읽어서 수정 없이 그대로 호환된다.
4. **첫 Config ScriptableObject**: `CLAUDE.md` 7번 "튜닝 수치는 Config SO로" 원칙을 처음 적용했다. `SimulationEventLogConfig`(필드: `maxEntries`)를 만들고 `Assets/Config/SimulationEventLogConfig.asset`에 인스턴스를 하나 생성, `SimulationManager.eventLogConfig`에 연결했다. `Assets/Config/` 폴더를 새로 만들었다 — 13번 "새 최상위 폴더 금지" 규칙은 *스크립트* 배치 규칙이라 코드는 그대로 `Scripts/Core/`에 뒀고, Config *에셋*(.asset)만 별도 폴더에 모았다. 앞으로 생계/부패/질병 등 설계안 9장의 다른 Config들도 이 폴더에 쌓일 걸 염두에 둔 선택이다.

**왜 이렇게 했는가:**
광맥 버그는 "Play 재확인"이라는 체크리스트 항목이 정확히 잡아내야 할 종류의 문제였다 — 코드는 컴파일되고 그럴듯해 보이지만 실제 분포를 확인하기 전까지는 20%의 맵에서 핵심 자원(광석) 하나가 통째로 빠지는 걸 몰랐을 것이다. MCP의 `execute_code`로 씬을 플레이하지 않고도(정확히는 Play 모드에서) 생성된 타일 배열을 직접 순회해 통계를 낼 수 있어서, "사람이 맵을 보고 느낌으로 판단" 대신 클러스터링 비율과 광석 타일 수를 숫자로 확인하고 수정 전/후를 비교할 수 있었다.

이벤트 로그는 `Choice`/`ClanId` 필드를 지금 당장 쓰지 않는데도 미리 만들어둔 게 10번 규칙("범위를 넘는 선반영 금지")과 배치되는 것처럼 보일 수 있다. 하지만 이건 설계안이 못박은 "최소 필드"이고, M4 문명의 연대기가 M1부터 쌓인 로그를 읽어야 하므로 필드 자체를 나중에 추가하면 그 사이에 기록된 이벤트들은 영영 그 정보를 가질 수 없다 — 데이터 스키마만 미리 정하고 값 채우기는 각 시스템이 생길 때 하는 것으로 범위를 좁혔다.

**구현 방식 / 사용 기술:**
Unity MCP `execute_code`(에디터 내 임시 C# 실행)로 `WorldGenerator`의 private 필드(`seed`, `oreDepositLevel`, `orePatchDensity`)를 리플렉션으로 바꿔가며 20개 시드를 반복 생성 → 통계 비교 → 원래 시드로 복원, 이후 실제 수정은 스크립트 파일 자체에 반영했다. `manage_camera(screenshot, view_position=...)`로 광맥 좌표를 직접 찾아가 광석 아이콘이 뭉쳐 보이는 것도 육안으로 확인했다.

**막힌 점 / 해결:**
`manage_gameobject(action=modify)`로 Play 모드 중 카메라 위치를 바꾸려 하니 "This cannot be used during play mode" 에러가 났다 — `manage_camera`의 `screenshot` 액션이 지원하는 `view_position` 파라미터(카메라를 옮기지 않고 그 위치에서 찍은 것처럼 렌더링)로 우회했다.

**배운 점:**
Unity MCP가 연결된 뒤로는 "Play로 확인"이 사용자의 육안 확인에만 의존하지 않아도 된다 — `execute_code`로 시뮬레이션 상태를 직접 질의해 숫자로 검증하는 게 가능해졌다. `CLAUDE.md` 0번의 "Editor GUI는 조작할 수 없다"는 전제가 더 이상 유효하지 않으므로, 다음 세션에서 이 문서의 관련 서술(0번, 7번 "씬 배선 규칙")을 갱신할 필요가 있다.

## 2026-10-13 — 성향 3축 + 권위 데이터 + HUD 상시 표시 (M1 진행 순서 2번)

**한 일:**
`Tribe`에 성향 3축(`Militancy`/`Cohesion`/`Tradition`, 각 0~100, `Change*` 메서드로 클램프 변경)과 권위(`Authority`, 0 이상 누적, `AddAuthority`)를 추가했다. 권위는 `TribeManager.TickTribeNeeds`가 하루마다 `TraitsAuthorityConfig.AuthorityGainPerPopulationPerDay × 인구 × (만족도/100)`만큼 자동 축적한다(5번 "획득" 경로 중 인구·만족도 비례분만 — 식량 잉여 경로는 다음 작업인 생계 구분에서 추가). `SimulationHud`의 부족별 줄에 네 수치를 추가해 상시 표시했다.

**왜 이렇게 했는가:**
성향 3축은 CLAUDE.md 9번이 "절대 자르지 않는다"고 못박은 핵심이라 M1 진행 순서에서 이벤트 로그 바로 다음으로 배치돼 있었다. 신앙 1종(필수 14의 나머지 절반)은 이번에 같이 하지 않았다 — "특정 사건이나 지형을 계기로 탄생"한다는 설계(5번)가 이벤트 발생기(필수 16)에 의존하는데 그 시스템이 아직 없어서, 데이터만 미리 만들어봤자 탄생 조건을 검증할 방법이 없다. `Progress.md`에 `[~]` 부분 완료로 표시했다.

성향 변경 메서드(`ChangeMilitancy` 등)를 부르는 호출부가 지금 하나도 없다는 점이 10번 규칙("범위를 넘는 선반영 금지")에 걸릴지 고민했다. 하지만 필드 자체(무력/결속/전통 수치)는 명시적으로 요구된 기능이고, 값을 안전하게 바꾸는 clamp 메서드는 `AddFood`/`AddWood`와 같은 기존 패턴을 그대로 따른 것뿐이라 "미리 만든 인프라"가 아니라 "데이터 모델의 일부"로 판단했다 — 실제로 호출하는 정복/회유/이벤트 선택지 시스템은 여전히 범위 밖(M1 뒷부분)으로 남겨뒀다.

권위의 소수점 누적분을 `Tribe` 데이터 자체에 두지 않고 `TribeManager`가 부족 ID별로 `Dictionary<int,float>`에 따로 들고 있게 한 것도 비슷한 판단이다 — `Tribe`는 "현재 값"만 가지는 순수 데이터로 남기고, "어떻게 쌓이는가"라는 틱 처리 방식의 디테일은 그걸 담당하는 매니저(시스템)의 책임으로 분리했다.

**구현 방식 / 사용 기술:**
7번 "Config ScriptableObject" 패턴을 두 번째로 적용 — `TraitsAuthorityConfig`(필드: `authorityGainPerPopulationPerDay`). 검증은 Unity MCP `execute_code`로 Play 모드에서 `TribeManager.TickTribeNeeds()`를 20회 직접 호출해 권위가 0→4로 쌓이는 것, `Tribe.ChangeMilitancy`/`ChangeCohesion`을 극단값으로 호출해 0/100 경계에서 클램프되는 것을 확인했다. HUD 표시는 `FindAnyObjectByType<SimulationHud>` + `GetComponentsInChildren<Text>(true)`로 실제 렌더링된 텍스트를 직접 읽어 확인했다(스크린샷 도구가 이 세션에서 Screen Space Overlay 캔버스를 포함하지 않아 육안 대신 이 방법으로 대체).

**막힌 점 / 해결:**
`manage_camera(screenshot)`로 HUD를 육안으로 보려 했으나 이번 세션에서는 어떤 파라미터 조합으로도 Overlay 캔버스가 스크린샷에 나오지 않았다(이전 세션에서는 같은 호출로 정상적으로 나왔었다 — 원인 미확인). `GetComponentsInChildren<Text>`로 실제 UI 오브젝트의 `.text` 값을 직접 읽는 방식으로 우회해 검증을 완료했다 — 스크린샷보다 오히려 더 확실한 증거(렌더링 여부가 아니라 데이터 바인딩 자체를 확인)였다.

## 2026-10-13 — placeholder 타일/사람 스프라이트를 절차적 픽셀아트로 교체

**한 일:**
사용자가 기존 placeholder(단색 체크무늬 타일, 빨간 원 사람)가 "너무 허접하다"고 피드백했다. AI 이미지 생성(`generate_image`, fal.ai/OpenRouter)을 먼저 시도했으나 두 provider 모두 API 키 미설정으로 막혀서, 대신 `ResourceOverlayManager`가 이미 쓰고 있던 절차적 코드 방식(해시 기반 노이즈 + 도형)을 `Assets/Sprites/`의 타일 7종(`tile_plain`/`forest`/`hill`/`mountain`/`water`/`river`/`coast`)과 `human.png`에 적용했다. Unity MCP `execute_code`로 한 번만 실행해 PNG 8장을 덮어쓰는 방식 — 영구적인 런타임 생성 시스템을 새로 만들지 않았다.

**왜 이렇게 했는가:**
사용자에게 세 가지 선택지(① 로직 먼저·아트 나중(원래 방침 유지) ② AI 생성 ③ 코드로 그린 픽셀아트 개선)를 AskUserQuestion으로 물었고, AI 생성 키가 없다는 걸 확인한 뒤 ③을 골랐다. 10번 규칙("아트는 로직 완성 후")과 정면으로 부딪히는 선택이지만, 사용자가 범위를 명시적으로 지정했고("타일/유닛 스프라이트만 빠르게") 작업량도 작아서(기존 import 설정·코드·레퍼런스 전혀 안 건드림, PNG 픽셀 데이터만 교체) 진행했다.

타일마다 새 런타임 텍스처 생성 시스템을 만드는 대신 기존 PNG 파일을 덮어쓰는 방식을 택한 이유: `WorldGenerator`/`Palette`(`Tile` ScriptableObject)가 이미 PNG 기반 `Sprite` 참조 구조로 굳어져 있어서, 이 구조를 바꾸면 Palette 에셋 7개를 다시 만들어야 하는 범위 확장이 된다. PNG 파일의 픽셀 데이터만 같은 해상도(32x32)로 교체하면 `.meta`에 저장된 스프라이트 슬라이스(이름·PPU·Point 필터)가 그대로 유지돼 코드 한 줄도 안 바꿔도 됐다.

**구현 방식 / 사용 기술:**
`WorldGenerator.HashToUnit`과 같은 정수 해시 함수를 `execute_code` 안에 다시 구현해 타일별 노이즈(잔디 블레이드, 숲 바닥 낙엽, 언덕 자갈, 바위 균열/하이라이트, 물결 줄무늬, 모래+거품)를 픽셀 단위로 그렸다. 사람 스프라이트는 거리 기반 원/타원 판정(머리 원 + 몸통 타원 + 그림자 타원)으로 윤곽선 있는 실루엣을 만들었다. `Texture2D.EncodeToPNG()` + `File.WriteAllBytes`로 기존 파일 경로에 직접 덮어쓰고 `AssetDatabase.Refresh()`로 재임포트했다 — `.meta`를 건드리지 않아 스프라이트 이름(`tile_plain_0` 등)·32x32·PPU 32·Point 필터가 전부 그대로 유지됨을 재임포트 후 확인했다.

**막힌 점 / 해결:**
없음 — AI 생성 키 부재는 사용자에게 먼저 묻고 바로 대안으로 전환해서 막힌 상태로 남지 않았다.

## 2026-10-13 — 생계 구분(수렵채집/농경) + 잉여 → 권위 (M1 진행 순서 3번)

**한 일:**
식량을 야생 식량(`Tribe.StoredFood`)과 곡물(`Tribe.StoredGrain`)로 분리했다. 야생 식량은 고갈된 타일이 `WildFoodRegenSystem`으로 서서히 재생되고, 곡물은 새 건물(`BuildingType.Farm`)을 짓고 완공되면 `FarmProductionSystem`이 매일 타일에 채워 넣는 걸 기존 Job 파이프라인(`JobType.Farm`)이 그대로 수확해 창고로 옮긴다. 농경은 처음엔 잠겨 있다가 식량 부족을 한 번 겪으면 해금된다(`Tribe.FarmingUnlocked`). `TribeManager.ApplyAuthorityGain`에 식량 잉여(야생+곡물 합산이 인구의 3배 이상) 시 권위 보너스를 추가했다.

**왜 이렇게 했는가:**
설계안(필수 20)은 "고기/야생 식량/곡물" 세 종류를 언급하지만, 이 프로젝트에는 사냥(동물·사냥 Job)이 아예 스펙에 없다(필수 1~19의 작업 4종에 "사냥" 없음) — "고기"를 별도로 분리할 근거 데이터가 없어서, 야생 식량/곡물 두 축만 구현했다. 부패율 차등(고기가 더 빨리 썩는다는 설계)은 어차피 다음 작업인 "식량 부패"(필수 21)에서 다룰 몫이라 거기서 재검토하기로 하고 지금은 범위에서 뺐다.

농경 해금은 "특정 사건을 계기로"(5번) 탄생해야 하는데, 그 사건에 선택지가 있어야 하는 "이벤트 발생기"(필수 16)가 아직 없다. 선택지 모달 UI를 이번에 같이 만들면 M1 진행 순서 6번을 선반영하는 꼴이라, 대신 "식량 부족을 겪는 순간 자동 해금"이라는 선택지 없는 임시 트리거로 대체했다 — "압박이 새 생계 수단을 찾게 만든다"는 설계 의도(5번)는 그대로 살리면서 UI 작업은 제6순서로 미뤘다. `TribeManager`에 `FarmingDiscovered` C# 이벤트를 따로 둬서, 트리거 로직(TribeManager)과 로그 기록(SimulationManager)을 분리했다 — 나중에 트리거를 이벤트 발생기로 바꿀 때 `FarmingDiscovered`를 발사하는 지점만 바꾸면 되고, 구독 쪽(이벤트 로그 기록)은 안 건드려도 된다.

밭 생산을 "유닛이 상시 배치돼 있어야 생산"이 아니라 "완공되면 자동으로 자라고, Job으로 수확"으로 단순화한 이유: 기존 GatherFood/ChopWood/MineStone/MineOre가 전부 "자원이 있으면 근처 유휴 인원이 와서 수확"이라는 동일한 패턴이다. 밭만 "항상 그 자리를 지켜야 하는" 다른 동작 방식으로 만들면 Job 시스템에 특수 케이스가 하나 더 생긴다 — 지금 구조에 자연스럽게 맞물리는 쪽을 택했다.

**구현 방식 / 사용 기술:**
`WildFoodRegenSystem`/`FarmProductionSystem` 둘 다 `SimulationClock.DayAdvanced`를 직접 구독하는 독립 시스템으로 만들었다(TribeManager를 거치지 않음) — 전자는 타일(월드) 단위, 후자는 건물(부족 소유) 단위라 부족을 순회하는 `TribeManager.TickTribeNeeds`에 억지로 끼워 넣는 것보다 책임이 분명하게 나뉜다. Config SO 패턴(7번)을 세 번째(`WildFoodConfig`)·네 번째(`FarmingConfig`)로 적용했고, `TraitsAuthorityConfig`에도 잉여 판정 필드 2개를 추가했다.

검증은 Unity MCP `execute_code`로 Play 모드에서 전체 사이클을 강제로 돌렸다: 식량을 0으로 만들어 `TickTribeNeeds()` 1회 호출 → 해금 확인 → 이벤트 로그에 `GrainDiscovered` 확인 → `BuildingManager` API로 밭을 직접 배치·완공 처리(배치 UI 클릭 없이) → `FarmProductionSystem`의 private 메서드를 리플렉션으로 5회 호출(5일치 생산 시뮬레이션) → `JobAssignmentSystem.HarvestJob`을 리플렉션으로 직접 호출해 수확 → `Tribe.StoredGrain` 증가 확인. `WildFoodRegenSystem`도 같은 방식으로 고갈→재생을 확인했다. `BuildMenuUI`는 리플렉션으로 버튼 배열을 읽어 잠금/해제 시 색이 바뀌는 것까지 확인했다(스크린샷 대신 — 전전 항목과 같은 이유로 이번 세션은 Overlay 캔버스 스크린샷이 불안정했다).

**막힌 점 / 해결:**
`BuildMenuUI` 잠금 해제를 테스트할 때, `Tribe.FarmingUnlocked`를 true로 바꾼 직후 바로 버튼 색을 읽으니 여전히 잠금색이었다. `RefreshButtonColors()`가 `Update()`에서만 호출되는데, 연속된 `execute_code` 호출 사이에 Unity의 `Update()`가 몇 번 돌았는지 보장이 없어서 생긴 타이밍 문제였다 — 버그가 아니라 테스트 방식의 한계였다. `RefreshButtonColors()`를 리플렉션으로 직접 호출해 로직 자체가 맞다는 걸 확인하는 걸로 해결했다.

**배운 점:**
Play 모드에서 private 메서드를 리플렉션으로 직접 호출하면, "며칠이 지나야 보이는" 느린 시스템(식량 재생, 밭 생산)도 실시간 대기 없이 그 자리에서 여러 날치를 한 번에 시뮬레이션해서 검증할 수 있다. 이번 세션 내내 쓴 패턴이라 다음에도 비슷한 Tick 기반 시스템을 만들 때 재사용할 만하다.

## 2026-10-13 — 식량 부패 (M1 진행 순서 4번)

**한 일:**
`FoodDecaySystem`을 만들어 하루마다 부족의 `StoredFood`(야생 식량)와 `StoredGrain`(곡물)을 종류별 비율로 깎는다(`FoodDecayConfig`: 각각 5%/일, 2%/일). 완공된 창고(`BuildingType.Warehouse`)가 하나도 없으면 부패율에 배율(기본 2배)이 곱해진다. `SimulationHud`에 "오늘 이대로면 얼마나 깎일지"를 보여주는 `DecayNext -N` 줄을 추가했다.

**왜 이렇게 했는가:**
설계안의 "창고 밖 가중"을 글자 그대로 구현하려면 창고별 저장 용량과 그 용량을 넘는 분량만 더 빨리 썩는 계산이 필요한데, 지금 이 프로젝트의 자원 저장 구조(`Tribe.StoredFood` 등)에는 애초에 "용량" 개념이 없다 — 채집하는 즉시 부족 창고에 쌓이는 단순화된 구조라서(2026-09-08 "Tribe-first 리팩터링" 항목 참고) 용량을 새로 도입하는 건 이 작업의 범위를 크게 넘어선다. 대신 "완공된 창고가 있는가 없는가"라는 이진 조건으로 단순화해서, 설계 의도(창고 없이 쌓아두면 더 빨리 썩는다)는 살리면서 새로운 자원 구조는 만들지 않았다.

"저장 기술로 감소"는 아예 구현하지 않았다 — 저장 기술이라고 부를 만한 것이 아직 하나도 없다(도구 3단계는 M1 진행 순서 5번으로, 식량 부패보다 뒤). 있지도 않은 시스템에 종속되는 코드를 먼저 짜는 건 10번 규칙에 어긋나므로, `FoodDecayConfig`에 주석으로 연결 지점만 남겨뒀다.

예상 부패량(`PredictWildFoodDecay`/`PredictGrainDecay`)과 실제 적용(`HandleDayAdvanced`)이 같은 계산 메서드(`CalculateDecay`)를 공유하게 만들었다 — UI 표시 따로, 실제 로직 따로 만들면 둘이 어긋나는 버그가 나기 쉽다(예: 한쪽만 고치고 다른 쪽을 깜빡하는 경우). 하나로 합쳐서 그런 종류의 버그 자체를 구조적으로 막았다.

**구현 방식 / 사용 기술:**
Config SO 패턴(7번)을 다섯 번째로 적용(`FoodDecayConfig`). `FoodDecaySystem`도 이번 세션의 다른 신규 시스템(`WildFoodRegenSystem`, `FarmProductionSystem`)과 같은 모양으로 `SimulationClock.DayAdvanced`를 직접 구독한다.

검증은 Unity MCP `execute_code`로: 부족 창고를 100/100으로 채운 뒤 창고 없는 상태의 예측값(야생 10, 곡물 4)과 실제 하루 경과 후 차감(100→90, 100→96)이 정확히 일치하는지 확인하고, 그다음 `BuildingManager.TryPlaceBuilding`으로 창고를 직접 짓고 완공 처리해 예측값이 정확히 절반(5, 2)으로 줄어드는 것까지 확인했다. `SimulationHud.Refresh()`를 리플렉션으로 호출해 HUD 텍스트에 `DecayNext -7`(창고 있는 상태의 5+2)이 정확히 찍히는 것도 확인했다.

**막힌 점 / 해결:**
없음.

## 2026-10-13 — 도구 3단계 + 청동기 해금 조건 (M1 진행 순서 5번)

**한 일:**
`Tribe.ToolTier`(`ToolTier` enum: Stone/Bronze/Iron, 직선 구조)를 추가했다. `ToolProgressionSystem`이 하루마다 "완공된 작업장 보유 + 식량 잉여" 조건을 둘 다 만족하는 부족의 단계를 하나씩 올린다. 효과로는 `JobAssignmentSystem`의 Tick당 작업 진척도를 도구 단계에 따라 1/2/3으로 다르게 줬다(석기/청동기/철기).

**왜 이렇게 했는가:**
설계안(3.4)은 "청동기 해금 조건에 작업장 보유 + 식량 잉여 추가"라고만 적혀 있고 철기 조건은 명시하지 않았다("트랙 유지"만 언급). 새로운 조건 체계를 따로 만드는 대신 같은 메커니즘(작업장 + 잉여)을 재사용하되 철기는 더 큰 잉여 배수를 요구하게 해서 "더 자리 잡은 부족만 철기까지 간다"는 자연스러운 난이도 곡선을 만들었다 — 근거 없는 새 조건(예: 인구수, 별도 자원)을 지어내는 것보다 이미 있는 "잉여" 개념을 재사용하는 쪽이 설계 의도에 더 가깝다고 판단했다.

도구의 "효과"를 작업 속도 하나로만 제한한 이유: 설계안이 언급하는 다른 효과(정복 비용 요인으로서의 도구 수준, 3.4)는 정복 시스템 자체가 아직 없어서 지금 구현해도 아무도 참조하지 않는 죽은 코드가 된다. `Tribe.ToolTier` 필드 자체는 이미 있으니, 정복 시스템을 만들 때 그냥 참조하면 된다 — 지금 효과까지 미리 만들어두는 건 10번 규칙("범위를 넘는 선반영 금지")에 어긋난다.

식량 부패의 "저장 기술로 감소"를 이번에 생긴 도구 단계에 연결할지는 일부러 보류했다. 철기가 저장도 더 잘한다고 보는 게 자연스러워 보이긴 하지만, 설계안이 "저장 기술"을 도구 발전과 별개의 트랙으로 의도했을 가능성도 있어서(명시적으로 도구=저장 기술이라고 쓰여있지 않음) 근거 없이 엮기보다 `Docs/Progress.md` "결정이 필요한 것"에 올려두고 다음에 사용자 확인을 받기로 했다.

**구현 방식 / 사용 기술:**
Config SO 패턴(7번)을 여섯 번째로 적용(`ToolProgressionConfig`) — 잉여 배수 2개(청동기/철기)와 단계별 작업 속도 3개를 한 Config에 모았다. 이벤트 로깅은 `FarmingDiscovered`와 완전히 같은 패턴(시스템이 C# 이벤트를 쏘고 `SimulationManager`가 구독해 `SimulationEventLog`에 기록)을 재사용했다 — 이번 세션에 두 번째로 쓰면서 "부족 하나가 어떤 조건을 만족해서 상태가 바뀌었을 때 로그를 남긴다"는 패턴이 하나의 관례로 자리잡았다.

검증은 Unity MCP `execute_code`로: 식량만 많고 작업장이 없을 때는 안 오르는 것, 작업장을 짓고 완공한 뒤에는 하루 만에 석기→청동기로, 그다음 날 청동기→철기로 순차적으로 오르는 것, 이벤트 로그에 정확히 기록되는 것, `GetWorkPerTick`이 철기일 때 3을 반환하는 것, HUD에 `Tool Iron`이 표시되는 것까지 전부 확인했다.

**막힌 점 / 해결:**
없음.

## 2026-10-13 — 이벤트 발생기(큐+모달+자동 일시정지) + "야생 곡물 발견" 연결, SimulationClock 컴포넌트 누락 버그 발견·수정 (M1 진행 순서 6번)

**한 일:**
`EventQueueManager`(큐 + 자동 일시정지/복귀)와 `EventModalUI`(제목/설명/선택지 버튼 모달)를 만들어 `Docs/Design/UIControls.md` 4번의 "이벤트 자동 일시정지" 확정 사항을 구현했다. `TribeManager`가 들고 있던 "식량 부족 즉시 자동 해금"(⚠ 임시)을 진짜 선택형 이벤트("농경을 시작한다" / "수렵채집을 유지한다")로 교체했다. 이 작업을 Play로 검증하는 과정에서 `SimulationClock` GameObject에 실제 `SimulationClock` 컴포넌트가 빠져 있다는 걸 발견했다 — 이번 세션에 만든 Tick 기반 시스템 전부가 실제 플레이에서는 한 번도 자동으로 돈 적이 없었다는 뜻이다. 컴포넌트를 다시 붙여서 수정했다.

**왜 이렇게 했는가:**
`UIControls.md` 5번 "구현 메모"는 이벤트 모달을 만드는 시점에 Input System으로 완전히 전환(Input Action Asset, Action Map 5개, 기존 5개 스크립트의 `Input.GetKey` 전부 교체)할 것을 "목표 구조"로 제시하면서도, 그 전에 "가장 단순한 방법"(기존 방식 유지 + 모달 열려있으면 시간 키 처리에서 `return`)도 함께 적어뒀다. 코드를 확인해보니 이 프로젝트에는 Space/1~3 같은 시간 제어 키 자체가 아직 구현돼 있지 않아서(`SetRunning`을 호출하는 입력 코드가 전무), 애초에 "모달 중 키 충돌"이라는 문제가 생길 수가 없었다. 문서가 전환을 권하는 근거("1~3 키 충돌이 실제로 생기는 모달 구현 시점")가 아직 성립하지 않으므로, 더 단순한 방법을 택하고 Input System 마이그레이션은 시간 제어 키를 실제로 넣을 때로 미뤘다. 사용자가 자리를 비운 사이 진행한 작업이라 "둘 중 뭘 고를지" 같은 큰 아키텍처 결정은 더더욱 보수적으로 가는 쪽을 택했다 — 작게 가도 나중에 전환 경로가 막히지 않는다(문서에 이미 "모달 열려있으면 return"이라는 전환 지점이 명시돼 있음).

F1~F4 패널, Esc 스택 매니저는 이번에 만들지 않았다 — `UIControls.md`의 "필수" 목록에 있긴 하지만, 그 문서 전체가 M1의 나머지 여러 마일스톤(사회 체제 선택 화면, 국가 체제 선택 등)에 걸친 최종 모습이라 한 번에 다 만드는 건 "이벤트 발생기" 하나의 작업 단위를 크게 벗어난다. 지금 꼭 필요한 조각(선택형 이벤트가 뜨고, 고르고, 결과가 반영되는 것)만 먼저 만들고 나머지는 각자 필요한 작업(F2 부족 개요는 사회 체제 선택 화면, F4는 연대기 등)에서 만드는 쪽이 범위가 명확하다.

`SimulationClock` 컴포넌트 누락은 원인을 찾지 못했다 — 이번 세션 중 그 GameObject를 직접 건드린 적이 없어서 이전 세션에서 생긴 문제로 추정만 할 뿐이다. 중요한 건 이 버그가 "Play로 확인했다"고 기록된 이전 세션들의 신뢰도에 의문을 던진다는 점이다 — 다만 이번에 깨달은 바로는, 이번 세션의 검증 방식(리플렉션으로 private 메서드 직접 호출)이 "실제 Day 진행 경로"를 한 번도 거치지 않았기 때문에 이 버그를 못 잡은 것이지, 과거 세션들이 거짓으로 "Play 확인"을 기록한 것인지는 알 수 없다 — 과거 세션은 실제 Day 진행(실시간 대기)으로 확인했을 가능성이 높고, 이번 세션만 지름길(리플렉션 직접 호출)을 택하다가 이 버그를 오래 못 봤다.

**구현 방식 / 사용 기술:**
`PendingEvent`/`PendingEventChoice`(Core, 선택지별 콜백을 들고 있는 순수 데이터)를 큐에 넣고, 선택 시 콜백을 실행하는 구조다. 이벤트 로그 기록은 콜백 안에서 직접 하게 해서(예: 수락 콜백이 `eventLog.Add(...)`를 호출) "무엇을 선택하면 무슨 일이 일어나는지"가 한곳(콜백)에 모여 있다 — `EventQueueManager`/`EventModalUI`는 어떤 이벤트인지 전혀 몰라도 동작한다(범용 큐·모달).

검증은 Unity MCP `execute_code`로: 식량 고갈 → 모달 큐잉 + 자동 정지(`clock.IsRunning=False`) 확인 → 가드 때문에 중복 큐잉 안 되는 것 확인 → 선택(수락) 후 효과 반영 + 클록 자동 재개(`IsRunning=True`) + 이벤트 로그 `Choice='accept'` 확인 → `EventModalUI`의 `Update()`를 리플렉션으로 직접 호출해 실제 `Text`/`Button` 컴포넌트에 제목·선택지 라벨이 올바르게 반영됨을 확인. `SimulationClock` 버그는 `FindAnyObjectByType<SimulationClock>()`이 null을 반환하는 것으로 처음 발견했고, 컴포넌트를 다시 붙인 뒤 실제로 6초 대기해 Day가 1→4로 올라가는 것(= 실시간 진행이 복구됨)을 확인했다.

**막힌 점 / 해결:**
`EventQueueManager`에서 `execute_code`로 `tm.TickTribeNeeds()`를 호출했을 때 `NullReferenceException`이 났다 — 원인을 좁혀보니 `SimulationClock`이 null이었다(위 버그). 증상(널 레퍼런스)과 원인(컴포넌트 누락)이 바로 연결되지 않아서 `FindAnyObjectByType`로 관련 매니저를 하나씩 직접 찍어보며 null인 것을 좁혀나갔다.

**배운 점:**
리플렉션으로 private 메서드를 직접 호출하는 검증 방식은 "그 메서드 자체의 로직"은 확실하게 검증하지만, "그 메서드가 실제로 게임 중에 호출되는 경로"(이벤트 구독, 씬 연결)는 검증하지 못한다. 이번 세션처럼 신규 시스템을 몰아서 만들 때는 한 번쯤 실시간으로 몇 초~몇십 초 기다려서 "진짜로 자동으로 도는지"까지 확인하는 단계를 끼워 넣어야 한다 — 다음 세션부터는 새 Tick 시스템을 만들 때마다 리플렉션 검증 전에 먼저 실시간 대기로 한 번 확인하는 순서로 바꾼다.

## 2026-10-13 — 기존 UI 공통 테마 적용 + A*(지형 이동 제한) 도입

**한 일:**
사용자가 샤워하고 돌아와 "인구 성장은 나중으로, 지금은 UI 작업과 지형에 따른 이동 제한을 해달라"고 요청했다. "UI 작업"이 F1~F4 패널(큰 작업)인지 시각적 다듬기인지 애매해서 AskUserQuestion으로 확인했고, "기존 UI 창을 게임같이 깔끔하게"라는 답을 받았다. `UITheme`(공통 색상 팔레트 + 코드로 생성한 둥근 모서리 패널/버튼 스프라이트)를 만들어 기존 UI 6종(`SimulationHud`/`WorkPriorityUI`/`UnitInfoUI`/`BuildMenuUI`/`MapModeToggleUI`/`EventModalUI`) 전부에 적용했다. 이어서 `AStarPathfinder`(4방향 A*)를 만들고 `HumanMovementSystem`을 직선 이동(장애물 무시)에서 경로 추적으로 전환했다.

**왜 이렇게 했는가:**
UI 테마는 이미지 파일 없이 전부 코드(해시/SDF 기반 텍스처 생성)로 만들었다 — 이번 세션 초반 타일/사람 스프라이트 작업과 같은 접근이고, 기존 6개 스크립트가 전부 "빈 Panel + 코드로 UI 생성" 패턴이라 테마를 입히는 작업도 그 패턴 안에서 끝낼 수 있었다. 색상을 공유 상수(`UITheme.ButtonNormal` 등)로 뽑아낸 건 단순 리팩터링이 아니라, 6개 파일이 각자 따로 회색조를 고르던 것(일부는 거의 같은 값을 중복 정의)을 하나로 모아 "한 게임처럼 보인다"는 목표를 코드 구조로 보장하기 위함이다.

A*는 CLAUDE.md 7번이 이미 "먼저 직선 이동 → 나중에 A*"라는 순서와 "프레임당 요청 수 제한", "목적지 바뀔 때만 재계산" 같은 성능 원칙을 문서화해둔 상태였다. 그 문서를 그대로 구현에 옮겼다 — 설계를 새로 고민할 필요 없이 이미 내려진 결정을 따랐다. 대각선 이동을 뺀 것도 "가장 단순한 방법" 원칙 — 대각선을 넣으면 벽 모서리를 스치듯 통과하는(코너 커팅) 문제를 추가로 처리해야 해서, 이번 범위에서는 4방향만으로 "장애물을 피해 간다"는 핵심 요구를 충분히 만족한다고 판단했다.

**구현 방식 / 사용 기술:**
`UITheme`의 둥근 패널은 SDF(signed distance field)로 둥근 사각형까지의 거리를 계산해 알파(경계 anti-alias)와 밝기(테두리는 밝게, 안쪽은 어둡게)를 둘 다 하나의 회색조 텍스처에 구워 넣고, `Image.color`로 원하는 색을 입히는 방식이다 — 레이어를 두 장 겹치는 대신 밝기 차이만으로 "테두리가 있는 카드"처럼 보이게 했다. `Image.type = Sliced` + 9-slice border로 패널 크기가 달라져도 모서리가 안 찌그러진다.

`AStarPathfinder`는 교과서적인 A*(open/closed set, g/h/f 점수)를 그대로 구현했고, open list는 이진 힙 대신 평범한 List 선형 탐색을 썼다(맵 규모상 충분, 필요해지면 나중에 바꾸기로 주석에 남김). `HumanMovementSystem`은 목적지별로 "이 목적지로 경로를 구했다"(`pathTargets`)를 기록해뒀다가 목적지가 바뀔 때만 큐에 새로 넣고, 매 프레임 큐에서 최대 5명분만 A*를 실행한다(`maxPathRequestsPerFrame`). `Human.Position`은 이제 경로의 각 칸에 도착할 때마다 갱신된다(기존엔 최종 도착 시 한 번에 갱신).

**막힌 점 / 해결:**
A* 통합 직후 Play로 확인하는데 유닛이 전혀 안 움직이는 것처럼 보였다 — 처음엔 로직 버그로 의심했다. `execute_code`로 내부 상태(`paths`/`pathTargets`/`precisePositions`)를 리플렉션으로 들여다보니, 실시간 `sleep` 뒤에 확인한 값들이 서로 모순됐다(목적지를 바꿨는데 내부 기록은 예전 값 그대로, `Time.frameCount`가 여러 번의 확인 사이에 전혀 안 늘어남 등). `MoveHumans()`/`Update()`를 리플렉션으로 직접 한 번 호출하면 즉시 정상 동작했다 — 이걸로 "로직은 멀쩡한데 Unity의 자동 `Update()` 호출 자체가 고르게 안 돈다"는 걸 알아챘다. 원인은 이 세션이 사람이 클릭해서 보고 있는 에디터 창이 아니라 MCP로만 구동되는 포커스 없는 상태라, Play 모드의 프레임 갱신이 몰아서(불규칙하게) 처리되는 것으로 추정된다(SimulationClock 컴포넌트 누락처럼 "진짜 버그"가 아니라 "이 자동화 세션만의 테스트 환경 특성"). `Update()`를 리플렉션으로 수백 번 직접 호출해 "여러 프레임"을 통제된 방식으로 재현하는 것으로 우회해 검증을 완료했다.

**배운 점:**
포커스 없는 자동화 Play 세션에서는 실시간 `sleep` 기반 검증이 오탐(false negative)을 만들 수 있다 — 느린 시스템(며칠씩 걸리는 Tick)은 리플렉션으로 메서드를 직접 여러 번 호출해 "여러 틱"을 흉내 내는 쪽이 더 믿을 만하다. 이번 세션 초반에 "SimulationClock 컴포넌트가 아예 없다"는 진짜 버그를 잡아낸 것도, 지금 "Update가 불규칙하게 돈다"는 테스트 환경 특성을 구분해낸 것도 전부 같은 도구(리플렉션 직접 호출 + 내부 상태 직접 조회)로 가능했다 — 이 패턴이 이번 세션 전체를 관통하는 가장 유용한 디버깅 기법이었다.

## 2026-10-13 — Play 직접 플레이 확인, 환경 설정 버그 + UI 레이어 버그 수정

**한 일:**
사용자가 "Play로 직접 플레이해서 전체적으로 확인하고 커밋해줘"라고 요청했다. Play 모드로 들어가 실시간으로 지켜보는 식으로 전체 흐름(자원 채집 → 식량 축적 → 권위 상승 → 부족 성장, 식량 부족 → 이벤트 모달 → 선택 → 재개)을 확인하다가 두 가지를 발견해 고쳤다: (1) `PlayerSettings.runInBackground`가 꺼져 있어서 바로 앞 항목에 "원인 미상"으로 적어뒀던 "Update 틱이 불규칙하다"는 현상의 진짜 원인이었다 — 켜서 영구 수정. (2) `EventModalUI`가 다른 UI(독립 Canvas를 쓰는 `BuildMenuUI` 등)에 가려질 수 있는 레이어 순서 버그 — 전용 Canvas(`sortingOrder=1000`)를 붙여 수정.

**왜 이렇게 했는가:**
`runInBackground`는 Unity 프로젝트 설정(`Edit > Project Settings > Player`)의 "Run In Background" 옵션으로, 꺼져 있으면 애플리케이션(에디터의 Play 모드 포함)이 포커스를 잃었을 때 프레임 갱신을 멈추거나 크게 줄인다. 이 세션은 사람이 Unity 창을 클릭해서 보고 있는 게 아니라 MCP로만 조작하므로 창이 거의 항상 "포커스 없음" 상태다 — 그래서 바로 앞 항목(A* 검증)에서 "에디터 포커스/백그라운드 틱 문제로 추정"이라고만 적어뒀던 게, 이번에 `Application.runInBackground`를 Play 중 직접 true로 바꿔보니 즉시 정상 틱(프레임 231 → 2200, 15초 동안)으로 돌아오는 걸로 원인이 확인됐다. 프로젝트 설정에 영구 반영해서 **다음 세션부터는 이 문제 자체가 안 생기게** 했다 — 추정으로 남겨두지 않고 끝까지 원인을 좁혀서 고친 이유.

EventModalUI 레이어 버그는 "강제로 조건을 만족시켜 이벤트를 띄운" 이전 세션의 검증(리플렉션으로 컴포넌트 상태만 확인)에서는 안 드러났다 — 패널의 `activeSelf`와 텍스트 내용은 멀쩡했으니까. 이번에 Play로 실제 화면을 보려고 시도하면서(스크린샷) 처음엔 "모달이 아예 안 보인다"로 오인했다가, 알고 보니 모달 자체는 멀쩡히 활성화돼 있는데 다른 UI 뒤에 가려 있었던 것 — 컴포넌트 상태 검증만으로는 "논리적으로 맞다"까지는 확인되지만 "화면에 실제로 어떻게 겹쳐 보이는지"(레이어/드로우 순서)는 못 잡는다는 걸 보여준 사례다. `BuildMenuUI`/`MapModeToggleUI`가 각자 독립 Canvas를 만드는 기존 패턴(왜 그런지는 각 파일 주석 참고 — 당시엔 문제없었음)과 `EventModalUI`가 부모 Canvas를 공유하는 방식이 섞이면서 생긴 문제라, 모달 쪽에 명시적으로 높은 `sortingOrder`를 줘서 "항상 최상단"을 구조적으로 보장했다.

**구현 방식 / 사용 기술:**
`runInBackground`는 런타임에 `Application.runInBackground`(즉시 적용, 세션 한정)와 에디터 설정 `UnityEditor.PlayerSettings.runInBackground`(영구 저장) 둘 다 있다 — 전자로 먼저 효과를 확인하고 후자로 영구 반영했다. `EventModalUI`는 `Canvas.overrideSorting = true` + `sortingOrder = 1000`으로 부모 Canvas의 정렬을 무시하고 항상 최상단에 그리도록 했다.

**막힌 점 / 해결:**
`UnityEditor.EditorApplication.QueuePlayerLoopUpdate()`를 Play 모드 중 디버깅용으로 직접 호출해봤다가 "PlayerLoop internal function has been called recursively"라는 엔진 레벨 에러가 떴다 — Play를 중지했다 재시작하는 것으로 해결(코드에는 아무 문제 없었음, 순수히 이 API를 잘못된 맥락에서 호출한 부작용). 이후 이 API는 다시 안 썼다.
EventModalUI 레이어 버그를 고친 직후 스크린샷에 HUD까지 아무 UI도 안 보여서 "고치다가 더 망가뜨렸나" 의심했는데, `GetComponentsInChildren<Text>`로 직접 확인하니 HUD는 완전히 멀쩡했다 — 이 세션 내내 반복된 "스크린샷이 Overlay 캔버스를 못 잡는" 현상이 또 발생한 것뿐이었다(원인 미상, 이 문서에 여러 번 기록됨). 스크린샷 대신 컴포넌트 상태 직접 조회로 판단을 바꿔서 헛수고를 피했다.

**배운 점:**
"컴포넌트가 활성화돼 있고 텍스트도 맞다"는 것과 "실제로 화면에서 다른 요소에 가려지지 않고 보인다"는 것은 다른 차원의 검증이다 — 전자는 리플렉션으로 완벽하게 확인되지만, 후자(레이어/드로우 순서)는 실제 렌더링 결과(스크린샷)나 Canvas 설정(sortingOrder) 자체를 봐야 알 수 있다. 이번 세션 패턴(리플렉션 우선 검증)이 강력했지만 이런 종류의 버그에는 한계가 있다는 걸 기억해둘 것.

## 2026-10-19 — 설계 변경: 컨셉 v2 "신의 시점" (문서만, 코드 변경 없음)

**한 일:**
사용자가 수정한 게임 컨셉 문서 v2를 `Docs/Design/GameConcept.md`로 원문 그대로 저장하고, Docs 안의 나머지 문서를 v2 기준으로 맞췄다.
- `StateTransitionPlan.md` — 상단에 "v2가 우선" 대응표, 충돌 지점(질병 대응·분열·사회 체제·종료 화면·마일스톤)에 `▶ v2:` 주석. 원문 본문은 바꾸지 않음
- `CivilizationVision.md` — 상단에 표현 대응표("플레이어의 선택" → 플레이어의 개입 → 해석 → 부족의 결정 등), 직접 조작·종교 창시·전쟁 선택 부분에 `▶ v2:` 주석, 14번 체크리스트에 8번 질문 추가
- `UIControls.md` — v2로 무효화된 항목 표(직접 명령·R키·F1 편집·이벤트 선택지 모달·권위 HUD) + 신규 UI(신력·신격 HUD, 개입 바, 시련 목록, 숙고 패널). 플레이어 UI 키 배치는 미확정으로 남김
- `Progress.md` — **M0 신 PoC** 섹션 신설 및 현재 마일스톤을 M0로 표시, 완료 항목마다 v2 재작업/제거 필요 여부(`▶ v2`) 표시, v2 진행 순서와 M0 결정 항목 추가
- `TechNotes.md` — 1.1 설계 철학을 v2로 갱신, 2.1 작업 AI에 v2 메모, 앞으로 기록할 주제 추가

**v2와 현재 코드의 차이 (재작업 대상):**
| v2 | 현재 코드 | 영향 |
|---|---|---|
| 사람에게 직접 명령 없음 (원칙 11) | `UnitCommandController`(우클릭 이동·채집 지정), `WorkPriorityUI`(우선순위 편집) | 제거. `UnitSelector`는 정보 보기·꿈 대상 지정으로 재사용 가능 |
| 플레이어 자원 = 신력 | `Tribe.Authority`가 사실상 플레이어 자원 자리 | 신력 신설, 권위는 지도자 시스템 생기면 지도자로 이동 |
| 부족의 숙고 (기본 결정 + 숙고 시간 + 플레이어의 개입) | `EventQueueManager`+`EventModalUI` — 플레이어가 선택지 클릭, 자동 일시정지 | 큐는 재사용, 모달·일시정지는 재설계 |
| "야생 곡물 발견" — 꿈·빙의로 유도하는 사건 / 선택 시련 | 식량 부족 시 수락/거절 모달 | 숙고 방식으로 교체 |
| 믿음 기반 시야 | 안개 미구현 | 처음부터 v2 방식으로 만들면 됨 (재작업 없음) |
| 동물(빙의·사냥), 고기 | 동물 없음, 식량은 야생 식량/곡물 2종 | 동물 시스템 신규, 고기 자원 분리 근거 생김 |
| 행동 = Utility 점수 + 플레이어의 가중치 | 우선순위 순서대로 Job 종류 시도 | 구조 결정 필요 |
| 이벤트 로그에 플레이어의 개입·해석·부족의 결정 | Type/TribeId/ClanId/HumanId/Choice/Changes | 필드 추가 |
| `Human` 믿음, `Tribe` 섬기는 대상 | 없음 | 필드 신설 |
| 플레이어는 건물을 설계하지 않음 (10장) | 플레이어가 `BuildingPlacementController`로 배치 | v2 "제거 목록"엔 명시 없음 → 결정 필요로 올림 |

**왜 이렇게 했는가:**
- `StateTransitionPlan.md`와 `CivilizationVision.md`는 원문을 고치지 않고 주석만 달았다. 두 문서 모두 "그 시점의 결정 기록"이라, 덮어쓰면 v1→v2에서 무엇이 왜 바뀌었는지가 사라진다. 대신 `GameConcept.md`를 최상위 기준으로 명시해 충돌 시 판단이 갈리지 않게 했다.
- 원래 StateTransitionPlan이 "저장소에 없는 웹 컨셉 문서"를 기준으로 쓰였는데, 이번에 그 최신판이 저장소에 들어왔다 — 이제 설계의 단일 출처가 저장소 안에 있다.
- `Progress.md`의 기존 `[x]` 항목은 되돌리지 않았다. "씬 연결 + Play 확인"이라는 사실은 여전히 참이고, v2에서 바뀌는 건 그 위의 플레이어 상호작용 층이다. 재사용되는 기반(생계·부패·도구·A*·이벤트 큐·구조화 로그)과 재작업 대상(직접 명령·모달 선택지·권위 소유자)을 `▶ v2` 표시로 구분했다.
- 현재 마일스톤을 M0로 표시한 것은 v2 11장 순서(M0 → M1)를 따른 것이다. M0의 검증 질문("5분 안에 누군가 나를 알아차리는가")이 v2 전체의 검증 가설이라, 씨족·질병 같은 M1 시스템을 더 쌓기 전에 검증하는 편이 위험이 작다.

**막힌 점 / 해결:**
처음엔 `CLAUDE.md`가 Docs 밖이라 범위에서 뺐다가, 사용자 요청으로 같은 날 함께 갱신했다 — 2번(비전 요약을 v2 "신의 시점" 컨셉 기준으로), 3번(절대 원칙에 "사람에게 직접 명령하지 않는다", "믿는 자를 통해서만 본다" 추가), 4번(M0 추가, 플레이 방식 전면 교체, 필수 1~28 번호는 유지하고 항목마다 `▶ v2` 표시), 5번(플레이어·신앙·권위 재정의), 6번(v2 미확정 항목), 7번(믿음은 개인 값, 동물 구조, 시야 갱신), 8번(재작업 대상 목록), 9번(M0 추가, 자를 순서에서 안개 제외), 10번 4항(v2 판단 질문), 13번(문서 트리).
필수 번호 1~28을 다시 매기지 않은 이유: `Progress.md`와 8번 기록이 이 번호로 참조하고 있어서, 번호를 바꾸면 과거 기록의 의미가 깨진다.

## 2026-10-19 — M0 신 PoC 설계 결정 (문서만)

**한 일:**
v2 반영 후 M0 착수 전에 필요한 결정 11가지를 사용자에게 받아 `Docs/Progress.md` "M0 확정 사항"과 `CLAUDE.md` 6번에 기록했다. 핵심: 행동 = 가벼운 Utility(기본 점수 + 플레이어의 가중치), 플레이어 건물 배치·배회 구역 지정 제거, 곡물 모달은 M0 동안 비활성, 초반 위기 = 굶주림, 알아차림 = 결과 기반, 안개 3단계(믿지 않는 자 주변은 안 보임), 첫 시련 실패 시 재제시, `Human`에 이름 추가.

**왜 이렇게 했는가:**
- Utility는 "전면 AI 재작성"이 아니라 기존 `JobAssignmentSystem`의 "우선순위 순서대로 시도" 자리에 "점수 합산 후 정렬"만 넣는 가벼운 형태로 잡았다 — 지금 구조를 크게 흔들지 않으면서 꿈의 가중치가 들어갈 자리가 생긴다.
- 건물 배치를 없애면 자율 건설 AI 전까지 새 건물이 안 생겨 창고(부패 감소)·작업장(도구 조건)이 안 걸린다. M0 루프(굶주림 → 빙의/꿈 → 알아차림)에는 건물이 필요 없어 자율 건설은 M1 첫 항목으로 미뤘다.
- 6번(빙의 동물)은 "플레이어가 선택"이 두 가지로 읽혀 다시 물었고, **맵의 여러 종 중 그때그때 선택**으로 확정됐다. v2 원문의 M0 "동물 1종"이 2~3종으로 늘어난다(임시: 사슴=사냥 유도, 늑대=경고, 새=정찰 — 종마다 용도가 달라야 고르는 의미가 있다). v2 4.9의 "신격이 오를수록 큰 동물" 제한은 신격이 M1이라 M0에서는 걸지 않는다.

## 2026-10-19 — M0 2·3번: 신력·믿음 데이터 추가 + v1 직접 조작 UI 제거

**한 일:**
v1의 직접 조작 수단 6개(`UnitCommandController`, `WorkPriorityUI`, `WanderAreaDesignator`, `MapModeToggleUI`, `BuildingPlacementController`, `BuildMenuUI`)를 삭제하고, "야생 곡물 발견" 모달은 플래그로 꺼뒀다. 동시에 v2의 기반 데이터를 추가했다. 신력은 `GodManager`+`GodConfig`, 사람 쪽은 `Human.Name`/`Belief`/`StrangeExperience`, 부족 쪽은 `Tribe.WorshipTargetId`, 로그 쪽은 `SimulationEvent`의 개입·해석·결정 필드다.

**왜 이렇게 했는가:**
- **플레이어를 `Tribe`로 만들지 않았다.** 플레이어는 부족을 조종하는 존재가 아니라 부족이 "섬기는 대상"이다. 그래서 플레이어는 별도 `GodManager`에 두고, 부족은 id(`WorshipTargetId`)로만 가리키게 했다. 다른 신이 생기더라도 같은 구조로 늘릴 수 있다.
- **믿음을 개인 값으로 뒀다.** 원칙은 "사회적 속성은 부족 레벨"이지만, 알아차림·시야·마음의 해상도가 전부 사람 단위로 판정되기 때문이다(`CLAUDE.md` 7번에 예외로 기록).
- **`Choice`를 `Decision`으로 이름을 바꿨다.** 같은 필드를 다른 의미로 계속 쓰면 연대기 코드가 v1과 v2 의미를 섞을 위험이 있다. 사용처가 `SimulationManager` 두 곳뿐이라 이름을 바꾸는 비용이 작았다.
- **곡물 모달은 지우지 않고 플래그로 껐다.** M1에서 숙고 방식으로 다시 만들 때 큐·문구·결과 반영 코드를 그대로 참고할 수 있다.
- **`MapInteractionMode`를 값 하나짜리 enum으로 남겼다.** 바로 다음 단계인 빙의에서 모드가 다시 생기므로, 지웠다가 다시 만드는 것보다 낫다고 판단했다.

**구현 방식 / 사용 기술:**
- 신력의 하루 획득량은 소수점이다(믿음/100 비례). 그래서 `TribeManager`의 권위 누적과 같은 방식으로, 소수점 누적기에 모았다가 1 이상이 되면 정수로 반영한다.
- 개입 비용은 `TrySpend`가 "모자라면 아무것도 깎지 않고 false"를 돌려주는 방식으로 막는다.

**막힌 점 / 해결:**
- **삭제 순서.** 스크립트를 먼저 지우면 씬에 Missing Script 컴포넌트가 남는다. 그래서 MCP `execute_code`로 씬 컴포넌트를 먼저 `DestroyImmediate`하고 씬을 저장한 뒤 파일을 지웠고, 이후 씬 전체 Missing Script 0개를 확인했다.
- **Edit 도구가 문자열 끝 공백을 잘랐다.** `old_string` 끝의 공백이 잘려서 "상태: "가 "상태:"가 되는 문제가 생겼다. Play로 정보 패널 텍스트를 직접 읽다가 발견해 고쳤다.

## 2026-10-19 — M0 신 PoC 루프 구현 (임시 저장, 토큰 부족으로 세션 중단)

**한 일:**
M0 진행 순서 4~10번을 한 번에 구현했다 — 가벼운 Utility 행동 점수, 동물 3종(사슴/늑대/새), 빙의, 감정의 꿈, 결과 기반 알아차림, 믿음 기반 3단계 안개, 첫 시련, 굶주림 시작 시나리오, 플레이어의 UI(GodUI). Play(MCP)로 "굶주림 → 사슴 빙의로 무리 유도 → 사냥 → 이상한 경험 → 첫 신도 → 시련 달성" 전체 루프가 도는 것을 확인했다. 상세 파일 목록은 `CLAUDE.md` 8번 마지막 항목.

**왜 이렇게 했는가:**
- 꿈은 명령이 아니라 행동 점수에 얹는 가중치다 — 용기의 꿈을 꿔도 사냥감이 없으면 사냥하지 않는다("플레이어는 기울일 뿐, 결정은 사람이 한다").
- 알아차림은 개입 횟수가 아니라 결과로만 쌓인다(원칙 13). 판단은 JobAssignmentSystem이 아니라 AwarenessSystem이 이벤트(`HuntSucceeded`/`ResourceHarvested`)를 받아서 한다 — 작업 AI와 해석을 분리.
- 안개는 Tilemap 대신 200x200 텍스처 한 장 — 4만 칸 갱신이 텍스처 SetPixels32 한 번으로 끝난다.
- 동물은 A* 없이 직선 이동 — 막히면 다음 판단에 다른 곳을 고른다(성능, 7번).

**막힌 점 / 해결:**
- Play 진입이 조용히 실패 → 원인은 컴파일 에러(`Duplicate 'Tooltip'`)였는데 MCP `read_console`에 안 나왔다. `Logs/Editor.log`에서 `error CS`로 찾음.
- Play 관찰로 밸런스 4건 수정: 채집 기준점(사람 위치 → 정착지, 안 그러면 사람들이 20칸까지 퍼짐), 사냥 점수 2→3.5(사슴이 눈앞에 있어도 나무 베기에 밀림), 꿈 지속 1→3일, 성소 시야 6→9. 에셋에 이미 저장된 값은 코드 기본값을 바꿔도 안 바뀌어서 SerializedObject로 에셋도 같이 고쳤다.

**배운 점:**
컴파일 후 새 코드가 안 보이거나 Play가 안 들어가면 `Logs/Editor.log`부터 본다. Bash 히어독 안의 한글은 깨질 수 있다 — 한글 편집은 Edit 도구나 스크래치 파일 스크립트로.

## 2026-10-20 — M0 임시 저장 후 마무리 (사슴 거리, 사냥 로그 개입 필드, 문서)

**한 일:**
- 사슴 무리 거리 16~22 → 19~25 (`M0ScenarioConfig` 코드 기본값 + `Assets/Config/M0ScenarioConfig.asset` 둘 다).
- `AwarenessSystem.HandleHuntSucceeded`: 사냥(`Hunt`) 이벤트 로그에 `Intervention`/`InterventionTargetId`를 기록 — 빙의로 이끈 사냥이면 `Possession`(잡힌 동물 id), 용기의 꿈을 꾼 사냥꾼이면 `Dream`(사냥꾼 id), 둘 다면 빙의 우선.
- `TechNotes.md` 2.8~2.11(행동 점수, 믿음 기반 시야, 빙의, 알아차림·시련), `UIControls.md` 4.5 "M0 임시 UI".

**왜 이렇게 했는가:**
- 사슴 거리: 2026-10-19 Play에서 플레이어의 개입 없이 3일차에 자연 사냥이 한 번 나왔다. 그러면 "플레이어가 이끌어야 사냥할 수 있다"는 M0 굶주림 구조가 약해진다. 사냥꾼 감지 반경(7) + 배회 반경(7)보다 확실히 멀게.
- 개입 필드: 지금까지는 "이끈 사냥"이 `StrangeExperience` 이벤트에만 남아 사냥 사건 자체에는 플레이어의 흔적이 없었다. 연대기(M4)는 사건 단위로 읽으므로 사건에 개입을 붙여야 "플레이어가 사슴을 보내 굶주림을 끝냈다"를 쓸 수 있다.

**막힌 점 / 해결:**
- 이번 세션은 Unity MCP가 연결되지 않아 Play 확인을 못 했다. 컴파일은 `dotnet build Assembly-CSharp.csproj`로 확인(오류 0) — Unity 없이 컴파일만 검증하는 대안.

## 2026-10-20 — Play(MCP) 재확인: 사냥 감지 기준점 수정 + 게임 초반 정착민 시야

**한 일:**
- Unity MCP가 다시 연결되어, 지난 세션에 Play 확인을 못 한 사슴 거리(19~25)와 사냥 로그 개입 필드를 Play로 확인했다.
- 사냥감 감지를 "사람 위치 기준 맨해튼 7칸"에서 "정착지 기준 직선 12칸"으로 바꿨다(`JobAssignmentSystem.TryAssignHuntJob`). 용기의 꿈 사냥 반경 보너스는 채집 보너스(6)와 분리해 `BehaviorConfig.courageHuntRadiusBonus`(10)로 새로 뒀다.
- 게임 초반(Day 20까지, 임시)에는 믿지 않는 정착민 주변도 2칸 보이도록 했다(`FogOfWar`, `GodConfig.earlyNonBelieverSightRadius`/`earlyNonBelieverSightLastDay`).

**왜 이렇게 했는가:**
- 사슴을 19~25칸으로 옮겨도 개입 없이 2분 30초 동안 Day 16·17에 자연 사냥이 2번 나왔다. 감지가 사람 위치 기준이라, 나무하러 정착지 8칸 박스 모서리(직선 ~11)까지 나간 사람이 거기서 7칸을 더 봐서 실질 도달 거리가 16~18칸이었다. 사슴 무리는 기준점 ±배회 4칸이라 겹쳤다. 거리만 더 늘리는 대신 2026-10-19 채집 기준점 수정과 같은 원리(기준점 = 정착지)로 고쳤다 — 그래야 "몇 칸까지 닿는가"가 숫자 하나로 정해진다.
- 정착민 시야: 사용자가 "정착민도 시야에 추가해야 할 것 같다"고 했다. M0 확정 사항 9번(믿지 않는 자 주변은 안 보임)·원칙 4와 충돌해서 선택지(초반만/모두 같은 시야/성소 확대)를 물었고, 사용자가 "안 믿어도 좁게, 믿으면 넓게"를 고른 뒤 다시 "게임 초반에만"으로 좁혔다. 초반의 끝은 "첫 신도"가 아니라 **정해진 날짜**로 사용자가 골랐다.

**구현 방식 / 사용 기술:**
- 사냥 감지: `(tile - origin).sqrMagnitude > r*r`로 걸러낸 뒤, 범위 안에서는 사냥꾼과 가장 가까운 동물을 쫓는다.
- 초반 시야: `FogOfWar`가 `SimulationClock.CurrentDay`를 읽어 믿지 않는 사람의 시야 반경을 초반에는 `EarlyNonBelieverSightRadius`, 이후 0으로 둔다.

**확인 (Play, MCP):**
- 수정 후 개입 없이 Day 32까지 사냥 0회, 사슴 8마리 모두 19.7~23.9칸에 생존.
- 빙의로 사슴 무리를 정착지 9칸 앞까지 옮긴 뒤 해제 → Day 3·4 사냥, `Hunt [Possession:동물id]` 기록 → 이상한 경험 → 첫 신도 → 시련 달성.
- 용기의 꿈 → Day 2 발동 → Day 4 사냥, `Hunt [Dream:사람id]` 기록, 이상한 경험 +40.
- 초반 시야: 성소 20칸 밖으로 옮긴 사람 기준 Day 5에는 2칸 보임/3칸 안 보임, Day 21로 바꾸면 "본 적 있음"으로 떨어짐.
- 빙의·무리 이동·꿈 보내기는 여전히 코드 호출로 재현했다 — 실제 마우스·키보드 입력은 사람이 확인해야 한다.

**배운 점:**
- "거리 X 안의 무엇을 찾는다"는 규칙은 기준점이 움직이면 실질 도달 거리가 (이동 범위 + X)로 커진다. 설계상 경계가 중요한 탐색(플레이어가 개입해야만 닿는 거리 등)은 고정 기준점에서 잰다.
- 관찰: 부족 식량이 굶주림 기준(인구×2) 미만인데도 배고픔은 0이었다 — 하루 소비량은 채워지고 있다는 뜻이다. 굶주림이 실제 압박이 되는지는 사람이 직접 플레이로 판단할 것.

## 2026-10-20 — 자원 UI를 화면 상단 띠로 이동

**한 일:** 신규 `UI/ResourceBarUI.cs`(화면 맨 위 전체 너비 띠: 신력·믿는 자·날·인구·창고 자원 5종). `SimulationHud`는 디버그 정보만 남기고, `GodUI`의 시련 패널·알림은 띠 높이만큼 내렸다.

**왜 이렇게 했는가:** 사용자 요청. 자원은 늘 봐야 하는 정보라 디버그 HUD와 섞이지 않게 분리했다. 띠 높이는 `ResourceBarUI.Height` 상수 하나로 두고 다른 패널이 그 값을 참조해 내려간다 — 높이를 바꿔도 겹치지 않는다.

**막힌 점 / 해결:** 패널 좌표를 Play에서 직접 읽어 보니 `SimulationHudPanel`이 문서상 "왼쪽 위"가 아니라 아래 가운데 anchor + 중앙 pivot이라, ContentSizeFitter로 커지면서 화면 아래로 반쯤 나가 개입 바 뒤에 깔려 있었다. 씬에서 왼쪽 위 anchor/pivot으로 고쳤다.

**배운 점:** UI 배치 확인은 스크린샷(Overlay를 못 잡음) 대신 `RectTransform.GetWorldCorners`로 화면 좌표를 읽으면 겹침·화면 밖 여부를 숫자로 확인할 수 있다.

## 2026-10-20 — 게임 초반 정착지 중심 넓은 시야

**한 일:** 게임 초반(Day 20까지, 임시)에는 플레이어 부족 정착지 중심 14칸(임시)이 보이도록 `FogOfWar`에 시야 근원을 하나 더 넣었다(`GodConfig.earlySettlementSightRadius`). 초반 기간 필드는 정착민 시야와 공유하도록 `earlyNonBelieverSightLastDay` → `earlyGameLastDay`로 이름을 바꿨다.

**왜 이렇게 했는가:** 사용자 결정 — 시작할 때는 정착지를 기준으로 넓게 본다. 반경 14는 채집(정착지 8칸 박스, 모서리 ~11)·굶주림 반경(12)을 덮고, 사슴 무리(19~25칸, 배회 ±4라 최소 15)보다는 좁다 — 사슴을 찾고 데려오는 건 여전히 빙의가 할 일로 남긴다.

**구현 방식 / 사용 기술:** 필드 이름 변경은 `[FormerlySerializedAs]`로 기존 저장값을 잇고, 에셋 YAML 키도 같이 고쳤다(에셋 저장값 함정 방지).

## 2026-10-20 — 시야 재정리: 정착지 기준 30칸 고정

**한 일:** 같은 날 넣은 "초반(Day 20까지) 믿지 않는 정착민 2칸"과 "초반 정착지 14칸"을 삭제하고, 플레이어 정착지 중심 30칸(임시, `GodConfig.settlementSightRadius`)이 시간과 상관없이 늘 보이게 했다. `FogOfWar`의 `SimulationClock` 참조도 지웠다.

**왜 이렇게 했는가:** 사용자 결정 — 시간에 따라 시야가 줄어드는 규칙과 개인별 시야를 없애고 정착지 기준 하나로 단순화. 날짜 기준으로 시야가 갑자기 줄면 플레이어가 이유를 알기 어렵다는 점도 정리됐다.

**영향(사람 Play로 확인할 것):** 30칸이면 시작부터 동물 12마리가 전부 시야 안이다(사슴 19~25칸). "새에 빙의해 사슴을 찾는다" 단계가 사라지고 사슴은 처음부터 보인다. 사냥 자체는 감지 반경(정착지 12칸)에 막혀 있어 여전히 빙의·꿈이 필요하다.

**구현 방식:** `[FormerlySerializedAs("earlySettlementSightRadius")]`로 이름을 바꾸고 에셋 키도 수정, 지운 필드는 에셋에서도 지웠다.

## 2026-10-20 — 꿈 효과 중인 사람 표시

**한 일:** `HumanViewManager`가 `ActiveDream`이 있는 사람 머리 위에 감정 색의 빛 방울(용기 금빛/두려움 보라/분노 빨강/평온 하늘)을 띄우고 천천히 깜빡이게 했다.

**왜 이렇게 했는가:** 사용자 요청 — 꿈이 지금 적용 중인지 화면에서 바로 보여야 한다(M0 위험 신호 "개입 후 결과가 눈에 안 보임"). 몸 색(틴트)은 이미 선택·믿는 자 표시에 쓰고 있어서, 겹치지 않게 머리 위 별도 표시로 했다. 꿈을 보낸 밤(`PendingDream`)은 아직 효과가 없으니 표시하지 않는다.

**막힌 점 / 해결:** 처음 12px 테두리 없는 빛은 스크린샷에서 풀밭의 노란 식량 아이콘에 묻혔다. 16px로 키우고 어두운 테두리를 넣었다 — 틴트는 곱셈이라 어두운 테두리는 어떤 감정 색에서도 어둡게 남는다.

**배운 점:** MCP `manage_camera screenshot`을 카메라 지정 없이 쓰면 Overlay UI까지 찍힌다(이전 기록의 "스크린샷이 Overlay UI를 못 잡는다"는 카메라를 지정했을 때의 이야기).

## 2026-10-20 — 왼쪽 아래 미니맵

**한 일:** 신규 `UI/MinimapUI.cs` — 지형·안개·정착지·보이는 사람/동물·카메라 범위를 그리는 미니맵, 클릭/드래그로 카메라 이동. 씬 `Canvas/Minimap`에 연결.

**왜 이렇게 했는가:** 사용자 요청. 안개(FogOfWar)와 같은 "맵 크기 텍스처 한 장" 방식을 재사용했다 — 타일 4만 칸을 UI 오브젝트로 만들지 않는다. 미니맵도 안개 규칙을 그대로 따라, 안개 밖의 사람·동물은 점으로도 나오지 않는다(원칙 4 "믿는 자를 통해서만 본다"). 클릭은 카메라만 옮기므로 원칙 3(사람에게 직접 명령 금지)과 무관하다.

**확인:** MCP 스크린샷(`Captures/`)으로 왼쪽 아래 배치 확인(처음 오른쪽 아래 → 사용자 요청으로 왼쪽, 원래 그 자리의 유닛 정보 패널은 미니맵 위로 올림), `OnPointerDown`에 미니맵 (25%, 75%) 지점을 넣어 카메라가 (50, 150)으로 가는 것 확인.

## 2026-10-21 — 설계 변경: 컨셉 v2 2·3차 개정 반영 (문서만)

**한 일**
- 사용자가 다시 수정한 컨셉 문서(2차 개정 "믿음·지도자", 3차 개정 "인물·체제·국가 이후")로 `Docs/Design/GameConcept.md` 본문을 교체(원문 그대로, 상단 Claude Code 주석만 갱신 — 1차 → 2·3차 용어 대응표 포함).
- `CLAUDE.md` 2·3·4·5·6·7·9·10·13번을 새 기준으로 고침: 2~5번은 새로 썼고(필수 1~28 번호는 유지, **29 "인물의 출현" 추가**), 3번에 **원칙 5 "플레이어는 인물도 믿음 내용도 직접 정하지 않는다"** 신설, 5번 "신앙" 섹션을 **"공통된 믿음"**으로 대체하고 **"지도자와 특수 유닛"** 섹션 신설, 9번 자르는 순서에서 지도자 제외, 10번 4항에 믿음 내용 연결 질문 추가.
- `StateTransitionPlan.md`/`CivilizationVision.md`/`UIControls.md`: 상단에 2·3차 개정 대응표, 본문 해당 위치에 `▶ v2.3:` 주석(원문 본문은 그대로).
- `Progress.md`: 범례에 `▶ v2.3`, M0 체크리스트를 실제 상태에 맞게 정리(2026-10-19에 Play(MCP)로 확인된 항목이 `[ ]`로 남아 있었음)하고 재작업 항목 표시, M1에 가호·인물 섹션, M2~M4에 가문·신분·천명재이·체제 지도·세속화, 진행 순서 12번(M0 v2.3 재작업), 결정 필요 항목 추가.
- `TechNotes.md` 1.1 개발 철학 갱신(원칙이 바뀌었으므로), 2.7·2.9·2.11에 "아직 코드 미반영" 주석, 3장에 새 기록 주제.

**왜 이렇게 했는가**
- 1차 개정은 "플레이어를 믿는 자에게서 신력이 나온다"였고 2차 개정은 "믿음은 문명의 것이고 플레이어는 그것을 빌려 쓴다"로 바뀌었다. 이 차이는 이름 바꾸기가 아니다 — 자원이 늘어나는 경로(믿는 자 수 → 맞아떨어진 경험·함께 넘긴 위기), 개입 비용(성향 반대 가중치 → 믿음 내용 태그 일치), M0의 종료 조건(첫 신도 → 첫 믿음 내용)이 전부 바뀐다. 그래서 M0 루프가 이미 구현돼 있어도 **검증 질문 자체가 바뀌었다**고 판단해, Progress에 "재작업 먼저, 그다음 사람 Play 검증"을 추천 순서로 적었다(결정은 사용자 몫으로 남김).
- 다른 문서들은 원문을 지우지 않고 주석으로만 고쳤다. 1차 개정 때와 같은 방식 — 나중에 "왜 이 결정을 했나"를 거슬러 올라갈 수 있게. 1차(`▶ v2`)와 2·3차(`▶ v2.3`) 주석을 구분해 어느 개정 때 생긴 차이인지 보이게 했다.
- 사용자 결정과 원문이 충돌하는 곳은 하나(M0 빙의 동물 1종 vs 2~3종)였다. 원문 개정이 이 결정을 뒤집으려는 의도인지 알 수 없고, 이미 구현돼 있어서 사용자 결정을 유지하고 양쪽 문서에 명시했다.
- `Tribe.WorshipTargetId`는 삭제하지 않았다. 개정 컨셉의 Tribe 정보 목록에서 빠졌지만 "다른 신의 실제 AI 개입은 구조만 열어둠"이 여전히 제외 항목에 있어, 지울지 말지는 사용자 결정으로 남겼다.
- 인물의 출현을 M1 순서 어디에 둘지는 원문 권장 순서에 없어 Claude가 정했다(질병·계승 뒤, 정복·분열 앞 — 위기 사건이 행적의 무대라서). Progress에 그 근거를 적어 둠.

**배운 점**
- 컨셉 개정을 반영할 때 Progress 체크리스트의 기존 상태도 같이 확인할 것 — 이번에 M0 항목 9개가 "진행 순서"에는 완료로, 체크리스트에는 미착수로 서로 어긋나 있었다(2026-10-19 임시 저장 세션에서 체크리스트 갱신이 빠짐).

## 2026-10-21 — 지도자 선정: 집단 내 신뢰도 + 숨은 재능

**한 일**
- `Society/LeadershipSystem.cs`, `Society/TrustConfig.cs`(+`Assets/Config/TrustConfig.asset`), `Unit/HumanTalent.cs` 신규. `Human.Trust/Talent/TalentGrade/TalentAssigned`, `Tribe.LeaderId`, `JobAssignmentSystem.HuntFailed`, `SimulationEventType.Deed/LeaderChosen/LeaderReplaced` 추가. `AwarenessSystem.ClassifyHunt`를 공용으로 뽑음. UI 3곳(정보 패널·HUD·배너).
- `SocietySystem`에 연결, Play(MCP)로 선정·상승·교체·사망 계승을 확인.

**왜 이렇게 했는가**
- 사용자 요구는 "특정 재능 또는 플레이어의 개입으로도 지도자가 정해지되, 내부 신뢰도가 높은 순". 그런데 개정 컨셉의 원칙 16("인물은 플레이어가 만들지 않는다")과 CLAUDE.md 3번 원칙 5("플레이어가 임명하는 경로를 만들지 않는다")가 있어, **플레이어의 개입은 신뢰를 직접 올리지 않고 개입이 만든 결과(사냥 성공)에만 보너스가 붙게** 했다. 빙의로 무리를 이끌어 아라에게 사냥을 시키면 사람들은 "짐승이 그를 이끌었다"며 아라를 더 믿는다 — 플레이어가 고르는 게 아니라 사람들이 고른다. 대신 무리하게 보낸 사냥이 실패하면 신뢰가 깎이는 위험도 둔다.
- 재능은 컨셉 7.9(M1 범위)지만 "특정 재능으로 선정"에 필요해 최소한만 당겨왔다 — 종류 8개는 데이터로 두고 효과는 지도력·언변·사냥 셋만. 나머지 효과는 해당 시스템이 생길 때.
- 신뢰가 오를 때마다 바로 지도자를 바꾸면 하루하루 지도자가 출렁인다. 그래서 "차이 10 이상 × 5일 연속"이라는 여유를 두고, 이 자동 교체는 ⚠ 임시로 표시했다 — M1의 계승 사건·숙고(4.4, 7.7)로 바꿀 자리다.
- 지도자는 부족이 굶주리는 날마다 신뢰를 잃는다(결과에 책임). M0는 굶주림으로 시작하므로, 플레이어가 돕는 사냥꾼이 굶주림 속에서 지도자 자리에 오르는 이야기가 자연스럽게 생길 수 있다.
- 지도자 자리는 부족당 하나라 `Human`의 역할 값이 아니라 `Tribe.LeaderId`에 뒀다. 여러 명일 수 있는 역할(해석자 등)은 그때 `Human` 쪽에.
- 신뢰는 float — 하루 0.2씩 감소 같은 작은 값을 누적기 없이 다루려고. 표시는 반올림.

**구현 방식 / 사용 기술**
- 기존 C# 이벤트(`HuntSucceeded`/`ResourceHarvested` + 신설 `HuntFailed`)와 `SimulationClock.DayAdvanced`를 구독하는 시스템 하나. 재능 배정은 `System.Random(TalentSeed)`로 결정론적.
- "굶주릴 때의 공"은 이벤트 시점에 식량이 이미 창고에 들어가 있어서, 방금 들어온 양을 빼고 판정한다(`IsStarving(tribe, justAdded)`).

**막힌 점 / 해결**
- 첫 기록 문장 조사가 "Blue Forest가 첫 지도자다"로 잘못 나왔다 — 문장 구조를 "다온은 Blue Forest의 첫 지도자다"로 고침.
- 발견만 하고 고치지 않음(범위 밖): `AwarenessSystem.HandleResourceHarvested`의 굶주림 판정은 수확한 식량이 이미 들어간 뒤의 창고를 본다 — 마지막 수확이 굶주림 기준을 넘기면 "굶주린 사람들을 위해 먹을 것을 찾았다"가 안 붙을 수 있다.

## 2026-10-21 — 지도자 효과 + M0 v2.3 재작업: 신력 → 믿음(문명의 자원), 믿음 내용, 첫 믿음

**한 일**
- 지도자 효과: 항상 시야의 근원(`FogOfWar`, `GodConfig.leaderSightRadius`), 꿈 효과 x1.5(`BehaviorConfig.leaderDreamMultiplier`, `TribeManager.GetDreamStrength`).
- 믿음 재작업: `Tribe.BeliefPool`/`BeliefContents`, `BeliefTag`·`BeliefContentDefinition`·`BeliefContent`·`BeliefConfig`·`BeliefSystem` 신규, `GodManager`를 "빌려 쓰는 창구"로 다시 씀, `AwarenessSystem.ExperienceGained`, `TrialSystem` 판정을 믿음 탄생으로, 개입 비용·효과에 태그 보정(`DreamSystem`/`PossessionSystem`/`TribeManager`), UI(띠·개입 바·공통된 믿음 창·배너·정보 패널). 믿음 내용 에셋 3개.

**왜 이렇게 했는가**
- **믿음 풀을 `GodManager`가 아니라 `Tribe`에 뒀다.** 개정 컨셉의 핵심이 "믿음은 문명의 것이고 플레이어는 빌려 쓴다"(원칙 13)라서, 플레이어 쪽에 숫자를 두면 이름만 바꾼 신력이 된다. 부족에 두면 타 부족도 같은 구조로 믿음을 갖고(원칙 2), 분열 때 떠나는 쪽이 믿음 일부를 가져가는 것(7.8)도 부족 간 이동으로 표현할 수 있다.
- **"믿는 자 수 x 깊이" 획득을 지웠다.** 개정 4.6의 증가 목록에 그런 항목이 없다. 대신 믿음 내용이 있으면 그 자체가 매일 힘이 되고(전승), 같은 일이 다시 일어나면(확인) 크게 오른다 — "맞게 쓰면 쓴 것보다 많이 돌아온다". 초반 막힘을 막는 "땅의 기운 1/일"은 원문에 없지만 그대로 남기고 ⚠ 표시했다.
- **믿음 내용의 탄생을 알아차림의 결과로 붙였다.** 2026-10-19 결정 "결과 기반 알아차림"은 그대로 살리고, 임계값의 결과만 "첫 신도" → "첫 믿음 내용"으로 바꿨다. 무엇이 생길지는 지금 개입 종류가 1:1로 정한다 — 해석 테이블(M1)이 생기면 해석자·문화·상황 가중치로 바뀔 자리.
- **플레이어 없이 생기는 믿음을 하나 넣었다**("함께 견디면 굶주림도 지나간다"). 컨셉 6.3 "플레이어가 없어도 믿음 내용은 생긴다"를 M0에서 보여주려고. 대신 첫 시련은 플레이어의 개입에서 생긴 믿음만 센다 — 굶주림이 저절로 풀려 시련이 끝나면 M0 검증 질문("내가 이끈 일이 믿음이 되는 순간")이 무너진다.
- **사슴 믿음의 태그에서 "동물"을 뺐다.** 처음엔 동물·사슴·사냥이었는데 Play로 보니 늑대 빙의까지 싸졌다. 컨셉 4.2 표("흰 사슴을 믿는 부족 앞에 검은 늑대 = 비쌈")와 반대라 사슴·사냥만 남겼다.
- 효과 배율은 강도에 비례해 1에서 목표값으로 보간한다 — 막 생긴 믿음(강도 40)은 조금, 여러 번 확인된 믿음은 많이 싸진다. "믿음의 언어로 말할수록 강해진다"가 숫자로 보이게.

**구현 방식 / 사용 기술**
- [Flags] enum 태그 교집합으로 일치 판정(`BeliefContentDefinition.Matches`), 부족의 비용 배율 = 맞는 믿음 중 최솟값, 효과 = 최댓값.
- C# 이벤트 체인: `JobAssignmentSystem.HuntSucceeded` → `AwarenessSystem`(이상한 경험) → `ExperienceGained` → `BeliefSystem`(탄생/확인) → `BeliefBorn` → `TrialSystem`·`GodUI`. 확인은 하루 한 번(한 사냥의 목격자 여럿을 한 번으로).
- `GodConfig` 필드 이름 변경은 `[FormerlySerializedAs]` + 에셋 SetDirty/SaveAssets로 새 키를 써서 "에셋 저장값 함정"을 막았다.

**막힌 점 / 해결**
- MCP `manage_scriptable_object`로 [Flags] enum 값 6을 넣었더니 "6번째 항목"(조상 = 32)으로 들어갔다. `SerializedProperty.intValue`로 다시 넣어 해결.
- Bash 히어독 안 Python 문자열의 `\n` 이스케이프가 꼬여 치환이 실패 — 스크래치 파일에 raw string(`r'''…'''`)으로 써서 실행.

**배운 점**
- Flags enum을 MCP로 설정할 때는 enum 경로를 쓰지 말고 정수로(`intValue`).
- 컨셉 표에 나온 구체적인 대비("흰 사슴 vs 검은 늑대")는 Play 검증 항목으로 바로 쓸 수 있다 — 이번에 그 대비 하나로 태그 설계 실수를 잡았다.

## 2026-10-21 — 빙의 사냥을 "플레이어가 이끈다"로: 징조 따라가기 + 시각 표시

**한 일**
- 플레이어가 빙의한 짐승(과 빙의가 끝난 지 20초 안 된 짐승)은 사냥 대상에서 뺐다. 새 작업 `JobType.FollowSign` — 그 짐승이 5칸 안에 오면 사람이 알아채고, 자기 점수로 따라갈지 정한다. 따라가다 주변 7칸 안의 다른 사냥감을 보면 사냥에 나선다(플레이어가 이끈 사냥).
- 뷰 `Unit/HuntSignViewManager.cs`: 발밑 금빛 고리, 따라감(금빛 "!" + 흐르는 금빛 점선)·사냥(붉은 창끝 + 붉은 점선), 떠오르는 말. `GodUI` 상태 줄 "따르는 사람 N명"과 빙의마다 한 번씩 배너.

**왜 이렇게 했는가**
- 사용자 피드백 두 가지: "부딪히니 갑자기 사냥을 깨달은 느낌"(인과가 안 보임), "플레이어가 조종하는 사슴을 사냥하는 건 플레이어가 이끄는 느낌이 아님"(의미가 틀림). 코드를 보니 빙의 중인 짐승이 그냥 사냥감 목록에 있었다 — 가장 가까운 사냥감이 바로 플레이어가 빙의한 짐승이었다.
- 컨셉 4.3의 빙의 용도는 "사냥꾼을 사냥감 무리로 이끌기"이고, 2장 예시도 "흰 사슴이 되어 굶주린 사냥꾼들을 골짜기로 이끌었다"다. 그래서 플레이어가 빙의한 짐승은 사냥감이 아니라 **길잡이**로 바꿨다.
- 따라가는 것도 명령이 아니어야 한다(원칙 11). 그래서 사람마다 기존 Utility 점수로 판단하게 했다 — 배고프면(먹을 것을 구하는 일로 쳐서 굶주림 보너스) "저 짐승이 먹을 것으로 이끈다"고 읽고, 용기의 꿈이면 더 따라가고, 두려움의 꿈이면 피한다. 부족이 "사슴이 굶주린 사람을 이끈다"를 믿으면 배율이 붙는다 — 믿음 내용이 행동 가중치로 작동하는 첫 사례.
- 빙의가 끝나자마자 그 짐승이 잡혀 "결국 빙의했던 사슴을 잡았다"로 보이는 것을 Play로 확인해서, 빙의가 끝난 뒤에도 20초는 해치지 않게 했다.
- 시각 표시는 "알아챔 → 따라감 → 발견 → 사냥 → 결과"의 각 단계마다 하나씩 붙였다. 피드백의 핵심이 "갑자기"였기 때문에, 중간 단계가 화면에 보이는 것이 목표다. 점선이 짐승 쪽으로 흘러가게 해 방향("이끌린다")도 보이게 했다.

**구현 방식 / 사용 기술**
- 작업 하나 추가(`FollowSign`)로 기존 Utility 정렬에 끼워 넣었다. 하던 일을 끊는 판단(`TryInterruptForSign`)은 쿨다운(4초)을 둬 매 틱 흔들리지 않게 했고, 끊을 때 자원 칸 예약도 풀었다(안 풀면 그 칸이 영영 예약된 채 남는다).
- 플레이어가 이끈 사냥 판정은 사람 쪽 기억(`LastFollowedSignTime`)과 기존 무리 기억(`WasHerdPossessedWithin`) 둘 다 본다.
- 뷰: `LineRenderer`(4x1 점선 텍스처, Tile 모드, 텍스처 오프셋으로 흐름), 코드 생성 스프라이트(고리·"!"·창끝), `TextMesh`(UI와 같은 LegacyRuntime 폰트로 한글 출력, 그림자용 두 번째 TextMesh). 재질은 URP 2D `Sprite-Unlit-Default`, 없으면 `Sprites/Default`.

**막힌 점 / 해결**
- 첫 Play에서 아무도 따라가지 않았다 — 따라가기 2.5점(굶주릴 때 4.5)이 굶주린 채집 5점에 밀렸다. 3.5로 올렸다.
- 첫 스크린샷에서 같은 칸 두 사람의 말이 겹쳤다 — 같은 자리에 떠 있는 말이 있으면 위로 쌓고, 글자를 줄이고 그림자를 깔았다.
- UI까지 찍는 스크린샷이 화면 전체가 희뿌옇게 나와 전체 화면 UI를 의심했지만, 화면을 덮는 Graphic은 없었다 — 캡처 방식의 특성(카메라만 찍은 스크린샷은 선명).

**배운 점**
- "느낌이 이상하다"는 피드백은 먼저 데이터 흐름(누가 무엇을 대상으로 고르는가)을 보면 원인이 바로 나오는 경우가 많다 — 이번엔 사냥감 필터에 조건 하나가 빠진 것이었다.

## 2026-10-21 — 길잡이를 사슴 → 새로

**한 일**
- 사람이 따라가는 징조를 새로 한정했다(`AnimalSpecies.LeadsPeople`, 새만 켬). 사슴에 깃들면 무리만 뒤따른다.
- 믿음 내용이 이끈 짐승에 따라 갈리게 했다 — `BeliefTag.Bird`, `AwarenessSystem.ExperienceGained`에 개입 태그 추가, `BeliefConfig.FindByOrigin(계기, 태그)`. 새 믿음 "새가 사냥감 있는 곳을 알려준다", 사슴 무리 믿음 문장은 "굶주릴 때 사슴이 찾아온다"로.

**왜 이렇게 했는가**
- 사용자 요청. 사슴이 사슴 무리로 이끄는 건 "같은 무리가 동료를 사냥감으로 내주는" 모양이라 어색했고, 새는 시야가 넓고 날 수 있어서 "높이서 사냥감을 보고 알려주는" 징조로 자연스럽다. 이제 빙의 동물 세 종의 역할이 나뉜다 — 새 = 사람을 이끄는 길잡이, 사슴 = 무리를 움직이는 사냥감, 늑대 = 빠른 이동·넓은 시야.
- 믿음을 태그로 고르게 한 것은 컨셉 4.5 "같은 개입이라도 무엇이 생길지는 해석에 달려 있다"의 작은 첫걸음이다. 같은 "빙의로 이끈 사냥"이라도 무엇이 이끌었는지가 사람들이 믿게 될 문장을 바꾼다. 해석 테이블(M1)은 여기에 해석자·문화 가중치를 더하면 된다.
- 종을 판정하는 기준을 모양(Shape) 대신 `LeadsPeople` 칸으로 둔 것은, 길잡이 종이 바뀌거나 늘 때 코드를 안 고치게 하려고(에셋에서 체크만).

**막힌 점 / 해결**
- 시험 중 사슴 무리를 순간이동시켰더니 무리가 원래 무리 중심으로 걸어 돌아갔다 — 대신 앞서 빙의했다 풀린 사슴(20초가 지나 다시 사냥감)이 새가 이끈 곳에 있어 그것으로 확인했다. 실제 플레이에서는 새를 무리 쪽으로 몰고 가는 것이므로 문제 없음.

## 2026-10-27 — 0단계: 기존 프로토타입 점검 (읽기 전용)
**한 일:**
구현 계획 0단계 체크리스트 ①~④를 코드와 `SampleScene.unity` 검색으로 점검했다. 코드는 고치지 않았다. UnityMCP 연결이 실패해 실행은 하지 않았다 — "작동 가능"은 코드 경로 기준이고, Play 확인 여부는 `CLAUDE.md` 8번의 과거 기록(대부분 MCP 코드 호출, 사람 입력은 미확인)을 따른다.

**구현 방식 / 사용 기술:**
- 씬 연결: 각 `.cs.meta`의 GUID를 씬의 `MonoBehaviour`(`!u!114`) 블록 `m_Script` GUID와 대조하고, `m_GameObject` fileID로 오브젝트 이름을 찾는 파이썬 스크립트. 씬의 알 수 없는 GUID 6개는 Unity 기본 컴포넌트(URP 카메라 데이터, EventSystem, Image, CanvasScaler 등).
- 의존 관계: 각 MonoBehaviour 소스에서 다른 MonoBehaviour 클래스 이름이 나오는지 검색(주석 제외).

**① 스크립트 판정** (89개, MonoBehaviour 47개 — 씬 미연결은 `FederationManager`뿐)
| 판정 | 스크립트 |
|---|---|
| 재사용 | Core(`SimulationEvent`/`Log`/`Type`/`Ids`/`BeliefTag`/`DivineInterventionType`/`KoreanText`), `JobManager`·`Job`·`JobStatus`·`BehaviorConfig`, `GodManager`, `GodConfig`, `PossessionSystem`, `DreamSystem`, `Animal`/`AnimalManager`/`AnimalViewManager`/`AnimalSpeciesConfig`, `HumanManager`, `HumanMovementSystem`, `HumanNames`, `HumanState`, `DreamEmotion`, `AStarPathfinder`, `WorldGenerator`, `TileData`/`TileType`, `WildFoodRegenSystem`/`WildFoodConfig`, `ResourceOverlayManager`, `CameraController`, `UnitSelector`, `MapInteractionMode`/`Controller`, `Settlement`/`SettlementManager`/`SettlementViewManager`, `HuntSignViewManager`, `ResourceBarUI`, `MinimapUI`, `UnitInfoUI`, `UITheme` |
| 수정 | `SimulationClock`(속도 조절), `SimulationManager`(Federation 참조 제거, 전멸 판정), `Tribe`/`TribeManager`(사망 시 인구), `Human`(피로), `JobAssignmentSystem`(휴식), `WorkPriorityManager`(이름은 우선순위지만 실제 역할은 Utility 기본 점수 표), `M0ScenarioSetup`(시간 제한 위기 시나리오), `HumanViewManager`(머리 위 작업 텍스트), `GodUI`(위기 시계), `SimulationHud`("연맹 수") |
| 1단계 동안 켤지 결정 | `BeliefSystem`/`BeliefConfig`/`BeliefContent`/`BeliefContentDefinition`(믿음 자원은 1단계, 내용은 2단계), `AwarenessSystem`(첫 믿음 = 2단계), `TrialSystem`(기한 표시 구조는 위기 시계에 재사용 가능), `FogOfWar`(2단계 이후 선택), `LeadershipSystem`/`TrustConfig`/`HumanTalent`(4단계 앞당김) |
| 보관 | `BuildingManager`/`Building`/`BuildingType`/`BuildingMaterial`/`BuildingMaterialCatalog`/`BuildingViewManager`, `FarmProductionSystem`/`FarmingConfig`, `FoodDecaySystem`/`FoodDecayConfig`, `ToolProgressionSystem`/`Config`/`ToolTier`, `TraitsAuthorityConfig`, `EventQueueManager`/`EventModalUI`/`PendingEvent`(선택지 클릭형 — 2단계 숙고에서 재작업), `Federation`/`FederationManager`, `TribeRelationState`, `M0ScenarioConfig`(시나리오 교체 시 함께), `SimulationEventLogConfig`는 재사용 |

**② 기능 상태**
| 기능 | 상태 | 근거 |
|---|---|---|
| 맵 생성 200×200 | 작동 가능 | `WorldGenerator` — 코드 기본값 100×100, 씬 저장값 200×200(seed 12345) |
| 시간·Tick·속도 | 일부 | `SimulationClock`(하루 기본 5초), `JobAssignmentSystem.tickInterval` 0.5초. 배속·일시정지 입력 없음, `SetRunning(false)`는 날짜만 멈춤 |
| 이동·경로 | 작동 가능 | `HumanMovementSystem` + `AStarPathfinder` |
| 자율 작업 AI | 작동 가능 | `JobAssignmentSystem.TryAssignJob` — 기본 점수(`WorkPriorityManager`) + 굶주림·꿈·징조 가중치 |
| 채집·운반·창고 | 일부 | `HarvestJob`이 즉시 부족 창고 적립, `JobType.Haul` 미사용, 창고 건물 생성 경로 없음 |
| 식량 소비·굶주림·휴식 | 일부 | `TribeManager.TickTribeNeeds`/`ApplyHunger`, `Human.TickNeeds`. 휴식 없음 |
| 정착지·건물 | 일부 | 정착지 자동 건립(`SimulationManager.TryFoundSettlements` → `SettlementManager.CanFoundSettlement`), 건물은 `TryPlaceBuilding` 호출처 없음 |
| Tribe 구조 | 작동 가능 | 단, `Population` 사망 미반영 |
| 저장·불러오기 | 미구현 | 관련 코드 없음 |
| 플레이어의 개입 | 작동 가능 | 빙의 3종(`PossessionSystem`), 감정의 꿈 4종(`DreamSystem`), 믿음 비용·태그 보정(`GodManager.GetCost`) |
| UI | 일부 | `UnitInfoUI`(선택 1명), `ResourceBarUI`, `MinimapUI`, `GodUI`, `SimulationHud`. 모든 유닛 작업 텍스트·위기 시계 없음 |

**③ 아키텍처 절대 조건**
- 200×200 좌표: 지킴(씬 값).
- `Tribe` 단일 클래스 + `IsPlayerControlled`: 지킴. 플레이어 판정은 `SimulationManager.EnsurePlayerTribe`가 처음 만든 부족 — 5단계(타 부족) 전에 재검토.
- Tribe의 Settlement 소유: 지킴(`TribeManager.CreateTribe` → `AttachSettlement`). `Tribe.SettlementId`가 정착지 하나만 담는다 — 6단계(복수 정착지) 전에 바꿔야 한다.
- Federation 휴면: **위반** — `SimulationManager`가 `FederationManager`를 `FindAnyObjectByType`로 찾고 `Federations` 속성으로 노출, `SimulationHud`가 `simulationManager.Federations.Count`를 "연맹 수"로 표시. 씬에 없어서 항상 0이다.

**④ 의존 관계 (핵심)**
- `WorldGenerator`(의존 없음) ← `HumanManager` ← `TribeManager` ← `GodManager` → `BeliefSystem`
- `SimulationClock`(의존 없음) — `DayAdvanced`를 9개 시스템이 각자 구독(`SimulationManager`, `DreamSystem`, `TrialSystem`, `BeliefSystem`, `FarmProductionSystem`, `FoodDecaySystem`, `LeadershipSystem`, `ToolProgressionSystem`, `WildFoodRegenSystem`). 하루 처리 순서는 컴포넌트 활성화 순서에 따른다.
- `SimulationManager` → 시작 흐름(월드 → 사람 → 플레이어 부족 → 믿음 초기화 → 지도자 → 정착지) + 하루마다 `TickTribeNeeds`·정착지 시도
- `JobAssignmentSystem` → `JobManager`, `WorkPriorityManager`, `AnimalManager`, `HumanManager`, `TribeManager`, `BuildingManager`, `ResourceOverlayManager`, `WorldGenerator`. `AwarenessSystem`·`LeadershipSystem`·`GodUI`·`HuntSignViewManager`가 이 시스템의 이벤트를 받는다.
- UI(`GodUI` 등)는 안쪽 시스템을 읽기만 한다 — UI를 바꿔도 시뮬레이션에 영향 없음.
- 시스템을 끌 때 연쇄 영향이 있는 곳: `JobAssignmentSystem`의 이벤트(Awareness·Leadership 구독), `BeliefSystem`(`GodManager`가 개입 비용을 여기서 가져옴).

**막힌 점 / 해결 (발견한 문제 — 1단계 전에 고칠 것):**
1. 건물 생성 경로 없음 — 2026-10-19 배치 UI(`BuildingPlacementController`/`BuildMenuUI`)를 지운 뒤 `BuildingManager.TryPlaceBuilding`을 부르는 곳이 없다. 밭 생산, 청동기 조건(작업장), 창고 부패 감소가 실제 플레이에서 걸리지 않는다.
2. `Tribe.Population`은 `TribeManager.AssignHumanToTribe`에서만 늘고 사망 시 줄지 않는다. `TickTribeNeeds`의 `foodNeed = tribe.Population`이라 죽은 사람 몫까지 식량이 빠진다.
3. 굶주림 피해가 배고픔 100일 때 체력 −1/일뿐(`Human.TickNeeds`) — 사망까지 약 100일(하루 5초 기준 8분 이상). 1단계 "개입하지 않으면 위험해진다"가 화면에 드러나기 어렵다.
4. 일시정지가 날짜에만 걸린다 — 각 시스템이 `Time.deltaTime`/`Time.time`을 따로 쓰고, 이벤트 큐의 `SimulationClock.SetRunning(false)`는 날짜 계산만 멈춘다. 배속도 없다. 1단계 속도 조절을 넣을 때 함께 정리해야 한다(전역 `Time.timeScale`이 가장 단순하지만 UI 애니메이션까지 멈추므로 확인 필요).
5. Federation 휴면 위반 — 위 ③.

**배운 점:**
- 기능을 지울 때(배치 UI) 그 기능이 유일한 호출 경로였던 시스템(`BuildingManager`)과, 그 시스템에 기대던 다른 시스템(밭·도구·부패)까지 함께 "사실상 꺼짐"으로 기록해야 한다. 이번에는 8번에 "자율 건설 AI 전까지 새 건물이 안 생김"만 남아 있어서 밭·도구·창고 효과까지 멈춘 것이 드러나지 않았다.

## 2026-10-30 — 두 PC 작업 병합, 노트북 문서와 어긋난 구현 4건 수정

**한 일**
- 노트북에서 10-27에 한 문서 작업(기획서 v3, 구현 계획 0~6단계, 0단계 점검)이 커밋되지 않은 채 GitHub Desktop stash로만 남아 있었고, 데스크탑은 그것을 모른 채 10-28에 옛 계획(M0~M4) 기준으로 M1 1~11단계 + 기록창·맵 연출을 구현했다. stash를 `backup/laptop-docs-stash` 브랜치로 남기고, 문서 7개를 노트북 버전으로 맞춰 커밋했다(`685830d`).
- 10-28 코드를 노트북 문서와 비교해, "아직 안 만든 것"이 아니라 **문서와 어긋나는 것** 4가지를 고쳤다:
  1. 믿음 내용 계보 — `BeliefContent.Id`·`ParentId`. 흡수·분열로 옮겨 가는 믿음이 원래 믿음을 부모로 남긴다.
  2. 정복 힘의 `WarBelief` 배율 삭제.
  3. 묶는 힘 = (친족으로 묶이는 수 + 공통된 믿음 / 1인당 필요량) / 인구. 믿음 자원(`BeliefPool`)을 쓰지 않는다.
  4. 지도자 자동 교체 → 도전 사건(숙고). 성공·실패에 따라 씨족 불만·신뢰가 변한다.

**왜 이렇게 했는가**
- 계보는 3번 원칙 6에서 "나중에 소급할 수 없다"고 한 항목이라, 믿음 내용이 30개로 늘어난 지금 가장 먼저 고쳐야 했다. 부모를 채우는 곳은 "다른 믿음에서 이어진" 경우(흡수·분열)뿐이다 — 사건에서 처음 생긴 믿음까지 억지로 부모를 붙이지 않았다. 변형(메아리)이 생기면 그 지점에서도 채운다.
- 정복: v3 원칙 6 "믿음은 군사력을 대신하지 않는다". 믿음은 이미 숙고 점수(LeanBias·태그)로 "쳐들어갈지"를 바꾸고 있어서, 힘 배율만 지우면 "믿음은 무엇을 우선하는지를 바꾼다"가 그대로 남는다.
- 묶는 힘: 보관 문서 6.3/7.8은 "인구에 비해 공통된 믿음이 모자라면 분열"이고, v3 4.2는 "믿음(자원)은 3층에만". 둘을 같이 지키려고 크기 대신 **내용**(강도 × 공유 깊이)으로 셌다.
- 도전 사건은 기존 계승 숙고(`SuccessionSystem`)와 구조가 같아 그 파일에 두고 판정 방식(힘·나이·징조·신뢰 믿음)을 공유했다. 지도자가 당사자라 "지도자 권위로 강행" 판정은 빼고(`TiltDecidesDirectly`), 대신 권위만큼 자리를 지키는 점수를 줬다.

**구현 방식 / 사용 기술**
- `LeadershipSystem.ChallengeHandler`(`Func<Tribe, Human, Human, bool>`) — 기존 `SuccessionHandler`와 같은 방식. 처리자가 없으면 예전처럼 바로 교체한다(시스템 하나를 꺼도 게임이 멈추지 않게).
- 같은 도전이 겹치지 않게 `DeliberationSystem.HasTopic(tribe, "challenge")`로 막는다.
- 검증: MCP `execute_code`로 private 메서드(`Absorb`, `Release`, `UpdateChallenge`, `Resolve`, `Conquer`)를 리플렉션으로 불러 경로별로 확인, 도전 성공은 실제 시간 흐름에서 자연 해결까지 확인.

**막힌 점 / 해결**
- 묶는 힘을 "강도 합 × 공유 깊이"만으로 셌더니 시작 부족이 0.01 — 공유 깊이가 천천히 자라서 첫 믿음 전에는 거의 0이고, 분열 압력이 처음부터 최대치에 가깝게 걸렸다. 원래 식(시작 믿음 30 / 5명)은 시작부터 100%였다. "몇 안 되는 사람은 믿음 없이도 서로를 안다"(친족 8명, 임시)를 기본으로 두어 5명 부족은 100%, 믿음 없이 16명이면 50%가 되게 했다.
- MCP `execute_code`는 CodeDom(C# 6)이라 보간 문자열(`$"..."`)이 들어간 코드는 결과 없이 실패했다 — 문자열 연결로 바꿔 실행.

**배운 점**
- PC를 옮기기 전에 GitHub Desktop Changes 탭이 비었는지, Push가 끝났는지 확인한다. 이번처럼 문서(계획)만 빠져도 다른 PC가 옛 계획으로 하루치 구현을 진행할 수 있다.

## 2026-10-30 — Federation 휴면 위반 해소, 갈림길의 옛 마일스톤 문구 정리

**한 일**
- `SimulationManager`가 `FederationManager`를 찾아 `Federations`로 내보내고 `SimulationHud`가 "연맹 수"를 그리던 것을 지웠다. 파일과 `Tribe.FederationId` 데이터 칸은 남겼다(4번 제외: 삭제하지 않는다).
- 갈림길 결과 화면의 "(M1 끝 — 추장사회는 M2)"와 갈림길 관련 주석의 M1/M2/M4 표현을 구현 계획(0~6단계) 표현으로 바꿨다.

**왜 이렇게 했는가**
- 휴면 규칙은 "다른 코드에서 호출하지 마라"라서 HUD 한 줄만 지우면 `SimulationManager`의 검색이 남는다 — 참조 경로를 전부 끊었다.
- 새 계획에는 M1 종료 지점이 없다. 사람에게 보이는 문장에 사라진 마일스톤 이름이 남지 않게 했다. 화면을 계속 둘지는 "1단계 동안 무엇을 켜 둘지" 결정과 함께 본다.

## 2026-10-30 — 1단계 빈칸 구현: 속도 조절, 피로·휴식, 전멸 게임 오버, 작업 텍스트, 늑대 무리 위기

**한 일**
- 속도 조절 `Simulation/TimeControl.cs` — Space 멈춤, 1·2·3 = 1×·2×·3×. 위 띠에 "시간" 표시. 갈림길·게임 오버 화면은 `AddHold`로 시간을 멈춘다.
- 피로·휴식 — `Human.Fatigue`/`Resting`, `HumanState.Resting`, `JobType.Rest`(점수 후보 전용), `JobAssignmentSystem.StartRest/ProcessRest`, 수치 `Unit/SurvivalConfig.cs`.
- 굶주림 피해 하루 −1 → −8(Config), 먹은 날 회복 +2, 굶어 죽으면 `Starved` 기록(`TribeManager.StarvedToDeath` → `SimulationManager`).
- 전멸 게임 오버 `UI/GameOverUI.cs` — 살아 있는 사람 0명이면 시간 멈춤 + "처음부터"(씬 다시 열기), 기록 `TribeWipedOut`.
- 유닛별 작업 텍스트 `Unit/HumanActivityLabelManager.cs` — 보이는 사람 발밑에 TextMesh.
- 시간 제한 위기 `Simulation/CrisisSystem.cs` + `CrisisConfig` — 늑대 무리(임시 결정). 예고 → 마지막 날 정착지에 닿도록 날마다 다가옴 → 습격(사망·식량 손실) 또는 막음(위기 늑대에 깃들어 40칸 밖 → 비켜 감, 믿음 +10, 새 믿음 "늑대는 우리 땅을 비켜 간다"). 위기 시계 `UI/CrisisClockUI.cs`, 징후는 `WorldEffectsManager` 떠오르는 말. 이벤트 `CrisisWarned/Averted/Struck`.
- 함께: `AnimalManager.TryGetHerdAnchor/SetHerdAnchor/IsHerdPossessed/LastSpawnedHerdId`, `BeliefTag.Wolf`, 늑대 종 태그 = 동물·늑대, 위기 늑대의 신격 예외(`PossessionSystem`), 어긋난 짐승 개입 벌칙(`Tribe.IsMismatchedAnimal` → `GodManager` 비용 x1.25·효과 x0.85), 정보 패널의 신뢰·권위를 믿는 자·지도자에게만.
- 0단계 "1단계 전에 고칠 문제" 중 건물 경로·죽은 사람 몫 소비는 10-28 작업(`BuildingPlannerSystem`, `PopulationGrowthSystem`의 인구 재집계)이 이미 해결한 것을 확인하고 체크만 했다.

**왜 이렇게 했는가**
- 속도는 `Time.timeScale` 하나로. 0단계에서 본 문제(`SimulationClock.SetRunning`은 날짜만 멈춤)를 시스템마다 일시정지 플래그를 넣어 고치면 손댈 곳이 열 군데가 넘는다. 대신 멈춰도 움직여야 하는 쪽(카메라, UI 갱신 타이머 6곳)만 `unscaledDeltaTime`으로 바꿨다. 화면이 거는 정지는 플레이어의 Space와 따로 세야 해서(갈림길 화면을 닫았는데 플레이어가 멈춰 둔 게 풀리면 안 됨) 키 이름 집합으로 둔다.
- 위기는 늑대: 1단계 개입 수단(빙의·꿈)만으로 막을 수 있고, 막았는지가 맵에서 보인다. 첫 겨울은 계절·추위 시스템이 새로 필요해서 1단계 "최소" 범위를 넘는다. 사용자 결정이 아니라 ReviewList에 [결정]으로 올렸다.
- 무리는 "남은 거리 ÷ 남은 날"만큼 다가온다 — 시계가 진짜 기한이 되도록(마지막 날 정확히 도착). 플레이어가 데려가면 그만큼 다시 걸어와야 해서 늦게 개입할수록 멀리 데려가야 한다.
- 막음 판정은 날을 기다리지 않고 Update에서 — "개입 후 30초 안에 결과가 보인다"(공통 위험 신호).
- 피해는 사람·식량이라는 현실 자원에서 나가고, 믿음은 막았을 때 오른다(믿음이 피해를 대신 막지 않음 — v3 원칙 6). 두려움의 꿈은 "정착지 가까이 머문다"는 기존 꿈 효과의 연장으로 해석했다.
- 휴식은 Job을 만들지 않았다 — 자원 칸 예약·Job 목록과 얽히지 않게 사람 상태만으로.
- 버린 대안: 위기 늑대가 사람을 직접 공격하는 전투 — 전술 전투 제외(4번)라 습격은 수치 결과(사망 1·식량 손실)로만.

**구현 방식 / 사용 기술**
- `Time.timeScale` + `Time.unscaledDeltaTime`, `HashSet<string>` 정지 키.
- 무리 이동은 `AnimalManager`의 무리 중심점(herd anchor)만 옮긴다 — 각 늑대는 기존 배회 AI로 중심점 근처를 돌아다니므로 새 이동 코드가 필요 없다. 빙의 중에는 기존 코드가 중심점을 빙의한 늑대로 덮어써 "무리가 플레이어를 따라간다"가 그대로 된다.
- 위기 늑대는 물러간 뒤 며칠 지나 `Kill`로 정리(빙의 중이면 건너뜀) — 위기마다 늑대가 쌓이지 않게.
- `SceneManager.LoadScene(buildIndex)`로 다시 시작(SampleScene이 Build Settings 0번).

**막힌 점 / 해결**
- python 히어독으로 `UnitInfoUI.cs`의 보간 문자열 줄을 바꾸려다 일치 검사가 두 번 실패했다(같은 세션의 다른 파일은 됨). 원인은 못 찾았고 Edit 도구로 바꿨다.
- CodeDom `execute_code`에서 `Object`가 `object`와 모호 — `UnityEngine.Object.FindAnyObjectByType`로 적어야 한다.
- 3배속으로 기다리는 사이 위기가 끝까지 진행돼서 막는 경로를 못 봤다 — `nextCrisisDay`를 리플렉션으로 당겨 위기를 바로 열고 시험했다.

**배운 점**
- 습격으로 아이가 죽자 기존 시스템이 "죽은 자는 지켜본다"(첫 죽음)를 만들고, 잃은 식량 때문에 6일 굶주림 → "함께 견디면 굶주림도 지나간다"가 이어졌다. 위기 하나가 기존 믿음 계기들과 연결돼 "새로운 상황"을 만든다 — 1단계 순환(개입 → 결과 → 새 상황)의 재료가 이미 있었다.

## 2026-11-02 — UI 정보를 성격별 네 묶음으로

**한 일**
- 사용자 요청("부족 현황 / 경제 현황 / 신의 권능 / 사건 정보처럼 묶어 줘")으로 화면 정보를 네 묶음으로 나눴다. 위 띠 = 부족 현황(요약)·경제 현황·시간 세 칸, 아래 개입 바 = 신의 권능(믿음·신격 + 개입 수단), 왼쪽 위 = 부족 현황(자세히), 오른쪽 열 = 사건 정보(시련·공통된 믿음·사건 기록).

**왜 이렇게 했는가**
- 믿음 숫자를 개입 버튼 바로 위에 둔 것: 믿음은 개입에 쓰는 자원이라 버튼의 비용("꿈 (믿음 8)")과 한눈에 비교되는 자리가 맞다. 위 띠에 두면 시선이 화면 위아래를 오가야 했다.
- 왼쪽 위 HUD의 "최근 사건"을 뺀 것: 오른쪽 아래 기록창이 같은 내용을 더 잘 보여 준다(분류·클릭 이동). 같은 정보가 두 곳에 있으면 묶음 기준이 흐려진다.
- 부패 예상을 왼쪽 위에서 위 띠 경제 칸으로: 창고 수치 옆에 있어야 "얼마가 있고 내일 얼마가 줄어드는가"가 같이 읽힌다.
- 버린 안: 네 묶음을 각각 별도 패널 4개로 새로 만드는 것 — 이미 있는 패널 위치(위 띠·왼쪽 위·오른쪽 열·아래 가운데)가 네 묶음과 거의 맞아서, 내용만 옮기는 쪽이 작고 안전했다.

**구현 방식 / 사용 기술**
- 위 띠: `HorizontalLayoutGroup`(가운데 정렬, `childControlWidth`) 아래 칸마다 Text 하나 + 1px 세로선 Image. Text의 preferred width로 칸 너비가 정해진다.
- 개입 바 높이를 상수 `GodUI.InterventionBarHeight`로 빼서 고르기 창 세 개의 y를 거기서 계산한다(전에는 122가 세 곳에 따로 적혀 있었다).

**막힌 점 / 해결**
- Bash 히어독 안의 python으로 CRLF 문서(`Progress.md`)를 고치다 일치 검사가 실패 — `newline=''`로 읽으면 `\r\n`이 남는데 찾는 문자열은 `\n`이었다. 그 문서들은 Edit 도구로 고쳤다.

## 2026-11-02 — 패널 디자인 규칙: 테두리 없음, 반투명 배경, 글자 단계

**한 일**
- 사용자 요청("테두리 얇게/없게, 배경을 투명하게 해 월드가 비치게, 중요한 정보만 강조, 패널마다 같은 규칙")으로 `UITheme`에 디자인 규칙을 모으고 UI 12개 파일이 그 규칙만 쓰게 바꿨다.

**왜 이렇게 했는가**
- 규칙을 한 파일에: 패널마다 색·크기 숫자를 따로 적어 두면 "같은 규칙"이 금방 깨진다. 배경 3개 상수 + 글자 역할 5개(`TextRole`)만 열어 두고, 각 패널은 역할 이름으로만 고른다. 값을 바꾸면 전부 같이 바뀐다.
- 배경을 세 단계로 나눈 이유: 늘 떠 있는 HUD는 월드가 비쳐야 하지만, 고르는 창·모달은 글을 읽고 결정하는 곳이라 투명하면 방해가 된다. 위 띠·묶음 머리는 그 중간.
- 테두리는 "얇게"가 아니라 "없게": `Image.color`가 스프라이트 색에 곱해지는 방식이라 어두운 반투명 패널에 밝은 얇은 선을 만들 수 없다(곱하면 어두워짐). 선을 따로 그리는 대신 지웠다.
- 그림자: 배경이 비치면 밝은 풀밭 위에서 글자가 묻힌다. 1px `Shadow`가 가장 싸다(`Outline`은 정점 4배).

**구현 방식 / 사용 기술**
- 스프라이트: 둥근 사각형 SDF 마스크를 흰색 한 색으로(옛 버전은 테두리 0.95·안쪽 0.55 밝기 차이로 테두리를 만들었다).
- 한 줄 안의 강조는 Legacy `Text` 리치 텍스트 `<size>`·`<b>`·`<color>`를 `UITheme.Small/Strong/GroupLabel` 헬퍼로 감쌌다. 여러 줄 단위로 크기가 다른 곳(부족 현황)은 `Text`를 둘로 나눴다(`PlayerTribe` 본문 / `PlayerDetail` 작은 글씨).

**막힌 점 / 해결**
- 첫 값(HUD 알파 0.52, 흐린 글자색)은 밝은 풀밭 위에서 작은 글씨가 안 읽혔다 — MCP 스크린샷이 1600px로 줄어 나와 판단이 어려워서, 2560×1440 원본을 PIL로 잘라 보고 알파 0.62·`TextSecondary` 밝게로 올렸다.
- "공통된 믿음" 패널 안에 어두운 사각형이 보여 겹친 UI를 찾았는데, 그 자리의 Graphic은 패널 하나뿐이었다 — 뒤의 숲 타일이 비친 것. 투명 배경에서는 월드 무늬가 패널 모양처럼 보일 수 있다.
- python 스크립트를 Bash 히어독으로 넘기면 `'''`·`\\"`가 섞인 경우 셸 파싱 오류가 났다 — 스크래치 폴더에 .py로 저장해 실행했다.

**배운 점**
- MCP 스크린샷은 기본 축소되므로 작은 글씨 가독성은 원본을 잘라서 본다.

## 2026-11-02 — 사용자가 고친 UIControls.md(2.1·2.2·4.5.1)를 코드에 반영

**한 일**
- 사용자가 `UIControls.md`에 2.1 디자인 원칙, 2.2 목표 레이아웃, 4.5.1 개선 과제, 7장 미확정 목록을 새로 썼다. 현재 코드와 다른 점을 골라 반영했다: 차콜 배경·얇은 경계·금빛 제한, 위 띠 부족 이름·자원 하루 증감, 부족 현황 상세 접기, 사건 정보 열(시련 없으면 숨김·기한 강조·믿음 접기·개수 제한), 개입 버튼 상태 두 줄 규칙. 문서 4.5(현재 구현 기록)를 맞추고 4.5.1 아래에 반영 상태 표를 붙였다.

**왜 이렇게 했는가**
- 문서의 원칙 "기존 기능을 제거하지 않고 노출 방식과 배치를 개선"에 맞춰, 데이터·시스템은 건드리지 않고 UI 코드만 고쳤다.
- 7장에 미확정으로 남은 것(접기 기본 상태, 시련 없을 때 처리, 구체적인 값)은 2.2의 방향("빈 패널을 상시 노출하지 않음", "평상시 핵심 정보만")에 맞는 쪽을 임시값으로 골라 4.5에 적었다 — 부족 현황 기본 접힘, 공통된 믿음 기본 펼침(첫 믿음의 탄생이 1단계 핵심 장면이라 바로 보이게), 시련 없으면 숨김.
- 사용자가 쓴 2·2.1·2.2·7장 본문은 고치지 않았다. 문서가 "4.5는 현재 구현 기록"이라고 역할을 나눠 두어서, 구현이 바뀐 내용은 4.5와 4.5.1 아래 표에만 썼다.
- 아이콘은 하지 않았다 — 아이콘 아트가 없고 10번 규칙(아트는 로직 뒤)에 걸린다. 4.5.1 표의 "남은 것"으로 남겼다.

**구현 방식 / 사용 기술**
- 오른쪽 열을 `VerticalLayoutGroup` + `ContentSizeFitter` 컨테이너로 묶고 각 패널 높이를 `LayoutElement.preferredHeight`로 준다. 시련 패널을 `SetActive(false)`하면 레이아웃이 아래 패널을 끌어올린다. 패널 안 글자는 위쪽 기준(pivot y=1)으로 놓아 패널 높이가 바뀌어도 제목 자리가 그대로다.
- 본문 높이는 `Text.preferredHeight`로 재되, 매 프레임이 아니라 글이 바뀐 때만 잰다(`SetBodyText`).
- 자원 하루 증감: `SimulationClock.DayAdvanced`에서 "오늘 시작 값"을 기억하고 다음 날 시작 때 차이를 계산 — 프레임마다 비교하지 않는다.
- 얇은 경계: 스프라이트 알파를 가장자리 1px 1.0, 안쪽 0.86으로 — `Image.color`와 곱해져 가장자리만 조금 진해진다(밝은 선은 곱셈 방식으로 만들 수 없어서 진한 선으로).

**막힌 점 / 해결**
- 첫 확인에서 믿음 패널이 190px로 읽혔는데, 레이아웃이 다시 계산되기 전 프레임에 읽은 값이었다 — 다음 호출에서 57px로 맞았다. UI 레이아웃 값은 한 프레임 뒤에 읽어야 한다.

## 2026-11-02 — 메인 화면 가독성 개선 (사용자 작업 지시 0~11단계)

**한 일 (단계별)**
- 0단계 조사: UI는 uGUI(Screen Space Overlay, Canvas Scaler는 Constant Pixel Size였음), Legacy Text + 내장 글꼴, 카메라는 이미 부족민 중심으로 시작(지시서의 "섬 바깥" 증상은 이 PC에서 재현 안 됨), 내부 값 범위(만족·통제·성향 0~100, 권위 상한 없음, 씨족 불만 0~100·분열 60).
- 1단계: 시작 카메라를 첫 정착지 + 세로 24칸, 배경 `#16202A`. 2단계: 부족민 몸을 코드로 다시 그림(밝은 두 색 + 외곽선) + 그림자·선택 링·지도자 이름표. 3단계: 정착지 모닥불·부족 이름표·정착 범위 점선 원, 늑대 붉은 링·이름표. 4단계: 지형 색을 config 색 타일로. 5단계: `UIStyleConfig` + 96% 불투명·1px 테두리·글자 단계, Canvas Scaler 1920×1080. 6단계: 부족 현황(단계 문구·경고 줄·진행 막대) + 디버그 오버레이. 7단계: 위 띠(속도 버튼·얻은 적 없는 자원 숨김·54px). 8단계: 개입 버튼 4상태 + 아이콘 placeholder. 9단계: 시련 남은 날 박스, 빈 믿음 한 줄. 10단계: 기록창 증감 색·크기, 미니맵 확대. 11단계: 문서.
- 건너뛴 것: 없음. 대신 단순화 — 아이콘·모닥불은 도형 placeholder, 적대 동물은 종(늑대)으로만 판정, 계절 표시는 계절 시스템이 없어 넣지 않음, TextMeshPro 전환은 지시대로 의견만(ReviewList).

**왜 이렇게 했는가**
- 값은 두 ScriptableObject에 나눴다: 월드 표시(`WorldVisualConfig`)와 UI(`UIStyleConfig`). 지시서의 "튜닝 수치는 config에" + 한 화면 요소의 값이 한 파일에 모이도록.
- `UITheme`을 상수 → config 읽기로 바꾸되 속성 이름(`HudFill`, `TextPrimary` …)은 유지했다 — UI 파일 12개의 호출부를 거의 그대로 둘 수 있었다. config가 연결되지 않으면 `ScriptableObject.CreateInstance`로 기본값을 쓰므로 기본값이 한 곳(필드 초기값)에만 있다.
- 부족민 몸·지형은 셰이더 대신 코드로 다시 그린 스프라이트 — 기존 프로젝트가 이미 쓰는 방식(ResourceOverlayManager 등)이고, 외곽선 셰이더는 URP 2D에서 머티리얼·배치까지 손대야 한다.
- 갈림길 조건은 `CrossroadsSystem.GetConditions`(구조화 목록)를 새로 두고 판정(`ConditionsMet`)과 텍스트(`DescribeConditions`)를 모두 그 목록에서 만들게 했다 — HUD 막대와 실제 판정이 어긋날 수 없게.
- 미니맵 "섬이 박스를 채우도록": 섬 생성 코드가 없어서, 탐색한 땅의 범위를 섬으로 보고 `RawImage.uvRect`로 확대했다(텍스처는 그대로, 클릭 좌표도 uvRect로 변환).

**구현 방식 / 사용 기술**
- 패널 테두리: 같은 둥근 모양의 1px 고리 스프라이트를 자식 Image로(`LayoutElement.ignoreLayout`으로 세로 레이아웃 패널에서 자리를 차지하지 않게). 패널을 숨길 때 배경만 끄면 테두리가 남아서 `UITheme.SetPanelVisible`로 같이 끈다.
- 월드 이름표 `WorldNameplate`: 9-slice SpriteRenderer(알약) + TextMesh. TextMesh bounds가 한 프레임 늦게 갱신돼 LateUpdate에서 배경 폭을 맞춘다. 글자 크기는 "1080p·시작 줌에서의 픽셀"을 월드 단위로 바꾼다(`WorldVisualConfig.PixelsToWorld`).
- 정렬 순서: 자원 타일맵(1) 위에 그림자·링(2), 몸(3) — 예전처럼 몸 뒤 요소를 1에 두면 숲의 나무 타일에 가려진다.
- 실행 순서: `UIStyleProvider`에 `[DefaultExecutionOrder(-500)]` — 다른 UI가 Awake에서 패널을 만들기 전에 config를 연결.

**막힌 점 / 해결**
- 8~10단계 코드가 한동안 컴파일되지 않았다: 9단계 python 스크립트에서 `'\n'`을 실제 줄바꿈으로 써 넣었고(CS1010), 에러를 `%LOCALAPPDATA%\Unity\Editor\Editor.log`에서 찾았는데 이 PC는 **프로젝트 `Logs/Editor.log`**에 쓴다(전자는 02:37에 멈춘 파일). MCP `read_console`에도 컴파일 에러가 안 나왔다. execute_code로 새 필드가 어셈블리에 있는지 확인하다가 발견.
- MCP 동기 스크린샷(`include_image: true`)이 Overlay UI를 빠뜨리는 일이 반복됐다(Canvas는 정상). 비동기(`include_image: false`) 파일 + PIL 자르기로 확인.
- Play 모드가 켜진 채 씬 저장을 시도해 실패 / 플레이 중 재컴파일 후 상태가 깨짐 — 씬 연결은 Play를 끄고 한다.
- 경고 줄 배경 알파 0.12가 더 진해 보임 — 프로젝트가 Linear 색 공간이라 UI 알파 섞임이 sRGB 기대보다 밝다. 값은 지시대로 두고 ReviewList에.

**배운 점**
- Unity 컴파일 확인은 "어셈블리 dll 시간 + `Logs/Editor.log`의 error CS" 두 가지로 한다. 로그 위치를 먼저 확인할 것.
- python으로 C#을 고칠 때 이스케이프가 섞이는 줄은 스크립트 파일로, 문자열을 `"\\" + "n"`처럼 조립한다.

## 2026-11-03 — 엣지 스크롤: 창 밖에서도 스크롤

**한 일**
- `CameraController.HandleEdgeScroll`: 포인터가 게임 화면 밖이면 반응하지 않던 것을, 가장 가까운 가장자리에 있는 것으로 보고(클램프) 계속 스크롤하게 바꿨다. 게임 창 포커스가 없으면(`Application.isFocused == false`) 움직이지 않는다.

**왜 이렇게 했는가**
- 11-02 기록(ReviewList)에 "창 밖에서도 작동하는 것 = 버그"로 적혀 있었는데, 사용자가 반대라고 정정했다 — 가장자리로 밀다가 포인터가 창 밖으로 나가면 스크롤이 끊기는 쪽이 플레이에 불편하다.
- 포커스 검사는 대신 넣은 안전장치다. 클램프만 하면 다른 프로그램을 쓰는 동안(포인터가 창 밖) 카메라가 계속 흘러간다.

**구현 방식**
- `Mathf.Clamp(mouse.x, 0, Screen.width)` 등으로 포인터를 화면 안으로 끌어온 뒤 기존 가장자리 판정을 그대로 쓴다. UI 위 판정(`EventSystem.IsPointerOverGameObject`)은 포인터가 실제로 화면 안일 때만 한다.

**배운 점**
- 기록에 적힌 "버그"도 사용자 의도와 반대로 적혀 있을 수 있다 — 동작을 바꾸기 전에 원하는 동작을 확인한다.

## 2026-11-03 — 문서를 현재 상태만 남기도록 정리

**한 일**
- `CLAUDE.md`, `Docs/Progress.md`, `Docs/ReviewList.md`, `Docs/TechNotes.md`, `Docs/Design/UIControls.md`, `README.md`에서 수정 이력("✏️ 날짜: 바꿨다", 취소선 + 새 내용, "▶ v2:"/"▶ v2.3:" 주석, "예전에는 ~")을 걷어내고 현재 상태로 다시 썼다. `CLAUDE.md`는 1156줄 → 약 640줄.
- `CLAUDE.md` 8번을 시간순 완료 기록에서 **현재 상태**(씬 구성표, 구현된 시스템과 단계 대응표, 알려진 문제, 작업 함정)로 바꿨다. 씬 구성은 `SampleScene.unity`를 스크립트 GUID로 직접 읽어 만들었다(Missing Script 0, 씬에 없는 MonoBehaviour는 `FederationManager`·`WorldNameplate`뿐).
- 옛 마일스톤(M0~M4) 범위 목록·필수 번호 1~29와 `Progress.md`의 옛 M0~M4 체크리스트를 걷어냈다(사용자 결정). `Progress.md`의 단계별 체크를 실제 코드 기준으로 다시 매겼다 — 10-28 구현(숙고·해석자·믿음 30종·인구·씨족·질병·계승·인물·타 부족·분열·신격·갈림길)이 2~6단계 어디에 해당하는지 반영.
- `ReviewList.md`를 옛 "M1 N단계" 묶음에서 시스템별 묶음으로 바꾸고, 해결된 항목(취소선)을 빼고, 낡은 내용(가호 해금 교체 예정, 신뢰 역전 자동 교체, 묶는 힘 옛 식, 갈림길 권위 15)을 지금 값으로 고쳤다.
- 설계 문서 3개(기획서·구현 계획·보관 문서)는 머리말의 저장 경위 주석만 정리하고 본문은 그대로 뒀다. 예외로 `GameConcept.md` 본문의 "변경 기록" 절(1~5차 개정 비교표)은 사용자 결정으로 삭제했다.
- `UIControls.md`: 사용자 작성 2장·2.1·2.2·7장 본문은 유지. 2장 표의 "건축 메뉴(B)" 줄과 3장 "건축 모드" 키는 확정 결정(플레이어는 건물을 배치하지 않음)과 어긋나 뺐다(사용자 확인). 3장 단축키 표에 "구현" 칸을 붙였다.
- 규칙 추가: `CLAUDE.md` 12번 문서 작성 지침 5항(문서에 수정 이력을 남기지 않는다), 10번 9항(8번은 덮어씀, ReviewList에서 결정된 항목은 빼고 해당 문서에 반영).

**왜 이렇게 했는가**
- 사용자 지적: 문서에 "어떻게 변경했다"가 섞여 있으면 다음 세션이 옛 내용과 새 내용을 헷갈린다. 실제로 8번의 낡은 "미연결" 기록 때문에 컴포넌트를 중복 연결한 적이 있고, ReviewList의 반대로 적힌 "버그" 기록 때문에 엣지 스크롤을 거꾸로 이해할 뻔했다.
- 걷어낸 이력은 보관 파일 없이 삭제했다(사용자 결정 — git 기록과 이 DevLog에 남는다).

**배운 점**
- "완료할 때마다 8번에 추가"라는 규칙이 문서를 1000줄 넘게 키웠다. 진행 문서는 덮어쓰는 문서와 쌓는 문서를 처음부터 나눠야 한다.

## 2026-11-03 — 1단계 결정 확정 (ReviewList 사용자 답변 반영, 문서만)

**한 일**
- `Docs/ReviewList.md` "1단계 최소 순환" [결정] 14개와 "부족의 숙고" 6개에 사용자가 `->`로 단 답을 처리했다. 확정된 것은 `CLAUDE.md` 6.1로 옮기고 ReviewList에서 뺐다. 모호한 4개(두려움의 꿈 피해, 작업 정보 공개, 하루 길이, 화면 정지)는 질문으로 확인했다.
- 확정: 위기 = 늑대 무리, 막는 방법 유지, 개입 수단 유지, 뒤 단계 기능 켜 둠, 어긋난 개입 벌칙 유지, 게임 오버 조건 유지, 옛 선택지 모달 유지, 수렵채집 뒤 재발견 사건 유지.
- 확정 + 코드 수정 필요(`Docs/Progress.md` "다음 할 일"): 하루 5초 → 15초, 두려움의 꿈이면 습격 피해 없음(대가는 꿈 비용뿐), 작업 정보는 플레이어 부족 사람만, 숙고 창에 마음의 해상도, 꿈이 숙고를 기울인 순간을 보이게, 긴급 이벤트 일시정지 + 카메라, 갈림길이 열리면 카메라가 그 자리로.
- 설계가 먼저 필요한 것으로 분리(`CLAUDE.md` 6.2): 위기 설계(반복, 막았을 때 믿음이 생기는 조건 — 사람들이 본 호의적인 사건, 우두머리 개체, 상위 포식자 해석), 사람의 상호작용 알고리즘(신호를 알아채는 규칙), 긴급 이벤트의 범위.

**왜 이렇게 했는가**
- "위기를 막으면 바로 믿음이 생긴다"는 사용자 답("보는 앞에서 일어난 호의적인 사건이어야 한다", "상위 포식자가 막아 줬다는 식으로")과 맞지 않지만, 바꾸는 방법이 위기 설계 전체와 엮여 있어 코드는 그대로 두고 8.3에 "결정과 다름"으로 표시했다.

**막힌 점 / 해결**
- 사용자가 정리 전 버전을 열어 둔 편집기에서 답을 적고 저장해 정리본이 덮어쓰였다. 편집기를 닫게 한 뒤 정리본을 git에서 되돌리고 답만 옮겼다.
- Bash 히어독 안의 한글이 깨져 문자열 일치가 실패했다(`CLAUDE.md` 8.5 함정). 스크립트 파일을 Edit 도구로 고쳐 해결.

## 2026-11-04 — 하루 5초 → 15초, 식량 채집 난이도 상향

**한 일**
- `SimulationClock.realSecondsPerDay` 5 → 15(코드 기본값 + 씬 저장값). 1×에서 15초마다 하루가 넘어가는 것을 확인.
- `BehaviorConfig.gatherFoodWorkRequired`(신규, 15) — 야생 식량 채집 한 번의 작업량만 따로 둔다. 나무·돌·광석은 `JobAssignmentSystem.jobWorkRequired`(3) 그대로.
- "하루 = 5초"라고 적힌 주석·툴팁 6곳을 고침.

**왜 이렇게 했는가**
- 식량 소비·건설·출생은 하루에 한 번, 채집·나무 베기·피로는 0.5초 Tick마다 계산한다. 하루만 15초로 늘리면 하루 동안 일하는 양이 3배가 된다. 개입 없이 8배속으로 30일을 재 보니 굶주림이 거의 사라지고(평균 배고픔 최고 50 → 13) 나무가 546까지 쌓였다.
- 보정 방법은 사용자가 "채집 난이도를 높인다"로 정했다. 작업량 9·15·21을 같은 시드로 비교했다:

| 30일, 개입 없음 | 굶주림이 온 날 | 식량 비축(14일 이후) | 나무(30일) |
|---|---|---|---|
| 하루 5초, 작업량 3 (이전) | 7번 | 0~14 | 16 |
| 하루 15초, 작업량 3 | 1번 | 0~4 | 490 |
| 하루 15초, 작업량 9 | 2번(31일 이후) | 3~8 | 94 |
| 하루 15초, 작업량 15 | 2번 | 0~8 | 44 |
| 하루 15초, 작업량 21 | 1번 | 0~9 | 18 |

- 15를 골랐다. 나무와 식량 비축이 이전과 비슷해지고, 21부터는 더 올려도 굶주림이 늘지 않았다.

**막힌 점 / 해결**
- 작업량을 올려도 굶주림이 이전만큼 오지 않는다. 식량이 인구×2보다 적으면 채집 점수가 +2 올라 부족이 스스로 일손을 식량으로 돌리기 때문이다. 이전의 잦은 굶주림은 하루(5초)가 일손을 돌릴 틈도 없이 짧았던 결과였다. 굶주림 압박이 충분한지는 사람 플레이로 보도록 ReviewList에 올렸다.
- Play 중 리플렉션으로 ScriptableObject 값을 바꾸면 에셋에 남는다. 측정이 끝난 뒤 `SerializedObject`로 15를 넣고 저장해 정리했다.

**배운 점**
- 하루 길이처럼 "날짜 기준"과 "실제 시간 기준"이 만나는 값은 바꾸기 전에 둘 중 어느 쪽이 어떤 시스템을 도는지부터 확인한다.

## 2026-11-04 — 1단계 결정 반영 수정 2~6 (사용자 부재 중 연속 진행)

**한 일** (전부 Play(MCP) 확인, 커밋 `e249d45`~`c349cfa`)
- 두려움의 꿈 → 습격 피해 없음: `CrisisConfig.foodLossWhenGuarded` 0.25 → 0, 피해가 없을 때의 기록 문장·맵 위 말을 따로 둠. 꿈 있음 5명→5명·식량 그대로 / 꿈 없음 5명→4명·식량 절반.
- 정보 공개 규칙: 작업은 플레이어 부족 사람만(`UnitInfoUI`, `HumanActivityLabelManager`). 사람이 없는 자리를 클릭하면 가장 가까운 보이는 동물을 고른다(`UnitSelector.SelectedAnimalId`) — 정보 패널에 종·무리·상태, 발밑에 선택 링(`AnimalViewManager`).
- 숙고 창 마음의 해상도: %·기울기 점수·권위 수치를 없애고 네 단계 말로. 믿음을 나눈 어른이 절반 이상이면 선택지마다, 아니면 가장 기운 쪽만(`DeliberationConfig.clearViewBelieverShare`).
- 숙고가 기울어진 순간: `DeliberationSystem.TiltApplied`(누가·어떤 개입·뜻이 돌아섰는지) 신설 → 맵 위(이야기한 사람 자리), 숙고 창 "방금:" 6초, 기록 `SimulationEventType.DeliberationTilted`, 뜻이 돌아섰을 때만 큰 알림. `AddTilt`에 선택 인자(source, via)를 더해 꿈·가호·신탁이 각자 넘긴다.
- 갈림길 결과 화면이 뜨면 카메라가 정착지로(`CrossroadsUI.Show`).

**왜 이렇게 했는가**
- 동물에는 체력 값이 없어 "모든 유닛 이름·체력·상태"를 그대로 따르려면 동물 체력 시스템이 필요하다. 사냥·위기 설계와 엮이므로 만들지 않고 종·무리·상태만 보여 준 뒤 ReviewList에 올렸다.
- 숙고 창의 해상도 기준은 기존 코드 전부가 쓰는 `Human.IsBeliever`(공유 깊이 > 0)를 그대로 썼다 — 기준을 하나 더 만들면 시야·정보 패널과 어긋난다.
- 기울기 알림은 "더 기울었다"까지 큰 알림으로 띄우면 꿈 하나마다 화면 가운데가 막힌다. 뜻이 돌아선 경우만 큰 알림, 나머지는 맵·숙고 창·기록으로 나눴다.
- 긴급 이벤트 일시정지는 "무엇이 긴급인가"를 사용자가 정해야 해서 손대지 않았다.

**막힌 점 / 해결**
- 숙고 기울기 확인 중 두 번째 시도부터 아무 일도 일어나지 않았다 — MCP 호출 사이에 날짜가 지나 지도자의 꿈이 끝나 있었다(기울기 방향이 None). 테스트마다 꿈을 다시 넣어 해결. 짧게 떴다 사라지는 표시(6초·2.6초)는 같은 호출 안에서 읽어 확인했다.

## 2026-11-04 — 긴급 이벤트: 멈추고 카메라를 사건 자리로

**한 일** (커밋 `1fb52c6`)
- 신규 `Simulation/UrgentEventSystem.cs`(`SimulationManager` GameObject) + `UrgentEventConfig`(`Assets/Config/UrgentEventConfig.asset`). 위기 예고(`CrisisSystem.CrisisWarned`), 습격 하루 전(`CrisisApproached`의 남은 날 = `pauseDaysBeforeStrike`, 위기마다 한 번), 큰 숙고 시작(`DeliberationSystem.Started`, 주제 succession·challenge·split·crossroads·rival)에서 `TimeControl.Pause()`(신규)로 멈추고 카메라를 옮긴다.
- 카메라 대상: 위기는 늑대 무리가 보이면 무리(`CrisisSystem.TryGetHerdPosition` 신규), 아니면 정착지. 숙고는 당사자(`Deliberation.SubjectHumanId`)가 보이면 그 사람, 아니면 정착지. 빙의 중에는 옮기지 않는다.
- `GodUI` 상태 줄: 긴급 이벤트로 멈춘 동안 "긴급 — 이유. 멈춤 · Space나 속도 버튼으로 계속"이 다른 안내보다 먼저 나온다(`UrgentEventSystem.ActiveReason`, 플레이어가 풀면 지워짐).

**왜 이렇게 했는가**
- 사용자 결정: 범위 = 위기 예고·습격 직전, 큰 숙고의 시작 / 멈춤 = 플레이어가 풀 때까지. 플레이어의 멈춤(`playerPaused`)을 그대로 써서 Space·속도 버튼이 별도 처리 없이 멈춤을 푼다. 화면이 거는 멈춤(`AddHold`, 갈림길·게임 오버)과 섞지 않았다 — 그쪽은 화면을 닫아야 풀린다.
- 빙의 중 카메라를 옮기면 플레이어가 조종하던 동물에서 시선이 떨어지고, 카메라 추적이 곧 다시 덮어쓴다. 그래서 멈춤만 건다.
- 숙고 주제 목록을 Config 배열로 둬서 "어떤 숙고가 큰 숙고인가"를 코드 수정 없이 바꿀 수 있다.

**확인** (Play, MCP)
- 예고 → timeScale 0, 카메라 (20,20) → 정착지(무리는 34칸이라 시야 밖), 상태 줄 문장 확인 → 속도 버튼으로 풀면 이유가 지워짐.
- 남은 날 2에서는 멈추지 않고 1에서 멈춤, 같은 위기에서 다시 오면 안 멈춤.
- 분열 숙고는 멈춤 / 곡물 발견 숙고는 안 멈춤. Console 에러 0.

## 2026-11-04 — 징조 알아채기 설계 (사람 상호작용 알고리즘의 첫 부분, 문서만)

**한 일**
- 신규 `Docs/Design/SignPerception.md`. 사람이 플레이어가 빙의한 길잡이 짐승(새)을 움직임으로 알아채는 규칙: 신호(다가옴·따라붙음 필수, 이끎 여유) → 사람마다 짐승별 이상함 값(Tick마다 신호 × 개인 배율, 신호 없으면 감쇠) → 의심(`?`) → 알아챔(`FollowSign` 후보). 따라가기 종료도 이상함 값 기준.
- 사용자 결정: 새 빙의 속도 = 평소 속도(4 → 1.6), 움직임 신호만(별도 신호 키 없음). `CLAUDE.md` 6.1·6.2·문서 표, `Progress.md`, `ReviewList.md` 반영.

**왜 이렇게 했는가**
- 지금 `FindNoticedSign`은 `Animal.IsPossessed`를 직접 읽는다 — 사람이 정답 플래그를 보고, 플레이어는 새를 근처에 두기만 하면 된다. 사람이 볼 수 있는 것(움직임)만으로 판단하게 해서 빙의를 "그 종답지 않게 움직여 보이기"로 바꾼다.
- 신호를 "보통 새의 AI가 하지 않는 것"(도주 거리 안에 머묾, 걷는 사람을 따라옴)으로 정의해 오인을 막았다. "한 사람 곁에 오래 머묾"은 일하는 사람이 새의 배회 범위 안에 있으면 보통 새도 그렇게 보여서 버렸다.
- 신호 키(울음)는 버렸다 — 만들기 쉽고 알아보기 쉽지만 "어떤 움직임이 통하는지 찾아내기"가 버튼 하나로 줄어든다(사용자 결정).
- 빙의 속도가 평소보다 빠르면 플레이어가 아무것도 안 해도 속도로 들킨다. 사슴·늑대는 위기에서 40칸을 30초 안에 가야 해서 바꾸지 않았다(ReviewList [결정]).
- 새 MonoBehaviour 없이 `JobAssignmentSystem` Tick 안에서 계산하기로 했다 — 씬 배선이 늘지 않고, 같은 Tick에서 작업 선택과 바로 이어진다.

## 2026-11-04 — 징조 알아채기 구현: 사람은 새의 움직임으로 알아챈다

**한 일**
- 신규 `Jobs/SignPerception.cs`(일반 C# 클래스): 사람마다 짐승별 이상함 값. 작업 Tick마다 다가옴(도주 거리 안에서 달아나지 않음)·따라붙음(걷는 사람 곁에서 같은 쪽으로 함께 움직임)이 보이면 올리고 아니면 줄인다. `JobAssignmentSystem.Tick` 맨 앞에서 돌린다.
- `JobAssignmentSystem`: `FindNoticedSign`이 `IsPossessed` 대신 알아챔 임계값(100)을 넘은 짐승을 고른다. 따라가기 종료도 이상함 값이 의심 임계값(30) 아래로 떨어질 때. 개인 배율(굶주림 ×1.5, 믿음을 나눈 사람 ×1.5, 그 종 믿음 배율). 새 이벤트 `SignNoticed`. 따라가는 사람이 멈추는 거리를 맨해튼 → 직선 거리로.
- `HuntSignViewManager`: 의심 단계 사람 머리 위 회색 `?`, 알아챔 떠오르는 말("사람을 피하지 않는 새다" / "새가 따라온다"), 따라가기 시작 "따라가 본다".
- `AnimalManager.MovePossessed`: 빙의된 짐승의 `IsFleeing`을 지운다. 새 빙의 속도 4 → 1.6(코드·에셋). `BehaviorConfig` "징조 알아채기" 칸(코드·에셋), `signNoticeRadius` 제거.

**왜 이렇게 했는가**
- 새 MonoBehaviour 대신 `JobAssignmentSystem`이 갖는 일반 클래스로 둬서 씬 배선이 없고, 같은 Tick의 일 고르기가 갱신된 값을 바로 쓴다. 계산 코드는 1100줄 넘는 작업 AI 파일 밖으로 뺐다.
- "플레이어가 이끈 사냥" 기록(`LastFollowedSignTime`)과 플레이어가 빙의한 짐승을 사냥하지 않는 규칙(`IsSign`)은 사람의 지각이 아니라 게임 판정이라 `IsPossessed`를 그대로 읽는다.

**막힌 점·해결** (Play, MCP — 빙의 후 매 프레임 새를 평소 속도로 사람 쪽에 붙이는 드라이버로 플레이어 입력을 흉내 냄)
- 처음엔 다가옴 거리에 반올림 여유 0.5칸을 뒀다(따라가는 사람이 맨해튼 2칸에서 멈추면 실제 거리가 2를 넘을 수 있어서). 그러자 빙의를 끝낸 새가 도주 거리(2) 바로 바깥(2.0~2.5)에 서서 달아나지 않으면서 다가옴 신호를 계속 줬다 — 따라가던 사람이 그만두지 않음. 여유를 없애고 다가옴 = 도주 판정과 같은 거리, 따라가는 사람이 멈추는 거리 = 직선 2칸으로 맞췄다.
- 쫓는 사람 앞에서 같은 쪽으로 달아나는 새가 따라붙음으로 잡혔다. 판정 순간의 `IsFleeing`만 보면 달아남이 끝난 직후에 걸린다 → 구간(2초) 안에 달아난 적이 있으면 따라붙음에서 뺀다.
- 값이 100 언저리를 오르내릴 때 알아챔 이벤트·말이 거듭 떴다 → 알아챈 쌍을 기억하고 의심 임계값 아래로 내려가야 다시 울리게.
- "따라가다 이유 없이 그만둠"으로 보인 것은 탈진(피로 95)이었다 — 하루 15초에서 약 20초 일하면 피로가 95가 된다(ReviewList [수치]).

**확인**
- 빙의 없이 45초: 알아챔 0, 사람 2.2칸 옆의 보통 새도 값 0.
- 일하던 사람 곁(1.5칸)에 새를 두자 약 3초 만에 알아챔 → 일을 내려놓고 따라감 → 7칸 안 사냥감을 보고 사냥에 나섬. 걷는 사람을 뒤따르면 따라붙음으로 약 6초.
- 빙의를 끝내자 값이 줄어 약 14초 뒤 0, 다시 따라가지 않음. 아이는 알아채도 따라가지 않음(일하지 않음). Console 에러 0.

**배운 점**
- 지각 신호의 거리는 보통 동물 AI의 반응 거리와 정확히 같아야 한다. 틈이 있으면 그 틈에 선 보통 동물이 신호가 된다.

## 2026-11-06 — 문서 용어 정리(신 → 플레이어) 점검, 신탁 믿음을 겪은 일의 믿음보다 약하게

**한 일**
- 사용자가 고친 문서 10개(CLAUDE.md·설계 문서·진행 문서)를 diff로 점검했다. 바뀐 것은 ① 플레이어를 "신"이라 쓰지 않는 용어 정리(문서 작성 지침 6) ② 넓은 말("핵심 재미", "언어로 말한다")을 확인할 수 있는 조건으로 바꾼 표현 정리(지침 7)였고, 시스템 규칙·수치·결정은 바뀌지 않았다.
- 표현이 구체화되면서 코드와 어긋난 곳이 하나 드러났다: GameConcept.md 4.3 "스스로 겪은 일에서 얻은 믿음은 신탁·징조로 얻은 믿음보다 강도가 높고 덜 줄어든다". 믿음 내용 에셋 31개가 모두 처음 강도 40·망각 30일·하루 −0.5로 같았다. 신탁이 이루어져 생기는 2종(`Belief_SpiritSpeaksThroughShaman`, `Belief_SignsShowTheWay`)을 처음 강도 30·망각 20일·하루 −1로 낮췄다.

**왜 이렇게 했는가**
- 겪은 일 28종을 올리는 대신 신탁 2종을 내렸다 — 고치는 에셋이 적고, 1단계 위기·첫 시련·지도자 쪽 믿음 값이 그대로 남는다.
- "신호를 읽는 자가 길을 안다"(해석자를 믿게 됨)는 신탁이 거듭 맞은 경험에서 생기는 믿음이라 겪은 일 쪽 값으로 뒀다.
- 계기별 공통 규칙을 코드에 넣지 않고 에셋 값으로 뒀다 — 믿음마다 따로 조정할 수 있고, 코드 변경이 없다.

**확인** (Play, MCP)
- 에디터에서 31개 중 위 2개만 값이 다름. Play에서 플레이어 부족에 신탁 믿음·새 사냥 믿음을 생기게 하자 강도 30 / 40으로 들어감.

## 2026-11-06 — 화면 문구는 "당신", 주석·툴팁은 "플레이어"

**한 일**
- 사용자 결정: 문서 작성 지침 6(플레이어를 "신"이라 쓰지 않는다)을 코드에도 적용. 화면 문구는 "당신"(기록창 "당신은 새에게 깃들었다 / 떠났다", "당신은 오늘 밤 ○○의 꿈에 용기를 심었다", 맵 알림 "당신이 깃들었다 / 떠났다", 신격·권능 배너 "당신은 정령이 되었다", 유닛 정보 "당신이 깃들어 있음", 갈림길 부제 "당신은 정령", 기록창 분류 칩 "당신"). 주석·툴팁·Inspector 헤더·Debug.Log는 "플레이어"("신이 깃든 짐승" → "플레이어가 빙의한 짐승", "신이 깃든 땅" → "플레이어의 거점").
- 그대로 둔 것: "신의 권능", "◆ 신의 손길", "다른 신", "첫 신도", "(신)"(섬기는 대상 일반), 코드 이름(`GodManager`, `HumanNoticedGod`, `FeedCategory.God` 등).
- `Human.Belief` 주석의 "신에 대한 믿음의 깊이"는 실제 뜻대로 "공통된 믿음을 공유하는 깊이"로 고쳤다.

**구현 방식**
- 64개 파일 213줄. 화면 문구는 정확한 문자열 목록으로, 주석은 구문 목록(빙의 표현) → 조사 규칙(신이→플레이어가, 신은→플레이어는 …) 순서로 바꾸는 Python 스크립트를 썼다. 보호할 표현은 치환 전에 자리표시로 빼 두었다. 줄바꿈·BOM은 파일마다 원래대로 유지.

**확인** (MCP)
- 컴파일 에러 0(`Logs/Editor.log`). Play에서 빙의 → 빙의 끝 → 꿈 보내기: 기록 "당신은 새에게 깃들었다." / "당신은 새에게서 떠났다." / "당신은 오늘 밤 다온의 꿈에 용기를 심었다. 내일 아침 깨어난다.", 분류 칩 "당신". Console 에러 0.

## 2026-11-06 — 0단계 점검을 3계층 기준으로 (코드 읽기만)

**한 일**
- `Assets/Scripts/` 141개 스크립트를 `Docs/3계층_개발_세부내역.md`의 모듈 ID(N1~N13, H1~H9, S1~S8, D1~D13)에 대응시키고, 모듈마다 재사용 / 수정 / 신규 / 확인 필요를 판정했다. 층 사이 의존 방향(문서 "층 사이의 약속", 코드 구조 규칙 1~4)을 어기는 곳을 찾았다.
- 코드는 고치지 않았다. **이번 점검은 grep·파일 읽기로만 했고 실행하지 않았다.** 아래 "있음"은 코드에 있다는 뜻이다(이전 세션의 MCP Play 확인 기록은 CLAUDE.md 8.3).
- 판정 기준: **재사용** = 문서의 최소 형태를 이미 갖춤 / **수정** = 뼈대는 있으나 문서 구조(Outcome·Clue·슬롯·층 경계)와 다름 / **신규** = 해당 코드 없음 / **확인 필요** = 뒤 단계 범위라 지금 판정하지 않음.

**모듈 대응과 판정** — 1층

| ID | 스크립트 | 판정 | 근거 |
|---|---|---|---|
| N1 지형·맵 | `World/WorldGenerator`, `TileData`, `TileType`, `WorldSprites`, `ResourceOverlayManager`(표시), `AStarPathfinder`(경로) | 재사용 | 200×200, 지형 7종(`TileType` — 강·해안 포함), 시드 사용(`WorldGenerator`) |
| N2 눈에 띄는 장소 | 없음 | 신규 | 샘·동굴·큰 나무 배치·이름이 없음(grep 0건). 지금 장소는 `GodManager.SanctumPosition`(시작 지점) 한 곳뿐 |
| N3 시간·계절 | `Simulation/SimulationClock`, `TimeControl` | 수정 | 하루 15초·Tick 0.5초·멈춤/배속 있음. 계절·낮밤 없음(grep `Season`/`Night` 0건) |
| N4 자원 | `World/WildFoodRegenSystem`, `WildFoodConfig`, `Tribe.StoredFood/Grain/Wood/Stone/Ore`, `Society/FoodDecaySystem`(3단계) | 수정 | 고기가 야생 식량에 합쳐짐(`AnimalSpecies.Meat` "고기(=야생 식량)"), 계절별 재생 없음 |
| N5 동물 | `Unit/Animal`, `AnimalManager`, `AnimalSpeciesConfig`, `AnimalViewManager` | 수정 | 도주 거리(`FleeRadius`)·배회 반경·속도 있음. 무리 크기·활동 시간·먹이 관계·위험도 없음. 종 데이터에 `BeliefTags`(2층)와 `MinDivinityRank`(3층)가 섞임. 종은 사슴·늑대·새 |
| N6 위협·재해 | `Simulation/CrisisSystem`, `CrisisConfig` | 수정 | 예고 → 6일 접근 → 습격 있음. 막는 판정(`Avert`)이 믿음을 직접 쓰고(아래 3-2), 3층 빙의 판정과 한 클래스에 있음 |
| N7 사람: 필요와 행동 | `Jobs/JobAssignmentSystem`, `Job`, `JobManager`, `JobType`, `JobStatus`, `BehaviorConfig`, `Unit/Human`(몸), `HumanManager`, `HumanMovementSystem`, `HumanState`, `SurvivalConfig`, `HumanActivityLabelManager`, `HumanViewManager`, `Society/TribeManager`(식량 소비·굶주림) | 수정 | Utility 점수·피로·굶주림 있음. 사냥 실패는 추격 시간 초과뿐(`ProcessHunt` — 확률 없음), 채집 실패 없음. 2층 가중치를 슬롯이 아니라 직접 읽음(3-1). `WorkPriorityManager`는 옛 방식이라 확인 필요 |
| N8 생애·친족 | `Unit/Human`(`MotherId`/`FatherId`), `Society/PopulationGrowthSystem`, `Unit/HumanNames` | 수정 | 부모·출생 있음. 배우자 없음. 죽은 사람은 `HumanManager.Humans`에 `IsAlive == false`로 남지만 따로 기록하는 구조는 없음 |
| N9 질병 | `Society/DiseaseSystem`, `DiseasePolicy` | 수정 | 감염·회복·죽음(확률) 있음. 원인(상한 고기) 없음. 숙고·믿음을 직접 호출(3-1) |
| N10 지각·목격 | `Jobs/SignPerception`, `AwarenessSystem.ForEachWitness`(목격자 반경) | 수정 | 종 규칙 위반(도주 거리 안 접근·따라붙음)을 보는 구조는 문서와 같음. 그러나 `SignPerception.Observe`가 **작업 Tick마다** 판정해, 짐승이 도주 거리 안에 머문 시간만큼 이상함 값이 쌓임(문서가 피하려는 체류 시간 방식). 쿨다운·습관화 없음. 처음 들어간 장소·위기 중 시점 없음 |
| N11 사건 기록 | `Core/SimulationEvent`, `SimulationEventLog`, `SimulationEventType`, `SimulationEventLogConfig` | 수정 | 구조화 로그(날·종류·부족·인물·개입·해석·변화) 있음. `Outcome`(영역·좋음/나쁨·중요도·목격자)·`Clue` 구조와 `OnOutcomeRecorded`/`OnClueRecorded` 이벤트 없음 |
| N12 정착지·건물 | `Society/Settlement`, `SettlementManager`, `SettlementViewManager`, `Building`, `BuildingManager`, `BuildingType`, `BuildingMaterial`, `BuildingMaterialCatalog`, `BuildingPlannerSystem`, `BuildingPlannerConfig`, `BuildingViewManager` | 재사용 | Tribe가 소유(`TribeManager.AttachSettlement`), 자율 건설. 문서 최소형(고정 배치)보다 앞서 있음 |
| N13 계산·표현 분리 | 없음 | 신규(3단계) | 타 부족 수치 운영(`RivalTribeSystem`)이 비슷한 형태로만 있음 |

**모듈 대응과 판정** — 2A 구조

| ID | 스크립트 | 판정 | 근거 |
|---|---|---|---|
| H1 생계 방식 | `Society/DeliberationSystem`(곡물 발견 숙고), `FarmProductionSystem`, `FarmingConfig` | 수정 | 숙고(선택지·기한) 있음. 슬롯의 질문·답 구조와 1층 조건(강가 평지·사냥감 감소) 판정 없음 |
| H2 정주 | 없음 | 신규(3단계) | |
| H3 잉여와 분배 | `BeliefSystem.CheckPlenty`(잉여 → 믿음), `TribeManager.ApplyAuthorityGain`(잉여 → 권위) | 신규 | 잉여 판정만 있고 분배 규칙(나눔·축적·바침) 없음 |
| H4 권위와 지도자 | `Society/LeadershipSystem`, `SuccessionSystem`, `TrustConfig`, `TraitsAuthorityConfig`, `FigureSystem`, `FigureConfig`, `Unit/Human`(Trust·Authority·Role·Figure), `HumanRole`, `HumanTalent` | 수정 | 신뢰로 선정·도전·계승·인물 출현 있음. 정당성 근거를 슬롯 답으로 두는 구조 없음 — 계승은 `SuccessionByStrength/Age/Omen` 믿음 강도로 판정 |
| H5 집단 상태 | `Tribe.Satisfaction`, 성향 3축 | 신규 | 자립도·권력 집중도·결정 실행도·집단 협력도 없음(grep `Autonomy` 0건) |
| H6 씨족 통합 | `Society/Clan`, `ClanSystem`, `ClanConfig`, `SplitSystem` | 확인 필요(6단계) | 씨족·불만·분열 있음 |
| H7 가문과 신분 | `FigureSystem`(`BirthRight`·`MeritRecognized` 믿음) | 확인 필요(6단계) | |
| H8 외부 집단 | `Society/RivalTribeSystem`, `RivalConfig`, `RivalTribeViewManager`, `TribeRelationState` | 수정 | 같은 Tribe 구조·관계·회유·정복·흡수 있음. "그들은 우리인가" 슬롯 없음 |
| H9 국가 | `Society/CrossroadsSystem`, `CrossroadsConfig`, `SocialSystem`, `Federation`·`FederationManager`(휴면) | 수정 | 사회 체제 갈림길(임시 4체제) 있음. 체제 지도(권력 분산 × 정당성 근거) 없음 |

**모듈 대응과 판정** — 2B 의미

| ID | 스크립트 | 판정 | 근거 |
|---|---|---|---|
| S1 기대 | 없음 | 신규 | `foodHope` 같은 기대 값 없음 |
| S2 믿음 형성 | `Society/BeliefSystem.BirthOrConfirm`, `BeliefConfig.FindByOrigin`, `BeliefContentDefinition`(`BeliefOrigin`), `Simulation/AwarenessSystem`(이상한 경험 → 알아차림 → 첫 믿음) | 수정 | 믿음이 "계기(`BeliefOrigin`) + 개입 태그" 표로 정해짐. 기대 위반 × 중요도, Clue의 salience × 해석 틀로 공을 고르는 구조 없음 — 공이 갈 대상이 개입 종류로 고정됨 |
| S3 공유·승격 | `BeliefSystem.SpreadSharing`, `Human.Belief`, `BeliefContent.Scope`/`ClanId` | 수정 | 공유 깊이 확산 있음. 목격자 수를 강도에 곱하지 않음. 부족 범위 믿음이 바로 생김(승격 단계 없음) |
| S4 규범 | `BeliefContentDefinition.jobBonusType/jobBonus`, `Tribe.GetBeliefJobBonus` | 수정 | 믿음 → 행동 가중치 있음. "해치지 않음 / 피함" 규범 형태 없고, 2A를 거치지 않고 N7이 직접 읽음 |
| S5 믿음의 시험 | `BeliefSystem`(확인·망각·충돌·`Betray`) | 수정 | 확인·배신 있음. 각 시스템이 계기별로 호출함 — Clue로 들어온 Outcome 경로가 아님 |
| S6 숙고 | `Society/Deliberation`, `DeliberationSystem`, `DeliberationConfig`, `Core/DeliberationLean`, `UI/DeliberationUI` | 수정 | 선택지·자연 점수·기울기·기한·권위 강행 있음. S8 위로 옮길 후보 |
| S7 계보와 메아리 | `BeliefContent.Id/ParentId`, `SimulationEvent` | 재사용(기록) / 메아리 신규 | 흡수·분열로 옮긴 믿음이 부모 ID를 남김. 메아리 없음 |
| S8 의미 슬롯 | 없음 | 신규 | `Deliberation`(질문·후보·점수·시한)이 가장 가까운 구조 — 재사용 검토 대상 |

**모듈 대응과 판정** — 3층

| ID | 스크립트 | 판정 | 근거 |
|---|---|---|---|
| D1 믿음 자원 | `Simulation/GodManager`, `GodConfig`, `Tribe.BeliefPool`, `BeliefConfig.baseBeliefPerDay` | 재사용 | 하루 회복·개입 소모 있음. 시련 보상이 직접 더하는 부분은 3-2 |
| D2 빙의 | `Simulation/PossessionSystem`, `AnimalManager`(빙의 이동·무리 따라감), `Unit/HuntSignViewManager`, `World/UnitSelector`, `MapInteractionModeController` | 수정 | 이동 조작·신격 제한·사냥당하면 손실 있음. 몸짓 없음. 빙의 여부가 Clue 표시(`divineInvolved`)가 아니라 1층 판정·귀인에서 숨은 값으로 읽힘(3-2) |
| D3 꿈 | `Simulation/DreamSystem`, `Unit/DreamEmotion`, `JobAssignmentSystem` 꿈 가중치 | 수정 | 감정 4종·다음날 효과 있음. "꿈에서 본 대상"을 Clue 후보로 넣는 경로 없음 |
| D4 효율 보정 | `GodManager.GetCost`, `Tribe.GetEffectMultiplier`, `BeliefContentDefinition.matching*` | 재사용 | 믿음 태그를 읽기만 함 |
| D5 위기 UI | `UI/CrisisClockUI`, `Simulation/UrgentEventSystem`, `UrgentEventConfig`, `World/WorldEffectsManager`, `UI/GameOverUI` | 재사용 / 슬롯 시한 표시 신규 | 위기 시계·긴급 멈춤·맵 연출 있음 |
| D6 플레이어의 시야 | `World/FogOfWar`, 안개 필터(`UnitSelector`·`MinimapUI`·`AnimalViewManager`·`HumanViewManager`), `DeliberationUI` 마음의 해상도 | 재사용 | 2단계 이후 선택 항목인데 켜져 있음. 마음의 해상도는 숙고 창만 |
| D7 가호 | `Simulation/BlessingSystem`, `BlessingConfig`, `Unit/BlessingKind` | 수정 | 능력 상승·결과 판정 있음. 성공·실패 때 믿음을 직접 생성·배신(3-2) |
| D8 응답과 침묵 | 없음 | 신규(4단계) | |
| D9 신탁 | `Simulation/OracleSystem`, `OracleConfig`, `OracleTypes` | 수정 | 해석 테이블·실현 판정 있음. 믿음·신뢰·권위·공유 깊이를 직접 바꿈(3-2) |
| D10 대가와 방관 | `SimulationEvent.Intervention`(개입 기록) | 확인 필요 | 기록은 있음. 시대 넘기기·회고 없음 |
| D11 목표·시련 | `Simulation/TrialSystem`, `TrialBoardSystem`, `DivinitySystem`, `DivinityConfig` | 수정 | 시련·신격·권능 있음. 보상이 `GodManager.AddBelief`로 믿음을 직접 더함 |
| D12 읽기 도구 | `UI/GodUI`(공통된 믿음 창), `EventFeedUI`, `CrossroadsUI`(연대기·그 문명이 믿은 것), `UnitInfoUI` | 수정 | 믿음 목록·출처·연대기 있음. 계보를 거슬러 가는 기원 추적 UI 없음 |
| D13 국가 이후 수단 | 없음 | 신규(6단계) | |

**모듈에 들지 않는 스크립트**: `Core/KoreanText`, `SimulationIds`, `BeliefTag`(2B 공유 타입), `DivineInterventionType`(3층 타입인데 1층 로그가 씀), `PendingEvent` / `Simulation/SimulationManager`(시작 부족 생성·배선 — 세 층이 섞임), `M0ScenarioSetup`·`M0ScenarioConfig`(초기 배치 — N1·N4·N5 + D1 거점), `EventQueueManager`·`UI/EventModalUI`(쓰지 않음), `Jobs/WorkPriorityManager`(옛 우선순위, 확인 필요) / `UI/SimulationHud`, `ResourceBarUI`, `DebugOverlayUI`, `UITheme`, `UIStyleConfig`, `UIStyleProvider`, `UIIcons` / `World/CameraController`, `MapInteractionMode`, `WorldNameplate`, `WorldVisualConfig`.

**여러 층에 걸친 스크립트**

| 스크립트 | 걸친 모듈 |
|---|---|
| `Jobs/JobAssignmentSystem` | N7 + S4(믿음 가중치) + D2·D3·D7·D9(빙의·꿈·가호·신탁 효과) |
| `Unit/Human` | N7·N8(몸·친족) + H4(신뢰·권위·역할·인물) + S3(공유 깊이·이상한 경험) |
| `Society/Tribe` | N4(자원) + H4·H5(지도자·성향·만족) + S2·S3(믿음 내용) + D1(믿음 자원) |
| `Society/TribeManager` | N7(굶주림) + H4(권위 증가) + D3(꿈 배율·지도자 여부) |
| `Simulation/AwarenessSystem` | N10(목격) + S2(알아차림 → 믿음) + D2·D3(귀인) |
| `Simulation/CrisisSystem` | N6 + D2(막는 판정) + S2(믿음 생성) |
| `Unit/AnimalSpeciesConfig` | N5 + S2(믿음 태그) + D2(빙의 신격) |
| `Society/DiseaseSystem` | N9 + S6(숙고) + S2(믿음) + H4(권위) |
| `Society/BeliefSystem` | S2·S3·S5 + H3(잉여 판정) + D1(믿음 자원) |
| `Society/DeliberationSystem` | S6 + H1(곡물 숙고) + H4(권위 강행) |
| `Simulation/OracleSystem` | D9 + H4(해석자 역할) + S2·S5 |
| `Simulation/BlessingSystem` | D7 + H4(신뢰·권위) + S2·S5 |
| `Society/RivalTribeSystem` | H8 + S2·S5 |
| `Simulation/SimulationManager` | 시작 부족·사람·믿음 생성 |

**판정 합계** (43개 모듈): 재사용 7(N1, N12, S7 기록, D1, D4, D5, D6) / 수정 24 / 신규 9(N2, N13, H2, H3, H5, S1, S8, D8, D13) / 확인 필요 3(H6, H7, D10).

**3-1. 1층이 2층을 직접 참조하는 곳** (문서 규칙 2 "1층은 2층을 참조하지 않는다")
- `JobAssignmentSystem` 일 점수: `Tribe.GetBeliefJobBonus`(믿음 내용), `Tribe.ActiveOracle`/`OracleStrength`(신탁), `GetSignPerceptionMultiplier`의 `Human.IsBeliever`·`Tribe.GetEffectMultiplier`, `GetDreamStrength` → `TribeManager.GetDreamStrength`(지도자 여부·꿈 믿음 배율). `IBehaviorModifier` 같은 인터페이스는 프로젝트에 하나도 없다.
- `TribeManager.ApplyAuthorityGain`: 식량·굶주림(1층) 처리 안에서 지도자 권위(2층)를 올린다.
- `DiseaseSystem`: 질병(1층)이 `DeliberationSystem.TryStart`, `BeliefSystem.BirthOrConfirm`, `ChangeAuthority`를 이벤트 없이 직접 호출한다.
- `HumanViewManager`: 표시 색에 `IsBeliever`(뷰라 영향 작음).
- 구조: `Human`에 몸과 2층 값이 함께 있다(CLAUDE.md 7절이 의도한 개인 값). `AnimalSpeciesConfig`에 믿음 태그·신격이 있다.
- 2층을 참조하지 않는 1층 코드: `WorldGenerator`, `WildFoodRegenSystem`, `HumanManager`, `HumanMovementSystem`, `AnimalManager`, `FarmProductionSystem`, `FoodDecaySystem`, `ToolProgressionSystem`, `PopulationGrowthSystem`, `BuildingPlannerSystem`, `BuildingManager`, `SettlementManager`(grep 기준).

**3-2. 플레이어 개입 코드가 믿음·인식 값을 직접 바꾸는 곳** (문서 규칙 1 "3층은 후보만 넣고 믿음 쓰기 API는 열지 않는다")
- **빙의 → 인식 경로 (문서가 찾으라고 한 근접 시간 방식)**: 근접 시간으로 플레이어 인식(`Human.Belief`·`StrangeExperience`)을 **바로** 올리는 코드는 없다. 대신 다음 사슬이 있다. ① `SignPerception.Observe`가 도주 거리 안에 머문 Tick마다 이상함 값을 올린다(체류 시간) → ② 알아채면 따라간다 → ③ `JobAssignmentSystem.ProcessFollowSign`(1080행)이 따라가는 짐승이 **빙의 중일 때만**(`sign.IsPossessed`) `LastFollowedSignTime`을 기록한다 → ④ 그 뒤 사냥하면 `AwarenessSystem.ClassifyHunt`가 "이끈 사냥"으로 보고 이상한 경험·알아차림을 올린다. ③은 사람이 볼 수 없는 값으로 1층이 판정하는 곳이다.
- `AwarenessSystem.ClassifyHunt` 116행: 잡힌 짐승의 무리가 최근 빙의됐는지(`WasHerdPossessedWithin`)로 사냥꾼·목격자의 이상한 경험을 올린다 — 숨은 값으로 귀인한다.
- `CrisisSystem.Avert`(258~262행): 늑대가 40칸 밖으로 나가는 순간 `AddBelief` + `BirthOrConfirm`. 사람들이 봤는지 보지 않는다(6.1 결정과도 다름, CLAUDE.md 8.3에 기록됨).
- `BlessingSystem.Succeed/Fail`: 결과(식량을 거둬 옴·실패)가 있을 때만 바뀌어 순서는 맞지만, 3층 코드가 `BirthOrConfirm`/`Betray`/`ChangeTrust`/`ChangeAuthority`를 직접 부른다.
- `OracleSystem`: 실현·빗나감 때 `AddBelief`·`BirthOrConfirm`·`Betray`·`ChangeTrust`·`ChangeAuthority` 직접 호출(447~496행). 해석자 탄생 때 공유 깊이를 60으로 직접 설정(381행).
- `TrialSystem`(120행), `TrialBoardSystem`(257행), `DivinitySystem`(185행): 시련 보상으로 `GodManager.AddBelief` — 부족 믿음을 직접 더한다(`GodManager.AddBelief`가 쓰기 API를 3층에 열어 둔 곳).
- `PossessionSystem`(272행): 빙의한 동물이 사냥당하면 `TrySpend`로 믿음 차감 — 개입 비용 성격이라 확인 필요.
- 위반이 아닌 것: `DreamSystem`(보낼 때 비용만 씀, 인식은 결과 뒤 `AwarenessSystem`), `SignPerception`(`IsPossessed`를 읽지 않음), `GodManager.GetCost`(읽기만).

**왜 이렇게 했는가**
- 모듈 판정은 문서 "처음 만들 것(최소 형태)" 칸과 코드에 있는 것을 대조했다. 이미 뒤 단계까지 있는 것(N12 자율 건설 등)은 재사용으로 두었다(구현 원칙 2 "지우지 않는다").
- 숙고(`Deliberation`)를 S8 의미 슬롯의 재사용 후보로 적었다 — 질문·후보·점수·시한·기울기가 이미 있어서, 처음부터 만들기보다 옮기는 쪽이 적게 든다. 다만 답이 굳어 2A에 값을 남기는 구조는 없다.

**확인할 것 (사용자)**
- 문서 코드 구조 규칙 6의 namespace(`CivSim.Nature` 등)는 CLAUDE.md 13절 "`CivilizationSim.<폴더명>`"과 다르다 — 어느 쪽을 따를지.
- 다음 작업(문서 "작업 순서" 2번 — 층 사이 약속의 뼈대)은 CLAUDE.md 4절의 현재 단계(1단계: 결정 반영 수정 → 검증 플레이)와 순서를 정해야 한다.

## 2026-11-06 — 3계층 순서 결정, 층 사이 약속의 뼈대(1층 쪽)

**결정** (사용자)
- 작업 순서: 층 사이 약속의 뼈대 → **1층 계열부터 완성** → 3층 시험용 → 2층. 1단계 검증 플레이(사람)는 1층을 마친 뒤로.
- namespace는 "더 좋은 쪽으로" 맡김 → `CivilizationSim.<폴더명>`을 그대로 두기로 했다.

**왜 namespace를 바꾸지 않았는가**
- 3계층 문서 규칙 6의 층별 namespace(`CivSim.Nature` 등)는 층을 이름으로 표시할 뿐 의존을 막지 못한다 — 다른 namespace도 `using` 한 줄이면 참조된다. 막으려면 asmdef가 필요하다(문서 미정 항목).
- 141개 파일이 모두 지금 규칙을 지키고 있고, 바꾸려면 전부 고쳐야 한다. `JobAssignmentSystem`·`Human`·`Tribe`처럼 여러 층에 걸친 스크립트는 하나의 층 이름을 붙일 수도 없다 — 쪼개기 전까지 이름이 실제와 어긋난다.
- 대신 층은 클래스 요약 주석의 모듈 ID로 적고, 의존 방향은 0단계 점검처럼 grep으로 확인한다.

**한 일**
- 신규 `Core/Outcome.cs`: `OutcomeDomain`(Food·Health·Safety), `ClueKind`(Animal·Place·Dead·Object), `Clue`(struct), `Outcome`(class — 목록 필드가 있어 struct 대신).
- 신규 `Core/OutcomeLog.cs`: `Record`/`RecordClue` → `OutcomeRecorded`/`ClueRecorded` 이벤트, 최근 기록 보관, Console 한 줄 출력. `SimulationManager.Outcomes`가 하나 가짐(씬 배선 없음).
- 신규 `Jobs/IBehaviorModifier.cs`: `GetWeight(사람, 일, 대상)`. `JobAssignmentSystem.AddBehaviorModifier/RemoveBehaviorModifier`, `GetScoreModifier` 끝에서 합산. 등록된 것이 없으면 0 — 기존 점수는 그대로.
- `JobAssignmentSystem`: 사냥 성공(`CompleteHunt`)·실패(추격 시간 초과) 때 `RecordHuntOutcome` — 겪은 사람, 목격자(반경 6칸 같은 부족), 중요도(굶주림 0.8 / 평소 0.4), 개입 관여 표시.
- Config: `BehaviorConfig` "사건 기록(Outcome)" 칸 3개, `SimulationEventLogConfig.logOutcomesToConsole`(코드 기본값·에셋 둘 다).

**왜 이렇게 했는가**
- `Outcome`·`Clue`·`OutcomeLog`는 모든 층이 쓰는 형식이라 `Core`에, `IBehaviorModifier`는 받는 쪽인 1층(`Jobs`)에 뒀다 — 2층이 1층 인터페이스를 구현하게 되어 의존이 2층 → 1층으로만 생긴다.
- `OutcomeLog`를 MonoBehaviour로 만들지 않았다 — 씬 배선이 늘지 않고, 이미 모든 시스템이 찾는 `SimulationManager`에서 얻을 수 있다.
- 연대기 로그(`SimulationEventLog`)에 필드를 더하지 않고 따로 뒀다 — 연대기 문장은 플레이어가 읽는 것이고 Outcome은 2층 입력이라, 한쪽을 바꿀 때 다른 쪽이 흔들리지 않게.
- `DivineInvolved`는 문서상 3층이 남기는 표시지만 그 경로가 아직 없어 임시로 1층이 판정한다(ReviewList [결정]). 1층 판단에는 쓰지 않는다.

**확인** (Play, MCP)
- 컴파일 에러 0. 새 형식 로드, Config 값(목격 6, 중요도 0.4/0.8, Console 켜짐) 에디터에서 읽힘. 등록된 행동 가중치 0개.
- 사슴 무리 중심을 정착지 옆으로 옮기고 3배속: 9일째 사냥 1건 → 사건 로그 사냥 1건과 Outcome 1건이 일치. Console `[Outcome] 9일째, 미르가 사슴 사냥에 성공했다(식량 +25). [Food 좋음, 중요도 0.4, 목격 2명] 직전에 본 것: 없음`.
- 실패 문장은 추격 시간 초과를 기다리지 않고 `RecordHuntOutcome`을 직접 불러 확인: `13일째, 다온이 사슴 사냥에 실패했다. [Food 나쁨, 중요도 0.8, …]`. **실제 추격 시간 초과로 실패 Outcome이 나는 것은 아직 보지 않았다.** Console 에러 0.

**막힌 점·해결**
- 처음 40초 동안 사냥이 없었다 — 위기 예고 긴급 이벤트가 게임을 멈춰 두었고(`timeScale 0`), 옮긴 사슴은 무리 중심(`AnimalManager.herdAnchors`)으로 돌아갔다. 중심까지 옮기고 `TimeControl.SetSpeed`로 풀어 해결.

## 2026-11-06 — 이정표형 믿음 13종 삭제

**한 일**
- 사용자 판단: "곳간이 굶주림을 이긴다", "씨족의 피가 이어졌다" 같은 믿음은 표현이 어색하고 정보만 늘린다. 믿음 31종을 생기는 길로 나눠(이정표 자동형 13 / 숙고 결정형 10 / 개입 결과형 8) 사용자가 **이정표 자동형 13종을 코드·에셋째 지우기**로 정했다.
- 지운 믿음: 곳간이 굶주림을 이긴다(첫 창고), 한 불가에 모인 자는 한 식구다(첫 거처), 손재주 있는 자가 귀하다(도구 단계), 씨족은 피로 묶인다(씨족 아이 출생), 죽은 자는 지켜본다(첫 죽음), 나누는 자가 존경받는다(잉여 5일), 믿을 만한 자를 따른다(지도자 교체), 공을 세운 자가 높아진다(인물 인정), 신분은 타고난다(인물의 아이), 함께 견디면 굶주림도 지나간다(굶주림 넘김), 강한 자가 먼저 갖는다(정복 승리), 찾아온 자를 해치지 않는다(회유 흡수), 낯선 이도 새것을 가져온다(흡수).
- 코드: `BeliefOrigin` 13개 삭제(남은 16개는 번호 명시). `BeliefSystem`의 건물·도구·지도자 교체 구독과 첫 죽음·잉여 판정 삭제, 굶주림 넘김은 믿음 자원(+10)과 기록만 남기고 `HungerOvercome` 이벤트 추가. `ClanSystem` 출생 구독 삭제. `FigureSystem` 인정 기준 = `RecognitionFame` 고정(믿음 보정 삭제). `RivalTribeSystem` 회유 관계 보너스·정복 믿음·패배 시 배신·흡수 믿음 삭제. `TrialBoardSystem` "굶주림을 함께 넘기게 하라"는 `HungerOvercome`을 받고, "평화롭게 받아들이게 하라" 조건은 무력 50 이상만. `CrossroadsSystem` 바탕 믿음이 없는 길도 처리.
- Config: `BeliefConfig.plentyFoodPerPerson/plentyDays`, `FigureConfig.beliefThresholdShift` 삭제(코드·에셋). `BeliefConfig.definitions` 31 → 18, `RivalConfig.beliefPool` 10 → 6, `CrossroadsConfig` 전사 추장제 바탕 = "강한 자가 다스린다"만, 씨족 연합 바탕 없음(결속 40으로만 열림).
- 에셋 13개는 `AssetDatabase.DeleteAsset`으로 지웠다(.meta 함께).

**왜 이렇게 했는가**
- 3계층 문서는 믿음이 "기대가 어긋난 중요한 일 → 직전에 본 것에 공"(S2)으로 생기게 한다. 이정표형은 그 과정 없이 사건 종류 하나로 생겨, 플레이어가 왜 생겼는지 볼 수 없었다. 플레이어가 개입하지 않아도 생기는 믿음은 S2로 다시 만든다.
- 숙고 결정형·개입 결과형은 남겼다 — 부족이 고른 결과와 플레이어 개입의 결과라 핵심 순환(개입 → 해석 → 믿음)에 속한다.
- 굶주림 넘김의 믿음 자원 증가는 지우지 않았다 — CLAUDE.md 5절 "함께 넘긴 위기"는 믿음 문장이 아니라 믿음 크기 규칙이다.
- enum 항목을 빼면 뒤 항목 번호가 밀려 남은 에셋의 계기가 바뀐다 → 남은 항목에 원래 번호를 명시했다.

**영향**
- 잠금 방지 탈출구 4(정복 실패 → "강한 자가 먼저 갖는다"의 배신)가 사라졌다. 대신 그 믿음이 만들던 고착(정복 → 믿음 확인 → 다시 정복)도 사라졌다. 남은 고착 경로는 무력 성향(이기면 +5 → 전투력 ↑) — 시련판의 "평화롭게 받아들이게 하라"(무력 50 이상)가 그 탈출구다.
- 씨족 연합은 결속 성향으로만 열린다. 인물 인정 기준은 믿음과 무관하게 명성 35.

**확인** (Play, MCP)
- 컴파일 에러 0. 남은 에셋 18개가 모두 원래 계기로 읽힘. 갈림길 바탕 믿음 수: 전사 추장제 1 / 씨족 연합 0 / 장로 회의 1 / 해석자 통치 2. `HungerOvercome` 구독자 1(시련판).
- 3배속 13일: 4일째 창고, 6일째 거주지가 섰지만 믿음은 생기지 않음. 타 부족 시작 믿음은 줄어든 후보 안에서만.
- 굶주림 넘김은 `UpdateCrisis`를 직접 불러 확인: 믿음 42 → 52, 믿음 내용 0 → 0, 기록 "5일의 굶주림이 지나갔다…", 이벤트 발생. 실제 굶주림을 넘기는 장면은 보지 않았다. Console 에러·경고 0.

## 2026-11-09 — N11 Outcome을 내는 곳 늘리기

**한 일**
- 위기(습격 피해·피해 없음·막음), 죽음(굶주림·열병·전쟁), 채집·수확이 Outcome을 낸다. 사냥까지 모두 `SimulationManager.RecordOutcome(outcome, 자리)` 한 경로를 지난다.
- 목격 반경을 `BehaviorConfig`에서 `SimulationEventLogConfig`로 옮겼다(코드·에셋). 죽음 중요도(`SimulationEventLogConfig`), 채집 중요도(`BehaviorConfig`), 위기 중요도(`CrisisConfig`)를 추가했다.
- 문서 불일치 정리: `CLAUDE.md` 8번 기준 커밋과 8.1, `Progress.md` 단계 설명, 3계층 문서의 0단계 점검 체크.

**왜 이렇게 했는가**
- 목격자 계산이 `JobAssignmentSystem`에만 있었다. 위기·죽음은 다른 시스템에서 나오므로 사람 목록을 가진 `SimulationManager`로 올렸다. 시스템마다 복사하거나 새 MonoBehaviour로 이벤트를 모으는 방법은, 복사본이 갈라지거나 씬 배선이 늘어 택하지 않았다.
- 습격으로 죽은 사람에게 죽음 Outcome을 따로 내면 S1·S2가 같은 일을 두 번 받는다 → 위기 Outcome의 `Involved`에만 넣었다.
- 막음의 목격자는 마을이 아니라 무리가 있던 자리로 센다. 6.1 결정("보는 앞에서 일어난 호의적인 사건일 때만 믿음")을 2층이 판단할 수 있게 사실대로 넘긴다.

**확인** (Play, MCP)
- 컴파일 에러 0, Console 에러 0. 에셋 값이 코드로 읽힘(반경 6, 죽음 1, 채집 0.1/0.5, 위기 1/0.8).
- 8배속 자연 진행: 8일 동안 채집 Outcome 12건, 굶주릴 때 중요도 0.5 / 평소 0.1, 목격 0~4명.
- 위기·죽음·사냥은 리플렉션으로 실제 메서드를 호출해 확인: 습격 피해(나쁨 1.0, 겪은 사람 1, 목격 4), 두려움의 꿈(좋음 0.8, 개입 관여), 막음(좋음 0.8, 개입 관여, 목격 0), 열병·굶주림·전쟁 죽음 문장과 영역, 사냥 성공·실패.
- 수확(`Farm`)은 채집과 같은 메서드를 쓰지만 이번 진행에서 일어나지 않아 호출을 보지 못했다.

## 2026-11-09 — 창이 올라올 때 카메라가 끌려가지 않게

**한 일**
- 엣지 스크롤에 켜짐 상태(`CameraController.edgeScrollArmed`)를 두었다. 포커스를 잃으면 꺼지고, 포커스를 얻은 뒤 빌드에서는 마우스가 게임 화면에 들어오면, Editor에서는 게임 화면을 클릭하면 켜진다.

**왜 이렇게 했는가**
- 다른 프로그램을 쓰는 중 MCP 작업으로 Unity 창이 올라오면 `Application.isFocused`가 참이 되고, 마우스가 창 밖이면 "창 밖 = 가장 가까운 가장자리" 규칙으로 카메라가 움직였다.
- 창 밖 스크롤 결정(6.1)은 유지해야 해서, 스크롤 자체를 막지 않고 시작 조건만 두었다.

**막힌 점·해결**
- 처음에는 "마우스가 화면에 한 번 들어오면 켠다"로 만들었다. Play 진입 직후 좌표가 (762, 1079)로 화면 안으로 읽혀 바로 켜졌고, 카메라가 (140, 78)에서 (177, 12)까지 끌려갔다. Editor에서만 생기는 일이라 Editor에 한해 클릭을 조건으로 더했다.

**확인** (Play, MCP)
- 컴파일 에러 0, Console 에러 0. 15초 프레임 측정: 포커스 있음 + 마우스 창 밖 1,047프레임에서 켜짐 0프레임, 카메라 이동 0.000.
- 실제 마우스 클릭으로 켜지는 것과 빌드에서의 동작은 확인하지 않았다.

## 2026-11-09 — N10 지각: 체류 시간 누적을 사건 단위로

**한 일**
- `SignPerception`의 이상함 값이 Tick마다 오르지 않고 사건으로만 오른다. 사건은 신호가 나타나 2 Tick 이어질 때 한 번이고, 쿨다운 3초, 습관화(×0.8, 최대 4번, 20초 뒤 풀림)가 있다. 신호가 이어지는 동안 값은 유지되고 끊기면 준다.
- 사건마다 `Clue`를 낸다(`JobAssignmentSystem.HandleSignCueEvent`). `OutcomeLog`가 사람별 최근 Clue를 들고 있다가 `RecordOutcome`에서 겪은 사람·본 사람의 것을 Outcome에 채운다(30초 창, 같은 대상은 하나).
- `signApproachScore`·`signTrailScore`의 뜻이 Tick당 점수에서 사건당 점수로 바뀌어 60·52로 올렸다.

**왜 이렇게 했는가**
- 3계층 N10: 근접 시간을 쓰지 않는다. "곁에 오래 세워 둔 동물"이 값을 채우면 빙의가 "새를 사람 근처에 두기"가 된다.
- 신호가 이어지는 동안 값을 유지한 이유: 감쇠를 그대로 두면 따라가는 사람 앞의 새가 사건 없이 값이 떨어져, 플레이어가 이끄는 중에 따라가기가 끊긴다.
- 확인 2 Tick을 둔 이유: 사건 점수가 커서, 도주 거리 안에 잠깐 든 보통 새 하나가 곧바로 `?`를 띄우게 된다. 동물 판단 주기 0.4초 안에 달아나므로 2 Tick이면 걸러진다.
- 습관화는 "신호를 보이지 않은 시간"으로 푼다. "마지막 사건 뒤 시간"으로 풀면 세워 둔 동물이 습관화가 풀려 다시 사건을 만든다.

**막힌 점·해결**
- 시험에서 `PossessInput`을 넣어도 새가 움직이지 않았다 — `PossessionSystem`이 매 프레임 키보드 입력으로 덮어쓴다. 새 위치를 직접 옮겨 이끄는 상황을 재현했다.

**확인** (컴파일 에러 0, Console 에러 0)
- 규칙 시험(에셋 값, 위치 직접 입력): 세워 둠 200 Tick → 사건 1·알아챔 0·값 60 / 1 Tick 스침 10번 → 사건 0 / 들락날락 → 사건 3번·7초에 알아챔 / 40번 반복 → 사건 4번에서 멈춤 / 41 Tick 떨어진 뒤 → 세기 1로 풀림 / 걷는 사람 따라붙음 → 사건 1.
- Play(MCP, 빙의한 새를 코드로 이동): 굶주린 시작에서 약 4초에 알아챔, Clue 눈에 띔 0.80 → 0.64 → 0.51 → 0.41 후 멈춤, 채집 Outcome에 "직전에 본 것: 새". 따라가기 시작, 새가 1.6칸/초로 12초 이끄는 동안 값 100 유지, 빙의를 풀자 값이 줄어 약 14초 뒤 그만두고 다른 일로 감.
- 실제 키보드 조작으로는 플레이하지 않았다. 따라가다 사냥으로 이어지는 장면은 이번 시험에서 나오지 않았다.

## 2026-11-10 — N7 성공 확률, 작업 AI의 2층 직접 참조를 슬롯으로

**한 일**
- 사냥감에 따라붙어도 0.7 확률로만 잡고, 야생 식량 채집은 0.85 확률로만 거둔다. 사냥에 실패한 사람은 15초(1일) 동안 사냥에 나서지 않는다(`Human.HuntBlockedUntil`).
- `JobAssignmentSystem`에서 믿음 내용 보너스·신탁·꿈 세기(지도자·꿈 믿음)·`IsBeliever`·짐승 믿음 배율 읽기를 뺐다. 믿음 내용은 `BeliefSystem`, 신탁은 `OracleSystem`이 `IBehaviorModifier`로 걸고, 곱하는 값은 새 슬롯 `IBehaviorScale`로 `TribeManager`가 건다.
- `JobAssignmentSystem.oracleConfig` 필드를 지웠다. 씬에 저장된 그 값은 다음 씬 저장 때 사라진다(값은 `OracleSystem.config`와 같은 에셋이었다).

**왜 이렇게 했는가**
- 곱하는 값까지 `GetWeight`로 넣으면 2층이 1층의 기본 점수를 알아야 해서 슬롯을 나눴다.
- 실패 뒤 쉬는 시간이 없으면 바로 다시 쫓아서 실패가 곧 성공으로 덮이고, 신뢰 감소·실패 기록만 반복된다.
- 채집 빈손에는 `ResourceHarvested`를 내지 않는다 — 구독자(신뢰·명성·가호·신탁)가 "거둔 일"로 세면 안 된다.
- 성공 확률은 기본값 하나로 두었다. 종별 난이도는 N5, 재능·도구 영향은 결정이 필요해 넣지 않았다.

**막힌 점·해결**
- 처음 만든 믿음에 일 효과가 없어 믿음 보너스가 0으로만 비교됐다. `JobBonus`가 있는 정의로 믿음을 만들어 다시 비교했다.
- 40일 자연 진행에서 사냥이 0건이라 사냥 실패 경로가 돌지 않았다. 사슴 무리를 일부러 감지 반경 밖에 둔 `M0ScenarioConfig` 때문이라, 사슴을 옆에 두고 `ProcessHunt`를 직접 200번 돌렸다.

**확인** (컴파일 에러 0, Console 에러 0)
- 슬롯 대조(Play): 등록 2개·배율 슬롯 1개. 일 점수의 슬롯 몫이 예상값과 일치(신탁 사냥 1.500, 믿음 농경 0.250, 믿음 사냥 0.600). 꿈 세기 1.5 = `TribeManager.GetDreamStrength`, 슬롯을 비우면 1.0.
- 8배속 40일(개입 없음): 채집 90번 중 14번 빈손(16%), 빈손 Outcome 문장 확인, 자율 사냥 0건.
- `ProcessHunt` 200번: 성공 126·실패 74(63%, 설정 70%), 실패 74번 모두 재사냥 막힘. 막힌 동안 `TryAssignHuntJob` false, 풀리면 true.
- 실제 키보드 조작으로는 플레이하지 않았다.

## 2026-11-10 — N3 낮밤·계절

**한 일**
- `SimulationClock`에 계절 4개(`CurrentSeason`·`DayOfSeason`·`Year`·`SeasonChanged`)와 낮밤(`NightAmount`·`IsNight`)을 넣었다. 수치는 새 Config `TimeConfig`(계절 10일, 봄 시작, 밤 시작 0.7·페이드 0.1, 어둠 색)이고 `SimulationClock.timeConfig`에 연결해 씬을 저장했다.
- 위 띠에 계절을 보이고("봄 · 3일차"), 계절이 바뀌면 기록창에 남기며(`SimulationEventType.SeasonChanged`), 밤에는 `WorldEffectsManager`가 카메라가 보는 곳에 어둠을 덮는다(그리기 순서 48).

**왜 이렇게 했는가**
- 낮밤과 계절은 먼저 값과 표시만 만들었다. 계절이 재생량을 바꾸는 것은 N4의 범위이고, 밤에 사람이 일을 멈추는 규칙은 하루 15초에서 일의 양을 크게 바꾸는데 결정된 바가 없다.
- 새 MonoBehaviour를 만들지 않고 이미 씬에 있는 `SimulationClock`·`WorldEffectsManager`를 고쳐 씬 배선을 Config 참조 하나로 줄였다.
- 어둠을 안개(50) 아래에 둬서 미탐색 지역과 떠오르는 말은 어두워지지 않게 했다.

**막힌 점·해결**
- 어둠 알파 0.35는 Linear 색 공간에서 화면 밝기가 낮의 82%뿐이라 구분이 약했다. 0.5로 올려 73%가 됐다.
- 씬을 저장하면서 지금 코드에 없는 옛 직렬화 칸(`JobAssignmentSystem.oracleConfig` 등)이 함께 정리됐다. 연결이 바뀐 것은 `timeConfig` 하나다.

**확인** (컴파일 에러 0, Console 에러 0)
- 8배속 44일: 11·21·31·41일째에 여름·가을·겨울·봄으로 바뀌고 41일째에 2년째가 됨. 기록창 문장 4개. 어둠 켜짐이 `NightAmount`와 어긋난 프레임 0(7161프레임).
- 화면 밝기를 PNG 평균으로 비교: 한밤은 낮의 73%(R·G), 파랑 93%.
- 위 띠: 가장 긴 "가을 · 109일차"에서 칸 폭이 글자 폭 154에 맞게 늘어남, 띠 전체 1104/1920.
- 사람이 실제 화면으로 깜빡임을 본 적은 없다.

## 2026-11-10 — N4 고기·열매 분리, 계절별 재생

**한 일**
- `Tribe.StoredMeat`를 두고 사냥 고기를 따로 쌓는다. `StoredFood`는 열매다. `TotalFood`는 셋의 합이라 굶주림·잉여 판정 코드는 그대로다. 먹을 것은 `Tribe.ConsumeFood`로 덜어 내고 순서는 고기 → 열매 → 곡물이다.
- 고기 부패율 15%(`FoodDecayConfig`), 습격 피해에 고기 포함, 위 띠에 열매·고기 따로 표시.
- 열매 재생량을 계절별로 나눴다(`WildFoodConfig.GetRegenPerDay`, 봄 1·여름 2·가을 2·겨울 0).

**왜 이렇게 했는가**
- `StoredFood`를 쓰는 곳이 많아 열매의 뜻으로 그대로 두고 고기만 새 칸으로 뺐다. 합계 `TotalFood` 하나로 판정하는 구조라 판정 코드를 건드리지 않아도 됐다.
- 고기를 먼저 먹게 한 것은 가장 빨리 상하기 때문이다.

**확인** (컴파일 에러 0, Console 에러 0)
- 직접 호출: 3/3/3에서 4를 먹으면 고기 0·열매 2·곡물 3. 사냥 → 고기 +25·열매 +0, 문장 "고기 +25". 재생: 여름 +2, 가을 +2, 겨울 +0. 봄 +1은 시험에서 칸이 가득 차 있어 값을 직접 보지 못했다.
- 8배속 45일(개입 없음): 맵의 빈 열매 칸이 겨울에 6칸 유지, 봄에 0. 창고 d30 24 → d40 0. 채집 73번 중 빈손 8번. 굶어 죽음 0.

## 2026-11-10 — N5 동물 생태

**한 일**
- `AnimalSpecies`에 무리 크기·활동 시간·먹이·추격 속도·사냥 간격·위험도·봄 번식을 넣었다. 자연 무리는 활동 시간이 아니면 쉬고, 포식자는 시야 안의 먹이를 쫓아 잡고, 먹이는 포식자에게서 달아나며, 봄에 무리 크기까지 회복한다.
- 적대 동물 표시를 종 목록에서 위험도 기준으로 바꿨다. `M0ScenarioConfig.deerPerHerd`를 지우고 시작 무리 수는 `HerdSize`를 쓴다.

**왜 이렇게 했는가**
- 위기 늑대를 자연 무리에서 뺐다. 밤에만 움직이면 위기 시계의 접근과 어긋나고 위기 시험 결과가 바뀐다. `SpawnHerd(natural)` 기본값이 false라 위기 코드를 고치지 않아도 된다.
- 위험도를 아무도 읽지 않는 값으로 두지 않으려고 적대 표시에 썼다.

**막힌 점·해결**
- 처음에는 무리 중심 배회 반경 안의 먹이만 노렸고 추격 배율이 1.3이어서, 밤을 12초로 고정해도 잡지 못했다. 사슴이 범위를 금방 벗어나고 속도 차이가 작았다. 범위를 늑대의 시야로, 늑대 추격 배율을 2로 바꿨다.

**확인** (컴파일 에러 0, Console 에러 0)
- Play(사람에게서 먼 곳에 무리 배치): 밤에 사슴 쉼, 낮에 늑대 쉼. 위기 늑대는 밤에도 움직임. 3배속 자연 낮밤에서 사슴을 야간값 0.68·0.53일 때 잡고 간격 105초. 봄 번식 2 → 4(무리 크기에서 멈춤).
- 맵에 처음부터 있는 무리끼리 실제로 만나는지는 아직 재지 않았다.

## 2026-11-10 — N2 눈에 띄는 장소

**한 일**
- 샘·동굴·큰 나무·큰 바위를 맵 전체에 4곳, 시작 지점 가까이에 2곳 놓는다(시드로 재현). 이름은 시작 지점 기준 "{방향}쪽 {종류}"이다. 아이콘과 이름표는 안개 아래에 그려 본 적 없는 곳은 가려진다.
- `PlacePerception`이 사람이 처음 3칸 안에 들어온 순간을 Clue(장소)로 낸다. 사람·장소 한 쌍에 한 번이다.

**왜 이렇게 했는가**
- 200×200 맵에 3~6곳만 흩으면 사람이 닿지 않아 Clue가 나오지 않는다. 그래서 시작 지점 근처에 2곳을 더 둔다.
- 새 MonoBehaviour 없이 `WorldGenerator`(데이터)와 `ResourceOverlayManager`(표시)에 넣어 씬 배선을 Config 참조 하나로 줄였다.

**막힌 점·해결**
- 시작 지점 근처에 언덕이 없어 동굴 차례에서 장소가 놓이지 않았다. 그 종류가 안 되면 다음 종류로 넘어가게 했다.
- 씬 연결 전 검사에서 씬이 수정 상태로 나왔다. 임시 사본과 비교해 새 필드의 빈 칸 하나뿐임을 확인하고 진행했다.

**확인** (컴파일 에러 0, Console 에러 0)
- Play: 6곳(종류·지형 일치), 두 번의 실행에서 같은 자리. 8배속 10일에 사람 3명이 "동쪽 샘"을 각 1번씩 Clue로 남김, 채집 Outcome에 "직전에 본 것: 동쪽 샘". 스크린샷으로 아이콘·이름표 확인.

## 2026-11-10 — N8 생애 기록, 따라붙음 사건 보정

**한 일**
- `Human.SpouseId`: 함께 아이를 낳으면 짝이 되고, 어머니에게 짝이 있으면 그 짝과 낳는다. 한쪽이 죽으면 풀린다.
- `SimulationManager.DeadRecords`: 죽음마다 이름·날·자리·까닭·부모·짝·자녀를 남긴다(`RegisterDeath`, 같은 사람은 한 번만). 습격·굶주림·열병·전쟁 네 곳에서 온다.
- 따라붙음은 3초(6 Tick) 이어져야 사건이 되게 했다(`signTrailConfirmTicks`).

**왜 이렇게 했는가**
- `CLAUDE.md` 4번은 결혼·족보·연애 시스템을 제외하므로, 짝은 id 하나로 두고 혼인 사건·성별을 만들지 않았다.
- 이번 단계 전체를 돌린 뒤 빙의 없이도 짐승 Clue 28건이 나온 것을 보고 측정했다. N10에서 사건 점수를 키워, 보통 새가 우연히 같은 쪽으로 움직인 순간이 바로 `?`가 됐다. 보통 새의 눈길 자체는 자연 미신의 재료가 될 수 있어 없애지 않고 줄였다.

**확인** (컴파일 에러 0, Console 에러·경고 0)
- 출생 8번: 7번은 부모가 짝. 죽음: 까닭·자리·자녀 5명 기록, 남은 짝 풀림, 두 번 호출해도 1건. 습격 희생자 `WolfAttack`.
- 빙의 없는 8배속 45일: 짐승 Clue 30 → 9, 알아챔 1 → 0, `?` 프레임당 0.28 → 0.11명, 따라가기 0. 걷는 사람을 따라붙는 빙의 새는 5초에 사건 1번.
- 전체 8배속 45일(개입 없음, 보정 전): 사람 5 → 7, 죽음 2(모두 습격), 채집 91번 중 빈손 14번, 사슴 8 유지, 에러·경고 0. 시작 무리끼리는 만나지 않아 늑대의 사냥은 없었다.

## 2026-11-10 — 1층 자연 환경의 방향을 게임 의도 문서로

**한 일**
- 사용자가 준 게임 의도 문서를 `Docs/Design/GameIntent.md`에 원문 그대로 저장했다. 1층 자연 환경은 이 방향으로 만들고(7장 1~3단계), 믿음·빙의·꿈은 유지해서 2층(사회 제도, 신앙)·3층에서 쓰기로 했다(사용자 결정).

**왜 이렇게 했는가**
- 문서를 기획서 v3의 대체로 보면 믿음 중심 정체성이 사라진다. 사용자는 전면 전환이 아니라, 먼저 만들 1층의 방향이라고 정했다.
- 무리 명령·세계 지도·이주처럼 현재 원칙과 부딪히는 항목은 지금 정하지 않았다. 7장 1~3단계의 자연 시뮬레이션은 이 충돌과 무관하게 진행할 수 있어, 해당 기능을 만들기 전으로 미루고 ReviewList에 적었다.
- 지도 구조는 같은 날 사용자가 정했다: 지금 구현된 세계가 지형 지도이고, 전 세계의 지형과 기후를 파악하는 세계 지도를 따로 둔다. 타일 좌표 원칙은 지형 지도 안의 기준으로 읽는다.

## 2026-11-10 — 지역 코어 (게임 의도 문서 7장 1단계)

**한 일**
- 순수 C#으로 지형 분석(Priority-Flood, D8 흐름, 유역, 강, HAND)과 계절별 물 수지(눈·토양·지하수·웅덩이·유출·범람)를 만들었다. 기후는 외부 입력이고 물 단위는 mm다. 게임 화면에는 연결하지 않았다.
- 검증 코드 `RegionCoreValidator`와 PNG 디버그 지도 `RegionDebugView`를 만들었다.

**왜 이렇게 했는가**
- 첫 측정에서 건기에도 땅의 7%가 잠겼다 → 둑 위로 올라간 수위만 넘치게 했다(`BankfullRunoffMm`).
- 건조 기후에서 강물이 1년 내내 0이었다 → 스미지 못하고 바로 흐르는 빗물을 넣었다(`QuickRunoff*`).
- 습지가 30%로 나와 습지 판정을 좁혔고, 범람원 판정을 습지보다 앞에 두었다.

**막힌 점·해결**
- 500년 실행 여러 개를 한 번에 호출하자 MCP 호출이 결과 없이 실패했다. 호출을 나눠 해결했다(500년 1회 약 7초).

**확인** (256×256, 컴파일 에러 0)
- 기준 1: 시드 80개에서 강 끊김 0, 맵 밖에 못 닿는 칸 0.
- 기준 2: 500년 물 수지 상대 오차 최대 약 1E-11(습윤 3시드, 건조, 눈이 쌓이는 추운 기후).
- 기준 3: 500년 동안 연평균 토양 수분비가 습윤 0.44~0.55, 초기와 말기 차이 0.01 안팎. 습지 비율은 시드별 9.5~26%로 유지.
- 기준 4·5의 수치: 우기 잠긴 땅 6.7%, 건기 0%, 토양 수분비 0.99 ↔ 0.10. 건조 기후는 범람원·습지 0%. 지도 판단은 사용자 몫이다.
- 같은 시드를 두 번 돌리면 값이 같다.

## 2026-11-10 — 지역 지도가 읽히도록 지형을 다시 만듦, 시야 전체 개방

**한 일**
- 사용자 판단: 지도가 잘 읽히지 않는다. 노이즈 고도에 물이 땅을 깎는 과정(스트림 파워 모형의 음해법)을 넣고, 강 가까이의 낮은 땅을 눌러 범람원 띠를 만들었다. 디버그 지도는 음영, 평균 토양 수분 색, 유량에 따른 강 폭, 마른 물길로 다시 그렸다.
- 시야를 전부 열었다(`FogOfWar.revealAll`, 씬 저장). 타 부족 발견은 안개 상태 대신 `WasReached`로 판정해 지금처럼 동작한다.

**왜 이렇게 했는가**
- 웅덩이를 메운 평지가 시드별 9~27%여서 강이 직선이 되고 범람원이 덩어리로 나타났다. 메우기 전에 물이 출구를 깎으면 웅덩이 자체가 줄어든다(메운 칸 0~1%).
- 깎기만 하면 골짜기 벽이 가팔라 범람원이 1.1%에 그쳤다 → 강에서의 높이가 낮은 땅을 압축했다.
- `revealAll`만 켜면 첫날 타 부족 네 곳이 모두 발견되므로 판정을 분리했다.

**막힌 점·해결**
- `execute_code`는 `File.Delete`, `AssetDatabase.DeleteAsset`을 막는다. 삭제 없이 값을 덮어썼다.

**확인** (256×256, 컴파일 에러 0)
- 기준 1: 시드 70개 끊김 0. 기준 2: 500년 상대 오차 최대 약 5E-12. 기준 3: 습윤 2시드·건조·추운 기후 500년에서 초기와 말기 토양 수분비 차이 없음.
- 기준 4·5 수치: 우기 잠긴 땅 4.5%, 건기 0%, 범람원 4.5%, 습지 2.6%. 건조 기후 범람원·습지 0%.
- 시야: Play에서 먼 칸도 보이고 안개 꺼짐.

## 2026-11-10 — 호수와 넓은 습지

**한 일**
- 지형 생성에 분지 파기를 넣었다: 호수 3곳은 큰 강 위에, 습지 14곳은 강가의 낮은 땅에. 물은 물 수지가 채워 건조 기후에서는 마른 분지로 남는다.
- 습지의 정의를 "젖은 평지"에서 "물이 고인 땅"으로 바꿨다. 호수를 땅 분류에 넣었다.
- 한 분지의 물을 하나로 다룬다(`EqualizeBasins`).

**왜 이렇게 했는가**
- 젖은 평지로 판정하면 물길을 따라 가는 줄로만 나타났다.
- 칸마다 따로 채우면 호수 안에 삼각형 무늬가 생겼다 → 분지 전체가 같은 비율로 차게 했다.

**막힌 점·해결**
- 처음에는 강 하류가 더 낮아 물이 고이지 않았다. 둘레에 턱을 쌓았더니 평야가 막혀 넓은 평지와 직선 강이 생겼다 → 턱을 없애고 둘레에서 가장 낮은 곳보다 바닥을 낮게 팠다.

**확인** (256×256, 컴파일 에러 0)
- 기준 1: 시드 70개 끊김 0. 기준 2: 500년 상대 오차 최대 약 6E-12. 기준 3: 습윤 2시드·건조·추운 기후 500년 값이 흐르지 않음.
- 네 시드에서 호수 1.5~2.4%, 습지 3.0~3.5%, 범람원 3.3~8.7%, 메운 칸 4.9~6.9%.

## 2026-11-11 — 지역 식생과 해마다의 강수 (게임 의도 문서 7장 2단계)

**한 일**
- 사용자 결정: 강수는 장기 추세 없이 가뭄 영향만 둔다. 식생은 자연 천이를 고정하고 사람이 건드린 곳만 바뀌게 한다. 이어서 물어 정한 것: 손댄 땅은 원래대로 천천히 돌아간다 / 심한 가뭄은 식생에도 흔적을 남긴다 / 플레이어는 사람을 통해서만 식생을 바꾼다.
- `RegionWeather`(해마다의 강수 배율), `RegionVegetation`(원래 식생·단계·회복·가뭄 흔적·식량), `RegionSimulation`(한 해 단위 묶음과 사전 실행)을 만들었다. 검증 `CheckWeather`·`CheckVegetation`·`ForecastSite`와 식생 디버그 지도를 더했다. 게임 화면에는 연결하지 않았다.

**왜 이렇게 했는가**
- 가뭄 피해를 "그 식생 기준의 60% 아래로 마르면"으로 두자 2년 가뭄 한 번에 맵의 35%가 한 단계 내려갔고, 숲이 다시 자라는 25년보다 가뭄 간격이 짧아 시작 시점의 숲이 원래 자리의 3분의 1이었다. 가뭄이 지도를 다시 그리면 "자연 천이 고정"과 어긋난다 → 겨우 숲(덤불)이 될 만큼만 젖은 가장자리 땅만 마르게 했다.
- 건조 기후에서 가뭄이 아닌 해에도 몇 칸이 말랐다(토양이 거의 비어 있어 비율이 흔들림) → 마르는 것은 날씨상 가뭄 해에만 일어나게 했다.
- 칸 하나의 수분으로 원래 식생을 정하자 지도가 물길 방향 줄무늬로 덮였다(8방향 흐름의 한계가 식생에서 크게 보임) → 주변 3칸 평균으로 정했다. 평균을 내면 분포가 좁아져 기준값을 다시 잡았다(숲 108, 덤불 96, 풀 50mm).
- 버린 대안: 가뭄이 아닌 해도 보는 연속 피복률 모형 — 4단계로도 지도와 식량 예측이 되고, 표와 디버그 색이 단순하다.

**구현 방식·사용 기술**
- 수치 조정은 지역 코어 파일을 직접 참조하는 `dotnet` 콘솔 프로젝트로 돌렸다(Unity 없이 사전 실행 약 2초). 지도는 Unity `execute_code`로 찍었다.
- 강수 배율은 `StepSeason`의 선택 인자로 받아 기존 검증 코드는 그대로 돈다.

**확인** (256×256, 컴파일 에러 0)
- 날씨 1000년: 평균 강수 배율 앞 절반 1.012, 뒤 절반 0.985, 가뭄 63번(가뭄 해 13%). 물 수지 상대 오차 약 1E-10.
- 가뭄을 끄고 사전 실행하면 원래 식생에서 벗어난 칸 0(네 시드).
- 습윤 네 시드: 숲 10~51%, 덤불 26~32%, 풀 13~56%, 가뭄 한 번에 나무가 있는 땅의 1~12%(시드 1444는 23%까지)가 마름. 건조: 성긴 풀 98%.
- 터 예측(시드 1000, 반지름 8): 숲·덤불 절반을 태우면 나무 796 → 400, 풀 2653 → 3510. 9년 뒤 덤불이 되며 열매가 원래보다 많아지고, 나무는 40년 뒤에도 649로 원래보다 적다. 가뭄 해에는 식량이 절반 가까이로 준다.
- 지도: `Captures/region_vegetation_1000.png`, `region_vegetation_burn_1000.png`. 지도 판단은 사용자 몫이다.

## 2026-11-11 — 시작 부족 고르기

**한 일**
- 사용자 요청: 한 지역에 부족을 2~4개 만들고, 플레이어가 지형과 부족을 보고 빙의를 통해 원하는 부족을 고르게 한다. 물어 정한 것: 짐승에 깃들어 찾아가 고른다 / 고르지 않은 부족은 수치만 남는 이웃 부족 / 지금 게임 지도 / 고르기 전에도 시간은 흐르고 위기는 멈춘다(모두 추천안).
- `TribeSelectionSystem`(새, `SimulationManager` 오브젝트에 연결)을 만들고, 시작 배치(`SimulationManager`, `HumanManager`, `M0ScenarioSetup`), 무료 빙의(`PossessionSystem`), 위기·시련 시작 날(`CrisisSystem`, `TrialSystem`), 이웃 부족 전환(`RivalTribeSystem`, `SettlementManager`, `BuildingManager`, 두 뷰), 시작 카메라, 상태 줄(`GodUI`)을 고쳤다.

**왜 이렇게 했는가**
- 사람에게 빙의해 고르는 안은 3번 원칙 3(사람 직접 조작 금지)과 부딪혀 버렸다. 짐승에 깃들어 찾아가면 기존 빙의를 그대로 쓰고, 땅을 살피는 정찰과 고르기가 한 동작으로 이어진다.
- 플레이어 부족을 찾는 코드가 이미 `IsPlayerControlled`만 보고 있어서, 플래그를 늦게 켜기만 하면 위기·긴급 멈춤·숙고 창이 고르기 전에 돌지 않는다. 그래서 고르기 시스템을 위기·시련에 연결하지 않고, 위기·시련이 플레이어 부족이 처음 보일 때 날짜를 잡게 했다.
- 고르지 않은 부족의 전환은 부족 분열이 이미 쓰는 방식(`Human.Departed` + 수치 부족)을 따랐다. 사람 목록에서 지우면 뷰·작업이 남는다.
- 버린 대안: 고르지 않은 부족도 사람 유닛으로 계속 살게 하기 — 7번 LOD(타 부족은 수치)를 바꿔야 해서 사용자가 수치 쪽을 골랐다.

**막힌 점·해결**
- `PossessionSystem`에 같은 이름의 `Release()`가 이미 있어 컴파일이 실패했다 → 새로 넣은 것을 지웠다.
- 시작 성향을 기본값 ±20으로 흔들었더니 기본값이 0이라 절반이 0에 묶였다 → 0~40 무작위로 바꿨다.
- 시작 카메라에서 한 정착지가 아래 개입 바에 가려졌다 → 여백을 8칸에서 14칸으로.

**확인** (Play, MCP 코드 호출, 컴파일 에러 0, Console 에러·경고 0)
- 시작: 부족 3개(Blue Forest·Red River·Stone Hill)가 서로 떨어진 자리에 정착지·지도자를 세움, 플레이어 부족 없음, 동물 36마리, 상태 줄 "아직 머물 부족이 없다 · [빙의]로 짐승에 깃들어 부족 3곳을 살피세요".
- 새에 깃듦: 믿음 0인데 깃듦, 시간 30초에서 줄지 않음. Red River 곁에서 상태 줄 "Red River 5명 · 지도자 하늬 · 식량 12 · Enter: 이 부족에 머문다".
- 고름(`Choose` 호출 = Enter와 같은 경로): Red River가 플레이어 부족, 성소 (162, 107), 빙의 풀림, 믿음 30, 첫 시련 기한 40일. 나머지 둘은 수치 이웃 부족(알려짐, 인구 5), 정착지 1곳·건물 1채만 남음, 먼 타 부족 2개가 더해져 타 부족 4개.
- 3일째에 고르자 첫 위기 날 10일, 10일째에 늑대 위기 시작·긴급 멈춤.
- Enter 키를 사람이 직접 누르는 확인은 하지 않았다.

## 2026-11-11 — 시작 부족 사이를 넓힘, 부족 정보, 부족 색

**한 일**
- 사용자 요청: 부족 사이가 너무 가깝다 / 정착지를 누르면 그 부족 정보 / 부족이 다르면 색으로 바로 구분.
- 시작 부족 간격 30 → 50칸, 지역 반지름 45 → 75칸, 첫 자리는 맵 안쪽에서(`HumanManager.FindResourceRichSpawnCenter` 여백).
- 정착지(모닥불)·이웃 부족 표시 클릭 → `UnitSelector.SelectedTribeId` → `UnitInfoUI` 부족 정보(사람·지도자·창고·건물·도구·기질·믿음·주변 10칸 땅).
- 부족 색(`WorldVisualConfig.tribeColors`)을 사람 몸·정착 범위 원·이름표 바탕·이웃 부족 표시·건물에 입혔다.

**왜 이렇게 했는가**
- 사람 몸 색은 이미 믿음·병을 나타내고 있어서 처음에는 발밑 그림자를 부족 색 원판으로 만들었다. 몸에 가려 거의 보이지 않았고, 넓혀도 파란 부족은 하늘색 몸과 헷갈렸다 → 몸 바탕을 밝은 회색으로 굽고 부족 색 × 믿음·병 색을 곱해 칠했다. 믿음(따뜻한 색)·병(초록빛)은 곱셈이라 그대로 보인다.
- 기본 부족 이름에 색 낱말이 들어 있어(Blue Forest가 빨강이면 헷갈림) 색표 순서를 이름에 맞췄다.
- 부족 정보는 새 패널 대신 유닛 정보 패널에 넣었다 — 씬 연결이 필요 없고 클릭 → 정보 흐름이 사람·동물과 같다.

**막힌 점·해결**
- 코드 기본값을 50·75로 바꿔도 Play에서 30·45로 돌았다. 에셋에는 그 필드가 없었는데, Editor가 메모리에 들고 있던 ScriptableObject가 옛 기본값을 도메인 리로드 너머로 유지했다 → `SerializedObject`로 에셋에 값을 써서 저장했다(새 필드를 추가한 Config는 에셋에도 값을 저장해 둔다).
- 셸 히어독 안의 따옴표 때문에 Python 편집이 실행되지 않았다 → 편집 스크립트를 scratchpad 파일로 저장해 실행.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 시드 9911: 부족 3개 사이 56·71·121칸.
- 모닥불 칸 클릭(선택 경로 직접 호출) → Blue Forest 정보 "사람 5명 · 지도자 다온 / 창고: 식량 31 · 나무 0 · 돌 0 / 건물: 아직 없음 / 도구: 돌 / 기질: 무력 보통 · 결속 낮음 · 전통 보통 / 믿음: 아직 함께 믿는 것이 없다 / 주변 10칸: 숲 72% · 평원 26% · 물 없음 · 열매 있는 칸 9".
- 스크린샷: 부족 사람 몸·범위 원·이름표가 부족 색, 고른 뒤 이웃 부족 표시가 그 부족 색.

## 2026-11-11 — 새가 이끈 사냥 세 번에 믿게

**한 일**
- 사용자 요청: 새 빙의로 먹이를 찾아 주는 것을 세 번 정도 하면 믿게. 알아차림 기준을 60 → 100으로 올렸다(`GodConfig.awarenessThreshold`, 코드 기본값과 에셋 둘 다). 이끈 사냥 한 번의 이상한 경험 40은 그대로라 40 → 80 → 120으로 세 번째에 믿는다.

**왜 이렇게 했는가**
- 사냥 값을 낮추는 대신 기준을 올렸다 — 이미 믿는 사람이 다시 겪을 때 깊어지는 양(사냥 값의 절반)이 그대로 남고, 꿈으로 겪는 일도 같은 기준으로 "세 번쯤"이 된다.

**확인** (Play, MCP)
- 고른 부족의 한 사람에게 새 태그(동물·새)로 이끈 사냥 경험을 세 번 주자 이상한 경험 40·80·120, 세 번째에 믿음 공유 0 → 30, 부족 첫 믿음 "새가 사냥감 있는 곳을 알려준다"(강도 40). Console 에러 0.

## 2026-11-11 — 특이 개체(영묘한 짐승)

**한 일**
- 사용자 요청: 특이 개체를 만들어 영묘한 동물에 신이 깃든 느낌을 받게. 물어 정한 것: 화면과 사람들 둘 다 느낀다 / 깃들지 않아도 보기만 해도 조금 / 흰 사슴·금빛 새·은빛 늑대 / 사냥할 수 있으나 대가가 있다.
- 흰 사슴·금빛 새·은빛 늑대를 한 마리씩 두고(몸 색 + 숨 쉬는 빛), 처음 마주침 이상한 경험 15, 깃들어 이끈 사냥 ×2, 굶주릴 때만 사냥, 잡으면 흉조(부족 믿음 -15)를 넣었다.

**왜 이렇게 했는가**
- 처음에는 그 종의 아무 자연 개체나 골랐더니 금빛 새가 정찰용 새(부족 3~5칸 곁)에서 뽑혀, 첫날 한 부족 다섯 명이 모두 마주쳤다. 흔해 보이고 고르기 전에 한 부족만 유리했다 → 모든 시작 부족에서 15칸 넘는 개체만 고르고, 없으면 그런 자리에 한 마리를 따로 낳았다.
- 마주침 값은 세 마리를 다 봐도 알아차림 기준(100)에 못 미치게 15로 두었다 — 마주침은 씨앗이고, 믿게 만드는 것은 개입의 결과로 남긴다.
- 특이 개체를 별도 종으로 만들지 않고 플래그로 두었다 — 같은 종의 생태(무리·활동 시간)를 그대로 쓰고 Config 표만 늘린다.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 특이 개체 3마리가 가장 가까운 부족에서 21·22·27칸, 시작 때 이상한 경험 0.
- 금빛 새 곁에 사람을 두자 이상한 경험 15, 다시 확인해도 15.
- 금빛 새가 이끈 사냥(사냥 결과를 코드로 넣음): 사냥꾼 이상한 경험 80.
- 흰 사슴 사냥(같은 방식): 플레이어 부족 믿음 30 → 15, 기록 "…흰 사슴을 잡았다. 사람들은 불길한 기분에 말이 없었다".
- 사냥 대상 판정: 식량이 넉넉하면 특이 개체를 건너뛰고, 식량 0이면 쫓는다.
- 스크린샷: 흰 사슴·금빛 새가 몸 색과 둘레 빛으로 구분된다. 새를 직접 몰아 실제 사냥을 일으키는 확인은 하지 않았다.

## 2026-11-11 — 특이 개체는 평소 활동으로 만나기 어렵게

**한 일**
- 사용자 요청: 특이 개체를 사람이 일반적인 활동으로는 만나기 어렵게. 부족에서의 최소 거리 15 → 35칸(사냥감 찾기 12칸·용기의 꿈 22칸 밖), 사람이 10칸 안에 오면 달아나게 했다(`AnimalSpeciesConfig.SacredFleeRadius`, 보는 거리 5칸보다 큼).

**왜 이렇게 했는가**
- 거리만 늘리면 사람이 돌아다니다 우연히 닿을 수 있다. 피하는 거리를 보는 거리보다 크게 두면, 마주침은 플레이어가 깃들어 데려올 때(깃든 동안은 달아나지 않음)나 굶주린 사냥꾼이 쫓을 때로 좁혀진다.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 특이 개체 3마리가 가장 가까운 부족에서 39·42·49칸(세 마리 모두 따로 태어남).
- 사람을 흰 사슴 8칸 앞에 두자 흰 사슴이 반대쪽으로 약 5칸 달아났고, 그 사람의 이상한 경험은 0.

## 2026-11-11 — 흰 사슴은 사슴 무리에 섞여 살게

**한 일**
- 사용자 요청. 부족에서 35칸 밖에는 기존 사슴 무리가 없어 흰 사슴이 혼자 태어났다 → `AnimalSpeciesConfig.SacredLivesInHerd`(사슴만 켬)가 켜진 종은 따로 낳을 때 무리 전체(HerdSize)를 낳고 그중 한 마리를 특이 개체로 삼는다. 기존 개체에서 고를 때도 두 마리 이상인 무리에서만 고른다.

**확인** (Play, MCP, 컴파일 에러 0)
- 흰 사슴이 보통 사슴 3마리와 같은 무리, 가장 가까운 부족에서 41칸.

## 2026-11-11 — 특이 개체 빛을 낮춤

**한 일**
- 사용자 요청: 빛 광도를 낮춰 달라. 둘레 빛 불투명도 0.25~0.55 → 0.10~0.25, 값은 코드 상수에서 `WorldVisualConfig.sacredGlowAlphaMin/Max`로 옮겼다(에셋에도 저장).

**막힌 점·해결**
- 사용자가 Play로 보고 있을 때 Console 확인·Play 멈춤을 거절했다 → 파일만 고치고, Play를 끈 뒤에 컴파일·에셋 저장·확인을 했다.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 빛 불투명도 0.15·0.22·0.25(숨 쉬는 중), 스크린샷에서 금빛 새의 빛 테두리가 옅어짐.

## 2026-11-11 — 은빛 늑대는 늑대 무리의 우두머리

**한 일**
- 사용자 요청: 은빛 늑대도 늑대 무리에 섞여 살고, 그 무리의 알파 개체로. `Animal.IsAlpha`와 종별 `SacredHerdSize`(늑대 4)·`SacredIsAlpha`(늑대)를 두고, 은빛 늑대 무리를 4마리로 낳아 은빛 늑대를 우두머리로 삼았다. 무리의 다른 짐승은 우두머리 곁을 따라다닌다.

**왜 이렇게 했는가**
- 보통 늑대는 무리 크기 1(혼자)이라 기존 무리 크기로는 은빛 늑대 무리가 생기지 않는다 → 특이 개체 무리만의 마릿수 칸을 두었다.
- 우두머리가 무리 중심을 끌고 다니게 하면 무리 전체가 무작위로 떠돌아 부족 곁까지 올 수 있다 → 우두머리는 원래 영역(무리 중심) 둘레를 돌고, 무리는 우두머리를 따라가게만 했다. 우두머리가 사람을 피해 달아나면 무리도 함께 움직인다.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 은빛 늑대(우두머리)와 늑대 3마리가 한 무리, 가장 가까운 부족에서 37칸.
- 사람을 우두머리 6칸 동쪽에 두자 은빛 늑대가 서쪽으로 5칸 달아났고, 늑대 3마리가 따라 움직여 우두머리에게서 3.3칸 안.

## 2026-11-11 — 금빛 새는 새 무리에 섞여 살게

**한 일**
- 사용자 요청. 코드는 그대로 두고 `AnimalSpeciesConfig`의 새 칸만 바꿨다: `SacredLivesInHerd` 켬, `SacredHerdSize` 4, 우두머리 아님.

**확인** (Play, MCP, Console 에러·경고 0)
- 금빛 새와 보통 새 3마리가 한 무리, 가장 가까운 부족에서 45칸. 스크린샷 `Captures/sacred_bird_flock.png`.

## 2026-11-11 — 하루 30초, 밤 모임, 대화, 소문

**한 일**
- 사용자 요청: 특이 개체 무리를 사람들이 소문으로 알게, 하루를 길게 해서 밤이 되면 사람들이 정착지에 모이게, 대화 작업을 넣어 달라.
- 하루 15 → 30초(씬의 `SimulationClock.realSecondsPerDay`와 코드 기본값). 밤(하루의 뒤쪽 30%)에는 하던 일을 내려놓고 모닥불 곁에 모여 쉬거나 이야기한다(`JobType.Talk`, `HumanState.Talking`, 발밑 "모닥불 곁"·"대화"). 이야기로 아는 특이 개체를 전한다(소문). 정착지 정보에 "도는 이야기".
- 하루에 일하는 시간이 21초가 되어 식량 채집 작업량을 15 → 21로 올렸다(하루 채집 횟수를 이전과 같게).

**왜 이렇게 했는가**
- 소문의 출처를 물었는데 사용자가 밤 모임·대화를 지시했다 — 대화를 소문의 통로로 삼고, 시작은 특이 개체를 직접 본 사람으로 두었다(옛이야기·이웃 부족 출처는 아직 없음).
- 대화를 Job으로 만들지 않고 사람의 상태로 두었다 — 밤에만 하고 우선순위 목록에서 고를 일이 아니라서.
- 소문 처리는 이미 특이 개체 마주침을 맡은 `AwarenessSystem`에 두어 씬에 새 컴포넌트를 붙이지 않았다.

**막힌 점·해결**
- 대화 도중 아침이 오면 이야기가 버려졌다 → 아침에도 시작한 이야기는 나눈 것으로 친다.
- 늘 가장 가까운 사람과만 이야기해서 같은 짝끼리만 반복됐다 → 상대를 무작위로.
- 자연스럽게 돌린 다섯 밤 동안 소문이 한 번만 퍼졌다. 하룻밤 이야기가 0~1번이었다: 모이는 반경 2칸에 상대 찾는 반경 3칸이라 모닥불 양쪽 사람끼리 닿지 않았다 → 상대 반경 6칸. 이야기 3 → 2초, 쉬는 틈 2 → 1초, 쉬던 사람도 모임에 합류.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 밤에 다섯 명이 모닥불 1.4~2.8칸 안에 모이고, 아침에 다시 채집. 스크린샷 `Captures/night_gathering.png`.
- 고친 뒤 3배속으로 자연스럽게 세 밤: 이야기 4번(다온-아라, 누리-한결, 아라-미르, …), 흰 사슴을 아는 사람 1 → 4명(5명 중). 기록 "모닥불 곁에서 다온이 흰 사슴 이야기를 꺼냈다. Blue Forest 사람들 사이에 소문이 돌기 시작했다." 정착지 정보 "도는 이야기: 흰 사슴(남서쪽, 4명이 앎)".
- 하루 30초에서 식량 균형·굶주림 빈도는 측정하지 않았다(나무가 4일에 240 쌓임 — 나무·돌 작업량은 그대로라 하루에 얻는 양이 늘었다).

## 2026-11-11 — 재설계 계획 (문서만, 코드 변경 없음)

**한 일**
- 기획 문서를 기준으로 현재 구조를 분석하고 재설계 계획을 `Docs/Design/RedesignPlan.md`에 썼다. `CLAUDE.md` 문서 표·폴더 구조와 `Progress.md` "다음 할 일"에 연결만 더했다.
- 분석은 문서 읽기와 grep·파일 읽기로만 했고 실행하지 않았다.

**결정** (사용자)
- 기획이 여러 번 바뀌어 문서가 서로 다른 시점을 가리키므로 **최근 문서를 중심으로** 맞춘다. 게임 의도 문서와 기획서 v3가 부딪히는 항목(무리 단위 명령, 부족원 AI 축소, 구역별 풍부도, 먼 땅 이주)은 **게임 의도 문서가 우선**한다. 범위는 전체 구조(1·2·3층)다.
- 11-10의 결정("게임 의도 문서는 1층의 방향이고 기획서 v3를 대체하지 않는다")에서 기준 문서 순서가 바뀐 것이다.

**왜 이렇게 했는가**
- 기준 문서 순서는 git 기록의 작성일로 정했다: 게임 의도 문서(11-10) → `CLAUDE.md` 6.1의 11-10~11 결정 → 3계층 문서·징조 알아채기(11-04~09) → 기획서 v3·구현 계획·보관 문서(9~10월).
- 2층·3층 시스템(믿음·숙고·신탁 등)은 지우지 않고 시대 전환 검증(R5)까지 동결하는 것으로 잡았다. 층 경계 정리도 2층을 다시 여는 R7로 미뤘다 — 지금 옮기면 동결된 코드를 두 번 고치게 된다.
- `Band`는 새 클래스로 만들지 않는다. `Tribe` 목록 + `IsPlayerControlled` + `IsNumeric`이 게임 의도 문서의 "Band 목록과 플레이어가 조종하는 Band"와 같은 구조다.
- 버린 대안: `JobAssignmentSystem`을 먼저 여러 파일로 나누기 — 게임 의도 문서에서 개선 중단 대상이라 정리의 이득이 작다. 자원을 읽는 곳만 바꾼다.

**분석에서 확인한 것**
- 땅이 둘이다: 게임 맵(`WorldGenerator`·`TileData`, 24개 파일이 참조)과 지역 코어(`Region*` 10개 파일, 게임 코드에서 참조 0).
- 무리 명령·흔적 기록·시대 전환·세계 지도·저장이 없다. `RegionVegetation.Cause`·`CauseYear`(누가 언제 식생을 바꿨나)는 흔적 기록으로 그대로 쓸 수 있다.
- 시간 축척이 맞지 않는다: 하루 30초 × 계절 10일 × 4 = 1년 20분, 게임 의도 문서는 한 시대 수십 년을 15~20분.

**이어서 정한 것** (사용자)
- 시간 축척: 평소에는 하루 단위로 두고, 플레이어가 시대를 건너뛸 수 있는 조건을 채우면 1년·10년·100년 같은 단위로 넘긴다. 하루 30초·밤 모임·소문은 그대로 쓰인다.
- 지형 지도 크기: 256×256으로 바꾼다. 코드와 씬은 R1에서 바꾼다.

**남은 것**
- 계획 5장의 남은 결정(구역 크기, 건너뛰기 조건과 단위, 세계 지도의 칸 수).

## 2026-11-11 — R0 문서 정리와 통폐합 (문서만, 코드 변경 없음)

**결정** (사용자)
- 무리에는 믿음 자원 없이 바로 명령하고 개인에게는 명령하지 않는다. 옛 기획 문서는 `Docs/Archive/`로 옮긴다. 늑대 무리 위기와 첫 시련은 코드는 두고 Config로 꺼 둔다(R1에서 처리).
- 문서가 많다 → 통폐합한다.

**한 일**
- 문서 12개(루트 2 + `Docs/` 10)를 쓰는 문서 9개 + 보관 4개로 줄였다.
  - `Docs/ReviewList.md` → `Docs/Progress.md` 8번 "확인 목록"으로 합치고 파일을 지웠다.
  - `CLAUDE.md` 8번(요약·씬 구성·구현된 시스템·알려진 문제·층 구조 점검) → `Docs/Progress.md` 3~7번으로 옮겼다. `CLAUDE.md`에는 8.6 작업 함정만 남겼다.
  - 기획서 v3·구현 계획·세부 설계 v2·3계층 개발 세부내역 → `Docs/Archive/`(머리말에 보관 문서 표시). 3계층 문서의 "층 사이의 약속" 중 지금 쓰는 부분은 재설계 계획 3.8로 옮겼다.
- `CLAUDE.md` 707줄 → 440줄: 2번(기준 문서와 게임의 방향)·3번(원칙)·4번(R 단계)·5번(동결된 2층·3층)·6.2·9·10·13번을 게임 의도 문서 기준으로 다시 썼다. 0·1·6.1·7·8.6·11·12번은 그대로 두고 6.1의 행 몇 개만 고쳤다.
- `Docs/Progress.md`를 R 단계 기준으로 다시 썼다. 옛 0~6단계 체크리스트는 "구현된 시스템" 표와 겹쳐 뺐다.
- `README.md`를 새 방향과 문서 구성에 맞췄다.

**왜 이렇게 했는가**
- `CLAUDE.md`의 절 번호(0~13)는 그대로 뒀다 — 다른 문서와 코드 주석이 "3번 원칙 3", "6.1", "12번"을 가리키고 있어서, 번호를 다시 매기면 고칠 곳이 늘어난다.
- 현재 상태를 `CLAUDE.md` 8번과 `Progress.md` 두 곳에 적던 것을 한 곳으로 모았다 — 두 문서를 맞추는 일이 매번 생겼고 어긋난 적이 있었다.
- `SignPerception.md`와 `UIControls.md`는 합치지 않았다 — 켜져 있는 시스템의 규칙 문서이고 코드 주석 17곳이 파일 이름으로 가리킨다.
- `DevLog.md`는 고치지 않았다(기록). 그래서 이 항목보다 앞의 기록에 나오는 문서 경로·절 번호는 그때의 것이다: `Docs/Design/CivilizationVision.md` 등 → `Docs/Archive/`, `Docs/ReviewList.md` → `Docs/Progress.md` 8번, `CLAUDE.md` 8.1~8.5 → `Docs/Progress.md` 3~7번.
- 옮기는 일은 스크립트로 했다(절 제목으로 잘라 붙이기 + 경로 치환). 표와 긴 목록을 다시 타이핑하면 값이 달라질 수 있어서다.

**확인**
- 쓰는 문서에서 옛 경로(`Docs/Design/CivilizationVision.md` 등, `Docs/ReviewList.md`, `CLAUDE.md` 8번)를 grep해 남은 곳 0. 보관 문서 본문의 `CLAUDE.md` 8번 참조 3곳은 그대로 두고 머리말로 알렸다.
- 코드 주석의 문서 참조는 파일 이름만 적혀 있어(`GameConcept.md` 59곳 등) 고치지 않았다. `ReviewList`를 가리키는 주석 3곳은 그대로다(제안 목록).

## 2026-11-11 — R1 지역 코어를 게임 맵에 연결

**한 일**
- 늑대 무리 위기와 첫 시련을 Config로 껐다(`CrisisConfig.crisisEnabled`, `GodConfig.firstTrialEnabled`).
- 맵을 256×256으로 바꿨다(씬의 `WorldGenerator`·`CameraController`).
- `WorldGenerator`가 지역 코어(`RegionSimulation`)를 만들고 사전 실행한 뒤 땅 분류와 식생으로 타일을 정한다. 타일 종류에 습지·범람원·덤불을 더했다. `regionCoreConfig`를 비우면 예전 노이즈 지형으로 돈다.
- 게임의 해가 바뀌면 `SimulationManager`가 `WorldGenerator.StepRegionYear()`를 불러 식생이 바뀐 칸을 다시 칠한다. 미니맵은 `TerrainVersion`으로 다시 읽는다.

**왜 이렇게 했는가**
- 지역 코어를 `SimulationManager`가 아니라 `WorldGenerator`가 갖게 했다 — 타일을 만드는 쪽이 같은 `World` 폴더라 폴더 사이 참조가 늘지 않는다.
- 강을 전부 막으면 지도가 강마다 끊겨서, 위쪽 유역이 작은 강 칸은 걸어서 건너게 했다.
- 해 넘김 때는 식생 칸(평원·언덕·덤불·숲)만 바꾼다 — 물·강·습지의 범위가 흔들려 통행 여부가 게임 도중에 바뀌지 않게.

**막힌 점·해결**
- 첫 실행에서 정착지 하나가 얕은 물줄기 칸에 놓였다 → `WorldGenerator.IsDryGround`를 만들어 시작 자리·정착지·건물이 강·습지 칸을 피하게 했다.

**확인** (Play, MCP, 컴파일 에러 0, Console 에러·경고 0)
- 시드 12345: 언덕 30%, 덤불 27%, 숲 17%, 범람원 10%, 산 4%, 평원 4%, 습지 3%, 물 3%, 강 2%. 걸을 수 있는 칸 93%.
- 부족 3개·15명이 마른 땅에서 시작하고 15명 모두 일을 잡았다. 보통 속도로 하루 뒤 아침에 15명이 모닥불 4칸 안에 있었다.
- `StepRegionYear` 16ms. 정착지 둘레 숲·덤불 115칸을 태우고 한 해 돌리면 그 칸이 모두 풀밭으로 바뀐다. 40배속으로 41일을 넘기면 지역 코어의 해가 하나 오른다.
- 40배속 57일에 15명 중 9명이 죽었다. 예전 지형으로 같은 조건을 돌리면 50일에 13명이 죽어 새 지형 때문은 아니다. 보통 속도의 식량 균형은 재지 않았다.
- 스크린샷 `Captures/r1_region_map_full.png`, `r1_region_settlement.png`. 지도가 읽히는지는 사용자 판단 몫이다.
- 확인하지 않은 것: 빙의·부족 고르기 입력, 3배속 장시간 플레이, 디버그 지도와의 눈 비교(같은 분류 함수를 쓴다).

## 2026-11-11 — R2 구역별 풍부도

**한 일**
- 구역 크기를 8×8칸으로 정했다(사용자 결정).
- `World/RegionZones`(순수 C#)를 만들었다. 구역마다 식량이 하루마다 자라고(구역 안 칸들의 `RegionVegetation.PlantFood` 합 × `ZoneFoodScale`) 거두지 않은 것은 상한다. 구역마다 칸의 25%를 열매 자리로 정해 두고, 양 ÷ 한 번 거둘 양만큼의 자리에 열매가 달린다. `RegionSimulation.Zones`로 갖는다.
- `WildFoodRegenSystem`을 구역 갱신으로 바꿨다: 하루마다 `Zones.Grow`, 바뀐 칸을 `TileData.FoodAmount`와 식량 아이콘에 옮김, 채집은 `TakeFood`로 구역에서 덜어 냄. 지역 코어가 없으면 예전 방식(계절 표 재생)으로 돈다.
- 나무는 숲·덤불 칸의 식생에서 읽는다. 벌목을 마치면 `WorldGenerator.CutVegetation`이 `RegionVegetation.Cut`을 불러 그 칸을 풀밭으로 바꾸고 타일을 다시 칠한다. `TileTerrainChanged` 이벤트로 나무 아이콘이 따라간다.
- `RegionCoreValidator.CheckZones`·`SiteFoodForecast`를 더했다(headless).

**왜 이렇게 했는가**
- 구역의 양을 칸의 열매(`HasFruit` → `TileData.FoodAmount`)로 옮기는 층을 뒀다. 부족원 AI는 기능을 더하지 않기로 했으므로(구현 원칙 2), 대상 찾기·정착지 집계·건물 자리 찾기가 읽는 `TileData`는 그대로 두고 `JobAssignmentSystem`은 거두는 곳과 벤 뒤 식생을 바꾸는 곳 두 군데만 고쳤다. 버린 대안: 작업 AI가 구역을 직접 읽고 구역 안 아무 칸으로 걸어가게 하는 방식 — 대상 찾기를 새로 써야 하고, 화면에서 어느 구역에 먹을 것이 많은지 보이지 않는다.
- 구역의 양은 숫자로 보여 주지 않고 열매 달린 칸의 수로 보인다(3번 원칙 4). 넉넉한 구역일수록 열매 달린 칸이 많고, 가뭄 해와 겨울에는 줄어든다.
- 식량이 상하는 비율 하나로 "한 구역에 쌓이는 양이 한 계절 치에서 멈춤"과 "겨울에 줄어듦"을 같이 만들었다. 상한값을 따로 두면 값이 둘이 된다.
- 나무는 쌓아 두는 값을 두지 않았다. 서 있는 나무의 양은 식생의 상태라서, 따로 세면 식생과 어긋난다.
- 터 예측(`SiteFoodForecast`)은 그해 수분을 빼고 지금 식생의 평소 산출량으로 낸다. 처음에는 그해 수분을 넣은 값으로 냈는데, 시작 해가 가뭄인 시드(1444)에서 예측 순서와 30년 동안 거둔 양의 순서가 어긋났다.
- 초반 시나리오의 굶주림 지대(시작 지점 둘레의 열매를 12%만 남김)는 지역 코어가 있으면 돌지 않게 했다. 먹을 것의 많고 적음을 땅이 정하는 것이 이 단계의 목적이고, 구역의 양 위에 따로 비우면 봄 첫날(겨울을 넘긴 양)에 먹을 것이 거의 남지 않는다.

**막힌 점·해결**
- 첫 Play에서 부족 하나가 정착하지 못했다. 정착 조건(`SettlementManager.requiredNearbyFood` 16)이 둘레 5칸에 지금 달린 열매를 세는데, 봄 첫날에는 열매 달린 칸이 적다 → 지역 코어가 있으면 둘레 땅의 평소 한 해 산출량으로 보게 했다.
- 20배속 Play에서 33일 동안 채집이 39번만 끝나고 6명이 굶어 죽었다. 로그를 보니 채집을 시작한 459번 가운데 대부분이 밤에 취소됐다. `JobAssignmentSystem.Update`가 프레임당 Tick을 한 번만 돌려서, 배속이 높고 프레임이 낮으면 하루에 도는 Tick이 채집 한 번의 작업량(21틱)보다 적어진다. 구역 계산의 문제가 아니라 시험 방법의 문제라서, 6배속(프레임당 0.17초 — Tick 0.5초보다 짧음)으로 다시 쟀다. R1 기록의 "40배속 57일에 9명 죽음"도 같은 원인일 수 있다.
- 6배속 Play 47일에 한 정착지 둘레 8칸(289칸) 가운데 173칸이 벤 자리가 되고 창고에 나무가 1,338 쌓였다. 벌목 작업에는 "충분하면 그만 벤다"는 조건이 없어서, 열매를 다 거둔 사람들이 남는 시간에 계속 벴다. 벌목이 식생을 바꾸기 전에는 드러나지 않던 동작이다 → 창고의 나무가 `BehaviorConfig.woodStockTarget`(60) 이상이면 베지 않게 했다(짓기로 정한 건물의 나무가 모자랄 때는 예외). 부족원 AI에 기능을 더하지 않는 원칙이 있어 조건 하나로만 넣고 확인 목록에 올렸다.
- Bash 히어독으로 편집 스크립트를 넘기다 따옴표에서 깨졌다 → 스크립트를 파일로 써서 돌렸다.

**확인 (headless, `dotnet` 콘솔, 256×256, 200년, 하루 = 계절의 1/10)**
- 시드 12345·9911·1444: 구역 식량 최소 0, 최대 약 100, NaN 없음, 같은 시드 두 번의 차이 0.
- 가을 끝의 지역 전체 식량: 가뭄 해가 보통 해의 0.31~0.37배.
- 둘레 12칸, 30년, 사람 한 명이 하루 6까지 거둠: 예측이 큰 터일수록 많이 거뒀다(시드 12345 — 하위 10% 터 예측 299 → 거둠 281/년, 중간 524 → 501, 상위 10% 766 → 688). 15명이면 하위 터는 한 해 40일 가운데 40일, 중간 터는 14일 굶고 상위 터는 굶지 않는다.
- 상위 터 둘레에서 해마다 25칸씩 20년 벰(시드 12345): 덤불 201 → 84칸, 나무 973 → 422, 식량 예측 697 → 360/년. 20년 쉬면 덤불 265칸, 식량 816/년이 되고(벤 숲 자리가 덤불이 되어 열매는 처음보다 많다) 숲은 37 → 11칸에서 돌아오지 않는다(덤불 → 숲 25년).

**확인 (Play, MCP, 시드 12345, 컴파일 에러 0, Console 에러 0 — 경고는 할 일이 없을 때 나오는 기존 경고 "근처에 채집할 자원이 없습니다"뿐)**
- 시작: 열매 달린 칸 2,451(열매 자리 14,840), 나무가 있는 칸 28,615(숲·덤불 전부). 구역의 열매 표시와 `TileData.FoodAmount`, 식량 아이콘, 나무 아이콘이 어긋난 칸 0 — 봄·가을·겨울·해 넘김 뒤에 각각 다시 세어도 0.
- 6배속 41일(한 해): 열매 달린 칸이 봄 약 3,000 → 가을 7,779 → 겨울 끝 2,618로 움직였다. 세 부족이 열매 1,152를 거뒀고 사람은 15 → 24명(죽음 1 — 열병)이 됐다. 벤 자리는 51칸, 벤 나무는 377이다.
- 터 예측과 실제: 세 정착지의 둘레 8칸 예측은 385·510·611/년이다. 첫해에 거둔 양은 부족마다 비슷했다(33일째 378·336·360) — 사람이 6~10명이라 땅이 아니라 일손과 필요가 거두는 양을 정했다. 정착지 둘레 8칸에 남은 열매 달린 칸은 예측 순서를 따랐다(가을 29일째 14·13·24, 겨울 32일째 8·9·17). 땅이 거두는 양을 정하는 조건(사람이 많은 경우)의 방향은 headless ③에서 확인했다.
- 벌목: 벤 칸은 그 자리에서 풀밭 타일로 바뀌고 나무 아이콘이 사라진다. Blue Forest 둘레 8칸에서 33칸을 베자 둘레 8칸 예측이 414 → 385/년으로 내려갔다(덤불이 풀밭이 됨).
- 해 넘김(41일째): 지역 코어의 해가 280 → 281로 오르고 구역 산출량을 다시 읽었다. 앞으로 12년 안에 가뭄 해가 없는 시드라 가뭄 해의 열매 감소는 Play에서 보지 못했다(headless ②로 확인).
- 겨울 끝(41일째)에 세 부족 모두 창고의 식량이 0이고 둘레 8칸에 열매 달린 칸이 0~1개였다. 46일째(봄)까지 굶어 죽은 사람은 없고(죽음 2명은 열병) 창고는 6·0·12다.
- 스크린샷 `Captures/r2_zones_start.png`(봄 첫날), `r2_cut_settlement.png`(가을, 정착지 둘레의 벤 자리).
- 확인하지 않은 것: 보통 속도(1~3배속)의 장시간 플레이, 여러 해에 걸친 벌목 흔적의 회복(headless ④로만 확인), 빙의·부족 고르기 입력, 지역 코어가 없는 예전 방식 경로.

**배운 점**
- 값을 읽는 쪽(정착 조건, 건물 자리, 벌목)이 예전 자원 방식의 성질(늘 같은 양, 써도 땅이 안 바뀜)에 기대고 있었다. 자원을 바꾸면 읽는 쪽을 실행해서 하나씩 확인해야 드러난다.
- 배속을 올린 시험은 Tick이 따라오는지부터 본다.

## 2026-11-13 — 세계 지도·지역 지도 구현 항목을 계획에 반영, 세계 타일은 육각형 (문서만)

**한 일**
- 사용자가 준 구현 항목(A 세계 생성, B 세계 지도 화면, C 지역 지도 생성, D 지역 지도 시뮬레이션, E 두 지도를 잇는 것)을 `Docs/Design/RedesignPlan.md` 3.9에 표로 넣었다. 항목마다 지금 코드의 상태와 만드는 단계를 적었다.
- 세계 지도의 타일을 육각형으로 정했다(사용자 결정). `CLAUDE.md` 3번 원칙 1·6.1 "지도 구조"·"바이옴", `Docs/TechNotes.md` 1.2에 반영했다.
- R6을 R6-1(세계 생성) → R6-2(타일 값 → 지역 지도) → R6-3(세계 지도 화면) → R6-4(두 지도 잇기) → R6-5(정찰·이주·분파)로 나눴다.
- R3에 "영양 단계 효율로 초식·육식 상한"과 "사전 실행에 동물", R4에 "불의 번짐과 초지화"를 더했다.

**왜 이렇게 했는가**
- 항목을 단계 순서(R3~R7)를 바꾸지 않고 기존 단계에 나눠 넣었다. 먹이사슬은 R3, 불은 R4(땅에 손대기 명령), 나머지 세계 층은 R6의 범위와 겹친다.
- 1차 생산 f(기온, 물, 비옥도)와 식생의 기능 묶음을 R3 앞으로 당기는 안은 버렸다. 지역이 한 곳이고 기후 입력이 하나인 동안에는 지금의 식생 종류별 표 값과 결과가 갈리지 않고, R1·R2에서 맞춘 구역 값을 R3 검증 전에 다시 맞춰야 한다. 기후가 타일마다 달라지는 R6-2에 두었다(임시안 — 확인 목록).
- 새 문서를 만들지 않고 재설계 계획 안에 절을 더했다(문서 수를 늘리지 않는 결정).

**막힌 점·해결**
- 코드를 읽어 확인한 것: `RegionTerrain`의 이웃은 사각 8방향 표(`OffsetX`·`OffsetY`·`StepLength`)로 고정돼 있다. 세계 격자의 큰 강에 같은 방식을 쓰려면 이웃 표를 바꿔 끼울 수 있게 고쳐야 한다. 토양은 물을 담는 양(`SoilCapacity`)만 있고 깊이·비옥도는 없다. `Burn`은 칸 하나만 태운다.
- 정해지지 않은 것은 `Docs/Progress.md` 확인 목록에 올렸다: 육각 타일의 방향·좌표, 육각 타일 이웃 6개와 사각 지역 지도 둘레의 대응, 추정 풍부도를 보이는 형태(게임 의도 문서 3장 [제안] "땅 점수 표시"와 닿음), 진입의 범위와 게임 시작 위치.

## 2026-11-13 — R3 동물 개체 수: 구역 모델과 화면 연결 (진행 중)

**한 일**
- `World/RegionFauna.cs`(순수 C#): 구역마다 사슴·늑대 수. 풀 × 영양 단계 효율 → 초식 상한 → 포식 상한, 풀을 따라 이웃 구역으로 이동, 가장자리 유입. `RegionSimulation.Fauna`, 사전 실행 40년, `RegionCoreValidator.CheckFauna`.
- `AnimalManager.SyncFauna`: 하루에 한 번 구역 수에 화면의 동물을 맞춘다. 잡힌 짐승은 구역 수에서 뺀다. 죽은 짐승은 목록에서 빼고 `AnimalViewManager`가 오브젝트를 치운다.
- `WorldGenerator.CanWalkBetween`(걸을 수 있는 땅 덩어리 번호)과 사냥감 고르기의 닿을 수 있는지 확인.

**왜 이렇게 했는가**
- 사용자 결정: 계절 이동은 풀을 따라, 화면에는 지도 전체 1:1, 종마다 지역 50마리 상한.
- 처음에는 사슴 500~650마리로 맞췄다가 사용자가 수가 많다고 해 50 상한으로 바꿨다. 수가 수십이라 묶음마다 반올림하면 합이 어긋나서, 지역 전체 수를 묶음에 나누는 방식(큰 나머지부터)으로 바꿨다.
- 포식을 구역 계산과 화면의 늑대 양쪽에서 하면 두 번 세어져서, 플레이 중에는 화면의 늑대만 포식하게 했다.

**막힌 점·해결**
- Play(상한 바꾸기 전, 6배속): 한 부족 5명이 21~22일째에 모두 굶어 죽었다. 기록을 보니 사냥 시작 540번에 성공 22번 — 강 건너편 사슴을 20초 쫓고 포기하기를 되풀이해 채집을 못 했다. 예전에는 사슴이 사냥 범위 밖에만 놓여 드러나지 않았다. 닿을 수 없는 짐승을 사냥감에서 빼도록 고쳤다(고친 뒤 Play 확인 전).
- 확인하지 않은 것: 상한 50과 사냥감 수정 뒤의 한 해 Play.
- 이어서 확인(상한 50·사냥감 수정 뒤, 6배속 45일, 시드 12345): 굶어 죽은 사람 0, 사람 15 → 20명. 화면의 사슴이 구역 합과 맞았다(22일째 46 / 45.1, 45일째 42 / 41.5). 1일째에는 화면 27 / 구역 합 33.2로 적었고 다음 날 채워졌다. 사냥한 터 둘레의 사슴 변화는 화면에서 보지 못했다(여러 해 Play 필요).

## 2026-11-13 — R3 여러 해 Play: 첫날 무리 자리 수정, 사냥이 드물다는 것을 확인

**한 일**
- 첫날 화면의 사슴이 구역 합보다 적던 문제를 고쳤다(`AnimalManager.SyncFaunaRole`): 무리가 머물 구역을 설 수 있는 칸이 있는 구역 가운데서 고른다. 고친 뒤 첫날 33 / 33.2.
- 6배속 157일(약 4년, 시드 12345) Play를 돌리며 날마다 구역 수·화면 수·터 둘레의 수·사냥 횟수를 `Captures/r3_fauna_log.csv`에 적었다(Play 중 `execute_code`로 `DayAdvanced`·`HuntSucceeded`에 기록 함수를 걸었다 — 프로젝트 코드는 바꾸지 않음).

**막힌 점·해결**
- 원인: 동쪽 묶음 3곳에서 수가 가장 많은 구역이 걸을 수 없는 칸뿐이라 `TryFindStandableInZone`이 실패하고 무리의 중심점이 생기지 않았다. 다음 날 채워졌던 것은 가장 많은 구역이 바뀌었기 때문이다.
- Play 결과: 화면의 사슴은 날마다 구역 합과 맞았다(차이 0~2). 사냥은 157일 동안 4번. 잡힌 터 둘레(구역 5×5개)의 수는 줄었다가(0.85 → 0.70, 0.99 → 0.22) 한 해쯤 뒤 돌아왔다. 정착지 16칸 안에 사슴이 있던 날은 거의 없었다.
- R3를 닫는 기준(사냥 압력이 땅에 흔적을 남기는가)은 화면에서 확인하지 못했다. 지역 50마리 상한에서는 터 둘레 40×40칸에 약 1마리라 사냥 자체가 드물다. 상한은 사용자 결정이라 바꾸지 않고 선택지를 확인 목록에 올렸다.

**배운 점**
- 구역 모델의 headless 검증(사냥량을 직접 넣음)은 통과해도, 사람이 실제로 그만큼 사냥하는지는 Play에서만 드러난다.

## 2026-11-13 — R3 무리의 터(사슴이 몇 곳에 모여 삶), 취침(짐승·사람)

**한 일**
- 사용자 결정: 사슴이 풀 많은 몇 곳에 큰 무리로 모이게 하고, 수는 Claude가 다시 정한다. → 무리의 터 12곳, 평소 60~100마리(상한 120, 한 마리가 드는 양 260 → 110).
- `RegionFauna`: 구역의 상한을 무리의 터 둘레에 몰아 준다(`PickGrounds`·`BuildCapacity`). `AnimalManager.SyncFauna`: 사슴은 터마다 무리 하나. `CheckFauna`의 사냥 시험은 무리의 터 가운데에서 잡는다.
- 사용자 요청: 시간대에 따른 행동이 부자연스럽다 → 짐승은 활동 시간대가 아닐 때 가운데 40%만 자고 나머지는 조금씩 움직인다. 사람은 밤 모임의 뒤쪽에 잔다. 자는 유닛 머리 위에 "z", 상태 "자는 중".

**왜 이렇게 했는가**
- 풀의 양에 지수를 주어 모으는 방식(둘레 풀 ÷ 지역 평균의 3제곱)은 버렸다: 지도의 식생이 40칸 규모에서는 비슷해서 무리가 여전히 2~3마리씩 고르게 나왔다.
- 계절마다 풀 많은 곳으로 몰아 주는 방식도 버렸다: 여름과 겨울의 자리가 멀어 사슴이 따라가지 못하고 굶었다(지역 전체 43~62마리, 가장자리에만 남음).
- 그래서 터를 한 번 골라 고정하고(서로 떨어진 12곳), 터 안에서만 계절에 따라 구역을 옮기게 했다.
- 상한 50은 실제로는 "한 마리가 드는 양"이 정한 수(겨울 30마리쯤)에 덧씌운 값이었다. 수를 바꾸려면 드는 양을 바꿔야 했다.

**막힌 점·해결**
- Play에서 시작 부족이 모두 터에서 24~62칸 떨어져 사냥이 일어나지 않았다(사냥 범위 12칸). 시험으로만 Play 메모리의 사냥 범위를 2년 동안 30칸으로 넓혀 봤는데도 사냥은 2번이었다(24칸을 쫓아가다 시간 초과). 사냥 압력을 화면에서 확인하는 일은 R4의 터 명령 뒤로 넘겼다.
- 시드 9911 Play의 2~4년째가 3년 가뭄이어서 사슴이 98 → 22마리로 줄었다 — 가뭄 → 풀 → 사슴 → 늑대가 Play에서도 이어지는 것을 봤다. 같은 까닭으로 사냥의 영향만 따로 보기는 어려웠다.
- 편집 스크립트를 Bash 히어독에 넣으면 따옴표 세 개가 든 문자열에서 깨졌다 — Write로 .py 파일을 만들어 실행했다.

**구현 방식·사용 기술**
- Play를 끊지 않으려고 Play 중에는 `.cs`를 고치지 않고 편집 스크립트만 준비했다가 Play를 끈 뒤 한 번에 적용했다.
- 취침 확인: Play 중 `EditorApplication.update`에 표본 함수를 걸어 하루를 20구간으로 나눠 상태별 수를 적었다(`Captures/sleep_log.csv`) — 사슴은 밤의 가운데(0.80~0.90)에 64마리 가운데 52~64마리가 자고 그 앞뒤로 깨어 움직였고, 늑대는 낮의 0.20~0.50에 잤고, 사람은 0.90부터 15명 가운데 3 → 12 → 15명이 잤다.

## 2026-11-13 — 정찰과 사냥패 (부족이 먼 사슴 무리를 찾아 사냥하러 감)

**한 일**
- 사용자 요청: 부족 AI가 하루에 주변을 정찰하고, 사슴 무리를 발견하면 다음 날 여러 사람이 그쪽으로 간다.
- `JobAssignmentSystem`에 `BeginForays`(아침에 정찰꾼·사냥패 정하기)·`ProcessForay`(걷기·무리 찾기·닿으면 사냥)를 넣고, `Tribe.HerdSighting*`에 본 자리를 적는다. 기록창 이벤트 종류 `Scouting`, 이름 밑 문구 "정찰"·"사냥 나감".

**왜 이렇게 했는가**
- 무리의 터를 넣은 뒤 시작 부족이 터에서 24~62칸 떨어져 사냥이 사라졌다. 사냥 범위(12칸)를 넓히는 대신, 부족이 무리를 찾아내고 다음 날 사람을 보내는 두 단계를 둬서 화면에 "정찰꾼이 나갔다 → 다음 날 여럿이 그쪽으로 간다"가 보이게 했다.
- 부족원 AI에 기능을 더하지 않는다는 원칙(구현 원칙 2)의 예외다(사용자 요청). 개인에게 명령하는 경로가 아니라 부족이 스스로 하는 일이고, R4의 `BandOrders`(살피기·의존)로 옮길 수 있게 부족 쪽 기억(`Tribe`)과 사람 쪽 표시(`Human`)를 나눴다.
- Job 종류를 새로 만들지 않았다 — 쉼·밤 모임처럼 사람의 표시와 이동 목표만 쓴다.

**막힌 점·해결**
- 첫 Play(낮에만 다님, 35일): 사냥패가 6번 떠나 1마리만 잡았다. 30칸을 걸어 닿으면 밤이 되어 모닥불로 돌아갔다. → 사냥패는 밤 모임에 돌아오지 않고 다음 날 아침까지 쫓게 했다.
- 고친 뒤 Play(80일): 9번 떠나 3마리, 놓침 3번. 나머지 3번은 사냥으로 이어지지 않았다(까닭은 확인하지 않음).
- 정찰이 닿는 거리(24 + 10칸)보다 먼 부족 둘은 무리를 보지 못했다.

## 2026-11-13 — 정찰 거리를 방향마다 기억해 늘림, 정찰꾼·사냥패가 도중에 쉬어 감

**한 일**
- 사용자 결정: 정찰 거리는 한꺼번에 늘리지 않는다. 1차 정찰에서 그쪽에 무리가 없다는 것을 기억하고, 다음에 그 방향으로 갈 때 더 멀리 간다.
- `Tribe.ScoutReach[8]`(방향마다 다음 정찰 거리), `Human.ForayDirection`, `JobAssignmentSystem.RememberEmptyDirection`. Config: `scoutDistance` 24(처음), `scoutDistanceStep` 12, `scoutDistanceMax` 60, `forayMaxDays` 3.
- 사냥패 빈도(직전 커밋): 15일에 한 번, 4마리 미만인 무리에는 보내지 않는다. 나가 있는 정찰꾼이 있으면 새 정찰꾼을 보내지 않는다.
- 정찰꾼·사냥패는 탈진하면 정착지로 돌아가지 않고 그 자리에서 쉬었다가 이어 간다.

**왜 이렇게 했는가**
- 직전 커밋의 "모든 방향 45칸"은 버렸다: 사용자가 원한 것은 가까운 곳부터 살피고 빈 방향만 멀리 가는 모습이다. 45칸으로 11일 돌린 기록에서도 무리에서 54~66칸 떨어진 두 부족은 무리를 보지 못했다.
- 기억을 부족(`Tribe`)에 둔 것은 정찰꾼이 날마다 바뀌기 때문이다. R4에서 `BandOrders`(살피기)로 옮길 때도 부족 쪽 값이라 그대로 쓸 수 있다.

**막힌 점·해결**
- 첫 Play(109일): 거리가 36칸(대각선)·48칸(동서남북)에서 더 늘지 않았다. 사람은 쉬지 않고 34칸쯤 걸으면 탈진하고(피로 Tick당 2.5, 기준 95), 탈진 처리에서 정찰이 끝나 "없었다"는 기억이 남지 않았다. 대각선은 4방향 길이라 같은 거리라도 걸음 수가 1.4배다. → 정찰꾼·사냥패는 그 자리에서 쉬었다 이어 가게 하고(쉬느라 멈춘 것은 길 찾기 실패 횟수로 세지 않음), 나가 있는 최대 날수를 2 → 3일로 늘렸다.
- 날짜별 기록을 8일 간격으로 뽑아 보니 방향이 늘 같은 값이라 정찰이 멈춘 것처럼 보였다 — 8방향을 하루에 하나씩 돌아서 생긴 겹침이었다. 전체 줄을 보고 풀었다.
- 고친 뒤 Play(6배속 116일, 시드 12345, `Captures/scout_log4.txt`): 여덟 방향이 21일째에 48칸, 41~71일째에 60칸. 먼 두 부족이 29일째·55일째에 처음 무리를 봤다. 사냥패 14번, 17마리(부족별 4·5·8), 놓침 3번, 굶어 죽은 사람 0, 인구 15 → 32명, 지역의 사슴 71 → 52마리.
- 확인하지 않은 것: 화면에서 눈으로 본 모습(스크린샷 없음, 기록 파일로만 확인), 사냥한 터에 사슴이 돌아오는 것.

**배운 점**
- 거리를 늘리는 값은 피로로 걸을 수 있는 거리와 같이 봐야 한다. Config의 거리만 늘려서는 닿지 않는다.

## 2026-11-13 — 무리를 찾은 뒤에는 먼 정찰을 줄임

**한 일**
- 사용자 결정: 무리를 찾은 뒤에는 먼 정찰을 줄인다.
- `Tribe.HerdKnownInDirection[8]`·`HerdKnownTile[8]`·`LastSmallHerdDay`, `JobAssignmentSystem.NextScoutDirection`·`KnowsHerdDirection`. Config: `herdSightingKeepDays` 30, `scoutLeadDays` 3.
- 무리를 본 부족은 그 방향만, 본 칸으로 가고, 사냥패가 갈 무리를 기억하는 동안과 사냥패가 떠난 뒤 12일(간격 15 − 3) 동안은 정찰꾼을 보내지 않는다. 가 봤는데 무리가 없으면 그 방향을 잊고 다시 여덟 방향을 돈다.
- 사냥패 문구를 "어제 본 짐승 무리"에서 "정찰꾼이 본 짐승 무리"로 바꿨다(본 날과 떠나는 날이 며칠 떨어질 수 있다).

**막힌 점·해결** (같은 시드 12345, 6배속 Play 세 번)
- 1차(117일, `scout_log5.txt`): "본 방향만 돈다 + 기억하는 동안 정찰 보류"만 넣었다. 한 부족은 12~17일에 한 번으로 줄었지만, 다른 부족은 본 방향으로 다시 가도 못 보고 돌아와 방향을 잊고 이틀마다 여덟 방향을 돌았다 — 무리가 방향 끝점에서 10칸쯤 벗어나 있었다. → 본 칸으로 가게 하고, 사냥패 차례 3일 전부터만 살피게 했다.
- 2차(115일, `scout_log6.txt`): 찾은 뒤 12~23일은 정찰이 멈췄지만, 다시 가 본 뒤에는 세 부족 모두 여덟 방향으로 돌아갔다. 작은 무리(4마리 미만)를 보면 방향을 잊게 해 둔 탓으로 보고 → 작은 무리도 방향을 기억하고, 그날부터 12일 뒤에 다시 보게 했다.
- 3차(121일, `scout_log7.txt`): 한 부족은 찾은 뒤 58일 동안 4번(72·87·102·117일째). 다른 부족은 33일째에 찾고 46·61일째에 갔다가 무리를 놓쳐 63~81일째에 여덟 방향을 돌고 82일째에 다시 찾아 95·108일째에 갔다. 곁의 무리가 1마리씩 남은 부족은 81일째부터 다시 여덟 방향을 돌았다. 사냥패 10번에 14마리, 굶어 죽은 사람 0, 인구 15 → 30명.
- 확인하지 않은 것: 화면에서 눈으로 본 모습(기록 파일로만 확인), 다른 시드.

**왜 이렇게 했는가**
- 정찰 간격만 늘리는 방법(무리를 알면 n일에 한 번)은 버렸다: 여전히 여덟 방향을 60칸씩 돌아서 "먼 정찰"이 그대로다. 아는 방향만 가게 하는 쪽이 화면에서 "저쪽에 무리가 있다는 것을 안다"로 읽힌다.
- 작은 무리를 아는 부족이 다른 방향을 살피지 않는 것은 받아들였다 — 그 사이 무리가 쉬어 불어날 수 있다(확인 목록 관찰).

## 2026-11-16 — R3 8년 Play: 사냥한 터의 회복 확인, 지도 판단 반영

**한 일**
- 6배속 316일(8년) Play(시드 12345, 부족을 고르지 않은 상태, 세 부족). `execute_code`로 `clock.DayAdvanced`·`HuntSucceeded`·`StarvedToDeath`에 람다를 걸어 날마다 무리별 사슴 수·부족 식량·사냥을 `Captures/r3_recover_log.txt`에 적었다. 코드는 바꾸지 않았다.
- 사용자 판단: R1·R2의 지도(게임 화면의 땅, 지역 코어 디버그 지도, 식생 지도, 열매 달린 칸과 벤 자리)가 잘 읽힌다 → `Progress.md`와 `CLAUDE.md` 4번 표의 "사용자 판단 대기"를 닫았다.

**결과**
- 회복: 한 부족이 64~150일째에 7마리를 잡은 터(9 → 3~5마리)는 그 부족이 176일째부터 다른 터로 사냥패를 보내자 60일에 9마리, 100일에 11마리가 됐다. headless의 3~5년보다 빠르다(1.5~2.5년) — 다 비기 전에 사냥이 멈췄다.
- 15일마다 사냥패가 가는 터는 250일 동안 3~6마리에 머물렀다(봄에 6, 겨울에 3).
- 1~2마리까지 준 터 3곳은 8년째에도 1~3마리다. 한 곳은 첫 30일에 4마리를 잡혔고, 두 곳은 사냥 기록 없이 1~3년째 겨울마다 줄었다(원인 확인하지 않음 — 구역 상한은 다른 터와 비슷했다).
- 사냥패 27번에 39마리. 한 부족은 13번에 23마리를 잡아 13마리 무리가 120일에 2마리가 됐다.
- 지역 전체의 사슴은 봄 75~92 / 겨울 46~68마리로 유지됐다. 화면의 수와 구역 합의 차이는 0~2.
- 식량이 해마다 겨울 끝에 0이 된다(부족별 73~100일). 굶어 죽은 사람 6명, 인구 15 → 36명. 213일째쯤 한 부족이 갈라져 수치 부족이 하나 늘었다(동결된 분열 시스템).

**배운 점**
- 하루가 약 3.5초로 돌았다(앞선 기록은 5~10초) — 8년이 20분이면 끝난다.

## 2026-11-16 — R4 무리 명령: 의존·터 옮기기·불 놓기·살피기, 흔적 기록

**한 일**
- 사용자 승인으로 R4 시작("R7까지 진행할 수 있으면 진행").
- `Society/BandOrders`(부족마다 하나), `Society/BandOrderSystem`(명령 실행 + 흔적 기록), `World/TraceLog`, `UI/BandOrdersUI`(미니맵 오른쪽). 씬에 `Canvas/BandOrders`, `BandOrderSystem` 두 개를 하나씩 연결해 Play로 확인.
- 의존 → 터 옮기기(+흔적 기록) → 불 놓기 → 살피기 순서로 하나씩 만들고 각각 커밋했다.

**왜 이렇게 했는가**
- 의존을 "사냥 점수 + 사냥패 간격·사람 수"에 건 까닭: 평소 사냥은 터에서 12칸 안의 짐승만 노려서 점수만 바꾸면 화면에서 달라지는 것이 거의 없다. 먼 무리로 가는 사냥패의 빈도가 사냥 압력(R3)을 정하므로 여기에 걸어야 "사냥에 기대면 둘레의 사슴이 준다"로 이어진다.
- 채집 점수를 내리는 방식은 버렸다: 채집(3)이 벌목·채광(2) 아래로 내려가 먹을 것을 구하지 않게 된다.
- 터 옮기기를 "사람들이 다 모인 뒤 정착지가 생긴다"가 아니라 "자리가 먼저 바뀌고 사람이 걸어간다"로 한 까닭: 밤 모임·채집 기준점이 정착지 자리를 읽으므로 자리만 바꾸면 기존 작업 AI가 그대로 사람을 옮긴다. 이동 중 상태를 새로 만들면 부족원 AI에 기능을 더하게 된다(4번 구현 원칙 2).
- 불은 새 작업 종류(`JobType.SetFire`) 하나만 작업 AI에 넣고 번짐·탄 자리·기록은 `BandOrderSystem`에 두었다. 플레이어가 식생을 직접 바꾸지 않는다는 결정(6.1 "식생을 바꾸는 손")을 지키려고 사람이 걸어가 놓게 했다.
- 흔적 기록의 정착지 칸은 날마다 부족의 정착지 자리를 읽어 적는다(자리가 바뀌면 앞 기록을 닫음) — 옮기는 코드와 묶지 않아 다른 경로로 자리가 바뀌어도 기록된다.

**막힌 점·해결**
- 불 놓기 작업이 5일 동안 실행되지 않았다: 가던 사람이 지치거나 밤이 되어 작업을 내려놓으면 작업이 취소되어 목록에서 사라진다. → 명령이 남아 있는 동안 0.5초마다 작업이 있는지 보고 없으면 다시 건다(`KeepFireJobs`).
- 처음 값(풀밭 0.5·덤불 0.68·숲 0.6, 봄 0.8)으로는 3칸만 타고 멎었다: 네 이웃 격자에서 불이 이어지려면 칸마다의 확률이 0.6쯤을 넘어야 한다. → 0.7·0.8·0.72, 계절 0.85~1.15로 올렸더니 봄의 덤불에서 상한까지(229칸) 탔다. 계절 차이가 상한에 가려지는지는 확인 목록에 남겼다.
- `out string reason`을 `||`의 뒤쪽에서만 쓰면 CS0165(할당되지 않은 변수) — 먼저 null로 선언했다.

**확인하지 않은 것**
- 실제 마우스 클릭으로 자리 고르기(코드로 `OrderMove`·`OrderFire`를 불렀다), 탄 자리의 여러 해 회복, 다른 시드.

## 2026-11-16 — R4 연 단위 함수, R5 시대 넘기기(100년, 같은 터)

**한 일**
- `Society/BandYearModel`(순수 C#), `Simulation/EraTransition` + `EraConfig`(에셋 `Assets/Config/EraConfig.asset`), 명령 창에 [시대를 넘긴다]. 씬에 `EraTransition` 오브젝트 하나.
- 곁들여 고친 것: `WorldGenerator.RefreshRegionTiles`(해 넘김의 다시 칠하기를 떼어 냄), `SimulationClock.JumpToDay`, `SimulationManager.SyncRegionYear`, `BuildingManager.TryPlaceFinishedBuilding`, `BuildingPlannerSystem.TryFindSite` 공개, `TraceLog.BurnedTiles`, `BandOrderSystem.ApplyTracesToLand`.

**왜 이렇게 했는가**
- 건너뛰기 조건·단위는 정해지지 않은 항목이라 Config의 임시값(40일 뒤, 100년, 한 번)으로 두고 확인 목록에 올렸다.
- 100년을 한 프레임에 계산하지 않고 해마다 한 프레임씩 쉰다: 계산이 15~20초 걸려 화면이 멎는 것을 피하고, 식생이 해마다 바뀌는 것이 그대로 보인다.
- 불 놓은 자리를 건너뛴 끝에 풀밭으로 되돌린다: 식생 계산대로 두면 100년 뒤에는 숲으로 돌아가 흔적이 사라진다. 게임 의도 문서의 "흔적 발견"에 필요해서 "후손이 풀밭으로 두었다"로 처리했다 — 식생 계산과 어긋나는 처리라 확인 목록에 [결정]으로 적었다.
- 성장 함수(`SettlementGrowth`)는 따로 만들지 않았다: 지금 필요한 것은 사람 수 → 집·창고 수뿐이고, 자리는 `BuildingPlannerSystem.TryFindSite`를 그대로 쓴다.

**막힌 점·해결**
- 첫 100년에서 사냥이 0마리였다. 원인 셋: (1) 먹을 것이 모자랄 때만 사냥하게 써서 식물만으로 차면 사냥하지 않았다 → 해마다 둘레 사슴의 정해진 비율을 잡게 했다. (2) `RegionSimulation.StepYear`는 동물 개체 수를 돌리지 않는다(플레이 중에는 `AnimalManager`가 날마다 돌린다) → `BandYearModel.StepFaunaYear`를 건너뛰는 해마다 부른다. (3) `RegionFauna.HerbivoresIn`은 칸이 아니라 구역 좌표를 받는다 → 구역 좌표로 넘겼다. 사냥이 닿는 거리도 채집(2구역)과 따로 6구역으로 두었다(사냥패는 60칸까지 간다).
- 고친 뒤 60년 계산: "사냥에 기댄다"에서 둘레의 사슴 14 → 4마리로 줄어 유지, 사람 6 → 19.5명.

**확인하지 않은 것**
- 고친 사냥 계산의 시대 넘기기는 수치만 확인했다(터 32,210, "사냥에 기댄다": 사람 5 → 22명, 227마리 사냥, 둘레의 사슴 14 → 4마리 — 화면은 고치기 전 판으로 봤다). 터를 옮긴 판의 시대 전환, 사람이 줄거나 0이 되는 경우, 다른 시드, 실제 마우스 입력.

## 2026-11-16 — R6 세계 지도: 육각 타일 세계, 세계 지도 화면, 살피기와 떠나기

**한 일**
- `World/HexWorld`(순수 C# — 24×16 육각 타일의 고도·기온·강수·큰 강·기반암·바이옴, 가뭄 변동 함수), `World/WorldSession`(한 판 동안 이어지는 세계 상태 — 지금 타일, 살핀 타일, 남은 갈래, 들고 가는 것), `Simulation/WorldMapSystem` + `WorldMapConfig`(살피기·떠나기), `UI/WorldMapUI`(M 키). `WorldGenerator`가 지금 타일의 시드와 기후로 지형 지도를 만든다.
- 씬: 루트 `WorldMapSystem`, `Canvas`의 자식 `WorldMap`, `Tilemap`의 `WorldGenerator.worldMapConfig`.

**왜 이렇게 했는가**
- 시작 전에 정하기로 한 것(칸 수, 육각 타일의 방향·좌표, 진입 범위, 추정 풍부도의 형태)은 사용자 지시("R7까지 진행, 나중에 확인")에 따라 임시안으로 두고 확인 목록에 [결정]으로 올렸다.
- 시작 타일은 기준 기후에 가장 가까운 타일로 고르고 씬의 시드·기준 기후를 그대로 쓴다: R1~R5에서 확인한 시작 판(세 부족의 자리, 사슴의 터)이 달라지지 않는다.
- 떠날 때 씬을 다시 연다: 지형 지도·동물·건물·작업·2층 상태를 그 자리에서 갈아 끼우는 것보다 단순하고, "처음부터"가 이미 같은 방식이다. 대신 사람 이름·믿음 내용·지도자·흔적 기록이 이어지지 않는다(확인 목록). 씬 너머로 남길 것은 정적 클래스 `WorldSession`에 둔다.
- 살핀 타일의 먹을 것 어림은 바이옴마다 정해 둔 말 한 줄이다: 타일마다 지형 지도를 미리 계산하면 한 장에 여러 초가 걸리고, 숫자를 보여 주지 않는다는 원칙(3번 원칙 4)에도 말이 맞다.
- 남은 갈래는 `BandYearModel` 대신 타일의 강수에서 나온 상한으로 늘고 준다: 연 단위 함수는 지형 지도(구역 식량·사슴)가 있어야 돈다.

**확인하지 않은 것**
- 세계 지도 화면을 눈으로 본 확인, 모두 떠나는 경우, 떠나온 땅으로 돌아가 남은 갈래와 합치는 경우, 실제 키보드·마우스 입력.

## 2026-11-16 — R7 시작: 권위 계산을 2층으로, 기대와 공 돌리기(MeaningSystem), 굶주림 멈춤

**한 일**
- 층 경계: `TribeManager.ApplyAuthorityGain`을 지우고 `NeedsTicked` 신호를 냈다. `LeadershipSystem`이 받아 같은 계산을 한다(값은 `TribeManager.AuthorityConfig`로 읽음).
- `Society/MeaningSystem` + `MeaningConfig`(에셋 `Assets/Config/MeaningConfig.asset`): 기대(S1)와 공 돌리기(S2). 씬 루트에 `MeaningSystem` 오브젝트 하나.
- `UrgentEventSystem`: 플레이어 부족의 창고가 3일 비면 Outcome을 내고 멈춘다(`UrgentEventConfig.pauseAfterHungryDays`·`hungerStakes`).

**왜 이렇게 했는가**
- 위기 설계와 역할 나눔은 사용자 결정이 먼저라서, 결정 없이 할 수 있는 것부터 했다: 1층 → 2층 직접 호출 하나를 신호로 바꾸는 것, `OutcomeLog`에 첫 구독자를 붙이는 것, 재설계에서 생긴 땅의 압력(먹을 것) 하나를 멈춤으로 알리는 것.
- 공 돌리기를 믿음 내용 18종에 넣지 않고 따로 두었다: 18종은 정해 둔 목록(에셋)이고 동결 상태다. 본 대상마다 생기는 것을 거기에 넣으려면 `BeliefSystem`을 고쳐야 한다. 대신 지금은 행동에 영향이 없다 — 의미 슬롯을 만들 때 잇는다.
- 굶주림 멈춤은 막는 방법을 알려 주지 않는다(문구는 "먹을 것이 바닥났다"뿐): 터를 옮길지 무엇에 기댈지는 플레이어가 지도를 보고 정한다(3번 원칙 4).
- 늑대 무리 위기와 첫 시련은 켜지 않았다: 반복 구조와 믿음이 생기는 조건이 정해지지 않았다.

**확인 (Play, 시드 12345, 6배속 29일)**
- 권위 24일째 15.46 → 29일째 17.53. 채집만으로 먹을 것의 기대 0.50 → 0.73(21일째).
- 시험으로 넣은 나쁜 일 4번(본 것: 늑대 0.7, 검은 돌 0.9): 해석 틀 때문에 늑대(0.7 × 1)가 검은 돌(0.9 × 0.6)보다 앞서 골라졌고, 세 번째에 "Blue Forest 사람들은 늑대를 꺼리기 시작했다", 믿음 자원 46 → 56.
- 창고를 비운 지 3일째에 멈춤(timeScale 0)과 Outcome. 오류 0.

**확인하지 않은 것**
- 시험으로 넣지 않고 공이 돌아가는 경우(29일 동안 0건 — 기준을 넘은 일 2건은 본 것이 없었다), 옅어지고 잊히는 것, 다른 부족(사람 유닛일 때)의 기대, 시대 넘기기·먼 땅으로 떠난 뒤의 상태(씬을 다시 열면 기대와 생각이 비워진다).

**배운 점**
- 기대가 결과를 따라가게 하면 "놀라움"은 저절로 드물어진다. 평소 일의 중요도가 낮으면 이 규칙은 어려운 때에만 움직인다 — 평소에도 움직이게 할지는 값(기준·중요도)으로 정할 일이다.

## 2026-11-16 — R7 이어서: 질병 숙고 분리, 규범, 장례 관습 슬롯과 무덤 터, 굶주린 늑대

**한 일**
- `Society/DiseaseResponse`(새 컴포넌트, `SocietySystem`에 연결): `DiseaseSystem`에서 숙고·믿음·권위 호출을 떼어 옮겼다. `DiseaseSystem`은 `FellSick` 신호만 낸다.
- `MeaningSystem`: 함께 본 사람 수 배율(S3), 규범(S4 — `IBehaviorModifier`), 의미 슬롯 한 가지(S8 — 첫 죽음 → 장례 관습 → 무덤 터). `LandmarkKind.Grave`, `WorldGenerator.AddLandmark`, `SimulationManager.DeathRegistered`, `JobAssignmentSystem.IsForbiddenTarget`, 정착지 정보 창의 "믿음" 줄.
- `CrisisSystem.WolvesAreHungry` + `CrisisConfig.triggerByHungryWolves`·`deerPerWolfBelow`, 늑대 무리 위기를 다시 켬.
- 곁들여 고친 문구: "미르는도 앓기 시작했다" → "미르도 앓기 시작했다".

**왜 이렇게 했는가**
- 사용자 지시("R7까지 계속 진행, 마지막에 확인")에 따라 위기 설계와 역할 나눔을 임시안으로 정하고 확인 목록에 [결정]으로 올렸다.
- 늑대를 날수 대신 사슴 수에 걸었다: 20일마다 같은 위기가 오는 문제를 없애면서 강수 → 풀 → 사슴 → 늑대 → 사람의 사슬에 위기를 넣는다. 가뭄 해나 사슴을 많이 잡은 해의 겨울에 온다.
- 의미 슬롯은 3계층 문서가 처음 만들 것으로 적은 사건형 한 가지(죽음 → 장례 관습)로 했다. 답이 굳은 결과가 지도에 남고(무덤 터) 시대를 넘겨도 남는 흔적이 된다.
- 규범을 사냥 점수에 더하는 값이 아니라 "그 대상을 고르지 않음"으로 했다: 사냥 점수는 일 종류를 고를 때 쓰이고 대상은 그 뒤에 정해져서, 점수로는 특정 짐승만 피하게 할 수 없다.
- 3층이 믿음 내용을 직접 쓰는 곳(`CrisisSystem.Avert` 등)은 손대지 않았다: 위기를 막았을 때 믿음이 생기는 조건이 정해져야 옮길 자리가 정해진다.

**확인 (Play, 시드 12345, 6배속 40일)**
- 병 신호 → "병이 돈다" 숙고 → 3일째 믿음 내용. 새를 따라갈 점수 0 → +1.5, 흰 사슴 사냥 가중치 음의 무한대.
- 8일째 죽음 → 물음(터 곁 1.00 / 물가 0.57 / 숲 1.47) → 플레이어가 관여한 좋은 일 4번에 샘 곁 2.73(공 돌리기 횟수는 그대로) → 14일째 "죽은 이를 남서쪽 샘 곁에 둔다" → 무덤 터.
- 겨울 31~33일째 위기 없음(사슴 77~81 / 늑대 8), 기준을 시험값으로 올린 다음 날 예고·멈춤, 40일째 습격, 죽은 사람이 무덤 터로 감. 오류 0.

**막힌 점·해결**
- `LandmarkKind`에 종류를 더하면 종류를 차례로 돌리는 코드(`Enum.GetValues` 길이)가 지도를 만들 때 무덤 터를 놓고, 시작 판의 장소 배치가 달라진다 → 땅이 만든 종류 수를 상수 4로 고정했다.
- 첫 Play에서 무덤 터가 샘 바로 옆 칸에 서서 아이콘이 겹쳤다 → 장소에서 2~4칸 띄우게 고쳤다(고친 뒤의 화면은 다시 보지 않았다).

**확인하지 않은 것**
- 시험으로 넣지 않고 규범·관습이 생기는 판, 땅에서 온 답으로 굳는 판, 굶주린 늑대가 시험값 없이 오는 판, 터를 옮긴 뒤의 새 무덤 터, 시대 넘기기·먼 땅으로 떠난 뒤의 상태.

## 2026-11-23 — 사용자 결정 없이 할 수 있는 남은 작업: 두 지도 잇기, 저장 최소형, 개간, 이웃 부족의 연 단위 함수, 다른 부족의 의존, 타일 값 → 기복·돌

**한 일**
- R6-4 두 지도 잇기: `World/RegionMemory`(떠난 땅의 기록), `RegionVegetation.CopyChangeableState/RestoreChangeableState`, `RegionSimulation.RestoreYear`, `WorldGenerator.RegionPrerunDone` 이벤트, `WorldMapSystem`(떠날 때 기록, 돌아올 때 덮기·따라잡기·건물·무덤 터·흔적), `BuildingManager.PlaceRuin`, `BandOrderSystem.RestoreTrace`, `HumanManager.SpawnHumanGroups`의 첫 자리 지정, 세계 지도 정보 창의 말 두 줄.
- R5 저장 최소형: `Simulation/SaveSystem`(씬에 `SaveSystem` 오브젝트로 연결), `TraceLog`·`RegionMemory`의 `Write`/`Read`, `WorldSession.PrepareRestore`, `ArrivalData.FromSave`·`ToolTier`.
- R4 개간: `BandOrders.HasClearTarget`, `BandOrderSystem.TryOrderClear`·`KeepClearJobs`, 작업 AI의 벌목 점수·나무 넉넉함 예외, 명령 창의 [개간] 버튼(땅에 손대기 줄을 두 버튼으로), `TraceLog.ClearedTiles`·`Clearings`, 시대를 넘긴 뒤 개간한 칸을 풀밭으로.
- R4 이웃 부족(수치)의 연 단위 함수(`RivalConfig.useBandYearModel`), 다른 부족의 의존 규칙(`BandOrderSystem.FillOtherTribeOrders`).
- R6-2 일부: 지형 종류 → 기복·산의 비율, 기반암 → 돌·광석 광맥(`WorldMapConfig`, 시작 타일 기준 상대값).
- 곁들여 고친 것: `WorldGenerator.Start`가 `SimulationManager.Start`가 이미 만든 땅을 다시 만들던 것.

**왜 이렇게 했는가**
- 사용자 지시("지금 작업 계획된 거 끝까지 마무리")에 따라, 확인 목록의 [결정]을 기다리지 않고 할 수 있는 항목을 했다. 위기 설계·역할 나눔·세계 지도의 칸 수와 가장자리 대응·1차 생산 다시 계산처럼 사용자 결정이 먼저인 것은 하지 않았다.
- 떠난 땅은 통째로 저장하지 않고 시드 + 사람이 바꾼 값으로 남겼다(게임 의도 문서 6장 "떠날 때는 흔적 기록과 바뀐 값만 저장한다"). 땅의 나머지는 같은 시드로 다시 만들면 같다. 버린 안: 지형 지도 씬을 여러 개 띄워 두기(메모리·시뮬레이션 비용), 떠날 때의 타일 배열을 통째로 남기기(따라잡기와 맞지 않는다).
- 기록을 덮는 자리를 사전 실행 직후로 잡았다: 타일을 칠한 뒤에 덮으면 첫 화면이 다시 만든 땅으로 보였다가 바뀌고, 사람이 서는 자리(먹을 것이 넉넉한 곳)도 덮기 전 땅으로 정해진다.
- 저장은 떠난 땅의 기록과 같은 형식을 쓰고, 불러오기는 먼 땅에서 올 때의 길을 그대로 탔다 — 새 복원 경로를 따로 만들지 않아 확인할 길이 하나로 준다. 이진 형식은 칸마다 값이 6만 5천 개라서다.
- 개간은 새 작업 종류를 만들지 않고 기존 벌목 작업을 미리 걸어 두는 방식으로 했다: 작업 AI에 기능을 더하지 않는다는 원칙(4번 구현 원칙 2)에 맞춰 바꾼 곳은 점수 한 줄과 나무 넉넉함 예외 하나다.
- 이웃 부족의 하루 1% 규칙은 한 해에 약 1.5배라 땅과 상관없이 늘기만 했다. 연 단위 함수로 바꾸면 이웃도 땅이 먹여 살릴 만큼만 살고 둘레의 사슴·숲에 흔적을 남긴다. 2층 파일이지만 R7에서 2층을 다시 연 범위이고, Config로 예전 규칙을 다시 켤 수 있게 두었다.
- 기복·돌·광석은 시작 타일로 나눈 상대값으로 했다: 사용자가 읽힌다고 판단한 시작 땅(R1·R2)이 그대로 남는다.

**구현 방식·사용 기술**
- `RegionMemory`는 칸마다 식생 단계·까닭·까닭의 해·회복 진행·가뭄 압박과 구역마다 사슴·늑대 수를 복사한다. 따라잡기는 `RegionSimulation.StepYear` → `BandYearModel.StepFaunaYear` → 남은 갈래의 `BandYearModel.StepYear`를 해마다 돈다(`EraTransition`과 같은 순서).
- 저장 파일: 매직·판 번호 → 세계 → 떠난 땅의 기록들 → 지금 땅 → 플레이어 부족 → 이웃 부족, 임시 파일에 쓴 뒤 바꿔 넣기.

**확인 (Play, 시드 12345)**
- 두 지도 잇기: 6명 가운데 3명이 이웃 타일로 떠난 뒤 10년 만에 돌아옴 → 지역 코어의 해 280 → 290, 탄 120칸이 덤불, 남아 있던 3명이 5명으로 합쳐 9명, 집 4채가 무리의 것. 모두 떠났다 3년 뒤 돌아옴 → 집 4채가 버려진 건물, 해 293.
- 저장: 고른 첫날(불 120칸·집 2채·나무 33·돌 7·사냥에 기댐) 적고 불러옴 → 그대로, 이웃 부족 2곳. 먼 땅에서 적고 불러옴 → 타일·남은 갈래·떠난 땅의 기록 그대로. 알림이 다른 용도의 캔버스에 붙던 것을 고쳤다.
- 개간: 81칸을 19일에 다 벰, 기록창 한 줄, 나무 760.
- 이웃 부족: 30년에 5 → 13·14명(가뭄 해에 둘레 사슴이 줄었다 돌아옴).
- 다른 부족의 의존: 6배속 15일 — 무리를 아는 부족은 14일 가운데 12일 사냥 쪽, 다른 두 부족은 채집 쪽(`Captures/r4_other_orders_log2.txt`). 굶어 죽은 사람 0.
- 타일 값: 평지·퇴적암 타일의 산 1,747칸·돌 1,258칸·광석 408칸(시작 타일 2,621·2,852·739).
- 터를 옮긴 판의 시대 넘기기: 옛 터의 버려진 건물 3채가 100년 뒤에도 남음, 길 25칸은 모두 새 터 둘레.

**막힌 점·해결**
- 처음 돌아왔을 때 땅이 기록 없이 새로 만든 모습이었다(지역 코어의 해 280, 탄 자리 없음) — 그런데 건물과 기록창 문장은 돌아온 판으로 나왔다. 땅을 두 번 만들고 있었다: `SimulationManager.Start`가 먼저 만들고(그때 기록을 덮음) `WorldGenerator.Start`가 다시 만들었다. `WorldGenerator.Start`가 이미 만든 땅이면 건너뛰게 고쳤다 — 그동안 씬을 열 때마다 사전 실행이 두 번 돌고 있었다.
- 이웃 부족의 사람 수가 5명에 묶였다: 해마다 정수로 반올림한 값에서 다시 시작해 한 해의 증가(0.25명)가 버려졌다 → 소수 상태를 이어 가고 바깥에서 바뀐 때만 맞추게 했다.
- 다른 부족의 의존이 거의 늘 채집 쪽이었다: "지금 본 무리"(`HasHerdSighting`)는 사냥패가 떠나면 지워진다 → 무리가 있다고 기억하는 방향(`HerdKnownInDirection`)도 보게 했다.
- 기복 배율이 산의 양을 바꾸지 못했다: 산은 고도 상위 비율로 정해진다 → 그 비율에도 같은 배율을 곱했다.
- `RegionCoreSettings.Clone`이 이미 있어 같은 이름을 하나 더 만들었다가 컴파일 오류 → 지웠다.

**확인하지 않은 것**
- 사람이 실제 키보드로 F5/F9, [개간] 버튼, 세계 지도 정보 창의 새 문장을 눌러 보고 읽은 것(코드 호출로만 확인), 개간한 자리에 사슴이 모이는 것, 두 터 사이를 오래 오간 판의 길 띠, 돌아온 땅의 남은 갈래 수가 세계 지도에 보이던 수와 얼마나 다른지.

**배운 점**
- Start 순서에 기대는 두 생성 호출은 겉으로 멀쩡해 보여도(같은 시드라 같은 땅) 앞의 생성에 걸어 둔 일을 지운다. "이미 만들었으면 건너뜀"은 생성 함수 쪽에 두는 편이 안전하다.

## 2026-11-23 — 한 판 플레이 뒤의 피드백 반영: 건설 버그, 화면 정리와 글꼴, 사냥패·무리 자국·땅의 일로 멈춤

**한 일**
- MCP로 한 판을 돌려 봤다(Stone Hill, 63일 + 시대 넘기기). 사용자 판단: "할 일이 없고 화면이 보기 싫다. 글자 정보가 많고 글씨체에 느낌이 없다." → 추천안대로 진행.
- 버그: 다 짓지 못한 건물에 건설 작업이 없으면 다시 걸어 둔다(`BuildingManager.KeepBuildJobs`).
- 화면: 글꼴 Galmuri(OFL)와 흙빛 패널(`UIStyleConfig`), 무리 명령을 화면 아래 가운데 가로 바로 다시 만듦(`BandOrdersUI`), 개입 바는 [권능]으로 여닫음(`GodUI.SetInterventionDock`), 부족 패널은 머리 줄만, 공통된 믿음은 스스로 펼쳐지지 않음, 위 띠에서 묶음 이름·정착지·묶는 힘을 빼고 자원에 색 점, 날짜를 "n해째 계절 n일"로, 세계 지도 버튼을 미니맵 위로.
- 할 일: 의존 칸마다 사냥패의 최소 마릿수(6·5·4·3·2), 정찰꾼이 본 무리의 발굽 자국(`HerdTrackView`, 씬에 오브젝트 추가), 멈춤을 땅의 일(계절·가뭄·열매 바닥·무리 발견)로 바꾸고 큰 숙고의 멈춤은 뺌, 멈춘 까닭 알림.

**왜 이렇게 했는가**
- 플레이에서 본 것: 63일 동안 창고가 지어지지 않았고(건설 작업이 한 번 사라지면 다시 생기지 않았다), "사냥에 기댄다"로 16일을 두어도 사냥패가 나가지 않았고(본 무리가 4마리보다 적었다), 20일에 여섯 번 병·도전·씨족 숙고로 멈췄다. 화면은 실제로 쓰는 무리 명령이 구석에 있고 가운데는 믿음·지도자 정보였다.
- 무리 명령을 가운데로 옮기고 2층 패널을 접은 것은 새 기능 없이 "이 게임에서 하는 일"을 화면이 말하게 하는 가장 작은 변경이다. 2층 시스템은 그대로 돈다(동결 유지) — 보이는 자리만 바꿨다.
- 멈춤의 까닭을 2층 사건에서 땅의 일로 바꾼 것은 멈출 때마다 플레이어가 터·의존을 다시 정할 재료를 보게 하려는 것이다. 무엇을 하라고는 적지 않는다(3번 원칙 4).
- 무리의 자국은 부족이 기억하는 칸만 보인다 — 지금 무리가 있는 자리나 마릿수를 보이면 지도를 읽지 않아도 되는 표시가 된다.
- 굶주림으로 죽는 규칙은 넣지 않았다(사용자와 정한 범위 — 뒤로 미룸).

**확인 (Play, 시드 12345, Stone Hill, 6배속)**
- 8일째에 창고 1·거주지 2가 서고 작업장을 짓는 중(고치기 전에는 63일 동안 0채).
- "사냥에 기댄다" 31일: 사냥패가 5·6·11·12·18일째에 고기를 가져옴, 가을 창고 165(앞선 판 90), 멈춤 5번(무리 발견 2, 계절 3), 병·도전 숙고로는 멈추지 않음.
- 화면 캡처 `Captures/ui_03_days.png`, `ui_05_notice.png`.

**막힌 점·해결**
- 개입 바의 상태 줄이 멈춘 까닭을 알리고 있었는데 바를 접으면 안 보인다 → 위 띠 아래 알림을 새로 만들었다.
- 부족 패널의 첫 자식이 테두리(`__Border`)라 "첫 자식만 남기고 끄기"가 머리 줄을 껐다 → 이름으로 가렸다.
- 한글·따옴표가 든 큰 패치를 Bash 히어독으로 넘기다 깨졌다 → Write로 .py 파일을 만들어 실행했다.

**확인하지 않은 것**
- 실제 마우스로 새 바의 버튼을 누른 것(코드 호출과 캡처로만 봤다), 작은 Game 창에서의 겹침, 가뭄·열매 바닥 멈춤이 시험값 없이 뜨는 판, 사냥에 기댄 판에서 그 터의 사슴이 여러 해에 걸쳐 주는 것.
