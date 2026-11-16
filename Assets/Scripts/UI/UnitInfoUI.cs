using System.Collections.Generic;
using CivilizationSim.Jobs;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using CivilizationSim.World;
using UnityEngine;
using UnityEngine.UI;

namespace CivilizationSim.UI
{
/// <summary>
/// UnitSelector가 선택한 유닛의 정보를 화면에 보여주는 패널.
///
/// - 선택 인원 0명: 정착지(모닥불·이웃 부족 표시)를 골랐으면 그 부족(사람·지도자·창고·건물·도구·기질·믿음·주변 땅),
///   동물을 골랐으면 그 동물(종·무리·상태), 아니면 패널을 숨긴다.
/// - 선택 인원 1명: 그 사람의 상세 정보(체력/배고픔/상태/소속 부족/현재 작업)를 보여준다.
///   정보 공개 규칙(CLAUDE.md 6.1): 이름·체력·상태 수치는 누구나, 현재 작업은 플레이어 부족 사람만,
///   신뢰·권위·재능은 믿는 자·지도자만 보인다.
/// - 선택 인원 2명 이상: "N명 선택됨"만 보여준다 — 여러 명을 한꺼번에 자세히 보여주는 건
///   지금 범위 밖(4번 스펙에 없음). 필요해지면 나중에 목록 형태로 확장한다.
///
/// SimulationHud와 같은 방식으로, 이 오브젝트에는 빈 RectTransform(Panel)만 있으면 되고
/// 실제 글자는 여기서 코드로 만든다. 패널의 화면 위치/크기는 Inspector에서 이 오브젝트의
/// RectTransform으로 직접 잡는다.
/// </summary>
public class UnitInfoUI : MonoBehaviour
{
    [SerializeField] private UnitSelector unitSelector;
    [SerializeField] private HumanManager humanManager;
    [SerializeField] private JobManager jobManager;
    [SerializeField] private TribeManager tribeManager;
    [SerializeField] private AnimalManager animalManager;
    [SerializeField] private FogOfWar fogOfWar;
    [SerializeField] private BuildingManager buildingManager;
    [SerializeField] private WorldGenerator worldGenerator;
    private MeaningSystem meaningSystem;
    [Tooltip("부족 정보의 '주변 땅'을 세는 반경(칸).")]
    [SerializeField, Min(1)] private int surroundingRadius = 10;

    private Image background;
    private Text bodyText;

    private void Awake()
    {
        if (unitSelector == null)
        {
            unitSelector = FindAnyObjectByType<UnitSelector>();
        }

        if (humanManager == null)
        {
            humanManager = FindAnyObjectByType<HumanManager>();
        }

        if (jobManager == null)
        {
            jobManager = FindAnyObjectByType<JobManager>();
        }

        if (tribeManager == null)
        {
            tribeManager = FindAnyObjectByType<TribeManager>();
        }

        if (animalManager == null)
        {
            animalManager = FindAnyObjectByType<AnimalManager>();
        }

        if (fogOfWar == null)
        {
            fogOfWar = FindAnyObjectByType<FogOfWar>();
        }

        buildingManager = buildingManager != null ? buildingManager : FindAnyObjectByType<BuildingManager>();
        worldGenerator = worldGenerator != null ? worldGenerator : FindAnyObjectByType<WorldGenerator>();

        BuildUi();
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (unitSelector == null || humanManager == null)
        {
            SetPanelVisible(false);
            return;
        }

        int count = unitSelector.SelectedCount;

        if (count <= 0 && unitSelector.HasSelectedTribe)
        {
            Tribe tribe = tribeManager != null ? tribeManager.GetTribe(unitSelector.SelectedTribeId) : null;

            if (tribe == null || tribe.Dissolved)
            {
                unitSelector.ClearTribeSelection();
                SetPanelVisible(false);
                return;
            }

            SetPanelVisible(true);
            bodyText.text = BuildTribeText(tribe);
            return;
        }

        if (count <= 0)
        {
            Animal animal = unitSelector.HasSelectedAnimal && animalManager != null ? animalManager.GetAnimal(unitSelector.SelectedAnimalId) : null;

            // 고른 동물이 죽었거나 안개 속으로 사라지면 선택을 푼다(플레이어는 보이는 것만 안다 — 3번 원칙 4).
            if (animal == null || !animal.IsAlive || (fogOfWar != null && !fogOfWar.IsVisible(animal.Tile)))
            {
                if (unitSelector.HasSelectedAnimal)
                {
                    unitSelector.ClearAnimalSelection();
                }

                SetPanelVisible(false);
                return;
            }

            SetPanelVisible(true);
            bodyText.text = BuildAnimalText(animal);
            return;
        }

        SetPanelVisible(true);

        if (count == 1)
        {
            int singleId = GetFirstSelectedId();
            Human human = humanManager.GetHuman(singleId);
            bodyText.text = human != null ? BuildSingleUnitText(human) : "선택한 유닛을 찾을 수 없음";
        }
        else
        {
            bodyText.text = $"{count}명 선택됨";
        }
    }

    private int GetFirstSelectedId()
    {
        foreach (int id in unitSelector.SelectedHumanIds)
        {
            return id;
        }

        return -1;
    }

    private string BuildSingleUnitText(Human human)
    {
        string tribeName = "없음";
        bool isLeader = false;
        bool isPlayerMember = false;

        if (tribeManager != null && human.HasTribe)
        {
            Tribe tribe = tribeManager.GetTribe(human.TribeId);
            tribeName = tribe != null ? tribe.Name : "없음";
            isLeader = tribe != null && tribe.LeaderId == human.Id;
            isPlayerMember = tribe != null && tribe.IsPlayerControlled;
        }

        // 숨은 재능은 마음의 해상도가 깊을 때만 보인다(GameConcept.md 7.9). ⚠ 임시: 지금은 "믿는 자이거나 지도자"면 보인다 —
        // 마음의 해상도 단계 기준이 정해지면 그 규칙으로 바꾼다. 신뢰·권위도 같은 조건(2026-10-30, 3번 원칙 4).
        string talentText = human.IsBeliever || isLeader
            ? HumanTalentText.DisplayName(human.Talent, human.TalentGrade)
            : "알 수 없음";

        string jobText = "없음";

        if (jobManager != null && human.HasJob)
        {
            Job job = jobManager.GetJob(human.CurrentJobId);

            if (job != null)
            {
                jobText = GetJobDisplayName(job.Type);
            }
        }

        // v2: 믿음은 지금은 그대로 숫자로 보여준다(디버그). "마음의 해상도"(믿음에 따라 행동/감정/생각만 보이기)는
        // 알아차림·시야 단계에서 이 표시를 바꾼다.
        string role = human.IsInterpreter ? $"  — 해석자({(human.InterpreterStyle == InterpreterStyle.Shaman ? "무당" : "점술가")})" : "";
        string figure = human.IsMajorFigure ? $"  — '{human.Epithet}'" : "";
        return $"{human.Name} (#{human.Id}){(isLeader ? "  — 지도자" : "")}{role}{figure}  명성 {human.Fame:0}\n"
            + $"믿음 공유: {human.Belief} / 100  (이상한 경험 {human.StrangeExperience})\n"
            + (human.IsBeliever || isLeader
                ? $"신뢰: {human.Trust:0} / 100  권위: {human.Authority:0}  재능: {talentText}\n"
                : "신뢰·권위·재능: 알 수 없음 (믿음을 깊이 나누지 않은 사람)\n")
            + $"꿈: {GetDreamText(human)}{(human.HasBlessing ? $"  · 가호: {BlessingKindText.DisplayName(human.ActiveBlessing)} {human.BlessingDaysLeft}일" : "")}\n"
            + $"상태: {GetStateDisplayName(human.State)}\n"
            + $"체력: {human.Health} / 100\n"
            + $"배고픔: {human.Hunger} / 100   피로: {human.Fatigue:0} / 100\n"
            + $"소속 부족: {tribeName}{GetClanText(human)}{(human.Sick ? $"  · 앓는 중({human.SickDaysLeft}일)" : "")}"
            + (isPlayerMember ? $"\n현재 작업: {jobText}" : "");
    }

    /// <summary>
    /// 부족 정보 — 정착지나 이웃 부족 표시를 클릭했을 때. 시작할 때 머물 부족을 고르는 재료이기도 하다(부족 고르기).
    /// 사람 유닛으로 사는 부족: 사람 수·지도자·창고·건물·도구·기질·믿음·주변 땅. 이웃 부족(수치): 대략의 사람 수·도구·관계·기질·믿음·주변 땅.
    /// ⚠ 임시: 기질은 수치 대신 낮음/보통/높음 말로, 믿음은 강한 것 3개 이름만 보여 준다 — 마음의 해상도(3번 원칙 4) 기준이 정해지면 그 규칙으로 바꾼다.
    /// </summary>
    private string BuildTribeText(Tribe tribe)
    {
        var text = new System.Text.StringBuilder();
        string tag = tribe.IsPlayerControlled ? "  — 당신이 머무는 부족" : tribe.IsNumeric ? "  — 이웃 부족" : "";
        text.Append(UITheme.Strong(tribe.Name)).Append(tag).Append('\n');

        if (tribe.IsNumeric)
        {
            int rough = Mathf.Max(5, Mathf.RoundToInt(tribe.Population / 5f) * 5);
            text.Append($"사람 약 {rough}명 · 도구 {ToolTierText.Name(tribe.ToolTier)}\n");
            Tribe player = tribeManager != null ? tribeManager.GetPlayerTribe() : null;

            if (player != null)
            {
                text.Append($"우리와의 사이: {RelationText(tribe.GetRelationState(player.Id))}\n");
            }
        }
        else
        {
            int alive = 0;

            for (int i = 0; i < humanManager.Humans.Count; i++)
            {
                if (humanManager.Humans[i].IsAlive && humanManager.Humans[i].TribeId == tribe.Id)
                {
                    alive++;
                }
            }

            Human leader = tribe.HasLeader ? humanManager.GetHuman(tribe.LeaderId) : null;
            text.Append($"사람 {alive}명 · 지도자 {(leader != null ? leader.Name : "없음")}\n");
            text.Append($"창고: 식량 {tribe.TotalFood} · 나무 {tribe.StoredWood} · 돌 {tribe.StoredStone}\n");
            text.Append($"건물: {BuildingsText(tribe)}\n");
            text.Append($"도구: {ToolTierText.Name(tribe.ToolTier)}\n");
        }

        text.Append($"기질: 무력 {TraitText(tribe.Militancy)} · 결속 {TraitText(tribe.Cohesion)} · 전통 {TraitText(tribe.Tradition)}\n");
        text.Append($"믿음: {BeliefsText(tribe)}\n");

        if (!tribe.IsNumeric)
        {
            string rumors = RumorsText(tribe);

            if (rumors != null)
            {
                text.Append($"도는 이야기: {rumors}\n");
            }
        }

        text.Append($"주변 {surroundingRadius}칸: {SurroundingText(tribe.SettlementPosition)}");
        return text.ToString();
    }

    /// <summary>이 부족 사람들이 아는 특이 개체(본 사람 + 이야기로 들은 사람) — 이름, 정착지에서 본 방향, 아는 사람 수. 아무도 모르면 null.</summary>
    private string RumorsText(Tribe tribe)
    {
        if (animalManager == null)
        {
            return null;
        }

        var counts = new Dictionary<int, int>();

        for (int i = 0; i < humanManager.Humans.Count; i++)
        {
            Human human = humanManager.Humans[i];

            if (!human.IsAlive || human.TribeId != tribe.Id)
            {
                continue;
            }

            for (int k = 0; k < human.KnownSacredAnimals.Count; k++)
            {
                int id = human.KnownSacredAnimals[k];
                counts.TryGetValue(id, out int n);
                counts[id] = n + 1;
            }
        }

        if (counts.Count == 0)
        {
            return null;
        }

        var parts = new List<string>();

        foreach (KeyValuePair<int, int> pair in counts)
        {
            Animal animal = animalManager.GetAnimal(pair.Key);

            if (animal == null)
            {
                continue;
            }

            parts.Add($"{animalManager.GetDisplayName(animal)}({DirectionText(tribe.SettlementPosition, animal.Tile)}, {pair.Value}명이 앎)");
        }

        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    private static string DirectionText(Vector2Int from, Vector2Int to)
    {
        Vector2 d = to - from;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        string[] names = { "동", "북동", "북", "북서", "서", "남서", "남", "남동" };
        return names[Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8] + "쪽";
    }

    private string BuildingsText(Tribe tribe)
    {
        if (buildingManager == null)
        {
            return "알 수 없음";
        }

        var counts = new Dictionary<BuildingType, int>();
        int pending = 0;

        for (int i = 0; i < buildingManager.Buildings.Count; i++)
        {
            Building building = buildingManager.Buildings[i];

            if (building.TribeId != tribe.Id)
            {
                continue;
            }

            if (!building.IsComplete)
            {
                pending++;
                continue;
            }

            counts.TryGetValue(building.Type, out int n);
            counts[building.Type] = n + 1;
        }

        if (counts.Count == 0 && pending == 0)
        {
            return "아직 없음";
        }

        var parts = new List<string>();

        foreach (KeyValuePair<BuildingType, int> pair in counts)
        {
            parts.Add($"{BuildingTypeText.Name(pair.Key)} {pair.Value}");
        }

        if (pending > 0)
        {
            parts.Add($"짓는 중 {pending}");
        }

        return string.Join(" · ", parts);
    }

    private string BeliefsText(Tribe tribe)
    {
        meaningSystem = meaningSystem != null ? meaningSystem : FindAnyObjectByType<MeaningSystem>();
        string sayings = meaningSystem != null ? meaningSystem.Describe(tribe.Id) : "";

        if (tribe.BeliefContents.Count == 0)
        {
            return sayings.Length > 0 ? sayings : "아직 함께 믿는 것이 없다";
        }

        var beliefs = new List<BeliefContent>(tribe.BeliefContents);
        beliefs.Sort((a, b) => b.Strength.CompareTo(a.Strength));
        var names = new List<string>();

        for (int i = 0; i < beliefs.Count && i < 3; i++)
        {
            names.Add($"'{beliefs[i].Name}'");
        }

        return string.Join(", ", names) + (beliefs.Count > 3 ? $" 외 {beliefs.Count - 3}" : "") + (sayings.Length > 0 ? " · " + sayings : "");
    }

    /// <summary>정착지 둘레의 땅 — 많은 지형 두 가지의 비율, 물이 가까운지, 야생 식량이 있는 칸 수.</summary>
    private string SurroundingText(Vector2Int center)
    {
        if (worldGenerator == null || !worldGenerator.HasGeneratedWorld)
        {
            return "알 수 없음";
        }

        var counts = new Dictionary<TileType, int>();
        int total = 0;
        int foodTiles = 0;
        bool water = false;
        int r = surroundingRadius;

        for (int y = center.y - r; y <= center.y + r; y++)
        {
            for (int x = center.x - r; x <= center.x + r; x++)
            {
                if ((x - center.x) * (x - center.x) + (y - center.y) * (y - center.y) > r * r
                    || !worldGenerator.TryGetTileData(new Vector2Int(x, y), out TileData tile))
                {
                    continue;
                }

                total++;
                counts.TryGetValue(tile.TerrainType, out int n);
                counts[tile.TerrainType] = n + 1;
                water |= tile.TerrainType == TileType.Water || tile.TerrainType == TileType.River || tile.TerrainType == TileType.Coast || tile.TerrainType == TileType.Wetland;

                if (tile.FoodAmount > 0)
                {
                    foodTiles++;
                }
            }
        }

        var sorted = new List<KeyValuePair<TileType, int>>(counts);
        sorted.Sort((a, b) => b.Value.CompareTo(a.Value));
        var parts = new List<string>();

        for (int i = 0; i < sorted.Count && i < 2; i++)
        {
            parts.Add($"{TerrainText(sorted[i].Key)} {100 * sorted[i].Value / Mathf.Max(1, total)}%");
        }

        parts.Add(water ? "물 가까움" : "물 없음");
        parts.Add($"열매 있는 칸 {foodTiles}");
        return string.Join(" · ", parts);
    }

    private static string TraitText(int value)
    {
        return value < 20 ? "낮음" : value < 50 ? "보통" : "높음";
    }

    private static string RelationText(TribeRelationState state)
    {
        switch (state)
        {
            case TribeRelationState.Friendly: return "가깝다";
            case TribeRelationState.Hostile: return "적대적이다";
            default: return "덤덤하다";
        }
    }

    private static string TerrainText(TileType type)
    {
        switch (type)
        {
            case TileType.Plain: return "평원";
            case TileType.Forest: return "숲";
            case TileType.Hill: return "언덕";
            case TileType.Mountain: return "산";
            case TileType.Water: return "물";
            case TileType.River: return "강";
            case TileType.Coast: return "물가";
            case TileType.Wetland: return "습지";
            case TileType.Floodplain: return "범람원";
            case TileType.Shrub: return "덤불";
            default: return type.ToString();
        }
    }

    /// <summary>
    /// 동물 정보 — 이름(종 + 번호)·무리·상태. 동물에는 체력 값이 없어서 체력 줄은 없다.
    /// </summary>
    private string BuildAnimalText(Animal animal)
    {
        string name = animalManager.GetDisplayName(animal) + (animal.IsSacred ? "  — 영묘한 짐승" : "") + (animal.IsAlpha ? " · 무리의 우두머리" : "");
        string state;

        if (animal.IsPossessed)
        {
            state = "당신이 깃들어 있음";
        }
        else if (animal.IsFleeing)
        {
            state = "달아나는 중";
        }
        else if (animal.IsHunting)
        {
            state = "먹이를 쫓는 중";
        }
        else if (animal.IsSleeping)
        {
            state = "자는 중";
        }
        else if (animal.IsResting)
        {
            state = "쉬는 중";
        }
        else if (animal.HasTarget)
        {
            state = "움직이는 중";
        }
        else
        {
            state = "머무는 중";
        }

        return $"{name} (#{animal.Id})\n"
            + $"무리: #{animal.HerdId}\n"
            + $"상태: {state}";
    }

    private string GetClanText(Human human)
    {
        if (!human.HasClan || tribeManager == null)
        {
            return "";
        }

        for (int i = 0; i < tribeManager.Tribes.Count; i++)
        {
            Clan clan = tribeManager.Tribes[i].GetClan(human.ClanId);

            if (clan != null)
            {
                return $" / {clan.Name}";
            }
        }

        return "";
    }

    private static string GetDreamText(Human human)
    {
        if (human.PendingDream != DreamEmotion.None)
        {
            return $"{DreamEmotionText.DisplayName(human.PendingDream)} (오늘 밤)";
        }

        return human.ActiveDream != DreamEmotion.None
            ? $"{DreamEmotionText.DisplayName(human.ActiveDream)} ({human.DreamDaysLeft}일 남음)"
            : "없음";
    }

    private static string GetStateDisplayName(HumanState state)
    {
        switch (state)
        {
            case HumanState.Idle: return "대기";
            case HumanState.Wandering: return "배회";
            case HumanState.SeekingFood: return "식량 찾는 중";
            case HumanState.Moving: return "이동 중";
            case HumanState.Eating: return "식사 중";
            case HumanState.Gathering: return "채집 중";
            case HumanState.ReturningToSettlement: return "복귀 중";
            case HumanState.WorkingJob: return "작업 중";
            case HumanState.Resting: return "쉬는 중";
            case HumanState.Talking: return "대화 중";
            case HumanState.Sleeping: return "자는 중";
            default: return state.ToString();
        }
    }

    private static string GetJobDisplayName(JobType type)
    {
        switch (type)
        {
            case JobType.GatherFood: return "식량 채집";
            case JobType.ChopWood: return "나무 채집";
            case JobType.Build: return "건설";
            case JobType.Haul: return "운반";
            case JobType.Move: return "이동";
            case JobType.FoundSettlement: return "정착지 건설";
            case JobType.MineStone: return "돌 채굴";
            case JobType.MineOre: return "광석 채굴";
            case JobType.Farm: return "농경";
            case JobType.Hunt: return "사냥";
            case JobType.SetFire: return "불 놓기";
            case JobType.FollowSign: return "신기한 짐승을 따라가는 중";
            default: return type.ToString();
        }
    }

    // 이 스크립트가 붙은 오브젝트 자체를 SetActive(false)로 끄면 Update()도 같이 멈춰서
    // 다시 선택했을 때 패널이 살아나지 못한다. 그래서 오브젝트는 항상 켜둔 채
    // 배경/글자만 껐다 켰다 한다.
    private void SetPanelVisible(bool visible)
    {
        UITheme.SetPanelVisible(background, visible);
        bodyText.gameObject.SetActive(visible);
    }

    private void BuildUi()
    {
        background = UITheme.ApplyPanelStyle(gameObject, UITheme.HudFill);

        VerticalLayoutGroup layout = GetOrAddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 10, 10);
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;

        ContentSizeFitter fitter = GetOrAddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textGo = new GameObject("Body", typeof(RectTransform));
        textGo.transform.SetParent(transform, false);

        bodyText = UITheme.StyleText(textGo.AddComponent<Text>(), UITheme.TextRole.Body);
        bodyText.alignment = TextAnchor.UpperLeft;

        LayoutElement layoutElement = textGo.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = 200f;
    }

    private T GetOrAddComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }
}
}
