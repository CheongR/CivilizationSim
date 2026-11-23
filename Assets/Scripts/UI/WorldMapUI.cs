using System.Text;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 세계 지도 화면 (재설계 계획 3.9 B, R6-3). M 키나 [세계 지도] 버튼으로 열고 닫는다. 열려 있는 동안 시간은 멈춘다.
    /// 육각 타일을 바이옴 색으로 보여 주고, 모르는 타일은 가린다(멀리서 본 타일은 색만, 살핀 타일은 자세히).
    /// 타일을 누르면 오른쪽에 그 땅에 대해 아는 것을 말로 보여 준다 — 숫자와 점수는 보여 주지 않는다.
    /// 지금 사는 땅과 맞닿은 타일에는 [살피러 보낸다], 살핀 타일에는 [모두 떠난다]·[일부만 떠난다]를 내릴 수 있다(WorldMapSystem).
    /// 빈 오브젝트 하나에 붙이면 스스로 자리를 잡고 내용을 코드로 만든다.
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        [SerializeField] private WorldMapSystem worldMapSystem;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private SimulationClock clock;
        [Tooltip("육각 타일 하나의 너비(픽셀).")]
        [SerializeField, Min(8f)] private float hexWidth = 40f;
        [Tooltip("바이옴 색 — 바다, 얼음땅, 언 들, 침엽수림, 온대림, 초원, 사막, 사바나, 열대림 순서(임시값).")]
        [SerializeField] private Color[] biomeColors =
        {
            new Color(0.16f, 0.3f, 0.5f), new Color(0.88f, 0.92f, 0.95f), new Color(0.62f, 0.68f, 0.62f),
            new Color(0.2f, 0.4f, 0.34f), new Color(0.24f, 0.52f, 0.26f), new Color(0.62f, 0.68f, 0.34f),
            new Color(0.84f, 0.74f, 0.5f), new Color(0.74f, 0.66f, 0.3f), new Color(0.1f, 0.42f, 0.2f),
        };
        [SerializeField] private Color unknownColor = new Color(0.07f, 0.08f, 0.1f);
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        private const string HoldKey = "WorldMap";
        private const float InfoWidth = 300f;

        private static readonly string[] BiomeNames = { "바다", "얼음땅", "언 들", "침엽수림", "숲", "초원", "사막", "성긴 숲과 풀밭", "짙은 숲" };
        private static readonly string[] BedrockNames = { "화강암", "석회암", "화산암", "퇴적암" };

        private GameObject panel;
        private Image[] tiles;
        private Text[] marks;
        private Text infoText;
        private Text statusText;
        private Image scoutButton;
        private Image migrateButton;
        private Image splitButton;
        private Image selectionRing;
        private Sprite hexSprite;
        private int selected = -1;
        private bool open;
        private float refreshTimer;
        private readonly StringBuilder builder = new StringBuilder();

        public bool IsOpen => open;
        public int SelectedTile => selected;

        private void Awake()
        {
            worldMapSystem = worldMapSystem != null ? worldMapSystem : FindAnyObjectByType<WorldMapSystem>();
            timeControl = timeControl != null ? timeControl : FindAnyObjectByType<TimeControl>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            BuildOpenButton();
        }

        private void OnDisable()
        {
            if (open && timeControl != null)
            {
                timeControl.RemoveHold(HoldKey);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M) || (open && Input.GetKeyDown(KeyCode.Escape)))
            {
                SetOpen(!open);
            }

            if (!open)
            {
                return;
            }

            refreshTimer -= Time.unscaledDeltaTime;

            if (refreshTimer <= 0f)
            {
                refreshTimer = refreshInterval;
                Refresh();
            }
        }

        /// <summary>세계 지도를 열거나 닫는다. 세계가 아직 없거나 플레이어 부족이 없으면 열리지 않는다.</summary>
        public void SetOpen(bool value)
        {
            if (value && (!WorldSession.HasWorld || tribeManager == null || tribeManager.GetPlayerTribe() == null))
            {
                return;
            }

            if (value == open)
            {
                return;
            }

            open = value;

            if (open)
            {
                if (panel == null)
                {
                    BuildPanel();
                }

                timeControl?.AddHold(HoldKey);
                selected = selected < 0 ? WorldSession.CurrentTile : selected;
                Refresh();
            }
            else
            {
                timeControl?.RemoveHold(HoldKey);
            }

            if (panel != null)
            {
                panel.SetActive(open);
            }
        }

        /// <summary>타일을 고른다(화면에서 누른 것과 같다).</summary>
        public void Select(int tile)
        {
            selected = tile;
            statusText.text = string.Empty;
            Refresh();
        }

        private void Refresh()
        {
            HexWorld world = WorldSession.World;

            if (world == null || tiles == null)
            {
                return;
            }

            for (int i = 0; i < world.Count; i++)
            {
                byte known = WorldSession.Known[i];
                Color color = known == WorldSession.Unknown ? unknownColor : BiomeColor(world.Biome[i]);

                if (known == WorldSession.Seen)
                {
                    color = Color.Lerp(color, unknownColor, 0.45f); // 멀리서 본 땅은 흐리게
                }
                else if (known == WorldSession.Scouted && world.Terrain[i] == HexTerrain.Mountain)
                {
                    color = Color.Lerp(color, new Color(0.45f, 0.42f, 0.4f), 0.6f);
                }

                tiles[i].color = color;
                marks[i].text = MarkFor(world, i, known);
            }

            if (selected >= 0)
            {
                selectionRing.gameObject.SetActive(true);
                selectionRing.rectTransform.anchoredPosition = tiles[selected].rectTransform.anchoredPosition;
            }
            else
            {
                selectionRing.gameObject.SetActive(false);
            }

            infoText.text = Describe(world, selected);
            RefreshButtons();
        }

        private string MarkFor(HexWorld world, int tile, byte known)
        {
            if (tile == WorldSession.CurrentTile)
            {
                return "◎";
            }

            for (int i = 0; i < WorldSession.LeftBands.Count; i++)
            {
                if (WorldSession.LeftBands[i].Tile == tile && WorldSession.LeftBands[i].Population > 0.0)
                {
                    return "●";
                }
            }

            if (worldMapSystem != null && worldMapSystem.ScoutTile == tile)
            {
                return "…";
            }

            if (known < WorldSession.Scouted)
            {
                return string.Empty;
            }

            return world.Terrain[tile] == HexTerrain.Mountain ? "▲" : world.River[tile] ? "~" : string.Empty;
        }

        private Color BiomeColor(HexBiome biome)
        {
            int index = (int)biome;
            return biomeColors != null && index < biomeColors.Length ? biomeColors[index] : Color.gray;
        }

        /// <summary>그 타일에 대해 아는 것을 말로 적는다. 숫자·점수는 쓰지 않는다.</summary>
        private string Describe(HexWorld world, int tile)
        {
            if (tile < 0)
            {
                return "땅을 누르면 그 땅에 대해 아는 것이 보인다.";
            }

            byte known = WorldSession.Known[tile];
            builder.Clear();

            if (tile == WorldSession.CurrentTile)
            {
                builder.AppendLine(UITheme.Strong("지금 사는 땅"));
            }

            if (known == WorldSession.Unknown)
            {
                builder.AppendLine("아무도 가 보지 않은 땅이다.");
                return builder.ToString();
            }

            builder.AppendLine(UITheme.Strong(BiomeNames[(int)world.Biome[tile]]));

            if (known == WorldSession.Seen)
            {
                builder.AppendLine("멀리서 바라본 땅이다. 살피고 오면 더 알 수 있다.");
                return builder.ToString();
            }

            if (world.Terrain[tile] == HexTerrain.Sea)
            {
                return builder.ToString();
            }

            builder.AppendLine(world.Terrain[tile] == HexTerrain.Mountain ? "높은 산이 솟아 있다."
                : world.Terrain[tile] == HexTerrain.Hill ? "언덕이 이어진다." : "너른 평지다.");

            double temperature = world.TemperatureC[tile];
            builder.AppendLine(temperature < 2.0 ? "몹시 춥다." : temperature < 9.0 ? "춥다." : temperature < 16.0 ? "서늘하다."
                : temperature < 23.0 ? "따뜻하다." : "덥다.");

            if (world.SeasonSwingC[tile] > 14.0)
            {
                builder.AppendLine("여름과 겨울의 차이가 크다.");
            }

            double rain = world.PrecipitationMm[tile];
            builder.AppendLine(rain < 350.0 ? "비가 거의 오지 않는다." : rain < 700.0 ? "메마른 편이다."
                : rain < 1400.0 ? "비가 알맞게 온다." : "비가 많이 온다.");

            if (world.River[tile])
            {
                builder.AppendLine("큰 강이 지난다.");
            }

            builder.AppendLine("땅 밑은 " + BedrockNames[(int)world.Bedrock[tile]] + "이다.");
            builder.AppendLine(RichnessWords(world.Biome[tile]));

            if (clock != null && world.IsDroughtYear(tile, clock.Year))
            {
                builder.AppendLine("올해는 가물었다.");
            }

            bool bandNoted = false;

            for (int i = 0; i < WorldSession.LeftBands.Count; i++)
            {
                WorldSession.LeftBand band = WorldSession.LeftBands[i];

                if (band.Tile == tile)
                {
                    builder.AppendLine(band.Population > 0.0 ? "옛 무리의 사람들이 여기 남아 산다." : "옛 무리가 살던 땅이다. 지금은 아무도 없다.");
                    bandNoted = true;
                }
            }

            // 살다 떠난 땅: 떠날 때 본 모습을 말로만 적는다(무엇을 남겼는지는 돌아가서 지도로 본다)
            if (WorldSession.Memories.TryGetValue(tile, out RegionMemory memory))
            {
                if (!bandNoted)
                {
                    builder.AppendLine("우리가 살다 떠난 땅이다.");
                }

                if (memory.PotentialWoodedTiles > 0 && memory.WoodedTiles < memory.PotentialWoodedTiles * 0.85f)
                {
                    builder.AppendLine("떠날 때 숲이 성겨져 있었다.");
                }
            }

            return builder.ToString();
        }

        /// <summary>살핀 사람들이 본 대로의 어림 — 말로만 적는다(확인 목록: 추정 풍부도를 보이는 형태).</summary>
        private static string RichnessWords(HexBiome biome)
        {
            switch (biome)
            {
                case HexBiome.TropicalForest:
                case HexBiome.TemperateForest: return "열매와 나무가 넉넉해 보인다.";
                case HexBiome.Savanna:
                case HexBiome.Grassland: return "풀이 넓게 펼쳐져 있다. 나무와 열매는 드물어 보인다.";
                case HexBiome.Taiga: return "나무는 많지만 겨울이 길어 먹을 것이 빠듯해 보인다.";
                case HexBiome.Tundra:
                case HexBiome.Desert: return "먹을 것이 드물어 보인다.";
                default: return "사람이 살기 어려워 보인다.";
            }
        }

        private void RefreshButtons()
        {
            bool canScout = worldMapSystem != null && worldMapSystem.CanScout(selected, out _);
            bool canMigrate = worldMapSystem != null && worldMapSystem.CanMigrate(selected, false, out _);
            bool canSplit = worldMapSystem != null && worldMapSystem.CanMigrate(selected, true, out _);
            scoutButton.color = canScout ? UITheme.ButtonNormal : UITheme.ButtonLocked;
            migrateButton.color = canMigrate ? UITheme.ButtonNormal : UITheme.ButtonLocked;
            splitButton.color = canSplit ? UITheme.ButtonNormal : UITheme.ButtonLocked;

            if (worldMapSystem != null && worldMapSystem.ScoutTile >= 0 && string.IsNullOrEmpty(statusText.text))
            {
                statusText.text = "살피러 간 이들이 길 위에 있다.";
            }
        }

        private void OnScoutClicked()
        {
            string reason = null;
            bool ok = worldMapSystem != null && worldMapSystem.TryScout(selected, out reason);
            statusText.text = ok ? "몇 사람이 그 땅을 살피러 떠났다. 며칠 뒤에 돌아온다." : reason ?? "지금은 보낼 수 없다";
            Refresh();
        }

        private void OnMigrateClicked(bool split)
        {
            string reason = null;

            if (worldMapSystem == null || !worldMapSystem.CanMigrate(selected, split, out reason))
            {
                statusText.text = reason ?? "지금은 떠날 수 없다";
                return;
            }

            // 떠나면 씬을 다시 연다 — 멈춤을 먼저 푼다
            timeControl?.RemoveHold(HoldKey);
            open = false;
            worldMapSystem.TryMigrate(selected, split, out _);
        }

        private void BuildOpenButton()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            GameObject button = CreateButton(root, "OpenButton", "세계 지도 (M)", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(16f + UITheme.Style.minimapSize + 24f + UITheme.PanelGap + 300f + UITheme.PanelGap, 16f), new Vector2(120f, 30f), () => SetOpen(!open));
            button.GetComponent<RectTransform>().pivot = Vector2.zero;
        }

        private void BuildPanel()
        {
            HexWorld world = WorldSession.World;
            float hexHeight = hexWidth * 1.1547f;
            float mapWidth = (world.Width + 0.5f) * hexWidth;
            float mapHeight = (world.Height - 1) * hexHeight * 0.75f + hexHeight;
            float pad = 16f;

            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            RectTransform panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(mapWidth + InfoWidth + pad * 3f, mapHeight + pad * 2f + 34f);
            UITheme.ApplyPanelStyle(panel, UITheme.ModalFill);

            Text title = CreateText(panelRect, "Title", new Vector2(pad, -10f), new Vector2(400f, 26f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            title.text = "세계 지도";

            GameObject map = new GameObject("Map", typeof(RectTransform));
            map.transform.SetParent(panelRect, false);
            RectTransform mapRect = (RectTransform)map.transform;
            mapRect.anchorMin = new Vector2(0f, 0f);
            mapRect.anchorMax = new Vector2(0f, 0f);
            mapRect.pivot = new Vector2(0f, 0f);
            mapRect.anchoredPosition = new Vector2(pad, pad);
            mapRect.sizeDelta = new Vector2(mapWidth, mapHeight);

            hexSprite = CreateHexSprite(64);
            tiles = new Image[world.Count];
            marks = new Text[world.Count];

            for (int i = 0; i < world.Count; i++)
            {
                int tile = i;
                int x = world.X(i);
                int y = world.Y(i);
                GameObject go = new GameObject("Hex_" + x + "_" + y, typeof(RectTransform));
                go.transform.SetParent(mapRect, false);
                RectTransform rect = (RectTransform)go.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2((x + ((y & 1) == 0 ? 0.5f : 1f)) * hexWidth, y * hexHeight * 0.75f + hexHeight * 0.5f);
                rect.sizeDelta = new Vector2(hexWidth - 1f, hexHeight - 1f);
                Image image = go.AddComponent<Image>();
                image.sprite = hexSprite;
                image.alphaHitTestMinimumThreshold = 0.5f;
                Button button = go.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => Select(tile));
                tiles[i] = image;

                Text mark = CreateText(rect, "Mark", Vector2.zero, Vector2.zero, UITheme.TextRole.Value, TextAnchor.MiddleCenter);
                RectTransform markRect = mark.rectTransform;
                markRect.anchorMin = Vector2.zero;
                markRect.anchorMax = Vector2.one;
                markRect.pivot = new Vector2(0.5f, 0.5f);
                markRect.offsetMin = Vector2.zero;
                markRect.offsetMax = Vector2.zero;
                mark.fontSize = Mathf.RoundToInt(hexWidth * 0.42f);
                marks[i] = mark;
            }

            GameObject ring = new GameObject("Selection", typeof(RectTransform));
            ring.transform.SetParent(mapRect, false);
            RectTransform ringRect = (RectTransform)ring.transform;
            ringRect.anchorMin = Vector2.zero;
            ringRect.anchorMax = Vector2.zero;
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.sizeDelta = new Vector2(hexWidth + 5f, hexHeight + 5f);
            selectionRing = ring.AddComponent<Image>();
            selectionRing.sprite = CreateHexSprite(64, 0.82f);
            selectionRing.color = new Color(1f, 0.95f, 0.7f, 0.95f);
            selectionRing.raycastTarget = false;

            float infoX = pad * 2f + mapWidth;
            infoText = CreateText(panelRect, "Info", new Vector2(infoX, -44f), new Vector2(InfoWidth, mapHeight - 190f), UITheme.TextRole.Body, TextAnchor.UpperLeft);
            infoText.supportRichText = true;
            infoText.lineSpacing = 1.35f;

            float buttonY = pad + 110f;
            scoutButton = CreateButton(panelRect, "Scout", "살피러 보낸다", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(infoX, buttonY + 72f), new Vector2(InfoWidth, 30f), OnScoutClicked).GetComponent<Image>();
            migrateButton = CreateButton(panelRect, "Migrate", "모두 이 땅으로 떠난다", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(infoX, buttonY + 36f), new Vector2(InfoWidth, 30f), () => OnMigrateClicked(false)).GetComponent<Image>();
            splitButton = CreateButton(panelRect, "Split", "일부만 이 땅으로 떠난다", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(infoX, buttonY), new Vector2(InfoWidth, 30f), () => OnMigrateClicked(true)).GetComponent<Image>();

            statusText = CreateText(panelRect, "Status", new Vector2(infoX, -(mapHeight + 34f - 96f)), new Vector2(InfoWidth, 60f), UITheme.TextRole.Caption, TextAnchor.UpperLeft);
            Text hint = CreateText(panelRect, "Hint", new Vector2(infoX, -(mapHeight + 34f - 28f)), new Vector2(InfoWidth, 40f), UITheme.TextRole.Caption, TextAnchor.UpperLeft);
            hint.text = "◎ 지금 사는 땅   ● 남은 갈래\n떠나면 지은 것은 두고 간다.  M · Esc: 닫기";
        }

        private GameObject CreateButton(RectTransform parent, string name, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            UITheme.ButtonBorder(go);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(go.transform, false);
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Text text = UITheme.StyleText(labelObject.AddComponent<Text>(), UITheme.TextRole.Caption);
            text.fontSize = UITheme.CaptionSize + 1;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = label;
            return go;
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

        /// <summary>뾰족한 쪽이 위인 육각형 스프라이트. inner가 0보다 크면 가운데를 비운 테두리가 된다.</summary>
        private static Sprite CreateHexSprite(int size, float inner = 0f)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 너비 1, 높이 1.1547인 육각형을 정사각 텍스처에 맞춰 넣는다(스프라이트가 그 비율로 늘어난다)
                    float px = Mathf.Abs((x + 0.5f - half) / half);
                    float py = Mathf.Abs((y + 0.5f - half) / half);
                    bool inside = px <= 1f && py <= 1f - 0.5f * px;
                    bool hollow = inner > 0f && px <= inner && py <= (1f - 0.5f * px / inner) * inner;
                    byte alpha = inside && !hollow ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
