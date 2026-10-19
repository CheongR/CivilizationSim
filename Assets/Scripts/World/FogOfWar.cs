using System.Collections.Generic;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 필수 2 "안개"의 v2 버전 — 신은 믿는 자를 통해서만 본다 (CLAUDE.md 3번 원칙 4, M0 확정 사항 9번).
    ///
    /// 칸마다 3단계: 미탐색(검정) / 본 적 있음(어둡게) / 지금 보임(투명).
    /// 시야 근원: 신이 깃든 땅(GodManager.SanctumPosition) + 빙의 중인 동물(종별 시야) + 믿는 자(믿음이 깊을수록 넓게).
    /// **믿지 않는 부족민 주변은 보이지 않는다** — 단, 게임 초반(GodConfig.EarlyNonBelieverSightLastDay까지)에는
    /// 믿지 않는 정착민 주변도 좁게(EarlyNonBelieverSightRadius) 보여 마을 사람을 관찰할 수 있다(2026-10-20 사용자 결정).
    ///
    /// 구현: 맵 크기(200x200) 텍스처 한 장을 SpriteRenderer로 맵 위에 덮고(픽셀 1개 = 타일 1칸),
    /// refreshInterval마다 "지금 보임"을 지우고 시야 근원 주변만 다시 찍는다. Tilemap 4만 칸을 고치는 것보다 훨씬 싸다.
    /// 유닛·동물은 이 위에 그리지 않고, 각 뷰 매니저가 <see cref="IsVisible"/>로 숨긴다.
    /// </summary>
    public class FogOfWar : MonoBehaviour
    {
        private const byte Unexplored = 0;
        private const byte Explored = 1;
        private const byte Visible = 2;

        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private GodManager godManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private SimulationClock clock;
        [Tooltip("디버그용: 켜면 안개 없이 전부 보인다.")]
        [SerializeField] private bool revealAll;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;
        [Tooltip("타일맵·자원·건물보다 위, UI보다 아래.")]
        [SerializeField] private int sortingOrder = 50;
        [SerializeField, Range(0, 255)] private int exploredAlpha = 150;

        private byte[] states;
        private Color32[] pixels;
        private Texture2D texture;
        private SpriteRenderer fogRenderer;
        private int width;
        private int height;
        private float refreshTimer;

        public bool RevealAll => revealAll;

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = FindAnyObjectByType<WorldGenerator>();
            }

            if (godManager == null)
            {
                godManager = FindAnyObjectByType<GodManager>();
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (animalManager == null)
            {
                animalManager = FindAnyObjectByType<AnimalManager>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }
        }

        public bool IsVisible(Vector2Int tile)
        {
            if (revealAll)
            {
                return true;
            }

            return states != null && InBounds(tile) && states[tile.y * width + tile.x] == Visible;
        }

        public bool IsExplored(Vector2Int tile)
        {
            if (revealAll)
            {
                return true;
            }

            return states != null && InBounds(tile) && states[tile.y * width + tile.x] != Unexplored;
        }

        private void Update()
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
            {
                return;
            }

            if (states == null)
            {
                Initialize();
            }

            fogRenderer.enabled = !revealAll;
            refreshTimer -= Time.deltaTime;

            if (refreshTimer > 0f)
            {
                return;
            }

            refreshTimer = refreshInterval;
            Recompute();
        }

        private void Initialize()
        {
            width = worldGenerator.Width;
            height = worldGenerator.Height;
            states = new byte[width * height];
            pixels = new Color32[width * height];
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            GameObject go = new GameObject("FogSprite");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(worldGenerator.Origin.x, worldGenerator.Origin.y, 0f);
            fogRenderer = go.AddComponent<SpriteRenderer>();
            fogRenderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.zero, 1f);
            fogRenderer.sortingOrder = sortingOrder;
        }

        private void Recompute()
        {
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] == Visible)
                {
                    states[i] = Explored;
                }
            }

            StampSources();

            Color32 black = new Color32(0, 0, 0, 255);
            Color32 dim = new Color32(0, 0, 0, (byte)exploredAlpha);
            Color32 clear = new Color32(0, 0, 0, 0);

            for (int i = 0; i < states.Length; i++)
            {
                pixels[i] = states[i] == Visible ? clear : states[i] == Explored ? dim : black;
            }

            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void StampSources()
        {
            if (godManager == null)
            {
                return;
            }

            GodConfig config = godManager.Config;

            if (config == null)
            {
                return;
            }

            if (godManager.HasSanctum)
            {
                Stamp(godManager.SanctumPosition, config.SanctumSightRadius);
            }

            if (animalManager != null)
            {
                IReadOnlyList<Animal> animals = animalManager.Animals;

                for (int i = 0; i < animals.Count; i++)
                {
                    Animal animal = animals[i];

                    if (animal.IsAlive && animal.IsPossessed)
                    {
                        AnimalSpecies species = animalManager.GetSpecies(animal);
                        Stamp(animal.Tile, species != null ? species.SightRadius : 4);
                    }
                }
            }

            if (humanManager != null)
            {
                IReadOnlyList<Human> humans = humanManager.Humans;
                bool earlyGame = clock != null && clock.CurrentDay <= config.EarlyNonBelieverSightLastDay;

                for (int i = 0; i < humans.Count; i++)
                {
                    Human human = humans[i];

                    if (!human.IsAlive)
                    {
                        continue;
                    }

                    // 믿지 않는 정착민은 게임 초반에만 좁게 보인다. 개별 유닛은 지금 플레이어 부족 정착민뿐이다(타 부족은 수치만).
                    int radius = human.IsBeliever
                        ? config.BelieverSightBase + Mathf.FloorToInt(human.Belief * config.BelieverSightPerBelief)
                        : earlyGame ? config.EarlyNonBelieverSightRadius : 0;

                    if (radius > 0)
                    {
                        Stamp(human.Position, radius);
                    }
                }
            }
        }

        private void Stamp(Vector2Int center, int radius)
        {
            int radiusSq = radius * radius;

            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    int dx = x - center.x;
                    int dy = y - center.y;

                    if (dx * dx + dy * dy > radiusSq || x < 0 || y < 0 || x >= width || y >= height)
                    {
                        continue;
                    }

                    states[y * width + x] = Visible;
                }
            }
        }

        private bool InBounds(Vector2Int tile)
        {
            return tile.x >= 0 && tile.y >= 0 && tile.x < width && tile.y < height;
        }
    }
}
