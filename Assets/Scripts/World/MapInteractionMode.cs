namespace CivilizationSim.World
{
/// <summary>
/// 왼쪽 클릭 드래그가 지금 무슨 역할을 하는지. 기본은 Select(유닛 선택)이고,
/// 플레이어가 UI 버튼으로 DesignateWanderArea로 바꾸면 그동안만 배회 구역 지정으로 바뀐다.
/// </summary>
public enum MapInteractionMode
{
    Select,
    DesignateWanderArea,
    PlaceBuilding
}
}
