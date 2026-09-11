using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationSim.World
{
/// <summary>
/// 마우스 왼쪽 버튼을 드래그해서 플레이어 부족의 배회 구역(Tribe.WanderArea)을 다시 지정한다.
/// 드래그 중에는 반투명 사각형으로 미리보기를 보여주고, 마우스를 떼면 그 사각형을 타일 좌표로
/// 바꿔 Tribe.SetCustomWanderArea에 넘긴다.
///
/// 정착지가 생기면 TribeManager.AttachSettlement가 자동으로 정착지 중심 사각형을 잡아주는데
/// (Tribe.SetAutoWanderArea), 여기서 한 번이라도 드래그로 직접 지정하면 Tribe.HasCustomWanderArea가
/// true가 되어 그 뒤로는 정착지가 옮겨져도 자동 갱신하지 않고 플레이어가 정한 구역을 그대로 쓴다.
///
/// 왼쪽 클릭 드래그는 기본적으로 UnitSelector(유닛 선택) 몫이다. 이 스크립트는
/// MapInteractionModeController.Mode가 DesignateWanderArea일 때만(= MapModeToggleUI 버튼을
/// 눌러 그 모드로 바꿨을 때만) 드래그에 반응한다.
///
/// 이 모드인 동안에는 지금 지정되어 있는 구역을 주황색 사각형으로 항상 보여주고(currentAreaRect),
/// 그 사각형 안을 오른쪽 클릭하면 TribeManager.ResetWanderAreaToAuto로 지운다(정착지 중심 자동
/// 구역으로 되돌아감).
/// </summary>
public class WanderAreaDesignator : MonoBehaviour
{
    [SerializeField] private TribeManager tribeManager;
    [SerializeField] private MapInteractionModeController modeController;
    [Tooltip("이보다 작게 드래그하면(실수로 클릭한 수준) 무시하고 기존 구역을 그대로 둔다.")]
    [SerializeField, Min(1)] private int minDragTiles = 2;
    [SerializeField] private Color previewColor = new Color(0.3f, 0.9f, 0.4f, 0.25f);
    [SerializeField] private Color currentAreaColor = new Color(0.95f, 0.6f, 0.15f, 0.25f);

    private Camera cam;
    private RectTransform previewRect;
    private RectTransform currentAreaRect;
    private bool isDragging;
    private Vector2 dragStartScreen;

    private void Awake()
    {
        cam = Camera.main;

        if (tribeManager == null)
        {
            tribeManager = FindAnyObjectByType<TribeManager>();
        }

        if (modeController == null)
        {
            modeController = FindAnyObjectByType<MapInteractionModeController>();
        }

        BuildPreviewUi();
    }

    private void Update()
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null)
        {
            return;
        }

        bool isActiveMode = modeController != null && modeController.Mode == MapInteractionMode.DesignateWanderArea;

        if (!isActiveMode)
        {
            if (isDragging)
            {
                // 드래그 도중 모드가 바뀌면 미리보기를 지우고 조용히 취소한다.
                isDragging = false;
                previewRect.gameObject.SetActive(false);
            }

            currentAreaRect.gameObject.SetActive(false);
            return;
        }

        UpdateCurrentAreaIndicator();

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUi())
        {
            dragStartScreen = Input.mousePosition;
            isDragging = true;
            previewRect.gameObject.SetActive(true);
        }

        if (isDragging)
        {
            UpdatePreviewRect(dragStartScreen, Input.mousePosition);

            if (Input.GetMouseButtonUp(0))
            {
                isDragging = false;
                previewRect.gameObject.SetActive(false);
                TryCommitArea(dragStartScreen, Input.mousePosition);
            }
        }

        if (Input.GetMouseButtonDown(1) && !IsPointerOverUi())
        {
            TryClearAreaAtClick(Input.mousePosition);
        }
    }

    /// <summary>지정 모드인 동안 지금 부족의 배회 구역을 주황 사각형으로 계속 보여준다.</summary>
    private void UpdateCurrentAreaIndicator()
    {
        Tribe playerTribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

        if (playerTribe == null || playerTribe.WanderArea.width <= 0 || playerTribe.WanderArea.height <= 0)
        {
            currentAreaRect.gameObject.SetActive(false);
            return;
        }

        RectInt area = playerTribe.WanderArea;
        Vector3 screenMin = cam.WorldToScreenPoint(new Vector3(area.xMin, area.yMin, 0f));
        Vector3 screenMax = cam.WorldToScreenPoint(new Vector3(area.xMax, area.yMax, 0f));
        Vector2 min = Vector2.Min(screenMin, screenMax);
        Vector2 max = Vector2.Max(screenMin, screenMax);

        currentAreaRect.gameObject.SetActive(true);
        currentAreaRect.position = min;
        currentAreaRect.sizeDelta = max - min;
    }

    /// <summary>오른쪽 클릭한 위치가 지금 부족의 배회 구역 안이면 구역을 지우고 자동 모드로 되돌린다.</summary>
    private void TryClearAreaAtClick(Vector2 screenPosition)
    {
        if (tribeManager == null)
        {
            return;
        }

        Tribe playerTribe = tribeManager.GetPlayerTribe();

        if (playerTribe == null || playerTribe.WanderArea.width <= 0 || playerTribe.WanderArea.height <= 0)
        {
            return;
        }

        Vector2Int clickedTile = ScreenToTile(screenPosition);
        RectInt area = playerTribe.WanderArea;
        bool insideArea = clickedTile.x >= area.xMin && clickedTile.x < area.xMax
            && clickedTile.y >= area.yMin && clickedTile.y < area.yMax;

        if (!insideArea)
        {
            return;
        }

        tribeManager.ResetWanderAreaToAuto(playerTribe);
        Debug.Log($"[WanderAreaDesignator] {playerTribe.Name} 배회 구역을 지우고 자동(정착지 중심) 모드로 되돌렸습니다.");
    }

    private static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void TryCommitArea(Vector2 startScreen, Vector2 endScreen)
    {
        if (tribeManager == null)
        {
            return;
        }

        Vector2Int startTile = ScreenToTile(startScreen);
        Vector2Int endTile = ScreenToTile(endScreen);

        int minX = Mathf.Min(startTile.x, endTile.x);
        int minY = Mathf.Min(startTile.y, endTile.y);
        int maxX = Mathf.Max(startTile.x, endTile.x);
        int maxY = Mathf.Max(startTile.y, endTile.y);
        int width = maxX - minX + 1;
        int height = maxY - minY + 1;

        if (width < minDragTiles || height < minDragTiles)
        {
            return; // 실수로 클릭한 수준 — 구역을 지워버리지 않도록 무시
        }

        Tribe playerTribe = tribeManager.GetPlayerTribe();

        if (playerTribe == null)
        {
            return;
        }

        playerTribe.SetCustomWanderArea(new RectInt(minX, minY, width, height));
        Debug.Log($"[WanderAreaDesignator] {playerTribe.Name} 배회 구역을 ({minX},{minY}) ~ ({maxX},{maxY})로 지정했습니다.");
    }

    private Vector2Int ScreenToTile(Vector2 screenPosition)
    {
        Vector3 world = cam.ScreenToWorldPoint(screenPosition);
        return new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
    }

    private void UpdatePreviewRect(Vector2 startScreen, Vector2 currentScreen)
    {
        Vector2 min = Vector2.Min(startScreen, currentScreen);
        Vector2 max = Vector2.Max(startScreen, currentScreen);

        previewRect.position = min;
        previewRect.sizeDelta = max - min;
    }

    private void BuildPreviewUi()
    {
        GameObject canvasGo = new GameObject("WanderAreaPreviewCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        Canvas previewCanvas = canvasGo.AddComponent<Canvas>();
        previewCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>();

        previewRect = CreateOverlayRect(canvasGo.transform, "DragPreview", previewColor);
        currentAreaRect = CreateOverlayRect(canvasGo.transform, "CurrentArea", currentAreaColor);
    }

    private static RectTransform CreateOverlayRect(Transform parent, string name, Color color)
    {
        GameObject rectGo = new GameObject(name, typeof(RectTransform));
        rectGo.transform.SetParent(parent, false);
        Image image = rectGo.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = rectGo.GetComponent<RectTransform>();
        rect.pivot = Vector2.zero;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rectGo.SetActive(false);
        return rect;
    }
}
}
