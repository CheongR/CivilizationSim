using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>눈에 띄는 장소 수치 (3계층 개발 세부내역 N2). ⚠ 전부 임시값.</summary>
    [CreateAssetMenu(fileName = "LandmarkConfig", menuName = "CivilizationSim/Config/Landmark")]
    public class LandmarkConfig : ScriptableObject
    {
        [Header("배치")]
        [Tooltip("맵 전체에 흩어 놓는 수.")]
        [SerializeField, Min(0)] private int worldCount = 4;
        [Tooltip("맵 전체에 놓을 때 장소끼리 떨어질 최소 거리(타일).")]
        [SerializeField, Min(1)] private int worldSpacing = 30;
        [Tooltip("시작 지점 가까이에 더 놓는 수. 사람이 닿는 범위 안에 있어야 Clue가 된다.")]
        [SerializeField, Min(0)] private int nearStartCount = 2;
        [Tooltip("시작 지점에서의 거리(타일).")]
        [SerializeField, Min(1)] private int nearStartMinDistance = 6;
        [SerializeField, Min(1)] private int nearStartMaxDistance = 12;
        [Tooltip("시작 지점 가까이에 놓을 때 장소끼리 떨어질 최소 거리(타일).")]
        [SerializeField, Min(1)] private int nearStartSpacing = 6;

        [Header("지각")]
        [Tooltip("사람이 이 거리(타일) 안에 처음 들어가면 그 장소를 본 것이다.")]
        [SerializeField, Min(1f)] private float perceptionRadius = 3f;
        [Tooltip("처음 본 장소의 Clue 눈에 띔(0~1).")]
        [SerializeField, Range(0f, 1f)] private float clueSalience = 0.6f;

        [Header("표시")]
        [SerializeField, Min(0.5f)] private float iconScale = 1.6f;
        [SerializeField] private int iconOrder = 2;
        [Tooltip("이름표 — 안개(50) 아래.")]
        [SerializeField] private int nameOrder = 25;
        [SerializeField, Min(0.05f)] private float nameWorldHeight = 0.34f;
        [SerializeField] private float nameOffsetY = 1.05f;
        [SerializeField] private Color nameColor = new Color(0.95f, 0.92f, 0.82f);
        [SerializeField] private Color nameBackground = new Color(0.1f, 0.12f, 0.15f, 0.75f);

        public int WorldCount => worldCount;
        public int WorldSpacing => worldSpacing;
        public int NearStartCount => nearStartCount;
        public int NearStartMinDistance => nearStartMinDistance;
        public int NearStartMaxDistance => nearStartMaxDistance;
        public int NearStartSpacing => nearStartSpacing;
        public float PerceptionRadius => perceptionRadius;
        public float ClueSalience => clueSalience;
        public float IconScale => iconScale;
        public int IconOrder => iconOrder;
        public int NameOrder => nameOrder;
        public float NameWorldHeight => nameWorldHeight;
        public float NameOffsetY => nameOffsetY;
        public Color NameColor => nameColor;
        public Color NameBackground => nameBackground;
    }
}
