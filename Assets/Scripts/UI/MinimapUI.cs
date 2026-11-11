using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 화면 왼쪽 아래 미니맵 (2026-10-20 사용자 요청).
    ///
    /// 맵 크기(200x200) 텍스처 한 장(픽셀 1 = 타일 1)을 RawImage로 보여준다. refreshInterval마다
    /// 지형 색 → 안개(FogOfWar와 같은 규칙: 미탐색 검정 / 본 적 있음 어둡게) → 정착지·보이는 사람·동물 점 →
    /// 카메라가 보고 있는 범위(흰 테두리) 순서로 다시 칠한다. 안개 밖의 사람·동물은 찍지 않는다 — 플레이어는 믿는 자를 통해서만 본다.
    ///
    /// 미니맵을 클릭하거나 드래그하면 카메라가 그 지점으로 옮겨진다(카메라 조작일 뿐, 사람에게 명령하는 경로가 아니다).
    /// 다른 UI처럼 빈 오브젝트 하나에 붙이면 패널·이미지를 코드로 만든다.
    /// </summary>
    public class MinimapUI : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private CameraController cameraController;
        [Tooltip("미니맵 이미지 한 변의 화면 픽셀 크기.")]
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private static readonly Color32 UnexploredColor = new Color32(10, 9, 8, 255);
        private static readonly Color32 SettlementColor = new Color32(255, 210, 90, 255);
        private static readonly Color32 HumanColor = new Color32(255, 255, 255, 255);
        private static readonly Color32 BelieverColor = new Color32(255, 235, 150, 255);
        private static readonly Color32 AnimalColor = new Color32(170, 105, 60, 255);
        private static readonly Color32 PossessedColor = new Color32(120, 230, 255, 255);
        private static readonly Color32 ViewRectColor = new Color32(255, 255, 255, 255);
        private const float ExploredBrightness = 0.45f;

        private Texture2D texture;
        private Color32[] terrainPixels;
        private Color32[] pixels;
        private RawImage mapImage;
        private Camera cam;
        private int width;
        private int height;
        private float refreshTimer;
        private int terrainVersion = -1;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindAnyObjectByType<FogOfWar>();
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            if (cameraController == null)
            {
                cameraController = FindAnyObjectByType<CameraController>();
            }

            cam = cameraController != null ? cameraController.GetComponent<Camera>() : Camera.main;
            BuildUi();
        }

        private void Update()
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            if (texture == null)
            {
                Initialize();
            }

            refreshTimer -= Time.unscaledDeltaTime;

            if (refreshTimer > 0f)
            {
                return;
            }

            refreshTimer = refreshInterval;

            if (terrainVersion != worldGenerator.TerrainVersion)
            {
                ReadTerrain();
            }

            Redraw();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            MoveCameraTo(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            MoveCameraTo(eventData);
        }

        private void MoveCameraTo(PointerEventData eventData)
        {
            if (cameraController == null || texture == null)
            {
                return;
            }

            RectTransform rect = mapImage.rectTransform;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            // 이미지 안의 위치(0~1) → 타일 좌표 → 월드 좌표
            // 미니맵은 탐색한 땅만 확대해 보여 주므로(uvRect) 화면 안 위치를 그 범위로 바꾼다
            float u = Mathf.Clamp01((local.x - rect.rect.xMin) / rect.rect.width);
            float v = Mathf.Clamp01((local.y - rect.rect.yMin) / rect.rect.height);
            Rect view = mapImage.uvRect;
            Vector3Int origin = worldGenerator.Origin;
            cameraController.FocusOn(new Vector2(origin.x + (view.x + u * view.width) * width, origin.y + (view.y + v * view.height) * height));
        }

        private void Initialize()
        {
            width = worldGenerator.Width;
            height = worldGenerator.Height;
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            mapImage.texture = texture;

            // 지형 색은 미리 계산해 두고, 지형이 바뀌면(WorldGenerator.TerrainVersion) 다시 읽는다.
            terrainPixels = new Color32[width * height];
            pixels = new Color32[width * height];

            ReadTerrain();
        }

        private void ReadTerrain()
        {
            terrainVersion = worldGenerator.TerrainVersion;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    terrainPixels[y * width + x] = GetTerrainColor(worldGenerator.GetTileType(x, y));
                }
            }
        }

        private void Redraw()
        {
            // 탐색한 땅의 범위 — 미니맵이 이 범위를 채우도록 확대한다(2026-11-02 10단계: 처음엔 맵 대부분이 미탐색이라 섬이 작게 보였다)
            int minX = width, minY = height, maxX = -1, maxY = -1;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    Vector2Int tile = new Vector2Int(x, y);

                    if (fogOfWar == null || fogOfWar.IsVisible(tile))
                    {
                        pixels[index] = terrainPixels[index];
                    }
                    else if (fogOfWar.IsExplored(tile))
                    {
                        pixels[index] = Darken(terrainPixels[index], ExploredBrightness);
                    }
                    else
                    {
                        pixels[index] = UnexploredColor;
                        continue;
                    }

                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            FitViewToExplored(minX, minY, maxX, maxY);

            DrawSettlements();
            DrawAnimals();
            DrawHumans();
            DrawViewRect();

            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void DrawSettlements()
        {
            if (simulationManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = simulationManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (SimulationIds.IsAssigned(tribe.SettlementId) && IsSeen(tribe.SettlementPosition))
                {
                    DrawDot(tribe.SettlementPosition, 2, SettlementColor);
                }
            }
        }

        private void DrawAnimals()
        {
            if (animalManager == null)
            {
                return;
            }

            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];

                if (animal.IsAlive && IsVisible(animal.Tile))
                {
                    DrawDot(animal.Tile, animal.IsPossessed ? 1 : 0, animal.IsPossessed ? PossessedColor : AnimalColor);
                }
            }
        }

        private void DrawHumans()
        {
            if (humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && IsVisible(human.Position))
                {
                    DrawDot(human.Position, 1, human.IsBeliever ? BelieverColor : HumanColor);
                }
            }
        }

        /// <summary>메인 카메라가 지금 보고 있는 범위를 흰 테두리로 그린다.</summary>
        private void DrawViewRect()
        {
            if (cam == null || !cam.orthographic)
            {
                return;
            }

            Vector3Int origin = worldGenerator.Origin;
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector3 center = cam.transform.position;
            int xMin = Mathf.FloorToInt(center.x - halfWidth) - origin.x;
            int xMax = Mathf.FloorToInt(center.x + halfWidth) - origin.x;
            int yMin = Mathf.FloorToInt(center.y - halfHeight) - origin.y;
            int yMax = Mathf.FloorToInt(center.y + halfHeight) - origin.y;

            for (int x = xMin; x <= xMax; x++)
            {
                SetPixel(x, yMin, ViewRectColor);
                SetPixel(x, yMax, ViewRectColor);
            }

            for (int y = yMin; y <= yMax; y++)
            {
                SetPixel(xMin, y, ViewRectColor);
                SetPixel(xMax, y, ViewRectColor);
            }
        }

        private bool IsVisible(Vector2Int tile)
        {
            return fogOfWar == null || fogOfWar.IsVisible(tile);
        }

        private bool IsSeen(Vector2Int tile)
        {
            return fogOfWar == null || fogOfWar.IsExplored(tile);
        }

        /// <summary>radius 0 = 1픽셀, 1 = 3x3, 2 = 5x5. 미니맵은 1픽셀이 1칸이라 점을 조금 키워야 눈에 띈다.</summary>
        private void DrawDot(Vector2Int tile, int radius, Color32 color)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    SetPixel(tile.x + dx, tile.y + dy, color);
                }
            }
        }

        /// <summary>탐색한 범위를 담는 정사각형(+여백)으로 uvRect를 맞춘다. 탐색한 곳이 없으면 맵 전체.</summary>
        private void FitViewToExplored(int minX, int minY, int maxX, int maxY)
        {
            if (maxX < 0)
            {
                mapImage.uvRect = new Rect(0f, 0f, 1f, 1f);
                return;
            }

            float margin = UITheme.Style.minimapMargin;
            float size = Mathf.Max(maxX - minX + 1, maxY - minY + 1) + margin * 2f;
            size = Mathf.Clamp(size, UITheme.Style.minimapMinTiles, Mathf.Max(width, height));
            float centerX = (minX + maxX + 1) * 0.5f;
            float centerY = (minY + maxY + 1) * 0.5f;
            float left = Mathf.Clamp(centerX - size * 0.5f, 0f, Mathf.Max(0f, width - size));
            float bottom = Mathf.Clamp(centerY - size * 0.5f, 0f, Mathf.Max(0f, height - size));
            mapImage.uvRect = new Rect(left / width, bottom / height, size / width, size / height);
        }

        private void SetPixel(int x, int y, Color32 color)
        {
            if (x >= 0 && x < width && y >= 0 && y < height)
            {
                pixels[y * width + x] = color;
            }
        }

        private static Color32 Darken(Color32 color, float brightness)
        {
            return new Color32((byte)(color.r * brightness), (byte)(color.g * brightness), (byte)(color.b * brightness), 255);
        }

        /// <summary>타일 스프라이트(Assets/Sprites/tile_*.png)의 대표 색에 맞춘 지형 색.</summary>
        private static Color32 GetTerrainColor(TileType type)
        {
            switch (type)
            {
                case TileType.Plain: return new Color32(150, 190, 100, 255);
                case TileType.Forest: return new Color32(62, 118, 62, 255);
                case TileType.Hill: return new Color32(150, 135, 95, 255);
                case TileType.Mountain: return new Color32(125, 122, 128, 255);
                case TileType.Water: return new Color32(50, 100, 185, 255);
                case TileType.River: return new Color32(80, 140, 215, 255);
                case TileType.Coast: return new Color32(215, 200, 140, 255);
                case TileType.Wetland: return new Color32(70, 130, 120, 255);
                case TileType.Floodplain: return new Color32(175, 200, 110, 255);
                case TileType.Shrub: return new Color32(105, 155, 80, 255);
                default: return new Color32(0, 0, 0, 255);
            }
        }

        private void BuildUi()
        {
            const float padding = 8f;
            RectTransform root = (RectTransform)transform;
            // 왼쪽 아래 모서리. 유닛 정보 패널(Canvas/UnitInfoPanel)은 씬에서 이 위로 올려 두었다.
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            root.anchoredPosition = new Vector2(16f, 16f);
            float mapSize = UITheme.Style.minimapSize; // 박스 크기는 UIStyleConfig(기본 240)
            root.sizeDelta = new Vector2(mapSize + padding * 2f, mapSize + padding * 2f);
            UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

            GameObject imageObject = new GameObject("MapImage", typeof(RectTransform));
            imageObject.transform.SetParent(transform, false);
            RectTransform imageRect = (RectTransform)imageObject.transform;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = new Vector2(padding, padding);
            imageRect.offsetMax = new Vector2(-padding, -padding);

            mapImage = imageObject.AddComponent<RawImage>();
            mapImage.color = Color.white;
            // 클릭은 부모(이 오브젝트)의 IPointerDownHandler가 받는다 — RawImage가 레이캐스트를 받아 부모로 올려 보낸다.
            mapImage.raycastTarget = true;
        }
    }
}
