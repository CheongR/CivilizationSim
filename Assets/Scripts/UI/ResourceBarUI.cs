using System.Text;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 화면 맨 위 가로 띠 — 성격별로 묶은 세 칸: [부족 현황] 부족 이름·인구·정착지·묶는 힘 / [경제 현황] 창고 자원·내일 썩음 / [시간] 날짜 + 속도 버튼.
    /// (2026-10-20 사용자 요청: 자원 UI를 상단으로. 2026-11-02: 묶음별 칸, 믿음 계열은 개입 바(GodUI)로.)
    /// 2026-11-02 "메인 화면 가독성 개선" 7단계:
    /// - 띠 높이 = UIStyleConfig.topBarHeight(54), 아래 1px 선, 묶음 사이 1px 세로 구분선
    /// - 라벨은 라벨색(14), 값은 강조색(18 굵게)
    /// - 경제 자원 중 0이고 한 번도 얻은 적 없는 자원은 숨긴다(한 번 나타나면 0이 돼도 계속 표시)
    /// - 시간: "n일차" + [정지][1×][2×][3×] 버튼 — 지금 속도 칸을 밝은 배경으로(TimeControl과 같은 동작: Space, 1·2·3 키도 그대로)
    ///
    /// 빈 오브젝트 하나에 붙이면 스스로 위쪽 전체 너비로 늘어나고 내용을 코드로 만든다.
    /// 이 띠 아래에 오는 패널(SimulationHud, GodUI의 사건 정보·알림, CrisisClockUI, DeliberationUI)은 <see cref="Height"/>만큼 내려서 배치한다.
    ///
    /// ⚠ 임시: 창고 수치는 지금 정확한 값을 그대로 보여준다. v2 "마음의 해상도"(믿는 자를 통해서만 안다)를
    /// 정보 표시에 적용할 때 흐릿한 표현으로 바꿀 대상이다.
    /// </summary>
    public class ResourceBarUI : MonoBehaviour
    {
        /// <summary>위 띠 높이 — UIStyleConfig.topBarHeight(2026-11-02, 예전 상수 36). 띠 아래 패널들이 이만큼 내려간다.</summary>
        public static float Height => UITheme.Style.topBarHeight;

        private static readonly string[] SpeedLabels = { "정지", "1×", "2×", "3×" };

        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private FoodDecaySystem foodDecaySystem;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private SimulationClock simulationClock;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        // 자원별 하루 증감(UIControls 2.2 "자원별 증감 보조 표시") — 날이 바뀔 때마다 지난 하루 동안 바뀐 양을 잰다.
        // 순서: 열매, 고기, 곡물, 나무, 돌, 광석
        private const int ResourceCount = 6;
        private static readonly string[] ResourceNames = { "열매", "고기", "곡물", "나무", "돌", "광석" };
        private readonly int[] dayStartAmounts = new int[ResourceCount];
        private readonly int[] lastDayDeltas = new int[ResourceCount];
        private readonly bool[] everSeen = new bool[ResourceCount];
        private bool hasDayStart;

        private readonly StringBuilder builder = new StringBuilder();
        private Text tribeText;
        private Text economyText;
        private Text dayText;
        private readonly Image[] speedButtons = new Image[SpeedLabels.Length];
        private readonly Text[] speedLabels = new Text[SpeedLabels.Length];
        private float refreshTimer;

        private void Awake()
        {
            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            if (beliefSystem == null)
            {
                beliefSystem = FindAnyObjectByType<BeliefSystem>();
            }

            if (settlementManager == null)
            {
                settlementManager = FindAnyObjectByType<SettlementManager>();
            }

            if (foodDecaySystem == null)
            {
                foodDecaySystem = FindAnyObjectByType<FoodDecaySystem>();
            }

            if (timeControl == null)
            {
                timeControl = FindAnyObjectByType<TimeControl>();
            }

            if (simulationClock == null)
            {
                simulationClock = FindAnyObjectByType<SimulationClock>();
            }

            BuildUi();
        }

        private void OnEnable()
        {
            if (simulationClock != null)
            {
                simulationClock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (simulationClock != null)
            {
                simulationClock.DayAdvanced -= HandleDayAdvanced;
            }
        }

        private void HandleDayAdvanced(int day)
        {
            Tribe tribe = simulationManager != null ? FindPlayerTribe() : null;

            if (tribe == null)
            {
                return;
            }

            for (int i = 0; i < ResourceCount; i++)
            {
                int amount = GetAmount(tribe, i);
                lastDayDeltas[i] = hasDayStart ? amount - dayStartAmounts[i] : 0;
                dayStartAmounts[i] = amount;
            }

            hasDayStart = true;
        }

        private static int GetAmount(Tribe tribe, int index)
        {
            switch (index)
            {
                case 0: return tribe.StoredFood;
                case 1: return tribe.StoredMeat;
                case 2: return tribe.StoredGrain;
                case 3: return tribe.StoredWood;
                case 4: return tribe.StoredStone;
                default: return tribe.StoredOre;
            }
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

            // 부족 현황 — 누구이고, 얼마나 많고, 어디에 자리 잡았고, 얼마나 단단히 묶여 있는가
            StartGroup("부족 현황");

            if (tribe != null)
            {
                AppendItem("", tribe.Name);
            }

            // 위 띠에는 사람 수만 둔다 — 정착지 수·묶는 힘 같은 값은 부족 패널을 펼쳤을 때 본다
            AppendItem("사람", simulationManager.TotalPopulation.ToString());

            tribeText.text = builder.ToString();

            // 경제 현황 — 창고 자원(얻은 적 있는 것만)과 내일 썩을 양
            StartGroup("경제 현황");

            if (tribe != null)
            {
                bool any = false;

                for (int i = 0; i < ResourceCount; i++)
                {
                    int amount = GetAmount(tribe, i);
                    everSeen[i] |= amount > 0;

                    if (!everSeen[i])
                    {
                        continue;
                    }

                    // 보유량은 굵게, 지난 하루 증감은 작은 글씨·부호·색으로 따로(UIControls 2.1 "증감량은 보유량과 구분")
                    AppendItem(Dot(ResourceColors[i]) + " " + ResourceNames[i], amount.ToString(), UITheme.Delta(lastDayDeltas[i]));
                    any = true;
                }

                if (!any)
                {
                    builder.Append(Label("아직 모은 것 없음"));
                }

                if (foodDecaySystem != null)
                {
                    int decay = foodDecaySystem.PredictTotalDecay(tribe);

                    if (decay > 0)
                    {
                        builder.Append(Label("   내일 썩음 ")).Append(UITheme.Delta(-decay));
                    }
                }
            }

            economyText.text = builder.ToString();

            // 시간 — 계절·"n일차" + 속도 버튼(지금 속도 칸을 밝게)
            string season = simulationClock != null ? SeasonText.Name(simulationClock.CurrentSeason) + " · " : "";
            dayText.text = simulationClock != null
                ? Label(simulationClock.Year + "해째  ") + Value(SeasonText.Name(simulationClock.CurrentSeason)) + Label("  " + simulationClock.DayOfSeason + "일")
                : Value($"{season}{simulationManager.CurrentDay}일차");

            if (timeControl != null)
            {
                int active = timeControl.IsPaused ? 0 : timeControl.SpeedIndex + 1;

                for (int i = 0; i < speedButtons.Length; i++)
                {
                    bool on = i == active;
                    speedButtons[i].color = on ? UITheme.ToggleActive : UITheme.ButtonNormal;
                    speedLabels[i].color = on ? UITheme.TextStrong : UITheme.TextSecondary;
                    speedLabels[i].fontStyle = on ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        // 디자인 규칙(UITheme): 묶음 이름은 작은 라벨, 항목 이름은 라벨색 14, 값은 강조색 18 굵게
        private void StartGroup(string title)
        {
            // 묶음 이름은 적지 않는다(글자를 줄인다) — 구분선이 묶음을 나눈다
            builder.Clear();
            builder.Append(' ');
        }

        private void AppendItem(string label, string value, string suffix = "")
        {
            if (builder[builder.Length - 1] != ' ')
            {
                builder.Append(Label("   ·   "));
            }

            if (label.Length > 0)
            {
                builder.Append(Label(label + " "));
            }

            builder.Append(Value(value));

            if (suffix.Length > 0)
            {
                builder.Append(' ').Append(suffix);
            }
        }

        // 자원마다 색 점 하나 — 이름을 읽지 않아도 구분되게(임시 색)
        private static readonly string[] ResourceColors = { "D9607A", "C9735A", "E3C25A", "A9774A", "A8A8A8", "6FA8C9" };

        private static string Dot(string hex)
        {
            return "<color=#" + hex + ">●</color>";
        }

        private static string Label(string text)
        {
            return "<size=" + UITheme.Style.topBarLabelSize + "><color=#" + ColorUtility.ToHtmlStringRGB(UITheme.TextSecondary) + ">" + text + "</color></size>";
        }

        private static string Value(string text)
        {
            return "<b><color=#" + ColorUtility.ToHtmlStringRGB(UITheme.TextStrong) + ">" + text + "</color></b>";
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

        private int CountSettlements(Tribe tribe)
        {
            if (tribe == null || settlementManager == null)
            {
                return 0;
            }

            int count = 0;

            for (int i = 0; i < settlementManager.Settlements.Count; i++)
            {
                if (settlementManager.Settlements[i].TribeId == tribe.Id)
                {
                    count++;
                }
            }

            return count;
        }

        private void OnSpeedClicked(int index)
        {
            if (timeControl == null)
            {
                return;
            }

            if (index == 0)
            {
                if (!timeControl.IsPlayerPaused)
                {
                    timeControl.TogglePause();
                }
            }
            else
            {
                timeControl.SetSpeed(index - 1); // 속도를 고르면 플레이어 정지도 풀린다(Space·숫자키와 같다)
            }

            Refresh();
        }

        // ---------- UI 만들기 ----------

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
            background.color = UITheme.HudStripFill;

            // 아래 1px 선
            GameObject line = new GameObject("BottomLine", typeof(RectTransform));
            line.transform.SetParent(transform, false);
            RectTransform lineRect = (RectTransform)line.transform;
            lineRect.anchorMin = new Vector2(0f, 0f);
            lineRect.anchorMax = new Vector2(1f, 0f);
            lineRect.pivot = new Vector2(0.5f, 0f);
            lineRect.sizeDelta = new Vector2(0f, 1f);
            line.AddComponent<LayoutElement>().ignoreLayout = true;
            Image lineImage = line.AddComponent<Image>();
            lineImage.color = UITheme.StripBottomLine;
            lineImage.raycastTarget = false;

            // 칸 셋을 가운데 정렬로 나란히 놓고, 칸 사이에 세로 구분선을 둔다.
            HorizontalLayoutGroup layout = gameObject.GetComponent<HorizontalLayoutGroup>();

            if (layout == null)
            {
                layout = gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            layout.padding = new RectOffset(16, 16, 0, 0);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            tribeText = CreateGroupText(transform, "TribeGroup");
            CreateDivider("Divider1");
            economyText = CreateGroupText(transform, "EconomyGroup");
            CreateDivider("Divider2");
            BuildTimeGroup();
        }

        private void BuildTimeGroup()
        {
            GameObject group = new GameObject("TimeGroup", typeof(RectTransform));
            group.transform.SetParent(transform, false);
            HorizontalLayoutGroup layout = group.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            dayText = CreateGroupText(group.transform, "Day");
            dayText.GetComponent<LayoutElement>().preferredHeight = 28f;

            GameObject gap = new GameObject("Gap", typeof(RectTransform));
            gap.transform.SetParent(group.transform, false);
            gap.AddComponent<LayoutElement>().preferredWidth = 8f;

            for (int i = 0; i < SpeedLabels.Length; i++)
            {
                int index = i;
                GameObject button = new GameObject($"Speed_{SpeedLabels[i]}", typeof(RectTransform));
                button.transform.SetParent(group.transform, false);
                Image image = button.AddComponent<Image>();
                UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
                UITheme.ButtonBorder(button);
                LayoutElement element = button.AddComponent<LayoutElement>();
                element.preferredWidth = i == 0 ? 44f : 36f;
                element.preferredHeight = 28f;
                Button uiButton = button.AddComponent<Button>();
                uiButton.targetGraphic = image;
                uiButton.onClick.AddListener(() => OnSpeedClicked(index));
                speedButtons[i] = image;

                GameObject labelObject = new GameObject("Label", typeof(RectTransform));
                labelObject.transform.SetParent(button.transform, false);
                RectTransform labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                Text label = UITheme.StyleText(labelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
                label.fontSize = UITheme.CaptionSize + 1;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = SpeedLabels[i];
                label.raycastTarget = false;
                speedLabels[i] = label;
            }
        }

        private Text CreateGroupText(Transform parent, string name)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);

            Text text = UITheme.StyleText(textObject.AddComponent<Text>(), UITheme.TextRole.Value);
            text.fontStyle = FontStyle.Normal; // 굵기는 값에만(Value())
            text.alignment = TextAnchor.MiddleCenter;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;

            LayoutElement element = textObject.AddComponent<LayoutElement>();
            element.preferredHeight = Height;

            return text;
        }

        private void CreateDivider(string name)
        {
            GameObject divider = new GameObject(name, typeof(RectTransform));
            divider.transform.SetParent(transform, false);

            Image image = divider.AddComponent<Image>();
            image.color = UITheme.Style.topBarDivider;
            image.raycastTarget = false;

            LayoutElement element = divider.AddComponent<LayoutElement>();
            element.preferredWidth = 1f;
            element.minWidth = 1f;
            element.preferredHeight = Height - 20f;
        }
    }
}
