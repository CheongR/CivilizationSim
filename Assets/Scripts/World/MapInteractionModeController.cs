using UnityEngine;

namespace CivilizationSim.World
{
/// <summary>
/// 지금 왼쪽 클릭이 어떤 모드인지(<see cref="MapInteractionMode"/>)를 들고 있는 곳.
/// UnitSelector가 매 프레임 이 값을 읽어서 자기 차례인지 판단한다.
/// 지금은 Select 하나뿐이지만, M0 빙의 모드가 추가되면 이 값으로 클릭의 의미를 나눈다.
/// </summary>
public class MapInteractionModeController : MonoBehaviour
{
    [SerializeField] private MapInteractionMode mode = MapInteractionMode.Select;

    public MapInteractionMode Mode => mode;

    public void SetMode(MapInteractionMode newMode)
    {
        mode = newMode;
    }
}
}
