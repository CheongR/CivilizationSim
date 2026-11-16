using System;
using System.Collections.Generic;
using CivilizationSim.World;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 연 단위 함수 (1층, 재설계 계획 3.3). 사람 유닛 없이 무리 하나의 한 해를 계산한다 —
    /// 건너뛰는 시간(시대 전환)에 쓰고, 손에서 떠난 갈래·이웃 부족도 같은 함수를 쓸 수 있다.
    /// 터 둘레의 식물성 식량(식생에서)과 사슴(구역 개체 수에서)이 먹여 살릴 수 있는 사람 수를 정하고,
    /// 사람 수는 그 수를 향해 천천히 늘거나 준다. 사냥은 구역의 사슴을 실제로 줄이고, 나무는 터 가까운 숲·덤불부터 벤다 —
    /// 건너뛴 뒤의 지도에 사냥당한 터와 벤 자리가 남는다.
    /// 화면과 분리된 순수 C#이라 headless로 돌릴 수 있다. 값은 <see cref="Settings"/>(EraConfig가 채운다).
    /// </summary>
    public sealed class BandYearModel
    {
        [Serializable]
        public sealed class Settings
        {
            /// <summary>터에서 이 구역 수(8칸 단위) 안의 땅을 쓴다.</summary>
            public int ReachZones = 2;
            /// <summary>둘레에서 나는 식물성 식량 가운데 사람이 거두는 비율.</summary>
            public double GatherShare = 0.3;
            /// <summary>사냥패가 닿는 거리(구역 수). 터에서 이 안의 사슴을 잡는다.</summary>
            public int HuntReachZones = 6;
            /// <summary>의존 다섯 칸(채집에 기댄다 → 사냥에 기댄다)마다 한 해에 잡는 둘레 사슴의 비율.</summary>
            public double[] HuntShareByLean = { 0.03, 0.08, 0.15, 0.25, 0.4 };
            /// <summary>의존 다섯 칸마다 채집에 쓰는 힘(GatherShare에 곱한다).</summary>
            public double[] GatherEffortByLean = { 1.15, 1.08, 1.0, 0.9, 0.75 };
            /// <summary>사슴 한 마리의 고기(게임의 식량 단위).</summary>
            public double MeatPerAnimal = 30.0;
            /// <summary>한 사람이 한 해에 먹는 양(하루 1 × 한 해의 날수).</summary>
            public double FoodPerPersonYear = 40.0;
            /// <summary>먹을 것이 남을 때 한 해에 느는 비율(남는 만큼에 비례).</summary>
            public double GrowthRate = 0.05;
            /// <summary>먹을 것이 모자랄 때 한 해에 모자란 사람 가운데 줄어드는 비율.</summary>
            public double DeclineRate = 0.25;
            /// <summary>한 사람이 한 해에 베는 숲·덤불 칸의 수.</summary>
            public double CutTilesPerPersonYear = 0.25;
            /// <summary>벌목이 닿는 거리(칸).</summary>
            public int CutReachTiles = 14;
        }

        /// <summary>무리의 상태 — 한 해마다 바뀐다.</summary>
        public sealed class State
        {
            public double Population;
            public int SiteX;
            public int SiteY;
            /// <summary>의존(−2 ~ +2).</summary>
            public int HuntLean;
            /// <summary>지난 해에 터 둘레가 먹여 살릴 수 있던 사람 수.</summary>
            public double LastCapacity;
            public double LastHunted;
            public int LastCut;
            public double PeakPopulation;
            public double TotalHunted;
            public int TotalCut;
        }

        private readonly RegionSimulation region;
        private readonly Settings settings;
        private readonly List<int> cutOrder = new List<int>();
        private int cutOrderSiteX = int.MinValue;
        private int cutOrderSiteY = int.MinValue;

        public BandYearModel(RegionSimulation region, Settings settings)
        {
            this.region = region ?? throw new ArgumentNullException(nameof(region));
            this.settings = settings ?? new Settings();
        }

        /// <summary>터 둘레의 땅이 지금 식생·사슴으로 한 해에 먹여 살릴 수 있는 사람 수(사냥으로 사슴을 줄이지 않고 셈만 한다).</summary>
        public double Capacity(State state)
        {
            return (PlantFood(state) + HuntShare(state) * HerbivoresNear(state) * settings.MeatPerAnimal) / Math.Max(1.0, settings.FoodPerPersonYear);
        }

        /// <summary>
        /// 구역의 동물 개체 수를 한 해 돌린다(봄 번식·이동·포식·굶주림). 플레이 중에는 하루마다 도는 것을 건너뛰는 동안에는 여기서 돌린다.
        /// </summary>
        public static void StepFaunaYear(RegionSimulation region, int stepsPerSeason = 5)
        {
            int steps = Math.Max(1, stepsPerSeason);

            for (int season = 0; season < RegionClimate.SeasonCount; season++)
            {
                for (int k = 0; k < steps; k++)
                {
                    region.Fauna.Step(season, 1.0 / steps);
                }
            }
        }

        /// <summary>한 해를 보낸다. 지역 코어의 그해 계산(RegionSimulation.StepYear)이 끝난 뒤에 부른다.</summary>
        public void StepYear(State state)
        {
            if (state.Population <= 0.0)
            {
                state.LastCapacity = Capacity(state);
                state.LastHunted = 0.0;
                state.LastCut = 0;
                return;
            }

            double need = state.Population * settings.FoodPerPersonYear;
            double plant = PlantFood(state);

            // 사냥: 해마다 둘레 사슴의 정해진 비율(의존에 따라)을 잡는다. 먹을 만큼보다 더 잡지는 않는다
            double herd = HerbivoresNear(state);
            double wanted = need / Math.Max(1.0, settings.MeatPerAnimal);
            double hunted = Math.Min(herd * HuntShare(state), wanted);
            hunted = RemoveHerbivores(state, hunted);

            double food = plant + hunted * settings.MeatPerAnimal;
            double capacity = (plant + herd * HuntShare(state) * settings.MeatPerAnimal) / Math.Max(1.0, settings.FoodPerPersonYear);

            if (food >= need)
            {
                double room = Math.Max(0.0, capacity - state.Population) / Math.Max(1.0, capacity);
                state.Population += state.Population * settings.GrowthRate * room;
            }
            else
            {
                double fed = food / Math.Max(1.0, settings.FoodPerPersonYear);
                state.Population -= (state.Population - fed) * settings.DeclineRate;
            }

            if (state.Population < 1.5)
            {
                state.Population = 0.0; // 둘이 못 되면 터가 빈다
            }

            state.LastCapacity = capacity;
            state.LastHunted = hunted;
            state.TotalHunted += hunted;
            state.PeakPopulation = Math.Max(state.PeakPopulation, state.Population);
            state.LastCut = CutWood(state);
            state.TotalCut += state.LastCut;
        }

        private double HuntShare(State state)
        {
            return Pick(settings.HuntShareByLean, state.HuntLean, 0.15);
        }

        private static double Pick(double[] table, int lean, double fallback)
        {
            int index = Math.Min(BandOrders.LeanMax, Math.Max(BandOrders.LeanMin, lean)) - BandOrders.LeanMin;
            return table != null && index < table.Length ? table[index] : fallback;
        }

        private double PlantFood(State state)
        {
            RegionZones zones = region.Zones;
            int zx = Math.Min(zones.ZonesX - 1, Math.Max(0, state.SiteX / zones.ZoneSize));
            int zy = Math.Min(zones.ZonesY - 1, Math.Max(0, state.SiteY / zones.ZoneSize));
            double sum = 0.0;

            for (int y = Math.Max(0, zy - settings.ReachZones); y <= Math.Min(zones.ZonesY - 1, zy + settings.ReachZones); y++)
            {
                for (int x = Math.Max(0, zx - settings.ReachZones); x <= Math.Min(zones.ZonesX - 1, zx + settings.ReachZones); x++)
                {
                    sum += zones.NormalYearYield(y * zones.ZonesX + x);
                }
            }

            return sum * settings.GatherShare * Pick(settings.GatherEffortByLean, state.HuntLean, 1.0);
        }

        private double HerbivoresNear(State state)
        {
            int size = region.Zones.ZoneSize;
            int reach = settings.HuntReachZones * 2 + 1; // 구역 좌표
            int x0 = state.SiteX / size - settings.HuntReachZones;
            int y0 = state.SiteY / size - settings.HuntReachZones;
            return region.Fauna.HerbivoresIn(x0, y0, reach, reach);
        }

        private double RemoveHerbivores(State state, double amount)
        {
            if (amount <= 0.0)
            {
                return 0.0;
            }

            RegionZones zones = region.Zones;
            int zone = zones.ZoneAt(Math.Min(region.Terrain.Width - 1, Math.Max(0, state.SiteX)), Math.Min(region.Terrain.Height - 1, Math.Max(0, state.SiteY)));
            return region.Fauna.RemoveHerbivores(zone, amount, settings.HuntReachZones);
        }

        /// <summary>터 가까운 숲·덤불부터 사람 수만큼 벤다. 벤 칸은 풀밭이 되고 스스로 돌아온다(RegionVegetation).</summary>
        private int CutWood(State state)
        {
            int target = (int)Math.Floor(state.Population * settings.CutTilesPerPersonYear);

            if (target <= 0)
            {
                return 0;
            }

            EnsureCutOrder(state);
            RegionVegetation vegetation = region.Vegetation;
            int cut = 0;

            for (int i = 0; i < cutOrder.Count && cut < target; i++)
            {
                int tile = cutOrder[i];

                if (vegetation.Stage[tile] >= RegionVegetation.StageShrub && vegetation.Potential[tile] != RegionVegetationType.Water
                    && vegetation.Potential[tile] != RegionVegetationType.Marsh)
                {
                    vegetation.Cut(tile, region.Year);
                    cut++;
                }
            }

            if (cut > 0)
            {
                region.Zones.MarkDirty();
                region.Fauna.MarkDirty();
            }

            return cut;
        }

        private void EnsureCutOrder(State state)
        {
            if (cutOrderSiteX == state.SiteX && cutOrderSiteY == state.SiteY)
            {
                return;
            }

            cutOrderSiteX = state.SiteX;
            cutOrderSiteY = state.SiteY;
            cutOrder.Clear();
            int width = region.Terrain.Width;
            int height = region.Terrain.Height;
            int reach = settings.CutReachTiles;
            List<KeyValuePair<int, int>> byDistance = new List<KeyValuePair<int, int>>();

            for (int y = Math.Max(0, state.SiteY - reach); y <= Math.Min(height - 1, state.SiteY + reach); y++)
            {
                for (int x = Math.Max(0, state.SiteX - reach); x <= Math.Min(width - 1, state.SiteX + reach); x++)
                {
                    int dx = x - state.SiteX;
                    int dy = y - state.SiteY;
                    byDistance.Add(new KeyValuePair<int, int>(dx * dx + dy * dy, y * width + x));
                }
            }

            byDistance.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Value.CompareTo(b.Value));

            for (int i = 0; i < byDistance.Count; i++)
            {
                cutOrder.Add(byDistance[i].Value);
            }
        }
    }
}
