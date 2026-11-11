namespace CivilizationSim.Unit
{
    public enum HumanState
    {
        Idle,
        Wandering,
        SeekingFood,
        Moving,
        Eating,
        Gathering,
        ReturningToSettlement,
        WorkingJob,
        Resting,     // 정착지에서 쉬는 중 (1단계 피로·휴식, 2026-10-30)
        Talking      // 밤 모임에서 이야기하는 중
    }
}
