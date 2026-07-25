# CivilizationSim

부족 → 도시 → 국가로 이어지는 인류사 발전을 재연하는 2D 문명 시뮬레이션 게임 (개인 포트폴리오 프로젝트).

## Unity 버전

`6000.5.2f1`

## 실행 방법

1. 저장소를 Clone한다.
2. Unity Hub에서 "프로젝트 추가" → Clone한 폴더를 선택해 연다.
3. Unity가 자동으로 지정된 에디터 버전을 설치하거나 찾도록 한다.

## 현재 개발 단계

프로젝트 폴더 구조 및 Git 설정 초기화 단계.

## 폴더 구조 요약

```
Assets/_Project/
├── Art/          # 스프라이트 등 아트 리소스 (Tiles, Units, Buildings, Nodes, UI)
├── Data/         # ScriptableObject 등 데이터 에셋
├── Prefabs/      # 프리팹 (Units, Buildings, Nodes, UI)
├── Scenes/       # 씬 파일
├── Scripts/      # C# 스크립트 (Core, World, Units, Jobs, Tribes, GameEvents, UI, DevTools)
└── Tilemaps/     # 타일맵 관련 에셋

Docs/
├── Design/       # 기획 문서
└── DevLog.md     # 개발 로그
```
