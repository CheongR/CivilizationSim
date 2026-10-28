namespace CivilizationSim.Society
{
    /// <summary>건물의 용도(목적). 4번 스펙: 거주지/창고/작업장 3종, 아트 변형 없음.</summary>
    public enum BuildingType
    {
        Residence,
        Warehouse,
        Workshop,
        Farm
    }

    /// <summary>연대기·알림에 쓰는 건물 이름.</summary>
    public static class BuildingTypeText
    {
        public static string Name(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Residence: return "거주지";
                case BuildingType.Warehouse: return "창고";
                case BuildingType.Workshop: return "작업장";
                case BuildingType.Farm: return "밭";
                default: return type.ToString();
            }
        }
    }
}
