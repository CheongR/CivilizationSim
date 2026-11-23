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

        private static Sprite flame, axe, camp, hourglass, berry, arrow, compass;

        /// <summary>불 놓기 — 불꽃.</summary>
        public static Sprite Flame => flame != null ? flame : (flame = Draw((x, y) =>
            (Circle(x, y, 16f, 12f, 8f) || (y >= 12f && y <= 29f && Mathf.Abs(x - 16f) <= 8f * (29f - y) / 17f)) && !Circle(x, y, 16f, 10f, 3.2f)));

        /// <summary>개간 — 도끼(자루 + 날).</summary>
        public static Sprite Axe => axe != null ? axe : (axe = Draw((x, y) =>
            (Mathf.Abs(x - y) <= 1.8f && x >= 5f && x <= 25f) || (Circle(x, y, 21f, 21f, 8f) && !Circle(x, y, 27f, 27f, 7f) && x + y >= 36f)));

        /// <summary>터 — 움막(세모 + 문).</summary>
        public static Sprite Camp => camp != null ? camp : (camp = Draw((x, y) =>
            y >= 5f && y <= 27f && Mathf.Abs(x - 16f) <= 13f * (27f - y) / 22f && !(y <= 14f && Mathf.Abs(x - 16f) <= 3.5f * (14f - y) / 9f + 0.5f)));

        /// <summary>시대 — 모래시계.</summary>
        public static Sprite Hourglass => hourglass != null ? hourglass : (hourglass = Draw((x, y) =>
            (y >= 5f && y <= 27f && Mathf.Abs(x - 16f) <= Mathf.Abs(y - 16f) * 0.8f + 1f) || ((y <= 6.5f && y >= 3.5f || y >= 25.5f && y <= 28.5f) && Mathf.Abs(x - 16f) <= 10f)));

        /// <summary>채집 — 열매 세 알.</summary>
        public static Sprite Berry => berry != null ? berry : (berry = Draw((x, y) =>
            Circle(x, y, 10.5f, 12f, 6f) || Circle(x, y, 21.5f, 12f, 6f) || Circle(x, y, 16f, 21f, 6f)));

        /// <summary>사냥 — 화살.</summary>
        public static Sprite Arrow => arrow != null ? arrow : (arrow = Draw((x, y) =>
            (Mathf.Abs(x - y) <= 1.5f && x >= 5f && x <= 22f) || (x >= 17f && y >= 17f && x <= 28f && y <= 28f && x + y >= 41f)
            || (x <= 10f && y <= 10f && x >= 3f && y >= 3f && Mathf.Abs(x - y) <= 4f && Mathf.Abs(x - y) >= 2f)));

        /// <summary>살피기 — 나침반(고리 + 바늘).</summary>
        public static Sprite Compass => compass != null ? compass : (compass = Draw((x, y) =>
        {
            float dx = x - 16f;
            float dy = y - 16f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            return (r >= 10.5f && r <= 13.5f) || Mathf.Abs(dx) / 3.2f + Mathf.Abs(dy) / 8.5f <= 1f;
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
