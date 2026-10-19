using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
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
    [SerializeField] private GodManager godManager;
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

        if (godManager == null)
        {
            godManager = FindAnyObjectByType<GodManager>();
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

        // v2: 신의 자원(신력)과 믿는 자 수가 플레이어에게 가장 중요한 정보라 맨 위에 둔다.
        if (godManager != null)
        {
            builder.Append("신력: ").Append(godManager.DivinePower).Append(" / ").Append(godManager.MaxDivinePower).AppendLine();
        }

        builder.Append("믿는 자: ").Append(CountBelievers()).AppendLine();
        builder.Append("일수: ").Append(simulationManager.CurrentDay).AppendLine();
        builder.Append("인구: ").Append(simulationManager.TotalPopulation).AppendLine();
        builder.Append("부족 수: ").Append(simulationManager.Tribes.Count).AppendLine();
        builder.Append("연맹 수: ").Append(simulationManager.Federations.Count);
        summaryText.text = builder.ToString();
    }

    private int CountBelievers()
    {
        int count = 0;

        for (int i = 0; i < simulationManager.Humans.Count; i++)
        {
            if (simulationManager.Humans[i].IsAlive && simulationManager.Humans[i].IsBeliever)
            {
                count++;
            }
        }

        return count;
    }

    private void RefreshTribes()
    {
        builder.Clear();

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];
            builder.Append(tribe.Name)
                .Append(" | Pop ").Append(tribe.Population)
                .Append(" | Food ").Append(tribe.StoredFood)
                .Append(" | Grain ").Append(tribe.StoredGrain)
                .Append(" | Wood ").Append(tribe.StoredWood)
                .Append(" | Sat ").Append(tribe.Satisfaction)
                .Append(" | Ctrl ").Append(tribe.Control)
                .Append(" | Mil ").Append(tribe.Militancy)
                .Append(" | Coh ").Append(tribe.Cohesion)
                .Append(" | Trad ").Append(tribe.Tradition)
                .Append(" | Auth ").Append(tribe.Authority)
                .Append(" | Tool ").Append(tribe.ToolTier);

            if (foodDecaySystem != null)
            {
                int decay = foodDecaySystem.PredictWildFoodDecay(tribe) + foodDecaySystem.PredictGrainDecay(tribe);
                builder.Append(" | DecayNext -").Append(decay);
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
