using System.Collections.Generic;
using CivilizationSim.Society;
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
    /// v2: 안개(FogOfWar)로 지금 보이지 않는 사람은 그리지 않는다 — 플레이어는 믿는 자를 통해서만 본다.
    /// 믿는 자는 몸 색을 바꿔 구분한다(임시 연출).
    /// 꿈의 효과를 받고 있는 사람(ActiveDream)은 머리 위에 감정 색의 빛이 깜빡이며 떠 있다(2026-10-20 사용자 요청).
    /// 가호를 받고 있는 사람(ActiveBlessing)은 몸 뒤로 가호 색의 빛무리가 천천히 숨 쉬듯 퍼진다(2026-10-28).
    /// 2026-11-02 "메인 화면 가독성 개선" 2단계: visualConfig가 있으면 몸을 코드로 다시 그리고(밝은 두 색 + 어두운 외곽선),
    /// 발밑 그림자, 선택 링(선택 표시를 몸 색 바꾸기에서 링으로), 지도자 별 + 이름표를 붙인다. 없으면 예전 방식(human.png + 색 바꾸기).
    /// 그리는 순서: 그림자·링·가호 빛무리(sortingOrder) → 몸(+1) → 꿈 빛(+2) → 이름표(+3, +4). 자원 타일맵(1) 위라 숲에서도 그림자가 보인다.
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

        [Header("월드 표시 (2026-11-02)")]
        [Tooltip("몸·그림자·선택 링·지도자 이름표 색과 크기. 비우면 예전 방식(human.png + 몸 색 바꾸기).")]
        [SerializeField] private WorldVisualConfig visualConfig;
        [SerializeField] private TribeManager tribeManager;

        [Header("꿈 표시")]
        [Tooltip("꿈의 효과를 받고 있는 사람 머리 위에 감정 색의 빛을 띄운다 — 꿈이 지금 적용 중임을 보여준다.")]
        [SerializeField] private Vector2 dreamMarkerOffset = new Vector2(0f, 0.7f);
        [SerializeField, Min(0f)] private float dreamMarkerPulseSpeed = 3f;

        private readonly Dictionary<int, SpriteRenderer> views = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> dreamMarkers = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> sleepMarks = new Dictionary<int, SpriteRenderer>();
        private Sprite dreamMarkerSprite;
        private readonly Dictionary<int, SpriteRenderer> blessingAuras = new Dictionary<int, SpriteRenderer>();
        private Sprite blessingAuraSprite;
        private readonly Dictionary<int, SpriteRenderer> shadows = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> selectionRings = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, WorldNameplate> leaderPlates = new Dictionary<int, WorldNameplate>();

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

            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            if (visualConfig != null)
            {
                humanSprite = WorldSprites.Unit(visualConfig);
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
                SyncSleepMark(human, view, visible && human.State == HumanState.Sleeping);
                bool selected = unitSelector != null && unitSelector.IsSelected(human.Id);

                if (visualConfig != null)
                {
                    SyncFeetAndPlate(human, view, visible, selected);
                }

                if (!visible)
                {
                    continue;
                }

                view.transform.position = ResolveWorldPosition(human);

                if (visualConfig != null)
                {
                    // 몸 색 = 부족 색 × 믿음·병 색 — 부족이 다르면 몸 색으로 바로 구분된다. 선택은 발밑 링으로 보여 준다
                    Color tribeColor = human.HasTribe ? visualConfig.GetTribeColor(human.TribeId) : Color.white;
                    view.color = tribeColor * (human.Sick ? visualConfig.SickTint : human.IsBeliever ? visualConfig.BelieverTint : Color.white);
                }
                else
                {
                    view.color = selected ? selectedColor : human.Sick ? sickColor : human.IsBeliever ? believerColor : normalColor;
                }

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

        /// <summary>발밑 그림자·선택 링·지도자 별 + 이름표를 켜고 끈다. 안개로 안 보이는 사람은 전부 끈다.</summary>
        private void SyncFeetAndPlate(Human human, SpriteRenderer view, bool visible, bool selected)
        {
            SpriteRenderer shadow = GetOrCreateFeetSprite(shadows, human.Id, view, "Shadow", WorldSprites.SoftEllipse(),
                visualConfig.UnitShadowColor, visualConfig.UnitShadowSize);
            shadow.enabled = visible;

            SpriteRenderer ring = GetOrCreateFeetSprite(selectionRings, human.Id, view, "SelectionRing", WorldSprites.EllipseRing(),
                visualConfig.SelectionRingColor, visualConfig.SelectionRingSize);
            ring.enabled = visible && selected;

            bool leader = tribeManager != null && tribeManager.IsLeader(human);

            if (!leaderPlates.TryGetValue(human.Id, out WorldNameplate plate) || plate == null)
            {
                if (!leader)
                {
                    return;
                }

                plate = WorldNameplate.Create(view.transform, "LeaderPlate", visualConfig.NameplateWorldHeight, visualConfig.NameplateTextColor,
                    visualConfig.NameplateBackground, sortingOrder + 3, WorldSprites.Star(), visualConfig.LeaderStarColor);
                plate.transform.localPosition = new Vector3(0f, visualConfig.NameplateOffsetY, 0f);
                leaderPlates[human.Id] = plate;
            }

            plate.gameObject.SetActive(visible && leader);

            if (visible && leader)
            {
                plate.SetText(human.Name);
            }
        }

        /// <summary>발밑에 까는 납작한 스프라이트(그림자·링). sprite는 가로 1칸이라 size(칸)를 그대로 크기로 쓴다.</summary>
        private SpriteRenderer GetOrCreateFeetSprite(Dictionary<int, SpriteRenderer> map, int humanId, SpriteRenderer view, string name,
            Sprite sprite, Color color, Vector2 size)
        {
            if (map.TryGetValue(humanId, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject feetObject = new GameObject(name);
            feetObject.transform.SetParent(view.transform, false);
            feetObject.transform.localPosition = new Vector3(0f, visualConfig.UnitFeetOffset, 0f);
            float aspect = sprite.rect.height / sprite.rect.width;
            feetObject.transform.localScale = new Vector3(size.x, size.y / aspect, 1f);

            SpriteRenderer renderer = feetObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerName = sortingLayerName;
            renderer.sortingOrder = sortingOrder;
            renderer.enabled = false;

            map[humanId] = renderer;
            return renderer;
        }

        /// <summary>감정별 색. 용기=금빛, 두려움=보라, 분노=붉은색, 평온=하늘색.</summary>
        public static Color GetDreamColor(DreamEmotion emotion)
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
        public static Color GetBlessingColor(BlessingKind kind)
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
            renderer.sortingOrder = sortingOrder; // 몸 뒤(몸은 sortingOrder + 1)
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

        /// <summary>자는 사람 머리 위에 "z"를 띄운다(천천히 떠오르며 흐려지기를 되풀이). 멈춘 동안에도 움직인다.</summary>
        private void SyncSleepMark(Human human, SpriteRenderer view, bool sleeping)
        {

            if (!sleepMarks.TryGetValue(human.Id, out SpriteRenderer mark) || mark == null)
            {
                if (!sleeping)
                {
                    return;
                }

                GameObject markObject = new GameObject("SleepMark");
                markObject.transform.SetParent(view.transform, false);
                mark = markObject.AddComponent<SpriteRenderer>();
                mark.sprite = WorldSprites.SleepMark();
                mark.sortingLayerName = sortingLayerName;
                mark.sortingOrder = sortingOrder + 2;
                sleepMarks[human.Id] = mark;
            }

            mark.enabled = sleeping;

            if (sleeping)
            {
                float rise = Mathf.Repeat(Time.unscaledTime * 0.5f + human.Id * 0.37f, 1f);
                mark.transform.localPosition = new Vector3(0.3f, 0.45f + rise * 0.3f, 0f);
                mark.color = new Color(1f, 1f, 1f, 1f - rise * 0.8f);
            }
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
            renderer.sortingOrder = sortingOrder + 2;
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
            renderer.sortingOrder = sortingOrder + 1; // 그림자·링 위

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
