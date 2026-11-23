using System;

namespace CivilizationSim.World
{
    /// <summary>지역 지도의 식생 종류. 순서가 RegionCoreSettings의 식량·목재 표 순서다.</summary>
    public enum RegionVegetationType
    {
        Water,
        Bare,
        Sparse,
        Grass,
        Shrub,
        Forest,
        Marsh,
    }

    /// <summary>식생이 지금 모습이 된 까닭. 원래 식생이면 None.</summary>
    public enum RegionVegetationCause
    {
        None,
        Human,
        Drought,
    }

    /// <summary>
    /// 지역 지도의 식생 (GameIntent.md 7장 2단계). Unity를 참조하지 않는다.
    /// 땅(오랜 기간의 평균 토양 수분·습지·물)이 칸마다 원래 식생을 정하고, 그 식생은 스스로 바뀌지 않는다(자연 천이 고정, 사용자 결정).
    /// 바뀌는 길은 두 가지다: 사람이 손댄 곳(Burn·Cut)과 심한 가뭄으로 마른 곳. 바뀐 곳은 맨땅 → 풀 → 덤불 → 숲 순서로 원래 식생까지 천천히 돌아간다.
    /// 플레이어는 식생을 직접 바꾸지 않는다 — 사람을 통해서만 바꾼다(CLAUDE.md 3번 원칙 3).
    /// 단계(Stage): 0 맨땅, 1 풀(메마른 땅이면 성긴 풀), 2 덤불, 3 숲. 습지는 0 맨땅, 1 습지 풀.
    /// </summary>
    public sealed class RegionVegetation
    {
        public const int StageBare = 0;
        public const int StageGrass = 1;
        public const int StageShrub = 2;
        public const int StageForest = 3;

        private readonly RegionTerrain terrain;
        private readonly RegionCoreSettings settings;

        private readonly double[] baselineWater;
        private readonly double[] siteWater;
        private readonly double[] baselineSeasonSoil;
        private int baselineYears;
        private readonly double[] yearWater;
        private readonly double[] seasonSoil;
        private readonly double[] progress;
        private readonly int[] stress;

        /// <summary>땅이 정한 원래 식생.</summary>
        public RegionVegetationType[] Potential { get; }
        /// <summary>지금 단계(0~3).</summary>
        public int[] Stage { get; }
        /// <summary>원래 식생에서 벗어나게 만든 마지막 까닭. 원래대로 돌아가면 None.</summary>
        public RegionVegetationCause[] Cause { get; }
        /// <summary>그 까닭이 생긴 해.</summary>
        public int[] CauseYear { get; }
        /// <summary>원래 식생이 정해졌는가(사전 실행의 기준 기간이 끝났는가).</summary>
        public bool Established { get; private set; }
        /// <summary>마지막 해에 가뭄으로 한 단계 내려간 칸 수.</summary>
        public int DiebackLastYear { get; private set; }
        /// <summary>마지막으로 마친 해의 연평균 토양 수분(mm).</summary>
        public double[] LastYearWater { get; }

        public RegionVegetation(RegionTerrain terrain, RegionCoreSettings settings)
        {
            this.terrain = terrain;
            this.settings = settings;
            int n = terrain.TileCount;
            baselineWater = new double[n];
            siteWater = new double[n];
            baselineSeasonSoil = new double[n * RegionClimate.SeasonCount];
            yearWater = new double[n];
            seasonSoil = new double[n * RegionClimate.SeasonCount];
            progress = new double[n];
            stress = new int[n];
            Potential = new RegionVegetationType[n];
            Stage = new int[n];
            Cause = new RegionVegetationCause[n];
            CauseYear = new int[n];
            LastYearWater = new double[n];
        }

        /// <summary>사람이 바꿀 수 있는 식생 상태(단계·까닭·까닭의 해·회복 진행·가뭄 압박)를 복사해 둔다 — 떠난 땅의 기록(RegionMemory).</summary>
        public void CopyChangeableState(int[] stage, RegionVegetationCause[] cause, int[] causeYear, double[] progressCopy, int[] stressCopy)
        {
            Array.Copy(Stage, stage, Stage.Length);
            Array.Copy(Cause, cause, Cause.Length);
            Array.Copy(CauseYear, causeYear, CauseYear.Length);
            Array.Copy(progress, progressCopy, progress.Length);
            Array.Copy(stress, stressCopy, stress.Length);
        }

        /// <summary>복사해 둔 식생 상태를 되돌린다. 같은 시드로 다시 만든 땅(원래 식생이 같다)에만 쓴다.</summary>
        public void RestoreChangeableState(int[] stage, RegionVegetationCause[] cause, int[] causeYear, double[] progressCopy, int[] stressCopy)
        {
            Array.Copy(stage, Stage, Stage.Length);
            Array.Copy(cause, Cause, Cause.Length);
            Array.Copy(causeYear, CauseYear, CauseYear.Length);
            Array.Copy(progressCopy, progress, progress.Length);
            Array.Copy(stressCopy, stress, stress.Length);
        }

        /// <summary>계절이 끝날 때 토양 수분을 적는다. 기준 기간이면 원래 식생을 정할 평균에 더한다.</summary>
        public void RecordSeason(int seasonIndex, RegionHydrology hydrology)
        {
            int n = terrain.TileCount;

            for (int i = 0; i < n; i++)
            {
                double soil = hydrology.Soil[i];
                seasonSoil[seasonIndex * n + i] = soil;
                yearWater[i] += soil / RegionClimate.SeasonCount;

                if (!Established)
                {
                    baselineSeasonSoil[seasonIndex * n + i] += soil;
                }
            }
        }

        /// <summary>기준 기간의 한 해를 마친다. 아직 식생은 움직이지 않는다.</summary>
        public void EndBaselineYear()
        {
            for (int i = 0; i < terrain.TileCount; i++)
            {
                baselineWater[i] += yearWater[i];
                yearWater[i] = 0.0;
            }

            baselineYears++;
        }

        /// <summary>기준 기간의 평균으로 원래 식생을 정하고, 모든 칸을 원래 식생으로 채운다.</summary>
        public void Establish(RegionHydrology hydrology)
        {
            int n = terrain.TileCount;
            double years = Math.Max(1, baselineYears);

            for (int i = 0; i < n; i++)
            {
                baselineWater[i] /= years;

                for (int s = 0; s < RegionClimate.SeasonCount; s++)
                {
                    baselineSeasonSoil[s * n + i] /= years;
                }
            }

            SmoothSiteWater(hydrology);

            for (int i = 0; i < n; i++)
            {
                Potential[i] = ClassifyPotential(i, hydrology, siteWater[i]);
                Stage[i] = MaxStage(Potential[i]);
                Cause[i] = RegionVegetationCause.None;
            }

            Established = true;
        }

        /// <summary>
        /// 원래 식생을 정할 수분 = 주변 VegetationSmoothRadius칸 안 땅(강·호수·습지 제외)의 평균.
        /// 8방향 흐름이 물길마다 칸 단위로 수분 차이를 만들어, 칸 하나의 값으로 정하면 식생이 줄무늬가 된다.
        /// </summary>
        private void SmoothSiteWater(RegionHydrology hydrology)
        {
            int width = terrain.Width;
            int height = terrain.Height;
            int radius = Math.Max(0, settings.VegetationSmoothRadius);
            bool[] land = new bool[terrain.TileCount];

            for (int i = 0; i < land.Length; i++)
            {
                land[i] = !terrain.IsRiver[i] && !hydrology.IsLake(i)
                    && hydrology.WetSeasons[i] / Math.Max(1.0, hydrology.SeasonsRun) < settings.WetlandFrequency;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double sum = 0.0;
                    int count = 0;

                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int ny = y + dy;

                        if (ny < 0 || ny >= height)
                        {
                            continue;
                        }

                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            int nx = x + dx;
                            int j = ny * width + nx;

                            if (nx < 0 || nx >= width || !land[j])
                            {
                                continue;
                            }

                            sum += baselineWater[j];
                            count++;
                        }
                    }

                    int i = y * width + x;
                    siteWater[i] = count > 0 ? sum / count : baselineWater[i];
                }
            }
        }

        /// <summary>
        /// 한 해를 마친다: 가뭄 해(droughtYear, RegionWeather)에 땅이 평소보다 크게 마르면 가장자리 땅의 숲·덤불이 마르고,
        /// 바뀐 곳은 원래 식생 쪽으로 한 걸음씩 돌아간다.
        /// </summary>
        public void EndYear(int year, bool droughtYear)
        {
            DiebackLastYear = 0;

            for (int i = 0; i < terrain.TileCount; i++)
            {
                double water = yearWater[i];
                LastYearWater[i] = water;
                yearWater[i] = 0.0;
                RegionVegetationType potential = Potential[i];

                if (potential == RegionVegetationType.Water)
                {
                    continue;
                }

                int stage = Stage[i];
                bool dryYear = droughtYear && water < baselineWater[i] * settings.DroughtDryRatio;

                if (dryYear && stage >= StageShrub && potential != RegionVegetationType.Marsh
                    && siteWater[i] < StageWater(stage) * (1.0 + settings.DroughtMarginRatio))
                {
                    // 겨우 그 식생이 살 만큼 젖은 가장자리 땅만 오래 이어진 가뭄에 마른다
                    stress[i]++;

                    if (stress[i] >= settings.DroughtStressYears)
                    {
                        Stage[i] = stage - 1;
                        progress[i] = 0.0;
                        stress[i] = 0;
                        Cause[i] = RegionVegetationCause.Drought;
                        CauseYear[i] = year;
                        DiebackLastYear++;
                    }

                    continue; // 마르는 해에는 돌아가지 않는다
                }

                stress[i] = 0;
                int max = MaxStage(potential);

                if (stage >= max || dryYear)
                {
                    continue; // 원래 식생이거나, 가뭄 해에는 돌아가지 않는다
                }

                int next = stage + 1;
                progress[i] += 1.0;

                if (progress[i] >= RecoverYears(potential, stage))
                {
                    Stage[i] = next;
                    progress[i] = 0.0;

                    if (next >= max)
                    {
                        Cause[i] = RegionVegetationCause.None;
                    }
                }
            }
        }

        /// <summary>사람이 불을 놓았다 — 맨땅이 된다. 풀이 먼저 돌아온다.</summary>
        public void Burn(int i, int year)
        {
            Disturb(i, StageBare, year);
        }

        /// <summary>사람이 나무·덤불을 베었다 — 풀밭이 된다. 풀밭·맨땅이면 바뀌지 않는다.</summary>
        public void Cut(int i, int year)
        {
            if (Potential[i] != RegionVegetationType.Marsh)
            {
                Disturb(i, Math.Min(Stage[i], StageGrass), year);
            }
        }

        /// <summary>지금 보이는 식생.</summary>
        public RegionVegetationType Current(int i)
        {
            RegionVegetationType potential = Potential[i];

            if (potential == RegionVegetationType.Water)
            {
                return RegionVegetationType.Water;
            }

            switch (Stage[i])
            {
                case StageBare:
                    return RegionVegetationType.Bare;
                case StageGrass:
                    if (potential == RegionVegetationType.Marsh)
                    {
                        return RegionVegetationType.Marsh;
                    }

                    return potential == RegionVegetationType.Sparse ? RegionVegetationType.Sparse : RegionVegetationType.Grass;
                case StageShrub:
                    return RegionVegetationType.Shrub;
                default:
                    return RegionVegetationType.Forest;
            }
        }

        /// <summary>원래 식생에서 벗어나 돌아가는 중인가.</summary>
        public bool IsRecovering(int i)
        {
            return Potential[i] != RegionVegetationType.Water && Stage[i] < MaxStage(Potential[i]);
        }

        /// <summary>기준 기간의 연평균 토양 수분(mm).</summary>
        public double BaselineWater(int i)
        {
            return baselineWater[i];
        }

        /// <summary>원래 식생을 정한 수분 — 주변 땅의 기준 기간 연평균 토양 수분(mm).</summary>
        public double SiteWater(int i)
        {
            return siteWater[i];
        }

        /// <summary>
        /// 그 계절 이 칸에서 나는 식물성 식량(열매·씨앗·뿌리). 식생 표 × 계절 표 × 그 계절이 평소보다 얼마나 젖었나.
        /// 가뭄이면 식생이 그대로여도 양이 준다. 단위는 임시(타일·계절당 양).
        /// </summary>
        public double PlantFood(int i, int seasonIndex)
        {
            return Table(settings.PlantFoodByType, Current(i)) * settings.PlantFoodBySeason[seasonIndex] * Moisture(i, seasonIndex);
        }

        /// <summary>PlantFood에서 그해 수분을 뺀 값 — 평소 해라면 지금 식생이 그 계절에 내는 양.</summary>
        public double PlantFoodNormal(int i, int seasonIndex)
        {
            return Table(settings.PlantFoodByType, Current(i)) * settings.PlantFoodBySeason[seasonIndex];
        }

        /// <summary>
        /// 그 계절 이 칸에서 초식동물이 먹을 풀. 계산 방식은 PlantFood와 같다.
        /// 겨울에는 식생 종류별 표가 다르다(ForageWinterByType) — 풀밭은 마르고 숲·덤불에 먹을 것이 남는다.
        /// </summary>
        public double Forage(int i, int seasonIndex)
        {
            double[] table = seasonIndex == settings.WinterSeasonIndex && settings.ForageWinterByType != null && settings.ForageWinterByType.Length > 0
                ? settings.ForageWinterByType
                : settings.ForageByType;
            return Table(table, Current(i)) * settings.ForageBySeason[seasonIndex] * Moisture(i, seasonIndex);
        }

        /// <summary>이 칸에 서 있는 나무의 양. 계절·가뭄과 무관하다.</summary>
        public double Wood(int i)
        {
            return Table(settings.WoodByType, Current(i));
        }

        private double Moisture(int i, int seasonIndex)
        {
            int index = seasonIndex * terrain.TileCount + i;
            double normal = baselineSeasonSoil[index];

            if (normal <= 1.0)
            {
                return 1.0; // 평소에도 마른 계절 — 비교할 기준이 없다
            }

            return Math.Max(0.0, Math.Min(settings.YieldMoistureCap, seasonSoil[index] / normal));
        }

        private RegionVegetationType ClassifyPotential(int i, RegionHydrology hydrology, double water)
        {
            if (terrain.IsRiver[i] || hydrology.IsLake(i))
            {
                return RegionVegetationType.Water;
            }

            if (hydrology.WetSeasons[i] / Math.Max(1.0, hydrology.SeasonsRun) >= settings.WetlandFrequency)
            {
                return RegionVegetationType.Marsh;
            }

            if (water >= settings.ForestMinWaterMm)
            {
                return RegionVegetationType.Forest;
            }

            if (water >= settings.ShrubMinWaterMm)
            {
                return RegionVegetationType.Shrub;
            }

            return water >= settings.GrassMinWaterMm ? RegionVegetationType.Grass : RegionVegetationType.Sparse;
        }

        private void Disturb(int i, int stage, int year)
        {
            if (Potential[i] == RegionVegetationType.Water || stage >= Stage[i])
            {
                return;
            }

            Stage[i] = stage;
            progress[i] = 0.0;
            stress[i] = 0;
            Cause[i] = RegionVegetationCause.Human;
            CauseYear[i] = year;
        }

        private double StageWater(int stage)
        {
            return stage >= StageForest ? settings.ForestMinWaterMm : settings.ShrubMinWaterMm;
        }

        private double RecoverYears(RegionVegetationType potential, int stage)
        {
            if (potential == RegionVegetationType.Marsh)
            {
                return settings.RecoverMarshYears;
            }

            switch (stage)
            {
                case StageBare: return settings.RecoverBareYears;
                case StageGrass: return settings.RecoverGrassYears;
                default: return settings.RecoverShrubYears;
            }
        }

        private static int MaxStage(RegionVegetationType potential)
        {
            switch (potential)
            {
                case RegionVegetationType.Forest: return StageForest;
                case RegionVegetationType.Shrub: return StageShrub;
                case RegionVegetationType.Water: return StageBare;
                default: return StageGrass; // 풀·성긴 풀·습지
            }
        }

        private static double Table(double[] table, RegionVegetationType type)
        {
            int index = (int)type;
            return table != null && index < table.Length ? table[index] : 0.0;
        }
    }
}
