namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 코어에 들어오는 기후 입력 (GameIntent.md 6장). 지역 안에서 계산하지 않고 바깥에서 받는다 —
    /// 세계 지도가 생기면 세계 타일이 이 값을 넘겨 준다. 배열 순서는 Core.Season(봄·여름·가을·겨울)과 같다.
    /// </summary>
    public sealed class RegionClimate
    {
        public const int SeasonCount = 4;

        /// <summary>계절 강수량(mm).</summary>
        public readonly double[] PrecipitationMm = new double[SeasonCount];
        /// <summary>계절 평균 기온(섭씨, 해발 0m 기준).</summary>
        public readonly double[] TemperatureC = new double[SeasonCount];

        public RegionClimate(double[] precipitationMm, double[] temperatureC)
        {
            for (int i = 0; i < SeasonCount; i++)
            {
                PrecipitationMm[i] = precipitationMm[i];
                TemperatureC[i] = temperatureC[i];
            }
        }
    }
}
