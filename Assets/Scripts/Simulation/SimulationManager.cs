using System.Collections.Generic;
using CivilizationSim.Unit;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    public class SimulationManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private SettlementManager settlementManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private FederationManager federationManager;
        [SerializeField] private SimulationClock clock;

        [Header("Prototype Start")]
        [SerializeField, Min(0)] private int startingHumans = 5;
        [SerializeField] private int startingHumanSeed = 9911;

        private static readonly Human[] EmptyHumans = new Human[0];
        private static readonly Tribe[] EmptyTribes = new Tribe[0];
        private static readonly Federation[] EmptyFederations = new Federation[0];

        private readonly SimulationEventLog eventLog = new SimulationEventLog();

        public IReadOnlyList<Human> Humans => humanManager != null ? humanManager.Humans : EmptyHumans;
        public IReadOnlyList<Tribe> Tribes => tribeManager != null ? tribeManager.Tribes : EmptyTribes;
        public IReadOnlyList<Federation> Federations => federationManager != null ? federationManager.Federations : EmptyFederations;
        public IReadOnlyList<SimulationEvent> Events => eventLog.Events;
        public int CurrentDay => clock != null ? clock.CurrentDay : 1;
        public int TotalPopulation => humanManager != null ? humanManager.TotalPopulation : 0;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }
        }

        private void Start()
        {
            EnsureWorldGenerated();
            EnsureStartingHumans();
            TryFoundSettlements(CurrentDay);
        }

        private void ResolveReferences()
        {
            if (worldGenerator == null)
            {
                worldGenerator = UnityEngine.Object.FindAnyObjectByType<WorldGenerator>();
            }

            if (humanManager == null)
            {
                humanManager = UnityEngine.Object.FindAnyObjectByType<HumanManager>();
            }

            if (settlementManager == null)
            {
                settlementManager = UnityEngine.Object.FindAnyObjectByType<SettlementManager>();
            }

            if (tribeManager == null)
            {
                tribeManager = UnityEngine.Object.FindAnyObjectByType<TribeManager>();
            }

            if (federationManager == null)
            {
                federationManager = UnityEngine.Object.FindAnyObjectByType<FederationManager>();
            }

            if (clock == null)
            {
                clock = UnityEngine.Object.FindAnyObjectByType<SimulationClock>();
            }
        }

        private void EnsureWorldGenerated()
        {
            if (worldGenerator != null && !worldGenerator.HasGeneratedWorld)
            {
                worldGenerator.Generate();
            }
        }

        private void EnsureStartingHumans()
        {
            if (humanManager == null || humanManager.Humans.Count > 0)
            {
                return;
            }

            List<Human> spawnedHumans = humanManager.SpawnRandomHumans(worldGenerator, startingHumans, startingHumanSeed);

            if (spawnedHumans.Count > 0)
            {
                eventLog.Add(CurrentDay, $"Created {spawnedHumans.Count} humans.");
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (tribeManager != null)
            {
                tribeManager.TickTribeNeeds();
            }

            TryFoundSettlements(day);
        }

        private void TryFoundSettlements(int day)
        {
            if (worldGenerator == null || humanManager == null || settlementManager == null || tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human candidate = humans[i];

                if (!candidate.IsAlive || candidate.HasTribe)
                {
                    continue;
                }

                if (!settlementManager.CanFoundSettlement(candidate.Position, humans, worldGenerator, out List<Human> founders))
                {
                    continue;
                }

                bool isPlayerTribe = tribeManager.Tribes.Count == 0;
                string settlementName = $"Settlement {tribeManager.Tribes.Count + 1}";
                Settlement settlement = settlementManager.CreateSettlement(candidate.Position, settlementName, founders);

                if (!tribeManager.TryCreateTribeForSettlement(settlement, founders, out Tribe tribe, isPlayerTribe))
                {
                    continue;
                }

                if (worldGenerator.TryGetTileData(settlement.Position, out TileData tile))
                {
                    tile.OwnerTribeId = tribe.Id;
                }

                eventLog.Add(day, $"{tribe.Name} founded {settlement.Name}.");
            }
        }
    }
}
