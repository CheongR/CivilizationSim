using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Society;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>신격 (GameConcept.md 4.9). M1 범위는 이름 없는 존재 → 정령 → 부족신(수호신·국가신은 M2 이후).</summary>
    public enum DivinityRank
    {
        Nameless,  // 이름 없는 존재 — 작은 짐승 빙의, 감정의 꿈
        Spirit,    // 정령 — 큰 짐승 빙의, 지도자 가호
        TribalGod, // 부족신 — 신탁, 가호 강화
    }

    /// <summary>권능 — 시련 보상으로 고르는 플레이어의 특성(4.9). 고른 것이 쌓여 플레이어의 성격이 된다.</summary>
    public enum DivinePower
    {
        GentleDreams,    // 꿈 비용 감소
        LongPossession,  // 빙의 시간 증가
        LastingBlessing, // 가호 지속 증가
        ClearSigns,      // 신탁 해석이 덜 흔들림
        DeepRoots,       // 믿음이 하루마다 조금 더 자람
    }

    public static class DivinityText
    {
        public static string Rank(DivinityRank rank)
        {
            switch (rank)
            {
                case DivinityRank.Spirit: return "정령";
                case DivinityRank.TribalGod: return "부족신";
                default: return "이름 없는 존재";
            }
        }

        public static string Power(DivinePower power)
        {
            switch (power)
            {
                case DivinePower.GentleDreams: return "잔잔한 꿈 — 꿈이 덜 든다";
                case DivinePower.LongPossession: return "오래 머무는 숨 — 빙의가 길어진다";
                case DivinePower.LastingBlessing: return "오래가는 손길 — 가호가 이틀 길어진다";
                case DivinePower.ClearSigns: return "또렷한 징조 — 신탁이 덜 흔들린다";
                case DivinePower.DeepRoots: return "깊은 뿌리 — 믿음이 날마다 조금 더 자란다";
                default: return power.ToString();
            }
        }
    }

    /// <summary>
    /// 신격과 권능 (4.9). 시련을 넘기고 믿음이 자라면 신격이 오른다 — 정령이 되면 큰 짐승 빙의와 지도자 가호, 부족신이 되면 신탁과 가호 강화가 열린다.
    /// 관문 시련을 넘기면 권능 후보 몇 개 중 하나를 고른다(플레이어가 고르는 것은 플레이어 자신의 성격이지 사람의 행동이 아니다 — 원칙 3과 무관).
    /// 각 시스템은 <see cref="Rank"/>/<see cref="HasPower"/>만 읽는다.
    /// </summary>
    public class DivinitySystem : MonoBehaviour
    {
        [SerializeField] private DivinityConfig config;
        [SerializeField] private GodManager godManager;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;
        [SerializeField] private int randomSeed = 9753;

        private readonly HashSet<DivinePower> powers = new HashSet<DivinePower>();
        private readonly List<DivinePower> offered = new List<DivinePower>();
        private System.Random random;
        private float rootsAccumulator;

        public DivinityRank Rank { get; private set; } = DivinityRank.Nameless;
        public int TrialsSucceeded { get; private set; }
        public IReadOnlyList<DivinePower> OfferedPowers => offered;
        public IEnumerable<DivinePower> Powers => powers;
        public DivinityConfig Config => config;

        public event Action<DivinityRank> RankUp;
        public event Action PowersOffered;
        public event Action<DivinePower> PowerChosen;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
            random = new System.Random(randomSeed);
        }

        private void OnEnable()
        {
            if (clock != null) clock.DayAdvanced += HandleDayAdvanced;
            if (trialSystem != null) trialSystem.TrialSucceeded += HandleFirstTrial;
        }

        private void OnDisable()
        {
            if (clock != null) clock.DayAdvanced -= HandleDayAdvanced;
            if (trialSystem != null) trialSystem.TrialSucceeded -= HandleFirstTrial;
        }

        public bool AtLeast(DivinityRank rank) => Rank >= rank;
        public bool HasPower(DivinePower power) => powers.Contains(power);

        private void HandleFirstTrial()
        {
            ReportTrialSucceeded(gate: true);
        }

        /// <summary>시련을 넘김 — 관문이면 권능 후보를 내놓는다. 신격은 하루마다 다시 본다.</summary>
        public void ReportTrialSucceeded(bool gate)
        {
            TrialsSucceeded++;

            if (gate)
            {
                OfferPowers();
            }

            CheckRank();
        }

        private void OfferPowers()
        {
            if (config == null)
            {
                return;
            }

            offered.Clear();
            var pool = new List<DivinePower>();

            foreach (DivinePower power in Enum.GetValues(typeof(DivinePower)))
            {
                if (!powers.Contains(power))
                {
                    pool.Add(power);
                }
            }

            while (offered.Count < config.PowerChoices && pool.Count > 0)
            {
                int index = random.Next(pool.Count);
                offered.Add(pool[index]);
                pool.RemoveAt(index);
            }

            if (offered.Count > 0)
            {
                PowersOffered?.Invoke();
            }
        }

        public bool ChoosePower(DivinePower power)
        {
            if (!offered.Contains(power))
            {
                return false;
            }

            powers.Add(power);
            offered.Clear();
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.PowerChosen,
                $"당신은 새 힘을 얻었다 — {DivinityText.Power(power)}.", interpretation: power.ToString()));
            PowerChosen?.Invoke(power);
            return true;
        }

        private void HandleDayAdvanced(int day)
        {
            CheckRank();

            if (config != null && HasPower(DivinePower.DeepRoots))
            {
                rootsAccumulator += config.BeliefPerDayBonus;
                int whole = Mathf.FloorToInt(rootsAccumulator);

                if (whole > 0)
                {
                    godManager?.AddBelief(whole);
                    rootsAccumulator -= whole;
                }
            }
        }

        private void CheckRank()
        {
            if (config == null || godManager == null)
            {
                return;
            }

            Tribe tribe = godManager.PlayerTribe;

            if (Rank == DivinityRank.Nameless && TrialsSucceeded >= config.SpiritTrials && godManager.Belief >= config.SpiritBelief)
            {
                SetRank(DivinityRank.Spirit, "사람들 곁을 맴돌던 무언가가 형체를 얻었다. 당신은 정령이 되었다.");
            }
            else if (Rank == DivinityRank.Spirit && TrialsSucceeded >= config.TribalGodTrials && tribe != null
                && tribe.BeliefContents.Count >= config.TribalGodBeliefContents && oracleSystem != null && oracleSystem.GetInterpreter(tribe) != null)
            {
                SetRank(DivinityRank.TribalGod, "신호를 읽는 자가 당신의 뜻을 전하기 시작했다. 당신은 부족신이 되었다.");
            }
        }

        private void SetRank(DivinityRank rank, string message)
        {
            Rank = rank;
            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.RankUp, message, interpretation: DivinityText.Rank(rank)));
            RankUp?.Invoke(rank);
        }
    }
}
