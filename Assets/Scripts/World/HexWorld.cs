using System;
using System.Collections.Generic;

namespace CivilizationSim.World
{
    /// <summary>세계 타일의 지형 종류.</summary>
    public enum HexTerrain
    {
        Sea,
        Plain,
        Hill,
        Mountain,
    }

    /// <summary>세계 타일의 바이옴 — 기온과 강수로 계산해서 붙이는 이름표다(직접 칠하지 않는다).</summary>
    public enum HexBiome
    {
        Sea,
        Ice,
        Tundra,
        Taiga,
        TemperateForest,
        Grassland,
        Desert,
        Savanna,
        TropicalForest,
    }

    /// <summary>세계 타일의 기반암.</summary>
    public enum HexBedrock
    {
        Granite,
        Limestone,
        Volcanic,
        Sedimentary,
    }

    /// <summary>
    /// 세계 지도 (재설계 계획 3.9 A, R6-1). 육각 타일 격자 하나가 전 세계다 — 타일 한 칸이 지형 지도 한 장에 대응한다.
    /// 타일은 뾰족한 쪽이 위인 육각형이고 좌표는 홀수 줄을 반 칸 민 (열, 줄)이다(odd-r).
    /// 대륙·고도(노이즈) → 기온(위도 + 고도) → 강수(위도 곡선 × 바다에서 먼 정도 × 산 뒤편) → 큰 강(웅덩이 메우기 → 흐름 누적)
    /// → 기반암 → 바이옴 이름표 순서로 한 번 계산한다. 기후를 해마다 다시 계산하지 않는다(게임 의도 문서 9장 보류).
    /// Unity를 참조하지 않는 순수 C#이라 headless로 돌릴 수 있고, 같은 시드면 같은 세계가 나온다.
    /// </summary>
    public sealed class HexWorld
    {
        [Serializable]
        public sealed class Settings
        {
            public int Width = 24;
            public int Height = 16;
            /// <summary>맨 윗줄과 맨 아랫줄의 위도(도). 북반구의 띠 하나를 세계로 쓴다.</summary>
            public double NorthLatitude = 68.0;
            public double SouthLatitude = 8.0;
            /// <summary>고도(0~1)가 이 값 아래면 바다.</summary>
            public double SeaLevel = 0.42;
            public double HillLevel = 0.62;
            public double MountainLevel = 0.76;
            /// <summary>대륙 노이즈의 크기(타일). 클수록 큰 대륙.</summary>
            public double ContinentScale = 9.0;
            /// <summary>해수면·위도 0도의 연평균 기온(섭씨)과 위도 1도마다 내려가는 기온.</summary>
            public double EquatorTemperatureC = 31.0;
            public double TemperaturePerLatitude = 0.46;
            /// <summary>고도 1(가장 높은 산)에서 내려가는 기온.</summary>
            public double TemperatureLapse = 14.0;
            /// <summary>위도마다의 연 강수(mm) — 위도 0·15·30·45·60·75도의 값을 직선으로 잇는다.</summary>
            public double[] PrecipitationByLatitude = { 2200.0, 1300.0, 380.0, 900.0, 700.0, 300.0 };
            /// <summary>바다에서 한 칸 멀어질 때마다 줄어드는 강수 비율과 그 아래 한계.</summary>
            public double InlandDryingPerTile = 0.09;
            public double InlandDryingFloor = 0.4;
            /// <summary>바람이 불어오는 쪽 이 칸 수 안에 산이 있으면 강수에 곱하는 값(산 뒤편).</summary>
            public int RainShadowReach = 3;
            public double RainShadowFactor = 0.55;
            /// <summary>흐름 누적(상류 타일의 연 강수 합, mm)이 이 값을 넘으면 큰 강.</summary>
            public double RiverAccumulationMm = 4500.0;
            /// <summary>해마다의 강수 배율이 이 값 아래면 가뭄 해.</summary>
            public double DroughtFactor = 0.75;
        }

        public Settings Config { get; }
        public int Seed { get; }
        public int Width => Config.Width;
        public int Height => Config.Height;
        public int Count => Width * Height;

        /// <summary>고도(0~1). 바다는 SeaLevel 아래.</summary>
        public double[] Elevation { get; }
        public HexTerrain[] Terrain { get; }
        /// <summary>연평균 기온(섭씨).</summary>
        public double[] TemperatureC { get; }
        /// <summary>여름과 겨울이 연평균에서 벌어지는 폭(섭씨). 위도가 높을수록 크다.</summary>
        public double[] SeasonSwingC { get; }
        /// <summary>연 강수(mm).</summary>
        public double[] PrecipitationMm { get; }
        /// <summary>바다까지의 거리(타일). 바다는 0.</summary>
        public int[] SeaDistance { get; }
        /// <summary>물이 흘러 나가는 이웃 타일. 바다이거나 지도 밖으로 나가면 −1.</summary>
        public int[] Downstream { get; }
        /// <summary>흐름 누적(자기와 상류 타일의 연 강수 합, mm).</summary>
        public double[] Accumulation { get; }
        public bool[] River { get; }
        public HexBedrock[] Bedrock { get; }
        public HexBiome[] Biome { get; }

        // 홀수 줄을 반 칸 민 격자의 이웃 6개(동, 북동, 북서, 서, 남서, 남동) — 짝수 줄 / 홀수 줄
        private static readonly int[] EvenDx = { 1, 0, -1, -1, -1, 0 };
        private static readonly int[] OddDx = { 1, 1, 0, -1, 0, 1 };
        private static readonly int[] Dy = { 0, 1, 1, 0, -1, -1 };
        public const int NeighborCount = 6;

        public HexWorld(int seed, Settings settings)
        {
            Seed = seed;
            Config = settings ?? new Settings();
            int n = Count;
            Elevation = new double[n];
            Terrain = new HexTerrain[n];
            TemperatureC = new double[n];
            SeasonSwingC = new double[n];
            PrecipitationMm = new double[n];
            SeaDistance = new int[n];
            Downstream = new int[n];
            Accumulation = new double[n];
            River = new bool[n];
            Bedrock = new HexBedrock[n];
            Biome = new HexBiome[n];

            BuildElevation();
            BuildSeaDistance();
            BuildTemperature();
            BuildPrecipitation();
            BuildRivers();
            BuildBedrock();
            BuildBiomes();
        }

        public int Index(int x, int y) => y * Width + x;
        public int X(int tile) => tile % Width;
        public int Y(int tile) => tile / Width;
        public bool IsLand(int tile) => Terrain[tile] != HexTerrain.Sea;
        /// <summary>무리가 들어가 살 수 있는 타일인가 — 바다·높은 산·얼음은 들어가지 못한다.</summary>
        public bool IsEnterable(int tile) => Terrain[tile] == HexTerrain.Plain || Terrain[tile] == HexTerrain.Hill ? Biome[tile] != HexBiome.Ice : false;

        /// <summary>이웃 타일(방향 0 동, 1 북동, 2 북서, 3 서, 4 남서, 5 남동). 지도 밖이면 −1. 줄 번호는 위(북)로 갈수록 크다.</summary>
        public int Neighbor(int tile, int direction)
        {
            int x = X(tile);
            int y = Y(tile);
            int nx = x + ((y & 1) == 0 ? EvenDx[direction] : OddDx[direction]);
            int ny = y + Dy[direction];
            return nx < 0 || ny < 0 || nx >= Width || ny >= Height ? -1 : Index(nx, ny);
        }

        public bool AreNeighbors(int a, int b)
        {
            for (int d = 0; d < NeighborCount; d++)
            {
                if (Neighbor(a, d) == b)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>그 줄의 위도(도). 줄 0이 남쪽 끝이다.</summary>
        public double Latitude(int y)
        {
            double t = Height > 1 ? y / (double)(Height - 1) : 0.0;
            return Config.SouthLatitude + (Config.NorthLatitude - Config.SouthLatitude) * t;
        }

        /// <summary>
        /// 가뭄 변동 함수: (타일, 연도) → 그해 강수 배율(약 0.55~1.35). 이웃 타일끼리는 비슷한 값이 나온다 — 가뭄은 넓은 땅에 함께 든다.
        /// </summary>
        public double YearPrecipitationFactor(int tile, int year)
        {
            double broad = ValueNoise(X(tile) / 5.0 + year * 0.37, Y(tile) / 5.0 - year * 0.21, Seed ^ 0x5bd1e995);
            double local = Hash01(tile * 7919 + year * 104729, Seed ^ 0x27d4eb2f);
            return 0.55 + 0.6 * broad + 0.2 * local;
        }

        public bool IsDroughtYear(int tile, int year)
        {
            return YearPrecipitationFactor(tile, year) < Config.DroughtFactor;
        }

        /// <summary>지형 지도를 다시 만들 때 쓰는 시드: 세계 시드 + 타일 번호.</summary>
        public int RegionSeed(int tile)
        {
            unchecked
            {
                return (Seed * 73856093) ^ (tile * 19349663) ^ 0x1f3d5b79;
            }
        }

        /// <summary>
        /// 이 타일의 지형 지도에 넘길 기후 입력. 기준 타일(시작 타일)의 계절별 값에 두 타일의 연 강수 비율과 기온 차이를 입힌다 —
        /// 기준 타일은 기준 기후 그대로 나온다. 계절의 폭은 위도에 따라 벌어진다.
        /// </summary>
        public RegionClimate ToRegionClimate(int tile, RegionClimate baseClimate, int baseTile)
        {
            double[] precipitation = new double[RegionClimate.SeasonCount];
            double[] temperature = new double[RegionClimate.SeasonCount];
            double ratio = PrecipitationMm[tile] / Math.Max(1.0, PrecipitationMm[baseTile]);
            double shift = TemperatureC[tile] - TemperatureC[baseTile];
            double swing = SeasonSwingC[tile] / Math.Max(0.1, SeasonSwingC[baseTile]);
            double baseMean = 0.0;

            for (int i = 0; i < RegionClimate.SeasonCount; i++)
            {
                baseMean += baseClimate.TemperatureC[i] / RegionClimate.SeasonCount;
            }

            for (int i = 0; i < RegionClimate.SeasonCount; i++)
            {
                precipitation[i] = baseClimate.PrecipitationMm[i] * ratio;
                temperature[i] = baseMean + shift + (baseClimate.TemperatureC[i] - baseMean) * swing;
            }

            return new RegionClimate(precipitation, temperature);
        }

        /// <summary>연 강수와 연평균 기온이 주어진 값에 가장 가까운, 들어가 살 수 있는 타일. 없으면 −1.</summary>
        public int FindClosestClimate(double precipitationMm, double temperatureC)
        {
            int best = -1;
            double bestScore = double.MaxValue;

            for (int i = 0; i < Count; i++)
            {
                if (!IsEnterable(i))
                {
                    continue;
                }

                double dp = (PrecipitationMm[i] - precipitationMm) / Math.Max(1.0, precipitationMm);
                double dt = (TemperatureC[i] - temperatureC) / 10.0;
                double score = dp * dp + dt * dt;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }

        private void BuildElevation()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    double px = x + ((y & 1) == 0 ? 0.0 : 0.5);
                    double continent = Fractal(px / Config.ContinentScale, y / Config.ContinentScale, Seed, 3);
                    double ridges = Fractal(px / 3.0, y / 3.0, Seed ^ 0x3c6ef372, 2);
                    // 지도 가장자리는 바다 쪽으로 내린다(동·서 끝이 대륙으로 잘리지 않게)
                    double ex = Math.Min(x, Width - 1 - x) / (Width * 0.18);
                    double edge = Math.Min(1.0, ex);
                    double value = (0.72 * continent + 0.28 * ridges) * (0.55 + 0.45 * edge);
                    Elevation[Index(x, y)] = Math.Min(1.0, Math.Max(0.0, value * 1.25));
                }
            }

            for (int i = 0; i < Count; i++)
            {
                double e = Elevation[i];
                Terrain[i] = e < Config.SeaLevel ? HexTerrain.Sea
                    : e < Config.HillLevel ? HexTerrain.Plain
                    : e < Config.MountainLevel ? HexTerrain.Hill
                    : HexTerrain.Mountain;
            }
        }

        private void BuildSeaDistance()
        {
            Queue<int> queue = new Queue<int>();

            for (int i = 0; i < Count; i++)
            {
                SeaDistance[i] = Terrain[i] == HexTerrain.Sea ? 0 : int.MaxValue;

                if (Terrain[i] == HexTerrain.Sea)
                {
                    queue.Enqueue(i);
                }
            }

            while (queue.Count > 0)
            {
                int tile = queue.Dequeue();

                for (int d = 0; d < NeighborCount; d++)
                {
                    int next = Neighbor(tile, d);

                    if (next >= 0 && SeaDistance[next] > SeaDistance[tile] + 1)
                    {
                        SeaDistance[next] = SeaDistance[tile] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            for (int i = 0; i < Count; i++)
            {
                if (SeaDistance[i] == int.MaxValue)
                {
                    SeaDistance[i] = Width; // 바다가 하나도 없는 세계
                }
            }
        }

        private void BuildTemperature()
        {
            for (int i = 0; i < Count; i++)
            {
                double latitude = Latitude(Y(i));
                double above = Math.Max(0.0, Elevation[i] - Config.SeaLevel) / Math.Max(0.01, 1.0 - Config.SeaLevel);
                TemperatureC[i] = Config.EquatorTemperatureC - Config.TemperaturePerLatitude * latitude - Config.TemperatureLapse * above;
                SeasonSwingC[i] = 2.0 + 0.22 * latitude + 0.6 * Math.Min(6, SeaDistance[i]);
            }
        }

        private void BuildPrecipitation()
        {
            for (int i = 0; i < Count; i++)
            {
                double latitude = Latitude(Y(i));
                double byLatitude = Interpolate(Config.PrecipitationByLatitude, latitude / 15.0);
                double inland = Math.Max(Config.InlandDryingFloor, 1.0 - Config.InlandDryingPerTile * Math.Max(0, SeaDistance[i] - 1));
                double shadow = 1.0;

                // 바람: 위도 30도 아래는 동쪽에서(무역풍), 30~60도는 서쪽에서(편서풍), 그 위는 동쪽에서 분다
                int windFrom = latitude < 30.0 || latitude >= 60.0 ? 0 : 3;
                int walk = i;

                for (int step = 0; step < Config.RainShadowReach; step++)
                {
                    walk = Neighbor(walk, windFrom);

                    if (walk < 0)
                    {
                        break;
                    }

                    if (Terrain[walk] == HexTerrain.Mountain)
                    {
                        shadow = Config.RainShadowFactor;
                        break;
                    }
                }

                double relief = Terrain[i] == HexTerrain.Mountain ? 1.25 : Terrain[i] == HexTerrain.Hill ? 1.1 : 1.0;
                double jitter = 0.9 + 0.2 * Hash01(i, Seed ^ 0x165667b1);
                PrecipitationMm[i] = byLatitude * inland * shadow * relief * jitter;
            }
        }

        /// <summary>웅덩이 메우기(낮은 가장자리·바다에서부터 채워 올라감) → 흐름 방향 → 흐름 누적. 모든 땅의 물이 바다나 지도 밖으로 나간다.</summary>
        private void BuildRivers()
        {
            double[] filled = new double[Count];
            bool[] done = new bool[Count];
            List<int> order = new List<int>(Count);
            SortedSet<(double, int)> open = new SortedSet<(double, int)>();

            for (int i = 0; i < Count; i++)
            {
                Downstream[i] = -1;
                bool border = X(i) == 0 || Y(i) == 0 || X(i) == Width - 1 || Y(i) == Height - 1;

                if (Terrain[i] == HexTerrain.Sea || border)
                {
                    filled[i] = Elevation[i];
                    done[i] = true;
                    open.Add((filled[i], i));
                }
            }

            while (open.Count > 0)
            {
                (double level, int tile) = open.Min;
                open.Remove(open.Min);
                order.Add(tile);

                for (int d = 0; d < NeighborCount; d++)
                {
                    int next = Neighbor(tile, d);

                    if (next < 0 || done[next])
                    {
                        continue;
                    }

                    done[next] = true;
                    filled[next] = Math.Max(Elevation[next], level + 1e-6);
                    Downstream[next] = tile;
                    open.Add((filled[next], next));
                }
            }

            for (int i = 0; i < Count; i++)
            {
                Accumulation[i] = Terrain[i] == HexTerrain.Sea ? 0.0 : PrecipitationMm[i];
            }

            // 채워진 순서의 반대(높은 곳부터)로 아래 타일에 더한다
            for (int k = order.Count - 1; k >= 0; k--)
            {
                int tile = order[k];
                int down = Downstream[tile];

                if (down >= 0 && Terrain[tile] != HexTerrain.Sea)
                {
                    Accumulation[down] += Accumulation[tile];
                }
            }

            for (int i = 0; i < Count; i++)
            {
                River[i] = Terrain[i] != HexTerrain.Sea && Accumulation[i] >= Config.RiverAccumulationMm;
            }
        }

        private void BuildBedrock()
        {
            for (int i = 0; i < Count; i++)
            {
                double px = X(i) + ((Y(i) & 1) == 0 ? 0.0 : 0.5);
                double a = ValueNoise(px / 4.5, Y(i) / 4.5, Seed ^ 0x2545f491);
                double b = ValueNoise(px / 4.5 + 31.7, Y(i) / 4.5 - 12.3, Seed ^ 0x1b873593);
                Bedrock[i] = Terrain[i] == HexTerrain.Mountain && a > 0.55 ? HexBedrock.Volcanic
                    : a > 0.62 ? HexBedrock.Granite
                    : b > 0.58 ? HexBedrock.Limestone
                    : b < 0.3 && Terrain[i] != HexTerrain.Plain ? HexBedrock.Volcanic
                    : HexBedrock.Sedimentary;
            }
        }

        private void BuildBiomes()
        {
            for (int i = 0; i < Count; i++)
            {
                Biome[i] = Terrain[i] == HexTerrain.Sea ? HexBiome.Sea : Classify(TemperatureC[i], PrecipitationMm[i]);
            }
        }

        /// <summary>기온과 강수로 바이옴을 정한다.</summary>
        public static HexBiome Classify(double temperatureC, double precipitationMm)
        {
            if (temperatureC < -6.0)
            {
                return HexBiome.Ice;
            }

            if (temperatureC < 1.0)
            {
                return HexBiome.Tundra;
            }

            if (temperatureC < 7.0)
            {
                return precipitationMm < 250.0 ? HexBiome.Tundra : HexBiome.Taiga;
            }

            if (temperatureC < 18.0)
            {
                return precipitationMm < 300.0 ? HexBiome.Desert
                    : precipitationMm < 650.0 ? HexBiome.Grassland
                    : HexBiome.TemperateForest;
            }

            return precipitationMm < 350.0 ? HexBiome.Desert
                : precipitationMm < 900.0 ? HexBiome.Savanna
                : precipitationMm < 1700.0 ? HexBiome.TemperateForest
                : HexBiome.TropicalForest;
        }

        private static double Interpolate(double[] table, double position)
        {
            if (table == null || table.Length == 0)
            {
                return 0.0;
            }

            double p = Math.Min(table.Length - 1, Math.Max(0.0, position));
            int i = (int)Math.Floor(p);
            int j = Math.Min(table.Length - 1, i + 1);
            return table[i] + (table[j] - table[i]) * (p - i);
        }

        private static double Fractal(double x, double y, int seed, int octaves)
        {
            double sum = 0.0;
            double amplitude = 1.0;
            double total = 0.0;

            for (int o = 0; o < octaves; o++)
            {
                sum += amplitude * ValueNoise(x, y, seed + o * 1013);
                total += amplitude;
                amplitude *= 0.5;
                x *= 2.0;
                y *= 2.0;
            }

            return sum / total;
        }

        private static double ValueNoise(double x, double y, int seed)
        {
            int x0 = (int)Math.Floor(x);
            int y0 = (int)Math.Floor(y);
            double fx = x - x0;
            double fy = y - y0;
            fx = fx * fx * (3.0 - 2.0 * fx);
            fy = fy * fy * (3.0 - 2.0 * fy);
            double a = Hash01(x0 * 374761393 + y0 * 668265263, seed);
            double b = Hash01((x0 + 1) * 374761393 + y0 * 668265263, seed);
            double c = Hash01(x0 * 374761393 + (y0 + 1) * 668265263, seed);
            double d = Hash01((x0 + 1) * 374761393 + (y0 + 1) * 668265263, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static double Hash01(int value, int seed)
        {
            unchecked
            {
                uint h = (uint)value ^ (uint)seed;
                h ^= h >> 16;
                h *= 0x7feb352d;
                h ^= h >> 15;
                h *= 0x846ca68b;
                h ^= h >> 16;
                return h / 4294967296.0;
            }
        }
    }
}
