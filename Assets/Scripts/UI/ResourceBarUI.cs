using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 화면 맨 위 가로 띠 — 성격별로 묶은 세 칸: [부족 현황] 인구·정착지·묶는 힘 / [경제 현황] 창고 자원·부패 예상 / [시간] 날짜·속도.
    /// (2026-10-20 사용자 요청: 자원 UI를 상단으로. 그 전에는 왼쪽 위 SimulationHud에 섞여 있었다.)
    /// (2026-11-02 사용자 요청 "UI 정보를 성격에 따라 묶기": 한 줄 나열 → 묶음별 칸. 믿음·신격·믿음 내용 수·믿음을 나눈 사람은
    /// "신의 권능"으로 묶어 아래 개입 바(GodUI)로 옮겼다.)
    ///
    /// 다른 UI처럼 빈 오브젝트 하나에 붙이면 스스로 위쪽 전체 너비로 늘어나고 텍스트를 코드로 만든다.
    /// 이 띠 아래에 오는 패널(SimulationHud, GodUI의 사건 정보·알림, CrisisClockUI)은 <see cref="Height"/>만큼 내려서 배치한다.
    ///
    /// ⚠ 임시: 창고 수치는 지금 정확한 값을 그대로 보여준다. v2 "마음의 해상도"(믿는 자를 통해서만 안다)를
    /// 정보 표시에 적용할 때 흐릿한 표현으로 바꿀 대상이다.
    /// </summary>
    public class ResourceBarUI : MonoBehaviour
    {
        public const float Height = 36f;

        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private FoodDecaySystem foodDecaySystem;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private SimulationClock simulationClock;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        // 자원별 하루 증감(UIControls 2.2 "자원별 증감 보조 표시") — 날이 바뀔 때마다 지난 하루 동안 바뀐 양을 잰다.
        // 순서: 식량, 곡물, 나무, 돌, 광석
        private const int ResourceCount = 5;
        private readonly int[] dayStartAmounts = new int[ResourceCount];
        private readonly int[] lastDayDeltas = new int[ResourceCount];
        private bool hasDayStart;

        private readonly StringBuilder builder = new StringBuilder();
        private Text tribeText;
        private Text economyText;
        private Text timeText;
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
                case 1: return tribe.StoredGrain;
                case 2: return tribe.StoredWood;
                case 3: return tribe.StoredStone;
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

            AppendItem("인구", simulationManager.TotalPopulation.ToString());
            AppendItem("정착지", CountSettlements(tribe) > 0 ? $"{CountSettlements(tribe)}곳" : "없음");

            // 묶는 힘(6.3) — 인구에 비해 공통된 믿음이 모자라면 낮아진다. 낮으면 분열 압력.
            if (beliefSystem != null && tribe != null)
            {
                AppendItem("묶는 힘", $"{Mathf.RoundToInt(beliefSystem.GetBindingForce(tribe) * 100f)}%");
            }

            tribeText.text = builder.ToString();

            // 경제 현황 — 창고 자원과 내일 썩을 양
            StartGroup("경제 현황");

            if (tribe != null)
            {
                // 보유량은 굵게, 지난 하루 증감은 작은 글씨·부호·색으로 따로(UIControls 2.1 "증감량은 보유량과 구분")
                string[] names = { "식량", "곡물", "나무", "돌", "광석" };

                for (int i = 0; i < ResourceCount; i++)
                {
                    AppendItem(names[i], GetAmount(tribe, i).ToString(), UITheme.Delta(lastDayDeltas[i]));
                }

                if (foodDecaySystem != null)
                {
                    int decay = foodDecaySystem.PredictWildFoodDecay(tribe) + foodDecaySystem.PredictGrainDecay(tribe);
                    builder.Append(UITheme.Small("  ·  내일 썩음 ")).Append(decay > 0 ? UITheme.Delta(-decay) : UITheme.Small("0"));
                }
            }

            economyText.text = builder.ToString();

            // 시간 — Space 멈춤, 1·2·3 속도
            StartGroup("시간");
            AppendItem("", $"{simulationManager.CurrentDay}일차");

            if (timeControl != null)
            {
                AppendItem("", timeControl.IsPaused ? "멈춤 (Space)" : $"{timeControl.Speed:0}× (1·2·3)");
            }

            timeText.text = builder.ToString();
        }

        // 디자인 규칙 3(UITheme): 묶음 이름·항목 이름은 작은 글씨, 수치만 굵게
        private void StartGroup(string title)
        {
            builder.Clear();
            builder.Append(UITheme.GroupLabel(title)).Append("  ");
        }

        private void AppendItem(string label, string value, string suffix = "")
        {
            if (builder[builder.Length - 1] != ' ')
            {
                builder.Append(UITheme.Small("  ·  "));
            }

            if (label.Length > 0)
            {
                builder.Append(UITheme.Small(label + " "));
            }

            builder.Append(UITheme.Strong(value));

            if (suffix.Length > 0)
            {
                builder.Append(' ').Append(suffix);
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

            // 칸 셋을 가운데 정렬로 나란히 놓고, 칸 사이에 세로 구분선을 둔다.
            HorizontalLayoutGroup layout = gameObject.GetComponent<HorizontalLayoutGroup>();

            if (layout == null)
            {
                layout = gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            layout.padding = new RectOffset(16, 16, 0, 0);
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            tribeText = CreateGroupText("TribeGroup");
            CreateDivider("Divider1");
            economyText = CreateGroupText("EconomyGroup");
            CreateDivider("Divider2");
            timeText = CreateGroupText("TimeGroup");
        }

        private Text CreateGroupText(string name)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(transform, false);

            Text text = UITheme.StyleText(textObject.AddComponent<Text>(), UITheme.TextRole.Body);
            text.fontSize = UITheme.ValueSize; // 수치가 이 줄의 주인공 — 이름들은 Small()로 줄인다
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
            image.color = new Color(UITheme.TextTitle.r, UITheme.TextTitle.g, UITheme.TextTitle.b, 0.25f);
            image.raycastTarget = false;

            LayoutElement element = divider.AddComponent<LayoutElement>();
            element.preferredWidth = 1f;
            element.minWidth = 1f;
            element.preferredHeight = 20f;
        }
    }
}
