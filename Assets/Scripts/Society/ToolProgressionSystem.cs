using System;
using CivilizationSim.Simulation;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 필수 9·23 "도구 3단계 + 청동기 해금 조건". 하루가 지날 때마다 부족마다 다음 단계로
    /// 넘어갈 수 있는지 검사한다 — 완공된 작업장 보유 + 식량 잉여(ToolProgressionConfig) 둘 다
    /// 만족해야 한다. 철기도 같은 종류의 조건(더 큰 잉여 기준)으로 취급했다 — 설계안(3.4)은
    /// 청동기 조건만 명시하고 철기는 "트랙 유지"라고만 돼 있어서, 같은 메커니즘을 재사용했다.
    /// </summary>
    public class ToolProgressionSystem : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private ToolProgressionConfig config;

        /// <summary>부족이 도구 단계를 올린 순간 알림. SimulationManager가 구독해 이벤트 로그에 남긴다.</summary>
        public event Action<Tribe, ToolTier> ToolTierAdvanced;

        private void Awake()
        {
            if (tribeManager == null)
            {
                tribeManager = FindAnyObjectByType<TribeManager>();
            }

            if (buildingManager == null)
            {
                buildingManager = FindAnyObjectByType<BuildingManager>();
            }

            if (clock == null)
            {
                clock = FindAnyObjectByType<SimulationClock>();
            }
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
            if (tribeManager == null || config == null)
            {
                return;
            }

            var tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                TryAdvance(tribes[i]);
            }
        }

        private void TryAdvance(Tribe tribe)
        {
            if (tribe.ToolTier == ToolTier.Iron || !HasCompletedWorkshop(tribe))
            {
                return;
            }

            float requiredMultiplier = tribe.ToolTier == ToolTier.Stone
                ? config.BronzeFoodSurplusMultiplier
                : config.IronFoodSurplusMultiplier;

            if (tribe.TotalFood < tribe.Population * requiredMultiplier)
            {
                return;
            }

            tribe.AdvanceToolTier();
            ToolTierAdvanced?.Invoke(tribe, tribe.ToolTier);
        }

        private bool HasCompletedWorkshop(Tribe tribe)
        {
            if (buildingManager == null)
            {
                return false;
            }

            var buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (building.TribeId == tribe.Id && building.Type == BuildingType.Workshop && building.IsComplete)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
