using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CivilizationSim.World
{
public class WorldGenerator : MonoBehaviour
{
    [Header("Map")]
    [SerializeField] private Tilemap targetTilemap;
    [SerializeField] private Vector3Int origin = Vector3Int.zero;
    [SerializeField, Min(1)] private int width = 100;
    [SerializeField, Min(1)] private int height = 100;
    [SerializeField] private int seed = 12345;
    [Tooltip("세계 지도 설정. 비워 두면 세계 지도 없이 씬의 시드와 기준 기후로만 지형 지도를 만든다.")]
    [SerializeField] private WorldMapConfig worldMapConfig;
    [SerializeField] private bool generateOnStart = true;
    [SerializeField] private bool clearBeforeGenerate = true;

    [Header("Terrain")]
    [SerializeField, Min(0.01f)] private float elevationScale = 5f;
    [SerializeField, Range(0f, 1f)] private float waterLevel = 0.36f;
    [SerializeField, Range(0f, 1f)] private float hillLevel = 0.65f;
    [SerializeField, Range(0f, 1f)] private float mountainLevel = 0.82f;
    [SerializeField, Range(0f, 1f)] private float forestLevel = 0.64f;
    [SerializeField, Min(0.01f)] private float forestScale = 8f;
    [SerializeField, Min(0)] private int riverCount = 4;
    [Tooltip("숲 타일 중 실제로 나무(WoodAmount>0)가 생기는 비율. 나머지 숲 타일은 나무 없이 빈 숲 바닥이 된다.")]
    [SerializeField, Range(0f, 1f)] private float forestTreeDensity = 0.35f;
    [Tooltip("식량이 있는 지형(평원/숲/해안/언덕) 중 실제로 식량(FoodAmount>0)이 남는 비율. 너무 높으면(모든 칸에 식량) 유닛이 채집할 때마다 바로 옆 칸만 오가서 한 칸씩만 움직이는 것처럼 보이고, 식량이 지형 4종에 걸쳐 있다 보니 맵 전체가 식량 천지로 보이기도 한다(2026-09-22 사용자 리포트로 0.4→0.18).")]
    [SerializeField, Range(0f, 1f)] private float foodPatchDensity = 0.18f;
    [Tooltip("돌/광석 광맥이 뭉치는 정도. 숲(forestScale)과 같은 개념 — 값이 작을수록 광맥이 큼직하게 몇 군데 뭉치고, 클수록 잘게 흩어진다.")]
    [SerializeField, Min(0.01f)] private float mineralScale = 10f;
    [Tooltip("언덕 중 이 노이즈 값 이상인 영역에만 돌 광맥이 생긴다. 낮을수록 돌이 흔해진다.")]
    [SerializeField, Range(0f, 1f)] private float stoneDepositLevel = 0.55f;
    [Tooltip("돌보다 더 높은(= 더 좁은) 영역에서만 광석이 생긴다 — 돌 광맥 중 '노다지'인 곳에만 광석도 섞여 있는 느낌.")]
    [SerializeField, Range(0f, 1f)] private float oreDepositLevel = 0.63f;
    [Tooltip("돌 광맥 영역 안에서도 실제로 돌(StoneAmount>0)이 남는 타일 비율 — 광맥이 꽉 찬 덩어리가 아니라 듬성듬성해 보이게 한다.")]
    [SerializeField, Range(0f, 1f)] private float stonePatchDensity = 0.5f;
    [Tooltip("광석 광맥 영역 안에서도 실제로 광석(OreAmount>0)이 남는 타일 비율.")]
    [SerializeField, Range(0f, 1f)] private float orePatchDensity = 0.35f;

    [Header("Tile Assets")]
    [SerializeField] private TileBase plainTile = null;
    [SerializeField] private TileBase forestTile = null;
    [SerializeField] private TileBase hillTile = null;
    [SerializeField] private TileBase mountainTile = null;
    [SerializeField] private TileBase waterTile = null;
    [SerializeField] private TileBase riverTile = null;
    [SerializeField] private TileBase coastTile = null;
    [Tooltip("2026-11-02 가독성 개선: 연결하고 UseStyledTerrain이 켜져 있으면 위 타일 대신 config 색으로 코드에서 만든 타일을 깐다.")]
    [SerializeField] private WorldVisualConfig visualConfig;
    private readonly Dictionary<TileType, TileBase> styledTiles = new Dictionary<TileType, TileBase>();

    [Header("눈에 띄는 장소 (N2)")]
    [Tooltip("비어 있으면 장소를 만들지 않는다.")]
    [SerializeField] private LandmarkConfig landmarkConfig;

    [Header("지역 코어 (재설계 계획 R1)")]
    [Tooltip("연결하면 땅을 지역 코어(물 흐름·토양 수분·식생)에서 만든다 — 위 Terrain의 고도·강·숲 값은 쓰이지 않는다. 비어 있으면 예전의 노이즈 지형을 쓴다.")]
    [SerializeField] private RegionCoreConfig regionCoreConfig;

    private RegionSimulation region;
    private bool[] regionMountain = Array.Empty<bool>();
    /// <summary>세계 타일의 기반암이 돌(x)·광석(y) 광맥 기준에 더하는 값. 시작 타일은 0.</summary>
    private Vector2 depositShift;
    /// <summary>세계 타일의 지형 종류에 따른 기복 배율(시작 타일 1). 산의 비율에도 곱한다.</summary>
    private float reliefFactor = 1f;

    /// <summary>이 지형 지도의 지역 코어. regionCoreConfig가 비어 있으면 null.</summary>
    public RegionSimulation Region => region;
    /// <summary>지형이 만들어지거나 바뀔 때마다 오른다 — 미니맵처럼 지형을 미리 그려 둔 쪽이 다시 그릴 때를 안다.</summary>
    public int TerrainVersion { get; private set; }
    /// <summary>한 칸의 타일 종류가 바뀌었다(해 넘김의 식생 변화, 벌목). 나무 아이콘처럼 칸마다 그려 둔 쪽이 그 칸만 고친다.</summary>
    public event Action<Vector2Int> TileTerrainChanged;
    /// <summary>
    /// 지역 코어의 사전 실행이 끝났다 — 타일을 칠하기 전이다. 떠났다 돌아온 땅이면 여기서 기록을 덮고 흐른 해만큼 돌린다(WorldMapSystem).
    /// </summary>
    public event Action<RegionSimulation> RegionPrerunDone;

    private TileType[] generatedTiles = Array.Empty<TileType>();
    private TileData[] generatedTileData = Array.Empty<TileData>();
    private readonly List<Landmark> landmarks = new List<Landmark>();
    private System.Random landmarkRandom;

    public IReadOnlyList<Landmark> Landmarks => landmarks;
    public LandmarkConfig LandmarkConfig => landmarkConfig;
    /// <summary>장소가 늘거나 이름이 바뀔 때마다 오른다 — 표시가 다시 그릴 때를 안다.</summary>
    public int LandmarksVersion { get; private set; }

    public int Width => width;
    public int Height => height;
    public int Seed => seed;
    public Vector3Int Origin => origin;
    public bool HasGeneratedWorld => generatedTileData != null && generatedTileData.Length > 0;
    public IReadOnlyList<TileData> Tiles => generatedTileData;

    private void Reset()
    {
        targetTilemap = GetComponent<Tilemap>();
    }

    private void OnValidate()
    {
        ClampSettings();
    }

    private void ClampSettings()
    {
        width = Mathf.Max(1, width);
        height = Mathf.Max(1, height);
        elevationScale = Mathf.Max(0.01f, elevationScale);
        forestScale = Mathf.Max(0.01f, forestScale);
        riverCount = Mathf.Max(0, riverCount);

        waterLevel = Mathf.Clamp(waterLevel, 0f, 0.98f);
        hillLevel = Mathf.Clamp(hillLevel, waterLevel + 0.01f, 0.99f);
        mountainLevel = Mathf.Clamp(mountainLevel, hillLevel + 0.01f, 1f);
    }

    private void Start()
    {
        // SimulationManager.Start가 먼저 만들었으면 다시 만들지 않는다(Start 순서는 정해져 있지 않다) —
        // 두 번 만들면 사전 실행이 두 번 돌고, 떠났다 돌아온 땅에 덮은 기록이 새 땅으로 지워진다
        if (generateOnStart && !HasGeneratedWorld)
        {
            Generate();
        }
    }

    [ContextMenu("Generate World")]
    public void Generate()
    {
        ClampSettings();

        if (targetTilemap == null)
        {
            targetTilemap = GetComponent<Tilemap>();
        }

        if (targetTilemap == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} needs a Tilemap reference.", this);
            return;
        }

        WarnForMissingTileAssets();

        region = null;

        if (regionCoreConfig != null)
        {
            // 시작 전 사전 실행(물 자리 잡기 → 원래 식생 → 지난 가뭄의 흔적)까지 여기서 돈다. 256×256에서 몇 초 걸린다.
            RegionClimate climate = regionCoreConfig.CreateClimate();

            // 세계 지도가 있으면 지금 무리가 있는 세계 타일의 시드와 기후로 지형 지도를 만든다. 시작 타일은 씬의 시드와 기준 기후 그대로다
            if (worldMapConfig != null)
            {
                WorldSession.EnsureWorld(worldMapConfig.WorldSeed, worldMapConfig.World, climate, seed);
                seed = WorldSession.CurrentRegionSeed;
                climate = WorldSession.CurrentClimate(climate);
            }

            // 세계 타일의 지형 종류는 기복을, 기반암은 돌·광석 광맥을 바꾼다(R6-2). 시작 타일은 그대로다
            RegionCoreSettings settings = regionCoreConfig.Settings;
            depositShift = Vector2.zero;
            reliefFactor = 1f;

            if (worldMapConfig != null)
            {
                float relief = WorldSession.CurrentReliefFactor(worldMapConfig);

                if (!Mathf.Approximately(relief, 1f))
                {
                    settings = settings.Clone();
                    settings.ReliefMeters *= relief;
                    reliefFactor = relief;
                }

                depositShift = WorldSession.CurrentDepositShift(worldMapConfig);
            }

            region = new RegionSimulation(width, height, seed, settings, climate);
            region.Prerun();
            RegionPrerunDone?.Invoke(region);
            regionMountain = MarkRegionMountains();
            generatedTiles = BuildRegionTileTypes();
        }
        else
        {
            generatedTiles = BuildTileTypes();
        }

        generatedTileData = BuildTileData(generatedTiles);

        if (region != null)
        {
            OpenFords();
            BuildRegionZones();
        }

        PaintTilemap(generatedTiles);
        BuildLandmarks();
        TerrainVersion++;
    }

    /// <summary>
    /// 지역 코어를 한 해 돌리고, 식생이 바뀐 칸(풀·언덕 ↔ 덤불 ↔ 숲)의 타일을 다시 칠한다. 바뀐 칸 수를 돌려준다.
    /// 물·강·산·물가·습지·범람원 칸은 시작할 때 정한 그대로 둔다 — 통행 여부가 게임 도중에 바뀌지 않게.
    /// 바뀐 칸의 나무 양도 식생에서 다시 읽는다. 식량은 구역별 풍부도(RegionZones)가 다음 날부터 새 식생으로 계산한다.
    /// </summary>
    public int StepRegionYear()
    {
        if (region == null || targetTilemap == null)
        {
            return 0;
        }

        region.StepYear();
        return RefreshRegionTiles();
    }

    /// <summary>
    /// 식생이 타일과 달라진 칸을 모두 다시 칠한다(해 넘김, 연 단위 함수가 벤 자리). 바뀐 칸 수를 돌려준다.
    /// </summary>
    public int RefreshRegionTiles()
    {
        if (region == null || targetTilemap == null)
        {
            return 0;
        }

        int changed = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);
                TileType old = generatedTiles[index];

                if (!IsVegetationTile(old))
                {
                    continue;
                }

                TileType now = ClassifyRegionTile(index);

                if (now == old || !IsVegetationTile(now))
                {
                    continue;
                }

                ApplyRegionTile(x, y, index, now);
                changed++;
            }
        }

        if (changed > 0)
        {
            TerrainVersion++;
        }

        return changed;
    }

    /// <summary>
    /// 사람이 이 칸의 나무·덤불을 베었다 — 식생이 풀밭이 되고(RegionVegetation.Cut) 타일을 다시 칠한다. 식생이 바뀌었으면 true.
    /// 지역 코어가 없으면(예전 노이즈 지형) 아무것도 하지 않는다. 플레이어가 부르는 길은 없다 — 벌목 작업을 마친 사람만 부른다.
    /// </summary>
    public bool CutVegetation(Vector2Int position)
    {
        if (region == null || !IsInside(position.x, position.y))
        {
            return false;
        }

        int index = ToIndex(position.x, position.y);
        int stage = region.Vegetation.Stage[index];
        region.Vegetation.Cut(index, region.Year);

        if (region.Vegetation.Stage[index] == stage)
        {
            return false;
        }

        region.Zones.MarkDirty();
        region.Fauna.MarkDirty();
        TileType old = generatedTiles[index];
        TileType now = ClassifyRegionTile(index);

        if (IsVegetationTile(old) && IsVegetationTile(now) && now != old)
        {
            ApplyRegionTile(position.x, position.y, index, now);
            TerrainVersion++;
        }
        else
        {
            generatedTileData[index].WoodAmount = RegionWood(index, old);
        }

        return true;
    }

    /// <summary>이 칸의 식생 단계(0 맨땅, 1 풀밭, 2 덤불, 3 숲). 물·강·습지·산이거나 지역 코어가 없으면 0 — 불이 붙지 않는 칸이다.</summary>
    public int BurnableStage(Vector2Int position)
    {
        if (region == null || !IsInside(position.x, position.y))
        {
            return 0;
        }

        int index = ToIndex(position.x, position.y);
        return IsVegetationTile(generatedTiles[index]) ? region.Vegetation.Stage[index] : 0;
    }

    /// <summary>
    /// 이 칸이 불에 탔다 — 식생이 맨땅이 되고(RegionVegetation.Burn) 타일·나무·열매를 다시 맞춘다. 탔으면 true.
    /// 플레이어가 부르는 길은 없다 — 무리 명령을 받은 사람이 놓은 불(BandOrderSystem)만 부른다.
    /// </summary>
    public bool BurnVegetation(Vector2Int position)
    {
        if (BurnableStage(position) <= 0)
        {
            return false;
        }

        int index = ToIndex(position.x, position.y);
        region.Vegetation.Burn(index, region.Year);
        region.Zones.MarkDirty();
        region.Fauna.MarkDirty();
        TileType now = ClassifyRegionTile(index);

        if (IsVegetationTile(now) && now != generatedTiles[index])
        {
            ApplyRegionTile(position.x, position.y, index, now);
            TerrainVersion++;
        }
        else
        {
            generatedTileData[index].WoodAmount = 0;
            TileTerrainChanged?.Invoke(position);
        }

        return true;
    }

    /// <summary>식생이 바뀐 칸 하나를 타일 데이터와 화면에 반영한다.</summary>
    private void ApplyRegionTile(int x, int y, int index, TileType now)
    {
        generatedTiles[index] = now;
        generatedTileData[index].TerrainType = now;
        generatedTileData[index].WoodAmount = RegionWood(index, now);
        targetTilemap.SetTile(new Vector3Int(origin.x + x, origin.y + y, origin.z), GetTileAsset(now));
        TileTerrainChanged?.Invoke(new Vector2Int(x, y));
    }

    /// <summary>이 칸에서 벨 수 있는 나무의 양 — 숲·덤불 타일의 식생에서 읽는다(RegionCoreSettings.WoodByType).</summary>
    private int RegionWood(int index, TileType type)
    {
        return type == TileType.Forest || type == TileType.Shrub ? Mathf.RoundToInt((float)region.Vegetation.Wood(index)) : 0;
    }

    /// <summary>
    /// 구역별 풍부도(RegionZones)를 게임 맵에 맞춘다: 사람이 설 수 없는 칸과 강을 뺀 자리에 열매 자리를 정하고,
    /// 겨울을 막 넘긴 양에서 시작한다. 열매 달린 칸은 TileData.FoodAmount로 옮겨 채집 작업과 자원 아이콘이 그대로 읽는다.
    /// </summary>
    private void BuildRegionZones()
    {
        RegionZones zones = region.Zones;
        bool[] blocked = new bool[generatedTileData.Length];

        for (int i = 0; i < blocked.Length; i++)
        {
            blocked[i] = !generatedTileData[i].IsWalkable || generatedTiles[i] == TileType.River;
        }

        zones.TrackChanges = false;
        zones.BuildPatches(seed, blocked);
        zones.Settle();
        int portion = Mathf.Max(1, region.Settings.ZoneFoodPortion);

        for (int i = 0; i < generatedTileData.Length; i++)
        {
            generatedTileData[i].MaxFoodAmount = zones.IsPatch[i] ? portion : 0;
            generatedTileData[i].FoodAmount = zones.HasFruit[i] ? portion : 0;
        }

        zones.TrackChanges = true;
    }

    private static bool IsVegetationTile(TileType type)
    {
        return type == TileType.Plain || type == TileType.Hill || type == TileType.Shrub || type == TileType.Forest;
    }

    /// <summary>지역 코어의 땅 분류와 식생으로 타일 종류를 정한다. 호수와 맞닿은 풀밭은 물가로 바꾼다.</summary>
    private TileType[] BuildRegionTileTypes()
    {
        TileType[] tileTypes = new TileType[width * height];

        for (int i = 0; i < tileTypes.Length; i++)
        {
            tileTypes[i] = ClassifyRegionTile(i);
        }

        TileType[] source = (TileType[])tileTypes.Clone();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);

                if (source[index] == TileType.Plain && HasNeighborOfType(source, x, y, TileType.Water))
                {
                    tileTypes[index] = TileType.Coast;
                }
            }
        }

        return tileTypes;
    }

    /// <summary>
    /// 한 칸의 타일 종류: 호수 → 물, 강 → 강, 습지, 범람원, 높은 땅 → 산, 그 밖에는 지금 식생(숲·덤불)이 먼저고
    /// 나무가 없으면 강에서 높은 땅은 언덕, 낮은 땅은 평원. 지역 코어의 배열 인덱스(y * Width + x)는 이 클래스의 ToIndex와 같다.
    /// </summary>
    private TileType ClassifyRegionTile(int index)
    {
        RegionLandClass land = RegionLand.Classify(index, region.Terrain, region.Hydrology, region.Settings);

        switch (land)
        {
            case RegionLandClass.Lake: return TileType.Water;
            case RegionLandClass.River: return TileType.River;
            case RegionLandClass.Wetland: return TileType.Wetland;
            case RegionLandClass.Floodplain: return TileType.Floodplain;
        }

        if (regionMountain[index])
        {
            return TileType.Mountain;
        }

        switch (region.Vegetation.Current(index))
        {
            case RegionVegetationType.Forest: return TileType.Forest;
            case RegionVegetationType.Shrub: return TileType.Shrub;
            case RegionVegetationType.Marsh: return TileType.Wetland;
        }

        return land == RegionLandClass.Hill ? TileType.Hill : TileType.Plain;
    }

    /// <summary>고도가 높은 쪽부터 RegionCoreConfig.MountainTopFraction만큼의 칸을 산으로 표시한다.</summary>
    private bool[] MarkRegionMountains()
    {
        double[] elevation = region.Terrain.Elevation;
        bool[] mountain = new bool[elevation.Length];
        // 세계 타일의 기복 배율만큼 산의 비율도 바꾼다(평지 타일은 산이 적다). 시작 타일은 1
        int count = Mathf.FloorToInt(elevation.Length * regionCoreConfig.MountainTopFraction * reliefFactor);

        if (count <= 0)
        {
            return mountain;
        }

        double[] sorted = (double[])elevation.Clone();
        Array.Sort(sorted);
        double threshold = sorted[Mathf.Clamp(sorted.Length - count, 0, sorted.Length - 1)];

        for (int i = 0; i < elevation.Length; i++)
        {
            mountain[i] = elevation[i] >= threshold;
        }

        return mountain;
    }

    /// <summary>얕은 물줄기(위쪽 유역이 작은 강 칸)는 걸어서 건널 수 있게 한다 — 모든 강이 막히면 지도가 강마다 끊긴다.</summary>
    private void OpenFords()
    {
        float limit = region.Terrain.RiverThreshold * regionCoreConfig.FordAccumulationFactor;

        for (int i = 0; i < generatedTileData.Length; i++)
        {
            if (generatedTiles[i] == TileType.River && region.Terrain.Accumulation[i] < limit)
            {
                generatedTileData[i].IsWalkable = true;
            }
        }
    }

    /// <summary>맵 전체에 눈에 띄는 장소를 놓는다. 시드가 같으면 자리도 같다.</summary>
    private void BuildLandmarks()
    {
        landmarks.Clear();

        if (landmarkConfig == null)
        {
            return;
        }

        landmarkRandom = new System.Random(seed ^ 0x13c6ef37);
        const int margin = 5;

        for (int i = 0; i < landmarkConfig.WorldCount; i++)
        {
            TryPlaceLandmark(NextLandmarkKind(), landmarkConfig.WorldSpacing, () => new Vector2Int(
                origin.x + landmarkRandom.Next(margin, width - margin),
                origin.y + landmarkRandom.Next(margin, height - margin)));
        }

        NameLandmarks(new Vector2Int(origin.x + width / 2, origin.y + height / 2));
    }

    /// <summary>시작 지점 가까이에 장소를 더 놓고, 모든 장소의 이름을 그 자리 기준으로 다시 짓는다 — 사람들은 자기 자리에서 방향을 말한다.</summary>
    public void AddLandmarksNear(Vector2Int center)
    {
        if (landmarkConfig == null || landmarkRandom == null)
        {
            return;
        }

        int kindCount = NaturalLandmarkKinds;

        for (int i = 0; i < landmarkConfig.NearStartCount; i++)
        {
            // 그 종류에 맞는 땅이 근처에 없으면(언덕이 없어 동굴을 못 놓는 등) 다음 종류로 넘어간다
            int firstKind = (int)NextLandmarkKind();

            for (int k = 0; k < kindCount; k++)
            {
                bool placed = TryPlaceLandmark((LandmarkKind)((firstKind + k) % kindCount), landmarkConfig.NearStartSpacing, () =>
                {
                    double angle = landmarkRandom.NextDouble() * Math.PI * 2.0;
                    int distance = landmarkRandom.Next(landmarkConfig.NearStartMinDistance, landmarkConfig.NearStartMaxDistance + 1);
                    return center + new Vector2Int((int)Math.Round(Math.Cos(angle) * distance), (int)Math.Round(Math.Sin(angle) * distance));
                });

                if (placed)
                {
                    break;
                }
            }
        }

        NameLandmarks(center);
    }

    /// <summary>땅이 만든 장소의 종류 수(샘·동굴·큰 나무·큰 바위). 그 뒤의 종류(무덤 터)는 사람이 만든다.</summary>
    private const int NaturalLandmarkKinds = 4;

    /// <summary>사람이 만든 장소(무덤 터)인가 — 땅을 다시 만들면 사라지므로 떠난 땅의 기록에 남긴다.</summary>
    public static bool IsManMadeLandmark(LandmarkKind kind)
    {
        return (int)kind >= NaturalLandmarkKinds;
    }

    /// <summary>종류를 차례로 돌려 네 종류가 고르게 나오게 한다.</summary>
    private LandmarkKind NextLandmarkKind()
    {
        return (LandmarkKind)(landmarks.Count % NaturalLandmarkKinds);
    }

    /// <summary>사람이 만든 장소(무덤 터)를 지도에 세운다. 이름은 부르는 쪽이 정하고, 다른 장소처럼 사람이 보면 Clue가 된다.</summary>
    public Landmark AddLandmark(LandmarkKind kind, string name, Vector2Int position)
    {
        Landmark landmark = new Landmark { Id = landmarks.Count, Kind = kind, Name = name, Position = position };
        landmarks.Add(landmark);
        LandmarksVersion++;
        return landmark;
    }

    private bool TryPlaceLandmark(LandmarkKind kind, int spacing, Func<Vector2Int> pick)
    {
        for (int attempt = 0; attempt < 300; attempt++)
        {
            Vector2Int tile = pick();

            if (!IsInside(tile.x, tile.y) || !IsWalkable(tile) || !SuitsLandmark(kind, generatedTiles[ToIndex(tile.x, tile.y)]) || IsNearLandmark(tile, spacing))
            {
                continue;
            }

            landmarks.Add(new Landmark { Id = landmarks.Count, Kind = kind, Position = tile });
            return true;
        }

        return false;
    }

    private static bool SuitsLandmark(LandmarkKind kind, TileType type)
    {
        switch (kind)
        {
            case LandmarkKind.Spring: return type == TileType.Plain || type == TileType.Forest;
            case LandmarkKind.Cave: return type == TileType.Hill;
            case LandmarkKind.GreatTree: return type == TileType.Plain || type == TileType.Forest;
            default: return type == TileType.Plain || type == TileType.Hill;
        }
    }

    private bool IsNearLandmark(Vector2Int tile, int spacing)
    {
        for (int i = 0; i < landmarks.Count; i++)
        {
            if ((landmarks[i].Position - tile).sqrMagnitude < spacing * spacing)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>"{방향}쪽 {종류}". 이름이 겹치면 앞에 꾸밈말을 붙인다.</summary>
    private void NameLandmarks(Vector2Int reference)
    {
        string[] directions = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };
        string[] adjectives = { "오래된", "외딴", "깊은", "먼" };
        HashSet<string> used = new HashSet<string>();

        for (int i = 0; i < landmarks.Count; i++)
        {
            if (landmarks[i].Kind == LandmarkKind.Grave)
            {
                used.Add(landmarks[i].Name); // 사람이 만든 장소는 지은 이름을 그대로 둔다
                continue;
            }

            Vector2 delta = landmarks[i].Position - reference;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            string direction = directions[Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8];
            string name = direction + "쪽 " + LandmarkKindName(landmarks[i].Kind);

            for (int a = 0; a < adjectives.Length && used.Contains(name); a++)
            {
                name = adjectives[a] + " " + direction + "쪽 " + LandmarkKindName(landmarks[i].Kind);
            }

            used.Add(name);
            landmarks[i].Name = name;
        }

        LandmarksVersion++;
    }

    private static string LandmarkKindName(LandmarkKind kind)
    {
        switch (kind)
        {
            case LandmarkKind.Spring: return "샘";
            case LandmarkKind.Cave: return "동굴";
            case LandmarkKind.GreatTree: return "큰 나무";
            default: return "큰 바위";
        }
    }

    public TileType GetTileType(int x, int y)
    {
        if (generatedTiles == null || generatedTiles.Length == 0)
        {
            throw new InvalidOperationException("Generate the world before reading tile data.");
        }

        if (!IsInside(x, y))
        {
            throw new ArgumentOutOfRangeException($"Tile position ({x}, {y}) is outside the generated world.");
        }

        return generatedTiles[ToIndex(x, y)];
    }

    public TileData GetTileData(int x, int y)
    {
        if (!HasGeneratedWorld)
        {
            throw new InvalidOperationException("Generate the world before reading tile data.");
        }

        if (!IsInside(x, y))
        {
            throw new ArgumentOutOfRangeException($"Tile position ({x}, {y}) is outside the generated world.");
        }

        return generatedTileData[ToIndex(x, y)];
    }

    public bool TryGetTileData(Vector2Int position, out TileData tileData)
    {
        tileData = null;

        if (!HasGeneratedWorld || !IsInside(position.x, position.y))
        {
            return false;
        }

        tileData = generatedTileData[ToIndex(position.x, position.y)];
        return true;
    }

    public bool IsWalkable(Vector2Int position)
    {
        return TryGetTileData(position, out TileData tileData) && tileData.IsWalkable;
    }

    private int[] walkAreas = Array.Empty<int>();
    private int walkAreasVersion = -1;

    /// <summary>
    /// a에서 b까지 걸어서 갈 수 있는가(4방향으로 이어진 걸을 수 있는 땅 덩어리가 같은가). 강 건너편·섬은 false.
    /// 덩어리 번호는 지형이 바뀐 뒤 처음 물을 때 한 번 매긴다 — 길 찾기(A*)를 돌리지 않고 닿을 수 없는 목표를 걸러 내는 데 쓴다.
    /// </summary>
    public bool CanWalkBetween(Vector2Int a, Vector2Int b)
    {
        if (!HasGeneratedWorld || !IsInside(a.x, a.y) || !IsInside(b.x, b.y))
        {
            return false;
        }

        if (walkAreasVersion != TerrainVersion || walkAreas.Length != generatedTileData.Length)
        {
            BuildWalkAreas();
        }

        int areaA = walkAreas[ToIndex(a.x, a.y)];
        return areaA > 0 && areaA == walkAreas[ToIndex(b.x, b.y)];
    }

    private void BuildWalkAreas()
    {
        int mapWidth = Width;
        int mapHeight = Height;
        walkAreas = new int[generatedTileData.Length];
        walkAreasVersion = TerrainVersion;
        Stack<int> stack = new Stack<int>();
        int next = 0;

        for (int start = 0; start < walkAreas.Length; start++)
        {
            if (walkAreas[start] != 0 || !generatedTileData[start].IsWalkable)
            {
                continue;
            }

            next++;
            walkAreas[start] = next;
            stack.Push(start);

            while (stack.Count > 0)
            {
                int current = stack.Pop();
                int x = current % mapWidth;
                int y = current / mapWidth;

                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0);
                    int ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);

                    if (nx < 0 || ny < 0 || nx >= mapWidth || ny >= mapHeight)
                    {
                        continue;
                    }

                    int neighbor = ny * mapWidth + nx;

                    if (walkAreas[neighbor] == 0 && generatedTileData[neighbor].IsWalkable)
                    {
                        walkAreas[neighbor] = next;
                        stack.Push(neighbor);
                    }
                }
            }
        }
    }

    /// <summary>사람이 자리를 잡을 수 있는 마른 땅인가 — 걸을 수 있고, 강(건널 수 있는 얕은 물줄기 포함)·물·습지가 아닌 칸.</summary>
    public bool IsDryGround(Vector2Int position)
    {
        if (!TryGetTileData(position, out TileData tileData) || !tileData.IsWalkable)
        {
            return false;
        }

        return tileData.TerrainType != TileType.River && tileData.TerrainType != TileType.Water && tileData.TerrainType != TileType.Wetland;
    }

    private TileType[] BuildTileTypes()
    {
        TileType[] tileTypes = new TileType[width * height];
        float[] elevations = new float[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);
                float elevation = SampleElevation(x, y);
                elevations[index] = elevation;
                tileTypes[index] = ClassifyTerrain(elevation);
            }
        }

        AddRivers(tileTypes, elevations);
        AddCoasts(tileTypes);
        AddForests(tileTypes);

        return tileTypes;
    }

    private TileData[] BuildTileData(TileType[] tileTypes)
    {
        TileData[] tileData = new TileData[tileTypes.Length];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);
                tileData[index] = new TileData(new Vector2Int(x, y), tileTypes[index]);

                float nx = width <= 1 ? 0f : (float)x / (width - 1);
                float ny = height <= 1 ? 0f : (float)y / (height - 1);

                if (region != null)
                {
                    // 지역 코어가 있으면 식량·나무는 타일 종류별 기본값이 아니라 식생에서 나온다(재설계 계획 R2).
                    // 나무는 숲·덤불 칸의 식생에서 읽고, 식량은 구역별 풍부도가 채운다(BuildRegionZones).
                    tileData[index].FoodAmount = 0;
                    tileData[index].MaxFoodAmount = 0;
                    tileData[index].WoodAmount = RegionWood(index, tileTypes[index]);
                }

                // 숲이라고 모든 타일에 나무가 있는 건 아니다 — forestTreeDensity 비율만큼만
                // (타일 좌표 기반 해시라 시드가 같으면 항상 같은 칸에 나무가 생긴다) 나무를 남기고,
                // 나머지는 빈 숲 바닥으로 만든다. ResourceOverlayManager는 WoodAmount>0인 칸에만
                // 나무를 그리고, JobAssignmentSystem도 WoodAmount>0인 칸만 채집 대상으로 삼으므로
                // 여기서 값만 0으로 만들면 나머지는 자동으로 맞춰진다.
                if (region == null && tileTypes[index] == TileType.Forest && HashToUnit(x, y, seed ^ 0x1b873593) >= forestTreeDensity)
                {
                    tileData[index].WoodAmount = 0;
                }

                // 식량은 평원/숲/해안/언덕 전부에 기본으로 깔려있어서, 한 칸을 다 채집하면
                // 바로 옆 칸도 거의 항상 식량이 있는 "가장 가까운 채집 대상"이 된다.
                // 그러면 유닛이 매번 딱 한 칸만 이동하고 멈추는 부자연스러운 움직임으로 보인다
                // (2026-09-11 사용자 리포트). 나무와 같은 방식(타일별 해시)으로 식량도 듬성듬성하게
                // 만들어서 채집 지점 사이에 실제로 걸어갈 거리가 생기게 한다. 나무와는 다른 salt를
                // 써서 "식량은 있는데 나무는 없는 칸" 같은 조합도 자연스럽게 섞이게 했다.
                if (tileData[index].FoodAmount > 0 && HashToUnit(x, y, seed ^ 0x2545f491) >= foodPatchDensity)
                {
                    tileData[index].FoodAmount = 0;
                    tileData[index].MaxFoodAmount = 0; // 애초에 식량이 없는 칸이라 재생 대상도 아니다
                }

                // 돌/광석은 지금 언덕에만 있다(TileData.GetDefaultStone/GetDefaultOre). 처음엔 나무·식량과
                // 같은 방식(타일별 독립 해시)으로 듬성듬성하게 만들었는데, 그러면 언덕 자체가 맵 전체에
                // 흩어져 있어서 돌/광석도 "아무 데나" 흩뿌려진 것처럼 보였다(2026-09-22 사용자 리포트).
                // AddForests처럼 뭉친 노이즈(mineralScale)로 "광맥 영역"을 먼저 정하고, 그 영역 안에서만
                // 타일별 해시로 듬성듬성하게 만들어서 몇 군데 광산 지대로 뭉쳐 보이게 한다. 광석은 돌보다
                // 더 좁은(=더 높은 노이즈 값) 영역에서만 나와서, 돌 광맥 중 "노다지"인 곳에만 섞여 있다.
                if (tileTypes[index] == TileType.Hill)
                {
                    float mineralNoise = FractalNoise(nx * mineralScale, ny * mineralScale, seed ^ 0x1a2b3c4d, 4, 0.5f);
                    bool inStoneDeposit = mineralNoise >= stoneDepositLevel + depositShift.x;
                    bool inOreDeposit = mineralNoise >= oreDepositLevel + depositShift.y;

                    if (!inStoneDeposit || HashToUnit(x, y, seed ^ 0x7ed55d16) >= stonePatchDensity)
                    {
                        tileData[index].StoneAmount = 0;
                    }

                    if (!inOreDeposit || HashToUnit(x, y, seed ^ 0x3c6ef372) >= orePatchDensity)
                    {
                        tileData[index].OreAmount = 0;
                    }
                }
            }
        }

        return tileData;
    }

    private float SampleElevation(int x, int y)
    {
        float nx = width <= 1 ? 0f : (float)x / (width - 1);
        float ny = height <= 1 ? 0f : (float)y / (height - 1);

        float baseNoise = FractalNoise(nx * elevationScale, ny * elevationScale, seed, 5, 0.5f);
        float ridgeNoise = 1f - Mathf.Abs(FractalNoise(nx * elevationScale * 1.9f, ny * elevationScale * 1.9f, seed ^ 0x45d9f3b, 3, 0.55f) * 2f - 1f);
        float elevation = baseNoise * 0.82f + ridgeNoise * 0.18f;

        float edgeX = Mathf.Abs(nx - 0.5f) * 2f;
        float edgeY = Mathf.Abs(ny - 0.5f) * 2f;
        float edgeDistance = Mathf.Max(edgeX, edgeY);
        float continentMask = Mathf.Lerp(1.08f, 0.72f, edgeDistance * edgeDistance);

        return Mathf.Clamp01(elevation * continentMask);
    }

    private TileType ClassifyTerrain(float elevation)
    {
        if (elevation < waterLevel)
        {
            return TileType.Water;
        }

        if (elevation < hillLevel)
        {
            return TileType.Plain;
        }

        if (elevation < mountainLevel)
        {
            return TileType.Hill;
        }

        return TileType.Mountain;
    }

    private void AddRivers(TileType[] tileTypes, float[] elevations)
    {
        if (riverCount <= 0 || width < 3 || height < 3)
        {
            return;
        }

        System.Random random = new System.Random(seed ^ 0x5f3759df);

        for (int riverIndex = 0; riverIndex < riverCount; riverIndex++)
        {
            Vector2Int start = FindRiverStart(tileTypes, elevations, random);

            if (start.x < 0)
            {
                continue;
            }

            CarveRiver(start, tileTypes, elevations);
        }
    }

    private Vector2Int FindRiverStart(TileType[] tileTypes, float[] elevations, System.Random random)
    {
        Vector2Int bestPosition = new Vector2Int(-1, -1);
        float bestScore = float.MinValue;
        int attempts = Mathf.Max(64, width * height / 2);

        for (int i = 0; i < attempts; i++)
        {
            int x = random.Next(1, width - 1);
            int y = random.Next(1, height - 1);
            int index = ToIndex(x, y);
            TileType tileType = tileTypes[index];

            if (tileType != TileType.Hill && tileType != TileType.Mountain)
            {
                continue;
            }

            float edgePenalty = IsNearMapEdge(x, y) ? 0.2f : 0f;
            float score = elevations[index] + (float)random.NextDouble() * 0.15f - edgePenalty;

            if (score > bestScore)
            {
                bestScore = score;
                bestPosition = new Vector2Int(x, y);
            }
        }

        return bestPosition;
    }

    private void CarveRiver(Vector2Int start, TileType[] tileTypes, float[] elevations)
    {
        bool[] visited = new bool[width * height];
        Vector2Int current = start;
        Vector2Int previous = new Vector2Int(-1, -1);
        int maxSteps = width + height + Mathf.Max(width, height);

        for (int step = 0; step < maxSteps; step++)
        {
            if (!IsInside(current.x, current.y))
            {
                return;
            }

            int currentIndex = ToIndex(current.x, current.y);

            if (tileTypes[currentIndex] == TileType.Water || visited[currentIndex])
            {
                return;
            }

            visited[currentIndex] = true;
            tileTypes[currentIndex] = TileType.River;

            Vector2Int next = PickNextRiverCell(current, previous, tileTypes, elevations, visited);

            if (!IsInside(next.x, next.y))
            {
                return;
            }

            int nextIndex = ToIndex(next.x, next.y);

            if (tileTypes[nextIndex] == TileType.Water)
            {
                return;
            }

            previous = current;
            current = next;
        }
    }

    private Vector2Int PickNextRiverCell(Vector2Int current, Vector2Int previous, TileType[] tileTypes, float[] elevations, bool[] visited)
    {
        Vector2Int best = new Vector2Int(-1, -1);
        float bestScore = float.MaxValue;
        float currentElevation = elevations[ToIndex(current.x, current.y)];
        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left
        };

        for (int i = 0; i < directions.Length; i++)
        {
            Vector2Int next = current + directions[i];

            if (!IsInside(next.x, next.y) || next == previous)
            {
                continue;
            }

            int nextIndex = ToIndex(next.x, next.y);
            float score = elevations[nextIndex];

            if (tileTypes[nextIndex] == TileType.Water)
            {
                score -= 1f;
            }

            if (elevations[nextIndex] > currentElevation)
            {
                score += (elevations[nextIndex] - currentElevation) * 2f + 0.12f;
            }

            if (visited[nextIndex])
            {
                score += 10f;
            }

            score += HashToUnit(next.x, next.y, seed ^ 0x27d4eb2d) * 0.03f;

            if (score < bestScore)
            {
                bestScore = score;
                best = next;
            }
        }

        return best;
    }

    private void AddCoasts(TileType[] tileTypes)
    {
        TileType[] source = (TileType[])tileTypes.Clone();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);

                if (source[index] != TileType.Plain && source[index] != TileType.Hill && source[index] != TileType.Mountain)
                {
                    continue;
                }

                if (HasNeighborOfType(source, x, y, TileType.Water))
                {
                    tileTypes[index] = TileType.Coast;
                }
            }
        }
    }

    private void AddForests(TileType[] tileTypes)
    {
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = ToIndex(x, y);

                if (tileTypes[index] != TileType.Plain && tileTypes[index] != TileType.Hill)
                {
                    continue;
                }

                float nx = width <= 1 ? 0f : (float)x / (width - 1);
                float ny = height <= 1 ? 0f : (float)y / (height - 1);
                float vegetation = FractalNoise(nx * forestScale, ny * forestScale, seed ^ 0x6c8e9cf5, 4, 0.55f);

                if (vegetation >= forestLevel)
                {
                    tileTypes[index] = TileType.Forest;
                }
            }
        }
    }

    private bool HasNeighborOfType(TileType[] tileTypes, int x, int y, TileType targetType)
    {
        for (int offsetY = -1; offsetY <= 1; offsetY++)
        {
            for (int offsetX = -1; offsetX <= 1; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0)
                {
                    continue;
                }

                int neighborX = x + offsetX;
                int neighborY = y + offsetY;

                if (IsInside(neighborX, neighborY) && tileTypes[ToIndex(neighborX, neighborY)] == targetType)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void PaintTilemap(TileType[] tileTypes)
    {
        if (clearBeforeGenerate)
        {
            targetTilemap.ClearAllTiles();
        }

        TileBase[] tiles = new TileBase[tileTypes.Length];

        for (int i = 0; i < tileTypes.Length; i++)
        {
            tiles[i] = GetTileAsset(tileTypes[i]);
        }

        BoundsInt bounds = new BoundsInt(origin.x, origin.y, origin.z, width, height, 1);
        targetTilemap.SetTilesBlock(bounds, tiles);
        targetTilemap.CompressBounds();
    }

    private TileBase GetTileAsset(TileType tileType)
    {
        if (visualConfig != null && visualConfig.UseStyledTerrain)
        {
            if (!styledTiles.TryGetValue(tileType, out TileBase styled))
            {
                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = WorldSprites.Terrain(tileType, visualConfig.GetTerrainColor(tileType), visualConfig.TerrainNoise);
                tile.name = $"Styled_{tileType}";
                styled = tile;
                styledTiles[tileType] = styled;
            }

            return styled;
        }

        switch (tileType)
        {
            case TileType.Plain:
                return plainTile;
            case TileType.Forest:
                return forestTile != null ? forestTile : plainTile;
            case TileType.Hill:
                return hillTile;
            case TileType.Mountain:
                return mountainTile;
            case TileType.Water:
                return waterTile;
            case TileType.River:
                return riverTile;
            case TileType.Coast:
                return coastTile;
            case TileType.Shrub:
                return forestTile != null ? forestTile : plainTile;
            case TileType.Wetland:
            case TileType.Floodplain:
                return plainTile; // 원래 PNG에는 이 종류의 그림이 없다 — 색으로 구분하려면 UseStyledTerrain을 켠다
            default:
                return null;
        }
    }

    private void WarnForMissingTileAssets()
    {
        if (plainTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Plain}.", this);
        }

        if (hillTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Hill}.", this);
        }

        if (forestTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Forest}; {TileType.Plain} will be used.", this);
        }

        if (mountainTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Mountain}.", this);
        }

        if (waterTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Water}.", this);
        }

        if (riverTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.River}.", this);
        }

        if (coastTile == null)
        {
            Debug.LogWarning($"{nameof(WorldGenerator)} has no tile assigned for {TileType.Coast}.", this);
        }
    }

    private bool IsNearMapEdge(int x, int y)
    {
        return x <= 1 || y <= 1 || x >= width - 2 || y >= height - 2;
    }

    private bool IsInside(int x, int y)
    {
        return x >= 0 && y >= 0 && x < width && y < height;
    }

    private int ToIndex(int x, int y)
    {
        return y * width + x;
    }

    private static float FractalNoise(float x, float y, int noiseSeed, int octaves, float persistence)
    {
        float total = 0f;
        float amplitude = 1f;
        float frequency = 1f;
        float maxValue = 0f;

        for (int i = 0; i < octaves; i++)
        {
            total += ValueNoise(x * frequency, y * frequency, noiseSeed + i * 1013) * amplitude;
            maxValue += amplitude;
            amplitude *= persistence;
            frequency *= 2f;
        }

        return maxValue <= 0f ? 0f : total / maxValue;
    }

    private static float ValueNoise(float x, float y, int noiseSeed)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int x1 = x0 + 1;
        int y1 = y0 + 1;

        float tx = SmoothStep(x - x0);
        float ty = SmoothStep(y - y0);

        float bottom = Mathf.Lerp(HashToUnit(x0, y0, noiseSeed), HashToUnit(x1, y0, noiseSeed), tx);
        float top = Mathf.Lerp(HashToUnit(x0, y1, noiseSeed), HashToUnit(x1, y1, noiseSeed), tx);

        return Mathf.Lerp(bottom, top, ty);
    }

    private static float SmoothStep(float value)
    {
        return value * value * (3f - 2f * value);
    }

    private static float HashToUnit(int x, int y, int noiseSeed)
    {
        unchecked
        {
            uint hash = (uint)noiseSeed;
            hash ^= (uint)x * 0x9e3779b9u;
            hash = (hash << 13) | (hash >> 19);
            hash ^= (uint)y * 0x85ebca6bu;
            hash ^= hash >> 16;
            hash *= 0x7feb352du;
            hash ^= hash >> 15;
            hash *= 0x846ca68bu;
            hash ^= hash >> 16;

            return (hash & 0x00ffffffu) / 16777215f;
        }
    }
}
}
