using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 세계 지도에서 내리는 무리 명령 (3층, 재설계 계획 R6-5): 이웃 타일 살피기, 먼 땅으로 떠나기(모두 / 일부만 — 분파).
    /// - 살피기: 이웃 타일 하나를 정하면 며칠 뒤 그 타일이 "살핀 땅"이 된다(WorldSession.Reveal).
    /// - 떠나기: 살핀 이웃 타일로 무리가 옮겨 간다. 들 수 있는 만큼만 가져가고, 씬을 다시 열어 그 타일의 지형 지도를 새로 만든다.
    ///   일부만 떠나면 남은 사람들은 떠나온 땅의 갈래(WorldSession.LeftBand, 수치)로 남는다. 플레이어는 떠나는 쪽과 함께 간다.
    /// - 닿기: 새 지형 지도가 만들어지면 무리 하나가 그 땅에 서고, 플레이어 부족이 되며, 들고 온 것과 의존이 이어진다.
    /// - 두 지도 잇기(R6-4): 떠나는 땅에서 사람이 바꾼 것(식생·사슴·흔적·길·건물·무덤 터)을 RegionMemory로 남기고,
    ///   돌아오면 같은 시드로 다시 만든 땅에 덮은 뒤 흐른 해만큼 따라잡는다. 남아 있던 갈래는 따라잡는 동안 연 단위 함수로 산다.
    /// </summary>
    public class WorldMapSystem : MonoBehaviour
    {
        [SerializeField] private WorldMapConfig config;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private TribeSelectionSystem tribeSelection;
        [SerializeField] private EraTransition eraTransition;
        [SerializeField] private TimeControl timeControl;
        [SerializeField] private BandOrderSystem bandOrderSystem;
        [SerializeField] private BuildingManager buildingManager;

        private int scoutTile = -1;
        private int scoutReturnDay;
        private int lastYear = -1;
        private bool arrivalApplied;
        /// <summary>돌아온 땅의 기록 — 땅은 사전 실행 직후에 덮었고, 건물·장소·흔적은 무리가 선 뒤에 놓는다.</summary>
        private RegionMemory returnedMemory;
        /// <summary>돌아온 땅에 남아 있던 갈래가 따라잡기 끝에 몇 명인가(없으면 0).</summary>
        private int returnedStayers;

        /// <summary>마지막으로 돌아온 땅에서 따라잡은 해(확인용).</summary>
        public int LastCatchUpYears { get; private set; }

        public WorldMapConfig Config => config;
        /// <summary>지금 살피러 나가 있는 타일. 없으면 −1.</summary>
        public int ScoutTile => scoutTile;
        public int ScoutDaysLeft => scoutTile >= 0 && clock != null ? Mathf.Max(0, scoutReturnDay - clock.CurrentDay) : 0;

        /// <summary>살피러 간 이들이 돌아왔다(타일).</summary>
        public event Action<int> ScoutReturned;

        private void Awake()
        {
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            tribeSelection = tribeSelection != null ? tribeSelection : FindAnyObjectByType<TribeSelectionSystem>();
            eraTransition = eraTransition != null ? eraTransition : FindAnyObjectByType<EraTransition>();
            timeControl = timeControl != null ? timeControl : FindAnyObjectByType<TimeControl>();
            bandOrderSystem = bandOrderSystem != null ? bandOrderSystem : FindAnyObjectByType<BandOrderSystem>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (eraTransition != null)
            {
                eraTransition.EraChanged += HandleEraChanged;
            }

            if (worldGenerator != null)
            {
                worldGenerator.RegionPrerunDone += HandleRegionPrerunDone;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (eraTransition != null)
            {
                eraTransition.EraChanged -= HandleEraChanged;
            }

            if (worldGenerator != null)
            {
                worldGenerator.RegionPrerunDone -= HandleRegionPrerunDone;
            }
        }

        /// <summary>
        /// 떠났다 돌아온 땅이면(기록이 있으면) 같은 시드로 다시 만든 땅에 기록을 덮고, 떠난 뒤 흐른 해만큼 땅을 돌린다:
        /// 해마다 지역 코어(강수 → 물 → 식생) → 사슴 개체 수 → 남아 있던 갈래의 한 해(연 단위 함수 — 사냥·벌목이 땅에 남는다).
        /// 타일을 칠하기 전에 돌아서 지도는 따라잡은 모습으로 처음부터 보인다.
        /// </summary>
        private void HandleRegionPrerunDone(RegionSimulation region)
        {
            WorldSession.ArrivalData arrival = WorldSession.Arrival;

            if (arrival == null || !WorldSession.Memories.TryGetValue(WorldSession.CurrentTile, out RegionMemory memory))
            {
                return;
            }

            WorldSession.Memories.Remove(WorldSession.CurrentTile);

            if (!memory.RestoreLand(region))
            {
                return;
            }

            returnedMemory = memory;
            int years = Mathf.Clamp(arrival.CatchUpYears, 0, config != null ? config.MaxCatchUpYears : 200);
            LastCatchUpYears = years;
            BandYearModel model = null;
            BandYearModel.State stayers = null;

            if (arrival.StayersAtLeave > 0 && memory.LastSite.x >= 0 && eraTransition != null && eraTransition.Config != null)
            {
                model = new BandYearModel(region, eraTransition.Config.Model);
                stayers = new BandYearModel.State
                {
                    Population = arrival.StayersAtLeave,
                    SiteX = memory.LastSite.x,
                    SiteY = memory.LastSite.y,
                    HuntLean = arrival.HuntLean,
                    PeakPopulation = arrival.StayersAtLeave,
                };
            }

            bool predationByField = region.Fauna.PredationByField;
            region.Fauna.PredationByField = true; // 화면의 늑대가 없는 동안은 구역 계산이 포식한다

            for (int year = 0; year < years; year++)
            {
                region.StepYear();
                BandYearModel.StepFaunaYear(region);
                model?.StepYear(stayers);
            }

            region.Fauna.PredationByField = predationByField;

            if (stayers != null)
            {
                int unitCap = eraTransition.Config.UnitCap;
                returnedStayers = Mathf.RoundToInt((float)stayers.Population);
                arrival.Population = Mathf.Min(unitCap, arrival.Population + returnedStayers);
            }
            else if (arrival.StayersAtLeave > 0)
            {
                returnedStayers = arrival.StayersAtLeave; // 연 단위 함수를 못 쓰면 떠날 때의 수 그대로 합친다
                arrival.Population += returnedStayers;
            }
        }

        /// <summary>
        /// 이 땅을 떠나기 전에 사람이 바꾼 것을 남긴다(땅은 시드로 다시 만든다): 식생·사슴, 흔적 기록, 길, 지은 건물, 무덤 터.
        /// 남는 사람이 있으면 그들의 집은 그들의 것으로 적는다.
        /// </summary>
        private void RememberCurrentLand(Tribe tribe, bool someStay, int today)
        {
            bandOrderSystem?.Trace?.CloseAllSites(today);
            RegionMemory memory = CaptureCurrentLand(tribe, someStay);

            if (memory != null)
            {
                WorldSession.Memories[WorldSession.CurrentTile] = memory;
            }
        }

        /// <summary>
        /// 지금 땅에서 사람이 바꾼 것을 기록으로 만든다(떠날 때, 저장할 때). ownedStay면 플레이어 부족의 다 지은 건물을 그들의 것으로 적는다.
        /// 땅이 없으면 null.
        /// </summary>
        public RegionMemory CaptureCurrentLand(Tribe tribe, bool ownedStay)
        {
            RegionSimulation region = worldGenerator != null ? worldGenerator.Region : null;

            if (region == null || clock == null || tribe == null)
            {
                return null;
            }

            bool someStay = ownedStay;
            RegionMemory memory = RegionMemory.Capture(WorldSession.CurrentTile, clock.Year, region);

            if (bandOrderSystem != null && bandOrderSystem.Trace != null)
            {
                memory.Trace = bandOrderSystem.Trace;
                memory.PathTiles.AddRange(bandOrderSystem.PathTiles);
            }

            if (SimulationIds.IsAssigned(tribe.SettlementId))
            {
                memory.LastSite = tribe.SettlementPosition;
            }

            if (buildingManager != null)
            {
                IReadOnlyList<Building> buildings = buildingManager.Buildings;

                for (int i = 0; i < buildings.Count; i++)
                {
                    if (buildings[i].IsComplete)
                    {
                        memory.Buildings.Add(new RegionMemory.BuildingMark
                        {
                            Type = (int)buildings[i].Type,
                            Position = buildings[i].Position,
                            OwnedByStayers = someStay && !buildings[i].Abandoned && buildings[i].TribeId == tribe.Id,
                        });
                    }
                }
            }

            IReadOnlyList<Landmark> landmarks = worldGenerator.Landmarks;

            for (int i = 0; i < landmarks.Count; i++)
            {
                if (WorldGenerator.IsManMadeLandmark(landmarks[i].Kind))
                {
                    memory.Places.Add(new RegionMemory.PlaceMark { Kind = (int)landmarks[i].Kind, Name = landmarks[i].Name, Position = landmarks[i].Position });
                }
            }

            return memory;
        }

        /// <summary>
        /// 돌아온 땅에 무리가 선 뒤: 흔적 기록과 길을 잇고, 옛 건물을 다시 놓고(남아 있던 갈래가 살아 있으면 그들의 집은 무리의 것으로,
        /// 아니면 버려진 채로), 무덤 터를 다시 세운다.
        /// </summary>
        private void RestoreReturnedLand(Tribe tribe, bool fromSave)
        {
            RegionMemory memory = returnedMemory;
            returnedMemory = null;

            if (memory == null || worldGenerator == null)
            {
                return;
            }

            bandOrderSystem?.RestoreTrace(memory.Trace, memory.PathTiles);

            if (buildingManager != null)
            {
                for (int i = 0; i < memory.Buildings.Count; i++)
                {
                    RegionMemory.BuildingMark mark = memory.Buildings[i];
                    BuildingType type = (BuildingType)mark.Type;

                    if (mark.OwnedByStayers && (returnedStayers > 0 || fromSave)
                        && buildingManager.TryPlaceFinishedBuilding(tribe, type, mark.Position, worldGenerator))
                    {
                        continue;
                    }

                    buildingManager.PlaceRuin(type, mark.Position, worldGenerator);
                }
            }

            for (int i = 0; i < memory.Places.Count; i++)
            {
                RegionMemory.PlaceMark place = memory.Places[i];
                bool exists = false;
                IReadOnlyList<Landmark> landmarks = worldGenerator.Landmarks;

                for (int k = 0; k < landmarks.Count && !exists; k++)
                {
                    exists = landmarks[k].Position == place.Position;
                }

                if (!exists)
                {
                    worldGenerator.AddLandmark((LandmarkKind)place.Kind, place.Name, place.Position);
                }
            }
        }

        private void Update()
        {
            if (!arrivalApplied && WorldSession.Arrival != null)
            {
                TryApplyArrival();
            }
        }

        /// <summary>
        /// 먼 땅에서 온 무리가 새 지형 지도에 섰다: 그 무리가 플레이어 부족이 되고, 들고 온 것·의존·날짜·넘긴 시대 수가 이어진다.
        /// 사람 유닛은 SimulationManager가 무리 하나로 세워 둔다(WorldSession.Arrival을 읽는다).
        /// </summary>
        private void TryApplyArrival()
        {
            if (worldGenerator == null || !worldGenerator.HasGeneratedWorld || tribeManager == null || tribeManager.Tribes.Count == 0 || tribeSelection == null)
            {
                return;
            }

            WorldSession.ArrivalData arrival = WorldSession.Arrival;
            Tribe tribe = tribeManager.Tribes[0];

            if (tribeManager.GetPlayerTribe() == null && !tribeSelection.Choose(tribe))
            {
                return; // 아직 고를 수 없다 — 다음 프레임에 다시
            }

            arrivalApplied = true;
            WorldSession.Arrival = null;

            if (!string.IsNullOrEmpty(arrival.TribeName))
            {
                tribe.Name = arrival.TribeName;
            }

            tribe.StoredFood = arrival.Food;
            tribe.StoredMeat = 0;
            tribe.StoredGrain = 0;
            tribe.StoredWood = arrival.Wood;
            tribe.StoredStone = arrival.Stone;
            tribe.StoredOre = arrival.Ore;
            tribe.Orders.SetHuntLean(arrival.HuntLean);
            tribe.ToolTier = (ToolTier)Mathf.Max((int)tribe.ToolTier, arrival.ToolTier);

            if (clock != null)
            {
                clock.JumpToDay(arrival.Day);
                lastYear = clock.Year;
            }

            simulationManager?.SyncRegionYear();
            eraTransition?.RestoreSkipCount(arrival.EraSkips);
            bool returned = returnedMemory != null;
            RestoreReturnedLand(tribe, arrival.FromSave);

            if (arrival.FromSave)
            {
                return; // 저장해 둔 판을 이어 간다 — 기록창에 새 일을 적지 않는다
            }

            string sentence = !returned ? $"{KoreanText.EunNeun(tribe.Name)} 먼 길 끝에 낯선 땅에 닿았다."
                : arrival.StayersAtLeave <= 0 ? $"{KoreanText.EunNeun(tribe.Name)} 먼 길 끝에 옛 땅으로 돌아왔다."
                : returnedStayers > 0 ? $"{KoreanText.EunNeun(tribe.Name)} 먼 길 끝에 옛 땅으로 돌아와 남아 있던 이들과 다시 한 무리가 되었다."
                : $"{KoreanText.EunNeun(tribe.Name)} 먼 길 끝에 옛 땅으로 돌아왔다. 남아 있던 이들은 보이지 않았다.";
            simulationManager?.RecordEvent(new SimulationEvent(clock != null ? clock.CurrentDay : 1, SimulationEventType.SettlementFounded,
                sentence, tribeId: tribe.Id, position: tribe.SettlementPosition));
        }

        private void HandleDayAdvanced(int day)
        {
            if (scoutTile >= 0 && day >= scoutReturnDay)
            {
                int tile = scoutTile;
                scoutTile = -1;
                WorldSession.Reveal(tile);
                Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;
                simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.Scouting,
                    "먼 땅을 살피러 간 이들이 돌아왔다.", tribeId: tribe != null ? tribe.Id : SimulationIds.None));
                ScoutReturned?.Invoke(tile);
            }

            if (clock != null && WorldSession.HasWorld)
            {
                if (lastYear < 0)
                {
                    lastYear = clock.Year;
                }

                while (lastYear < clock.Year)
                {
                    lastYear++;
                    StepLeftBands(lastYear);
                }
            }
        }

        private void HandleEraChanged(int years)
        {
            if (clock == null || !WorldSession.HasWorld)
            {
                return;
            }

            // 건너뛴 해만큼 남은 갈래도 살았다
            int end = clock.Year;

            for (int year = Mathf.Max(lastYear + 1, end - years + 1); year <= end; year++)
            {
                StepLeftBands(year);
            }

            lastYear = end;
        }

        /// <summary>떠나온 땅에 남은 갈래의 한 해: 그 타일의 강수가 정하는 상한을 향해 늘고, 가뭄 해에는 준다.</summary>
        private void StepLeftBands(int year)
        {
            if (config == null)
            {
                return;
            }

            HexWorld world = WorldSession.World;

            for (int i = 0; i < WorldSession.LeftBands.Count; i++)
            {
                WorldSession.LeftBand band = WorldSession.LeftBands[i];

                if (band.Population <= 0.0)
                {
                    continue;
                }

                double capacity = Math.Max(2.0, world.PrecipitationMm[band.Tile] * config.LeftBandCapacityPerMm);
                double factor = world.YearPrecipitationFactor(band.Tile, year);

                if (world.IsDroughtYear(band.Tile, year))
                {
                    band.Population -= band.Population * 0.08;
                }
                else
                {
                    band.Population += band.Population * config.LeftBandGrowth * factor * Math.Max(-1.0, 1.0 - band.Population / capacity);
                }

                if (band.Population < 1.5)
                {
                    band.Population = 0.0;
                }
            }
        }

        private int CountAlive(Tribe tribe)
        {
            int count = 0;

            if (humanManager != null && tribe != null)
            {
                IReadOnlyList<Human> humans = humanManager.Humans;

                for (int i = 0; i < humans.Count; i++)
                {
                    if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>그 타일을 살피러 보낼 수 있는가. 안 되면 화면에 보일 이유를 돌려준다.</summary>
        public bool CanScout(int tile, out string reason)
        {
            reason = null;
            HexWorld world = WorldSession.World;

            if (world == null || config == null || tribeManager == null || tribeManager.GetPlayerTribe() == null)
            {
                reason = "살피러 보낼 무리가 없다";
                return false;
            }

            if (tile < 0 || tile >= world.Count || !world.AreNeighbors(WorldSession.CurrentTile, tile))
            {
                reason = "지금 사는 땅과 맞닿은 땅만 살필 수 있다";
                return false;
            }

            if (!world.IsLand(tile))
            {
                reason = "바다다";
                return false;
            }

            if (WorldSession.Known[tile] >= WorldSession.Scouted)
            {
                reason = "이미 살핀 땅이다";
                return false;
            }

            if (scoutTile >= 0)
            {
                reason = "살피러 간 이들이 아직 돌아오지 않았다";
                return false;
            }

            return true;
        }

        public bool TryScout(int tile, out string reason)
        {
            if (!CanScout(tile, out reason))
            {
                return false;
            }

            scoutTile = tile;
            scoutReturnDay = (clock != null ? clock.CurrentDay : 1) + config.ScoutDays;
            return true;
        }

        /// <summary>그 타일로 떠날 수 있는가(split이면 일부만). 안 되면 화면에 보일 이유를 돌려준다. 그 땅이 좋은지는 판정하지 않는다.</summary>
        public bool CanMigrate(int tile, bool split, out string reason)
        {
            reason = null;
            HexWorld world = WorldSession.World;
            Tribe tribe = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (world == null || config == null || tribe == null)
            {
                reason = "떠날 무리가 없다";
                return false;
            }

            if (tile < 0 || tile >= world.Count || !world.AreNeighbors(WorldSession.CurrentTile, tile))
            {
                reason = "지금 사는 땅과 맞닿은 땅으로만 떠날 수 있다";
                return false;
            }

            if (WorldSession.Known[tile] < WorldSession.Scouted)
            {
                reason = "살펴보지 않은 땅이다";
                return false;
            }

            if (!world.IsEnterable(tile))
            {
                reason = "사람이 살 수 없는 땅이다";
                return false;
            }

            if (eraTransition != null && eraTransition.IsSkipping)
            {
                reason = "해가 지나가는 중이다";
                return false;
            }

            int population = CountAlive(tribe);
            int migrants = split ? Mathf.RoundToInt(population * config.SplitShare) : population;

            if (migrants < config.MinMigrants)
            {
                reason = "떠나기에는 사람이 너무 적다";
                return false;
            }

            if (split && population - migrants < 2)
            {
                reason = "남을 사람이 너무 적다";
                return false;
            }

            return true;
        }

        /// <summary>
        /// 그 타일로 떠난다. 들 수 있는 만큼만 가져가고(먹을 것 → 나무 → 돌 → 광석), 일부만 떠나면 남은 사람은 떠나온 땅의 갈래로 남는다.
        /// 떠나는 땅에 옛 갈래가 살고 있으면 그들과 합친다. 씬을 다시 열어 새 지형 지도를 만든다.
        /// </summary>
        public bool TryMigrate(int tile, bool split, out string reason)
        {
            if (!CanMigrate(tile, split, out reason))
            {
                return false;
            }

            Tribe tribe = tribeManager.GetPlayerTribe();
            int population = CountAlive(tribe);
            int migrants = split ? Mathf.RoundToInt(population * config.SplitShare) : population;
            int remaining = population - migrants;
            float share = migrants / (float)Mathf.Max(1, population);
            int capacity = migrants * config.CarryPerPerson;
            int today = clock != null ? clock.CurrentDay : 1;

            WorldSession.ArrivalData arrival = new WorldSession.ArrivalData
            {
                Population = migrants,
                HuntLean = tribe.Orders != null ? tribe.Orders.HuntLean : 0,
                Day = today + config.TravelDays,
                EraSkips = eraTransition != null ? eraTransition.SkipCount : 0,
                TribeName = tribe.Name,
                FromTile = WorldSession.CurrentTile,
                ToolTier = (int)tribe.ToolTier,
            };
            arrival.Food = Take(Mathf.RoundToInt(tribe.TotalFood * share), ref capacity);
            arrival.Wood = Take(Mathf.RoundToInt(tribe.StoredWood * share), ref capacity);
            arrival.Stone = Take(Mathf.RoundToInt(tribe.StoredStone * share), ref capacity);
            arrival.Ore = Take(Mathf.RoundToInt(tribe.StoredOre * share), ref capacity);

            if (remaining > 0)
            {
                WorldSession.LeftBands.Add(new WorldSession.LeftBand
                {
                    Tile = WorldSession.CurrentTile,
                    Population = remaining,
                    StartPopulation = remaining,
                    HuntLean = arrival.HuntLean,
                    LeftYear = clock != null ? clock.Year : 1,
                    Name = tribe.Name,
                });
            }

            // 떠나는 땅에서 사람이 바꾼 것을 남긴다(돌아오면 다시 만든 땅에 덮는다)
            RememberCurrentLand(tribe, remaining > 0, today);
            WorldSession.Memories.TryGetValue(tile, out RegionMemory memory);

            if (memory != null)
            {
                arrival.HasSite = memory.LastSite.x >= 0;
                arrival.Site = memory.LastSite;
                arrival.CatchUpYears = clock != null ? Mathf.Max(0, clock.YearOfDay(arrival.Day) - memory.LeftYear) : 0;
            }

            // 가는 땅에 옛 갈래가 살고 있으면 다시 한 무리가 된다. 그 땅의 기록이 있으면 갈래가 지낸 해는 땅과 함께 따라잡는다(연 단위 함수)
            for (int i = WorldSession.LeftBands.Count - 1; i >= 0; i--)
            {
                WorldSession.LeftBand band = WorldSession.LeftBands[i];

                if (band.Tile != tile)
                {
                    continue;
                }

                if (memory != null && memory.LastSite.x >= 0 && band.StartPopulation > 0)
                {
                    arrival.StayersAtLeave += band.StartPopulation;
                }
                else
                {
                    arrival.Population += Mathf.RoundToInt((float)band.Population);
                }

                WorldSession.LeftBands.RemoveAt(i);
            }

            WorldSession.Arrival = arrival;
            WorldSession.MoveTo(tile);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return true;
        }

        private static int Take(int amount, ref int capacity)
        {
            int taken = Mathf.Min(Mathf.Max(0, amount), Mathf.Max(0, capacity));
            capacity -= taken;
            return taken;
        }
    }
}
