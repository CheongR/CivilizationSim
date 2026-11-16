using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 월드 표시용 스프라이트를 코드로 만든다(이미지 파일 없음) — 부족민 몸, 발밑 그림자·링, 별, 이름표 알약.
    /// 2026-11-02 "메인 화면 가독성 개선". 색은 대부분 흰색으로 만들고 SpriteRenderer.color로 입힌다.
    /// 만든 스프라이트는 캐시해서 한 번만 만든다(부족민 몸은 색이 config에서 오므로 처음 부른 값으로 고정).
    /// </summary>
    public static class WorldSprites
    {
        private static Sprite unitSprite;
        private static Sprite softEllipse;
        private static Sprite ellipseRing;
        private static Sprite star;
        private static Sprite sleepMark;
        private static Sprite pill;
        private static Sprite campfire;
        private static Sprite dashedCircle;

        /// <summary>
        /// 부족민 몸(32x32, PPU 32 = 1칸) — 둥근 사각형 몸통 + 원형 머리 + 둘레 어두운 외곽선.
        /// 원래 human.png(피부·머리카락·파란 옷)는 숲 타일과 밝기가 비슷해 묻혔다 — 지형보다 확실히 밝은 두 색 + 외곽선으로 다시 그린다.
        /// </summary>
        public static Sprite Unit(WorldVisualConfig config)
        {
            if (unitSprite != null)
            {
                return unitSprite;
            }

            const int size = 32;
            Texture2D texture = NewTexture(size, size, FilterMode.Point);
            float outline = config.UnitOutlineWidth;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // 몸통: 가로 13 x 세로 13 둥근 사각형(아래 y 3.5~16.5), 머리: 반지름 5.5 원(중심 y 22.5)
                    float body = RoundedBox(p, new Vector2(16f, 10f), new Vector2(6.5f, 6.5f), 3f);
                    float head = Vector2.Distance(p, new Vector2(16f, 22.5f)) - 5.5f;
                    float shape = Mathf.Min(body, head);
                    Color pixel = shape <= 0f ? (head <= 0f ? config.UnitHeadColor : config.UnitBodyColor)
                        : shape <= outline ? config.UnitOutlineColor
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            unitSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return unitSprite;
        }

        /// <summary>가장자리가 부드럽게 사라지는 납작한 타원(32x16, PPU 32 = 가로 1칸) — 발밑 그림자.</summary>
        public static Sprite SoftEllipse()
        {
            if (softEllipse != null)
            {
                return softEllipse;
            }

            const int w = 32;
            const int h = 16;
            Texture2D texture = NewTexture(w, h, FilterMode.Bilinear);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((1f - d) / 0.35f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            softEllipse = Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), w);
            return softEllipse;
        }

        /// <summary>
        /// 납작한 타원 고리(64x32, PPU 64 = 가로 1칸) — 선택 링·적대 동물 링. 밝은 고리 바깥에 어두운 테두리를 둬서
        /// 밝은 풀 위에서도 보인다. 색은 SpriteRenderer.color로.
        /// </summary>
        public static Sprite EllipseRing()
        {
            if (ellipseRing != null)
            {
                return ellipseRing;
            }

            const int w = 64;
            const int h = 32;
            Texture2D texture = NewTexture(w, h, FilterMode.Bilinear);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color pixel = d > 1f ? Color.clear
                        : d > 0.9f ? new Color(0.05f, 0.07f, 0.09f, 0.8f) // 바깥 어두운 테두리(색을 곱해도 어둡다)
                        : d > 0.72f ? Color.white
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            ellipseRing = Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), w);
            return ellipseRing;
        }

        /// <summary>다섯 꼭짓점 별(32x32, PPU 32 = 1칸) + 어두운 테두리 — 지도자 표시.</summary>
        public static Sprite Star()
        {
            if (star != null)
            {
                return star;
            }

            const int size = 32;
            Texture2D texture = NewTexture(size, size, FilterMode.Bilinear);
            Vector2 center = new Vector2(16f, 15.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = StarDistance(new Vector2(x + 0.5f, y + 0.5f) - center, 14f, 6f);
                    Color pixel = d <= 0f ? Color.white
                        : d <= 2f ? new Color(0.05f, 0.07f, 0.09f, 1f)
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            star = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return star;
        }

        /// <summary>
        /// 자는 유닛 머리 위에 띄우는 "z" 표시(7x7 픽셀 글자 + 어두운 테두리, 0.4칸). 사람과 짐승이 같이 쓴다.
        /// </summary>
        public static Sprite SleepMark()
        {
            if (sleepMark != null)
            {
                return sleepMark;
            }

            const int size = 9;
            Texture2D texture = NewTexture(size, size, FilterMode.Point);
            bool[,] letter = new bool[size, size];

            for (int i = 1; i <= 7; i++)
            {
                letter[i, 7] = true;      // 윗줄
                letter[i, 1] = true;      // 아랫줄
                letter[i, i] = true;      // 대각선(왼쪽 아래 → 오른쪽 위)
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool near = false;

                    for (int dy = -1; dy <= 1 && !near; dy++)
                    {
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            near = nx >= 0 && ny >= 0 && nx < size && ny < size && letter[nx, ny];
                        }
                    }

                    texture.SetPixel(x, y, letter[x, y] ? Color.white : near ? new Color(0.05f, 0.07f, 0.12f, 1f) : Color.clear);
                }
            }

            texture.Apply();
            sleepMark = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 22f);
            return sleepMark;
        }

        /// <summary>
        /// 알약 모양(양 끝이 반원) 이름표 배경 — 9-slice(SpriteRenderer.drawMode = Sliced)로 늘려 쓴다.
        /// 32x32, PPU 128(모서리 반지름 15px = 0.12칸). 색은 SpriteRenderer.color로.
        /// </summary>
        public static Sprite Pill()
        {
            if (pill != null)
            {
                return pill;
            }

            const int size = 32;
            Texture2D texture = NewTexture(size, size, FilterMode.Bilinear);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBox(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f), new Vector2(15.5f, 15.5f), 15f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d)));
                }
            }

            texture.Apply();
            pill = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 128f, 0, SpriteMeshType.FullRect,
                new Vector4(15f, 15f, 15f, 15f));
            return pill;
        }

        /// <summary>
        /// 모닥불(32x32, PPU 32 = 1칸) — 엇갈린 통나무 두 개 + 위로 타오르는 불꽃 + 어두운 외곽선. 색이 박혀 있다(곱하기 없음).
        /// ⚠ 임시 placeholder(정착지 아트가 생기면 교체).
        /// </summary>
        public static Sprite Campfire()
        {
            if (campfire != null)
            {
                return campfire;
            }

            const int size = 32;
            Texture2D texture = NewTexture(size, size, FilterMode.Point);
            Color log = new Color32(0x7A, 0x52, 0x32, 0xFF);
            Color flameOuter = new Color32(0xF2, 0x8C, 0x28, 0xFF);
            Color flameInner = new Color32(0xFF, 0xD8, 0x6B, 0xFF);
            Color outline = new Color32(0x14, 0x10, 0x0C, 0xFF);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    // 통나무: 아래쪽에서 X자로 엇갈린 두 막대
                    float logA = SegmentDistance(p, new Vector2(6f, 4f), new Vector2(26f, 10f)) - 2.2f;
                    float logB = SegmentDistance(p, new Vector2(26f, 4f), new Vector2(6f, 10f)) - 2.2f;
                    float logs = Mathf.Min(logA, logB);
                    // 불꽃: 아래가 둥글고 위가 뾰족한 물방울(원 + 위로 좁아지는 삼각)
                    float flame = Mathf.Min(Vector2.Distance(p, new Vector2(16f, 13f)) - 7f, TriangleUp(p, new Vector2(16f, 13f), 7f, 15f));
                    float inner = Mathf.Min(Vector2.Distance(p, new Vector2(16f, 12f)) - 3.5f, TriangleUp(p, new Vector2(16f, 12f), 3.5f, 8f));
                    float shape = Mathf.Min(logs, flame);
                    Color pixel = inner <= 0f ? flameInner
                        : flame <= 0f ? flameOuter
                        : logs <= 0f ? log
                        : shape <= 1.6f ? outline
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            campfire = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return campfire;
        }

        /// <summary>점선 원(256x256, PPU 256 = 지름 1칸) — 정착 범위. 지름(칸)만큼 localScale로 키워 쓴다. 색은 SpriteRenderer.color로.</summary>
        public static Sprite DashedCircle()
        {
            if (dashedCircle != null)
            {
                return dashedCircle;
            }

            const int size = 256;
            const int dashes = 36;
            Texture2D texture = NewTexture(size, size, FilterMode.Bilinear);
            float radius = size * 0.5f - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    float onRing = Mathf.Clamp01(1.4f - Mathf.Abs(d.magnitude - radius));
                    float angle = Mathf.Atan2(d.y, d.x) / (Mathf.PI * 2f) * dashes;
                    bool dash = Mathf.Repeat(angle, 1f) < 0.55f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, dash ? onRing : 0f));
                }
            }

            texture.Apply();
            dashedCircle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return dashedCircle;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>밑변 중심 baseCenter, 반폭 halfWidth, 높이 height인 위로 뾰족한 삼각형까지의 대략적인 거리(안쪽이면 음수).</summary>
        private static float TriangleUp(Vector2 p, Vector2 baseCenter, float halfWidth, float height)
        {
            float t = (p.y - baseCenter.y) / height; // 0 밑변 ~ 1 꼭짓점

            if (t < 0f || t > 1f)
            {
                return 99f;
            }

            return Mathf.Abs(p.x - baseCenter.x) - halfWidth * (1f - t);
        }

        /// <summary>
        /// 지형 타일(32x32, PPU 32 = 1칸) — 기본색 + 작은 밝기 노이즈(2x2 덩어리). 물·강은 옅은 가로 물결을 더한다.
        /// 같은 종류의 타일은 전부 같은 그림이다(원래 PNG와 같음).
        /// </summary>
        public static Sprite Terrain(TileType type, Color baseColor, float noise)
        {
            const int size = 32;
            Texture2D texture = NewTexture(size, size, FilterMode.Point);
            int salt = (int)type * 7919;
            bool wet = type == TileType.Water || type == TileType.River;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Hash01(x / 2, y / 2, salt) * 2f - 1f; // 2x2 덩어리
                    float fine = Hash01(x, y, salt + 101) * 2f - 1f;
                    float shade = 1f + noise * (0.7f * n + 0.3f * fine);

                    if (wet && (y + (x / 8) * 3) % 11 == 0 && Hash01(x / 4, y, salt + 7) > 0.35f)
                    {
                        shade += noise * 1.6f; // 옅은 물결
                    }

                    texture.SetPixel(x, y, new Color(baseColor.r * shade, baseColor.g * shade, baseColor.b * shade, 1f));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static float Hash01(int x, int y, int salt)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + salt * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private static Texture2D NewTexture(int width, int height, FilterMode filter)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        /// <summary>점 p에서 둥근 사각형(중심 center, 반 크기 half, 모서리 반지름 r)까지의 부호 있는 거리. 0보다 작으면 안쪽.</summary>
        private static float RoundedBox(Vector2 p, Vector2 center, Vector2 half, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - center.x) - (half.x - r), Mathf.Abs(p.y - center.y) - (half.y - r));
            Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        /// <summary>별 모양까지의 대략적인 거리 — 각도에 따라 바깥 반지름과 안쪽 반지름 사이를 오가는 경계와 비교한다.</summary>
        private static float StarDistance(Vector2 p, float outer, float inner)
        {
            float angle = Mathf.Atan2(p.x, p.y); // 꼭짓점 하나가 위를 향하게
            float sector = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs(Mathf.Repeat(angle, sector) - sector * 0.5f) / (sector * 0.5f); // 꼭짓점 1 ~ 오목점 0
            float edge = Mathf.Lerp(inner, outer, t);
            return p.magnitude - edge;
        }
    }
}
