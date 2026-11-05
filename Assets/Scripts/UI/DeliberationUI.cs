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
    /// 선택지는 **누를 수 없다** — 플레이어는 꿈·가호·신탁으로 기울일 뿐이다(3번 원칙 3). 오른쪽 위 공통된 믿음 창 아래에 뜬다.
    ///
    /// 마음의 해상도(3번 원칙 4, 사용자 결정): 정확한 비율(%)·점수·권위 수치는 보여 주지 않는다.
    /// - 믿음을 나눈 어른이 DeliberationConfig.ClearViewBelieverShare 이상: 선택지마다 기울기를 네 단계 말로 보여 준다.
    /// - 그보다 적으면: 가장 기운 쪽만 "부족은 ○○ 쪽으로 기울고 있다"로 보이고 나머지는 이름만.
    /// 플레이어가 기울인 선택지에는 금빛 "◆ 신의 손길"을 붙인다.
    /// </summary>
    public class DeliberationUI : MonoBehaviour
    {
        public const float Width = 330f;

        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private GodManager godManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private HumanManager humanManager;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        [Tooltip("플레이어의 개입이 숙고를 기울이면 이 시간(초, 실제 시간) 동안 '방금:' 줄을 금빛으로 보여 준다.")]
        [SerializeField, Min(0.5f)] private float recentTiltSeconds = 6f;

        private readonly StringBuilder builder = new StringBuilder();
        private string recentTiltNote;
        private float recentTiltUntil = float.NegativeInfinity;
        private int recentTiltDeliberationId = -1;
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
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            BuildUi();
        }

        private void OnEnable()
        {
            if (deliberationSystem != null)
            {
                deliberationSystem.TiltApplied += HandleTiltApplied;
            }
        }

        private void OnDisable()
        {
            if (deliberationSystem != null)
            {
                deliberationSystem.TiltApplied -= HandleTiltApplied;
            }
        }

        private void HandleTiltApplied(Tribe tribe, Deliberation deliberation, DeliberationTiltInfo info)
        {
            if (!tribe.IsPlayerControlled)
            {
                return;
            }

            recentTiltNote = info.Flipped ? $"{info.Note} — 뜻이 돌아섰다" : info.Note;
            recentTiltUntil = Time.unscaledTime + recentTiltSeconds;
            recentTiltDeliberationId = deliberation.Id;
            refreshTimer = 0f; // 바로 다시 그린다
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
            DeliberationConfig config = deliberationSystem.Config;
            bool clearView = IsClearView(tribe, config);
            bool closeRace = IsCloseRace(deliberation, leading, total, config);

            builder.Clear();
            builder.Append(deliberation.Description).Append("\n\n");

            if (recentTiltDeliberationId == deliberation.Id && Time.unscaledTime < recentTiltUntil && !string.IsNullOrEmpty(recentTiltNote))
            {
                builder.Append(UITheme.Colored("방금: " + recentTiltNote, UITheme.TextAccent)).Append("\n\n");
            }

            if (clearView)
            {
                for (int i = 0; i < deliberation.Options.Count; i++)
                {
                    DeliberationOption option = deliberation.Options[i];
                    float share = Mathf.Max(0.01f, option.TotalScore) / total;
                    builder.Append(option == leading ? "▶ " : "   ").Append(option.Label).Append(" — ").Append(DescribeShare(share));
                    AppendDivineTouch(option);
                    builder.Append('\n');
                }

                if (closeRace)
                {
                    builder.Append("의견이 팽팽하다.\n");
                }
            }
            else
            {
                builder.Append(closeRace ? "아직 뜻이 모이지 않았다. " : "")
                    .Append("부족은 '").Append(leading != null ? leading.Label : "?").Append("' 쪽으로 기울고 있는 것 같다.\n");

                for (int i = 0; i < deliberation.Options.Count; i++)
                {
                    DeliberationOption option = deliberation.Options[i];
                    builder.Append("· ").Append(option.Label);
                    AppendDivineTouch(option);
                    builder.Append('\n');
                }

                builder.Append(UITheme.Small("사람들의 마음이 흐릿하게만 보인다 — 믿음을 나누는 사람이 늘면 더 잘 보인다.")).Append('\n');
            }

            Human leader = tribeManager != null ? tribeManager.GetLeader(tribe) : null;

            if (leading != natural && config != null)
            {
                // 지도자의 마음은 늘 깊이 보인다(3번 원칙 4) — 다만 수치 대신 말로.
                bool enough = leader != null && leader.Authority >= config.OverrideAuthorityCost;
                builder.Append("\n사람들의 원래 뜻과 다르다 — ")
                    .Append(leader == null ? "이끄는 사람이 없다"
                        : enough ? $"지도자 {leader.Name}에게 밀어붙일 권위가 있다"
                        : $"지도자 {leader.Name}의 권위로는 밀어붙이기 어렵다");
            }
            else
            {
                builder.Append("\n꿈·가호로 기울일 수 있다 (지도자의 것이 더 무겁다)");
            }

            bodyText.text = builder.ToString();
        }

        /// <summary>믿음을 나눈 어른이 기준 비율 이상이면 선택지마다 기울기가 보인다.</summary>
        private bool IsClearView(Tribe tribe, DeliberationConfig config)
        {
            if (humanManager == null || tribe == null)
            {
                return false;
            }

            int adults = 0;
            int believers = 0;

            for (int i = 0; i < humanManager.Humans.Count; i++)
            {
                Human human = humanManager.Humans[i];

                if (!human.IsAlive || human.TribeId != tribe.Id)
                {
                    continue;
                }

                adults++;

                if (human.IsBeliever)
                {
                    believers++;
                }
            }

            float threshold = config != null ? config.ClearViewBelieverShare : 0.5f;
            return adults > 0 && believers >= adults * threshold;
        }

        private static bool IsCloseRace(Deliberation deliberation, DeliberationOption leading, float total, DeliberationConfig config)
        {
            if (leading == null || deliberation.Options.Count < 2)
            {
                return false;
            }

            float top = Mathf.Max(0.01f, leading.TotalScore) / total;
            float second = 0f;

            for (int i = 0; i < deliberation.Options.Count; i++)
            {
                DeliberationOption option = deliberation.Options[i];

                if (option != leading)
                {
                    second = Mathf.Max(second, Mathf.Max(0.01f, option.TotalScore) / total);
                }
            }

            return top - second < (config != null ? config.CloseRaceShare : 0.08f);
        }

        /// <summary>기울기를 네 단계 말로 — 숫자는 보여 주지 않는다.</summary>
        private static string DescribeShare(float share)
        {
            if (share >= 0.6f) return "대부분이 이쪽으로 기울었다";
            if (share >= 0.4f) return "많은 이가 이쪽을 말한다";
            if (share >= 0.2f) return "몇몇이 이쪽을 말한다";
            return "거의 말하지 않는다";
        }

        private void AppendDivineTouch(DeliberationOption option)
        {
            if (option.Tilt > 0f)
            {
                // 신성한 정보라 금빛(UIControls 2.1). ✦는 OS 대체 글꼴에 없을 수 있어 이미 쓰는 ▶·✓와 같은 계열의 ◆를 쓴다.
                builder.Append("  ").Append(UITheme.Colored("◆ 신의 손길", UITheme.TextAccent));
            }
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
