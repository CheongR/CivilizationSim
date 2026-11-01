using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 숙고 창 — 플레이어 부족이 지금 무엇을 의논하고 어느 쪽으로 기울고 있는지 보여준다(GameConcept.md 4.4).
    /// 선택지는 **누를 수 없다** — 신은 꿈·가호·신탁으로 기울일 뿐이다(3번 원칙 3). 오른쪽 위 공통된 믿음 창 아래에 뜬다.
    ///
    /// ⚠ 임시: 각 선택지의 기울기를 정확한 비율로 보여준다. "마음의 해상도"(믿음을 깊이 공유하는 사람이 있을 때만 정확히)는
    /// 해상도 규칙이 정해지면 적용한다.
    /// </summary>
    public class DeliberationUI : MonoBehaviour
    {
        public const float Width = 330f;

        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private GodManager godManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private readonly StringBuilder builder = new StringBuilder();
        private GameObject panel;
        private Text titleText;
        private Text bodyText;
        private float refreshTimer;

        private void Awake()
        {
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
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
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;
            Deliberation deliberation = deliberationSystem != null ? deliberationSystem.GetActive(tribe) : null;
            panel.SetActive(deliberation != null);

            if (deliberation == null)
            {
                return;
            }

            int daysLeft = clock != null ? Mathf.Max(0, deliberation.EndDay - clock.CurrentDay) : 0;
            titleText.text = $"숙고 — {deliberation.Title} ({daysLeft}일 남음)";

            float total = 0f;

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                total += Mathf.Max(0.01f, deliberation.Options[i].TotalScore);
            }

            DeliberationOption leading = deliberation.GetLeading(naturalOnly: false);
            DeliberationOption natural = deliberation.GetLeading(naturalOnly: true);
            builder.Clear();
            builder.Append(deliberation.Description).Append("\n\n");

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                DeliberationOption option = deliberation.Options[i];
                int percent = Mathf.RoundToInt(Mathf.Max(0.01f, option.TotalScore) / total * 100f);
                builder.Append(option == leading ? "▶ " : "   ").Append(option.Label).Append("  ").Append(percent).Append('%');

                if (option.Tilt > 0f)
                {
                    builder.Append("  (신의 기울기 +").Append(option.Tilt.ToString("0.0")).Append(')');
                }

                builder.Append('\n');
            }

            Human leader = tribeManager != null ? tribeManager.GetLeader(tribe) : null;

            if (leading != natural && deliberationSystem.Config != null)
            {
                float cost = deliberationSystem.Config.OverrideAuthorityCost;
                builder.Append("\n사람들의 원래 뜻과 다르다 — ")
                    .Append(leader != null ? $"지도자 {leader.Name}의 권위 {leader.Authority:0.0}/{cost:0}" : "이끄는 사람이 없다");
            }
            else
            {
                builder.Append("\n꿈·가호로 기울일 수 있다 (지도자의 것이 더 무겁다)");
            }

            bodyText.text = builder.ToString();
        }

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(1f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            // 시련(120) + 공통된 믿음(190) 창 아래
            root.anchoredPosition = new Vector2(-16f, -346f - ResourceBarUI.Height);
            root.sizeDelta = new Vector2(Width, 210f);

            // 자기 자신을 끄면 Update가 멈추므로, 보이는 부분은 자식 패널에 둔다.
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            UITheme.ApplyPanelStyle(panel, UITheme.HudFill);

            titleText = UITheme.StyleText(CreateText(panelRect, "Title", new Vector2(0f, 84f), new Vector2(Width - 24f, 30f), UITheme.TitleSize, UITheme.TextAccent, TextAnchor.MiddleLeft), UITheme.TextRole.Title);
            bodyText = UITheme.StyleText(CreateText(panelRect, "Body", new Vector2(0f, -16f), new Vector2(Width - 24f, 166f), UITheme.BodySize, UITheme.TextPrimary, TextAnchor.UpperLeft), UITheme.TextRole.Body);
            panel.SetActive(false);
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = UITheme.Font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            UITheme.AddShadow(text);
            return text;
        }
    }
}
