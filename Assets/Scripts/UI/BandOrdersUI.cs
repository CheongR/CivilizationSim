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
    /// - 개간: [개간]을 누른 뒤 지도에서 자리를 왼쪽 클릭한다. 그 둘레의 나무를 사람들이 베어 풀밭으로 연다.
    /// 빈 오브젝트 하나에 붙이면 화면 아래 가운데에 가로 바로 자리를 잡고 내용을 코드로 만든다. 설명 글은 맨 아래 한 줄만 쓴다.
    /// 빙의·꿈 같은 개입 바(GodUI)는 이 바 위에 접어 두고 [권능] 버튼으로 연다.
    /// </summary>
    public class BandOrdersUI : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;
        [SerializeField] private EraTransition eraTransition;
        [SerializeField] private BandOrderSystem bandOrderSystem;
        [SerializeField] private GodManager godManager;
        [SerializeField] private GodUI godUI;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private UrgentEventSystem urgentEventSystem;
        [Tooltip("알림 글이 맨 아래 줄에 머무는 시간(초, 멈춘 동안에도 흐른다).")]
        [SerializeField, Min(1f)] private float hintSeconds = 6f;

        private const float Width = 900f;
        private const float PanelHeight = 126f;
        private const float ControlTop = -30f;
        private const float ControlHeight = 62f;
        private const string IdleHint = "무리에게 이른다 — 누가 할지는 사람들이 정한다";
        private const string FireHintPicking = "불을 놓을 자리를 지도에서 누른다 (Esc: 취소)";
        private const string ClearHintPicking = "나무를 베어 열 자리를 지도에서 누른다 (Esc: 취소)";
        private const string MoveHintPicking = "옮길 자리를 지도에서 누른다 — 지은 것은 두고 간다 (Esc: 취소)";

        private enum Picking { None, Site, Fire, Clear }

        private Image background;
        private GameObject content;
        private Text stateText;
        private Text hintText;
        private float hintTimer;
        private readonly Image[] leanButtons = new Image[BandOrders.LeanSteps];
        private readonly Image[] scoutButtons = new Image[8];
        private float refreshTimer;
        private Image moveButton;
        private Text moveLabel;
        private Image fireButton;
        private Text fireLabel;
        private Image clearButton;
        private Text clearLabel;
        private Image eraButton;
        private Text eraLabel;
        private Image powerButton;
        private GameObject notice;
        private Text noticeText;
        private Picking picking;
        private bool powersShown;
        private Camera cam;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            bandOrderSystem = bandOrderSystem != null ? bandOrderSystem : FindAnyObjectByType<BandOrderSystem>();
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            eraTransition = eraTransition != null ? eraTransition : FindAnyObjectByType<EraTransition>();
            godUI = godUI != null ? godUI : FindAnyObjectByType<GodUI>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            urgentEventSystem = urgentEventSystem != null ? urgentEventSystem : FindAnyObjectByType<UrgentEventSystem>();
            BuildUi();
            SetVisible(false);
        }

        private void Update()
        {
            if (picking != Picking.None)
            {
                UpdatePicking();
            }

            // 멈춘 동안에도 명령을 바꿀 수 있어야 해서 unscaled 시간으로 갱신한다
            if (hintTimer > 0f)
            {
                hintTimer -= Time.unscaledDeltaTime;

                if (hintTimer <= 0f && picking == Picking.None)
                {
                    hintText.text = IdleHint;
                }
            }

            refreshTimer -= Time.unscaledDeltaTime;

            if (refreshTimer > 0f)
            {
                return;
            }

            refreshTimer = refreshInterval;
            Refresh();
        }

        private Tribe PlayerTribe => tribeManager != null ? tribeManager.GetPlayerTribe() : null;

        private void Refresh()
        {
            Tribe tribe = PlayerTribe;
            bool visible = tribe != null && tribe.Orders != null;
            SetVisible(visible);

            // 개입 바: 부족을 고르기 전에는 화면 아래에 그대로, 고른 뒤에는 이 바 위에 접어 둔다(깃들어 있는 동안은 보인다)
            if (godUI != null)
            {
                bool possessing = possessionSystem != null && (possessionSystem.IsPossessing || possessionSystem.IsTargeting);
                godUI.SetInterventionDock(visible ? PanelHeight + UITheme.PanelGap : 0f, !visible || powersShown || possessing);
            }

            // 게임이 멈춘 까닭(계절이 바뀜, 열매가 바닥남 등)을 화면 위쪽 가운데에 알린다
            string reason = visible && urgentEventSystem != null ? urgentEventSystem.ActiveReason : null;
            notice.SetActive(reason != null);

            if (reason != null)
            {
                noticeText.text = reason + "  " + UITheme.Small("멈춤 · Space로 계속");
            }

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

            for (int i = 0; i < scoutButtons.Length; i++)
            {
                scoutButtons[i].color = i == tribe.Orders.ScoutDirection ? UITheme.ToggleActive : UITheme.ButtonNormal;
            }

            bool fireOrdered = tribe.Orders.HasFireTarget;
            bool clearOrdered = tribe.Orders.HasClearTarget;
            moveButton.color = picking == Picking.Site ? UITheme.ToggleActive : UITheme.ButtonNormal;
            moveLabel.text = picking == Picking.Site ? "자리 고르기" : "터 옮기기";
            fireButton.color = picking == Picking.Fire || fireOrdered ? UITheme.ToggleActive : UITheme.ButtonNormal;
            fireLabel.text = picking == Picking.Fire ? "자리 고르기" : fireOrdered ? "불 거두기" : "불 놓기";
            clearButton.color = picking == Picking.Clear || clearOrdered ? UITheme.ToggleActive : UITheme.ButtonNormal;
            clearLabel.text = picking == Picking.Clear ? "자리 고르기" : clearOrdered ? "개간 거두기" : "개간";
            powerButton.color = godUI != null && godUI.IsInterventionBarShown ? UITheme.ToggleActive : UITheme.ButtonNormal;

            bool skipping = eraTransition != null && eraTransition.IsSkipping;
            eraButton.color = skipping ? UITheme.ToggleActive : UITheme.ButtonNormal;
            eraLabel.text = skipping ? eraTransition.YearsDone + "해째" : "시대 넘기기";
        }

        /// <summary>맨 아래 줄에 한 줄 알린다. 잠시 뒤 평소 문구로 돌아간다.</summary>
        private void Say(string message)
        {
            hintText.text = string.IsNullOrEmpty(message) ? IdleHint : message;
            hintTimer = hintSeconds;
        }

        private void SetPicking(Picking mode)
        {
            picking = mode;

            switch (mode)
            {
                case Picking.Site: hintText.text = MoveHintPicking; break;
                case Picking.Fire: hintText.text = FireHintPicking; break;
                case Picking.Clear: hintText.text = ClearHintPicking; break;
                default: hintText.text = IdleHint; break;
            }

            hintTimer = 0f;
            refreshTimer = 0f;
        }

        private void OnEraClicked()
        {
            string reason = null;

            if (eraTransition == null || !eraTransition.TrySkip(out reason))
            {
                Say(reason ?? "지금은 넘길 수 없다");
                return;
            }

            SetPicking(Picking.None);
            Say("해가 지나간다 — 이 터에 남긴 것이 어떻게 되었는지는 지도에서 찾는다");
        }

        /// <summary>살피기: 다음 정찰꾼을 보낼 방향을 정한다. 같은 방향을 다시 누르면 거둔다.</summary>
        private void OnScoutClicked(int direction)
        {
            Tribe tribe = PlayerTribe;

            if (tribe == null || tribe.Orders == null)
            {
                return;
            }

            tribe.Orders.ScoutDirection = tribe.Orders.ScoutDirection == direction ? -1 : direction;
            Say(tribe.Orders.ScoutDirection >= 0
                ? BandOrders.DirectionNames[direction] + "쪽을 살피라고 일렀다 — 다음 아침에 한 사람이 떠난다"
                : "살피기를 거두었다");
            refreshTimer = 0f;
        }

        private void OnLeanClicked(int index)
        {
            Tribe tribe = PlayerTribe;

            if (tribe == null || tribe.Orders == null)
            {
                return;
            }

            tribe.Orders.SetHuntLean(index + BandOrders.LeanMin);
            Say(BandOrders.LeanName(tribe.Orders.HuntLean) + " — 사냥에 기댈수록 사냥패가 자주, 여럿이 떠난다");
            refreshTimer = 0f;
        }

        private void OnFireClicked()
        {
            Tribe tribe = PlayerTribe;

            // 이미 정해 둔 칸이 있으면 버튼은 명령을 거둔다
            if (picking != Picking.Fire && tribe != null && tribe.Orders.HasFireTarget && bandOrderSystem != null)
            {
                bandOrderSystem.CancelFireOrder(tribe);
                Say("불 놓기를 거두었다");
                refreshTimer = 0f;
                return;
            }

            SetPicking(picking == Picking.Fire ? Picking.None : Picking.Fire);
        }

        private void OnClearClicked()
        {
            Tribe tribe = PlayerTribe;

            if (picking != Picking.Clear && tribe != null && tribe.Orders.HasClearTarget && bandOrderSystem != null)
            {
                bandOrderSystem.CancelClearOrder(tribe);
                Say("개간을 거두었다 — 벤 자리는 그대로 남는다");
                refreshTimer = 0f;
                return;
            }

            SetPicking(picking == Picking.Clear ? Picking.None : Picking.Clear);
        }

        private void OnMoveClicked()
        {
            SetPicking(picking == Picking.Site ? Picking.None : Picking.Site);
        }

        private void OnPowerClicked()
        {
            powersShown = !powersShown;
            refreshTimer = 0f;
        }

        /// <summary>자리 고르기: 지도의 칸을 왼쪽 클릭하면 그 칸에 명령한다. 안 되는 자리면 이유를 보여 주고 계속 고른다.</summary>
        private void UpdatePicking()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                SetPicking(Picking.None);
                return;
            }

            if (!Input.GetMouseButtonDown(0) || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            Tribe tribe = PlayerTribe;
            cam = cam != null ? cam : Camera.main;

            if (tribe == null || cam == null)
            {
                return;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2Int target = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

            switch (picking)
            {
                case Picking.Site: OrderMove(tribe, target); break;
                case Picking.Fire: OrderFire(tribe, target); break;
                case Picking.Clear: OrderClear(tribe, target); break;
            }
        }

        /// <summary>플레이어 부족에게 그 칸에 불을 놓으라고 명령한다.</summary>
        public bool OrderFire(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryOrderFire(tribe, target, out reason))
            {
                hintText.text = reason ?? "지금은 불을 놓을 수 없다";
                return false;
            }

            picking = Picking.None;
            Say("불을 놓을 자리를 정했다 — 한 사람이 그리로 간다");
            refreshTimer = 0f;
            return true;
        }

        /// <summary>플레이어 부족에게 그 자리 둘레의 나무를 베어 풀밭으로 열라고 명령한다.</summary>
        public bool OrderClear(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryOrderClear(tribe, target, out reason))
            {
                hintText.text = reason ?? "지금은 개간할 수 없다";
                return false;
            }

            picking = Picking.None;
            Say("개간할 자리를 정했다 — 사람들이 가서 나무를 벤다");
            refreshTimer = 0f;
            return true;
        }

        /// <summary>플레이어 부족의 터를 그 칸으로 옮기라고 명령한다. 성소(플레이어의 시야 근원)도 새 터로 간다.</summary>
        public bool OrderMove(Tribe tribe, Vector2Int target)
        {
            string reason = null;

            if (bandOrderSystem == null || !bandOrderSystem.TryMoveSettlement(tribe, target, out reason))
            {
                hintText.text = reason ?? "지금은 옮길 수 없다";
                return false;
            }

            if (godManager != null && tribe.IsPlayerControlled)
            {
                godManager.SetSanctum(target);
            }

            picking = Picking.None;
            Say("새 터로 옮긴다 — 사람들이 걸어서 모인다");
            refreshTimer = 0f;
            return true;
        }

        private void SetVisible(bool visible)
        {
            // 자기 오브젝트는 켜 둔다(Update가 멈추지 않게)
            UITheme.SetPanelVisible(background, visible);
            content.SetActive(visible);

            if (!visible && picking != Picking.None)
            {
                picking = Picking.None;
            }
        }

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(0.5f, 0f);
            root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, UITheme.ScreenEdge);
            root.sizeDelta = new Vector2(Width, PanelHeight);
            background = UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

            content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(root, false);
            RectTransform contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            float x = 14f;

            // 의존: 열매 ▢▢▢▢▢ 화살
            Text leanTitle = CreateText(contentRect, "LeanTitle", new Vector2(x, -7f), new Vector2(60f, 20f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            leanTitle.text = "의존";
            stateText = CreateText(contentRect, "State", new Vector2(x + 60f, -7f), new Vector2(190f, 20f), UITheme.TextRole.Value, TextAnchor.MiddleRight);
            stateText.fontSize = UITheme.BodySize;
            CreateIcon(contentRect, "Gather", UIIcons.Berry, new Vector2(x, ControlTop - 17f), 28f);
            const float leanWidth = 34f;
            const float leanGap = 4f;

            for (int i = 0; i < leanButtons.Length; i++)
            {
                int index = i;
                leanButtons[i] = CreateButton(contentRect, "Lean_" + i, new Vector2(x + 36f + i * (leanWidth + leanGap), ControlTop - 13f),
                    new Vector2(leanWidth, 36f), null, null, () => OnLeanClicked(index), out _);
            }

            CreateIcon(contentRect, "Hunt", UIIcons.Arrow, new Vector2(x + 36f + leanButtons.Length * (leanWidth + leanGap) + 2f, ControlTop - 17f), 28f);
            x += 250f;
            CreateDivider(contentRect, x + 6f);
            x += 12f;

            // 터
            CreateSectionTitle(contentRect, "터", x);
            moveButton = CreateButton(contentRect, "MoveButton", new Vector2(x, ControlTop), new Vector2(110f, ControlHeight), UIIcons.Camp, "터 옮기기", OnMoveClicked, out moveLabel);
            x += 110f;
            CreateDivider(contentRect, x + 6f);
            x += 12f;

            // 땅에 손대기
            CreateSectionTitle(contentRect, "땅에 손대기", x);
            clearButton = CreateButton(contentRect, "ClearButton", new Vector2(x, ControlTop), new Vector2(84f, ControlHeight), UIIcons.Axe, "개간", OnClearClicked, out clearLabel);
            fireButton = CreateButton(contentRect, "FireButton", new Vector2(x + 90f, ControlTop), new Vector2(84f, ControlHeight), UIIcons.Flame, "불 놓기", OnFireClicked, out fireLabel);
            x += 174f;
            CreateDivider(contentRect, x + 6f);
            x += 12f;

            // 살피기: 여덟 방향을 나침반 모양으로(가운데는 터)
            CreateSectionTitle(contentRect, "살피기", x);
            // BandOrders 방향 순서: 0 동, 1 북동, 2 북, 3 북서, 4 서, 5 남서, 6 남, 7 남동
            int[] column = { 2, 2, 1, 0, 0, 0, 1, 2 };
            int[] row = { 1, 0, 0, 0, 1, 2, 2, 2 };
            const float cell = 30f;
            const float cellHeight = 20f;

            for (int i = 0; i < scoutButtons.Length; i++)
            {
                int direction = i;
                scoutButtons[i] = CreateButton(contentRect, "Scout_" + i, new Vector2(x + column[i] * (cell + 1f), ControlTop - row[i] * (cellHeight + 1f)),
                    new Vector2(cell, cellHeight), null, BandOrders.DirectionNames[i], () => OnScoutClicked(direction), out Text label);
                label.fontSize = UITheme.CaptionSize - 1;
            }

            CreateIcon(contentRect, "ScoutCenter", UIIcons.Compass, new Vector2(x + cell + 1f + 6f, ControlTop - cellHeight - 2f), 18f);
            x += 3f * (cell + 1f);
            CreateDivider(contentRect, x + 6f);
            x += 12f;

            // 시대
            CreateSectionTitle(contentRect, "시대", x);
            eraButton = CreateButton(contentRect, "EraButton", new Vector2(x, ControlTop), new Vector2(96f, ControlHeight), UIIcons.Hourglass, "시대 넘기기", OnEraClicked, out eraLabel);
            x += 96f;
            CreateDivider(contentRect, x + 6f);
            x += 12f;

            // 개입 바 열기(빙의·꿈·가호·신탁)
            CreateSectionTitle(contentRect, "당신", x);
            powerButton = CreateButton(contentRect, "PowerButton", new Vector2(x, ControlTop), new Vector2(Width - 14f - x, ControlHeight), UIIcons.Possession, "권능", OnPowerClicked, out _);

            hintText = CreateText(contentRect, "Hint", new Vector2(14f, -(PanelHeight - 28f)), new Vector2(Width - 28f, 20f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            hintText.text = IdleHint;

            // 멈춘 까닭 알림 — 위 띠 바로 아래 가운데(이 바의 부모 캔버스에 둔다)
            notice = new GameObject("PauseNotice", typeof(RectTransform));
            notice.transform.SetParent(root.parent, false);
            RectTransform noticeRect = (RectTransform)notice.transform;
            noticeRect.anchorMin = new Vector2(0.5f, 1f);
            noticeRect.anchorMax = new Vector2(0.5f, 1f);
            noticeRect.pivot = new Vector2(0.5f, 1f);
            noticeRect.anchoredPosition = new Vector2(0f, -(ResourceBarUI.Height + 14f));
            noticeRect.sizeDelta = new Vector2(620f, 46f);
            UITheme.ApplyPanelStyle(notice, UITheme.HudStripFill);
            GameObject noticeLabel = new GameObject("Label", typeof(RectTransform));
            noticeLabel.transform.SetParent(notice.transform, false);
            RectTransform noticeLabelRect = (RectTransform)noticeLabel.transform;
            noticeLabelRect.anchorMin = Vector2.zero;
            noticeLabelRect.anchorMax = Vector2.one;
            noticeLabelRect.offsetMin = Vector2.zero;
            noticeLabelRect.offsetMax = Vector2.zero;
            noticeText = UITheme.StyleText(noticeLabel.AddComponent<Text>(), UITheme.TextRole.Headline);
            noticeText.alignment = TextAnchor.MiddleCenter;
            noticeText.supportRichText = true;
            noticeText.raycastTarget = false;
            notice.SetActive(false);
        }

        private void CreateSectionTitle(RectTransform parent, string title, float x)
        {
            Text text = CreateText(parent, "Title_" + title, new Vector2(x, -7f), new Vector2(120f, 20f), UITheme.TextRole.Caption, TextAnchor.MiddleLeft);
            text.text = title;
        }

        private void CreateDivider(RectTransform parent, float x)
        {
            GameObject go = new GameObject("Divider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -8f);
            rect.sizeDelta = new Vector2(1f, PanelHeight - 44f);
            Image image = go.AddComponent<Image>();
            image.color = UITheme.PanelBorder;
            image.raycastTarget = false;
        }

        private Image CreateIcon(RectTransform parent, string name, Sprite sprite, Vector2 position, float size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = UITheme.TextPrimary;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>버튼 하나: 아이콘(있으면 위) + 이름(있으면 아래 또는 가운데). 배경 Image를 돌려준다.</summary>
        private Image CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, Sprite icon, string label,
            UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            UITheme.ButtonBorder(go);
            Button button = go.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            labelText = null;

            if (icon != null)
            {
                Image iconImage = CreateIcon(rect, "Icon", icon, new Vector2((size.x - 26f) * 0.5f, -6f), 26f);
                iconImage.color = UITheme.TextStrong;
            }

            if (label != null)
            {
                GameObject labelObject = new GameObject("Label", typeof(RectTransform));
                labelObject.transform.SetParent(go.transform, false);
                RectTransform labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = new Vector2(1f, icon != null ? 0.42f : 1f);
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
                labelText = UITheme.StyleText(labelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
                labelText.color = UITheme.TextPrimary;
                labelText.alignment = TextAnchor.MiddleCenter;
                labelText.raycastTarget = false;
                labelText.text = label;
            }

            return image;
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
