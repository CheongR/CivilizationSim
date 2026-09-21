using System;

namespace CivilizationSim.Society
{
    /// <summary>재료 하나가 부품 하나에 쓰였을 때 드는 비용과 그 결과 스탯 (임시 밸런스 값).</summary>
    public struct BuildingMaterialStats
    {
        public int WoodCost;
        public int StoneCost;
        public int BuildWork;
        public int Durability;
        public int FireResistance;

        public BuildingMaterialStats(int woodCost, int stoneCost, int buildWork, int durability, int fireResistance)
        {
            WoodCost = woodCost;
            StoneCost = stoneCost;
            BuildWork = buildWork;
            Durability = durability;
            FireResistance = fireResistance;
        }
    }

    /// <summary>
    /// 재료별 스탯 표. Building이 부품 4개(기초/골조/벽/지붕)의 재료를 이 표에서 찾아
    /// 합산(비용/공사량)하거나 평균(내구도/화재저항)한다 — "부품 조합이 건물의 최종 성능을
    /// 만든다"는 설계(CLAUDE.md 5번 "건축 시스템") 그대로.
    ///
    /// 지금은 Wood 한 줄뿐이라 건물 3종의 비용/스탯이 전부 동일하다 — 재료가 하나뿐이므로
    /// 당연한 결과이며, 용도(BuildingType)별 차등은 아직 걸지 않았다. 재료가 늘어나거나
    /// 용도별 크기 차이를 넣고 싶어지면 이 표와 Building의 계산식만 건드리면 된다.
    /// </summary>
    public static class BuildingMaterialCatalog
    {
        public static BuildingMaterialStats GetStats(BuildingMaterial material)
        {
            switch (material)
            {
                case BuildingMaterial.Wood:
                    return new BuildingMaterialStats(woodCost: 5, stoneCost: 0, buildWork: 2, durability: 40, fireResistance: 10);
                default:
                    throw new ArgumentOutOfRangeException(nameof(material), material, "BuildingMaterialCatalog에 이 재료의 스탯이 없습니다.");
            }
        }
    }
}
