using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 계승 사건 (필수 26, GameConcept.md 4.13, 7.7). 지도자가 죽으면 바로 다음 사람이 잇지 않고, 부족이 **누구를 따를지 숙고**한다.
    /// 후보 = 씨족마다 가장 믿음받는 어른(신뢰 순, 최대 MaxCandidates). 계승 방식은 **믿음 내용**이 정한다 —
    /// "강한 자가 다스린다" → 힘(사냥·싸움 재능, 무력), "나이 든 자가 길을 안다" → 나이, "하늘이 징조로 다스릴 자를 고른다"·"하늘이 지도자를 택한다" → 징조(공유 깊이·이상한 경험).
    /// 그런 믿음이 없으면 신뢰. 씨족이 크면 그 씨족 후보가 유리하다.
    ///
    /// 플레이어는 계승자를 정할 수 없다 — 후보에게 꿈·가호를 내려 기울일 뿐이다(DeliberationSystem.TiltCandidate, BlessingSystem 후보 허용).
    /// 지도자가 없는 숙고라 권위 판정 없이 기울기까지 더한 1위가 된다(<see cref="Deliberation.TiltDecidesDirectly"/>).
    /// 결정되면 그 방식의 믿음이 생기거나 확인된다(첫 계승이 계승 방식을 굳힌다).
    /// </summary>
    public class SuccessionSystem : MonoBehaviour
    {
        [SerializeField] private ClanConfig config;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private LeadershipSystem leadershipSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private SimulationClock clock;
        [SerializeField] private SimulationManager simulationManager;

        private int Day => clock != null ? clock.CurrentDay : 1;

        private void Awake()
        {
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            leadershipSystem = leadershipSystem != null ? leadershipSystem : FindAnyObjectByType<LeadershipSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            simulationManager = simulationManager != null ? simulationManager : FindAnyObjectByType<SimulationManager>();
        }

        private void OnEnable()
        {
            if (leadershipSystem != null)
            {
                leadershipSystem.SuccessionHandler = StartSuccession;
                leadershipSystem.ChallengeHandler = StartChallenge;
            }
        }

        private void OnDisable()
        {
            if (leadershipSystem != null && leadershipSystem.SuccessionHandler == (System.Func<Tribe, Human, bool>)StartSuccession)
            {
                leadershipSystem.SuccessionHandler = null;
            }

            if (leadershipSystem != null && leadershipSystem.ChallengeHandler == (System.Func<Tribe, Human, Human, bool>)StartChallenge)
            {
                leadershipSystem.ChallengeHandler = null;
            }
        }

        private enum Method { Trust, Strength, Age, Omen }

        /// <summary>지도자가 죽었다 — 후보가 둘 이상이면 계승 숙고를 연다(true). 아니면 LeadershipSystem이 바로 세운다(false).</summary>
        private bool StartSuccession(Tribe tribe, Human dead)
        {
            if (config == null || deliberationSystem == null || dead.IsAlive)
            {
                return false; // 살아 있는 지도자의 교체는 도전 사건(StartChallenge)이 맡는다
            }

            List<Human> candidates = FindCandidates(tribe);

            if (candidates.Count < 2)
            {
                return false;
            }

            Method method = GetMethod(tribe, out string methodText);
            Deliberation deliberation = new Deliberation
            {
                Topic = "succession",
                Title = $"{dead.Name}의 뒤를 누가 잇는가",
                Description = $"{KoreanText.IGa(dead.Name)} 죽었다. {methodText}",
                SubjectHumanId = dead.Id,
                TiltDecidesDirectly = true,
            };

            for (int i = 0; i < candidates.Count; i++)
            {
                Human candidate = candidates[i];
                Clan clan = tribe.GetClan(candidate.ClanId);
                deliberation.Options.Add(new DeliberationOption
                {
                    Key = $"h{candidate.Id}",
                    Label = clan != null ? $"{candidate.Name} ({clan.Name})" : candidate.Name,
                    CandidateHumanId = candidate.Id,
                    BaseScore = 0f,
                    ExtraScore = t => Score(t, candidate, method),
                    OnChosen = t => Crown(t, candidate, dead, method),
                });
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.LeaderDied,
                $"{tribe.Name}의 지도자 {KoreanText.IGa(dead.Name)} 죽었다.", tribeId: tribe.Id, humanId: dead.Id));
            deliberationSystem.TryStart(tribe, deliberation, config.SuccessionDays);
            return true;
        }

        /// <summary>
        /// 도전 사건 (GameConcept.md 4.14 ① 경쟁자를 키운다). 신뢰가 지도자를 넘어선 사람이 나서면 부족이 누구를 따를지 숙고한다.
        /// 플레이어는 도전자(또는 지도자)에게 꿈·가호로 기울일 뿐이다. 판정 방식은 계승과 같은 믿음(힘·나이·징조·신뢰)이고, 지도자는 권위만큼 자리를 지키는 힘을 더 가진다.
        /// 지면 도전자 씨족에 불만이 쌓이고(추방·분열의 씨앗), 이기면 쫓겨난 지도자 씨족에 원한이 남는다. 새 지도자는 권위 없이 시작한다(권위는 사람의 것).
        /// </summary>
        private bool StartChallenge(Tribe tribe, Human leader, Human challenger)
        {
            if (config == null || deliberationSystem == null)
            {
                return false;
            }

            if (deliberationSystem.HasTopic(tribe, "challenge"))
            {
                return true; // 이미 도전 숙고 중
            }

            Method method = GetMethod(tribe, out string methodText);
            Deliberation deliberation = new Deliberation
            {
                Topic = "challenge",
                Title = $"{KoreanText.IGa(challenger.Name)} {KoreanText.EulReul(leader.Name)} 넘본다",
                Description = $"사람들 사이에서 {KoreanText.EulReul(challenger.Name)} 따르자는 말이 돈다. {methodText}",
                SubjectHumanId = challenger.Id,
                TiltDecidesDirectly = true, // 지도자가 당사자라 권위로 밀어붙이는 판정은 없다
            };

            deliberation.Options.Add(new DeliberationOption
            {
                Key = $"h{leader.Id}",
                Label = $"{KoreanText.EulReul(leader.Name)} 계속 따른다",
                CandidateHumanId = leader.Id,
                BaseScore = 0f,
                ExtraScore = t => Score(t, leader, method) + leader.Authority * config.IncumbentScorePerAuthority,
                OnChosen = t => ChallengeFailed(t, leader, challenger),
            });

            deliberation.Options.Add(new DeliberationOption
            {
                Key = $"h{challenger.Id}",
                Label = $"{KoreanText.EulReul(challenger.Name)} 따른다",
                CandidateHumanId = challenger.Id,
                BaseScore = 0f,
                ExtraScore = t => Score(t, challenger, method),
                OnChosen = t => ChallengeSucceeded(t, leader, challenger),
            });

            deliberationSystem.TryStart(tribe, deliberation, config.ChallengeDeliberationDays);
            return true;
        }

        private void ChallengeFailed(Tribe tribe, Human leader, Human challenger)
        {
            challenger.ChangeTrust(-config.FailedChallengeTrustLoss);
            Clan clan = tribe.GetClan(challenger.ClanId);
            Human current = leadershipSystem.GetLeader(tribe);

            if (clan != null && (current == null || current.ClanId != clan.Id))
            {
                clan.Discontent = Mathf.Min(100f, clan.Discontent + config.FailedChallengeDiscontent);
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.LeaderChallenged,
                $"사람들은 {KoreanText.EulReul(challenger.Name)} 두고 {KoreanText.EulReul(leader.Name)} 계속 따르기로 했다. {challenger.Name}의 사람들은 고개를 돌렸다.",
                tribeId: tribe.Id, humanId: challenger.Id, decision: "fail"));
        }

        private void ChallengeSucceeded(Tribe tribe, Human leader, Human challenger)
        {
            if (!challenger.IsAlive || !leader.IsAlive)
            {
                return; // 숙고 중 한쪽이 죽었다 — 계승 처리가 맡는다
            }

            Clan deposedClan = tribe.GetClan(leader.ClanId);

            if (deposedClan != null && deposedClan.Id != challenger.ClanId)
            {
                deposedClan.Discontent = Mathf.Min(100f, deposedClan.Discontent + config.DeposedClanDiscontent);
            }

            simulationManager?.RecordEvent(new SimulationEvent(Day, SimulationEventType.LeaderChallenged,
                $"{KoreanText.IGa(challenger.Name)} {KoreanText.EulReul(leader.Name)} 넘어섰다.", tribeId: tribe.Id, humanId: challenger.Id, decision: "success"));
            leadershipSystem.SetLeaderByChallenge(tribe, challenger, leader,
                $"사람들은 이제 {KoreanText.EulReul(leader.Name)} 두고 {KoreanText.EulReul(challenger.Name)} 따른다.");
        }

        private List<Human> FindCandidates(Tribe tribe)
        {
            // 씨족마다 가장 믿음받는 어른, 그다음 신뢰 순으로 채운다
            var adults = new List<Human>();
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (human.IsAlive && human.TribeId == tribe.Id && (populationGrowthSystem == null || !populationGrowthSystem.IsChild(human)))
                {
                    adults.Add(human);
                }
            }

            adults.Sort((a, b) => b.Trust.CompareTo(a.Trust));
            var result = new List<Human>();
            var clansSeen = new HashSet<int>();

            for (int i = 0; i < adults.Count && result.Count < config.MaxCandidates; i++)
            {
                if (clansSeen.Add(adults[i].ClanId))
                {
                    result.Add(adults[i]);
                }
            }

            for (int i = 0; i < adults.Count && result.Count < config.MaxCandidates; i++)
            {
                if (!result.Contains(adults[i]))
                {
                    result.Add(adults[i]);
                }
            }

            return result;
        }

        /// <summary>계승 방식 — 가장 강한 계승 관련 믿음이 정한다.</summary>
        private Method GetMethod(Tribe tribe, out string text)
        {
            float strength = Strength(tribe, BeliefOrigin.SuccessionByStrength);
            float age = Strength(tribe, BeliefOrigin.SuccessionByAge);
            float omen = Mathf.Max(Strength(tribe, BeliefOrigin.SuccessionByOmen), Strength(tribe, BeliefOrigin.BlessedLeaderSucceeded));

            if (strength <= 0f && age <= 0f && omen <= 0f)
            {
                text = "사람들은 가장 믿을 만한 사람을 찾는다.";
                return Method.Trust;
            }

            if (strength >= age && strength >= omen)
            {
                text = "\"강한 자가 다스린다\" — 사람들은 힘을 겨루게 한다.";
                return Method.Strength;
            }

            if (age >= omen)
            {
                text = "\"나이 든 자가 길을 안다\" — 사람들은 가장 오래 산 이를 본다.";
                return Method.Age;
            }

            text = "사람들은 하늘의 징조를 기다린다.";
            return Method.Omen;
        }

        private static float Strength(Tribe tribe, BeliefOrigin origin)
        {
            BeliefContent content = tribe.FindBeliefByOrigin(origin);
            return content != null ? content.Strength : 0f;
        }

        private float Score(Tribe tribe, Human candidate, Method method)
        {
            float score = candidate.Trust / 20f;
            Clan clan = tribe.GetClan(candidate.ClanId);

            if (clan != null && tribe.Population > 0)
            {
                score += 2f * CountClan(clan.Id) / tribe.Population; // 큰 씨족이 유리하다
            }

            switch (method)
            {
                case Method.Strength:
                    if (candidate.Talent == HumanTalent.Fighting || candidate.Talent == HumanTalent.Hunting)
                    {
                        score += 2f;
                    }

                    score += tribe.Militancy / 50f;
                    break;
                case Method.Age:
                    score += populationGrowthSystem != null ? populationGrowthSystem.GetAge(candidate) / 200f : 0f;
                    break;
                case Method.Omen:
                    score += candidate.Belief / 40f + candidate.StrangeExperience / 20f;
                    break;
            }

            return score;
        }

        private int CountClan(int clanId)
        {
            int count = 0;
            IReadOnlyList<Human> humans = humanManager.Humans;

            for (int i = 0; i < humans.Count; i++)
            {
                if (humans[i].IsAlive && humans[i].ClanId == clanId)
                {
                    count++;
                }
            }

            return count;
        }

        private void Crown(Tribe tribe, Human heir, Human dead, Method method)
        {
            if (!heir.IsAlive)
            {
                tribe.SuccessionPending = false; // 후보가 숙고 중 죽었다 — LeadershipSystem이 다음 날 신뢰 순으로 세운다
                return;
            }

            leadershipSystem.SetLeaderBySuccession(tribe, heir, dead, $"사람들은 {KoreanText.IGa(dead.Name)} 떠난 자리에 {KoreanText.EulReul(heir.Name)} 세웠다.");

            switch (method)
            {
                case Method.Strength:
                    beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.SuccessionByStrength, $"힘을 겨뤄 {KoreanText.IGa(heir.Name)} 이겼다", heir);
                    break;
                case Method.Age:
                    beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.SuccessionByAge, $"가장 오래 산 {KoreanText.IGa(heir.Name)} 뒤를 이었다", heir);
                    break;
                case Method.Omen:
                    beliefSystem?.BirthOrConfirm(tribe, BeliefOrigin.SuccessionByOmen, $"징조가 {KoreanText.EulReul(heir.Name)} 가리켰다", heir);
                    break;
                default:
                    // 첫 계승 — 무엇이 그를 세웠는지가 계승 방식의 믿음이 된다
                    beliefSystem?.BirthOrConfirm(tribe, FirstMethodOrigin(heir),
                        $"{KoreanText.IGa(dead.Name)} 죽은 뒤 사람들은 {KoreanText.EulReul(heir.Name)} 따랐다", heir);
                    break;
            }
        }

        /// <summary>계승 믿음이 없을 때 — 새 지도자가 어떤 사람인지가 첫 계승 방식이 된다(힘 있는 자 / 나이 든 자 / 징조를 받은 자).</summary>
        private BeliefOrigin FirstMethodOrigin(Human heir)
        {
            if (heir.HasBlessing || heir.StrangeExperience > 0)
            {
                return BeliefOrigin.SuccessionByOmen;
            }

            if (heir.Talent == HumanTalent.Fighting || heir.Talent == HumanTalent.Hunting)
            {
                return BeliefOrigin.SuccessionByStrength;
            }

            return populationGrowthSystem != null && populationGrowthSystem.GetAge(heir) > 400
                ? BeliefOrigin.SuccessionByAge
                : BeliefOrigin.SuccessionByStrength;
        }
    }
}
