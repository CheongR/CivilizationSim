using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>필수 20 "야생 식량 고갈·재생" 튜닝 수치. 7번 원칙에 따라 Config SO로 분리.</summary>
    [CreateAssetMenu(fileName = "WildFoodConfig", menuName = "CivilizationSim/Config/Wild Food")]
    public class WildFoodConfig : ScriptableObject
    {
        [Tooltip("Tick(=지금은 Day)마다 타일 하나가 회복하는 야생 식량량. MaxFoodAmount를 넘지 않는다.")]
        [SerializeField, Min(0)] private int regenPerDay = 1;

        public int RegenPerDay => regenPerDay;
    }
}
