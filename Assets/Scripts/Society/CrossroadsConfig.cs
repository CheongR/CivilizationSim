using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>사회 체제 하나의 정의 — 무엇이 바탕 믿음이고, 어느 방향의 기울기를 받는가.</summary>
    [Serializable]
    public class SocialSystemDefinition
    {
        public SocialSystem system;
        [Tooltip("숙고 선택지 문장.")]
        public string label;
        [Tooltip("이 체제의 바탕이 되는 믿음의 계기(BeliefOrigin). 부족이 이 계기의 믿음을 강하게 믿을수록 길이 열리고 무거워진다.")]
        public List<BeliefOrigin> basisOrigins = new List<BeliefOrigin>();
        [Tooltip("잠긴 길을 보여 줄 때 쓰는 바탕 믿음 문장.")]
        public string basisText;
        public TraitAxis trait;
        public DeliberationLean leans;
        public bool requiresInterpreter;
    }

    /// <summary>
    /// 사회 체제 갈림길(필수 19, M1 종료 지점) 튜닝 수치 한곳. **전부 임시값**(6번 "부족 파트 종료 조건", "사회 체제 종류와 해금 조건" 미확정).
    /// </summary>
    [CreateAssetMenu(fileName = "CrossroadsConfig", menuName = "CivilizationSim/Config/Crossroads")]
    public class CrossroadsConfig : ScriptableObject
    {
        [Header("갈림길이 열리는 조건 (전부 만족)")]
        [Tooltip("식량 ≥ 인구 x 이 값인 날을 잉여로 본다.")]
        [SerializeField, Min(0f)] private float surplusFoodPerPerson = 3f;
        [Tooltip("잉여가 이 날 수만큼 이어져야 한다.")]
        [SerializeField, Min(1)] private int surplusDays = 10;
        [SerializeField, Min(0f)] private float leaderAuthority = 10f;
        [SerializeField, Min(1)] private int population = 12;
        [Tooltip("씨족을 넘어 공유되는 믿음 — 부족 범위 믿음 하나가 이 강도 이상.")]
        [SerializeField, Range(0f, 100f)] private float sharedBeliefStrength = 50f;
        [Tooltip("씨족을 넘어 공유되는 믿음 — 모든 씨족의 평균 믿음 공유 깊이가 이 값 이상.")]
        [SerializeField, Range(0f, 100f)] private float clanDepth = 30f;

        [Header("숙고")]
        [SerializeField, Min(1)] private int deliberationDays = 5;
        [Tooltip("바탕 믿음 강도가 이 이상이면 그 체제의 길이 열린다.")]
        [SerializeField, Range(0f, 100f)] private float basisUnlockStrength = 30f;
        [Tooltip("바탕 믿음이 없어도 연결 성향이 이 이상이면 길이 열린다.")]
        [SerializeField, Range(0, 100)] private int traitUnlock = 40;
        [Tooltip("자연 점수 = 1 + 바탕 믿음 강도 / BasisScoreDivisor + 성향 / 100.")]
        [SerializeField, Min(1f)] private float basisScoreDivisor = 50f;
        [Tooltip("정해진 체제의 연결 성향에 더하는 값.")]
        [SerializeField] private int chosenTraitBonus = 5;

        [Header("체제")]
        [SerializeField] private List<SocialSystemDefinition> systems = new List<SocialSystemDefinition>
        {
            new SocialSystemDefinition
            {
                system = SocialSystem.WarriorChiefdom, label = "가장 강한 자가 이끈다 (전사 추장제)",
                basisOrigins = new List<BeliefOrigin> { BeliefOrigin.SuccessionByStrength, BeliefOrigin.ConquestVictory },
                basisText = "강한 자가 다스린다", trait = TraitAxis.Militancy, leans = DeliberationLean.Aggressive | DeliberationLean.Bold,
            },
            new SocialSystemDefinition
            {
                system = SocialSystem.ClanConfederacy, label = "씨족들이 함께 정한다 (씨족 연합)",
                basisOrigins = new List<BeliefOrigin> { BeliefOrigin.ClanBond, BeliefOrigin.FirstDeath },
                basisText = "씨족은 피로 묶인다 / 죽은 자는 지켜본다", trait = TraitAxis.Cohesion, leans = DeliberationLean.Tradition | DeliberationLean.Peaceful,
            },
            new SocialSystemDefinition
            {
                system = SocialSystem.ElderCouncil, label = "나이 든 자들이 모여 정한다 (장로 회의)",
                basisOrigins = new List<BeliefOrigin> { BeliefOrigin.SuccessionByAge },
                basisText = "나이 든 자가 길을 안다", trait = TraitAxis.Tradition, leans = DeliberationLean.Cautious | DeliberationLean.Tradition,
            },
            new SocialSystemDefinition
            {
                system = SocialSystem.InterpreterRule, label = "신호를 읽는 자의 말을 따른다 (해석자 통치)",
                basisOrigins = new List<BeliefOrigin> { BeliefOrigin.InterpreterTrusted, BeliefOrigin.OracleFulfilled },
                basisText = "신호를 읽는 자가 길을 안다", trait = TraitAxis.None, leans = DeliberationLean.Cautious | DeliberationLean.Change,
                requiresInterpreter = true,
            },
        };

        public float SurplusFoodPerPerson => surplusFoodPerPerson;
        public int SurplusDays => surplusDays;
        public float LeaderAuthority => leaderAuthority;
        public int Population => population;
        public float SharedBeliefStrength => sharedBeliefStrength;
        public float ClanDepth => clanDepth;
        public int DeliberationDays => deliberationDays;
        public float BasisUnlockStrength => basisUnlockStrength;
        public int TraitUnlock => traitUnlock;
        public float BasisScoreDivisor => basisScoreDivisor;
        public int ChosenTraitBonus => chosenTraitBonus;
        public IReadOnlyList<SocialSystemDefinition> Systems => systems;
    }
}
