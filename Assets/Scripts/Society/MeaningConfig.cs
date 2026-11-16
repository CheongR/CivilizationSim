using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 기대(S1)와 공 돌리기(S2)의 값 (MeaningSystem). 전부 임시값 — Docs/Progress.md 확인 목록.
    /// </summary>
    [CreateAssetMenu(fileName = "MeaningConfig", menuName = "CivilizationSim/Config/Meaning")]
    public class MeaningConfig : ScriptableObject
    {
        [Header("기대 (S1)")]
        [Tooltip("부족이 처음에 품는 기대(0 = 늘 나쁠 것이다, 1 = 늘 좋을 것이다).")]
        [SerializeField, Range(0f, 1f)] private float startHope = 0.5f;
        [Tooltip("일이 일어날 때마다 기대가 그 결과 쪽으로 움직이는 비율(× 그 일의 중요도).")]
        [SerializeField, Range(0f, 1f)] private float hopeLearnRate = 0.15f;

        [Header("공 돌리기 (S2)")]
        [Tooltip("기대와 어긋난 정도 × 중요도가 이 값을 넘는 일에만 까닭을 찾는다.")]
        [SerializeField, Range(0f, 1f)] private float surpriseThreshold = 0.3f;
        [Tooltip("해석 틀: 본 것의 종류(짐승·장소·죽은 이·사물)마다 까닭으로 삼기 쉬운 정도.")]
        [SerializeField] private float[] frameByKind = { 1f, 0.8f, 0.9f, 0.6f };
        [Tooltip("한 대상에 쌓인 공(또는 탓)이 이 값을 넘으면 부족이 그것을 입에 올리기 시작한다.")]
        [SerializeField, Min(0.1f)] private float formThreshold = 1.2f;
        [Tooltip("입에 올리기 시작할 때 부족의 믿음 자원에 더하는 값.")]
        [SerializeField, Min(0f)] private float beliefGainOnForm = 8f;
        [Tooltip("이미 입에 올린 대상에 다시 공이 돌아갈 때 더하는 믿음 자원.")]
        [SerializeField, Min(0f)] private float beliefGainOnConfirm = 2f;
        [Tooltip("플레이어가 관여한 일(빙의·꿈)도 이 경로로 공을 돌리는가. 끄면 그런 일은 알아차림(AwarenessSystem)만 다룬다.")]
        [SerializeField] private bool includeDivineOutcomes;
        [Tooltip("공이 돌아가지 않은 채 이 날수가 지나면 하루에 forgetPerDay씩 옅어진다.")]
        [SerializeField, Min(1)] private int forgetAfterDays = 30;
        [SerializeField, Min(0f)] private float forgetPerDay = 0.02f;

        public float StartHope => startHope;
        public float HopeLearnRate => hopeLearnRate;
        public float SurpriseThreshold => surpriseThreshold;
        public float FormThreshold => formThreshold;
        public float BeliefGainOnForm => beliefGainOnForm;
        public float BeliefGainOnConfirm => beliefGainOnConfirm;
        public bool IncludeDivineOutcomes => includeDivineOutcomes;
        public int ForgetAfterDays => forgetAfterDays;
        public float ForgetPerDay => forgetPerDay;

        public float Frame(int kind)
        {
            return frameByKind != null && kind >= 0 && kind < frameByKind.Length ? frameByKind[kind] : 1f;
        }
    }
}
