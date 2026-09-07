using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// Human은 순수 데이터라 화면에 아무것도 그리지 않는다.
    /// 이 스크립트가 HumanManager의 데이터를 읽어서 SpriteRenderer가 붙은
    /// 뷰 GameObject를 만들고 위치를 매 프레임 동기화하는 역할만 담당한다.
    /// (Human 데이터 자체는 건드리지 않는다 — 뷰 전용)
    /// </summary>
    public class HumanViewManager : MonoBehaviour
    {
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private Sprite humanSprite;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder = 1;

        private readonly Dictionary<int, Transform> views = new Dictionary<int, Transform>();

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

                if (!human.IsAlive)
                {
                    continue;
                }

                Transform view = GetOrCreateView(human.Id);
                view.position = ResolveWorldPosition(human);
            }
        }

        private Transform GetOrCreateView(int humanId)
        {
            if (views.TryGetValue(humanId, out Transform existing) && existing != null)
            {
                return existing;
            }

            GameObject viewObject = new GameObject($"Human_{humanId}");
            viewObject.transform.SetParent(transform);

            SpriteRenderer renderer = viewObject.AddComponent<SpriteRenderer>();
            renderer.sprite = humanSprite;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;

            views[humanId] = viewObject.transform;
            return viewObject.transform;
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
