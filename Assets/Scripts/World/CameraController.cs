using CivilizationSim.Simulation;
using CivilizationSim.Society;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CivilizationSim.World
{
/// <summary>
/// 마우스 포인터가 화면 가장자리에 닿으면 그 방향으로 카메라가 스크롤되고(엣지 스크롤),
/// 키보드 방향키/WASD로도 이동(팬)한다. 마우스 휠로는 확대/축소한다.
/// 카메라가 맵(WorldGenerator 기준 origin~origin+width/height) 바깥을 비추지 않도록
/// 위치와 줌 범위를 매 프레임 클램프한다.
///
/// 예전에는 오른쪽 클릭 드래그로 팬했는데, 그 방식 대신 엣지 스크롤로 바꿨다(2026-09-11 요청).
/// 오른쪽 클릭은 이제 카메라와 무관하다(2026-10-19 v2: 오른쪽 클릭을 쓰던 직접 명령·배회 구역 기능은 제거됨).
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("맵 범위")]
    [Tooltip("비워두면 아래 mapWidth/mapHeight/mapOrigin 값을 직접 사용한다. " +
             "연결하면 Start 시 WorldGenerator의 값을 그대로 읽어온다.")]
    [SerializeField] private WorldGenerator worldGenerator;
    [SerializeField, Min(1)] private int mapWidth = 200;
    [SerializeField, Min(1)] private int mapHeight = 200;
    [SerializeField] private Vector2Int mapOrigin = Vector2Int.zero;

    [Header("이동(팬)")]
    [Tooltip("마우스 포인터가 화면 가장자리에서 이 픽셀 거리 안에 있으면 그 방향으로 스크롤한다.")]
    [SerializeField, Min(1f)] private float edgeScrollThickness = 80f;
    [Tooltip("엣지 스크롤 속도. 실제 이동 속도는 이 값 × 현재 줌(Orthographic Size)이라 확대했을 땐 느리게, 축소했을 땐 빠르게 움직인다.")]
    [SerializeField, Min(0.1f)] private float edgeScrollSpeed = 4f;
    [Tooltip("방향키(← → ↑ ↓, WASD)로 이동하는 속도. 계산 방식은 엣지 스크롤과 동일.")]
    [SerializeField, Min(0.1f)] private float keyboardMoveSpeed = 4f;

    [Header("확대/축소")]
    [SerializeField, Min(0.1f)] private float zoomSpeed = 5f;
    [Tooltip("가장 가깝게 확대했을 때의 Orthographic Size (작을수록 더 가깝게 확대됨)")]
    [SerializeField, Min(0.1f)] private float minOrthographicSize = 2f;

    [Header("시작 위치·배경 (2026-11-02)")]
    [Tooltip("시작 줌·배경색. 비워두면 씬에 저장된 카메라 값을 그대로 쓴다.")]
    [SerializeField] private WorldVisualConfig visualConfig;
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private SettlementManager settlementManager;

    private Camera cam;
    private bool startFocused;
    private float startFocusTimer;
    private bool hasFollowTarget;
    private Vector2 followTarget;
    private bool edgeScrollArmed; // 포커스를 얻은 뒤 마우스가 게임 화면 안에 한 번 들어왔는가

    /// <summary>빙의 중 카메라가 그 동물을 따라간다. 따라가는 동안 WASD·엣지 스크롤은 카메라가 아니라 동물이 쓴다.</summary>
    public void SetFollowTarget(Vector2 worldPosition)
    {
        hasFollowTarget = true;
        followTarget = worldPosition;
    }

    public void ClearFollowTarget()
    {
        hasFollowTarget = false;
    }

    /// <summary>카메라를 한 지점으로 즉시 옮긴다(게임 시작 시 플레이어의 거점 등).</summary>
    public void FocusOn(Vector2 worldPosition)
    {
        transform.position = new Vector3(worldPosition.x, worldPosition.y, transform.position.z);
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (simulationManager == null)
        {
            simulationManager = FindAnyObjectByType<SimulationManager>();
        }

        if (settlementManager == null)
        {
            settlementManager = FindAnyObjectByType<SettlementManager>();
        }

        if (visualConfig != null)
        {
            cam.backgroundColor = visualConfig.CameraBackground;
        }
    }

    private void Start()
    {
        if (worldGenerator != null)
        {
            mapWidth = worldGenerator.Width;
            mapHeight = worldGenerator.Height;
            mapOrigin = new Vector2Int(worldGenerator.Origin.x, worldGenerator.Origin.y);
        }

        // 씬에 배치된 시작 위치가 맵 범위를 벗어나 있을 수 있으므로 시작하자마자 한 번 보정한다.
        ClampZoom();
        ClampPosition();
    }

    private void Update()
    {
        TryStartFocus();
        HandleZoom();

        if (hasFollowTarget)
        {
            Vector3 target = new Vector3(followTarget.x, followTarget.y, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        }
        else
        {
            HandleEdgeScroll();
            HandleKeyboardPan();
        }

        ClampZoom();
        ClampPosition();
    }

    /// <summary>
    /// 게임 시작 때 한 번 — 플레이어 부족의 첫 정착지로 카메라를 옮기고 시작 줌을 맞춘다.
    /// 정착지는 시작 직후 몇 프레임 안에 생기므로(SimulationManager.TryFoundSettlements) 생길 때까지 기다린다.
    /// </summary>
    private void TryStartFocus()
    {
        if (startFocused || visualConfig == null || simulationManager == null || settlementManager == null || hasFollowTarget)
        {
            return;
        }

        startFocusTimer += Time.unscaledDeltaTime;

        if (startFocusTimer > visualConfig.StartFocusTimeout)
        {
            startFocused = true;
            return;
        }

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            if (!simulationManager.Tribes[i].IsPlayerControlled)
            {
                continue;
            }

            Settlement settlement = settlementManager.GetSettlement(simulationManager.Tribes[i].SettlementId);

            if (settlement != null)
            {
                FocusOn(new Vector2(settlement.Position.x + 0.5f, settlement.Position.y + 0.5f));
                cam.orthographicSize = visualConfig.StartOrthographicSize;
                startFocused = true;
            }

            return;
        }

        // 아직 플레이어 부족이 없다(부족 고르기) — 시작 부족들의 정착지가 모두 서면 그 가운데를, 모두 보이게 넓게 비춘다
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        int settled = 0;

        for (int i = 0; i < simulationManager.Tribes.Count; i++)
        {
            Tribe tribe = simulationManager.Tribes[i];

            if (tribe.IsNumeric)
            {
                continue;
            }

            Settlement settlement = settlementManager.GetSettlement(tribe.SettlementId);

            if (settlement == null)
            {
                return; // 아직 정착지를 세우지 않은 부족이 있다 — 기다린다
            }

            min = Vector2.Min(min, settlement.Position);
            max = Vector2.Max(max, settlement.Position);
            settled++;
        }

        if (settled == 0)
        {
            return;
        }

        FocusOn((min + max) * 0.5f + new Vector2(0.5f, 0.5f));
        // 여백 14칸 — 위 띠와 아래 개입 바에 정착지가 가리지 않게
        float halfHeight = Mathf.Max((max.y - min.y) * 0.5f, (max.x - min.x) * 0.5f / Mathf.Max(0.1f, cam.aspect)) + 14f;
        cam.orthographicSize = Mathf.Max(visualConfig.StartOrthographicSize, halfHeight);
        startFocused = true;
    }

    private void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        // UI(기록창 목록 등) 위에서 휠을 굴리면 그 UI만 스크롤한다 — 지도까지 같이 확대/축소되지 않게
        if (Mathf.Approximately(scroll, 0f) || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            return;
        }

        cam.orthographicSize -= scroll * zoomSpeed;
    }

    private void HandleEdgeScroll()
    {
        // 다른 창(다른 프로그램, Editor의 다른 창)으로 포커스가 넘어갔으면 움직이지 않는다 —
        // 창을 내려 두었는데 카메라가 혼자 흘러가는 것을 막는다.
        if (!Application.isFocused)
        {
            edgeScrollArmed = false;
            return;
        }

        Vector3 mouse = Input.mousePosition;

        // 마우스가 게임 화면 밖(창 밖)으로 나가면 가장 가까운 가장자리에 있는 것으로 본다 —
        // 가장자리를 넘어 밀어도 그 방향으로 계속 스크롤된다. (2026-11-03 사용자 결정)
        bool outsideScreen = mouse.x < 0f || mouse.x > Screen.width || mouse.y < 0f || mouse.y > Screen.height;

        // 창이 포커스를 얻었을 때 마우스가 밖에 있으면, 안으로 한 번 들어오기 전까지는 스크롤하지 않는다 —
        // 다른 프로그램을 쓰던 중 창이 앞으로 올라와도 카메라가 마우스 쪽으로 끌려가지 않게 한다.
        if (!edgeScrollArmed)
        {
            if (outsideScreen || !HasArmingInput())
            {
                return;
            }

            edgeScrollArmed = true;
        }

        mouse.x = Mathf.Clamp(mouse.x, 0f, Screen.width);
        mouse.y = Mathf.Clamp(mouse.y, 0f, Screen.height);

        // UI(버튼 등) 위에 있을 때는 가장자리 스크롤이 끼어들지 않게 한다. 창 밖이면 UI 위일 수 없다.
        if (!outsideScreen && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (mouse.x <= edgeScrollThickness)
        {
            horizontal -= 1f;
        }
        else if (mouse.x >= Screen.width - edgeScrollThickness)
        {
            horizontal += 1f;
        }

        if (mouse.y <= edgeScrollThickness)
        {
            vertical -= 1f;
        }
        else if (mouse.y >= Screen.height - edgeScrollThickness)
        {
            vertical += 1f;
        }

        if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
        {
            return;
        }

        float speed = edgeScrollSpeed * cam.orthographicSize * Time.unscaledDeltaTime;
        Vector3 move = new Vector3(horizontal, vertical, 0f).normalized * speed;
        transform.position += move;
    }

    /// <summary>
    /// 엣지 스크롤을 켜는 입력. Editor에서는 창이 올라오는 순간 마우스 좌표가 화면 안으로 잠깐 읽힐 수 있어
    /// (MCP로 Play에 들어갈 때 실제로 관찰됨) 게임 화면을 클릭해야 켠다. 빌드에서는 들어오는 것만으로 켠다.
    /// </summary>
    private static bool HasArmingInput()
    {
#if UNITY_EDITOR
        return Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
#else
        return true;
#endif
    }

    private void HandleKeyboardPan()
    {
        // 방향키와 WASD를 둘 다 받는다. Input.GetAxis("Horizontal"/"Vertical") 대신
        // KeyCode를 직접 검사하는 이유는 이 프로젝트 기본 Input 설정에 없는 조합이라도
        // (예: 방향키만) 코드에서 명확하게 제어하기 위해서다.
        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
        {
            horizontal -= 1f;
        }

        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
        {
            horizontal += 1f;
        }

        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
        {
            vertical -= 1f;
        }

        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
        {
            vertical += 1f;
        }

        if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
        {
            return;
        }

        // 줌아웃할수록(orthographicSize가 클수록) 화면에 보이는 범위가 넓어지므로
        // 체감 이동 속도가 비슷하게 느껴지도록 orthographicSize에 비례시킨다.
        float speed = keyboardMoveSpeed * cam.orthographicSize * Time.unscaledDeltaTime;
        Vector3 move = new Vector3(horizontal, vertical, 0f).normalized * speed;
        transform.position += move;
    }

    private void ClampZoom()
    {
        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minOrthographicSize, GetMaxOrthographicSize());
    }

    private void ClampPosition()
    {
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = mapOrigin.x + halfWidth;
        float maxX = mapOrigin.x + mapWidth - halfWidth;
        float minY = mapOrigin.y + halfHeight;
        float maxY = mapOrigin.y + mapHeight - halfHeight;

        Vector3 position = transform.position;
        position.x = minX <= maxX ? Mathf.Clamp(position.x, minX, maxX) : mapOrigin.x + mapWidth * 0.5f;
        position.y = minY <= maxY ? Mathf.Clamp(position.y, minY, maxY) : mapOrigin.y + mapHeight * 0.5f;
        transform.position = position;
    }

    /// <summary>
    /// 화면 비율(aspect) 기준으로, 카메라 시야가 맵 전체를 넘어서지 않는 한도 내에서
    /// 가장 멀리 축소할 수 있는 Orthographic Size.
    /// </summary>
    private float GetMaxOrthographicSize()
    {
        float maxByWidth = mapWidth * 0.5f / cam.aspect;
        float maxByHeight = mapHeight * 0.5f;
        return Mathf.Max(minOrthographicSize, Mathf.Min(maxByWidth, maxByHeight));
    }
}
}
