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

        /// <summary>
        /// 날씨: 장기 추세가 없는가(앞 절반과 뒤 절반의 평균 강수 배율), 가뭄이 얼마나 자주 오는가.
        /// 물 수지: 해마다 강수가 달라져도 기준 2·3이 지켜지는가.
        /// </summary>
        public static string CheckWeather(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int years)
        {
            RegionSimulation simulation = new RegionSimulation(width, height, seed, settings, climate);
            RegionHydrology hydrology = simulation.Hydrology;
            double firstHalf = 0.0;
            double secondHalf = 0.0;
            int droughtYears = 0;
            int droughts = 0;
            double earlySoil = 0.0;
            double lateSoil = 0.0;
            int window = Math.Min(50, years / 4);

            for (int year = 0; year < years; year++)
            {
                double factor = simulation.Weather.PrecipitationFactor(year);

                if (year < years / 2)
                {
                    firstHalf += factor / (years / 2);
                }
                else
                {
                    secondHalf += factor / (years - years / 2);
                }

                if (simulation.Weather.IsDrought(year))
                {
                    droughtYears++;

                    if (year == 0 || !simulation.Weather.IsDrought(year - 1))
                    {
                        droughts++;
                    }
                }

                simulation.StepYear();
                Measure(simulation.Terrain, hydrology, out double soil, out double _);

                if (year >= 10 && year < 10 + window)
                {
                    earlySoil += soil / window;
                }

                if (year >= years - window)
                {
                    lateSoil += soil / window;
                }
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine($"날씨 {years}년: 평균 강수 배율 앞 절반 {firstHalf:F3}, 뒤 절반 {secondHalf:F3}, 가뭄 {droughts}번(가뭄 해 {droughtYears}, {100.0 * droughtYears / years:F0}%)");
            report.AppendLine($"물 수지: 상대 오차 {hydrology.BalanceError() / Math.Max(1.0, hydrology.TotalPrecipitation):E2}, 겨울 토양 수분비 초기 {earlySoil:F3} → 말기 {lateSoil:F3}");
            return report.ToString();
        }

        /// <summary>
        /// 식생: 사전 실행 뒤 원래 식생과 지금 식생의 비율, 가뭄 흔적, 그 뒤 가뭄마다 마른 칸.
        /// 가뭄을 끄면 원래 식생이 한 칸도 바뀌지 않는지(자연 천이 고정)도 본다.
        /// </summary>
        public static string CheckVegetation(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, string label, int followYears)
        {
            RegionSimulation simulation = new RegionSimulation(width, height, seed, settings, climate);
            simulation.Prerun();
            RegionVegetation vegetation = simulation.Vegetation;
            StringBuilder report = new StringBuilder();
            report.AppendLine($"[{label}] 시드 {seed}, 사전 실행 {simulation.Year}년 뒤");
            report.AppendLine("  원래 식생: " + DescribeVegetation(simulation, true));
            report.AppendLine("  지금 식생: " + DescribeVegetation(simulation, false));
            int woody = 0;

            for (int i = 0; i < simulation.Terrain.TileCount; i++)
            {
                if (vegetation.Potential[i] == RegionVegetationType.Forest || vegetation.Potential[i] == RegionVegetationType.Shrub)
                {
                    woody++;
                }
            }

            StringBuilder events = new StringBuilder();

            for (int k = 0; k < followYears; k++)
            {
                int year = simulation.Year;
                simulation.StepYear();

                if (vegetation.DiebackLastYear > 0)
                {
                    events.Append($"{year}년 {100.0 * vegetation.DiebackLastYear / Math.Max(1, woody):F1}%, ");
                }
            }

            report.AppendLine($"  그 뒤 {followYears}년 동안 가뭄으로 마른 칸(나무가 있는 땅 대비): {(events.Length > 0 ? events.ToString() : "없음")}");

            // 가뭄을 끄고 같은 땅을 돌리면 한 칸도 바뀌지 않아야 한다
            RegionCoreSettings calm = settings.Clone();
            calm.DroughtChancePerYear = 0.0;
            RegionSimulation still = new RegionSimulation(width, height, seed, calm, climate);
            still.Prerun();
            int changed = 0;

            for (int i = 0; i < still.Terrain.TileCount; i++)
            {
                if (still.Vegetation.IsRecovering(i))
                {
                    changed++;
                }
            }

            report.AppendLine($"  가뭄 없이 사전 실행: 원래 식생에서 벗어난 칸 {changed}");
            return report.ToString();
        }

        /// <summary>
        /// 터 예측 (GameIntent.md 7장 2단계 검증 "터를 찍고 수십 년 돌려 식량 변화를 예측할 수 있는가").
        /// 강가 숲 가장자리에 터를 잡고 반지름 안의 식물성 식량·풀·나무를 해마다 적는다. 같은 땅을 두 번 돌려,
        /// 한쪽은 burnYear에 터 안 숲·덤불의 절반에 사람이 불을 놓은 것으로 친다.
        /// </summary>
        public static string ForecastSite(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int radius, int years, int burnYear)
        {
            RegionSimulation untouched = new RegionSimulation(width, height, seed, settings, climate);
            RegionSimulation burned = new RegionSimulation(width, height, seed, settings, climate);
            untouched.Prerun();
            burned.Prerun();
            int site = FindSite(untouched, radius);
            int sx = site % width;
            int sy = site / width;
            StringBuilder report = new StringBuilder();
            report.AppendLine($"터 ({sx}, {sy}) 반지름 {radius}, 시작 해 {untouched.Year}. 왼쪽 = 그대로, 오른쪽 = {burnYear}년째에 숲·덤불 절반을 태움");
            report.AppendLine("  해 | 강수 | 식물성 식량 | 풀 | 나무 || 식물성 식량 | 풀 | 나무");

            for (int k = 0; k < years; k++)
            {
                if (k == burnYear)
                {
                    int count = 0;

                    foreach (int tile in TilesAround(burned.Terrain, sx, sy, radius))
                    {
                        RegionVegetationType type = burned.Vegetation.Current(tile);

                        if ((type == RegionVegetationType.Forest || type == RegionVegetationType.Shrub) && count++ % 2 == 0)
                        {
                            burned.Vegetation.Burn(tile, burned.Year);
                        }
                    }
                }

                int year = untouched.Year;
                double factor = untouched.Weather.PrecipitationFactor(year);
                bool drought = untouched.Weather.IsDrought(year);
                untouched.StepYear();
                burned.StepYear();
                SiteYield(untouched, sx, sy, radius, out double plantA, out double forageA, out double woodA);
                SiteYield(burned, sx, sy, radius, out double plantB, out double forageB, out double woodB);
                report.AppendLine($"  {k,2} | {factor:F2}{(drought ? " 가뭄" : "     ")} | {plantA,6:F0} | {forageA,6:F0} | {woodA,6:F0} || {plantB,6:F0} | {forageB,6:F0} | {woodB,6:F0}");
            }

            return report.ToString();
        }

        private static string DescribeVegetation(RegionSimulation simulation, bool potential)
        {
            int[] counts = new int[Enum.GetValues(typeof(RegionVegetationType)).Length];
            int total = simulation.Terrain.TileCount;

            for (int i = 0; i < total; i++)
            {
                counts[(int)(potential ? simulation.Vegetation.Potential[i] : simulation.Vegetation.Current(i))]++;
            }

            StringBuilder text = new StringBuilder();
            string[] names = { "물", "맨땅", "성긴 풀", "풀", "덤불", "숲", "습지" };

            for (int t = 0; t < counts.Length; t++)
            {
                if (counts[t] > 0)
                {
                    text.Append($"{names[t]} {100.0 * counts[t] / total:F1}%, ");
                }
            }

            return text.ToString().TrimEnd(',', ' ');
        }

        /// <summary>강가에 가깝고 숲과 풀이 섞인 칸 — 터로 고를 법한 자리.</summary>
        private static int FindSite(RegionSimulation simulation, int radius)
        {
            RegionTerrain terrain = simulation.Terrain;
            int best = terrain.TileCount / 2;
            int bestScore = -1;

            for (int y = radius; y < terrain.Height - radius; y += 4)
            {
                for (int x = radius; x < terrain.Width - radius; x += 4)
                {
                    int center = y * terrain.Width + x;

                    if (terrain.IsRiver[center] || terrain.Hand[center] > 6.0)
                    {
                        continue;
                    }

                    int forest = 0;
                    int open = 0;
                    bool river = false;

                    foreach (int tile in TilesAround(terrain, x, y, radius))
                    {
                        RegionVegetationType type = simulation.Vegetation.Current(tile);
                        river |= terrain.IsRiver[tile];

                        if (type == RegionVegetationType.Forest)
                        {
                            forest++;
                        }
                        else if (type == RegionVegetationType.Grass)
                        {
                            open++;
                        }
                    }

                    int score = river ? Math.Min(forest, open) : -1;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = center;
                    }
                }
            }

            return best;
        }

        private static void SiteYield(RegionSimulation simulation, int x, int y, int radius, out double plant, out double forage, out double wood)
        {
            plant = forage = wood = 0.0;

            foreach (int tile in TilesAround(simulation.Terrain, x, y, radius))
            {
                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    plant += simulation.Vegetation.PlantFood(tile, season);
                    forage += simulation.Vegetation.Forage(tile, season);
                }

                wood += simulation.Vegetation.Wood(tile);
            }
        }

        private static System.Collections.Generic.IEnumerable<int> TilesAround(RegionTerrain terrain, int cx, int cy, int radius)
        {
            for (int y = Math.Max(0, cy - radius); y <= Math.Min(terrain.Height - 1, cy + radius); y++)
            {
                for (int x = Math.Max(0, cx - radius); x <= Math.Min(terrain.Width - 1, cx + radius); x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius)
                    {
                        yield return y * terrain.Width + x;
                    }
                }
            }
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
