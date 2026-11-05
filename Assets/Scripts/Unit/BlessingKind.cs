namespace CivilizationSim.Unit
{
    /// <summary>
    /// 플레이어가 한 사람에게 내리는 가호의 종류 (GameConcept.md 4.3 "가호"). 능력을 기간 한정으로 올릴 뿐,
    /// 무엇을 할지는 그 사람이 정한다. 효과 수치는 Simulation/BlessingConfig.
    /// 지혜·언변은 결정(숙고)에 쓰이는 능력이라 부족의 숙고가 생길 때 추가한다.
    /// </summary>
    public enum BlessingKind
    {
        None,
        Valor,    // 용맹: 위험한 일(사냥)에 더 나서고, 더 멀리 있는 사냥감도 노린다
        Hunting,  // 사냥 솜씨: 오래 쫓아도 지치지 않고, 잡으면 고기를 더 얻는다
        Vitality, // 건강: 일을 더 빨리 하고, 굶주림을 덜 느낀다
    }

    public static class BlessingKindText
    {
        public static string DisplayName(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Valor: return "용맹";
                case BlessingKind.Hunting: return "사냥 솜씨";
                case BlessingKind.Vitality: return "건강";
                default: return "없음";
            }
        }

        /// <summary>플레이어가 가호를 고를 때 보는 효과 설명.</summary>
        public static string EffectHint(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Valor: return "사냥에 더 나서고, 먼 사냥감도 노린다";
                case BlessingKind.Hunting: return "오래 쫓고, 잡으면 고기를 더 얻는다";
                case BlessingKind.Vitality: return "일이 빨라지고, 굶주림을 덜 느낀다";
                default: return "";
            }
        }
    }
}
