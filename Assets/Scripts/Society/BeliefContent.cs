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
        private static int nextId = 1;

        /// <summary>이 믿음 내용 하나의 고유 id — 부족마다 따로 생긴 같은 정의의 믿음도 서로 다른 id를 가진다.</summary>
        public int Id;
        /// <summary>
        /// 이 믿음이 갈라져 나온 믿음의 id (계보, CLAUDE.md 3번 원칙 6 / 기획서 5.6). 흡수한 사람들이 가져온 믿음,
        /// 분열한 씨족이 가지고 간 믿음처럼 다른 믿음에서 이어진 것만 채우고, 사건에서 처음 생긴 믿음은 None.
        /// 나중에 소급할 수 없어 처음부터 기록한다 — 메아리·기원 추적은 이 사슬을 따라간다.
        /// </summary>
        public int ParentId = CivilizationSim.Core.SimulationIds.None;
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

        public BeliefContent(BeliefContentDefinition definition, int day, string reason, int parentId = CivilizationSim.Core.SimulationIds.None)
        {
            Id = nextId++;
            ParentId = parentId;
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
