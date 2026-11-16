using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 부족 분열 (필수 28, GameConcept.md 7.8). 예고 없는 이탈은 없다 — 씨족의 분열 압력이 기준을 넘으면 **사건 + 숙고**.
    /// 분열 압력 = 씨족 불만 + (1 − 묶는 힘) x 가중치 — "인구 대비 공통된 믿음 부족"이 분열을 부른다(6.3 묶는 힘).
    ///
    /// - 막는다: 지도자가 권위를 쓴다. 권위가 모자라면 막지 못하고 씨족이 떠난다. 막으면 불만이 풀리고 "흩어지면 굶는다".
    /// - 보내 준다: 그 씨족이 수치 부족이 되어 떠난다(사람들은 개별 유닛에서 빠짐, <c>Human.Departed</c>). 그 씨족이 가진 믿음(씨족 범위)과
    ///   부족의 가장 강한 믿음 둘을 가지고 간다. 남은 부족은 결속 ↑, "떠날 자는 보내 준다" — 잠금 방지 탈출구 2(남은 구성이 바뀜).
    /// 지도자의 씨족은 떠나지 않는다(단순화).
    /// </summary>
    public class SplitSystem : MonoBehaviour
    {
        [SerializeField] private ClanConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private ClanSystem clanSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private readonly Dictionary<int, int> lastSplitDay = new Dictionary<int, int>();

        /// <summary>씨족이 떠남 (남은 부족, 떠난 씨족, 새 부족).</summary>
        public event Action<Tribe, Clan, Tribe> ClanLeft;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            clanSystem = clanSystem != null ? clanSystem : FindAnyObjectByType<ClanSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;
        }

        /// <summary>씨족의 분열 압력(0~). 기준(SplitThreshold)을 넘으면 떠나려 한다.</summary>
        public float GetPressure(Tribe tribe, Clan clan)
        {
            float binding = beliefSystem != null ? beliefSystem.GetBindingForce(tribe) : 1f;
            return clan.Discontent + (1f - binding) * config.BindingPressureWeight;
        }

        private void HandleDayAdvanced(int day)
        {
            if (config == null || tribeManager == null || clanSystem == null || deliberationSystem == null)
            {
                return;
            }

            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.IsNumeric || tribe.Clans.Count < 2 || deliberationSystem.HasTopic(tribe, "split")
                    || (lastSplitDay.TryGetValue(tribe.Id, out int last) && day - last < config.SplitCooldownDays))
                {
                    continue;
                }

                Clan restless = FindRestless(tribe);

                if (restless != null)
                {
                    lastSplitDay[tribe.Id] = day;
                    deliberationSystem.TryStart(tribe, CreateDeliberation(tribe, restless));
                }
            }
        }

        private Clan FindRestless(Tribe tribe)
        {
            Human leader = tribeManager.GetLeader(tribe);
            Clan worst = null;
            float worstPressure = config.SplitThreshold;

            for (int i = 0; i < tribe.Clans.Count; i++)
            {
                Clan clan = tribe.Clans[i];

                if ((leader != null && leader.ClanId == clan.Id) || clanSystem.GetMembers(clan).Count < 2)
                {
                    continue;
                }

                float pressure = GetPressure(tribe, clan);

                if (pressure >= worstPressure)
                {
                    worstPressure = pressure;
                    worst = clan;
                }
            }

            return worst;
        }

        private Deliberation CreateDeliberation(Tribe tribe, Clan clan)
        {
            Deliberation deliberation = new Deliberation
            {
                Topic = "split",
                Title = $"{clan.Name}이 떠나려 한다",
                Description = $"{clan.Name} 사람들이 따로 살겠다고 한다(불만 {clan.Discontent:0}). 막을 것인가, 보내 줄 것인가.",
            };

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "block",
                Label = "붙잡는다",
                Leans = DeliberationLean.Cautious | DeliberationLean.Tradition,
                BaseScore = 1f,
                BeliefTags = BeliefTag.Community | BeliefTag.Lineage,
                CohesionWeight = 1.5f,
                OnChosen = t => Block(t, clan),
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "release",
                Label = "보내 준다",
                Leans = DeliberationLean.Peaceful | DeliberationLean.Change,
                BaseScore = 0.9f,
                BeliefTags = BeliefTag.Sharing,
                OnChosen = t => Release(t, clan, "보내 주었다"),
            });

            return deliberation;
        }

        private void Block(Tribe tribe, Clan clan)
        {
            Human leader = tribeManager.GetLeader(tribe);

            if (leader == null || leader.Authority < config.BlockAuthorityCost)
            {
                Release(tribe, clan, $"붙잡으려 했지만 {(leader != null ? KoreanText.EunNeun(leader.Name) : "누구도")} 그럴 힘이 없었다");
                return;
            }

            leader.ChangeAuthority(-config.BlockAuthorityCost);
            clan.Discontent = Mathf.Max(0f, clan.Discontent - config.BlockDiscontentRelief);
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.TribeSplit,
                $"{KoreanText.IGa(leader.Name)} {clan.Name}을 붙잡았다. (권위 −{config.BlockAuthorityCost:0})", tribeId: tribe.Id, decision: "block"));
            beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.SplitPrevented, $"{clan.Name}이 떠나려 했지만 함께 남았다", leader);
        }

        private void Release(Tribe tribe, Clan clan, string how)
        {
            List<Human> members = clanSystem.GetMembers(clan);
            var taken = new List<BeliefContent>();

            // 그 씨족의 믿음(씨족 범위)은 함께 떠난다
            for (int i = tribe.BeliefContents.Count - 1; i >= 0; i--)
            {
                BeliefContent content = tribe.BeliefContents[i];

                if (content.Scope == BeliefScope.Clan && content.ClanId == clan.Id)
                {
                    tribe.BeliefContents.RemoveAt(i);
                    content.Scope = BeliefScope.Tribe;
                    content.ClanId = SimulationIds.None;
                    taken.Add(content);
                }
            }

            // 부족 전체가 믿던 가장 강한 둘도 가지고 간다(사본)
            var shared = new List<BeliefContent>(tribe.BeliefContents);
            shared.Sort((a, b) => b.Strength.CompareTo(a.Strength));

            for (int i = 0; i < shared.Count && i < 2; i++)
            {
                taken.Add(new BeliefContent(shared[i].Definition, Day, $"{tribe.Name}에서 가져온 믿음", shared[i].Id) { Strength = shared[i].Strength * 0.8f });
            }

            for (int i = 0; i < members.Count; i++)
            {
                members[i].ClearJob();
                members[i].Departed = true;
            }

            tribe.Clans.Remove(clan);
            tribe.Population -= members.Count;
            tribe.ChangeCohesion(5);
            Tribe splinter = rivalTribeSystem != null ? rivalTribeSystem.CreateSplinterTribe(tribe, $"떠난 {clan.Name.Replace(" 씨족", "")}", members.Count, taken) : null;

            if (splinter != null)
            {
                tribe.SetRelationTo(splinter.Id, config.SplinterRelation);
                splinter.SetRelationTo(tribe.Id, config.SplinterRelation);
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.TribeSplit,
                $"{clan.Name} {members.Count}명이 떠났다 — {how}. 그들은 따로 불을 피웠다.", tribeId: tribe.Id, decision: "release",
                changes: new[] { new SimulationEventChange("Population", -members.Count) }));
            beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.SplitAllowed, $"{clan.Name}을 보내 주었다");
            ClanLeft?.Invoke(tribe, clan, splinter);
        }
    }
}
