# 개발 로그

## 2026-07-25 — 프로젝트 폴더 구조 및 Git 설정 초기화
**한 일:**
`Assets/_Project` 아래에 Art / Data / Prefabs / Scenes / Scripts / Tilemaps 폴더 트리를 만들고, `Docs/` 폴더와 `.gitignore`, `.gitattributes`, `README.md`를 정비했다.

**왜 이렇게 했는가:**
Unity 프로젝트가 커지기 전에 파일이 놓일 자리를 미리 정해두면 이후 스크립트·아트를 추가할 때 위치 고민 없이 바로 작업할 수 있다. 서드파티 에셋과 내 코드를 구분하기 위해 `_Project`로 감쌌고, `Resources` 폴더는 Unity가 빌드에 강제 포함시키므로 피하고 대신 `Nodes`를 사용했다.

**막힌 점 / 해결:**
