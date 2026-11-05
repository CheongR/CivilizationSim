using CivilizationSim.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 위기 시계(구현 계획 1단계 "위기 시계·징후를 화면에", 검증 질문 ③ "무언가 해야 한다는 압박").
    /// 위 띠 바로 아래 가운데에 남은 날·무리가 있는 쪽·거리와, 플레이어가 할 수 있는 일을 한 줄씩 보여준다. 위기가 없으면 숨는다.
    /// 다음 위기가 언제 오는지는 보여주지 않는다 — 예고는 늑대 울음(위기 시작)부터다.
    /// 다른 UI처럼 빈 오브젝트 하나에 붙이면 스스로 자리를 잡고 텍스트를 코드로 만든다.
    /// </summary>
    public class CrisisClockUI : MonoBehaviour
    {
        [SerializeField] private CrisisSystem crisisSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;

        private Image background;
        private Image fill;
        private Text titleText;
        private Text hintText;
        private float refreshTimer;

        private void Awake()
        {
            crisisSystem = crisisSystem != null ? crisisSystem : FindAnyObjectByType<CrisisSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            BuildUi();
            SetVisible(false);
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
            bool active = crisisSystem != null && crisisSystem.CurrentPhase == CrisisSystem.Phase.Approaching;
            SetVisible(active);

            if (!active)
            {
                return;
            }

            CrisisConfig config = crisisSystem.Config;
            float progress = clock != null ? clock.DayProgress : 0f;
            float daysLeft = Mathf.Max(0f, crisisSystem.DaysLeft - progress);
            int distance = crisisSystem.GetDistance();

            titleText.text = $"늑대 무리가 다가온다 — {daysLeft:0.0}일 남음   ·   {crisisSystem.GetDirectionText()} {distance}칸";
            hintText.text = $"무리의 늑대에 깃들어 {config.AvertDistance}칸 밖으로 데려가면 비켜 간다.  두려움의 꿈을 꾼 사람은 사람들을 불가에 모은다.";

            float total = Mathf.Max(1f, config.DaysToStrike);
            fill.fillAmount = Mathf.Clamp01(daysLeft / total);
            fill.color = daysLeft <= 2f ? new Color(0.9f, 0.3f, 0.22f) : new Color(0.92f, 0.62f, 0.3f);
        }

        private void SetVisible(bool visible)
        {
            // 자기 오브젝트는 켜 둔다(Update가 멈추지 않게)
            UITheme.SetPanelVisible(background, visible);
            fill.transform.parent.gameObject.SetActive(visible);
            titleText.gameObject.SetActive(visible);
            hintText.gameObject.SetActive(visible);
        }

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -(ResourceBarUI.Height + 8f));
            root.sizeDelta = new Vector2(760f, 72f);

            background = UITheme.ApplyPanelStyle(gameObject, UITheme.HudStripFill);

            // 디자인 규칙 3: 위기 이름·남은 날은 Headline(위기 색), 막는 방법은 Caption
            titleText = CreateText(root, "Title", new Vector2(0f, -8f), new Vector2(740f, 24f), UITheme.HeadlineSize, new Color(1f, 0.72f, 0.5f));
            titleText.fontStyle = FontStyle.Bold;
            hintText = CreateText(root, "Hint", new Vector2(0f, -32f), new Vector2(740f, 20f), UITheme.CaptionSize + 1, UITheme.TextSecondary);

            GameObject barGo = new GameObject("Bar", typeof(RectTransform));
            barGo.transform.SetParent(root, false);
            RectTransform barRect = (RectTransform)barGo.transform;
            barRect.anchorMin = new Vector2(0.5f, 1f);
            barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = new Vector2(0f, -56f);
            barRect.sizeDelta = new Vector2(720f, 8f);
            Image barBack = barGo.AddComponent<Image>();
            barBack.color = new Color(0f, 0f, 0f, 0.45f);

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(barRect, false);
            RectTransform fillRect = (RectTransform)fillGo.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fill = fillGo.AddComponent<Image>();
            fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = UITheme.Font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            UITheme.AddShadow(text);
            return text;
        }
    }
}
