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
/// 4번 스펙 18항 "현재 상황 확인 UI + 디버그 정보". Day/전체 인구/부족별 자원·만족도·성장
/// 누적치/최근 이벤트 로그를 항상 화면에 보여준다.
///
/// UnitInfoUI와 같은 방식으로 빈 RectTransform(Panel) 위에 텍스트 3칸을
/// 코드로 만든다 — Text 오브젝트를 Editor에서 하나씩 만들어 드래그로 연결하던 예전 방식(이 파일의
/// 이전 버전)은 실수하기 쉬웠다(2026-09-14: UnitInfoPanel 크기 오입력, MapModeToggle 중복 생성
/// 두 버그 모두 Editor에서 수동으로 UI를 만들다 생겼다). 이 오브젝트에는 빈 Panel만 있으면 된다.
/// </summary>
public class SimulationHud : MonoBehaviour
{
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private CivilizationSim.Society.FoodDecaySystem foodDecaySystem;
    [SerializeField] private CrossroadsSystem crossroadsSystem;
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;
    [Tooltip("이벤트 로그 패널에 최근 몇 줄까지 보여줄지. 전체 로그는 SimulationManager.Events에 계속 쌓인다.")]
    [SerializeField, Min(1)] private int maxEventLines = 8;

    private readonly StringBuilder builder = new StringBuilder();
    private Text summaryText;
    private Text tribeText;
    private Text eventLogText;
    private Font uiFont;
    private float refreshTimer;

    private void Awake()
    {
        if (simulationManager == null)
        {
            simulationManager = FindAnyObjectByType<SimulationManager>();
        }

        if (foodDecaySystem == null)
        {
            foodDecaySystem = FindAnyObjectByType<CivilizationSim.Society.FoodDecaySystem>();
        }

        if (crossroadsSystem == null)
        {
            crossroadsSystem = FindAnyObjectByType<CrossroadsSystem>();
        }

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUi();
    }

    private void Update()
    {
        refreshTimer -= Time.deltaTime;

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

        RefreshSummary();
        RefreshTribes();
        RefreshEvents();
    }

    private void RefreshSummary()
    {
        builder.Clear();

        // 신력·믿는 자·날짜·인구·창고 자원은 화면 맨 위 ResourceBarUI로 옮겼다(2026-10-20). 여기는 디버그 정보만.
        builder.Append("부족 수: ").Append(simulationManager.Tribes.Count).AppendLine();
        builder.Append("연맹 수: ").Append(simulationManager.Federations.Count);
        summaryText.text = builder.ToString();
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

    private void RefreshTribes()
    {
        builder.Clear();

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];

            // 타 부족(수치) — 모르면 안 보이고, 알아도 수치는 흐릿하다(정찰하지 않으면 정확히 모른다, 5장)
            if (tribe.IsNumeric)
            {
                if (tribe.Known && !tribe.Dissolved)
                {
                    int relation = 0;

                    for (int p = 0; p < simulationManager.Tribes.Count; p++)
                    {
                        if (simulationManager.Tribes[p].IsPlayerControlled)
                        {
                            relation = simulationManager.Tribes[p].GetRelationTo(tribe.Id);
                        }
                    }

                    builder.Append("· ").Append(tribe.Name).Append(" — 사람 ").Append(Mathf.Max(5, Mathf.RoundToInt(tribe.Population / 5f) * 5))
                        .Append("명쯤 | 관계 ").Append(relation).AppendLine();
                }

                continue;
            }

            builder.Append(tribe.Name)
                .Append(" | Sat ").Append(tribe.Satisfaction)
                .Append(" | Ctrl ").Append(tribe.Control)
                .Append(" | Mil ").Append(tribe.Militancy)
                .Append(" | Coh ").Append(tribe.Cohesion)
                .Append(" | Trad ").Append(tribe.Tradition)
                .Append(" | Tool ").Append(tribe.ToolTier);

            // 권위는 지도자 개인의 수치(2026-10-28)
            Human leader = GetLeader(tribe);
            builder.Append(" | 지도자 ").Append(leader != null ? leader.Name : "없음");

            if (leader != null)
            {
                builder.Append(" (권위 ").Append(leader.Authority.ToString("0.0")).Append(')');

                if (leader.HasBlessing)
                {
                    builder.Append(" | 가호 ").Append(BlessingKindText.DisplayName(leader.ActiveBlessing))
                        .Append(' ').Append(leader.BlessingDaysLeft).Append("일");
                }
            }

            if (foodDecaySystem != null)
            {
                int decay = foodDecaySystem.PredictWildFoodDecay(tribe) + foodDecaySystem.PredictGrainDecay(tribe);
                builder.Append(" | DecayNext -").Append(decay);
            }

            // 씨족과 불만(필수 24), 앓는 사람 수(필수 25)
            for (int c = 0; c < tribe.Clans.Count; c++)
            {
                Clan clan = tribe.Clans[c];
                int members = 0;

                for (int h = 0; h < simulationManager.Humans.Count; h++)
                {
                    if (simulationManager.Humans[h].IsAlive && simulationManager.Humans[h].ClanId == clan.Id)
                    {
                        members++;
                    }
                }

                builder.Append(c == 0 ? "\n  씨족: " : ", ").Append(clan.Name).Append(' ').Append(members)
                    .Append("명(불만 ").Append(clan.Discontent.ToString("0")).Append(')');
            }

            int sick = 0;

            for (int h = 0; h < simulationManager.Humans.Count; h++)
            {
                if (simulationManager.Humans[h].IsAlive && simulationManager.Humans[h].Sick && simulationManager.Humans[h].TribeId == tribe.Id)
                {
                    sick++;
                }
            }

            if (sick > 0)
            {
                builder.Append(" | 앓는 사람 ").Append(sick).Append(" (").Append(tribe.DiseasePolicy).Append(')');
            }

            if (tribe.PlannedBuilding.HasValue)
            {
                builder.Append(" | 짓기 위해 나무 모음: ").Append(BuildingTypeText.Name(tribe.PlannedBuilding.Value));
            }

            // 사회 체제 갈림길(M1 종료 지점) — 조건이 얼마나 찼는지
            if (tribe.SocialSystem != SocialSystem.None)
            {
                builder.Append("\n  체제: ").Append(SocialSystemText.Name(tribe.SocialSystem));
            }
            else if (crossroadsSystem != null)
            {
                builder.Append(crossroadsSystem.IsOpened(tribe) ? "\n  갈림길: 숙고 중" : "\n  갈림길:");

                if (!crossroadsSystem.IsOpened(tribe))
                {
                    crossroadsSystem.DescribeConditions(tribe, builder);
                }
            }

            builder.AppendLine();
        }

        tribeText.text = builder.ToString();
    }

    private void RefreshEvents()
    {
        builder.Clear();
        int total = simulationManager.Events.Count;
        int start = Mathf.Max(0, total - maxEventLines);

        for (int i = start; i < total; i++)
        {
            SimulationEvent simulationEvent = simulationManager.Events[i];
            builder.Append(simulationEvent.Day).Append("일차: ").Append(simulationEvent.Message).AppendLine();
        }

        eventLogText.text = builder.ToString();
    }

    private void BuildUi()
    {
        UITheme.ApplyPanelStyle(gameObject, UITheme.PanelFill);

        VerticalLayoutGroup layout = GetOrAddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 10, 10);
        layout.spacing = 8f;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = GetOrAddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreateHeader("현재 상황");
        summaryText = CreateTextBlock("Summary", 220f);
        CreateHeader("부족");
        tribeText = CreateTextBlock("Tribes", 460f);
        CreateHeader("최근 사건");
        eventLogText = CreateTextBlock("EventLog", 460f);
    }

    private void CreateHeader(string label)
    {
        GameObject go = new GameObject(label + "Header", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        Text text = go.AddComponent<Text>();
        text.text = label;
        text.font = uiFont;
        text.fontSize = 13;
        text.fontStyle = FontStyle.Bold;
        text.color = UITheme.TextAccent;
        text.alignment = TextAnchor.UpperLeft;

        LayoutElement layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 16f;
    }

    private Text CreateTextBlock(string name, float preferredWidth)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);

        Text text = go.AddComponent<Text>();
        text.font = uiFont;
        text.fontSize = 14;
        text.color = UITheme.TextSecondary;
        text.alignment = TextAnchor.UpperLeft;

        LayoutElement layoutElement = go.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = preferredWidth;

        return text;
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
}
