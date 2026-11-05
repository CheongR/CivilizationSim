using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 씨족 (필수 24, GameConcept.md 7.5).
    /// - 시작: 부족을 InitialClans개 씨족으로 나눈다. 이후 아이는 어머니의 씨족을 잇고(PopulationGrowthSystem), 흡수한 사람들은 새 씨족이 된다(7단계).
    /// - 불만: 지도자가 다른 씨족이면 쌓이고 같은 씨족이면 풀린다. 씨족의 믿음 공유 깊이가 부족 평균보다 얕으면(플레이어에게서 멀다고 느끼면) 질투가 쌓인다.
    ///   굶주리면 모두 쌓인다. 불만은 분열(필수 28)의 재료다.
    /// - 첫 아이가 씨족을 이으면 "씨족은 피로 묶인다"가 생긴다.
    /// </summary>
    public class ClanSystem : MonoBehaviour
    {
        [SerializeField] private ClanConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private int nextClanId = 1;

        public ClanConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (populationGrowthSystem != null)
            {
                populationGrowthSystem.Born += HandleBorn;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (populationGrowthSystem != null)
            {
                populationGrowthSystem.Born -= HandleBorn;
            }
        }

        /// <summary>새 씨족을 만든다(흡수·분열 뒤 남은 사람들 등).</summary>
        public Clan CreateClan(Tribe tribe, bool absorbed = false, string name = null)
        {
            Clan clan = new Clan(nextClanId++, tribe.Id, name ?? config.GetClanName(nextClanId - 2)) { Absorbed = absorbed };
            tribe.Clans.Add(clan);
            return clan;
        }

        public List<Human> GetMembers(Clan clan)
        {
            var members = new List<Human>();

            if (humanManager == null)
            {
                return members;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].ClanId == clan.Id)
                {
                    members.Add(humans[i]);
                }
            }

            return members;
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || humanManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                EnsureInitialClans(tribe);
                UpdateDiscontent(tribe);
            }
        }

        /// <summary>개별 유닛이 있는데 씨족이 없는 부족은 시작 씨족으로 나눈다(신뢰 순으로 번갈아).</summary>
        private void EnsureInitialClans(Tribe tribe)
        {
            if (tribe.Clans.Count > 0)
            {
                return;
            }

            var members = new List<Human>();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                {
                    members.Add(humans[i]);
                }
            }

            if (members.Count == 0)
            {
                return;
            }

            int count = Mathf.Min(config.InitialClans, members.Count);

            for (int c = 0; c < count; c++)
            {
                CreateClan(tribe);
            }

            members.Sort((a, b) => b.Trust.CompareTo(a.Trust));

            for (int i = 0; i < members.Count; i++)
            {
                members[i].ClanId = tribe.Clans[i % count].Id;
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.ClanFormed,
                $"{tribe.Name} 사람들은 {count}개의 핏줄로 나뉘어 있었다 — {JoinClanNames(tribe)}.", tribeId: tribe.Id));
        }

        private static string JoinClanNames(Tribe tribe)
        {
            var names = new List<string>();

            for (int i = 0; i < tribe.Clans.Count; i++)
            {
                names.Add(tribe.Clans[i].Name);
            }

            return string.Join(", ", names);
        }

        private void UpdateDiscontent(Tribe tribe)
        {
            if (tribe.Clans.Count < 2)
            {
                return;
            }

            Human leader = tribeManager.GetLeader(tribe);
            bool starving = behaviorConfig != null && tribe.TotalFood < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
            float tribeDepth = AverageDepth(tribe, SimulationIds.None);

            for (int i = 0; i < tribe.Clans.Count; i++)
            {
                Clan clan = tribe.Clans[i];
                float delta = leader != null && leader.ClanId == clan.Id ? -config.InPowerRelief : config.OutOfPowerDiscontent;
                delta += Mathf.Max(0f, tribeDepth - AverageDepth(tribe, clan.Id)) / 100f * config.BeliefGapDiscontent;

                if (starving)
                {
                    delta += config.StarvingDiscontent;
                }

                clan.Discontent = Mathf.Clamp(clan.Discontent + delta, 0f, 100f);
            }
        }

        /// <summary>씨족(또는 부족 전체, clanId = None)의 평균 믿음 공유 깊이.</summary>
        public float AverageDepth(Tribe tribe, int clanId)
        {
            int count = 0;
            float total = 0f;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id && (clanId == SimulationIds.None || human.ClanId == clanId))
                {
                    total += human.Belief;
                    count++;
                }
            }

            return count > 0 ? total / count : 0f;
        }

        private void HandleBorn(Tribe tribe, Human child, Human mother)
        {
            if (child.HasClan && tribe.Clans.Count > 0)
            {
                Clan clan = tribe.GetClan(child.ClanId);
                beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.ClanBond, $"{clan?.Name}의 피가 {child.Name}에게 이어졌다", child);
            }
        }
    }
}
