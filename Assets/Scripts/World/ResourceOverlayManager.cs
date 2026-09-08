using UnityEngine;
using UnityEngine.Tilemaps;

namespace CivilizationSim.World
{
    /// <summary>
    /// 숲(Forest) 타일 위에 나무 모양을 겹쳐 그린다. 지형 타일(GroundTilemap) 자체를
    /// 바꾸는 게 아니라 별도 Tilemap에 그리는 방식이다 — 나무 한 그루를 다 베면
    /// (그 타일의 WoodAmount가 0이 되면) <see cref="ClearTree"/>로 그 칸 하나만 지운다.
    /// 200x200 맵 전체에 나무마다 GameObject를 하나씩 만들면 수천 개가 생겨서 무겁기
    /// 때문에, Tilemap의 SetTile 한 번으로 처리한다.
    ///
    /// 이미지 파일 없이 코드로 16x16 나무 모양 텍스처를 만들어 쓴다(HumanViewManager/
    /// SettlementViewManager와 같은 방식) — Tile Palette 등록 같은 Editor 작업이 필요 없다.
    ///
    /// 지금은 나무(WoodAmount)만 표시한다. 식량(FoodAmount) 표시는 아직 안 만들었다 —
    /// 필요해지면 같은 방식으로 추가하면 된다.
    /// </summary>
    public class ResourceOverlayManager : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private Tilemap overlayTilemap;

        private Tile treeTile;
        private bool hasPaintedInitialTrees;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            treeTile = CreateTreeTile();
        }

        private void Update()
        {
            // WorldGenerator.Generate()가 언제 끝날지(Script Execution Order) 보장이 없어서
            // Start()에서 한 번만 시도하지 않고, 준비될 때까지 매 프레임 값싸게 확인한다.
            if (hasPaintedInitialTrees || worldGenerator == null || overlayTilemap == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            PaintInitialTrees();
            hasPaintedInitialTrees = true;
        }

        /// <summary>특정 타일의 나무 표시를 지운다. 그 자리에 나무가 없었으면 아무 일도 안 한다.</summary>
        public void ClearTree(Vector2Int position)
        {
            if (overlayTilemap == null)
            {
                return;
            }

            overlayTilemap.SetTile(new Vector3Int(position.x, position.y, 0), null);
        }

        private void PaintInitialTrees()
        {
            int width = worldGenerator.Width;
            int height = worldGenerator.Height;
            TileBase[] tiles = new TileBase[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    TileData tileData = worldGenerator.GetTileData(x, y);
                    tiles[y * width + x] = tileData.TerrainType == TileType.Forest && tileData.WoodAmount > 0 ? treeTile : null;
                }
            }

            Vector3Int origin = worldGenerator.Origin;
            BoundsInt bounds = new BoundsInt(origin.x, origin.y, origin.z, width, height, 1);
            overlayTilemap.SetTilesBlock(bounds, tiles);
        }

        private static Tile CreateTreeTile()
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = CreateTreeSprite();
            return tile;
        }

        private static Sprite CreateTreeSprite()
        {
            const int size = 16;
            Texture2D texture = new Texture2D(size, size)
            {
                filterMode = FilterMode.Point
            };

            Color trunkColor = new Color(0.36f, 0.25f, 0.16f);
            Color canopyColor = new Color(0.18f, 0.45f, 0.2f);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color color = clear;

                    if (y < 4)
                    {
                        if (x >= 6 && x <= 9)
                        {
                            color = trunkColor; // 줄기
                        }
                    }
                    else
                    {
                        int level = (y - 4) / 2;
                        int halfWidth = Mathf.Max(0, 6 - level);

                        if (Mathf.Abs(x - 8) <= halfWidth)
                        {
                            color = canopyColor; // 삼각형 모양 나뭇잎
                        }
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
