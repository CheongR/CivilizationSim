using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 5번 "권위(Authority)" 획득 튜닝 수치. 7번 원칙에 따라 코드에 상수로 박지 않고 여기에 모은다.
    /// 성향 3축(무력/결속/전통)은 자동으로 움직이지 않아(플레이어 선택으로만 변화) 여기 없다.
    /// 값은 전부 6번 "미확정 사항"의 임시값 — 밸런스가 정해지면 이 에셋만 바꾸면 된다.
    /// </summary>
    [CreateAssetMenu(fileName = "TraitsAuthorityConfig", menuName = "CivilizationSim/Config/Traits & Authority")]
    public class TraitsAuthorityConfig : ScriptableObject
    {
        [Tooltip("Tick(=지금은 Day)마다 권위 획득량 = 이 값 x 인구 x (만족도/100). 인구·만족도가 높을수록 더 빨리 쌓인다.")]
        [SerializeField, Min(0f)] private float authorityGainPerPopulationPerDay = 0.1f;

        public float AuthorityGainPerPopulationPerDay => authorityGainPerPopulationPerDay;
    }
}
