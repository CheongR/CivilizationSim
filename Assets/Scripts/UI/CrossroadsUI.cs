using System.Collections.Generic;
using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 갈림길 결과 화면 — 플레이어 부족이 갈림길에서 체제를 정하면 뜬다(CLAUDE.md 5번 "사회 체제 갈림길"·"최종 종료 화면"의 축소판, 구현 계획 6단계 세부안을 앞당긴 것).
    /// 1) 정한 체제와 그 바탕 믿음  2) 연대기 요약(이벤트 로그의 큰 사건 — SimulationManager.Chronicle)
    /// 3) 그 문명이 믿은 것(지금 믿는 것 + 잊힌 것, 언제·왜 생겼는지)  4) [계속 지켜본다].
    /// 화면이 떠 있는 동안 시간을 멈춘다(끝을 읽는 화면이라). 결정 버튼은 없다 — 이미 부족이 정했다(원칙 3).
    /// ⚠ 임시: 연대기는 로그 문장을 그대로 늘어놓는다. 서술형으로 엮는 것은 "문명의 연대기"(구현 계획 6단계).
    /// </summary>
    public class CrossroadsUI : MonoBehaviour
    {
        [SerializeField] private CrossroadsSystem crossroadsSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private GodManager godManager;
        [SerializeField] private DivinitySystem divinitySystem;
        [Tooltip("연대기 칸에 보여 줄 최대 줄 수 — 넘치면 앞쪽 절반과 뒤쪽 절반만.")]
        [SerializeField, Min(4)] private int maxChronicleLines = 22;

        private readonly List<BeliefContent> forgotten = new List<BeliefContent>();
        private readonly List<int> forgottenDays = new List<int>();
        private GameObject panel;
        private Text titleText;
        private Text subtitleText;
        private Text chronicleText;
        private Text beliefText;
        private bool resumeClock;

        public bool IsShown => panel != null && panel.activeSelf;

        private void Awake()
        {
            crossroadsSystem = crossroadsSystem != null ? crossroadsSystem : FindAnyObjectByType<CrossroadsSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            divinitySystem = divinitySystem != null ? divinitySystem : FindAnyObjectByType<DivinitySystem>();
            BuildUi();
        }

        private void OnEnable()
        {
            if (crossroadsSystem != null) crossroadsSystem.SystemChosen += HandleSystemChosen;
            if (beliefSystem != null) beliefSystem.BeliefForgotten += HandleBeliefForgotten;
        }

        private void OnDisable()
        {
            if (crossroadsSystem != null) crossroadsSystem.SystemChosen -= HandleSystemChosen;
            if (beliefSystem != null) beliefSystem.BeliefForgotten -= HandleBeliefForgotten;
        }

        private void HandleBeliefForgotten(Tribe tribe, BeliefContent content)
        {
            if (tribe.IsPlayerControlled)
            {
                forgotten.Add(content);
                forgottenDays.Add(clock != null ? clock.CurrentDay : 0);
            }
        }

        private void HandleSystemChosen(Tribe tribe, SocialSystem system)
        {
            if (tribe.IsPlayerControlled)
            {
                Show(tribe, system);
            }
        }

        public void Show(Tribe tribe, SocialSystem system)
        {
            int day = clock != null ? clock.CurrentDay : 0;
            titleText.text = $"{KoreanText.EunNeun(tribe.Name)} {KoreanText.EuRo(SocialSystemText.Name(system))} 다스려지기로 했다";
            string rank = divinitySystem != null ? DivinityText.Rank(divinitySystem.Rank) : "";
            subtitleText.text = $"{day}일째 · 사람 {tribe.Population}명 · 믿음 {tribe.BeliefPool:0} · 당신은 {rank}\n"
                + "부족은 추장사회의 문턱에 섰다.";
            chronicleText.text = BuildChronicle(tribe);
            beliefText.text = BuildBeliefs(tribe);

            if (clock != null)
            {
                resumeClock = clock.IsRunning;
                clock.SetRunning(false);
            }

            // 날짜뿐 아니라 이동·작업도 멈춘다(TimeControl)
            FindAnyObjectByType<TimeControl>()?.AddHold("crossroads");

            // 사건이 일어난 자리(정착지)를 보여 준다(사용자 결정 — CLAUDE.md 6.1 "화면 정지").
            CivilizationSim.World.CameraController cameraController = FindAnyObjectByType<CivilizationSim.World.CameraController>();

            if (cameraController != null && CivilizationSim.Core.SimulationIds.IsAssigned(tribe.SettlementId))
            {
                cameraController.ClearFollowTarget();
                cameraController.FocusOn(new Vector2(tribe.SettlementPosition.x + 0.5f, tribe.SettlementPosition.y + 0.5f));
            }

            panel.SetActive(true);
        }

        private void Close()
        {
            panel.SetActive(false);

            if (clock != null && resumeClock)
            {
                clock.SetRunning(true);
            }

            FindAnyObjectByType<TimeControl>()?.RemoveHold("crossroads");
        }

        private string BuildChronicle(Tribe tribe)
        {
            var lines = new List<string>();
            IReadOnlyList<SimulationEvent> chronicle = simulationManager != null ? simulationManager.Chronicle : null;

            if (chronicle != null)
            {
                for (int i = 0; i < chronicle.Count; i++)
                {
                    SimulationEvent e = chronicle[i];

                    // 플레이어 부족의 일 + 부족이 없는 일(신격 등)만. 숙고 결정은 결과가 다른 줄로도 남아 겹치므로 갈림길 결정만 둔다.
                    bool ours = e.TribeId == tribe.Id || !SimulationIds.IsAssigned(e.TribeId);

                    if (ours && e.Type != SimulationEventType.DeliberationResolved && e.Type != SimulationEventType.BeliefForgotten)
                    {
                        lines.Add($"{e.Day}일 — {e.Message}");
                    }
                }
            }

            var builder = new StringBuilder("<b>연대기</b>\n");

            if (lines.Count <= maxChronicleLines)
            {
                for (int i = 0; i < lines.Count; i++) builder.Append(lines[i]).Append('\n');
            }
            else
            {
                int half = maxChronicleLines / 2;

                for (int i = 0; i < half; i++) builder.Append(lines[i]).Append('\n');

                builder.Append("…\n");

                for (int i = lines.Count - half; i < lines.Count; i++) builder.Append(lines[i]).Append('\n');
            }

            return builder.ToString();
        }

        private string BuildBeliefs(Tribe tribe)
        {
            var builder = new StringBuilder("<b>그 문명이 믿은 것</b>\n");
            var current = new List<BeliefContent>(tribe.BeliefContents);
            current.Sort((a, b) => a.BornDay.CompareTo(b.BornDay));

            for (int i = 0; i < current.Count; i++)
            {
                BeliefContent content = current[i];
                builder.Append("• \"").Append(content.Name).Append("\" (").Append(content.Strength.ToString("0")).Append(")\n")
                    .Append("   ").Append(content.BornDay).Append("일 — ").Append(content.BornReason);

                if (content.Scope == BeliefScope.Clan)
                {
                    Clan clan = tribe.GetClan(content.ClanId);
                    builder.Append(" [").Append(clan != null ? clan.Name : "한 씨족").Append("만]");
                }

                builder.Append('\n');
            }

            if (current.Count == 0)
            {
                builder.Append("(아무것도 남지 않았다)\n");
            }

            if (forgotten.Count > 0)
            {
                builder.Append("\n<b>잊힌 믿음</b>\n");

                for (int i = 0; i < forgotten.Count; i++)
                {
                    builder.Append("• \"").Append(forgotten[i].Name).Append("\" — ")
                        .Append(forgotten[i].BornDay).Append("일에 생겨 ").Append(forgottenDays[i]).Append("일에 잊힘\n");
                }
            }

            return builder.ToString();
        }

        private void BuildUi()
        {
            // 다른 모든 패널(자체 Canvas 포함)보다 위에 — EventModalUI와 같은 방식(2026-10-13)
            Canvas canvas = gameObject.GetComponent<Canvas>();

            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1100;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // 자기 자신을 끄면 이벤트 구독이 끊기므로, 보이는 부분은 자식 패널에 둔다.
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            RectTransform rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(1180f, 700f);
            UITheme.ApplyPanelStyle(panel, UITheme.ModalFill);

            titleText = CreateText(rect, "Title", new Vector2(0f, 312f), new Vector2(1120f, 40f), UITheme.HeadlineSize + 4, UITheme.TextPrimary, TextAnchor.MiddleCenter);
            subtitleText = CreateText(rect, "Subtitle", new Vector2(0f, 266f), new Vector2(1120f, 44f), 14, UITheme.TextSecondary, TextAnchor.MiddleCenter);
            chronicleText = CreateText(rect, "Chronicle", new Vector2(-290f, -20f), new Vector2(560f, 520f), 13, UITheme.TextPrimary, TextAnchor.UpperLeft);
            beliefText = CreateText(rect, "Beliefs", new Vector2(290f, -20f), new Vector2(540f, 520f), 13, UITheme.TextPrimary, TextAnchor.UpperLeft);

            GameObject buttonGo = new GameObject("ContinueButton", typeof(RectTransform));
            buttonGo.transform.SetParent(rect, false);
            RectTransform buttonRect = (RectTransform)buttonGo.transform;
            buttonRect.anchoredPosition = new Vector2(0f, -316f);
            buttonRect.sizeDelta = new Vector2(220f, 40f);
            Image image = buttonGo.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            Button button = buttonGo.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Close);
            CreateText(buttonRect, "Label", Vector2.zero, buttonRect.sizeDelta, 15, UITheme.ButtonText, TextAnchor.MiddleCenter).text = "계속 지켜본다";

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
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            UITheme.AddShadow(text);
            return text;
        }
    }
}
