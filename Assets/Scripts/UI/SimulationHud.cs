using System.Collections.Generic;
using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
/// <summary>
/// 왼쪽 위 "부족 현황" 패널 (4번 스펙 18항 "현재 상황 확인 UI"에서 시작).
/// 2026-11-02 "메인 화면 가독성 개선" 6단계 — 폭 320으로 제한하고 다음처럼 나눴다.
/// - 머리: 부족 이름 + "부족 · n명" + 접기 버튼
/// - 요약(라벨/값 2열): 지도자(이름 · 권위 단계), 씨족, 만족, 결속, 도구 — **내부 수치는 단계 문구로**(구간은 UIStyleConfig)
/// - 경고 줄: 씨족 불만이 기준을 넘을 때만(노란 배경 + 경고 아이콘 + 문장)
/// - 다음 단계까지: 갈림길 조건마다 진행 막대 + 수치
/// - 펼친 상태: 통제·성향·씨족 불만·앓는 사람·짓는 것·정착지 좌표·이웃 부족
/// 정확한 내부 수치(만족·통제·무력·결속·전통·부패 예상)는 디버그 오버레이(DebugOverlayUI, ` 키)로 옮겼다.
/// "최근 사건"은 기록창(EventFeedUI)과 겹쳐 이미 뺐다(2026-11-02).
/// </summary>
public class SimulationHud : MonoBehaviour
{
    private const float Width = 320f;
    private const float LabelWidth = 56f;

    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private SettlementManager settlementManager;
    [SerializeField] private CrossroadsSystem crossroadsSystem;
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

    private readonly StringBuilder builder = new StringBuilder();
    private readonly List<CrossroadsSystem.Condition> conditions = new List<CrossroadsSystem.Condition>();
    private readonly List<ConditionRow> conditionRows = new List<ConditionRow>();
    private Text nameText;
    private Text countText;
    private Text foldText;
    private Text leaderValue;
    private Text clanValue;
    private Text satisfactionValue;
    private Text cohesionValue;
    private Text toolValue;
    private GameObject warningRow;
    private Text warningText;
    private Text stageTitle;
    private RectTransform conditionList;
    private GameObject detailSection;
    private Text detailText;
    private Text neighborTitleText;
    private Text neighborText;
    private float refreshTimer;
    // ⚠ 임시: 기본 접힘(UIControls 7 "부족 현황의 접기 방식" 미확정)
    private bool detailExpanded;

    private class ConditionRow
    {
        public GameObject Root;
        public Text Label;
        public Text Value;
        public RectTransform Fill;
        public Image FillImage;
    }

    private void Awake()
    {
        if (simulationManager == null)
        {
            simulationManager = FindAnyObjectByType<SimulationManager>();
        }

        if (settlementManager == null)
        {
            settlementManager = FindAnyObjectByType<SettlementManager>();
        }

        if (crossroadsSystem == null)
        {
            crossroadsSystem = FindAnyObjectByType<CrossroadsSystem>();
        }

        BuildUi();
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer > 0f)
        {
            return;
        }

        refreshTimer = refreshInterval;
        Refresh();
    }

    private void Refresh()
    {
        if (simulationManager == null)
        {
            return;
        }

        Tribe tribe = FindPlayerTribe();

        if (tribe == null)
        {
            return;
        }

        int members = 0;
        int sick = 0;

        for (int h = 0; h < simulationManager.Humans.Count; h++)
        {
            Human human = simulationManager.Humans[h];

            if (human.IsAlive && human.TribeId == tribe.Id)
            {
                members++;

                if (human.Sick)
                {
                    sick++;
                }
            }
        }

        nameText.text = tribe.Name;
        countText.text = $"부족 · {members}명";
        RefreshSummary(tribe);
        RefreshWarning(tribe);
        RefreshStage(tribe);

        if (detailExpanded)
        {
            RefreshDetail(tribe, sick);
            RefreshNeighbors(tribe);
        }

        HideBodyWhenFolded();
    }

    /// <summary>
    /// 접힌 동안은 머리 줄(부족 이름·사람 수)만 보인다 — 지도자·씨족·다음 단계 같은 2층 정보는 펼쳤을 때만 보인다(화면을 지도에 내준다).
    /// </summary>
    private void HideBodyWhenFolded()
    {
        if (detailExpanded)
        {
            return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (child.name != "__Border" && child.name != "Header" && child.gameObject.activeSelf)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private Tribe FindPlayerTribe()
    {
        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            if (simulationManager.Tribes[i].IsPlayerControlled)
            {
                return simulationManager.Tribes[i];
            }
        }

        return null;
    }

    private Human GetLeader(Tribe tribe)
    {
        if (!tribe.HasLeader)
        {
            return null;
        }

        for (int i = 0; i < simulationManager.Humans.Count; i++)
        {
            if (simulationManager.Humans[i].Id == tribe.LeaderId)
            {
                return simulationManager.Humans[i];
            }
        }

        return null;
    }

    // ---------- 단계 문구 (구간은 UIStyleConfig, 임시) ----------

    /// <summary>0~100 값을 세 단계 문구로.</summary>
    private static string Stage(float value, string low, string mid, string high)
    {
        UIStyleConfig style = UITheme.Style;
        return value < style.statLowBelow ? low : value >= style.statHighFrom ? high : mid;
    }

    /// <summary>지도자 권위(상한 없음) — 0~authorityScale을 100으로 펴서 같은 구간을 쓴다.</summary>
    private static string AuthorityStage(float authority)
    {
        return Stage(authority / UITheme.Style.authorityScale * 100f, "권위 낮음", "권위 보통", "권위 높음");
    }

    private void RefreshSummary(Tribe tribe)
    {
        Human leader = GetLeader(tribe);

        if (leader == null)
        {
            leaderValue.text = "없음";
        }
        else
        {
            string blessing = leader.HasBlessing ? $" · {BlessingKindText.DisplayName(leader.ActiveBlessing)}의 가호 {leader.BlessingDaysLeft}일" : "";
            leaderValue.text = UITheme.Strong(leader.Name) + UITheme.Small($"  ·  {AuthorityStage(leader.Authority)}{blessing}");
        }

        builder.Clear();

        for (int c = 0; c < tribe.Clans.Count; c++)
        {
            Clan clan = tribe.Clans[c];
            builder.Append(c == 0 ? "" : " · ").Append(ShortClanName(clan.Name)).Append(' ').Append(CountClanMembers(clan));
        }

        clanValue.text = builder.Length > 0 ? builder.ToString() : "없음";
        satisfactionValue.text = Stage(tribe.Satisfaction, "낮음", "보통", "높음");
        cohesionValue.text = Stage(tribe.Cohesion, "약함", "보통", "강함");
        toolValue.text = ToolTierText.Name(tribe.ToolTier);
    }

    /// <summary>"곰 씨족" → "곰" (요약 칸이 좁아서).</summary>
    private static string ShortClanName(string name)
    {
        return name.EndsWith(" 씨족") ? name.Substring(0, name.Length - 3) : name;
    }

    private int CountClanMembers(Clan clan)
    {
        int count = 0;

        for (int h = 0; h < simulationManager.Humans.Count; h++)
        {
            if (simulationManager.Humans[h].IsAlive && simulationManager.Humans[h].ClanId == clan.Id)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>불만이 기준을 넘은 씨족이 있을 때만 경고 줄을 보인다(가장 불만이 큰 씨족 하나).</summary>
    private void RefreshWarning(Tribe tribe)
    {
        Clan worst = null;

        for (int c = 0; c < tribe.Clans.Count; c++)
        {
            Clan clan = tribe.Clans[c];

            if (clan.Discontent >= UITheme.Style.clanDiscontentWarning && (worst == null || clan.Discontent > worst.Discontent))
            {
                worst = clan;
            }
        }

        warningRow.SetActive(worst != null);

        if (worst != null)
        {
            warningText.text = $"{worst.Name}에 불만이 쌓이고 있음";
        }
    }

    /// <summary>다음 단계까지 — 갈림길 조건마다 진행 막대 + 수치. 체제가 정해졌으면 체제 이름만.</summary>
    private void RefreshStage(Tribe tribe)
    {
        if (tribe.SocialSystem != SocialSystem.None)
        {
            stageTitle.text = "체제: " + SocialSystemText.Name(tribe.SocialSystem);
            conditionList.gameObject.SetActive(false);
            return;
        }

        bool deliberating = crossroadsSystem != null && crossroadsSystem.IsOpened(tribe);
        stageTitle.text = deliberating ? "다음 단계 — 부족이 숙고 중" : "다음 단계까지";
        conditionList.gameObject.SetActive(!deliberating);

        if (deliberating || crossroadsSystem == null)
        {
            return;
        }

        crossroadsSystem.GetConditions(tribe, conditions);

        for (int i = 0; i < conditions.Count; i++)
        {
            ConditionRow row = i < conditionRows.Count ? conditionRows[i] : CreateConditionRow();
            CrossroadsSystem.Condition condition = conditions[i];
            row.Root.SetActive(true);
            row.Label.text = condition.Label;
            row.Value.text = condition.Met
                ? UITheme.Colored($"{condition.Current:0}/{condition.Target:0}{condition.Unit} ✓", UITheme.TextGain)
                : $"{condition.Current:0}/{condition.Target:0}{condition.Unit}";
            float ratio = condition.Target > 0f ? Mathf.Clamp01(condition.Current / condition.Target) : 1f;
            row.Fill.anchorMax = new Vector2(ratio, 1f);
            row.FillImage.color = condition.Met ? UITheme.TextGain : UITheme.TextPrimary;
        }

        for (int i = conditions.Count; i < conditionRows.Count; i++)
        {
            conditionRows[i].Root.SetActive(false);
        }
    }

    private void RefreshDetail(Tribe tribe, int sick)
    {
        builder.Clear();
        builder.Append("통제: ").Append(Stage(tribe.Control, "약함", "보통", "강함")).AppendLine();
        builder.Append("성향: 무력 ").Append(Stage(tribe.Militancy, "약함", "보통", "강함"))
            .Append(" · 결속 ").Append(Stage(tribe.Cohesion, "약함", "보통", "강함"))
            .Append(" · 전통 ").Append(Stage(tribe.Tradition, "약함", "보통", "강함")).AppendLine();

        for (int c = 0; c < tribe.Clans.Count; c++)
        {
            Clan clan = tribe.Clans[c];
            builder.Append(c == 0 ? "씨족 불만: " : " · ").Append(ShortClanName(clan.Name)).Append(' ').Append(Stage(clan.Discontent, "낮음", "보통", "높음"));
        }

        if (tribe.Clans.Count > 0)
        {
            builder.AppendLine();
        }

        builder.Append("앓는 사람: ").Append(sick > 0 ? $"{sick}명 ({DiseasePolicyText(tribe.DiseasePolicy)})" : "없음").AppendLine();
        builder.Append("짓는 것: ").Append(tribe.PlannedBuilding.HasValue ? BuildingTypeText.Name(tribe.PlannedBuilding.Value) + " (나무 모으는 중)" : "없음").AppendLine();

        Settlement settlement = settlementManager != null ? settlementManager.GetSettlement(tribe.SettlementId) : null;
        builder.Append("정착지: ").Append(settlement != null ? $"({settlement.Position.x}, {settlement.Position.y})" : "없음");
        detailText.text = builder.ToString();
    }

    private static string DiseasePolicyText(DiseasePolicy policy)
    {
        switch (policy)
        {
            case DiseasePolicy.Isolate: return "격리";
            case DiseasePolicy.Ritual: return "의식";
            case DiseasePolicy.Endure: return "견딤";
            default: return "대응 없음";
        }
    }

    private void RefreshNeighbors(Tribe player)
    {
        builder.Clear();

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];

            // 타 부족(수치) — 모르면 안 보이고, 알아도 수치는 흐릿하다(정찰하지 않으면 정확히 모른다, 5장)
            if (!tribe.IsNumeric || !tribe.Known || tribe.Dissolved)
            {
                continue;
            }

            builder.Append("· ").Append(tribe.Name).Append(" — 사람 ").Append(Mathf.Max(5, Mathf.RoundToInt(tribe.Population / 5f) * 5))
                .Append("명쯤 · 관계 ").Append(player.GetRelationTo(tribe.Id)).AppendLine();
        }

        // 아는 이웃이 없으면 빈 칸을 보여 주지 않는다(UIControls 2.2)
        bool hasNeighbors = builder.Length > 0;
        neighborText.text = builder.ToString();
        neighborTitleText.gameObject.SetActive(hasNeighbors);
        neighborText.gameObject.SetActive(hasNeighbors);
    }

    // ---------- UI 만들기 ----------

    private void BuildUi()
    {
        RectTransform root = (RectTransform)transform;
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(UITheme.ScreenEdge, -(ResourceBarUI.Height + UITheme.PanelGap + 4f));
        root.sizeDelta = new Vector2(Width, root.sizeDelta.y);
        UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

        int padding = Mathf.RoundToInt(UITheme.PanelPadding);
        VerticalLayoutGroup layout = GetOrAddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding - 4, padding);
        layout.spacing = UITheme.RowSpacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = GetOrAddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 머리
        RectTransform header = CreateRow(transform, "Header", 8f);
        nameText = CreateText(header, "TribeName", UITheme.TextRole.Title);
        countText = CreateText(header, "Count", UITheme.TextRole.Caption);
        countText.fontSize = UITheme.CaptionSize + 1;
        CreateSpacer(header);
        foldText = CreateText(header, "FoldToggle", UITheme.TextRole.Caption);
        foldText.raycastTarget = true;
        Button foldButton = foldText.gameObject.AddComponent<Button>();
        foldButton.transition = Selectable.Transition.None;
        foldButton.targetGraphic = foldText;
        foldButton.onClick.AddListener(ToggleDetail);

        // 요약 — 라벨/값 2열
        leaderValue = CreateLabeledRow("지도자");
        clanValue = CreateLabeledRow("씨족");
        satisfactionValue = CreateLabeledRow("만족");
        cohesionValue = CreateLabeledRow("결속");
        toolValue = CreateLabeledRow("도구");

        // 경고 줄 — 기준을 넘을 때만
        warningRow = new GameObject("Warning", typeof(RectTransform));
        warningRow.transform.SetParent(transform, false);
        Image warningBack = warningRow.AddComponent<Image>();
        warningBack.sprite = UITheme.ChipSprite;
        warningBack.type = Image.Type.Sliced;
        Color warningColor = UITheme.TextWarning;
        warningBack.color = new Color(warningColor.r, warningColor.g, warningColor.b, UITheme.Style.warningBackgroundAlpha);
        warningBack.raycastTarget = false;
        HorizontalLayoutGroup warningLayout = warningRow.AddComponent<HorizontalLayoutGroup>();
        warningLayout.padding = new RectOffset(8, 8, 6, 6);
        warningLayout.spacing = 6f;
        warningLayout.childControlWidth = true;
        warningLayout.childControlHeight = true;
        warningLayout.childForceExpandWidth = false;
        warningLayout.childForceExpandHeight = false;
        warningLayout.childAlignment = TextAnchor.MiddleLeft;
        GameObject icon = new GameObject("Icon", typeof(RectTransform));
        icon.transform.SetParent(warningRow.transform, false);
        Image iconImage = icon.AddComponent<Image>();
        iconImage.sprite = UITheme.WarningIconSprite;
        iconImage.color = warningColor;
        iconImage.raycastTarget = false;
        LayoutElement iconLayout = icon.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = iconLayout.minWidth = 14f;
        iconLayout.preferredHeight = iconLayout.minHeight = 14f;
        warningText = CreateText(warningRow.transform, "Text", UITheme.TextRole.Body);
        warningText.color = warningColor;
        warningText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        warningRow.SetActive(false);

        // 다음 단계까지
        stageTitle = CreateText(transform, "StageTitle", UITheme.TextRole.Caption);
        GameObject listObject = new GameObject("Conditions", typeof(RectTransform));
        listObject.transform.SetParent(transform, false);
        conditionList = (RectTransform)listObject.transform;
        VerticalLayoutGroup listLayout = listObject.AddComponent<VerticalLayoutGroup>();
        listLayout.spacing = 6f;
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;

        // 펼친 상태
        detailSection = new GameObject("Detail", typeof(RectTransform));
        detailSection.transform.SetParent(transform, false);
        VerticalLayoutGroup detailLayout = detailSection.AddComponent<VerticalLayoutGroup>();
        detailLayout.spacing = UITheme.RowSpacing;
        detailLayout.childControlWidth = true;
        detailLayout.childControlHeight = true;
        detailLayout.childForceExpandWidth = true;
        detailLayout.childForceExpandHeight = false;
        detailText = CreateText(detailSection.transform, "DetailText", UITheme.TextRole.Caption);
        neighborTitleText = CreateText(detailSection.transform, "NeighborTitle", UITheme.TextRole.Caption);
        neighborTitleText.fontStyle = FontStyle.Bold;
        neighborTitleText.text = "이웃 부족";
        neighborText = CreateText(detailSection.transform, "Neighbors", UITheme.TextRole.Caption);
        ApplyFold();
    }

    private ConditionRow CreateConditionRow()
    {
        var row = new ConditionRow();
        row.Root = new GameObject("Condition", typeof(RectTransform));
        row.Root.transform.SetParent(conditionList, false);
        VerticalLayoutGroup layout = row.Root.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 3f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        RectTransform top = CreateRow(row.Root.transform, "Top", 6f);
        row.Label = CreateText(top, "Label", UITheme.TextRole.Body);
        row.Label.fontSize = UITheme.CaptionSize + 1;
        CreateSpacer(top);
        row.Value = CreateText(top, "Value", UITheme.TextRole.Caption);
        row.Value.alignment = TextAnchor.MiddleRight;

        GameObject bar = new GameObject("Bar", typeof(RectTransform));
        bar.transform.SetParent(row.Root.transform, false);
        Image back = bar.AddComponent<Image>();
        back.color = UITheme.Style.stripBottomLine;
        back.raycastTarget = false;
        bar.AddComponent<LayoutElement>().preferredHeight = 4f;

        GameObject fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(bar.transform, false);
        row.Fill = (RectTransform)fill.transform;
        row.Fill.anchorMin = Vector2.zero;
        row.Fill.anchorMax = new Vector2(0f, 1f);
        row.Fill.offsetMin = Vector2.zero;
        row.Fill.offsetMax = Vector2.zero;
        row.FillImage = fill.AddComponent<Image>();
        row.FillImage.raycastTarget = false;

        conditionRows.Add(row);
        return row;
    }

    private void ToggleDetail()
    {
        detailExpanded = !detailExpanded;
        ApplyFold();
        Refresh();
    }

    private void ApplyFold()
    {
        foldText.text = UITheme.FoldLabel(detailExpanded, true);

        if (detailExpanded)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(true);
            }
        }

        detailSection.SetActive(detailExpanded);
        HideBodyWhenFolded();
    }

    /// <summary>라벨(왼쪽, 라벨색) + 값(오른쪽 나머지, 본문) 한 줄. 값 Text를 돌려준다.</summary>
    private Text CreateLabeledRow(string label)
    {
        RectTransform row = CreateRow(transform, label + "Row", 8f);
        Text labelText = CreateText(row, "Label", UITheme.TextRole.Caption);
        labelText.fontSize = UITheme.CaptionSize + 1;
        labelText.text = label;
        LayoutElement labelLayout = labelText.gameObject.AddComponent<LayoutElement>();
        labelLayout.minWidth = labelLayout.preferredWidth = LabelWidth;
        Text value = CreateText(row, "Value", UITheme.TextRole.Body);
        value.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return value;
    }

    private static RectTransform CreateRow(Transform parent, string name, float spacing)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.MiddleLeft;
        return (RectTransform)go.transform;
    }

    private static void CreateSpacer(Transform parent)
    {
        GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(parent, false);
        spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static Text CreateText(Transform parent, string name, UITheme.TextRole role)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = UITheme.StyleText(go.AddComponent<Text>(), role);
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
}
