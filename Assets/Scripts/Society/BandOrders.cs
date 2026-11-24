using System;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 무리 명령 (3층 → 1층, 재설계 계획 3.4). 부족(<see cref="Tribe"/>)이 하나씩 갖는 데이터다 —
    /// 플레이어 부족은 화면(BandOrdersUI)이, 다른 부족은 기본값이 채운다. 사람 개인에게 내리는 명령은 여기에 두지 않는다.
    /// 명령은 무리의 목표와 비중만 정하고, 누가 무엇을 할지는 작업 AI의 점수가 정한다.
    /// </summary>
    [Serializable]
    public class BandOrders
    {
        public const int LeanMin = -2;
        public const int LeanMax = 2;
        public const int LeanSteps = LeanMax - LeanMin + 1;

        /// <summary>
        /// 의존: 사냥과 채집 가운데 어느 쪽에 기댈지. −2(채집에 기댄다) ~ 0(고르게) ~ +2(사냥에 기댄다).
        /// 일의 점수와 사냥패를 보내는 간격·사람 수에 쓰인다(값은 BehaviorConfig).
        /// </summary>
        public int HuntLean;

        /// <summary>땅에 손대기 — 불: 불을 놓으라고 정한 칸이 있는가. 사람이 가서 불을 놓으면 꺼진다.</summary>
        public bool HasFireTarget;
        public Vector2Int FireTarget;
        /// <summary>그 칸에 걸어 둔 불 놓기 작업의 ID(JobManager).</summary>
        public int FireJobId = -1;

        /// <summary>
        /// 땅에 손대기 — 개간: 나무·덤불을 베어 풀밭으로 열라고 정한 자리(가운데 칸)가 있는가. 그 둘레를 다 베면 꺼진다.
        /// 누가 벨지는 작업 AI가 정한다(BandOrderSystem이 벌목 작업을 걸어 둔다).
        /// </summary>
        public bool HasClearTarget;
        public Vector2Int ClearTarget;

        /// <summary>
        /// 살피기: 다음 정찰꾼을 보낼 방향(0 동, 1 북동, 2 북, 3 북서, 4 서, 5 남서, 6 남, 7 남동). −1이면 부족이 알아서 정한다.
        /// 정찰꾼이 그 방향으로 떠나면 −1로 돌아간다(한 번 쓰는 명령).
        /// </summary>
        public int ScoutDirection = -1;

        public static readonly string[] DirectionNames = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };

        /// <summary>HuntLean을 0~4의 칸 번호로 바꾼 값(Config의 5칸짜리 표를 읽을 때 쓴다).</summary>
        public int LeanIndex => Mathf.Clamp(HuntLean, LeanMin, LeanMax) - LeanMin;

        public void SetHuntLean(int lean)
        {
            HuntLean = Mathf.Clamp(lean, LeanMin, LeanMax);
        }

        /// <summary>화면에 보이는 말. 숫자는 보여 주지 않는다.</summary>
        public static string LeanName(int lean)
        {
            switch (Mathf.Clamp(lean, LeanMin, LeanMax))
            {
                case -2: return "채집에 기댄다";
                case -1: return "채집 쪽으로";
                case 1: return "사냥 쪽으로";
                case 2: return "사냥에 기댄다";
                default: return "고르게";
            }
        }
    }
}
