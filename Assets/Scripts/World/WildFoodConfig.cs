using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>필수 20 "야생 식량 고갈·재생"과 N4 계절별 재생 튜닝 수치. 7번 원칙에 따라 Config SO로 분리. ⚠ 임시값</summary>
    [CreateAssetMenu(fileName = "WildFoodConfig", menuName = "CivilizationSim/Config/Wild Food")]
    public class WildFoodConfig : ScriptableObject
    {
        [Header("하루에 타일 하나가 회복하는 열매 — MaxFoodAmount를 넘지 않는다")]
        [SerializeField, Min(0)] private int springRegen = 1;
        [SerializeField, Min(0)] private int summerRegen = 2;
        [SerializeField, Min(0)] private int autumnRegen = 2;
        [Tooltip("0이면 겨울 동안 열매가 다시 자라지 않는다.")]
        [SerializeField, Min(0)] private int winterRegen = 0;

        public int GetRegenPerDay(Season season)
        {
            switch (season)
            {
                case Season.Spring: return springRegen;
                case Season.Summer: return summerRegen;
                case Season.Autumn: return autumnRegen;
                default: return winterRegen;
            }
        }
    }
}
