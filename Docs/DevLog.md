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
