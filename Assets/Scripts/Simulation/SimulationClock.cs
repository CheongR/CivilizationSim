using System;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    public class SimulationClock : MonoBehaviour
    {
        [Tooltip("하루의 실제 길이(초). 날짜로 세는 것(식량 소비, 숙고, 위기, 시련)은 이 값에 따라 실제 시간이 늘어나고, " +
                 "Tick으로 도는 것(작업, 피로, 이동)은 그대로다 — 바꾸면 BehaviorConfig.gatherFoodWorkRequired(채집 난이도)도 같이 본다.")]
        [SerializeField, Min(0.1f)] private float realSecondsPerDay = 15f;
        [SerializeField] private bool runOnStart = true;

        private float elapsedDayTime;
        private bool isRunning;

        public int CurrentDay { get; private set; } = 1;
        public float DayProgress => Mathf.Clamp01(elapsedDayTime / realSecondsPerDay);
        public bool IsRunning => isRunning;

        public event Action<int> DayAdvanced;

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
            CurrentDay++;
            Debug.Log($"[SimulationClock] Day advanced: {CurrentDay}");
            DayAdvanced?.Invoke(CurrentDay);
        }
    }
}
