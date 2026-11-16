using System;

namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 지도의 계절별 물 수지 (GameIntent.md 6장 "계절마다 실행").
    /// 강수 → 눈·증발 → 토양 → 지하수 → 물길 → 강 유량 → 침수. 물의 단위는 mm이고, 합계는 mm·타일이다.
    /// 들어온 물(강수) = 나간 물(증발 + 맵 밖 유출) + 저장량 변화가 항상 맞아야 한다.
    /// Unity를 참조하지 않는다.
    /// </summary>
    public sealed class RegionHydrology
    {
        private readonly RegionTerrain terrain;
        private readonly RegionCoreSettings settings;
        private readonly double[] incoming;
        private readonly double[] pondCapacity;
        private readonly double[] quickRunoff;
        private readonly double initialStorage;

        /// <summary>토양 수분(mm).</summary>
        public double[] Soil { get; }
        public double[] SoilCapacity { get; }
        public double[] Groundwater { get; }
        public double[] Snow { get; }
        /// <summary>고인 물(mm) — 웅덩이와 범람 뒤 남은 물.</summary>
        public double[] Pond { get; }
        /// <summary>이번 계절 이 칸을 지나간 물(mm·타일).</summary>
        public double[] Discharge { get; }
        /// <summary>이번 계절 강에서 넘쳐 올라온 물(mm). 잠기지 않았으면 0.</summary>
        public double[] FloodDepth { get; }
        /// <summary>범람이 쌓은 퇴적(mm). 고도는 바꾸지 않는다.</summary>
        public double[] Sediment { get; }
        /// <summary>잠긴 계절 수.</summary>
        public int[] FloodSeasons { get; }
        /// <summary>습지 조건을 만족한 계절 수.</summary>
        public int[] WetSeasons { get; }
        private readonly double[] soilFullnessTotal;
        private readonly double[] dischargeTotal;
        private readonly double[] pondTotal;

        public int SeasonsRun { get; private set; }
        public double TotalPrecipitation { get; private set; }
        public double TotalEvaporation { get; private set; }
        public double TotalOutflow { get; private set; }

        public RegionHydrology(RegionTerrain terrain, RegionCoreSettings settings)
        {
            this.terrain = terrain;
            this.settings = settings;
            int n = terrain.TileCount;
            incoming = new double[n];
            pondCapacity = new double[n];
            quickRunoff = new double[n];
            Soil = new double[n];
            SoilCapacity = new double[n];
            Groundwater = new double[n];
            Snow = new double[n];
            Pond = new double[n];
            Discharge = new double[n];
            FloodDepth = new double[n];
            Sediment = new double[n];
            FloodSeasons = new int[n];
            WetSeasons = new int[n];
            soilFullnessTotal = new double[n];
            dischargeTotal = new double[n];
            pondTotal = new double[n];

            for (int i = 0; i < n; i++)
            {
                double steepness = Math.Min(1.0, terrain.Slope[i] / settings.SteepSlope);
                SoilCapacity[i] = settings.SoilCapacityFlatMm + (settings.SoilCapacitySteepMm - settings.SoilCapacityFlatMm) * steepness;
                quickRunoff[i] = settings.QuickRunoffFlat + (settings.QuickRunoffSteep - settings.QuickRunoffFlat) * steepness;
                Soil[i] = SoilCapacity[i] * 0.5;
                pondCapacity[i] = Math.Min(settings.MaxPondDepthMm, (terrain.Filled[i] - terrain.Elevation[i]) * 1000.0);
            }

            initialStorage = TotalStorage();
        }

        public double TotalStorage()
        {
            double total = 0.0;

            for (int i = 0; i < terrain.TileCount; i++)
            {
                total += Soil[i] + Groundwater[i] + Snow[i] + Pond[i];
            }

            return total;
        }

        /// <summary>지금까지의 물 수지 오차(mm·타일). 0에 가까워야 한다.</summary>
        public double BalanceError()
        {
            return TotalPrecipitation - TotalEvaporation - TotalOutflow - (TotalStorage() - initialStorage);
        }

        public bool IsWetland(int i)
        {
            if (terrain.IsRiver[i])
            {
                return false;
            }

            return Pond[i] >= settings.WetlandPondMm;
        }

        /// <summary>이 칸의 분지 깊이(mm). 분지가 아니면 0.</summary>
        public double PondCapacity(int i)
        {
            return pondCapacity[i];
        }

        /// <summary>지금까지의 평균 고인 물(mm).</summary>
        public double MeanPond(int i)
        {
            return SeasonsRun > 0 ? pondTotal[i] / SeasonsRun : 0.0;
        }

        /// <summary>호수인가 — 분지가 깊고, 평균적으로 물이 차 있다.</summary>
        public bool IsLake(int i)
        {
            return pondCapacity[i] >= settings.LakeMinDepthMm && MeanPond(i) >= settings.LakeMinMeanPondMm;
        }

        /// <summary>한 계절을 돌린다. seasonIndex는 0~3이다. precipitationFactor는 그해의 강수 배율(RegionWeather)이다.</summary>
        public void StepSeason(int seasonIndex, RegionClimate climate, double precipitationFactor = 1.0)
        {
            double precipitation = climate.PrecipitationMm[seasonIndex] * precipitationFactor;
            double temperature = climate.TemperatureC[seasonIndex];
            int[] order = terrain.UpstreamFirst;

            Array.Clear(incoming, 0, incoming.Length);
            Array.Clear(FloodDepth, 0, FloodDepth.Length);

            for (int i = 0; i < terrain.TileCount; i++)
            {
                incoming[i] = ApplyVerticalBalance(i, precipitation, temperature);
            }

            for (int k = 0; k < order.Length; k++)
            {
                RouteTile(order[k]);
            }

            EqualizeBasins();

            for (int i = 0; i < terrain.TileCount; i++)
            {
                if (IsWetland(i))
                {
                    WetSeasons[i]++;
                }

                soilFullnessTotal[i] += Soil[i] / SoilCapacity[i];
                dischargeTotal[i] += Discharge[i];
                pondTotal[i] += Pond[i];
            }

            SeasonsRun++;
        }

        /// <summary>지금까지의 평균 토양 수분비(0~1).</summary>
        public double MeanSoilFullness(int i)
        {
            return SeasonsRun > 0 ? soilFullnessTotal[i] / SeasonsRun : 0.0;
        }

        /// <summary>지금까지의 계절 평균 유량(mm·타일).</summary>
        public double MeanDischarge(int i)
        {
            return SeasonsRun > 0 ? dischargeTotal[i] / SeasonsRun : 0.0;
        }

        /// <summary>한 웅덩이의 물을 하나로 친다. 칸마다 깊이에 비례해 같은 비율로 차게 나눈다. 전체 양은 변하지 않는다.</summary>
        private void EqualizeBasins()
        {
            foreach (int[] basin in terrain.Basins)
            {
                double stored = 0.0;
                double capacity = 0.0;

                foreach (int tile in basin)
                {
                    stored += Math.Min(Pond[tile], pondCapacity[tile]);
                    capacity += pondCapacity[tile];
                }

                if (capacity <= 0.0)
                {
                    continue;
                }

                double fill = stored / capacity;

                foreach (int tile in basin)
                {
                    Pond[tile] = fill * pondCapacity[tile] + Math.Max(0.0, Pond[tile] - pondCapacity[tile]);
                }
            }
        }

        /// <summary>한 칸의 눈·증발·토양·지하수. 물길로 내보낼 양을 돌려준다.</summary>
        private double ApplyVerticalBalance(int i, double precipitation, double seaLevelTemperature)
        {
            TotalPrecipitation += precipitation;
            double temperature = seaLevelTemperature - settings.LapseCelsiusPerKm * terrain.Elevation[i] / 1000.0;
            double warmth = Math.Max(0.0, temperature);
            double rain = 0.0;

            if (temperature <= 0.0)
            {
                Snow[i] += precipitation;
            }
            else
            {
                rain = precipitation;
            }

            double melt = Math.Min(Snow[i], settings.MeltMmPerDegree * warmth);
            Snow[i] -= melt;

            // 범람 뒤 웅덩이 용량을 넘겨 남은 물은 다시 물길로 돌아간다
            double runoff = Math.Max(0.0, Pond[i] - pondCapacity[i]);
            Pond[i] -= runoff;

            double arriving = rain + melt;
            double quick = arriving * quickRunoff[i];
            runoff += quick;
            arriving -= quick;

            double evaporationDemand = settings.PetMmPerDegree * warmth;
            double pondEvaporation = Math.Min(Pond[i], evaporationDemand);
            Pond[i] -= pondEvaporation;
            evaporationDemand -= pondEvaporation;

            Soil[i] += arriving;

            if (Soil[i] > SoilCapacity[i])
            {
                runoff += Soil[i] - SoilCapacity[i];
                Soil[i] = SoilCapacity[i];
            }

            double fullness = Soil[i] / SoilCapacity[i];
            double soilEvaporation = Math.Min(Soil[i], evaporationDemand * fullness);
            Soil[i] -= soilEvaporation;
            TotalEvaporation += pondEvaporation + soilEvaporation;

            fullness = Soil[i] / SoilCapacity[i];
            double recharge = Soil[i] * settings.DrainRate * fullness * fullness;
            Soil[i] -= recharge;
            Groundwater[i] += recharge;

            double baseflow = Groundwater[i] * settings.BaseflowRate;
            Groundwater[i] -= baseflow;
            return runoff + baseflow;
        }

        /// <summary>위쪽부터 물을 내려보낸다. 웅덩이가 먼저 차고, 메마른 땅이 머금고, 강이면 넘친다.</summary>
        private void RouteTile(int i)
        {
            double water = incoming[i];

            if (pondCapacity[i] > 0.0)
            {
                double stored = Math.Min(water, Math.Max(0.0, pondCapacity[i] - Pond[i]));
                Pond[i] += stored;
                water -= stored;
            }

            if (terrain.IsRiver[i])
            {
                water = SpillFlood(i, water);
            }
            else
            {
                double absorbed = Math.Min(water * settings.RunOnFraction, Math.Max(0.0, SoilCapacity[i] - Soil[i]));
                Soil[i] += absorbed;
                water -= absorbed;
            }

            Discharge[i] = water;
            int down = terrain.Downstream[i];

            if (down >= 0)
            {
                incoming[down] += water;
            }
            else
            {
                TotalOutflow += water;
            }
        }

        /// <summary>강 수위가 HAND를 넘는 땅에 물을 올린다(GameIntent.md 6장). 남은 유량을 돌려준다.</summary>
        private double SpillFlood(int river, double water)
        {
            int[] members = terrain.FloodMembers[river];

            if (members == null || water <= 0.0)
            {
                return water;
            }

            // 둑까지는 물길 안에 머문다 — 둑 위로 올라간 수위만 땅으로 넘친다
            double stage = StageMeters(water) - StageMeters(terrain.Accumulation[river] * settings.BankfullRunoffMm);

            if (stage <= 0.0)
            {
                return water;
            }

            double budget = water * settings.FloodMaxDrawFraction;

            for (int m = 0; m < members.Length && budget > 0.0; m++)
            {
                int tile = members[m];
                double above = stage - terrain.Hand[tile];

                if (above <= 0.0)
                {
                    break; // HAND 오름차순이라 뒤는 볼 필요가 없다
                }

                double spill = Math.Min(budget, above * 1000.0 * settings.FloodFillFraction);
                budget -= spill;
                water -= spill;

                double room = Math.Max(0.0, SoilCapacity[tile] - Soil[tile]);
                double toSoil = Math.Min(spill, room);
                Soil[tile] += toSoil;
                Pond[tile] += spill - toSoil;
                FloodDepth[tile] = spill;
                FloodSeasons[tile]++;
                Sediment[tile] = Math.Min(settings.MaxSedimentMm, Sediment[tile] + settings.SedimentPerFloodMm);
            }

            return water;
        }

        private double StageMeters(double waterMmTiles)
        {
            double tileArea = settings.TileSizeMeters * settings.TileSizeMeters;
            double cubicMetersPerSecond = waterMmTiles / 1000.0 * tileArea / settings.SecondsPerSeason * settings.PeakFactor;
            return settings.StageCoefficient * Math.Pow(cubicMetersPerSecond, settings.StageExponent);
        }
    }
}
