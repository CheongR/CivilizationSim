using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 디버그 오버레이 — ` 키(BackQuote)로 켜고 끈다. 에디터와 개발 빌드에서만(UIControls.md 3장 "` 디버그 오버레이(개발 빌드 전용)").
    /// 2026-11-02 "메인 화면 가독성 개선" 6단계: 부족 현황 패널에서 뺀 정확한 내부 수치(만족·통제·무력·결속·전통·도구·권위·부패 예상·씨족 불만·갈림길)를 여기서 본다.
    /// Canvas 아래 빈 오브젝트에 붙이면 패널을 코드로 만든다. 기본은 꺼짐.
    /// </summary>
    public class DebugOverlayUI : MonoBehaviour
    {
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private FoodDecaySystem foodDecaySystem;
        [SerializeField] private CrossroadsSystem crossroadsSystem;
        [SerializeField] private KeyCode toggleKey = KeyCode.BackQuote;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private readonly StringBuilder builder = new StringBuilder();
        private GameObject panel;
        private Text bodyText;
        private float refreshTimer;

        private void Awake()
        {
            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
            }

            if (foodDecaySystem == null)
            {
                foodDecaySystem = FindAnyObjectByType<FoodDecaySystem>();
            }

            if (crossroadsSystem == null)
            {
                crossroadsSystem = FindAnyObjectByType<CrossroadsSystem>();
            }

            BuildUi();
        }

        private void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                return;
            }

            if (Input.GetKeyDown(toggleKey))
            {
                panel.SetActive(!panel.activeSelf);
                refreshTimer = 0f;
            }

            if (!panel.activeSelf)
            {
                return;
            }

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

            builder.Clear();
            builder.Append("Day ").Append(simulationManager.CurrentDay).Append(" | 인구 ").Append(simulationManager.TotalPopulation)
                .Append(" | timeScale ").Append(Time.timeScale.ToString("0.##")).AppendLine();

            for (int i = 0; i < simulationManager.Tribes.Count; i++)
            {
                Tribe tribe = simulationManager.Tribes[i];

                if (tribe.IsNumeric)
                {
                    continue;
                }

                builder.AppendLine().Append(tribe.Name).Append(" (id ").Append(tribe.Id).Append(')').AppendLine();
                builder.Append("Sat ").Append(tribe.Satisfaction).Append(" | Ctrl ").Append(tribe.Control)
                    .Append(" | Mil ").Append(tribe.Militancy).Append(" | Coh ").Append(tribe.Cohesion)
                    .Append(" | Trad ").Append(tribe.Tradition).Append(" | Tool ").Append(tribe.ToolTier).AppendLine();
                builder.Append("BeliefPool ").Append(tribe.BeliefPool.ToString("0.0")).Append(" | Pop ").Append(tribe.Population);

                if (foodDecaySystem != null)
                {
                    builder.Append(" | DecayNext -").Append(foodDecaySystem.PredictWildFoodDecay(tribe) + foodDecaySystem.PredictGrainDecay(tribe));
                }

                builder.AppendLine();

                for (int h = 0; h < simulationManager.Humans.Count; h++)
                {
                    Human human = simulationManager.Humans[h];

                    if (human.Id == tribe.LeaderId)
                    {
                        builder.Append("Leader ").Append(human.Name).Append(" Authority ").Append(human.Authority.ToString("0.00"))
                            .Append(" Trust ").Append(human.Trust.ToString("0.0")).AppendLine();
                    }
                }

                for (int c = 0; c < tribe.Clans.Count; c++)
                {
                    builder.Append(c == 0 ? "Clans: " : ", ").Append(tribe.Clans[c].Name).Append(" discontent ").Append(tribe.Clans[c].Discontent.ToString("0.0"));
                }

                if (tribe.Clans.Count > 0)
                {
                    builder.AppendLine();
                }

                if (crossroadsSystem != null)
                {
                    builder.Append("Crossroads:");
                    crossroadsSystem.DescribeConditions(tribe, builder);
                    builder.AppendLine();
                }
            }

            bodyText.text = builder.ToString();
        }

        private void BuildUi()
        {
            panel = new GameObject("DebugPanel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(640f, 320f);
            UITheme.ApplyPanelStyle(panel, UITheme.ModalFill);

            GameObject textObject = new GameObject("Body", typeof(RectTransform));
            textObject.transform.SetParent(panel.transform, false);
            RectTransform textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(UITheme.PanelPadding, UITheme.PanelPadding);
            textRect.offsetMax = new Vector2(-UITheme.PanelPadding, -UITheme.PanelPadding);
            bodyText = UITheme.StyleText(textObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.raycastTarget = false;
            panel.SetActive(false);
        }
    }
}
