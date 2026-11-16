using System;
using System.Collections.Generic;
using CivilizationSim.Core;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 숙고의 선택지 하나 (GameConcept.md 4.4). 점수 = 자연 점수(기본 + 성향 + 믿음 내용) + 플레이어의 기울기.
    /// 플레이어는 선택지를 고르지 못한다 — <see cref="Leans"/> 방향으로 기울일 뿐이다.
    /// </summary>
    public class DeliberationOption
    {
        public string Key;
        public string Label;
        public DeliberationLean Leans;
        public float BaseScore;
        /// <summary>이 선택을 지지하는 믿음 태그 — 부족이 이런 태그의 믿음을 강하게 믿을수록 자연 점수가 오른다.</summary>
        public BeliefTag BeliefTags;
        /// <summary>성향(0~100)/100에 곱해 자연 점수에 더한다.</summary>
        public float MilitancyWeight;
        public float CohesionWeight;
        public float TraditionWeight;
        /// <summary>정해졌을 때 일어나는 일.</summary>
        public Action<Tribe> OnChosen;
        /// <summary>사람을 고르는 숙고(계승)의 후보. 이 사람에게 꿈·가호가 가면 이 선택지가 기운다. 없으면 None.</summary>
        public int CandidateHumanId = SimulationIds.None;
        /// <summary>주제마다 다른 자연 점수(예: 계승 방식 — 힘/나이/징조). 매일 다시 센다.</summary>
        public Func<Tribe, float> ExtraScore;

        // 매일 다시 계산되는 값
        public float NaturalScore;
        public float Tilt;
        public float TotalScore => NaturalScore + Tilt;
    }

    /// <summary>
    /// 부족의 숙고 하나 — 사건이 일어나면 부족이 믿음·성향·지도자에 따라 기본 결정으로 기울고, 숙고 기간 동안 플레이어가 개입할 수 있다.
    /// 기간이 끝나면 부족이 정한다(DeliberationSystem). 플레이어가 선택지를 누르는 경로는 없다(3번 원칙 3).
    /// </summary>
    /// <summary>플레이어의 개입이 숙고를 기울인 순간의 정보 — 화면 연출(맵·숙고 창·알림)이 읽는다.</summary>
    public class DeliberationTiltInfo
    {
        /// <summary>무엇이 기울였나("○○은 용기의 꿈 이야기를 했다").</summary>
        public string Note;
        /// <summary>기울인 사람(꿈을 꾼 사람·가호를 받은 사람·신탁을 전한 해석자). 없으면 null.</summary>
        public Unit.Human Source;
        public Core.DivineInterventionType Via;
        /// <summary>기울인 뒤 앞선 선택지.</summary>
        public DeliberationOption Leading;
        /// <summary>앞선 선택지가 바뀌었는가(부족의 뜻이 돌아섬).</summary>
        public bool Flipped;
    }

    public class Deliberation
    {
        public int Id;
        /// <summary>주제 키(연대기 분류용). 예: "grain", "disease", "succession".</summary>
        public string Topic;
        public string Title;
        public string Description;
        public int TribeId;
        public int StartDay;
        public int EndDay;
        /// <summary>주제와 관련된 사람(계승 후보를 낳은 사건의 당사자 등). 없으면 None.</summary>
        public int SubjectHumanId = SimulationIds.None;
        public readonly List<DeliberationOption> Options = new List<DeliberationOption>();
        /// <summary>플레이어의 개입 기록(사람이 읽는 문장) — 결정 로그와 연대기에 남긴다.</summary>
        public readonly List<string> TiltNotes = new List<string>();
        /// <summary>true면 플레이어의 기울기까지 더한 1위가 그대로 정해진다(지도자 권위 판정 없음) — 지도자가 없는 숙고(계승)용.</summary>
        public bool TiltDecidesDirectly;

        public DeliberationOption GetLeading(bool naturalOnly)
        {
            DeliberationOption best = null;

            for (int i = 0; i < Options.Count; i++)
            {
                float score = naturalOnly ? Options[i].NaturalScore : Options[i].TotalScore;

                if (best == null || score > (naturalOnly ? best.NaturalScore : best.TotalScore))
                {
                    best = Options[i];
                }
            }

            return best;
        }

        public DeliberationOption Find(string key)
        {
            for (int i = 0; i < Options.Count; i++)
            {
                if (Options[i].Key == key)
                {
                    return Options[i];
                }
            }

            return null;
        }
    }
}
