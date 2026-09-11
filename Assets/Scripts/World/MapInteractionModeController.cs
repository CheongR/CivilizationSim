using UnityEngine;

namespace CivilizationSim.World
{
/// <summary>
/// 지금 왼쪽 클릭 드래그가 "유닛 선택"인지 "배회 구역 지정"인지를 들고 있는 곳.
/// UnitSelector/WanderAreaDesignator가 매 프레임 이 값을 읽어서 자기 차례인지 판단하고,
/// MapModeToggleUI의 버튼이 SetMode로 이 값을 바꾼다.
/// </summary>
public class MapInteractionModeController : MonoBehaviour
{
    [SerializeField] private MapInteractionMode mode = MapInteractionMode.Select;

    public MapInteractionMode Mode => mode;

    public void SetMode(MapInteractionMode newMode)
    {
        mode = newMode;
    }

    public void ToggleWanderAreaMode()
    {
        mode = mode == MapInteractionMode.Select
            ? MapInteractionMode.DesignateWanderArea
            : MapInteractionMode.Select;
    }
}
}
