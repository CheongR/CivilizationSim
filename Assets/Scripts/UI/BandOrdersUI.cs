using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 무리 명령 창 (3층 → 1층, 재설계 계획 3.4). 플레이어 부족이 정해진 뒤에만 보인다.
    /// - 의존(사냥과 채집 가운데 어느 쪽에 기댈지): 다섯 칸 가운데 하나를 누르면 <see cref="BandOrders.HuntLean"/>이 바뀐다.
    /// - 터: [터 옮기기]를 누른 뒤 지도에서 옮길 자리를 왼쪽 클릭한다(Esc·오른쪽 클릭으로 취소). 그 땅이 좋은지는 알려 주지 않는다 —
    ///   못 가는 자리일 때만 이유를 보여 준다.
    /// - 시대: [시대를 넘긴다]를 누르면 여러 해가 지나간다(EraTransition). 지나가는 동안 몇 해째인지만 보여 주고, 끝난 뒤에는 설명 없이 지도를 둔다.
    /// - 땅에 손대기: [불 놓기]를 누른 뒤 지도에서 불을 놓을 칸을 왼쪽 클릭한다. 부족의 한 사람이 걸어가 불을 놓는다.
    /// 믿음 자원을 쓰지 않고 바로 적용된다. 사람 개인에게 내리는 명령은 여기에 두지 않는다.
    /// 숫자는 보여 주지 않고 말("사냥 쪽으로")로만 보여 준다.
    /// 빈 오브젝트 하나에 붙이면 미니맵 오른쪽(화면 왼쪽 아래)에 스스로 자리를 잡고 내용을 코드로 만든다.
    /// </summary>
    public class BandOrdersUI : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private const float Width = 300f;
        private const float PanelHeight = 402f;
        private const string EraHintIdle = "먼 뒷날로 넘어간다. 이 터에 남긴 것이 어떻게 되었는지는 지도에서 찾는다";

        [SerializeField] private EraTransition eraTransition;
        private const string ScoutHintIdle = "방향을 누르면 다음 아침 한 사람이 그쪽을 살피러 간다";
        private const string LandHintIdle = "개간은 고른 자리 둘레만 벤다. 불은 풀과 숲을 따라 번진다";
        private const string FireHintIdle = LandHintIdle;
        private const string FireHintPicking = "불을 놓을 자리를 지도에서 누른다 (Esc: 취소)";
        private const string ClearHintPicking = "나무를 베어 열 자리를 지도에서 누른다 (Esc: 취소)";
        private const string MoveHintIdle = "지은 것은 두고, 들 수 있는 만큼만 가져간다";
        private const string MoveHintPicking = "옮길 자리를 지도에서 누른다 (Esc: 취소)";

        [SerializeField] private BandOrderSystem bandOrderSystem;
        [SerializeField] private GodManager godManager;

        private Image background;
        private GameObject content;
        private Text stateText;
        private readonly Image[] leanButtons = new Image[BandOrders.LeanSteps];
        private float refreshTimer;
        private Image moveButton;
        private Text moveLabel;
        private Text moveHint;
        private bool pickingSite;
        private Image fireButton;
        private Text fireLabel;
        private Text fireHint;
        private bool pickingFire;
        private Image clearButton;
        private Text clearLabel;
        private bool pickingClear;
        private readonly Image[] scoutButtons = new Image[8];
        private Text scoutHint;
        private Image eraButton;
        private Text eraHint;
        private Camera cam;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            bandOrderSystem = bandOrderSystem != null ? bandOrderSystem : FindAnyObjectByType<BandOrderSystem>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            eraTransition = eraTransition != null ? eraTransition : FindAnyObjectByType<EraTransition>();
            BuildUi();
            SetVisible(false);
        }

        private void Update()
        {
            if (pickingSite)
            {
                UpdateSitePicking();
            }
            else if (pickingFire)
            {
                UpdateFirePicking();
            }
            else if (pickingClear)
            {
                UpdateClearPicking();
            }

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
            RefreshFireButton(tribe);
            RefreshClearButton(tribe);

            for (int i = 0; i < scoutButtons.Length; i++)
            {
                scoutButtons[i].color = i == tribe.Orders.ScoutDirection ? UITheme.ToggleActive : UITheme.ButtonNormal;
            }

            if (tribe.Orders.ScoutDirection < 0 && scoutHint.text != ScoutHintIdle)
            {
                scoutHint.text = ScoutHintIdle; // 정찰꾼이 떠났다
            }

            if (eraTransition != null && eraTransition.IsSkipping)
            {
                eraButton.color = UITheme.ToggleActive;
                eraHint.text = eraTransition.YearsDone + "해째";
            }
            else
            {
                eraButton.color = UITheme.ButtonNormal;

                if (eraHint.text.EndsWith("해째"))
                {
                    eraHint.text = EraHintIdle;
                }
            }
        }

        private void OnEraClicked()
        {
            string reason = null;

            if (eraTransition == null || !eraTransition.TrySkip(out reason))
            {
                eraHint.text = reason ?? "지금은 넘길 수 없다";
                return;
            }

            SetPicking(false);
            pickingFire = false;
            pickingClear = false;
            eraHint.text = "0해째";
        }

        /// <summary>살피기: 다음 정찰꾼을 보낼 방향을 정한다. 같은 방향을 다시 누르면 거둔다.</summary>
        private void OnScoutClicked(int direction)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (tribe == null || tribe.Orders == null)
            {
                return;
            }

            tribe.Orders.ScoutDirection = tribe.Orders.ScoutDirection == direction ? -1 : direction;
            scoutHint.text = tribe.Orders.ScoutDirection >= 0
                ? BandOrders.DirectionNames[direction] + "쪽을 살피라고 일렀다 — 다음 아침에 떠난다"
                : ScoutHintIdle;
            Refresh();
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

        private void OnFireClicked()
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            // 이미 정해 둔 칸이 있으면 버튼은 명령을 거둔다
            if (!pickingFire && tribe != null && tribe.Orders.HasFireTarget && bandOrderSystem != null)
            {
                bandOrderSystem.CancelFireOrder(tribe);
                fireHint.text = "불 놓기를 거두었다";
                RefreshFireButton(tribe);
                return;
            }

            SetPicking(false);
            moveHint.text = MoveHintIdle;
            pickingClear = false;
            RefreshClearButton(tribe);
            pickingFire = !pickingFire;
            fireHint.text = pickingFire ? FireHintPicking : FireHintIdle;
            RefreshFireButton(tribe);
        }

        private void RefreshFireButton(Tribe tribe)
        {
            bool ordered = tribe != null && tribe.Orders != null && tribe.Orders.HasFireTarget;
            fireButton.color = pickingFire || ordered ? UITheme.ToggleActive : UITheme.ButtonNormal;
            fireLabel.text = pickingFire ? "자리 고르는 중" : ordered ? "불 놓기 거두기" : "불 놓기";
        }

        private void UpdateFirePicking()
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                pickingFire = false;
                fireHint.text = FireHintIdle;
                RefreshFireButton(tribe);
                return;
            }

            if (!Input.GetMouseButtonDown(0) || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            cam = cam != null ? cam : Camera.main;

            if (tribe == null || cam == null)
            {
                return;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            OrderFire(tribe, new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y)));
        }

        /// <summary>플레이어 부족에게 그 칸에 불을 놓으라고 명령한다.</summary>
        public bool OrderFire(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryOrderFire(tribe, target, out reason))
            {
                fireHint.text = reason ?? "지금은 불을 놓을 수 없다";
                return false;
            }

            pickingFire = false;
            fireHint.text = "불을 놓을 자리를 정했다 — 한 사람이 그리로 간다";
            RefreshFireButton(tribe);
            return true;
        }

        private void OnClearClicked()
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            // 이미 정해 둔 자리가 있으면 버튼은 명령을 거둔다
            if (!pickingClear && tribe != null && tribe.Orders.HasClearTarget && bandOrderSystem != null)
            {
                bandOrderSystem.CancelClearOrder(tribe);
                fireHint.text = "개간을 거두었다 — 벤 자리는 그대로 남는다";
                RefreshClearButton(tribe);
                return;
            }

            SetPicking(false);
            moveHint.text = MoveHintIdle;
            pickingFire = false;
            RefreshFireButton(tribe);
            pickingClear = !pickingClear;
            fireHint.text = pickingClear ? ClearHintPicking : LandHintIdle;
            RefreshClearButton(tribe);
        }

        private void RefreshClearButton(Tribe tribe)
        {
            bool ordered = tribe != null && tribe.Orders != null && tribe.Orders.HasClearTarget;
            clearButton.color = pickingClear || ordered ? UITheme.ToggleActive : UITheme.ButtonNormal;
            clearLabel.text = pickingClear ? "자리 고르는 중" : ordered ? "개간 거두기" : "개간";
        }

        private void UpdateClearPicking()
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                pickingClear = false;
                fireHint.text = LandHintIdle;
                RefreshClearButton(tribe);
                return;
            }

            if (!Input.GetMouseButtonDown(0) || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            cam = cam != null ? cam : Camera.main;

            if (tribe == null || cam == null)
            {
                return;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            OrderClear(tribe, new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y)));
        }

        /// <summary>플레이어 부족에게 그 자리 둘레의 나무를 베어 풀밭으로 열라고 명령한다.</summary>
        public bool OrderClear(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryOrderClear(tribe, target, out reason))
            {
                fireHint.text = reason ?? "지금은 개간할 수 없다";
                return false;
            }

            pickingClear = false;
            fireHint.text = "개간할 자리를 정했다 — 사람들이 가서 나무를 벤다";
            RefreshClearButton(tribe);
            return true;
        }

        private void OnMoveClicked()
        {
            pickingFire = false;
            pickingClear = false;
            fireHint.text = FireHintIdle;
            RefreshFireButton(tribeManager != null ? tribeManager.GetPlayerTribe() : null);
            RefreshClearButton(tribeManager != null ? tribeManager.GetPlayerTribe() : null);
            SetPicking(!pickingSite);
            moveHint.text = pickingSite ? MoveHintPicking : MoveHintIdle;
        }

        private void SetPicking(bool picking)
        {
            pickingSite = picking;
            moveButton.color = picking ? UITheme.ToggleActive : UITheme.ButtonNormal;
            moveLabel.text = picking ? "자리 고르는 중" : "터 옮기기";
        }

        /// <summary>자리 고르기: 지도의 칸을 왼쪽 클릭하면 그 칸으로 터를 옮긴다. 못 가는 자리면 이유를 보여 주고 계속 고른다.</summary>
        private void UpdateSitePicking()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                SetPicking(false);
                moveHint.text = MoveHintIdle;
                return;
            }

            if (!Input.GetMouseButtonDown(0) || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
            cam = cam != null ? cam : Camera.main;

            if (tribe == null || bandOrderSystem == null || cam == null)
            {
                return;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2Int target = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
            OrderMove(tribe, target);
        }

        /// <summary>플레이어 부족의 터를 그 칸으로 옮기라고 명령한다. 성소(플레이어의 시야 근원)도 새 터로 간다.</summary>
        public bool OrderMove(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryMoveSettlement(tribe, target, out reason))
            {
                moveHint.text = reason ?? "지금은 옮길 수 없다";
                return false;
            }

            if (godManager != null && tribe.IsPlayerControlled)
            {
                godManager.SetSanctum(target);
            }

            SetPicking(false);
            moveHint.text = "새 터로 옮긴다 — 사람들이 걸어서 모인다";
            return true;
        }

        private void SetVisible(bool visible)
        {
            // 자기 오브젝트는 켜 둔다(Update가 멈추지 않게)
            UITheme.SetPanelVisible(background, visible);
            content.SetActive(visible);

            if (!visible && pickingSite)
            {
                SetPicking(false);
            }

            if (!visible)
            {
                pickingFire = false;
                pickingClear = false;
            }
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

            // 터
            Text siteTitle = CreateText(contentRect, "SiteTitle", new Vector2(12f, -100f), new Vector2(120f, 22f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            siteTitle.fontSize = UITheme.BodySize + 1;
            siteTitle.text = "무리 명령 · 터";

            GameObject move = new GameObject("MoveButton", typeof(RectTransform));
            move.transform.SetParent(contentRect, false);
            RectTransform moveRect = (RectTransform)move.transform;
            moveRect.anchorMin = new Vector2(0f, 1f);
            moveRect.anchorMax = new Vector2(0f, 1f);
            moveRect.pivot = new Vector2(0f, 1f);
            moveRect.anchoredPosition = new Vector2(Width - 12f - 120f, -98f);
            moveRect.sizeDelta = new Vector2(120f, 28f);
            moveButton = move.AddComponent<Image>();
            UITheme.ApplyButtonStyle(moveButton, UITheme.ButtonNormal);
            UITheme.ButtonBorder(move);
            Button moveUiButton = move.AddComponent<Button>();
            moveUiButton.targetGraphic = moveButton;
            moveUiButton.onClick.AddListener(OnMoveClicked);

            GameObject moveLabelObject = new GameObject("Label", typeof(RectTransform));
            moveLabelObject.transform.SetParent(move.transform, false);
            RectTransform moveLabelRect = (RectTransform)moveLabelObject.transform;
            moveLabelRect.anchorMin = Vector2.zero;
            moveLabelRect.anchorMax = Vector2.one;
            moveLabelRect.offsetMin = Vector2.zero;
            moveLabelRect.offsetMax = Vector2.zero;
            moveLabel = UITheme.StyleText(moveLabelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            moveLabel.fontSize = UITheme.CaptionSize + 1;
            moveLabel.alignment = TextAnchor.MiddleCenter;
            moveLabel.raycastTarget = false;
            moveLabel.text = "터 옮기기";

            moveHint = CreateText(contentRect, "MoveHint", new Vector2(12f, -134f), new Vector2(Width - 24f, 18f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            moveHint.text = MoveHintIdle;

            // 땅에 손대기
            Text landTitle = CreateText(contentRect, "LandTitle", new Vector2(12f, -170f), new Vector2(Width - 24f, 22f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            landTitle.fontSize = UITheme.BodySize + 1;
            landTitle.text = "무리 명령 · 땅에 손대기";

            GameObject fire = new GameObject("FireButton", typeof(RectTransform));
            fire.transform.SetParent(contentRect, false);
            RectTransform fireRect = (RectTransform)fire.transform;
            fireRect.anchorMin = new Vector2(0f, 1f);
            fireRect.anchorMax = new Vector2(0f, 1f);
            fireRect.pivot = new Vector2(0f, 1f);
            fireRect.anchoredPosition = new Vector2(Width * 0.5f + 4f, -198f);
            fireRect.sizeDelta = new Vector2(Width * 0.5f - 16f, 28f);
            fireButton = fire.AddComponent<Image>();
            UITheme.ApplyButtonStyle(fireButton, UITheme.ButtonNormal);
            UITheme.ButtonBorder(fire);
            Button fireUiButton = fire.AddComponent<Button>();
            fireUiButton.targetGraphic = fireButton;
            fireUiButton.onClick.AddListener(OnFireClicked);

            GameObject fireLabelObject = new GameObject("Label", typeof(RectTransform));
            fireLabelObject.transform.SetParent(fire.transform, false);
            RectTransform fireLabelRect = (RectTransform)fireLabelObject.transform;
            fireLabelRect.anchorMin = Vector2.zero;
            fireLabelRect.anchorMax = Vector2.one;
            fireLabelRect.offsetMin = Vector2.zero;
            fireLabelRect.offsetMax = Vector2.zero;
            fireLabel = UITheme.StyleText(fireLabelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            fireLabel.fontSize = UITheme.CaptionSize + 1;
            fireLabel.alignment = TextAnchor.MiddleCenter;
            fireLabel.raycastTarget = false;
            fireLabel.text = "불 놓기";

            GameObject clear = new GameObject("ClearButton", typeof(RectTransform));
            clear.transform.SetParent(contentRect, false);
            RectTransform clearRect = (RectTransform)clear.transform;
            clearRect.anchorMin = new Vector2(0f, 1f);
            clearRect.anchorMax = new Vector2(0f, 1f);
            clearRect.pivot = new Vector2(0f, 1f);
            clearRect.anchoredPosition = new Vector2(12f, -198f);
            clearRect.sizeDelta = new Vector2(Width * 0.5f - 16f, 28f);
            clearButton = clear.AddComponent<Image>();
            UITheme.ApplyButtonStyle(clearButton, UITheme.ButtonNormal);
            UITheme.ButtonBorder(clear);
            Button clearUiButton = clear.AddComponent<Button>();
            clearUiButton.targetGraphic = clearButton;
            clearUiButton.onClick.AddListener(OnClearClicked);

            GameObject clearLabelObject = new GameObject("Label", typeof(RectTransform));
            clearLabelObject.transform.SetParent(clear.transform, false);
            RectTransform clearLabelRect = (RectTransform)clearLabelObject.transform;
            clearLabelRect.anchorMin = Vector2.zero;
            clearLabelRect.anchorMax = Vector2.one;
            clearLabelRect.offsetMin = Vector2.zero;
            clearLabelRect.offsetMax = Vector2.zero;
            clearLabel = UITheme.StyleText(clearLabelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            clearLabel.fontSize = UITheme.CaptionSize + 1;
            clearLabel.alignment = TextAnchor.MiddleCenter;
            clearLabel.raycastTarget = false;
            clearLabel.text = "개간";

            fireHint = CreateText(contentRect, "FireHint", new Vector2(12f, -232f), new Vector2(Width - 24f, 18f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            fireHint.text = LandHintIdle;

            // 살피기
            Text scoutTitle = CreateText(contentRect, "ScoutTitle", new Vector2(12f, -270f), new Vector2(150f, 22f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            scoutTitle.fontSize = UITheme.BodySize + 1;
            scoutTitle.text = "무리 명령 · 살피기";

            const float scoutWidth = 31f;
            const float scoutGap = 4f;

            for (int i = 0; i < scoutButtons.Length; i++)
            {
                int direction = i;
                GameObject button = new GameObject("Scout_" + i, typeof(RectTransform));
                button.transform.SetParent(contentRect, false);
                RectTransform rect = (RectTransform)button.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(12f + i * (scoutWidth + scoutGap), -296f);
                rect.sizeDelta = new Vector2(scoutWidth, 24f);
                Image image = button.AddComponent<Image>();
                UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
                Button uiButton = button.AddComponent<Button>();
                uiButton.targetGraphic = image;
                uiButton.onClick.AddListener(() => OnScoutClicked(direction));
                scoutButtons[i] = image;

                GameObject labelObject = new GameObject("Label", typeof(RectTransform));
                labelObject.transform.SetParent(button.transform, false);
                RectTransform labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                Text label = UITheme.StyleText(labelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                label.text = BandOrders.DirectionNames[i];
            }

            scoutHint = CreateText(contentRect, "ScoutHint", new Vector2(12f, -324f), new Vector2(Width - 24f, 14f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            scoutHint.text = ScoutHintIdle;

            // 시대
            Text eraTitle = CreateText(contentRect, "EraTitle", new Vector2(12f, -348f), new Vector2(120f, 22f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            eraTitle.fontSize = UITheme.BodySize + 1;
            eraTitle.text = "시대";

            GameObject era = new GameObject("EraButton", typeof(RectTransform));
            era.transform.SetParent(contentRect, false);
            RectTransform eraRect = (RectTransform)era.transform;
            eraRect.anchorMin = new Vector2(0f, 1f);
            eraRect.anchorMax = new Vector2(0f, 1f);
            eraRect.pivot = new Vector2(0f, 1f);
            eraRect.anchoredPosition = new Vector2(Width - 12f - 120f, -346f);
            eraRect.sizeDelta = new Vector2(120f, 28f);
            eraButton = era.AddComponent<Image>();
            UITheme.ApplyButtonStyle(eraButton, UITheme.ButtonNormal);
            UITheme.ButtonBorder(era);
            Button eraUiButton = era.AddComponent<Button>();
            eraUiButton.targetGraphic = eraButton;
            eraUiButton.onClick.AddListener(OnEraClicked);

            GameObject eraLabelObject = new GameObject("Label", typeof(RectTransform));
            eraLabelObject.transform.SetParent(era.transform, false);
            RectTransform eraLabelRect = (RectTransform)eraLabelObject.transform;
            eraLabelRect.anchorMin = Vector2.zero;
            eraLabelRect.anchorMax = Vector2.one;
            eraLabelRect.offsetMin = Vector2.zero;
            eraLabelRect.offsetMax = Vector2.zero;
            Text eraLabel = UITheme.StyleText(eraLabelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            eraLabel.fontSize = UITheme.CaptionSize + 1;
            eraLabel.alignment = TextAnchor.MiddleCenter;
            eraLabel.raycastTarget = false;
            eraLabel.text = "시대를 넘긴다";

            eraHint = CreateText(contentRect, "EraHint", new Vector2(12f, -380f), new Vector2(Width - 24f, 18f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            eraHint.text = EraHintIdle;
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
