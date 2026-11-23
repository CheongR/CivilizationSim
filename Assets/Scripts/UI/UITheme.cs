using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 코드로 만드는 UI들이 공유하는 디자인 규칙 — 색·글자 크기·여백·둥근 모서리 패널/버튼 스프라이트.
    /// 값은 <see cref="UIStyleConfig"/>(ScriptableObject)에서 읽는다(2026-11-02 "메인 화면 가독성 개선" 5단계 — 예전에는 이 파일의 상수였다).
    /// 씬의 UIStyleProvider가 시작할 때 SetStyle로 연결하고, 연결이 없으면 UIStyleConfig의 기본값을 쓴다.
    ///
    /// 10번 규칙("아트는 로직 완성 후")의 예외 — 사용자가 UI 모양을 명시적으로 요청한 범위 한정 작업이다(2026-10-13, 2026-11-02).
    ///
    /// 패널 모서리가 둥글게 보이는 원리: 흰색 "둥근 사각형 마스크" 스프라이트에 Image.color로 색을 입힌다.
    /// 9-slice(Image.type = Sliced)라 패널 크기가 달라져도 모서리는 안 찌그러진다. 테두리는 같은 모양의 1px 고리를 자식 Image로 겹친다.
    /// </summary>
    public static class UITheme
    {
        // ---------- 디자인 규칙 (Docs/Design/UIControls.md 2.1, 값은 UIStyleConfig) ----------
        // 1. 배경 세 단계 — HudFill(늘 떠 있는 패널) / HudStripFill(위 띠·묶음 머리·큰 알림) / ModalFill(고르기 창·모달). 거의 불투명(글자 뒤로 지형이 비치지 않게).
        // 2. 테두리 1px(PanelBorder) + 모서리 반지름 패널·버튼·칩 세 가지.
        // 3. 글자 여섯 단계 — Headline / Title / Value / Body / Caption / Emphasis(강조 숫자). 한 줄 안에서 섞을 때는 Small()/Strong().
        // 4. 색 — 강조 TextStrong · 본문 TextPrimary · 라벨 TextSecondary · 비활성 TextDisabled.
        //    금빛(TextAccent·DivineBorder)은 신의 권능·믿음·시련처럼 신성한 정보에만. 경고 TextWarning, 위험·감소 Danger/TextDanger/TextLoss, 증가 TextGain —
        //    색만으로 구분하지 않게 항상 부호·문구를 같이 쓴다.
        // 5. 여백 — PanelPadding · RowSpacing · PanelGap · ScreenEdge를 모든 패널이 같이 쓴다.
        // 6. 접기·펼치기 — 문구는 FoldLabel() 하나로(펼쳐지는 방향의 화살표).

        private const string BorderChildName = "__Border";

        private static UIStyleConfig style;
        private static Sprite panelSprite;
        private static Sprite buttonSprite;
        private static Sprite chipSprite;
        private static Sprite panelBorderSprite;
        private static Sprite buttonBorderSprite;
        private static Sprite warningIconSprite;
        private static Font sharedFont;

        public static UIStyleConfig Style => style != null ? style : (style = ScriptableObject.CreateInstance<UIStyleConfig>());

        /// <summary>UIStyleProvider가 부른다. 스프라이트는 새 반지름으로 다시 만든다.</summary>
        public static void SetStyle(UIStyleConfig config)
        {
            style = config;
            panelSprite = null;
            buttonSprite = null;
            chipSprite = null;
            panelBorderSprite = null;
            buttonBorderSprite = null;
        }

        public static Color HudFill => Style.panelBackground;
        public static Color HudStripFill => Style.stripBackground;
        public static Color StripBottomLine => Style.stripBottomLine;
        public static Color ModalFill => Style.modalBackground;
        public static Color PanelBorder => Style.panelBorder;

        public static Color TextStrong => Style.textStrong;
        public static Color TextPrimary => Style.textBody;
        public static Color TextSecondary => Style.textLabel;
        public static Color TextDisabled => Style.textDisabled;
        public static Color TextTitle => Style.textStrong;
        public static Color TextAccent => Style.divineValue; // 신성한 정보 전용 금빛
        public static Color DivineBorder => Style.divineBorder;
        public static Color TextWarning => Style.warning;
        public static Color Danger => Style.danger;
        public static Color TextDanger => Style.dangerText;
        public static Color TextGain => Style.gain;
        public static Color TextLoss => Style.dangerText;

        public static Color ButtonNormal => Style.buttonNormal;
        public static Color ButtonSelected => Style.buttonSelected;
        public static Color ButtonLocked => Style.buttonLocked;
        public static Color ButtonAvailableBorder => Style.buttonAvailableBorder;
        public static Color ToggleActive => Style.toggleActive;
        public static Color ButtonText => Style.textStrong;
        public static Color ButtonTextLocked => Style.textDisabled;

        public static float PanelPadding => Style.panelPadding;
        public static float RowSpacing => Style.rowSpacing;
        public static float PanelGap => Style.panelGap;
        public static float ScreenEdge => Style.screenEdge;

        public static int HeadlineSize => Style.headlineSize;
        public static int TitleSize => Style.titleSize;
        public static int ValueSize => Style.valueSize;
        public static int BodySize => Style.bodySize;
        public static int CaptionSize => Style.captionSize;
        public static int EmphasisSize => Style.emphasisSize;

        public enum TextRole
        {
            Headline, // 잠깐 뜨는 큰 알림·위기 시계·모달 제목 — 굵게, 강조색
            Title,    // 패널 제목 — 굵게, 강조색(신성한 정보 묶음은 호출부가 TextAccent로)
            Value,    // 중요한 수치·이름 — 굵게, 강조색
            Body,     // 본문
            Caption,  // 라벨·보조 — 라벨색
            Emphasis, // 강조 숫자(시련 남은 날 등) — 크게, 굵게
        }

        /// <summary>역할에 맞는 크기·색·굵기를 입히고 그림자를 단다.</summary>
        public static Text StyleText(Text text, TextRole role)
        {
            text.font = Font;

            switch (role)
            {
                case TextRole.Headline:
                    SetText(text, HeadlineSize, FontStyle.Bold, TextStrong);
                    UseFont(text, Style.titleFont != null ? Style.titleFont : Style.boldFont);
                    break;
                case TextRole.Title:
                    SetText(text, TitleSize, FontStyle.Bold, TextTitle);
                    UseFont(text, Style.titleFont != null ? Style.titleFont : Style.boldFont);
                    break;
                case TextRole.Value:
                    SetText(text, ValueSize, FontStyle.Bold, TextStrong);
                    UseFont(text, Style.boldFont);
                    break;
                case TextRole.Body:
                    SetText(text, BodySize, FontStyle.Normal, TextPrimary);
                    break;
                case TextRole.Emphasis:
                    SetText(text, EmphasisSize, FontStyle.Bold, TextStrong);
                    UseFont(text, Style.boldFont);
                    break;
                default:
                    SetText(text, CaptionSize, FontStyle.Normal, TextSecondary);
                    break;
            }

            AddShadow(text);
            return text;
        }

        /// <summary>굵은 역할에 따로 그린 글꼴이 있으면 그것을 쓴다(픽셀 글꼴은 엔진이 굵게 만든 모양이 뭉개진다).</summary>
        private static void UseFont(Text text, Font font)
        {
            if (font != null)
            {
                text.font = font;
                text.fontStyle = FontStyle.Normal;
            }
        }

        private static void SetText(Text text, int size, FontStyle fontStyle, Color color)
        {
            text.fontSize = size;
            text.fontStyle = fontStyle;
            text.color = color;
        }

        /// <summary>밝은 지형 위에 떠 있는 글자(배경 없는 곳)도 읽히게 1px 그림자를 단다. 이미 있으면 그대로 둔다.</summary>
        public static void AddShadow(Text text)
        {
            if (text.GetComponent<Shadow>() != null)
            {
                return;
            }

            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>한 줄 안의 덜 중요한 부분 — Caption 크기·라벨색.</summary>
        public static string Small(string value)
        {
            return "<size=" + CaptionSize + "><color=#" + ColorUtility.ToHtmlStringRGB(TextSecondary) + ">" + value + "</color></size>";
        }

        /// <summary>한 줄 안의 중요한 부분 — 굵게·강조색.</summary>
        public static string Strong(string value)
        {
            return "<b><color=#" + ColorUtility.ToHtmlStringRGB(TextStrong) + ">" + value + "</color></b>";
        }

        /// <summary>한 줄 안의 묶음 이름 — Caption 크기·굵게. 신성한 정보 묶음(신의 권능)만 금빛.</summary>
        public static string GroupLabel(string value, bool divine = false)
        {
            return "<size=" + CaptionSize + "><b><color=#" + ColorUtility.ToHtmlStringRGB(divine ? TextAccent : TextSecondary) + ">" + value + "</color></b></size>";
        }

        /// <summary>글자에 색을 입힌다(리치 텍스트).</summary>
        public static string Colored(string value, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + value + "</color>";
        }

        /// <summary>증감량 — 보유량과 구분되게 작은 글씨 + 부호 + 색. 0이면 빈 문자열.</summary>
        public static string Delta(int delta)
        {
            if (delta == 0)
            {
                return "";
            }

            string text = delta > 0 ? "+" + delta : "−" + (-delta);
            return "<size=" + CaptionSize + "><color=#" + ColorUtility.ToHtmlStringRGB(delta > 0 ? TextGain : TextLoss) + ">" + text + "</color></size>";
        }

        /// <summary>접기·펼치기 버튼 문구 — 모든 패널이 같은 말을 쓴다. opensDownward: 아래로 펼쳐지는 패널이면 true.</summary>
        public static string FoldLabel(bool expanded, bool opensDownward)
        {
            if (expanded)
            {
                return opensDownward ? "접기 ▲" : "접기 ▼";
            }

            return opensDownward ? "펼치기 ▼" : "펼치기 ▲";
        }

        public static Font Font => Style.font != null ? Style.font
            : sharedFont != null ? sharedFont : (sharedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Sprite PanelSprite => panelSprite != null ? panelSprite : (panelSprite = CreateRoundedSprite(Style.panelRadius, 0));
        public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : (buttonSprite = CreateRoundedSprite(Style.buttonRadius, 0));
        public static Sprite ChipSprite => chipSprite != null ? chipSprite : (chipSprite = CreateRoundedSprite(Style.chipRadius, 0));
        /// <summary>경고 아이콘 — 삼각형 안에 느낌표(32x32, 흰색 — Image.color로 경고색). 느낌표는 투명하게 뚫는다.</summary>
        public static Sprite WarningIconSprite
        {
            get
            {
                if (warningIconSprite != null)
                {
                    return warningIconSprite;
                }

                const int size = 32;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = x + 0.5f;
                        float py = y + 0.5f;
                        // 아래 변 y=3, 꼭짓점 y=29 — 높이에 따라 반폭이 줄어드는 삼각형
                        float halfWidth = 14f * (29f - py) / 26f;
                        bool inTriangle = py >= 3f && py <= 29f && Mathf.Abs(px - 16f) <= halfWidth;
                        bool bang = (Mathf.Abs(px - 16f) <= 1.8f && py >= 11f && py <= 22f) || (Mathf.Abs(px - 16f) <= 1.8f && py >= 6f && py <= 8.6f);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, inTriangle && !bang ? 1f : 0f));
                    }
                }

                texture.Apply();
                warningIconSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
                return warningIconSprite;
            }
        }

        private static Sprite PanelBorderSprite => panelBorderSprite != null ? panelBorderSprite : (panelBorderSprite = CreateRoundedSprite(Style.panelRadius, Style.borderWidth));
        private static Sprite ButtonBorderSprite => buttonBorderSprite != null ? buttonBorderSprite : (buttonBorderSprite = CreateRoundedSprite(Style.buttonRadius, Style.borderWidth));

        /// <summary>패널 배경 Image를 가져오거나 만들고, 둥근 스프라이트 + 색 + 1px 테두리(자식)를 입힌다.</summary>
        public static Image ApplyPanelStyle(GameObject go, Color fillColor)
        {
            Image image = go.GetComponent<Image>();

            if (image == null)
            {
                image = go.AddComponent<Image>();
            }

            image.sprite = PanelSprite;
            image.type = Image.Type.Sliced;
            image.color = fillColor;
            SetBorder(go, PanelBorderSprite, PanelBorder);
            return image;
        }

        /// <summary>버튼의 배경 Image에 테마 스프라이트를 입힌다. 색은 호출부가 상태에 맞게 직접 정한다.</summary>
        public static void ApplyButtonStyle(Image buttonImage, Color color)
        {
            buttonImage.sprite = ButtonSprite;
            buttonImage.type = Image.Type.Sliced;
            buttonImage.color = color;
        }

        /// <summary>버튼 테두리(1px 고리, 자식 Image) — 상태마다 색을 바꾼다(개입 버튼: 사용 가능 = 금빛).</summary>
        public static Image ButtonBorder(GameObject button)
        {
            return SetBorder(button, ButtonBorderSprite, PanelBorder);
        }

        /// <summary>패널을 숨기거나 보일 때 배경과 테두리를 같이 켜고 끈다(배경 Image만 끄면 테두리가 남는다).</summary>
        public static void SetPanelVisible(Image background, bool visible)
        {
            background.enabled = visible;
            Transform border = background.transform.Find(BorderChildName);

            if (border != null)
            {
                border.gameObject.SetActive(visible);
            }
        }

        private static Image SetBorder(GameObject go, Sprite sprite, Color color)
        {
            Transform existing = go.transform.Find(BorderChildName);
            Image border;

            if (existing != null)
            {
                border = existing.GetComponent<Image>();
            }
            else
            {
                GameObject borderObject = new GameObject(BorderChildName, typeof(RectTransform));
                borderObject.transform.SetParent(go.transform, false);
                borderObject.transform.SetAsFirstSibling(); // 내용보다 아래
                RectTransform rect = (RectTransform)borderObject.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                borderObject.AddComponent<LayoutElement>().ignoreLayout = true; // 세로 레이아웃 패널에서 자리를 차지하지 않게
                border = borderObject.AddComponent<Image>();
                border.raycastTarget = false;
            }

            border.sprite = sprite;
            border.type = Image.Type.Sliced;
            border.color = color;
            border.enabled = sprite != null && Style.borderWidth > 0;
            return border;
        }

        /// <summary>
        /// 둥근 사각형 스프라이트(PPU 100 — Canvas 기준 1텍셀 = 1px). ringWidth가 0이면 꽉 찬 모양, 아니면 그 두께의 고리(테두리).
        /// </summary>
        private static Sprite CreateRoundedSprite(int cornerRadius, int ringWidth)
        {
            int radius = Mathf.Max(2, cornerRadius);
            int size = radius * 2 + 6; // 가운데 2px는 늘어나는 부분
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceToRoundedRect(x + 0.5f, y + 0.5f, size, size, radius);
                    float alpha = Mathf.Clamp01(0.5f - dist);

                    if (ringWidth > 0)
                    {
                        alpha *= Mathf.Clamp01(dist + ringWidth + 0.5f); // 안쪽 ringWidth px만 남긴다
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            float border = radius + 2f;
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        /// <summary>(px,py)에서 중심이 (w/2,h/2)인 w x h 둥근 사각형까지의 부호 있는 거리. 0보다 작으면 안쪽.</summary>
        private static float SignedDistanceToRoundedRect(float px, float py, float w, float h, float r)
        {
            float halfW = w / 2f - r;
            float halfH = h / 2f - r;
            float dx = Mathf.Abs(px - w / 2f) - halfW;
            float dy = Mathf.Abs(py - h / 2f) - halfH;
            float outsideDist = Mathf.Sqrt(Mathf.Pow(Mathf.Max(dx, 0f), 2f) + Mathf.Pow(Mathf.Max(dy, 0f), 2f));
            float insideDist = Mathf.Min(Mathf.Max(dx, dy), 0f);
            return outsideDist + insideDist - r;
        }
    }
}
