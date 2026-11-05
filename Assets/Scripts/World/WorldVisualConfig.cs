using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 월드 표시(카메라·유닛·정착지·지형 색) 튜닝 값 — 2026-11-02 "메인 화면 가독성 개선" 작업.
    /// **전부 임시값.** 단계마다 필드가 늘어난다(1단계: 카메라 시작 위치와 배경).
    /// </summary>
    [CreateAssetMenu(fileName = "WorldVisualConfig", menuName = "CivilizationSim/Config/World Visual")]
    public class WorldVisualConfig : ScriptableObject
    {
        [Header("카메라 — 시작")]
        [Tooltip("게임 시작 때 화면 세로로 보이는 타일 수(Orthographic Size = 이 값 / 2). 24면 1080p에서 타일 하나가 45px — 부족민이 식별되는 정도.")]
        [SerializeField, Min(2f)] private float startVisibleTiles = 24f;
        [Tooltip("시작 때 플레이어 부족의 첫 정착지를 이 시간(초, 실제 시간) 안에 못 찾으면 카메라를 옮기지 않는다.")]
        [SerializeField, Min(0f)] private float startFocusTimeout = 5f;

        [Header("카메라 — 배경")]
        [Tooltip("맵 바깥과 UI 빈 곳에 보이는 색. 어두운 바다 계열이라 안개(검정)·지형과 구분된다.")]
        [SerializeField] private Color cameraBackground = new Color32(0x16, 0x20, 0x2A, 0xFF);

        [Header("부족민 — 몸 (코드로 그리는 32x32 스프라이트)")]
        [Tooltip("몸 색. 숲(#3A4F33)·풀보다 확실히 밝게.")]
        [SerializeField] private Color unitBodyColor = new Color32(0x5F, 0xB2, 0xF0, 0xFF);
        [SerializeField] private Color unitHeadColor = new Color32(0xA8, 0xDB, 0xFF, 0xFF);
        [Tooltip("몸 둘레의 어두운 외곽선.")]
        [SerializeField] private Color unitOutlineColor = new Color32(0x0B, 0x16, 0x20, 0xFF);
        [Tooltip("외곽선 두께(텍셀, 스프라이트 32px = 1칸).")]
        [SerializeField, Range(1, 3)] private int unitOutlineWidth = 2;
        [Tooltip("믿음을 나눈 사람의 몸 색(곱하기). 흰색이면 구분 없음.")]
        [SerializeField] private Color believerTint = new Color(1f, 0.95f, 0.7f);
        [Tooltip("앓는 사람의 몸 색(곱하기).")]
        [SerializeField] private Color sickTint = new Color(0.65f, 0.85f, 0.6f);

        [Header("부족민 — 발밑")]
        [Tooltip("발밑 그림자 색(알파 포함).")]
        [SerializeField] private Color unitShadowColor = new Color(0f, 0f, 0f, 0.45f);
        [Tooltip("그림자 크기(칸). 납작한 타원.")]
        [SerializeField] private Vector2 unitShadowSize = new Vector2(0.62f, 0.2f);
        [Tooltip("발밑 위치 — 칸 중심에서 아래로(칸).")]
        [SerializeField] private float unitFeetOffset = -0.4f;
        [Tooltip("선택한 유닛 발밑 링 색.")]
        [SerializeField] private Color selectionRingColor = new Color32(0xA8, 0xDB, 0xFF, 0xFF);
        [Tooltip("선택 링 크기(칸).")]
        [SerializeField] private Vector2 selectionRingSize = new Vector2(0.9f, 0.34f);

        [Header("지도자 표시 — 별 + 이름표")]
        [SerializeField] private Color leaderStarColor = new Color32(0xFF, 0xD8, 0x6B, 0xFF);
        [Tooltip("이름표 배경(어두운 알약 모양).")]
        [SerializeField] private Color nameplateBackground = new Color32(0x0E, 0x10, 0x13, 0xD9);
        [SerializeField] private Color nameplateTextColor = new Color32(0xE8, 0xE6, 0xE1, 0xFF);
        [Tooltip("이름표 글자 크기 — 1080p·시작 줌에서의 픽셀 크기(줌을 바꾸면 월드와 함께 커지고 작아진다).")]
        [SerializeField, Min(6)] private int nameplateFontPixels = 12;
        [Tooltip("이름표 중심 높이 — 칸 중심에서 위로(칸).")]
        [SerializeField] private float nameplateOffsetY = 0.95f;

        [Header("정착지 — 모닥불 + 이름표 + 정착 범위")]
        [Tooltip("정착지 이름표 글자 크기 — 1080p·시작 줌 기준 픽셀.")]
        [SerializeField, Min(6)] private int settlementNameFontPixels = 14;
        [SerializeField] private float settlementNameOffsetY = 0.85f;
        [Tooltip("정착 범위 점선 원 색(알파 포함). 범위 = SettlementManager의 정착지 건설 반경(사용자 결정 2026-11-02).")]
        [SerializeField] private Color settlementRangeColor = new Color(0.85f, 0.87f, 0.9f, 0.2f);

        [Header("적대 동물 — 붉은 링 + 이름표")]
        [Tooltip("적대 동물로 표시할 종. ⚠ 임시: 종으로만 정한다(위기 무리가 아닌 늑대도 표시됨).")]
        [SerializeField] private CivilizationSim.Unit.AnimalShape[] hostileShapes = { CivilizationSim.Unit.AnimalShape.Wolf };
        [SerializeField] private Color hostileRingColor = new Color32(0xE5, 0x67, 0x5A, 0xFF);
        [SerializeField] private Vector2 hostileRingSize = new Vector2(1.0f, 0.38f);
        [SerializeField] private Color hostileNameColor = new Color32(0xF0, 0x83, 0x77, 0xFF);
        [SerializeField, Min(6)] private int hostileNameFontPixels = 12;
        [SerializeField] private float hostileNameOffsetY = 0.8f;
        [Tooltip("플레이어가 빙의한 짐승은 HuntSignViewManager의 금빛 고리가 보이므로, 빙의 중일 때와 빙의가 끝난 뒤 이 시간(초) 동안 붉은 링을 숨긴다.")]
        [SerializeField, Min(0f)] private float hostileRingHideAfterPossess = 6f;

        [Header("지형 색 — 코드로 그리는 32x32 타일 (4단계)")]
        [Tooltip("켜면 WorldGenerator가 원래 tile_*.png 대신 아래 색으로 만든 타일을 깐다.")]
        [SerializeField] private bool useStyledTerrain = true;
        [Tooltip("풀(평원). 채도·밝기를 낮춰 유닛·정착지보다 먼저 눈에 들어오지 않게.")]
        [SerializeField] private Color plainColor = new Color32(0x56, 0x6C, 0x46, 0xFF);
        [Tooltip("숲 바닥(나무 아이콘은 자원 타일맵이 위에 그린다). 풀과 밝기 차이를 좁힘.")]
        [SerializeField] private Color forestColor = new Color32(0x3A, 0x4F, 0x33, 0xFF);
        [SerializeField] private Color hillColor = new Color32(0x6A, 0x6A, 0x4E, 0xFF);
        [SerializeField] private Color mountainColor = new Color32(0x67, 0x64, 0x60, 0xFF);
        [SerializeField] private Color waterColor = new Color32(0x3F, 0x6A, 0x86, 0xFF);
        [SerializeField] private Color riverColor = new Color32(0x48, 0x76, 0x92, 0xFF);
        [SerializeField] private Color coastColor = new Color32(0x8A, 0x84, 0x62, 0xFF);
        [Tooltip("타일 안 픽셀 노이즈의 밝기 폭(±). 0이면 단색. 원래 PNG는 대비가 커서 지형이 먼저 눈에 띄었다.")]
        [SerializeField, Range(0f, 0.3f)] private float terrainNoise = 0.05f;

        public bool UseStyledTerrain => useStyledTerrain;
        public float TerrainNoise => terrainNoise;

        public Color GetTerrainColor(TileType type)
        {
            switch (type)
            {
                case TileType.Forest: return forestColor;
                case TileType.Hill: return hillColor;
                case TileType.Mountain: return mountainColor;
                case TileType.Water: return waterColor;
                case TileType.River: return riverColor;
                case TileType.Coast: return coastColor;
                default: return plainColor;
            }
        }

        public float StartOrthographicSize => startVisibleTiles * 0.5f;
        public float SettlementNameWorldHeight => PixelsToWorld(settlementNameFontPixels);
        public float SettlementNameOffsetY => settlementNameOffsetY;
        public Color SettlementRangeColor => settlementRangeColor;
        public Color HostileRingColor => hostileRingColor;
        public Vector2 HostileRingSize => hostileRingSize;
        public Color HostileNameColor => hostileNameColor;
        public float HostileNameWorldHeight => PixelsToWorld(hostileNameFontPixels);
        public float HostileNameOffsetY => hostileNameOffsetY;
        public float HostileRingHideAfterPossess => hostileRingHideAfterPossess;

        public bool IsHostile(CivilizationSim.Unit.AnimalShape shape)
        {
            for (int i = 0; i < hostileShapes.Length; i++)
            {
                if (hostileShapes[i] == shape)
                {
                    return true;
                }
            }

            return false;
        }
        public float StartFocusTimeout => startFocusTimeout;
        public Color CameraBackground => cameraBackground;

        public Color UnitBodyColor => unitBodyColor;
        public Color UnitHeadColor => unitHeadColor;
        public Color UnitOutlineColor => unitOutlineColor;
        public int UnitOutlineWidth => unitOutlineWidth;
        public Color BelieverTint => believerTint;
        public Color SickTint => sickTint;
        public Color UnitShadowColor => unitShadowColor;
        public Vector2 UnitShadowSize => unitShadowSize;
        public float UnitFeetOffset => unitFeetOffset;
        public Color SelectionRingColor => selectionRingColor;
        public Vector2 SelectionRingSize => selectionRingSize;
        public Color LeaderStarColor => leaderStarColor;
        public Color NameplateBackground => nameplateBackground;
        public Color NameplateTextColor => nameplateTextColor;
        public float NameplateOffsetY => nameplateOffsetY;

        /// <summary>1080p·시작 줌 기준 픽셀 크기를 월드 단위(칸)로 — 월드에 붙는 글자·아이콘 크기를 화면 픽셀로 정할 때 쓴다.</summary>
        public float PixelsToWorld(float pixels)
        {
            return pixels * startVisibleTiles / 1080f;
        }

        public float NameplateWorldHeight => PixelsToWorld(nameplateFontPixels);
    }
}
