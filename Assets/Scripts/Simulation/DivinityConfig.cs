using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>신격(4.9)·권능·시련 확장(4.11) 튜닝 수치 한곳. **전부 임시값**(13장 "신격 상승 조건·신격별 해금, 권능 목록, 시련 목록·기한·보상" 미확정).</summary>
    [CreateAssetMenu(fileName = "DivinityConfig", menuName = "CivilizationSim/Config/Divinity & Trials")]
    public class DivinityConfig : ScriptableObject
    {
        [Header("신격 상승")]
        [Tooltip("정령: 넘긴 시련 수 + 믿음.")]
        [SerializeField, Min(0)] private int spiritTrials = 1;
        [SerializeField, Min(0)] private int spiritBelief = 40;
        [Tooltip("부족신: 넘긴 시련 수 + 믿음 내용 수 + 해석자가 있음.")]
        [SerializeField, Min(0)] private int tribalGodTrials = 3;
        [SerializeField, Min(0)] private int tribalGodBeliefContents = 6;

        [Header("권능")]
        [Tooltip("관문 시련을 넘기면 권능 후보 몇 개 중 하나를 고른다.")]
        [SerializeField, Range(2, 5)] private int powerChoices = 3;
        [SerializeField, Range(0f, 1f)] private float dreamCostReduction = 0.25f;
        [SerializeField, Min(0f)] private float possessionTimeBonus = 0.3f;
        [SerializeField, Min(0)] private int blessingDaysBonus = 2;
        [SerializeField, Min(1f)] private float oracleFocusBonus = 1.5f;
        [SerializeField, Min(0f)] private float beliefPerDayBonus = 0.5f;
        [Tooltip("부족신이 되면 가호 세기에 곱한다(4.9 '가호 강화').")]
        [SerializeField, Min(1f)] private float tribalGodBlessingMultiplier = 1.25f;

        [Header("시련")]
        [SerializeField, Min(1)] private int gateDays = 40;
        [SerializeField, Min(1)] private int crisisDays = 15;
        [SerializeField, Min(1)] private int choiceDays = 50;
        [SerializeField, Min(0)] private int gateReward = 20;
        [SerializeField, Min(0)] private int crisisReward = 15;
        [SerializeField, Min(0)] private int choiceReward = 15;
        [Tooltip("믿음·성향과 충돌하는 시련(잠금 방지 탈출구 3)은 어려운 만큼 보상이 크다.")]
        [SerializeField, Min(0)] private int againstNatureReward = 30;
        [SerializeField, Min(0)] private int failureLoss = 5;
        [Tooltip("굶주림이 이 날 수 이어지면 위기 시련이 생긴다.")]
        [SerializeField, Min(1)] private int crisisStarvingDays = 2;
        [SerializeField, Min(0)] private int diseaseMaxDeaths = 2;

        public int SpiritTrials => spiritTrials;
        public int SpiritBelief => spiritBelief;
        public int TribalGodTrials => tribalGodTrials;
        public int TribalGodBeliefContents => tribalGodBeliefContents;
        public int PowerChoices => powerChoices;
        public float DreamCostReduction => dreamCostReduction;
        public float PossessionTimeBonus => possessionTimeBonus;
        public int BlessingDaysBonus => blessingDaysBonus;
        public float OracleFocusBonus => oracleFocusBonus;
        public float BeliefPerDayBonus => beliefPerDayBonus;
        public float TribalGodBlessingMultiplier => tribalGodBlessingMultiplier;
        public int GateDays => gateDays;
        public int CrisisDays => crisisDays;
        public int ChoiceDays => choiceDays;
        public int GateReward => gateReward;
        public int CrisisReward => crisisReward;
        public int ChoiceReward => choiceReward;
        public int AgainstNatureReward => againstNatureReward;
        public int FailureLoss => failureLoss;
        public int CrisisStarvingDays => crisisStarvingDays;
        public int DiseaseMaxDeaths => diseaseMaxDeaths;
    }
}
