using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 인구 성장 (필수 10) — ⚠ **임시안**(성장 방식 미확정, CLAUDE.md 6번). 식량 여유가 있는 날마다 출생 진척이 쌓이고,
    /// 거처(거주지)가 모자라면 느려진다. 진척이 1이 되면 정착지 근처에 아이가 태어난다(부모 = 같은 부족 어른 둘, 씨족은 어머니를 따른다 — 5단계).
    /// 아이는 AdultAgeDays가 지나야 일한다(JobAssignmentSystem).
    ///
    /// 함께 하는 일: 개별 유닛이 있는 부족의 <see cref="Tribe.Population"/>을 매일 살아 있는 사람 수로 다시 센다
    /// (2026-10-28 발견: 사람이 죽어도 인구가 줄지 않았다). 시작 사람들의 나이도 처음 볼 때 정한다.
    /// </summary>
    public class PopulationGrowthSystem : MonoBehaviour
    {
        [SerializeField] private PopulationConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private int randomSeed = 4321;

        private System.Random random;
        private readonly Dictionary<int, float> progress = new Dictionary<int, float>();

        /// <summary>아이가 태어남 (부족, 아이, 어머니).</summary>
        public event Action<Tribe, Human, Human> Born;

        public PopulationConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            random = new System.Random(randomSeed);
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

        /// <summary>아직 일하지 않는 아이인가.</summary>
        public bool IsChild(Human human)
        {
            return config != null && human.BirthDayAssigned && Day - human.BirthDay < config.AdultAgeDays;
        }

        public int GetAge(Human human) => Day - human.BirthDay;

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || humanManager == null)
            {
                return;
            }

            AssignMissingAges();
            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                List<Human> members = GetMembers(tribe);

                if (members.Count == 0)
                {
                    continue; // 개별 유닛이 없는 부족(타 부족 수치 시뮬레이션)은 그 시스템이 인구를 다룬다
                }

                tribe.Population = members.Count;
                TryGrow(tribe, members);
            }
        }

        private void AssignMissingAges()
        {
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (!humans[i].BirthDayAssigned)
                {
                    humans[i].BirthDay = Day - random.Next(config.StartAgeMin, config.StartAgeMax + 1);
                    humans[i].BirthDayAssigned = true;
                }
            }
        }

        private List<Human> GetMembers(Tribe tribe)
        {
            var members = new List<Human>();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                {
                    members.Add(humans[i]);
                }
            }

            return members;
        }

        private void TryGrow(Tribe tribe, List<Human> members)
        {
            if (humanManager.TotalPopulation >= config.MaxIndividuals || tribe.TotalFood < tribe.Population * config.FoodPerPerson)
            {
                return;
            }

            float rate = config.GrowthPerDay;

            if (tribe.Population >= GetHousing(tribe))
            {
                rate *= config.OvercrowdedMultiplier;
            }

            progress.TryGetValue(tribe.Id, out float value);
            value += rate;

            if (value < 1f)
            {
                progress[tribe.Id] = value;
                return;
            }

            progress[tribe.Id] = value - 1f;
            GiveBirth(tribe, members);
        }

        private int GetHousing(Tribe tribe)
        {
            int residences = 0;

            if (buildingManager != null)
            {
                IReadOnlyList<Building> buildings = buildingManager.Buildings;

                for (int i = 0; i < buildings.Count; i++)
                {
                    if (buildings[i].TribeId == tribe.Id && buildings[i].Type == BuildingType.Residence && buildings[i].IsComplete)
                    {
                        residences++;
                    }
                }
            }

            return config.BaseShelter + residences * config.HousingPerResidence;
        }

        private void GiveBirth(Tribe tribe, List<Human> members)
        {
            List<Human> adults = members.FindAll(h => !IsChild(h));

            if (adults.Count < 2)
            {
                return;
            }

            Human mother = adults[random.Next(adults.Count)];
            Human father = adults[random.Next(adults.Count)];

            if (father == mother)
            {
                father = adults[(adults.IndexOf(mother) + 1) % adults.Count];
            }

            Human child = humanManager.CreateHuman(FindBirthTile(tribe, mother.Position));
            child.BirthDay = Day;
            child.BirthDayAssigned = true;
            child.MotherId = mother.Id;
            child.FatherId = father.Id;
            child.ClanId = mother.ClanId;
            tribeManager.AssignHumanToTribe(tribe, child);
            tribe.Population = members.Count + 1;
            tribe.StoredFood = Mathf.Max(0, tribe.StoredFood - config.BirthFoodCost);

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.Birth,
                $"{mother.Name}에게서 아이가 태어났다. 사람들은 아이를 {KoreanText.IRa(child.Name)} 불렀다.",
                tribeId: tribe.Id, humanId: child.Id,
                changes: new[] { new SimulationEventChange("Population", 1) }));
            Born?.Invoke(tribe, child, mother);
        }

        private Vector2Int FindBirthTile(Tribe tribe, Vector2Int fallback)
        {
            Vector2Int center = SimulationIds.IsAssigned(tribe.SettlementId) ? tribe.SettlementPosition : fallback;

            if (worldGenerator == null)
            {
                return center;
            }

            for (int attempt = 0; attempt < 20; attempt++)
            {
                Vector2Int tile = center + new Vector2Int(random.Next(-2, 3), random.Next(-2, 3));

                if (worldGenerator.TryGetTileData(tile, out TileData data) && data.IsWalkable)
                {
                    return tile;
                }
            }

            return fallback;
        }
    }
}
