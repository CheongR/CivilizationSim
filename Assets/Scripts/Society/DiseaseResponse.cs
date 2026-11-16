using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 병이 돌 때 부족이 하는 숙고 (2층 — GameConcept.md 7.6). 병이 도는 것 자체(걸림·옮김·죽음)는 1층인 <see cref="DiseaseSystem"/>이 맡고,
    /// 이 컴포넌트는 그 신호(<see cref="DiseaseSystem.FellSick"/>)를 받아 숙고를 연다: 격리 / 의식 / 견딘다.
    /// 무엇을 택했는지가 믿음 내용이 되고, 택한 방침(<see cref="Tribe.DiseasePolicy"/>)만 1층이 읽는다.
    /// 이 컴포넌트가 없으면 병은 그대로 돌고 숙고만 열리지 않는다.
    /// </summary>
    public class DiseaseResponse : MonoBehaviour
    {
        [SerializeField] private DiseaseSystem diseaseSystem;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private OracleSystem oracleSystem;

        private void Awake()
        {
            diseaseSystem = diseaseSystem != null ? diseaseSystem : FindAnyObjectByType<DiseaseSystem>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
        }

        private void OnEnable()
        {
            if (diseaseSystem != null)
            {
                diseaseSystem.FellSick += HandleFellSick;
            }
        }

        private void OnDisable()
        {
            if (diseaseSystem != null)
            {
                diseaseSystem.FellSick -= HandleFellSick;
            }
        }

        private void HandleFellSick(Tribe tribe, Human person, bool newOutbreak)
        {
            if (newOutbreak && deliberationSystem != null && !deliberationSystem.HasTopic(tribe, "disease"))
            {
                deliberationSystem.TryStart(tribe, CreateDeliberation(), 2);
            }
        }

        private Deliberation CreateDeliberation()
        {
            Deliberation deliberation = new Deliberation
            {
                Topic = "disease",
                Title = "병이 돈다",
                Description = "열병이 돌기 시작했다. 앓는 이를 떼어 놓을 것인가, 의식으로 병을 쫓을 것인가, 견딜 것인가.",
            };

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "isolate",
                Label = "앓는 이를 떼어 놓는다",
                Leans = DeliberationLean.Cautious | DeliberationLean.Change,
                BaseScore = 1f,
                BeliefTags = BeliefTag.Sickness,
                OnChosen = t =>
                {
                    t.DiseasePolicy = DiseasePolicy.Isolate;
                    t.ChangeCohesion(-2);
                    beliefSystem?.BirthOrConfirm(t, BeliefOrigin.DiseaseIsolated, "앓는 이를 떼어 놓았다");
                },
            });

            // 의식은 병 관련 믿음이나 해석자가 있어야 힘을 얻는다(7.6)
            deliberation.Options.Add(new DeliberationOption
            {
                Key = "ritual",
                Label = "의식으로 병을 쫓는다",
                Leans = DeliberationLean.Tradition | DeliberationLean.Peaceful,
                BaseScore = 0.5f,
                BeliefTags = BeliefTag.Sickness | BeliefTag.Dream | BeliefTag.Ancestor,
                TraditionWeight = 1f,
                ExtraScore = t => oracleSystem != null && oracleSystem.GetInterpreter(t) != null ? 1f : 0f,
                OnChosen = t =>
                {
                    t.DiseasePolicy = DiseasePolicy.Ritual;

                    if (tribeManager != null && diseaseSystem != null && diseaseSystem.Config != null)
                    {
                        tribeManager.GetLeader(t)?.ChangeAuthority(-diseaseSystem.Config.RitualAuthorityCost);
                    }

                    oracleSystem?.GetInterpreter(t)?.ChangeTrust(2f);
                    beliefSystem?.BirthOrConfirm(t, BeliefOrigin.DiseaseRitual, "불을 피우고 병을 쫓는 의식을 올렸다");
                },
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = "endure",
                Label = "함께 견딘다",
                Leans = DeliberationLean.Peaceful | DeliberationLean.Cautious,
                BaseScore = 1.1f,
                BeliefTags = BeliefTag.Crisis | BeliefTag.Community,
                CohesionWeight = 1f,
                OnChosen = t =>
                {
                    t.DiseasePolicy = DiseasePolicy.Endure;
                    beliefSystem?.BirthOrConfirm(t, BeliefOrigin.DiseaseEndured, "앓는 이를 곁에 두고 함께 견뎠다");
                },
            });

            return deliberation;
        }
    }
}
