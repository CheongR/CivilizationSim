using System.Collections.Generic;
using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>기록창의 분류 — 칩 색과 걸러 보기에 쓴다.</summary>
    public enum FeedCategory
    {
        God,     // 신의 손길: 빙의·꿈·가호·신탁과 그 결과, 시련·신격
        Belief,  // 믿음: 생김·확인·잊힘·배신, 알아차림, 예언의 실현
        People,  // 사람: 출생·병·죽음·지도자·인물·사냥
        Village, // 마을: 건설·도구·정착
        Council, // 의논: 숙고·갈림길
        Outside, // 바깥: 타 부족·정복·흡수·분열
    }

    /// <summary>기록창에 얼마나 드러내는가. 접힌 기록창에는 Normal 이상만, 펼친 기록창에는 Minor까지.</summary>
    public enum FeedImportance
    {
        Hidden,
        Minor,
        Normal,
        Major,
    }

    /// <summary>
    /// 플레이어가 보는 기록창 (2026-10-28 사용자 요청 "어떤 행동을 했을 때 이게 적용됐다, 뭐가 건설됐다라고 뜨는 이벤트창").
    /// 구조화 이벤트 로그(SimulationManager.EventRecorded)를 받아 오른쪽 아래에 새것부터 보여 준다.
    /// - 접힌 상태: 최근 사건 몇 줄(사소한 것 제외). 새 줄은 잠깐 분류 색으로 빛난다.
    /// - 펼친 상태(F4 또는 [펼치기]): 지난 기록 전부 + 분류별 걸러 보기. UIControls.md의 "F4 연대기" 자리.
    /// - 줄을 누르면 카메라가 그 일이 일어난 곳(사람·건물·정착지)으로 간다 — 카메라 조작일 뿐 사람에게 명령하는 경로가 아니다.
    /// 플레이어의 개입은 쓴 믿음까지 함께 적힌다("믿음 −8") — 개입이 들어갔다는 확인.
    /// 보이는 범위: 플레이어 부족의 일 + 플레이어 자신의 일 + 알고 있는 타 부족과의 일(원칙 4 — 모르는 부족의 일은 없다).
    /// ⚠ 임시: 마음의 해상도(믿음이 얕은 사람의 일은 흐릿하게)는 아직 적용하지 않는다.
    /// </summary>
    public class EventFeedUI : MonoBehaviour
    {
        public const float Width = 420f;
        private const float HeaderHeight = 36f;
        private const float FilterHeight = 28f;

        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private GodManager godManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private CameraController cameraController;

        [Header("모양")]
        [SerializeField, Min(20)] private int maxRows = 150;
        [SerializeField, Min(80f)] private float compactHeight = 176f;
        [SerializeField, Min(120f)] private float expandedHeight = 440f;
        [Tooltip("새 줄이 분류 색으로 빛나는 시간(초, 일시정지 중에도 흐른다).")]
        [SerializeField, Min(0.1f)] private float highlightSeconds = 2.5f;
        [SerializeField] private KeyCode toggleKey = KeyCode.F4;

        private class Row
        {
            public SimulationEvent Event;
            public FeedCategory Category;
            public FeedImportance Importance;
            public GameObject Root;
            public Image Background;
            public float CreatedAt;
        }

        private readonly List<Row> rows = new List<Row>(); // 0 = 가장 새것
        private readonly List<KeyValuePair<FeedCategory?, Image>> filterButtons = new List<KeyValuePair<FeedCategory?, Image>>();
        private RectTransform root;
        private RectTransform filterBar;
        private RectTransform scrollArea;
        private RectTransform content;
        private ScrollRect scrollRect;
        private Text toggleLabel;
        private bool expanded;
        private FeedCategory? filter;
        private bool subscribed;

        private void Awake()
        {
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            movementSystem = movementSystem != null ? movementSystem : FindAnyObjectByType<HumanMovementSystem>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            cameraController = cameraController != null ? cameraController : FindAnyObjectByType<CameraController>();
            BuildUi();
            ApplyMode();
        }

        private void OnEnable()
        {
            if (simulationManager != null && !subscribed)
            {
                simulationManager.EventRecorded += HandleEventRecorded;
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (simulationManager != null && subscribed)
            {
                simulationManager.EventRecorded -= HandleEventRecorded;
                subscribed = false;
            }
        }

        private void Start()
        {
            // 이 창이 늦게 켜졌다면 이미 쌓인 기록부터 채운다
            if (rows.Count == 0 && simulationManager != null)
            {
                IReadOnlyList<SimulationEvent> events = simulationManager.Events;

                for (int i = 0; i < events.Count; i++)
                {
                    Add(events[i], highlight: false);
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                ToggleExpanded();
            }

            float now = Time.unscaledTime;

            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                float age = now - row.CreatedAt;

                if (age > highlightSeconds)
                {
                    if (row.Background.color.a > 0f)
                    {
                        row.Background.color = Color.clear;
                    }

                    continue;
                }

                Color color = CategoryColor(row.Category);
                color.a = Mathf.Lerp(0.38f, 0f, age / highlightSeconds);
                row.Background.color = color;
            }
        }

        // ---------- 기록 받기 ----------

        private void HandleEventRecorded(SimulationEvent simulationEvent)
        {
            Add(simulationEvent, highlight: true);
        }

        private void Add(SimulationEvent simulationEvent, bool highlight)
        {
            FeedCategory category = GetCategory(simulationEvent.Type);
            FeedImportance importance = GetImportance(simulationEvent);

            if (importance == FeedImportance.Hidden || !IsRelevant(simulationEvent, category))
            {
                return;
            }

            Row row = CreateRow(simulationEvent, category, importance);
            row.CreatedAt = highlight ? Time.unscaledTime : -999f;
            rows.Insert(0, row);
            row.Root.SetActive(PassesFilter(row));

            while (rows.Count > maxRows)
            {
                Destroy(rows[rows.Count - 1].Root);
                rows.RemoveAt(rows.Count - 1);
            }
        }

        /// <summary>
        /// 플레이어가 알 수 있는 일인가 — 플레이어 부족의 일, 부족이 없는 일(플레이어 자신의 개입·시련·신격), 알고 있는 타 부족과의 일.
        /// </summary>
        private bool IsRelevant(SimulationEvent simulationEvent, FeedCategory category)
        {
            if (!SimulationIds.IsAssigned(simulationEvent.TribeId))
            {
                return true;
            }

            Tribe player = godManager != null ? godManager.PlayerTribe : null;

            if (player == null || simulationEvent.TribeId == player.Id)
            {
                return true;
            }

            Tribe other = tribeManager != null ? tribeManager.GetTribe(simulationEvent.TribeId) : null;
            return other != null && other.Known && category == FeedCategory.Outside;
        }

        private bool PassesFilter(Row row)
        {
            if (!expanded)
            {
                return row.Importance >= FeedImportance.Normal;
            }

            return !filter.HasValue || row.Category == filter.Value;
        }

        // ---------- 분류 ----------

        public static FeedCategory GetCategory(SimulationEventType type)
        {
            switch (type)
            {
                case SimulationEventType.Possession:
                case SimulationEventType.TribeChosen:
                case SimulationEventType.Dream:
                case SimulationEventType.DreamSent:
                case SimulationEventType.Blessing:
                case SimulationEventType.BlessingSucceeded:
                case SimulationEventType.BlessingFailed:
                case SimulationEventType.Oracle:
                case SimulationEventType.TrialStarted:
                case SimulationEventType.TrialSucceeded:
                case SimulationEventType.TrialFailed:
                case SimulationEventType.RankUp:
                case SimulationEventType.PowerChosen:
                    return FeedCategory.God;

                case SimulationEventType.BeliefBorn:
                case SimulationEventType.BeliefConfirmed:
                case SimulationEventType.BeliefForgotten:
                case SimulationEventType.BeliefBetrayed:
                case SimulationEventType.StrangeExperience:
                case SimulationEventType.Noticed:
                case SimulationEventType.ProphecyFulfilled:
                case SimulationEventType.CrisisOvercome:
                    return FeedCategory.Belief;

                case SimulationEventType.Hunt:
                case SimulationEventType.Deed:
                case SimulationEventType.LeaderChosen:
                case SimulationEventType.LeaderReplaced:
                case SimulationEventType.LeaderDied:
                case SimulationEventType.LeaderChallenged:
                case SimulationEventType.Starved:
                case SimulationEventType.TribeWipedOut:
                case SimulationEventType.CrisisWarned:
                case SimulationEventType.CrisisAverted:
                case SimulationEventType.CrisisStruck:
                case SimulationEventType.InterpreterBorn:
                case SimulationEventType.Birth:
                case SimulationEventType.ClanFormed:
                case SimulationEventType.FellSick:
                case SimulationEventType.DiedOfSickness:
                case SimulationEventType.FigureRecognized:
                    return FeedCategory.People;

                case SimulationEventType.DeliberationStarted:
                case SimulationEventType.DeliberationResolved:
                case SimulationEventType.DeliberationTilted:
                case SimulationEventType.CrossroadsOpened:
                case SimulationEventType.SocialSystemChosen:
                    return FeedCategory.Council;

                case SimulationEventType.RivalDiscovered:
                case SimulationEventType.Conciliation:
                case SimulationEventType.Conquest:
                case SimulationEventType.Absorption:
                case SimulationEventType.TribeSplit:
                    return FeedCategory.Outside;

                default:
                    return FeedCategory.Village;
            }
        }

        public static FeedImportance GetImportance(SimulationEvent simulationEvent)
        {
            switch (simulationEvent.Type)
            {
                case SimulationEventType.Generic:
                case SimulationEventType.Deed: // 사냥 기록과 겹친다
                    return FeedImportance.Hidden;

                case SimulationEventType.BeliefConfirmed:
                case SimulationEventType.FellSick:
                case SimulationEventType.BuildingPlanned:
                    return FeedImportance.Minor;

                case SimulationEventType.Hunt:
                    // 플레이어가 이끈 사냥은 개입의 결과라 드러내고, 사람들 스스로 한 사냥은 접힌 기록창에서 뺀다
                    return simulationEvent.Intervention != DivineInterventionType.None ? FeedImportance.Normal : FeedImportance.Minor;

                case SimulationEventType.BeliefBorn:
                case SimulationEventType.BeliefForgotten:
                case SimulationEventType.BeliefBetrayed:
                case SimulationEventType.Noticed:
                case SimulationEventType.RankUp:
                case SimulationEventType.TrialSucceeded:
                case SimulationEventType.TrialFailed:
                case SimulationEventType.LeaderChosen:
                case SimulationEventType.LeaderReplaced:
                case SimulationEventType.LeaderDied:
                case SimulationEventType.LeaderChallenged:
                case SimulationEventType.Starved:
                case SimulationEventType.TribeWipedOut:
                case SimulationEventType.CrisisWarned:
                case SimulationEventType.CrisisAverted:
                case SimulationEventType.CrisisStruck:
                case SimulationEventType.FigureRecognized:
                case SimulationEventType.InterpreterBorn:
                case SimulationEventType.BlessingSucceeded:
                case SimulationEventType.BlessingFailed:
                case SimulationEventType.ProphecyFulfilled:
                case SimulationEventType.CrisisOvercome:
                case SimulationEventType.RivalDiscovered:
                case SimulationEventType.Conquest:
                case SimulationEventType.Absorption:
                case SimulationEventType.TribeSplit:
                case SimulationEventType.CrossroadsOpened:
                case SimulationEventType.SocialSystemChosen:
                    return FeedImportance.Major;

                default:
                    return FeedImportance.Normal;
            }
        }

        public static string CategoryLabel(FeedCategory category)
        {
            switch (category)
            {
                case FeedCategory.God: return "당신";
                case FeedCategory.Belief: return "믿음";
                case FeedCategory.People: return "사람";
                case FeedCategory.Village: return "마을";
                case FeedCategory.Council: return "의논";
                default: return "바깥";
            }
        }

        public static Color CategoryColor(FeedCategory category)
        {
            switch (category)
            {
                case FeedCategory.God: return new Color(0.95f, 0.80f, 0.42f);     // 금빛
                case FeedCategory.Belief: return new Color(0.80f, 0.64f, 0.95f);  // 보랏빛
                case FeedCategory.People: return new Color(0.56f, 0.79f, 0.92f);  // 하늘빛
                case FeedCategory.Village: return new Color(0.85f, 0.62f, 0.38f); // 흙빛
                case FeedCategory.Council: return new Color(0.62f, 0.84f, 0.55f); // 풀빛
                default: return new Color(0.90f, 0.47f, 0.40f);                   // 붉은빛
            }
        }

        private static string StatLabel(string stat)
        {
            switch (stat)
            {
                case "Belief": return "믿음";
                case "BeliefStrength": return "믿음의 강도";
                case "Population": return "인구";
                case "Food": return "식량";
                case "Wood": return "나무";
                case "Trust": return "신뢰";
                case "Authority": return "권위";
                case "Fame": return "명성";
                default: return stat;
            }
        }

        // ---------- 줄 만들기 ----------

        private Row CreateRow(SimulationEvent simulationEvent, FeedCategory category, FeedImportance importance)
        {
            var row = new Row { Event = simulationEvent, Category = category, Importance = importance };

            GameObject go = new GameObject("Entry", typeof(RectTransform));
            go.transform.SetParent(content, false);
            go.transform.SetAsFirstSibling(); // 새것이 위
            row.Root = go;
            row.Background = go.AddComponent<Image>();
            row.Background.color = Color.clear; // 투명해도 클릭은 받는다

            HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 3, 3);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // 분류 칩
            GameObject chip = new GameObject("Chip", typeof(RectTransform));
            chip.transform.SetParent(go.transform, false);
            Image chipImage = chip.AddComponent<Image>();
            chipImage.sprite = UITheme.ChipSprite;
            chipImage.type = Image.Type.Sliced;
            chipImage.color = CategoryColor(category);
            chipImage.raycastTarget = false;
            LayoutElement chipLayout = chip.AddComponent<LayoutElement>();
            chipLayout.minWidth = chipLayout.preferredWidth = 38f;
            chipLayout.minHeight = chipLayout.preferredHeight = 20f;
            Text chipText = CreateText((RectTransform)chip.transform, "Label", UITheme.CaptionSize, new Color(0.08f, 0.08f, 0.09f), TextAnchor.MiddleCenter);
            Stretch((RectTransform)chipText.transform);
            chipText.text = CategoryLabel(category);

            // 문장
            Text message = UITheme.StyleText(CreateText((RectTransform)go.transform, "Message", UITheme.BodySize, UITheme.TextPrimary, TextAnchor.UpperLeft), UITheme.TextRole.Body);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            message.verticalOverflow = VerticalWrapMode.Overflow;
            message.text = FormatMessage(simulationEvent, importance);
            LayoutElement messageLayout = message.gameObject.AddComponent<LayoutElement>();
            messageLayout.flexibleWidth = 1f;
            messageLayout.minWidth = 120f;

            Button button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = row.Background;
            button.onClick.AddListener(() => Focus(row));
            return row;
        }

        private static string FormatMessage(SimulationEvent simulationEvent, FeedImportance importance)
        {
            var builder = new StringBuilder();
            builder.Append(UITheme.Small(simulationEvent.Day + "일")).Append("  "); // 날짜는 보조 정보(UIControls 2.1)

            string body = simulationEvent.Message ?? string.Empty;

            switch (importance)
            {
                case FeedImportance.Major:
                    builder.Append("<b>").Append(body).Append("</b>");
                    break;
                case FeedImportance.Minor:
                    builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(UITheme.TextSecondary)).Append('>').Append(body).Append("</color>");
                    break;
                default:
                    builder.Append(body);
                    break;
            }

            bool first = true;

            for (int i = 0; i < simulationEvent.Changes.Length; i++)
            {
                SimulationEventChange change = simulationEvent.Changes[i];

                if (Mathf.Approximately(change.Delta, 0f))
                {
                    continue;
                }

                string label = StatLabel(change.StatName);
                string amount = Mathf.Abs(change.Delta).ToString("0.#");

                // 문장에 이미 "식량 +25." / "믿음 -10." 처럼 같은 수치가 적힌 기록은 두 번 쓰지 않는다
                if (change.Delta > 0f ? body.Contains($"{label} +{amount}")
                    : body.Contains($"{label} -{amount}") || body.Contains($"{label} −{amount}"))
                {
                    continue;
                }

                // 증가·감소 색은 UITheme(UIStyleConfig) — 부호(+/−)를 같이 써서 색만으로 구분하지 않는다
                string color = ColorUtility.ToHtmlStringRGB(change.Delta > 0f ? UITheme.TextGain : UITheme.TextLoss);
                builder.Append(first ? "  " : " · ")
                    .Append("<color=#").Append(color).Append('>')
                    .Append(label).Append(' ')
                    .Append(change.Delta > 0f ? "+" : "−").Append(amount)
                    .Append("</color>");
                first = false;
            }

            return builder.ToString();
        }

        // ---------- 그 자리로 ----------

        private void Focus(Row row)
        {
            if (cameraController != null && TryGetFocus(row.Event, out Vector2 world))
            {
                cameraController.FocusOn(world);
            }
        }

        /// <summary>
        /// 사건이 일어난 곳. 지금 보이는 사람·짐승은 그 자리, 아니면 정착지 — 안개 속 사람의 위치를 알려 주지 않는다(원칙 4).
        /// </summary>
        private bool TryGetFocus(SimulationEvent simulationEvent, out Vector2 world)
        {
            if (simulationEvent.HasPosition)
            {
                world = new Vector2(simulationEvent.Position.x + 0.5f, simulationEvent.Position.y + 0.5f);
                return true;
            }

            int humanId = SimulationIds.IsAssigned(simulationEvent.HumanId) ? simulationEvent.HumanId
                : simulationEvent.Intervention == DivineInterventionType.Dream || simulationEvent.Intervention == DivineInterventionType.Blessing
                    ? simulationEvent.InterventionTargetId : SimulationIds.None;
            Human human = SimulationIds.IsAssigned(humanId) && humanManager != null ? humanManager.GetHuman(humanId) : null;

            if (human != null && human.IsAlive && (fogOfWar == null || fogOfWar.IsVisible(human.Position)))
            {
                world = movementSystem != null && movementSystem.TryGetPrecisePosition(human.Id, out Vector2 precise)
                    ? precise + new Vector2(0.5f, 0.5f)
                    : new Vector2(human.Position.x + 0.5f, human.Position.y + 0.5f);
                return true;
            }

            if (simulationEvent.Intervention == DivineInterventionType.Possession && animalManager != null)
            {
                Animal animal = animalManager.GetAnimal(simulationEvent.InterventionTargetId);

                if (animal != null && animal.IsAlive && (fogOfWar == null || fogOfWar.IsVisible(animal.Tile)))
                {
                    world = animal.Position + new Vector2(0.5f, 0.5f);
                    return true;
                }
            }

            Tribe tribe = SimulationIds.IsAssigned(simulationEvent.TribeId) && tribeManager != null ? tribeManager.GetTribe(simulationEvent.TribeId) : null;
            tribe = tribe ?? (godManager != null ? godManager.PlayerTribe : null);

            if (tribe != null && (tribe.IsPlayerControlled || tribe.Known))
            {
                world = new Vector2(tribe.SettlementPosition.x + 0.5f, tribe.SettlementPosition.y + 0.5f);
                return true;
            }

            world = Vector2.zero;
            return false;
        }

        // ---------- 접기 · 펼치기 · 걸러 보기 ----------

        public void ToggleExpanded()
        {
            expanded = !expanded;

            if (!expanded)
            {
                filter = null;
            }

            ApplyMode();
        }

        private void SetFilter(FeedCategory? category)
        {
            filter = category;
            ApplyMode();
        }

        private void ApplyMode()
        {
            root.sizeDelta = new Vector2(Width, expanded ? expandedHeight : compactHeight);
            filterBar.gameObject.SetActive(expanded);
            scrollArea.offsetMax = new Vector2(-8f, -(HeaderHeight + (expanded ? FilterHeight : 0f)));
            toggleLabel.text = UITheme.FoldLabel(expanded, false); // 위로 펼쳐지는 패널

            for (int i = 0; i < filterButtons.Count; i++)
            {
                bool selected = filterButtons[i].Key == filter;
                UITheme.ApplyButtonStyle(filterButtons[i].Value, selected ? UITheme.ButtonSelected : UITheme.ButtonNormal);
            }

            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Root.SetActive(PassesFilter(rows[i]));
            }

            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        // ---------- UI 만들기 ----------

        private void BuildUi()
        {
            // 오른쪽 아래 — 개입 바(가운데 아래)·미니맵(왼쪽 아래)과 겹치지 않는 자리
            root = (RectTransform)transform;
            root.anchorMin = new Vector2(1f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(1f, 0f);
            root.anchoredPosition = new Vector2(-16f, 16f);
            root.sizeDelta = new Vector2(Width, compactHeight);
            UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

            // 머리: 제목 + 안내 + 펼치기
            Text title = UITheme.StyleText(CreateText(root, "Title", UITheme.TitleSize, UITheme.TextAccent, TextAnchor.MiddleLeft), UITheme.TextRole.Title);
            Place((RectTransform)title.transform, new Vector2(0f, 1f), new Vector2(UITheme.PanelPadding, -HeaderHeight), new Vector2(96f, HeaderHeight));
            title.text = "사건 기록"; // 사건 정보 묶음(오른쪽 열)의 아래 칸 (2026-11-02)
            Text hint = UITheme.StyleText(CreateText(root, "Hint", UITheme.CaptionSize, UITheme.TextSecondary, TextAnchor.MiddleLeft), UITheme.TextRole.Caption);
            Place((RectTransform)hint.transform, new Vector2(0f, 1f), new Vector2(UITheme.PanelPadding + 96f, -HeaderHeight), new Vector2(190f, HeaderHeight));
            hint.text = "F4 · 줄을 누르면 그곳으로";

            GameObject toggle = new GameObject("Toggle", typeof(RectTransform));
            toggle.transform.SetParent(root, false);
            Place((RectTransform)toggle.transform, new Vector2(1f, 1f), new Vector2(-92f, -HeaderHeight + 4f), new Vector2(84f, HeaderHeight - 8f));
            Image toggleImage = toggle.AddComponent<Image>();
            UITheme.ApplyButtonStyle(toggleImage, UITheme.ButtonNormal);
            Button toggleButton = toggle.AddComponent<Button>();
            toggleButton.targetGraphic = toggleImage;
            toggleButton.onClick.AddListener(ToggleExpanded);
            toggleLabel = CreateText((RectTransform)toggle.transform, "Label", UITheme.CaptionSize, UITheme.ButtonText, TextAnchor.MiddleCenter);
            Stretch((RectTransform)toggleLabel.transform);

            // 걸러 보기 (펼쳤을 때만)
            filterBar = new GameObject("Filters", typeof(RectTransform)).GetComponent<RectTransform>();
            filterBar.SetParent(root, false);
            Place(filterBar, new Vector2(0f, 1f), new Vector2(8f, -HeaderHeight - FilterHeight), new Vector2(Width - 16f, FilterHeight));
            FeedCategory?[] filters = { null, FeedCategory.God, FeedCategory.Belief, FeedCategory.People, FeedCategory.Village, FeedCategory.Council, FeedCategory.Outside };
            float buttonWidth = (Width - 16f - (filters.Length - 1) * 4f) / filters.Length;

            for (int i = 0; i < filters.Length; i++)
            {
                FeedCategory? category = filters[i];
                GameObject button = new GameObject($"Filter_{(category.HasValue ? category.Value.ToString() : "All")}", typeof(RectTransform));
                button.transform.SetParent(filterBar, false);
                Place((RectTransform)button.transform, new Vector2(0f, 1f), new Vector2(i * (buttonWidth + 4f), -FilterHeight + 4f), new Vector2(buttonWidth, FilterHeight - 6f));
                Image image = button.AddComponent<Image>();
                UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
                Button uiButton = button.AddComponent<Button>();
                uiButton.targetGraphic = image;
                uiButton.onClick.AddListener(() => SetFilter(category));
                Text label = CreateText((RectTransform)button.transform, "Label", 12, category.HasValue ? CategoryColor(category.Value) : UITheme.ButtonText, TextAnchor.MiddleCenter);
                Stretch((RectTransform)label.transform);
                label.text = category.HasValue ? CategoryLabel(category.Value) : "전체";
                filterButtons.Add(new KeyValuePair<FeedCategory?, Image>(category, image));
            }

            // 목록 (스크롤)
            scrollArea = new GameObject("Scroll", typeof(RectTransform)).GetComponent<RectTransform>();
            scrollArea.SetParent(root, false);
            scrollArea.anchorMin = Vector2.zero;
            scrollArea.anchorMax = Vector2.one;
            scrollArea.offsetMin = new Vector2(8f, 8f);
            scrollArea.offsetMax = new Vector2(-8f, -HeaderHeight);
            scrollRect = scrollArea.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 24f;

            RectTransform viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(scrollArea, false);
            Stretch(viewport);
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0.001f); // 빈 곳에서도 휠·끌기를 받게
            viewport.gameObject.AddComponent<RectMask2D>();

            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup list = content.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 2f;
            list.childAlignment = TextAnchor.UpperLeft;
            list.childControlWidth = true;
            list.childControlHeight = true;
            list.childForceExpandWidth = true;
            list.childForceExpandHeight = false;
            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text CreateText(RectTransform parent, string name, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UITheme.Font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = true;
            text.raycastTarget = false;
            return text;
        }
    }
}
