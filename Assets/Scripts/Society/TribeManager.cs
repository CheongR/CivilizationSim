using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    public class TribeManager : MonoBehaviour
    {
        private readonly List<Tribe> tribes = new List<Tribe>();

        // 권위 획득량은 Tick마다 소수점 단위로 쌓인다(예: 인구 5, 만족도 50%면 하루 0.25).
        // Tribe.Authority는 int라 매번 버려지는 소수점을 여기서 부족별로 들고 있다가
        // 1 이상이 되면 그만큼만 Tribe에 반영한다. Tribe 데이터 자체에는 이 bookkeeping을
        // 넣지 않는다 — Tribe는 "현재 값"만 가지고, 쌓는 방식은 틱을 도는 이 매니저의 책임이다.
        private readonly Dictionary<int, float> authorityAccumulators = new Dictionary<int, float>();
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
        [Tooltip("정착지가 생기거나 옮겨질 때 자동으로 잡히는 배회 구역의 반지름(타일). 플레이어가 직접 구역을 지정하면 이 값은 더 이상 쓰이지 않는다.")]
        [SerializeField, Min(1)] private int defaultWanderRadius = 10;

        [Header("Config")]
        [SerializeField] private TraitsAuthorityConfig traitsAuthorityConfig;

        public IReadOnlyList<Tribe> Tribes => tribes;

        /// <summary>필수 20 "야생 곡물 발견" 이벤트를 띄울 조건(식량 부족 최초 발생)을 만족한 순간 알림.
        /// SimulationManager가 구독해 실제 선택형 이벤트를 큐에 넣는다.</summary>
        public event Action<Tribe> FoodShortageDetected;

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

        /// <summary>
        /// 플레이어가 직접 지정했던 배회 구역을 지우고 정착지 중심 자동 구역으로 되돌린다.
        /// 아직 정착지가 없으면(드문 경우 — 정착 전에 구역을 지정했던 경우) 구역 자체를 없애서
        /// 맵 전체에서 배회하도록 둔다.
        /// </summary>
        public void ResetWanderAreaToAuto(Tribe tribe)
        {
            if (tribe == null)
            {
                return;
            }

            tribe.ClearCustomWanderArea();

            if (SimulationIds.IsAssigned(tribe.SettlementId))
            {
                tribe.SetAutoWanderArea(tribe.SettlementPosition, defaultWanderRadius);
            }
            else
            {
                tribe.WanderArea = default;
            }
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

                if (!hadShortage && tribe.TotalFood >= tribe.Population * 2)
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction + 1, 0, 100);
                }
                else
                {
                    tribe.Satisfaction = Mathf.Clamp(tribe.Satisfaction - 2, 0, 100);
                }

                // "압박이 새로운 생계 수단을 찾게 만든다"(5번) — 식량 부족을 처음 겪으면
                // "야생 곡물 발견" 선택형 이벤트를 띄울 자격이 생긴다. 실제로 큐에 넣고
                // 선택지(수락/거절) 결과를 반영하는 건 SimulationManager가 한다 — TribeManager는
                // "조건을 만족했다"는 사실만 한 번 알리고, 다시 안 알리게 플래그를 바로 세운다.
                if (!tribe.FarmingUnlocked && !tribe.FarmingDiscoveryOffered && hadShortage)
                {
                    tribe.FarmingDiscoveryOffered = true;
                    FoodShortageDetected?.Invoke(tribe);
                }

                if (tribe.Population > 8)
                {
                    tribe.Control = Mathf.Clamp(tribe.Control - 1, 0, 100);
                }

                ApplyAuthorityGain(tribe);
            }
        }

        /// <summary>5번 "권위" 획득 경로: 인구×만족도 비례 자동 축적 + 식량 잉여 보너스(필수 22).</summary>
        private void ApplyAuthorityGain(Tribe tribe)
        {
            if (traitsAuthorityConfig == null)
            {
                return;
            }

            float gain = traitsAuthorityConfig.AuthorityGainPerPopulationPerDay * tribe.Population * (tribe.Satisfaction / 100f);
            float accumulated = authorityAccumulators.TryGetValue(tribe.Id, out float existing) ? existing + gain : gain;
            int wholeGain = Mathf.FloorToInt(accumulated);

            if (wholeGain > 0)
            {
                tribe.AddAuthority(wholeGain);
                accumulated -= wholeGain;
            }

            authorityAccumulators[tribe.Id] = accumulated;

            // 잉여 판정: 창고 식량(수렵채집+농경 합산)이 인구 대비 기준을 넘으면 추가 권위.
            // 기준·보너스 둘 다 미확정 값(6번) — TraitsAuthorityConfig에서 바꾼다.
            if (tribe.TotalFood >= tribe.Population * traitsAuthorityConfig.FoodSurplusMultiplier)
            {
                tribe.AddAuthority(traitsAuthorityConfig.AuthorityBonusOnSurplusPerDay);
            }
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
