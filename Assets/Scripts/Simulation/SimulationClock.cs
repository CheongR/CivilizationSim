using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    public class SimulationClock : MonoBehaviour
    {
        [Tooltip("하루의 실제 길이(초). 날짜로 세는 것(식량 소비, 숙고, 위기, 시련)은 이 값에 따라 실제 시간이 늘어나고, " +
                 "Tick으로 도는 것(작업, 피로, 이동)은 그대로다 — 바꾸면 BehaviorConfig.gatherFoodWorkRequired(채집 난이도)도 같이 본다.")]
        [SerializeField, Min(0.1f)] private float realSecondsPerDay = 30f;
        [SerializeField] private bool runOnStart = true;
        [Tooltip("낮밤·계절 수치. 비어 있으면 계속 봄의 낮이다.")]
        [SerializeField] private TimeConfig timeConfig;

        private float elapsedDayTime;
        private bool isRunning;

        public int CurrentDay { get; private set; } = 1;
        public float DayProgress => Mathf.Clamp01(elapsedDayTime / realSecondsPerDay);
        public bool IsRunning => isRunning;
        public TimeConfig Config => timeConfig;

        private int SeasonsElapsed => timeConfig != null ? (CurrentDay - 1) / timeConfig.DaysPerSeason + (int)timeConfig.StartSeason : 0;

        public Season CurrentSeason => (Season)(SeasonsElapsed % SeasonText.Count);
        /// <summary>이번 계절의 며칠째인가(1부터).</summary>
        public int DayOfSeason => timeConfig != null ? (CurrentDay - 1) % timeConfig.DaysPerSeason + 1 : CurrentDay;
        /// <summary>몇 해째인가(1부터).</summary>
        public int Year => SeasonsElapsed / SeasonText.Count + 1;

        /// <summary>그날이 몇 해째인가(1부터) — <see cref="Year"/>와 같은 셈.</summary>
        public int YearOfDay(int day)
        {
            int seasons = timeConfig != null ? (Mathf.Max(1, day) - 1) / timeConfig.DaysPerSeason + (int)timeConfig.StartSeason : 0;
            return seasons / SeasonText.Count + 1;
        }
        /// <summary>지금 얼마나 밤인가(0 = 낮, 1 = 한밤).</summary>
        public float NightAmount => timeConfig != null ? timeConfig.GetNightAmount(DayProgress) : 0f;
        public bool IsNight => NightAmount >= 0.5f;
        /// <summary>밤(어두워지기 시작한 때부터 하루의 끝까지)인가. 사람의 밤 모임과 짐승의 활동 시간대가 이 기준을 쓴다.</summary>
        public bool IsNightPart => timeConfig != null && DayProgress >= timeConfig.NightStart;
        /// <summary>지금 시간대(낮 또는 밤)가 얼마나 지났는가(0~1). 낮이면 낮의 진행도, 밤이면 밤의 진행도.</summary>
        public float DayPartProgress
        {
            get
            {
                if (timeConfig == null)
                {
                    return DayProgress;
                }

                float start = timeConfig.NightStart;
                return DayProgress >= start ? Mathf.InverseLerp(start, 1f, DayProgress) : Mathf.InverseLerp(0f, start, DayProgress);
            }
        }

        public event Action<int> DayAdvanced;
        /// <summary>계절이 바뀜(새 계절). 그날의 DayAdvanced 뒤에 온다.</summary>
        public event Action<Season> SeasonChanged;

        private void Start()
        {
            isRunning = runOnStart;
        }

        private void Update()
        {
            if (!isRunning)
            {
                return;
            }

            elapsedDayTime += Time.deltaTime;

            while (elapsedDayTime >= realSecondsPerDay)
            {
                elapsedDayTime -= realSecondsPerDay;
                AdvanceDay();
            }
        }

        public void SetRunning(bool running)
        {
            isRunning = running;
        }

        public void ResetClock()
        {
            CurrentDay = 1;
            elapsedDayTime = 0f;
        }

        /// <summary>
        /// 날짜를 한꺼번에 넘긴다(시대 전환). 그 사이 날의 DayAdvanced·SeasonChanged는 부르지 않는다 —
        /// 건너뛴 시간의 계산은 부른 쪽(EraTransition)이 맡는다.
        /// </summary>
        public void JumpToDay(int day)
        {
            CurrentDay = Mathf.Max(CurrentDay, day);
            elapsedDayTime = 0f;
        }

        private void AdvanceDay()
        {
            Season before = CurrentSeason;
            CurrentDay++;
            Debug.Log($"[SimulationClock] Day advanced: {CurrentDay}");
            DayAdvanced?.Invoke(CurrentDay);

            if (CurrentSeason != before)
            {
                SeasonChanged?.Invoke(CurrentSeason);
            }
        }
    }
}
