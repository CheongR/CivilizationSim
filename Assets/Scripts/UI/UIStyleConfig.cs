using UnityEngine;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 모든 코드 생성 UI 패널이 같이 쓰는 스타일 값(UIControls.md 2.1 디자인 원칙) — 2026-11-02 "메인 화면 가독성 개선" 5단계.
    /// **전부 임시값**(사용자 작업 지시의 초안값). UITheme이 이 값을 읽는다 — 씬의 UIStyleProvider가 시작할 때 연결한다.
    /// 연결이 없으면 이 클래스의 기본값(아래 초기값)을 쓴다.
    /// 글자 크기는 1920x1080 기준(Canvas Scaler = Scale With Screen Size, 기준 1920x1080).
    /// </summary>
    [CreateAssetMenu(fileName = "UIStyleConfig", menuName = "CivilizationSim/Config/UI Style")]
    public class UIStyleConfig : ScriptableObject
    {
        [Header("글꼴")]
        [Tooltip("본문 글꼴. 비어 있으면 Unity 기본 글꼴을 쓴다.")]
        public Font font;
        [Tooltip("굵은 글자 역할(제목·값)에 쓰는 글꼴. 비어 있으면 본문 글꼴을 굵게 그린다.")]
        public Font boldFont;
        [Tooltip("패널 제목·큰 알림에 쓰는 글꼴. 비어 있으면 굵은 글꼴을 쓴다.")]
        public Font titleFont;

        [Header("배경")]
        [Tooltip("늘 떠 있는 패널 배경(부족 현황·사건 정보·개입 바·기록창·미니맵 등). 글자 뒤로 지형이 비치지 않을 만큼 불투명하게.")]
        public Color panelBackground = new Color32(0x1C, 0x18, 0x14, 0xF0);
        [Tooltip("위 띠·묶음 머리 칸·큰 알림 배경.")]
        public Color stripBackground = new Color32(0x17, 0x13, 0x10, 0xF5);
        [Tooltip("위 띠 아래 1px 선.")]
        public Color stripBottomLine = new Color32(0x4A, 0x3C, 0x2A, 0xFF);
        [Tooltip("고르기 창·모달(갈림길·게임 오버 등) 배경.")]
        public Color modalBackground = new Color32(0x1C, 0x18, 0x14, 0xFA);
        [Tooltip("패널 테두리(1px).")]
        public Color panelBorder = new Color32(0x5C, 0x4A, 0x33, 0xFF);
        [Min(0)] public int borderWidth = 2;

        [Header("모서리 반지름(px)")]
        [Min(0)] public int panelRadius = 4;
        [Min(0)] public int buttonRadius = 3;
        [Min(0)] public int chipRadius = 2;

        [Header("여백(px)")]
        [Tooltip("패널 안쪽 여백.")]
        [Min(0)] public float panelPadding = 16f;
        [Tooltip("화면 가장자리에서 패널까지.")]
        [Min(0)] public float screenEdge = 16f;
        [Tooltip("행 간격.")]
        [Min(0)] public float rowSpacing = 8f;
        [Tooltip("세로로 쌓은 패널 사이.")]
        [Min(0)] public float panelGap = 8f;

        [Header("글자 크기(1080p 기준 px)")]
        [Tooltip("잠깐 뜨는 큰 알림·위기 제목·모달 제목.")]
        [Min(6)] public int headlineSize = 20;
        [Tooltip("패널 제목.")]
        [Min(6)] public int titleSize = 18;
        [Tooltip("위 띠 값·중요한 수치.")]
        [Min(6)] public int valueSize = 18;
        [Tooltip("본문.")]
        [Min(6)] public int bodySize = 14;
        [Tooltip("라벨·보조.")]
        [Min(6)] public int captionSize = 12;
        [Tooltip("강조 숫자(시련 남은 날 등).")]
        [Min(6)] public int emphasisSize = 30;
        [Tooltip("설명문 줄 간격(배수).")]
        [Min(1f)] public float descriptionLineSpacing = 1.5f;

        [Header("글자색")]
        [Tooltip("강조 — 제목·값.")]
        public Color textStrong = new Color32(0xF2, 0xE8, 0xD5, 0xFF);
        [Tooltip("본문.")]
        public Color textBody = new Color32(0xD6, 0xCB, 0xB6, 0xFF);
        [Tooltip("라벨·보조.")]
        public Color textLabel = new Color32(0xA3, 0x98, 0x80, 0xFF);
        [Tooltip("비활성(잠긴 버튼 등).")]
        public Color textDisabled = new Color32(0x7A, 0x70, 0x5F, 0xFF);

        [Header("의미 색")]
        [Tooltip("플레이어·믿음 — 테두리·아이콘. 플레이어·믿음 관련 정보에만.")]
        public Color divineBorder = new Color32(0xE0, 0xA9, 0x5B, 0xFF);
        [Tooltip("플레이어·믿음 — 값·제목 글자.")]
        public Color divineValue = new Color32(0xF0, 0xC2, 0x7E, 0xFF);
        [Tooltip("경고.")]
        public Color warning = new Color32(0xE9, 0xCB, 0x5C, 0xFF);
        [Tooltip("위험·감소 — 막대·테두리.")]
        public Color danger = new Color32(0xE5, 0x67, 0x5A, 0xFF);
        [Tooltip("위험·감소 — 글자.")]
        public Color dangerText = new Color32(0xF0, 0x83, 0x77, 0xFF);
        [Tooltip("증가.")]
        public Color gain = new Color32(0x8F, 0xD8, 0x9A, 0xFF);

        [Header("위 띠")]
        [Tooltip("위 띠 높이(px). 띠 아래 패널들이 이만큼 내려간다.")]
        [Min(20)] public float topBarHeight = 54f;
        [Tooltip("위 띠 묶음 사이 세로 구분선.")]
        public Color topBarDivider = new Color32(0x40, 0x35, 0x2A, 0xFF);
        [Tooltip("위 띠 라벨 글자 크기(px). 값은 valueSize.")]
        [Min(6)] public int topBarLabelSize = 14;

        [Header("미니맵 (10단계)")]
        [Tooltip("미니맵 박스 크기(px).")]
        [Min(64f)] public float minimapSize = 240f;
        [Tooltip("탐색한 땅 둘레에 남기는 여백(타일). 미니맵은 탐색한 범위를 채우도록 확대된다.")]
        [Min(0f)] public float minimapMargin = 6f;
        [Tooltip("미니맵이 보여 주는 최소 범위(타일) — 이보다 더 확대하지 않는다.")]
        [Min(8f)] public float minimapMinTiles = 48f;

        [Header("부족 현황 — 내부 수치를 단계 문구로 (6단계, 임시 구간)")]
        [Tooltip("만족·결속 등 0~100 값: 이 값 미만이면 1단계(낮음/약함).")]
        public float statLowBelow = 33.4f;
        [Tooltip("이 값 이상이면 3단계(높음/강함). 그 사이는 보통.")]
        public float statHighFrom = 66.7f;
        [Tooltip("지도자 권위는 상한이 없다 — 0~이 값을 3등분한다(갈림길 조건 10 기준, 사용자 결정 2026-11-02). 넘으면 '높음'.")]
        [Min(0.1f)] public float authorityScale = 10f;
        [Tooltip("씨족 불만이 이 값 이상이면 경고 줄을 띄운다(분열 기준 60보다 앞서 알림).")]
        public float clanDiscontentWarning = 40f;
        [Tooltip("경고 줄 배경 알파.")]
        [Range(0f, 1f)] public float warningBackgroundAlpha = 0.12f;

        [Header("버튼")]
        public Color buttonNormal = new Color32(0x2A, 0x23, 0x1B, 0xFF);
        [Tooltip("선택 중(빙의 대상 고르기 등) — 밝은 배경.")]
        public Color buttonSelected = new Color32(0x4A, 0x3A, 0x22, 0xFF);
        [Tooltip("잠김 — 더 어둡게.")]
        public Color buttonLocked = new Color32(0x1F, 0x1A, 0x15, 0xFF);
        [Tooltip("사용 가능한 개입 버튼의 금빛 테두리.")]
        public Color buttonAvailableBorder = new Color32(0xA0, 0x7A, 0x44, 0xFF);
        [Tooltip("시간 버튼처럼 '지금 선택된 칸'의 배경.")]
        public Color toggleActive = new Color32(0x5A, 0x48, 0x30, 0xFF);
    }
}
