using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>낮밤과 계절 수치 (3계층 개발 세부내역 N3). 하루 길이는 SimulationClock.realSecondsPerDay. ⚠ 전부 임시값.</summary>
    [CreateAssetMenu(fileName = "TimeConfig", menuName = "CivilizationSim/Config/Time")]
    public class TimeConfig : ScriptableObject
    {
        [Header("계절")]
        [Tooltip("계절 하나의 길이(일). 10일 = 하루 30초 기준 5분, 한 해 40일 = 20분.")]
        [SerializeField, Min(1)] private int daysPerSeason = 10;
        [SerializeField] private Season startSeason = Season.Spring;

        [Header("낮밤")]
        [Tooltip("하루 가운데 이 지점(0~1)부터 어두워지기 시작한다. 하루는 밝을 때 시작한다.")]
        [SerializeField, Range(0.2f, 0.9f)] private float nightStart = 0.7f;
        [Tooltip("어두워지거나 밝아지는 데 걸리는 몫(0~1, 하루 기준). nightStart + 이 값이 1 - 이 값을 넘지 않게 둔다.")]
        [SerializeField, Range(0.01f, 0.3f)] private float nightFade = 0.1f;
        [Tooltip("한밤에 맵 위에 덮는 색. 알파가 어두운 정도다. 프로젝트가 Linear 색 공간이라 값보다 진해 보인다.")]
        [SerializeField] private Color nightTint = new Color(0.05f, 0.08f, 0.2f, 0.5f);

        public int DaysPerSeason => daysPerSeason;
        public Season StartSeason => startSeason;
        public Color NightTint => nightTint;
        /// <summary>하루 가운데 밤이 시작되는 지점(0~1).</summary>
        public float NightStart => nightStart;

        /// <summary>하루 진행도(0~1)에서 얼마나 밤인가(0~1).</summary>
        public float GetNightAmount(float dayProgress)
        {
            float dusk = Mathf.InverseLerp(nightStart, nightStart + nightFade, dayProgress);
            float dawn = 1f - Mathf.InverseLerp(1f - nightFade, 1f, dayProgress);
            return Mathf.Min(dusk, dawn);
        }
    }
}
