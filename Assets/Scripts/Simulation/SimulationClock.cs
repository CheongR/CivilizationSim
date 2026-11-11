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
        /// <summary>지금 얼마나 밤인가(0 = 낮, 1 = 한밤).</summary>
        public float NightAmount => timeConfig != null ? timeConfig.GetNightAmount(DayProgress) : 0f;
        public bool IsNight => NightAmount >= 0.5f;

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
