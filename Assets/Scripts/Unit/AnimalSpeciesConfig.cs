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
            },
            new AnimalSpecies
            {
                DisplayName = "늑대", Shape = AnimalShape.Wolf, Color = new Color(0.55f, 0.57f, 0.60f),
                TilesPerSecond = 1.4f, FleeSpeedMultiplier = 1f, PossessedTilesPerSecond = 3.2f,
                SightRadius = 7, FleeRadius = 0, WanderRadius = 8, Huntable = false, Meat = 0, CanFly = false,
            },
            new AnimalSpecies
            {
                DisplayName = "새", Shape = AnimalShape.Bird, Color = new Color(0.92f, 0.92f, 0.88f),
                // 빙의 중에도 평소 속도 — 사람은 움직임만 보고 알아챈다, 속도가 단서가 되면 안 된다(Docs/Design/SignPerception.md 1장)
                TilesPerSecond = 1.6f, FleeSpeedMultiplier = 1.5f, PossessedTilesPerSecond = 1.6f,
                SightRadius = 9, FleeRadius = 2, WanderRadius = 6, Huntable = false, Meat = 0, CanFly = true, LeadsPeople = true,
            },
        };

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
