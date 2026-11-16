using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 1단계 시간 제한 위기 — 늑대 무리의 습격(구현 계획 1단계 "위기 1종, 시간 제한 + 예고", 기획서 v3 5.8 "초반은 플레이어가 필요하다").
    ///
    /// 흐름: 예고(멀리서 늑대 울음, 위기 시계 시작) → 무리가 날마다 정착지로 다가옴(마지막 날 정착지에 닿도록) →
    ///   ① 막음: 플레이어가 무리의 늑대에 빙의해 무리를 정착지에서 AvertDistance 밖으로 데려가면 무리는 마을을 비켜 간다.
    ///      부족은 위기를 함께 넘겼고(믿음 +), 사람들은 "늑대는 우리 땅을 비켜 간다"를 믿기 시작한다(계기 WolvesTurnedAway).
    ///   ② 못 막음: 시계가 다 되면 무리가 마을을 덮친다 — 사람이 죽고 창고 식량을 잃는다.
    ///      두려움의 꿈을 꾼 사람이 있으면 사람들이 불가에 모여 있어 죽는 사람이 없다(꿈은 명령이 아니라 그 사람이 정착지 가까이 머무는 성향, 4.3).
    /// 어느 쪽이든 무리는 물러가고, DaysBetweenCrises 뒤 다음 위기가 온다.
    ///
    /// 플레이어는 사람을 움직이지 않는다 — 늑대(동물)에 빙의하는 것과 꿈만 쓴다(CLAUDE.md 3번 원칙 3). 수치는 CrisisConfig(임시).
    /// </summary>
    public class CrisisSystem : MonoBehaviour
    {
        public enum Phase { Waiting, Approaching }

        [SerializeField] private CrisisConfig config;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private int seed = 5150;

        private System.Random random;
        private int nextCrisisDay;
        private bool firstCrisisScheduled;
        private int herdId = SimulationIds.None;
        private int strikeDay;
        private bool ledByGod;
        private Vector2 direction;
        private readonly List<KeyValuePair<int, int>> retreatingHerds = new List<KeyValuePair<int, int>>(); // (무리, 사라질 날)

        public Phase CurrentPhase { get; private set; } = Phase.Waiting;
        public int DaysLeft => CurrentPhase == Phase.Approaching ? Mathf.Max(0, strikeDay - Day) : 0;
        public int CrisisCount { get; private set; }
        public CrisisConfig Config => config;

        /// <summary>위기 시작(부족, 남은 날). 예고.</summary>
        public event Action<Tribe, int> CrisisWarned;
        /// <summary>날마다 무리가 다가옴(부족, 남은 날, 거리). 징후 연출용.</summary>
        public event Action<Tribe, int, int> CrisisApproached;
        /// <summary>막음(부족).</summary>
        public event Action<Tribe> CrisisAverted;
        /// <summary>습격(부족, 죽은 사람 — 없으면 null, 잃은 식량).</summary>
        public event Action<Tribe, Human, int> CrisisStruck;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            random = new System.Random(seed);
            nextCrisisDay = config != null ? config.FirstCrisisDay : int.MaxValue;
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

        /// <summary>지금 위기를 일으키는 무리인가 — 이 무리의 늑대에는 신격과 상관없이 깃들 수 있다(PossessionSystem).</summary>
        public bool IsCrisisHerd(int herd)
        {
            return CurrentPhase == Phase.Approaching && herd == herdId;
        }

        public bool AllowsPossession(Animal animal)
        {
            return animal != null && config != null && config.AllowPossessionRegardlessOfRank && IsCrisisHerd(animal.HerdId);
        }

        /// <summary>위기 무리의 중심 자리. 위기가 없으면 false.</summary>
        public bool TryGetHerdPosition(out Vector2Int position)
        {
            position = Vector2Int.zero;
            return CurrentPhase == Phase.Approaching && animalManager != null && animalManager.TryGetHerdAnchor(herdId, out position);
        }

        /// <summary>무리와 정착지 사이 거리(타일). 위기가 없으면 -1.</summary>
        public int GetDistance()
        {
            Tribe tribe = FindPlayerTribe();

            if (CurrentPhase != Phase.Approaching || tribe == null || animalManager == null || !animalManager.TryGetHerdAnchor(herdId, out Vector2Int anchor))
            {
                return -1;
            }

            return Mathf.RoundToInt(Vector2Int.Distance(anchor, tribe.SettlementPosition));
        }

        /// <summary>무리가 있는 쪽(정착지에서 본 방향, "북동쪽" 등).</summary>
        public string GetDirectionText()
        {
            Tribe tribe = FindPlayerTribe();

            if (CurrentPhase != Phase.Approaching || tribe == null || !animalManager.TryGetHerdAnchor(herdId, out Vector2Int anchor))
            {
                return "";
            }

            Vector2 d = anchor - tribe.SettlementPosition;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            string[] names = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };
            int index = Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8;
            return names[index] + "쪽";
        }

        private void Update()
        {
            // 꺼 두면 위기를 시작하지 않는다(CrisisConfig.CrisisEnabled). 켜는 날부터 첫 위기 날을 센다.
            if (config == null || !config.CrisisEnabled)
            {
                return;
            }

            // 첫 위기 날은 플레이어 부족이 정해진 날부터 센다(부족 고르기 — 고르기 전에는 위기가 없다)
            if (!firstCrisisScheduled && config != null && FindPlayerTribe() != null)
            {
                nextCrisisDay = Day + config.FirstCrisisDay - 1;
                firstCrisisScheduled = true;
            }

            if (CurrentPhase != Phase.Approaching || animalManager == null)
            {
                return;
            }

            if (animalManager.IsHerdPossessed(herdId))
            {
                ledByGod = true;
            }

            // 플레이어가 무리를 충분히 멀리 데려가면 그 자리에서 비켜 간다(30초 안에 결과가 보이게 — 날을 기다리지 않는다)
            int distance = GetDistance();

            if (ledByGod && config != null && distance >= config.AvertDistance)
            {
                Avert();
            }
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || animalManager == null || !config.CrisisEnabled)
            {
                return;
            }

            CleanUpRetreatingHerds(day);
            Tribe tribe = FindPlayerTribe();

            if (tribe == null || !SimulationIds.IsAssigned(tribe.SettlementId))
            {
                return;
            }

            if (CurrentPhase == Phase.Waiting)
            {
                if (day >= nextCrisisDay && (!config.TriggerByHungryWolves || WolvesAreHungry()))
                {
                    StartCrisis(tribe);
                }

                return;
            }

            if (day >= strikeDay)
            {
                Strike(tribe);
                return;
            }

            // 플레이어가 빙의하고 있지 않으면 마지막 날 정착지에 닿도록 다가온다 — 플레이어가 데려간 만큼 다시 걸어와야 한다
            if (!animalManager.IsHerdPossessed(herdId) && animalManager.TryGetHerdAnchor(herdId, out Vector2Int anchor))
            {
                Vector2 home = tribe.SettlementPosition;
                Vector2 toHome = home - (Vector2)anchor;
                float remaining = Mathf.Max(0f, toHome.magnitude - config.StrikeDistance);
                int daysLeft = Mathf.Max(1, strikeDay - day);
                Vector2 next = (Vector2)anchor + toHome.normalized * (remaining / daysLeft);
                animalManager.SetHerdAnchor(herdId, FindStandable(Vector2Int.RoundToInt(next)));
            }

            CrisisApproached?.Invoke(tribe, DaysLeft, GetDistance());
        }

        /// <summary>
        /// 굶주린 늑대(임시안): 겨울이고, 지역의 사슴이 늑대 수에 견주어 모자랄 때. 사슴 수는 강수·풀·사냥에서 나오므로
        /// 가뭄이 든 해나 사람이 사슴을 많이 잡은 해의 겨울에 무리가 마을로 온다.
        /// </summary>
        private bool WolvesAreHungry()
        {
            RegionSimulation region = worldGenerator != null ? worldGenerator.Region : null;

            if (clock == null || clock.CurrentSeason != Season.Winter || region == null || region.Fauna == null)
            {
                return false;
            }

            double wolves = region.Fauna.TotalPredators();
            return wolves >= 1.0 && region.Fauna.TotalHerbivores() < wolves * config.DeerPerWolfBelow;
        }

        private void StartCrisis(Tribe tribe)
        {
            int wolf = animalManager.SpeciesConfig != null ? animalManager.SpeciesConfig.IndexOf(AnimalShape.Wolf) : -1;

            if (wolf < 0)
            {
                nextCrisisDay = int.MaxValue;
                return;
            }

            for (int attempt = 0; attempt < 16; attempt++)
            {
                float angle = (float)(random.NextDouble() * Math.PI * 2.0);
                direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2Int spot = tribe.SettlementPosition + Vector2Int.RoundToInt(direction * config.StartDistance);

                if (worldGenerator == null || !worldGenerator.IsWalkable(spot))
                {
                    continue;
                }

                if (animalManager.SpawnHerd(wolf, spot, config.WolfCount) > 0)
                {
                    herdId = animalManager.LastSpawnedHerdId;
                    break;
                }
            }

            if (!SimulationIds.IsAssigned(herdId))
            {
                nextCrisisDay = Day + 1; // 자리를 못 찾았다 — 내일 다시
                return;
            }

            CurrentPhase = Phase.Approaching;
            CrisisCount++;
            ledByGod = false;
            strikeDay = Day + config.DaysToStrike;

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.CrisisWarned,
                $"밤마다 {GetDirectionText()}에서 늑대 울음이 들린다. 무리가 이쪽으로 오고 있다 — {config.DaysToStrike}일 안에 마을에 닿는다.",
                tribeId: tribe.Id));
            CrisisWarned?.Invoke(tribe, config.DaysToStrike);
        }

        private void Avert()
        {
            Tribe tribe = FindPlayerTribe();

            if (tribe == null)
            {
                return;
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.CrisisAverted,
                "늑대 무리가 방향을 틀어 마을을 비켜 갔다.", tribeId: tribe.Id,
                intervention: DivineInterventionType.Possession, interpretation: "당신이 깃든 늑대가 무리를 멀리 데려감"));

            if (beliefSystem != null)
            {
                beliefSystem.AddBelief(tribe, config.AvertedBelief);
                beliefSystem.BirthOrConfirm(tribe, BeliefOrigin.WolvesTurnedAway, BeliefTag.Wolf,
                    "다가오던 늑대 무리가 마을 앞에서 돌아섰다", null);
            }

            // 목격자는 무리를 데려간 자리 기준이다 — 마을에서 먼 곳에서 일어난 일이면 본 사람이 없을 수 있다.
            Vector2Int herdAt = animalManager.TryGetHerdAnchor(herdId, out Vector2Int anchor) ? anchor : tribe.SettlementPosition;
            Outcome outcome = new Outcome
            {
                Domain = OutcomeDomain.Safety,
                Good = true,
                Stakes = config.AvertedStakes,
                TribeId = tribe.Id,
                DivineInvolved = true,
                Summary = $"{Day}일째, 늑대 무리가 마을을 비켜 갔다.",
            };
            simulationManager?.RecordOutcome(outcome, herdAt);

            CrisisAverted?.Invoke(tribe);
            EndCrisis(tribe);
        }

        private void Strike(Tribe tribe)
        {
            List<Human> members = new List<Human>();
            bool guarded = false;

            for (int i = 0; i < simulationManager.Humans.Count; i++)
            {
                Human human = simulationManager.Humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id)
                {
                    members.Add(human);
                    guarded |= human.ActiveDream == DreamEmotion.Fear;
                }
            }

            guarded &= config.FearDreamPreventsDeath;

            // 무리가 마을에 들이닥치는 모습
            animalManager.SetHerdAnchor(herdId, tribe.SettlementPosition);

            Human victim = null;
            List<int> killedIds = new List<int>();

            if (!guarded)
            {
                for (int d = 0; d < config.DeathsOnStrike && members.Count > 0; d++)
                {
                    int index = random.Next(members.Count);
                    victim = members[index];
                    members.RemoveAt(index);
                    victim.Health = 0;
                    killedIds.Add(victim.Id);
                    simulationManager?.RegisterDeath(victim, DeathCause.WolfAttack);
                }
            }

            float loss = guarded ? config.FoodLossWhenGuarded : config.FoodLossOnStrike;
            int lostFood = Mathf.RoundToInt(tribe.StoredFood * loss);
            int lostMeat = Mathf.RoundToInt(tribe.StoredMeat * loss);
            int lostGrain = Mathf.RoundToInt(tribe.StoredGrain * loss);
            tribe.StoredFood -= lostFood;
            tribe.StoredMeat -= lostMeat;
            tribe.StoredGrain -= lostGrain;

            int totalLost = lostFood + lostMeat + lostGrain;
            string message;

            if (victim != null)
            {
                message = $"늑대 무리가 마을을 덮쳤다. {KoreanText.EunNeun(victim.Name)} 돌아오지 못했고, 창고의 먹을 것도 흩어졌다.";
            }
            else if (totalLost > 0)
            {
                message = "늑대 무리가 마을을 덮쳤지만 사람들은 불가에 모여 있었다. 다친 사람은 없고, 창고의 먹을 것만 흩어졌다.";
            }
            else
            {
                message = "늑대 무리가 마을까지 왔지만 사람들은 불가에 모여 있었다. 늑대들은 아무것도 얻지 못하고 물러갔다.";
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.CrisisStruck, message,
                tribeId: tribe.Id, humanId: victim != null ? victim.Id : SimulationIds.None,
                intervention: guarded ? DivineInterventionType.Dream : DivineInterventionType.None,
                interpretation: guarded ? "두려움의 꿈을 꾼 사람이 사람들을 불가로 모음" : null,
                changes: new[]
                {
                    new SimulationEventChange("Population", victim != null ? -1 : 0),
                    new SimulationEventChange("Food", -totalLost),
                }));

            RecordStrikeOutcome(tribe, victim, killedIds, totalLost, guarded);
            CrisisStruck?.Invoke(tribe, victim, totalLost);
            EndCrisis(tribe);
        }

        /// <summary>습격을 Outcome 하나로 남긴다. 습격으로 죽은 사람은 여기 Involved에 들어가고 죽음 Outcome을 따로 내지 않는다.</summary>
        private void RecordStrikeOutcome(Tribe tribe, Human victim, List<int> killedIds, int totalLost, bool guarded)
        {
            bool harmed = killedIds.Count > 0 || totalLost > 0;
            string summary;

            if (victim != null)
            {
                summary = $"{Day}일째, 늑대 무리가 마을을 덮쳐 {KoreanText.IGa(victim.Name)} 죽고 식량 {totalLost}을 잃었다.";
            }
            else if (harmed)
            {
                summary = $"{Day}일째, 늑대 무리가 마을을 덮쳐 식량 {totalLost}을 잃었다.";
            }
            else
            {
                summary = $"{Day}일째, 늑대 무리가 마을까지 왔지만 피해가 없었다.";
            }

            Outcome outcome = new Outcome
            {
                Domain = OutcomeDomain.Safety,
                Good = !harmed,
                Stakes = harmed ? config.StruckStakes : config.AvertedStakes,
                TribeId = tribe.Id,
                DivineInvolved = guarded || ledByGod,
                Summary = summary,
            };
            outcome.Involved.AddRange(killedIds);
            simulationManager?.RecordOutcome(outcome, tribe.SettlementPosition);
        }

        private void EndCrisis(Tribe tribe)
        {
            if (animalManager.TryGetHerdAnchor(herdId, out Vector2Int anchor))
            {
                Vector2 away = (Vector2)(anchor - tribe.SettlementPosition);
                away = away.sqrMagnitude > 0.01f ? away.normalized : direction;
                animalManager.SetHerdAnchor(herdId, FindStandable(tribe.SettlementPosition + Vector2Int.RoundToInt(away * config.RetreatDistance)));
            }

            retreatingHerds.Add(new KeyValuePair<int, int>(herdId, Day + config.DespawnAfterDays));
            herdId = SimulationIds.None;
            CurrentPhase = Phase.Waiting;
            nextCrisisDay = Day + config.DaysBetweenCrises;
        }

        /// <summary>물러간 무리는 며칠 뒤 사라진다 — 플레이어가 빙의하고 있는 짐승은 건드리지 않는다.</summary>
        private void CleanUpRetreatingHerds(int day)
        {
            for (int i = retreatingHerds.Count - 1; i >= 0; i--)
            {
                if (day < retreatingHerds[i].Value)
                {
                    continue;
                }

                int herd = retreatingHerds[i].Key;

                if (animalManager.IsHerdPossessed(herd))
                {
                    continue;
                }

                for (int a = 0; a < animalManager.Animals.Count; a++)
                {
                    if (animalManager.Animals[a].HerdId == herd && animalManager.Animals[a].IsAlive)
                    {
                        animalManager.Kill(animalManager.Animals[a]);
                    }
                }

                retreatingHerds.RemoveAt(i);
            }
        }

        private Vector2Int FindStandable(Vector2Int tile)
        {
            if (worldGenerator == null || worldGenerator.IsWalkable(tile))
            {
                return tile;
            }

            for (int r = 1; r <= 4; r++)
            {
                for (int x = -r; x <= r; x++)
                {
                    for (int y = -r; y <= r; y++)
                    {
                        Vector2Int candidate = tile + new Vector2Int(x, y);

                        if (worldGenerator.IsWalkable(candidate))
                        {
                            return candidate;
                        }
                    }
                }
            }

            return tile;
        }

        private Tribe FindPlayerTribe()
        {
            if (simulationManager == null)
            {
                return null;
            }

            for (int i = 0; i < simulationManager.Tribes.Count; i++)
            {
                if (simulationManager.Tribes[i].IsPlayerControlled)
                {
                    return simulationManager.Tribes[i];
                }
            }

            return null;
        }
    }
}
