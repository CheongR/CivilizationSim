using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>필수 20 "농경(밭)" 생산 튜닝 수치. 7번 원칙에 따라 Config SO로 분리.</summary>
    [CreateAssetMenu(fileName = "FarmingConfig", menuName = "CivilizationSim/Config/Farming")]
    public class FarmingConfig : ScriptableObject
    {
        [Tooltip("완공된 밭 1칸이 Tick(=지금은 Day)마다 생산하는 곡물량.")]
        [SerializeField, Min(0)] private int grainPerDayPerTile = 2;

        [Tooltip("밭 1칸에 한 번에 쌓일 수 있는 곡물 최대치. 수확(Farm Job)이 안 오면 이 이상 안 쌓인다.")]
        [SerializeField, Min(1)] private int maxGrainPerTile = 20;

        public int GrainPerDayPerTile => grainPerDayPerTile;
        public int MaxGrainPerTile => maxGrainPerTile;
    }
}
