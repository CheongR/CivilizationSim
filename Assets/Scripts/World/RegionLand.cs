using System;

namespace CivilizationSim.World
{
    /// <summary>지역 지도의 땅 종류. 지금은 디버그 지도와 검증에만 쓴다.</summary>
    public enum RegionLandClass
    {
        Other,
        River,
        Lake,
        Wetland,
        Floodplain,
        Hill,
    }

    /// <summary>쌓인 물 기록으로 땅을 나눈다 (GameIntent.md 7장 1단계 기준 4). Unity를 참조하지 않는다.</summary>
    public static class RegionLand
    {
        public static RegionLandClass Classify(int i, RegionTerrain terrain, RegionHydrology hydrology, RegionCoreSettings settings)
        {
            if (hydrology.IsLake(i))
            {
                return RegionLandClass.Lake;
            }

            if (terrain.IsRiver[i])
            {
                return RegionLandClass.River;
            }

            double seasons = Math.Max(1, hydrology.SeasonsRun);

            if (hydrology.WetSeasons[i] / seasons >= settings.WetlandFrequency)
            {
                return RegionLandClass.Wetland;
            }

            if (hydrology.FloodSeasons[i] / seasons >= settings.FloodplainFrequency)
            {
                return RegionLandClass.Floodplain;
            }

            return terrain.Hand[i] >= settings.HillHandMeters ? RegionLandClass.Hill : RegionLandClass.Other;
        }

        public static void CountClasses(RegionTerrain terrain, RegionHydrology hydrology, RegionCoreSettings settings,
            out int floodplain, out int wetland, out int lake, out int hill, out int river, out int other)
        {
            floodplain = wetland = lake = hill = river = other = 0;

            for (int i = 0; i < terrain.TileCount; i++)
            {
                switch (Classify(i, terrain, hydrology, settings))
                {
                    case RegionLandClass.Floodplain: floodplain++; break;
                    case RegionLandClass.Wetland: wetland++; break;
                    case RegionLandClass.Lake: lake++; break;
                    case RegionLandClass.Hill: hill++; break;
                    case RegionLandClass.River: river++; break;
                    default: other++; break;
                }
            }
        }
    }
}
