using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 코드로 만드는 UI들(SimulationHud/UnitInfoUI/
    /// EventModalUI)이 공유하는 색상 팔레트와 둥근 모서리 패널 스프라이트. 각 패널이 따로 노는
    /// 디버그 느낌(플랫 사각형, 제각각인 회색/검정) 대신 "청동기 부족 문명" 톤 하나로 통일해서
    /// 게임처럼 보이게 한다.
    ///
    /// 10번 규칙("아트는 로직 완성 후")의 예외 — 사용자가 "기존 UI 창을 게임같이 깔끔하게
    /// 만들어달라"고 명시적으로 요청한 범위 한정 작업이다(2026-10-13). 이미지 파일 없이
    /// 코드로 텍스처를 만드는 방식은 이번 세션 초반의 타일/사람 스프라이트 작업과 같은 접근이다.
    ///
    /// 패널 모서리가 둥글게 보이는 원리: 스프라이트 하나를 흰색 "둥근 사각형 마스크"로 만들고
    /// Image.color로 색과 투명도를 입힌다. 9-slice(Image.type = Sliced)로 써서 패널 크기가 달라져도
    /// 모서리는 안 찌그러진다. (2026-11-02: 밝은 테두리를 없애고 배경을 반투명하게 — 아래 "디자인 규칙")
    /// </summary>
    public static class UITheme
    {
        // ---------- 디자인 규칙 (2026-11-02, Docs/Design/UIControls.md 2.1) ----------
        // 1. 경계는 얇게 — 두껍고 밝은 테두리 대신 가장자리 1px만 조금 더 진하다(EdgeAlpha).
        // 2. 배경은 짙은 차콜 반투명 세 단계 — HudFill(늘 떠 있는 패널: 게임 월드가 비친다) / HudStripFill(위 띠·묶음 머리 칸) / ModalFill(고르는 창·모달: 읽기가 먼저).
        // 3. 글자는 다섯 단계 — Headline(잠깐 뜨는 큰 알림·모달 제목) / Title(묶음 이름) / Value(중요한 수치) / Body(본문) / Caption(나머지 작은 글씨).
        //    모든 글자에 1px 그림자(투명한 배경 위에서도 읽히게). 한 줄 안에서 섞을 때는 Small()/Strong() 리치 텍스트를 쓴다.
        // 4. 색 — 금빛(TextAccent)은 신의 권능·믿음·시련처럼 신성한 정보에만. 묶음 이름은 TextTitle(밝은 회색).
        //    위험은 TextDanger, 증가·감소는 TextGain/TextLoss — 색만으로 구분하지 않게 항상 부호·문구를 같이 쓴다.
        // 5. 여백 — 패널 안쪽 여백 PanelPadding, 행 간격 RowSpacing, 패널 사이 PanelGap을 모든 패널이 같이 쓴다.
        // 6. 접기·펼치기 — 문구는 FoldLabel() 하나로(펼쳐지는 방향의 화살표).

        public static readonly Color HudFill = new Color(0.07f, 0.075f, 0.08f, 0.62f);
        public static readonly Color HudStripFill = new Color(0.06f, 0.065f, 0.07f, 0.76f);
        public static readonly Color ModalFill = new Color(0.09f, 0.09f, 0.10f, 0.92f);

        public static readonly Color TextPrimary = new Color(0.95f, 0.94f, 0.91f);
        public static readonly Color TextSecondary = new Color(0.78f, 0.78f, 0.76f);
        public static readonly Color TextTitle = new Color(0.86f, 0.86f, 0.84f);
        public static readonly Color TextAccent = new Color(0.90f, 0.72f, 0.36f); // 신성한 정보 전용 금빛
        public static readonly Color TextDanger = new Color(0.96f, 0.46f, 0.38f);
        public static readonly Color TextGain = new Color(0.56f, 0.82f, 0.50f);
        public static readonly Color TextLoss = new Color(0.92f, 0.52f, 0.42f);

        public static readonly Color ButtonNormal = new Color(0.17f, 0.17f, 0.18f, 0.88f);
        public static readonly Color ButtonSelected = new Color(0.72f, 0.55f, 0.26f, 0.95f);
        public static readonly Color ButtonLocked = new Color(0.12f, 0.12f, 0.13f, 0.6f);
        public static readonly Color ButtonText = new Color(0.93f, 0.92f, 0.88f);
        public static readonly Color ButtonTextLocked = new Color(0.52f, 0.52f, 0.50f);

        public const float PanelPadding = 12f;
        public const float RowSpacing = 4f;
        public const float PanelGap = 6f;
        private const float EdgeAlpha = 1f;   // 가장자리 1px
        private const float InnerAlpha = 0.86f; // 안쪽 — 가장자리가 살짝 진해 경계가 얇게 보인다

        public const int HeadlineSize = 18;
        public const int TitleSize = 14;
        public const int ValueSize = 15;
        public const int BodySize = 13;
        public const int CaptionSize = 11;

        public enum TextRole
        {
            Headline, // 잠깐 뜨는 큰 알림·위기 시계·모달 제목 — 18, 굵게, 밝은색
            Title,   // 묶음·패널 이름 — 14, 굵게, 밝은 회색(신성한 정보 묶음은 호출부가 TextAccent로)
            Value,   // 중요한 수치·이름 — 15, 굵게, 밝은색
            Body,    // 본문 — 13, 밝은색
            Caption, // 나머지 — 11, 흐린색
        }

        /// <summary>역할에 맞는 크기·색·굵기를 입히고 그림자를 단다.</summary>
        public static Text StyleText(Text text, TextRole role)
        {
            text.font = Font;

            switch (role)
            {
                case TextRole.Headline:
                    text.fontSize = HeadlineSize;
                    text.fontStyle = FontStyle.Bold;
                    text.color = TextPrimary;
                    break;
                case TextRole.Title:
                    text.fontSize = TitleSize;
                    text.fontStyle = FontStyle.Bold;
                    text.color = TextTitle;
                    break;
                case TextRole.Value:
                    text.fontSize = ValueSize;
                    text.fontStyle = FontStyle.Bold;
                    text.color = TextPrimary;
                    break;
                case TextRole.Body:
                    text.fontSize = BodySize;
                    text.fontStyle = FontStyle.Normal;
                    text.color = TextPrimary;
                    break;
                default:
                    text.fontSize = CaptionSize;
                    text.fontStyle = FontStyle.Normal;
                    text.color = TextSecondary;
                    break;
            }

            AddShadow(text);
            return text;
        }

        /// <summary>투명한 배경 위에서도 글자가 읽히게 1px 그림자를 단다. 이미 있으면 그대로 둔다.</summary>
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

        /// <summary>한 줄 안의 덜 중요한 부분 — Caption 크기·흐린색.</summary>
        public static string Small(string value)
        {
            return "<size=" + CaptionSize + "><color=#" + ColorUtility.ToHtmlStringRGB(TextSecondary) + ">" + value + "</color></size>";
        }

        /// <summary>한 줄 안의 중요한 부분 — 굵게.</summary>
        public static string Strong(string value)
        {
            return "<b>" + value + "</b>";
        }

        /// <summary>한 줄 안의 묶음 이름 — Caption 크기·굵게. 신성한 정보 묶음(신의 권능)만 금빛.</summary>
        public static string GroupLabel(string value, bool divine = false)
        {
            return "<size=" + CaptionSize + "><b><color=#" + ColorUtility.ToHtmlStringRGB(divine ? TextAccent : TextTitle) + ">" + value + "</color></b></size>";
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

        private static Sprite panelSprite;
        private static Sprite buttonSprite;
        private static Font sharedFont;

        public static Font Font => sharedFont != null ? sharedFont : (sharedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>HUD/모달 같은 큰 패널용 — 모서리가 더 크게 둥글다.</summary>
        public static Sprite PanelSprite => panelSprite != null ? panelSprite : (panelSprite = CreateRoundedSprite(32, 8));

        /// <summary>버튼용 — 모서리가 더 작게 둥글다.</summary>
        public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : (buttonSprite = CreateRoundedSprite(32, 6));

        /// <summary>패널 배경 역할을 할 Image를 가져오거나 만들고, 테마 스프라이트+색을 입힌다.</summary>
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
            return image;
        }

        /// <summary>버튼의 배경 Image에 테마 스프라이트를 입힌다. 색은 호출부가 상태에 맞게 직접 정한다.</summary>
        public static void ApplyButtonStyle(Image buttonImage, Color color)
        {
            buttonImage.sprite = ButtonSprite;
            buttonImage.type = Image.Type.Sliced;
            buttonImage.color = color;
        }

        private static Sprite CreateRoundedSprite(int size, int cornerRadius)
        {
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
                    float dist = SignedDistanceToRoundedRect(x + 0.5f, y + 0.5f, size, size, cornerRadius);
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    // 한 색 + 가장자리 1px만 조금 더 진하게(디자인 규칙 1) — 색과 투명도는 Image.color가 정한다
                    float fill = dist > -1.5f ? EdgeAlpha : InnerAlpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * fill);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            float border = cornerRadius + 2f;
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
