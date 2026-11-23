namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 한 곳의 자연 환경을 한 해 단위로 돌린다: 날씨(해마다의 강수 배율) → 물 수지(계절 4번) → 식생.
    /// Prerun은 시작 전 세계를 미리 돌린다(GameIntent.md 6장) — 물이 자리 잡고, 원래 식생이 정해지고, 지난 가뭄의 흔적이 남은 땅에서 출발한다.
    /// 구역별 풍부도(RegionZones)도 여기서 갖는다 — 계절이 흐르는 것(Zones.Grow)은 부르는 쪽(게임의 하루, 검증의 계절)이 돌린다. Unity를 참조하지 않는다.
    /// </summary>
    public sealed class RegionSimulation
    {
        public RegionCoreSettings Settings { get; }
        public RegionClimate Climate { get; }
        public RegionTerrain Terrain { get; }
        public RegionHydrology Hydrology { get; }
        public RegionWeather Weather { get; }
        public RegionVegetation Vegetation { get; }
        /// <summary>구역별 풍부도(식량·나무). 열매 자리는 사전 실행이 끝날 때 정한다.</summary>
        public RegionZones Zones { get; }
        /// <summary>구역별 동물 개체 수(R3). 사전 실행이 끝날 때 자리 잡는다. 계절이 흐르는 것(Fauna.Step)은 부르는 쪽이 돌린다.</summary>
        public RegionFauna Fauna { get; }
        /// <summary>다음에 돌릴 해(0부터). 사전 실행한 해도 센다.</summary>
        public int Year { get; private set; }

        private readonly int seed;

        public RegionSimulation(int width, int height, int seed, RegionCoreSettings settings, RegionClimate climate)
        {
            Settings = settings;
            Climate = climate;
            Terrain = new RegionTerrain(width, height, RegionTerrain.GenerateElevation(width, height, seed, settings), settings);
            Hydrology = new RegionHydrology(Terrain, settings);
            Weather = new RegionWeather(unchecked(seed * 7919 + 17), settings);
            Vegetation = new RegionVegetation(Terrain, settings);
            Zones = new RegionZones(Terrain, Vegetation, settings);
            Fauna = new RegionFauna(Terrain, Vegetation, Zones, settings);
            this.seed = seed;
        }

        /// <summary>
        /// 시작 전 사전 실행. 물이 자리 잡는 해 → 원래 식생을 정할 기준 기간 → 가뭄 흔적이 쌓이는 기간.
        /// 해 수는 RegionCoreSettings의 Vegetation*Years. 이미 원래 식생이 정해졌으면 아무것도 하지 않는다.
        /// </summary>
        public void Prerun()
        {
            if (Vegetation.Established)
            {
                return;
            }

            for (int y = 0; y < Settings.VegetationWarmupYears; y++)
            {
                StepWater(false); // 처음 물 상태(토양 절반)의 영향이 빠질 때까지는 식생에 적지 않는다
            }

            for (int y = 0; y < Settings.VegetationBaselineYears; y++)
            {
                StepWater(true);
                Vegetation.EndBaselineYear();
            }

            Vegetation.Establish(Hydrology);

            for (int y = 0; y < Settings.VegetationHistoryYears; y++)
            {
                StepYear();
            }

            Zones.BuildPatches(seed);
            Zones.Settle();
            Fauna.MarkDirty();
            Fauna.Settle(Settings.FaunaSettleYears);
        }

        /// <summary>떠났던 땅을 다시 만든 뒤, 떠날 때의 해로 맞춘다(그 해의 강수·가뭄이 같은 순서로 이어진다).</summary>
        public void RestoreYear(int year)
        {
            Year = year < 0 ? 0 : year;
        }

        /// <summary>한 해를 돌린다. 원래 식생이 정해진 뒤에만 식생이 움직인다.</summary>
        public void StepYear()
        {
            int year = Year;
            StepWater(Vegetation.Established);

            if (Vegetation.Established)
            {
                Vegetation.EndYear(year, Weather.IsDrought(year));
            }

            Zones.MarkDirty();
            Fauna.MarkDirty();
        }

        private void StepWater(bool recordVegetation)
        {
            double factor = Weather.PrecipitationFactor(Year);

            for (int season = 0; season < RegionClimate.SeasonCount; season++)
            {
                Hydrology.StepSeason(season, Climate, factor);

                if (recordVegetation)
                {
                    Vegetation.RecordSeason(season, Hydrology);
                }
            }

            Year++;
        }
    }
}
