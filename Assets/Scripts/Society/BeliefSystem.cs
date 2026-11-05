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
    /// 공통된 믿음 — 믿음(자원)의 증감과 믿음 내용의 탄생·확인·망각 (GameConcept.md 4.2, 4.6, 4.7, 6.3).
    ///
    /// **믿음은 문명의 것이다.** 크기는 <see cref="Tribe.BeliefPool"/>, 내용은 <see cref="Tribe.BeliefContents"/>.
    /// 플레이어는 GodManager를 통해 플레이어 부족의 믿음을 빌려 쓴다.
    ///
    /// 믿음 내용이 생기는 길(M0):
    /// - 플레이어의 개입이 좋은 결과를 내고 누군가 "알아차림"에 이름 → 그 개입(과 이끈 짐승의 태그)에 맞는 믿음이 생긴다
    ///   (새를 따라가 찾은 사냥 → "새가 사냥감 있는 곳을 알려준다", 플레이어가 몰고 온 사슴 무리 사냥 → "사슴이 굶주린 사람을 이끈다",
    ///   꿈 → "꿈은 뜻이 있다").
    ///   무엇이 생길지는 개입의 종류가 정한다 — 해석 테이블(M1)이 생기면 해석자·문화·상황 가중치로 바뀐다.
    /// - 며칠 동안의 굶주림을 함께 넘김 → "함께 견디면 굶주림도 지나간다". **플레이어가 개입하지 않아도 생긴다.**
    /// 같은 일이 다시 일어나면 그 믿음이 확인된다(강도 ↑, 믿음 ↑). 오래 확인되지 않으면 잊힌다.
    ///
    /// 믿음(자원)이 오르는 것: 플레이어 거점의 기운(임시 안전장치), 믿음 내용 하나하나(강도 비례, 전승),
    /// 믿음의 확인, 함께 넘긴 위기. 줄어드는 것: 개입 비용, 빙의한 동물의 죽음, 시련 실패(각 시스템이 GodManager로).
    /// 믿음의 배신은 <see cref="Betray"/> — 지금은 가호의 실패만 부른다(2026-10-28). 신탁 빗나감 등은 그 시스템이 생길 때.
    /// ⚠ 아직 없는 감소: 분열, 흡수, 믿음과 어긋난 개입 — 해당 시스템이 생길 때.
    /// </summary>
    public class BeliefSystem : MonoBehaviour
    {
        [SerializeField] private BeliefConfig config;
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private BuildingPlannerSystem buildingPlannerSystem;
        [SerializeField] private ToolProgressionSystem toolProgressionSystem;
        [SerializeField] private LeadershipSystem leadershipSystem;

        // 부족별 살아 있는 사람 수(죽음 감지)와 잉여가 이어진 날 수
        private readonly Dictionary<int, int> aliveCount = new Dictionary<int, int>();
        private readonly Dictionary<int, int> plentyStreak = new Dictionary<int, int>();

        // 부족별 연속으로 굶주린 날 수
        private readonly Dictionary<int, int> starvingDays = new Dictionary<int, int>();
        // 하루 소수점 증가분을 정수로 보여주기 위해 BeliefPool은 float — 별도 누적기는 필요 없다.

        /// <summary>믿음 내용이 생겨남(부족, 믿음, 계기가 된 사람 — 위기처럼 사람이 없으면 null).</summary>
        public event Action<Tribe, BeliefContent, Human> BeliefBorn;
        /// <summary>같은 일이 다시 일어나 믿음이 확인됨.</summary>
        public event Action<Tribe, BeliefContent> BeliefConfirmed;
        /// <summary>오래 확인되지 않아 잊힘.</summary>
        public event Action<Tribe, BeliefContent> BeliefForgotten;

        public BeliefConfig Config => config;
        private int Day => simulationManager != null ? simulationManager.CurrentDay : 0;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            buildingPlannerSystem = buildingPlannerSystem != null ? buildingPlannerSystem : FindAnyObjectByType<BuildingPlannerSystem>();
            toolProgressionSystem = toolProgressionSystem != null ? toolProgressionSystem : FindAnyObjectByType<ToolProgressionSystem>();
            leadershipSystem = leadershipSystem != null ? leadershipSystem : FindAnyObjectByType<LeadershipSystem>();
        }

        private void OnEnable()
        {
            if (clock != null)
            {
                clock.DayAdvanced += HandleDayAdvanced;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.ExperienceGained += HandleExperienceGained;
            }

            if (buildingPlannerSystem != null)
            {
                buildingPlannerSystem.BuildingCompleted += HandleBuildingCompleted;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced += HandleToolTierAdvanced;
            }

            if (leadershipSystem != null)
            {
                leadershipSystem.LeaderChanged += HandleLeaderChanged;
            }
        }

        private void OnDisable()
        {
            if (clock != null)
            {
                clock.DayAdvanced -= HandleDayAdvanced;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.ExperienceGained -= HandleExperienceGained;
            }

            if (buildingPlannerSystem != null)
            {
                buildingPlannerSystem.BuildingCompleted -= HandleBuildingCompleted;
            }

            if (toolProgressionSystem != null)
            {
                toolProgressionSystem.ToolTierAdvanced -= HandleToolTierAdvanced;
            }

            if (leadershipSystem != null)
            {
                leadershipSystem.LeaderChanged -= HandleLeaderChanged;
            }
        }

        /// <summary>
        /// 묶는 힘(6.3) — 인구에 비해 **공통된 믿음 내용**이 얼마나 되는가(0~1). 모자라면 분열 압력이 된다(필수 28).
        /// 묶이는 사람 = BindingKinshipPeople(믿음 없이도 서로 아는 수) + 공통된 믿음 / BindingCommonBeliefPerPerson, 이것을 인구로 나눈다.
        /// 공통된 믿음 = 부족 전체가 공유하는 믿음 내용의 강도 합 × 평균 믿음 공유 깊이/100. 씨족끼리만 믿는 것은 넣지 않는다.
        /// 플레이어가 쓰는 믿음(크기, <see cref="Tribe.BeliefPool"/>)은 쓰지 않는다 — 그 자원은 플레이어의 개입에만 쓰인다(기획서 v3 4.2, 2026-10-30).
        /// </summary>
        public float GetBindingForce(Tribe tribe)
        {
            if (tribe == null || config == null || tribe.Population <= 0)
            {
                return 1f;
            }

            float strength = 0f;

            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                if (tribe.BeliefContents[i].Scope == BeliefScope.Tribe)
                {
                    strength += tribe.BeliefContents[i].Strength;
                }
            }

            // 몇 안 되는 사람은 믿음 없이도 서로를 안다(혈연·얼굴) — 그 너머를 공통된 믿음이 묶는다
            float common = strength * GetAverageSharing(tribe) / 100f;
            float bound = config.BindingKinshipPeople + common / config.BindingCommonBeliefPerPerson;
            return Mathf.Clamp01(bound / tribe.Population);
        }

        /// <summary>부족 사람들의 평균 믿음 공유 깊이(0~100). 개별 유닛이 없는 부족(수치 부족)은 모두가 깊이 공유한다고 본다.</summary>
        private float GetAverageSharing(Tribe tribe)
        {
            if (humanManager == null)
            {
                return 100f;
            }

            int count = 0;
            float total = 0f;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].TribeId == tribe.Id)
                {
                    total += humans[i].Belief;
                    count++;
                }
            }

            return count > 0 ? total / count : 100f;
        }

        /// <summary>계기만으로 믿음을 낳거나 확인한다(태그로 고를 필요가 없는 계기 — 숙고 결과, 건물, 죽음 등).</summary>
        public void BirthOrConfirm(Tribe tribe, BeliefOrigin origin, string reason, Human by = null)
        {
            BeliefContentDefinition definition = config != null ? config.FindByOrigin(origin) : null;

            if (tribe == null || definition == null)
            {
                return;
            }

            BeliefContent existing = tribe.FindBelief(definition);

            if (existing != null)
            {
                Confirm(tribe, existing);
            }
            else
            {
                Birth(tribe, definition, reason, by);
            }
        }

        // ---------- 사건 → 믿음 (2026-10-28) ----------

        private void HandleBuildingCompleted(Tribe tribe, Building building)
        {
            if (building.Type == BuildingType.Warehouse)
            {
                BirthOrConfirm(tribe, BeliefOrigin.StorehouseBuilt, "첫 곳간을 채웠다");
            }
            else if (building.Type == BuildingType.Residence)
            {
                BirthOrConfirm(tribe, BeliefOrigin.HearthBuilt, "한 지붕 아래 불을 피웠다");
            }
        }

        private void HandleToolTierAdvanced(Tribe tribe, ToolTier tier)
        {
            BirthOrConfirm(tribe, BeliefOrigin.ToolAdvanced, $"{ToolTierText.Name(tier)} 도구를 처음 만들었다");
        }

        private void HandleLeaderChanged(Tribe tribe, Human newLeader, Human previous)
        {
            if (previous != null && previous.IsAlive)
            {
                BirthOrConfirm(tribe, BeliefOrigin.LeaderReplaced, $"사람들이 {KoreanText.EulReul(previous.Name)} 두고 {KoreanText.EulReul(newLeader.Name)} 따랐다", newLeader);
            }
        }

        /// <summary>같은 부족 사람들이 함께 믿는 만큼 각자의 '믿음 공유 깊이'가 자란다(6.3 확산). 새로 온 사람도 시간이 지나면 젖어 든다.</summary>
        private void SpreadSharing(Tribe tribe)
        {
            if (humanManager == null || tribe.BeliefContents.Count == 0)
            {
                return;
            }

            float total = 0f;

            for (int i = 0; i < tribe.BeliefContents.Count; i++)
            {
                total += tribe.BeliefContents[i].Strength;
            }

            int gain = Mathf.RoundToInt(config.SpreadPerDay * Mathf.Min(1f, total / 100f));
            int cap = Mathf.Min(100, Mathf.RoundToInt(total));
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id && human.Belief < cap)
                {
                    human.ChangeBelief(Mathf.Min(gain, cap - human.Belief));
                }
            }
        }

        /// <summary>처음 죽음 → "죽은 자는 지켜본다"(조상 믿음의 시작), 그 뒤의 죽음은 확인.</summary>
        private void CheckDeaths(Tribe tribe)
        {
            if (humanManager == null)
            {
                return;
            }

            // 죽은 사람 수로 센다 — 분열로 떠난 사람(Departed)은 죽음이 아니다(2026-10-28)
            int dead = 0;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].Health <= 0 && humans[i].TribeId == tribe.Id)
                {
                    dead++;
                }
            }

            if (aliveCount.TryGetValue(tribe.Id, out int before) && dead > before)
            {
                BirthOrConfirm(tribe, BeliefOrigin.FirstDeath, "처음으로 함께 살던 사람을 땅에 묻었다");
            }

            aliveCount[tribe.Id] = dead;
        }

        private void CheckPlenty(Tribe tribe)
        {
            if (tribe.IsNumeric)
            {
                return; // 수치 부족의 곳간은 실제로 먹고 남는 양이 아니다 — 같은 날 네 부족이 한꺼번에 "넉넉함"을 믿게 되던 문제(2026-10-28 M1 빌드 검증)
            }

            plentyStreak.TryGetValue(tribe.Id, out int streak);
            streak = tribe.TotalFood >= tribe.Population * config.PlentyFoodPerPerson ? streak + 1 : 0;
            plentyStreak[tribe.Id] = streak;

            if (streak == config.PlentyDays)
            {
                BirthOrConfirm(tribe, BeliefOrigin.PlentyShared, $"{config.PlentyDays}일 동안 곳간이 넉넉했고, 사람들은 나누어 먹었다");
            }
        }

        /// <summary>충돌하는 믿음을 약하게 한다 — 강도 0이면 무너진다.</summary>
        private void ApplyConflicts(Tribe tribe, BeliefContentDefinition definition)
        {
            for (int i = tribe.BeliefContents.Count - 1; i >= 0; i--)
            {
                BeliefContent other = tribe.BeliefContents[i];

                if (other.Definition == definition || !definition.ConflictsWithDefinition(other.Definition))
                {
                    continue;
                }

                other.ChangeStrength(-config.ConflictStrengthLoss);

                if (other.Strength > 0f)
                {
                    continue;
                }

                tribe.BeliefContents.RemoveAt(i);
                simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefForgotten,
                    $"\"{definition.DisplayName}\" — 사람들은 더 이상 \"{other.Name}\"고 말하지 않는다.",
                    tribeId: tribe.Id, interpretation: other.Name));
                BeliefForgotten?.Invoke(tribe, other);
            }
        }

        /// <summary>새로 생긴 부족에 시작 믿음을 준다. SimulationManager가 시작 부족을 만든 직후 부른다.</summary>
        public void InitializeTribe(Tribe tribe)
        {
            if (tribe != null && config != null)
            {
                tribe.BeliefPool = config.StartingBelief;
            }
        }

        public void AddBelief(Tribe tribe, float amount)
        {
            if (tribe == null || amount <= 0f)
            {
                return;
            }

            float max = config != null ? config.MaxBelief : float.MaxValue;
            tribe.BeliefPool = Mathf.Min(max, tribe.BeliefPool + amount);
        }

        /// <summary>믿음을 쓴다. 모자라면 아무것도 깎지 않고 false.</summary>
        public bool TrySpend(Tribe tribe, float amount)
        {
            if (tribe == null || amount < 0f || tribe.BeliefPool < amount)
            {
                return false;
            }

            tribe.BeliefPool -= amount;
            return true;
        }

        /// <summary>
        /// 다른 경로(가호 등)로 생긴 계기 — 그 계기의 믿음이 아직 없으면 생기고, 있으면 확인된다.
        /// 알아차림을 거치지 않는다: 가호를 받은 지도자의 성공은 부족 모두가 지켜본 "눈에 띄는 성공"이다(6.2).
        /// </summary>
        public void BirthOrConfirm(Tribe tribe, BeliefOrigin origin, BeliefTag tags, string reason, Human by)
        {
            BeliefContentDefinition definition = config != null ? config.FindByOrigin(origin, tags) : null;

            if (tribe == null || definition == null)
            {
                return;
            }

            BeliefContent existing = tribe.FindBelief(definition);

            if (existing != null)
            {
                Confirm(tribe, existing);
            }
            else
            {
                Birth(tribe, definition, reason, by);
            }
        }

        /// <summary>
        /// 믿음의 배신(4.6) — 기대가 어긋났다. 믿음(자원)이 줄고, 그 기대를 떠받치던 믿음 내용(태그가 맞는 것)이 약해진다.
        /// 강도가 0이 되면 그 믿음은 무너진다(잊힘과 같은 처리) — "다른 믿음이 자랄 자리"(5번 잠금 방지 탈출구 4).
        /// </summary>
        public void Betray(Tribe tribe, BeliefTag tags, float strengthLoss, float beliefLoss, string message, Human by)
        {
            Betray(tribe, d => d.Matches(tags), strengthLoss, beliefLoss, message, by);
        }

        /// <summary>믿음의 배신 — 그 계기(origin)로 생긴 믿음 내용만 약해진다(예: 빗나간 예언은 예언으로 생긴 믿음만).</summary>
        public void Betray(Tribe tribe, BeliefOrigin origin, float strengthLoss, float beliefLoss, string message, Human by)
        {
            Betray(tribe, d => d.Origin == origin, strengthLoss, beliefLoss, message, by);
        }

        private void Betray(Tribe tribe, Func<BeliefContentDefinition, bool> affected, float strengthLoss, float beliefLoss, string message, Human by)
        {
            if (tribe == null)
            {
                return;
            }

            tribe.BeliefPool = Mathf.Max(0f, tribe.BeliefPool - beliefLoss);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefBetrayed, message,
                tribeId: tribe.Id, humanId: by != null ? by.Id : SimulationIds.None,
                changes: new[] { new SimulationEventChange("Belief", -Mathf.RoundToInt(beliefLoss)) }));

            for (int i = tribe.BeliefContents.Count - 1; i >= 0; i--)
            {
                BeliefContent content = tribe.BeliefContents[i];

                if (!affected(content.Definition))
                {
                    continue;
                }

                content.ChangeStrength(-strengthLoss);

                if (content.Strength <= 0f)
                {
                    tribe.BeliefContents.RemoveAt(i);
                    simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefForgotten,
                        $"사람들은 더 이상 \"{content.Name}\"고 말하지 않는다.",
                        tribeId: tribe.Id, interpretation: content.Name));
                    BeliefForgotten?.Invoke(tribe, content);
                }
            }
        }

        // ---------- 플레이어의 개입이 좋은 결과를 냄 (AwarenessSystem) ----------

        private void HandleExperienceGained(Human human, string reason, DivineInterventionType intervention, bool noticed, BeliefTag tags)
        {
            if (config == null || tribeManager == null || !human.HasTribe)
            {
                return;
            }

            BeliefOrigin origin;

            switch (intervention)
            {
                case DivineInterventionType.Possession: origin = BeliefOrigin.PossessionLedHunt; break;
                case DivineInterventionType.Dream: origin = BeliefOrigin.DreamPaidOff; break;
                default: return;
            }

            BeliefContentDefinition definition = config.FindByOrigin(origin, tags);
            Tribe tribe = tribeManager.GetTribe(human.TribeId);

            if (definition == null || tribe == null)
            {
                return;
            }

            BeliefContent existing = tribe.FindBelief(definition);

            if (existing != null)
            {
                Confirm(tribe, existing);
            }
            else if (noticed)
            {
                // 이상한 일이 쌓여 누군가 "무언가 있다"고 느낀 순간, 그 일이 부족이 함께 믿는 문장이 된다(4.7 "첫 믿음").
                Birth(tribe, definition, $"{KoreanText.EunNeun(human.Name)} {reason}", human);
            }
        }

        // ---------- 하루 ----------

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];
                float gain = tribe.IsPlayerControlled ? config.BaseBeliefPerDay : 0f;

                for (int c = tribe.BeliefContents.Count - 1; c >= 0; c--)
                {
                    BeliefContent content = tribe.BeliefContents[c];
                    gain += content.Definition.DailyBeliefGain * content.Strength / 100f;
                    Forget(tribe, content, day);
                }

                AddBelief(tribe, gain);
                UpdateCrisis(tribe, day);
                SpreadSharing(tribe);
                CheckDeaths(tribe);
                CheckPlenty(tribe);
            }
        }

        /// <summary>오래 확인되지 않은 믿음은 잊힌다(6.3 "망각").</summary>
        private void Forget(Tribe tribe, BeliefContent content, int day)
        {
            if (day - content.LastConfirmedDay < content.Definition.ForgetAfterDays)
            {
                return;
            }

            content.ChangeStrength(-content.Definition.ForgetPerDay);

            if (content.Strength > 0f)
            {
                return;
            }

            tribe.BeliefContents.Remove(content);
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.BeliefForgotten,
                $"사람들은 더 이상 \"{content.Name}\"고 말하지 않는다.",
                tribeId: tribe.Id, interpretation: content.Name));
            BeliefForgotten?.Invoke(tribe, content);
        }

        /// <summary>며칠 굶주리다 벗어나면 "함께 넘긴 위기"(4.6) — 믿음이 오르고, 처음이면 믿음 내용이 생긴다.</summary>
        private void UpdateCrisis(Tribe tribe, int day)
        {
            if (behaviorConfig == null)
            {
                return;
            }

            bool starving = tribe.TotalFood < tribe.Population * behaviorConfig.StarvingFoodPerPerson;
            starvingDays.TryGetValue(tribe.Id, out int days);

            if (starving)
            {
                starvingDays[tribe.Id] = days + 1;
                return;
            }

            starvingDays[tribe.Id] = 0;

            if (days < config.CrisisMinStarvingDays)
            {
                return;
            }

            AddBelief(tribe, config.CrisisOvercomeBelief);
            simulationManager?.RecordEvent(new SimulationEvent(day, SimulationEventType.CrisisOvercome,
                $"{days}일의 굶주림이 지나갔다. 사람들은 함께 견뎌냈다.",
                tribeId: tribe.Id,
                changes: new[] { new SimulationEventChange("Belief", Mathf.RoundToInt(config.CrisisOvercomeBelief)) }));

            BeliefContentDefinition definition = config.FindByOrigin(BeliefOrigin.CrisisOvercome);

            if (definition == null)
            {
                return;
            }

            BeliefContent existing = tribe.FindBelief(definition);

            if (existing != null)
            {
                Confirm(tribe, existing);
            }
            else
            {
                Birth(tribe, definition, $"{days}일의 굶주림을 함께 넘겼다", null);
            }
        }

        // ---------- 탄생 · 확인 ----------

        private void Birth(Tribe tribe, BeliefContentDefinition definition, string reason, Human by)
        {
            BeliefContent content = new BeliefContent(definition, Day, reason);
            tribe.BeliefContents.Add(content);
            ApplyConflicts(tribe, definition);
            tribe.ChangeMilitancy(definition.MilitancyBias);
            tribe.ChangeCohesion(definition.CohesionBias);
            tribe.ChangeTradition(definition.TraditionBias);

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefBorn,
                $"그 뒤로 사람들은 \"{definition.DisplayName}\"고 믿었다. ({reason})",
                tribeId: tribe.Id, humanId: by != null ? by.Id : SimulationIds.None,
                interpretation: definition.DisplayName,
                changes: new[] { new SimulationEventChange("BeliefStrength", Mathf.RoundToInt(content.Strength)) }));
            BeliefBorn?.Invoke(tribe, content, by);
        }

        /// <summary>
        /// 믿음이 확인됨 — 강도와 믿음(자원)이 오른다. 한 사건의 목격자가 여럿이어도 하루 한 번만 센다
        /// (생겨난 날도 확인된 날로 친다 — 믿음을 낳은 바로 그 사냥의 다른 목격자가 "확인"으로 또 세지 않게).
        /// </summary>
        private void Confirm(Tribe tribe, BeliefContent content)
        {
            if (content.LastConfirmedDay == Day)
            {
                return;
            }

            content.LastConfirmedDay = Day;
            content.ConfirmCount++;
            ApplyConflicts(tribe, content.Definition);
            content.ChangeStrength(content.Definition.ConfirmStrengthGain);
            AddBelief(tribe, content.Definition.ConfirmBeliefGain);

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.BeliefConfirmed,
                $"\"{content.Name}\" — 사람들은 다시 그것을 보았다. 강도 {content.Strength:0}.",
                tribeId: tribe.Id, interpretation: content.Name,
                changes: new[] { new SimulationEventChange("Belief", Mathf.RoundToInt(content.Definition.ConfirmBeliefGain)) }));
            BeliefConfirmed?.Invoke(tribe, content);
        }
    }
}
