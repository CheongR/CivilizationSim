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
    /// 질병 (필수 25, GameConcept.md 7.6). 밀도(거처를 넘는 인구)와 굶주림이 병이 돌 확률을 올린다 — "밀도 → 역병"(3장 인과).
    /// 앓는 사람은 쉬고(일하지 않음), 날마다 다른 사람에게 옮기거나 낮은 확률로 죽는다.
    ///
    /// 병이 돌기 시작하면 신호(FellSick)만 낸다 — 부족이 무엇을 할지 정하는 숙고와 믿음은 2층(DiseaseResponse)이 맡고,
    /// 이 시스템은 정해진 방침(Tribe.DiseasePolicy)만 읽는다. 치료 미세관리는 없다.
    /// </summary>
    public class DiseaseSystem : MonoBehaviour
    {
        [SerializeField] private ClanConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private int randomSeed = 2468;

        private System.Random random;

        /// <summary>누군가 병에 걸림 (부족, 그 사람, 새로 도는 병인가).</summary>
        public event Action<Tribe, Human, bool> FellSick;
        /// <summary>병으로 죽음.</summary>
        public event Action<Tribe, Human> DiedOfSickness;

        /// <summary>병의 값(씬에서 이 컴포넌트에 연결돼 있다). 숙고를 여는 DiseaseResponse가 읽는다.</summary>
        public ClanConfig Config => config;
        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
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

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || humanManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                TickTribe(tribes[i]);
            }
        }

        private void TickTribe(Tribe tribe)
        {
            var members = new List<Human>();
            var sick = new List<Human>();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                {
                    members.Add(humans[i]);

                    if (humans[i].Sick)
                    {
                        sick.Add(humans[i]);
                    }
                }
            }

            if (members.Count == 0)
            {
                return;
            }

            if (sick.Count == 0)
            {
                tribe.DiseasePolicy = DiseasePolicy.None;
                TryOutbreak(tribe, members);
                return;
            }

            float spread = config.SpreadChance * (tribe.DiseasePolicy == DiseasePolicy.Isolate ? config.IsolationSpreadMultiplier : 1f);
            float death = config.DeathChancePerDay * (tribe.DiseasePolicy == DiseasePolicy.Ritual ? config.RitualDeathMultiplier : 1f)
                * (IsStarving(tribe) ? 2f : 1f);

            for (int i = 0; i < sick.Count; i++)
            {
                Human person = sick[i];

                // 옮김
                if (random.NextDouble() < spread)
                {
                    Human target = members[random.Next(members.Count)];

                    if (!target.Sick)
                    {
                        Infect(tribe, target, false);
                    }
                }

                // 죽음 / 나음
                if (random.NextDouble() < death)
                {
                    person.Health = 0;
                    person.Sick = false;
                    simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.DiedOfSickness,
                        $"{KoreanText.EunNeun(person.Name)} 열병을 이기지 못했다.", tribeId: tribe.Id, humanId: person.Id,
                        changes: new[] { new SimulationEventChange("Population", -1) }));
                    simulationManager?.RecordDeathOutcome(person, OutcomeDomain.Health, DeathCause.Sickness, "열병을 이기지 못했다.");
                    DiedOfSickness?.Invoke(tribe, person);
                }
                else if (--person.SickDaysLeft <= 0)
                {
                    person.Sick = false;
                }
            }
        }

        private void TryOutbreak(Tribe tribe, List<Human> members)
        {
            float chance = config.OutbreakChance;

            if (populationGrowthSystem != null && tribe.Population > populationGrowthSystem.GetHousing(tribe))
            {
                chance += config.CrowdedOutbreakBonus;
            }

            if (IsStarving(tribe))
            {
                chance += config.StarvingOutbreakBonus;
            }

            if (random.NextDouble() < chance)
            {
                Infect(tribe, members[random.Next(members.Count)], true);
            }
        }

        /// <summary>병에 걸리게 한다. 새로 도는 병이면 FellSick 신호의 세 번째 값이 true다 — 2층이 그 신호로 숙고를 연다. (테스트·다른 시스템에서도 부를 수 있게 public)</summary>
        public void Infect(Tribe tribe, Human person, bool newOutbreak)
        {
            person.Sick = true;
            person.SickDaysLeft = config.SickDays; // 하던 일은 JobAssignmentSystem이 내려놓게 한다
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.FellSick,
                newOutbreak ? $"{KoreanText.IGa(person.Name)} 열에 들떠 쓰러졌다. 병이 돌기 시작했다." : $"{person.Name}도 앓기 시작했다.",
                tribeId: tribe.Id, humanId: person.Id));
            FellSick?.Invoke(tribe, person, newOutbreak);
        }

        private bool IsStarving(Tribe tribe)
        {
            return behaviorConfig != null && tribe.TotalFood < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
        }
    }
}
