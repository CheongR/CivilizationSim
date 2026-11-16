using System.Collections.Generic;
using CivilizationSim.Society;
using CivilizationSim.Unit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CivilizationSim.World
{
/// <summary>
/// 기본 상호작용 모드(MapInteractionMode.Select)에서 왼쪽 클릭 드래그로 사각형 안의
/// 사람(Human)을 한꺼번에 선택한다. 살짝만 움직인 클릭이면 그 자리에서 가장 가까운 사람
/// 한 명을 고르고, 사람이 없으면 정착지(모닥불·이웃 부족 표시)를, 그것도 없으면 가장 가까운 동물 한 마리를 고른다(정보 보기용).
/// 아무도 없으면 선택을 해제한다.
///
/// 선택 상태를 들고 있고(HumanViewManager·AnimalViewManager가 읽어서 발밑 링으로 강조), UnitInfoUI가 정보를 보여주며,
/// GodUI가 꿈을 보낼 대상으로 쓴다(사람만). 선택한 사람에게 명령하는 기능은 없다(3번 원칙 3).
/// </summary>
public class UnitSelector : MonoBehaviour
{
    [SerializeField] private HumanManager humanManager;
    [SerializeField] private AnimalManager animalManager;
    [SerializeField] private SettlementManager settlementManager;
    [SerializeField] private TribeManager tribeManager;
    [SerializeField] private MapInteractionModeController modeController;
    [Tooltip("v2: 플레이어는 믿는 자를 통해서만 본다 — 안개로 지금 보이지 않는 사람은 고를 수 없다.")]
    [SerializeField] private FogOfWar fogOfWar;
    [Tooltip("이보다 작게 드래그하면 '클릭'으로 취급해 그 위치에서 가장 가까운 유닛 한 명만 선택한다(없으면 선택 해제).")]
    [SerializeField, Min(0.1f)] private float minDragTiles = 1f;
    [SerializeField, Min(0.1f)] private float clickSelectRadius = 0.6f;
    [Tooltip("정착지(모닥불)·이웃 부족 표시를 클릭으로 고르는 반경(칸).")]
    [SerializeField, Min(0.1f)] private float settlementSelectRadius = 1.2f;
    [SerializeField] private Color previewColor = new Color(0.4f, 0.75f, 1f, 0.20f);

    private Camera cam;
    private RectTransform previewRect;
    private bool isDragging;
    private Vector2 dragStartScreen;
    private readonly HashSet<int> selectedHumanIds = new HashSet<int>();

    /// <summary>선택된 사람 수. 동물을 고른 경우는 0이다.</summary>
    public int SelectedCount => selectedHumanIds.Count;

    /// <summary>지금 선택된 사람들의 id. UnitInfoUI가 정보 패널에 표시할 대상을 읽어가는 용도.</summary>
    public IReadOnlyCollection<int> SelectedHumanIds => selectedHumanIds;

    /// <summary>클릭으로 고른 동물(정보 보기용). 없으면 SimulationIds.None. 사람을 고르면 지워진다.</summary>
    public int SelectedAnimalId { get; private set; } = CivilizationSim.Core.SimulationIds.None;
    public bool HasSelectedAnimal => CivilizationSim.Core.SimulationIds.IsAssigned(SelectedAnimalId);

    /// <summary>정착지나 이웃 부족 표시를 클릭해 고른 부족(정보 보기용). 없으면 SimulationIds.None.</summary>
    public int SelectedTribeId { get; private set; } = CivilizationSim.Core.SimulationIds.None;
    public bool HasSelectedTribe => CivilizationSim.Core.SimulationIds.IsAssigned(SelectedTribeId);

    private void Awake()
    {
        cam = Camera.main;

        if (humanManager == null)
        {
            humanManager = FindAnyObjectByType<HumanManager>();
        }

        if (modeController == null)
        {
            modeController = FindAnyObjectByType<MapInteractionModeController>();
        }

        if (fogOfWar == null)
        {
            fogOfWar = FindAnyObjectByType<FogOfWar>();
        }

        if (animalManager == null)
        {
            animalManager = FindAnyObjectByType<AnimalManager>();
        }

        settlementManager = settlementManager != null ? settlementManager : FindAnyObjectByType<SettlementManager>();
        tribeManager = tribeManager != null ? tribeManager : FindAnyObjectByType<TribeManager>();

        BuildPreviewUi();
    }

    private void Update()
    {
        if (cam == null)
        {
            cam = Camera.main;
        }

        if (cam == null || humanManager == null)
        {
            return;
        }

        bool isActiveMode = modeController == null || modeController.Mode == MapInteractionMode.Select;

        if (!isActiveMode)
        {
            if (isDragging)
            {
                isDragging = false;
                previewRect.gameObject.SetActive(false);
            }

            return;
        }

        if (Input.GetMouseButtonDown(0) && !IsPointerOverUi())
        {
            dragStartScreen = Input.mousePosition;
            isDragging = true;
            previewRect.gameObject.SetActive(true);
        }

        if (isDragging)
        {
            UpdatePreviewRect(dragStartScreen, Input.mousePosition);

            if (Input.GetMouseButtonUp(0))
            {
                isDragging = false;
                previewRect.gameObject.SetActive(false);
                CommitSelection(dragStartScreen, Input.mousePosition);
            }
        }
    }

    public bool IsSelected(int humanId)
    {
        return selectedHumanIds.Contains(humanId);
    }

    private static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void CommitSelection(Vector2 startScreen, Vector2 endScreen)
    {
        Vector2 worldStart = cam.ScreenToWorldPoint(startScreen);
        Vector2 worldEnd = cam.ScreenToWorldPoint(endScreen);

        float minX = Mathf.Min(worldStart.x, worldEnd.x);
        float maxX = Mathf.Max(worldStart.x, worldEnd.x);
        float minY = Mathf.Min(worldStart.y, worldEnd.y);
        float maxY = Mathf.Max(worldStart.y, worldEnd.y);

        bool isRealDrag = (maxX - minX) >= minDragTiles || (maxY - minY) >= minDragTiles;

        selectedHumanIds.Clear();
        SelectedAnimalId = CivilizationSim.Core.SimulationIds.None;
        SelectedTribeId = CivilizationSim.Core.SimulationIds.None;
        IReadOnlyList<Human> humans = humanManager.Humans;

        if (isRealDrag)
        {
            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || (fogOfWar != null && !fogOfWar.IsVisible(human.Position)))
                {
                    continue;
                }

                Vector2 position = GetSelectablePosition(human);

                if (position.x >= minX && position.x <= maxX && position.y >= minY && position.y <= maxY)
                {
                    selectedHumanIds.Add(human.Id);
                }
            }
        }
        else
        {
            Human nearest = null;
            float bestDistanceSq = clickSelectRadius * clickSelectRadius;

            for (int i = 0; i < humans.Count; i++)
            {
                Human human = humans[i];

                if (!human.IsAlive || (fogOfWar != null && !fogOfWar.IsVisible(human.Position)))
                {
                    continue;
                }

                float distanceSq = (GetSelectablePosition(human) - worldEnd).sqrMagnitude;

                if (distanceSq <= bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    nearest = human;
                }
            }

            if (nearest != null)
            {
                selectedHumanIds.Add(nearest.Id);
            }
            else
            {
                SelectedTribeId = FindClickedTribe(worldEnd);

                if (!HasSelectedTribe)
                {
                    SelectedAnimalId = FindNearestVisibleAnimal(worldEnd);
                }
            }
        }

        Debug.Log($"[UnitSelector] {selectedHumanIds.Count}명 선택됨: [{string.Join(", ", selectedHumanIds)}]" +
                  (HasSelectedAnimal ? $", 동물 #{SelectedAnimalId}" : "") + (HasSelectedTribe ? $", 부족 #{SelectedTribeId}" : ""));
    }

    /// <summary>
    /// 클릭한 자리의 부족 — 사람 유닛으로 사는 부족은 정착지(모닥불) 칸, 수치 부족(이웃)은 알려진 경우에만 표시 칸.
    /// 보이지 않는 칸은 고르지 않는다(3번 원칙 4).
    /// </summary>
    private int FindClickedTribe(Vector2 worldPoint)
    {
        int bestId = CivilizationSim.Core.SimulationIds.None;
        float bestDistanceSq = settlementSelectRadius * settlementSelectRadius;

        if (settlementManager != null)
        {
            IReadOnlyList<Settlement> settlements = settlementManager.Settlements;

            for (int i = 0; i < settlements.Count; i++)
            {
                Settlement settlement = settlements[i];

                if (fogOfWar != null && !fogOfWar.IsVisible(settlement.Position))
                {
                    continue;
                }

                float distanceSq = (settlement.Position + new Vector2(0.5f, 0.5f) - worldPoint).sqrMagnitude;

                if (distanceSq <= bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    bestId = settlement.TribeId;
                }
            }
        }

        if (tribeManager != null)
        {
            IReadOnlyList<Tribe> tribes = tribeManager.Tribes;

            for (int i = 0; i < tribes.Count; i++)
            {
                Tribe tribe = tribes[i];

                if (!tribe.IsNumeric || !tribe.Known || tribe.Dissolved)
                {
                    continue;
                }

                float distanceSq = (tribe.SettlementPosition + new Vector2(0.5f, 0.5f) - worldPoint).sqrMagnitude;

                if (distanceSq <= bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    bestId = tribe.Id;
                }
            }
        }

        return bestId;
    }

    /// <summary>고른 부족이 사라지면 선택을 푼다(UnitInfoUI가 확인).</summary>
    public void ClearTribeSelection()
    {
        SelectedTribeId = CivilizationSim.Core.SimulationIds.None;
    }

    private int FindNearestVisibleAnimal(Vector2 worldPoint)
    {
        if (animalManager == null)
        {
            return CivilizationSim.Core.SimulationIds.None;
        }

        int bestId = CivilizationSim.Core.SimulationIds.None;
        float bestDistanceSq = clickSelectRadius * clickSelectRadius;
        IReadOnlyList<Animal> animals = animalManager.Animals;

        for (int i = 0; i < animals.Count; i++)
        {
            Animal animal = animals[i];

            if (!animal.IsAlive || (fogOfWar != null && !fogOfWar.IsVisible(animal.Tile)))
            {
                continue;
            }

            // AnimalViewManager와 같은 위치(칸 중심)
            float distanceSq = (animal.Position + new Vector2(0.5f, 0.5f) - worldPoint).sqrMagnitude;

            if (distanceSq <= bestDistanceSq)
            {
                bestDistanceSq = distanceSq;
                bestId = animal.Id;
            }
        }

        return bestId;
    }

    /// <summary>고른 동물이 죽거나 안개 속으로 사라지면 선택을 푼다(UnitInfoUI가 매 프레임 확인).</summary>
    public void ClearAnimalSelection()
    {
        SelectedAnimalId = CivilizationSim.Core.SimulationIds.None;
    }

    private static Vector2 GetSelectablePosition(Human human)
    {
        return new Vector2(human.Position.x + 0.5f, human.Position.y + 0.5f);
    }

    private void UpdatePreviewRect(Vector2 startScreen, Vector2 currentScreen)
    {
        Vector2 min = Vector2.Min(startScreen, currentScreen);
        Vector2 max = Vector2.Max(startScreen, currentScreen);

        previewRect.position = min;
        previewRect.sizeDelta = max - min;
    }

    private void BuildPreviewUi()
    {
        GameObject canvasGo = new GameObject("UnitSelectPreviewCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        Canvas previewCanvas = canvasGo.AddComponent<Canvas>();
        previewCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>();

        GameObject rectGo = new GameObject("Preview", typeof(RectTransform));
        rectGo.transform.SetParent(canvasGo.transform, false);
        Image image = rectGo.AddComponent<Image>();
        image.color = previewColor;
        image.raycastTarget = false;

        previewRect = rectGo.GetComponent<RectTransform>();
        previewRect.pivot = Vector2.zero;
        previewRect.anchorMin = Vector2.zero;
        previewRect.anchorMax = Vector2.zero;
        rectGo.SetActive(false);
    }
}
}
