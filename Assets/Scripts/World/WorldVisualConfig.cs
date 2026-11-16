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
        [Tooltip("몸 바탕색. 밝은 회색으로 굽고 화면에서 부족 색(tribeColors)을 곱해 칠한다 — 부족이 다르면 몸 색이 다르다.")]
        [SerializeField] private Color unitBodyColor = new Color(0.82f, 0.82f, 0.82f);
        [Tooltip("머리 바탕색. 몸보다 밝게 — 부족 색을 곱하면 머리가 조금 더 밝게 보인다.")]
        [SerializeField] private Color unitHeadColor = new Color(1f, 1f, 1f);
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

        [Header("부족 색 — 부족이 다르면 색으로 바로 구분한다(사람 몸, 정착지 범위 원·이름표, 이웃 부족 표시, 건물)")]
        [Tooltip("부족 id 순서로 돌려 쓴다. 풀·숲(초록)과 겹치지 않는 색으로. 앞 다섯은 TribeManager 기본 이름(Blue Forest·Red River·Stone Hill·Green Plain·Dawn Coast)에 맞췄다.")]
        [SerializeField] private Color[] tribeColors =
        {
            new Color(0.27f, 0.55f, 0.95f), // 파랑 — Blue Forest
            new Color(0.93f, 0.33f, 0.27f), // 빨강 — Red River
            new Color(0.95f, 0.95f, 0.95f), // 흰색(돌빛) — Stone Hill
            new Color(0.98f, 0.80f, 0.25f), // 노랑 — Green Plain(초록은 풀과 겹쳐서)
            new Color(0.98f, 0.55f, 0.18f), // 주황 — Dawn Coast
            new Color(0.68f, 0.38f, 0.88f), // 보라
            new Color(0.25f, 0.85f, 0.88f), // 하늘
            new Color(0.95f, 0.48f, 0.75f), // 분홍
        };
        [Tooltip("정착 범위 원의 부족 색 불투명도.")]
        [SerializeField, Range(0f, 1f)] private float tribeRangeAlpha = 0.45f;
        [Tooltip("건물에 부족 색을 섞는 정도(0 = 원래 색).")]
        [SerializeField, Range(0f, 1f)] private float tribeBuildingTint = 0.35f;

        [Header("특이 개체(영묘한 짐승) — 둘레 빛")]
        [Tooltip("빛이 숨 쉬듯 바뀌는 불투명도의 아래·위 끝. 낮을수록 은은하다.")]
        [SerializeField, Range(0f, 1f)] private float sacredGlowAlphaMin = 0.1f;
        [SerializeField, Range(0f, 1f)] private float sacredGlowAlphaMax = 0.25f;

        [Header("적대 동물 — 붉은 링 + 이름표")]
        [Tooltip("종의 위험도(AnimalSpecies.Danger)가 이 값 이상이면 적대 동물로 표시한다. ⚠ 임시: 종으로만 정한다(위기 무리가 아닌 늑대도 표시됨).")]
        [SerializeField, Range(0f, 1f)] private float hostileMinDanger = 0.5f;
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
        [Tooltip("습지 — 물이 자주 고이는 땅. 물과 풀 사이의 청록.")]
        [SerializeField] private Color wetlandColor = new Color32(0x3E, 0x62, 0x58, 0xFF);
        [Tooltip("범람원 — 큰물 때 강이 넘치는 땅. 풀보다 밝고 누런 초록.")]
        [SerializeField] private Color floodplainColor = new Color32(0x72, 0x82, 0x4A, 0xFF);
        [Tooltip("덤불 — 풀과 숲 사이.")]
        [SerializeField] private Color shrubColor = new Color32(0x48, 0x5E, 0x3C, 0xFF);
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
                case TileType.Wetland: return wetlandColor;
                case TileType.Floodplain: return floodplainColor;
                case TileType.Shrub: return shrubColor;
                default: return plainColor;
            }
        }

        public float StartOrthographicSize => startVisibleTiles * 0.5f;
        public float SettlementNameWorldHeight => PixelsToWorld(settlementNameFontPixels);
        public float SettlementNameOffsetY => settlementNameOffsetY;
        public Color SettlementRangeColor => settlementRangeColor;
        public float TribeRangeAlpha => tribeRangeAlpha;
        public float SacredGlowAlphaMin => sacredGlowAlphaMin;
        public float SacredGlowAlphaMax => sacredGlowAlphaMax;
        public float TribeBuildingTint => tribeBuildingTint;

        /// <summary>부족의 색(불투명). 부족 id 순서로 색표를 돌려 쓴다.</summary>
        public Color GetTribeColor(int tribeId)
        {
            if (tribeColors == null || tribeColors.Length == 0 || tribeId < 0)
            {
                return Color.white;
            }

            Color color = tribeColors[tribeId % tribeColors.Length];
            color.a = 1f;
            return color;
        }
        public Color HostileRingColor => hostileRingColor;
        public Vector2 HostileRingSize => hostileRingSize;
        public Color HostileNameColor => hostileNameColor;
        public float HostileNameWorldHeight => PixelsToWorld(hostileNameFontPixels);
        public float HostileNameOffsetY => hostileNameOffsetY;
        public float HostileRingHideAfterPossess => hostileRingHideAfterPossess;

        public bool IsHostile(float danger) => danger >= hostileMinDanger;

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
