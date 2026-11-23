using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 긴급 이벤트 — 플레이어에게 영향이 큰 사건이 일어나면 게임을 멈추고 카메라를 그 자리로 돌린다.
    /// 사용자 결정(CLAUDE.md 6.1 "숙고와 일시정지"): 위기 예고·습격 직전, 큰 숙고(계승·도전·분열·갈림길·관계)의 시작.
    /// 멈춤은 플레이어가 멈춘 것과 같아서 Space나 속도 버튼을 누를 때까지 이어진다(TimeControl.Pause).
    ///
    /// 빙의 중에는 카메라를 옮기지 않는다 — 플레이어가 동물을 직접 움직이고 있고, 카메라는 그 동물을 따라간다.
    /// 범위(어떤 사건인지)는 UrgentEventConfig 한 곳에서 바꾼다.
    /// </summary>
    public class UrgentEventSystem : MonoBehaviour
    {
        [SerializeField] private UrgentEventConfig config;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private CrisisSystem crisisSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private SimulationManager simulationManager;

        [SerializeField] private WorldGenerator worldGenerator;

        private int hungryDays;
        private bool hungerRaised;
        private bool fruitLowRaised;
        private int lastRegionYear = -1;
        private bool wasDrought;
        private bool herdKnown;

        private bool strikeWarned;

        /// <summary>지금 긴급 이벤트 때문에 멈춰 있으면 그 이유. 플레이어가 멈춤을 풀면 null.</summary>
        public string ActiveReason { get; private set; }

        /// <summary>긴급 이벤트가 일어남(이유 문장).</summary>
        public event System.Action<string> Raised;

        private void Awake()
        {
            timeControl = timeControl != null ? timeControl : FindAnyObjectByType<TimeControl>();
            cameraController = cameraController != null ? cameraController : FindAnyObjectByType<CameraController>();
            crisisSystem = crisisSystem != null ? crisisSystem : FindAnyObjectByType<CrisisSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
        }

        private void OnEnable()
        {
            if (crisisSystem != null)
            {
                crisisSystem.CrisisWarned += HandleCrisisWarned;
                crisisSystem.CrisisApproached += HandleCrisisApproached;
            }

            if (deliberationSystem != null)
            {
                deliberationSystem.Started += HandleDeliberationStarted;
            }

            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
                clock.SeasonChanged += HandleSeasonChanged;
            }
        }

        private void OnDisable()
        {
            if (crisisSystem != null)
            {
                crisisSystem.CrisisWarned -= HandleCrisisWarned;
                crisisSystem.CrisisApproached -= HandleCrisisApproached;
            }

            if (deliberationSystem != null)
            {
                deliberationSystem.Started -= HandleDeliberationStarted;
            }

            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
                clock.SeasonChanged -= HandleSeasonChanged;
            }
        }

        /// <summary>계절이 바뀌었다 — 한 해에 네 번, 플레이어가 지도를 보고 터·의존을 다시 정할 때다.</summary>
        private void HandleSeasonChanged(Season season)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (config == null || !config.PauseOnSeasonChange || tribe == null || tribe.Population <= 0)
            {
                return;
            }

            Raise(SeasonText.Name(season) + "이 왔다", SettlementCenter(tribe));
        }

        /// <summary>
        /// 땅의 일(임시안): 가뭄이 시작된 해, 터 둘레의 열매가 바닥난 날, 정찰꾼이 사냥감 무리를 처음 본 날에 멈춘다.
        /// 무엇을 해야 하는지는 알려 주지 않는다 — 일어난 일만 말한다.
        /// </summary>
        private void CheckLand(Tribe tribe)
        {
            RegionSimulation region = worldGenerator != null ? worldGenerator.Region : null;

            if (region == null)
            {
                return;
            }

            // 가뭄: 지역 코어가 해를 넘긴 날, 그해가 가뭄이고 앞 해는 아니었을 때
            if (region.Year != lastRegionYear)
            {
                bool first = lastRegionYear < 0;
                lastRegionYear = region.Year;
                bool drought = region.Weather.IsDrought(region.Year - 1);

                if (!first && config.PauseOnDrought && drought && !wasDrought)
                {
                    Raise("비가 오지 않는다 — 가뭄이 들었다", SettlementCenter(tribe));
                }

                wasDrought = drought;
            }

            // 터 둘레의 열매
            if (config.FruitLowShare > 0f && SimulationIds.IsAssigned(tribe.SettlementId))
            {
                RegionZones zones = region.Zones;
                int zx = tribe.SettlementPosition.x / zones.ZoneSize;
                int zy = tribe.SettlementPosition.y / zones.ZoneSize;
                int fruit = 0;
                int patches = 0;

                for (int y = zy - 2; y <= zy + 2; y++)
                {
                    for (int x = zx - 2; x <= zx + 2; x++)
                    {
                        if (x < 0 || y < 0 || x >= zones.ZonesX || y >= zones.ZonesY)
                        {
                            continue;
                        }

                        int zone = y * zones.ZonesX + x;
                        fruit += zones.FruitCount(zone);
                        patches += zones.PatchCount(zone);
                    }
                }

                float share = patches > 0 ? fruit / (float)patches : 1f;

                if (!fruitLowRaised && share < config.FruitLowShare)
                {
                    fruitLowRaised = true;
                    Raise("터 둘레의 열매가 바닥났다", SettlementCenter(tribe));
                }
                else if (fruitLowRaised && share > config.FruitRecoverShare)
                {
                    fruitLowRaised = false;
                }
            }

            // 사냥감 무리를 처음 알게 된 날(잊었다가 다시 알게 된 날도)
            bool knows = tribe.HasHerdSighting;

            for (int i = 0; !knows && i < tribe.HerdKnownInDirection.Length; i++)
            {
                knows = tribe.HerdKnownInDirection[i];
            }

            if (knows && !herdKnown && config.PauseOnFirstHerd)
            {
                Vector2 focus = SettlementCenter(tribe);

                for (int i = 0; i < tribe.HerdKnownInDirection.Length; i++)
                {
                    if (tribe.HerdKnownInDirection[i])
                    {
                        focus = new Vector2(tribe.HerdKnownTile[i].x + 0.5f, tribe.HerdKnownTile[i].y + 0.5f);
                        break;
                    }
                }

                Raise("정찰꾼이 사냥감 무리를 보고 돌아왔다", focus);
            }

            herdKnown = knows;
        }

        /// <summary>
        /// 굶주림(땅에서 오는 위기 — 임시안): 플레이어 부족의 창고가 며칠째 비어 있으면 멈추고, 그 일을 1층 사건 기록(나쁜 일, 먹을 것)에 남긴다.
        /// 막는 방법을 알려 주지 않는다 — 터를 옮길지, 무엇에 기댈지는 플레이어가 지도를 보고 정한다.
        /// </summary>
        private void HandleDayAdvanced(int day)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (config != null && tribe != null && tribe.Population > 0)
            {
                CheckLand(tribe);
            }

            if (config == null || config.PauseAfterHungryDays <= 0 || tribe == null || tribe.Population <= 0)
            {
                return;
            }

            if (tribe.TotalFood > 0)
            {
                hungryDays = 0;
                hungerRaised = false;
                return;
            }

            hungryDays++;

            if (hungerRaised || hungryDays < config.PauseAfterHungryDays)
            {
                return;
            }

            hungerRaised = true;

            if (simulationManager != null)
            {
                Outcome outcome = new Outcome
                {
                    Domain = OutcomeDomain.Food,
                    Good = false,
                    Stakes = config.HungerStakes,
                    TribeId = tribe.Id,
                    Summary = $"{day}일째, {KoreanText.EunNeun(tribe.Name)} 며칠째 먹을 것이 없다.",
                };
                simulationManager.RecordOutcome(outcome, tribe.SettlementPosition);
            }

            Raise("먹을 것이 바닥났다", SettlementCenter(tribe));
        }

        private void Update()
        {
            // 플레이어가 Space·속도 버튼으로 멈춤을 풀면 이유도 지운다.
            if (ActiveReason != null && (timeControl == null || !timeControl.IsPlayerPaused))
            {
                ActiveReason = null;
            }
        }

        private void HandleCrisisWarned(Tribe tribe, int daysLeft)
        {
            strikeWarned = false;

            if (config == null || !config.PauseOnCrisisWarning || !tribe.IsPlayerControlled)
            {
                return;
            }

            Raise("늑대 무리가 다가오고 있다", GetCrisisFocus(tribe));
        }

        private void HandleCrisisApproached(Tribe tribe, int daysLeft, int distance)
        {
            if (config == null || config.PauseDaysBeforeStrike <= 0 || !tribe.IsPlayerControlled || strikeWarned || daysLeft != config.PauseDaysBeforeStrike)
            {
                return;
            }

            strikeWarned = true;
            Raise($"늑대 무리가 {daysLeft}일 뒤 마을에 닿는다", GetCrisisFocus(tribe));
        }

        private void HandleDeliberationStarted(Tribe tribe, Deliberation deliberation)
        {
            if (config == null || !tribe.IsPlayerControlled || !config.IsUrgentTopic(deliberation.Topic))
            {
                return;
            }

            Vector2 focus = SettlementCenter(tribe);
            Human subject = humanManager != null && CivilizationSim.Core.SimulationIds.IsAssigned(deliberation.SubjectHumanId)
                ? humanManager.GetHuman(deliberation.SubjectHumanId)
                : null;

            if (subject != null && subject.IsAlive && IsVisible(subject.Position))
            {
                focus = new Vector2(subject.Position.x + 0.5f, subject.Position.y + 0.5f);
            }

            Raise($"의논이 시작됐다 — {deliberation.Title}", focus);
        }

        private void Raise(string reason, Vector2 focus)
        {
            ActiveReason = reason;
            timeControl?.Pause();

            if (cameraController != null && (possessionSystem == null || !possessionSystem.IsPossessing))
            {
                cameraController.ClearFollowTarget();
                cameraController.FocusOn(focus);
            }

            Raised?.Invoke(reason);
        }

        /// <summary>늑대 무리가 보이면 무리 쪽, 아니면 정착지.</summary>
        private Vector2 GetCrisisFocus(Tribe tribe)
        {
            if (crisisSystem != null && crisisSystem.TryGetHerdPosition(out Vector2Int herd) && IsVisible(herd))
            {
                return new Vector2(herd.x + 0.5f, herd.y + 0.5f);
            }

            return SettlementCenter(tribe);
        }

        private bool IsVisible(Vector2Int tile)
        {
            return fogOfWar == null || fogOfWar.IsVisible(tile);
        }

        private static Vector2 SettlementCenter(Tribe tribe)
        {
            return new Vector2(tribe.SettlementPosition.x + 0.5f, tribe.SettlementPosition.y + 0.5f);
        }
    }
}
