using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 무리 명령 창 (3층 → 1층, 재설계 계획 3.4). 플레이어 부족이 정해진 뒤에만 보인다.
    /// 지금은 의존(사냥과 채집 가운데 어느 쪽에 기댈지) 한 줄 — 다섯 칸 가운데 하나를 누르면 <see cref="BandOrders.HuntLean"/>이 바뀐다.
    /// 믿음 자원을 쓰지 않고 바로 적용된다. 사람 개인에게 내리는 명령은 여기에 두지 않는다.
    /// 숫자는 보여 주지 않고 말("사냥 쪽으로")로만 보여 준다.
    /// 빈 오브젝트 하나에 붙이면 미니맵 오른쪽(화면 왼쪽 아래)에 스스로 자리를 잡고 내용을 코드로 만든다.
    /// </summary>
    public class BandOrdersUI : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private const float Width = 300f;
        private const float PanelHeight = 96f;

        private Image background;
        private GameObject content;
        private Text stateText;
        private readonly Image[] leanButtons = new Image[BandOrders.LeanSteps];
        private float refreshTimer;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            BuildUi();
            SetVisible(false);
        }

        private void Update()
        {
            // 멈춘 동안에도 명령을 바꿀 수 있어야 해서 unscaled 시간으로 갱신한다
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
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
            bool visible = tribe != null && tribe.Orders != null;
            SetVisible(visible);

            if (!visible)
            {
                return;
            }

            int index = tribe.Orders.LeanIndex;

            for (int i = 0; i < leanButtons.Length; i++)
            {
                leanButtons[i].color = i == index ? UITheme.ToggleActive : UITheme.ButtonNormal;
            }

            stateText.text = BandOrders.LeanName(tribe.Orders.HuntLean);
        }

        private void OnLeanClicked(int index)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (tribe == null || tribe.Orders == null)
            {
                return;
            }

            tribe.Orders.SetHuntLean(index + BandOrders.LeanMin);
            Refresh();
        }

        private void SetVisible(bool visible)
        {
            // 자기 오브젝트는 켜 둔다(Update가 멈추지 않게)
            UITheme.SetPanelVisible(background, visible);
            content.SetActive(visible);
        }

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            // 미니맵(MinimapUI: 왼쪽 아래 16, 박스 + 안쪽 여백) 오른쪽
            root.anchoredPosition = new Vector2(16f + UITheme.Style.minimapSize + 24f + UITheme.PanelGap, 16f);
            root.sizeDelta = new Vector2(Width, PanelHeight);
            background = UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

            content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(root, false);
            RectTransform contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            Text title = CreateText(contentRect, "Title", new Vector2(12f, -8f), new Vector2(120f, 22f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            title.fontSize = UITheme.BodySize + 1;
            title.text = "무리 명령 · 의존";

            stateText = CreateText(contentRect, "State", new Vector2(Width - 12f - 150f, -8f), new Vector2(150f, 22f), UITheme.TextRole.Value, TextAnchor.MiddleRight);
            stateText.fontSize = UITheme.BodySize;

            Text left = CreateText(contentRect, "Gather", new Vector2(12f, -42f), new Vector2(40f, 28f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            left.text = "채집";
            Text right = CreateText(contentRect, "Hunt", new Vector2(Width - 12f - 40f, -42f), new Vector2(40f, 28f), UITheme.TextRole.Caption, TextAnchor.MiddleRight);
            right.text = "사냥";

            const float buttonWidth = 34f;
            const float gap = 4f;
            float rowWidth = leanButtons.Length * buttonWidth + (leanButtons.Length - 1) * gap;
            float startX = (Width - rowWidth) * 0.5f;

            for (int i = 0; i < leanButtons.Length; i++)
            {
                int index = i;
                GameObject button = new GameObject("Lean_" + i, typeof(RectTransform));
                button.transform.SetParent(contentRect, false);
                RectTransform rect = (RectTransform)button.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(startX + i * (buttonWidth + gap), -42f);
                rect.sizeDelta = new Vector2(buttonWidth, 28f);
                Image image = button.AddComponent<Image>();
                UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
                UITheme.ButtonBorder(button);
                Button uiButton = button.AddComponent<Button>();
                uiButton.targetGraphic = image;
                uiButton.onClick.AddListener(() => OnLeanClicked(index));
                leanButtons[i] = image;
            }

            Text hint = CreateText(contentRect, "Hint", new Vector2(12f, -72f), new Vector2(Width - 24f, 18f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            hint.text = "사냥에 기댈수록 사냥패가 자주, 여럿이 떠난다";
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, UITheme.TextRole role, TextAnchor anchor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = UITheme.StyleText(go.AddComponent<Text>(), role);
            text.alignment = anchor;
            text.raycastTarget = false;
            return text;
        }
    }
}
