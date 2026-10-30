using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 화면 맨 위 가로 띠 — 믿음(신이 빌려 쓰는 문명의 자원)·믿음 내용 수·믿음을 나눈 사람·날짜·인구와
    /// 플레이어 부족의 창고 자원을 한 줄로 보여준다. (2026-10-21: "신력 · 믿는 자" → "믿음 · 믿음 내용 · 믿음을 나눈 사람")
    /// (2026-10-20 사용자 요청: 자원 UI를 상단으로. 그 전에는 왼쪽 위 SimulationHud에 섞여 있었다.)
    ///
    /// 다른 UI처럼 빈 오브젝트 하나에 붙이면 스스로 위쪽 전체 너비로 늘어나고 텍스트를 코드로 만든다.
    /// 이 띠 아래에 오는 패널(SimulationHud, GodUI의 시련·알림)은 <see cref="Height"/>만큼 내려서 배치한다.
    ///
    /// ⚠ 임시: 창고 수치는 지금 정확한 값을 그대로 보여준다. v2 "마음의 해상도"(믿는 자를 통해서만 안다)를
    /// 정보 표시에 적용할 때 흐릿한 표현으로 바꿀 대상이다.
    /// </summary>
    public class ResourceBarUI : MonoBehaviour
    {
        public const float Height = 36f;

        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private GodManager godManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private TimeControl timeControl;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private readonly StringBuilder builder = new StringBuilder();
        private Text barText;
        private float refreshTimer;

        private void Awake()
        {
            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            if (godManager == null)
            {
                godManager = FindAnyObjectByType<GodManager>();
            }

            if (beliefSystem == null)
            {
                beliefSystem = FindAnyObjectByType<BeliefSystem>();
            }

            if (timeControl == null)
            {
                timeControl = FindAnyObjectByType<TimeControl>();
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

            builder.Clear();

            Tribe tribe = FindPlayerTribe();

            if (godManager != null)
            {
                AppendItem("믿음", $"{godManager.Belief} / {godManager.MaxBelief}");
            }

            DivinitySystem divinity = FindAnyObjectByType<DivinitySystem>();

            if (divinity != null)
            {
                AppendItem("신격", DivinityText.Rank(divinity.Rank));
            }

            AppendItem("믿음 내용", tribe != null ? tribe.BeliefContents.Count.ToString() : "0");
            AppendItem("믿음을 나눈 사람", CountBelievers().ToString());

            // 묶는 힘(6.3) — 인구에 비해 믿음이 모자라면 낮아진다. 낮으면 분열 압력.
            if (beliefSystem != null && tribe != null)
            {
                AppendItem("묶는 힘", $"{Mathf.RoundToInt(beliefSystem.GetBindingForce(tribe) * 100f)}%");
            }
            AppendItem("날", $"{simulationManager.CurrentDay}일차");

            // 시간 속도(1단계) — Space 멈춤, 1·2·3 속도
            if (timeControl != null)
            {
                AppendItem("시간", timeControl.IsPaused ? "멈춤 (Space)" : $"{timeControl.Speed:0}× (1·2·3)");
            }
            AppendItem("인구", simulationManager.TotalPopulation.ToString());

            if (tribe != null)
            {
                AppendItem("식량", tribe.StoredFood.ToString());
                AppendItem("곡물", tribe.StoredGrain.ToString());
                AppendItem("나무", tribe.StoredWood.ToString());
                AppendItem("돌", tribe.StoredStone.ToString());
                AppendItem("광석", tribe.StoredOre.ToString());
            }

            barText.text = builder.ToString();
        }

        private void AppendItem(string label, string value)
        {
            if (builder.Length > 0)
            {
                builder.Append("      ");
            }

            builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(UITheme.TextAccent)).Append('>')
                .Append(label).Append("</color> ").Append(value);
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

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(0f, Height);

            Image background = gameObject.GetComponent<Image>();

            if (background == null)
            {
                background = gameObject.AddComponent<Image>();
            }

            // 화면 가장자리에 붙는 띠라 둥근 패널 스프라이트 대신 단색으로 채운다.
            background.sprite = null;
            background.color = UITheme.PanelFillStrong;

            GameObject textObject = new GameObject("BarText", typeof(RectTransform));
            textObject.transform.SetParent(transform, false);
            RectTransform textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 0f);
            textRect.offsetMax = new Vector2(-16f, 0f);

            barText = textObject.AddComponent<Text>();
            barText.font = UITheme.Font;
            barText.fontSize = 15;
            barText.color = UITheme.TextPrimary;
            barText.alignment = TextAnchor.MiddleCenter;
            barText.supportRichText = true;
            barText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }
}
