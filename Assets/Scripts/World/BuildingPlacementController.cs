using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationSim.World
{
    /// <summary>
    /// MapInteractionMode.PlaceBuilding 모드에서 마우스가 가리키는 타일에 배치 미리보기를
    /// 보여주고, 왼쪽 클릭하면 그 자리에 건물을 짓는다. BuildMenuUI가 StartPlacing으로 이
    /// 모드를 켠다. 오른쪽 클릭하면 배치를 취소하고 Select 모드로 돌아간다 — 같은 타입을
    /// 계속 여러 개 짓고 싶으면 취소하지 말고 계속 왼쪽 클릭하면 된다.
    ///
    /// ⚠ 단순화: 미리보기는 타일 조건(걸을 수 있는지/이미 건물이 있는지/부족 영역 안인지)만
    /// 보고 색을 바꾼다. 나무가 부족한지는 반영하지 않고, 실제로 클릭했을 때만
    /// BuildingManager.TryPlaceBuilding의 실패 사유로 Console에 나온다.
    /// </summary>
    public class BuildingPlacementController : MonoBehaviour
    {
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private MapInteractionModeController modeController;
        [SerializeField] private Color validColor = new Color(0.3f, 0.9f, 0.4f, 0.5f);
        [SerializeField] private Color invalidColor = new Color(0.9f, 0.25f, 0.25f, 0.5f);

        public BuildingType PendingType { get; private set; }
        public bool IsPlacing => modeController != null && modeController.Mode == MapInteractionMode.PlaceBuilding;

        private Camera cam;
        private SpriteRenderer previewRenderer;

        private void Awake()
        {
            cam = Camera.main;

            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (modeController == null)
            {
                modeController = FindAnyObjectByType<MapInteractionModeController>();
            }

            BuildPreviewObject();
        }

        public void StartPlacing(BuildingType type)
        {
            PendingType = type;
            modeController?.SetMode(MapInteractionMode.PlaceBuilding);
        }

        public void CancelPlacing()
        {
            if (IsPlacing)
            {
                modeController?.SetMode(MapInteractionMode.Select);
            }
        }

        private void Update()
        {
            if (cam == null)
            {
                cam = Camera.main;
            }

            if (!IsPlacing || cam == null || worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                previewRenderer.enabled = false;
                return;
            }

            Vector2Int tile = ScreenToTile(Input.mousePosition);
            Tribe playerTribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
            bool canPlace = buildingManager != null && buildingManager.CanPlaceBuilding(playerTribe, PendingType, tile, worldGenerator, out _);

            // tile은 건물의 왼쪽 아래 모서리(Position)다 — 미리보기도 Building.GetFootprint만큼
            // 늘려서, 작업장(2x2)처럼 여러 칸을 차지하는 건물이 실제로 차지할 범위를 그대로 보여준다.
            Vector2Int size = Building.GetFootprint(PendingType);
            previewRenderer.enabled = true;
            previewRenderer.transform.position = new Vector3(tile.x + size.x * 0.5f, tile.y + size.y * 0.5f, 0f);
            previewRenderer.transform.localScale = new Vector3(size.x, size.y, 1f);
            previewRenderer.color = canPlace ? validColor : invalidColor;

            if (IsPointerOverUi())
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                TryPlaceAt(playerTribe, tile);
            }
            else if (Input.GetMouseButtonDown(1))
            {
                CancelPlacing();
            }
        }

        private void TryPlaceAt(Tribe playerTribe, Vector2Int tile)
        {
            if (buildingManager.TryPlaceBuilding(playerTribe, PendingType, tile, worldGenerator, out Building building, out string failReason))
            {
                Debug.Log($"[BuildingPlacementController] {playerTribe.Name}이(가) {tile}에 {building.Type} 건설 시작 (나무 {building.WoodCost} 소모, 공사량 {building.WorkRequired}).");
            }
            else
            {
                Debug.LogWarning($"[BuildingPlacementController] {tile}에 건설 실패: {failReason}");
            }
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private Vector2Int ScreenToTile(Vector2 screenPosition)
        {
            Vector3 world = cam.ScreenToWorldPoint(screenPosition);
            return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
        }

        private void BuildPreviewObject()
        {
            GameObject previewGo = new GameObject("BuildingPlacementPreview");
            previewGo.transform.SetParent(transform);
            previewRenderer = previewGo.AddComponent<SpriteRenderer>();
            previewRenderer.sprite = CreateSquareSprite();
            previewRenderer.sortingOrder = 2;
            previewRenderer.enabled = false;
        }

        private static Sprite CreateSquareSprite()
        {
            const int pixelSize = 8;
            Texture2D texture = new Texture2D(pixelSize, pixelSize)
            {
                filterMode = FilterMode.Point
            };

            Color[] pixels = new Color[pixelSize * pixelSize];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, pixelSize, pixelSize), new Vector2(0.5f, 0.5f), pixelSize);
        }
    }
}
