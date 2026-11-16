using System.Collections.Generic;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 정착지가 생기면 맵 위에 눈에 보이는 마커를 하나 띄운다.
    /// 7번 "시뮬레이션 해상도 분리(LOD)" 설계상 정착지는 "아이콘 하나"로 표시하기로
    /// 되어 있어서(타 부족은 개별 유닛 없이 정착지 아이콘만 가짐), 나중에 진짜
    /// 아이콘/아트로 바꾸기 전까지 쓸 자리표시자를 코드로 직접 그린다 — 이미지 파일이
    /// 따로 필요 없고, 그만큼 Tile Palette 같은 Editor 작업도 줄어든다.
    /// Settlement(순수 데이터)는 이 스크립트가 건드리지 않는다 — HumanViewManager와 같은 뷰 전용 패턴.
    /// 2026-11-02 "메인 화면 가독성 개선" 3단계: visualConfig가 있으면 노란 사각형 대신 모닥불 + 부족 이름표 + 정착 범위 점선 원
    /// (반지름 = 정착지 건설 반경 + 0.5칸 — 그 반경 안 칸의 중심을 덮는다). 없으면 예전 사각형.
    /// </summary>
    public class SettlementViewManager : MonoBehaviour
    {
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private Color markerColor = new Color(1f, 0.82f, 0.2f); // 골드색 — 지형 색과 안 겹치게
        [SerializeField, Range(0.1f, 2f)] private float markerScale = 0.9f;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder = 1;
        [Header("월드 표시 (2026-11-02)")]
        [SerializeField] private WorldVisualConfig visualConfig;
        [SerializeField] private TribeManager tribeManager;

        private readonly Dictionary<int, Transform> views = new Dictionary<int, Transform>();
        private Sprite markerSprite;

        /// <summary>월드 표시 값 — 같은 오브젝트의 이웃 부족 표시·건물 표시가 부족 색을 읽는다.</summary>
        public WorldVisualConfig VisualConfig => visualConfig;

        private void Awake()
        {
            if (settlementManager == null)
            {
                settlementManager = FindAnyObjectByType<SettlementManager>();
            }

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            markerSprite = visualConfig != null ? WorldSprites.Campfire() : CreateSquareSprite(markerColor);
        }

        private void LateUpdate()
        {
            if (settlementManager == null)
            {
                return;
            }

            IReadOnlyList<Settlement> settlements = settlementManager.Settlements;

            for (int i = 0; i < settlements.Count; i++)
            {
                Settlement settlement = settlements[i];

                if (views.TryGetValue(settlement.Id, out Transform marker))
                {
                    // 터를 옮기면(BandOrderSystem) 마커도 새 자리로 간다
                    if (marker != null)
                    {
                        marker.position = new Vector3(settlement.Position.x + 0.5f, settlement.Position.y + 0.5f, 0f);
                    }

                    continue;
                }

                CreateMarker(settlement);
            }

            // 없어진 정착지(수치 부족이 된 부족 — 부족 고르기)의 표시를 지운다
            if (views.Count > settlements.Count)
            {
                RemoveStaleViews(settlements);
            }
        }

        private void RemoveStaleViews(IReadOnlyList<Settlement> settlements)
        {
            List<int> stale = new List<int>();

            foreach (KeyValuePair<int, Transform> pair in views)
            {
                if (settlementManager.GetSettlement(pair.Key) == null)
                {
                    stale.Add(pair.Key);
                }
            }

            for (int i = 0; i < stale.Count; i++)
            {
                if (views[stale[i]] != null)
                {
                    Destroy(views[stale[i]].gameObject);
                }

                views.Remove(stale[i]);
            }
        }

        private void CreateMarker(Settlement settlement)
        {
            GameObject markerObject = new GameObject($"Settlement_{settlement.Id}_{settlement.Name}");
            markerObject.transform.SetParent(transform);
            markerObject.transform.position = new Vector3(settlement.Position.x + 0.5f, settlement.Position.y + 0.5f, 0f);
            SpriteRenderer renderer = markerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = markerSprite;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;

            if (visualConfig != null)
            {
                // 모닥불은 1칸 크기 그대로, 자원 타일맵(1) 위에 — 이름표·범위 원은 자식
                renderer.sortingOrder = sortingOrder + 1;
                Tribe tribe = tribeManager != null ? tribeManager.GetTribe(settlement.TribeId) : null;
                AddRangeCircle(markerObject.transform, tribe);
                // 이름표 바탕을 부족 색으로 — 부족이 다르면 색으로 바로 구분된다
                Color plateBackground = visualConfig.NameplateBackground;

                if (tribe != null)
                {
                    Color tribeColor = visualConfig.GetTribeColor(tribe.Id) * 0.55f;
                    plateBackground = new Color(tribeColor.r, tribeColor.g, tribeColor.b, Mathf.Max(0.85f, plateBackground.a));
                }

                WorldNameplate plate = WorldNameplate.Create(markerObject.transform, "NamePlate", visualConfig.SettlementNameWorldHeight,
                    visualConfig.NameplateTextColor, plateBackground, sortingOrder + 20);
                plate.transform.localPosition = new Vector3(0f, visualConfig.SettlementNameOffsetY, 0f);
                plate.SetText(tribe != null ? tribe.Name : settlement.Name); // 사용자 결정: 정착지 이름 대신 부족 이름
            }
            else
            {
                markerObject.transform.localScale = new Vector3(markerScale, markerScale, 1f);
            }

            views[settlement.Id] = markerObject.transform;

            Debug.Log($"[SettlementViewManager] {settlement.Name} 정착지 마커 표시 at {settlement.Position}.");
        }

        private void AddRangeCircle(Transform parent, Tribe tribe)
        {
            if (settlementManager == null)
            {
                return;
            }

            GameObject circle = new GameObject("RangeCircle");
            circle.transform.SetParent(parent, false);
            float diameter = (settlementManager.FoundingRadius + 0.5f) * 2f;
            circle.transform.localScale = new Vector3(diameter, diameter, 1f);
            SpriteRenderer renderer = circle.AddComponent<SpriteRenderer>();
            renderer.sprite = WorldSprites.DashedCircle();
            Color color = visualConfig.SettlementRangeColor;

            if (tribe != null)
            {
                color = visualConfig.GetTribeColor(tribe.Id);
                color.a = visualConfig.TribeRangeAlpha;
            }

            renderer.color = color;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder; // 자원 타일맵과 같은 층 — 사람·모닥불 아래
        }

        private static Sprite CreateSquareSprite(Color color)
        {
            const int pixelSize = 8;
            Texture2D texture = new Texture2D(pixelSize, pixelSize)
            {
                filterMode = FilterMode.Point
            };

            Color[] pixels = new Color[pixelSize * pixelSize];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, pixelSize, pixelSize), new Vector2(0.5f, 0.5f), pixelSize);
        }
    }
}
