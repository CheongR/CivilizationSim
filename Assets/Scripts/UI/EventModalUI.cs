using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 필수 16 "이벤트 발생기"의 모달 표시. EventQueueManager.CurrentEvent를 읽어서
    /// 제목/설명/선택지 버튼을 그린다 — WorkPriorityUI/UnitInfoUI와 같은 방식으로 빈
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

            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            image.color = new Color(0.3f, 0.3f, 0.36f);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 360f;
            layoutElement.preferredHeight = 32f;

            GameObject textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Text text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = uiFont;
            text.fontSize = 14;
            text.color = Color.white;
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
            panelRoot = new GameObject("Panel", typeof(RectTransform));
            panelRoot.transform.SetParent(transform, false);

            RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(420f, 280f);
            panelRect.anchoredPosition = Vector2.zero;

            Image background = panelRoot.AddComponent<Image>();
            background.color = new Color(0.08f, 0.08f, 0.1f, 0.96f);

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
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;

            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 388f;

            return text;
        }
    }
}
