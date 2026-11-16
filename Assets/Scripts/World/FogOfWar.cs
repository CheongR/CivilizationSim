using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 필수 2 "안개"의 v2 버전 — 플레이어는 믿는 자를 통해서만 본다 (CLAUDE.md 3번 원칙 4, M0 확정 사항 9번).
    ///
    /// 칸마다 3단계: 미탐색(검정) / 본 적 있음(어둡게) / 지금 보임(투명).
    /// 시야 근원: 플레이어의 거점(GodManager.SanctumPosition) + 플레이어 부족 정착지(GodConfig.SettlementSightRadius, 늘 넓게)
    /// + 빙의 중인 동물(종별 시야) + 믿는 자(믿음이 깊을수록 넓게) + 지도자(믿든 안 믿든 항상, GodConfig.LeaderSightRadius — 2026-10-21).
    /// **믿지 않는 부족민 개인은 시야를 주지 않는다** — 정착지 밖으로 멀리 나가면 보이지 않는다(2026-10-20 사용자 결정).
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
        [SerializeField] private SimulationManager simulationManager;
        [Tooltip("켜면 안개 없이 전부 보인다. 지금은 땅을 읽는 데 집중하려고 켜 둔다(사용자 결정). 타 부족 발견에는 영향이 없다.")]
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

            if (simulationManager == null)
            {
                simulationManager = FindAnyObjectByType<SimulationManager>();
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

        /// <summary>시야 근원이 실제로 닿은 적 있는가. RevealAll과 상관없다 — 타 부족 발견처럼 "알게 됐는가"를 따질 때 쓴다.</summary>
        public bool WasReached(Vector2Int tile)
        {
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
            refreshTimer -= Time.unscaledDeltaTime;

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

            // 플레이어 부족 정착지 중심으로 늘 넓게 본다(2026-10-20 사용자 결정).
            if (config.SettlementSightRadius > 0 && simulationManager != null)
            {
                for (int i = 0; i < simulationManager.Tribes.Count; i++)
                {
                    Tribe tribe = simulationManager.Tribes[i];

                    if (tribe.IsPlayerControlled && SimulationIds.IsAssigned(tribe.SettlementId))
                    {
                        Stamp(tribe.SettlementPosition, config.SettlementSightRadius);
                    }
                }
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

                for (int i = 0; i < humans.Count; i++)
                {
                    Human human = humans[i];

                    if (!human.IsAlive)
                    {
                        continue;
                    }

                    int radius = human.IsBeliever
                        ? config.BelieverSightBase + Mathf.FloorToInt(human.Belief * config.BelieverSightPerBelief)
                        : 0;

                    // 플레이어 부족의 지도자는 믿든 안 믿든 항상 시야의 근원(4.8). 믿는 자이기도 하면 더 넓은 쪽.
                    if (config.LeaderSightRadius > 0 && IsPlayerLeader(human))
                    {
                        radius = Mathf.Max(radius, config.LeaderSightRadius);
                    }

                    if (radius > 0)
                    {
                        Stamp(human.Position, radius);
                    }
                }
            }
        }

        private bool IsPlayerLeader(Human human)
        {
            if (simulationManager == null)
            {
                return false;
            }

            for (int i = 0; i < simulationManager.Tribes.Count; i++)
            {
                Tribe tribe = simulationManager.Tribes[i];

                if (tribe.IsPlayerControlled && tribe.LeaderId == human.Id)
                {
                    return true;
                }
            }

            return false;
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
