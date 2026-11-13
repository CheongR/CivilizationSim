using System;
using System.Collections.Generic;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.Unit
{
    /// <summary>동물 모양 — AnimalViewManager가 코드로 그릴 스프라이트를 고른다.</summary>
    public enum AnimalShape
    {
        Deer,
        Wolf,
        Bird,
    }

    /// <summary>이 종이 움직이는 때 (3계층 N5 활동 시간). 그 밖의 때는 쉰다.</summary>
    public enum AnimalActivePeriod
    {
        Always,
        Day,
        Night,
    }

    /// <summary>
    /// 동물 한 종의 데이터. M0 확정 사항 6번: 맵에 여러 종이 돌아다니고 플레이어가 그때그때 골라 빙의한다 —
    /// 종마다 용도가 달라야 고르는 의미가 있다(사슴 = 사냥꾼 유도, 늑대 = 빠른 이동·넓은 시야, 새 = 정찰).
    /// </summary>
    [Serializable]
    public class AnimalSpecies
    {
        public string DisplayName = "동물";
        public AnimalShape Shape = AnimalShape.Deer;
        public Color Color = Color.white;
        [Tooltip("평소 이동 속도(타일/초). 사람은 2.")]
        public float TilesPerSecond = 1.2f;
        [Tooltip("도망칠 때 속도 배율. 사람보다 느려야 사냥이 가능하다.")]
        public float FleeSpeedMultiplier = 1.3f;
        [Tooltip("빙의 중 이동 속도(타일/초).")]
        public float PossessedTilesPerSecond = 2.5f;
        [Tooltip("빙의 중 플레이어가 보는 시야 반경(타일).")]
        public int SightRadius = 5;
        [Tooltip("이 거리 안에 사람이 있으면 도망친다. 0이면 도망치지 않는다.")]
        public int FleeRadius = 4;
        [Tooltip("평소 무리 중심에서 이 반경 안을 돌아다닌다.")]
        public int WanderRadius = 4;
        public bool Huntable = true;
        [Tooltip("사냥당하면 부족 창고에 들어가는 고기(=야생 식량).")]
        public int Meat = 25;
        [Tooltip("물·산 위로도 움직일 수 있다(새).")]
        public bool CanFly;
        [Tooltip("플레이어가 빙의하면 사람이 알아채고 따라가는 길잡이(징조)인가. 2026-10-21 사용자 결정: 사슴이 아니라 새가 사슴이 있는 곳을 알려준다 — 새만 켠다.")]
        public bool LeadsPeople;
        [Tooltip("이 짐승에 깃들려면 필요한 신격(0 = 이름 없는 존재, 1 = 정령 …). 큰 짐승은 정령부터(4.9).")]
        public int MinDivinityRank;

        [Header("특이 개체 — 영묘한 짐승(흰 사슴·금빛 새·은빛 늑대). 비어 있으면 이 종에는 없다")]
        [Tooltip("특이 개체의 이름. 사람들이 부르는 이름이자 화면에 보이는 이름.")]
        public string SacredName = "";
        [Tooltip("특이 개체의 몸 색과 둘레 빛.")]
        public Color SacredColor = Color.white;
        [Tooltip("특이 개체는 사람이 이 거리(칸) 안에 오면 달아난다 — 사람이 보는 거리(GodConfig.sacredSightRadius)보다 커서 평소 활동으로는 마주치기 어렵다. 깃든 동안은 달아나지 않는다.")]
        public int SacredFleeRadius = 10;
        [Tooltip("특이 개체가 같은 종 무리에 섞여 사는가(흰 사슴·은빛 늑대). 켜면 따로 낳을 때 무리 전체를 낳고 그중 한 마리를 특이 개체로 삼는다.")]
        public bool SacredLivesInHerd;
        [Tooltip("특이 개체의 무리를 따로 낳을 때의 마릿수. 0이면 HerdSize. 혼자 사는 종(늑대 HerdSize 1)도 특이 개체는 무리로 살게 할 때 쓴다.")]
        public int SacredHerdSize;
        [Tooltip("특이 개체가 그 무리의 우두머리인가(은빛 늑대). 무리가 우두머리 곁을 따라다닌다.")]
        public bool SacredIsAlpha;

        [Header("생태 — 1층 N5 ⚠ 임시값. 자연 무리에만 적용되고 위기 무리는 빠진다")]
        [Tooltip("한 무리의 수. 봄에 이 수까지 늘어난다.")]
        public int HerdSize = 4;
        public AnimalActivePeriod Active = AnimalActivePeriod.Always;
        [Tooltip("잡아먹는 종. 비어 있으면 사냥하지 않는다.")]
        public AnimalShape[] Prey = new AnimalShape[0];
        [Tooltip("먹이를 쫓을 때 속도 배율.")]
        public float ChaseSpeedMultiplier = 1.3f;
        [Tooltip("한 무리가 먹이를 잡은 뒤 다시 사냥하기까지의 시간(초). 90초 = 6일.")]
        public float HuntIntervalSeconds = 90f;
        [Tooltip("사람에게 얼마나 위험한가(0~1). WorldVisualConfig.hostileMinDanger 이상이면 붉은 링과 이름표로 표시한다.")]
        [Range(0f, 1f)] public float Danger;
        [Tooltip("봄마다 한 무리에 늘어나는 수. HerdSize를 넘지 않는다.")]
        public int SpringBirths;

        /// <summary>이 종이 저 종을 잡아먹는가.</summary>
        public bool Eats(AnimalShape shape)
        {
            return Prey != null && Array.IndexOf(Prey, shape) >= 0;
        }

        /// <summary>
        /// 이 짐승에 깃드는 개입의 태그 — 모든 동물은 "동물", 사슴은 "사슴"·"사냥"도. 부족의 믿음 내용과 맞으면 싸고 강하다(4.2).
        /// ⚠ 종별 태그를 Config 칸 대신 모양(Shape)으로 정한다 — 종이 늘면 칸을 둔다.
        /// </summary>
        public BeliefTag BeliefTags
        {
            get
            {
                switch (Shape)
                {
                    case AnimalShape.Deer: return BeliefTag.Animal | BeliefTag.Deer | BeliefTag.Hunt;
                    case AnimalShape.Bird: return BeliefTag.Animal | BeliefTag.Bird;
                    case AnimalShape.Wolf: return BeliefTag.Animal | BeliefTag.Wolf;
                    default: return BeliefTag.Animal;
                }
            }
        }
    }

    /// <summary>
    /// 동물 종 목록 (7번 원칙: 튜닝 수치는 Config로). 값은 전부 임시값.
    /// 종 구성(사슴/늑대/새) 자체도 임시 — `Docs/Progress.md` "결정이 필요한 것".
    /// </summary>
    [CreateAssetMenu(fileName = "AnimalSpeciesConfig", menuName = "CivilizationSim/Config/Animal Species")]
    public class AnimalSpeciesConfig : ScriptableObject
    {
        [SerializeField] private List<AnimalSpecies> species = new List<AnimalSpecies>
        {
            new AnimalSpecies
            {
                DisplayName = "사슴", Shape = AnimalShape.Deer, Color = new Color(0.72f, 0.48f, 0.26f),
                TilesPerSecond = 1.0f, FleeSpeedMultiplier = 1.5f, PossessedTilesPerSecond = 2.4f,
                SightRadius = 5, FleeRadius = 4, WanderRadius = 4, Huntable = true, Meat = 25, CanFly = false,
                HerdSize = 4, Active = AnimalActivePeriod.Day, SpringBirths = 2,
            },
            new AnimalSpecies
            {
                DisplayName = "늑대", Shape = AnimalShape.Wolf, Color = new Color(0.55f, 0.57f, 0.60f),
                TilesPerSecond = 1.4f, FleeSpeedMultiplier = 1f, PossessedTilesPerSecond = 3.2f,
                SightRadius = 7, FleeRadius = 0, WanderRadius = 8, Huntable = false, Meat = 0, CanFly = false,
                HerdSize = 1, Active = AnimalActivePeriod.Night, Prey = new[] { AnimalShape.Deer }, Danger = 0.8f, ChaseSpeedMultiplier = 2f,
            },
            new AnimalSpecies
            {
                DisplayName = "새", Shape = AnimalShape.Bird, Color = new Color(0.92f, 0.92f, 0.88f),
                // 빙의 중에도 평소 속도 — 사람은 움직임만 보고 알아챈다, 속도가 단서가 되면 안 된다(Docs/Design/SignPerception.md 1장)
                TilesPerSecond = 1.6f, FleeSpeedMultiplier = 1.5f, PossessedTilesPerSecond = 1.6f,
                SightRadius = 9, FleeRadius = 2, WanderRadius = 6, Huntable = false, Meat = 0, CanFly = true, LeadsPeople = true,
                HerdSize = 1, Active = AnimalActivePeriod.Day,
            },
        };

        [Header("구역 개체 수를 화면에 옮기기 (재설계 계획 R3) ⚠ 임시값")]
        [Tooltip("초식동물(사슴)은 구역을 이 수 × 이 수개씩 묶어 묶음마다 무리 하나를 둔다. 구역 하나는 8칸. 지역 코어가 무리의 터를 고르면(RegionCoreSettings.FaunaGroundCount > 0) 터마다 무리 하나를 두고 이 값은 쓰지 않는다.")]
        [SerializeField, Min(1)] private int herbivoreBlockZones = 8;
        [Tooltip("포식자(늑대)의 묶음 크기(구역 수). 수가 적어서 넓게 묶는다.")]
        [SerializeField, Min(1)] private int predatorBlockZones = 16;
        [Tooltip("남은 마릿수를 묶음에 나눌 때, 지금 그 수만큼 살고 있는 묶음에 얹어 주는 점수(0~1). 클수록 짐승이 날마다 다른 묶음으로 옮겨 다니지 않는다.")]
        [SerializeField, Range(0f, 1f)] private float faunaCountDeadband = 0.3f;
        [Tooltip("플레이어가 빙의해 데려간 무리가 데려간 곳에 머무는 시간(초). 지나면 그 묶음에서 먹을 것이 많은 구역으로 돌아간다. 90초 = 3일.")]
        [SerializeField, Min(0f)] private float faunaHoldSeconds = 90f;
        [Tooltip("화면에 두는 동물 수의 상한(성능 보호). 넘으면 더 태어나지 않는다.")]
        [SerializeField, Min(0)] private int faunaMaxAnimals = 200;

        [Header("활동 시간대가 아닐 때 (낮에 사는 종의 밤, 밤에 사는 종의 낮) ⚠ 임시값")]
        [Tooltip("활동 시간대가 아닌 동안 가운데 이 비율만큼만 잔다(0~1). 나머지 시간에는 깨어서 조금씩 움직인다. 0이면 자지 않고 1이면 내내 잔다.")]
        [SerializeField, Range(0f, 1f)] private float offPeriodSleepShare = 0.4f;
        [Tooltip("활동 시간대가 아닐 때 깨어 있는 짐승이 판단 한 번에 새 목적지를 잡을 확률. 활동 시간대에는 0.35다 — 낮을수록 덜 움직인다.")]
        [SerializeField, Range(0f, 1f)] private float offPeriodMoveChance = 0.12f;
        [Tooltip("활동 시간대가 아닐 때 돌아다니는 범위(WanderRadius에 곱함).")]
        [SerializeField, Range(0.1f, 1f)] private float offPeriodWanderScale = 0.5f;

        public float OffPeriodSleepShare => offPeriodSleepShare;
        public float OffPeriodMoveChance => offPeriodMoveChance;
        public float OffPeriodWanderScale => offPeriodWanderScale;
        public int HerbivoreBlockZones => herbivoreBlockZones;
        public int PredatorBlockZones => predatorBlockZones;
        public float FaunaCountDeadband => faunaCountDeadband;
        public float FaunaHoldSeconds => faunaHoldSeconds;
        public int FaunaMaxAnimals => faunaMaxAnimals;

        public int Count => species.Count;

        public AnimalSpecies Get(int index)
        {
            return index >= 0 && index < species.Count ? species[index] : null;
        }

        /// <summary>모양으로 종 번호를 찾는다. 시나리오가 "사슴 무리"처럼 종을 지정할 때 쓴다. 없으면 -1.</summary>
        public int IndexOf(AnimalShape shape)
        {
            for (int i = 0; i < species.Count; i++)
            {
                if (species[i].Shape == shape)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
