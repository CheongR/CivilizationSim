using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 공통된 믿음 튜닝 수치 한곳 (GameConcept.md 4.2, 4.6, 6.3). 믿음(자원)의 크기 규칙과,
    /// 이 세계에서 생겨날 수 있는 믿음 내용 목록(에셋)을 들고 있다. **전부 임시값**(13장 "믿음" 미확정).
    /// 2026-10-21: v2 1차 개정의 "신력"(GodConfig)을 대체 — 시작 30 / 상한 200 / 땅의 기운 1은 그대로 옮겼다.
    /// </summary>
    [CreateAssetMenu(fileName = "BeliefConfig", menuName = "CivilizationSim/Config/Belief")]
    public class BeliefConfig : ScriptableObject
    {
        [Header("믿음 (자원 — 문명이 함께 믿는 것의 크기)")]
        [Tooltip("부족이 생길 때의 믿음. '작은 부족이 공유하는 몇 가지 생각 정도'(4.2).")]
        [SerializeField, Min(0f)] private float startingBelief = 30f;
        [Tooltip("상한. 쌓아두기만 하는 플레이를 막는다.")]
        [SerializeField, Min(1f)] private float maxBelief = 200f;
        [Tooltip("플레이어 부족에 하루마다 들어오는 기본 믿음('신이 깃든 땅'의 기운). ⚠ 원문에 없는 값 — 믿음 내용이 하나도 없는 초반에 개입을 아예 못 하는 막힌 상태를 막는 임시 안전장치. 0이면 끈다.")]
        [SerializeField, Min(0f)] private float baseBeliefPerDay = 1f;

        [Header("함께 넘긴 위기 (4.6)")]
        [Tooltip("이 날 수 이상 굶주리다가 벗어나면 '함께 넘긴 위기'로 본다.")]
        [SerializeField, Min(1)] private int crisisMinStarvingDays = 3;
        [Tooltip("위기를 넘겼을 때 오르는 믿음.")]
        [SerializeField, Min(0f)] private float crisisOvercomeBelief = 10f;

        [Header("믿음 내용 목록 (M0 2~3개 — Assets/Config/Beliefs/)")]
        [SerializeField] private List<BeliefContentDefinition> definitions = new List<BeliefContentDefinition>();

        public float StartingBelief => startingBelief;
        public float MaxBelief => maxBelief;
        public float BaseBeliefPerDay => baseBeliefPerDay;
        public int CrisisMinStarvingDays => crisisMinStarvingDays;
        public float CrisisOvercomeBelief => crisisOvercomeBelief;
        public IReadOnlyList<BeliefContentDefinition> Definitions => definitions;

        /// <summary>이 계기로 생겨날 믿음 내용. 없으면 null.</summary>
        public BeliefContentDefinition FindByOrigin(BeliefOrigin origin)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null && definitions[i].Origin == origin)
                {
                    return definitions[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 이 계기 + 이 개입 태그로 생겨날 믿음 내용 — 같은 "신이 이끈 사냥"이라도 새가 이끌었으면 새의 믿음,
        /// 사슴 무리를 몰고 왔으면 사슴의 믿음(2026-10-21). 태그가 맞는 것이 없으면 null(아무 믿음도 생기지 않는다).
        /// </summary>
        public BeliefContentDefinition FindByOrigin(BeliefOrigin origin, BeliefTag interventionTags)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null && definitions[i].Origin == origin && definitions[i].Matches(interventionTags))
                {
                    return definitions[i];
                }
            }

            return null;
        }
    }
}
