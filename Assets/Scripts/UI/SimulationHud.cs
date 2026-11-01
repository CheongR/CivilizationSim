using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
/// <summary>
/// 왼쪽 위 "부족 현황" 패널 — 우리 부족의 규모·지도자·씨족·상태·체제, 그리고 알고 있는 이웃 부족.
/// (4번 스펙 18항 "현재 상황 확인 UI + 디버그 정보"에서 시작했다.)
/// (2026-11-02 사용자 요청 "UI 정보를 성격에 따라 묶기": 영어 약어 한 줄 → 항목별 줄로 풀고, "최근 사건"은
/// 사건 정보 묶음(오른쪽 열의 기록창 EventFeedUI)과 겹쳐 뺐다. 부패 예상은 위 띠의 "경제 현황"으로.)
///
/// UnitInfoUI와 같은 방식으로 빈 RectTransform(Panel) 위에 텍스트를 코드로 만든다 — Text 오브젝트를
/// Editor에서 하나씩 만들어 드래그로 연결하던 예전 방식은 실수하기 쉬웠다(2026-09-14). 이 오브젝트에는 빈 Panel만 있으면 된다.
///
/// ⚠ 임시: 성향·만족·통제 수치는 정확한 값을 그대로 보여준다(디버그 겸용) — "마음의 해상도" 적용 시 바꿀 대상.
/// </summary>
public class SimulationHud : MonoBehaviour
{
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private SettlementManager settlementManager;
    [SerializeField] private CrossroadsSystem crossroadsSystem;
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

    private readonly StringBuilder builder = new StringBuilder();
    private readonly StringBuilder detailBuilder = new StringBuilder();
    private Text playerTribeText;
    private Text playerDetailText;
    private Text neighborTitleText;
    private Text neighborText;
    private Text foldText;
    // 상세(씨족·만족·성향·갈림길·이웃)는 접어 둔다 — UIControls 2.1 "평상시에는 핵심 정보만, 상세는 패널 확장으로".
    // ⚠ 임시: 기본 접힘(UIControls 7 "부족 현황의 접기 방식" 미확정)
    private bool detailExpanded;
    private float refreshTimer;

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

        RefreshPlayerTribe();
        RefreshNeighbors();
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

    private void RefreshPlayerTribe()
    {
        // 디자인 규칙 3(UITheme): 규모·지도자·앓는 사람은 본문(summary), 나머지는 작은 글씨(detail)
        builder.Clear();
        detailBuilder.Clear();

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];

            // 타 부족(수치)은 아래 "이웃 부족"에서
            if (tribe.IsNumeric)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
                detailBuilder.AppendLine();
            }

            // 규모 — 사람 수, 씨족 수, 정착지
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

            Settlement settlement = settlementManager != null ? settlementManager.GetSettlement(tribe.SettlementId) : null;
            builder.Append(UITheme.Strong(tribe.Name)).Append("  사람 ").Append(UITheme.Strong(members.ToString())).Append("명")
                .Append(UITheme.Small($"  ·  씨족 {tribe.Clans.Count}  ·  " + (settlement != null ? $"정착지 ({settlement.Position.x}, {settlement.Position.y})" : "정착지 없음")))
                .AppendLine();

            // 지도자 — 권위는 지도자 개인의 수치(2026-10-28)
            Human leader = GetLeader(tribe);
            builder.Append("지도자 ").Append(UITheme.Strong(leader != null ? leader.Name : "없음"));

            if (leader != null)
            {
                builder.Append(UITheme.Small($"  권위 {leader.Authority:0.0}"));

                if (leader.HasBlessing)
                {
                    builder.Append("  ·  가호 ").Append(BlessingKindText.DisplayName(leader.ActiveBlessing))
                        .Append(' ').Append(leader.BlessingDaysLeft).Append("일");
                }
            }

            // 앓는 사람(필수 25) — 생기면 눈에 띄게
            if (sick > 0)
            {
                builder.AppendLine().Append("앓는 사람 ").Append(UITheme.Strong(sick.ToString()))
                    .Append(UITheme.Small($" ({tribe.DiseasePolicy})"));
            }

            // 씨족과 불만(필수 24)
            for (int c = 0; c < tribe.Clans.Count; c++)
            {
                Clan clan = tribe.Clans[c];
                int clanMembers = 0;

                for (int h = 0; h < simulationManager.Humans.Count; h++)
                {
                    if (simulationManager.Humans[h].IsAlive && simulationManager.Humans[h].ClanId == clan.Id)
                    {
                        clanMembers++;
                    }
                }

                detailBuilder.Append(c == 0 ? "씨족: " : ", ").Append(clan.Name).Append(' ').Append(clanMembers)
                    .Append("명(불만 ").Append(clan.Discontent.ToString("0")).Append(')');
            }

            if (tribe.Clans.Count > 0)
            {
                detailBuilder.AppendLine();
            }

            // 상태 — 만족·통제·도구, 성향
            detailBuilder.Append("만족 ").Append(tribe.Satisfaction).Append(" · 통제 ").Append(tribe.Control)
                .Append(" · 도구 ").Append(ToolTierText.Name(tribe.ToolTier)).AppendLine();
            detailBuilder.Append("성향: 무력 ").Append(tribe.Militancy).Append(" · 결속 ").Append(tribe.Cohesion)
                .Append(" · 전통 ").Append(tribe.Tradition).AppendLine();

            if (tribe.PlannedBuilding.HasValue)
            {
                detailBuilder.Append("짓기 위해 나무 모음: ").Append(BuildingTypeText.Name(tribe.PlannedBuilding.Value)).AppendLine();
            }

            // 사회 체제 갈림길(추장사회 입구) — 조건이 얼마나 찼는지
            if (tribe.SocialSystem != SocialSystem.None)
            {
                detailBuilder.Append("체제: ").Append(SocialSystemText.Name(tribe.SocialSystem));
            }
            else if (crossroadsSystem != null)
            {
                detailBuilder.Append(crossroadsSystem.IsOpened(tribe) ? "갈림길: 숙고 중" : "갈림길:");

                if (!crossroadsSystem.IsOpened(tribe))
                {
                    crossroadsSystem.DescribeConditions(tribe, detailBuilder);
                }
            }
        }

        playerTribeText.text = builder.ToString();
        playerDetailText.text = detailBuilder.ToString();
    }

    private void RefreshNeighbors()
    {
        builder.Clear();
        Tribe player = null;

        for (int p = 0; p < simulationManager.Tribes.Count; p++)
        {
            if (simulationManager.Tribes[p].IsPlayerControlled)
            {
                player = simulationManager.Tribes[p];
            }
        }

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];

            // 타 부족(수치) — 모르면 안 보이고, 알아도 수치는 흐릿하다(정찰하지 않으면 정확히 모른다, 5장)
            if (!tribe.IsNumeric || !tribe.Known || tribe.Dissolved)
            {
                continue;
            }

            int relation = player != null ? player.GetRelationTo(tribe.Id) : 0;
            builder.Append("· ").Append(tribe.Name).Append(" — 사람 ").Append(Mathf.Max(5, Mathf.RoundToInt(tribe.Population / 5f) * 5))
                .Append("명쯤 · 관계 ").Append(relation).AppendLine();
        }

        // 아는 이웃이 없으면 빈 칸을 보여 주지 않는다(UIControls 2.2 "빈 패널을 상시 노출하지 않음")
        bool hasNeighbors = builder.Length > 0;
        neighborText.text = builder.ToString();
        neighborTitleText.gameObject.SetActive(detailExpanded && hasNeighbors);
        neighborText.gameObject.SetActive(detailExpanded && hasNeighbors);
    }

    private void BuildUi()
    {
        UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);
        // 디자인 규칙(UITheme)의 배경·글자 단계를 그대로 쓴다

        VerticalLayoutGroup layout = GetOrAddComponent<VerticalLayoutGroup>();
        int padding = Mathf.RoundToInt(UITheme.PanelPadding);
        layout.padding = new RectOffset(padding, padding, padding - 2, padding - 2);
        layout.spacing = UITheme.RowSpacing;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = GetOrAddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreateText("Title", UITheme.TextRole.Title, 0f).text = "부족 현황";
        playerTribeText = CreateText("PlayerTribe", UITheme.TextRole.Body, 360f);

        // 접기·펼치기 — 글자 자체를 버튼으로(다른 패널과 같은 문구, UITheme.FoldLabel)
        foldText = CreateText("FoldToggle", UITheme.TextRole.Caption, 0f);
        foldText.raycastTarget = true;
        Button foldButton = foldText.gameObject.AddComponent<Button>();
        foldButton.transition = Selectable.Transition.None;
        foldButton.targetGraphic = foldText;
        foldButton.onClick.AddListener(ToggleDetail);

        playerDetailText = CreateText("PlayerDetail", UITheme.TextRole.Caption, 360f);
        neighborTitleText = CreateText("NeighborTitle", UITheme.TextRole.Title, 0f);
        neighborTitleText.text = "이웃 부족";
        neighborText = CreateText("Neighbors", UITheme.TextRole.Caption, 360f);
        ApplyFold();
    }

    private void ToggleDetail()
    {
        detailExpanded = !detailExpanded;
        ApplyFold();
        Refresh();
    }

    private void ApplyFold()
    {
        foldText.text = "상세 " + UITheme.FoldLabel(detailExpanded, true);
        playerDetailText.gameObject.SetActive(detailExpanded);

        if (!detailExpanded)
        {
            neighborTitleText.gameObject.SetActive(false);
            neighborText.gameObject.SetActive(false);
        }
    }

    private Text CreateText(string name, UITheme.TextRole role, float preferredWidth)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);

        Text text = UITheme.StyleText(go.AddComponent<Text>(), role);
        text.alignment = TextAnchor.UpperLeft;
        text.raycastTarget = false;

        if (preferredWidth > 0f)
        {
            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = preferredWidth;
        }

        return text;
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
}
