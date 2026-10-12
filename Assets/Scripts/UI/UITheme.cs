using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 코드로 만드는 UI들(SimulationHud/WorkPriorityUI/UnitInfoUI/BuildMenuUI/MapModeToggleUI/
    /// EventModalUI)이 공유하는 색상 팔레트와 둥근 모서리 패널 스프라이트. 각 패널이 따로 노는
    /// 디버그 느낌(플랫 사각형, 제각각인 회색/검정) 대신 "청동기 부족 문명" 톤 하나로 통일해서
    /// 게임처럼 보이게 한다.
    ///
    /// 10번 규칙("아트는 로직 완성 후")의 예외 — 사용자가 "기존 UI 창을 게임같이 깔끔하게
    /// 만들어달라"고 명시적으로 요청한 범위 한정 작업이다(2026-10-13). 이미지 파일 없이
    /// 코드로 텍스처를 만드는 방식은 이번 세션 초반의 타일/사람 스프라이트 작업과 같은 접근이다.
    ///
    /// 패널 모서리가 둥글게 보이는 원리: 스프라이트 하나를 회색조 "둥근 사각형 마스크"로
    /// 만들고(테두리 쪽은 밝게, 안쪽은 어둡게) Image.color로 원하는 색을 입힌다 — 테두리가
    /// 밝아서 같은 색을 입혀도 "밝은 테두리 + 어두운 안쪽"의 입체적인 카드처럼 보인다.
    /// 9-slice(Image.type = Sliced)로 써서 패널 크기가 달라져도 모서리는 안 찌그러진다.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color PanelFill = new Color(0.12f, 0.10f, 0.08f, 0.93f);
        public static readonly Color PanelFillStrong = new Color(0.08f, 0.07f, 0.06f, 0.97f);
        public static readonly Color TextPrimary = new Color(0.95f, 0.92f, 0.84f);
        public static readonly Color TextSecondary = new Color(0.78f, 0.72f, 0.60f);
        public static readonly Color TextAccent = new Color(0.86f, 0.68f, 0.32f);

        public static readonly Color ButtonNormal = new Color(0.26f, 0.22f, 0.17f);
        public static readonly Color ButtonSelected = new Color(0.72f, 0.55f, 0.26f);
        public static readonly Color ButtonLocked = new Color(0.17f, 0.16f, 0.15f, 0.8f);
        public static readonly Color ButtonText = new Color(0.93f, 0.89f, 0.80f);
        public static readonly Color ButtonTextLocked = new Color(0.55f, 0.52f, 0.48f);

        private static Sprite panelSprite;
        private static Sprite buttonSprite;
        private static Font sharedFont;

        public static Font Font => sharedFont != null ? sharedFont : (sharedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>HUD/모달 같은 큰 패널용 — 모서리가 더 크게 둥글다.</summary>
        public static Sprite PanelSprite => panelSprite != null ? panelSprite : (panelSprite = CreateRoundedSprite(64, 14));

        /// <summary>버튼용 — 모서리가 더 작게 둥글다.</summary>
        public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite : (buttonSprite = CreateRoundedSprite(32, 7));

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
            float rimWidth = Mathf.Max(2f, cornerRadius * 0.22f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceToRoundedRect(x + 0.5f, y + 0.5f, size, size, cornerRadius);
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    float brightness = dist > -rimWidth ? 0.95f : 0.55f;
                    pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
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
