using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>지역 코어 수치의 에셋. 코어 자체는 Unity를 모르므로 Settings만 넘긴다. ⚠ 임시값.</summary>
    [CreateAssetMenu(fileName = "RegionCoreConfig", menuName = "CivilizationSim/Config/Region Core")]
    public class RegionCoreConfig : ScriptableObject
    {
        [SerializeField] private RegionCoreSettings settings = new RegionCoreSettings();

        public RegionCoreSettings Settings => settings;
    }
}
