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
