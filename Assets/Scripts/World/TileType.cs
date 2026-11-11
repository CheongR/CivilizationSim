namespace CivilizationSim.World
{
    // 값은 씬·에셋에 숫자로 저장될 수 있으므로 새 종류는 끝에만 더한다.
    public enum TileType
    {
        Plain,
        Forest,
        Hill,
        Mountain,
        Water,
        River,
        Coast,
        /// <summary>물이 자주 고이는 땅 (지역 코어 RegionLandClass.Wetland).</summary>
        Wetland,
        /// <summary>큰물 때 강이 넘치는 땅 (지역 코어 RegionLandClass.Floodplain).</summary>
        Floodplain,
        /// <summary>덤불 (지역 코어 식생 단계 2). 숲이 되기 전이거나, 숲이 될 만큼 젖지 않은 땅.</summary>
        Shrub
    }
}
