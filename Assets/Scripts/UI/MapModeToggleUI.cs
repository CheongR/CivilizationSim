using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
/// <summary>
/// 화면 오른쪽 위에 버튼 하나를 코드로 만들어서 MapInteractionModeController의 모드를 토글한다.
/// 기본은 Select(유닛 선택)이고, 이 버튼을 누르면 DesignateWanderArea(배회 구역 지정)로 바뀐다.
/// 다시 누르면 Select로 돌아온다. 지금 모드가 뭔지 버튼 글자와 색으로 보여준다.
/// </summary>
public class MapModeToggleUI : MonoBehaviour
{
    [SerializeField] private MapInteractionModeController modeController;
    [SerializeField] private Color selectModeColor = new Color(0.82f, 0.82f, 0.82f);
    [SerializeField] private Color designateModeColor = new Color(0.3f, 0.9f, 0.4f);

    private Button button;
    private Image buttonImage;
    private Text label;
    private Font uiFont;

    private void Awake()
    {
        if (modeController == null)
        {
            modeController = FindAnyObjectByType<MapInteractionModeController>();
        }

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUi();
    }

    private void Start()
    {
        Refresh();
    }

    private void OnButtonClicked()
    {
        if (modeController == null)
        {
            return;
        }

        modeController.ToggleWanderAreaMode();
        Refresh();
    }

    private void Refresh()
    {
        if (modeController == null)
        {
            return;
        }

        bool isDesignateMode = modeController.Mode == MapInteractionMode.DesignateWanderArea;
        label.text = isDesignateMode ? "구역 지정 중 (클릭하면 선택 모드로)" : "배회 구역 지정하기";
        buttonImage.color = isDesignateMode ? designateModeColor : selectModeColor;
    }

    private void BuildUi()
    {
        GameObject canvasGo = new GameObject("MapModeToggleCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject buttonGo = new GameObject("ToggleButton", typeof(RectTransform));
        buttonGo.transform.SetParent(canvasGo.transform, false);

        buttonImage = buttonGo.AddComponent<Image>();
        buttonImage.color = selectModeColor;

        button = buttonGo.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(OnButtonClicked);

        RectTransform buttonRect = buttonGo.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.sizeDelta = new Vector2(240f, 30f);
        buttonRect.anchoredPosition = new Vector2(-20f, -20f);

        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(buttonGo.transform, false);
        label = textGo.AddComponent<Text>();
        label.font = uiFont;
        label.fontSize = 14;
        label.color = Color.black;
        label.alignment = TextAnchor.MiddleCenter;

        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
}
