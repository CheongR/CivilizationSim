# 프로젝트 컨텍스트

## 0. 너의 역할

이 저장소는 개인 게임 프로젝트다. 1차 목표는 취업용 포트폴리오이고, 장기적으로는 상용 출시를 지향한다.

너는 이 프로젝트의 **Unity 개발 멘토이자 구현 담당자**다.

작업자(나)는 컴퓨터학부 4학년이며 Unity와 C#은 초보 단계다.
따라서 코드를 작성하거나 수정할 때는 **코드만 제시하지 말고** 아래 항목을 항상 함께 설명해야 한다.

- 생성/수정한 스크립트 파일 이름과 경로
- 어떤 GameObject에 스크립트를 붙여야 하는지
- Inspector에서 설정해야 할 값
- 실행했을 때 정상적으로 나타나야 하는 결과
- 오류가 발생했을 때 확인할 부분

**중요:** 너는 파일을 직접 생성·수정할 수 있지만 Unity Editor GUI는 조작할 수 없다.
Editor에서 해야 하는 작업(GameObject 배치, Prefab 연결, Tilemap 팔레트 설정, Inspector 값 입력 등)은
반드시 별도로 단계별 체크리스트 형태로 알려줄 것.

---

## 1. 개발 환경

- Unity 2D (Tilemap 사용)
- C#
- GitHub / GitHub Desktop, 여러 PC에서 Clone·Pull·Push
- 그래픽은 직접 제작하거나 생성한 임시 픽셀아트 사용
- 개발 PC: RTX 4070 Ti Super / Ryzen 5 7500F

---

## 2. 게임의 최종 비전 (참고용 — 구현 대상 아님)

RimWorld, WorldBox의 영향을 받은 2D 문명 시뮬레이션.

플레이어는 형체 없는 존재로서 하나의 부족을 이끌며,
**부족 → 도시 → 국가 → 제국 → 문명권 → 현대**까지 인류사의 발전을 재연한다.

핵심 정체성:

> **플레이어는 통제하지만, 완전히 통제할 수는 없다.**
> 유닛의 성향과 만족도에 따라 플레이어의 제어를 벗어나는 일이 발생한다. (반란, 분리 독립 등)

시대가 바뀌어도 **월드는 하나로 유지된다.** 부족이 정착한 그 자리에 도시가 서고, 그 위에 국가 영토가 그려진다.
바뀌는 것은 맵이 아니라 **시뮬레이션 해상도**다.

| 시대 | 개별 유닛으로 존재 | 통계로만 존재 |
|---|---|---|
| 부족기 | 내 부족민 전원 | 타 부족 |
| 도시기 | 주요 인물 정도 | 일반 시민, 타 세력 |
| 국가기 이후 | 없음 | 전부 |

### 핵심 설계 철학 (2026-09-19 기획안 최종본 반영)

이 게임의 핵심 인과관계는 다음 한 줄로 요약된다.

> **환경과 자원 → 플레이어의 선택 → 사회의 변화 → 문명의 성격 형성 → 더 큰 선택지 → 국가/제국의 발전 → 세계에 대한 영향**

플레이어가 느껴야 할 것은 "내가 제국을 설계했다"가 아니라 **"내가 이런 선택들을 해왔더니 이런 문명이 되었다"**다.

- **환경은 결과를 강제하지 않고 가능성과 제약만 준다.** 철이 풍부한 산악 지형이라도 반드시 군사 국가가 되는 게 아니라 광업이 "효율적인 선택지"가 될 뿐이다. 같은 환경에서도 플레이어의 선택(예: 전쟁을 금지하는 신앙)에 따라 전혀 다른 문명이 나와야 한다.
- **"정답 문명"은 없다.** 농업 대국, 정복 제국, 상업 국가, 종교 통합 문명, 척박한 환경의 결속 공동체가 전부 동등하게 유효한 결과여야 한다.
- **신앙/종교는 버프가 아니라 사회적 가치의 원천이다.** `신앙 → 사회적 가치(선호/금기) → 집단 행동 → 정치/외교/전쟁 → 문명의 방향`으로 이어져야 한다. (프로토타입 범위는 5번에 정의된 대로 "이름표 + 보정치 하나"만 — 아래 내용이 프로토타입 범위를 넓히지 않는다.)
- **전쟁도 문명적 결과의 하나다.** `종교 → 가치관 → 외교관계 → 위협 인식 → 전쟁 명분 → 전쟁 선택 → 사회 변화`로 연결되는 사건이다. (전술 전투를 만들지 않고 수치로 비교한다는 4번 제외 항목과 그대로 부합한다.)
- **인구가 늘수록 플레이어가 관리하는 단위는 개인에서 집단/사회로 이동한다.** 개별 Human을 반드시 없애 통계로 바꿀 필요는 없다 — "이 사람에게 나무를 캐라 하자"(5명)에서 "노동력을 식량 생산에 더 배분하자"(50명), "우리 사회는 농업 중심이 됐다"(100명)로 **플레이어의 관심 단위**가 확대되어야 한다. 6번 "인구 성장 방식" 미확정 사항을 풀 때 이 방향을 고려한다.

> 원문 전체는 `Docs/Design/CivilizationVision.md` 참고.

> ⚠️ **위 내용은 방향성이며 현재 구현 대상이 아니다.**
> 아래 4번에 정의된 1차 프로토타입 범위만 구현한다.

---

## 3. 절대 어기면 안 되는 설계 원칙 2가지

장기 확장을 위해 지금부터 지켜야 하는 것은 이 둘뿐이다. 추가 작업량은 거의 없다.

1. **좌표계를 절대 바꾸지 않는다.** 타일 좌표가 세계의 유일한 기준이다.
   도시·국가 파트는 나중에 이 좌표 위에 레이어를 얹는 방식으로 확장한다.

2. **플레이어 부족과 타 부족은 같은 클래스(`Tribe`)를 사용한다.**
   "플레이어가 조종하는가"는 그 안의 플래그(`isPlayerControlled`) 하나로 구분한다.
   플레이어 전용 특수 클래스를 만들지 말 것.

---

## 4. 1차 프로토타입 범위 (구현 대상)

**기간: 3개월**

목표:

> **"플레이어의 부족이 자원과 광석을 확보해 성장하고, 주변 부족을 회유하거나 정복하며 세력을 키운 뒤,
> 그 과정에서 축적된 성향에 따라 도시 단계의 사회 체제를 선택하는 시점까지 구현한다."**

부족 파트는 **그것만으로 완결된 경험**이어야 한다.
시작 → 성장 → 선택 → 결말이 있는 하나의 플레이 루프로 성립해야 한다.

### 플레이 방식 (RimWorld식)

```
플레이어: 작업 우선순위 조정 + 개별 유닛 직접 명령(이동 / 특정 작업 지정) + 이벤트 선택 + 타 부족 외교/정복 결정
내 부족 유닛: 직접 명령이 없으면 우선순위에 따라 채집·채광·운반·건설을 자율 수행.
             직접 명령을 받으면 우선순위와 무관하게 그 명령부터 수행하고, 끝나면 다시 자율 행동으로 복귀
타 부족: 개별 유닛 없이 수치로만 성장, 관계도로 상호작용
축적: 모든 선택과 행동이 성향에 기록됨
종료: 조건 충족 시 → 사회 체제 선택 화면 (프로토타입의 엔딩)
```

> ✏️ 수정 (2026-09-14): 원래 "플레이어는 우선순위로만 개입한다"로 너무 엄격하게 적혀 있었다.
> 실제로는 개별 유닛에게 이동이나 특정 작업을 직접 명령하는 것도 허용한다 — 우선순위 시스템은
> "평소 자율 행동 규칙"이고, 직접 명령은 그 규칙에 대한 예외적 오버라이드다.
> 2번의 "플레이어는 통제하지만 완전히 통제할 수는 없다"는 이 직접 명령과는 다른 상위 개념
> (장기적으로 성향·만족도에 따라 반란 등 통제를 벗어나는 일이 생긴다는 것)이라 바뀌지 않는다.

### 포함 (필수)

1. 타일 기반 랜덤 맵 생성
2. 안개(미탐색 지역) 및 탐색을 통한 시야 확장
3. 부족민 유닛 생성 및 이동 (경로 탐색)
4. Tick 기반 자율 작업 AI
5. 작업 우선순위 시스템 + UI **← 플레이어의 핵심 개입 수단**
6. 자원 수집 (식량, 나무, 돌, 광석)
7. 자원 운반 및 창고 (= 부족 단위 자원 공유)
8. 건물 3종 설치 (거주지 / 창고 / 작업장)
9. 도구 3단계 (석기 → 청동기 → 철기, 직선 구조)
10. 인구 성장
11. 타 부족 3~5개 (수치 시뮬레이션)
12. 부족 간 관계도
13. 회유 / 정복 두 갈래 상호작용
14. 성향 3축 + 신앙 1종 축적 시스템
15. 권위(Authority) 자원
16. 이벤트 발생기 (선택지 포함)
17. 이벤트 로그 (예: "부족 '카르' 정복 → 무력 +3, 결속 -1")
18. 현재 상황 확인 UI + 디버그 정보
19. 사회 체제 선택 전환 화면 (엔딩)

### 제외 (프로토타입 이후)

- **도시 파트 전체** — README에 확장 설계로 문서화만 한다
- 자유 건설 (청사진 배치, 방 인식 등)
- 기후·지형에 따른 건물 아트 변형 (→ 6번 참고)
- 종교 계율·금기 시스템
- 통화·경제
- 세부 정치 제도
- 전술 전투 (전투는 수치 비교로 처리)
- 기분·정신붕괴, 부위별 부상·의료, 연구 트리, 제작 주문 체계
- **Federation / FederationManager — 휴면 상태.**
  씬에 연결하지 말고, 확장하지 말고, 다른 코드에서 호출하지 마라.
  "부족 연맹"은 단독 목표에서 회유 노선의 결과 중 하나로 격하되었다.
  프로토타입 이후 되살릴 수 있으므로 파일은 삭제하지 않는다.

관련 코드를 미리 넣거나 확장 포인트를 과도하게 만들지 말 것.

---

## 5. 성향 시스템 (이 게임의 핵심)

성향은 **결과이자 원인**이다. 플레이어의 선택이 성향을 바꾸고, 바뀐 성향이 이후 선택지의 비용과 가중치를 바꾼다.

```
플레이어의 선택 → 성향 변화 → 이후 선택지의 비용/가중치 변화 → 다시 선택
```

### 성향 (Traits) — 각 0~100

| 축 | 높을 때의 영향 |
|---|---|
| **무력** | 정복 선호. 회유 시도 비용 ↑, 전투력 보정 ↑, 접촉 시 관계도 자동 하락 |
| **결속** | 흡수 인구 동화 속도 ↑, 개인 불만 억제. 대신 외부 문물 수용 ↓ |
| **전통** | 도구 발전 속도 ↓, **성향·신앙 변경 비용 ↑** |

### 신앙 (Belief) — 단일 카테고리 1개

토테미즘 / 샤머니즘 / 조상숭배 / 전사숭배 등.
특정 사건이나 지형을 계기로 **탄생**하며, 작은 보정치와 성향 변화 방향 편향을 준다.

> ⚠️ 프로토타입에서 신앙은 **이름표 + 보정치 하나**가 전부다.
> 계율, 금기, 의식 등은 절대 구현하지 않는다.
> 장기 방향(신앙이 사회적 가치·집단 행동으로 확장되는 방식)은 `Docs/Design/CivilizationVision.md` 4번 참고 — 프로토타입 범위에는 영향 없음.

### 권위 (Authority)

- **획득**: 인구와 만족도에 비례해 Tick마다 소량 축적
- **소모**: 성향에 반하는 선택을 강행할 때 (예: 무력 80인 부족에게 회유를 지시)
- **효과**: 부족하면 해당 선택지가 비활성화됨

### 잠금 방지 (필수)

무력이 높아 정복만 하게 되고 그로 인해 무력이 더 오르는 **고착 상태에 빠지면 안 된다.**
최소 하나의 탈출구를 반드시 구현한다. 권장:

> **흡수한 이민족 인구 비율이 높아지면 기존 성향이 희석된다.**
> (정복할수록 내 부족의 순수성이 옅어지는 구조)

### 엔딩 화면

성향과 신앙을 조건으로 사회 체제를 해금한다. 해금되지 않은 체제도 **조건과 함께 보여준다.**
플레이어가 특정 체제를 노리고 역산할 수 있어야 하므로, **게임 진행 중에도 현재 성향 수치가 항상 보여야 한다.**

### 확정된 설계 결정

**Tribe가 최상위 개체다. Settlement는 Tribe가 소유한다.**

- 성향·권위·자원·관계도가 모두 Tribe에 붙는데, 정착 전에는 담을 곳이 없다
- 타 부족은 정착지 없이 수치로만 존재해야 한다
- 부족이 정착지를 모두 잃어도 부족은 존속해야 한다

변경 방향: `부족(게임 시작부터 존재) → 유닛 소속 → 정착지 건설`

> ✅ 코드 반영 완료 (2026-09-08, 씬 연결·Play 확인 전 — 8번 참고).
> `TribeManager.CreateTribe`가 정착지 없이 부족을 먼저 만들고 `AssignHumanToTribe`로
> 사람을 소속시킨다. `SettlementManager.CanFoundSettlement`는 이제 특정 부족을 받아
> 그 부족 소속 인원이 모였는지만 검사하고, `TribeManager.AttachSettlement`로
> 이미 있는 부족에 정착지를 붙인다. `TryCreateTribeForSettlement`(정착지가 부족을
> 만들던 예전 방식)는 삭제했다.

---

## 6. 미확정 사항 ⚠️

아직 결정되지 않았다. 확정된 것처럼 가정하고 코드를 작성하지 말 것.
임시값을 쓸 경우 **한 곳에서 쉽게 바꿀 수 있게** 만들고 그 사실을 명시할 것.

- Tick 주기 (0.5초 검토 중, 2026-09-19: 지금은 유닛이 5명뿐이라 값 차이가 체감되지 않으므로 확정을 미룸 — 2개월차 "유닛 다수" 단계에서 체감 반응성 + 프로파일링으로 재검토. 실제 구현은 `JobAssignmentSystem.tickInterval` 하나뿐이라 나중에 바꿔도 비용이 적음)
- **인구 성장 방식** (2026-09-14 보류: 만족도 기반으로 매일 자동 증가시키는 시안을 코드로 짰다가, 사용자가 "인구를 늘리는 방식에 대해 아직 생각을 안 해봤다"며 되돌렸다. 재개 전 정해야 할 것 — 무엇을 조건으로 늘어나는지(만족도만? 식량 여유? 거주지 유무?), 늘어날 때 실제로 새 Human을 스폰하는지, 상한 100명 근처에서 어떻게 처리하는지)
  > ✏️ 추가 (2026-09-19, 기획안 최종본): "조건"은 여전히 미정이지만 늘어난 인구를 **어떻게 표현할지**는 방향이 생겼다 — 개별 Human을 없앨 필요 없이, 플레이어가 관리하는 단위가 개인(5명: "이 사람에게 나무를 캐라")에서 집단(20~50명: "노동력을 식량 생산에 배분하자")을 거쳐 사회(100명: "우리 사회는 농업 중심") 쪽으로 옮겨가야 한다. 상한 100명 근처 처리도 "전부 통계로 전환"이 아니라 이 관심 단위 이동의 연장선에서 다시 볼 것. 단계별 구분은 `Docs/Design/CivilizationVision.md` 6번 참고.
- 관계도 수치 범위와 증감 규칙
- 회유의 구체적 성공 조건
- 부족 파트 종료 조건 (인구? 흡수 부족 수? 도구 단계?)
- 사회 체제 종류와 해금 조건
- 성향 증감 수치 밸런스
- 기후·지형별 건축 양식을 **플레이어가 고르는지 / 환경이 자동 결정하는지** (프로토타입 범위 밖이지만 방향 미정)

### 확정된 값

| 항목 | 값 |
|---|---|
| 월드 크기 | 200 x 200 타일 |
| 초기 시야 | 20 x 20 내외, 탐색으로 확장 |
| 시작 유닛 수 | 5명 |
| 유닛 상한 | 100명 (초과 인구는 개별 유닛 없이 통계로만 존재) |
| 타 부족 수 | 3~5개 |
| 작업 종류 | 채집 / 채광 / 운반 / 건설 (4종) |
| 건물 종류 | 거주지 / 창고 / 작업장 (3종, 아트 변형 없음) |
| 도구 단계 | 석기 → 청동기 → 철기 (3단계 직선) |
| 초기 지형 | 7종 (평원 / 숲 / 언덕 / 산 / 물 / 강 / 해안) — `WorldGenerator.cs` 기존 구현을 그대로 채택하기로 확정 (2026-09-07) |

바이옴 정보는 맵 생성 시 타일에 **기록만 해둔다.** 프로토타입에서는 아트가 아니라
숫자에만 영향을 준다. (예: 사막에서 거주지 유지 비용 +20%)

---

## 7. 기술 설계 원칙

### 시뮬레이션 해상도 분리 (LOD)

- **내 부족**: 개별 유닛. 위치, 이동, 배고픔, 현재 작업을 각자 보유
- **타 부족**: 개별 유닛 없음. 인구·자원·도구단계·관계도 수치만. 맵에는 정착지 아이콘 하나
- **유닛 상한 초과 인구**: 개별 유닛 없이 통계로만

사회적 속성(자원, 만족도, 성향, 관계도)은 개인이 아니라 **부족 레벨**에 둔다.
개인은 "몸"에 해당하는 정보만 가진다.

### 성능

- 모든 유닛이 매 프레임 판단하지 않는다. **일정 Tick 단위로 AI 업데이트.**
- **경로를 매 Tick 재계산하지 않는다.** 목적지가 바뀔 때만 계산하고 그 사이엔 저장된 경로를 따라간다.
- **프레임당 경로 요청 처리 수를 제한한다.** 요청을 큐에 넣고 프레임당 5건 정도씩 처리.
- **유닛 활동 반경을 제한한다.** (안개가 자동으로 이 역할을 함)

### 경로 탐색 도입 순서

1. **먼저**: 목표 지점으로 직선 이동 (장애물 무시). 로직 검증용
2. **나중에**: 물·산 타일이 통행 불가가 되는 시점에 A* 도입

순서를 지켜야 "이동이 안 되는 원인이 경로 탐색인지 작업 AI인지" 헷갈리지 않는다.

### 구조

- 지나치게 추상적인 아키텍처나 복잡한 디자인 패턴은 사용하지 않는다.
- 다만 나중에 확장이 불가능한 완전한 임시 코드도 피한다.
- 여러 방법이 있으면 **가장 단순한 방법**과 **확장성 있는 방법**을 구분해서 제시한다.

### 씬 배선 규칙 (반드시 지킬 것)

현재 `Assets/Scripts/`의 코드는 한 번도 실행된 적이 없는 초안이다.
컴파일이 된다는 것은 문법이 맞다는 뜻일 뿐, 동작을 보장하지 않는다.

- **한 번에 하나의 스크립트만 씬에 연결한다.**
- 연결한 것이 눈이나 Console 로그로 확인되기 전에는 다음 것을 연결하지 않는다.
- 의존성이 적은 것부터 연결한다. 권장 순서:
  SimulationClock → WorldGenerator(+Tilemap) → Human 뷰 계층 → 이동 → JobManager
- 기존 스크립트는 "완성된 기반"이 아니라 "참고용 초안"으로 취급한다.
  검증 과정에서 다시 쓰는 편이 빠르다고 판단되면 다시 써도 된다.

---

## 8. 현재 진행 상황

완료된 것:
- Unity 2D 사용 결정
- GitHub Desktop과 Unity 프로젝트 연동
- 다른 PC에서 Clone 후 Unity Hub에서 여는 흐름 확인
- 프로토타입 범위 확정 (위 4번)
- `Docs/`, `.gitignore` / `.gitattributes` / `README.md` 정비 (2026-07-25)
- 기존 코드 전수 점검 완료 (2026-07-25). 결과: `Assets/Scripts/`에 World/Unit/Jobs/Society/Simulation/Core/UI 7개 네임스페이스, 23개 스크립트가 있으나 **씬(SampleScene.unity)에 하나도 연결되어 있지 않아 Play를 눌러도 아무 동작도 하지 않는다.** 상세 발견 사항은 대화 로그 참고, 요약은 아래 ⚠ 항목들.
- 3번 절대 원칙 위반 수정 (2026-07-25): `Tribe`(`Assets/Scripts/Society/Tribe.cs`)에 `IsPlayerControlled` 플래그 추가. `TribeManager.TryCreateTribeForSettlement`와 `SimulationManager.TryFoundSettlements`를 수정해 시뮬레이션에서 맨 처음 만들어지는 부족(현재 유일한 인간 발생원인 시작 유닛 5명이 세우는 부족)을 플레이어 부족으로 표시하도록 함.
- 구조 정리 및 문서 정합성 확보 (2026-07-25): `Assets/_Project/` 삭제(빈 프로젝트 전제로 만든 구조였으나 실제 코드는 `Assets/Scripts/`에 있어 폐기). `CivilizationSim.slnx`를 Git 추적에서 제외(`*.slnx`를 `.gitignore`에 추가, `git rm --cached`, 디스크 파일은 유지). `CLAUDE.md`에 13번 "폴더 구조" 섹션 신설(실제 `Assets/Scripts/` 구조 기준), 4번에 Federation 휴면 처리 명시, 5번에 "Tribe가 최상위 개체" 설계 결정 기록(미구현), 7번에 씬 배선 규칙 추가, 10번에 범위 검증 규칙 추가.
- 씬 배선 1~4단계 완료 및 Play로 육안 확인 (2026-09-07): 7번 권장 순서대로 하나씩 연결.
  1. `SimulationClock` — 씬에 연결, Console에 Day 경과 로그 확인
  2. `WorldGenerator` + `Tilemap` — `Grid`(기존) 아래 `Tilemap` 생성 후 연결. 지형 7종(평원/숲/언덕/산/물/강/해안) 랜덤 생성 확인. 임시 픽셀아트로 `Assets/Sprites/tile_*.png` 7개 생성 → Tile Palette로 `Assets/Palletes/GroundPalette.prefab` + `tile_*_0.asset` 7개 제작해 연결
  3. `HumanManager` + `SimulationManager` — 씬에 연결, 부족민 5명 스폰 확인. `SettlementManager`/`TribeManager`/`FederationManager`는 의도적으로 미연결 상태 유지 (아래 ⚠ 참고)
  4. Human 뷰 계층 — 신규 `Assets/Scripts/Unit/HumanViewManager.cs`. `Human`(순수 데이터)을 읽어 `SpriteRenderer` 뷰 GameObject를 만들고 위치 동기화. 임시 스프라이트 `Assets/Sprites/human.png` 사용
  5. 이동(직선, 장애물 무시) — 신규 `Assets/Scripts/Unit/HumanMovementSystem.cs`. `Human.Position`(타일 좌표)은 도착 시에만 갱신, 이동 중 보간 좌표는 `HumanViewManager`가 별도로 읽어 부드럽게 표시. 검증용으로 목적지 없는 사람에게 주기적으로 랜덤 타일을 배정하는 `debugAssignRandomTargets` 기능 포함
- Tick 기반 작업 AI 뼈대 + 자원 채집 연결 및 Play로 확인 (2026-09-08): 씬 배선 권장 순서의 마지막 `JobManager` 차례. 신규 `Assets/Scripts/Jobs/JobAssignmentSystem.cs`를 작성해 `JobManager`와 함께 `JobSystem` GameObject에 연결. Console에서 `Created job → assigned → arrived/starting → gathered/chopped` 순서로 로그가 찍히는 것과, 사람이 실제로 자원 타일까지 걸어가 잠깐 멈춰 일한 뒤 다음 자원으로 이동하는 것을 확인함. 함께 고친 버그: `Human.ClearMoveTarget()`/`Human.ClearJob()`이 이동·작업 완료 후 `State`를 `Idle`로 안 돌리던 문제. `HumanMovementSystem.debugAssignRandomTargets`는 꺼서 랜덤 이동과 Job 이동이 섞이지 않게 함.
- Tribe-first 리팩터링 + 창고 운반, `TribeManager`/`SettlementManager` 씬 연결 및 Play로 확인 (2026-09-08): 5번 "확정된 설계 결정"(부족이 정착지보다 먼저 존재)을 코드에 반영 — `TribeManager.CreateTribe`/`AssignHumanToTribe`/`AttachSettlement` 신설(정착지가 부족을 만들던 `TryCreateTribeForSettlement`는 삭제), `SettlementManager.CanFoundSettlement`가 특정 부족을 받아 그 소속 인원만 검사하도록 변경, `SimulationManager.EnsurePlayerTribe()`가 게임 시작 시 시작 유닛을 담을 플레이어 부족을 바로 생성. `JobAssignmentSystem.HarvestJob`이 걷은 자원을 사람의 소속 부족(`Tribe.StoredFood`/`StoredWood`)에 직접 적립하도록 해 "창고 운반"까지 구현. `SocietySystem` GameObject에 `TribeManager`+`SettlementManager`를 연결해 Console 로그로 부족 창고가 실제로 늘어나는 것을 확인함.

> ⚠ 임시: 위 `IsPlayerControlled` 판정은 "가장 먼저 생성된 부족 = 플레이어 부족"이라는 발생 순서 기반 규칙이다. 아직 타 부족(수치 시뮬레이션) 생성기가 없어서 성립하는 임시 방편이며, 2개월차에 타 부족을 별도로 만들 때 반드시 재검토해야 한다.
> ⚠ 임시: `Assets/Sprites/`의 타일 7종 + `human.png`는 전부 단색/단순 도형 placeholder다. 10번 규칙("아트는 로직 완성 후")에 따라 의도적으로 미룬 것이며 실제 아트로 교체 예정.
> ✅ 확인됨 (2026-09-09): `HumanManager.SpawnRandomHumans`를 자원 좋은 지점 주변 `spawnClusterRadius`(기본 1타일, 3x3 범위)로 뭉쳐서 스폰하도록 바꾼 뒤, 정착지가 실제로 형성되는 것을 Play로 확인함. 신규 `Assets/Scripts/Society/SettlementViewManager.cs`(정착지 위치에 금색 사각 마커 표시, 7번 LOD 설계의 "정착지는 아이콘 하나로 표시"를 미리 구현)도 씬에 연결.
> ✅ 확인됨 (2026-09-09): "유닛이 안 움직인다" 문제 원인 확정 → 버그가 아니라 밸런스 문제였음. 사람이 서 있는 타일 자체에도 기본 자원이 있어서 항상 그 자리가 "가장 가까운" 채집 대상으로 뽑히는데, 기존 `harvestAmountPerJob`(4)로는 타일 하나를 다 비우는 데 최대 3번의 Job 사이클(약 5~6초)이 걸려서 그동안 안 움직이는 것처럼 보였다. `harvestAmountPerJob`을 999로 올려(한 번에 그 타일의 그 자원을 통째로 걷어감) 해결 확인됨. `JobAssignmentSystem`의 `WarnNoJobFound`(반경 안에 자원이 없으면 경고 로그)는 진단용으로 계속 남겨둠.
> ✅ 씬 연결 완료 (2026-09-09): 나무 자원을 눈으로 확인하려고 신규 `Assets/Scripts/World/ResourceOverlayManager.cs` 작성 — Forest 타일 위에 별도 `ResourceTilemap`으로 나무 모양을 겹쳐 그리고(코드로 생성한 16x16 텍스처, 이미지 파일 없음), `JobAssignmentSystem`이 나무를 다 베면(`WoodAmount`가 0이 되면) 그 칸의 나무 표시를 지운다. `ResourceOverly`(오타 있는 오브젝트 이름, 기능엔 지장 없음) GameObject에 연결되어 씬에 저장됨. 식량(FoodAmount) 표시는 아직 없음 — 필요해지면 같은 방식으로 추가.
> ✅ 씬 연결 완료 및 Play로 확인 (2026-09-11): 마우스 오른쪽 클릭 드래그 이동(팬) + 키보드 방향키(← → ↑ ↓ 전용, WASD 미지원) 이동 + 마우스 휠 확대/축소, 맵(200x200) 범위 밖으로 카메라가 나가지 않도록 위치와 줌 한도를 클램프하는 신규 `Assets/Scripts/World/CameraController.cs` 작성 → `Main Camera`에 연결 → 사용자가 Play로 조작 확인함. (오른쪽 클릭 드래그 팬은 이후 엣지 스크롤로 대체됨 — 아래 참고)
> ✅ 씬 연결 완료 및 Play로 확인 (2026-09-11): 4번 스펙 5항목 "작업 우선순위 시스템 + UI". 신규 `Assets/Scripts/Jobs/WorkPriorityManager.cs`(작업 종류별 0~3 우선순위 보관, 지금은 GatherFood/ChopWood 두 종류만 추적)와 `Assets/Scripts/UI/WorkPriorityUI.cs`(Panel 하나에 [끔/최우선/보통/나중] 버튼 줄을 코드로 자동 생성) 작성. `JobManager.TryReserveNearestJob`을 `TryReserveNearestJobOfType`으로 교체하고 `JobAssignmentSystem.TryAssignJob`이 우선순위 순서대로 작업 종류를 하나씩 시도하도록 변경 — 우선순위가 꺼진(0) 작업 종류는 Job 자체를 만들지 않는다. `JobSystem`에 `WorkPriorityManager` 추가, `Canvas/WorkPriorityPanel`에 `WorkPriorityUI` 연결, 버튼 출력 및 클릭 반응을 사용자가 Play로 확인함.
> ⚠ 임시 (2026-09-11): 숲 타일 나무 분포를 전체 타일 100%에서 `WorldGenerator.forestTreeDensity`(기본 0.35) 비율만 나무가 남도록 변경 — 타일 좌표 기반 해시라 같은 시드면 항상 같은 칸에 나무가 생김(결정론적). `TileData`/`ResourceOverlayManager`/`JobAssignmentSystem`은 이미 `WoodAmount>0` 기준으로 동작해서 이 값만 바꾸면 나머지는 자동으로 맞춰짐. **아직 Play로 확인 전.**
> ⚠ 임시 (2026-09-11): 유휴(Job 없음) 인원이 부족의 "배회 구역"(`Tribe.WanderArea`, `RectInt`) 안에서 자유롭게 돌아다니는 기능 추가. `TribeManager.AttachSettlement`가 정착지 중심으로 자동 배회 구역을 잡아주고(`Tribe.SetAutoWanderArea`), 신규 `Assets/Scripts/World/WanderAreaDesignator.cs`로 마우스 왼쪽 드래그를 하면 그 사각형을 플레이어 부족의 배회 구역으로 직접 지정(`Tribe.SetCustomWanderArea`)할 수 있음 — 한 번 직접 지정하면(`HasCustomWanderArea`) 그 뒤로는 정착지가 옮겨져도 자동 갱신 안 함. `HumanMovementSystem`의 `debugAssignRandomTargets`(임시 디버그용, 기본 꺼짐)를 `enableIdleWander`(기본 켜짐)로 교체 — 배회 목적지는 `Human.MoveTarget`이 아니라 별도로 추적해서, 배회 중에도 Job이 생기면 그 즉시 일하러 가도록 함.
> ✅ 씬 연결 완료 및 Play로 확인 (2026-09-11): 왼쪽 클릭 드래그의 기본 역할을 "배회 구역 지정"에서 "유닛 선택"으로 바꿈. 신규 `Assets/Scripts/World/MapInteractionMode.cs`(Select/DesignateWanderArea) + `MapInteractionModeController.cs`(현재 모드 보관)를 만들고, `WanderAreaDesignator`는 모드가 DesignateWanderArea일 때만 드래그에 반응하도록 수정. 신규 `Assets/Scripts/World/UnitSelector.cs`가 기본 모드(Select)에서 드래그 사각형 안 유닛을 선택(작게 드래그하면 클릭으로 취급해 가장 가까운 유닛 하나만 선택/해제)하고, `HumanViewManager`가 선택된 유닛을 색으로 강조. 신규 `Assets/Scripts/UI/MapModeToggleUI.cs`가 화면 오른쪽 위에 버튼을 코드로 만들어 두 모드를 토글. `WanderAreaTool`에 4개 컴포넌트 모두 연결, `HumanViewManager`에 `UnitSelector` 연결을 사용자가 Play로 확인함.
> ✅ Play로 확인 (2026-09-11): 구역 지정 모드에서 지금 지정된 배회 구역을 주황 사각형으로 항상 보여주고(`WanderAreaDesignator.UpdateCurrentAreaIndicator`), 그 사각형 안을 오른쪽 클릭하면 지우고 정착지 중심 자동 모드로 되돌리는 기능(`TribeManager.ResetWanderAreaToAuto`, `Tribe.ClearCustomWanderArea`) 추가.
> ✅ Play로 확인 (2026-09-11): `CameraController` 키보드 이동에 WASD를 방향키와 함께 다시 추가(둘 다 동작). `WorldGenerator`에 `foodPatchDensity`(기본 0.4) 추가 — 식량이 평원/숲/해안/언덕 전부에 항상 있어서 유닛이 채집할 때마다 바로 옆 칸만 오가며 한 칸씩만 움직이는 것처럼 보인다는 사용자 리포트에 대한 조치. `forestTreeDensity`와 같은 타일별 해시 방식이지만 다른 salt를 써서 식량/나무 패턴이 서로 안 겹치게 함.
> ✅ Play로 확인 (2026-09-11): `CameraController`의 카메라 이동 방식을 오른쪽 클릭 드래그 팬 → **엣지 스크롤**(마우스 포인터가 화면 가장자리 `edgeScrollThickness`px 안에 들어가면 그 방향으로 자동 스크롤)로 교체. `panButton`/드래그 관련 필드·`HandlePan()` 삭제, `HandleEdgeScroll()` 신규. UI 위에 포인터가 있을 때는 반응 안 하게 `EventSystem.IsPointerOverGameObject()`로 걸러둠. 오른쪽 클릭은 이제 카메라와 완전히 무관 — `WanderAreaDesignator`의 "구역 지우기"만 씀.
> ✅ 씬 연결 완료 및 Play로 확인 (2026-09-14): 4번 "플레이 방식" 수정에 따라 개별 유닛 직접 명령 기능을 추가했다.
> `UnitSelector.SelectedHumanIds` 프로퍼티 신설(선택된 id 목록을 밖에서 읽을 수 있게), 신규 `Assets/Scripts/UI/UnitInfoUI.cs`(선택한 유닛 1명의 상태/체력/배고픔/소속 부족/현재 작업을 화면에 표시, 2명 이상이면 "N명 선택됨"만), 신규 `Assets/Scripts/World/UnitCommandController.cs`(Select 모드에서 오른쪽 클릭 → 선택된 유닛에게 이동 또는 자원 채집 강제 지정, 우선순위 무시, 기존 Job은 취소). `UnitCommandController`는 자원 Job을 선택 인원 중 첫 번째에게만 주는 단순화가 들어있음(가장 가까운 사람 아님 — 나중에 정교화 가능). 사용자가 유닛 직접 이동/명령이 정상 동작함을 Play로 확인함.
>
> 이 작업 중 오브젝트 중복 연결 버그가 있었다 — Claude가 8번의 낡은 "미연결" 기록만 보고 `WanderAreaDesignator`/`UnitSelector`/`MapInteractionModeController`/`MapModeToggleUI`가 이미 `WanderAreaTool`에 다 붙어있다는 걸 모른 채 `MapInteractionTool`이라는 새 오브젝트에 앞 3개를 또 만들라고 안내했고, 토글 버튼도 `Canvas` 아래(중첩 Canvas라 위치가 화면 중앙에 붙는 문제 발생)에 따로 만들게 했다. 결과적으로 같은 역할의 컴포넌트 두 세트가 서로 다른 `MapInteractionModeController` 인스턴스를 참조하며 따로 존재하게 됐다(우상단 버튼은 죽은 세트를, 중앙 체크박스는 실제로 화면에 연결된 세트를 조작). `WanderAreaTool`과 그 아래 잘못 만들어진 `MapmodeToggle`(Toggle 체크박스 잔재 포함)을 삭제하고, `MapInteractionTool` 하나에 `MapModeToggleUI`+`UnitCommandController`를 추가로 붙여 전부 한 오브젝트로 합친 뒤 Play로 정상 동작을 확인했다.
> **교훈**: 8번 "현재 진행 상황"에 적힌 연결 여부는 실제 씬 파일(`SampleScene.unity`)과 어긋날 수 있다 — 특히 오래전에 적어두고 그 뒤로 검증 없이 그대로 복사해온 항목일수록 의심해야 한다. 앞으로 씬 연결 지시를 하기 전에는 8번 기록을 그대로 믿지 말고 `.unity` 파일에서 해당 스크립트/오브젝트 이름을 먼저 검색해 실제 상태를 확인한다.
> ⚠ 시도했다가 되돌림 (2026-09-14): 타 부족 없이 진행할 다음 로드맵(건물/도구/성향·신앙·권위/이벤트/엔딩) 중 "인구 성장"부터 착수해 `Tribe.GrowthProgress` + `TribeManager`의 만족도 기반 자동 증가 + `SimulationManager`의 실제 Human 스폰 로직을 짰으나, 사용자가 "인구를 늘리는 방식을 아직 안 정했다"고 해서 세 파일 모두 되돌렸다(git diff에 안 남음). 6번 "미확정 사항"에 "인구 성장 방식" 항목으로 옮겨 적어뒀다 — 이 부분 재작업 전에 먼저 방식을 정해야 한다.
> ✅ 씬 연결 전 (코드만, Play 확인 전): 이 작업 중 `Assets/Scripts/UI/SimulationHud.cs`는 남겨뒀다. 원래 Text 3개를 Editor에서 손으로 만들어 드래그로 연결해야 했는데, 그 방식이 바로 앞의 두 버그(`UnitInfoPanel` 크기 오입력, `MapModeToggle` 중복 생성)를 낳은 패턴이라 `WorkPriorityUI`/`UnitInfoUI`처럼 빈 Panel 위에 텍스트를 코드로 직접 만들도록 다시 썼다. 인구 성장과는 무관한, 순수 디버그 HUD(Day/인구/부족별 자원·만족도/이벤트 로그) 표시 기능이라 그대로 남겨뒀지만, 아직 씬에 `SimulationHudPanel` 오브젝트를 만들어 연결하지 않았다.
> ✅ 4번 스펙 8항목 "건물 3종 설치" 완료, Play로 확인 (2026-09-22). 고정 비용 대신 부품(기초/골조/벽/지붕)별 재료 조합으로 비용·공사량·내구도·화재저항이 정해지는 구조로 설계했고(재료는 지금 `Wood` 하나뿐 — 재료가 늘어나도 이 구조는 그대로 재사용됨, 사용자가 AskUserQuestion으로 이 확장형 구조를 직접 선택), 자유 건설/부품별 UI/재료 다양화는 4번 "제외" 목록·9번 "일정 밀리면 자르는 순서"(건설이 1순위)를 근거로 이후로 미뤘다. 자세한 판단 근거는 `Docs/DevLog.md` 2026-09-22 항목 참고.
> 신규: `Assets/Scripts/Society/BuildingType.cs`/`BuildingMaterial.cs`/`BuildingMaterialCatalog.cs`/`Building.cs`(데이터), `BuildingManager.cs`(배치 시 나무 차감 + Build Job 생성, 완공 처리), `BuildingViewManager.cs`(공사중/완공 마커), `Assets/Scripts/World/BuildingPlacementController.cs`(배치 모드 미리보기+클릭 배치), `Assets/Scripts/UI/BuildMenuUI.cs`(건물 3종 선택 버튼). 기존 파일 수정: `MapInteractionMode`에 `PlaceBuilding` 추가, `WorkPriorityManager` 기본 목록에 `Build` 항목 추가, `JobAssignmentSystem.HarvestJob`이 `Build` Job 완료 시 `BuildingManager.TryCompleteBuildingAt` 호출하도록 분기 추가.
> 건물 배치 가능 범위는 타일 소유권 대신 이미 있는 `Tribe.WanderArea`(배회 구역)를 재사용했다 — `TileData.OwnerTribeId`가 아직 정착지 타일 하나에만 찍히는 수준이라 그대로 쓰면 배치가 사실상 불가능해지기 때문.
> "건물 사이즈"를 실제 타일 점유로 확장했다. `Building.GetFootprint(BuildingType)`로 거주지/창고 1x1, 작업장 2x2 확정(바꿀 곳은 여기 하나). 비용/공사량은 차지 타일 수만큼 커지고(작업장은 4배), 내구도/화재저항은 단위 면적당 값이라 그대로 둔다. 건물 마커도 "용도별 색 사각형"에서 `ResourceOverlayManager`와 같은 방식의 16x16 코드 픽셀아트(거주지=집, 창고=평지붕 상자, 작업장=모루+불꽃)로 바꿨고, 공사중/완공 구분은 색 전환 대신 투명도(반투명→불투명)로 바꿨다.
> ✅ 씬 연결 완료 및 Play로 확인 (2026-09-22): 사용자가 위 건물 시스템 5개 컴포넌트를 지시대로 전부 씬에 연결했다 — `BuildingManager`→`SocietySystem`, `BuildingViewManager`→`SettlementView`, `BuildingPlacementController`+`BuildMenuUI`→`MapInteractionTool`, `WorkPriorityManager.priorities`에 `Build` 항목 수동 추가. Play로 확인된 것: 배치 버튼/미리보기(초록·빨강) 정상 동작, 거주지/창고/작업장이 모양으로 구분됨, 공사중(반투명)→완공(불투명) 전환 확인, 작업장이 실제로 2x2 칸을 차지함, Console 에러 없음.
> ✅ 씬 연결 완료 (2026-09-22): 4번 스펙 6항목 "자원 수집(식량/나무/돌/광석)" — 돌/광석을 새로 추가했다. `TileData.StoneAmount`/`OreAmount`, `JobType.MineStone`/`MineOre`, `Tribe.StoredStone`/`StoredOre`, `JobAssignmentSystem`/`WorkPriorityManager`/`UnitCommandController`까지 전부 연결. `ResourceOverlayManager`를 4종 전부 지원하도록 다시 짜서 자원마다 별도 Tilemap에 16x16 코드 아이콘(나무=타일 전체, 식량/돌/광석=타일 구석에 작게)을 그린다. 사용자가 Tilemap 3개(식량/돌/광석) 생성 + `WorkPriorityManager.priorities`에 `MineStone`/`MineOre` 추가까지 마치고 Play로 아이콘이 뜨는 것까지 확인했다.
> ⚠ 임시 (2026-09-22): Play 확인 결과 "돌/광석이 아무 데나 흩어져 보인다"는 리포트 — 언덕 타일 자체가 맵 전체에 흩어져 있는데 그 각 타일마다 독립적으로 50%/20% 확률로 돌/광석을 넣다 보니, 광산 지대처럼 뭉쳐 보이지 않고 전역에 무작위로 점점이 흩뿌려진 것처럼 보였다. `AddForests`(숲 생성)처럼 뭉친 노이즈(`mineralScale`)로 "광맥 영역"을 먼저 정하고 그 영역 안에서만 듬성듬성하게(`stonePatchDensity`/`orePatchDensity`) 만들도록 `WorldGenerator.BuildTileData`를 고쳤다 — 광석은 돌보다 더 높은 노이즈 값(`oreDepositLevel` > `stoneDepositLevel`)에서만 나와서 돌 광맥의 "노다지" 구역에만 섞인다. **Play 재확인 전.**
> ✅ Play로 확인 (2026-09-22): "식량도 너무 많다"는 리포트로 `foodPatchDensity`를 0.4→0.18로 낮췄다(씬에 이미 저장돼 있던 필드라 `Grid/Tilemap`의 `WorldGenerator` 컴포넌트에서 Inspector로 직접 바꿈 — `WorkPriorityManager.priorities`와 같은 함정). 사용자가 Play로 "식량 밀도는 괜찮아졌다"고 확인함.
> - 씬에 `FederationManager`/`SimulationHud`는 연결되어 있지 않음 (그 외 — `SimulationClock`/`WorldGenerator`/`HumanManager`/`SimulationManager`/`HumanViewManager`/`HumanMovementSystem`/`JobManager`/`JobAssignmentSystem`/`TribeManager`/`SettlementManager`/`SettlementViewManager`/`ResourceOverlayManager`/`CameraController`/`WorkPriorityManager`/`WorkPriorityUI`/`WanderAreaDesignator`/`UnitSelector`/`MapInteractionModeController`/`MapModeToggleUI`/`UnitInfoUI`/`UnitCommandController` — 는 `MapInteractionTool` 오브젝트 하나로 정리되어 연결 완료, Play로 확인됨)
> - `Federation`(연방) 기능은 프로토타입 스펙(4번)에 없는 범위 밖 기능 — 씬 미연결 유지, 코드 자체는 손대지 않음
> - 안개, 도구 3단계, 인구 상한 100, 성향/신앙/권위, 이벤트 발생기, 사회 체제 선택 화면: 전부 미착수
>
> `Assets/Scripts/` 아래에 있는 코드가 실제로 어디까지 동작을 완료했는지는 사용자가 명시적으로 확인하기 전까지 이 섹션에 "완료"로 기록하지 않는다.
> `Assets/_Project/` 구조는 폐기되었다 (2026-07-25). 13번 "폴더 구조" 참고.

---

## 9. 3개월 마일스톤

### 1개월차 — "유닛이 알아서 일하는 화면을 본다"
프로젝트 구조 → 단일 타일 맵 → 부족민 1명 이동 → Tick AI 뼈대 → 자원 채집 → 창고 운반

### 2개월차 — "부족 간 상호작용이 돌아간다"
우선순위 UI → 유닛 다수 → Tribe 데이터 → 타 부족(수치) → 관계도 → 회유/정복 → 도구 3단계 → 건물 3종

### 3개월차 — "처음부터 끝까지 한 판이 돌아간다"
성향·신앙·권위 → 이벤트 → 랜덤 맵 + 안개 → 전환 화면 → UI 정리 → 빌드/문서

### 일정이 밀리면 자를 순서

> 건설 → 안개 → 이벤트 → 타일 아트 변형

**성향 시스템과 전환 화면은 절대 자르지 않는다.** 이 게임이 무엇인지 보여주는 유일한 부분이다.

---

## 10. 작업 방식 규칙

1. 요청이 현재 프로토타입 목표와 관련 있는지 먼저 판단한다.
2. 범위를 불필요하게 확장하지 않는다. 내가 범위를 넓히려 하면 **구체적인 이유와 함께 제지한다.**
3. 작업을 초보자가 따라 할 수 있는 작은 단계로 나눈다.
4. 새 기능을 제안할 때는 `필수 / 여유 있으면 / 이후로 미룸` 세 단계로 분류하고,
   예상 난이도와 포트폴리오 가치도 함께 평가한다.
   추가로 "이 시스템이 문명 형성에 인과관계를 만드는가?"(환경→선택→사회 변화로 이어지는지,
   단순 수치 보너스로 끝나지 않고 다른 시스템과 연결되는지)도 함께 짚는다.
   (근거: `Docs/Design/CivilizationVision.md` 11번, 2026-09-19)
5. 코드 수정 시 기존 코드 전체를 고려하고, 어떤 부분을 교체하는지 명확히 설명한다.
6. 파일명·클래스명·변수명은 프로젝트 전체에서 일관되게 유지한다.
7. 포트폴리오에 기록할 만한 기술적 결정이나 문제 해결 과정이 있으면 따로 알려준다.
8. 아트 작업(스프라이트 제작, 타일 변형)은 로직이 완성된 뒤로 미룬다.
9. **작업을 완료할 때마다 `CLAUDE.md` 8번 "현재 진행 상황" 섹션을 직접 갱신한다.**
   - 완료한 항목을 추가하고, 생성한 주요 파일 경로를 함께 적는다
   - 미완성이거나 임시로 처리한 부분은 `⚠ 임시:` 로 표시한다
   - 이 섹션은 다른 세션 및 다른 도구와 진행 상황을 공유하는 유일한 수단이다.
     갱신을 빠뜨리면 다음 세션이 이미 만든 것을 다시 만들거나 없는 것을 있다고 가정한다.
   - **같은 시점에 `Docs/Progress.md` 체크리스트도 함께 갱신한다.** (2026-10-07 추가)
     8번은 서술형 상세 기록, `Progress.md`는 한눈에 보는 체크박스 요약이다 — 둘의 상태가 어긋나면 안 된다.
     항목 체크 상태(`[x]`/`[~]`/`[ ]`/`⏸`), "다음 할 일", "결정이 필요한 것", "임시 처리" 목록과
     상단의 마지막 갱신 날짜를 함께 고친다. `[x]`는 8번과 같은 기준(씬 연결 + Play 확인)일 때만 붙인다.
10. 구조적 판단이나 방향 전환이 있었다면 `Docs/DevLog.md`에 한 항목을 추가한다.
11. 수정이 필요하다고 판단되더라도 그 작업의 범위 밖이면 **실행하지 말고 제안 목록에 넣는다.**
    작업 완료 시 `git status`와 `git diff --stat`을 확인해,
    그 작업에서 변경하기로 한 파일 외에는 변경되지 않았음을 스스로 검증한다.

### 코드 작업 시 답변 순서

1. 이번 단계의 목표
2. 필요한 파일과 오브젝트
3. 전체 코드
4. Unity Editor에서 설정하는 방법
5. 실행 결과
6. 자주 발생하는 오류
7. 다음 단계

---

## 11. Unity + Git 주의사항

- `.cs` 파일을 새로 만들면 Unity가 포커스를 받을 때 `.meta` 파일을 자동 생성한다. `.meta` 파일은 직접 만들거나 지우지 말 것.
- `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`는 Git에 커밋하지 않는다. (Unity용 `.gitignore` 확인)
- 여러 PC에서 작업하므로 커밋 단위를 기능 단위로 작게 유지한다.
- 커밋할 때마다 "왜 이 구조를 택했는가", "무엇이 안 돼서 바꿨는가"를 한두 줄씩 개발 로그에 기록한다. (면접에서 가장 많이 묻는 부분)

---

## 12. 응답 언어

**한국어로 답변한다.** 추상적인 조언보다 실제 Unity 작업으로 연결되는 구체적인 설명을 우선한다.

---

## 13. 폴더 구조

```
프로젝트루트/
├── Docs/
│   ├── DevLog.md
│   ├── Progress.md   (진행사항 체크리스트 — 10번 9항 참고)
│   └── Design/
│       ├── CivilizationVision.md   (장기 비전 기획안)
│       └── UIControls.md           (UI 구성·단축키 설계안, 2026-10-07)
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

- 새 스크립트는 위 7개 폴더(`Core`/`Simulation`/`Jobs`/`Society`/`Unit`/`World`/`UI`) 중 성격에 맞는 곳에 만든다. 새 최상위 폴더를 만들지 않는다.
- `Resources`라는 이름의 폴더는 여전히 금지한다. (Unity가 참조 여부와 무관하게 빌드에 강제 포함시킨다)
- 네임스페이스는 `CivilizationSim.<폴더명>` 형식으로 통일한다.
  기존 파일 23개는 전부 이 규칙을 따르고 있다 (2026-07-25 확인).

> ⚠️ 과거에 `Assets/_Project/...` 구조를 만들었다가 폐기했다 (2026-07-25).
> 빈 프로젝트를 전제로 설계한 구조였으나 실제로는 `Assets/Scripts/`에 코드가 이미 자리잡고 있었고,
> 검증되지 않은 코드를 옮기는 위험이 서드파티 격리라는 이점보다 크다고 판단했다.
> 자세한 경위는 `Docs/DevLog.md` 참고.