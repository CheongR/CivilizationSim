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
        [Tooltip("플레이어 부족에 하루마다 들어오는 기본 믿음('플레이어 거점'의 기운). ⚠ 원문에 없는 값 — 믿음 내용이 하나도 없는 초반에 개입을 아예 못 하는 막힌 상태를 막는 임시 안전장치. 0이면 끈다.")]
        [SerializeField, Min(0f)] private float baseBeliefPerDay = 1f;

        [Header("함께 넘긴 위기 (4.6)")]
        [Tooltip("이 날 수 이상 굶주리다가 벗어나면 '함께 넘긴 위기'로 본다.")]
        [SerializeField, Min(1)] private int crisisMinStarvingDays = 3;
        [Tooltip("위기를 넘겼을 때 오르는 믿음.")]
        [SerializeField, Min(0f)] private float crisisOvercomeBelief = 10f;

        [Header("믿음 내용 목록 (M0 2~3개 — Assets/Config/Beliefs/)")]
        [SerializeField] private List<BeliefContentDefinition> definitions = new List<BeliefContentDefinition>();

        [Header("믿음 내용의 움직임 (2026-10-28)")]
        [Tooltip("충돌하는 믿음이 생기거나 확인될 때 상대 믿음이 잃는 강도(6.3 '충돌').")]
        [SerializeField, Min(0f)] private float conflictStrengthLoss = 15f;
        [Tooltip("하루마다 사람들의 '믿음 공유 깊이'가 오르는 양 x (부족 믿음 강도 합/100, 최대 1). 공유 깊이는 부족 믿음 강도 합을 넘지 못한다(6.3 '확산').")]
        [SerializeField, Min(0f)] private float spreadPerDay = 2f;
        [Tooltip("묶는 힘: 사람 한 명을 묶는 데 필요한 공통된 믿음(부족 범위 믿음 내용의 강도 합 × 평균 공유 깊이/100). " +
                 "공통된 믿음 / 인구가 이 값 이상이면 100%(6.3 '묶는 힘'). 모자라면 분열 압력. ⚠ 임시값(2026-10-30, 믿음 크기 기준에서 바꿈)")]
        [SerializeField, Min(0.1f)] private float bindingCommonBeliefPerPerson = 6f;
        [Tooltip("묶는 힘: 공통된 믿음 없이도 서로 얼굴을 알아 묶이는 사람 수. 이보다 큰 무리는 믿음이 있어야 묶인다. ⚠ 임시값(2026-10-30)")]
        [SerializeField, Min(0f)] private float bindingKinshipPeople = 8f;
        [Tooltip("식량이 인구 x 이 값 이상인 날이 PlentyDays 이어지면 '나누는 자가 존경받는다'.")]
        [SerializeField, Min(0f)] private float plentyFoodPerPerson = 4f;
        [SerializeField, Min(1)] private int plentyDays = 5;

        [Header("어긋난 개입 (4.2, 2026-10-30)")]
        [Tooltip("부족이 다른 짐승을 믿는데 그와 맞지 않는 짐승에 깃들 때 비용 배율. ⚠ 임시값")]
        [SerializeField, Min(1f)] private float mismatchCostMultiplier = 1.25f;
        [Tooltip("같은 경우의 효과 배율. ⚠ 임시값")]
        [SerializeField, Range(0.1f, 1f)] private float mismatchEffectMultiplier = 0.85f;

        public float MismatchCostMultiplier => mismatchCostMultiplier;
        public float MismatchEffectMultiplier => mismatchEffectMultiplier;
        public float StartingBelief => startingBelief;
        public float MaxBelief => maxBelief;
        public float BaseBeliefPerDay => baseBeliefPerDay;
        public int CrisisMinStarvingDays => crisisMinStarvingDays;
        public float CrisisOvercomeBelief => crisisOvercomeBelief;
        public IReadOnlyList<BeliefContentDefinition> Definitions => definitions;
        public float ConflictStrengthLoss => conflictStrengthLoss;
        public float SpreadPerDay => spreadPerDay;
        public float BindingCommonBeliefPerPerson => bindingCommonBeliefPerPerson;
        public float BindingKinshipPeople => bindingKinshipPeople;
        public float PlentyFoodPerPerson => plentyFoodPerPerson;
        public int PlentyDays => plentyDays;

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
        /// 이 계기 + 이 개입 태그로 생겨날 믿음 내용 — 같은 "플레이어가 이끈 사냥"이라도 새가 이끌었으면 새의 믿음,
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
