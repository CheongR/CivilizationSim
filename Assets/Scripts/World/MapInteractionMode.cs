namespace CivilizationSim.World
{
/// <summary>
/// 왼쪽 클릭이 지금 무슨 역할을 하는지.
/// - Select: 유닛 선택(정보 보기·꿈 대상 지정). 기본값.
/// - Possess: 빙의할 동물 고르기(PossessionSystem). [빙의] 버튼을 누르면 들어가고, 고르거나 취소하면 Select로 돌아간다.
///
/// 2026-10-19 v2: 배회 구역 지정(DesignateWanderArea)과 건물 배치(PlaceBuilding) 모드는
/// "플레이어는 사람에게 직접 명령하지 않는다"(CLAUDE.md 3번 원칙 3)에 따라 제거했다.
/// </summary>
public enum MapInteractionMode
{
    Select,
    Possess
}
}
