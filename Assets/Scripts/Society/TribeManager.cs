using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class TribeManager : MonoBehaviour, IBehaviorScale
    {
        private readonly List<Tribe> tribes = new List<Tribe>();

        private readonly string[] defaultNames =
        {
            "Blue Forest",
            "Red River",
            "Stone Hill",
            "Green Plain",
            "Dawn Coast"
        };

        private int nextTribeId;

        [Header("배회 구역 (미확정 값 — 여기서 바꾸면 됨)")]
        [Tooltip("정착지가 생기거나 옮겨질 때 자동으로 잡히는 배회 구역의 반지름(타일).")]
        [SerializeField, Min(1)] private int defaultWanderRadius = 10;

        [Header("Config")]
        [SerializeField] private TraitsAuthorityConfig traitsAuthorityConfig;
        [Tooltip("굶주림(배고픔 증가/회복)과 평온의 꿈 효과 수치.")]
        [SerializeField] private BehaviorConfig behaviorConfig;
        [SerializeField] private HumanManager humanManager;
        [Tooltip("가호 효과 수치(2026-10-28) — 건강의 가호가 배고픔을 줄인다.")]
        [SerializeField] private CivilizationSim.Simulation.BlessingConfig blessingConfig;
        [Tooltip("굶주림 피해·체력 회복(1단계, 2026-10-30). 비어 있으면 예전처럼 하루 체력 −1.")]
        [SerializeField] private SurvivalConfig survivalConfig;

        public IReadOnlyList<Tribe> Tribes => tribes;

        /// <summary>누군가 굶어 죽음 (부족, 사람). SimulationManager가 기록한다.</summary>
        public event Action<Tribe, Human> StarvedToDeath;

        /// <summary>
        /// 정착지 없이 부족만 먼저 만든다 (5번 "확정된 설계 결정": 부족 → 유닛 소속 → 정착지 건설).
        /// 정착지는 나중에 <see cref="AttachSettlement"/>로 붙인다.
        /// </summary>
        public Tribe CreateTribe(bool isPlayerControlled = false, string name = null)
        {
            string tribeName = string.IsNullOrEmpty(name) ? GetNextTribeName() : name;
            Tribe tribe = new Tribe(nextTribeId, tribeName, SimulationIds.None, Vector2Int.zero, isPlayerControlled);
            nextTribeId++;

            InitializeRelationsForNewTribe(tribe);
            tribes.Add(tribe);
            return tribe;
        }

        /// <summary>사람을 부족에 소속시키고 인구를 1 늘린다. 이미 다른 부족 소속이면 실패.</summary>
        public bool AssignHumanToTribe(Tribe tribe, Human human)
        {
            if (tribe == null || human == null || human.HasTribe)
            {
                return false;
            }

            human.TribeId = tribe.Id;
            tribe.AddPopulation(1);
            return true;
        }

        /// <summary>이미 존재하는 부족에 정착지를 붙인다.</summary>
        public bool AttachSettlement(Tribe tribe, Settlement settlement)
        {
            if (tribe == null || settlement == null)
            {
                return false;
            }

            settlement.TribeId = tribe.Id;
            tribe.RecalculateFromSettlement(settlement);
            tribe.SetAutoWanderArea(settlement.Position, defaultWanderRadius);
            return true;
        }

        /// <summary>씬에 플레이어 부족은 하나뿐이라고 가정한다 (5번 설계: IsPlayerControlled 플래그로만 구분).</summary>
        public Tribe GetPlayerTribe()
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                if (tribes[i].IsPlayerControlled)
                {
                    return tribes[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 이 사람이 꾼 꿈의 효과 세기 — 지도자면 더 세고(4.13), 부족이 "꿈" 태그 믿음 내용("꿈은 뜻이 있다")을 믿으면 더 세다(4.2).
        /// </summary>
        public float GetDreamStrength(Human human, BehaviorConfig config)
        {
            if (config == null || human == null)
            {
                return 1f;
            }

            Tribe tribe = human.HasTribe ? GetTribe(human.TribeId) : null;
            float beliefMultiplier = tribe != null ? tribe.GetEffectMultiplier(BeliefTag.Dream) : 1f;
            return config.GetDreamStrength(IsLeader(human)) * beliefMultiplier;
        }

        /// <summary>부족이 이 종의 짐승에 맞는 믿음 내용을 가지면 그 짐승을 더 따르고 더 잘 알아본다.</summary>
        public float GetAnimalRegard(Human human, AnimalSpecies species)
        {
            Tribe tribe = human != null && human.HasTribe ? GetTribe(human.TribeId) : null;
            return tribe != null && species != null ? tribe.GetEffectMultiplier(species.BeliefTags) : 1f;
        }

        /// <summary>믿음을 나눈 사람은 짐승의 신호를 더 잘 본다.</summary>
        public float GetSignAttention(Human human, BehaviorConfig config)
        {
            return human != null && config != null && human.IsBeliever ? config.SignBelieverMultiplier : 1f;
        }

        private void OnEnable()
        {
            FindAnyObjectByType<JobAssignmentSystem>()?.SetBehaviorScale(this);
        }

        private void OnDisable()
        {
            JobAssignmentSystem jobs = FindAnyObjectByType<JobAssignmentSystem>();

            if (jobs != null)
            {
                jobs.SetBehaviorScale(null);
            }
        }

        /// <summary>이 사람이 자기 부족의 지도자인가(Tribe.LeaderId). 선정은 LeadershipSystem이 한다.</summary>
        public bool IsLeader(Human human)
        {
            if (human == null || !human.HasTribe)
            {
                return false;
            }

            Tribe tribe = GetTribe(human.TribeId);
            return tribe != null && tribe.LeaderId == human.Id;
        }

        public Tribe GetTribe(int tribeId)
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                if (tribes[i].Id == tribeId)
                {
                    return tribes[i];
                }
            }

            return null;
        }

        public void TickTribeNeeds()
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (tribe.Population <= 0)
                {
                    continue;
                }

                // 생계 구분(필수 20): 수렵채집(StoredFood)과 농경(StoredGrain) 둘 다 같은 식량
                // 수요를 채운다 — "둘 다 끝까지 유효한 길"(5번)이어야 하므로 소비도 합산해서 뺀다.
                // 수렵채집 비축분을 먼저 쓰고, 모자라면 곡물로 채운다(순서에 큰 의미는 없음).
                int foodNeed = tribe.Population;
                int fromWild = Mathf.Min(tribe.StoredFood, foodNeed);
                tribe.StoredFood -= fromWild;
                int fromGrain = Mathf.Min(tribe.StoredGrain, foodNeed - fromWild);
                tribe.StoredGrain -= fromGrain;

                bool hadShortage = (fromWild + fromGrain) < foodNeed;
                ApplyHunger(tribe, fromWild + fromGrain);

                if (!hadShortage && tribe.TotalFood >= tribe.Population * 2)
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction + 1, 0, 100);
                }
                else
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction - 2, 0, 100);
                }

                // "야생 곡물 발견"은 2026-10-28부터 DeliberationSystem이 숙고 주제로 띄운다(첫 시련 이후).

                if (tribe.Population > 8)
                {
                    tribe.Control = Mathf.Clamp(tribe.Control - 1, 0, 100);
                }

                ApplyAuthorityGain(tribe);
            }
        }

        /// <summary>
        /// v2 M0 초반 위기 "굶주림"(M0 확정 사항 5번): 오늘 식량 fedCount명분만 먹고, 나머지는 배고픔이 오른다.
        /// 배고픔이 100이면 Human.TickNeeds가 체력을 깎는다. 평온의 꿈을 꾼 사람은 배고픔이 덜 오른다.
        /// 누가 먼저 먹는지는 목록 순서(단순화) — 씨족·지도자가 생기면 분배 규칙을 다시 본다.
        /// </summary>
        private void ApplyHunger(Tribe tribe, int fedCount)
        {
            if (behaviorConfig == null)
            {
                return;
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            if (humanManager == null)
            {
                return;
            }

            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || human.TribeId != tribe.Id)
                {
                    continue;
                }

                if (fedCount > 0)
                {
                    fedCount--;
                    human.Hunger = Mathf.Max(0, human.Hunger - behaviorConfig.FedHungerRecovery);

                    if (survivalConfig != null && human.Hunger <= survivalConfig.RecoverBelowHunger)
                    {
                        human.Health = Mathf.Min(100, human.Health + survivalConfig.HealthRecoveryPerDay);
                    }

                    continue;
                }

                float multiplier = human.ActiveDream == DreamEmotion.Calm ? behaviorConfig.GetCalmHungerMultiplier(GetDreamStrength(human, behaviorConfig)) : 1f;

                if (blessingConfig != null)
                {
                    multiplier *= blessingConfig.GetHungerMultiplier(human); // 건강의 가호
                }
                human.TickNeeds(Mathf.RoundToInt(behaviorConfig.StarvingHungerIncrease * multiplier),
                    survivalConfig != null ? survivalConfig.StarvingHealthLossPerDay : 1);

                if (!human.IsAlive)
                {
                    StarvedToDeath?.Invoke(tribe, human);
                }
            }
        }

        /// <summary>
        /// 5번 "권위" 획득 경로: 인구×만족도 비례 자동 축적 + 식량 잉여 보너스(필수 22). 2026-10-28부터 권위는 **지도자 개인의 수치**라
        /// 지도자에게 쌓인다(6.2 "저장된 식량을 관리하는 자가 힘을 얻는다"). 지도자가 없으면 아무도 얻지 않는다.
        /// </summary>
        private void ApplyAuthorityGain(Tribe tribe)
        {
            Human leader = GetLeader(tribe);

            if (traitsAuthorityConfig == null || leader == null)
            {
                return;
            }

            leader.ChangeAuthority(traitsAuthorityConfig.AuthorityGainPerPopulationPerDay * tribe.Population * (tribe.Satisfaction / 100f));

            // 잉여 판정: 창고 식량(수렵채집+농경 합산)이 인구 대비 기준을 넘으면 추가 권위.
            // 기준·보너스 둘 다 미확정 값(6번) — TraitsAuthorityConfig에서 바꾼다.
            if (tribe.TotalFood >= tribe.Population * traitsAuthorityConfig.FoodSurplusMultiplier)
            {
                leader.ChangeAuthority(traitsAuthorityConfig.AuthorityBonusOnSurplusPerDay);
            }
        }

        /// <summary>부족의 지도자(살아 있을 때만). 없으면 null.</summary>
        public Human GetLeader(Tribe tribe)
        {
            if (tribe == null || !tribe.HasLeader)
            {
                return null;
            }

            if (humanManager == null)
            {
                humanManager = FindAnyObjectByType<HumanManager>();
            }

            Human leader = humanManager != null ? humanManager.GetHuman(tribe.LeaderId) : null;
            return leader != null && leader.IsAlive ? leader : null;
        }

        private void InitializeRelationsForNewTribe(Tribe newTribe)
        {
            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe existingTribe = tribes[i];
                existingTribe.SetRelationTo(newTribe.Id, 0);
                newTribe.SetRelationTo(existingTribe.Id, 0);
            }
        }

        private string GetNextTribeName()
        {
            if (nextTribeId < defaultNames.Length)
            {
                return defaultNames[nextTribeId];
            }

            return $"Tribe {nextTribeId + 1}";
        }
    }
}
