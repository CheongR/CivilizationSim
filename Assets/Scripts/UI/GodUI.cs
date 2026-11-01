using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Jobs;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
    /// <summary>
    /// M0 신의 UI 한 묶음 (GameConcept.md 11장 "UI": 개입 바·시련 목록·공통된 믿음 창·연출).
    /// - 아래 가운데: 개입 바 [빙의] [꿈] + 상태 안내 한 줄
    /// - 개입 바 위: 꿈 고르기 창(감정 4종) — 부족민 한 명을 선택한 상태에서 [꿈]을 누르면 열린다
    /// - 오른쪽 위: 지금 시련(제목, 남은 날), 그 아래 공통된 믿음 창(믿음 내용·강도·생긴 날과 이유 — "믿음은 출처를 보여야 한다")
    /// - 위 가운데: 큰 순간 알림(꿈을 꾸었다, 이상한 일, 알아차림, 시련 결과) — 몇 초 뒤 사라진다
    ///
    /// SimulationHud/UnitInfoUI와 같은 방식으로 화면 전체를 덮는 빈 RectTransform 하나만 있으면 되고,
    /// 나머지는 코드로 만든다. 빈 영역은 Image가 없어 마우스 클릭을 막지 않는다.
    /// M0 임시 UI — 키 배치·최종 레이아웃은 미확정(UIControls.md v2 반영 항목).
    /// </summary>
    public class GodUI : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private DreamSystem dreamSystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private UnitSelector unitSelector;
        [SerializeField] private HumanManager humanManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private LeadershipSystem leadershipSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private BuildingPlannerSystem buildingPlannerSystem;
        [SerializeField] private BlessingSystem blessingSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private FigureSystem figureSystem;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private SplitSystem splitSystem;
        [SerializeField] private DivinitySystem divinitySystem;
        [SerializeField] private TrialBoardSystem trialBoardSystem;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private JobManager jobManager;
        [SerializeField] private JobAssignmentSystem jobAssignmentSystem;
        [SerializeField, Min(1f)] private float bannerSeconds = 5f;

        /// <summary>아래 가운데 개입 바(신의 권능)의 높이. 꿈·가호·신탁 고르기 창은 이 위에 뜬다.</summary>
        public const float InterventionBarHeight = 124f;

        private Font font;
        private Text possessButtonText;
        private Text dreamButtonText;
        private Text blessingButtonText;
        private Text oracleButtonText;
        private GameObject powerPopup;
        private readonly List<KeyValuePair<Button, Text>> powerButtons = new List<KeyValuePair<Button, Text>>();
        private GameObject oraclePopup;
        private Text oraclePopupTitle;
        private Text oraclePicksText;
        private readonly List<OracleSymbol> oraclePicks = new List<OracleSymbol>();
        private GameObject blessingPopup;
        private Text blessingPopupTitle;
        private readonly List<KeyValuePair<BlessingKind, Text>> blessingLabels = new List<KeyValuePair<BlessingKind, Text>>();
        private Text statusText;
        private Text powerHeaderText;
        private GameObject dreamPopup;
        private Text dreamPopupTitle;
        private Text trialTitleText;
        private Text trialBodyText;
        private Text beliefTitleText;
        private Text beliefBodyText;
        private GameObject bannerPanel;
        private Text bannerText;
        private readonly Queue<string> bannerQueue = new Queue<string>();
        private readonly System.Text.StringBuilder beliefBuilder = new System.Text.StringBuilder();
        private readonly System.Text.StringBuilder trialBuilder = new System.Text.StringBuilder();
        private readonly List<BeliefContent> sortedBeliefs = new List<BeliefContent>();
        private static readonly System.Comparison<BeliefContent> ByStrength = (a, b) => b.Strength.CompareTo(a.Strength);
        private Image possessButtonImage;
        private Image dreamButtonImage;
        private Image blessingButtonImage;
        private Image oracleButtonImage;
        private GameObject trialPanel;
        private LayoutElement trialLayout;
        private LayoutElement beliefLayout;
        private Text beliefFoldText;
        // ⚠ 임시: 공통된 믿음은 기본 펼침(UIControls 7 "접기·펼치기 기본 상태" 미확정)
        private bool beliefsExpanded = true;

        // 오른쪽 사건 정보 열 — 폭을 제한하고(UIControls 2.1 "좌우 패널은 월드를 침범하지 않게"), 넘치면 줄여 보여 준다
        private const float EventColumnWidth = 330f;
        private const float InnerWidth = EventColumnWidth - UITheme.PanelPadding * 2f;
        private const float PanelHeaderHeight = 32f;
        private const float MaxBodyHeight = 200f;
        private const int MaxShownBeliefs = 5;
        private const int UrgentDays = 5; // ⚠ 임시: 남은 날이 이 이하면 위험 색 + "남음"을 굵게
        private float bannerTimer;
        private string transientStatus;
        private float transientStatusTimer;
        // 한 번의 빙의 동안 "따라가기 시작했다"/"사냥감을 보았다" 알림은 처음 한 번씩만 — 알림이 쌓이지 않게
        private bool followBannerShown;
        private bool preyBannerShown;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            dreamSystem = dreamSystem != null ? dreamSystem : FindAnyObjectByType<DreamSystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            unitSelector = unitSelector != null ? unitSelector : FindAnyObjectByType<UnitSelector>();
            humanManager = humanManager != null ? humanManager : FindAnyObjectByType<HumanManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            leadershipSystem = leadershipSystem != null ? leadershipSystem : FindAnyObjectByType<LeadershipSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            buildingPlannerSystem = buildingPlannerSystem != null ? buildingPlannerSystem : FindAnyObjectByType<BuildingPlannerSystem>();
            blessingSystem = blessingSystem != null ? blessingSystem : FindAnyObjectByType<BlessingSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            figureSystem = figureSystem != null ? figureSystem : FindAnyObjectByType<FigureSystem>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            splitSystem = splitSystem != null ? splitSystem : FindAnyObjectByType<SplitSystem>();
            divinitySystem = divinitySystem != null ? divinitySystem : FindAnyObjectByType<DivinitySystem>();
            trialBoardSystem = trialBoardSystem != null ? trialBoardSystem : FindAnyObjectByType<TrialBoardSystem>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            jobManager = jobManager != null ? jobManager : FindAnyObjectByType<JobManager>();
            jobAssignmentSystem = jobAssignmentSystem != null ? jobAssignmentSystem : FindAnyObjectByType<JobAssignmentSystem>();
            font = UITheme.Font;
            BuildUi();
        }

        private void OnEnable()
        {
            if (possessionSystem != null)
            {
                possessionSystem.PossessionStarted += HandlePossessionStarted;
                possessionSystem.PossessionEnded += HandlePossessionEnded;
                possessionSystem.PossessionRejected += ShowTransientStatus;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived += HandleDreamReceived;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.StrangeExperienceGained += HandleStrangeExperience;
                awarenessSystem.HumanNoticedGod += HandleNoticed;
            }

            if (trialSystem != null)
            {
                trialSystem.TrialStarted += HandleTrialStarted;
                trialSystem.TrialSucceeded += HandleTrialSucceeded;
                trialSystem.TrialFailed += HandleTrialFailed;
            }

            if (leadershipSystem != null)
            {
                leadershipSystem.LeaderChanged += HandleLeaderChanged;
            }

            if (beliefSystem != null)
            {
                beliefSystem.BeliefBorn += HandleBeliefBorn;
                beliefSystem.BeliefForgotten += HandleBeliefForgotten;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.FollowStarted += HandleFollowStarted;
                jobAssignmentSystem.SignLedToPrey += HandleSignLedToPrey;
            }


            if (blessingSystem != null)
            {
                blessingSystem.BlessingGranted += HandleBlessingGranted;
                blessingSystem.BlessingSucceeded += HandleBlessingSucceeded;
                blessingSystem.BlessingFailed += HandleBlessingFailed;
            }

            if (deliberationSystem != null)
            {
                deliberationSystem.Started += HandleDeliberationStarted;
                deliberationSystem.Tilted += HandleDeliberationTilted;
                deliberationSystem.Resolved += HandleDeliberationResolved;
            }

            if (oracleSystem != null)
            {
                oracleSystem.InterpreterBorn += HandleInterpreterBorn;
                oracleSystem.OracleInterpreted += HandleOracleInterpreted;
                oracleSystem.ProphecyResolved += HandleProphecyResolved;
            }

            if (populationGrowthSystem != null)
            {
                populationGrowthSystem.Born += HandleBorn;
            }

            if (figureSystem != null)
            {
                figureSystem.FigureRecognized += HandleFigureRecognized;
            }

            if (rivalTribeSystem != null)
            {
                rivalTribeSystem.Discovered += HandleRivalDiscovered;
                rivalTribeSystem.Outcome += HandleRivalOutcome;
            }

            if (splitSystem != null)
            {
                splitSystem.ClanLeft += HandleClanLeft;
            }

            if (divinitySystem != null)
            {
                divinitySystem.RankUp += HandleRankUp;
                divinitySystem.PowersOffered += HandlePowersOffered;
            }

            if (trialBoardSystem != null)
            {
                trialBoardSystem.TrialStarted += HandleBoardTrialStarted;
                trialBoardSystem.TrialEnded += HandleBoardTrialEnded;
            }
        }

        private void OnDisable()
        {
            if (possessionSystem != null)
            {
                possessionSystem.PossessionStarted -= HandlePossessionStarted;
                possessionSystem.PossessionEnded -= HandlePossessionEnded;
                possessionSystem.PossessionRejected -= ShowTransientStatus;
            }

            if (dreamSystem != null)
            {
                dreamSystem.DreamReceived -= HandleDreamReceived;
            }

            if (awarenessSystem != null)
            {
                awarenessSystem.StrangeExperienceGained -= HandleStrangeExperience;
                awarenessSystem.HumanNoticedGod -= HandleNoticed;
            }

            if (trialSystem != null)
            {
                trialSystem.TrialStarted -= HandleTrialStarted;
                trialSystem.TrialSucceeded -= HandleTrialSucceeded;
                trialSystem.TrialFailed -= HandleTrialFailed;
            }

            if (leadershipSystem != null)
            {
                leadershipSystem.LeaderChanged -= HandleLeaderChanged;
            }

            if (beliefSystem != null)
            {
                beliefSystem.BeliefBorn -= HandleBeliefBorn;
                beliefSystem.BeliefForgotten -= HandleBeliefForgotten;
            }

            if (jobAssignmentSystem != null)
            {
                jobAssignmentSystem.FollowStarted -= HandleFollowStarted;
                jobAssignmentSystem.SignLedToPrey -= HandleSignLedToPrey;
            }


            if (blessingSystem != null)
            {
                blessingSystem.BlessingGranted -= HandleBlessingGranted;
                blessingSystem.BlessingSucceeded -= HandleBlessingSucceeded;
                blessingSystem.BlessingFailed -= HandleBlessingFailed;
            }

            if (deliberationSystem != null)
            {
                deliberationSystem.Started -= HandleDeliberationStarted;
                deliberationSystem.Tilted -= HandleDeliberationTilted;
                deliberationSystem.Resolved -= HandleDeliberationResolved;
            }

            if (oracleSystem != null)
            {
                oracleSystem.InterpreterBorn -= HandleInterpreterBorn;
                oracleSystem.OracleInterpreted -= HandleOracleInterpreted;
                oracleSystem.ProphecyResolved -= HandleProphecyResolved;
            }

            if (populationGrowthSystem != null)
            {
                populationGrowthSystem.Born -= HandleBorn;
            }

            if (figureSystem != null)
            {
                figureSystem.FigureRecognized -= HandleFigureRecognized;
            }

            if (rivalTribeSystem != null)
            {
                rivalTribeSystem.Discovered -= HandleRivalDiscovered;
                rivalTribeSystem.Outcome -= HandleRivalOutcome;
            }

            if (splitSystem != null)
            {
                splitSystem.ClanLeft -= HandleClanLeft;
            }

            if (divinitySystem != null)
            {
                divinitySystem.RankUp -= HandleRankUp;
                divinitySystem.PowersOffered -= HandlePowersOffered;
            }

            if (trialBoardSystem != null)
            {
                trialBoardSystem.TrialStarted -= HandleBoardTrialStarted;
                trialBoardSystem.TrialEnded -= HandleBoardTrialEnded;
            }
        }

        private void Update()
        {
            RefreshPowerHeader();
            RefreshButtons();
            RefreshStatus();
            RefreshTrial();
            RefreshBeliefs();
            UpdateBanner();
        }

        // ---------- 버튼 동작 ----------

        private void OnPossessClicked()
        {
            if (possessionSystem == null)
            {
                return;
            }

            CloseDreamPopup();
            CloseBlessingPopup();
            CloseOraclePopup();

            if (possessionSystem.IsPossessing)
            {
                possessionSystem.Release();
            }
            else if (possessionSystem.IsTargeting)
            {
                possessionSystem.CancelTargeting();
            }
            else
            {
                possessionSystem.BeginTargeting();
            }
        }

        private void OnDreamClicked()
        {
            if (dreamPopup.activeSelf)
            {
                CloseDreamPopup();
                return;
            }

            possessionSystem?.CancelTargeting();
            CloseBlessingPopup();
            CloseOraclePopup();
            Human target = GetSingleSelectedHuman();

            if (target == null)
            {
                ShowTransientStatus("먼저 꿈을 보낼 부족민 한 명을 클릭하세요");
                return;
            }

            dreamPopupTitle.text = $"{target.Name}에게 보낼 꿈 (믿음 {dreamSystem?.Cost})";
            dreamPopup.SetActive(true);
        }

        private void OnEmotionChosen(DreamEmotion emotion)
        {
            Human target = GetSingleSelectedHuman();
            string block = dreamSystem != null ? dreamSystem.GetBlockReason(target, emotion) : "꿈을 보낼 수 없다";

            if (block != null || !dreamSystem.TrySendDream(target, emotion))
            {
                ShowTransientStatus(block ?? "꿈을 보낼 수 없다");
                return;
            }

            CloseDreamPopup();
            ShowTransientStatus($"오늘 밤 {target.Name}의 꿈에 {DreamEmotionText.DisplayName(emotion)}을(를) 심었다. 내일 아침 깨어난다.");
        }

        private void OnBlessingClicked()
        {
            if (blessingPopup.activeSelf)
            {
                CloseBlessingPopup();
                return;
            }

            possessionSystem?.CancelTargeting();
            CloseDreamPopup();
            CloseOraclePopup();

            if (blessingSystem == null)
            {
                return;
            }

            Human target = GetSingleSelectedHuman();

            if (target == null)
            {
                ShowTransientStatus("먼저 가호를 내릴 지도자를 클릭하세요");
                return;
            }

            // 종류와 무관한 이유(해금·대상·이미 받음)는 창을 열기 전에 보여준다. 믿음 부족은 종류마다 비용이 달라 창에서 판단.
            string block = blessingSystem.GetBlockReason(target, BlessingKind.Valor);

            if (block != null && block != BlessingSystem.NotEnoughBelief)
            {
                ShowTransientStatus(block);
                return;
            }

            blessingPopupTitle.text = $"{target.Name}에게 내릴 가호 ({blessingSystem.Config.DurationDays}일)";

            for (int i = 0; i < blessingLabels.Count; i++)
            {
                BlessingKind kind = blessingLabels[i].Key;
                blessingLabels[i].Value.text = $"{BlessingKindText.DisplayName(kind)} (믿음 {blessingSystem.GetCost(kind)}) — {BlessingKindText.EffectHint(kind)}";
            }

            blessingPopup.SetActive(true);
        }

        private void OnBlessingChosen(BlessingKind kind)
        {
            Human target = GetSingleSelectedHuman();
            string block = blessingSystem != null ? blessingSystem.GetBlockReason(target, kind) : "가호를 내릴 수 없다";

            if (block != null || !blessingSystem.TryGrant(target, kind))
            {
                ShowTransientStatus(block ?? "가호를 내릴 수 없다");
                return;
            }

            CloseBlessingPopup();
        }

        // ---------- 신탁 ----------

        private void OnOracleClicked()
        {
            if (oraclePopup.activeSelf)
            {
                CloseOraclePopup();
                return;
            }

            possessionSystem?.CancelTargeting();
            CloseDreamPopup();
            CloseBlessingPopup();
            Human interpreter = oracleSystem != null && godManager != null ? oracleSystem.GetInterpreter(godManager.PlayerTribe) : null;

            if (interpreter == null)
            {
                ShowTransientStatus("아직 신호를 읽는 자가 없다 — 사람들이 더 많은 것을 함께 믿어야 한다");
                return;
            }

            oraclePicks.Clear();
            oraclePopupTitle.text = $"{OracleText.Style(interpreter.InterpreterStyle)} {interpreter.Name}에게 보낼 상징 두 개";
            RefreshOraclePicks();
            oraclePopup.SetActive(true);
        }

        private void OnSymbolClicked(OracleSymbol symbol)
        {
            if (oraclePicks.Count >= 2)
            {
                oraclePicks.Clear();
            }

            oraclePicks.Add(symbol);
            RefreshOraclePicks();
        }

        private void RefreshOraclePicks()
        {
            if (oraclePicks.Count < 2)
            {
                oraclePicksText.text = oraclePicks.Count == 0 ? "상징을 두 번 고르세요 (같은 것을 두 번 골라도 된다)"
                    : $"{OracleText.Symbol(oraclePicks[0])} + ?";
                return;
            }

            oraclePicksText.text = $"{OracleText.Symbol(oraclePicks[0])} + {OracleText.Symbol(oraclePicks[1])} — 믿음 {oracleSystem.GetCost(oraclePicks[0], oraclePicks[1])}. 무엇으로 읽힐지는 해석자가 정한다.";
        }

        private void OnOracleSend()
        {
            if (oracleSystem == null || oraclePicks.Count < 2)
            {
                ShowTransientStatus("상징 두 개를 고르세요");
                return;
            }

            string block = oracleSystem.GetBlockReason(oraclePicks[0], oraclePicks[1]);

            if (block != null || !oracleSystem.TrySend(oraclePicks[0], oraclePicks[1]))
            {
                ShowTransientStatus(block ?? "신탁을 보낼 수 없다");
                return;
            }

            CloseOraclePopup();
        }

        private void CloseOraclePopup()
        {
            if (oraclePopup != null)
            {
                oraclePopup.SetActive(false);
            }
        }

        /// <summary>출생은 잦아서 배너 대신 상태 줄로 알린다.</summary>
        private void HandleBorn(Tribe tribe, Human child, Human mother)
        {
            if (tribe.IsPlayerControlled)
            {
                ShowTransientStatus($"{mother.Name}에게서 아이가 태어났다 — {child.Name}");
            }
        }

        private void HandleRivalDiscovered(Tribe rival)
        {
            Banner($"다른 사람들이 있다 — {rival.Name}.\n이제 부족은 그들을 어떻게 할지 의논하게 된다.");
        }

        private void HandleRankUp(DivinityRank rank)
        {
            Banner(rank == DivinityRank.Spirit
                ? "신은 정령이 되었다.\n큰 짐승에 깃들고, 지도자에게 가호를 내릴 수 있다."
                : "신은 부족신이 되었다.\n해석자에게 신탁을 보낼 수 있고, 가호가 세진다.");
        }

        /// <summary>권능 고르기 — 신 자신의 성격을 고르는 것이라 사람에게 명령하는 경로가 아니다.</summary>
        private void HandlePowersOffered()
        {
            IReadOnlyList<DivinePower> offered = divinitySystem.OfferedPowers;

            for (int i = 0; i < powerButtons.Count; i++)
            {
                bool shown = i < offered.Count;
                powerButtons[i].Key.gameObject.SetActive(shown);

                if (shown)
                {
                    DivinePower power = offered[i];
                    powerButtons[i].Value.text = DivinityText.Power(power);
                    powerButtons[i].Key.onClick.RemoveAllListeners();
                    powerButtons[i].Key.onClick.AddListener(() =>
                    {
                        divinitySystem.ChoosePower(power);
                        powerPopup.SetActive(false);
                        Banner($"신은 새 힘을 얻었다 —\n{DivinityText.Power(power)}");
                    });
                }
            }

            powerPopup.SetActive(true);
        }

        private void HandleBoardTrialStarted(Trial trial)
        {
            Banner($"세계가 묻는다 — {trial.Title}");
        }

        private void HandleBoardTrialEnded(Trial trial, bool success)
        {
            Banner(success ? $"시련을 넘겼다 — {trial.Title}\n믿음 +{trial.Reward}" : $"시련을 넘기지 못했다 — {trial.Title}");
        }

        private void HandleClanLeft(Tribe tribe, Clan clan, Tribe splinter)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"{clan.Name}이 떠났다.\n그들은 이제 '{(splinter != null ? splinter.Name : "다른 사람들")}'이다.");
            }
        }

        private void HandleRivalOutcome(Tribe rival, string message)
        {
            Banner(message);
        }

        private void HandleFigureRecognized(Tribe tribe, Human human)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"사람들은 이제 {KoreanText.EulReul(human.Name)} '{human.Epithet}'{KoreanText.IRa(human.Epithet).Substring(human.Epithet.Length)} 부른다.\n평민 가운데서 인물이 났다.");
            }
        }

        private void HandleInterpreterBorn(Tribe tribe, Human human)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"사람들은 {KoreanText.IGa(human.Name)} 신호를 읽는다고 말한다.\n이제 [신탁]으로 {OracleText.Style(human.InterpreterStyle)}에게 상징을 보낼 수 있다.");
            }
        }

        private void HandleOracleInterpreted(Tribe tribe, Human interpreter, OracleIntent intent, string why)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"{KoreanText.IGa(interpreter.Name)} 말했다 — \"{OracleText.Intent(intent)}\"\n({why})");
            }
        }

        private void HandleProphecyResolved(Tribe tribe, OracleIntent intent, bool fulfilled, string credit)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner(fulfilled
                    ? $"\"{OracleText.Intent(intent)}\" — 말한 대로 되었다.\n사람들은 공을 {credit}에게 돌렸다."
                    : $"\"{OracleText.Intent(intent)}\" — 말한 일은 일어나지 않았다.\n사람들은 해석자의 말을 의심했다.");
            }
        }

        private void HandleDeliberationStarted(Tribe tribe, Deliberation deliberation)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"사람들이 의논을 시작했다 — {deliberation.Title}\n부족은 '{deliberation.GetLeading(false).Label}' 쪽으로 기울고 있다.");
            }
        }

        private void HandleDeliberationTilted(Tribe tribe, Deliberation deliberation, string message)
        {
            if (tribe.IsPlayerControlled)
            {
                ShowTransientStatus(message);
            }
        }

        private void HandleDeliberationResolved(Tribe tribe, Deliberation deliberation, DeliberationOption chosen, string outcome)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"{deliberation.Title}\n{outcome}");
            }
        }

        private void CloseBlessingPopup()
        {
            if (blessingPopup != null)
            {
                blessingPopup.SetActive(false);
            }
        }

        private void HandleBlessingGranted(Human human)
        {
            Banner($"당신은 {human.Name}에게 {BlessingKindText.DisplayName(human.ActiveBlessing)}의 가호를 내렸다.\n무엇을 할지는 {KoreanText.IGa(human.Name)} 정한다.");
        }

        private void HandleBlessingSucceeded(Human human)
        {
            Banner($"가호를 입은 {KoreanText.IGa(human.Name)} 해냈다.\n사람들은 {KoreanText.EulReul(human.Name)} 다시 보았다.");
        }

        private void HandleBlessingFailed(Human human, bool died)
        {
            Banner(died
                ? $"가호를 입었던 {KoreanText.IGa(human.Name)} 쓰러졌다.\n사람들은 하늘이 그를 버렸다고 수군거렸다."
                : $"{human.Name}의 가호가 다했다. 아무 일도 없었다.\n사람들의 기대는 실망이 되었다.");
        }

        private void CloseDreamPopup()
        {
            if (dreamPopup != null)
            {
                dreamPopup.SetActive(false);
            }
        }

        private Human GetSingleSelectedHuman()
        {
            if (unitSelector == null || humanManager == null || unitSelector.SelectedCount != 1)
            {
                return null;
            }

            foreach (int id in unitSelector.SelectedHumanIds)
            {
                return humanManager.GetHuman(id);
            }

            return null;
        }

        // ---------- 이벤트 → 알림 ----------

        private void HandlePossessionStarted(Animal animal)
        {
            followBannerShown = false;
            preyBannerShown = false;
            AnimalSpecies species = animalManager?.GetSpecies(animal);
            Banner($"당신은 {species?.DisplayName}에게 깃들었다.");
        }

        private void HandlePossessionEnded(Animal animal, bool killed)
        {
            if (killed)
            {
                AnimalSpecies species = animalManager?.GetSpecies(animal);
                Banner($"깃들어 있던 {KoreanText.IGa(species != null ? species.DisplayName : "동물")} 쓰러졌다. 믿음을 잃었다.");
            }
        }

        private void HandleDreamReceived(Human human)
        {
            Banner($"{KoreanText.EunNeun(human.Name)} 이상한 꿈을 꾸었다 — {DreamEmotionText.Scene(human.ActiveDream)}.");
        }

        private void HandleStrangeExperience(Human human, string reason)
        {
            Banner($"{human.Name}: \"{reason}\"");
        }

        private void HandleNoticed(Human human, string reason)
        {
            Banner($"{KoreanText.EunNeun(human.Name)} 하늘을 올려다보았다.\n무언가가 있다.");
        }

        private void HandleTrialStarted()
        {
            if (trialSystem != null && trialSystem.Attempt > 1)
            {
                Banner($"세계가 다시 묻는다 — {trialSystem.Title}");
            }
        }

        private void HandleTrialSucceeded()
        {
            Banner("시련 달성 — 사람들이 처음으로 무언가를 함께 믿게 되었다.\n(M0 완료: 이름 없는 존재 → 첫 믿음)");
        }

        private void HandleTrialFailed()
        {
            Banner("시련 실패 — 사람들은 아직 아무것도 함께 믿지 않는다.");
        }

        /// <summary>지도자 교체만 알린다 — 첫 지도자는 게임 시작 순간이라 시련 안내 배너와 겹치지 않게 기록·정보 패널로만 보여준다.</summary>
        private void HandleLeaderChanged(Tribe tribe, Human newLeader, Human previous)
        {
            if (previous != null && tribe.IsPlayerControlled)
            {
                Banner($"사람들은 이제 {KoreanText.EulReul(newLeader.Name)} 따른다.");
            }
        }

        private void HandleFollowStarted(Human human, Animal sign)
        {
            if (followBannerShown)
            {
                return;
            }

            followBannerShown = true;
            AnimalSpecies species = animalManager?.GetSpecies(sign);
            Banner($"{KoreanText.EunNeun(human.Name)} {KoreanText.EulReul(species != null ? species.DisplayName : "짐승")} 따라가기 시작했다.");
        }

        private void HandleSignLedToPrey(Human human, Animal sign, Animal prey)
        {
            if (preyBannerShown)
            {
                return;
            }

            preyBannerShown = true;
            AnimalSpecies species = animalManager?.GetSpecies(sign);
            Banner($"{KoreanText.IGa(species != null ? species.DisplayName : "짐승")} 이끈 곳에서\n{KoreanText.EunNeun(human.Name)} 사냥감을 보았다.");
        }


        /// <summary>지금 신이 깃든 짐승을 따라가는 사람 수.</summary>
        private int CountFollowers(Animal sign)
        {
            if (jobManager == null || sign == null)
            {
                return 0;
            }

            int count = 0;

            for (int i = 0; i < jobManager.Jobs.Count; i++)
            {
                Job job = jobManager.Jobs[i];

                if (job.Type == JobType.FollowSign && job.TargetAnimalId == sign.Id && job.Status != JobStatus.Cancelled)
                {
                    count++;
                }
            }

            return count;
        }

        private void HandleBeliefBorn(Tribe tribe, BeliefContent content, Human by)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"그 뒤로 사람들은 믿었다 —\n\"{content.Name}\"");
            }
        }

        private void HandleBeliefForgotten(Tribe tribe, BeliefContent content)
        {
            if (tribe.IsPlayerControlled)
            {
                Banner($"사람들은 더 이상 \"{content.Name}\"고 말하지 않는다.");
            }
        }

        private void ShowTransientStatus(string message)
        {
            transientStatus = message;
            transientStatusTimer = 3f;
        }

        // ---------- 갱신 ----------

        /// <summary>
        /// 개입 바 맨 윗줄 — "신의 권능" 묶음: 쓸 수 있는 믿음, 신격, 믿음 내용 수, 믿음을 나눈 사람.
        /// (2026-11-02 사용자 요청 "UI 정보를 성격에 따라 묶기": 위 자원 띠에서 옮겨 와 개입 수단 바로 위에 둔다.)
        /// </summary>
        private void RefreshPowerHeader()
        {
            // 디자인 규칙 3: 쓸 수 있는 믿음만 크게, 나머지는 작은 글씨
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;
            var header = new System.Text.StringBuilder();
            header.Append(UITheme.GroupLabel("신의 권능", true)).Append("   ");

            if (godManager != null)
            {
                header.Append(UITheme.Small("믿음 ")).Append("<size=").Append(UITheme.ValueSize + 1).Append('>')
                    .Append(UITheme.Strong(godManager.Belief.ToString())).Append("</size>").Append(UITheme.Small(" / " + godManager.MaxBelief));
            }

            string rest = divinitySystem != null ? DivinityText.Rank(divinitySystem.Rank) + "  ·  " : "";
            rest += $"믿음 내용 {(tribe != null ? tribe.BeliefContents.Count : 0)}  ·  나눈 사람 {CountBelievers()}";
            header.Append("     ").Append(UITheme.Small(rest));
            powerHeaderText.text = header.ToString();
        }

        private int CountBelievers()
        {
            if (humanManager == null)
            {
                return 0;
            }

            int count = 0;

            for (int i = 0; i < humanManager.Humans.Count; i++)
            {
                if (humanManager.Humans[i].IsAlive && humanManager.Humans[i].IsBeliever)
                {
                    count++;
                }
            }

            return count;
        }

        // 개입 버튼 규칙(UIControls 2.1 "이름·현재 비용·사용 가능 여부"): 윗줄 이름, 아랫줄 작은 글씨로 실제 비용 또는 상태.
        // 상태 — 사용 중(금빛 배경) / 쓸 수 있음 / 믿음 부족(흐림 + "믿음 부족") / 잠김(흐림 + "잠김 · 이유").
        // 색만으로 구분하지 않게 항상 문구를 같이 쓴다.
        private void RefreshButtons()
        {
            if (possessionSystem != null)
            {
                bool active = possessionSystem.IsPossessing || possessionSystem.IsTargeting;
                string detail = possessionSystem.IsPossessing ? "해제" : possessionSystem.IsTargeting ? "취소" : $"믿음 {possessionSystem.StartCost}+";
                SetButtonState(possessButtonImage, possessButtonText, "빙의", detail, active, false, !active && !CanAfford(possessionSystem.StartCost));
            }

            if (dreamSystem != null)
            {
                SetButtonState(dreamButtonImage, dreamButtonText, "꿈", $"믿음 {dreamSystem.Cost}", dreamPopup.activeSelf, false, !CanAfford(dreamSystem.Cost));
            }

            if (blessingSystem != null && blessingSystem.Config != null)
            {
                bool unlocked = blessingSystem.IsUnlocked;
                int cost = blessingSystem.GetCost(BlessingKind.Vitality);
                SetButtonState(blessingButtonImage, blessingButtonText, "가호", unlocked ? $"믿음 {cost}~" : "잠김 · 신격 정령부터",
                    blessingPopup.activeSelf, !unlocked, unlocked && !CanAfford(cost));
            }

            if (oracleSystem != null && godManager != null)
            {
                bool unlocked = oracleSystem.GetInterpreter(godManager.PlayerTribe) != null;
                int cost = oracleSystem.Config != null ? oracleSystem.Config.Cost : 0;
                SetButtonState(oracleButtonImage, oracleButtonText, "신탁", unlocked ? $"믿음 {cost}~" : "잠김 · 해석자 없음",
                    oraclePopup.activeSelf, !unlocked, unlocked && !CanAfford(cost));
            }
        }

        private bool CanAfford(int cost)
        {
            return godManager == null || godManager.CanAfford(cost);
        }

        private static void SetButtonState(Image image, Text label, string name, string detail, bool active, bool locked, bool unaffordable)
        {
            image.color = active ? UITheme.ButtonSelected : locked || unaffordable ? UITheme.ButtonLocked : UITheme.ButtonNormal;
            label.color = locked || unaffordable ? UITheme.ButtonTextLocked : UITheme.ButtonText;
            string state = unaffordable ? detail + " · 믿음 부족" : detail;
            label.text = UITheme.Strong(name) + "\n<size=" + UITheme.CaptionSize + ">" + state + "</size>";
        }

        private void RefreshStatus()
        {
            if (transientStatusTimer > 0f)
            {
                transientStatusTimer -= Time.unscaledDeltaTime;
                statusText.text = transientStatus;
                return;
            }

            if (possessionSystem != null && possessionSystem.IsPossessing)
            {
                AnimalSpecies species = animalManager?.GetSpecies(possessionSystem.Possessed);
                int followers = CountFollowers(possessionSystem.Possessed);
                // 개입 바 폭(540px)에 한 줄로 들어가게 짧게
                // 새(길잡이)만 사람이 따라온다 — 사슴·늑대에 깃들면 같은 무리만 뒤따른다(2026-10-21 사용자 결정)
                string followText = species != null && !species.LeadsPeople ? "무리가 뒤따른다"
                    : followers > 0 ? $"따르는 사람 {followers}명 → 사냥감으로" : "사람 곁으로 가 보라";
                statusText.text = $"{species?.DisplayName}에게 깃듦 · {Mathf.CeilToInt(possessionSystem.TimeLeft)}초 · {followText} · 우클릭/Esc 해제";
            }
            else if (possessionSystem != null && possessionSystem.IsTargeting)
            {
                statusText.text = "빙의할 동물을 클릭하세요 (보이는 곳만) · 우클릭/Esc 취소";
            }
            else
            {
                Human selected = GetSingleSelectedHuman();
                bool canBless = selected != null && blessingSystem != null && blessingSystem.IsUnlocked
                    && tribeManager != null && tribeManager.IsLeader(selected);
                statusText.text = selected == null ? "부족민을 클릭해 고르거나, [빙의]로 동물에 깃드세요"
                    : selected.HasBlessing ? $"{selected.Name} — {BlessingKindText.DisplayName(selected.ActiveBlessing)}의 가호 {selected.BlessingDaysLeft}일 · 가져온 식량 {selected.BlessingFoodBrought}/{blessingSystem?.Config?.SuccessFood}"
                    : canBless ? $"지도자 {selected.Name} 선택됨 — [꿈]이나 [가호]를 내릴 수 있다"
                    : $"{selected.Name} 선택됨 — [꿈]으로 감정을 심을 수 있다";
            }
        }

        /// <summary>
        /// 시련 — 기한과 진행을 강조하고(UIControls 4.5.1), 시련이 없으면 패널을 숨긴다(2.2 "빈 패널을 상시 노출하지 않음").
        /// </summary>
        private void RefreshTrial()
        {
            trialBuilder.Clear();
            string title = "시련";

            // 첫 시련(M0)을 넘긴 뒤에는 시련판(관문·위기·선택)을 보여준다
            if (trialSystem != null && trialSystem.IsCompleted && trialBoardSystem != null)
            {
                if (divinitySystem != null)
                {
                    title += "  " + UITheme.Small("신격 " + DivinityText.Rank(divinitySystem.Rank));
                }

                int today = FindAnyObjectByType<SimulationClock>()?.CurrentDay ?? 0;

                for (int i = 0; i < trialBoardSystem.Trials.Count; i++)
                {
                    Trial trial = trialBoardSystem.Trials[i];
                    string kind = trial.Kind == TrialKind.Gate ? "관문" : trial.Kind == TrialKind.Crisis ? "위기" : "선택";
                    trialBuilder.Append(UITheme.Small($"[{kind}] ")).Append(trial.Title);

                    if (trial.Target > 1)
                    {
                        trialBuilder.Append(' ').Append(UITheme.Strong($"{trial.Progress}/{trial.Target}"));
                    }

                    trialBuilder.Append("  ").Append(DaysLeftText(Mathf.Max(0, trial.DeadlineDay - today))).Append('\n');
                }
            }
            else if (trialSystem != null && trialSystem.HasTrial && !trialSystem.IsCompleted)
            {
                trialBuilder.Append(UITheme.Strong(trialSystem.Title)).Append('\n')
                    .Append(UITheme.Small(trialSystem.Description)).Append('\n')
                    .Append(DaysLeftText(trialSystem.DaysLeft));
            }

            bool show = trialBuilder.Length > 0;
            trialPanel.SetActive(show);

            if (!show)
            {
                return;
            }

            trialTitleText.text = title;
            SetBodyText(trialBodyText, trialBuilder.ToString());
            trialLayout.preferredHeight = PanelHeaderHeight + trialBodyText.rectTransform.sizeDelta.y + 10f;
        }

        private static string DaysLeftText(int days)
        {
            return days <= UrgentDays
                ? UITheme.Colored(UITheme.Strong($"{days}일 남음"), UITheme.TextDanger)
                : UITheme.Small($"{days}일 남음");
        }

        /// <summary>
        /// 공통된 믿음 창 — 플레이어 부족이 믿는 내용과 각 믿음이 언제·왜 생겼는지(12장 "믿음은 출처를 보여야 한다").
        /// 머리를 누르면 접고 펼친다. 많으면 강한 믿음 몇 개만 보여 주고 나머지는 개수로(UIControls 2.2).
        /// ⚠ 임시: 지금은 마음의 해상도와 무관하게 정확한 강도를 보여준다(디버그 겸용).
        /// </summary>
        private void RefreshBeliefs()
        {
            Tribe tribe = godManager != null ? godManager.PlayerTribe : null;
            int count = tribe != null ? tribe.BeliefContents.Count : 0;
            beliefTitleText.text = count > 0 ? "공통된 믿음  " + UITheme.Small(count + "개") : "공통된 믿음";
            beliefFoldText.text = UITheme.FoldLabel(beliefsExpanded, true);
            beliefBodyText.gameObject.SetActive(beliefsExpanded);

            if (!beliefsExpanded)
            {
                beliefLayout.preferredHeight = PanelHeaderHeight;
                return;
            }

            beliefBuilder.Clear();

            if (count == 0)
            {
                beliefBuilder.Append(UITheme.Small("아직 사람들이 함께 믿는 것이 없다."));
            }
            else
            {
                sortedBeliefs.Clear();
                sortedBeliefs.AddRange(tribe.BeliefContents);
                sortedBeliefs.Sort(ByStrength);
                int shown = Mathf.Min(MaxShownBeliefs, sortedBeliefs.Count);

                for (int i = 0; i < shown; i++)
                {
                    BeliefContent content = sortedBeliefs[i];
                    // 믿음 이름만 본문 크기, 강도·생긴 날·이유는 작은 글씨
                    beliefBuilder.Append("· \"").Append(content.Name).Append("\" ").Append(UITheme.Small($"강도 {Mathf.RoundToInt(content.Strength)}")).Append('\n')
                        .Append(UITheme.Small($"   {content.BornDay}일차 — {content.BornReason}")).Append('\n');
                }

                if (sortedBeliefs.Count > shown)
                {
                    beliefBuilder.Append(UITheme.Small($"… 약한 믿음 {sortedBeliefs.Count - shown}개 더"));
                }
            }

            SetBodyText(beliefBodyText, beliefBuilder.ToString());
            beliefLayout.preferredHeight = PanelHeaderHeight + beliefBodyText.rectTransform.sizeDelta.y + 10f;
        }

        private void ToggleBeliefs()
        {
            beliefsExpanded = !beliefsExpanded;
        }

        /// <summary>본문을 바꾸고, 글이 바뀐 때만 높이를 다시 잰다(최대 MaxBodyHeight — 넘치면 잘린다).</summary>
        private static void SetBodyText(Text body, string text)
        {
            if (body.text == text)
            {
                return;
            }

            body.text = text;
            float height = Mathf.Min(Mathf.Ceil(body.preferredHeight), MaxBodyHeight);
            PlaceTop(body.rectTransform, -PanelHeaderHeight + 2f, height);
        }

        /// <summary>패널 위쪽 기준으로 놓는다 — 패널 높이가 바뀌어도 제목·본문 자리가 그대로다.</summary>
        private static void PlaceTop(RectTransform rect, float y, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(InnerWidth, height);
        }

        private void Banner(string message)
        {
            bannerQueue.Enqueue(message);
        }

        private void UpdateBanner()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;

                if (bannerTimer <= 0f)
                {
                    bannerPanel.SetActive(false);
                }

                return;
            }

            if (bannerQueue.Count == 0)
            {
                return;
            }

            bannerText.text = bannerQueue.Dequeue();
            bannerPanel.SetActive(true);
            // 밀린 알림이 많으면 짧게 보여준다
            bannerTimer = bannerQueue.Count > 1 ? bannerSeconds * 0.5f : bannerSeconds;
        }

        // ---------- UI 만들기 ----------

        private void BuildUi()
        {
            RectTransform root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // 아래 가운데: 신의 권능 — 윗줄 믿음·신격, 가운데 개입 수단, 아랫줄 상태
            RectTransform bar = CreatePanel(root, "InterventionBar", new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(620f, InterventionBarHeight));
            powerHeaderText = CreateRoleText(bar, "PowerHeader", new Vector2(0f, 44f), new Vector2(600f, 26f), UITheme.TextRole.Body, TextAnchor.MiddleCenter);
            powerHeaderText.supportRichText = true;
            Button possess = CreateButton(bar, "PossessButton", new Vector2(-204f, 6f), new Vector2(128f, 40f), out possessButtonText);
            possess.onClick.AddListener(OnPossessClicked);
            Button dream = CreateButton(bar, "DreamButton", new Vector2(-68f, 6f), new Vector2(128f, 40f), out dreamButtonText);
            dream.onClick.AddListener(OnDreamClicked);
            Button blessing = CreateButton(bar, "BlessingButton", new Vector2(68f, 6f), new Vector2(128f, 40f), out blessingButtonText);
            blessing.onClick.AddListener(OnBlessingClicked);
            Button oracle = CreateButton(bar, "OracleButton", new Vector2(204f, 6f), new Vector2(128f, 40f), out oracleButtonText);
            oracle.onClick.AddListener(OnOracleClicked);
            possessButtonImage = (Image)possess.targetGraphic;
            dreamButtonImage = (Image)dream.targetGraphic;
            blessingButtonImage = (Image)blessing.targetGraphic;
            oracleButtonImage = (Image)oracle.targetGraphic;
            statusText = CreateRoleText(bar, "Status", new Vector2(0f, -40f), new Vector2(600f, 30f), UITheme.TextRole.Caption, TextAnchor.MiddleCenter);
            float popupY = 16f + InterventionBarHeight + 10f;

            // 개입 바 위: 꿈 고르기
            RectTransform popup = CreatePanel(root, "DreamPopup", new Vector2(0.5f, 0f), new Vector2(0f, popupY), new Vector2(560f, 250f));
            UITheme.ApplyPanelStyle(popup.gameObject, UITheme.ModalFill); // 고르는 창은 읽기가 먼저(디자인 규칙 2)
            dreamPopup = popup.gameObject;
            dreamPopupTitle = CreateRoleText(popup, "Title", new Vector2(0f, 100f), new Vector2(520f, 30f), UITheme.TextRole.Title, TextAnchor.MiddleCenter);
            DreamEmotion[] emotions = { DreamEmotion.Courage, DreamEmotion.Fear, DreamEmotion.Anger, DreamEmotion.Calm };

            for (int i = 0; i < emotions.Length; i++)
            {
                DreamEmotion emotion = emotions[i];
                Button button = CreateButton(popup, $"Dream_{emotion}", new Vector2(0f, 58f - i * 44f), new Vector2(520f, 38f), out Text label);
                label.text = $"{DreamEmotionText.DisplayName(emotion)} — {DreamEmotionText.EffectHint(emotion)}";
                button.onClick.AddListener(() => OnEmotionChosen(emotion));
            }

            dreamPopup.SetActive(false);

            // 개입 바 위: 가호 고르기 (꿈 고르기와 같은 자리 — 둘 중 하나만 열린다)
            RectTransform blessingRect = CreatePanel(root, "BlessingPopup", new Vector2(0.5f, 0f), new Vector2(0f, popupY), new Vector2(560f, 206f));
            UITheme.ApplyPanelStyle(blessingRect.gameObject, UITheme.ModalFill);
            blessingPopup = blessingRect.gameObject;
            blessingPopupTitle = CreateRoleText(blessingRect, "Title", new Vector2(0f, 78f), new Vector2(520f, 30f), UITheme.TextRole.Title, TextAnchor.MiddleCenter);
            BlessingKind[] kinds = { BlessingKind.Valor, BlessingKind.Hunting, BlessingKind.Vitality };

            for (int i = 0; i < kinds.Length; i++)
            {
                BlessingKind kind = kinds[i];
                Button button = CreateButton(blessingRect, $"Blessing_{kind}", new Vector2(0f, 36f - i * 44f), new Vector2(520f, 38f), out Text label);
                blessingLabels.Add(new KeyValuePair<BlessingKind, Text>(kind, label));
                button.onClick.AddListener(() => OnBlessingChosen(kind));
            }

            blessingPopup.SetActive(false);

            // 개입 바 위: 신탁 상징 고르기
            RectTransform oracleRect = CreatePanel(root, "OraclePopup", new Vector2(0.5f, 0f), new Vector2(0f, popupY), new Vector2(560f, 170f));
            UITheme.ApplyPanelStyle(oracleRect.gameObject, UITheme.ModalFill);
            oraclePopup = oracleRect.gameObject;
            oraclePopupTitle = CreateRoleText(oracleRect, "Title", new Vector2(0f, 60f), new Vector2(520f, 30f), UITheme.TextRole.Title, TextAnchor.MiddleCenter);
            OracleSymbol[] symbols = { OracleSymbol.Beast, OracleSymbol.Fire, OracleSymbol.Water, OracleSymbol.Sky };

            for (int i = 0; i < symbols.Length; i++)
            {
                OracleSymbol symbol = symbols[i];
                Button button = CreateButton(oracleRect, $"Symbol_{symbol}", new Vector2(-195f + i * 130f, 20f), new Vector2(120f, 38f), out Text label);
                label.text = OracleText.Symbol(symbol);
                button.onClick.AddListener(() => OnSymbolClicked(symbol));
            }

            oraclePicksText = CreateRoleText(oracleRect, "Picks", new Vector2(0f, -22f), new Vector2(520f, 26f), UITheme.TextRole.Caption, TextAnchor.MiddleCenter);
            Button send = CreateButton(oracleRect, "SendOracle", new Vector2(0f, -58f), new Vector2(200f, 34f), out Text sendLabel);
            sendLabel.text = "신탁을 보낸다";
            send.onClick.AddListener(OnOracleSend);
            oraclePopup.SetActive(false);

            // 가운데: 권능 고르기 (관문 시련을 넘겼을 때)
            RectTransform powerRect = CreatePanel(root, "PowerPopup", new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 230f));
            UITheme.ApplyPanelStyle(powerRect.gameObject, UITheme.ModalFill);
            powerPopup = powerRect.gameObject;
            Text powerTitle = CreateRoleText(powerRect, "Title", new Vector2(0f, 88f), new Vector2(520f, 30f), UITheme.TextRole.Headline, TextAnchor.MiddleCenter);
            powerTitle.text = "시련을 넘겼다 — 신의 새 힘을 하나 고르라";

            for (int i = 0; i < 3; i++)
            {
                Button button = CreateButton(powerRect, $"Power_{i}", new Vector2(0f, 40f - i * 50f), new Vector2(520f, 42f), out Text label);
                powerButtons.Add(new KeyValuePair<Button, Text>(button, label));
            }

            powerPopup.SetActive(false);

            // 오른쪽 열: 사건 정보 — 머리 칸, 시련(있을 때만), 공통된 믿음(접기·펼치기). 그 아래 오른쪽 아래 기록창(EventFeedUI)까지가 한 묶음.
            // 세로 레이아웃이라 시련이 숨거나 믿음을 접으면 아래 패널이 올라온다(UIControls 2.2). 맨 위 자원 띠 아래에 붙는다.
            GameObject columnObject = new GameObject("EventInfoColumn", typeof(RectTransform));
            columnObject.transform.SetParent(root, false);
            RectTransform column = (RectTransform)columnObject.transform;
            column.anchorMin = new Vector2(1f, 1f);
            column.anchorMax = new Vector2(1f, 1f);
            column.pivot = new Vector2(1f, 1f);
            column.anchoredPosition = new Vector2(-16f, -12f - ResourceBarUI.Height);
            column.sizeDelta = new Vector2(EventColumnWidth, 0f);
            VerticalLayoutGroup columnLayout = columnObject.AddComponent<VerticalLayoutGroup>();
            columnLayout.spacing = UITheme.PanelGap;
            columnLayout.childControlWidth = true;
            columnLayout.childControlHeight = true;
            columnLayout.childForceExpandWidth = true;
            columnLayout.childForceExpandHeight = false;
            ContentSizeFitter columnFitter = columnObject.AddComponent<ContentSizeFitter>();
            columnFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform eventHeader = CreateColumnPanel(column, "EventInfoHeader", 28f, UITheme.HudStripFill, out _);
            Text eventHeaderText = CreateRoleText(eventHeader, "Title", Vector2.zero, new Vector2(InnerWidth, 28f), UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            eventHeaderText.text = "사건 정보";

            RectTransform trial = CreateColumnPanel(column, "TrialPanel", 100f, UITheme.HudFill, out trialLayout);
            trialPanel = trial.gameObject;
            trialTitleText = CreateRoleText(trial, "TrialTitle", Vector2.zero, Vector2.zero, UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            trialTitleText.color = UITheme.TextAccent; // 시련은 신에게 주어진 것 — 신성한 정보(금빛)
            PlaceTop(trialTitleText.rectTransform, -6f, 24f);
            trialBodyText = CreateRoleText(trial, "TrialBody", Vector2.zero, Vector2.zero, UITheme.TextRole.Body, TextAnchor.UpperLeft);
            PlaceTop(trialBodyText.rectTransform, -PanelHeaderHeight + 2f, 60f);

            // 시련 아래: 공통된 믿음 — 머리 줄 전체가 접기·펼치기 버튼
            RectTransform beliefs = CreateColumnPanel(column, "BeliefPanel", 190f, UITheme.HudFill, out beliefLayout);
            GameObject beliefHeader = new GameObject("BeliefHeader", typeof(RectTransform));
            beliefHeader.transform.SetParent(beliefs, false);
            Image beliefHeaderHit = beliefHeader.AddComponent<Image>();
            beliefHeaderHit.color = new Color(0f, 0f, 0f, 0f); // 보이지 않지만 클릭은 받는다
            PlaceTop((RectTransform)beliefHeader.transform, 0f, PanelHeaderHeight);
            Button beliefToggle = beliefHeader.AddComponent<Button>();
            beliefToggle.transition = Selectable.Transition.None;
            beliefToggle.targetGraphic = beliefHeaderHit;
            beliefToggle.onClick.AddListener(ToggleBeliefs);
            beliefTitleText = CreateRoleText(beliefs, "BeliefTitle", Vector2.zero, Vector2.zero, UITheme.TextRole.Title, TextAnchor.MiddleLeft);
            beliefTitleText.color = UITheme.TextAccent; // 믿음 — 신성한 정보(금빛)
            PlaceTop(beliefTitleText.rectTransform, -6f, 24f);
            beliefFoldText = CreateRoleText(beliefs, "BeliefFold", Vector2.zero, Vector2.zero, UITheme.TextRole.Caption, TextAnchor.MiddleRight);
            PlaceTop(beliefFoldText.rectTransform, -6f, 24f);
            beliefBodyText = CreateRoleText(beliefs, "BeliefBody", Vector2.zero, Vector2.zero, UITheme.TextRole.Body, TextAnchor.UpperLeft);
            PlaceTop(beliefBodyText.rectTransform, -PanelHeaderHeight + 2f, 120f);

            // 위 가운데: 큰 알림
            RectTransform banner = CreatePanel(root, "Banner", new Vector2(0.5f, 1f), new Vector2(0f, -170f - ResourceBarUI.Height), new Vector2(640f, 84f)); // 위기 시계(CrisisClockUI) 아래로 (2026-10-30)
            UITheme.ApplyPanelStyle(banner.gameObject, UITheme.HudStripFill);
            bannerPanel = banner.gameObject;
            bannerText = CreateRoleText(banner, "BannerText", Vector2.zero, new Vector2(610f, 74f), UITheme.TextRole.Headline, TextAnchor.MiddleCenter);
            bannerPanel.SetActive(false);
        }

        /// <summary>anchor 한 점에 붙는 패널. pivot을 anchor와 같게 둬서 position이 "그 모서리에서의 거리"가 되게 한다.</summary>
        private RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            UITheme.ApplyPanelStyle(go, UITheme.HudFill);
            return rect;
        }

        /// <summary>사건 정보 열(세로 레이아웃) 안의 패널. 높이는 LayoutElement가 정한다.</summary>
        private RectTransform CreateColumnPanel(RectTransform column, string name, float height, Color fill, out LayoutElement layout)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(column, false);
            UITheme.ApplyPanelStyle(go, fill);
            layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            return (RectTransform)go.transform;
        }

        /// <summary>디자인 규칙의 글자 역할(UITheme.TextRole)로 만드는 텍스트.</summary>
        private Text CreateRoleText(RectTransform parent, string name, Vector2 position, Vector2 size, UITheme.TextRole role, TextAnchor alignment)
        {
            return UITheme.StyleText(CreateText(parent, name, position, size, UITheme.BodySize, UITheme.TextPrimary, alignment), role);
        }

        private Text CreateText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            UITheme.AddShadow(text);
            return text;
        }

        private Button CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, out Text label)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            UITheme.ApplyButtonStyle(image, UITheme.ButtonNormal);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            label = CreateText(rect, "Label", Vector2.zero, size, UITheme.BodySize, UITheme.ButtonText, TextAnchor.MiddleCenter);
            return button;
        }
    }
}
