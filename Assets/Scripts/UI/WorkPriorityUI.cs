using System.Collections.Generic;
using CivilizationSim.Jobs;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
/// <summary>
/// WorkPriorityManager의 작업 우선순위를 조정하는 UI.
/// 작업 종류마다 [끔/최우선/보통/나중] 버튼 4개짜리 줄을 코드로 직접 만든다.
/// WorkPriorityManager에 새 작업 종류가 추가돼도 Editor에서 버튼을 새로 배치할 필요 없이
/// 이 스크립트가 Start 시점에 목록을 읽어서 줄을 자동으로 하나 더 그린다.
///
/// 이 오브젝트에는 빈 RectTransform(예: Panel)만 있으면 되고, 실제 버튼/글자는 전부 여기서 만든다.
/// </summary>
public class WorkPriorityUI : MonoBehaviour
{
    private static readonly string[] PriorityLabels = { "끔", "최우선", "보통", "나중" };

    [SerializeField] private WorkPriorityManager workPriorityManager;
    [SerializeField] private Color selectedColor = UITheme.ButtonSelected;
    [SerializeField] private Color normalColor = UITheme.ButtonNormal;

    private readonly List<Button[]> rowButtons = new List<Button[]>();
    private List<JobType> trackedTypes;
    private Font uiFont;

    private void Awake()
    {
        if (workPriorityManager == null)
        {
            workPriorityManager = FindAnyObjectByType<WorkPriorityManager>();
        }
    }

    private void Start()
    {
        BuildUi();
    }

    private void BuildUi()
    {
        if (workPriorityManager == null)
        {
            Debug.LogWarning($"{nameof(WorkPriorityUI)}에 {nameof(WorkPriorityManager)}가 연결되지 않았습니다.", this);
            return;
        }

        uiFont = UITheme.Font;
        UITheme.ApplyPanelStyle(gameObject, UITheme.PanelFill);

        VerticalLayoutGroup layout = GetOrAddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.padding = new RectOffset(12, 12, 10, 10);
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = GetOrAddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        trackedTypes = workPriorityManager.GetTrackedTypes();

        for (int i = 0; i < trackedTypes.Count; i++)
        {
            BuildRow(trackedTypes[i]);
        }

        RefreshAllButtonColors();
    }

    private void BuildRow(JobType type)
    {
        GameObject row = new GameObject(type + "Row", typeof(RectTransform));
        row.transform.SetParent(transform, false);

        HorizontalLayoutGroup rowLayout = row.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 4f;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;

        CreateLabel(row.transform, GetDisplayName(type), 110f, TextAnchor.MiddleLeft);

        Button[] buttons = new Button[PriorityLabels.Length];

        for (int priority = 0; priority < PriorityLabels.Length; priority++)
        {
            int capturedPriority = priority; // for 루프 변수를 그대로 클로저에 넣으면 마지막 값만 남으므로 복사해둔다.
            Button button = CreateButton(row.transform, PriorityLabels[priority], 50f);
            button.onClick.AddListener(() => OnPriorityButtonClicked(type, capturedPriority));
            buttons[priority] = button;
        }

        rowButtons.Add(buttons);
    }

    private void OnPriorityButtonClicked(JobType type, int priority)
    {
        workPriorityManager.SetPriority(type, priority);
        Debug.Log($"[WorkPriorityUI] {GetDisplayName(type)} 우선순위 -> {PriorityLabels[priority]}({priority})");
        RefreshAllButtonColors();
    }

    private void RefreshAllButtonColors()
    {
        for (int row = 0; row < trackedTypes.Count; row++)
        {
            int currentPriority = workPriorityManager.GetPriority(trackedTypes[row]);
            Button[] buttons = rowButtons[row];

            for (int priority = 0; priority < buttons.Length; priority++)
            {
                Image image = buttons[priority].targetGraphic as Image;

                if (image != null)
                {
                    UITheme.ApplyButtonStyle(image, priority == currentPriority ? selectedColor : normalColor);
                }
            }
        }
    }

    private static string GetDisplayName(JobType type)
    {
        switch (type)
        {
            case JobType.GatherFood:
                return "식량 채집";
            case JobType.ChopWood:
                return "나무 채집";
            case JobType.Build:
                return "건설";
            case JobType.Haul:
                return "운반";
            case JobType.MineStone:
                return "돌 채굴";
            case JobType.MineOre:
                return "광석 채굴";
            case JobType.Farm:
                return "농경";
            default:
                return type.ToString();
        }
    }

    private Text CreateLabel(Transform parent, string content, float preferredWidth, TextAnchor alignment)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Text text = go.AddComponent<Text>();
        text.text = content;
        text.font = uiFont;
        text.fontSize = 15;
        text.color = UITheme.TextPrimary;
        text.alignment = alignment;

        LayoutElement layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = preferredWidth;
        layoutElement.preferredHeight = 26f;

        return text;
    }

    private Button CreateButton(Transform parent, string label, float preferredWidth)
    {
        GameObject go = new GameObject(label + "Button", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        Image image = go.AddComponent<Image>();
        UITheme.ApplyButtonStyle(image, normalColor);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;

        LayoutElement layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = preferredWidth;
        layoutElement.preferredHeight = 26f;

        // 버튼 글자는 버튼 전체를 꽉 채우도록 앵커를 늘린다 (LayoutElement는 필요 없음 — 부모가 레이아웃 그룹이 아니라 버튼 자신).
        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        Text text = textGo.AddComponent<Text>();
        text.text = label;
        text.font = uiFont;
        text.fontSize = 13;
        text.color = UITheme.ButtonText;
        text.alignment = TextAnchor.MiddleCenter;

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
}
