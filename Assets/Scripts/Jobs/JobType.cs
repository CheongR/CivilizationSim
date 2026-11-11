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
        Hunt, // v2 M0: 움직이는 동물을 쫓는다 — 대상은 Job.TargetAnimalId
        FollowSign, // 2026-10-21: 플레이어가 빙의한 짐승(징조)을 따라간다 — 대상은 Job.TargetAnimalId. 사냥감을 보면 Hunt로 바뀐다
        Rest, // 2026-10-30 1단계: 행동 점수 후보로만 쓴다(Job은 만들지 않음 — Human.Resting)
        Talk, // 밤 모임에서 모닥불 곁의 같은 부족 사람과 이야기한다(Job은 만들지 않음 — Human.TalkPartnerId). 소문이 이 길로 퍼진다
    }
}
