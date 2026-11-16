using System;
using System.Collections.Generic;

namespace CivilizationSim.World
{
    /// <summary>
    /// 해마다의 강수 배율 (N3 계열, GameIntent.md 6장 "장기 변동"의 지역판). 기후 입력(RegionClimate)의 강수에 곱한다.
    /// 장기 추세는 없다 — 평균 배율이 1이 되게 보통 해를 맞춘다. 대신 몇 해에 한 번 가뭄이 1~몇 해 이어진다(사용자 결정).
    /// 같은 시드면 같은 해에 같은 값이 나온다(앞에서부터 차례로 만들어 저장). Unity를 참조하지 않는다.
    /// </summary>
    public sealed class RegionWeather
    {
        private readonly RegionCoreSettings settings;
        private readonly Random random;
        private readonly List<double> factors = new List<double>();
        private readonly List<bool> droughts = new List<bool>();
        private readonly double normalScale;
        private int droughtYearsLeft;
        private double droughtFactor;

        public RegionWeather(int seed, RegionCoreSettings settings)
        {
            this.settings = settings;
            random = new Random(seed);

            // 가뭄 해의 비율 f와 가뭄 평균 배율 d로 보통 해의 배율 s를 정한다: (1 - f)·s + f·d = 1
            double meanLength = (settings.DroughtYearsMin + settings.DroughtYearsMax) * 0.5;
            double startChance = Math.Max(0.0, Math.Min(1.0, settings.DroughtChancePerYear));
            double droughtShare = startChance * meanLength / (1.0 + startChance * meanLength);
            double droughtMean = (settings.DroughtFactorMin + settings.DroughtFactorMax) * 0.5;
            normalScale = droughtShare < 1.0 ? (1.0 - droughtShare * droughtMean) / (1.0 - droughtShare) : 1.0;
        }

        /// <summary>그해 강수에 곱할 배율.</summary>
        public double PrecipitationFactor(int year)
        {
            Fill(year);
            return factors[year];
        }

        /// <summary>그해가 가뭄인가.</summary>
        public bool IsDrought(int year)
        {
            Fill(year);
            return droughts[year];
        }

        private void Fill(int year)
        {
            if (year < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(year));
            }

            while (factors.Count <= year)
            {
                if (droughtYearsLeft <= 0 && random.NextDouble() < settings.DroughtChancePerYear)
                {
                    droughtYearsLeft = random.Next(settings.DroughtYearsMin, settings.DroughtYearsMax + 1);
                    droughtFactor = settings.DroughtFactorMin + (settings.DroughtFactorMax - settings.DroughtFactorMin) * random.NextDouble();
                }

                if (droughtYearsLeft > 0)
                {
                    droughtYearsLeft--;
                    factors.Add(droughtFactor);
                    droughts.Add(true);
                }
                else
                {
                    // 두 균등값의 평균 — 가운데가 잦은 삼각 분포
                    double noise = (random.NextDouble() + random.NextDouble() - 1.0) * settings.YearPrecipitationVariation;
                    factors.Add(Math.Max(0.0, normalScale * (1.0 + noise)));
                    droughts.Add(false);
                }
            }
        }
    }
}
