using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>지역 코어 수치의 에셋. 코어 자체는 Unity를 모르므로 Settings만 넘긴다. ⚠ 임시값.</summary>
    [CreateAssetMenu(fileName = "RegionCoreConfig", menuName = "CivilizationSim/Config/Region Core")]
    public class RegionCoreConfig : ScriptableObject
    {
        [SerializeField] private RegionCoreSettings settings = new RegionCoreSettings();

        [Header("기후 입력 — 세계 지도가 생기기 전의 임시값 (봄·여름·가을·겨울)")]
        [Tooltip("계절 강수량(mm). 세계 지도가 생기면 세계 타일이 이 값을 넘겨 준다. 기본값은 검증에 쓴 우기·건기 기후(연 1230mm).")]
        [SerializeField] private float[] precipitationMm = { 120f, 900f, 180f, 30f };
        [Tooltip("계절 평균 기온(섭씨, 해발 0m 기준).")]
        [SerializeField] private float[] temperatureC = { 20f, 26f, 22f, 14f };

        [Header("게임 맵 연결 (재설계 계획 R1) ⚠ 임시값")]
        [Tooltip("고도가 높은 쪽부터 이 비율의 땅을 산(지나갈 수 없음)으로 그린다. 0이면 산이 없다.")]
        [SerializeField, Range(0f, 0.3f)] private float mountainTopFraction = 0.04f;
        [Tooltip("강 칸 가운데 위쪽 유역이 '강 기준 면적 × 이 값'보다 작은 칸은 걸어서 건널 수 있다(얕은 물줄기). 그보다 큰 강은 건너지 못한다. 1이면 모든 강이 막힌다.")]
        [SerializeField, Min(1f)] private float fordAccumulationFactor = 6f;

        public RegionCoreSettings Settings => settings;
        public float MountainTopFraction => mountainTopFraction;
        public float FordAccumulationFactor => fordAccumulationFactor;

        public RegionClimate CreateClimate()
        {
            double[] precipitation = new double[RegionClimate.SeasonCount];
            double[] temperature = new double[RegionClimate.SeasonCount];

            for (int i = 0; i < RegionClimate.SeasonCount; i++)
            {
                precipitation[i] = precipitationMm != null && i < precipitationMm.Length ? precipitationMm[i] : 0.0;
                temperature[i] = temperatureC != null && i < temperatureC.Length ? temperatureC[i] : 15.0;
            }

            return new RegionClimate(precipitation, temperature);
        }
    }
}
