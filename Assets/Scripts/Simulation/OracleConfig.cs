using System.Collections.Generic;
using CivilizationSim.Jobs;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 해석자·신탁·해석 튜닝 수치 한곳 (GameConcept.md 4.3, 4.5, 4.7). **전부 임시값**(13장 "해석 테이블, 신탁 상징 목록,
    /// 목소리형·징후형 해석 규칙 차이, 해석자 탄생 조건" 미확정).
    /// 해석 테이블(상징 두 개 → 뜻 후보와 기본 가중치)은 <see cref="GetCandidates"/>에 있다 — 표 하나라 코드에 두었다.
    /// </summary>
    [CreateAssetMenu(fileName = "OracleConfig", menuName = "CivilizationSim/Config/Oracle")]
    public class OracleConfig : ScriptableObject
    {
        [Header("해석자 탄생")]
        [Tooltip("부족이 믿는 내용이 이만큼 이상이면 '신호를 읽는 자'가 나타난다.")]
        [SerializeField, Min(1)] private int interpreterMinBeliefs = 2;
        [Tooltip("후보 점수에 더함: 숨은 재능 '신호 읽기'(뛰어남이면 2배).")]
        [SerializeField, Min(0f)] private float signReadingBonus = 30f;

        [Header("신탁")]
        [SerializeField, Min(0)] private int cost = 20;
        [Tooltip("숙고 중이면 해석된 뜻의 방향으로 이만큼 기울인다(세기를 곱함).")]
        [SerializeField, Min(0f)] private float deliberationTilt = 3f;
        [Tooltip("숙고와 무관하게, 해석된 뜻이 이 날 수 동안 부족 전체의 행동 점수에 얹힌다.")]
        [SerializeField, Min(1)] private int effectDays = 4;
        [SerializeField, Min(0f)] private float jobBonus = 1.5f;
        [Tooltip("식량 잉여(인구 x 이 값 이상)가 없으면 해석자를 먹여 살릴 여유가 없어 신탁이 약해진다(7.3).")]
        [SerializeField, Min(0f)] private float surplusFoodPerPerson = 3f;
        [SerializeField, Range(0f, 1f)] private float noSurplusStrength = 0.6f;

        [Header("해석")]
        [Tooltip("부족 믿음 내용의 태그가 뜻의 태그와 맞으면: 강도/100 x 이 값을 그 뜻의 가중치에 더한다.")]
        [SerializeField, Min(0f)] private float beliefWeight = 2f;
        [Tooltip("해석자 방식이 좋아하는 뜻에 더함 — 무당은 사람 사이의 뜻(견뎌라·함께하라), 점술가는 자연의 뜻(사냥하라·거두어라·멀리 찾아라).")]
        [SerializeField, Min(0f)] private float styleBonus = 0.5f;
        [Tooltip("'신호 읽기' 재능이 있는 해석자는 가장 그럴듯한 뜻을 더 자주 고른다(1위 가중치 배율).")]
        [SerializeField, Min(1f)] private float signReadingFocus = 1.6f;

        [Header("예언의 실현")]
        [Tooltip("'거두어라' — 효과 기간 동안 거둔 식량이 이만큼 이상이면 실현.")]
        [SerializeField, Min(1)] private int gatherFulfillFood = 20;
        [SerializeField, Min(0f)] private float fulfilledBelief = 6f;
        [SerializeField, Min(0f)] private float fulfilledTrust = 5f;
        [SerializeField, Min(0f)] private float failedBeliefLoss = 6f;
        [SerializeField, Min(0f)] private float failedTrustLoss = 5f;
        [SerializeField, Min(0f)] private float failedBeliefStrengthLoss = 10f;

        public int InterpreterMinBeliefs => interpreterMinBeliefs;
        public float SignReadingBonus => signReadingBonus;
        public int Cost => cost;
        public float DeliberationTilt => deliberationTilt;
        public int EffectDays => effectDays;
        public float JobBonus => jobBonus;
        public float SurplusFoodPerPerson => surplusFoodPerPerson;
        public float NoSurplusStrength => noSurplusStrength;
        public float BeliefWeight => beliefWeight;
        public float StyleBonus => styleBonus;
        public float SignReadingFocus => signReadingFocus;
        public int GatherFulfillFood => gatherFulfillFood;
        public float FulfilledBelief => fulfilledBelief;
        public float FulfilledTrust => fulfilledTrust;
        public float FailedBeliefLoss => failedBeliefLoss;
        public float FailedTrustLoss => failedTrustLoss;
        public float FailedBeliefStrengthLoss => failedBeliefStrengthLoss;

        /// <summary>
        /// 해석 테이블 — 상징 두 개(순서 무관) → 뜻 후보와 기본 가중치. ⚠ 임시안.
        /// 같은 상징 두 번은 그 상징 하나의 뜻을 강하게 읽는다.
        /// </summary>
        public static List<KeyValuePair<OracleIntent, float>> GetCandidates(OracleSymbol a, OracleSymbol b)
        {
            var list = new List<KeyValuePair<OracleIntent, float>>();

            void Add(OracleIntent intent, float weight) => list.Add(new KeyValuePair<OracleIntent, float>(intent, weight));

            bool Has(OracleSymbol s) => a == s || b == s;

            if (a == b)
            {
                switch (a)
                {
                    case OracleSymbol.Beast: Add(OracleIntent.Hunt, 3f); Add(OracleIntent.Seek, 1f); break;
                    case OracleSymbol.Fire: Add(OracleIntent.Fight, 3f); Add(OracleIntent.Unite, 1f); break;
                    case OracleSymbol.Water: Add(OracleIntent.Gather, 2f); Add(OracleIntent.Wait, 2f); break;
                    case OracleSymbol.Sky: Add(OracleIntent.Wait, 2f); Add(OracleIntent.Seek, 2f); break;
                }

                return list;
            }

            if (Has(OracleSymbol.Beast) && Has(OracleSymbol.Fire)) { Add(OracleIntent.Hunt, 2f); Add(OracleIntent.Fight, 2f); }
            else if (Has(OracleSymbol.Beast) && Has(OracleSymbol.Water)) { Add(OracleIntent.Hunt, 2f); Add(OracleIntent.Seek, 1f); Add(OracleIntent.Gather, 1f); }
            else if (Has(OracleSymbol.Beast) && Has(OracleSymbol.Sky)) { Add(OracleIntent.Seek, 2f); Add(OracleIntent.Hunt, 1.5f); }
            else if (Has(OracleSymbol.Fire) && Has(OracleSymbol.Water)) { Add(OracleIntent.Unite, 1.5f); Add(OracleIntent.Fight, 1f); Add(OracleIntent.Wait, 1f); }
            else if (Has(OracleSymbol.Fire) && Has(OracleSymbol.Sky)) { Add(OracleIntent.Fight, 1.5f); Add(OracleIntent.Seek, 1f); Add(OracleIntent.Unite, 0.5f); }
            else if (Has(OracleSymbol.Water) && Has(OracleSymbol.Sky)) { Add(OracleIntent.Wait, 2f); Add(OracleIntent.Gather, 2f); }

            return list;
        }

        /// <summary>해석된 뜻이 부족 전체에 얹는 행동 점수(효과 기간 동안).</summary>
        public float GetJobBonus(OracleIntent intent, JobType type)
        {
            switch (intent)
            {
                case OracleIntent.Hunt:
                case OracleIntent.Fight:
                    return type == JobType.Hunt ? jobBonus : 0f;
                case OracleIntent.Seek:
                    return type == JobType.Hunt || type == JobType.FollowSign ? jobBonus : 0f;
                case OracleIntent.Gather:
                    return type == JobType.GatherFood || type == JobType.Farm ? jobBonus : 0f;
                case OracleIntent.Unite:
                    return type == JobType.Build ? jobBonus : 0f;
                default:
                    return 0f; // 견뎌라 — 행동 점수에는 없다. 숙고를 신중 쪽으로 기울이고, 굶주림 없이 버티면 실현된다
            }
        }
    }
}
