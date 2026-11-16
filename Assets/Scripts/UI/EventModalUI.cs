using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 필수 16 "이벤트 발생기"의 모달 표시. EventQueueManager.CurrentEvent를 읽어서
    /// 제목/설명/선택지 버튼을 그린다 — UnitInfoUI와 같은 방식으로 빈
    /// Panel(Canvas 자식) 위에 전부 코드로 만든다. 화면 중앙에 떠서 다른 HUD 패널과 안 겹친다.
    /// </summary>
    public class EventModalUI : MonoBehaviour
    {
        [SerializeField] private EventQueueManager eventQueueManager;

        private GameObject panelRoot;
        private Text titleText;
        private Text descriptionText;
        private Transform choiceContainer;
        private Font uiFont;
        private PendingEvent renderedEvent;
        private readonly List<GameObject> choiceButtons = new List<GameObject>();

        private void Awake()
        {
            if (eventQueueManager == null)
            {
                eventQueueManager = FindAnyObjectByType<EventQueueManager>();
            }

            uiFont = UITheme.Font;
            BuildUi();
        }

        private void Update()
        {
            if (eventQueueManager == null)
            {
                return;
            }

            PendingEvent current = eventQueueManager.CurrentEvent;

            if (!ReferenceEquals(current, renderedEvent))
            {
                RenderEvent(current);
                renderedEvent = current;
            }
        }

        private void RenderEvent(PendingEvent pendingEvent)
        {
            panelRoot.SetActive(pendingEvent != null);

            for (int i = 0; i < choiceButtons.Count; i++)
            {
                Destroy(choiceButtons[i]);
            }

            choiceButtons.Clear();

            if (pendingEvent == null)
            {
                return;
            }

            titleText.text = pendingEvent.Title;
            descriptionText.text = pendingEvent.Description;

            for (int i = 0; i < pendingEvent.Choices.Count; i++)
            {
                int choiceIndex = i;
                GameObject buttonGo = CreateChoiceButton(pendingEvent.Choices[i].Label, () => eventQueueManager.ChooseOption(choiceIndex));
                choiceButtons.Add(buttonGo);
            }
        }

        private GameObject CreateChoiceButton(string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Choice_" + label, typeof(RectTransform));
            go.transform.SetParent(choiceContainer, false);

            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 360f;
            layoutElement.preferredHeight = 34f;

            GameObject textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Text text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = uiFont;
            text.fontSize = 14;
            text.color = UITheme.ButtonText;
            text.alignment = TextAnchor.MiddleCenter;

            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return go;
        }

        private void BuildUi()
        {
            // 선택형 이벤트 모달은 다른 모든 UI(건설 메뉴 등 자체 Canvas를 따로 만드는 패널 포함)보다
            // 항상 위에 떠야 한다 — sortingOrder를 높게 주는 전용 Canvas를 이 오브젝트에 직접 붙인다.
            // (2026-10-13: 처음엔 부모 Canvas를 그대로 썼는데, 같은 sortingOrder를 쓰는 다른 패널의
            // 독립 Canvas에 가려 안 보이는 문제를 Play로 확인해서 고침.)
            Canvas modalCanvas = GetOrAddComponent<Canvas>();
            modalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 1000;
            GetOrAddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("Panel", typeof(RectTransform));
            panelRoot.transform.SetParent(transform, false);

            RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(420f, 280f);
            panelRect.anchoredPosition = Vector2.zero;

            UITheme.ApplyPanelStyle(panelRoot, UITheme.ModalFill);

            VerticalLayoutGroup layout = panelRoot.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 14, 14);
            layout.spacing = 10f;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;

            titleText = CreateText(panelRoot.transform, 18, FontStyle.Bold);
            descriptionText = CreateText(panelRoot.transform, 14, FontStyle.Normal);
            descriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;

            GameObject containerGo = new GameObject("Choices", typeof(RectTransform));
            containerGo.transform.SetParent(panelRoot.transform, false);
            VerticalLayoutGroup choiceLayout = containerGo.AddComponent<VerticalLayoutGroup>();
            choiceLayout.spacing = 6f;
            choiceLayout.childForceExpandWidth = false;
            choiceLayout.childForceExpandHeight = false;
            choiceContainer = containerGo.transform;

            panelRoot.SetActive(false);
        }

        private Text CreateText(Transform parent, int fontSize, FontStyle style)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Text text = go.AddComponent<Text>();
            text.font = uiFont;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = style == FontStyle.Bold ? UITheme.TextTitle : UITheme.TextPrimary;
            text.alignment = TextAnchor.UpperLeft;

            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 388f;

            UITheme.AddShadow(text);
            return text;
        }

        private T GetOrAddComponent<T>() where T : Component
        {
            T component = GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }
    }
}
