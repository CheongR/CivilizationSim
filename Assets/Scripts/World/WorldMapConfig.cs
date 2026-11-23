using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 세계 지도(HexWorld)와 정찰·이주(WorldMapSystem)의 값. 전부 임시값 —
    /// 세계 지도의 칸 수와 두 지도를 오가는 방식은 재설계 계획 5장의 남은 결정이다(Docs/Progress.md 확인 목록).
    /// </summary>
    [CreateAssetMenu(fileName = "WorldMapConfig", menuName = "CivilizationSim/Config/World Map")]
    public class WorldMapConfig : ScriptableObject
    {
        [Tooltip("세계 시드. 같은 값이면 같은 세계가 나온다.")]
        [SerializeField] private int worldSeed = 2026;
        [SerializeField] private HexWorld.Settings world = new HexWorld.Settings();

        [Header("살피기 (이웃 타일)")]
        [Tooltip("이웃 타일을 살피고 돌아오는 데 걸리는 날수(임시값).")]
        [SerializeField, Min(1)] private int scoutDays = 6;

        [Header("먼 땅으로 떠나기")]
        [Tooltip("떠날 때 한 사람이 들고 가는 양(임시값).")]
        [SerializeField, Min(0)] private int carryPerPerson = 20;
        [Tooltip("떠나는 무리의 최소 사람 수(임시값) — 정착지를 세우려면 셋은 있어야 한다.")]
        [SerializeField, Min(1)] private int minMigrants = 3;
        [Tooltip("일부만 떠날 때 떠나는 사람의 비율(임시값).")]
        [SerializeField, Range(0.1f, 0.9f)] private float splitShare = 0.5f;
        [Tooltip("옮겨 가는 데 걸리는 날수(임시값) — 새 땅에 닿았을 때 날짜가 이만큼 지나 있다.")]
        [SerializeField, Min(0)] private int travelDays = 10;

        [Header("남은 갈래")]
        [Tooltip("남은 갈래가 한 해에 느는 비율(임시값).")]
        [SerializeField, Min(0f)] private float leftBandGrowth = 0.03f;
        [Tooltip("남은 갈래의 사람 수 상한에 곱하는 값 — 상한 = 연 강수(mm) × 이 값(임시값).")]
        [SerializeField, Min(0f)] private float leftBandCapacityPerMm = 0.02f;

        [Header("돌아온 땅 (두 지도 잇기)")]
        [Tooltip("떠났다 돌아온 땅을 따라잡을 때 돌리는 해의 상한(임시값) — 넘으면 그만큼만 돌린다. 땅을 다시 만드는 동안 한꺼번에 돈다.")]
        [SerializeField, Min(0)] private int maxCatchUpYears = 200;

        public int WorldSeed => worldSeed;
        public HexWorld.Settings World => world;
        public int ScoutDays => scoutDays;
        public int CarryPerPerson => carryPerPerson;
        public int MinMigrants => minMigrants;
        public float SplitShare => splitShare;
        public int TravelDays => travelDays;
        public float LeftBandGrowth => leftBandGrowth;
        public float LeftBandCapacityPerMm => leftBandCapacityPerMm;
        public int MaxCatchUpYears => maxCatchUpYears;
    }
}
