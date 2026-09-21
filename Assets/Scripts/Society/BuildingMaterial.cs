namespace CivilizationSim.Society
{
    /// <summary>
    /// 건물 부품(기초/골조/벽/지붕)에 쓸 수 있는 재료.
    /// 지금은 Wood 하나뿐이다 — 프로토타입 범위를 "목재만"으로 확정했기 때문(2026-09-22).
    /// 나중에 Stone/Mud/Clay/Brick 등을 추가할 때는 이 enum에 값만 늘리고
    /// BuildingMaterialCatalog에 스탯 한 줄만 추가하면 된다. Building.cs/BuildingManager.cs는
    /// 재료 종류가 늘어나도 손댈 필요가 없도록 설계했다.
    /// </summary>
    public enum BuildingMaterial
    {
        Wood
    }
}
