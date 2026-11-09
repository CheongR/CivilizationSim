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
/// - 선택 인원 0명: 동물을 골랐으면 그 동물(종·무리·상태), 아니면 패널을 숨긴다.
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
    /// 동물 정보 — 이름(종 + 번호)·무리·상태. 동물에는 체력 값이 없어서 체력 줄은 없다.
    /// </summary>
    private string BuildAnimalText(Animal animal)
    {
        AnimalSpecies species = animalManager.GetSpecies(animal);
        string name = species != null ? species.DisplayName : "동물";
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
