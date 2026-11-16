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

        [Header("함께 본 일 (S3)")]
        [Tooltip("겪은 사람과 본 사람이 한 명 늘 때마다 쌓이는 값에 더하는 비율.")]
        [SerializeField, Min(0f)] private float witnessScalePerPerson = 0.15f;
        [Tooltip("사람 수로 커지는 배율의 상한.")]
        [SerializeField, Min(1f)] private float witnessMaxScale = 2f;

        [Header("규범 (S4)")]
        [Tooltip("입에 올린 길잡이 짐승(새)을 따라갈 점수에 더하는 값. 좋게 여기면 더하고 꺼리면 뺀다.")]
        [SerializeField, Min(0f)] private float normFollowWeight = 1.5f;

        [Header("의미 슬롯 — 죽은 이를 어디에 둘 것인가 (S8)")]
        [Tooltip("첫 죽음 뒤 답이 굳을 때까지의 날수.")]
        [SerializeField, Min(1)] private int slotDays = 6;
        [Tooltip("'터 곁에 묻는다'(믿음이 없어도 늘 있는 답)의 처음 지지도.")]
        [SerializeField, Min(0f)] private float practicalSupport = 1f;
        [Tooltip("땅에서 오는 답(물가·높은 곳·숲)의 처음 지지도 = base + 터 둘레에서 그 땅이 차지하는 비율 × perShare.")]
        [SerializeField, Min(0f)] private float environmentSupportBase = 0.5f;
        [SerializeField, Min(0f)] private float environmentSupportPerShare = 2f;
        [Tooltip("터 둘레에서 그 땅이 이 비율보다 적으면 그 답은 후보에 들지 않는다.")]
        [SerializeField, Range(0f, 1f)] private float environmentMinShare = 0.03f;
        [Tooltip("좋게 여기는 장소가 있을 때 '그 곁에 둔다'의 처음 지지도 = 이 값 + 그 장소에 쌓인 공.")]
        [SerializeField, Min(0f)] private float beliefSupportBase = 0.5f;
        [Tooltip("물음이 열려 있는 동안 장소에 돌아간 공이 그 답의 지지도에 더해지는 비율.")]
        [SerializeField, Min(0f)] private float slotOutcomeScale = 1.5f;
        [Tooltip("죽은 이를 둘 자리를 터에서 이 칸 수 안에서 찾는다. 터 둘레의 땅을 세는 반경이기도 하다.")]
        [SerializeField, Min(4)] private int funeralSearchRadius = 14;
        [Tooltip("자리는 터에서 적어도 이만큼 떨어진다.")]
        [SerializeField, Min(1)] private int groundMinDistance = 5;

        public float StartHope => startHope;
        public float HopeLearnRate => hopeLearnRate;
        public float SurpriseThreshold => surpriseThreshold;
        public float FormThreshold => formThreshold;
        public float BeliefGainOnForm => beliefGainOnForm;
        public float BeliefGainOnConfirm => beliefGainOnConfirm;
        public bool IncludeDivineOutcomes => includeDivineOutcomes;
        public int ForgetAfterDays => forgetAfterDays;
        public float ForgetPerDay => forgetPerDay;
        public float WitnessScalePerPerson => witnessScalePerPerson;
        public float WitnessMaxScale => witnessMaxScale;
        public float NormFollowWeight => normFollowWeight;
        public int SlotDays => slotDays;
        public float PracticalSupport => practicalSupport;
        public float EnvironmentSupportBase => environmentSupportBase;
        public float EnvironmentSupportPerShare => environmentSupportPerShare;
        public float EnvironmentMinShare => environmentMinShare;
        public float BeliefSupportBase => beliefSupportBase;
        public float SlotOutcomeScale => slotOutcomeScale;
        public int FuneralSearchRadius => funeralSearchRadius;
        public int GroundMinDistance => groundMinDistance;

        public float Frame(int kind)
        {
            return frameByKind != null && kind >= 0 && kind < frameByKind.Length ? frameByKind[kind] : 1f;
        }
    }
}
