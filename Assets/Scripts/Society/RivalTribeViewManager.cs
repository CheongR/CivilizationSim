using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 타 부족 정착지 아이콘(7번 LOD "타 부족은 맵에 정착지 아이콘 하나"). 플레이어 부족이 **알게 된** 부족만 보인다 — 정찰하지 않으면 지도에 없다.
    /// 흡수·해산된 부족은 지운다. 아이콘은 코드로 만든 16x16 붉은 움막(임시 아트).
    /// </summary>
    public class RivalTribeViewManager : MonoBehaviour
    {
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField, Tooltip("안개(50) 위 — 알게 된 부족은 안개 속에서도 위치를 안다.")] private int sortingOrder = 60;

        private readonly Dictionary<int, SpriteRenderer> markers = new Dictionary<int, SpriteRenderer>();
        private Sprite sprite;
        private SettlementViewManager settlementView;

        private void Awake()
        {
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            settlementView = GetComponent<SettlementViewManager>();
        }

        private void LateUpdate()
        {
            if (tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (!tribe.IsNumeric)
                {
                    continue;
                }

                SpriteRenderer marker = GetOrCreate(tribe);
                marker.enabled = tribe.Known && !tribe.Dissolved;

                // 부족 색 — 지붕이 흰색이라 색이 그대로 보인다
                if (settlementView != null && settlementView.VisualConfig != null)
                {
                    marker.color = settlementView.VisualConfig.GetTribeColor(tribe.Id);
                }
                marker.transform.position = new Vector3(tribe.SettlementPosition.x + 0.5f, tribe.SettlementPosition.y + 0.5f, 0f);
            }
        }

        private SpriteRenderer GetOrCreate(Tribe tribe)
        {
            if (markers.TryGetValue(tribe.Id, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject($"Rival_{tribe.Name}");
            go.transform.SetParent(transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = GetSprite();
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
            renderer.transform.localScale = new Vector3(2f, 2f, 1f);
            markers[tribe.Id] = renderer;
            return renderer;
        }

        /// <summary>붉은 지붕 움막 — 플레이어 정착지(금색)와 구분된다.</summary>
        private Sprite GetSprite()
        {
            if (sprite != null)
            {
                return sprite;
            }

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color roof = new Color(0.95f, 0.95f, 0.95f); // 부족 색을 곱해 칠한다
            Color wall = new Color(0.45f, 0.32f, 0.22f);
            Color outline = new Color(0.1f, 0.07f, 0.05f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color pixel = Color.clear;
                    int fromCenter = Mathf.Abs(x - 7);

                    if (y >= 8 && y <= 14 && fromCenter <= 14 - y)
                    {
                        pixel = fromCenter == 14 - y || y == 8 ? outline : roof;
                    }
                    else if (y >= 2 && y < 8 && x >= 3 && x <= 11)
                    {
                        pixel = x == 3 || x == 11 || y == 2 ? outline : (x >= 6 && x <= 8 && y <= 5 ? outline : wall);
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
            return sprite;
        }
    }
}
