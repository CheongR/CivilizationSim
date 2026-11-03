using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Simulation
{
    /// <summary>
    /// 시간 속도 조절(구현 계획 1단계 "시간: 속도 조절 — 일시정지 / 1× / 2× / 3×", UIControls.md 1번 Space·1·2·3).
    /// <see cref="Time.timeScale"/> 하나로 날짜·이동·작업·동물·빙의를 함께 멈추고 빠르게 한다 —
    /// 0단계 점검에서 "일시정지가 날짜에만 걸리고 이동·작업은 계속 돈다"를 확인해서 SimulationClock.SetRunning 대신 이 방식으로 바꿨다.
    ///
    /// 카메라·UI 갱신 타이머는 멈춘 동안에도 움직여야 해서 Time.unscaledDeltaTime을 쓴다.
    /// 화면이 시간을 멈춰야 할 때(갈림길 결과, 게임 오버)는 <see cref="AddHold"/>/<see cref="RemoveHold"/> — 플레이어의 일시정지와 따로 센다.
    /// </summary>
    public class TimeControl : MonoBehaviour
    {
        public static readonly float[] Speeds = { 1f, 2f, 3f };

        [SerializeField, Range(0, 2)] private int speedIndex;

        private bool playerPaused;
        private readonly HashSet<string> holds = new HashSet<string>();

        public bool IsPaused => playerPaused || holds.Count > 0;
        public bool IsPlayerPaused => playerPaused;
        public bool IsHeld => holds.Count > 0;
        public float Speed => Speeds[speedIndex];
        public int SpeedIndex => speedIndex;

        private void OnEnable()
        {
            Apply();
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TogglePause();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                SetSpeed(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                SetSpeed(1);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                SetSpeed(2);
            }
        }

        public void TogglePause()
        {
            playerPaused = !playerPaused;
            Apply();
        }

        /// <summary>플레이어가 멈춘 것과 같은 멈춤 — Space나 속도 버튼으로 풀린다(긴급 이벤트가 쓴다).</summary>
        public void Pause()
        {
            playerPaused = true;
            Apply();
        }

        /// <summary>속도를 고르면 일시정지도 풀린다(UIControls.md 1번 — 숫자키는 "그 속도로 진행").</summary>
        public void SetSpeed(int index)
        {
            speedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);
            playerPaused = false;
            Apply();
        }

        public void AddHold(string key)
        {
            holds.Add(key);
            Apply();
        }

        public void RemoveHold(string key)
        {
            holds.Remove(key);
            Apply();
        }

        private void Apply()
        {
            Time.timeScale = IsPaused ? 0f : Speed;
        }
    }
}
