namespace CivilizationSim.Society
{
    /// <summary>
    /// 사회 체제 (추장사회 입구, CLAUDE.md 5번 "사회 체제 갈림길"). 체제는 그 사회가 **어떤 믿음 위에서 다스려지는가**다.
    /// ⚠ 임시 목록(6번 미확정) — 체제마다 바탕 믿음·연결 성향은 CrossroadsConfig에서 바꾼다. 체제의 실제 효과는 추장사회(구현 계획 6단계).
    /// </summary>
    public enum SocialSystem
    {
        None,
        WarriorChiefdom, // 전사 추장제 — "강한 자가 다스린다"
        ClanConfederacy, // 씨족 연합 — "씨족은 피로 묶인다", 조상
        ElderCouncil,    // 장로 회의 — "나이 든 자가 길을 안다"
        InterpreterRule, // 해석자 통치(후보) — "신호를 읽는 자가 길을 안다"
    }

    /// <summary>체제와 이어진 성향 축. 바탕 믿음이 없을 때 성향이 길을 연다.</summary>
    public enum TraitAxis
    {
        None,
        Militancy,
        Cohesion,
        Tradition,
    }

    public static class SocialSystemText
    {
        public static string Name(SocialSystem system)
        {
            switch (system)
            {
                case SocialSystem.WarriorChiefdom: return "전사 추장제";
                case SocialSystem.ClanConfederacy: return "씨족 연합";
                case SocialSystem.ElderCouncil: return "장로 회의";
                case SocialSystem.InterpreterRule: return "해석자 통치";
                default: return "없음";
            }
        }

        public static string Trait(TraitAxis axis)
        {
            switch (axis)
            {
                case TraitAxis.Militancy: return "무력";
                case TraitAxis.Cohesion: return "결속";
                case TraitAxis.Tradition: return "전통";
                default: return "";
            }
        }

        public static int TraitValue(Tribe tribe, TraitAxis axis)
        {
            switch (axis)
            {
                case TraitAxis.Militancy: return tribe.Militancy;
                case TraitAxis.Cohesion: return tribe.Cohesion;
                case TraitAxis.Tradition: return tribe.Tradition;
                default: return 0;
            }
        }
    }
}
