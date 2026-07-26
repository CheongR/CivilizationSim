using System;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    public class SimulationClock : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float realSecondsPerDay = 5f;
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
