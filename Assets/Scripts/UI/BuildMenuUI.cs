using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 화면 왼쪽 아래에 [거주지] [창고] [작업장] 버튼 3개를 코드로 만들어 건물 배치 모드를 켠다.
    /// 이미 그 타입을 배치 중이면 같은 버튼을 다시 눌러 취소할 수 있다 — WorkPriorityUI와
    /// 같은 방식으로 현재 선택 상태를 버튼 색으로 보여준다.
    /// </summary>
    public class BuildMenuUI : MonoBehaviour
    {
        private static readonly BuildingType[] Types = { BuildingType.Residence, BuildingType.Warehouse, BuildingType.Workshop, BuildingType.Farm };

        [SerializeField] private BuildingPlacementController placementController;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private Color selectedColor = UITheme.ButtonSelected;
        [SerializeField] private Color normalColor = UITheme.ButtonNormal;
        [SerializeField] private Color lockedColor = UITheme.ButtonLocked;

        private readonly Button[] buttons = new Button[Types.Length];
        private Font uiFont;

        private void Awake()
        {
            if (placementController == null)
            {
                placementController = FindAnyObjectByType<BuildingPlacementController>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            uiFont = UITheme.Font;
            BuildUi();
        }

        private void Update()
        {
            RefreshButtonColors();
        }

        private void OnButtonClicked(BuildingType type)
        {
            if (placementController == null || IsLocked(type))
            {
                return;
            }

            if (placementController.IsPlacing && placementController.PendingType == type)
            {
                placementController.CancelPlacing();
            }
            else
            {
                placementController.StartPlacing(type);
            }
        }

        private void RefreshButtonColors()
        {
            if (placementController == null)
            {
                return;
            }

            for (int i = 0; i < Types.Length; i++)
            {
                bool locked = IsLocked(Types[i]);
                bool isSelected = !locked && placementController.IsPlacing && placementController.PendingType == Types[i];
                Image image = buttons[i].targetGraphic as Image;

                if (image != null)
                {
                    UITheme.ApplyButtonStyle(image, locked ? lockedColor : (isSelected ? selectedColor : normalColor));
                }

                Text label = buttons[i].GetComponentInChildren<Text>();

                if (label != null)
                {
                    label.color = locked ? UITheme.ButtonTextLocked : UITheme.ButtonText;
                }
            }
        }

        /// <summary>
        /// 밭(Farm)은 "야생 곡물 발견"으로 해금되기 전까지 지을 수 없다(필수 20).
        /// 플레이어 부족을 못 찾으면 안전하게 잠긴 것으로 취급한다.
        /// </summary>
        private bool IsLocked(BuildingType type)
        {
            if (type != BuildingType.Farm)
            {
                return false;
            }

            Tribe playerTribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
            return playerTribe == null || !playerTribe.FarmingUnlocked;
        }

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("BuildMenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject rowGo = new GameObject("Row", typeof(RectTransform));
            rowGo.transform.SetParent(canvasGo.transform, false);

            HorizontalLayoutGroup layout = rowGo.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 0f);
            rowRect.anchorMax = new Vector2(0f, 0f);
            rowRect.pivot = new Vector2(0f, 0f);
            rowRect.anchoredPosition = new Vector2(20f, 20f);

            for (int i = 0; i < Types.Length; i++)
            {
                BuildingType type = Types[i];
                Button button = CreateButton(rowGo.transform, GetLabel(type));
                button.onClick.AddListener(() => OnButtonClicked(type));
                buttons[i] = button;
            }
        }

        private Button CreateButton(Transform parent, string label)
        {
            GameObject go = new GameObject(label + "Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, normalColor);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;

            LayoutElement layoutElement = go.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 90f;
            layoutElement.preferredHeight = 30f;

            GameObject textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Text text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = uiFont;
            text.fontSize = 13;
            text.color = UITheme.ButtonText;
            text.alignment = TextAnchor.MiddleCenter;

            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return button;
        }

        private static string GetLabel(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Residence: return "거주지";
                case BuildingType.Warehouse: return "창고";
                case BuildingType.Workshop: return "작업장";
                case BuildingType.Farm: return "밭";
                default: return type.ToString();
            }
        }
    }
}
