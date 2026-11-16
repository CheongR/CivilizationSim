using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

namespace CivilizationSim.World
{
    /// <summary>
    /// 자원 4종(식량/나무/돌/광석)이 있는 타일 위에 아이콘을 겹쳐 그린다. 지형 타일(GroundTilemap)
    /// 자체를 바꾸는 게 아니라 자원마다 별도 Tilemap에 그리는 방식이다 — 한 타일에 자원이
    /// 여러 개(예: 식량+돌) 동시에 있을 수 있어서, Tilemap 하나로는 겹쳐 보여줄 수 없기 때문.
    /// 자원을 다 걷으면(해당 Amount가 0이 되면) Clear* 메서드로 그 칸의 아이콘만 지운다.
    ///
    /// 200x200 맵 전체에 자원마다 GameObject를 하나씩 만들면 수천 개가 생겨서 무겁기 때문에,
    /// Tilemap의 SetTile(Block) 한 번으로 처리한다(2026-09-09 나무 아이콘에서 확립한 방식을
    /// 그대로 4종으로 확장). 아이콘도 이미지 파일 없이 코드로 16x16 텍스처를 만들어 쓴다.
    /// </summary>
    public class ResourceOverlayManager : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [FormerlySerializedAs("overlayTilemap")]
        [SerializeField] private Tilemap woodOverlayTilemap;
        [SerializeField] private Tilemap foodOverlayTilemap;
        [SerializeField] private Tilemap stoneOverlayTilemap;
        [SerializeField] private Tilemap oreOverlayTilemap;

        private Tile treeTile;
        private Tile foodTile;
        private Tile stoneTile;
        private Tile oreTile;
        private bool hasPaintedInitialResources;
        private Transform landmarkRoot;
        private int drawnLandmarksVersion = -1;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (worldGenerator != null)
            {
                worldGenerator.TileTerrainChanged += HandleTileTerrainChanged;
            }

            treeTile = CreateTile(CreateTreeSprite());
            foodTile = CreateTile(CreateFoodSprite());
            stoneTile = CreateTile(CreateStoneSprite());
            oreTile = CreateTile(CreateOreSprite());
        }

        private void OnDestroy()
        {
            if (worldGenerator != null)
            {
                worldGenerator.TileTerrainChanged -= HandleTileTerrainChanged;
            }
        }

        /// <summary>식생이 바뀐 칸(해 넘김·벌목)의 나무 아이콘을 맞춘다 — 숲이 된 칸에는 나무가 서고, 숲이 아니게 된 칸에서는 사라진다.</summary>
        private void HandleTileTerrainChanged(Vector2Int position)
        {
            if (!hasPaintedInitialResources || woodOverlayTilemap == null || !worldGenerator.TryGetTileData(position, out TileData tileData))
            {
                return;
            }

            bool tree = tileData.TerrainType == TileType.Forest && tileData.WoodAmount > 0;
            woodOverlayTilemap.SetTile(new Vector3Int(position.x, position.y, 0), tree ? treeTile : null);
        }

        private void Update()
        {
            // WorldGenerator.Generate()가 언제 끝날지(Script Execution Order) 보장이 없어서
            // Start()에서 한 번만 시도하지 않고, 준비될 때까지 매 프레임 값싸게 확인한다.
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            if (!hasPaintedInitialResources)
            {
                PaintInitialResources();
                hasPaintedInitialResources = true;
            }

            if (drawnLandmarksVersion != worldGenerator.LandmarksVersion)
            {
                drawnLandmarksVersion = worldGenerator.LandmarksVersion;
                DrawLandmarks();
            }
        }

        /// <summary>눈에 띄는 장소를 그린다(수가 적어 GameObject로 둔다). 안개 아래에 있어 본 적 없는 곳은 가려진다.</summary>
        private void DrawLandmarks()
        {
            LandmarkConfig config = worldGenerator.LandmarkConfig;

            if (config == null)
            {
                return;
            }

            if (landmarkRoot != null)
            {
                Destroy(landmarkRoot.gameObject);
            }

            landmarkRoot = new GameObject("Landmarks").transform;
            landmarkRoot.SetParent(transform, false);

            for (int i = 0; i < worldGenerator.Landmarks.Count; i++)
            {
                Landmark landmark = worldGenerator.Landmarks[i];
                GameObject root = new GameObject(landmark.Name);
                root.transform.SetParent(landmarkRoot, false);
                root.transform.position = new Vector3(landmark.Position.x + 0.5f, landmark.Position.y + 0.5f, 0f);

                GameObject icon = new GameObject("Icon");
                icon.transform.SetParent(root.transform, false);
                icon.transform.localScale = new Vector3(config.IconScale, config.IconScale, 1f);
                SpriteRenderer renderer = icon.AddComponent<SpriteRenderer>();
                renderer.sprite = CreateLandmarkSprite(landmark.Kind);
                renderer.sortingOrder = config.IconOrder;

                WorldNameplate plate = WorldNameplate.Create(root.transform, "Name", config.NameWorldHeight, config.NameColor, config.NameBackground, config.NameOrder);
                plate.transform.localPosition = new Vector3(0f, config.NameOffsetY, 0f);
                plate.SetText(landmark.Name);
            }
        }

        private static Sprite CreateLandmarkSprite(LandmarkKind kind)
        {
            switch (kind)
            {
                case LandmarkKind.Spring:
                    Color deep = new Color(0.24f, 0.52f, 0.82f);
                    Color light = new Color(0.62f, 0.84f, 0.98f);
                    return CreateIconSprite(16, (x, y) =>
                    {
                        float r = new Vector2(x - 7.5f, y - 7.5f).magnitude;
                        return r <= 3f ? light : r <= 6.5f ? deep : Color.clear;
                    });
                case LandmarkKind.Cave:
                    Color rock = new Color(0.46f, 0.4f, 0.34f);
                    Color dark = new Color(0.08f, 0.07f, 0.07f);
                    return CreateIconSprite(16, (x, y) =>
                    {
                        float half = 7.5f - y * 0.45f;
                        if (y > 12 || Mathf.Abs(x - 7.5f) > half) return Color.clear;
                        return Mathf.Abs(x - 7.5f) <= 3f && y <= 6 ? dark : rock;
                    });
                case LandmarkKind.GreatTree:
                    Color trunk = new Color(0.34f, 0.23f, 0.14f);
                    Color crown = new Color(0.14f, 0.36f, 0.16f);
                    return CreateIconSprite(16, (x, y) =>
                    {
                        if (new Vector2(x - 7.5f, y - 10f).magnitude <= 5.8f) return crown;
                        return y < 6 && x >= 6 && x <= 9 ? trunk : Color.clear;
                    });
                case LandmarkKind.Grave:
                    Color earth = new Color(0.45f, 0.34f, 0.24f);
                    Color pale = new Color(0.82f, 0.8f, 0.74f);
                    return CreateIconSprite(16, (x, y) =>
                    {
                        // 낮은 흙무더기 위에 세운 돌 하나
                        if (x >= 7 && x <= 8 && y >= 6 && y <= 12) return pale;
                        float mx = (x - 7.5f) / 6.5f;
                        float my = (y - 2f) / 4.5f;
                        return y >= 2 && mx * mx + my * my <= 1f ? earth : Color.clear;
                    });
                default:
                    Color stone = new Color(0.62f, 0.62f, 0.6f);
                    Color shade = new Color(0.42f, 0.42f, 0.42f);
                    return CreateIconSprite(16, (x, y) =>
                    {
                        float dx = (x - 7.5f) / 7.2f;
                        float dy = (y - 5.5f) / 5.5f;
                        if (dx * dx + dy * dy > 1f) return Color.clear;
                        return x > 9 ? shade : stone;
                    });
            }
        }

        public void ClearTree(Vector2Int position) => ClearCell(woodOverlayTilemap, position);
        public void ClearFood(Vector2Int position) => ClearCell(foodOverlayTilemap, position);
        public void ClearStone(Vector2Int position) => ClearCell(stoneOverlayTilemap, position);
        public void ClearOre(Vector2Int position) => ClearCell(oreOverlayTilemap, position);

        /// <summary>열매가 다시 달린 칸의 아이콘을 되살린다(WildFoodRegenSystem).</summary>
        public void ShowFood(Vector2Int position)
        {
            if (foodOverlayTilemap != null)
            {
                foodOverlayTilemap.SetTile(new Vector3Int(position.x, position.y, 0), foodTile);
            }
        }

        private static void ClearCell(Tilemap tilemap, Vector2Int position)
        {
            if (tilemap != null)
            {
                tilemap.SetTile(new Vector3Int(position.x, position.y, 0), null);
            }
        }

        private void PaintInitialResources()
        {
            int width = worldGenerator.Width;
            int height = worldGenerator.Height;
            int count = width * height;

            TileBase[] woodTiles = new TileBase[count];
            TileBase[] foodTiles = new TileBase[count];
            TileBase[] stoneTiles = new TileBase[count];
            TileBase[] oreTiles = new TileBase[count];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    TileData tileData = worldGenerator.GetTileData(x, y);
                    int index = y * width + x;

                    woodTiles[index] = tileData.TerrainType == TileType.Forest && tileData.WoodAmount > 0 ? treeTile : null;
                    foodTiles[index] = tileData.FoodAmount > 0 ? foodTile : null;
                    stoneTiles[index] = tileData.StoneAmount > 0 ? stoneTile : null;
                    oreTiles[index] = tileData.OreAmount > 0 ? oreTile : null;
                }
            }

            Vector3Int origin = worldGenerator.Origin;
            BoundsInt bounds = new BoundsInt(origin.x, origin.y, origin.z, width, height, 1);

            SetTilesIfAssigned(woodOverlayTilemap, bounds, woodTiles);
            SetTilesIfAssigned(foodOverlayTilemap, bounds, foodTiles);
            SetTilesIfAssigned(stoneOverlayTilemap, bounds, stoneTiles);
            SetTilesIfAssigned(oreOverlayTilemap, bounds, oreTiles);
        }

        private static void SetTilesIfAssigned(Tilemap tilemap, BoundsInt bounds, TileBase[] tiles)
        {
            if (tilemap == null)
            {
                Debug.LogWarning($"{nameof(ResourceOverlayManager)}에 Tilemap이 연결되지 않아 해당 자원은 표시되지 않습니다.");
                return;
            }

            tilemap.SetTilesBlock(bounds, tiles);
        }

        private static Tile CreateTile(Sprite sprite)
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            return tile;
        }

        /// <summary>나무(16x16, 타일 전체) — 줄기+삼각 나뭇잎.</summary>
        private static Sprite CreateTreeSprite()
        {
            Color trunkColor = new Color(0.36f, 0.25f, 0.16f);
            Color canopyColor = new Color(0.18f, 0.45f, 0.2f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (y < 4)
                {
                    return x >= 6 && x <= 9 ? trunkColor : Color.clear;
                }

                int level = (y - 4) / 2;
                int halfWidth = Mathf.Max(0, 6 - level);
                return Mathf.Abs(x - 8) <= halfWidth ? canopyColor : Color.clear;
            });
        }

        /// <summary>식량(왼쪽 아래 작은 밀 단) — 다른 자원과 한 타일에 겹쳐도 구분되게 구석에만 그린다.</summary>
        private static Sprite CreateFoodSprite()
        {
            Color stalk = new Color(0.75f, 0.65f, 0.15f);
            Color grain = new Color(0.9f, 0.8f, 0.3f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (x > 6 || y > 6)
                {
                    return Color.clear; // 왼쪽 아래 7x7 구역에만 그린다
                }

                if (y <= 1)
                {
                    return x >= 2 && x <= 4 ? stalk : Color.clear; // 밑동
                }

                bool onLeftBlade = Mathf.Abs(x - (2 + (y - 2) / 2)) <= 0;
                bool onRightBlade = Mathf.Abs(x - (4 - (y - 2) / 2)) <= 0;
                return onLeftBlade || onRightBlade ? grain : Color.clear; // 위로 갈수록 벌어지는 이삭
            });
        }

        /// <summary>돌(오른쪽 아래 작은 돌무더기).</summary>
        private static Sprite CreateStoneSprite()
        {
            Color stoneColor = new Color(0.55f, 0.55f, 0.58f);
            Color shadeColor = new Color(0.4f, 0.4f, 0.43f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (x < 9 || y > 6)
                {
                    return Color.clear; // 오른쪽 아래 구역에만 그린다
                }

                int localX = x - 9;
                int localY = y;

                bool bigRock = localY <= 3 && localX >= 1 && localX <= 5;
                bool smallRock = localY <= 5 && localY >= 3 && localX >= 3 && localX <= 6;

                if (!bigRock && !smallRock)
                {
                    return Color.clear;
                }

                return localX >= 4 ? shadeColor : stoneColor; // 오른쪽에 살짝 그림자
            });
        }

        /// <summary>광석(오른쪽 위 반짝이는 광맥 조각) — 돌보다 색이 튀어서(청록 반짝임) 구분된다.</summary>
        private static Sprite CreateOreSprite()
        {
            Color rock = new Color(0.42f, 0.4f, 0.4f);
            Color veinColor = new Color(0.35f, 0.75f, 0.8f);
            Color sparkle = new Color(0.75f, 0.95f, 0.95f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (x < 9 || y < 9)
                {
                    return Color.clear; // 오른쪽 위 구역에만 그린다
                }

                int localX = x - 9;
                int localY = y - 9;

                if (localX + localY < 2 || localX + localY > 6)
                {
                    return Color.clear; // 대각선 마름모꼴 돌덩이
                }

                bool isVein = (localX + localY) % 3 == 0;
                bool isSparkle = localX == 3 && localY == 3;
                return isSparkle ? sparkle : isVein ? veinColor : rock;
            });
        }

        private static Sprite CreateIconSprite(int size, Func<int, int, Color> pixelAt)
        {
            Texture2D texture = new Texture2D(size, size)
            {
                filterMode = FilterMode.Point
            };

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = pixelAt(x, y);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
