# 재설계 계획 — 최근 문서 기준으로 현재 구조를 다시 맞추기

> 작성: 2026-11-11. 코드를 바꾸지 않고 쓴 분석·계획이다. 문서 정리(R0)와 코드 작업(R1~)은 단계마다 따로 승인받아 진행한다.
> 분석(2장)은 문서 읽기와 grep·파일 읽기로만 했고 실행하지 않았다. 2장은 작성 시점의 코드 상태이고, 그 뒤의 진행은 `Docs/Progress.md`에 적는다.

## 1. 배경

기획이 여러 번 바뀌면서 문서와 코드가 서로 다른 시점의 기획을 가리키고 있다. 사용자 결정(2026-11-11): **최근 문서를 중심으로 맞추고, 부딪히는 곳은 게임 의도 문서가 우선한다. 범위는 전체 구조(1·2·3층)다.**

### 기준 문서 순서 (git 기록의 작성일 기준)

| 순위 | 문서 | 작성·수정 | 이 계획에서의 역할 |
|---|---|---|---|
| 1 | `Docs/Design/GameIntent.md` | 11-10 | 최상위 기준. [결정] 항목은 그대로 따르고 [제안] 항목은 구현하며 검증 |
| 2 | `CLAUDE.md` 6.1의 11-10~11 결정 (지도 구조, 강수·식생, 식생을 바꾸는 손, 시작 부족 고르기, 특이 개체, 하루 30초·밤 모임·소문) | 11-10~11 | 게임 의도 문서와 같은 시기의 결정. 2번끼리 또는 1번과 부딪히면 5장 결정 목록에 올림 |
| 3 | `Docs/Archive/3계층_개발_세부내역.md`, `Docs/Design/SignPerception.md` | 11-04~09 | 층 사이 약속(Outcome·Clue·슬롯)과 지각 규칙은 유지. 1층·3층 모듈 표는 게임 의도 문서에 맞춰 고침 |
| 4 | `Docs/Archive/`의 `CivilizationVision.md`(기획서 v3), `StateTransitionPlan.md`(구현 계획 0~6단계), `GameConcept.md`(세부 설계 v2) | 9~10월 작성, 11-06 용어 정리 | 2층(사회 제도·신앙)의 참고 자료. 위 문서와 부딪히는 부분은 따르지 않음 |

## 2. 현재 구조 분석

### 2.1 규모와 의존

스크립트 162개, 약 33,400줄. 폴더별: Core 14 / Simulation 26 / Jobs 10 / Society 50 / Unit 17 / World 29 / UI 16.
폴더 사이 `using`은 양방향으로 얽혀 있다(Jobs ↔ Society ↔ Simulation ↔ Unit ↔ World). Core만 다른 폴더를 참조하지 않는다.

### 2.2 게임 의도 문서와 코드의 차이

| 게임 의도 문서 | 지금 코드 | 차이 |
|---|---|---|
| 지역 코어(물·토양·식생)가 땅의 기준 (6장) | 땅이 둘이다. ① 게임 맵: `WorldGenerator` + `TileData`(200×200, 타일 객체에 자원량) — 24개 파일이 참조. ② 지역 코어: `Region*` 10개 파일(256×256, 배열, headless) — **게임 코드에서 참조하는 곳 0** | 코어가 게임과 이어져 있지 않다. 고도도 각자 따로 만든다 |
| 자원 = 구역별 풍부도 | 타일마다 `FoodAmount`·`WoodAmount`, `WildFoodRegenSystem`이 계절 표로 재생 | 식생·수분과 무관하게 자원이 생긴다. `RegionVegetation.PlantFood`·`Forage`·`Wood`는 쓰는 곳이 없다 |
| 무리 단위 명령: 터·의존·땅에 손대기·살피기 [결정] | 플레이어 입력은 빙의·꿈·가호·신탁뿐. 무리 명령 0개. `WorkPriorityManager`는 부족의 일 우선순위 기본값을 들고 있지만 플레이어가 바꾸는 경로는 없다 | 명령 계층이 없다 |
| `Band` 목록 + 플레이어가 조종하는 `Band` | `Tribe` 목록 + `IsPlayerControlled`, 수치 부족은 `IsNumeric` | 구조는 이미 같다. 이름만 다르다 |
| 부족원 AI는 개선 중단, 무리 상태의 표현으로 축소 | `JobAssignmentSystem` 1,581줄이 경제 전체를 개인 단위로 계산(채집·사냥·건설·밤 모임·징조 따라가기) | 무리 단위 계산(연 단위 식량·인구 함수)이 없다 |
| 건물은 성장 함수의 출력, 플레이 중과 건너뛴 뒤가 같은 함수 | `BuildingPlannerSystem`이 하루 한 번 필요 점수로 하나씩 짓는다(`GetNeedScore`·`TryFindSite`) | 판정 로직이 MonoBehaviour·날짜 이벤트에 묶여 있어 "N년 뒤 마을"을 한 번에 만들 수 없다 |
| 터를 옮김, 먼 땅 이주, 분파 [결정] | 정착지는 고정. `SettlementManager`에 `CreateSettlement`·`RemoveSettlement`만 있다. `SplitSystem`(불만 씨족 이탈 → 수치 부족)이 분파와 가까운 구조 | 옮기는 경로가 없다 |
| 흔적 3종: 오래 산 터, 반복해서 다닌 길, 불 놓은 땅 | `RegionVegetation.Cause`·`CauseYear`가 칸마다 "누가 언제 바꿨나"를 이미 기록(게임과 미연결). 거주 기간·통행 기록은 없다 | 흔적 기록이 없다 |
| 시대 전환(수십 년 플레이 → 수백 년 건너뜀 → 흔적 발견) [결정] | 없다. `CrossroadsSystem` 결과 화면(연대기)은 판의 끝 화면이다 | 전체 신규 |
| 세계 지도 / 지역 지도 [결정] | 지역 지도 한 장. `RegionClimate`가 기후를 외부 입력으로 받는 구조는 준비돼 있다 | 세계 층 신규(게임 의도 문서 7장 6단계) |
| 동물 개체 수와 계절 이동 (7장 3단계) | 개체 + 무리 중심점, 활동 시간·포식·봄 번식. 풀(Forage)과 무관하고 계절 이동 없음 | 식생 → 초식동물 → 포식자 고리가 끊겨 있다 |
| 시대마다 수십 년을 15~20분에 | 하루 30초 × 계절 10일 × 4 = **1년 20분** | 플레이 중의 하루 단위만 있고, 해 단위로 넘기는 진행이 없다 (5장 "정해진 것") |
| 저장: 시드 + 시뮬레이션 상태 + 흔적 | 저장 없음 | 신규. 떠난 지역을 다시 만드는 방식에 필요 |

### 2.3 층 구조(3계층 문서) 기준으로 남아 있는 문제

`Docs/Progress.md`와 `DevLog` 11-06 점검에서 확인된 것 중 아직 남은 것.

- **여러 층에 걸친 스크립트**: `JobAssignmentSystem`(1층 작업 + 징조·밤 모임·Outcome 기록), `Human`(몸 + 신뢰·권위·역할·믿음 깊이·꿈·가호), `Tribe`(자원 + 성향·지도자 + 믿음 내용 + 믿음 자원 + 신탁 상태), `AwarenessSystem`(지각 + 귀인 + 소문 + 흉조), `CrisisSystem`(위협 + 막음 판정 + 믿음 쓰기), `SimulationManager`(배선 + 시작 부족 생성 + Outcome·죽음 기록).
- **1층 → 2층 직접 호출**: `TribeManager`(굶주림 처리 안에서 권위 증가), `DiseaseSystem`(숙고·믿음·권위 직접 호출).
- **3층이 믿음을 직접 쓰는 곳**: `CrisisSystem.Avert`, `BlessingSystem`, `OracleSystem`, 시련 보상(`TrialSystem`·`TrialBoardSystem`·`DivinitySystem`), 특이 개체 흉조(`AwarenessSystem.HandleSacredKilled`).
- **숨은 값으로 하는 귀인**: `ProcessFollowSign`의 `IsPossessed`, `AwarenessSystem.ClassifyHunt`의 `WasHerdPossessedWithin`.
- **2B 의미 구조가 없음**: 기대(S1), Outcome에서 믿음을 만드는 경로(S2), 의미 슬롯(S8). `OutcomeLog`는 내보내기만 하고 구독자가 없다.

### 2.4 그대로 쓸 수 있는 것

`Tribe`/`IsPlayerControlled`/`IsNumeric` 구조, 데이터·뷰 분리(`Human`·`Animal`), `Outcome`·`Clue`·`OutcomeLog`, `IBehaviorModifier`·`IBehaviorScale` 슬롯, `SignPerception`(사건 단위 지각), `RegionSimulation` 전체, `UrgentEventSystem`(판단이 필요할 때 멈춤), `TribeSelectionSystem`(시작 부족 고르기), `SplitSystem`·`RivalTribeSystem.AdoptAsNeighbor`(사람 유닛 ↔ 수치 부족 전환), `SimulationEventLog`(연대기 원자료), Config 체계, UI 틀.

## 3. 목표 구조

### 3.1 세 층을 게임 의도 문서에 맞춰 다시 정의

| 층 | 담당 | 기준 문서 |
|---|---|---|
| 1층 땅과 무리의 몸 | 지역 코어(물·토양·식생), 구역별 풍부도, 동물 개체 수, 사람의 몸·필요·작업, 정착지와 성장 함수, 흔적 기록, 사건 기록(Outcome·Clue) | 게임 의도 문서 6장 |
| 2층 사회 제도와 신앙 | 믿음 내용, 지도자·숙고, 씨족, 이웃 부족. 1층과는 Outcome(받기)과 행동 가중치 슬롯(주기)으로만 이어짐 | 3계층 문서 2층, 기획서 v3(참고) |
| 3층 플레이어 | **무리 명령**(터·의존·땅에 손대기·살피기) + 시대 넘기기 + 빙의·꿈(유지) | 게임 의도 문서 4·5장 |

3계층 문서의 층 사이 약속은 유지하고, "3층 → 1층" 길에 **무리 명령**을 더한다. 사람 개인에게 내리는 명령 경로는 계속 만들지 않는다(게임 의도 문서 3장 "부족원 한 명 한 명을 관리하는 콜로니 심이 되면 안 된다"와 같은 방향).

### 3.2 1층: 땅을 하나로

- **지역 코어가 땅의 기준이 된다.** `WorldGenerator`가 `RegionSimulation` 하나를 갖고 시작할 때 `Prerun()`을 부른다(`SimulationManager.Region`으로 읽는다). 해가 바뀌면 `SimulationManager`가 `WorldGenerator.StepRegionYear()`를 부른다.
- **`WorldGenerator`는 코어를 읽어 타일을 칠한다.** 타일 종류는 `RegionLand.Classify` + 식생 단계에서 정한다(호수 → 물, 강, 습지, 범람원, 숲·덤불, 강에서 높은 땅 → 언덕, 고도 위쪽 → 산). 지역 코어를 연결하면 자체 노이즈 고도는 쓰지 않는다. `TileData`는 표시·통행·건물 점유·작업 예약만 갖고, 자원량 필드는 구역 풍부도로 옮긴다.
- **구역별 풍부도 (신규 `World/RegionZones`)**: 지역을 구역(8×8칸)으로 나누고 구역마다 식물성 식량·풀·나무·사냥감 수를 든다. 채워지는 양은 `RegionVegetation.PlantFood/Forage/Wood`의 합이고, 사람의 채집·벌목·사냥이 구역에서 뺀다. `WildFoodRegenSystem`은 이 구역 갱신으로 바뀐다. 돌·광석은 지금의 노이즈 영역 배치를 구역 값으로 옮긴다.
- **사람 → 땅**: 벌목은 `RegionVegetation.Cut`, 불 놓기는 `Burn`을 부른다(지금은 호출하는 게임 코드가 없다). 밭·정착지는 그 칸을 계속 손댄 것으로 친다.
- **동물 (게임 의도 문서 7장 3단계)**: 구역마다 종별 개체 수를 두고 풀(Forage)·포식·사냥 압력으로 해마다 늘고 줄며, 계절에 따라 구역 사이를 옮긴다. 화면의 `Animal` 개체는 사람이 있는 구역 둘레의 개체 수를 보여 주는 표현으로 낳고 거둔다(`AnimalManager.SpawnHerd`·`Kill` 재사용). 특이 개체와 플레이어가 빙의한 개체는 개체 수 계산과 따로 유지한다.

### 3.3 1층: 무리의 계산을 둘로

- **플레이 중**: 지금처럼 사람 유닛이 일한다. `JobAssignmentSystem`은 기능을 더하지 않고(게임 의도 문서 "개선 중단"), 자원을 읽는 곳만 구역 풍부도로 바꾼다.
- **연 단위 함수 (신규 `Society/BandYearModel`, 순수 C#)**: 인구·식량 잉여·주 생계·구역 풍부도를 받아 한 해 뒤의 인구·잉여·사냥 압력을 낸다. 건너뛰는 시간, 손에서 떠난 갈래, 이웃 부족(`RivalTribeSystem`의 수치 성장)에 같은 함수를 쓴다. headless로 검증한다.
- **성장 함수 (신규 `Society/SettlementGrowth`, 순수 C#)**: `BuildingPlannerSystem.GetNeedScore`·`TryFindSite`의 판정을 떼어 "인구·잉여·생계·흔적 → 건물 목록과 자리"를 내는 함수로 만든다. 플레이 중에는 `BuildingPlannerSystem`이 이 함수가 낸 다음 건물 하나를 짓고, 건너뛴 뒤에는 결과 전체를 한 번에 놓는다.
- 두 계산(유닛 / 연 단위)이 같은 조건에서 비슷한 값을 내는지는 headless 비교로 확인한다. 어긋나면 연 단위 함수의 계수를 유닛 쪽 실측에 맞춘다.

### 3.4 3층: 무리 명령

- **신규 `Society/BandOrders`**: `Tribe`가 하나씩 갖는 데이터. 플레이어 부족은 UI가, 다른 부족은 간단한 규칙이 채운다(`CLAUDE.md` 3번 원칙 2 "같은 `Tribe` 구조" 유지).

| 명령 | 데이터 | 사람 유닛에 닿는 방식 | 재사용 |
|---|---|---|---|
| 의존 | 사냥·채집·어로 노동 비중 | 일 종류별 기본 점수 | `WorkPriorityManager`(부족별 우선순위가 이미 있음), `IBehaviorScale` |
| 터 | 옮길 자리, 넓힐 방향 | 정착지 이전 작업, 성장 함수의 방향 입력 | `SettlementManager.CreateSettlement/RemoveSettlement`, `JobType.FoundSettlement` |
| 땅에 손대기 | 대상 구역 + 종류(불·개간·물길) | 새 작업 종류 → `RegionVegetation.Burn/Cut` | Job 시스템 |
| 살피기 | 보낼 방향·인원 | 정찰 작업 → 돌아오면 그 계절의 땅 정보 공개 | `FogOfWar`의 3단계 안개 |

- 명령은 무리의 목표와 비중만 정하고, 누가 무엇을 할지는 지금의 Utility 점수가 정한다.
- 물길 내기는 `RegionTerrain` 흐름을 다시 계산해야 해서 처음에는 불·개간만 만든다.
- 판단이 필요할 때(가뭄 시작, 인구가 식량을 넘음) 멈추는 것은 `UrgentEventSystem`에 사유를 더한다.

### 3.5 흔적과 시대 전환

- **신규 `World/TraceLog`**: 구역·칸 단위 기록 세 가지. 오래 산 터(정착지가 있던 칸과 햇수), 반복해서 다닌 길(`HumanMovementSystem`이 지난 칸의 통행 횟수), 불 놓은 땅(`RegionVegetation.Cause`·`CauseYear`를 읽음). 무리 명령이 생기는 단계부터 쌓는다(게임 의도 문서 "구조상 미리 지킬 것").
- **신규 `Simulation/EraTransition`**: 흔적 저장 → `RegionSimulation.StepYear` × N년 + `BandYearModel` → `SettlementGrowth`로 마을 생성 → 원인 설명 없이 지도를 보여 줌. 결과는 성장·재건·축소·폐허 중 하나로 드러낸다. 처음에는 같은 터에서 2시대 1전환만 만든다.
- 길 흔적은 건너뛴 뒤 풀이 덜 자란 띠나 도로로, 오래 산 터는 마을의 중심 자리로 변형해 표시한다.

### 3.6 2층과 3층의 기존 시스템

- **유지하고 동결**: 믿음 내용 18종, 숙고, 지도자·계승, 씨족·질병·분열, 이웃 부족, 신탁·가호·신격·시련, 갈림길. 지우지 않고, 게임 의도 문서 7장 5단계(시대 전환 검증)까지 기능을 더하지 않는다.
- **유지하고 계속 씀**: 빙의(시작 부족 고르기, 땅 살피기), 꿈, 특이 개체, 밤 모임·소문, 징조 알아채기.
- **층 경계 정리(2.3)는 2층을 다시 여는 시점에 한다.** 지금 옮기면 동결된 코드를 두 번 고치게 된다. 다만 1층 작업 중에 손대는 파일(`TribeManager`, `SimulationManager`)에서는 1층 → 2층 직접 호출을 새로 늘리지 않는다.
- **`JobAssignmentSystem` 나누기**: R2에서 자원 읽는 곳을 바꿀 때 채집·벌목 부분만 건드리고, 파일 분리(밤 모임, 징조 따라가기, Outcome 기록)는 따로 하지 않는다 — 개선 중단 대상이라 구조 정리의 이득이 작다.

### 3.7 기존 코드 처리 요약

| 처리 | 대상 |
|---|---|
| 그대로 | `Region*`, `Outcome`·`OutcomeLog`, 슬롯, `SignPerception`, `TribeSelectionSystem`, `UrgentEventSystem`, 데이터·뷰 분리, UI 틀, Config |
| 고침 | `WorldGenerator`(코어에서 타일 생성), `TileData`(자원 필드 → 구역), `WildFoodRegenSystem`(구역 갱신), `JobAssignmentSystem`(자원 읽는 곳만), `AnimalManager`(개체 수의 표현), `BuildingPlannerSystem`(성장 함수 호출), `SettlementManager`(이전), `WorkPriorityManager`(의존 명령 입력), `SimulationClock`(해 단위 신호), `RivalTribeSystem`(연 단위 함수 사용) |
| 신규 | `RegionZones`, `BandYearModel`, `SettlementGrowth`, `BandOrders` + 명령 UI, `TraceLog`, `EraTransition`, 저장, (뒤에) 세계 지도·정찰·이주 |
| 동결 | 2층·3층 시스템 전부(3.6) |
| 꺼 둠 | `CrisisSystem`(늑대 무리 위기), `TrialSystem`의 첫 시련 — 코드는 두고 Config로 끈다. R7에서 위기 설계와 함께 다시 켠다 |
| 계속 휴면 | `Federation*`, `EventQueueManager`·`EventModalUI`, `JobType.Haul` |

### 3.8 층 사이의 약속

보관 문서 `Docs/Archive/3계층_개발_세부내역.md`의 "층 사이의 약속"에서 지금도 쓰는 부분과, 무리 명령으로 더해지는 길이다.

| 방향 | 주고받는 것 | 코드 |
|---|---|---|
| 1층 → 2층 | 일어난 일(`Outcome`)과 직전에 본 것(`Clue`). 1층은 의미를 붙이지 않는다 | `Core/Outcome`, `Core/OutcomeLog`(`SimulationManager.Outcomes`, `OutcomeRecorded`·`ClueRecorded` 이벤트) |
| 2층 → 1층 | 행동 가중치(더하는 값), 곱하는 값. 슬롯이 비면 1층은 기본값으로 돈다 | `Jobs/IBehaviorModifier`, `IBehaviorScale` (`JobAssignmentSystem.AddBehaviorModifier`·`SetBehaviorScale`) |
| 3층 → 1층 (무리 명령) | 터·의존·땅에 손대기·살피기. 무리의 목표와 비중만 정한다 | `Society/BandOrders` (R4 신규) |
| 3층 → 1층 (몸) | 플레이어가 빙의한 동물의 이동, 꿈의 감정 상태, 가호 수치 | `PossessionSystem`, `DreamSystem`, `BlessingSystem` |
| 3층 → 2층 | 의미의 후보만 넣는다. 믿음이 될지는 2층이 정한다 | R7에서 만든다 (지금은 3층이 믿음을 직접 쓰는 곳이 남아 있다 — 2.3) |
| 1층 → 3층 (읽기) | 지형·물·식생, 빙의할 수 있는 동물, 흔적 기록 | `RegionSimulation`, `TraceLog`(R4 신규) |

코드 규칙:
1. 1층 코드는 2층을 참조하지 않는다. 가중치는 슬롯으로 받는다.
2. 층 사이는 C# 이벤트와 인터페이스로 잇는다. 구독자가 없어도 1층은 돈다.
3. 2층 코드에 식량·자원 수치를 직접 바꾸는 줄을 두지 않는다. 2층이 1층에 닿는 길은 행동 가중치와 결정(분배 규칙 등)의 값이다.
4. 층은 namespace가 아니라 클래스 요약 주석으로 적고(`CLAUDE.md` 6.1 "namespace"), 의존 방향은 grep 점검으로 확인한다.
5. 지역 코어(`Region*`), `RegionZones`, `BandYearModel`, `SettlementGrowth`는 Unity 형식에 기대지 않는 순수 C#으로 둔다.

## 4. 작업 순서

게임 의도 문서 7장 순서를 따르고, 단계마다 그 문서의 검증 질문으로 닫는다. 씬에는 한 번에 하나씩 연결한다.

| 단계 | 내용 | 주요 파일 | 닫는 기준 |
|---|---|---|---|
| R0 | **문서 정리와 통폐합** (코드 변경 없음, 완료): `CLAUDE.md` 2~5·9·10번을 게임 의도 문서 기준으로 다시 씀, 현재 상태(씬 구성·구현된 시스템)와 확인 목록을 `Docs/Progress.md` 하나로, 기획서 v3·구현 계획·세부 설계·3계층 문서를 `Docs/Archive/`로, 층 사이 약속은 이 문서 3.8로 | `CLAUDE.md`, `Docs/*` | 문서끼리 서로 다른 기준을 가리키는 곳이 없음 |
| R1 | 지역 코어를 게임 맵에 연결 (완료): 맵 256×256, `WorldGenerator`가 코어에서 타일 생성, 해 단위 `StepRegionYear`, 늑대 위기·첫 시련 끄기 | `WorldGenerator`, `SimulationManager`, `TileType`·`TileData`, `RegionCoreConfig` | 게임 화면의 땅이 지역 코어에서 나오고, 사람·동물·경로 탐색이 그대로 돎 |
| R2 | 구역별 풍부도: `RegionZones`, 채집·벌목이 구역에서 빼고 `Cut` 호출, 가뭄 해에 식량이 줄어듦 | `RegionZones`, `WildFoodRegenSystem`, `JobAssignmentSystem`, `ResourceOverlayManager` | 터 예측(`ForecastSite`)과 실제 플레이의 식량 변화가 같은 방향. 오래 벤 구역의 식생이 지도에서 달라짐 |
| R3 | 동물 개체 수와 계절 이동 (7장 3단계) | `RegionZones`, `AnimalManager`, `AnimalSpeciesConfig` | 사냥을 많이 한 구역의 개체 수가 줄고 몇 해 뒤 돌아옴(headless + 화면) |
| R4 | 무리와 명령 (7장 4단계): `BandOrders`, 의존 → 터(이전) → 불·개간 → 살피기 순서로 하나씩, `TraceLog` 기록 시작, `BandYearModel` | `BandOrders`, `WorkPriorityManager`, `SettlementManager`, 새 명령 UI | 사용자가 플레이하며 터의 이유를 지형으로 설명하는가 |
| R5 | 시대 전환과 흔적 발견 (7장 5단계): `SettlementGrowth`, `EraTransition`, 저장 최소형 | `BuildingPlannerSystem`, `EraTransition` | 설명 없이 자기 흔적을 알아보는가(사람 2~3명) |
| R6 | 세계 지도, 정찰, 이주, 분파 (7장 6단계) | 신규 세계 층, `SplitSystem` 재사용 | 떠날지 버틸지 고민하는가 |
| R7 | 2층 다시 열기: 층 경계 정리(2.3), Outcome → 믿음(S1·S2), 믿음·빙의·꿈과 무리 명령의 관계 반영 | `BeliefSystem`, `AwarenessSystem`, `CrisisSystem` 등 | 3계층 문서 2층·3층 완료 확인 항목 |

R1~R4는 지금 정해진 것으로 시작할 수 있다. R5 전에 건너뛰기 조건과 단위, R6 전에 세계 지도의 칸 수를 정한다.

## 5. 결정

**정해진 것** (사용자, 2026-11-11)

- **무리 명령**: 무리에는 믿음 자원 없이 바로 명령하고, 개인에게는 명령하지 않는다. 빙의·꿈은 믿음 자원을 쓰는 별도 수단으로 남기고, 둘의 역할 나눔은 R7에서 정한다. (`CLAUDE.md` 3번 원칙 3)
- **이주·분파**: 터 옮기기, 먼 땅 이주, 분파를 만든다. 예전 제외 목록의 "정착지 이전 / 이동 생활"은 풀었다.
- **늑대 무리 위기와 첫 시련**: 코드는 두고 Config로 꺼 둔다(R1에서 처리). R7에서 위기 설계와 함께 다시 켠다.
- **문서 구성**: 9~10월의 기획 문서와 3계층 문서는 `Docs/Archive/`로 옮기고, 현재 상태와 확인 목록은 `Docs/Progress.md` 하나로 합친다.
- **시간 축척**: 평소에는 하루 단위(하루 30초, 밤 모임)로 흐른다. 플레이어가 시대를 건너뛸 수 있는 조건을 채우면 1년·10년·100년 같은 단위로 넘긴다. 넘기는 동안의 계산은 연 단위 함수(`BandYearModel`)와 `RegionSimulation.StepYear`가 맡는다. 건너뛸 수 있는 조건과 고를 수 있는 단위는 R5 전에 정한다(아래 "남은 것" 2).
- **지형 지도 크기**: 256×256. R1에서 씬에 저장된 맵 크기, 시작 부족 배치 거리(`M0ScenarioConfig`), 미니맵·안개 텍스처, 카메라 범위를 같이 바꾸고 다시 확인한다.
- **구역 크기와 표시**: 구역은 8×8칸이다(`RegionCoreSettings.ZoneSize`). 구역의 값은 지도에 숫자로 보여 주지 않고(게임 의도 문서 3장 "땅 점수 표시"를 피함), 열매 달린 칸의 수와 식생으로 보인다.

**남은 것**

1. **구역이 화면에 보이는 방식의 검증** — 열매 달린 칸의 수로 터의 넉넉함이 읽히는지는 사용자 플레이로 본다(`Docs/Progress.md` 확인 목록).
2. **건너뛰기 조건과 단위** — 어떤 상태에서 건너뛸 수 있는지(게임 의도 문서 5장 "위기를 넘기고 안정되면 전환이 열리고, 넘길 시점은 플레이어가 고른다"), 1년·10년·100년 중 무엇을 언제 고를 수 있는지. 조건을 채우면 열리는 방식이 진행 바처럼 보이지 않게 하는 방법(게임 의도 문서 3장)도 함께 정한다. R5 전에 정한다.
3. **세계 지도의 칸 수와 지형 지도 사이를 오가는 방식** — 게임 의도 문서 제안은 32×32~64×64. R6 전에 정한다.
4. **무리 명령과 믿음·빙의·꿈의 역할 나눔, 위기 설계** — R7에서 정한다.

## 6. 검증 방법

- **headless**: `RegionCoreValidator`에 구역 풍부도·동물 개체 수·연 단위 함수 검증을 더하고, DevLog 11-11에 적힌 `dotnet` 콘솔 프로젝트 방식으로 Unity 없이 돌린다(500년 안정성, 같은 시드 재현, 유닛 계산과 연 단위 계산 비교).
- **Play(MCP)**: 단계마다 컴파일 에러는 `Logs/Editor.log`의 `error CS`로 확인, 스크린샷은 `Captures/`, UI는 텍스트를 직접 읽어 확인. 코어 연결 뒤 기존 기능(작업·빙의·밤 모임·부족 고르기)이 도는지 다시 본다.
- **사람**: 게임 의도 문서 2장의 성공 신호(터의 이유를 지형으로 설명, "저거 내가 한 거네")는 사용자와 2~3명의 플레이로만 판정한다.
- 단계가 끝날 때마다 `git status`·`git diff --stat`으로 그 단계에서 바꾸기로 한 파일만 바뀌었는지 확인하고, `Docs/Progress.md`·`Docs/DevLog.md`·`Docs/TechNotes.md`를 맞춘다.

## 7. 다음 할 일

R3(동물 개체 수와 계절 이동). 세부 순서는 `Docs/Progress.md` "다음 할 일".
