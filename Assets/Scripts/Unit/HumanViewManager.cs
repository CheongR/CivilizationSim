using System.Collections.Generic;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// Human은 순수 데이터라 화면에 아무것도 그리지 않는다.
    /// 이 스크립트가 HumanManager의 데이터를 읽어서 SpriteRenderer가 붙은
    /// 뷰 GameObject를 만들고 위치를 매 프레임 동기화하는 역할만 담당한다.
    /// (Human 데이터 자체는 건드리지 않는다 — 뷰 전용)
    ///
    /// UnitSelector가 들고 있는 선택 상태를 읽어서 선택된 유닛의 색을 바꿔 강조한다.
    /// v2: 안개(FogOfWar)로 지금 보이지 않는 사람은 그리지 않는다 — 신은 믿는 자를 통해서만 본다.
    /// 믿는 자는 머리 위에 작은 빛을 띄워 구분한다(임시 연출).
    /// </summary>
    public class HumanViewManager : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private UnitSelector unitSelector;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private Color believerColor = new Color(1f, 0.95f, 0.7f);
        [SerializeField] private Sprite humanSprite;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder = 1;
        [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color normalColor = Color.white;

        private readonly Dictionary<int, SpriteRenderer> views = new Dictionary<int, SpriteRenderer>();

        private void Awake()
        {
            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (movementSystem == null)
            {
                movementSystem = FindAnyObjectByType<HumanMovementSystem>();
            }

            if (unitSelector == null)
            {
                unitSelector = FindAnyObjectByType<UnitSelector>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindAnyObjectByType<FogOfWar>();
            }
        }

        private void LateUpdate()
        {
            if (humanManager == null || humanSprite == null)
            {
                return;
            }

            SyncViews();
        }

        private void SyncViews()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];
                SpriteRenderer view = GetOrCreateView(human.Id);
                bool visible = human.IsAlive && (fogOfWar == null || fogOfWar.IsVisible(human.Position));
                view.enabled = visible;

                if (!visible)
                {
                    continue;
                }

                view.transform.position = ResolveWorldPosition(human);
                bool selected = unitSelector != null && unitSelector.IsSelected(human.Id);
                view.color = selected ? selectedColor : human.IsBeliever ? believerColor : normalColor;
            }
        }

        private SpriteRenderer GetOrCreateView(int humanId)
        {
            if (views.TryGetValue(humanId, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject viewObject = new GameObject($"Human_{humanId}");
            viewObject.transform.SetParent(transform);

            SpriteRenderer renderer = viewObject.AddComponent<SpriteRenderer>();
            renderer.sprite = humanSprite;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;

            views[humanId] = renderer;
            return renderer;
        }

        private Vector3 ResolveWorldPosition(Human human)
        {
            // 이동 중이면 HumanMovementSystem이 들고 있는 타일 사이 보간 좌표를 쓰고,
            // 아니면 확정된 타일 좌표(Human.Position)를 그대로 쓴다.
            if (movementSystem != null && movementSystem.TryGetPrecisePosition(human.Id, out Vector2 precise))
            {
                return new Vector3(precise.x + 0.5f, precise.y + 0.5f, 0f);
            }

            return ToWorldPosition(human.Position);
        }

        private static Vector3 ToWorldPosition(Vector2Int tilePosition)
        {
            // Grid Cell Size가 1x1이므로 +0.5로 타일 칸 정중앙에 맞춘다.
            return new Vector3(tilePosition.x + 0.5f, tilePosition.y + 0.5f, 0f);
        }
    }
}
