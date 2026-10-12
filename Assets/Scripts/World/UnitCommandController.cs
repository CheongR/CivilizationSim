using CivilizationSim.Jobs;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationSim.World
{
/// <summary>
/// 기본 모드(Select)에서 유닛을 선택한 뒤 오른쪽 클릭으로 그 유닛(들)에게 직접 명령을 내린다.
/// 4번 "플레이 방식" 수정(2026-09-14)에 따라 우선순위 시스템과 별개로 개별 유닛에게
/// 이동/특정 작업을 강제로 시킬 수 있다 — 우선순위 설정(꺼짐 포함)과 무관하게 즉시 적용된다.
///
/// 클릭한 타일에 자원(식량/나무)이 있고 그 타일을 예약한 Job이 아직 없으면, 선택된 유닛 중
/// 첫 번째에게 그 자원을 캐는 Job을 만들어 강제로 배정한다. 자원 타일은 한 번에 한 명만
/// 일할 수 있으므로 나머지 선택된 유닛은 그 타일로 이동만 한다(자원이 없는 타일에 명령해도
/// 마찬가지로 이동만 한다). 기존에 하던 Job이 있었으면 취소하고(예약해둔 자원 타일도 반납)
/// 새 명령을 최우선으로 수행하며, 명령을 마치면(도착 후 Job이 없으면) 자동으로 다시
/// JobAssignmentSystem의 자율 행동으로 돌아간다 — 별도 처리가 필요 없다.
///
/// ⚠ 임시 단순화: 여러 명을 선택했을 때 "누가 자원 Job을 가져갈지"는 가장 가까운 사람이 아니라
/// UnitSelector가 들고 있는 순서(HashSet, 순서 보장 안 됨) 중 맨 처음이다. 정교하게 고르려면
/// 나중에 거리 비교를 추가한다.
/// </summary>
public class UnitCommandController : MonoBehaviour
{
    [SerializeField] private UnitSelector unitSelector;
    [SerializeField] private HumanManager humanManager;
    [SerializeField] private JobManager jobManager;
    [SerializeField] private WorldGenerator worldGenerator;
    [SerializeField] private MapInteractionModeController modeController;
    [SerializeField, Min(1)] private int forcedJobWorkRequired = 3;

    private Camera cam;

    private void Awake()
    {
        cam = Camera.main;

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

        if (worldGenerator == null)
        {
            worldGenerator = FindAnyObjectByType<WorldGenerator>();
        }

        if (modeController == null)
        {
            modeController = FindAnyObjectByType<MapInteractionModeController>();
        }
    }

    private void Update()
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null || unitSelector == null || humanManager == null || jobManager == null
            || worldGenerator == null || !worldGenerator.HasGeneratedWorld)
        {
            return;
        }

        // 배회 구역 지정 모드에서는 오른쪽 클릭이 WanderAreaDesignator의 "구역 지우기" 몫이다.
        bool isSelectMode = modeController == null || modeController.Mode == MapInteractionMode.Select;

        if (!isSelectMode)
        {
            return;
        }

        if (Input.GetMouseButtonDown(1) && unitSelector.SelectedCount > 0 && !IsPointerOverUi())
        {
            IssueCommand(Input.mousePosition);
        }
    }

    private static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void IssueCommand(Vector2 screenPosition)
    {
        Vector3 world = cam.ScreenToWorldPoint(screenPosition);
        Vector2Int targetTile = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        if (!worldGenerator.IsWalkable(targetTile))
        {
            return; // 물/산 등 갈 수 없는 타일로는 명령을 내릴 수 없다
        }

        bool jobAlreadyAssignedThisCommand = false;
        int commandedCount = 0;

        foreach (int humanId in unitSelector.SelectedHumanIds)
        {
            Human human = humanManager.GetHuman(humanId);

            if (human == null || !human.IsAlive)
            {
                continue;
            }

            CancelCurrentJob(human);
            commandedCount++;

            if (!jobAlreadyAssignedThisCommand && TryAssignForcedResourceJob(human, targetTile))
            {
                jobAlreadyAssignedThisCommand = true;
            }
            else
            {
                human.SetMoveTarget(targetTile, HumanState.Moving);
            }
        }

        if (commandedCount > 0)
        {
            Debug.Log($"[UnitCommandController] {commandedCount}명에게 {targetTile} 직접 명령 (우선순위 무시).");
        }
    }

    /// <summary>기존에 하던 Job이 있으면 취소하고, 예약해뒀던 자원 타일도 반납한다.</summary>
    private void CancelCurrentJob(Human human)
    {
        if (!human.HasJob)
        {
            return;
        }

        Job job = jobManager.GetJob(human.CurrentJobId);

        if (job != null)
        {
            job.Cancel();

            if (worldGenerator.TryGetTileData(job.TargetTile, out TileData reservedTile))
            {
                reservedTile.ClearReservation(job.Id);
            }
        }

        human.ClearJob();
    }

    /// <summary>대상 타일에 아직 아무도 예약 안 한 자원이 있으면 Job을 만들어 이 사람에게 강제로 배정한다.</summary>
    private bool TryAssignForcedResourceJob(Human human, Vector2Int targetTile)
    {
        if (!worldGenerator.TryGetTileData(targetTile, out TileData tile) || tile.HasReservedJob)
        {
            return false;
        }

        JobType type;

        if (tile.HasFood)
        {
            type = JobType.GatherFood;
        }
        else if (tile.HasWood)
        {
            type = JobType.ChopWood;
        }
        else if (tile.HasStone)
        {
            type = JobType.MineStone;
        }
        else if (tile.HasOre)
        {
            type = JobType.MineOre;
        }
        else if (tile.HasGrain)
        {
            type = JobType.Farm;
        }
        else
        {
            return false;
        }

        Job job = jobManager.CreateJob(type, targetTile, forcedJobWorkRequired);
        job.TryReserve(human.Id);
        tile.ReserveJob(job.Id);
        human.AssignJob(job.Id);

        if (human.Position != targetTile)
        {
            human.SetMoveTarget(targetTile, HumanState.Moving);
        }

        Debug.Log($"[UnitCommandController] Human {human.Id}에게 {targetTile}의 {type} 강제 지정.");
        return true;
    }
}
}
