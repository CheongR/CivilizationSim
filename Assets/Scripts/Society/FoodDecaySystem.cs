using CivilizationSim.Simulation;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 필수 21 "식량 부패". 하루가 지날 때마다 부족마다 StoredFood(야생 식량)/StoredGrain(곡물)을
    /// 종류별 비율로 깎는다. 개별 아이템을 추적하지 않고(설계 의도) 현재 비축량에 비율만 곱한다.
    ///
    /// "창고 밖 가중"은 완공된 Warehouse가 하나도 없는 부족에게 배율을 곱하는 것으로 단순화했다 —
    /// 실제 창고 용량·초과분 계산까지는 만들지 않았다(지금 구조에 "용량" 개념 자체가 없음).
    /// "저장 기술로 감소"는 도구 3단계가 생기기 전까지 미구현.
    ///
    /// PredictWildFoodDecay/PredictGrainDecay는 실제로 깎지 않고 "오늘 이대로 가면 얼마나
    /// 깎일지"만 계산한다 — SimulationHud의 "예상 부패량" 표시가 이 메서드를 그대로 재사용해서
    /// 실제 적용 로직과 표시가 어긋나지 않게 했다.
    /// </summary>
    public class FoodDecaySystem : MonoBehaviour
    {
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private FoodDecayConfig config;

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
                Tribe tribe = tribes[i];
                int wildDecay = PredictWildFoodDecay(tribe);
                int meatDecay = PredictMeatDecay(tribe);
                int grainDecay = PredictGrainDecay(tribe);

                if (wildDecay > 0)
                {
                    tribe.AddFood(-wildDecay);
                }

                if (meatDecay > 0)
                {
                    tribe.AddMeat(-meatDecay);
                }

                if (grainDecay > 0)
                {
                    tribe.AddGrain(-grainDecay);
                }
            }
        }

        public int PredictWildFoodDecay(Tribe tribe)
        {
            if (tribe == null || config == null)
            {
                return 0;
            }

            return CalculateDecay(tribe.StoredFood, config.WildFoodDecayRatePercent, HasCompletedWarehouse(tribe));
        }

        public int PredictMeatDecay(Tribe tribe)
        {
            if (tribe == null || config == null)
            {
                return 0;
            }

            return CalculateDecay(tribe.StoredMeat, config.MeatDecayRatePercent, HasCompletedWarehouse(tribe));
        }

        /// <summary>오늘 썩을 먹을 것의 합(열매·고기·곡물) — 화면 표시용.</summary>
        public int PredictTotalDecay(Tribe tribe)
        {
            return PredictWildFoodDecay(tribe) + PredictMeatDecay(tribe) + PredictGrainDecay(tribe);
        }

        public int PredictGrainDecay(Tribe tribe)
        {
            if (tribe == null || config == null)
            {
                return 0;
            }

            return CalculateDecay(tribe.StoredGrain, config.GrainDecayRatePercent, HasCompletedWarehouse(tribe));
        }

        private int CalculateDecay(int stored, float ratePercent, bool hasWarehouse)
        {
            if (stored <= 0)
            {
                return 0;
            }

            float rate = ratePercent * (hasWarehouse ? 1f : config.NoWarehouseDecayMultiplier);
            return Mathf.Min(stored, Mathf.RoundToInt(stored * rate));
        }

        private bool HasCompletedWarehouse(Tribe tribe)
        {
            if (buildingManager == null)
            {
                return false;
            }

            var buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];

                if (building.TribeId == tribe.Id && building.Type == BuildingType.Warehouse && building.IsComplete)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
