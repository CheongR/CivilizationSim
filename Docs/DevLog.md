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
