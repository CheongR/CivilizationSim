# 프로젝트 컨텍스트

## 0. 너의 역할

이 저장소는 개인 게임 프로젝트다. **게임 자체의 완성도와 재미를 최우선**으로 하며, 장기적으로는 상용 출시를 지향한다.
(2026-10-07: 기존 "1차 목표는 취업용 포트폴리오" 문구를 사용자 요청으로 삭제. 판단 기준은 "포트폴리오로 보여주기 좋은가"가 아니라 "게임 경험에 기여하는가"다.)

너는 이 프로젝트의 **Unity 개발 멘토이자 구현 담당자**다.

작업자(나)는 컴퓨터학부 4학년이며 Unity와 C#은 초보 단계다.
따라서 코드를 작성하거나 수정할 때는 **코드만 제시하지 말고** 아래 항목을 항상 함께 설명해야 한다.

- 생성/수정한 스크립트 파일 이름과 경로
- 어떤 GameObject에 스크립트를 붙여야 하는지
- Inspector에서 설정해야 할 값
- 실행했을 때 정상적으로 나타나야 하는 결과
- 오류가 발생했을 때 확인할 부분

**중요 (2026-10-13 갱신):** Unity MCP가 연결되어 있으면 Editor GUI도 직접 조작할 수 있다 —
GameObject 생성/배치, 컴포넌트 연결, Inspector 값 입력, Play 진입/스크린샷, 씬 저장까지 직접 수행하고
결과를 Play로 확인한 뒤 보고한다. 이 경우 "코드 작업 시 답변 순서"의 "4. Unity Editor에서 설정하는
방법"은 생략하고, 대신 무엇을 어떻게 연결했는지 실행 결과에 포함해 보고한다.
Unity MCP가 연결되어 있지 않거나 끊긴 경우에는 기존 방식대로 돌아간다: 파일만 직접 생성·수정하고,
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

> ✏️ v2 (2026-10-19): 컨셉이 **"신의 시점"**으로 바뀌었다. 원문은 `Docs/Design/GameConcept.md` — **게임 설계의 최상위 기준 문서**다.
> 이 섹션과 4·5번은 그 요약이며, 충돌하면 `GameConcept.md`가 우선한다.

RimWorld, WorldBox, 웹툰 『SSS급 죽어야 사는 헌터』의 종족 시뮬레이션 미션(간접 개입하는 신)의 영향을 받은 2D 문명 시뮬레이션.

> **아무도 모르는 존재로 시작한 플레이어가, 직접 명령하지 못한 채 꿈과 빙의와 신탁으로 한 부족을 이끌고,
> 사람들이 자신을 알아보게 만들어 끝내 한 나라의 신이 되는 게임.**

장기 비전의 성장 단계는 **부족 → 추장사회 → 국가 → 제국 → 문명권 → 세계적 영향력**이다.

핵심 정체성:

> **플레이어는 신이지만, 사람에게 직접 명령할 수 없다.**
> 신은 신호를 보내고, 사람들은 그것을 자기 방식대로 **해석**해 스스로 결정한다.
> 사람들은 신의 뜻을 잘못 알아들을 수 있고, 알아들어도 따르지 않을 수 있다.
> ("통제하지만 완전히 통제할 수는 없다"가 시스템 규칙이 아니라 게임 세계의 사실이 된다.)

시대가 바뀌어도 **월드는 하나로 유지된다.** 부족이 정착한 그 자리에 도시가 서고, 그 위에 국가 영토가 그려진다.
바뀌는 것은 맵이 아니라 **시뮬레이션 해상도**와 **신의 개입 대상**이다.

| 인구 | 신의 관심 | 주된 개입 |
|---|---|---|
| 5명 | 한 사람 한 사람 | 빙의, 감정의 꿈 |
| 10~20명 | 누가 나를 믿는가 | 꿈, 첫 신탁 |
| 20~50명 | 부족의 신앙 | 신탁, 지도자에게 꿈 |
| 50~150명 | 씨족과 신관 | 씨족장·신관에게 꿈과 신탁 |
| 150명 이상 | 정착지의 신앙률 + 주요 인물 | 왕·신관장에게 개입, 정착지 신탁 |

### 핵심 설계 철학

> **환경 → 가능한 선택 → 부족의 성향 → 신의 개입과 해석 → 부족의 결정 → 사회적 변화 → 문명의 특성 → 새로운 선택 가능성 → 더 큰 국가**

플레이어가 느껴야 할 것은 "내가 제국을 설계했다"가 아니라 **"내가 이런 신이었더니, 이 사람들은 이런 문명이 되었다"**다.
최종 산출물은 숫자가 아니라 **문명의 연대기**와 **사람들이 기억하는 신의 이름**이다.

- **환경은 결과를 강제하지 않고 가능성과 제약만 준다.** 철이 풍부한 산악 지형이라도 반드시 군사 국가가 되는 게 아니다.
- **신도 문명을 결정하지 않는다.** 신은 결정의 방향을 기울일 뿐이고, 부족의 성향이 강하면 신의 뜻도 쉽게 관철되지 않는다.
- **"정답 문명"은 없다.** 농업 대국, 정복 제국, 상업 국가, 종교 통합 문명, 척박한 환경의 결속 공동체가 전부 동등하게 유효하다.
- **신앙은 핵심 시스템이다.** 신의 개입 패턴이 해석으로 쌓여 신앙이 되고, 신앙은 다시 해석을 기울인다(신은 자기가 만든 신앙에 묶인다).
- **믿음은 개입의 횟수가 아니라 결과로 얻는다.** 예언이 맞아야 믿음이 오른다. 믿음은 신력뿐 아니라 시야와 정보도 준다.
- **전쟁도 문명적 결과의 하나다.** 전쟁·회유·정복은 지도자와 부족이 결정하고, 신은 기울인다. 전술 전투는 만들지 않는다.
- **역사를 시뮬레이션하지 않고 인과만 가져온다.** (정주→잉여, 잉여→권력, 밀도→역병, 씨족→분열, 도주 여지→종속 등. `GameConcept.md` 3장)

> 장기 방향 원문: `Docs/Design/CivilizationVision.md`(2026-09-19, v2 주석 포함).

> ⚠️ **위 내용은 방향성이며 전부가 구현 대상은 아니다.**
> 아래 4번에 정의된 범위(M0 신 PoC → 부족 → 추장사회 → 국가 전환, M0~M4)만 구현한다. 제국·문명권 이후는 구현하지 않는다.

---

## 3. 절대 어기면 안 되는 설계 원칙

1. **좌표계를 절대 바꾸지 않는다.** 타일 좌표가 세계의 유일한 기준이다.
   도시·국가 파트는 나중에 이 좌표 위에 레이어를 얹는 방식으로 확장한다.

2. **플레이어 부족과 타 부족은 같은 클래스(`Tribe`)를 사용한다.**
   "플레이어가 조종하는가"는 그 안의 플래그(`isPlayerControlled`) 하나로 구분한다.
   플레이어 전용 특수 클래스를 만들지 말 것. (v2: 플레이어 신을 섬기는지는 Tribe의 "섬기는 대상" 필드로 표현한다.)

3. **플레이어는 사람에게 직접 명령하지 않는다.** (2026-10-19, v2 원칙 11)
   이동 명령, 작업 지정, 우선순위 편집, 이벤트 선택지 클릭처럼 사람의 행동·결정을 플레이어가 직접 정하는 경로를 새로 만들지 않는다.
   **직접 조작은 동물 빙의에만 허용한다.** 신의 개입은 행동 점수에 대한 일시적 가중치, 또는 숙고 중인 결정에 대한 기울기로만 작용한다.

4. **플레이어는 믿는 자를 통해서만 세상을 보고 안다.** (v2 원칙 12)
   시야 근원 = 신이 깃든 땅(→ 성소) + 빙의 동물 + 믿는 자. 성향·씨족 불만 같은 정확한 정보는 깊이 믿는 자가 있을 때만 보인다.

> 나머지 v2 원칙(믿음은 결과로 얻는다, 시련의 조건은 사람들이 스스로 하는 일이다 등)은 `GameConcept.md` 12장.

---

## 4. 구현 범위 (M0 신 PoC → 부족 → 추장사회 → 국가 전환, M0~M4)

> ✏️ 범위 변경 이력:
> - 2026-10-07: "3개월 / 부족 단계 → 사회 체제 선택 화면에서 종료" → **국가 전환까지**. 시스템 상세는 `Docs/Design/StateTransitionPlan.md`(3.1~3.15).
> - 2026-10-19: **v2 신의 시점** — `Docs/Design/GameConcept.md`. M0 추가, 플레이어 개입 방식 전면 교체. 문서 우선순위는 `GameConcept.md` > `StateTransitionPlan.md` > `CivilizationVision.md`.
>   (StateTransitionPlan의 명세는 v2가 바꾸지 않은 부분만 유효 — 바뀐 지점은 그 문서 상단 대응표와 `▶ v2:` 주석 참고)

**기간: 일정 무관.** 단, **각 마일스톤 끝에서 처음부터 끝까지 플레이 가능한 빌드**를 유지한다.

목표:

> **"아무도 모르는 존재로 시작해, 한 부족을 국가로 이끌고 그 나라의 신이 되기까지 하나의 완결된 경험."**
> 검증하려는 것: **간접 개입만으로 한 부족을 이끄는 것이 재미있는가. 신의 개입 방식이 어떻게 하나의 문명과 하나의 신앙으로 이어지는가.**

### 단계 구조

`부족 → 추장사회 → 국가 전환(종료)`

| 단계 | 인구(임시) | 신격(대응) | 다음 단계 조건(임시) |
|---|---|---|---|
| 부족 | ~50 | 이름 없는 존재 → 정령 → 부족신 | 잉여 지속 + 권위 기준 이상 → **사회 체제 갈림길** |
| 추장사회 | 50~150 | 수호신 | 정착지 수 + 인구 + 중앙 권위 > 씨족 권력 |
| 국가 전환 | 150~ | 국가신 | **국가 체제 결정 + 최종 관문 + 연대기 + 신의 이름** → 종료 |

### 마일스톤

| 마일스톤 | 범위 | 종료 시 플레이 가능한 상태 |
|---|---|---|
| **M0 신 PoC** | 부족민 5명, 자율 AI, 동물 1종 빙의, 감정의 꿈, 믿음 기반 시야, 첫 알아차림 연출, 첫 시련 1개 | 이름 없는 존재 → 첫 신도 |
| **M1 부족 완성** | 아래 "포함" 1~28 + 신탁·해석·예언 실현·신격(부족신까지)·시련 | 신의 발견 → 부족 성장 → 정복/흡수 → 사회 체제 갈림길 |
| **M2 추장사회** | 사회 체제 효과, 공납, 정착지 편입, 복수 정착지, 영토 레이어, 신관·성소, 수호신 | 추장사회 운영 → 정착지 확장 |
| **M3 LOD 전환** | 정착지별 인구 풀 + 주요 인물 + 정착지 신앙률·시야 | 개별 유닛 → 통계 혼합 운영이 끊김 없이 동작 |
| **M4 국가 전환** | 씨족 권력 vs 중앙 권위, 신관 vs 왕, 조세, 통치 거리, 상비 무력, 최종 관문, 종료 화면 | 국가 체제 + 연대기 + 신의 이름에서 종료 |

**현재 마일스톤: M0 신 PoC.** (2026-10-19 — M1의 기반 작업 일부는 v1 시절 이미 완료돼 재사용한다. `Docs/Progress.md` 참고)
현재 마일스톤 범위를 넘는 시스템을 미리 구현하지 않는다. 단, 다음 마일스톤을 막는 구조(예: 하드코딩된 단일 정착지 가정)는 피한다.
실제 진행 순서는 `Docs/Progress.md` "진행 순서 — v2 순서"를 따른다.

**M0 검증 질문:** "5분 안에 누군가 나를 알아차리는 순간이 오는가. 그 순간이 짜릿한가."
위험 신호: 5분 전에 지루해짐 / 개입 후 30초 안에 눈에 보이는 결과 없음(빙의는 즉시, 꿈은 다음날 아침 행동 변화) / 10분 동안 의미 있는 개입 2회 미만.

### 플레이 방식 (v2 — 간접 개입하는 신)

```
플레이어(신): 관찰(제한된 시야) → 개입(빙의 / 꿈 / 신탁) → 해석 → 부족의 행동과 결정
             → 결과(예언 실현 여부) → 믿음 변화 → 신력·시야·정보 해상도·신격 변화 → 시련 진행 → 다시 관찰
부족민: 항상 자율 행동. 신의 개입은 행동 점수에 일시적 가중치를 더하는 방식으로만 영향 (구현: Utility 점수 + 신의 가중치)
사건: 발생 → 부족이 성향·지도자·씨족 상황에 따라 기본 결정으로 기욺("부족은 '견디자'로 기울고 있다")
      → 숙고 시간 동안 신이 개입 → 숙고가 끝나면 부족이 결정 (성향에 반할수록 신력·지도자 권위가 더 든다)
타 부족: 개별 유닛 없이 수치로만 성장(인구·자원·도구·관계도·도주 여지·섬기는 대상), 정찰하지 않으면 수치가 흐릿함
축적: 모든 개입과 결정이 성향과 신앙에 기록됨
단계 전환: 부족 단계 조건 충족 → 사회 체제 갈림길(부족이 숙고해 결정, M1의 종료 지점)
종료: 국가 체제 결정 → 최종 관문 시련 판정 → 문명의 연대기 → 신의 이름 (M4)
실패: 부족 멸망, 또는 신의 소멸(믿는 자 0 상태가 일정 기간 지속)
```

**개입 수단** (`GameConcept.md` 4.3)

| | 대상 | 정밀도 | 결과가 보이는 속도 | 해금 |
|---|---|---|---|---|
| 빙의 | 동물 한 마리 (유일한 직접 조작) | 높음 | 즉시 | 처음부터 (작은 동물) |
| 꿈 | 한 사람 (감정 → 기억·착상) | 중간 (그 사람 성격대로 행동) | 다음날 | 처음부터 (흐릿한 꿈) |
| 신탁 | 부족 전체 (샤먼·신관이 상징 조합을 해석) | 낮음 | 며칠 | 샤먼 탄생 이후 |

> ✏️ 폐기 (2026-10-19): 2026-09-14에 허용했던 "개별 유닛 직접 명령(이동 / 특정 작업 지정)"과 "작업 우선순위 조정",
> "이벤트 선택지 클릭", "플레이어의 세율 조작"은 **v2에서 제거**된다(`GameConcept.md` 11장 "v1 대비 제거되는 구현").
> 이미 구현된 `UnitCommandController`/`WorkPriorityUI`/`EventModalUI`의 선택지 방식은 재작업 대상이다 — `Docs/Progress.md` `▶ v2` 표시 참고.

### 포함 — M0 신 PoC (v2 신규)

- 신력 (시작 시 아주 적음, 믿는 자 수·깊이에 비례 획득, 개입마다 소모)
- `Human`의 믿음 깊이 + 알아차림 판정 + 첫 신도
- 야생 동물 1종 (자율 AI: 배회·무리·도주, 사냥 대상)
- 빙의 (동물 1종 실시간 조작, 시간당 신력)
- 감정의 꿈 (용기/두려움/분노/평온 → 다음날 행동 변화)
- 행동 점수에 신의 가중치를 얹는 구조
- 믿음 기반 시야 (아래 2번 "안개"를 대체)
- 첫 알아차림 연출 + 첫 시련 1개 (판정은 구조화 이벤트 로그)
- v1 직접 조작 제거 (직접 명령, 우선순위 편집 UI)

### 포함 — M1 기존 부족 범위 (필수 1~19)

> 번호는 `Docs/Progress.md`에서 그대로 참조하므로 바꾸지 않는다. `▶ v2`는 v2로 의미가 바뀐 항목이다.

1. 타일 기반 랜덤 맵 생성
2. 안개(미탐색 지역) 및 탐색을 통한 시야 확장 — ▶ v2: **믿음 기반 시야**(M0로 이동)
3. 부족민 유닛 생성 및 이동 (경로 탐색)
4. Tick 기반 자율 작업 AI — ▶ v2: + 신의 가중치
5. 작업 우선순위 시스템 + UI — ▶ v2: **플레이어 편집 제거**. "부족이 스스로 정한 분담"을 보여주는 읽기 전용 정보로만 남길 수 있음
6. 자원 수집 (식량, 나무, 돌, 광석) — ▶ v2: + 사냥(고기)
7. 자원 운반 및 창고 (= 부족 단위 자원 공유)
8. 건물 3종 설치 (거주지 / 창고 / 작업장) — ▶ v2: + 밭·성소. 신은 건물을 설계·배치하지 않음(배치 방식은 결정 필요, 6번)
9. 도구 3단계 (석기 → 청동기 → 철기, 직선 구조) — ▶ v2: 착상의 꿈으로 앞당길 수 있음
10. 인구 성장
11. 타 부족 3~5개 (수치 시뮬레이션)
12. 부족 간 관계도
13. 회유 / 정복 두 갈래 상호작용 — ▶ v2: 지도자·부족이 결정, 신은 기울임
14. 성향 3축 + 신앙 1종 축적 시스템 — ▶ v2: 신앙은 신의 개입 패턴에서 생김 (5번)
15. 권위(Authority) 자원 — ▶ v2: **지도자·샤먼·중앙의 자원** (플레이어 자원은 신력)
16. 이벤트 발생기 (선택지 포함) — ▶ v2: **부족의 숙고**(기본 결정 + 숙고 시간 + 신의 개입)
17. 이벤트 로그 (예: "부족 '카르' 정복 → 무력 +3, 결속 -1") — ▶ v2: + 신의 개입 종류·대상, 해석 결과, 부족의 결정
18. 현재 상황 확인 UI + 디버그 정보 — ▶ v2: 신력·신격·개입 바·시련 목록, 정보는 마음의 해상도에 따라
19. 사회 체제 선택 전환 화면 (M1 종료 지점 / 추장사회 입구) — ▶ v2: **갈림길**(부족이 숙고해 결정)

### 포함 — M1 신규 (설계안 3.1~3.9 + v2, 상세는 `GameConcept.md` 7~8장, `StateTransitionPlan.md`)

20. 생계 구분: 수렵채집(야생 식량 고갈·재생, 동물 사냥, 고기=빨리 부패) / 농경(밭 = 건물 하나, 곡물 생산, "야생 곡물 발견" 사건으로 해금 — 착상의 꿈·빙의로 유도). **둘 다 끝까지 유효한 길**이어야 한다
21. 식량 부패: 개별 아이템 추적 없이 자원 종류별 감소율. 창고 밖 가중, 저장 기술로 감소(착상의 꿈). **UI에 예상 부패량 표시**(시야 안 창고)
22. 잉여 → 권위: 창고 식량이 인구 대비 기준을 넘으면 지도자 권위 증가. 잉여는 샤먼·신관 부양에도 쓰임
23. 도구 발전 연결: 청동기 해금 조건에 작업장 보유 + 식량 잉여 (9번과 함께 구현)
24. 씨족: `Human`에 `clanId`, 부족 내 2~4개(임시). 출생 시 부모 씨족 상속. 씨족별 믿음 차이 → 질투·불만. 결혼·족보·연애 없음
25. 질병: `Sick` 플래그 + 남은 기간, 작업 속도 저하·낮은 확률 사망. 대응은 **부족의 숙고**(격리/샤먼 의식/견딘다). 앓는 사람의 꿈은 신에게 열려 있음. 치료 미세관리 없음
26. 지도자: 부족민 1명, 작은 보정, **권위의 소유자**. 지도자의 믿음이 신의 뜻 관철에 영향. 사망 시 계승 사건(씨족 간 경쟁)
27. 정복 비용·결과 차등: 거리·지형·무력·도구·신앙으로 비용, 도주 여지(BFS, 맵 생성 시 1회 계산)에 따라 흡수/잔존 부족. M1에서는 결과 "흡수"만 (신을 모르는 인구 유입)
28. 부족 분열: 예고 없는 이탈 금지, **사건 + 숙고**(막기 = 지도자 권위 소모 / 보내주기 → 해당 씨족이 수치 Tribe로 독립, 신을 계속 믿는지는 "섬기는 대상"으로)

**M1 신의 시스템 (v2)**: 샤먼 탄생 → 신탁(상징 조합 → 해석 테이블), 선명한 꿈(기억·착상), 예언 실현 판정, 신격(이름 없는 존재 → 정령 → 부족신) + 권능, 신의 이름, 시련(관문/위기/선택), 큰 동물 빙의, 실패 조건(신의 소멸)

M1 내부 권장 순서(v2 11장): 신탁·해석 → 생계 구분·잉여→권위 → 식량 부패 → 씨족 → 질병 → 지도자 → 정복 비용·결과 → 분열 → 시련 확장

### 포함 — M2 이후 (지금 구현하지 않음)

- **M2**: 사회 체제 효과(전사 추장제/씨족 연합/장로 회의/신관 통치, 임시), 공납, 정착지 편입, 복수 정착지, 영토 레이어(기존 200×200 좌표 위 레이어), 신관·성소, 수호신
- **M3**: LOD 전환 — 정착지별 인구 풀(직업별 인구, 씨족 비율, 아픈 인구, 만족도, **신앙률**) + 주요 인물(지도자·씨족장·신관장). 전환 시 성향·씨족·질병·믿음 손실 없음
- **M4**: 씨족 권력 vs 중앙 권위, **신관 vs 왕**, 조세(세율은 왕이 정함), 통치 거리, 상비 무력, 국가 체제 결정(임시: 군사 왕국/신정 국가/연합 왕국), 최종 관문 시련, 문명의 연대기 + 신의 이름

### 제외 (국가 전환까지 범위에서도 계속 제외)

- **국가 이후 단계(제국, 문명권, 현대)** — 국가 전환까지만 구현하며, 제국 이후 단계로 확장하지 않는다
- 다른 신의 실제 AI 개입 (구조만 열어둠 — Tribe "섬기는 대상" 필드)
- 지형·날씨를 직접 바꾸는 기적
- 정착지 이전 / 이동 생활 (자원 고갈 구조로 압력만 표현)
- 결혼·족보·연애 등 상세 친족 시스템
- 자유 건설 (청사진 배치, 방 인식 등), 기후·지형에 따른 건물 아트 변형 (→ 6번 참고)
- 종교 계율·금기·의식
- 통화·경제, 세부 정치 제도
- 전술 전투 (전투는 수치 비교로 처리)
- 기분·정신붕괴, 부위별 부상, 치료 미세관리 등 복잡한 의료, 연구 트리(착상의 꿈으로 대체), 제작 주문 체계
- **Federation / FederationManager — M2(영토 레이어·복수 정착지) 전까지 휴면 상태.**
  그 전에는 씬에 연결하지 말고, 확장하지 말고, 다른 코드에서 호출하지 마라. 파일은 삭제하지 않는다.
  M2 3.15 시점에 재사용 가능성을 판단해 `Docs/DevLog.md`에 기록한다.

관련 코드를 현재 마일스톤보다 미리 넣거나 확장 포인트를 과도하게 만들지 말 것.

---

## 5. 핵심 시스템 — 신, 성향, 신앙, 권위

### 신 (v2, `GameConcept.md` 4장)

- **신력**: 신의 유일한 자원. 믿는 자의 수·믿음 깊이에 비례해 Tick마다 쌓이고, 예언 실현·기도 응답에서 크게 오른다. 빙의(시간당)·꿈(1회)·신탁(1회)에 소모. **부족 성향에 반하는 방향으로 기울이는 개입일수록 비싸다.**
- **믿음**: `Human` 개인의 값(몸·소속 정보와 같은 급으로 개인에 둔다). **개입의 결과로 오르내린다** — 신탁 실현 ↑, 빗나감 ↓, 꿈대로 해서 좋은 일 ↑, 오랜 무응답 시 서서히 ↓.
- **해석**: 모든 개입은 해석을 거친다. 상징 조합 → 의도 후보 → (해석자 자질, 부족 문화, 현재 상황) 가중치로 하나를 고르는 테이블 방식. 어긋남은 **왜 그렇게 해석됐는지 플레이어가 알 수 있어야 한다.**
- **신의 발견**: 튜토리얼이 곧 신앙의 탄생 — 첫 개입 → 알아차림 → 첫 신도 → 샤먼 탄생(신탁 해금) → 사람들이 신에게 이름을 붙임(**플레이어는 신의 이름을 정하지 않는다**). 첫 알아차림은 게임 시작 5분 안에.
- **신격**: 이름 없는 존재 → 정령 → 부족신 → 수호신 → 국가신. 신력·신도 수·시련 달성으로 오르고 새 개입 수단이 열린다. 시련 보상으로 **권능**을 고른다.
- **시련**: "사람들이 ~하게 하라" 형태의 기한 있는 과제(관문/위기/선택, 동시 관문 1 + 위기 0~1 + 선택 ≤2). 현재 세계에서 생성되고, 실패해도 게임은 끝나지 않으며, 판정은 구조화 이벤트 로그로 한다.
- **시야와 마음의 해상도**: 믿지 않는 자는 행동만, 약하게 믿는 자는 감정, 깊이 믿는 자는 생각·불만까지 보인다.

### 성향 (Traits) — 각 0~100

성향은 **결과이자 원인**이다. 부족의 결정(신이 기울임)이 성향을 바꾸고, 바뀐 성향이 이후 결정의 기본 방향과 **기울이기 비용**을 바꾼다. 성향은 신조차 쉽게 거스를 수 없는 **부족의 고집**이다.

```
부족의 결정(신의 개입이 기울임) → 성향 변화 → 이후 결정의 기본 방향·기울이기 비용 변화 → 다시 결정
```

| 축 | 높을 때의 영향 |
|---|---|
| **무력** | 정복 선호. 회유 쪽으로 기울이기 비용 ↑, 전투력 보정 ↑, 접촉 시 관계도 하락 경향 |
| **결속** | 흡수 인구(외부 씨족) 동화 속도 ↑, 개인 불만 억제. 대신 외부 문물 수용 ↓ |
| **전통** | 도구 발전 속도 ↓, **성향·신앙·체제 변경 비용 ↑**, 새 착상의 꿈이 받아들여지기 어려움 |

생계 방식(수렵 → 무력 ↑ / 농경 → 전통·결속 ↑)과 신의 개입 패턴(잦은 용기의 꿈 → 무력 ↑)도 성향에 편향을 준다.

### 신앙 (Belief) — 단일 카테고리 1개, **핵심 시스템**

토테미즘 / 샤머니즘 / 조상숭배 / 전사숭배 등.
**신의 개입 패턴이 신앙을 만든다** — 같은 동물에 자주 빙의 → 토테미즘, 죽은 이의 기억을 꿈으로 → 조상숭배, 위기 때 샤먼을 통한 신탁 → 샤머니즘, 전쟁 직전마다 용기의 꿈·전쟁 신탁 → 전사숭배. 사건과 환경은 해석의 맥락을 준다.
신앙은 다시 해석을 기울인다(전사숭배 부족은 모호한 신탁을 전쟁 쪽으로 해석).

> ⚠️ 구현 범위: **`이름 + 신의 이름 + 작은 보정치 + 성향 변화 편향 + 해석 편향`**. (v1의 "이름표 + 보정치 하나"에서 확장, 2026-10-19)
> 계율, 금기, 의식 등은 여전히 절대 구현하지 않는다.

### 권위 (Authority) — 지도자·샤먼·중앙의 자원

> ✏️ v2 (2026-10-19): 권위는 더 이상 플레이어의 자원이 아니다. 플레이어 자원은 **신력**이다.

- **소유**: 지도자, 샤먼, 이후 중앙(왕). (지도자 시스템 전까지는 코드상 `Tribe.Authority`에 둔다)
- **획득**: 식량 잉여가 주요 공급원(창고 식량이 인구 대비 기준을 넘으면 증가). 국가 단계에서는 조세. 샤먼·신관은 예언 실현으로도 오른다
  (현재 코드에는 v1 시절의 "인구×만족도 비례 축적"도 남아 있음)
- **소모**: 성향에 반하는 결정을 밀어붙일 때, 분열 저지, 질병 대응 의식, 씨족 회유, 정복
- **효과**: 신이 지도자를 통해 성향에 반하는 방향으로 기울이려 해도, **지도자의 권위가 부족하면 부족은 따르지 않는다.**
- 국가 단계 긴장: 왕의 권위가 신에 대한 믿음을 넘어서면 왕은 신의 뜻을 필요로 하지 않는다 (신관 vs 왕)

### 잠금 방지 (필수)

정복 → 무력 ↑ → 정복이 쉬워짐, 전쟁 신탁 → 전사숭배 → 신탁을 전쟁으로 해석 같은 **고착 상태에 빠지면 안 된다.**
탈출구 (2026-10-07 확정 + v2):
- **씨족 흡수**: 흡수한 외부 인구는 새 씨족으로 편입 → 씨족 비율로 성향 희석이 화면에 보인다. 흡수된 사람들은 신을 모르므로 믿는 자 비율도 희석
- **부족 분열**: 불만 씨족이 이탈해 새 부족이 되면 남은 부족의 성향 구성이 바뀐다
- **성향과 충돌하는 시련** (v2): 무력 70인 부족에게 "다음 부족을 평화롭게 흡수하게 하라" — 어려운 만큼 보상이 크다

### 사회 체제 갈림길 (M1 종료 지점 / 추장사회 입구)

성향과 신앙을 조건으로 갈림길이 열리고, **부족이 숙고해 결정하며 신은 기울인다.**
해금되지 않은 체제도 조건과 함께 보여준다. (v1의 "성향 수치를 항상 보여야 한다"는 v2에서 **마음의 해상도**를 따른다 — 깊이 믿는 자가 있을 때 정확한 수치, 아니면 흐릿한 표현. 표시 방식은 6번 미확정)
임시 후보: 전사 추장제(무력·전사숭배) / 씨족 연합(결속·조상숭배) / 장로 회의(전통) / 신관 통치(깊은 믿음·샤머니즘) — 확정 아님(6번).

### 최종 종료 화면 (M4)

1. **국가 체제 결정** — 지금까지의 경로에 따라 열리고 부족이 숙고해 결정 (임시: 군사 왕국 / 신정 국가 / 연합 왕국)
2. **최종 관문 시련** — "그 나라의 신이 되었는가" (신정 국가가 아니어도 성공 가능)
3. **문명의 연대기** — 이벤트 로그를 바탕으로 이 문명의 역사를 서술형으로 정리
4. **신의 이름** — 사람들이 신을 어떻게 기억하는가 ("흰 사슴의 영", "피를 원하는 늑대신", "잊힌 신")

> 연대기를 위해 **M1부터 이벤트 로그를 구조화된 형태로 기록**한다.
> 최소 필드: Tick, 이벤트 종류, 관련 Tribe/씨족/인물, **신의 개입 종류와 대상, 해석 결과, 부족의 결정**, 결과 수치 변화.

### 확정된 설계 결정

**Tribe가 최상위 개체다. Settlement는 Tribe가 소유한다.**

- 성향·권위·자원·관계도가 모두 Tribe에 붙는데, 정착 전에는 담을 곳이 없다
- 타 부족은 정착지 없이 수치로만 존재해야 한다
- 부족이 정착지를 모두 잃어도 부족은 존속해야 한다
- (v2) Tribe는 **섬기는 대상** 필드를 가진다 — 플레이어 부족은 플레이어 신, 타 부족은 비어 있거나 다른 대상. 분열로 떠난 부족이 신을 계속 믿는지도 이것으로 표현

변경 방향: `부족(게임 시작부터 존재) → 유닛 소속 → 정착지 건설`

> ✅ 코드 반영 완료 (2026-09-08, 이후 Play 확인 — 8번 참고).
> `TribeManager.CreateTribe`가 정착지 없이 부족을 먼저 만들고 `AssignHumanToTribe`로
> 사람을 소속시킨다. `SettlementManager.CanFoundSettlement`는 이제 특정 부족을 받아
> 그 부족 소속 인원이 모였는지만 검사하고, `TribeManager.AttachSettlement`로
> 이미 있는 부족에 정착지를 붙인다. `TryCreateTribeForSettlement`(정착지가 부족을
> 만들던 예전 방식)는 삭제했다. "섬기는 대상" 필드는 아직 없음.

---

## 6. 미확정 사항 ⚠️

아직 결정되지 않았다. 확정된 것처럼 가정하고 코드를 작성하지 말 것.
임시값을 쓸 경우 **한 곳에서 쉽게 바꿀 수 있게** 만들고 그 사실을 명시할 것.

- Tick 주기 (0.5초 검토 중, 2026-09-19: 지금은 유닛이 5명뿐이라 값 차이가 체감되지 않으므로 확정을 미룸 — 2개월차 "유닛 다수" 단계에서 체감 반응성 + 프로파일링으로 재검토. 실제 구현은 `JobAssignmentSystem.tickInterval` 하나뿐이라 나중에 바꿔도 비용이 적음)
- **인구 성장 방식** (2026-09-14 보류: 만족도 기반으로 매일 자동 증가시키는 시안을 코드로 짰다가, 사용자가 "인구를 늘리는 방식에 대해 아직 생각을 안 해봤다"며 되돌렸다. 재개 전 정해야 할 것 — 무엇을 조건으로 늘어나는지(만족도만? 식량 여유? 거주지 유무?), 늘어날 때 실제로 새 Human을 스폰하는지, 상한 100명 근처에서 어떻게 처리하는지)
  > ✏️ 추가 (2026-09-19, 기획안 최종본): "조건"은 여전히 미정이지만 늘어난 인구를 **어떻게 표현할지**는 방향이 생겼다 — 개별 Human을 없앨 필요 없이, 플레이어가 관리하는 단위가 개인(5명: "이 사람에게 나무를 캐라")에서 집단(20~50명: "노동력을 식량 생산에 배분하자")을 거쳐 사회(100명: "우리 사회는 농업 중심") 쪽으로 옮겨가야 한다. 상한 100명 근처 처리도 "전부 통계로 전환"이 아니라 이 관심 단위 이동의 연장선에서 다시 볼 것. 단계별 구분은 `Docs/Design/CivilizationVision.md` 6번 참고.
  > ⚠ 2026-10-07: 설계안의 단계 전환 조건(인구 ~50/150)과 씨족 "출생 시 부모 씨족 상속"이 인구 성장을 전제로 한다.
  > 씨족(M1)을 구현하기 전에 이 항목을 먼저 정해야 한다.
  > ✏️ v2 (2026-10-19): 관심 단위의 예시는 명령형("~하자")에서 **신의 관심 단위**(2번 표: 한 사람 → 누가 나를 믿는가 → 부족의 신앙 → 씨족과 신관 → 정착지 신앙률)로 바뀌었다. 조건은 여전히 미정.
- 관계도 수치 범위와 증감 규칙
- 회유의 구체적 성공 조건
- 부족 파트 종료 조건 → 임시안 생김 (2026-10-07): "잉여 지속 + 권위 기준 이상 → 사회 체제 선택". 수치는 미정
- 사회 체제 종류와 해금 조건 (임시안: 전사 추장제/씨족 연합/장로 회의/신관 통치), 국가 체제 종류와 해금 조건 (임시안: 군사 왕국/신정 국가/연합 왕국)
- 성향 증감 수치 밸런스
- 기후·지형별 건축 양식을 **플레이어가 고르는지 / 환경이 자동 결정하는지** (범위 밖이지만 방향 미정)

**추가 미확정 (2026-10-07, 설계안 9장) — 전부 ScriptableObject Config로 관리 (7번 참고)**

- 야생 식량 고갈·재생 속도, 밭 생산 주기
- 식량 종류별 부패율, 창고 밖 가중치, 저장 기술 효과
- 잉여 판정 기준, 잉여 → 권위 변환율
- 씨족 수, 씨족 권력 계산 방식
- 질병 발생 확률 요인별 가중치, 사망 확률, 지속 기간
- 도주 여지 계산 반경, 흡수/도주 비율 기준
- 공납량, 반란 확률 (M2)
- 단계 전환 조건(인구, 정착지 수, 권위)
- LOD 전환 인구 기준 (M3)
- 세율과 만족도 관계, 통치 거리 감쇠 곡선 (M4)

**v2 추가 미확정 — 신의 시스템 (2026-10-19, `GameConcept.md` 13장). 수치는 전부 Config로**

- 다른 신의 존재 여부 (없음 / AI 신 / 흔적만), 시련의 출처 (누가 신을 시험하는가) — 그 전까지는 "세계 자체의 시험"
- 신력 획득률(믿음 깊이·신도 수 대비), 개입별 비용, 성향 반대 가중치
- 믿음 증감 규칙 (예언 실현·빗나감, 무응답 감소율), 신의 소멸 조건 (믿는 자 0 지속 기간)
- 알아차림 판정 규칙, 샤먼 탄생 조건, 신의 이름 생성 규칙
- 신탁 상징 목록과 해석 테이블, 꿈으로 심을 수 있는 감정·기억·착상 목록과 각 효과
- 빙의 가능한 동물 종류, 빙의 시간, 동물 사망 시 영향
- 믿음 깊이별 시야 반경, 마음의 해상도 단계 기준 (성향을 수치/게이지/문장 중 무엇으로 보여줄지 포함)
- 숙고 시간 길이(사건 종류별), 숙고 중 자동 일시정지 여부
- 신격 상승 조건·신격별 해금, 권능 목록, 시련 목록·생성 조건·기한·보상·대가
- 신관 권력 계산, 신관 vs 왕 판정, 최종 관문 "나라의 신이 되었는가" 판정 기준
- **행동 점수 구조** — 기존 우선순위 Job 방식에 신의 가중치만 얹을지, Utility AI로 전환할지 (M0 착수 전 결정)
- **플레이어 건물 배치 유지 여부** — v2 "제거 목록"엔 없지만 3번 원칙 3과 충돌. 부족이 스스로 짓게 할지. 배회 구역 지정(`WanderAreaDesignator`)도 같은 질문

### 확정된 값

| 항목 | 값 |
|---|---|
| 월드 크기 | 200 x 200 타일 |
| 초기 시야 | 20 x 20 내외, 탐색으로 확장 — ⚠ v2: 시야 근원이 "신이 깃든 땅 + 빙의 동물 + 믿는 자"로 바뀌어 재검토 (시작 시 "신이 깃든 땅 주변 좁은 범위") |
| 시작 유닛 수 | 5명 |
| 유닛 상한 | 100명 (초과 인구는 개별 유닛 없이 통계로만 존재) — ⚠ M3 LOD 혼합 방식(첫 정착지만 개별 유닛)과 함께 재검토 |
| 타 부족 수 | 3~5개 |
| 작업 종류 | 채집 / 채광 / 운반 / 건설 (4종) — ⚠ M1 농경(밭에 유닛 배치)이 새 작업 종류가 될지 구현 시 결정 |
| 건물 종류 | 거주지 / 창고 / 작업장 (3종, 아트 변형 없음) + M1 농경용 **밭** + (v2) **성소** |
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
개인은 "몸"에 해당하는 정보만 가진다. (M1에서 추가되는 `clanId`, `Sick`도 "몸·소속" 정보로 개인에 둔다.)
(v2) **믿음**은 예외적으로 개인 값이다 — 시야·마음의 해상도·알아차림이 사람 단위로 결정되기 때문. 부족의 신앙 카테고리·섬기는 대상은 부족 레벨, LOD 이후에는 정착지 **신앙률**로 내려간다.
(v2) **동물**은 Human과 같은 데이터/뷰 분리 구조로 만든다. 빙의 중에는 동물 AI 대신 플레이어 입력이 이동을 정한다 — 사람(Human)에는 이런 입력 경로를 만들지 않는다(3번 원칙 3).

**M3 LOD 전환 방향 (2026-10-07)**: 정착지별 인구 풀(직업별 인구, 씨족 비율, 아픈 인구, 만족도) + 소수의 주요 인물(지도자, 씨족장).
첫 정착지는 개별 유닛 유지, 새 정착지부터 통계로 운영하는 **혼합 방식**. 플레이어 부족이 타 부족의 수치 방식으로
"내려가는" 구조라 3번 원칙 2(Tribe 통일)가 전제다. M1~M2 코드는 "플레이어 부족 = 반드시 개별 유닛" 가정을 새로 박아 넣지 않는다.

### 튜닝 수치 관리 (2026-10-07)

- **새로 만드는 시스템의 튜닝 수치는 ScriptableObject Config에 모은다.** 코드에 상수로 박지 않는다.
  설계안에 나오는 수치는 전부 임시값이다.
- 기존 코드의 Inspector 직렬화 필드(`WorldGenerator.foodPatchDensity` 등)는 당장 옮기지 않는다.
  해당 파일을 다른 이유로 고칠 때 함께 옮기는 것을 검토한다 — 씬에 저장된 값과 코드 기본값이 어긋나는 함정(8번 2026-09-22 참고)이 Config로 옮기면 사라진다.

### 성능

- 모든 유닛이 매 프레임 판단하지 않는다. **일정 Tick 단위로 AI 업데이트.**
- **경로를 매 Tick 재계산하지 않는다.** 목적지가 바뀔 때만 계산하고 그 사이엔 저장된 경로를 따라간다.
- **프레임당 경로 요청 처리 수를 제한한다.** 요청을 큐에 넣고 프레임당 5건 정도씩 처리.
- **유닛 활동 반경을 제한한다.** (안개가 자동으로 이 역할을 함)
- (v2) **시야는 이동한 근원만 갱신한다.** 믿는 자·빙의 동물·성소 중 위치가 바뀐 것만 다시 계산한다.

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
> ⚠ 임시 (2026-10-13 갱신): `Assets/Sprites/`의 타일 7종 + `human.png`는 여전히 placeholder이지만, 원래의 단색/체크무늬·빨간 원에서 해시 기반 노이즈 텍스처(잔디/숲바닥/자갈/바위/물결/모래 질감)와 간단한 사람 실루엣(머리+몸통+윤곽선)으로 교체했다. 사용자가 "기존 아트가 너무 허접하다"고 피드백해, AI 이미지 생성(fal.ai/OpenRouter, `generate_image`)을 시도했으나 두 provider 모두 API 키 미설정(`configured: false`)이라 대신 `ResourceOverlayManager`와 같은 절차적 코드 방식을 32x32 PNG 8장에 적용했다(Unity MCP `execute_code`로 실행, 파일만 덮어씀 — import 설정은 전혀 안 건드림). 10번 규칙("아트는 로직 완성 후")의 예외로, 로직 작업 중 사용자가 명시적으로 요청한 범위 한정 작업이다. 실제 아트(또는 AI 생성 아트로 교체)는 여전히 나중 과제.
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
> - 씬에 `FederationManager`는 연결되어 있지 않음 (`SimulationHud`는 2026-10-13 확인 결과 이미 연결돼 있었음 — 아래 참고. 그 외 — `SimulationClock`/`WorldGenerator`/`HumanManager`/`SimulationManager`/`HumanViewManager`/`HumanMovementSystem`/`JobManager`/`JobAssignmentSystem`/`TribeManager`/`SettlementManager`/`SettlementViewManager`/`ResourceOverlayManager`/`CameraController`/`WorkPriorityManager`/`WorkPriorityUI`/`WanderAreaDesignator`/`UnitSelector`/`MapInteractionModeController`/`MapModeToggleUI`/`UnitInfoUI`/`UnitCommandController` — 는 `MapInteractionTool` 오브젝트 하나로 정리되어 연결 완료, Play로 확인됨)
> - `Federation`(연방) 기능은 프로토타입 스펙(4번)에 없는 범위 밖 기능 — 씬 미연결 유지, 코드 자체는 손대지 않음
> - 안개, 도구 3단계, 인구 상한 100, 성향/신앙/권위, 이벤트 발생기, 사회 체제 선택 화면: 전부 미착수
> ✏️ 범위 변경 (2026-10-07, 문서만 — 코드 변경 없음): 완성 목표를 "부족 → 사회 체제 선택"에서 **"국가 전환(M1~M4)"**으로 넓혔다.
> 원문 `Docs/Design/StateTransitionPlan.md` 저장, 4·5·6·7·9번과 `Docs/Progress.md`를 M1~M4 기준으로 재작성. 현재 마일스톤은 **M1**.
> 설계안과 현재 코드의 차이(식량 단일 자원, 자원 재생 없음, `SimulationEvent`가 Day+Message뿐인 비구조화 로그, Config 없음 등)는
> `Docs/DevLog.md` 2026-10-07 "설계 변경" 항목에 기록.
>
> `Assets/Scripts/` 아래에 있는 코드가 실제로 어디까지 동작을 완료했는지는 사용자가 명시적으로 확인하기 전까지 이 섹션에 "완료"로 기록하지 않는다.
> `Assets/_Project/` 구조는 폐기되었다 (2026-07-25). 13번 "폴더 구조" 참고.
>
> ✅ Unity MCP 연결, `Docs/Progress.md` "M1 진행 순서" 0~1번 처리 및 Play(MCP) 확인 (2026-10-13):
> 이번 세션부터 Unity MCP로 Editor GUI를 직접 조작할 수 있게 되어(0번 갱신), Play 진입·`execute_code`로 씬 상태 직접 질의·스크린샷까지 직접 수행해 확인했다. 사용자의 육안 확인 대신 이 방식으로 검증한 것도 이 섹션의 "Play 확인" 기준으로 취급한다.
> 1. **광맥 분포 버그 수정** — `execute_code`로 `WorldGenerator.Tiles`를 순회해 통계를 낸 결과, 기본 시드(12345)에서 광석(Ore) 타일이 0개, 시드 15개 중 3개(20%)가 광석 0개였다. `oreDepositLevel`을 0.72→0.63, `orePatchDensity`를 0.2→0.35로 낮춰 재시뮬레이션(20개 시드 중 0개 맵만 광석 0개로 개선) 후 `WorldGenerator.cs` 기본값과 씬에 저장된 `Tilemap` GameObject의 `WorldGenerator` 컴포넌트 값을 둘 다 수정. 돌(Stone) 클러스터링은 78%로 이미 정상이었음.
> 2. **`SimulationHud` 씬 연결 — 이미 되어 있었음 확인** — `Canvas/SimulationHudPanel`에 이미 연결돼 있었다. 8번·`Progress.md`의 "미연결" 기록이 뒤처진 사례(2026-09-14 "교훈" 항목 참고). 위 443번째 줄 목록에서 제거함.
> 3. **구조화된 이벤트 로그** (필수 17) — `SimulationEvent`를 `Day`+`Message`에서 `Type`(`SimulationEventType` enum, 신규)/`TribeId`/`ClanId`/`HumanId`/`Choice`/`Changes`(`SimulationEventChange[]`)로 확장. `SimulationEventLog.Add`와 `SimulationManager`의 기존 호출 3곳(사람 생성/부족 결성/정착지 건설)을 새 시그니처로 이전. 씨족(`ClanId`)·선택지(`Choice`)는 해당 시스템이 없어 항상 빈 값. `SimulationHud`는 `Day`/`Message`만 읽어 수정 없이 호환됨.
> 4. **첫 Config ScriptableObject** — 7번 원칙을 처음 적용. `Assets/Scripts/Core/SimulationEventLogConfig.cs`(필드: `maxEntries`) + 인스턴스 `Assets/Config/SimulationEventLogConfig.asset`, `SimulationManager.eventLogConfig`에 연결. `Assets/Config/` 폴더 신설 — 13번 "새 최상위 폴더 금지"는 스크립트 배치 규칙이라 코드는 `Scripts/Core/`에 두고 에셋만 별도 폴더로 분리(이후 생계/부패/질병 등 다른 Config도 이곳에 쌓일 예정).
>
> 신규: `Assets/Scripts/Core/SimulationEventType.cs`, `Assets/Scripts/Core/SimulationEventLogConfig.cs`, `Assets/Config/SimulationEventLogConfig.asset`.
> 수정: `Assets/Scripts/Core/SimulationEvent.cs`, `Assets/Scripts/Core/SimulationEventLog.cs`, `Assets/Scripts/Simulation/SimulationManager.cs`, `Assets/Scripts/World/WorldGenerator.cs`(오어 기본값 2곳).
> 자세한 판단 근거는 `Docs/DevLog.md` 2026-10-13 항목 참고.
>
> ✅ 4번 스펙 14·15항 "성향 3축 + 권위" 데이터 + HUD 상시 표시, Play(MCP) 확인 (2026-10-13, 같은 세션 이어서):
> `Tribe`에 `Militancy`/`Cohesion`/`Tradition`(각 0~100, `Change*` 메서드로 클램프 변경)과 `Authority`(0 이상 누적, `AddAuthority`)를 추가했다. 아직 정복/회유/이벤트 선택지 시스템이 없어서 `Change*`를 부르는 곳이 없고, 플레이 중에는 항상 0으로 시작해 그대로다 — `execute_code`로 직접 호출해 클램프(0/100 경계) 동작만 검증했다(Mil 0→30→1000호출 결과 100, Coh 0→-50 결과 0).
> 권위는 `TribeManager.TickTribeNeeds`가 하루마다 `TraitsAuthorityConfig.AuthorityGainPerPopulationPerDay × 인구 × (만족도/100)`만큼 축적한다(5번 "획득" 경로 중 인구·만족도 비례분만 — 식량 잉여 경로는 3번 생계 구분 작업에서 추가 예정). 값이 매 틱 1 미만(소수점)이라 `Tribe` 데이터 자체에는 안 두고 `TribeManager`가 부족별로 들고 있는 `Dictionary<int,float>` 누적기에서 1 이상 모이면 정수로 반영한다. `execute_code`로 `TickTribeNeeds()`를 20회 직접 호출해 권위가 0→4로 쌓이는 것을 확인했다.
> `SimulationHud`의 부족별 줄에 `Mil/Coh/Trad/Auth`를 추가했다 — Play 중 `FindAnyObjectByType`+`GetComponentsInChildren<Text>`로 실제 렌더링된 텍스트(`"Mil 100 | Coh 0 | Trad 0 | Auth 4"`)를 직접 읽어 확인했다(스크린샷 도구가 이 세션에서는 Screen Space Overlay 캔버스를 못 잡아서 육안 대신 이 방법으로 검증).
> 첫 Config SO 패턴을 두 번째로 적용 — `TraitsAuthorityConfig`(필드: `authorityGainPerPopulationPerDay`), 인스턴스 `Assets/Config/TraitsAuthorityConfig.asset`, `TribeManager.traitsAuthorityConfig`에 연결.
> 신앙 1종(필수 14의 나머지 절반)은 "특정 사건이나 지형을 계기로 탄생"하는데 그 계기가 이벤트 발생기(필수 16)이므로 범위에서 뺐다 — `Progress.md`에 `[~]` 부분 완료로 표시.
>
> 신규: `Assets/Scripts/Society/TraitsAuthorityConfig.cs`, `Assets/Config/TraitsAuthorityConfig.asset`.
> 수정: `Assets/Scripts/Society/Tribe.cs`(필드+메서드 추가), `Assets/Scripts/Society/TribeManager.cs`(Config 필드, 권위 누적 로직), `Assets/Scripts/UI/SimulationHud.cs`(부족별 줄에 4개 수치 추가).
>
> ✅ placeholder 타일 7종 + `human.png`를 절차적 픽셀아트로 교체, Play(MCP) 확인 (2026-10-13, 같은 세션): 사용자가 "기존 아트가 너무 허접하다"고 피드백. AI 이미지 생성은 두 provider(fal.ai/OpenRouter) 모두 API 키 미설정이라 막혀서, `ResourceOverlayManager`와 같은 절차적 코드 방식(해시 노이즈+도형)을 Unity MCP `execute_code`로 한 번 실행해 `Assets/Sprites/`의 PNG 8장을 덮어썼다. import 설정(32x32/Point/PPU32/스프라이트 이름)은 전혀 안 건드려서 코드·Palette 참조 수정 없음. 10번 규칙("아트는 로직 완성 후")의 명시적 예외 — 사용자가 범위를 한정해 직접 요청함. 여전히 placeholder이며 최종 아트 아님.
>
> ✅ 4번 스펙 20·22항 "생계 구분(수렵채집/농경) + 잉여 → 권위", Play(MCP) 확인 (2026-10-13, 같은 세션 이어서, M1 진행 순서 3번):
> `Tribe.StoredGrain`(곡물, `StoredFood`=야생 식량과 분리) + `Tribe.FarmingUnlocked` 추가. `TileData.MaxFoodAmount`(재생 상한)+`GrainAmount`(밭 전용) 추가, `WorldGenerator`가 식량 희박화 필터 적용 시 `MaxFoodAmount`도 함께 0 처리.
> 야생 식량 재생: `WildFoodRegenSystem`(신규, `Tilemap` GameObject에 연결)이 `SimulationClock.DayAdvanced`마다 고갈된 타일을 `WildFoodConfig.RegenPerDay`만큼 채우고, 0→양수로 바뀌면 `ResourceOverlayManager.ShowFood`(신규 메서드)로 아이콘을 되살린다.
> 농경: `BuildingType.Farm`(건물 4번째 종류, `BuildMenuUI`에 밭 버튼 추가, `BuildingViewManager`에 고랑+작물 아이콘 추가) + `JobType.Farm`(신규) + `FarmProductionSystem`(신규, `SocietySystem`에 연결, 완공된 밭 타일마다 `FarmingConfig.GrainPerDayPerTile`만큼 매일 `TileData.GrainAmount` 채움, `MaxGrainPerTile` 상한) — 수확 자체는 기존 Job 파이프라인(`JobAssignmentSystem.HarvestJob`에 Farm 분기 추가, `TileHasResourceFor`에 `HasGrain` 추가)을 그대로 재사용해 `Tribe.StoredGrain`에 적립된다. "유닛 배치"는 "완공되면 자동 생산 + Job으로 수확"으로 단순화했다(상시 배치 유지 아님) — 기존 GatherFood/ChopWood와 동일한 패턴이라 자연스럽게 맞물림.
> 해금: `TribeManager.TickTribeNeeds`가 (야생 식량+곡물) 합산 소비로 식량 수요를 처리하고, 부족(shortage)이 발생하는 순간 `Tribe.FarmingUnlocked`를 true로 바꾸며 `TribeManager.FarmingDiscovered` 이벤트를 쏜다 — `SimulationManager`가 구독해 `SimulationEventType.GrainDiscovered`로 이벤트 로그에 남긴다. **⚠ 임시**: 진짜 "야생 곡물 발견" 이벤트는 선택지가 있어야 하는데 이벤트 발생기(필수 16)가 아직 없어서, 지금은 식량 부족 즉시 자동 해금으로 대신한다 — 이벤트 발생기가 생기면 교체해야 함.
> 잉여→권위: `TribeManager.ApplyAuthorityGain`이 (야생 식량+곡물) 합산이 인구×`TraitsAuthorityConfig.FoodSurplusMultiplier`(기본 3) 이상이면 매일 `AuthorityBonusOnSurplusPerDay`(기본 1)를 추가로 준다.
> Unity MCP `execute_code`로 전체 사이클(강제 식량 고갈→해금 확인→이벤트 로그 확인→밭 배치/완공→5일치 생산→Job 수확→`Tribe.StoredGrain` 적립 확인, 야생 식량 0→재생 확인, `BuildMenuUI` 잠금/해제 색 반영 확인)을 Play 모드에서 직접 검증함.
>
> 신규: `Assets/Scripts/World/WildFoodConfig.cs`, `Assets/Scripts/World/WildFoodRegenSystem.cs`, `Assets/Scripts/Society/FarmingConfig.cs`, `Assets/Scripts/Society/FarmProductionSystem.cs`, `Assets/Config/WildFoodConfig.asset`, `Assets/Config/FarmingConfig.asset`.
> 수정: `Tribe.cs`, `TribeManager.cs`, `TraitsAuthorityConfig.cs`, `TileData.cs`, `WorldGenerator.cs`, `JobType.cs`, `Job.cs`, `JobAssignmentSystem.cs`, `UnitCommandController.cs`, `WorkPriorityManager.cs`(+ 씬에 저장된 우선순위 목록에도 Farm 추가), `BuildingType.cs`, `BuildingViewManager.cs`, `BuildMenuUI.cs`, `SimulationEventType.cs`, `SimulationManager.cs`.
> 씬 연결: `WildFoodRegenSystem`→`Tilemap`, `FarmProductionSystem`→`SocietySystem`, 둘 다 Config 에셋 연결 완료.
>
> ✅ 4번 스펙 21항 "식량 부패", Play(MCP) 확인 (2026-10-13, 같은 세션 이어서, M1 진행 순서 4번):
> `FoodDecaySystem`(신규, `SocietySystem`에 연결)이 `SimulationClock.DayAdvanced`마다 부족별로 `Tribe.StoredFood`/`StoredGrain`을 종류별 비율(`FoodDecayConfig`: 야생 식량 5%/일, 곡물 2%/일)만큼 깎는다. "창고 밖 가중"은 완공된 `BuildingType.Warehouse`가 하나도 없으면 배율(기본 2배)을 곱하는 것으로 단순화했다 — 창고 용량/초과분 계산은 만들지 않음(지금 구조에 "용량" 개념 자체가 없어서). "저장 기술로 감소"는 도구 3단계(M1 진행 순서 5번, 아직 미착수)가 없어서 구현 안 함 — 생기면 `FoodDecayConfig`에 배율 필드를 추가해 연결.
> `PredictWildFoodDecay`/`PredictGrainDecay`는 실제로 깎지 않고 "오늘 이대로면 얼마나 깎일지"만 계산해서, `SimulationHud`의 `DecayNext -N` 표시가 실제 적용 로직과 같은 메서드를 공유한다(표시와 실제가 어긋나는 걸 원천 차단).
> Unity MCP `execute_code`로 창고 없을 때/있을 때 예측값(100 기준 야생 10→5, 곡물 4→2)과 실제 하루 경과 후 차감(100→90, 100→96)이 일치함을 확인, HUD 텍스트(`DecayNext -7`, 창고 있는 상태)도 리플렉션으로 직접 읽어 확인.
>
> 신규: `Assets/Scripts/Society/FoodDecayConfig.cs`, `Assets/Scripts/Society/FoodDecaySystem.cs`, `Assets/Config/FoodDecayConfig.asset`.
> 수정: `Assets/Scripts/UI/SimulationHud.cs`(Grain/DecayNext 표시 추가).
> 씬 연결: `FoodDecaySystem`→`SocietySystem`, Config 에셋 연결 완료.
>
> ✅ 4번 스펙 9·23항 "도구 3단계(석기→청동기→철기) + 청동기 해금 조건(작업장+식량 잉여)", Play(MCP) 확인 (2026-10-13, 같은 세션 이어서, M1 진행 순서 5번):
> `Tribe.ToolTier`(신규 `ToolTier` enum, 직선 구조) 추가. `ToolProgressionSystem`(신규, `SocietySystem`에 연결)이 하루마다 부족별로 "완공된 작업장 보유 + 식량 잉여(야생+곡물 합산이 인구×배수 이상)"를 둘 다 만족하면 다음 단계로 올린다. 작업장 없이는 식량이 아무리 많아도 절대 안 올라가는 것, 조건 만족 시 하루에 한 단계씩(여러 날 지나면 순차적으로 석기→청동기→철기) 오르는 것까지 Play로 확인했다. 철기 조건도 같은 메커니즘(더 큰 잉여 배수)을 재사용했다 — 설계안이 청동기 조건만 명시하고 철기는 "트랙 유지"라고만 돼 있어서 내린 판단.
> 효과는 지금 "작업 속도"(Tick당 진척도, `JobAssignmentSystem.ProcessWorkingHuman`이 `job.AddWork(1)` 고정값 대신 `ToolProgressionConfig.GetWorkPerTick(tribe.ToolTier)`를 쓰도록 수정 — 석기 1, 청동기 2, 철기 3) 하나만 구현했다. 설계안 3.4가 언급한 "정복 비용 요인으로서의 도구 수준"은 정복 시스템(필수 13/27) 자체가 아직 없어서 미구현 — `Tribe.ToolTier` 필드는 이미 있으니 정복 시스템을 만들 때 참조만 하면 된다.
> `SimulationEventType.ToolTierAdvanced` 추가, `ToolProgressionSystem.ToolTierAdvanced` C#이벤트를 `SimulationManager`가 구독해 이벤트 로그에 남긴다(`FarmingDiscovered`와 같은 패턴).
> ⚠ 보류: 식량 부패(바로 위 항목)의 "저장 기술로 감소"를 이 도구 단계에 연결할지는 결정 안 함 — `Docs/Progress.md` "결정이 필요한 것" 참고.
>
> 신규: `Assets/Scripts/Society/ToolTier.cs`, `Assets/Scripts/Society/ToolProgressionConfig.cs`, `Assets/Scripts/Society/ToolProgressionSystem.cs`, `Assets/Config/ToolProgressionConfig.asset`.
> 수정: `Tribe.cs`(ToolTier 필드+AdvanceToolTier), `SimulationEventType.cs`, `SimulationManager.cs`(구독+로그), `JobAssignmentSystem.cs`(작업 속도 보정), `SimulationHud.cs`(Tool 표시).
> 씬 연결: `ToolProgressionSystem`→`SocietySystem`, `JobAssignmentSystem.toolProgressionConfig` 연결 완료.
>
> ✅ 4번 스펙 16항 "이벤트 발생기(선택지+모달+자동 일시정지)", Play(MCP) 확인 (2026-10-13, 같은 세션 이어서, M1 진행 순서 6번):
> `EventQueueManager`(신규, `SimulationManager` GameObject에 연결)가 큐+자동 일시정지를 맡고, `EventModalUI`(신규, `Canvas/EventModalPanel`)가 `CurrentEvent`를 읽어 제목/설명/선택지 버튼을 코드로 그린다(WorkPriorityUI/UnitInfoUI와 같은 패턴). `Docs/Design/UIControls.md` 4번 확정 사항(자동 일시정지, 선택 후 직전 상태 복귀, 동시 발생 시 큐잉)을 그대로 구현했다.
> **범위를 의도적으로 좁혔다**: `UIControls.md`가 요구하는 F1~F4 패널, Esc 스택 매니저, Input Action Asset(Global/Camera/World/Build/Modal) 마이그레이션은 하지 않았다 — 이 프로젝트에는 아직 Space/1~3 같은 시간 제어 키 자체가 구현돼 있지 않아서(검색 결과 전무) "모달 중 키 충돌"이 생길 상황 자체가 없다. 문서가 제시한 두 방법("가장 단순한 방법" vs "확장성 있는 목표 구조") 중 전자를 택했다 — 사용자가 자리를 비운 사이 진행하면서 큰 아키텍처 결정(Input System 전면 마이그레이션)은 보류하고 돌아오면 확인받기로 함.
> 첫 실제 이벤트로 "야생 곡물 발견"을 연결했다 — `TribeManager`가 "조건 감지"(`FoodShortageDetected`, `Tribe.FarmingDiscoveryOffered`로 한 번만 발동)만 알리고, `SimulationManager`가 실제 선택지(수락/거절) 두 개짜리 `PendingEvent`를 만들어 큐에 넣는다. 수락하면 `Tribe.FarmingUnlocked=true`, 거절하면 아무 효과 없음 — 결과와 무관하게 둘 다 `SimulationEventType.GrainDiscovered`로 기록하되 `Choice` 필드("accept"/"reject")로 구분했다(이번 세션 1번 항목에서 만든 구조화 이벤트 로그의 `Choice` 필드 첫 실사용).
> Unity MCP `execute_code`로: 식량 고갈 → 모달 큐잉+자동 정지 확인 → 같은 조건 재발생해도 중복 큐잉 안 됨(가드) 확인 → 선택 시 효과 반영+클록 자동 재개+이벤트 로그 Choice 필드 확인 → `EventModalUI`의 실제 Text/Button 컴포넌트를 리플렉션으로 읽어 제목·선택지 라벨이 올바르게 렌더링됨을 확인.
>
> ⚠️ **중요한 버그 발견 및 수정 (같은 세션)**: 이 작업을 Play로 검증하다가 `SimulationClock` GameObject에 **실제 `SimulationClock` 컴포넌트가 붙어있지 않다**는 것을 발견했다 — `FindAnyObjectByType<SimulationClock>()`이 null을 반환했다. 이 때문에 `SimulationClock.DayAdvanced` 이벤트가 전혀 발생하지 않아서, 이번 세션에 만든 Tick 기반 시스템 전부(`TribeManager.TickTribeNeeds`, `FoodDecaySystem`, `FarmProductionSystem`, `WildFoodRegenSystem`, `ToolProgressionSystem`)가 **실제 플레이에서는 게임 시작 이후 단 한 번도 자동으로 동작한 적이 없었다** — 지금까지의 모든 Play 검증이 `execute_code`로 해당 시스템의 private 메서드를 리플렉션으로 직접 호출하는 방식이었기 때문에 이 문제를 가리고 있었다. 컴포넌트를 다시 붙여서 수정했고, Play 후 실시간으로 5초 만에 Day가 1→2로(이후 지켜보니 계속 정상 진행) 넘어가는 것으로 확인했다. **원인(언제·어떻게 컴포넌트가 빠졌는지)은 못 찾았다** — 이번 세션 중 `SimulationClock` GameObject를 직접 건드린 적이 없어서, 이전 세션에서 생긴 문제로 추정된다. 다음 세션 시작 시 Play로 HUD의 Day 숫자가 실제로 올라가는지 한 번 더 눈으로 확인할 것.
>
> 신규: `Assets/Scripts/Core/PendingEvent.cs`, `Assets/Scripts/Simulation/EventQueueManager.cs`, `Assets/Scripts/UI/EventModalUI.cs`.
> 수정: `Assets/Scripts/Society/TribeManager.cs`(`FarmingDiscovered`→`FoodShortageDetected`로 역할 축소, `Tribe.FarmingDiscoveryOffered` 가드), `Assets/Scripts/Society/Tribe.cs`(가드 필드), `Assets/Scripts/Simulation/SimulationManager.cs`(이벤트 구독+큐잉).
> 씬 연결: `EventQueueManager`→`SimulationManager`, `EventModalUI`→`Canvas/EventModalPanel`(신규), **`SimulationClock` 컴포넌트 복구**→`SimulationClock` GameObject.
>
> ✅ 기존 UI 6종에 공통 테마 적용, Play(MCP) 확인 (2026-10-13, 사용자 요청 — "기존 UI 창을 게임같이 깔끔하게"):
> `Assets/Scripts/UI/UITheme.cs`(신규) — 청동기 부족 문명 톤 색상 팔레트 + 둥근 모서리 패널/버튼 스프라이트를 코드로 생성(해시 기반 SDF, Bilinear 필터 — 픽셀아트 스프라이트와 달리 매끈하게 보이게 함). `SimulationHud`/`WorkPriorityUI`/`UnitInfoUI`/`BuildMenuUI`/`MapModeToggleUI`/`EventModalUI` 6개 전부 이 테마로 교체(배경 Image를 `UITheme.ApplyPanelStyle`/`ApplyButtonStyle`로, 텍스트 색을 `UITheme.TextPrimary`/`TextSecondary`/`TextAccent`/`ButtonText`로). `SimulationHud`는 섹션 헤더("현재 상황"/"부족"/"최근 사건")와 Summary 필드 한국어화도 함께 함. 10번 규칙("아트는 로직 완성 후")의 명시적 예외 — 범위를 코드 생성 UI 6개의 겉모습(패널/버튼/텍스트 색)으로만 한정했다.
> ⚠ **씬 저장값 함정 재발**: `WorkPriorityUI`/`MapModeToggleUI`/`BuildMenuUI`의 `[SerializeField] private Color selectedColor = ...` 같은 필드는 C# 기본값을 바꿔도 씬에 이미 저장된 인스턴스 값이 그대로 남아 적용이 안 된다(8번에 이미 여러 번 기록된 함정과 동일 패턴, 2026-09-22 `foodPatchDensity` 등). Play로 색이 안 바뀐 걸 보고 발견 → `manage_components.set_property`로 씬의 3개 컴포넌트에 새 색상을 직접 덮어써서 해결. **새 UI 색상 상수를 코드에서 바꿀 때마다 이 함정을 의심할 것.**
>
> ✅ 4번 스펙 3항 "경로 탐색 — A* 도입", Play(MCP) 확인 (2026-10-13, 사용자 요청 "지형에 따른 이동 제한"):
> `Assets/Scripts/World/AStarPathfinder.cs`(신규) — 4방향 A*(대각선 없음, 코너 커팅 규칙 불필요해 단순함 유지), Open list는 정렬 자료구조 대신 선형 탐색 List(맵 규모상 충분, 느려지면 이진 힙으로 교체 예정이라 주석에 남김). `HumanMovementSystem`을 직선 이동(장애물 무시) → 경로 추적으로 전환(CLAUDE.md 7번 "경로 탐색 도입 순서"의 두 번째 단계). 목적지가 바뀔 때만 재계산(`pathTargets`로 감지), 프레임당 최대 `maxPathRequestsPerFrame`(기본 5)건만 A* 실행(7번 "프레임당 경로 요청 처리 수를 제한한다" 그대로 구현) — 나머지는 큐에서 대기. `Human.Position`은 이제 경로의 각 칸에 도착할 때마다(한 칸씩) 갱신되고, 길이 없는 목적지(섬 등)는 조용히 포기(MoveTarget 해제)하도록 안전 처리. 배회(wander) 이동도 같은 경로 시스템을 타서 호수 건너편이 뽑혀도 안전하다.
> Unity MCP `execute_code`로: 물 타일을 사이에 둔 두 지점 간 A*가 돌아가는 경로(12칸, 전부 걸을 수 있는 타일)를 찾는 것, 유닛이 그 경로를 끝까지 따라가 정확히 목적지에 도착하고 그동안 단 한 번도 통행 불가 타일을 밟지 않는 것, 통행 불가 타일을 목적지로 주면 조용히 포기하고 멈추는 것을 확인했다.
> ⚠ **검증 중 발견한 테스트 환경 특성**: Unity 에디터가 포커스 없이(사람이 클릭해서 보고 있지 않은 채) MCP로만 구동되는 이 세션에서는 Play 모드의 `Update()` 틱이 고르게 돌지 않고 뭉쳐서(몰아서) 처리되는 현상이 있었다 — `Time.frameCount`가 실제 경과한 벽시계 시간과 안 맞고, 한참 멈춰있다가 한 번에 큰 `deltaTime`으로 점프하는 것처럼 보였다. 실시간 `sleep` 후 상태를 확인하는 검증 방식이 이 때문에 한동안 오해를 낳았다(유닛이 안 움직이는 버그로 착각) — 실제로는 로직이 멀쩡했고, `Update()`/`MoveHumans()`를 리플렉션으로 수백 번 직접 호출해 "여러 프레임"을 통제된 방식으로 재현하니 정상 동작이 확인됐다. **다음 세션에서 비슷하게 "분명 되는 코드인데 Play에서 안 움직인다"는 증상이 보이면, 에디터 포커스/백그라운드 틱 문제부터 의심하고 리플렉션 직접 호출로 통제된 재현을 먼저 시도할 것** — 씬 연결이나 컴포넌트 누락(SimulationClock 때처럼 진짜 버그인 경우)과는 구분해야 한다.
>
> 신규: `Assets/Scripts/UI/UITheme.cs`, `Assets/Scripts/World/AStarPathfinder.cs`.
> 수정: `SimulationHud.cs`, `WorkPriorityUI.cs`, `UnitInfoUI.cs`, `BuildMenuUI.cs`, `MapModeToggleUI.cs`, `EventModalUI.cs`(테마 적용), `HumanMovementSystem.cs`(경로 추적으로 전면 수정).
>
> ✅ Play(MCP)로 전체 플레이 확인 + 환경/UI 버그 2건 수정 (2026-10-13, 사용자 요청 "Play로 직접 플레이해서 확인하고 커밋"):
> **환경 설정 수정**: 포커스 없이 MCP로만 구동되는 이 세션에서 바로 앞 항목에 적은 "Update 틱이 불규칙하다"는 현상의 원인을 찾았다 — `PlayerSettings.runInBackground`가 꺼져 있어서 에디터 창이 포커스를 잃으면 Play 모드 프레임 갱신이 거의 멈췄다. `UnityEditor.PlayerSettings.runInBackground = true`로 프로젝트 설정에 영구 반영 — 이후로는 실시간 대기(`sleep`) 기반 검증이 정상적으로 작동한다(실제로 Day가 5초에 1일씩 실시간으로 올라가는 것, 20여 초 동안 식량이 자연스럽게 쌓이는 것, 유닛 5명이 전부 자율적으로 일하는 것을 Play로 직접 확인함). **다음 세션부터는 이 문제가 재발하지 않아야 한다.**
> **EventModalUI 레이어 순서 버그 수정**: 실제 식량 부족 상황을 만들어 이벤트 모달을 띄워보니(강제 트리거 없이 자연 상황 재현), `BuildMenuUI`/`MapModeToggleUI`가 각자 독립된 Canvas를 만드는데 `EventModalUI`는 부모 Canvas(`sortingOrder=0`)를 그대로 쓰고 있어서 같은 순서의 다른 독립 Canvas에 가려 안 보일 수 있는 구조였다(Unity의 Screen Space Overlay는 같은 sortingOrder일 때 어느 게 위로 그려질지 보장이 약함). `EventModalUI` 자신에게 `overrideSorting=true, sortingOrder=1000`인 전용 Canvas를 붙여서 항상 최상단에 뜨도록 고쳤다 — 모달이 "게임이 정지된 상태"(4번 "이벤트 자동 일시정지" 확정 사항)로 기능하려면 다른 UI에 가려지면 안 되므로 중요한 수정이다.
> ⚠ **디버깅 중 주의**: `UnityEditor.EditorApplication.QueuePlayerLoopUpdate()`를 Play 모드에서 직접 호출해봤다가 "PlayerLoop internal function has been called recursively" 엔진 레벨 에러가 발생했다 — Play를 재시작해서 해결(코드 문제 아님, 디버깅 시도의 부작용). **이 API를 Play 모드 중 수동 호출하지 말 것.**
> 이번 검증에서 스크린샷 도구가 또 한 번 Overlay 캔버스를 못 잡는 현상이 있었다(이 문서 앞쪽에 이미 기록된 것과 같은 현상) — `GetComponentsInChildren<Text>`로 직접 상태를 읽어 실제로는 정상임을 재확인했다. **스크린샷에 UI가 안 보여도 바로 버그로 단정하지 말고, 먼저 컴포넌트 상태를 코드로 직접 확인할 것.**
>
> 수정: `Assets/Scripts/UI/EventModalUI.cs`(전용 Canvas+sortingOrder 추가).
> 프로젝트 설정 변경: `ProjectSettings/ProjectSettings.asset`의 `runInBackground` → true.
>
> ✏️ **설계 변경: 컨셉 v2 "신의 시점" (2026-10-19, 문서만 — 코드 변경 없음)**:
> 사용자가 수정한 컨셉 문서 v2를 `Docs/Design/GameConcept.md`로 저장하고 **최상위 설계 기준**으로 삼았다. 플레이어는 사람에게 직접 명령하지 못하는 신이며,
> 빙의(동물)·꿈(개인)·신탁(샤먼)으로만 개입한다. 이 문서 2·3·4·5·6·7·9·10·13번, `Docs/` 전체(`StateTransitionPlan.md`/`CivilizationVision.md`/`UIControls.md`에 `▶ v2:` 주석, `Progress.md` M0 섹션 신설, `TechNotes.md` 설계 철학, `DevLog.md`)를 v2 기준으로 고쳤다. **현재 마일스톤: M0 신 PoC.**
> 위 항목들의 "Play 확인됨" 기록은 그대로 참이다 — 바뀐 것은 그 위의 플레이어 상호작용 층이다. **v2로 재작업·제거가 필요한 기존 구현**(아직 손대지 않음):
> - ⚠ `UnitCommandController`(직접 이동·채집 명령) — 제거 대상(3번 원칙 3). `UnitSelector`는 정보 보기·꿈 대상 지정용으로 재사용 가능
> - ⚠ `WorkPriorityUI`(우선순위 편집) — 제거 또는 읽기 전용. `WorkPriorityManager` 데이터는 행동 점수 구조 결정에 따라 유지/대체
> - ⚠ `EventModalUI`의 플레이어 선택지 + 자동 일시정지 — **부족의 숙고**로 재설계. `EventQueueManager` 큐는 재사용 가능
> - ⚠ "야생 곡물 발견" 수락/거절 — 꿈·빙의로 유도하는 사건(선택 시련 후보)으로 교체
> - ⚠ `Tribe.Authority` — v2에서 지도자의 자원. 지도자 시스템 전까지 부족에 둠
> - ⚠ `BuildingPlacementController`/`BuildMenuUI`(플레이어 건물 배치), `WanderAreaDesignator`(배회 구역 지정) — 유지 여부 미결정(6번)
> - ⚠ `SimulationHud`의 성향 상시 표시 — v2 "마음의 해상도"에 따라 바뀔 예정(디버그 HUD로는 유지 가능)
> 자세한 차이표와 판단 근거는 `Docs/DevLog.md` 2026-10-19 항목.

---

## 9. 마일스톤 (M0~M4)

> ✏️ 변경 (2026-10-07): "3개월 / 1·2·3개월차" 구조를 M1~M4로 교체했다. 범위 정의는 4번, 진행 체크는 `Docs/Progress.md`.
> 예전 1·2개월차에 해당하는 작업(맵·이동·작업 AI·우선순위·자원·건물)은 M1 안에 포함된다.
> ✏️ 변경 (2026-10-19): v2에 따라 M1 앞에 **M0 신 PoC**를 추가했다.

| 마일스톤 | 한 줄 목표 | 종료 시 플레이 가능한 상태 |
|---|---|---|
| **M0 신 PoC** ← 현재 | "5분 안에 누군가 나를 알아차린다" | 이름 없는 존재 → 첫 신도 |
| **M1 부족 완성** | "신이 발견되고, 부족 한 판이 사회 체제 갈림길까지 돌아간다" | 신의 발견 → 부족 성장 → 정복/흡수 → 사회 체제 갈림길 |
| **M2 추장사회** | "고른 체제로 정착지를 넓히고 수호신이 된다" | 추장사회 운영 → 정착지 확장 |
| **M3 LOD 전환** | "개별 유닛과 통계가 섞여도 끊기지 않는다" | 개별 유닛 → 통계 혼합 운영 |
| **M4 국가 전환** | "국가가 되고, 그 나라가 신을 기억하는지 읽는다" | 국가 체제 + 연대기 + 신의 이름에서 종료 |

### 마일스톤 규칙

- **각 마일스톤 끝에서 처음부터 끝까지 플레이 가능한 빌드**를 유지한다. M0 종료 빌드는 재미 가설 검증용이고, M1 종료 빌드가 처음으로 시작~결말이 있는 첫 완결 빌드다.
- 현재 마일스톤 범위를 넘는 시스템을 미리 구현하지 않는다.
- 마일스톤 종료 시 8번, `Docs/Progress.md`, `Docs/DevLog.md`를 갱신한다.

### 마일스톤 안에서 범위가 밀리면 자를 순서 (M1 기준)

> 건설 확장(자유 건설 등)·건설 연출 → 타일 아트 변형 → 동물 종류 수 → 지도자

> ✏️ v2 (2026-10-19): **안개는 자르는 목록에서 뺐다** — v2에서 시야는 "믿는 자를 통해서만 본다"는 핵심 원칙(3번 원칙 4)이 되었다. 자를 때는 v2 11장대로 타일 아트 변형, 건설 연출, 동물 종류 수부터 줄인다.

**신의 시스템, 성향 시스템, 사회 체제 갈림길, 국가 전환, 연대기는 절대 자르지 않는다.** 이 게임이 무엇인지 보여주는 부분이다.
이벤트 발생기는 이제 질병·분열·곡물 발견·계승이 모두 기대는 기반이라 자르는 목록에서 뺐다.

---

## 10. 작업 방식 규칙

1. 요청이 현재 프로토타입 목표와 관련 있는지 먼저 판단한다.
2. 범위를 불필요하게 확장하지 않는다. 내가 범위를 넓히려 하면 **구체적인 이유와 함께 제지한다.**
3. 작업을 초보자가 따라 할 수 있는 작은 단계로 나눈다.
4. 새 기능을 제안할 때는 `필수 / 여유 있으면 / 이후로 미룸` 세 단계로 분류하고,
   예상 난이도와 게임 경험에 대한 기여도도 함께 평가한다.
   추가로 "이 시스템이 문명 형성에 인과관계를 만드는가?"(환경→선택→사회 변화로 이어지는지,
   단순 수치 보너스로 끝나지 않고 다른 시스템과 연결되는지)도 함께 짚는다.
   (근거: `Docs/Design/CivilizationVision.md` 11번, 2026-09-19)
   v2(2026-10-19)부터는 "신의 개입이 **해석을 거쳐** 결과로 이어지는가? 사람에게 직접 명령하는 경로를 새로 만들고 있지 않은가?"도 함께 짚는다.
   (근거: `Docs/Design/GameConcept.md` 12장 원칙 11~14 — 이 질문에 걸리면 3번 원칙 3 위반이다)
5. 코드 수정 시 기존 코드 전체를 고려하고, 어떤 부분을 교체하는지 명확히 설명한다.
6. 파일명·클래스명·변수명은 프로젝트 전체에서 일관되게 유지한다.
7. 기록해 둘 만한 기술적 결정이나 문제 해결 과정이 있으면 따로 알려주고, 10항 규칙대로 문서에 남긴다.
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
10. **개발 기록은 두 문서로 나눠 남긴다.** (2026-10-07, 개발 철학·구현 방식·기술을 정리해 둘 수 있게)
    - **`Docs/DevLog.md` (시간순)** — 구조적 판단, 방향 전환, 문제 해결이 있을 때마다 한 항목 추가. 항목 형식:
      - **한 일** — 무엇을 만들거나 바꿨나
      - **왜 이렇게 했는가** — 설계 의도, 버린 대안과 그 이유
      - **구현 방식 / 사용 기술** — 어떤 구조·알고리즘·Unity 기능을 썼나 (해당될 때)
      - **막힌 점 / 해결** — 원인을 어떻게 찾았고 무엇으로 풀었나
      - **배운 점** — 다음에 같은 상황에서 적용할 것 (있을 때만)
    - **`Docs/TechNotes.md` (시스템별)** — 시스템이 완성(씬 연결 + Play 확인)되거나 구조가 바뀌면 해당 항목을 추가·갱신.
      템플릿: 설계 의도 / 구현 방식 / 사용 기술 / 트레이드오프·대안 / 관련 파일 / DevLog 날짜.
      DevLog는 쌓아가고, TechNotes는 **덮어써서 최신 상태**로 유지한다. 1장 "개발 철학"은 원칙이 바뀔 때만 고친다.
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
- 커밋할 때마다 "왜 이 구조를 택했는가", "무엇이 안 돼서 바꿨는가"를 한두 줄씩 개발 로그에 기록한다. (나중에 구조를 다시 손댈 때 가장 먼저 필요한 정보)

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
│   ├── TechNotes.md  (시스템별 개발 철학·구현 방식·기술 — 10번 10항 참고)
│   └── Design/
│       ├── GameConcept.md          (게임 컨셉 v2 "신의 시점" — 최상위 설계 기준, 2026-10-19)
│       ├── CivilizationVision.md   (장기 비전 기획안)
│       ├── StateTransitionPlan.md  (국가 전환까지 범위 확장 설계안, M1~M4 — 4번의 상세 명세)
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