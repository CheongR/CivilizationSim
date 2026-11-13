using System.Collections.Generic;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>
    /// AnimalManager의 데이터를 읽어 동물을 그린다(HumanViewManager와 같은 뷰 전용 구조).
    /// 스프라이트는 이미지 파일 없이 코드로 만든 16x16 픽셀아트다(ResourceOverlayManager와 같은 방식, 임시 아트).
    ///
    /// 안개(FogOfWar)로 지금 보이지 않는 칸의 동물은 그리지 않는다 — 플레이어는 믿는 자·빙의 동물·성소를 통해서만 본다.
    /// 빙의 중인 동물은 금빛으로 빛나고 조금 크게 그린다.
    /// 2026-11-02 "메인 화면 가독성 개선" 3단계: 적대 동물(visualConfig.IsHostile)은 발밑 붉은 링 + 종 이름표.
    /// 플레이어가 빙의한 짐승은 HuntSignViewManager의 금빛 고리와 겹치지 않게 그동안(+빙의가 끝난 뒤 잠시) 붉은 링·이름표를 숨긴다.
    /// </summary>
    public class AnimalViewManager : MonoBehaviour
    {
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private int sortingOrder = 2;
        [SerializeField] private Color possessedTint = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private WorldVisualConfig visualConfig;
        [SerializeField] private UnitSelector unitSelector;

        private readonly Dictionary<int, SpriteRenderer> views = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> selectionRings = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<AnimalShape, Sprite> sprites = new Dictionary<AnimalShape, Sprite>();
        private readonly Dictionary<int, SpriteRenderer> hostileRings = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, WorldNameplate> hostilePlates = new Dictionary<int, WorldNameplate>();
        private readonly Dictionary<int, SpriteRenderer> sacredGlows = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<int, SpriteRenderer> sleepMarks = new Dictionary<int, SpriteRenderer>();

        private void Awake()
        {
            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (fogOfWar == null)
            {
                fogOfWar = FindAnyObjectByType<FogOfWar>();
            }

            if (unitSelector == null)
            {
                unitSelector = FindAnyObjectByType<UnitSelector>();
            }
        }

        private void OnEnable()
        {
            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (animalManager != null)
            {
                animalManager.AnimalRemoved += HandleAnimalRemoved;
            }
        }

        private void OnDisable()
        {
            if (animalManager != null)
            {
                animalManager.AnimalRemoved -= HandleAnimalRemoved;
            }
        }

        /// <summary>목록에서 빠진 짐승의 오브젝트를 치운다(둘레 표시·이름표·빛은 그 자식이라 같이 없어진다).</summary>
        private void HandleAnimalRemoved(Animal animal)
        {
            if (views.TryGetValue(animal.Id, out SpriteRenderer view) && view != null)
            {
                Destroy(view.gameObject);
            }

            views.Remove(animal.Id);
            selectionRings.Remove(animal.Id);
            hostileRings.Remove(animal.Id);
            hostilePlates.Remove(animal.Id);
            sacredGlows.Remove(animal.Id);
            sleepMarks.Remove(animal.Id);
        }

        private void LateUpdate()
        {
            if (animalManager == null)
            {
                return;
            }

            IReadOnlyList<Animal> animals = animalManager.Animals;

            for (int i = 0; i < animals.Count; i++)
            {
                Animal animal = animals[i];
                AnimalSpecies species = animalManager.GetSpecies(animal);

                if (species == null)
                {
                    continue;
                }

                SpriteRenderer view = GetOrCreateView(animal, species);
                bool visible = animal.IsAlive && (fogOfWar == null || fogOfWar.IsVisible(animal.Tile));
                view.enabled = visible;

                if (visualConfig != null && visualConfig.IsHostile(species.Danger))
                {
                    bool godTouched = animal.IsPossessed
                        || (animal.LastPossessedTime > 0f && Time.time - animal.LastPossessedTime < visualConfig.HostileRingHideAfterPossess);
                    SyncHostileMarks(animal, species, view, visible && !godTouched);
                }

                SyncSelectionRing(animal, view, visible && unitSelector != null && unitSelector.SelectedAnimalId == animal.Id);
                SyncSacredGlow(animal, species, view, visible && animal.IsSacred);
                SyncSleepMark(animal, view, visible && animal.IsSleeping);

                if (!visible)
                {
                    continue;
                }

                view.transform.position = new Vector3(animal.Position.x + 0.5f, animal.Position.y + 0.5f, 0f);
                view.color = animal.IsPossessed ? possessedTint : animal.IsSacred ? species.SacredColor : species.Color;
                // 깃든 짐승은 크게, 무리의 우두머리는 조금 크게
                view.transform.localScale = animal.IsPossessed ? Vector3.one * 1.25f : animal.IsAlpha ? Vector3.one * 1.15f : Vector3.one;

                // 왼쪽으로 가면 좌우를 뒤집는다
                float dx = animal.IsPossessed ? animal.PossessInput.x : (animal.HasTarget ? animal.Target.x - animal.Position.x : 0f);

                if (Mathf.Abs(dx) > 0.01f)
                {
                    view.flipX = dx < 0f;
                }
            }
        }

        private void SyncHostileMarks(Animal animal, AnimalSpecies species, SpriteRenderer view, bool show)
        {
            if (!hostileRings.TryGetValue(animal.Id, out SpriteRenderer ring) || ring == null)
            {
                GameObject ringObject = new GameObject("HostileRing");
                ringObject.transform.SetParent(view.transform, false);
                ringObject.transform.localPosition = new Vector3(0f, visualConfig.UnitFeetOffset, 0f);
                Sprite sprite = WorldSprites.EllipseRing();
                float aspect = sprite.rect.height / sprite.rect.width;
                ringObject.transform.localScale = new Vector3(visualConfig.HostileRingSize.x, visualConfig.HostileRingSize.y / aspect, 1f);
                ring = ringObject.AddComponent<SpriteRenderer>();
                ring.sprite = sprite;
                ring.color = visualConfig.HostileRingColor;
                ring.sortingOrder = sortingOrder - 1 < 2 ? 2 : sortingOrder - 1; // 자원 타일맵(1) 위, 몸 아래
                hostileRings[animal.Id] = ring;

                WorldNameplate plate = WorldNameplate.Create(view.transform, "HostilePlate", visualConfig.HostileNameWorldHeight,
                    visualConfig.HostileNameColor, visualConfig.NameplateBackground, sortingOrder + 20);
                plate.transform.localPosition = new Vector3(0f, visualConfig.HostileNameOffsetY, 0f);
                plate.SetText(animalManager.GetDisplayName(animal));
                hostilePlates[animal.Id] = plate;
            }

            ring.enabled = show;
            hostilePlates[animal.Id].gameObject.SetActive(show);
        }

        /// <summary>특이 개체(영묘한 짐승) 둘레의 빛 — 천천히 밝아졌다 어두워진다. 몸 뒤에 그린다.</summary>
        private void SyncSacredGlow(Animal animal, AnimalSpecies species, SpriteRenderer view, bool show)
        {
            if (!sacredGlows.TryGetValue(animal.Id, out SpriteRenderer glow) || glow == null)
            {
                if (!show)
                {
                    return;
                }

                GameObject glowObject = new GameObject("SacredGlow");
                glowObject.transform.SetParent(view.transform, false);
                glow = glowObject.AddComponent<SpriteRenderer>();
                glow.sprite = WorldSprites.SoftEllipse();
                glow.sortingOrder = sortingOrder - 1 < 2 ? 2 : sortingOrder - 1;
                sacredGlows[animal.Id] = glow;
            }

            glow.enabled = show;

            if (!show)
            {
                return;
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f + animal.Id);
            Color color = species.SacredColor;
            float alphaMin = visualConfig != null ? visualConfig.SacredGlowAlphaMin : 0.1f;
            float alphaMax = visualConfig != null ? visualConfig.SacredGlowAlphaMax : 0.25f;
            color.a = Mathf.Lerp(alphaMin, alphaMax, breath);
            glow.color = color;
            float size = Mathf.Lerp(1.5f, 1.8f, breath);
            float aspect = glow.sprite.rect.height / glow.sprite.rect.width;
            glow.transform.localScale = new Vector3(size, size / aspect, 1f);
        }

        /// <summary>자는 짐승 머리 위에 "z"를 띄운다(천천히 떠오르며 흐려지기를 되풀이). 멈춘 동안에도 움직인다.</summary>
        private void SyncSleepMark(Animal animal, SpriteRenderer view, bool show)
        {
            if (!sleepMarks.TryGetValue(animal.Id, out SpriteRenderer mark) || mark == null)
            {
                if (!show)
                {
                    return;
                }

                GameObject markObject = new GameObject("SleepMark");
                markObject.transform.SetParent(view.transform, false);
                mark = markObject.AddComponent<SpriteRenderer>();
                mark.sprite = WorldSprites.SleepMark();
                mark.sortingLayerID = view.sortingLayerID;
                mark.sortingOrder = sortingOrder + 2;
                sleepMarks[animal.Id] = mark;
            }

            mark.enabled = show;

            if (show)
            {
                float rise = Mathf.Repeat(Time.unscaledTime * 0.5f + animal.Id * 0.37f, 1f);
                mark.transform.localPosition = new Vector3(0.3f, 0.4f + rise * 0.3f, 0f);
                mark.color = new Color(1f, 1f, 1f, 1f - rise * 0.8f);
            }
        }

        /// <summary>클릭으로 고른 동물 발밑에 사람과 같은 선택 링을 그린다(정보 보기용 선택).</summary>
        private void SyncSelectionRing(Animal animal, SpriteRenderer view, bool show)
        {
            if (visualConfig == null)
            {
                return;
            }

            if (!selectionRings.TryGetValue(animal.Id, out SpriteRenderer ring) || ring == null)
            {
                if (!show)
                {
                    return;
                }

                GameObject ringObject = new GameObject("SelectionRing");
                ringObject.transform.SetParent(view.transform, false);
                ringObject.transform.localPosition = new Vector3(0f, visualConfig.UnitFeetOffset, 0f);
                Sprite sprite = WorldSprites.EllipseRing();
                float aspect = sprite.rect.height / sprite.rect.width;
                ringObject.transform.localScale = new Vector3(visualConfig.SelectionRingSize.x, visualConfig.SelectionRingSize.y / aspect, 1f);
                ring = ringObject.AddComponent<SpriteRenderer>();
                ring.sprite = sprite;
                ring.color = visualConfig.SelectionRingColor;
                ring.sortingOrder = sortingOrder - 1 < 2 ? 2 : sortingOrder - 1;
                selectionRings[animal.Id] = ring;
            }

            ring.enabled = show;
        }

        private SpriteRenderer GetOrCreateView(Animal animal, AnimalSpecies species)
        {
            if (views.TryGetValue(animal.Id, out SpriteRenderer existing) && existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject($"{species.DisplayName}_{animal.Id}");
            go.transform.SetParent(transform);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = GetSprite(species.Shape);
            renderer.sortingOrder = sortingOrder;
            views[animal.Id] = renderer;
            return renderer;
        }

        private Sprite GetSprite(AnimalShape shape)
        {
            if (sprites.TryGetValue(shape, out Sprite sprite))
            {
                return sprite;
            }

            sprite = CreateSprite(shape);
            sprites[shape] = sprite;
            return sprite;
        }

        // 흰색 계열로 그리고 색은 SpriteRenderer.color로 입힌다(종 색·빙의 색을 같은 스프라이트로).
        private static Sprite CreateSprite(AnimalShape shape)
        {
            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color body = Color.white;
            Color dark = new Color(0.35f, 0.35f, 0.35f, 1f);
            Color[] pixels = new Color[size * size];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }

            void Fill(int x0, int y0, int x1, int y1, Color color)
            {
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        if (x >= 0 && y >= 0 && x < size && y < size)
                        {
                            pixels[y * size + x] = color;
                        }
                    }
                }
            }

            switch (shape)
            {
                case AnimalShape.Deer:
                    Fill(3, 6, 11, 9, body);      // 몸통
                    Fill(4, 2, 4, 5, dark);       // 다리
                    Fill(10, 2, 10, 5, dark);
                    Fill(11, 9, 13, 12, body);    // 목·머리
                    Fill(12, 13, 12, 15, dark);   // 뿔
                    Fill(14, 13, 14, 15, dark);
                    Fill(11, 14, 11, 14, dark);
                    break;
                case AnimalShape.Wolf:
                    Fill(2, 5, 11, 8, body);      // 몸통
                    Fill(3, 2, 3, 4, dark);       // 다리
                    Fill(10, 2, 10, 4, dark);
                    Fill(11, 6, 14, 9, body);     // 머리
                    Fill(12, 10, 12, 11, body);   // 귀
                    Fill(14, 6, 15, 7, dark);     // 주둥이
                    Fill(0, 7, 1, 9, body);       // 꼬리
                    break;
                case AnimalShape.Bird:
                    Fill(6, 6, 9, 8, body);       // 몸
                    Fill(2, 8, 5, 9, body);       // 왼쪽 날개
                    Fill(10, 8, 13, 9, body);
                    Fill(1, 10, 2, 10, body);
                    Fill(13, 10, 14, 10, body);
                    Fill(9, 7, 10, 7, dark);      // 부리
                    break;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
