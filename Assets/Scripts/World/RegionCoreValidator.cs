using System;
using System.Collections.Generic;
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

        /// <summary>
        /// 구역별 풍부도 검증 (재설계 계획 R2).
        /// ① 긴 실행에서 구역의 식량이 음수·무한대가 되지 않고 같은 시드면 같은 값이 나오는가.
        /// ② 가뭄 해의 가을 식량이 보통 해보다 적은가.
        /// ③ 터 예측(둘레 구역의 한 해 산출량)이 큰 터와 작은 터에서, 실제로 거둔 양과 굶은 날이 같은 방향으로 갈리는가.
        /// ④ 한 터 둘레를 여러 해 베면 식생·나무·식량이 달라지고, 멈추면 돌아가기 시작하는가.
        /// 하루 = 계절의 1/daysPerSeason. 사람 한 명은 하루에 식량 1을 먹고, 하루에 gatherPerPerson까지 거둔다.
        /// </summary>
        public static string CheckZones(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int years, int radius, int daysPerSeason, double gatherPerPerson)
        {
            StringBuilder report = new StringBuilder();
            RegionSimulation a = new RegionSimulation(width, height, seed, settings, climate);
            RegionSimulation b = new RegionSimulation(width, height, seed, settings, climate);
            a.Prerun();
            b.Prerun();
            RegionZones zones = a.Zones;
            report.AppendLine($"[구역] 시드 {seed}, 구역 {zones.ZoneSize}×{zones.ZoneSize}칸 {zones.ZonesX}×{zones.ZonesY}개, {years}년, 하루 = 계절의 1/{daysPerSeason}");

            // ① 안정성·재현, ② 가뭄
            double min = double.MaxValue;
            double max = 0.0;
            bool broken = false;
            double droughtAutumn = 0.0;
            double normalAutumn = 0.0;
            int droughtYears = 0;
            int normalYears = 0;
            double[] seasonTotal = new double[RegionClimate.SeasonCount];
            double[] seasonFruit = new double[RegionClimate.SeasonCount];

            for (int k = 0; k < years; k++)
            {
                bool drought = a.Weather.IsDrought(a.Year);
                a.StepYear();
                b.StepYear();

                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    for (int d = 0; d < daysPerSeason; d++)
                    {
                        a.Zones.Grow(season, 1.0 / daysPerSeason);
                        b.Zones.Grow(season, 1.0 / daysPerSeason);
                    }

                    double total = 0.0;
                    int fruit = 0;

                    for (int z = 0; z < zones.ZoneCount; z++)
                    {
                        double food = zones.Food[z];
                        broken |= double.IsNaN(food) || double.IsInfinity(food);
                        min = Math.Min(min, food);
                        max = Math.Max(max, food);
                        total += food;
                        fruit += zones.FruitCount(z);
                    }

                    seasonTotal[season] += total / years;
                    seasonFruit[season] += (double)fruit / years;

                    if (season == 2)
                    {
                        if (drought)
                        {
                            droughtAutumn += total;
                            droughtYears++;
                        }
                        else
                        {
                            normalAutumn += total;
                            normalYears++;
                        }
                    }
                }
            }

            double difference = 0.0;

            for (int z = 0; z < zones.ZoneCount; z++)
            {
                difference = Math.Max(difference, Math.Abs(a.Zones.Food[z] - b.Zones.Food[z]));
            }

            report.AppendLine($"  ① 구역 식량 최소 {min:F2}, 최대 {max:F1}, NaN·무한대 {(broken ? "있음" : "없음")}, 같은 시드 두 번의 차이 {difference:E1} → {(min >= 0.0 && !broken && difference == 0.0 ? "통과" : "실패")}");
            report.AppendLine($"     계절 끝의 지역 전체 식량(평균): 봄 {seasonTotal[0]:F0} / 여름 {seasonTotal[1]:F0} / 가을 {seasonTotal[2]:F0} / 겨울 {seasonTotal[3]:F0}, 열매 달린 칸: {seasonFruit[0]:F0} / {seasonFruit[1]:F0} / {seasonFruit[2]:F0} / {seasonFruit[3]:F0}");
            double droughtMean = droughtYears > 0 ? droughtAutumn / droughtYears : 0.0;
            double normalMean = normalYears > 0 ? normalAutumn / normalYears : 0.0;
            report.AppendLine($"  ② 가을 끝 식량: 보통 해 {normalMean:F0}({normalYears}년), 가뭄 해 {droughtMean:F0}({droughtYears}년), 비율 {(normalMean > 0 ? droughtMean / normalMean : 0):F2} → {(droughtYears == 0 || droughtMean < normalMean ? "통과" : "실패")}");

            // ③ 터 예측과 실제
            List<KeyValuePair<double, int>> sites = new List<KeyValuePair<double, int>>();

            for (int y = radius + 4; y < height - radius - 4; y += 8)
            {
                for (int x = radius + 4; x < width - radius - 4; x += 8)
                {
                    int center = y * width + x;

                    if (a.Vegetation.Potential[center] != RegionVegetationType.Water)
                    {
                        sites.Add(new KeyValuePair<double, int>(SiteFoodForecast(a, x, y, radius), center));
                    }
                }
            }

            sites.Sort((p, q) => p.Key.CompareTo(q.Key));
            int[] picks = { sites[sites.Count / 10].Value, sites[sites.Count / 2].Value, sites[sites.Count * 9 / 10].Value };
            string[] labels = { "메마른 터(하위 10%)", "보통 터(중간)", "넉넉한 터(상위 10%)" };
            int[] people = { 5, 15, 40 };
            const int bandYears = 30;
            report.AppendLine($"  ③ 터 둘레 {radius}칸, {bandYears}년. 예측 = 둘레 구역의 한 해 산출량. 사람 한 명이 하루에 {gatherPerPerson:F1}까지 거둠");
            double[] lastGathered = new double[picks.Length];

            for (int s = 0; s < picks.Length; s++)
            {
                int sx = picks[s] % width;
                int sy = picks[s] / width;
                report.Append($"     {labels[s]} ({sx},{sy}) 예측 {SiteFoodForecast(a, sx, sy, radius):F0}/년 |");

                for (int p = 0; p < people.Length; p++)
                {
                    RegionSimulation run = new RegionSimulation(width, height, seed, settings, climate);
                    run.Prerun();
                    RunBand(run, sx, sy, radius, people[p], bandYears, daysPerSeason, gatherPerPerson, out double gathered, out double hungryDays);
                    report.Append($" {people[p]}명: 거둠 {gathered:F0}/년, 굶은 날 {hungryDays:F1}/년 |");

                    if (p == people.Length - 1)
                    {
                        lastGathered[s] = gathered;
                    }
                }

                report.AppendLine();
            }

            report.AppendLine($"     → {(lastGathered[0] <= lastGathered[1] && lastGathered[1] <= lastGathered[2] ? "통과(예측이 큰 터일수록 많이 거둠)" : "실패")}");

            // ④ 벌목
            {
                int sx = picks[2] % width;
                int sy = picks[2] / width;
                RegionSimulation run = new RegionSimulation(width, height, seed, settings, climate);
                run.Prerun();
                const int cutYears = 20;
                const int restYears = 20;
                const int cutPerYear = 25;
                report.AppendLine($"  ④ 넉넉한 터 ({sx},{sy}) 둘레 {radius}칸에서 해마다 {cutPerYear}칸씩 {cutYears}년 벰 → {restYears}년 쉼");
                report.AppendLine("       해 | 숲 | 덤불 | 풀 | 나무 | 식량 예측/년");
                List<int> around = new List<int>(TilesAround(run.Terrain, sx, sy, radius));
                around.Sort((p, q) => SquaredDistance(p, sx, sy, width).CompareTo(SquaredDistance(q, sx, sy, width)));

                for (int k = 0; k <= cutYears + restYears; k++)
                {
                    if (k % 5 == 0)
                    {
                        int forest = 0;
                        int shrub = 0;
                        int grass = 0;
                        double wood = 0.0;

                        foreach (int tile in around)
                        {
                            RegionVegetationType type = run.Vegetation.Current(tile);
                            forest += type == RegionVegetationType.Forest ? 1 : 0;
                            shrub += type == RegionVegetationType.Shrub ? 1 : 0;
                            grass += type == RegionVegetationType.Grass || type == RegionVegetationType.Sparse ? 1 : 0;
                            wood += run.Vegetation.Wood(tile);
                        }

                        report.AppendLine($"       {k,2} | {forest,3} | {shrub,3} | {grass,3} | {wood,5:F0} | {SiteFoodForecast(run, sx, sy, radius),6:F0}");
                    }

                    if (k < cutYears)
                    {
                        int cut = 0;

                        foreach (int tile in around)
                        {
                            if (cut >= cutPerYear)
                            {
                                break;
                            }

                            if (run.Vegetation.Wood(tile) > 0.0)
                            {
                                run.Vegetation.Cut(tile, run.Year);
                                cut++;
                            }
                        }
                    }

                    run.StepYear();
                }
            }

            return report.ToString();
        }

        /// <summary>터 예측: 터 둘레 구역에서 평소 해에 지금 식생으로 한 해 동안 나는 식물성 식량(게임의 식량 단위). 그해의 가뭄은 넣지 않는다.</summary>
        /// <summary>
        /// 동물 개체 수 검증 (재설계 계획 R3). ① 안정성·재현 ② 계절 이동(여름 풀밭 ↔ 겨울 숲·덤불) ③ 가뭄 해 ④ 사냥 압력과 회복.
        /// huntPerYear: 터 둘레 radius칸에서 한 해에 잡는 사슴 수, huntYears 동안 잡고 그 뒤 recoverYears 동안 쉰다.
        /// </summary>
        public static string CheckFauna(RegionCoreSettings settings, int width, int height, int seed, RegionClimate climate, int years, int radius, int daysPerSeason, double huntPerYear, int huntYears, int recoverYears)
        {
            StringBuilder report = new StringBuilder();
            RegionSimulation a = new RegionSimulation(width, height, seed, settings, climate);
            RegionSimulation b = new RegionSimulation(width, height, seed, settings, climate);
            a.Prerun();
            b.Prerun();
            RegionFauna fauna = a.Fauna;
            report.AppendLine($"[동물] 시드 {seed}, 구역 {fauna.ZonesX}×{fauna.ZonesY}개, {years}년, 하루 = 계절의 1/{daysPerSeason}");
            report.AppendLine($"  시작(사전 실행 뒤): 초식 {fauna.TotalHerbivores():F0}, 포식 {fauna.TotalPredators():F1}");

            // 구역을 지금 식생으로 나눈다: 풀밭이 많은 구역 / 숲·덤불이 많은 구역
            bool[] openZone = new bool[fauna.ZoneCount];
            bool[] woodZone = new bool[fauna.ZoneCount];
            int[] openTiles = new int[fauna.ZoneCount];
            int[] woodTiles = new int[fauna.ZoneCount];

            for (int i = 0; i < a.Terrain.TileCount; i++)
            {
                RegionVegetationType type = a.Vegetation.Current(i);
                int zone = a.Zones.ZoneOf(i);

                if (type == RegionVegetationType.Grass || type == RegionVegetationType.Sparse)
                {
                    openTiles[zone]++;
                }
                else if (type == RegionVegetationType.Forest || type == RegionVegetationType.Shrub)
                {
                    woodTiles[zone]++;
                }
            }

            int tilesPerZone = a.Zones.ZoneSize * a.Zones.ZoneSize;
            int openZones = 0;
            int woodZones = 0;

            for (int z = 0; z < fauna.ZoneCount; z++)
            {
                openZone[z] = openTiles[z] * 2 > tilesPerZone;
                woodZone[z] = woodTiles[z] * 2 > tilesPerZone;
                openZones += openZone[z] ? 1 : 0;
                woodZones += woodZone[z] ? 1 : 0;
            }

            double minH = double.MaxValue;
            double maxH = 0.0;
            double minP = double.MaxValue;
            double maxP = 0.0;
            bool broken = false;
            bool same = true;
            double[] seasonH = new double[RegionClimate.SeasonCount];
            double[] seasonP = new double[RegionClimate.SeasonCount];
            double[] seasonOpen = new double[RegionClimate.SeasonCount];
            double[] seasonWood = new double[RegionClimate.SeasonCount];
            double droughtWinter = 0.0;
            double normalWinter = 0.0;
            int droughtYears = 0;
            int normalYears = 0;
            double starved = 0.0;
            double predated = 0.0;

            for (int k = 0; k < years; k++)
            {
                bool drought = a.Weather.IsDrought(a.Year);
                a.StepYear();
                b.StepYear();

                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    for (int d = 0; d < daysPerSeason; d++)
                    {
                        a.Fauna.Step(season, 1.0 / daysPerSeason);
                        b.Fauna.Step(season, 1.0 / daysPerSeason);
                        starved += a.Fauna.LastStarved;
                        predated += a.Fauna.LastPredated;
                    }

                    double h = 0.0;
                    double p = 0.0;
                    double open = 0.0;
                    double wood = 0.0;

                    for (int z = 0; z < fauna.ZoneCount; z++)
                    {
                        double value = fauna.Herbivores[z];
                        broken |= double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 || double.IsNaN(fauna.Predators[z]) || fauna.Predators[z] < 0.0;
                        same &= value == b.Fauna.Herbivores[z] && fauna.Predators[z] == b.Fauna.Predators[z];
                        h += value;
                        p += fauna.Predators[z];
                        open += openZone[z] ? value : 0.0;
                        wood += woodZone[z] ? value : 0.0;
                    }

                    minH = Math.Min(minH, h);
                    maxH = Math.Max(maxH, h);
                    minP = Math.Min(minP, p);
                    maxP = Math.Max(maxP, p);
                    seasonH[season] += h / years;
                    seasonP[season] += p / years;
                    seasonOpen[season] += open / years;
                    seasonWood[season] += wood / years;

                    if (season == RegionClimate.SeasonCount - 1)
                    {
                        if (drought)
                        {
                            droughtWinter += h;
                            droughtYears++;
                        }
                        else
                        {
                            normalWinter += h;
                            normalYears++;
                        }
                    }
                }
            }

            report.AppendLine($"  ① 안정성: 초식 {minH:F0}~{maxH:F0}, 포식 {minP:F1}~{maxP:F1}, NaN·음수 {(broken ? "있음" : "없음")} / 재현(같은 시드 두 번): {(same ? "같음" : "다름")}");
            report.AppendLine($"     계절 끝의 평균 — 초식: 봄 {seasonH[0]:F0} 여름 {seasonH[1]:F0} 가을 {seasonH[2]:F0} 겨울 {seasonH[3]:F0} / 포식: 봄 {seasonP[0]:F1} 여름 {seasonP[1]:F1} 가을 {seasonP[2]:F1} 겨울 {seasonP[3]:F1}");
            report.AppendLine($"     한 해 평균: 굶어 죽음 {starved / years:F0}, 포식자에게 잡힘 {predated / years:F0}");
            report.AppendLine($"  ② 계절 이동: 풀밭 구역({openZones}개)의 구역당 수 — 여름 {seasonOpen[1] / Math.Max(1, openZones):F2} → 겨울 {seasonOpen[3] / Math.Max(1, openZones):F2} / 숲·덤불 구역({woodZones}개) — 여름 {seasonWood[1] / Math.Max(1, woodZones):F2} → 겨울 {seasonWood[3] / Math.Max(1, woodZones):F2}");
            report.AppendLine($"  ③ 가뭄: 겨울 끝의 초식 — 가뭄 해({droughtYears}) {(droughtYears > 0 ? droughtWinter / droughtYears : 0.0):F0} / 평소 해({normalYears}) {(normalYears > 0 ? normalWinter / normalYears : 0.0):F0}");

            // ④ 사냥 압력: 같은 시드 두 벌 — 한쪽만 터 둘레에서 잡는다
            RegionSimulation hunted = new RegionSimulation(width, height, seed, settings, climate);
            RegionSimulation control = new RegionSimulation(width, height, seed, settings, climate);
            hunted.Prerun();
            control.Prerun();
            int site = FindSite(hunted, radius);
            int sx = site % width;
            int sy = site / width;

            // 사슴은 무리의 터에 모여 산다 — 고른 터에서 가장 가까운 무리의 터 가운데에서 사냥한다
            if (hunted.Fauna.GroundZones.Length > 0)
            {
                int nearestGround = hunted.Fauna.GroundZones[hunted.Fauna.GroundOfZone[hunted.Zones.ZoneAt(sx, sy)]];
                int zoneSize = hunted.Zones.ZoneSize;
                sx = nearestGround % hunted.Fauna.ZonesX * zoneSize + zoneSize / 2;
                sy = nearestGround / hunted.Fauna.ZonesX * zoneSize + zoneSize / 2;
            }

            List<int> near = ZonesAround(hunted, sx, sy, radius);
            List<int> wide = ZonesAround(hunted, sx, sy, radius * 3);
            report.AppendLine($"  ④ 사냥: 터 ({sx},{sy}) 둘레 {radius}칸(구역 {near.Count}개)에서 한 해 {huntPerYear:F0}마리씩 {huntYears}년, 그 뒤 {recoverYears}년 쉼. 겨울 끝의 수(사냥한 쪽 / 안 한 쪽)");
            double takenTotal = 0.0;

            for (int k = 0; k < huntYears + recoverYears; k++)
            {
                hunted.StepYear();
                control.StepYear();
                double taken = 0.0;

                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    for (int d = 0; d < daysPerSeason; d++)
                    {
                        hunted.Fauna.Step(season, 1.0 / daysPerSeason);
                        control.Fauna.Step(season, 1.0 / daysPerSeason);

                        if (k < huntYears)
                        {
                            // 겨울에는 사냥하지 않는 것으로 두고 세 계절에 나눠 잡는다
                            double want = season < 3 ? huntPerYear / (3.0 * daysPerSeason) : 0.0;

                            for (int i = 0; i < near.Count && want > 1e-9; i++)
                            {
                                double got = hunted.Fauna.RemoveHerbivores(near[i], want, 0);
                                want -= got;
                                taken += got;
                            }
                        }
                    }
                }

                takenTotal += taken;
                bool print = k < 3 || k == huntYears - 1 || k == huntYears || k == huntYears + 1 || k == huntYears + 2 || k == huntYears + 4 || k == huntYears + recoverYears - 1 || (k < huntYears && k % 5 == 4);

                if (print)
                {
                    report.AppendLine($"     {k + 1,2}년째{(k < huntYears ? $"(잡은 수 {taken:F1})" : "(쉼)")}: 둘레 {radius}칸 {SumZones(hunted.Fauna.Herbivores, near):F1} / {SumZones(control.Fauna.Herbivores, near):F1}, 둘레 {radius * 3}칸 {SumZones(hunted.Fauna.Herbivores, wide):F1} / {SumZones(control.Fauna.Herbivores, wide):F1}, 포식(둘레 {radius * 3}칸) {SumZones(hunted.Fauna.Predators, wide):F2} / {SumZones(control.Fauna.Predators, wide):F2}");
                }
            }

            report.AppendLine($"     잡은 수 합계 {takenTotal:F0} (바란 수 {huntPerYear * huntYears:F0})");
            return report.ToString();
        }

        private static double SumZones(double[] values, List<int> zones)
        {
            double sum = 0.0;

            for (int i = 0; i < zones.Count; i++)
            {
                sum += values[zones[i]];
            }

            return sum;
        }

        public static double SiteFoodForecast(RegionSimulation simulation, int x, int y, int radius)
        {
            double sum = 0.0;

            foreach (int zone in ZonesAround(simulation, x, y, radius))
            {
                sum += simulation.Zones.NormalYearYield(zone);
            }

            return sum;
        }

        /// <summary>한 터에 사는 무리를 날 단위로 돌린다: 가까운 구역부터 거두고, 한 명이 하루에 1을 먹는다. 한 해 평균 거둔 양과 굶은 날 수를 낸다.</summary>
        private static void RunBand(RegionSimulation simulation, int x, int y, int radius, int people, int years, int daysPerSeason, double gatherPerPerson, out double gatheredPerYear, out double hungryDaysPerYear)
        {
            List<int> zones = ZonesAround(simulation, x, y, radius);
            double store = 0.0;
            double gathered = 0.0;
            int hungry = 0;

            for (int k = 0; k < years; k++)
            {
                simulation.StepYear();

                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    for (int d = 0; d < daysPerSeason; d++)
                    {
                        simulation.Zones.Grow(season, 1.0 / daysPerSeason);
                        double want = people * gatherPerPerson;

                        for (int i = 0; i < zones.Count && want > 0.0; i++)
                        {
                            double taken = simulation.Zones.Take(zones[i], want);
                            want -= taken;
                            store += taken;
                            gathered += taken;
                        }

                        store -= people;

                        if (store < 0.0)
                        {
                            store = 0.0;
                            hungry++;
                        }
                    }
                }
            }

            gatheredPerYear = gathered / years;
            hungryDaysPerYear = (double)hungry / years;
        }

        /// <summary>터에서 radius칸 안에 중심이 드는 구역, 가까운 순서.</summary>
        private static List<int> ZonesAround(RegionSimulation simulation, int x, int y, int radius)
        {
            RegionZones zones = simulation.Zones;
            List<KeyValuePair<double, int>> found = new List<KeyValuePair<double, int>>();

            for (int zy = 0; zy < zones.ZonesY; zy++)
            {
                for (int zx = 0; zx < zones.ZonesX; zx++)
                {
                    double cx = (zx + 0.5) * zones.ZoneSize;
                    double cy = (zy + 0.5) * zones.ZoneSize;
                    double distance = (cx - x) * (cx - x) + (cy - y) * (cy - y);

                    if (distance <= (double)radius * radius)
                    {
                        found.Add(new KeyValuePair<double, int>(distance, zy * zones.ZonesX + zx));
                    }
                }
            }

            found.Sort((p, q) => p.Key.CompareTo(q.Key));
            List<int> result = new List<int>(found.Count);

            for (int i = 0; i < found.Count; i++)
            {
                result.Add(found[i].Value);
            }

            return result;
        }

        private static int SquaredDistance(int tile, int x, int y, int width)
        {
            int dx = tile % width - x;
            int dy = tile / width - y;
            return dx * dx + dy * dy;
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
