using System;

namespace CivilizationSim.World
{
    /// <summary>
    /// 구역별 동물 개체 수 (재설계 계획 3.2·3.9 D "먹이사슬", R3). Unity를 참조하지 않는다.
    /// 구역(RegionZones와 같은 격자)마다 초식동물(사슴)과 포식자(늑대)의 수를 실수로 든다.
    ///
    /// 맞물림: 식생·계절·그해 수분 → 풀(RegionVegetation.Forage) → 초식동물의 상한 → 포식자의 상한.
    ///  - 초식동물의 상한 = 구역의 풀 × 영양 단계 효율 ÷ 한 마리가 한 계절에 드는 양.
    ///  - 봄에 늘고, 상한을 넘은 수는 굶어 죽고, 포식자와 사람의 사냥(RemoveHerbivores)이 덜어 낸다.
    ///  - 계절 이동: 먹을 것에 견줘 붐비는 구역에서 덜 붐비는 이웃 구역으로 옮겨 간다. 겨울에는 풀밭의 풀이 마르고
    ///    숲·덤불에 먹을 것이 남아서(ForageWinterByType) 여름에는 풀밭으로 퍼지고 겨울에는 숲·덤불로 모인다.
    ///  - 포식자의 상한 = 구역의 초식동물 ÷ PredatorNeedHerbivores. 초식동물이 많은 구역으로 옮겨 간다.
    ///  - 지도 가장자리 구역에는 지역 밖에서 조금씩 들어온다 — 사냥으로 비운 땅에 몇 해 뒤 돌아오는 길.
    ///
    /// 구역의 수는 지도에 숫자로 보여 주지 않는다(CLAUDE.md 3번 원칙 4). 화면에서는 AnimalManager가 이 수만큼 동물을 둔다.
    /// </summary>
    public sealed class RegionFauna
    {
        private const double Epsilon = 1e-9;

        private readonly RegionTerrain terrain;
        private readonly RegionVegetation vegetation;
        private readonly RegionZones zones;
        private readonly RegionCoreSettings settings;

        private readonly double[][] seasonForage;
        private readonly bool[] forageReady;
        private readonly double[] capacity;
        private readonly double[] predatorCapacity;
        private readonly double[] delta;
        private readonly bool[] isEdge;

        public int ZonesX => zones.ZonesX;
        public int ZonesY => zones.ZonesY;
        public int ZoneCount => zones.ZoneCount;
        /// <summary>구역마다 초식동물(사슴) 수.</summary>
        public double[] Herbivores { get; }
        /// <summary>구역마다 포식자(늑대) 수.</summary>
        public double[] Predators { get; }
        /// <summary>
        /// 구역 계산이 포식을 하는가. 플레이 중에는 화면의 늑대가 사슴을 잡고 그때마다 RemoveHerbivores가 불리므로 끈다.
        /// 건너뛰는 시간과 headless 검증에서는 켠다(기본).
        /// </summary>
        public bool PredationByField { get; set; } = true;
        /// <summary>자리 잡기(Settle)를 마쳤는가.</summary>
        public bool Settled { get; private set; }

        /// <summary>마지막 Step에서 굶어 죽은 초식동물 수(검증용 누적은 부르는 쪽이 한다).</summary>
        public double LastStarved { get; private set; }
        /// <summary>마지막 Step에서 포식자가 잡은 초식동물 수.</summary>
        public double LastPredated { get; private set; }

        public RegionFauna(RegionTerrain terrain, RegionVegetation vegetation, RegionZones zones, RegionCoreSettings settings)
        {
            this.terrain = terrain;
            this.vegetation = vegetation;
            this.zones = zones;
            this.settings = settings;
            int n = zones.ZoneCount;
            Herbivores = new double[n];
            Predators = new double[n];
            capacity = new double[n];
            predatorCapacity = new double[n];
            delta = new double[n];
            isEdge = new bool[n];
            seasonForage = new double[RegionClimate.SeasonCount][];
            forageReady = new bool[RegionClimate.SeasonCount];

            for (int s = 0; s < seasonForage.Length; s++)
            {
                seasonForage[s] = new double[n];
            }

            for (int z = 0; z < n; z++)
            {
                int x = z % zones.ZonesX;
                int y = z / zones.ZonesX;
                isEdge[z] = x == 0 || y == 0 || x == zones.ZonesX - 1 || y == zones.ZonesY - 1;
            }
        }

        /// <summary>식생이나 그해 수분이 바뀌었다(해 넘김·벌목·불) — 다음 계산 때 구역의 풀을 다시 읽는다.</summary>
        public void MarkDirty()
        {
            for (int s = 0; s < forageReady.Length; s++)
            {
                forageReady[s] = false;
            }
        }

        /// <summary>그 계절 이 구역이 먹여 살릴 수 있는 초식동물 수.</summary>
        public double HerbivoreCapacity(int zone, int seasonIndex)
        {
            return Forage(seasonIndex)[zone] * settings.TrophicEfficiency / Math.Max(Epsilon, settings.HerbivoreNeedPerSeason);
        }

        public double TotalHerbivores()
        {
            return Sum(Herbivores);
        }

        public double TotalPredators()
        {
            return Sum(Predators);
        }

        /// <summary>구역 사각형(구역 좌표 x0·y0에서 w×h) 안의 초식동물 수.</summary>
        public double HerbivoresIn(int x0, int y0, int w, int h)
        {
            return SumIn(Herbivores, x0, y0, w, h);
        }

        public double PredatorsIn(int x0, int y0, int w, int h)
        {
            return SumIn(Predators, x0, y0, w, h);
        }

        /// <summary>
        /// 시작할 때의 수를 정한다: 구역마다 겨울 상한에서 시작해 years해를 돌린다. 식생은 지금 상태 그대로 쓴다.
        /// </summary>
        public void Settle(int years, int stepsPerSeason = 10)
        {
            for (int z = 0; z < ZoneCount; z++)
            {
                Herbivores[z] = HerbivoreCapacity(z, settings.WinterSeasonIndex);
                Predators[z] = Herbivores[z] / Math.Max(1.0, settings.PredatorNeedHerbivores);
            }

            int steps = Math.Max(1, stepsPerSeason);

            for (int y = 0; y < years; y++)
            {
                for (int season = 0; season < RegionClimate.SeasonCount; season++)
                {
                    for (int k = 0; k < steps; k++)
                    {
                        Step(season, 1.0 / steps);
                    }
                }
            }

            Settled = true;
        }

        /// <summary>
        /// 시간이 흐른다. seasonFraction은 한 계절에 대한 비율(계절이 10일이면 하루에 0.1).
        /// 순서: 지역 밖에서 들어옴 → 봄의 번식 → 이웃 구역으로 옮김 → 포식 → 굶주림.
        /// </summary>
        public void Step(int seasonIndex, double seasonFraction)
        {
            double dt = Math.Max(0.0, seasonFraction);
            double[] forage = Forage(seasonIndex);
            double perForage = settings.TrophicEfficiency / Math.Max(Epsilon, settings.HerbivoreNeedPerSeason);
            double predatorNeed = Math.Max(1.0, settings.PredatorNeedHerbivores);
            bool spring = seasonIndex == 0;
            LastStarved = 0.0;
            LastPredated = 0.0;

            for (int z = 0; z < ZoneCount; z++)
            {
                capacity[z] = forage[z] * perForage;
                double k = capacity[z];
                double h = Herbivores[z];

                if (isEdge[z] && h < k)
                {
                    h = Math.Min(k, h + k * settings.FaunaEdgeInflow * dt);
                }

                if (spring && k > Epsilon && h < k)
                {
                    h += settings.HerbivoreBirthRate * dt * h * (1.0 - h / k);
                }

                Herbivores[z] = h;
            }

            Flow(Herbivores, capacity, settings.HerbivoreMobility * dt);

            for (int z = 0; z < ZoneCount; z++)
            {
                double h = Herbivores[z];
                double p = Predators[z];

                if (PredationByField && p > 0.0 && h > 0.0)
                {
                    double kills = Math.Min(h * 0.9, p * settings.PredatorKillsPerSeason * dt * h / (h + settings.PredatorPreyHalf));
                    h -= kills;
                    LastPredated += kills;
                }

                if (h > capacity[z])
                {
                    double starved = (h - capacity[z]) * (1.0 - Math.Pow(1.0 - Clamp01(settings.HerbivoreStarveRate), dt));
                    h -= starved;
                    LastStarved += starved;
                }

                Herbivores[z] = h;
                predatorCapacity[z] = h / predatorNeed;
            }

            for (int z = 0; z < ZoneCount; z++)
            {
                double k = predatorCapacity[z];
                double p = Predators[z];

                if (isEdge[z] && p < k)
                {
                    p = Math.Min(k, p + k * settings.FaunaEdgeInflow * dt);
                }

                if (spring && k > Epsilon && p < k)
                {
                    p += settings.PredatorBirthRate * dt * p * (1.0 - p / k);
                }

                Predators[z] = p;
            }

            Flow(Predators, predatorCapacity, settings.PredatorMobility * dt);

            for (int z = 0; z < ZoneCount; z++)
            {
                if (Predators[z] > predatorCapacity[z])
                {
                    Predators[z] -= (Predators[z] - predatorCapacity[z]) * (1.0 - Math.Pow(1.0 - Clamp01(settings.PredatorStarveRate), dt));
                }
            }

            Cap(Herbivores);
            Cap(Predators);
        }

        /// <summary>지역 전체의 수가 상한(FaunaMaxPerSpecies)을 넘으면 모든 구역에서 같은 비율로 줄인다.</summary>
        private void Cap(double[] values)
        {
            double max = settings.FaunaMaxPerSpecies;

            if (max <= 0.0)
            {
                return;
            }

            double total = Sum(values);

            if (total <= max)
            {
                return;
            }

            double scale = max / total;

            for (int z = 0; z < values.Length; z++)
            {
                values[z] *= scale;
            }
        }

        /// <summary>
        /// 사냥으로 초식동물을 덜어 낸다. 그 구역에 모자라면 둘레 구역(radius 구역까지)에서 가까운 순서로 덜어 낸다.
        /// 실제로 덜어 낸 수를 돌려준다.
        /// </summary>
        public double RemoveHerbivores(int zone, double amount, int radius = 2)
        {
            return Remove(Herbivores, zone, amount, radius);
        }

        public double RemovePredators(int zone, double amount, int radius = 2)
        {
            return Remove(Predators, zone, amount, radius);
        }

        private double Remove(double[] values, int zone, double amount, int radius)
        {
            if (zone < 0 || zone >= ZoneCount || amount <= 0.0)
            {
                return 0.0;
            }

            int cx = zone % ZonesX;
            int cy = zone / ZonesX;
            double left = amount;

            for (int ring = 0; ring <= radius && left > Epsilon; ring++)
            {
                double available = 0.0;

                for (int y = cy - ring; y <= cy + ring; y++)
                {
                    for (int x = cx - ring; x <= cx + ring; x++)
                    {
                        if (InRing(x, y, cx, cy, ring))
                        {
                            available += values[y * ZonesX + x];
                        }
                    }
                }

                if (available <= Epsilon)
                {
                    continue;
                }

                double share = Math.Min(1.0, left / available);

                for (int y = cy - ring; y <= cy + ring; y++)
                {
                    for (int x = cx - ring; x <= cx + ring; x++)
                    {
                        if (InRing(x, y, cx, cy, ring))
                        {
                            int z = y * ZonesX + x;
                            double taken = values[z] * share;
                            values[z] -= taken;
                            left -= taken;
                        }
                    }
                }
            }

            return amount - Math.Max(0.0, left);
        }

        private bool InRing(int x, int y, int cx, int cy, int ring)
        {
            return x >= 0 && y >= 0 && x < ZonesX && y < ZonesY && Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) == ring;
        }

        /// <summary>
        /// 이웃 구역(4방향) 사이의 이동. 구역 a·b 사이에 (수a × 상한b − 수b × 상한a) ÷ (상한a + 상한b)에 비례해 옮긴다 —
        /// 수 ÷ 상한이 같아지는 쪽으로 흐르고, 전체 수는 변하지 않는다. 상한이 0인 구역(물)에서는 모두 빠져나간다.
        /// </summary>
        private void Flow(double[] values, double[] cap, double rate)
        {
            if (rate <= 0.0)
            {
                return;
            }

            // 한 번에 옮기는 비율이 크면 흔들린다 — 이웃이 4개라 0.2 이하로 나눠 돌린다
            int substeps = Math.Max(1, (int)Math.Ceiling(rate / 0.2));
            double r = rate / substeps;

            for (int s = 0; s < substeps; s++)
            {
                Array.Clear(delta, 0, delta.Length);

                for (int y = 0; y < ZonesY; y++)
                {
                    for (int x = 0; x < ZonesX; x++)
                    {
                        int a = y * ZonesX + x;

                        if (x + 1 < ZonesX)
                        {
                            Exchange(values, cap, a, a + 1, r);
                        }

                        if (y + 1 < ZonesY)
                        {
                            Exchange(values, cap, a, a + ZonesX, r);
                        }
                    }
                }

                for (int z = 0; z < ZoneCount; z++)
                {
                    values[z] = Math.Max(0.0, values[z] + delta[z]);
                }
            }
        }

        private void Exchange(double[] values, double[] cap, int a, int b, double r)
        {
            double sum = cap[a] + cap[b];

            if (sum <= Epsilon)
            {
                return;
            }

            double moved = r * (values[a] * cap[b] - values[b] * cap[a]) / sum;
            delta[a] -= moved;
            delta[b] += moved;
        }

        private double[] Forage(int seasonIndex)
        {
            if (!forageReady[seasonIndex])
            {
                double[] sum = seasonForage[seasonIndex];
                Array.Clear(sum, 0, sum.Length);

                for (int i = 0; i < terrain.TileCount; i++)
                {
                    sum[zones.ZoneOf(i)] += vegetation.Forage(i, seasonIndex);
                }

                forageReady[seasonIndex] = true;
            }

            return seasonForage[seasonIndex];
        }

        private double SumIn(double[] values, int x0, int y0, int w, int h)
        {
            double sum = 0.0;

            for (int y = Math.Max(0, y0); y < Math.Min(ZonesY, y0 + h); y++)
            {
                for (int x = Math.Max(0, x0); x < Math.Min(ZonesX, x0 + w); x++)
                {
                    sum += values[y * ZonesX + x];
                }
            }

            return sum;
        }

        private static double Sum(double[] values)
        {
            double sum = 0.0;

            for (int i = 0; i < values.Length; i++)
            {
                sum += values[i];
            }

            return sum;
        }

        private static double Clamp01(double value)
        {
            return Math.Max(0.0, Math.Min(1.0, value));
        }
    }
}
