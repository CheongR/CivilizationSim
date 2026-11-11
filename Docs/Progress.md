# 진행 상황

> 이 문서는 **현재 상태만** 적고 덮어써서 최신으로 유지한다. 경위는 `Docs/DevLog.md`, 시스템별 설계는 `Docs/TechNotes.md`.
> 기준 문서: `Docs/Design/GameIntent.md`(게임 의도 문서) > `Docs/Design/RedesignPlan.md`(재설계 계획). 원칙·결정은 `CLAUDE.md` 3·6번.

범례: `[x]` 완료(씬 연결 + Play 확인, 또는 headless 확인) · `[~]` 부분 완료 · `[ ]` 미착수 · `⏸` 보류(설계 미정)
**확인 수준**: `[x]`는 전부 Play(MCP — 코드 호출·리플렉션·스크린샷)나 headless 실행으로 확인한 것이다. 사람이 실제 입력으로 확인한 항목은 아직 없다.

---

## 1. 다음 할 일

**다음 단계: R3 — 동물 개체 수와 계절 이동** (사용자 승인 뒤 시작)

1. [ ] `RegionZones`에 구역별 풀(`RegionVegetation.Forage`)과 종별 개체 수를 더함 — 풀·포식·사냥 압력으로 해마다 늘고 줄고, 계절에 따라 구역 사이를 옮김 (headless 검증)
2. [ ] 화면의 `Animal` 개체를 사람이 있는 구역 둘레의 개체 수에 맞춰 낳고 거둠(`AnimalManager.SpawnHerd`·`Kill` 재사용). 특이 개체와 플레이어가 빙의한 개체는 따로 유지
3. [ ] 사냥이 구역의 개체 수에서 빼고, 사냥을 많이 한 구역의 개체 수가 줄었다가 몇 해 뒤 돌아오는지 확인(headless + 화면)

**사용자가 판단할 것** (지도 이미지)
- [ ] 열매 달린 칸의 수와 식생으로 터의 넉넉함이 읽히는지, 벤 자리가 지도에서 보이는지 — `Captures/r2_zones_start.png`, `r2_cut_settlement.png` (재설계 계획 R2)
- [ ] 게임 화면의 땅이 읽히는지 — `Captures/r1_region_map_full.png`, `r1_region_settlement.png` (재설계 계획 R1)
- [ ] 지역 코어 디버그 지도 — `Captures/region_land_*.png`, `region_season_*.png` (게임 의도 문서 7장 1단계 완료 기준 4·5)
- [ ] 식생 지도 — `Captures/region_vegetation_1000.png`, `region_vegetation_burn_1000.png` (7장 2단계)

**남은 결정** (`Docs/Design/RedesignPlan.md` 5장)
- [ ] 건너뛰기 조건과 단위(1년·10년·100년) — R5 전
- [ ] 세계 지도의 칸 수, 지형 지도 사이를 오가는 방식 — R6 전
- [ ] R7로 미룬 것: 위기 설계, 무리 명령과 믿음·빙의·꿈의 역할 나눔, 사람의 상호작용 알고리즘 나머지, 인구 성장 방식

## 2. 재설계 단계 (R0~R7)

- [x] **R0 문서 정리** — 기준 문서 순서, `CLAUDE.md` 2~5·9·10번, 문서 통폐합(확인 목록을 이 문서로, 옛 기획 문서 4개를 `Docs/Archive/`로)
- [x] **R1 지역 코어를 게임 맵에 연결** (지도가 읽히는지는 사용자 판단 대기)
  - [x] 지역 코어: 고도·흐름·강·HAND, 계절별 물 수지 (headless — 완료 기준 1·2·3 수치 통과, 4·5는 사용자 판단 대기)
  - [x] 식생과 해마다의 강수, 사전 실행 280년, 터 예측 (headless — 지도 판단 대기)
  - [x] 늑대 무리 위기와 첫 시련을 Config로 끔
  - [x] 맵 256×256 (씬의 `WorldGenerator`·`CameraController`)
  - [x] `WorldGenerator`가 지역 코어에서 타일을 만듦 — 습지·범람원·덤불 타일 추가, 얕은 물줄기는 건널 수 있음
  - [x] 게임의 해가 바뀌면 지역 코어를 한 해 돌리고 식생이 바뀐 칸을 다시 칠함
- [x] **R2 구역별 풍부도** (열매 달린 칸으로 터의 넉넉함이 읽히는지는 사용자 판단 대기)
  - [x] 구역 크기 8×8칸 (사용자 결정)
  - [x] `RegionZones`: 구역마다 식량이 식생·계절·그해 수분만큼 자라고 상함, 열매 자리 (headless — 안정성·재현·가뭄·터 예측·벌목 통과)
  - [x] 채집은 구역에서 덜어 내고, 벌목은 `RegionVegetation.Cut`으로 그 칸을 풀밭으로 바꿈
  - [x] `WildFoodRegenSystem`이 하루마다 구역을 갱신하고 열매 달린 칸을 타일·아이콘에 옮김
  - [x] 나무 아이콘이 식생 변화(해 넘김·벌목)를 따라감
- [ ] **R3 동물 개체 수와 계절 이동** — 구역별 개체 수, 풀·포식·사냥 압력, 화면의 개체는 표현
- [ ] **R4 무리와 명령** — `BandOrders`(의존 → 터 → 불·개간 → 살피기), 흔적 기록(`TraceLog`), 연 단위 함수(`BandYearModel`)
- [ ] **R5 시대 전환과 흔적 발견** — 성장 함수(`SettlementGrowth`), `EraTransition`, 저장 최소형
- [ ] **R6 세계 지도, 정찰, 이주, 분파**
- [ ] **R7 2층 다시 열기** — 층 경계 정리, Outcome → 믿음, 위기 설계

**단계와 무관한 기반**
- [x] A* 경로 탐색, 카메라(엣지 스크롤·줌·WASD), 미니맵, 구조화 이벤트 로그, 기록창, 맵 연출, UI 공통 스타일
- [ ] 저장·불러오기 (R5에서 최소형)
- [ ] 실제 아트(지금은 전부 placeholder), 한글 글꼴 고정

## 3. 현재 상태 요약

- 게임 화면의 땅은 지역 코어(물 흐름·토양 수분·식생)에서 나온다. 지형 지도는 256×256이고, 게임의 해(40일)가 바뀔 때마다 지역 코어가 한 해 돌아 식생이 바뀐 칸이 다시 칠해진다.
- 열매와 나무는 식생에서 나온다: 구역(8×8칸)마다 식량이 식생·계절·그해 수분만큼 자라고, 그 양만큼 열매 달린 칸이 보인다. 나무는 숲·덤불 칸에서 베고, 벤 칸은 풀밭이 된다. 돌·광석은 예전처럼 언덕 타일의 기본값이다.
- **동물·사람의 계산은 아직 예전 방식이다** — 동물은 개체 단위이고 풀·사냥 압력과 이어지지 않는다(R3). 무리 명령·흔적 기록·시대 전환·세계 지도·저장은 없다(차이는 재설계 계획 2.2).
- 2층·3층 시스템(믿음·숙고·지도자·신탁·가호·이웃 부족·신격·갈림길)은 켜져 있고 동결 상태다(`CLAUDE.md` 5번). 늑대 무리 위기와 첫 시련은 꺼 두었다.
- **시간 기준**: 하루 30초(밤 9초는 모닥불 곁 모임), 계절 10일, 한 해 40일(20분). 날짜로 세는 것(식량 소비·숙고·출생·건설)과 Tick(0.5초)으로 도는 것(작업·피로·이동)이 섞여 있어, 하루 길이를 바꾸면 하루 동안의 일의 양이 달라진다 — 바꿀 때는 채집 작업량(`BehaviorConfig.gatherFoodWorkRequired`)을 같이 본다.
- 저장·불러오기는 없다.

## 4. 씬 구성 (`Assets/Scenes/SampleScene.unity`)

| GameObject | 컴포넌트 |
|---|---|
| `SimulationClock` | `SimulationClock`, `TimeControl` |
| `SimulationManager` | `SimulationManager`, `GodManager`, `PossessionSystem`, `DreamSystem`, `BlessingSystem`, `OracleSystem`, `AwarenessSystem`, `TrialSystem`, `TrialBoardSystem`, `DivinitySystem`, `CrisisSystem`, `UrgentEventSystem`, `M0ScenarioSetup`, `TribeSelectionSystem`, `EventQueueManager` |
| `SocietySystem` | `TribeManager`, `SettlementManager`, `BuildingManager`, `BuildingPlannerSystem`, `BeliefSystem`, `LeadershipSystem`, `SuccessionSystem`, `DeliberationSystem`, `ClanSystem`, `DiseaseSystem`, `PopulationGrowthSystem`, `FigureSystem`, `RivalTribeSystem`, `SplitSystem`, `CrossroadsSystem`, `FarmProductionSystem`, `FoodDecaySystem`, `ToolProgressionSystem` |
| `JobSystem` | `JobManager`, `JobAssignmentSystem`, `WorkPriorityManager` |
| `HumanManager` / `HumanMovementSystem` | 같은 이름의 컴포넌트 |
| `HumanViewManager` | `HumanViewManager`, `HumanActivityLabelManager` |
| `Animals` | `AnimalManager`, `AnimalViewManager`, `HuntSignViewManager` |
| `Grid/Tilemap` | `WorldGenerator`, `WildFoodRegenSystem` |
| `ResourceOverly` (이름 오타, 기능 지장 없음) | `ResourceOverlayManager` |
| `SettlementView` | `SettlementViewManager`, `BuildingViewManager`, `RivalTribeViewManager` |
| `FogOfWar` | `FogOfWar` |
| `WorldEffects` | `WorldEffectsManager` |
| `MapInteractionTool` | `MapInteractionModeController`, `UnitSelector` |
| `Main Camera` | `CameraController` |
| `Canvas` | `UIStyleProvider` + 자식 `ResourceBar`(`ResourceBarUI`), `SimulationHudPanel`(`SimulationHud`), `GodPanel`(`GodUI`), `DeliberationPanel`(`DeliberationUI`), `EventFeedPanel`(`EventFeedUI`), `CrisisClock`(`CrisisClockUI`), `UnitInfoPanel`(`UnitInfoUI`), `Minimap`(`MinimapUI`), `CrossroadsPanel`(`CrossroadsUI`), `GameOver`(`GameOverUI`), `DebugOverlay`(`DebugOverlayUI`), `EventModalPanel`(`EventModalUI`) |

씬에 없는 MonoBehaviour: `FederationManager`(휴면), `WorldNameplate`(실행 중 코드가 만듦). Missing Script 0.

## 5. 구현된 시스템

상태는 전부 "씬 연결 + Play(MCP) 확인"이다(지역 코어·식생은 headless 확인). "단계" 칸의 숫자는 보관 문서(구현 계획 0~6단계) 기준이고, 2~6으로 적힌 시스템은 동결 상태다(`CLAUDE.md` 5번). 수치는 전부 임시값(괄호 안이 Config).

| 단계 | 시스템 | 주요 파일 (Config) | 메모 |
|---|---|---|---|
| 기반 | 맵 생성: 256×256, 지형 10종(평원·숲·언덕·산·물·강·물가 + 습지·범람원·덤불). 땅은 지역 코어에서 만든다(아래 "게임 맵 연결"). 식량·나무는 식생에서 나온다(아래 "구역별 풍부도"). 돌·광석은 언덕 타일의 기본값 + 노이즈 영역 + 타일 해시. 자원 아이콘 | `World/WorldGenerator`, `TileType`, `TileData`, `ResourceOverlayManager` | 지형은 코드로 그린 타일(`WorldVisualConfig.useStyledTerrain`). `WorldGenerator.regionCoreConfig`를 비우면 예전의 노이즈 지형과 예전 자원 방식(타일 종류별 기본값, `WildFoodConfig`의 계절별 재생)으로 돈다 |
| 기반 | 시간: 하루 30초, 작업 Tick 0.5초, Space 멈춤·1/2/3 배속, 위 띠 속도 버튼. 계절 4개(10일씩, 봄 시작, 위 띠 표시 + 바뀔 때 기록창), 낮밤(하루의 뒤쪽 30%에 맵이 어두워짐) | `Simulation/SimulationClock`, `TimeControl`, `Core/Season`, `WorldEffectsManager` 밤 어둠 (`TimeConfig`) | 계절은 열매 재생량을 바꾼다(봄 1·여름 2·가을 2·겨울 0, `WildFoodConfig`). 밤에는 사람들이 모닥불 곁에 모인다(아래 "밤 모임·대화") |
| 1 | 밤 모임·대화·소문: 밤이 되면 하던 일을 내려놓고 모닥불 2칸 안으로(따라가기·쉼은 예외), 3칸 안 같은 부족 사람과 무작위로 이야기(3초, 쉬는 틈 2초), 모여 있는 동안 피로가 풀림. 이야기로 아는 특이 개체를 전하고, 부족에 처음 퍼질 때 기록. 정착지 정보에 "도는 이야기" | `Jobs/JobAssignmentSystem.ProcessNight`·`Talked`, `Simulation/AwarenessSystem.HandleTalked`, `Human.NightGathering`·`KnownSacredAnimals`, `UI/UnitInfoUI`, `HumanActivityLabelManager` (`BehaviorConfig` 밤 모임·대화) | 소문의 시작은 특이 개체를 직접 본 사람뿐이다 |
| 기반 | 카메라: WASD·방향키, 휠 줌, 엣지 스크롤(창 밖이면 가장자리로 클램프, 게임 창 포커스가 없으면 멈춤, 포커스를 얻은 뒤에는 빌드는 마우스가 화면에 들어오면·Editor는 게임 화면을 클릭하면 켜짐), 시작 시 첫 정착지로 | `World/CameraController` (`WorldVisualConfig`) | |
| 기반 | 경로 탐색 A*, 데이터/뷰 분리 | `World/AStarPathfinder`, `Unit/HumanMovementSystem`, `HumanViewManager` | |
| 기반 | 구조화 이벤트 로그 + 연대기용 큰 사건 목록 | `Core/SimulationEvent*` (`SimulationEventLogConfig`) | |
| 3계층 뼈대 (1층 쪽) | 1층 사건 기록 `Outcome`·`Clue` + 창구 `OutcomeLog`(`OutcomeRecorded`·`ClueRecorded` 이벤트, `SimulationManager.Outcomes`), 행동 가중치 슬롯 `IBehaviorModifier`(`JobAssignmentSystem.AddBehaviorModifier`) | `Core/Outcome`, `Core/OutcomeLog`, `Jobs/IBehaviorModifier`, `SimulationManager.RecordOutcome`·`RecordDeathOutcome` (`SimulationEventLogConfig` 목격 반경·죽음 중요도·Console 출력, `BehaviorConfig`·`CrisisConfig` 사건 기록 칸) | Outcome을 내는 곳: 사냥 성공·실패, 채집·수확, 위기(습격 피해·피해 없음·막음), 죽음(굶주림·열병·전쟁 — 습격으로 죽은 사람은 위기 Outcome에 포함). Clue는 길잡이 짐승의 지각 사건(N10)에서 나오고, Outcome의 "직전에 본 것"에 30초 창으로 묶인다. 구독자는 아직 없음. 행동 가중치 슬롯에는 믿음 내용(`BeliefSystem`)·신탁(`OracleSystem`)이, 곱하는 값 슬롯 `IBehaviorScale`에는 `TribeManager`가 걸려 있다. 개입 관여 표시(`DivineInvolved`)는 임시로 1층이 판정 |
| 1 | 자율 작업(Utility): 채집·나무·돌·광석·사냥·농사·건설·징조 따라가기·휴식 | `Jobs/JobAssignmentSystem`, `WorkPriorityManager` (`BehaviorConfig`) | 운반은 "채집 즉시 창고 적립". `JobType.Haul`은 쓰지 않음. 식량 채집 작업량 15, 나무·돌·광석 3. 사냥감에 따라붙었을 때 잡을 확률 0.7(실패하면 1일 동안 사냥에 안 나섬), 야생 식량 채집 확률 0.85(실패하면 빈손) |
| 1 | 굶주림·피로·휴식·굶어 죽음 | `TribeManager`, `JobAssignmentSystem` (`SurvivalConfig`) | |
| 1 | 전멸 게임 오버 | `UI/GameOverUI` | "처음부터" = 같은 시드로 씬 다시 열기 |
| 1 | 유닛별 작업 텍스트 | `Unit/HumanActivityLabelManager` | |
| 1 | 빙의(사슴·늑대·새), 길잡이 새 → 알아챔 → 따라가기 → 사냥 | `Simulation/PossessionSystem`, `Unit/AnimalManager`, `Jobs/SignPerception`, `HuntSignViewManager` (`AnimalSpeciesConfig`, `GodConfig`, `BehaviorConfig`) | 사람은 새의 움직임(다가옴·따라붙음)을 사건 단위로 보고(쿨다운·습관화) 이상함 값을 쌓아 알아챈다 — `IsPossessed`를 읽지 않음. 새 빙의 속도 = 평소 1.6 |
| 1 | 동물 생태(자연 무리만): 활동 시간(사슴·새 낮, 늑대 밤, 그 밖엔 쉼), 늑대의 사슴 사냥(시야 안, 한 번 잡으면 6일 쉼), 먹이는 포식자에게서 달아남, 봄 번식(무리 크기까지), 위험도 → 붉은 링 | `Unit/AnimalManager`, `AnimalSpeciesConfig`, `WorldVisualConfig.hostileMinDanger` | 위기 무리·`natural: false`는 이 규칙에서 빠진다 |
| 1 | 특이 개체: 흰 사슴(사슴 무리에 섞여 삶)·금빛 새(새 4마리 무리에 섞여 삶)·은빛 늑대(늑대 4마리 무리의 우두머리 — 무리가 우두머리 곁을 따라다님) 각 1(부족에서 35칸 넘게 — 없으면 따로 낳음, 사람 10칸 안이면 달아남), 몸 색·둘레 빛, 처음 마주침 이상한 경험 15(+Clue), 깃들어 이끈 사냥 ×2, 굶주릴 때만 사냥, 잡으면 부족 믿음 -15(흉조), 포식자는 잡지 않음 | `Unit/Animal.IsSacred`, `AnimalManager.GetDisplayName`, `M0ScenarioSetup.MakeSacred`, `Simulation/AwarenessSystem`, `JobAssignmentSystem.SparesSacred`, `AnimalViewManager` (`AnimalSpeciesConfig` 이름·색, `GodConfig`, `M0ScenarioConfig`) | 흉조의 믿음 감소는 1층 사냥 결과에서 3층 자원을 직접 깎는다(8.5 목록과 같은 종류) |
| 1 | 눈에 띄는 장소(샘·동굴·큰 나무·큰 바위 6곳 — 맵 전체 4, 시작 지점 가까이 2), 사람이 처음 다가가면 Clue(장소) | `World/WorldGenerator`, `Landmark`, `ResourceOverlayManager`, `Jobs/PlacePerception` (`LandmarkConfig`) | 시드로 재현. 이름은 시작 지점 기준 방향 |
| 1 | 생애: 부모·짝·자녀 id, 죽은 사람 기록(까닭·날·자리) | `Unit/Human`, `Core/DeadRecord`, `SimulationManager.RegisterDeath`·`DeadRecords`, `Society/PopulationGrowthSystem` | 데이터만 있고 화면 표시는 없음. 혼인·연애·족보 시스템은 만들지 않음 |
| 1 (자연) | 지역 코어: 고도 → 웅덩이 메우기 → 흐름·유역·강·HAND, 계절별 물 수지(눈·토양·지하수·웅덩이·유출·범람). 기후는 외부 입력. 물 단위 mm | `World/RegionTerrain`, `RegionHydrology`, `RegionClimate`, `RegionLand`, `RegionCoreValidator`, `RegionDebugView` (`RegionCoreConfig`) | Unity 없이 도는 코드(`RegionDebugView`·`RegionCoreConfig` 제외). 게임 맵은 아래 "게임 맵 연결"로 이어진다 |
| 1 (자연) | 해마다의 강수(장기 추세 없음, 가뭄 13% 해) + 식생(원래 식생 고정, 사람·가뭄이 바꾼 곳은 맨땅 → 풀 → 덤불 → 숲으로 돌아감), 식생별 식물성 식량·풀·나무, 시작 전 사전 실행 280년, 터 예측 | `World/RegionWeather`, `RegionVegetation`, `RegionSimulation`, `RegionCoreValidator.CheckWeather`·`CheckVegetation`·`ForecastSite`, `RegionDebugView.RenderVegetation` (`RegionCoreConfig`) | 사람 쪽 입력은 `RegionVegetation.Burn`·`Cut`이다. `Cut`은 벌목 작업이 부르고, `Burn`을 부르는 게임 코드는 없다(R4). 식생별 풀(`Forage`) 값은 게임에서 아직 쓰지 않는다(R3) |
| 1 (자연) | 구역별 풍부도: 8×8칸 구역마다 식량이 하루마다 자라고(구역 안 칸들의 식물성 식량 합 × 계절 × 그해 수분) 거두지 않은 것은 상함, 양만큼 열매 달린 칸이 보임(열매 자리 = 칸의 25%), 채집 한 번에 6을 구역에서 덜어 냄. 나무는 숲 칸 10·덤불 칸 3, 베면 그 칸이 풀밭이 되고 타일·나무 아이콘이 바뀜(풀 → 덤불 8년, 덤불 → 숲 25년). 창고의 나무가 60 이상이면 더 베지 않음. 정착 조건의 식량은 둘레 땅의 평소 한 해 산출량으로 봄 | `World/RegionZones`, `WildFoodRegenSystem`(`TakeFood`), `WorldGenerator`(`BuildRegionZones`·`CutVegetation`·`TileTerrainChanged`), `ResourceOverlayManager`, `Jobs/JobAssignmentSystem.HarvestJob`, `Society/SettlementManager.CountNearbyResource`, `RegionCoreValidator.CheckZones`·`SiteFoodForecast` (`RegionCoreConfig` 구역 값, `BehaviorConfig.woodStockTarget`) | `RegionZones`는 Unity 없이 돈다. 초반 시나리오의 굶주림 지대(`M0ScenarioSetup.DepleteFood`)는 지역 코어가 있으면 돌지 않는다 |
| 1 (자연) | 게임 맵 연결: 시작할 때 지역 코어를 만들고 사전 실행(280년) → 땅 분류와 식생으로 타일을 정함(호수 → 물, 강, 습지, 범람원, 고도 위쪽 4% → 산, 숲·덤불, 강에서 높은 풀밭 → 언덕, 낮은 풀밭 → 평원, 호수 곁 평원 → 물가). 얕은 물줄기는 걸어서 건넘. 게임의 해가 바뀌면 지역 코어를 한 해 돌리고 식생이 바뀐 칸을 다시 칠함. 시작 자리·정착지·건물은 강·습지 칸을 피함 | `World/WorldGenerator`(`BuildRegionTileTypes`·`ClassifyRegionTile`·`StepRegionYear`·`OpenFords`·`IsDryGround`·`TerrainVersion`), `SimulationManager.Region`·`StepRegionIfYearChanged`, `UI/MinimapUI.ReadTerrain` (`RegionCoreConfig` 기후 입력·`mountainTopFraction`·`fordAccumulationFactor`, `WorldVisualConfig` 습지·범람원·덤불 색) | 물·강·산·물가·습지·범람원 칸은 시작할 때 정한 그대로다. 계절별 범람은 화면에 나오지 않는다. 사전 실행 때문에 Play 시작이 몇 초 늦다 |
| 1 | 감정의 꿈 4종 | `Simulation/DreamSystem` (`BehaviorConfig`) | |
| 1 | 믿음 자원(부족의 믿음을 플레이어가 빌려 씀) | `Simulation/GodManager`, `Society/BeliefSystem` (`BeliefConfig`, `GodConfig`) | 정착지 시야 30칸·지도자 시야 8칸도 `GodConfig` |
| 1 | 시간 제한 위기: 늑대 무리(예고 → 6일 접근 → 습격 / 위기 늑대에 깃들어 40칸 밖으로 데려가면 막음), 위기 시계 | `Simulation/CrisisSystem`, `UI/CrisisClockUI` (`CrisisConfig`) | **꺼 둠**(`CrisisConfig.crisisEnabled` 0). 막으면 바로 믿음이 생김 — 6.1 결정과 다름(위기 설계 대기) |
| 1 | 긴급 이벤트: 위기 예고·습격 하루 전·큰 숙고 시작에 멈춤(플레이어가 풀 때까지) + 카메라를 사건 자리로(빙의 중이면 카메라는 그대로), 개입 바 상태 줄에 "긴급 — 이유" | `Simulation/UrgentEventSystem` (`UrgentEventConfig`) | |
| 1 | 시작 부족 고르기: 부족 2~4개(서로 50칸 이상, 반지름 75칸 지역, 첫 자리는 맵 안쪽, 성향 무작위) → 짐승에 깃들어(무료·시간 무제한) 정착지 8칸 안에서 Enter → 플레이어 부족·성소, 나머지는 이웃 부족(수치, 정착지·건물 제거). 첫 위기(고른 날 + 7일)·첫 시련은 고른 날부터 | `Simulation/TribeSelectionSystem`, `SimulationManager.EnsureCandidateTribes`, `HumanManager.SpawnHumanGroups`, `RivalTribeSystem.AdoptAsNeighbor` (`M0ScenarioConfig`) | 상태 줄 안내는 `GodUI`. 시작 카메라는 시작 부족 전체가 보이게. 타 부족 수는 이웃 + 먼 부족 = `RivalConfig.RivalCount`(4) |
| UI | 부족 정보(정착지·이웃 부족 표시 클릭 → 사람·지도자·창고·건물·도구·기질·믿음·주변 땅), 부족 색(사람 몸·정착 범위 원·이름표·이웃 부족 표시·건물) | `World/UnitSelector`(정착지 선택), `UI/UnitInfoUI`, `WorldVisualConfig.tribeColors` | 기질은 말로, 믿음은 3개 이름만 — 마음의 해상도 기준 전 임시 |
| 1 | 초반 시나리오(시작 부족마다 동물 배치, 성소는 고른 부족에) | `Simulation/M0ScenarioSetup` (`M0ScenarioConfig`) | 시작 지점의 열매를 비우는 굶주림 지대는 지역 코어가 있으면 돌지 않는다. 시간 제한 위기와는 별개 |
| 2 | 믿음 내용 18종 — 플레이어 개입 결과 8 + 숙고 결정 10(행동 효과·충돌·확산·망각·확인), 계보(`BeliefContent.Id/ParentId`), 개입 태그 일치 할인·어긋난 개입 벌칙 | `Society/BeliefSystem`, `BeliefContent*` (`BeliefConfig`, `Assets/Config/Beliefs/`) | 어떤 일이 생기기만 하면 붙던 이정표형 믿음(곳간·거처·도구·씨족·첫 죽음·잉여·지도자 교체·인물·굶주림 넘김·정복·흡수)은 없다 — 굶주림을 넘기면 믿음 자원만 오른다. 변형(메아리)은 없음. 신탁에서 생긴 믿음 2종은 겪은 일의 믿음보다 처음 강도가 낮고(30 < 40) 빨리 잊힘 |
| 2 | 알아차림 → 첫 믿음, 첫 시련 | `Simulation/AwarenessSystem`, `TrialSystem` | 첫 시련은 **꺼 둠**(`GodConfig.firstTrialEnabled` 0). 기한 40일 |
| 2 | 부족의 숙고(플레이어는 꿈·가호·신탁으로 기울이고, 지도자 권위로 강행) — 곡물 발견·질병·계승·도전·관계·분열·갈림길 | `Society/DeliberationSystem`, `UI/DeliberationUI` (`DeliberationConfig`) | 숙고 중 자동 일시정지 없음. 기울기는 `TiltApplied` 이벤트로 맵·숙고 창·알림·기록(`DeliberationTilted`)에 보인다 |
| 2 | 해석자·신탁·해석 테이블·예언 실현 | `Simulation/OracleSystem` (`OracleConfig`) | |
| 2 | 믿음 기반 시야(안개 3단계) | `World/FogOfWar` | 지금은 `revealAll`로 전부 열려 있음. 타 부족 발견만 안개 규칙을 쓴다(`WasReached`) |
| 3 | 부족 자율 건설(창고·거주지·작업장·밭) | `Society/BuildingPlannerSystem`, `BuildingManager` (`BuildingPlannerConfig`) | 한 번에 하나만 지음 |
| 3 | 농경(밭 생산), 식량 부패, 도구 3단계 | `FarmProductionSystem`, `FoodDecaySystem`, `ToolProgressionSystem` (`FarmingConfig`, `FoodDecayConfig`, `ToolProgressionConfig`) | 고기는 열매·곡물과 따로 쌓이고 먼저 먹으며 더 빨리 상한다. 청동 다음 날 철기로 오르는 문제 있음 |
| 3 | 인구 성장(식량 여유 + 거처 → 아이, 아이는 20일 일 안 함) | `Society/PopulationGrowthSystem` (`PopulationConfig`) | ⚠ 방식 자체가 미확정 |
| 4 | 지도자 선정(신뢰)·시야·꿈 배율, 도전 사건, 계승 숙고 | `Society/LeadershipSystem`, `SuccessionSystem` (`TrustConfig`, `ClanConfig`) | 사회 분위기 없음 |
| 4 | 가호(용맹·사냥 솜씨·건강, 지도자·주요 인물·계승 후보), 성공 → 믿음 / 실패 → 배신 | `Simulation/BlessingSystem` (`BlessingConfig`) | |
| 4 | 인물의 출현(명성 → 인정 → 별칭) | `Society/FigureSystem` (`FigureConfig`) | 출생의 징조 없음 |
| 4 | 권위 = 지도자 개인 수치, 성향 3축 | `Human.Authority`, `Tribe` (`TraitsAuthorityConfig`) | |
| 5 | 타 부족 4개(수치), 관계·회유·정복·도주 여지·흡수 | `Society/RivalTribeSystem`, `RivalTribeViewManager` (`RivalConfig`) | 타 부족끼리의 관계 없음 |
| 5 | 씨족(불만), 질병, 부족 분열 | `Society/ClanSystem`, `DiseaseSystem`, `SplitSystem` (`ClanConfig`) | |
| 6 | 신격(이름 없는 존재 → 정령 → 부족신)·권능·시련판 | `Simulation/DivinitySystem`, `TrialBoardSystem` (`DivinityConfig`) | |
| 6 | 사회 체제 갈림길 + 결과 화면(연대기·그 문명이 믿은 것) | `Society/CrossroadsSystem`, `UI/CrossroadsUI` (`CrossroadsConfig`) | 화면이 떠 있는 동안 시간 멈춤 |
| UI | 위 띠(부족 현황·경제·시간), 부족 현황 패널, 개입 바, 사건 정보 열(시련·공통된 믿음), 기록창, 미니맵, 유닛 정보, 디버그 오버레이(`` ` `` 키), 맵 연출 | `UI/*`, `World/WorldEffectsManager` (`UIStyleConfig`) | 배치·값은 `Docs/Design/UIControls.md` 4.5 |

**쓰지 않는 코드**: `EventQueueManager`/`EventModalUI`(플레이어 선택지 모달 — 씬에는 있지만 호출하는 곳 없음, 삭제 여부는 확인 목록), `JobType.Haul`, Federation(휴면).

## 6. 알려진 문제·임시 처리

- 모든 수치와 아래 결정은 임시안이다 — 전체 목록은 아래 8번 확인 목록.
- 플레이어 부족은 시작할 때 플레이어가 고른다(`TribeSelectionSystem`). 고르기 전에는 플레이어 부족이 없어서 위 띠의 인구가 모든 시작 부족을 더한 값이고 부족 현황 패널은 비어 있다. 고르기 전에 시작 부족이 모두 죽으면 게임 오버가 뜨지 않는다.
- 마음의 해상도 미적용: 기록창·공통된 믿음 창이 정확한 값을 그대로 보여 준다(숙고 창은 적용됨)(재능·신뢰·권위는 믿는 자·지도자에게만, 작업은 플레이어 부족 사람에게만).
- 공통된 믿음의 붕괴(실패 조건)는 없다. 게임 오버는 전멸만.
- 작업 Tick은 프레임당 한 번만 돈다(`JobAssignmentSystem.Update`). 배속이 높고 프레임이 낮으면(예: 20배속) 하루 동안 도는 Tick이 줄어 채집을 하루 안에 끝내지 못하고 밤에 내려놓는다 — 게임의 속도(1~3배속)에서는 생기지 않고, 그보다 빠른 시험은 Tick이 따라오는지(6배속·30fps 이상) 확인하고 돌린다.
- 큰 강은 건널 수 없어 지도가 강을 따라 나뉜다. 강 건너편의 자원·사냥감에는 얕은 물줄기를 찾아 돌아가야 닿는다.
- 6배속 46일(시드 12345)에 15명이 23명이 됐고 굶어 죽은 사람은 없다(열병 2). 겨울 끝에는 세 부족 모두 창고가 비었다. 보통 속도(1~3배속)에서의 식량 균형은 재지 않았다.
- 아트는 전부 placeholder(코드로 그린 스프라이트·아이콘). 글꼴은 Legacy Text + OS 대체 한글 글꼴.
- 작은 Game 창(약 700px)에서는 패널끼리 겹친다.

## 7. 층 구조 점검 (코드 읽기만, 실행하지 않음)

기준 문서는 `Docs/Archive/3계층_개발_세부내역.md`(모듈 ID N·H·S·D)다. 스크립트별 대응표와 근거는 `Docs/DevLog.md` 2026-11-06 "0단계 점검을 3계층 기준으로"에 있다.

- **판정**(43개 모듈): 재사용 7(N1 지형, N12 정착지·건물, S7 계보 기록, D1 믿음 자원, D4 효율, D5 위기 UI, D6 시야) / 수정 24 / 신규 9(N2 눈에 띄는 장소, N13, H2 정주, H3 분배, H5 집단 상태·자립도, S1 기대, S8 의미 슬롯, D8, D13) / 확인 필요 3(H6, H7, D10).
- **없는 구조**: 의미 슬롯. `Outcome`·`Clue`·`IBehaviorModifier`로 옮긴 범위는 8.3 "3계층 뼈대"에 적는다.
- **1층 → 2층 직접 참조**: `JobAssignmentSystem`의 믿음 내용 보너스·신탁·꿈 배율·지도자 여부·`IsBeliever` 읽기는 슬롯으로 옮겼다(가호 수치는 3층이 몸에 닿는 경로라 그대로 둠). 남은 곳: `TribeManager`(굶주림 + 권위 증가), `DiseaseSystem`(숙고·믿음·권위 직접 호출).
- **3층 → 믿음·인식 직접 쓰기**: `CrisisSystem.Avert`, `BlessingSystem.Succeed/Fail`, `OracleSystem`(실현·빗나감·해석자 탄생 시 공유 깊이 60), 시련 보상(`TrialSystem`·`TrialBoardSystem`·`DivinitySystem` → `GodManager.AddBelief`).
- **빙의 → 인식 사슬**: 근접 시간으로 인식을 올리는 코드는 없다(`SignPerception`의 이상함 값은 사건 단위로만 오른다). 다만 `JobAssignmentSystem.ProcessFollowSign`이 숨은 값 `IsPossessed`로 "이끈 사냥" 기록을 정하고, `AwarenessSystem.ClassifyHunt`가 무리의 빙의 여부(`WasHerdPossessedWithin`)로 이상한 경험을 올린다.

## 8. 확인 목록 (임시안·임시값)

> 코드에 들어간 Claude 임시안 중 **사용자가 정하거나 플레이로 확인해야 할 것**의 목록이다. 시스템별로 묶었다.
> 표기: **[결정]** 설계 결정이 필요(지금은 Claude 임시안) · **[수치]** Config 값 튜닝(어디서 고치는지 함께 적음) · **[체감]** 직접 플레이로 느낌 확인 · **[문구]** 사람에게 보이는 문장 · **[아트]** placeholder
> 사용자가 결정한 항목은 이 목록에서 빼고, 결정 내용은 `CLAUDE.md` 6.1 또는 해당 설계 문서에 반영한다.
> Config 값은 코드 기본값과 에셋 값이 같다. 바꿀 때는 둘 다 고친다(에셋에 필드가 없으면 코드 기본값이 쓰인다).

### 지역 코어 (`Docs/Design/GameIntent.md` 7장 1단계)

- [ ] **[체감]** 디버그 지도에서 범람원·언덕·습지가 구분되는지, 우기·건기와 습윤·건조 기후 차이가 보이는지(완료 기준 4·5) — `Captures/region_land_1000.png`(습윤 / 건조), `region_season_1000.png`(우기 / 건기). 시드 1629도 같은 이름
- [ ] **[관찰]** 비탈에 물길 모양의 평행한 줄이 보이고, 평평한 범람원을 지나는 강이 일부 시드(1259)에서 직선으로 뻗으며 잠기는 땅이 줄무늬가 된다(8방향 흐름의 한계) — 지도를 본 뒤 고칠지
- [ ] **[수치]** 호수 3곳(반지름 8~16칸, 깊이 3m, 큰 강 위), 습지 14곳(반지름 4~10칸, 깊이 0.6m, 강가 낮은 땅) — `RegionCoreConfig`. 네 시드에서 호수 1.5~2.4%, 습지 3.0~3.5%, 범람원 3.3~8.7%
- [ ] **[결정]** 습지 = 물이 50mm 이상 고인 계절이 절반 이상인 땅, 호수 = 분지 깊이 1m 이상이고 평균 500mm 이상 찬 땅 — `RegionCoreSettings`. 호수와 습지의 자리는 물이 아니라 지형 생성이 정한다(`RegionTerrain.CarveBasins`)
- [ ] **[수치]** 전부 임시값: 타일 100m, 기복 350m, 깎기 30회·세기 0.02, 범람원 띠 8m·압축 0.05, 강 기준 면적 600타일, 토양 용량 300(평지)~80mm(비탈), 둑까지 차는 유출 180mm, 큰물 배수 12 — `Assets/Config/RegionCoreConfig.asset`
- [ ] **[수치]** 시험 기후(세계 지도가 생기기 전 입력): 우기·건기 연 1230mm, 건조 연 300mm — `RegionCoreValidator`. 건조 기후는 토양 수분비 0.08로 사막에 가깝고 강이 거의 흐르지 않는다
- [ ] **[결정]** 범람은 문서의 "강 수위 > HAND"에서 둑 위로 올라간 수위만 쓴다. 둑이 없으면 건기에도 7%가 잠겼다 — `RegionHydrology.SpillFlood`
- [ ] **[결정]** 문서에 없던 물 저장소를 넣었다: 눈, 지하수, 웅덩이, 바로 흐르는 빗물. 건기 강물과 봄 눈 녹음, 건조한 땅의 물길을 만든다
- [ ] **[결정]** 다른 지역에서 들어오는 강 유량은 넣지 않았다. 세계 지도를 만들 때 넣는다
- [ ] **[결정]** 고도는 코어의 자체 노이즈로 만든다(`WorldGenerator`를 쓰지 않음). 게임에 연결할 때 합친다
- [ ] **[결정]** 퇴적은 쌓이기만 하고 아직 아무것에도 쓰지 않는다(식생 단계에서 쓴다)

### 게임 맵 연결 (재설계 계획 R1)

- [ ] **[체감]** 게임 화면에서 땅이 읽히는지 — `Captures/r1_region_map_full.png`(지도 전체), `r1_region_settlement.png`(정착지 둘레). 파랑 = 호수·강, 밝은 연두 = 범람원, 청록 = 습지, 짙은 초록 = 숲, 초록 = 덤불, 누런 갈색 = 언덕, 회색 = 산
- [ ] **[결정]** 타일 종류를 정하는 순서: 호수 → 물 / 강 / 습지 / 범람원 / 산 / 숲·덤불(지금 식생) / 나무가 없는 땅은 강에서의 높이 20m 이상이면 언덕, 아니면 평원 / 호수 곁 평원은 물가. 시드 12345에서 언덕 30%, 덤불 27%, 숲 17%, 범람원 10%, 산 4%, 평원 4%, 습지 3%, 물 3%, 강 2%. 풀밭 대부분이 "언덕"으로 나온다(언덕은 식량 기본값이 낮고 돌이 난다) — 언덕 기준을 높이거나 풀밭을 따로 둘지
- [ ] **[결정]** 타일 종류 세 가지를 더했다: 습지·범람원·덤불. 성긴 풀·맨땅은 따로 두지 않고 평원·언덕으로 그린다
- [ ] **[수치]** 산 = 고도 위쪽 4%(`mountainTopFraction`), 얕은 물줄기 = 위쪽 유역이 강 기준 면적의 6배 미만인 강 칸(`fordAccumulationFactor`, 시드 12345에서 강 칸 약 1,300개 중 1,011개) — `Assets/Config/RegionCoreConfig.asset`
- [ ] **[수치]** 새 타일의 색은 `WorldVisualConfig`(습지·범람원·덤불), 미니맵 색은 `MinimapUI.GetTerrainColor`
- [ ] **[결정]** 기후는 검증에 쓰던 우기·건기 기후(연 1230mm)를 `RegionCoreConfig`에 넣어 쓴다. 세계 지도가 생기면 세계 타일이 넘겨 준다
- [ ] **[결정]** 밭은 평원과 범람원에 짓는다. 범람이 밭에 주는 영향은 아직 없다
- [ ] **[결정]** 지역 코어는 `WorldGenerator`가 갖는다(재설계 계획은 `SimulationManager`로 적었다). 둘 다 `World` 폴더라 타일을 만들 때 다른 폴더를 참조하지 않아도 된다. `SimulationManager.Region`으로 읽는다
- [ ] **[결정]** 해 넘김 때 타일이 바뀌는 것은 식생 칸(평원·언덕·덤불·숲)뿐이다. 습지·범람원·호수의 범위는 시작할 때 정한 그대로다
- [ ] **[체감]** Play를 누른 뒤 사전 실행(280년) 때문에 몇 초 멈춘다 — 시작 화면이나 진행 표시가 필요한지
- [ ] **[관찰]** 시작 부족 세 곳이 모두 지도 남쪽(y 8~59)에 놓였다(시드 9911). 부족 배치는 고치지 않았다

### 구역별 풍부도 (재설계 계획 R2)

- [ ] **[체감]** 열매 달린 칸의 수와 식생만 보고 어느 터가 넉넉한지 읽히는지, 벤 자리(숲·덤불 → 풀밭)가 지도에서 눈에 띄는지 — `Captures/r2_zones_start.png`, `r2_cut_settlement.png`. 구역의 경계와 양은 화면에 표시하지 않는다
- [ ] **[결정]** 구역의 양을 칸으로 옮기는 방식: 구역마다 칸의 25%를 "열매 자리"로 정해 두고(칸 좌표 해시), 양 ÷ 6만큼의 자리에 열매가 달린다. 거둔 칸의 열매는 없어지고 다음 날 다른 빈 자리에 달린다. 양이 열매 자리 수 × 6을 넘는 구역은 화면에서 더 넉넉해 보이지 않는다(덤불이 가득한 구역의 여름·가을이 이 상한에 닿는다)
- [ ] **[수치]** 식물성 식량 1(타일·계절당) = 식량 0.2, 한 번 거둘 양 6, 열매 자리 25%, 거두지 않은 식량이 한 계절 뒤 남는 비율 0.35 — `RegionCoreConfig.asset`의 `Zone*`. 이 값에서 구역 하나(64칸)의 한 해 산출량은 덤불 256, 숲·습지 128, 풀 64, 성긴 풀 19이고 사람 한 명은 한 해에 40을 먹는다. headless(시드 12345·9911·1444, 둘레 12칸): 하위 10% 터 한 해 약 260~340, 중간 410~580, 상위 10% 670~780
- [ ] **[수치]** 시작할 때의 양은 겨울을 막 넘긴 양이다(가을 끝의 약 35%) — 봄 첫날에는 열매 달린 칸이 적다(시드 12345에서 2,451칸, 가을 끝 평균 7,300칸)
- [ ] **[체감]** 겨울 끝에 먹을 것이 바닥난다 — 6배속 Play(시드 12345, 사람 6~10명) 41일째에 세 부족 모두 창고 식량 0, 정착지 둘레 8칸의 열매 달린 칸 0~1개였다(46일째까지 굶어 죽은 사람은 없음). 겨울에는 열매가 자라지 않고, 구역의 양은 한 계절에 35%만 남고, 창고의 열매도 하루 5%(창고 건물이 없으면 10%)씩 상한다. 봄의 굶주림이 지나친지, 보통 속도에서는 어떤지 플레이로 본다
- [ ] **[관찰]** 첫해에는 세 부족이 거둔 양이 비슷했다(33일째 378·336·360, 둘레 8칸 예측은 385·510·611/년) — 사람이 적을 때는 일손이 거두는 양을 정한다. 정착지 둘레에 남은 열매 달린 칸은 예측 순서를 따랐다(가을 14·13·24)
- [ ] **[결정]** 나무는 숲·덤불 타일에서만 벤다(숲 10, 덤불 3 — `WoodByType`). 한 번 베면 그 칸의 나무를 전부 얻고 칸이 풀밭이 된다. 평원·언덕 칸에는 나무가 없다. 가까운 칸부터 베어서 정착지 곁의 덤불이 먼저 풀밭이 되고, 덤불이 줄면 그 구역의 열매도 준다(덤불 4 → 풀 1)
- [ ] **[결정]** 부족 창고의 나무가 60 이상이면 나무를 베러 가지 않는다(짓기로 정한 건물의 나무가 모자랄 때는 벤다) — `BehaviorConfig.woodStockTarget`. 이 조건이 없을 때는 열매를 다 거둔 사람들이 나무를 계속 베어, 6배속 47일에 한 정착지 둘레 8칸(289칸) 가운데 173칸이 풀밭이 되고 창고에 나무가 1,338 쌓였다. 부족원 AI에 조건 하나를 더한 것이라 유지할지 확인이 필요하다
- [ ] **[결정]** 범람원·습지 타일은 식생이 숲·덤불이어도 나무를 벨 수 없다(타일 종류가 바뀌지 않는 칸이라 벤 흔적이 보이지 않아서). 열매는 식생대로 난다
- [ ] **[결정]** 나무 아이콘을 모든 숲 칸에 그린다(예전에는 숲 칸의 35%). 숲이 빽빽하게 보이고 벤 자리가 빈칸으로 드러난다
- [ ] **[결정]** 초반 시나리오의 굶주림 지대(시작 지점 둘레 12칸의 열매를 12%만 남김)는 지역 코어가 있으면 돌지 않는다 — 먹을 것의 많고 적음을 땅이 정하게 했다. 시작 부족 사이의 조건이 같지 않다
- [ ] **[결정]** 정착 조건의 식량(`SettlementManager.requiredNearbyFood` 16)은 지금 달린 열매가 아니라 둘레 5칸 땅의 평소 한 해 산출량으로 본다 — 봄 첫날 열매가 적어 정착하지 못하는 부족이 생겨서 바꿨다. 이 기준은 메마른 땅이 아니면 거의 통과한다
- [ ] **[결정]** 지역 코어의 한 해는 게임의 해가 바뀌는 날에 한꺼번에 계산한다. 그해의 강수(가뭄 여부)와 가뭄에 따른 식생 변화가 해의 첫날에 정해지고, 열매는 그해 내내 그 수분으로 자란다. 가뭄 해인지는 화면에 따로 알리지 않는다
- [ ] **[결정]** 건물은 열매 자리·나무가 있는 칸을 피해 짓는다(기존 규칙). 숲·덤불 칸에 모두 나무가 있어서, 숲 속 정착지는 벤 자리가 생겨야 지을 곳이 넓어진다(자리를 못 찾으면 규칙을 풀고 짓는 기존 대안이 있다)
- [ ] **[관찰]** 돌·광석은 구역으로 옮기지 않았다(재설계 계획 3.2는 구역 값으로 옮긴다고 적었다) — 언덕 타일의 기본값 그대로다. 식생과 맞물리지 않는 자원이라 R2 검증에 필요하지 않았다

### 시작 — 부족 고르기

- [ ] **[체감]** 시작 화면에서 무엇을 해야 하는지 알 수 있는지 — 안내는 개입 바 상태 줄 한 줄뿐이다("아직 머물 부족이 없다 · [빙의]로 짐승에 깃들어 부족 N곳을 살피세요")
- [ ] **[수치]** 부족 2~4개(시드로 정함), 부족당 5명, 서로 50칸 이상, 첫 부족(맵 가장자리에서 37칸 넘게 안쪽) 둘레 75칸 안, 머물 수 있는 거리는 정착지에서 8칸, 성향(무력·결속·전통) 0~40 무작위 — `M0ScenarioConfig`. 시드 9911에서 56·71·121칸. 새(초당 1.6칸)로 부족 사이를 가는 데 1배속 35~75초
- [ ] **[결정]** 정착지를 클릭하면 보이는 부족 정보: 이름, 사람 수·지도자·창고·건물·도구(이웃 부족은 대략의 사람 수·도구·우리와의 사이), 기질(낮음 20 미만 / 보통 50 미만 / 높음), 믿음(강한 것 3개 이름), 주변 10칸(많은 지형 2가지·물·열매 있는 칸). 플레이어 부족이 아닌 부족의 기질·믿음도 보인다 — 마음의 해상도(3번 원칙 4) 기준이 정해지면 다시 본다
- [ ] **[결정]** 부족 색: 사람 몸 = 부족 색 × 믿음·병 색(몸 바탕을 하늘색에서 밝은 회색으로 바꿈), 정착 범위 원, 이름표 바탕(부족 색 55% 밝기), 이웃 부족 표시(지붕을 흰색으로 바꿔 부족 색을 곱함), 건물(부족 색 35% 섞음). 색표는 부족 id 순서 파랑·빨강·흰색·노랑·주황·보라·하늘·분홍 — 앞 다섯은 기본 부족 이름(Blue Forest·Red River·Stone Hill·Green Plain·Dawn Coast)에 맞췄고 Green Plain은 풀과 겹쳐 노랑. 플레이어 부족만의 색은 따로 없다 — `WorldVisualConfig`
- [ ] **[결정]** 고르기 전에도 부족은 모든 시스템(작업·건설·씨족·숙고 결정·지도자)을 돈다. 숙고는 플레이어가 기울일 수 없고 화면에도 뜨지 않은 채 부족이 정한다
- [ ] **[결정]** 상태 줄에 보이는 부족 정보는 이름·사람 수·지도자 이름·식량이다. 성향·믿음 내용은 보이지 않는다
- [ ] **[결정]** 시작 부족마다 굶주림 지대(반경 12칸)와 새·사슴·늑대를 같은 조건으로 깐다. 동물 수는 부족 수만큼 늘어난다(3부족이면 36마리)
- [ ] **[결정]** 고르지 않은 부족은 처음부터 "알려진" 이웃 부족이다(플레이어가 봤으므로). 그래서 관계 숙고가 일찍 열릴 수 있다. 정착지·건물은 지도에서 지우고 이웃 부족 표시 하나를 남긴다. 씨족·믿음 내용·성향은 그대로다
- [ ] **[결정]** 타 부족 수는 이웃 부족 + 먼 부족 = 4(`RivalConfig.RivalCount`). 시작 부족 4개면 이웃 3 + 먼 부족 1
- [ ] **[결정]** 고르기 전에는 플레이어 부족이 없어 위 띠 인구가 모든 시작 부족의 합이고 부족 현황 패널이 비어 있다. 시작 부족이 모두 죽어도 게임 오버가 뜨지 않는다
- [ ] **[결정]** 고르는 순간 빙의가 풀린다(그 뒤의 빙의는 믿음이 든다)

### 특이 개체 (영묘한 짐승)

- [ ] **[체감]** 화면에서 "신이 깃든 짐승"처럼 보이는지 — 몸 색(흰 사슴 흰색, 금빛 새 금색, 은빛 늑대 은청색) + 둘레의 숨 쉬듯 밝아졌다 어두워지는 빛(불투명도 0.10~0.25 — `WorldVisualConfig.sacredGlowAlphaMin/Max`). 이름은 클릭해야 보인다(은빛 늑대만 적대 이름표에 이름) — `Captures/sacred_deer.png`, `sacred_bird.png`
- [ ] **[수치]** 처음 마주침 이상한 경험 15(5칸 안, 한 사람이 한 개체에 한 번 — 세 마리를 다 봐도 45라 마주침만으로는 알아차리지 않음), 깃들어 이끈 사냥 ×2(40 → 80, 두 번이면 믿음), 잡으면 부족 믿음 -15 — `GodConfig`
- [ ] **[수치]** 종마다 1마리, 모든 시작 부족에서 35칸 넘게 — 사람의 평소 활동 범위(사냥감 찾기 12칸, 용기의 꿈 22칸) 밖. 그런 개체가 없으면 그 자리에 따로 낳는다 — 흰 사슴은 사슴 무리 전체(4마리)를 낳아 그중 한 마리, 은빛 늑대는 늑대 4마리 무리를 낳아 그 우두머리, 금빛 새는 새 4마리 무리를 낳아 그중 한 마리(`AnimalSpeciesConfig.SacredLivesInHerd`·`SacredHerdSize`·`SacredIsAlpha`) — `M0ScenarioConfig.sacredMinTribeDistance`. 흰 사슴은 사람을 10칸부터 피하고 무리는 4칸부터 피해서, 사람이 다가오면 흰 사슴이 먼저 무리에서 떨어져 달아난다
- [ ] **[수치]** 특이 개체는 사람이 10칸 안에 오면 달아난다(보는 거리 5칸보다 큼) — 깃든 동안은 달아나지 않아서, 플레이어가 데려가면 사람들이 마주친다. 굶주린 사냥꾼(초당 2칸)은 달아나는 사슴(초당 약 1.6칸)을 따라잡을 수 있다 — `AnimalSpeciesConfig.SacredFleeRadius`
- [ ] **[결정]** 사람들은 부족이 굶주릴 때(식량이 사람 수 × 기준 미만)만 특이 개체를 쫓는다. 포식자(늑대)는 특이 개체를 잡지 않는다. 특이 개체는 번식으로 늘지 않고, 잡히면 다시 생기지 않는다
- [ ] **[결정]** 흉조의 믿음 감소를 1층 사냥 결과에서 바로 깎는다(`AwarenessSystem.HandleSacredKilled`). 2층 해석(S2)이 생기면 그쪽 규칙으로 옮긴다. 흉조에서 생기는 믿음 내용("흰 사슴을 잡으면 굶주림이 온다" 같은)은 아직 없다
- [ ] **[결정]** 마주침은 고르기 전 시작 부족 사람에게도 쌓인다. 마주침은 개입 종류 "없음"이라 믿음 내용을 낳지 않고 이상한 경험만 쌓는다
- [ ] **[결정]** 은빛 늑대도 늑대라 신격 정령부터 깃들 수 있다. 위기 늑대 무리의 우두머리와는 아직 이어지지 않는다(위기 설계에서 정함)
- [ ] **[관찰]** 금빛 새에 깃들면 같은 무리의 보통 새 3마리도 뒤따른다(빙의한 짐승을 무리가 따르는 기존 규칙). 사람 곁으로 데려가면 보통 새의 다가옴도 사람 눈에 보일 수 있다 — 징조 알아채기에서 오인이 늘어나는지 플레이로 본다
- [ ] **[결정]** 우두머리(`Animal.IsAlpha`)가 있는 무리: 우두머리는 무리 중심(영역) 둘레를 돌고, 다른 짐승은 우두머리에게서 3칸보다 멀어지면 바로 따라간다(사냥·쉼은 각자). 우두머리는 조금 크게(1.15배) 그린다. 우두머리가 죽으면 무리는 예전처럼 무리 중심 둘레를 돈다. 보통 늑대는 혼자 살고(무리 크기 1) 봄 번식도 1까지라 은빛 늑대 무리는 늘지 않는다

### 식생과 해마다의 강수 (`Docs/Design/GameIntent.md` 7장 2단계)

- [ ] **[체감]** 식생 지도가 읽히는지(7장 2단계 검증 "지도만 봐도 땅의 차이가 읽히는가") — `Captures/region_vegetation_1000.png`(습윤 원래 식생 / 습윤 지금 식생 / 건조 지금 식생). 짙은 초록 = 숲, 초록 = 덤불, 연두 = 풀, 모래색 = 성긴 풀, 청록 = 습지, 주황 물듦 = 가뭄으로 마른 뒤 돌아가는 중, 자홍 물듦 = 사람이 손댄 뒤 돌아가는 중
- [ ] **[체감]** 사람이 손댄 흔적이 돌아가는 속도 — `Captures/region_vegetation_burn_1000.png`(숲 왼쪽 절반을 태운 직후 / 10년 뒤 / 30년 뒤). 맨땅 → 풀 2년, 풀 → 덤불 8년, 덤불 → 숲 25년, 맨땅 → 습지 풀 3년 — `RegionCoreSettings.Recover*Years`
- [ ] **[결정]** 원래 식생은 칸 하나가 아니라 주변 3칸 안 땅의 평균 수분으로 정한다(`VegetationSmoothRadius`). 칸 하나로 정하면 8방향 흐름의 물길 때문에 식생이 줄무늬가 됐다. 물 수지와 식량량(그 계절의 젖은 정도)은 칸 하나의 값을 쓴다
- [ ] **[결정]** 심한 가뭄이 식생에 흔적을 남기는 조건: 날씨상 가뭄 해 + 그 칸 토양 수분이 평소의 70% 미만 + 겨우 숲(덤불)이 될 만큼만 젖은 가장자리 땅(기준의 2% 안) + 2년 이어짐 → 한 단계 내려감. 가뭄 한 번에 나무가 있는 땅의 1~12%(메마른 시드 1444는 23%까지)가 마른다. 가뭄 해에는 바뀐 식생이 돌아가지 않는다 — `DroughtDryRatio`, `DroughtMarginRatio`, `DroughtStressYears`
- [ ] **[결정]** 사람이 식생을 바꾸는 방식 두 가지: 불(→ 맨땅) `Burn`, 베기(숲·덤불 → 풀) `Cut`. 밭·정착지처럼 계속 쓰는 땅은 사람이 같은 칸을 계속 손대는 것으로 친다(따로 "붙잡힌 땅" 표시가 없다). 게임 코드에서 아직 부르지 않는다
- [ ] **[수치]** 해마다의 강수: 보통 해 ±15%, 가뭄 시작 확률 7%/년, 가뭄 1~3년, 가뭄 해 강수 35~60%, 평균 배율이 1이 되게 보통 해를 맞춤(1000년에서 앞 절반 1.012, 뒤 절반 0.985, 가뭄 해 13%). 강수는 네 계절 모두 같은 배율 — `RegionCoreSettings`, `RegionWeather`
- [ ] **[수치]** 원래 식생 기준(주변 평균 연 토양 수분): 숲 108mm 이상, 덤불 96mm, 풀 50mm, 그 아래 성긴 풀. 습윤 시험 기후 네 시드에서 숲 10~51%, 덤불 26~32%, 풀 13~56%. 건조 기후는 성긴 풀 98%. 수분 분포가 좁아(5~95% 구간 약 86~130mm) 기후가 조금만 달라도 식생 비율이 크게 바뀐다 — `ForestMinWaterMm` 등
- [ ] **[수치]** 사전 실행 280년 = 물 자리 잡기 30년 + 원래 식생을 정할 평균 100년 + 가뭄 흔적이 쌓이는 150년 — `Vegetation*Years`. Unity에서 습윤·건조 두 지역 사전 실행에 약 9초
- [ ] **[수치]** 식생이 내는 것(타일·계절당, 단위 임시): 식물성 식량 성긴 풀 0.3 / 풀 1 / 덤불 4 / 숲 2 / 습지 2, 풀(초식동물 먹이) 맨땅 0.5 / 성긴 풀 1 / 풀 4 / 덤불 2 / 숲 1 / 습지 3, 나무 덤불 3 / 숲 10. 계절 배율 식물성 식량 1·2·2·0(게임의 열매 재생과 같은 모양), 풀 2·2·1·0.5. 그 계절이 평소보다 마르면 그 비율만큼 줄고, 젖으면 1.2배까지 는다. 덤불이 숲보다 열매가 많아서, 숲을 태운 땅은 약 10년 뒤 덤불이 되면 열매가 원래보다 많아지고 나무는 30년 넘게 모자란다 — `*ByType`, `*BySeason`, `YieldMoistureCap`
- [ ] **[결정]** 고도·기온은 식생에 쓰지 않았다(지역 안 고도차 350m로는 기온 차가 약 2도). 퇴적도 아직 쓰지 않는다

### 재설계에서 남은 결정 (`Docs/Design/RedesignPlan.md` 5장)

- [ ] **[결정]** 시대를 건너뛸 수 있는 조건과 고를 수 있는 단위(1년·10년·100년) — 재설계 계획 5장 8, R5 전에 정한다
- [ ] **[결정]** 세계 지도의 칸 수(문서 제안 32×32~64×64)와 지형 지도 사이를 오가는 방식 — 게임 의도 문서 7장 6단계 전에 정한다

### 1단계 최소 순환 — 지금 확인할 것

#### 수치

- [ ] **[수치]** 위기: 첫 위기 8일(2분), 예고~습격 6일(90초), 처음 거리 34칸(정착지 시야 30 바로 밖), 습격 거리 3, 늑대 4마리, 막는 거리 40칸, 위기 사이 20일, 물러간 무리는 6일 뒤 사라짐 — `Assets/Config/CrisisConfig.asset`
- [ ] **[수치]** 습격 피해: 1명 죽음 + 식량(열매·고기·곡물) 50%, 막으면 믿음 +10 (두려움의 꿈이면 피해 없음 — `CrisisConfig.foodLossWhenGuarded` 0) — `CrisisConfig`
- [ ] **[수치]** 피로: 일하는 틱(0.5초)마다 +2.5(쉬지 않고 약 20초 = 0.7일 일하면 100 — 하루 30초에서는 낮 21초 동안 한 번쯤 지친다. Play에서 징조를 따라가 사냥에 나선 사람이 20초 만에 탈진해 사냥을 내려놓음), 서성이면 +0.3, 쉬면 −6, 휴식 고려 45 이상, 휴식 점수 = 피로 x 0.05, 일어남 10 이하, 탈진 95 — `Assets/Config/SurvivalConfig.asset`
- [ ] **[수치]** 굶주림 피해: 배고픔 100인 날 체력 −8(약 13일에 사망), 먹은 날 배고픔 50 이하면 체력 +2 — `SurvivalConfig`
- [ ] **[수치]** 속도 1×·2×·3× — `TimeControl.Speeds`
- [ ] **[수치]** 첫 시련 기한 40일(하루 30초라 20분) — `TrialSystem`
- [ ] **[수치]** 식량 채집 한 번의 작업량 21(나무·돌·광석은 3) — `BehaviorConfig.gatherFoodWorkRequired`. 하루 30초 중 일하는 시간이 21초(밤 9초는 모임)라 하루 15초·작업량 15 때와 하루 채집 횟수가 같도록 15 × 21/15로 정했다. 나무·돌·광석 작업량(3)은 그대로라 하루에 얻는 양이 1.4배다. 측정은 아직 안 함
- [ ] **[체감]** 하루 15초에서는 굶주림이 하루 5초 때보다 드물다(개입 없이 30일 측정 — 5초: 7번 / 15초·작업량 15: 2번). 식량이 모자라면 사람들이 스스로 채집으로 몰려 메우기 때문 — 굶주림 압박이 충분한지

#### 체감 (사람 Play로)

- [ ] **[체감]** 5분 안에 첫 믿음이 생기는가, 개입 후 30초 안에 결과가 보이는가
- [ ] **[체감]** 초반 굶주림 압박 — 개입 없이도 3일째에 식량 15 이상이 모여 풀리는 것을 관찰함(`M0ScenarioConfig`)
- [ ] **[체감]** 위기 시계를 본 플레이어가 위기가 터지기 전에 개입을 시도하는가(검증 질문 ③). 첫날에는 늑대가 시야 밖이라 울음(떠오르는 말)과 시계만 보인다
- [ ] **[체감]** 늑대를 찾아 클릭하기 쉬운가 — 무리가 30칸 안에 들어와야 보이고, 시계에 방향·거리만 나온다
- [ ] **[체감]** 늑대(빙의 3.2칸/초)로 40칸 밖까지 데려가는 데 빙의 30초가 충분한가. 빙의를 끝내면 무리는 다시 다가온다(남은 날 안에 닿도록 빨라짐)
- [ ] **[체감]** 습격 결과(1명 죽음 + 식량 절반 → 이어지는 굶주림)가 "막았을 때와 분명히 다르게" 보이는가(검증 질문 ④)
- [ ] **[체감]** 휴식이 너무 잦거나 드문가. 쉬러 가는 동안 일손이 빠지는 게 위기 압박을 키우는지
- [ ] **[체감]** 발밑 작업 텍스트 크기(글자 0.04)·위치 — 줌을 멀리하면 안 읽힘 — `HumanActivityLabelManager` Inspector
- [ ] **[결정]** 동물에는 체력 값이 없어서 정보 패널에 체력 줄이 없다(이름·무리·상태만). 동물 체력이 필요하면 사냥·위기와 함께 설계 — `UnitInfoUI.BuildAnimalText`
- [ ] **[체감]** 동물 고르기는 사람이 없는 자리를 클릭할 때만 된다(사람이 가까우면 사람이 우선). 드래그로는 사람만 고른다 — `UnitSelector`
- [ ] **[체감]** 위기 시계(760x72, 위 띠 바로 아래 가운데)와 알림 배너(그 아래)가 겹치지 않는가. 게임 창이 좁으면(700px) 다른 패널과 겹친다

#### 문구

- [ ] **[문구]** 예고: "밤마다 ○쪽에서 늑대 울음이 들린다. 무리가 이쪽으로 오고 있다 — 6일 안에 마을에 닿는다." / 날마다 떠오르는 말 "늑대 울음이 가까워졌다" · 마지막 날 "늑대가 가깝다"
- [ ] **[문구]** 습격: "늑대 무리가 마을을 덮쳤다. ○○은 돌아오지 못했고, 창고의 먹을 것도 흩어졌다." / 두려움의 꿈으로 지킴: "늑대 무리가 마을까지 왔지만 사람들은 불가에 모여 있었다. 늑대들은 아무것도 얻지 못하고 물러갔다." (맵 위 "늑대가 왔지만 불가를 지켰다 · 피해 없음") / 막음: "늑대 무리가 방향을 틀어 마을을 비켜 갔다."
- [ ] **[문구]** 위기 시계 안내문 "무리의 늑대에 깃들어 40칸 밖으로 데려가면 비켜 간다. 두려움의 꿈을 꾼 사람은 사람들을 불가에 모은다." — 방법을 직접 알려 주는 문장이라 설명 없는 검증(5분 관찰)과 맞는지
- [ ] **[문구]** 게임 오버: "부족이 사라졌다" / "○일째, ○○는 마지막 사람을 잃었다. 함께 믿던 것 N가지도 그들과 함께 잊혔다." / 굶어 죽음 "○○은 굶주림을 이기지 못했다."

### 징조 알아채기 (`Docs/Design/SignPerception.md`)

- [ ] **[수치]** 관찰 반경 8, 다가옴 사건당 60(새 도주 거리 2칸 안), 따라붙음 사건당 52(4칸 안, 관찰자가 2초에 2칸 넘게 이동), 확인 2 Tick(따라붙음 6 Tick), 쿨다운 6 Tick(3초), 습관화 ×0.8·최대 4번·20초 뒤 풀림, Clue 눈에 띔 0.8, 신호가 끊긴 Tick당 감쇠 4, 의심 30, 알아챔 100 — 목표: 믿음 없이 첫 알아챔 6~8초. 규칙 시험에서 배율 1일 때 사건 3번·7초, Play(MCP) 굶주린 시작(×1.5)에서 사건 2번·약 4초 — `BehaviorConfig` "징조 알아채기"
- [ ] **[관찰]** 빙의 없이 보통 새만 있을 때(8배속 45일 1회): 짐승 Clue 9건, 알아챔 0번, 따라가기 0번, 머리 위 `?`는 사람 수로 프레임당 평균 0.11명. 보통 새의 움직임이 가끔 눈길을 끄는 것을 둘지(자연 미신 S2의 재료가 될 수 있음)
- [ ] **[체감]** 새를 곁에 세워 두기만 하면 사람이 알아채지 못한다(`?`까지만). 다가갔다 물러나기를 되풀이해야 한다 — 설명 없이 플레이한 사람이 이 조작을 찾아내는지
- [ ] **[수치]** Outcome의 "직전에 본 것" 창 30초(2일) — `SimulationEventLogConfig.outcomeClueWindowSeconds`
- [ ] **[관찰]** 빙의를 푼 뒤 따라가던 사람이 그만둘 때까지 약 14초(Play 1회). 그 사이 보통 새가 사건을 한 번 더 만들어 값이 다시 오른 구간이 있었다 — 오래 끌리면 확인 Tick을 늘린다
- [ ] **[수치]** 따라가는 사람이 멈추는 거리 = 직선 2칸(`BehaviorConfig.followKeepDistance`, 새 도주 거리와 같아야 함)
- [ ] **[수치]** 개인 배율: 굶주림 ×1.5, 그 종 믿음 = 짐승 믿음 배율, 플레이어를 알아차린 사람 ×1.5 (여유: 해석자 ×1.5, 공유 깊이 1 + 깊이/200, 일하는 중 ×0.6) (문서 5.3)
- [ ] **[결정]** 사슴·늑대의 빙의 속도는 그대로 둔다(사슴 2.4·늑대 3.2) — 평소 속도(1.0·1.4)로는 빙의 30초 안에 위기 늑대를 40칸 밖으로 데려가기 어렵다. 위기 설계와 함께 정한다
- [ ] **[체감]** 설명 없이 플레이한 사람이 "사람에게 다가가거나 따라붙으면 알아챈다"를 찾아내는가 — 신호별 떠오르는 말("사람을 피하지 않는 새다" / "새가 따라온다")이 단서가 되는지
- [ ] **[문구]** 알아챔 떠오르는 말 "사람을 피하지 않는 새다"(다가옴) / "새가 따라온다"(따라붙음), 따라가기 시작 "따라가 본다" — `HuntSignViewManager`. (이끎 "새가 기다리는 것 같다", 기록창 문장은 미구현)
- [ ] **[아트]** 머리 위 회색 `?` (12px 코드 그림, 테두리 없음) — 풀밭 위에서 잘 보이는지

### 3계층 뼈대 — 1층 사건 기록 (`Docs/Archive/3계층_개발_세부내역.md` N11)

- [ ] **[수치]** 목격자 반경 6칸(알아차림 `GodConfig.witnessRadius`와 같은 값으로 시작), 죽음 중요도 1 — `SimulationEventLogConfig`
- [ ] **[수치]** 알아차림 기준 100(이끈 사냥 40을 세 번 — 사용자 결정의 수치). 기준이 공통이라 용기의 꿈 사냥(40)도 세 번, 꿈 뒤 식량 찾기(25)는 네 번이다. 세 번은 사람마다 센다(사냥꾼 + 6칸 안 목격자) — `GodConfig.awarenessThreshold`
- [ ] **[수치]** 사냥 Outcome 중요도 0.4 / 굶주릴 때 0.8, 채집·수확 0.1 / 굶주릴 때 0.5 — `BehaviorConfig` "사건 기록(Outcome)"
- [ ] **[수치]** 위기 Outcome 중요도: 피해 1 / 피해 없이 지나감(막음·불가를 지킴) 0.8 — `CrisisConfig` "사건 기록(Outcome)"
- [ ] **[결정]** 습격으로 죽은 사람은 죽음 Outcome을 따로 내지 않고 위기 Outcome 하나에 넣는다(2층이 같은 일을 두 번 받지 않게). 습격의 영역은 Safety, 굶어 죽음·열병은 Health, 전쟁 죽음은 Safety — `CrisisSystem.RecordStrikeOutcome`, `SimulationManager.RecordDeathOutcome`
- [ ] **[결정]** 무리를 데려가 막았을 때 목격자는 무리가 있던 자리 기준이라 보통 0명이다(`CLAUDE.md` 6.1 "보는 앞에서 일어난 호의적인 사건일 때만 믿음"에 맞춤). 겪은 사람(Involved)도 비워 둔다 — 위기 설계와 함께 정한다 — `CrisisSystem.Avert`
- [ ] **[결정]** 플레이어가 무리에 깃들었다가 막지 못한 습격도 개입 관여(`DivineInvolved`)로 표시한다 — `CrisisSystem.RecordStrikeOutcome`
- [ ] **[수치]** 사냥 잡을 확률 0.7, 야생 식량 채집 확률 0.85, 사냥 실패 뒤 다시 나서기까지 15초(1일) — `BehaviorConfig` "성공 확률"
- [ ] **[결정]** 플레이어가 이끈 사냥도 같은 확률로 실패한다(1층은 개입 여부를 판단에 쓰지 않음). 새를 따라가 찾은 사슴을 놓치면 빙의 비용만 쓰고 끝난다 — 답답한지 플레이로 본다
- [ ] **[결정]** 재능·도구·가호는 성공 확률에 영향을 주지 않는다 — 넣을지
- [ ] **[결정]** 플레이어가 개입하지 않으면 사냥이 일어나지 않는다. 40일 진행에서 자율 사냥 0건 — 사슴 무리를 일부러 감지 반경 12칸 밖(19~25칸)에 두었기 때문이다(`M0ScenarioConfig`). 3계층 1층 완료 확인의 "3층을 끈 상태에서 사냥이 실패하는 날이 생긴다"는 이 배치로는 충족되지 않는다 — 사슴을 가까이 둘지, 그 항목을 채집 실패로 볼지
- [ ] **[관찰]** 8배속 40일(개입 없음, 1회): 채집 90번 중 14번 빈손, 사망 2명, 끝날 때 인구 4·식량 8. 확률을 넣기 전과 비교한 측정은 없다 — 굶주림 압박은 사람 플레이로 본다
- [ ] **[결정]** 개입 관여 표시(`Outcome.DivineInvolved`)를 임시로 1층이 정한다: 사냥꾼이 꿈을 꾸는 중이거나, 잡힌 짐승·그 무리·따라간 징조 짐승이 최근 20초(`BehaviorConfig.signSparedSeconds`) 안에 빙의됐으면 관여. 문서는 3층이 남기는 표시로 둔다 — 3층 쪽 경로를 만들 때 옮김 — `JobAssignmentSystem.IsDivineInvolvedInHunt`
- [ ] **[결정]** Outcome·Clue를 Console에 한 줄씩 남기는 설정이 켜져 있다(1층 점검용) — 점검이 끝나면 끈다 — `SimulationEventLogConfig.logOutcomesToConsole`

### 계절·낮밤 (`Docs/Archive/3계층_개발_세부내역.md` N3)

- [ ] **[수치]** 계절 하나 10일(하루 30초라 5분, 한 해 20분), 봄 시작, 밤은 하루의 70%부터 어두워져 10%씩 페이드(밤 모임 9초) — `Assets/Config/TimeConfig.asset`
- [ ] **[수치]** 밤 모임: 모닥불 2칸 안, 이야기 상대 6칸 안(모닥불 곁 누구나, 무작위), 이야기 4틱(2초), 쉬는 틈 2틱(1초), 모여 쉬면 피로 −4/틱(이야기 중 −2) — `BehaviorConfig` 밤 모임·대화. 밤 9초 가운데 3~4초는 모닥불까지 걷는 데 쓴다
- [ ] **[결정]** 밤 모임 예외: 플레이어가 이끄는 짐승을 따라가는 사람(밤에도 따라감), 정착지가 없는 부족. 쉬던 사람도 모닥불 곁으로 합류한다. 사냥도 밤에는 내려놓는다. 아침이 와도 하던 이야기는 나눈 것으로 친다
- [ ] **[결정]** 소문은 특이 개체를 직접 본 사람에게서만 시작한다(옛이야기·이웃 부족에게서 듣는 길은 없다). 들은 사람은 그 짐승을 "안다"로만 바뀌고 이상한 경험·행동 변화는 없다. 기록은 그 부족에서 처음 퍼질 때 한 번. 정착지 정보의 "도는 이야기"는 지금 그 짐승이 있는 방향을 보여 준다(소문이 틀리는 일은 없음)
- [ ] **[관찰]** 시간 단위가 섞여 있다: 초로 정한 값(빙의 30초, 사냥 실패 뒤 쉬는 1일 아님 — 확인 필요, 늑대 사냥 간격 90초 = 이제 3일, 징조 귀속 25초)은 하루가 길어져 날 기준으로는 짧아졌다
- [ ] **[체감]** 15초마다 맵이 어두워졌다 밝아지는 것이 눈에 거슬리지 않는지. 한밤 어둠 알파 0.5(화면 밝기 낮의 약 73%) — `TimeConfig.nightTint`
- [ ] **[문구]** 계절이 바뀔 때 기록창: "눈이 녹고 봄이 왔다." / "볕이 길어졌다. 여름이다." / "풀이 마르기 시작했다. 가을이다." / "찬바람이 분다. 겨울이 왔다." — `Core/Season.cs`
- [ ] **[아트]** 계절은 위 띠 글자로만 보인다. 땅 색이 바뀌지 않는다
- [ ] **[수치]** 열매 하루 재생량 봄 1·여름 2·가을 2·겨울 0 — `WildFoodConfig`. 고기 하루 부패 15%(창고 없으면 2배, 열매 5%·곡물 2%) — `FoodDecayConfig`
- [ ] **[체감]** 겨울 압박. 개입 없이 8배속 한 해에서 창고가 가을 24 → 겨울 끝 0, 굶어 죽은 사람은 없었다 — 겨울이 위기로 느껴지는지
- [ ] **[결정]** 먹는 순서는 고기 → 열매 → 곡물이다(상하는 순서). 출생에 드는 식량도 같은 순서

### 동물 생태 (`Docs/Archive/3계층_개발_세부내역.md` N5)

- [ ] **[수치]** 사슴: 무리 4·낮 활동·봄에 +2까지 회복 / 늑대: 무리 1·밤 활동·사슴을 잡음·추격 속도 ×2·사냥 뒤 90초(6일) 쉼·위험도 0.8 / 새: 무리 1·낮 활동 — `Assets/Config/AnimalSpeciesConfig.asset`
- [ ] **[결정]** 쉬기·사냥·봄 번식은 자연 무리에만 적용한다. 위기 늑대는 밤낮 없이 위기 시계대로 움직인다 — `AnimalManager.SpawnHerd(natural)`
- [ ] **[결정]** 늑대가 사슴을 잡아도 부족에게 영향이 없고 기록에도 남지 않는다. 플레이어가 빙의한 짐승은 잡지 않는다
- [ ] **[체감]** 밤이 3초뿐이라 늑대는 하루 대부분 쉰다. 낮에는 멈춰 있어 위기 전 늑대를 찾아 클릭하기 쉬워졌는지

### 눈에 띄는 장소 (`Docs/Archive/3계층_개발_세부내역.md` N2)

- [ ] **[수치]** 장소 6곳(맵 전체 4·간격 30, 시작 지점에서 6~12칸에 2·간격 6), 처음 보는 거리 3칸, Clue 눈에 띔 0.6 — `Assets/Config/LandmarkConfig.asset`
- [ ] **[결정]** 맵 전체에 놓는 4곳은 시작 지점에서 48~90칸이라 사람이 혼자서는 닿지 않는다. 시작 지점 가까이 2곳만 Clue가 된다 — 수를 늘릴지
- [ ] **[문구]** 이름 "{방향}쪽 {종류}"(겹치면 "오래된·외딴·깊은·먼"을 앞에 붙임), 방향은 시작 지점 기준 — `WorldGenerator.NameLandmarks`
- [ ] **[아트]** 장소 아이콘 4종과 이름표(코드로 그림, 1.6배) — `ResourceOverlayManager.CreateLandmarkSprite`

### 생애·죽은 사람 (`Docs/Archive/3계층_개발_세부내역.md` N8)

- [ ] **[결정]** 짝(`Human.SpouseId`)은 함께 아이를 낳으면 생기고 한쪽이 죽으면 풀린다. 혼인 사건·연애·성별은 없다(`CLAUDE.md` 4번 제외 목록) — 이 최소형으로 충분한지
- [ ] **[결정]** 죽은 사람 기록(`SimulationManager.DeadRecords`: 이름·날·자리·까닭·부모·짝·자녀)은 데이터만 있고 화면에 나오지 않는다. 쓰는 곳은 이후 조상·무덤·전승(2층)
- [ ] **[관찰]** 시작 무리끼리는 한 해 동안 만나지 않아 늑대가 사슴을 잡은 적이 없다(사슴 8마리 유지). 1층 완료 확인 "동물이 계절에 따라 변한다"에 맞게 늑대와 사슴을 가까이 둘지

### 긴급 이벤트

- [ ] **[결정]** 카메라 대상: 위기는 늑대 무리가 보이면 무리, 아니면 정착지 / 숙고는 당사자(계승·도전·분열의 그 사람)가 보이면 그 사람, 아니면 정착지. 빙의 중에는 카메라를 옮기지 않는다 — `UrgentEventSystem`
- [ ] **[체감]** 플레이어가 풀 때까지 멈추는 것이 흐름을 끊는지 — 첫 위기는 예고(8일)와 습격 하루 전(13일) 두 번 멈춘다. 관계 숙고는 이웃을 안 뒤 12일마다 열린다 — `UrgentEventConfig`
- [ ] **[문구]** 상태 줄 "긴급 — 늑대 무리가 다가오고 있다. 멈춤 · Space나 속도 버튼으로 계속" / "늑대 무리가 1일 뒤 마을에 닿는다" / "의논이 시작됐다 — ○○"

### 부족 자율 건설

- [ ] **[수치]** 건물별 필요 점수·거리 — `Assets/Config/BuildingPlannerConfig.asset`
- [ ] **[결정]** 한 번에 하나만 짓는다. 굶주리면 밭만 짓는다
- [ ] **[관찰]** 짓고 남는 나무가 계속 쌓인다

### 가호

- [ ] **[수치]** 비용 15·5일·성공 기준(가호 동안 가져온 식량 25)·배신 손실 — `Assets/Config/BlessingConfig.asset`
- [ ] **[결정]** 가호를 **주요 인물·계승 후보에게도** 내릴 수 있다(원래 지도자만)
- [ ] **[체감]** 사냥 솜씨 가호가 시험 판에서 두 번 다 실패했다(5일 안에 식량 25) — 성공이 너무 어려운지

### 해석자·신탁·해석

- [ ] **[결정]** 해석자 탄생 조건: 믿음 내용 2개 이상 + 믿음 공유 깊이 최고자(지도자 제외), '신호 읽기' 재능 +30 — `OracleConfig`, `OracleSystem.CheckInterpreterBirth`
- [ ] **[결정]** 무당/점술가 판정: 꿈 태그 믿음 강도 합 > 짐승·새·사슴·하늘 태그 합이면 무당 — `OracleSystem.ChooseStyle`
- [ ] **[결정]** 상징 4개(짐승·불·물·하늘)·뜻 6개, **해석 테이블 전체** — `OracleConfig.GetCandidates` (표를 직접 보고 고쳐 주세요)
- [ ] **[결정]** 공이 돌아가는 곳 규칙: 조상 믿음 → 조상 / 통치 믿음 → 지도자 / 무당 → 영 / 그 밖 → 하늘 — `OracleSystem.GiveCredit`
- [ ] **[결정]** 해석자는 부족당 1명. 해석자가 죽으면 다음 날 다음 사람이 된다(따로 사건 없음)
- [ ] **[수치]** 신탁 믿음 20, 효과 4일, 행동 점수 +1.5, 숙고 기울기 3, 잉여 없으면 x0.6 — `OracleConfig`
- [ ] **[수치]** 실현 +6 믿음·+5 신뢰 / 빗나감 −6·−5·강도 −10, "거두어라" 실현 기준 식량 20 — `OracleConfig`
- [ ] **[문구]** 믿음 내용 "영이 무당의 입을 빌려 말한다", "징후를 읽으면 길이 보인다" — `Assets/Config/Beliefs/`
- [ ] **[체감]** 해석이 무작위라 "사냥하라"를 노리고 보내도 "맞서라"가 나올 수 있음 — 답답한지

### 믿음 내용 18종

- [ ] **[문구][결정]** **믿음 내용 18개 목록 전체**(플레이어 개입 결과 8 + 숙고 결정 10) — 문장·태그·계기·숙고 방향·성향 편향·행동 보너스 (`Assets/Config/Beliefs/` 에셋을 Inspector로 보면 됨)
- [ ] **[결정]** 충돌 쌍 3개: 농경↔수렵, 나쁜 기운↔의식, 강한 자가 다스린다↔나이 든 자
- [ ] **[결정]** 믿음의 "변형"(한 믿음이 다른 믿음으로 바뀜)은 구현 안 함 — 메아리(3단계)에서 다룸
- [ ] **[수치]** 충돌 강도 −15, 확산 하루 +2(공유 깊이) — `Assets/Config/BeliefConfig.asset`
- [ ] **[수치]** 겪은 일의 믿음 vs 신탁의 믿음(GameConcept.md 4.3 "스스로 겪은 일에서 얻은 믿음은 신탁·징조로 얻은 믿음보다 강도가 높고 덜 줄어든다"): 나머지 16종은 처음 강도 40·30일 뒤 하루 −0.5, 신탁이 이루어져 생기는 2종("영이 무당의 입을 빌려 말한다", "징후를 읽으면 길이 보인다")은 처음 강도 30·20일 뒤 하루 −1. 30은 갈림길 바탕 믿음 기준(`CrossroadsConfig.basisUnlockStrength` 30)과 같아, 신탁 믿음은 확인되지 않으면 해석자 통치 길을 오래 열어 두지 못한다. "신호를 읽는 자가 길을 안다"(해석자를 믿게 됨)는 겪은 일 쪽 값 그대로 — 각 `Assets/Config/Beliefs/` 에셋
- [ ] **[수치]** 묶는 힘 = (믿음 없이도 서로 아는 수 8 + 공통된 믿음 / 1인당 6) / 인구. 공통된 믿음 = 부족 범위 믿음 강도 합 x 평균 공유 깊이/100 — `BeliefConfig.bindingKinshipPeople`, `bindingCommonBeliefPerPerson`
### 부족의 숙고

- [ ] **[결정]** 숙고 창 마음의 해상도 기준 = 부족 어른 가운데 믿음을 나눈 사람(`Human.IsBeliever`, 공유 깊이 > 0) 비율 0.5 이상이면 선택지마다 보임 — `DeliberationConfig.clearViewBelieverShare`
- [ ] **[문구]** 숙고 창 기울기 네 단계(몫 0.6 / 0.4 / 0.2 기준): "대부분이 이쪽으로 기울었다 / 많은 이가 이쪽을 말한다 / 몇몇이 이쪽을 말한다 / 거의 말하지 않는다", 팽팽함 기준 몫 차이 0.08, 흐릿할 때 "부족은 ○○ 쪽으로 기울고 있는 것 같다" — `DeliberationUI.DescribeShare`, `DeliberationConfig.closeRaceShare`
- [ ] **[수치]** 지도자 꿈·가호 기울기 x2.5, 꿈 1.0, 가호 1.5 — `DeliberationConfig`
- [ ] **[수치]** 지도자 강행 권위 비용 3 (권위는 하루 약 0.25 + 잉여 시 +1, 가호 성공 +5) — `DeliberationConfig.overrideAuthorityCost`
- [ ] **[체감]** 숙고가 기울어진 순간이 이제 눈에 띄는가 — 맵 위(이야기한 사람 자리 금빛 고리 + "꿈 이야기 → '○○' 쪽으로"), 숙고 창 "방금:" 6초(`DeliberationUI.recentTiltSeconds`), 뜻이 돌아서면 화면 가운데 큰 알림. 그냥 더 기운 것에는 큰 알림이 없다
- [ ] **[체감]** 지도자의 꿈 하나(기울기 x2.5)로 뜻이 쉽게 뒤집힌다 — 시험에서 1.6 대 1.0이던 숙고가 용기의 꿈 하나로 1.6 대 4.75가 됐다. 너무 쉬운지

### 지도자·도전·계승

- [ ] **[결정]** 신뢰 역전(다른 사람이 10 이상 앞선 상태가 5일)이면 **도전 사건**(숙고 3일). 판정은 계승과 같은 믿음 방식 + 지도자 권위 x0.1, 플레이어는 꿈·가호로만 기울임(권위 강행 판정 없음) — `TrustConfig.challengeMargin/challengeDays`, `ClanConfig` "도전"
- [ ] **[수치]** 도전 결과: 성공 → 쫓겨난 지도자 씨족 불만 +15 / 실패 → 도전자 신뢰 −10, 도전자 씨족 불만 +25 — `ClanConfig`
- [ ] **[결정]** 계승 후보 = 씨족별 최고 신뢰 어른, 최대 3명. 방식별 점수(힘 = 사냥·싸움 재능 +2·무력, 나이 = 나이/200, 징조 = 공유 깊이/40 + 이상한 경험/20), 큰 씨족 가산 — `SuccessionSystem.Score`
- [ ] **[결정]** 첫 계승이 방식 믿음을 정하는 규칙(가호·이상한 경험 → 징조, 사냥·싸움 → 힘, 나이 400일 넘음 → 연장자)
- [ ] **[결정]** 계승 숙고 중에는 **후보에게도 가호**를 내릴 수 있음
- [ ] **[체감]** 계승 숙고에서 가호 하나로 결과가 뒤집힘(+3.4) — 너무 쉬운지
- [ ] **[체감]** 신뢰가 바닥 20 근처에 모여 작은 행적에도 뒤집힌다 — 지도자가 자주 바뀌면 권위(개인 것)가 매번 0부터 쌓인다. 교체 기준을 올릴지, 권위 일부를 넘길지

### 인물의 출현

- [ ] **[결정]** 신뢰(지도자 선정)와 명성(인정)을 **따로** 둠 — 합칠지
- [ ] **[결정]** "출생의 징조"(플레이어가 태어나는 아이에게 징조를 세움) 미구현 — 필요하면 다음에
- [ ] **[결정]** 숨은 재능은 1개(설계 1~2개)
- [ ] **[수치]** 명성: 사냥 +3(굶주릴 때 +7), 굶주릴 때 채집 +1, 가호 성공 +6, 예언 +5, 재능 일치 x2(뛰어남 x3), 하루 −0.2 — `Assets/Config/FigureConfig.asset`
- [ ] **[수치]** 인정 기준 35(믿음 보정 없음), 동시 상한 3명, 인물의 아이 시작 명성 15 — `FigureConfig`
- [ ] **[문구]** 별칭 규칙: 행적 종류 중 누적 값이 최대인 것으로 "사냥꾼 ○○ / 용사 ○○ / 눈 밝은 ○○ / 징조를 보는 ○○ …" — `FigureSystem.MakeEpithet`

### 인구 성장 ⚠ 방식 자체가 미확정 항목

- [ ] **[결정]** **인구 성장 방식** — 지금: "식량이 인구x3 이상인 날마다 진척 +0.25, 거처(6 + 거주지x3)를 넘으면 x0.3, 진척 1 → 아이 1명(식량 −10)". 원래 질문: 무엇을 조건으로(만족도? 식량? 거주지?), 상한 100 근처 처리? — `PopulationGrowthSystem`, `PopulationConfig`
- [ ] **[결정]** 아이 단계(20일 동안 일 안 함), 시작 사람 나이 200~600일 — 나이가 연장자 계승에 쓰임
- [ ] **[결정]** 씨족은 **어머니**를 따름 — 아버지 쪽으로 할지
- [ ] **[결정]** 사람은 늙어 죽지 않는다(수명 없음)
- [ ] **[체감]** 출생 속도 — 넉넉하면 나흘(1분)에 한 명. 50명(추장사회)까지 얼마나 걸리는지

### 씨족·질병·분열

- [ ] **[결정]** 시작 씨족 수 2(설계안 2~4), 이름 목록(곰·매·버들·돌…) — `ClanConfig`
- [ ] **[결정]** 앓는 사람은 **아예 일하지 않음**(작업 속도 저하 대신)
- [ ] **[결정]** 지도자의 씨족은 떠나지 않음
- [ ] **[결정]** 떠날 때 가져가는 믿음: 그 씨족 범위 믿음 전부 + 부족 최강 믿음 둘(강도 x0.8)
- [ ] **[결정]** 떠난 사람은 지도·시뮬레이션에서 사라지고 수치 부족이 됨(돌아오는 길 없음)
- [ ] **[수치]** 씨족 불만: 권력 밖 +0.5/일, 권력 안 −1, 믿음 깊이 차 x3, 굶주림 +1 — `ClanConfig`
- [ ] **[수치]** 질병: 발병 1%/일(+밀도 2%, +굶주림 2%), 옮김 15%, 6일, 사망 2%/일, 격리 x0.3, 의식 x0.6·권위 −2 — `ClanConfig`
- [ ] **[수치]** 분열 압력 = 씨족 불만 + (1 − 묶는 힘) x 40, 기준 60, 같은 부족 15일에 한 번 / 붙잡기 권위 5·불만 −40, 떠난 부족과 관계 30 — `ClanConfig`

### 타 부족·회유/정복·흡수

- [ ] **[결정]** **관계도 범위 −100~100**, 증감: 선물 +25, 지켜봄 +5, 전쟁 −60 — `RivalConfig` (`CLAUDE.md` 6.2 미확정 항목)
- [ ] **[결정]** **회유 성공 조건**: 관계 60 이상 + 상대 인구가 더 적으면 스스로 합류 (`CLAUDE.md` 6.2 미확정 항목)
- [ ] **[결정]** 전쟁에서 지도자는 죽지 않음(단순화)
- [ ] **[결정]** 타 부족끼리 관계·전쟁 없음, 타 부족 숙고 없음(그들의 결정은 수치)
- [ ] **[수치]** 타 부족 4개, 인구 6~14, 거리 38~70칸, 인구 하루 1%, 자동 접촉 70일, 관계 숙고는 플레이어 부족 기준 12일마다, 선물은 식량(인구x2)을 남기고 줌 — `RivalConfig`
- [ ] **[수치]** 시작 2~3일에 타 부족 4곳이 70~73일에 한꺼번에 "먼저 찾아옴" — 가장 가까운 한 곳만 오게 할지 — `RivalConfig`
- [ ] **[수치]** 정복 공식(어른 수 x (1 + 도구 x0.5) x (1 + 무력/100) x 용맹 가호 1.3 x 거리), 사상 10%/25%, 권위 −3 — `RivalConfig`, `RivalTribeSystem.Conquer`. 이겨도 믿음은 생기지 않고 무력 +5만 남는다
- [ ] **[수치]** 도주 여지: 반경 10 BFS, 절반 기준 600(열린 땅이면 42% 도주) — `RivalConfig`
- [ ] **[수치]** 흡수 시 믿음 −1.5/명, 가져온 믿음 강도 x0.6(씨족 범위) — `RivalConfig`
- [ ] **[체감]** 타 부족을 찾으려면 새 빙의로 38칸 넘게 날아가야 함 — 동기가 생기는지

### 신격·권능·시련

- [ ] **[결정]** 신격 조건: 정령 = 시련 1 + 믿음 40, 부족신 = 시련 3 + 믿음 내용 6 + 해석자 — `DivinityConfig`
- [ ] **[결정]** 신격별 해금: 정령 → 큰 짐승(늑대)·가호, 부족신 → 신탁·가호 x1.25. **신탁이 부족신부터라 늦게 열림**
- [ ] **[결정]** 어떤 짐승이 "큰 짐승"인지 — 지금 늑대만 — `AnimalSpeciesConfig.MinDivinityRank`
- [ ] **[결정]** 권능 5종과 효과 — 꿈 −25% / 빙의 +30% / 가호 +2일 / 신탁 1위 x1.5 / 믿음 +0.5/일 — `DivinityConfig`, `DivinitySystem.DivinePower`
- [ ] **[결정]** 시련 목록·조건·기한·보상 — 관문 3개, 위기 2개, 선택 2개, 보상 15~30, 실패 −5 — `TrialBoardSystem.Generate`, `DivinityConfig`
- [ ] **[결정]** 시련의 출처(누가 플레이어를 시험하는가) — 지금 "세계 자체의 시험"
- [ ] **[체감]** 권능 창이 화면 가운데에 뜨고 게임은 멈추지 않음

### 사회 체제 갈림길 (추장사회 입구)

- [ ] **[결정]** 갈림길 조건(전부): 잉여(식량 ≥ 인구x3) 10일 연속 + 지도자 권위 10 + 인구 12 + 부족 범위 믿음 하나 강도 50 + 모든 씨족 평균 믿음 공유 깊이 30 — `Assets/Config/CrossroadsConfig.asset`
- [ ] **[결정]** 체제 4개와 바탕 믿음: 전사 추장제("강한 자가 다스린다", 무력) / 씨족 연합(바탕 믿음 없음 — 결속 40으로만 열림) / 장로 회의("나이 든 자가 길을 안다", 전통) / 해석자 통치("신호를 읽는 자가 길을 안다"·신탁 실현 믿음 + 해석자) — `CrossroadsConfig.systems`
- [ ] **[결정]** 길이 열리는 규칙: 바탕 믿음 강도 30 **또는 연결 성향 40**(계획엔 믿음만 — 갈림길이 영영 안 열리는 것을 막으려고 성향도 추가). 아무 길도 없으면 성향이 가장 높은 길 하나를 열어 준다
- [ ] **[결정]** 지도자 강행 규칙은 다른 숙고와 같음(권위 3) — 갈림길만 더 무겁게 할지
- [ ] **[결정]** 부족신이 되기 전에 체제를 정하면 관문 "갈림길에서 체제를 택하게 하라"는 생기지 않음(보상 없음)
- [ ] **[결정]** 결과 화면이 떠 있는 동안 **시간이 멈춤**, [계속 지켜본다]로 이어서 진행(추장사회 내용은 없음)
- [ ] **[수치]** 자연 점수 = 1 + 바탕 믿음 강도/50 + 성향/100, 숙고 5일, 정해지면 연결 성향 +5 — `CrossroadsConfig`
- [ ] **[문구]** 결과 화면: 제목 "○○는 전사 추장제로 다스려지기로 했다", 연대기는 로그 문장을 그대로 늘어놓음(22줄 넘으면 앞뒤 절반). 서술형 연대기는 6단계
- [ ] **[문구]** 부족 이름이 영어("Blue Forest") — `TribeManager` 이름 목록

### 처음부터 끝까지 진행 (MCP 8배속 + 개입 흉내 관찰)

- [ ] **[체감]** 개입 없이 120일: 인구 5→4, 굶주림 반복, 분열 1번 — **플레이어가 개입하지 않으면 갈림길까지 가지 않는다**(의도대로인지)
- [ ] **[수치]** 수렵채집만 고른 판: 식량이 16 안팎에서 맴돌아(1인 1일 1 식량 + 부패 5%/일, 창고 없으면 x2) 출생 조건이 거의 오지 않는다. 수렵채집·농경 둘 다 끝까지 유효한 길이어야 한다는 방향에 맞는지
- [ ] **[수치]** 농경 판에서 조건 다섯 개가 한꺼번에 차지 않아 바꾼 값: 출생 식량 기준 인구x3(`PopulationConfig.foodPerPerson`), 밭 하루 곡물 3(`FarmingConfig.grainPerDayPerTile`), 갈림길 권위 10(`CrossroadsConfig.leaderAuthority`)
- [ ] **[체감]** 바꾼 뒤 한 판이 **50일**에 갈림길까지 끝났다(하루 5초 기준 측정 — 하루 15초면 약 12분). 사람 플레이로 길이를 보고 조건을 올릴지
- [ ] **[수치]** 도구가 청동 다음 날 바로 쇠로 오름 — 철기 조건이 청동과 같은 메커니즘(잉여 배수만 큼) — `ToolProgressionConfig`

### 기록창 · 맵 연출

- [ ] **[체감]** 기록창 위치(오른쪽 아래, 폭 420)·크기(접힘 176px ≈ 4~5줄 / 펼침 440px) — `EventFeedUI` Inspector `compactHeight`/`expandedHeight`
- [ ] **[결정]** 접힌 기록창에서 빼는 "사소한 일": 믿음 확인, 병에 걸림, 건설 계획(나무 모으기), 플레이어가 이끌지 않은 사냥 — `EventFeedUI.GetImportance`
- [ ] **[결정]** 건설 착공·완공은 배너 없이 기록창 + 맵 연출로만 알림(배너는 큰 순간만)
- [ ] **[결정]** 기록창 펼치기 키 F4 — 다른 키를 원하면 `EventFeedUI.toggleKey`
- [ ] **[결정]** 기록창은 마음의 해상도와 무관하게 플레이어 부족의 일을 전부 보여 준다 — 흐릿하게 할지
- [ ] **[체감]** 맵 연출의 세기·길이(고리 0.9~2.4초, 떠오르는 말 2.6초)와 색 — `WorldEffectsManager` Inspector

### 화면 표시 (UI·월드)

- [ ] **[결정]** 게임 창이 포커스를 잃으면(다른 프로그램·Editor의 다른 창) 엣지 스크롤을 멈춘다 — 창을 내려 둔 사이 카메라가 흘러가는 것을 막으려는 판단. 포커스와 상관없이 움직이길 원하면 `CameraController.HandleEdgeScroll`의 `Application.isFocused` 검사를 뺀다
- [ ] **[체감]** 실제 마우스로 창 밖까지 밀었을 때 스크롤 느낌, 빌드(창 모드)에서도 같은지
- [ ] **[결정]** Editor에서는 포커스를 얻은 뒤 게임 화면을 한 번 클릭해야 엣지 스크롤이 켜진다. 마우스가 들어오는 것만으로 켜면, Play 진입 때 좌표가 화면 안으로 잠깐 읽혀 카메라가 끌려갔다. 빌드는 들어오는 것만으로 켠다 — `CameraController.HasArmingInput`
- [ ] **[체감]** Editor에서 게임 화면 첫 클릭으로 엣지 스크롤이 실제로 켜지는지(실제 마우스 입력으로는 확인하지 않음)
- [ ] **[결정]** 적대 동물 판정 = 종의 위험도 0.5 이상(지금은 늑대 전부, 위기 무리가 아닌 늑대도 붉은 링) — `AnimalSpecies.Danger`, `WorldVisualConfig.hostileMinDanger`. 위기 무리만 표시할지. 위험도는 지금 표시에만 쓰이고 사람의 행동을 바꾸지 않는다
- [ ] **[결정]** 믿음을 나눈 사람·앓는 사람 표시가 "몸 색 곱하기" — 새 몸 색 위에서 청록·초록으로 보인다. 표식 등 다른 방법으로 바꿀지
- [ ] **[결정]** 기본 접힘 상태: 부족 현황 상세 = 접힘, 공통된 믿음 = 비면 접힘·생기면 펼침 (`UIControls.md` 7장 미확정)
- [ ] **[결정]** 시련 "위험" 기준 = 남은 날 5일 이하(숫자 적색) — `GodUI.UrgentDays`
- [ ] **[수치]** 시작 줌 = 세로 24칸(Orthographic Size 12), 배경색 `#16202A` — `Assets/Config/WorldVisualConfig.asset`
- [ ] **[수치]** 월드 표시 값 전부(부족민 색·외곽선 두께·그림자·선택 링, 이름표 크기, 정착 범위 원 색, 지형 색·노이즈) — `WorldVisualConfig`
- [ ] **[수치]** UI 스타일 값 전부(패널 96%·테두리·모서리·여백·글자 크기·색, 위 띠 높이 54, 미니맵 240·여백 6·최소 48칸) — `Assets/Config/UIStyleConfig.asset`
- [ ] **[수치]** 단계 문구 구간: 0~100을 33.4/66.7로 3등분, 지도자 권위 0~10 3등분, 씨족 불만 경고 40 — `UIStyleConfig` "부족 현황"
- [ ] **[체감]** 경고 줄 노란 배경이 알파 0.12보다 진해 보인다(프로젝트가 Linear 색 공간) — 그대로 둘지, 값을 낮출지
- [ ] **[아트]** placeholder: 모닥불, 개입 아이콘 5종(빙의=발자국, 꿈=초승달, 가호=빛나는 원, 신탁=눈, 잠김=자물쇠) — `World/WorldSprites.cs`, `UI/UIIcons.cs`
- [ ] **[의견]** Legacy Text + 내장 `LegacyRuntime.ttf`에는 한글 글자가 없어 OS 대체 글꼴로 그려진다(PC마다 모양이 다를 수 있음). TextMeshPro + 한글 SDF 글꼴(예: Noto Sans KR)로 바꾸면 글꼴이 고정된다 — 전환할지
- [ ] **[미구현]** 미니맵 지형 색은 예전 팔레트(밝은 초록) — 월드 지형 색과 맞출지
