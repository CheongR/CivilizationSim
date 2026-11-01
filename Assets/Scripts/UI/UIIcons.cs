using UnityEngine;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 개입 버튼 아이콘 — ⚠ 임시 placeholder(코드로 그린 단순 도형, 32x32 흰색 — Image.color로 색을 입힌다).
    /// 2026-11-02 "메인 화면 가독성 개선" 8단계. 실제 아이콘 아트가 생기면 교체한다.
    /// 필요한 아이콘: 빙의(짐승 발자국) · 꿈(초승달) · 가호(빛나는 원) · 신탁(눈) · 잠김(자물쇠).
    /// </summary>
    public static class UIIcons
    {
        private static Sprite possession;
        private static Sprite dream;
        private static Sprite blessing;
        private static Sprite oracle;
        private static Sprite locked;

        /// <summary>빙의 — 짐승 발자국(발바닥 + 발가락 셋).</summary>
        public static Sprite Possession => possession != null ? possession : (possession = Draw((x, y) =>
            Circle(x, y, 16f, 11f, 6.5f) || Circle(x, y, 8.5f, 20f, 3.2f) || Circle(x, y, 16f, 24f, 3.2f) || Circle(x, y, 23.5f, 20f, 3.2f)));

        /// <summary>꿈 — 초승달.</summary>
        public static Sprite Dream => dream != null ? dream : (dream = Draw((x, y) => Circle(x, y, 16f, 16f, 11f) && !Circle(x, y, 21f, 19f, 9.5f)));

        /// <summary>가호 — 가운데 원 + 둘레 빛 여덟 개.</summary>
        public static Sprite Blessing => blessing != null ? blessing : (blessing = Draw((x, y) =>
        {
            if (Circle(x, y, 16f, 16f, 6f))
            {
                return true;
            }

            float dx = x - 16f;
            float dy = y - 16f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) * 8f, 1f);
            return r >= 9f && r <= 14f && (a < 0.2f || a > 0.8f);
        }));

        /// <summary>신탁 — 눈(아몬드 모양 + 눈동자).</summary>
        public static Sprite Oracle => oracle != null ? oracle : (oracle = Draw((x, y) =>
        {
            float dx = (x - 16f) / 13f;
            float dy = (y - 16f) / 7.5f;
            bool almond = Mathf.Abs(dy) <= 1f - dx * dx && Mathf.Abs(dx) <= 1f;
            bool rim = almond && !(Mathf.Abs(dy) <= (1f - dx * dx) * 0.62f && Mathf.Abs(dx) <= 0.82f);
            return rim || Circle(x, y, 16f, 16f, 3.6f);
        }));

        /// <summary>잠김 — 자물쇠(몸통 + 고리).</summary>
        public static Sprite Locked => locked != null ? locked : (locked = Draw((x, y) =>
        {
            bool body = x >= 7f && x <= 25f && y >= 4f && y <= 17f;
            float dx = x - 16f;
            float dy = y - 17f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            bool shackle = y >= 17f && r >= 4.5f && r <= 7.5f;
            return body || shackle;
        }));

        private static Sprite Draw(System.Func<float, float, bool> inside)
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 2x2 표본으로 가장자리를 부드럽게
                    int hits = 0;

                    for (int s = 0; s < 4; s++)
                    {
                        if (inside(x + 0.25f + 0.5f * (s % 2), y + 0.25f + 0.5f * (s / 2)))
                        {
                            hits++;
                        }
                    }

                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, hits / 4f));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static bool Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx;
            float dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
