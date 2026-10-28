using System;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>믿음 내용의 공유 범위 (GameConcept.md 6.3). M0는 부족 전체뿐 — 씨족·정착지 범위는 그 시스템이 생길 때.</summary>
    public enum BeliefScope
    {
        Tribe,
        Clan,
        Settlement,
    }

    /// <summary>
    /// 부족이 실제로 믿고 있는 믿음 내용 하나 — 정의(<see cref="BeliefContentDefinition"/>) + 이 부족에서의 상태.
    /// "믿음은 출처를 보여야 한다"(12장)라서 언제·왜 생겼는지를 함께 들고 있다.
    /// </summary>
    [Serializable]
    public class BeliefContent
    {
        public BeliefContentDefinition Definition;
        public float Strength;
        public BeliefScope Scope = BeliefScope.Tribe;
        /// <summary>공유 범위가 씨족이면 그 씨족(흡수한 사람들이 가져온 믿음 등). 아니면 None.</summary>
        public int ClanId = CivilizationSim.Core.SimulationIds.None;
        public int BornDay;
        /// <summary>생긴 이유 — 사람이 읽는 문장. 예: "아라가 사슴을 따라가 굶주린 부족에게 고기를 가져왔다"</summary>
        public string BornReason;
        public int LastConfirmedDay;
        public int ConfirmCount;

        public string Name => Definition != null ? Definition.DisplayName : "?";

        public BeliefContent(BeliefContentDefinition definition, int day, string reason)
        {
            Definition = definition;
            Strength = definition.InitialStrength;
            BornDay = day;
            LastConfirmedDay = day;
            BornReason = reason;
        }

        public void ChangeStrength(float delta)
        {
            Strength = Mathf.Clamp(Strength + delta, 0f, 100f);
        }

        /// <summary>강도에 비례해 1 → 정의의 비용 배율로 내려간 값.</summary>
        public float CostMultiplier => Mathf.Lerp(1f, Definition.MatchingCostMultiplier, Strength / 100f);

        /// <summary>강도에 비례해 1 → 정의의 효과 배율로 올라간 값.</summary>
        public float EffectMultiplier => Mathf.Lerp(1f, Definition.MatchingEffectMultiplier, Strength / 100f);
    }
}
