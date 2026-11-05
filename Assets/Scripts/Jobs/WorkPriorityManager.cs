using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Jobs
{
/// <summary>
/// 작업 종류별 우선순위를 들고 있는 곳. 4번 스펙의 "작업 우선순위 시스템"
/// — JobAssignmentSystem이 유휴 인원에게 일을 줄 때 이 순서를 따른다.
///
/// ⚠ v2 (2026-10-19): 플레이어 편집 UI(WorkPriorityUI)는 제거했다 — 이제 값은 씬에 저장된 부족 기본값일 뿐이다.
/// M0 "행동 점수" 단계에서 "기본 점수 + 플레이어의 가중치" 합산 방식(가벼운 Utility)으로 대체될 예정.
///
/// 우선순위는 0~3 사이 값이다: 0 = 이 작업 안 함(끔), 1 = 최우선, 2 = 보통, 3 = 나중에.
/// 숫자가 작을수록 먼저 처리된다.
///
/// 지금은 실제로 Job을 만드는 작업 종류(GatherFood, ChopWood)만 들어있다.
/// Build/Haul(채광은 JobType 자체가 아직 없음) 잡 생성 로직이 생기면
/// 아래 priorities 목록에 한 줄만 추가하면 된다.
/// </summary>
public class WorkPriorityManager : MonoBehaviour
{
    public const int PriorityOff = 0;
    public const int PriorityMin = 0;
    public const int PriorityMax = 3;

    [System.Serializable]
    public class PriorityEntry
    {
        public JobType Type;
        [Range(PriorityMin, PriorityMax)] public int Priority = 2;
    }

    [Header("작업 우선순위 (미확정 밸런스 값 — 여기서 바꾸면 됨)")]
    [Tooltip("0=끔, 1=최우선, 2=보통, 3=나중에. 식량은 굶주림과 직결되어 기본값을 더 높게(1) 잡았다.")]
    [SerializeField]
    private List<PriorityEntry> priorities = new List<PriorityEntry>
    {
        new PriorityEntry { Type = JobType.GatherFood, Priority = 1 },
        new PriorityEntry { Type = JobType.ChopWood, Priority = 2 },
        new PriorityEntry { Type = JobType.Build, Priority = 2 },
        new PriorityEntry { Type = JobType.MineStone, Priority = 2 },
        new PriorityEntry { Type = JobType.MineOre, Priority = 2 },
        new PriorityEntry { Type = JobType.Farm, Priority = 1 },
    };

    public int GetPriority(JobType type)
    {
        PriorityEntry entry = FindEntry(type);
        return entry != null ? entry.Priority : PriorityOff;
    }

    public void SetPriority(JobType type, int priority)
    {
        PriorityEntry entry = FindEntry(type);

        if (entry == null)
        {
            return;
        }

        entry.Priority = Mathf.Clamp(priority, PriorityMin, PriorityMax);
    }

    /// <summary>UI가 어떤 작업 종류의 줄을 그려야 하는지 알기 위한 목록 (꺼진 것도 포함).</summary>
    public List<JobType> GetTrackedTypes()
    {
        List<JobType> types = new List<JobType>(priorities.Count);

        for (int i = 0; i < priorities.Count; i++)
        {
            types.Add(priorities[i].Type);
        }

        return types;
    }

    /// <summary>
    /// 꺼짐(0)을 제외하고, 우선순위 숫자가 작은 순서(먼저 처리)로 정렬한 목록.
    /// JobAssignmentSystem이 사람에게 일을 배정할 때 이 순서대로 시도한다.
    /// </summary>
    public List<JobType> GetEnabledTypesOrderedByPriority()
    {
        List<PriorityEntry> enabled = new List<PriorityEntry>();

        for (int i = 0; i < priorities.Count; i++)
        {
            if (priorities[i].Priority > PriorityOff)
            {
                enabled.Add(priorities[i]);
            }
        }

        enabled.Sort((a, b) => a.Priority.CompareTo(b.Priority));

        List<JobType> result = new List<JobType>(enabled.Count);

        for (int i = 0; i < enabled.Count; i++)
        {
            result.Add(enabled[i].Type);
        }

        return result;
    }

    private PriorityEntry FindEntry(JobType type)
    {
        for (int i = 0; i < priorities.Count; i++)
        {
            if (priorities[i].Type == type)
            {
                return priorities[i];
            }
        }

        return null;
    }
}
}
