using System.Collections.Generic;
using CivilizationSim.Society;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 플레이어 부족의 정찰꾼이 본 사냥감 무리의 자리를 지도에 발자국으로 남긴다 (3층 표시).
    /// 부족이 기억하는 것만 보인다 — 무리를 본 방향마다 마지막으로 본 칸(<see cref="Tribe.HerdKnownTile"/>)과 사냥패가 갈 자리(HerdSightingTile).
    /// 부족이 그 방향을 잊으면(가 봤는데 무리가 없었다) 발자국도 사라진다. 무리가 지금 어디 있는지, 몇 마리인지는 보여 주지 않는다 —
    /// 터를 옮길지, 사냥에 기댈지는 플레이어가 발자국과 땅을 보고 정한다.
    /// 빈 오브젝트 하나에 붙이면 스스로 표시를 만든다.
    /// </summary>
    public class HerdTrackView : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [Tooltip("발자국의 색(임시값).")]
        [SerializeField] private Color trackColor = new Color(0.98f, 0.93f, 0.8f, 0.95f);
        [Tooltip("사냥패가 갈 자리(쫓을 만한 무리)의 색(임시값).")]
        [SerializeField] private Color huntColor = new Color(1f, 0.72f, 0.3f, 1f);
        [SerializeField] private int sortingOrder = 6;
        [Tooltip("카메라를 멀리 빼도 보이게 — 발자국 크기(칸) = 카메라 세로 반높이 × 이 값, 아래 범위 안에서.")]
        [SerializeField, Min(0f)] private float sizePerOrthoSize = 0.09f;
        [SerializeField, Min(0.5f)] private float minSize = 1.6f;
        [SerializeField, Min(0.5f)] private float maxSize = 5f;
        [SerializeField, Min(0.1f)] private float refreshInterval = 0.5f;

        private readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
        private readonly List<Vector2Int> tiles = new List<Vector2Int>();
        private Sprite sprite;
        private float timer;
        private Camera cam;

        /// <summary>지금 지도에 보이는 발자국 수(확인용).</summary>
        public int MarkCount { get; private set; }

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
        }

        private void Update()
        {
            cam = cam != null ? cam : Camera.main;

            if (cam != null)
            {
                float size = Mathf.Clamp(cam.orthographicSize * sizePerOrthoSize, minSize, maxSize);

                for (int i = 0; i < MarkCount; i++)
                {
                    marks[i].transform.localScale = new Vector3(size, size, 1f);
                }
            }

            timer -= Time.unscaledDeltaTime;

            if (timer > 0f)
            {
                return;
            }

            timer = refreshInterval;
            Refresh();
        }

        private void Refresh()
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
            tiles.Clear();
            int huntIndex = -1;

            if (tribe != null && !tribe.IsNumeric)
            {
                for (int i = 0; i < tribe.HerdKnownInDirection.Length; i++)
                {
                    if (tribe.HerdKnownInDirection[i] && !tiles.Contains(tribe.HerdKnownTile[i]))
                    {
                        tiles.Add(tribe.HerdKnownTile[i]);
                    }
                }

                if (tribe.HasHerdSighting)
                {
                    huntIndex = tiles.IndexOf(tribe.HerdSightingTile);

                    if (huntIndex < 0)
                    {
                        huntIndex = tiles.Count;
                        tiles.Add(tribe.HerdSightingTile);
                    }
                }
            }

            while (marks.Count < tiles.Count)
            {
                GameObject go = new GameObject("HerdTrack");
                go.transform.SetParent(transform, false);
                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = GetSprite();
                renderer.sortingOrder = sortingOrder;
                marks.Add(renderer);
            }

            for (int i = 0; i < marks.Count; i++)
            {
                bool on = i < tiles.Count;
                marks[i].gameObject.SetActive(on);

                if (on)
                {
                    marks[i].transform.position = new Vector3(tiles[i].x + 0.5f, tiles[i].y + 0.5f, 0f);
                    marks[i].color = i == huntIndex ? huntColor : trackColor;
                }
            }

            MarkCount = tiles.Count;
        }

        /// <summary>발굽 자국 — 갈라진 굽 두 쪽(16×16, 흰색 — 색은 SpriteRenderer가 입힌다). 어두운 테두리를 둘러 밝은 풀밭에서도 보이게 한다.</summary>
        private Sprite GetSprite()
        {
            if (sprite != null)
            {
                return sprite;
            }

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            bool[] fill = new bool[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    fill[y * size + x] = Hoof(x + 0.5f, y + 0.5f, 5.2f) || Hoof(x + 0.5f, y + 0.5f, 10.8f);
                }
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = fill[y * size + x];
                    bool edge = false;

                    for (int dy = -1; dy <= 1 && !inside && !edge; dy++)
                    {
                        for (int dx = -1; dx <= 1 && !edge; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            edge = nx >= 0 && ny >= 0 && nx < size && ny < size && fill[ny * size + nx];
                        }
                    }

                    texture.SetPixel(x, y, inside ? Color.white : edge ? new Color(0.1f, 0.08f, 0.06f, 1f) : new Color(0f, 0f, 0f, 0f));
                }
            }

            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return sprite;
        }

        /// <summary>굽 한 쪽 — 위가 뾰족한 길쭉한 모양.</summary>
        private static bool Hoof(float x, float y, float centerX)
        {
            float dx = (x - centerX) / 2.4f;
            float dy = (y - 7.5f) / 5.5f;
            float taper = y > 7.5f ? 1f - (y - 7.5f) / 9f : 1f;
            return dx * dx / (taper * taper) + dy * dy <= 1f;
        }
    }
}
