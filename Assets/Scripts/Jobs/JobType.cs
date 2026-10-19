namespace CivilizationSim.Jobs
{
    public enum JobType
    {
        GatherFood,
        ChopWood,
        Build,
        Haul,
        Move,
        FoundSettlement,
        MineStone,
        MineOre,
        Farm,
        Hunt // v2 M0: 움직이는 동물을 쫓는다 — 대상은 Job.TargetAnimalId
    }
}
