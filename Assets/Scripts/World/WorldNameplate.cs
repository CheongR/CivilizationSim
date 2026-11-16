using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 월드 위 이름표 — 어두운 알약 배경 + 굵은 글자(TextMesh) + 앞쪽 작은 아이콘(선택).
    /// 지도자·정착지·적대 동물 이름표가 같이 쓴다(2026-11-02 "메인 화면 가독성 개선"). 크기는 월드 단위라 줌에 따라 함께 커지고 작아진다.
    /// 글자 폭이 바뀌면 다음 프레임에 배경 폭을 맞춘다(TextMesh는 그릴 때 메시를 만들어 bounds가 한 프레임 늦다).
    /// </summary>
    public class WorldNameplate : MonoBehaviour
    {
        // TextMesh 한 줄 높이 ≈ fontSize x characterSize x 0.1(월드 단위) — 원하는 글자 높이에서 characterSize를 거꾸로 구한다
        private const int FontSize = 48;

        private TextMesh text;
        private MeshRenderer textRenderer;
        private SpriteRenderer background;
        private SpriteRenderer icon;
        private float textHeight;

        public static WorldNameplate Create(Transform parent, string name, float worldTextHeight, Color textColor, Color backgroundColor,
            int sortingOrder, Sprite iconSprite = null, Color iconColor = default)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            WorldNameplate plate = root.AddComponent<WorldNameplate>();
            plate.textHeight = worldTextHeight;

            plate.background = root.AddComponent<SpriteRenderer>();
            plate.background.sprite = WorldSprites.Pill();
            plate.background.drawMode = SpriteDrawMode.Sliced;
            plate.background.color = backgroundColor;
            plate.background.sortingOrder = sortingOrder;

            GameObject textObject = new GameObject("Text");
            textObject.transform.SetParent(root.transform, false);
            plate.text = textObject.AddComponent<TextMesh>();
            Font font = CivilizationSim.UI.UITheme.Font;
            plate.text.font = font;
            plate.text.fontSize = FontSize;
            plate.text.characterSize = worldTextHeight / (FontSize * 0.1f);
            plate.text.fontStyle = FontStyle.Bold;
            plate.text.anchor = TextAnchor.MiddleCenter;
            plate.text.alignment = TextAlignment.Center;
            plate.text.color = textColor;
            plate.textRenderer = textObject.GetComponent<MeshRenderer>();
            plate.textRenderer.sharedMaterial = font.material;
            plate.textRenderer.sortingOrder = sortingOrder + 1;

            if (iconSprite != null)
            {
                GameObject iconObject = new GameObject("Icon");
                iconObject.transform.SetParent(root.transform, false);
                plate.icon = iconObject.AddComponent<SpriteRenderer>();
                plate.icon.sprite = iconSprite;
                plate.icon.color = iconColor;
                plate.icon.sortingOrder = sortingOrder + 1;
                float iconSize = worldTextHeight * 1.1f;
                plate.icon.transform.localScale = new Vector3(iconSize, iconSize, 1f);
            }

            return plate;
        }

        public void SetText(string value)
        {
            if (text.text != value)
            {
                text.text = value;
            }
        }

        private void LateUpdate()
        {
            float textWidth = textRenderer.bounds.size.x;
            float padding = textHeight * 0.55f;
            float iconWidth = icon != null ? textHeight * 1.1f + textHeight * 0.3f : 0f;
            float width = textWidth + iconWidth + padding * 2f;
            float height = textHeight * 1.6f;
            background.size = new Vector2(width, height);

            // 아이콘은 왼쪽, 글자는 그 오른쪽 나머지 칸 가운데
            float left = -width * 0.5f + padding;

            if (icon != null)
            {
                icon.transform.localPosition = new Vector3(left + textHeight * 0.55f, 0f, 0f);
            }

            text.transform.localPosition = new Vector3(left + iconWidth + textWidth * 0.5f, textHeight * 0.05f, 0f);
        }
    }
}
