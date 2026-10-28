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
    /// 믿는 자는 몸 색을 바꿔 구분한다(임시 연출).
    /// 꿈의 효과를 받고 있는 사람(ActiveDream)은 머리 위에 감정 색의 빛이 깜빡이며 떠 있다(2026-10-20 사용자 요청).
    /// 가호를 받고 있는 사람(ActiveBlessing)은 몸 뒤로 가호 색의 빛무리가 천천히 숨 쉬듯 퍼진다(2026-10-28).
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
        [Tooltip("앓는 사람(필수 25)은 푸르스름하게.")]
        [SerializeField] private Color sickColor = new Color(0.65f, 0.85f, 0.6f);

        [Header("꿈 표시")]
        [Tooltip("꿈의 효과를 받고 있는 사람 머리 위에 감정 색의 빛을 띄운다 — 꿈이 지금 적용 중임을 보여준다.")]
        [SerializeField] private Vector2 dreamMarkerOffset = new Vector2(0f, 0.7f);
        [SerializeField, Min(0f)] private float dreamMarkerPulseSpeed = 3f;

        private readonly Dictionary<int, SpriteRenderer> views = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> dreamMarkers = new Dictionary<int, SpriteRenderer>();
        private Sprite dreamMarkerSprite;
        private readonly Dictionary<int, SpriteRenderer> blessingAuras = new Dictionary<int, SpriteRenderer>();
        private Sprite blessingAuraSprite;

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
                SpriteRenderer marker = GetOrCreateDreamMarker(human.Id, view);
                marker.enabled = visible && human.ActiveDream != DreamEmotion.None;
                SpriteRenderer aura = GetOrCreateBlessingAura(human.Id, view);
                aura.enabled = visible && human.HasBlessing;

                if (!visible)
                {
                    continue;
                }

                view.transform.position = ResolveWorldPosition(human);
                bool selected = unitSelector != null && unitSelector.IsSelected(human.Id);
                view.color = selected ? selectedColor : human.Sick ? sickColor : human.IsBeliever ? believerColor : normalColor;

                if (marker.enabled)
                {
                    // 천천히 밝아졌다 어두워졌다 하며 위아래로 살짝 떠 있다 — 상태 표시가 아니라 "깃든 것"처럼 보이게.
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * dreamMarkerPulseSpeed + human.Id);
                    Color color = GetDreamColor(human.ActiveDream);
                    color.a = Mathf.Lerp(0.75f, 1f, pulse);
                    marker.color = color;
                    marker.transform.localPosition = new Vector3(dreamMarkerOffset.x, dreamMarkerOffset.y + pulse * 0.06f, 0f);
                }

                if (aura.enabled)
                {
                    // 꿈 표시보다 느리게 — 머무는 힘처럼 보이게.
                    float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.6f + human.Id);
                    Color color = GetBlessingColor(human.ActiveBlessing);
                    color.a = Mathf.Lerp(0.45f, 0.85f, breath);
                    aura.color = color;
                    float scale = Mathf.Lerp(0.95f, 1.15f, breath);
                    aura.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        /// <summary>감정별 색. 용기=금빛, 두려움=보라, 분노=붉은색, 평온=하늘색.</summary>
        private static Color GetDreamColor(DreamEmotion emotion)
        {
            switch (emotion)
            {
                case DreamEmotion.Courage: return new Color(1f, 0.78f, 0.25f);
                case DreamEmotion.Fear: return new Color(0.62f, 0.45f, 0.95f);
                case DreamEmotion.Anger: return new Color(1f, 0.32f, 0.25f);
                case DreamEmotion.Calm: return new Color(0.45f, 0.85f, 1f);
                default: return Color.clear;
            }
        }

        /// <summary>가호별 색. 용맹=붉은 주황, 사냥 솜씨=풀빛, 건강=흰 금빛.</summary>
        private static Color GetBlessingColor(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Valor: return new Color(1f, 0.45f, 0.2f);
                case BlessingKind.Hunting: return new Color(0.45f, 0.95f, 0.4f);
                case BlessingKind.Vitality: return new Color(1f, 0.95f, 0.7f);
                default: return Color.clear;
            }
        }

        private SpriteRenderer GetOrCreateBlessingAura(int humanId, SpriteRenderer view)
        {
            if (blessingAuras.TryGetValue(humanId, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject auraObject = new GameObject("BlessingAura");
            auraObject.transform.SetParent(view.transform, false);

            SpriteRenderer renderer = auraObject.AddComponent<SpriteRenderer>();
            renderer.sprite = GetBlessingAuraSprite();
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder - 1; // 몸 뒤
            renderer.enabled = false;

            blessingAuras[humanId] = renderer;
            return renderer;
        }

        /// <summary>
        /// 사람을 감싸는 빛무리(32x32, 코드 생성) — 가장자리 쪽이 밝은 고리이고 안쪽으로 옅어진다. 색은 SpriteRenderer.color로 입힌다.
        /// 고리 바깥에 어두운 선을 둬서 밝은 평원 위에서도 윤곽이 보이게 했다.
        /// </summary>
        private Sprite GetBlessingAuraSprite()
        {
            if (blessingAuraSprite != null)
            {
                return blessingAuraSprite;
            }

            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Vector2.Distance(new Vector2(x, y), center) / radius;
                    Color pixel = t <= 0.55f ? new Color(1f, 1f, 1f, 0.25f * t / 0.55f)
                        : t <= 0.85f ? new Color(1f, 1f, 1f, 0.9f)
                        : t <= 0.97f ? new Color(0.15f, 0.12f, 0.08f, 0.7f)
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            // PPU 20 — 32px = 1.6칸. 사람 스프라이트(1칸)보다 한 겹 크게 둘러싼다(2026-10-28 스크린샷: 1칸이면 몸에 가려 거의 안 보였다).
            blessingAuraSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 20f);
            return blessingAuraSprite;
        }

        private SpriteRenderer GetOrCreateDreamMarker(int humanId, SpriteRenderer view)
        {
            if (dreamMarkers.TryGetValue(humanId, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject markerObject = new GameObject("DreamMarker");
            markerObject.transform.SetParent(view.transform, false);

            SpriteRenderer renderer = markerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = GetDreamMarkerSprite();
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder + 1;
            renderer.enabled = false;

            dreamMarkers[humanId] = renderer;
            return renderer;
        }

        /// <summary>
        /// 가운데가 밝은 빛 방울 + 어두운 테두리(16x16, 코드 생성). 색은 SpriteRenderer.color로 입힌다.
        /// 테두리는 색을 곱해도 어둡게 남아서, 풀밭의 노란 식량 아이콘 위에서도 구분된다(2026-10-20 스크린샷 확인).
        /// </summary>
        private Sprite GetDreamMarkerSprite()
        {
            if (dreamMarkerSprite != null)
            {
                return dreamMarkerSprite;
            }

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float t = Vector2.Distance(new Vector2(x, y), center) / radius;
                    // 안쪽은 흰빛에 가깝게(색을 곱하면 밝은 중심), 그 바깥은 감정 색, 가장자리는 어두운 테두리.
                    Color pixel = t <= 0.3f ? new Color(1f, 1f, 1f, 1f)
                        : t <= 0.68f ? new Color(0.85f, 0.85f, 0.85f, 1f)
                        : t <= 0.92f ? new Color(0.12f, 0.1f, 0.08f, 1f)
                        : Color.clear;
                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            // Human 스프라이트와 같은 PPU 32 — 16px = 0.5칸.
            dreamMarkerSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
            return dreamMarkerSprite;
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
