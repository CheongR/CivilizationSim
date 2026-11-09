using System;
using System.Text;

namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 코어의 완료 기준을 숫자로 검사한다 (GameIntent.md 7장 1단계). 화면 없이 돈다.
    /// 여기의 기후 값은 세계 지도가 생기기 전까지 쓰는 시험 입력이다. ⚠ 임시값.
    /// </summary>
    public static class RegionCoreValidator
    {
        /// <summary>우기(여름)와 건기(겨울)가 뚜렷한 기후. 연 강수 1230mm.</summary>
        public static RegionClimate WetDryClimate()
        {
            return new RegionClimate(new[] { 120.0, 900.0, 180.0, 30.0 }, new[] { 20.0, 26.0, 22.0, 14.0 });
        }

        /// <summary>건조 기후. 연 강수 300mm.</summary>
        public static RegionClimate AridClimate()
        {
            return new RegionClimate(new[] { 60.0, 180.0, 40.0, 20.0 }, new[] { 16.0, 30.0, 18.0, 6.0 });
        }

        /// <summary>기준 1: 강이 끊기지 않고 맵 밖까지 이어지는가, 물길에 고리가 없는가.</summary>
        public static string CheckRivers(RegionCoreSettings settings, int width, int height, int[] seeds)
        {
            StringBuilder report = new StringBuilder();
            int failures = 0;

            foreach (int seed in seeds)
            {
                RegionTerrain terrain = new RegionTerrain(width, height, RegionTerrain.GenerateElevation(width, height, seed, settings), settings);
                int rivers = 0;
                int broken = 0;
                int stuck = 0;
                int mouths = 0;
                int filled = 0;

                for (int i = 0; i < terrain.TileCount; i++)
                {
                    if (terrain.Filled[i] > terrain.Elevation[i] + 0.01)
                    {
                        filled++;
                    }

                    int tile = i;
                    int steps = 0;

                    while (terrain.Downstream[tile] >= 0 && steps <= terrain.TileCount)
                    {
                        if (terrain.IsRiver[i] && !terrain.IsRiver[terrain.Downstream[tile]])
                        {
                            broken++;
                            break;
                        }

                        tile = terrain.Downstream[tile];
                        steps++;
                    }

                    if (steps > terrain.TileCount || !terrain.IsEdge(tile))
                    {
                        stuck++;
                    }

                    if (terrain.IsRiver[i])
                    {
                        rivers++;

                        if (terrain.Downstream[i] < 0)
                        {
                            mouths++;
                        }
                    }
                }

                if (rivers == 0 || broken > 0 || stuck > 0 || mouths == 0)
                {
                    failures++;
                }

                report.AppendLine($"시드 {seed}: 강 {rivers}칸, 강 하구 {mouths}곳, 끊김 {broken}, 맵 밖에 못 닿음 {stuck}, 메운 칸 {100.0 * filled / terrain.TileCount:F1}%, 기준 면적 {terrain.RiverThreshold}");
            }

            report.AppendLine($"기준 1 결과: 시드 {seeds.Length}개 중 실패 {failures}");
            return report.ToString();
        }

        /// <summary>기준 2: 들어온 물 = 나간 물 + 저장량 변화. 기준 3: 오래 돌려도 마르거나 늪이 되지 않는가.</summary>
        public static string CheckLongRun(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int years)
        {
            RegionTerrain terrain = new RegionTerrain(width, height, RegionTerrain.GenerateElevation(width, height, seed, settings), settings);
            RegionHydrology hydrology = new RegionHydrology(terrain, settings);
            StringBuilder report = new StringBuilder();
            double earlySoil = 0.0;
            double lateSoil = 0.0;
            double earlyWet = 0.0;
            double lateWet = 0.0;
            double minSoil = double.MaxValue;
            double maxSoil = double.MinValue;
            double maxWet = 0.0;
            double worstError = 0.0;
            int window = Math.Min(50, years / 4);

            for (int year = 0; year < years; year++)
            {
                double yearSoil = 0.0;
                double yearWet = 0.0;

                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    hydrology.StepSeason(season, climate);
                    Measure(terrain, hydrology, out double soil, out double wet);
                    yearSoil += soil / RegionClimate.SeasonCount;
                    yearWet += wet / RegionClimate.SeasonCount;
                }

                worstError = Math.Max(worstError, Math.Abs(hydrology.BalanceError()) / Math.Max(1.0, hydrology.TotalPrecipitation));
                minSoil = Math.Min(minSoil, yearSoil);
                maxSoil = Math.Max(maxSoil, yearSoil);
                maxWet = Math.Max(maxWet, yearWet);

                if (year >= 10 && year < 10 + window)
                {
                    earlySoil += yearSoil / window;
                    earlyWet += yearWet / window;
                }

                if (year >= years - window)
                {
                    lateSoil += yearSoil / window;
                    lateWet += yearWet / window;
                }
            }

            report.AppendLine($"기준 2: 강수 {hydrology.TotalPrecipitation:F0}, 증발 {hydrology.TotalEvaporation:F0}, 유출 {hydrology.TotalOutflow:F0}, 저장 {hydrology.TotalStorage():F0}, 오차 {hydrology.BalanceError():F3} (최대 상대 오차 {worstError:E2})");
            report.AppendLine($"기준 3: {years}년, 연평균 토양 수분비 {minSoil:F3}~{maxSoil:F3}, 초기 {earlySoil:F3} → 말기 {lateSoil:F3}, 습지 비율 초기 {earlyWet:P1} → 말기 {lateWet:P1}, 최대 {maxWet:P1}");
            report.AppendLine($"증발 비율 {hydrology.TotalEvaporation / hydrology.TotalPrecipitation:P1}, 유출 비율 {hydrology.TotalOutflow / hydrology.TotalPrecipitation:P1}");
            return report.ToString();
        }

        /// <summary>기준 4·5의 수치: 우기와 건기, 습윤 기후와 건조 기후를 같은 지형에서 비교한다.</summary>
        public static string CompareClimates(RegionCoreSettings settings, int width, int height, int seed, int spinUpYears)
        {
            StringBuilder report = new StringBuilder();
            report.Append(DescribeClimate("습윤(우기·건기)", settings, width, height, seed, WetDryClimate(), spinUpYears));
            report.Append(DescribeClimate("건조", settings, width, height, seed, AridClimate(), spinUpYears));
            return report.ToString();
        }

        private static string DescribeClimate(string label, RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int spinUpYears)
        {
            RegionTerrain terrain = new RegionTerrain(width, height, RegionTerrain.GenerateElevation(width, height, seed, settings), settings);
            RegionHydrology hydrology = new RegionHydrology(terrain, settings);

            for (int year = 0; year < spinUpYears; year++)
            {
                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    hydrology.StepSeason(season, climate);
                }
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine($"[{label}] {spinUpYears}년 뒤");
            string[] seasons = { "봄", "여름", "가을", "겨울" };

            for (int season = 0; season < RegionClimate.SeasonCount; season++)
            {
                hydrology.StepSeason(season, climate);
                Measure(terrain, hydrology, out double soil, out double wet);
                int flooded = 0;
                double maxFlow = 0.0;

                for (int i = 0; i < terrain.TileCount; i++)
                {
                    if (hydrology.FloodDepth[i] > 0.0)
                    {
                        flooded++;
                    }

                    if (terrain.IsRiver[i])
                    {
                        maxFlow = Math.Max(maxFlow, hydrology.Discharge[i]);
                    }
                }

                report.AppendLine($"  {seasons[season]}: 토양 수분비 {soil:F3}, 습지 {wet:P1}, 잠긴 땅 {100.0 * flooded / terrain.TileCount:F1}%, 최대 강 유량 {maxFlow:F0}");
            }

            RegionLand.CountClasses(terrain, hydrology, settings, out int floodplain, out int wetland, out int lake, out int hill, out int river, out int other);
            double total = terrain.TileCount;
            report.AppendLine($"  땅 분류: 범람원 {floodplain / total:P1}, 습지 {wetland / total:P1}, 호수 {lake / total:P1}, 언덕 {hill / total:P1}, 강 {river / total:P1}, 그 밖 {other / total:P1}");
            return report.ToString();
        }

        private static void Measure(RegionTerrain terrain, RegionHydrology hydrology, out double soil, out double wet)
        {
            double soilSum = 0.0;
            int wetCount = 0;

            for (int i = 0; i < terrain.TileCount; i++)
            {
                soilSum += hydrology.Soil[i] / hydrology.SoilCapacity[i];

                if (hydrology.IsWetland(i))
                {
                    wetCount++;
                }
            }

            soil = soilSum / terrain.TileCount;
            wet = (double)wetCount / terrain.TileCount;
        }
    }
}
