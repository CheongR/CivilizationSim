using System.Collections.Generic;
using CivilizationSim.Core;
using CivilizationSim.Simulation;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 맵 위 연출 (2026-10-28 사용자 요청 "이벤트창 및 이펙트"). 개입이 들어간 자리와 그 결과가 생긴 자리에서 짧게 빛나고, 말이 떠오른다.
    /// - 신의 손길: 빙의(금빛 고리), 꿈을 심음(감정 색 빛이 내려앉음) / 꿈을 꿈(빛이 피어오름), 가호(빛기둥), 신탁(보랏빛 기둥)
    /// - 결과: 건물 착공(흙먼지)·완공(금빛 고리 + 반짝임), 아이(분홍 반짝임), 병·죽음(잿빛), 지도자·인물(금빛), 믿음의 탄생(정착지 큰 고리)
    /// 떠오르는 말에는 쓴 믿음도 함께 적는다("믿음 −8") — "개입이 들어갔다"를 그 자리에서 확인한다.
    /// 안개로 안 보이는 곳에서는 아무것도 그리지 않는다(원칙 4). 데이터는 읽기만 한다 — 연출일 뿐 시뮬레이션에 영향이 없다.
    /// 그림은 전부 코드로 만든 부드러운 흰 스프라이트에 색을 곱한 것(이미지 파일 없음). 사냥의 말은 HuntSignViewManager가 따로 맡는다.
    /// </summary>
    public class WorldEffectsManager : MonoBehaviour
    {
        [SerializeField] private GodManager godManager;
        [SerializeField] private TribeManager tribeManager;
        [SerializeField] private AnimalManager animalManager;
        [SerializeField] private HumanMovementSystem movementSystem;
        [SerializeField] private FogOfWar fogOfWar;
        [SerializeField] private BuildingManager buildingManager;
        [SerializeField] private PossessionSystem possessionSystem;
        [SerializeField] private DreamSystem dreamSystem;
        [SerializeField] private BlessingSystem blessingSystem;
        [SerializeField] private OracleSystem oracleSystem;
        [SerializeField] private AwarenessSystem awarenessSystem;
        [SerializeField] private BeliefSystem beliefSystem;
        [SerializeField] private DivinitySystem divinitySystem;
        [SerializeField] private TrialSystem trialSystem;
        [SerializeField] private TrialBoardSystem trialBoardSystem;
        [SerializeField] private BuildingPlannerSystem buildingPlannerSystem;
        [SerializeField] private ToolProgressionSystem toolProgressionSystem;
        [SerializeField] private PopulationGrowthSystem populationGrowthSystem;
        [SerializeField] private DiseaseSystem diseaseSystem;
        [SerializeField] private LeadershipSystem leadershipSystem;
        [SerializeField] private FigureSystem figureSystem;
        [SerializeField] private DeliberationSystem deliberationSystem;
        [SerializeField] private CrossroadsSystem crossroadsSystem;
        [SerializeField] private RivalTribeSystem rivalTribeSystem;
        [SerializeField] private SplitSystem splitSystem;
        [SerializeField] private CrisisSystem crisisSystem;
        [SerializeField] private SimulationClock clock;

        [Header("그리기 순서")]
        [Tooltip("밤의 어둠 — 공중 빛(45) 위, 안개(50) 아래. 안개와 떠오르는 말은 어두워지지 않는다.")]
        [SerializeField] private int nightOrder = 48;
        [Tooltip("발밑 고리·흙먼지 — 사람·건물(1)과 같은 높이.")]
        [SerializeField] private int groundOrder = 1;
        [Tooltip("공중 빛 — 안개(50) 아래라 안개가 덮이면 같이 가려진다.")]
        [SerializeField] private int airOrder = 45;
        [Tooltip("떠오르는 말 — 안개 위(HuntSignViewManager와 같은 60). 보이는 곳에서만 만든다.")]
        [SerializeField] private int textOrder = 60;
        [SerializeField, Min(50)] private int maxParticles = 500;
        [SerializeField, Min(2)] private int maxTexts = 14;
        [SerializeField, Min(0.5f)] private float textSeconds = 2.6f;

        private static readonly Color Gold = new Color(1f, 0.84f, 0.38f);
        private static readonly Color PaleGold = new Color(1f, 0.95f, 0.75f);
        private static readonly Color Violet = new Color(0.78f, 0.58f, 1f);
        private static readonly Color Earth = new Color(0.78f, 0.62f, 0.42f);
        private static readonly Color Ash = new Color(0.72f, 0.72f, 0.72f);
        private static readonly Color Sickly = new Color(0.62f, 0.86f, 0.52f);
        private static readonly Color Blossom = new Color(1f, 0.72f, 0.82f);
        private static readonly Color Council = new Color(0.66f, 0.9f, 0.58f);
        private static readonly Color Outside = new Color(1f, 0.55f, 0.45f);
        private static readonly Vector3 ShadowOffset = new Vector3(0.03f, -0.03f, 0f);

        private enum Shape { Ring, Dot, Star, Beam, Puff }

        private class Particle
        {
            public SpriteRenderer Renderer;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Drag;
            public float Age;
            public float Delay;
            public float Life;
            public float StartScale;
            public float EndScale;
            public bool StretchY; // 빛기둥: 위로 자란다
            public float Wobble;
            public float Seed;
            public Color Color;
        }

        private class FloatingText
        {
            public TextMesh Mesh;
            public TextMesh Shadow;
            public Vector3 Start;
            public float Age;
        }

        private readonly List<Particle> particles = new List<Particle>();
        private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        private readonly List<FloatingText> texts = new List<FloatingText>();
        private readonly Dictionary<Shape, Sprite> sprites = new Dictionary<Shape, Sprite>();
        private readonly System.Random random = new System.Random(4242); // 시뮬레이션 난수와 섞이지 않게 따로
        private SpriteRenderer nightOverlay;

        private void Awake()
        {
            godManager = godManager != null ? godManager : FindAnyObjectByType<GodManager>();
            tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();
            animalManager = animalManager != null ? animalManager : FindAnyObjectByType<AnimalManager>();
            movementSystem = movementSystem != null ? movementSystem : FindAnyObjectByType<HumanMovementSystem>();
            fogOfWar = fogOfWar != null ? fogOfWar : FindAnyObjectByType<FogOfWar>();
            buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
            possessionSystem = possessionSystem != null ? possessionSystem : FindAnyObjectByType<PossessionSystem>();
            dreamSystem = dreamSystem != null ? dreamSystem : FindAnyObjectByType<DreamSystem>();
            blessingSystem = blessingSystem != null ? blessingSystem : FindAnyObjectByType<BlessingSystem>();
            oracleSystem = oracleSystem != null ? oracleSystem : FindAnyObjectByType<OracleSystem>();
            awarenessSystem = awarenessSystem != null ? awarenessSystem : FindAnyObjectByType<AwarenessSystem>();
            beliefSystem = beliefSystem != null ? beliefSystem : FindAnyObjectByType<BeliefSystem>();
            divinitySystem = divinitySystem != null ? divinitySystem : FindAnyObjectByType<DivinitySystem>();
            trialSystem = trialSystem != null ? trialSystem : FindAnyObjectByType<TrialSystem>();
            trialBoardSystem = trialBoardSystem != null ? trialBoardSystem : FindAnyObjectByType<TrialBoardSystem>();
            buildingPlannerSystem = buildingPlannerSystem != null ? buildingPlannerSystem : FindAnyObjectByType<BuildingPlannerSystem>();
            toolProgressionSystem = toolProgressionSystem != null ? toolProgressionSystem : FindAnyObjectByType<ToolProgressionSystem>();
            populationGrowthSystem = populationGrowthSystem != null ? populationGrowthSystem : FindAnyObjectByType<PopulationGrowthSystem>();
            diseaseSystem = diseaseSystem != null ? diseaseSystem : FindAnyObjectByType<DiseaseSystem>();
            leadershipSystem = leadershipSystem != null ? leadershipSystem : FindAnyObjectByType<LeadershipSystem>();
            figureSystem = figureSystem != null ? figureSystem : FindAnyObjectByType<FigureSystem>();
            deliberationSystem = deliberationSystem != null ? deliberationSystem : FindAnyObjectByType<DeliberationSystem>();
            crossroadsSystem = crossroadsSystem != null ? crossroadsSystem : FindAnyObjectByType<CrossroadsSystem>();
            rivalTribeSystem = rivalTribeSystem != null ? rivalTribeSystem : FindAnyObjectByType<RivalTribeSystem>();
            splitSystem = splitSystem != null ? splitSystem : FindAnyObjectByType<SplitSystem>();
            crisisSystem = crisisSystem != null ? crisisSystem : FindAnyObjectByType<CrisisSystem>();
            clock = clock != null ? clock : FindAnyObjectByType<SimulationClock>();
            BuildSprites();
            BuildNightOverlay();
        }

        private void BuildNightOverlay()
        {
            GameObject overlay = new GameObject("NightOverlay");
            overlay.transform.SetParent(transform, false);
            Texture2D white = Texture2D.whiteTexture;
            nightOverlay = overlay.AddComponent<SpriteRenderer>();
            nightOverlay.sprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
            nightOverlay.sortingOrder = nightOrder;
            nightOverlay.enabled = false;
        }

        /// <summary>밤이면 카메라가 보는 곳 위에 어둠을 덮는다. 시뮬레이션에는 영향이 없다.</summary>
        private void UpdateNightOverlay()
        {
            float amount = clock != null ? clock.NightAmount : 0f;
            Camera view = Camera.main;

            if (amount <= 0f || view == null || clock.Config == null)
            {
                nightOverlay.enabled = false;
                return;
            }

            Color tint = clock.Config.NightTint;
            tint.a *= amount;
            nightOverlay.color = tint;
            nightOverlay.enabled = true;

            Vector3 at = view.transform.position;
            nightOverlay.transform.position = new Vector3(at.x, at.y, 0f);
            float height = view.orthographicSize * 2f + 2f;
            nightOverlay.transform.localScale = new Vector3(height * view.aspect + 2f, height, 1f);
        }

        private void OnEnable()
        {
            if (possessionSystem != null) { possessionSystem.PossessionStarted += HandlePossessionStarted; possessionSystem.PossessionEnded += HandlePossessionEnded; }
            if (dreamSystem != null) { dreamSystem.DreamSent += HandleDreamSent; dreamSystem.DreamReceived += HandleDreamReceived; }
            if (blessingSystem != null) { blessingSystem.BlessingGranted += HandleBlessingGranted; blessingSystem.BlessingSucceeded += HandleBlessingSucceeded; blessingSystem.BlessingFailed += HandleBlessingFailed; }
            if (oracleSystem != null) { oracleSystem.OracleInterpreted += HandleOracleInterpreted; oracleSystem.ProphecyResolved += HandleProphecyResolved; oracleSystem.InterpreterBorn += HandleInterpreterBorn; }
            if (awarenessSystem != null) { awarenessSystem.StrangeExperienceGained += HandleStrangeExperience; awarenessSystem.HumanNoticedGod += HandleNoticed; }
            if (beliefSystem != null) { beliefSystem.BeliefBorn += HandleBeliefBorn; beliefSystem.BeliefForgotten += HandleBeliefForgotten; }
            if (divinitySystem != null) divinitySystem.RankUp += HandleRankUp;
            if (trialSystem != null) trialSystem.TrialSucceeded += HandleFirstTrialSucceeded;
            if (trialBoardSystem != null) trialBoardSystem.TrialEnded += HandleTrialEnded;
            if (buildingPlannerSystem != null) { buildingPlannerSystem.BuildingStarted += HandleBuildingStarted; buildingPlannerSystem.BuildingCompleted += HandleBuildingCompleted; }
            if (toolProgressionSystem != null) toolProgressionSystem.ToolTierAdvanced += HandleToolTierAdvanced;
            if (populationGrowthSystem != null) populationGrowthSystem.Born += HandleBorn;
            if (diseaseSystem != null) { diseaseSystem.FellSick += HandleFellSick; diseaseSystem.DiedOfSickness += HandleDiedOfSickness; }
            if (leadershipSystem != null) leadershipSystem.LeaderChanged += HandleLeaderChanged;
            if (figureSystem != null) figureSystem.FigureRecognized += HandleFigureRecognized;
            if (deliberationSystem != null) { deliberationSystem.Started += HandleDeliberationStarted; deliberationSystem.Resolved += HandleDeliberationResolved; deliberationSystem.TiltApplied += HandleDeliberationTilt; }
            if (crossroadsSystem != null) crossroadsSystem.SystemChosen += HandleSystemChosen;
            if (rivalTribeSystem != null) { rivalTribeSystem.Discovered += HandleRivalDiscovered; rivalTribeSystem.Absorbed += HandleAbsorbed; }
            if (splitSystem != null) splitSystem.ClanLeft += HandleClanLeft;
            if (crisisSystem != null) { crisisSystem.CrisisWarned += HandleCrisisWarned; crisisSystem.CrisisApproached += HandleCrisisApproached; crisisSystem.CrisisAverted += HandleCrisisAverted; crisisSystem.CrisisStruck += HandleCrisisStruck; }
        }

        private void OnDisable()
        {
            if (possessionSystem != null) { possessionSystem.PossessionStarted -= HandlePossessionStarted; possessionSystem.PossessionEnded -= HandlePossessionEnded; }
            if (dreamSystem != null) { dreamSystem.DreamSent -= HandleDreamSent; dreamSystem.DreamReceived -= HandleDreamReceived; }
            if (blessingSystem != null) { blessingSystem.BlessingGranted -= HandleBlessingGranted; blessingSystem.BlessingSucceeded -= HandleBlessingSucceeded; blessingSystem.BlessingFailed -= HandleBlessingFailed; }
            if (oracleSystem != null) { oracleSystem.OracleInterpreted -= HandleOracleInterpreted; oracleSystem.ProphecyResolved -= HandleProphecyResolved; oracleSystem.InterpreterBorn -= HandleInterpreterBorn; }
            if (awarenessSystem != null) { awarenessSystem.StrangeExperienceGained -= HandleStrangeExperience; awarenessSystem.HumanNoticedGod -= HandleNoticed; }
            if (beliefSystem != null) { beliefSystem.BeliefBorn -= HandleBeliefBorn; beliefSystem.BeliefForgotten -= HandleBeliefForgotten; }
            if (divinitySystem != null) divinitySystem.RankUp -= HandleRankUp;
            if (trialSystem != null) trialSystem.TrialSucceeded -= HandleFirstTrialSucceeded;
            if (trialBoardSystem != null) trialBoardSystem.TrialEnded -= HandleTrialEnded;
            if (buildingPlannerSystem != null) { buildingPlannerSystem.BuildingStarted -= HandleBuildingStarted; buildingPlannerSystem.BuildingCompleted -= HandleBuildingCompleted; }
            if (toolProgressionSystem != null) toolProgressionSystem.ToolTierAdvanced -= HandleToolTierAdvanced;
            if (populationGrowthSystem != null) populationGrowthSystem.Born -= HandleBorn;
            if (diseaseSystem != null) { diseaseSystem.FellSick -= HandleFellSick; diseaseSystem.DiedOfSickness -= HandleDiedOfSickness; }
            if (leadershipSystem != null) leadershipSystem.LeaderChanged -= HandleLeaderChanged;
            if (figureSystem != null) figureSystem.FigureRecognized -= HandleFigureRecognized;
            if (deliberationSystem != null) { deliberationSystem.Started -= HandleDeliberationStarted; deliberationSystem.Resolved -= HandleDeliberationResolved; deliberationSystem.TiltApplied -= HandleDeliberationTilt; }
            if (crossroadsSystem != null) crossroadsSystem.SystemChosen -= HandleSystemChosen;
            if (rivalTribeSystem != null) { rivalTribeSystem.Discovered -= HandleRivalDiscovered; rivalTribeSystem.Absorbed -= HandleAbsorbed; }
            if (splitSystem != null) splitSystem.ClanLeft -= HandleClanLeft;
            if (crisisSystem != null) { crisisSystem.CrisisWarned -= HandleCrisisWarned; crisisSystem.CrisisApproached -= HandleCrisisApproached; crisisSystem.CrisisAverted -= HandleCrisisAverted; crisisSystem.CrisisStruck -= HandleCrisisStruck; }
        }

        private void LateUpdate()
        {
            UpdateParticles();
            UpdateTexts();
            UpdateNightOverlay();
        }

        // ---------- 신의 손길 ----------

        private void HandlePossessionStarted(Animal animal)
        {
            if (!TryAnimal(animal, out Vector3 at)) return;

            Ring(at, Gold, 0.3f, 2.4f, 0.9f, ground: true);
            Sparkle(at, Gold, 10, 2.2f);
            int cost = possessionSystem != null ? possessionSystem.GetStartCost(animal) : 0;
            Announce(at, "당신이 깃들었다", Gold, cost > 0 ? $"믿음 −{cost}" : null);
        }

        private void HandlePossessionEnded(Animal animal, bool killed)
        {
            if (!TryAnimal(animal, out Vector3 at)) return;

            if (killed)
            {
                Motes(at, Ash, 12, rising: true);
                Announce(at, "깃든 짐승이 쓰러졌다", Ash);
            }
            else
            {
                Ring(at, PaleGold, 2.2f, 0.3f, 0.7f, ground: true); // 오그라드는 고리 — 빙의가 끝남
                Announce(at, "당신이 떠났다", PaleGold);
            }
        }

        private void HandleDreamSent(Human human, DreamEmotion emotion)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Color color = HumanViewManager.GetDreamColor(emotion);
            Motes(at + new Vector3(0f, 0.3f, 0f), color, 14, rising: false); // 빛이 내려앉는다
            Announce(at, $"{DreamEmotionText.DisplayName(emotion)}의 꿈을 심었다", color,
                $"믿음 −{(dreamSystem != null ? dreamSystem.Cost : 0)} · 내일 아침 깨어난다");
        }

        private void HandleDreamReceived(Human human)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Color color = HumanViewManager.GetDreamColor(human.ActiveDream);
            Motes(at, color, 12, rising: true);
            Ring(at, color, 0.2f, 1.4f, 0.8f, ground: true);
            Announce(at, $"{human.Name} — {DreamEmotionText.DisplayName(human.ActiveDream)}의 꿈", color);
        }

        private void HandleBlessingGranted(Human human)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Color color = HumanViewManager.GetBlessingColor(human.ActiveBlessing);
            Pillar(at, color);
            Ring(at, color, 0.3f, 2f, 1f, ground: true);
            int cost = blessingSystem != null ? blessingSystem.GetCost(human.ActiveBlessing) : 0;
            Announce(at, $"{BlessingKindText.DisplayName(human.ActiveBlessing)}의 가호", color, $"믿음 −{cost} · {human.BlessingDaysLeft}일");
        }

        private void HandleBlessingSucceeded(Human human)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Sparkle(at, Gold, 16, 2.8f);
            Ring(at, Gold, 0.3f, 2.6f, 1f, ground: true);
            Announce(at, $"{KoreanText.IGa(human.Name)} 해냈다!", Gold);
        }

        private void HandleBlessingFailed(Human human, bool died)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Motes(at, Ash, 10, rising: true);
            Announce(at, died ? "가호를 입은 채 쓰러졌다" : "가호가 다했다", Ash);
        }

        private void HandleOracleInterpreted(Tribe tribe, Human interpreter, OracleIntent intent, string why)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(interpreter, out Vector3 at)) return;

            Pillar(at, Violet);
            Ring(at, Violet, 0.3f, 2.2f, 1f, ground: true);
            Announce(at, $"\"{OracleText.Intent(intent)}\"", Violet, "신탁");
        }

        private void HandleProphecyResolved(Tribe tribe, OracleIntent intent, bool fulfilled, string credit)
        {
            if (!tribe.IsPlayerControlled) return;

            Human interpreter = oracleSystem != null ? oracleSystem.GetInterpreter(tribe) : null;

            if (!TryHuman(interpreter, out Vector3 at) && !TrySettlement(tribe, out at)) return;

            if (fulfilled)
            {
                Sparkle(at, Gold, 14, 2.4f);
                Announce(at, "말한 대로 되었다", Gold, $"공은 {credit}에게");
            }
            else
            {
                Motes(at, Ash, 10, rising: true);
                Announce(at, "말한 일은 일어나지 않았다", Ash);
            }
        }

        private void HandleInterpreterBorn(Tribe tribe, Human human)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(human, out Vector3 at)) return;

            Ring(at, Violet, 0.3f, 2.2f, 1.1f, ground: true);
            Sparkle(at, Violet, 12, 2f);
            Announce(at, $"신호를 읽는 자 — {human.Name}", Violet);
        }

        private void HandleStrangeExperience(Human human, string reason)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Sparkle(at, PaleGold, 6, 1.4f);
            Announce(at, "…이상하다", PaleGold);
        }

        private void HandleNoticed(Human human, string reason)
        {
            if (!TryHuman(human, out Vector3 at)) return;

            Motes(at, Gold, 14, rising: true);
            Ring(at, Gold, 0.3f, 2.4f, 1.2f, ground: true);
            Announce(at, "무언가가 있다", Gold);
        }

        private void HandleBeliefBorn(Tribe tribe, BeliefContent content, Human by)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            // 정착지 전체로 퍼지는 큰 고리 — 한 사람의 경험이 "함께 믿는 것"이 되었다
            Ring(at, Gold, 0.5f, 7f, 2.2f, ground: true);
            Ring(at, PaleGold, 0.3f, 4.5f, 1.6f, ground: true, delay: 0.35f);
            Sparkle(at, Gold, 18, 3f);

            if (TryHuman(by, out Vector3 byAt))
            {
                Motes(byAt, Gold, 10, rising: true);
            }

            Announce(at, $"\"{content.Name}\"", Gold, "새 믿음");
        }

        private void HandleBeliefForgotten(Tribe tribe, BeliefContent content)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Motes(at, Ash, 10, rising: true);
            Announce(at, $"\"{content.Name}\"", Ash, "잊힌 믿음");
        }

        private void HandleRankUp(DivinityRank rank)
        {
            if (!TrySettlement(godManager != null ? godManager.PlayerTribe : null, out Vector3 at)) return;

            Pillar(at, PaleGold, height: 1.6f);
            Ring(at, PaleGold, 0.5f, 8f, 2.4f, ground: true);
            Sparkle(at, Gold, 20, 3.2f);
            Announce(at, $"당신은 {KoreanText.IGa(DivinityText.Rank(rank))} 되었다", Gold);
        }

        private void HandleFirstTrialSucceeded()
        {
            if (!TrySettlement(godManager != null ? godManager.PlayerTribe : null, out Vector3 at)) return;

            Ring(at, Gold, 0.4f, 5f, 1.6f, ground: true);
            Announce(at, "시련을 넘겼다", Gold);
        }

        private void HandleTrialEnded(Trial trial, bool success)
        {
            if (!success || !TrySettlement(godManager != null ? godManager.PlayerTribe : null, out Vector3 at)) return;

            Ring(at, Gold, 0.4f, 5f, 1.6f, ground: true);
            Announce(at, "시련을 넘겼다", Gold, trial.Reward > 0 ? $"믿음 +{trial.Reward}" : null);
        }

        // ---------- 마을 ----------

        private void HandleBuildingStarted(Tribe tribe, Building building)
        {
            if (!tribe.IsPlayerControlled || !TryBuilding(building, out Vector3 at)) return;

            Dust(at, 9);
            Announce(at, $"{BuildingTypeText.Name(building.Type)} 짓기 시작", Earth, $"나무 −{building.WoodCost}");
        }

        private void HandleBuildingCompleted(Tribe tribe, Building building)
        {
            if (!tribe.IsPlayerControlled || !TryBuilding(building, out Vector3 at)) return;

            Ring(at, Gold, 0.3f, 2.6f + building.Size.x * 0.4f, 1f, ground: true);
            Sparkle(at, Gold, 14, 2.4f);
            Dust(at, 5);
            Announce(at, $"{BuildingTypeText.Name(building.Type)} 완공!", Gold);
        }

        private void HandleToolTierAdvanced(Tribe tribe, ToolTier tier)
        {
            if (!tribe.IsPlayerControlled) return;

            Building workshop = FindBuilding(tribe, BuildingType.Workshop);

            if (!(workshop != null && TryBuilding(workshop, out Vector3 at)) && !TrySettlement(tribe, out at)) return;

            Sparkle(at, new Color(1f, 0.7f, 0.4f), 14, 2.4f);
            Announce(at, $"{ToolTierText.Name(tier)} 도구를 만들었다", Earth);
        }

        // ---------- 사람 ----------

        private void HandleBorn(Tribe tribe, Human child, Human mother)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(mother, out Vector3 at)) return;

            Sparkle(at, Blossom, 9, 1.6f);
            Announce(at, $"아이 {child.Name}", Blossom, "인구 +1");
        }

        private void HandleFellSick(Tribe tribe, Human human, bool newOutbreak)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(human, out Vector3 at)) return;

            Motes(at, Sickly, 7, rising: true);
            Announce(at, newOutbreak ? "병이 돈다" : "앓기 시작했다", Sickly);
        }

        private void HandleDiedOfSickness(Tribe tribe, Human human)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(human, out Vector3 at, requireAlive: false)) return;

            Motes(at, Ash, 14, rising: true);
            Announce(at, $"{KoreanText.IGa(human.Name)} 숨졌다", Ash);
        }

        private void HandleLeaderChanged(Tribe tribe, Human leader, Human previous)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(leader, out Vector3 at)) return;

            Ring(at, Gold, 0.3f, 2.4f, 1.1f, ground: true);
            Sparkle(at, Gold, 8, 1.8f);
            Announce(at, $"지도자 {leader.Name}", Gold);
        }

        private void HandleFigureRecognized(Tribe tribe, Human human)
        {
            if (!tribe.IsPlayerControlled || !TryHuman(human, out Vector3 at)) return;

            Ring(at, Gold, 0.3f, 2.4f, 1.1f, ground: true);
            Sparkle(at, Gold, 14, 2.4f);
            Announce(at, $"'{human.Epithet}'", Gold, "사람들이 이름을 불렀다");
        }

        // ---------- 의논 ----------

        private void HandleDeliberationStarted(Tribe tribe, Deliberation deliberation)
        {
            if (!tribe.IsPlayerControlled || !TryLeaderOrSettlement(tribe, out Vector3 at)) return;

            Ring(at, Council, 0.3f, 2f, 1f, ground: true);
            Announce(at, $"의논 — {deliberation.Title}", Council);
        }

        private void HandleDeliberationResolved(Tribe tribe, Deliberation deliberation, DeliberationOption chosen, string outcome)
        {
            if (!tribe.IsPlayerControlled || !TryLeaderOrSettlement(tribe, out Vector3 at)) return;

            Ring(at, Council, 0.3f, 2.4f, 1f, ground: true);
            Announce(at, $"'{chosen.Label}'", Council, "부족이 정했다");
        }

        /// <summary>
        /// 꿈·가호·신탁이 숙고를 기울인 순간 — 이야기한 사람 자리에 금빛 고리와 "어느 쪽으로" 말을 띄운다.
        /// 그 사람이 안 보이면 지도자나 정착지 자리에 띄운다. 뜻이 돌아섰으면 더 크게.
        /// </summary>
        private void HandleDeliberationTilt(Tribe tribe, Deliberation deliberation, DeliberationTiltInfo info)
        {
            if (!tribe.IsPlayerControlled || info.Leading == null)
            {
                return;
            }

            Vector3 at;

            if (info.Source == null || !TryHuman(info.Source, out at))
            {
                if (!TryLeaderOrSettlement(tribe, out at)) return;
            }

            string what = info.Via == DivineInterventionType.Dream ? "꿈 이야기"
                : info.Via == DivineInterventionType.Blessing ? "가호받은 목소리"
                : info.Via == DivineInterventionType.Oracle ? "신탁"
                : "신의 손길";

            Ring(at, Gold, 0.3f, info.Flipped ? 3f : 1.8f, info.Flipped ? 1.6f : 1f, ground: true);
            Motes(at, PaleGold, info.Flipped ? 16 : 8, rising: true);
            Announce(at, $"{what} → '{info.Leading.Label}' 쪽으로", Gold, info.Flipped ? "부족의 뜻이 돌아섰다" : "숙고가 기울었다");
        }

        private void HandleSystemChosen(Tribe tribe, SocialSystem system)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Ring(at, Gold, 0.5f, 8f, 2.4f, ground: true);
            Sparkle(at, Gold, 20, 3f);
            Announce(at, SocialSystemText.Name(system), Gold, "부족이 갈림길에서 길을 정했다");
        }

        // ---------- 위기 (1단계) ----------

        private void HandleCrisisWarned(Tribe tribe, int daysLeft)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Ring(at, Outside, 0.4f, 6f, 1.6f, ground: true);
            Announce(at, "아우우—", Outside, $"늑대 울음 · {daysLeft}일 안에 닿는다");
        }

        private void HandleCrisisApproached(Tribe tribe, int daysLeft, int distance)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Ring(at, Outside, 0.4f, 4f, 1.2f, ground: true);
            Announce(at, daysLeft <= 1 ? "늑대가 가깝다" : "늑대 울음이 가까워졌다", Outside, $"{daysLeft}일 · {distance}칸");
        }

        private void HandleCrisisAverted(Tribe tribe)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Ring(at, Gold, 0.5f, 6f, 1.8f, ground: true);
            Sparkle(at, Gold, 14, 2.4f);
            Announce(at, "늑대가 비켜 갔다", Gold, "위기를 넘겼다");
        }

        private void HandleCrisisStruck(Tribe tribe, Human victim, int lostFood)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Motes(at, Ash, 18, rising: true);
            if (victim == null && lostFood <= 0)
            {
                Announce(at, "늑대가 왔지만 불가를 지켰다", Outside, "피해 없음");
                return;
            }

            Announce(at, victim != null ? $"늑대가 덮쳤다 — {victim.Name}" : "늑대가 덮쳤다", Outside, $"식량 −{lostFood}");
        }

        // ---------- 바깥 ----------

        private void HandleRivalDiscovered(Tribe rival)
        {
            // 정찰로 본 곳이면 그 정착지에, 그들이 먼저 찾아왔다면 우리 정착지에
            if (!TrySettlement(rival, out Vector3 at) && !TrySettlement(godManager != null ? godManager.PlayerTribe : null, out at)) return;

            Ring(at, Outside, 0.3f, 2.8f, 1.2f, ground: true);
            Announce(at, $"{rival.Name} 사람들", Outside, "다른 사람들이 있다");
        }

        private void HandleAbsorbed(Tribe player, Tribe rival, bool peaceful)
        {
            if (!player.IsPlayerControlled || !TrySettlement(player, out Vector3 at)) return;

            Sparkle(at, peaceful ? Council : Outside, 14, 2.4f);
            Announce(at, $"{rival.Name} 사람들이 들어왔다", peaceful ? Council : Outside);
        }

        private void HandleClanLeft(Tribe tribe, Clan clan, Tribe splinter)
        {
            if (!tribe.IsPlayerControlled || !TrySettlement(tribe, out Vector3 at)) return;

            Motes(at, Ash, 12, rising: true);
            Announce(at, $"{KoreanText.IGa(clan.Name)} 떠났다", Ash);
        }

        // ---------- 자리 찾기 (보이는 곳만) ----------

        private bool Visible(Vector2Int tile) => fogOfWar == null || fogOfWar.IsVisible(tile);

        private bool TryHuman(Human human, out Vector3 at, bool requireAlive = true)
        {
            at = Vector3.zero;

            if (human == null || (requireAlive && !human.IsAlive) || !Visible(human.Position))
            {
                return false;
            }

            at = movementSystem != null && movementSystem.TryGetPrecisePosition(human.Id, out Vector2 precise)
                ? new Vector3(precise.x + 0.5f, precise.y + 0.5f, 0f)
                : new Vector3(human.Position.x + 0.5f, human.Position.y + 0.5f, 0f);
            return true;
        }

        private bool TryAnimal(Animal animal, out Vector3 at)
        {
            at = Vector3.zero;

            if (animal == null || !Visible(animal.Tile))
            {
                return false;
            }

            at = new Vector3(animal.Position.x + 0.5f, animal.Position.y + 0.5f, 0f);
            return true;
        }

        private bool TryBuilding(Building building, out Vector3 at)
        {
            at = new Vector3(building.Position.x + building.Size.x * 0.5f, building.Position.y + building.Size.y * 0.5f, 0f);
            return Visible(building.Position);
        }

        private bool TrySettlement(Tribe tribe, out Vector3 at)
        {
            at = Vector3.zero;

            if (tribe == null || tribe.Dissolved || !Visible(tribe.SettlementPosition))
            {
                return false;
            }

            at = new Vector3(tribe.SettlementPosition.x + 0.5f, tribe.SettlementPosition.y + 0.5f, 0f);
            return true;
        }

        private bool TryLeaderOrSettlement(Tribe tribe, out Vector3 at)
        {
            Human leader = tribeManager != null ? tribeManager.GetLeader(tribe) : null;
            return TryHuman(leader, out at) || TrySettlement(tribe, out at);
        }

        private Building FindBuilding(Tribe tribe, BuildingType type)
        {
            if (buildingManager == null)
            {
                return null;
            }

            IReadOnlyList<Building> buildings = buildingManager.Buildings;

            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].TribeId == tribe.Id && buildings[i].Type == type && buildings[i].IsComplete)
                {
                    return buildings[i];
                }
            }

            return null;
        }

        // ---------- 연출 조각 ----------

        private float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>퍼지거나(from &lt; to) 오그라드는(from &gt; to) 고리.</summary>
        private void Ring(Vector3 at, Color color, float from, float to, float life, bool ground, float delay = 0f)
        {
            Spawn(Shape.Ring, ground ? at + new Vector3(0f, -0.15f, 0f) : at, Vector3.zero, 0f, life, from, to, color, ground ? groundOrder : airOrder, delay);
        }

        /// <summary>사방으로 튀었다가 멎는 반짝임.</summary>
        private void Sparkle(Vector3 at, Color color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Range(0f, Mathf.PI * 2f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.3f, 0f) * speed * Range(0.5f, 1.1f);
                Spawn(Shape.Star, at + new Vector3(0f, 0.2f, 0f), velocity, 3f, Range(0.6f, 1.1f), Range(0.7f, 1f), 0.15f, color, airOrder, Range(0f, 0.12f));
            }
        }

        /// <summary>빛 알갱이 — 피어오르거나(rising) 위에서 내려앉는다.</summary>
        private void Motes(Vector3 at, Color color, int count, bool rising)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(Range(-0.45f, 0.45f), Range(-0.2f, 0.2f), 0f);
                Particle particle = rising
                    ? Spawn(Shape.Dot, at + offset, new Vector3(0f, Range(0.6f, 1.2f), 0f), 0.4f, Range(1.1f, 1.7f), Range(0.9f, 1.3f), 0.4f, color, airOrder, Range(0f, 0.4f))
                    : Spawn(Shape.Dot, at + offset + new Vector3(0f, Range(1.4f, 2.2f), 0f), new Vector3(0f, -Range(1.1f, 1.6f), 0f), 0.6f, Range(1f, 1.4f), Range(0.9f, 1.3f), 0.5f, color, airOrder, Range(0f, 0.5f));

                if (particle != null)
                {
                    particle.Wobble = 0.08f;
                }
            }
        }

        /// <summary>위에서 내리꽂히는 빛기둥(가호·신탁) + 발밑에서 오르는 알갱이.</summary>
        private void Pillar(Vector3 at, Color color, float height = 1f)
        {
            Particle beam = Spawn(Shape.Beam, at + new Vector3(0f, -0.35f, 0f), Vector3.zero, 0f, 1.5f, 0.15f * height, height, color, airOrder, 0f);

            if (beam != null)
            {
                beam.StretchY = true;
            }

            Motes(at, color, 8, rising: true);
        }

        /// <summary>흙먼지 — 착공.</summary>
        private void Dust(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Range(0f, Mathf.PI * 2f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle) * Range(0.5f, 1.2f), Range(0.1f, 0.5f), 0f);
                Spawn(Shape.Puff, at + new Vector3(Range(-0.3f, 0.3f), -0.3f, 0f), velocity, 2.5f, Range(0.7f, 1.1f), Range(0.4f, 0.6f), Range(0.9f, 1.3f),
                    Color.Lerp(Earth, Ash, Range(0f, 0.5f)), groundOrder, Range(0f, 0.2f));
            }
        }

        private Particle Spawn(Shape shape, Vector3 position, Vector3 velocity, float drag, float life, float startScale, float endScale, Color color, int order, float delay)
        {
            if (particles.Count >= maxParticles)
            {
                return null; // 빨리 감기 등으로 한꺼번에 몰리면 더 그리지 않는다
            }

            SpriteRenderer renderer = pool.Count > 0 ? pool.Pop() : CreateRenderer();
            renderer.sprite = sprites[shape];
            renderer.sortingOrder = order;
            renderer.color = Color.clear;
            renderer.transform.position = position;
            renderer.transform.localScale = Vector3.one * startScale;
            renderer.enabled = true;

            var particle = new Particle
            {
                Renderer = renderer,
                Position = position,
                Velocity = velocity,
                Drag = drag,
                Life = life,
                Delay = delay,
                StartScale = startScale,
                EndScale = endScale,
                Seed = Range(0f, 10f),
                Color = color,
            };

            particles.Add(particle);
            return particle;
        }

        private SpriteRenderer CreateRenderer()
        {
            GameObject go = new GameObject("Effect");
            go.transform.SetParent(transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        private void UpdateParticles()
        {
            float dt = Time.deltaTime;

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];

                if (p.Delay > 0f)
                {
                    p.Delay -= dt;
                    continue;
                }

                p.Age += dt;
                float t = p.Age / p.Life;

                if (t >= 1f)
                {
                    p.Renderer.enabled = false;
                    pool.Push(p.Renderer);
                    particles.RemoveAt(i);
                    continue;
                }

                p.Position += p.Velocity * dt;
                p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
                float sway = p.Wobble > 0f ? Mathf.Sin(p.Age * 5f + p.Seed) * p.Wobble : 0f;
                p.Renderer.transform.position = p.Position + new Vector3(sway, 0f, 0f);

                float eased = 1f - (1f - t) * (1f - t); // 처음엔 빠르고 끝에서 느려진다
                float scale = Mathf.Lerp(p.StartScale, p.EndScale, eased);
                p.Renderer.transform.localScale = p.StretchY ? new Vector3(1f, scale, 1f) : Vector3.one * scale;

                float alpha = Mathf.Min(1f, t / 0.12f) * (t < 0.55f ? 1f : 1f - (t - 0.55f) / 0.45f);
                Color color = p.Color;
                color.a *= alpha;
                p.Renderer.color = color;
            }
        }

        // ---------- 떠오르는 말 ----------

        private void Announce(Vector3 at, string message, Color color, string sub = null)
        {
            if (texts.Count >= maxTexts)
            {
                RemoveText(0); // 가장 오래된 것부터 치운다
            }

            Vector3 start = at + new Vector3(0f, 0.95f, 0f);

            // 같은 자리에 아직 떠 있는 말이 있으면 그 위로 쌓는다(HuntSignViewManager와 같은 규칙)
            for (int i = 0; i < texts.Count; i++)
            {
                if (Mathf.Abs(texts[i].Start.x - start.x) < 2f && Mathf.Abs(texts[i].Start.y - start.y) < 0.42f)
                {
                    start.y += 0.45f;
                    i = -1;
                }
            }

            string body = sub != null ? $"{message}\n<size=36>{sub}</size>" : message;
            TextMesh shadow = CreateTextMesh(body, new Color(0.08f, 0.06f, 0.04f, 0.9f), textOrder);
            TextMesh mesh = CreateTextMesh(body, color, textOrder + 1);
            shadow.transform.position = start + ShadowOffset;
            mesh.transform.position = start;
            texts.Add(new FloatingText { Mesh = mesh, Shadow = shadow, Start = start });
        }

        private TextMesh CreateTextMesh(string message, Color color, int order)
        {
            GameObject go = new GameObject("EffectText");
            go.transform.SetParent(transform, false);
            TextMesh mesh = go.AddComponent<TextMesh>();
            Font font = CivilizationSim.UI.UITheme.Font;
            mesh.font = font;
            mesh.text = message;
            mesh.fontSize = 48;
            mesh.characterSize = 0.05f;
            mesh.richText = true;
            mesh.anchor = TextAnchor.LowerCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }

        private void UpdateTexts()
        {
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                FloatingText text = texts[i];
                text.Age += Time.deltaTime;
                float t = text.Age / textSeconds;

                if (t >= 1f || text.Mesh == null)
                {
                    RemoveText(i);
                    continue;
                }

                // 처음 0.25초 동안 살짝 커지며 나타나고, 끝 30%에서 사라진다
                float pop = t < 0.1f ? Mathf.Lerp(0.7f, 1f, t / 0.1f) : 1f;
                float alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                Vector3 position = text.Start + new Vector3(0f, t * 0.55f, 0f);
                text.Mesh.transform.position = position;
                text.Mesh.transform.localScale = Vector3.one * pop;
                Color color = text.Mesh.color;
                color.a = alpha;
                text.Mesh.color = color;

                if (text.Shadow != null)
                {
                    text.Shadow.transform.position = position + ShadowOffset;
                    text.Shadow.transform.localScale = Vector3.one * pop;
                    Color shadowColor = text.Shadow.color;
                    shadowColor.a = alpha * 0.9f;
                    text.Shadow.color = shadowColor;
                }
            }
        }

        private void RemoveText(int index)
        {
            FloatingText text = texts[index];

            if (text.Mesh != null) Destroy(text.Mesh.gameObject);
            if (text.Shadow != null) Destroy(text.Shadow.gameObject);

            texts.RemoveAt(index);
        }

        // ---------- 코드로 만드는 그림 (흰색 — 색은 SpriteRenderer.color로 곱한다) ----------

        private void BuildSprites()
        {
            sprites[Shape.Ring] = MakeSprite(64, 64, new Vector2(0.5f, 0.5f), (x, y, w, h) =>
            {
                float d = Distance(x, y, w, h);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
                float glow = d < 0.86f ? 0.18f * d / 0.86f : 0f; // 안쪽은 바깥으로 갈수록 살짝 밝다
                return Mathf.Max(ring, glow);
            });

            sprites[Shape.Dot] = MakeSprite(8, 8, new Vector2(0.5f, 0.5f), (x, y, w, h) => Mathf.Pow(Mathf.Clamp01(1f - Distance(x, y, w, h)), 1.4f));

            sprites[Shape.Star] = MakeSprite(16, 16, new Vector2(0.5f, 0.5f), (x, y, w, h) =>
            {
                float dx = Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                float dy = Mathf.Abs((y - (h - 1) * 0.5f) / ((h - 1) * 0.5f));
                float cross = Mathf.Max(Mathf.Clamp01(1f - dx) * Mathf.Clamp01(1f - dy / 0.2f), Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx / 0.2f));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.4f);
                return Mathf.Max(cross, core);
            });

            // 빛기둥 — 아래(발밑)가 밝고 위로 갈수록 옅어진다. 피벗이 아래라 세로로만 늘린다.
            sprites[Shape.Beam] = MakeSprite(16, 128, new Vector2(0.5f, 0f), (x, y, w, h) =>
            {
                float dx = Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                float across = Mathf.Pow(Mathf.Clamp01(1f - dx), 1.6f);
                float along = Mathf.Pow(1f - y / (float)(h - 1), 0.8f);
                return across * along * 0.85f;
            });

            sprites[Shape.Puff] = MakeSprite(16, 16, new Vector2(0.5f, 0.5f), (x, y, w, h) =>
            {
                float d = Distance(x, y, w, h);
                return 0.55f * Mathf.Pow(Mathf.Clamp01(1f - d), 0.9f);
            });
        }

        private static float Distance(int x, int y, int w, int h)
        {
            float dx = (x - (w - 1) * 0.5f) / ((w - 1) * 0.5f);
            float dy = (y - (h - 1) * 0.5f) / ((h - 1) * 0.5f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static Sprite MakeSprite(int width, int height, Vector2 pivot, System.Func<int, int, int, int, float> alpha)
        {
            // 부드러운 빛이라 Bilinear — 사람·타일 같은 픽셀아트(Point)와 달리 번지듯 보이게
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x, y, width, height))));
                }
            }

            texture.Apply();
            // 사람 스프라이트와 같은 PPU 32 — 32px = 1칸 (고리 64px = 지름 2칸)
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, 32f);
        }
    }
}
