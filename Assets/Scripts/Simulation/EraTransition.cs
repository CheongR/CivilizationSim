using System;
using System.Collections;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 시대 넘기기 (3층, 재설계 계획 3.5). 플레이어 부족의 터에서 여러 해(EraConfig.SkipYears)를 건너뛴다:
    /// 해마다 지역 코어(강수 → 물 → 식생 → 사슴)와 연 단위 함수(BandYearModel — 사람 수, 사냥, 벌목)를 돌리고,
    /// 끝나면 흔적 기록(다닌 칸, 불 놓은 자리)을 땅에 남기고, 사람들을 후손으로 바꾸고, 사람 수에 맞게 마을을 세운다.
    /// 건너뛴 뒤에는 원인을 설명하지 않고 지도를 그대로 보여 준다 — 무엇이 남았는지는 플레이어가 지도에서 찾는다.
    /// 후손의 의존(BandOrders)은 플레이어가 두고 간 그대로다 — 성향을 따로 입력받지 않는다.
    /// </summary>
    public class EraTransition : MonoBehaviour
    {
        [SerializeField] private EraConfig config;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private BuildingPlannerSystem buildingPlanner;
        [SerializeField] private BandOrderSystem bandOrderSystem;
        [SerializeField] private TribeSelectionSystem tribeSelection;

        private const string HoldKey = "EraTransition";
        private int chosenDay = -1;

        /// <summary>지금 해를 건너뛰는 중인가.</summary>
        public bool IsSkipping { get; private set; }
        /// <summary>건너뛰는 중에 지나간 햇수.</summary>
        public int YearsDone { get; private set; }
        /// <summary>지금까지 시대를 넘긴 횟수.</summary>
        public int SkipCount { get; private set; }
        public EraConfig Config => config;
        /// <summary>마지막 건너뛰기의 결과(연 단위 함수의 끝 상태). 화면에 숫자로 보여 주지 않는다 — 확인용.</summary>
        public BandYearModel.State LastResult { get; private set; }

        /// <summary>시대가 넘어갔다(건너뛴 햇수).</summary>
        public event Action<int> EraChanged;

        private void Awake()
        {
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            timeControl = timeControl != null ? timeControl : FindAnyObjectByType<TimeControl>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            buildingPlanner = buildingPlanner != null ? buildingPlanner : FindAnyObjectByType<BuildingPlannerSystem>();
            bandOrderSystem = bandOrderSystem != null ? bandOrderSystem : FindAnyObjectByType<BandOrderSystem>();
            tribeSelection = tribeSelection != null ? tribeSelection : FindAnyObjectByType<TribeSelectionSystem>();
        }

        private void OnEnable()
        {
            if (tribeSelection != null)
            {
                tribeSelection.TribeChosen += HandleTribeChosen;
            }
        }

        private void OnDisable()
        {
            if (tribeSelection != null)
            {
                tribeSelection.TribeChosen -= HandleTribeChosen;
            }
        }

        private void HandleTribeChosen(Tribe tribe)
        {
            chosenDay = clock != null ? clock.CurrentDay : 1;
        }

        /// <summary>먼 땅으로 옮겨 온 뒤(씬을 다시 열었다) 넘긴 시대 수를 잇는다.</summary>
        public void RestoreSkipCount(int count)
        {
            SkipCount = Mathf.Max(0, count);
        }

        /// <summary>지금 시대를 넘길 수 있는가. 안 되면 화면에 보일 이유를 돌려준다.</summary>
        public bool CanSkip(out string reason)
        {
            reason = null;
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (config == null || clock == null || worldGenerator == null || worldGenerator.Region == null || tribe == null
                || !SimulationIds.IsAssigned(tribe.SettlementId))
            {
                reason = "머무는 터가 있어야 한다";
                return false;
            }

            if (IsSkipping)
            {
                reason = "해가 지나가는 중이다";
                return false;
            }

            if (SkipCount >= config.MaxSkips)
            {
                reason = "이미 먼 뒷날에 와 있다";
                return false;
            }

            int since = chosenDay >= 0 ? clock.CurrentDay - chosenDay : clock.CurrentDay;

            if (since < config.MinDaysBeforeSkip)
            {
                reason = "이 터에서 한 해는 살아 본 뒤에 넘길 수 있다";
                return false;
            }

            if (bandOrderSystem != null && bandOrderSystem.IsFireSpreading)
            {
                reason = "불이 번지는 중이다";
                return false;
            }

            return true;
        }

        /// <summary>시대를 넘긴다. 시작했으면 true — 해가 지나가는 동안 시간은 멈춰 있고 지도만 바뀐다.</summary>
        public bool TrySkip(out string reason)
        {
            if (!CanSkip(out reason))
            {
                return false;
            }

            StartCoroutine(SkipRoutine(tribeManager.GetPlayerTribe()));
            return true;
        }

        private IEnumerator SkipRoutine(Tribe tribe)
        {
            IsSkipping = true;
            YearsDone = 0;
            timeControl?.AddHold(HoldKey);

            RegionSimulation region = worldGenerator.Region;
            BandYearModel model = new BandYearModel(region, config.Model);
            BandYearModel.State state = new BandYearModel.State
            {
                Population = CountAlive(tribe),
                SiteX = tribe.SettlementPosition.x,
                SiteY = tribe.SettlementPosition.y,
                HuntLean = tribe.Orders != null ? tribe.Orders.HuntLean : 0,
            };
            state.PeakPopulation = state.Population;
            int startPopulation = (int)state.Population;

            // 플레이 중에는 화면의 늑대가 사슴을 잡는다. 건너뛰는 동안은 구역 계산이 포식한다
            bool predationByField = region.Fauna.PredationByField;
            region.Fauna.PredationByField = true;
            int years = config.SkipYears;

            for (int year = 0; year < years; year++)
            {
                worldGenerator.StepRegionYear();
                BandYearModel.StepFaunaYear(region);
                model.StepYear(state);
                YearsDone = year + 1;

                if (YearsDone % config.YearsPerFrame == 0)
                {
                    yield return null;
                }
            }

            region.Fauna.PredationByField = predationByField;

            // 흔적을 땅에 남긴다: 많이 다닌 칸은 길로, 불 놓은 자리는 풀밭으로
            bandOrderSystem?.ApplyTracesToLand(config.PathMinFootfalls, config.PathShareOfMax, config.PathMaxTiles);
            worldGenerator.RefreshRegionTiles();

            int today = clock.CurrentDay + years * clock.Config.DaysPerSeason * SeasonText.Count;
            clock.JumpToDay(today);
            simulationManager?.SyncRegionYear();

            int population = Mathf.RoundToInt((float)state.Population);
            ReplacePeople(tribe, population, today);
            BuildVillage(tribe, Mathf.Min(population, config.UnitCap));

            LastResult = state;
            SkipCount++;
            IsSkipping = false;

            string sentence = population <= 0 ? "터에는 아무도 남지 않았다."
                : population > startPopulation ? "터에는 여전히 불이 타고 있다. 사람이 늘었다."
                : population < startPopulation ? "터에는 여전히 불이 타고 있다. 사람은 줄었다."
                : "터에는 여전히 불이 타고 있다.";
            simulationManager?.RecordEvent(new SimulationEvent(today, SimulationEventType.SettlementFounded,
                $"{years}해가 지났다. {sentence}", tribeId: tribe.Id, position: tribe.SettlementPosition));

            timeControl?.RemoveHold(HoldKey);
            timeControl?.Pause(); // 플레이어가 지도를 둘러본 뒤 스스로 푼다
            EraChanged?.Invoke(years);
        }

        private int CountAlive(Tribe tribe)
        {
            int count = 0;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>옛 사람들은 떠나고(오래전에 죽었다) 후손이 그 자리에 선다. 유닛은 UnitCap까지만 세우고 인구 수는 그대로 적는다.</summary>
        private void ReplacePeople(Tribe tribe, int population, int today)
        {
            IReadOnlyList<Human> humans = humanManager.Humans;
            int oldCount = humans.Count;

            for (int i = 0; i < oldCount; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id)
                {
                    human.ClearJob();
                    human.Departed = true;
                }
            }

            tribe.LeaderId = SimulationIds.None;
            tribe.Population = 0;
            int units = Mathf.Min(population, config.UnitCap);
            System.Random random = new System.Random(today * 31 + tribe.Id);

            for (int i = 0; i < units; i++)
            {
                Human descendant = humanManager.CreateHuman(FindStandTile(tribe.SettlementPosition, random));
                descendant.BirthDay = today - 400 - random.Next(0, 800); // 이미 어른
                descendant.BirthDayAssigned = true;

                if (tribe.Clans != null && tribe.Clans.Count > 0)
                {
                    descendant.ClanId = tribe.Clans[i % tribe.Clans.Count].Id;
                }

                tribeManager.AssignHumanToTribe(tribe, descendant);
            }

            tribe.Population = units;
            tribe.StoredFood = units * config.FoodDaysAfterSkip;
            tribe.StoredMeat = 0;
            tribe.StoredWood = config.WoodAfterSkip;
        }

        private Vector2Int FindStandTile(Vector2Int center, System.Random random)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector2Int tile = center + new Vector2Int(random.Next(-4, 5), random.Next(-4, 5));

                if (worldGenerator.TryGetTileData(tile, out TileData data) && data.IsWalkable && !data.HasBuilding)
                {
                    return tile;
                }
            }

            return center;
        }

        /// <summary>사람 수에 맞게 집과 창고를 세운다(이미 선 것은 두고 모자란 만큼만). 자리는 부족이 스스로 지을 때와 같은 규칙으로 찾는다.</summary>
        private void BuildVillage(Tribe tribe, int population)
        {
            if (buildingManager == null || buildingPlanner == null || population <= 0)
            {
                return;
            }

            int residences = Mathf.CeilToInt(population / (float)config.PeoplePerResidence);
            int warehouses = Mathf.Max(1, Mathf.CeilToInt(population / (float)config.PeoplePerWarehouse));
            AddBuildings(tribe, BuildingType.Warehouse, warehouses);
            AddBuildings(tribe, BuildingType.Residence, residences);
        }

        private void AddBuildings(Tribe tribe, BuildingType type, int wanted)
        {
            int have = 0;
            IReadOnlyList<Building> buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].TribeId == tribe.Id && buildings[i].Type == type)
                {
                    have++;
                }
            }

            for (int i = have; i < wanted; i++)
            {
                if (!buildingPlanner.TryFindSite(tribe, type, out Vector2Int site)
                    || !buildingManager.TryPlaceFinishedBuilding(tribe, type, site, worldGenerator))
                {
                    break; // 터 둘레에 더 지을 자리가 없다
                }
            }
        }
    }
}
