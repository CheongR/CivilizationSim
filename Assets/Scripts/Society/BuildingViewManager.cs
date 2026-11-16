using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 건물이 생기면 맵 위에 마커를 띄운다. ResourceOverlayManager의 나무 아이콘과 같은 방식으로
    /// 이미지 파일 없이 코드로 16x16 픽셀아트를 그려 쓴다(진짜 아트는 로직이 끝난 뒤로 미룬다 —
    /// 10번 규칙 8항). 용도(BuildingType)마다 모양이 달라서(집/상자/모루) 색만으로 구분하던
    /// 이전 버전보다 한눈에 구분된다. 공사 중(IsComplete=false)에는 반투명, 완공되면 불투명해진다.
    /// </summary>
    public class BuildingViewManager : MonoBehaviour
    {
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField, Range(0.05f, 1f)] private float pendingAlpha = 0.45f;
        [SerializeField, Range(0.1f, 2f)] private float markerScale = 0.9f;
        [Tooltip("부족이 터를 옮기며 두고 간 건물의 색(임시값).")]
        [SerializeField] private Color AbandonedTint = new Color(0.45f, 0.42f, 0.4f);
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder = 1;

        private readonly Dictionary<int, SpriteRenderer> views = new Dictionary<int, SpriteRenderer>();
        private SettlementViewManager settlementView;
        private Dictionary<BuildingType, Sprite> typeSprites;

        private void Awake()
        {
            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }

            settlementView = GetComponent<SettlementViewManager>();

            typeSprites = new Dictionary<BuildingType, Sprite>
            {
                { BuildingType.Residence, CreateResidenceSprite() },
                { BuildingType.Warehouse, CreateWarehouseSprite() },
                { BuildingType.Workshop, CreateWorkshopSprite() },
                { BuildingType.Farm, CreateFarmSprite() },
            };
        }

        private void LateUpdate()
        {
            if (buildingManager == null)
            {
                return;
            }

            IReadOnlyList<Building> buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (!views.TryGetValue(building.Id, out SpriteRenderer renderer))
                {
                    renderer = CreateMarker(building);
                    views[building.Id] = renderer;
                }

                float alpha = building.IsComplete ? 1f : pendingAlpha;
                Color tint = Color.white;

                if (settlementView != null && settlementView.VisualConfig != null)
                {
                    // 부족 색을 옅게 섞는다 — 부족이 다르면 색으로 바로 구분된다
                    tint = Color.Lerp(Color.white, settlementView.VisualConfig.GetTribeColor(building.TribeId), settlementView.VisualConfig.TribeBuildingTint);
                }

                if (building.Abandoned)
                {
                    tint = AbandonedTint; // 두고 간 건물은 부족 색 없이 어둡게
                }

                renderer.color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            // 없어진 건물(수치 부족이 된 부족 — 부족 고르기)의 표시를 지운다
            if (views.Count > buildings.Count)
            {
                HashSet<int> alive = new HashSet<int>();

                for (int i = 0; i < buildings.Count; i++)
                {
                    alive.Add(buildings[i].Id);
                }

                List<int> stale = new List<int>();

                foreach (KeyValuePair<int, SpriteRenderer> pair in views)
                {
                    if (!alive.Contains(pair.Key))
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
        }

        private SpriteRenderer CreateMarker(Building building)
        {
            GameObject markerObject = new GameObject($"Building_{building.Id}_{building.Type}");
            markerObject.transform.SetParent(transform);

            // 스프라이트 자체는 1x1 타일 크기라서, 차지하는 타일 수(Size)만큼 늘리고
            // 왼쪽 아래 모서리(Position)에서 정중앙으로 위치를 옮긴다.
            Vector2Int size = building.Size;
            markerObject.transform.position = new Vector3(building.Position.x + size.x * 0.5f, building.Position.y + size.y * 0.5f, 0f);
            markerObject.transform.localScale = new Vector3(size.x * markerScale, size.y * markerScale, 1f);

            SpriteRenderer renderer = markerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = typeSprites[building.Type];
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;

            return renderer;
        }

        /// <summary>집 모양 — 사각 벽 + 문 + 삼각 지붕.</summary>
        private static Sprite CreateResidenceSprite()
        {
            Color wall = new Color(0.75f, 0.65f, 0.45f);
            Color door = new Color(0.35f, 0.22f, 0.12f);
            Color roof = new Color(0.55f, 0.35f, 0.2f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (y <= 5)
                {
                    if (x < 3 || x > 12)
                    {
                        return Color.clear;
                    }

                    return x >= 7 && x <= 8 && y <= 2 ? door : wall;
                }

                int level = y - 6;
                int halfWidth = Mathf.Max(0, 8 - level);
                return Mathf.Abs(x - 8) <= halfWidth ? roof : Color.clear;
            });
        }

        /// <summary>창고 모양 — 평지붕 널빤지 상자.</summary>
        private static Sprite CreateWarehouseSprite()
        {
            Color body = new Color(0.55f, 0.4f, 0.22f);
            Color plank = new Color(0.4f, 0.28f, 0.14f);
            Color trim = new Color(0.3f, 0.2f, 0.1f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (x < 1 || x > 14 || y > 13)
                {
                    return Color.clear;
                }

                if (y >= 12)
                {
                    return trim; // 평지붕 테두리
                }

                return y % 3 == 0 ? plank : body; // 가로 널빤지 줄무늬
            });
        }

        /// <summary>작업장 모양 — 모루(받침대+몸통+넓은 윗면) + 불꽃.</summary>
        private static Sprite CreateWorkshopSprite()
        {
            Color metal = new Color(0.3f, 0.3f, 0.32f);
            Color highlight = new Color(0.6f, 0.6f, 0.65f);
            Color fire = new Color(0.85f, 0.45f, 0.1f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (y <= 1)
                {
                    return (x >= 4 && x <= 6) || (x >= 9 && x <= 11) ? metal : Color.clear; // 받침대(발)
                }

                if (y <= 6)
                {
                    return x >= 6 && x <= 9 ? metal : Color.clear; // 몸통
                }

                if (y <= 9)
                {
                    if (x < 2 || x > 13)
                    {
                        return Color.clear;
                    }

                    return y == 9 ? highlight : metal; // 넓은 윗면
                }

                return y >= 12 && y <= 13 && x >= 7 && x <= 8 ? fire : Color.clear; // 불꽃
            });
        }

        /// <summary>밭 모양 — 갈아놓은 고랑(가로줄) 위에 작물(작은 녹색 점) 3줄.</summary>
        private static Sprite CreateFarmSprite()
        {
            Color soil = new Color(0.45f, 0.33f, 0.2f);
            Color furrow = new Color(0.33f, 0.23f, 0.13f);
            Color crop = new Color(0.4f, 0.68f, 0.26f);

            return CreateIconSprite(16, (x, y) =>
            {
                if (x < 1 || x > 14 || y < 1 || y > 14)
                {
                    return Color.clear;
                }

                bool cropRow = y == 3 || y == 7 || y == 11;

                if (cropRow)
                {
                    return x % 3 != 0 ? crop : furrow;
                }

                return (y % 4 == 0) ? furrow : soil;
            });
        }

        private static Sprite CreateIconSprite(int size, Func<int, int, Color> pixelAt)
        {
            Texture2D texture = new Texture2D(size, size)
            {
                filterMode = FilterMode.Point
            };

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = pixelAt(x, y);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
