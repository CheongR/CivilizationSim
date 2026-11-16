using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 전멸 게임 오버(구현 계획 1단계 "생존: 전멸 시 게임 오버"). 플레이어 부족에 살아 있는 사람이 하나도 없으면
    /// 시간을 멈추고(TimeControl) 화면 가운데에 끝을 알리는 패널을 띄운다. "처음부터"를 누르면 씬을 다시 연다.
    /// 판정과 화면을 한 컴포넌트에 둔다 — 판정이 "사람 수 0" 한 줄이라 따로 나눌 만큼 크지 않다.
    /// 다른 실패 조건(공통된 믿음의 붕괴, GameConcept.md 4.11)은 1단계 범위가 아니라 여기 넣지 않았다.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private TimeControl timeControl;
        [SerializeField, Min(0.1f)] private float checkInterval = 0.5f;

        private GameObject panel;
        private Text titleText;
        private Text bodyText;
        private float checkTimer;
        private bool everHadPeople;
        private bool shown;

        public bool IsShown => shown;

        private void Awake()
        {
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            timeControl = timeControl != null ? timeControl : FindAnyObjectByType<TimeControl>();
            BuildUi();
        }

        private void Update()
        {
            if (shown || simulationManager == null)
            {
                return;
            }

            checkTimer -= Time.unscaledDeltaTime;

            if (checkTimer > 0f)
            {
                return;
            }

            checkTimer = checkInterval;
            Tribe tribe = FindPlayerTribe();

            if (tribe == null)
            {
                return;
            }

            int alive = CountAlive(tribe);

            if (alive > 0)
            {
                everHadPeople = true;
                return;
            }

            if (everHadPeople)
            {
                Show(tribe);
            }
        }

        public void Show(Tribe tribe)
        {
            shown = true;
            int day = simulationManager.CurrentDay;
            simulationManager.RecordEvent(new SimulationEvent(day, SimulationEventType.TribeWipedOut,
                $"{KoreanText.IGa(tribe.Name)} 사라졌다. 그 땅에 불을 피우는 사람은 더 남지 않았다.", tribeId: tribe.Id));

            titleText.text = "부족이 사라졌다";
            bodyText.text = $"{day}일째, {KoreanText.EunNeun(tribe.Name)} 마지막 사람을 잃었다.\n"
                + $"함께 믿던 것 {tribe.BeliefContents.Count}가지도 그들과 함께 잊혔다.";

            if (timeControl != null)
            {
                timeControl.AddHold("gameover");
            }

            panel.SetActive(true);
        }

        private void Restart()
        {
            if (timeControl != null)
            {
                timeControl.RemoveHold("gameover");
            }

            // 씬이 Build Settings에 있어야 다시 열 수 있다
            CivilizationSim.World.WorldSession.Reset(); // 세계 지도와 떠나온 갈래도 처음으로
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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

        private int CountAlive(Tribe tribe)
        {
            int count = 0;

            for (int i = 0; i < simulationManager.Humans.Count; i++)
            {
                Human human = simulationManager.Humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id)
                {
                    count++;
                }
            }

            return count;
        }

        private void BuildUi()
        {
            // 갈림길 화면(1100)보다도 위에
            Canvas canvas = gameObject.GetComponent<Canvas>();

            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1200;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // 자기 자신을 끄면 Update가 멈추므로, 보이는 부분은 자식 패널에 둔다.
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root, false);
            RectTransform rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(620f, 260f);
            UITheme.ApplyPanelStyle(panel, UITheme.ModalFill);

            titleText = CreateText(rect, "Title", new Vector2(0f, 80f), new Vector2(580f, 44f), UITheme.HeadlineSize + 4, UITheme.TextDanger);
            bodyText = CreateText(rect, "Body", new Vector2(0f, 10f), new Vector2(580f, 80f), 15, UITheme.TextPrimary);

            GameObject buttonGo = new GameObject("RestartButton", typeof(RectTransform));
            buttonGo.transform.SetParent(rect, false);
            RectTransform buttonRect = (RectTransform)buttonGo.transform;
            buttonRect.anchoredPosition = new Vector2(0f, -85f);
            buttonRect.sizeDelta = new Vector2(220f, 40f);
            Image image = buttonGo.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            Button button = buttonGo.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Restart);
            CreateText(buttonRect, "Label", Vector2.zero, buttonRect.sizeDelta, 15, UITheme.ButtonText).text = "처음부터";

            panel.SetActive(false);
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color)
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
            text.alignment = TextAnchor.MiddleCenter;
            UITheme.AddShadow(text);
            return text;
        }
    }
}
