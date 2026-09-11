using UnityEngine;

namespace CivilizationSim.World
{
/// <summary>
/// 마우스 오른쪽 버튼 드래그 또는 키보드 방향키로 카메라를 이동(팬)하고, 마우스 휠로 확대/축소한다.
/// 카메라가 맵(WorldGenerator 기준 origin~origin+width/height) 바깥을 비추지 않도록
/// 위치와 줌 범위를 매 프레임 클램프한다.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    private enum MouseButton
    {
        Left = 0,
        Right = 1,
        Middle = 2
    }

    [Header("맵 범위")]
    [Tooltip("비워두면 아래 mapWidth/mapHeight/mapOrigin 값을 직접 사용한다. " +
             "연결하면 Start 시 WorldGenerator의 값을 그대로 읽어온다.")]
    [SerializeField] private WorldGenerator worldGenerator;
    [SerializeField, Min(1)] private int mapWidth = 200;
    [SerializeField, Min(1)] private int mapHeight = 200;
    [SerializeField] private Vector2Int mapOrigin = Vector2Int.zero;

    [Header("이동(팬)")]
    [Tooltip("드래그로 카메라를 움직일 때 누르고 있을 마우스 버튼 (기본: 오른쪽 클릭)")]
    [SerializeField] private MouseButton panButton = MouseButton.Right;
    [Tooltip("방향키(← → ↑ ↓)로 이동하는 속도. " +
             "실제 이동 속도는 이 값 × 현재 줌(Orthographic Size)이라 확대했을 땐 느리게, 축소했을 땐 빠르게 움직인다.")]
    [SerializeField, Min(0.1f)] private float keyboardMoveSpeed = 4f;

    [Header("확대/축소")]
    [SerializeField, Min(0.1f)] private float zoomSpeed = 5f;
    [Tooltip("가장 가깝게 확대했을 때의 Orthographic Size (작을수록 더 가깝게 확대됨)")]
    [SerializeField, Min(0.1f)] private float minOrthographicSize = 2f;

    private Camera cam;
    private Vector3 dragOrigin;
    private bool isDragging;

    private void Awake()
    {
        cam = GetComponent<Camera>();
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
        HandleZoom();
        HandlePan();
        HandleKeyboardPan();
        ClampZoom();
        ClampPosition();
    }

    private void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (Mathf.Approximately(scroll, 0f))
        {
            return;
        }

        cam.orthographicSize -= scroll * zoomSpeed;
    }

    private void HandlePan()
    {
        int button = (int)panButton;

        if (Input.GetMouseButtonDown(button))
        {
            dragOrigin = cam.ScreenToWorldPoint(Input.mousePosition);
            isDragging = true;
        }

        if (Input.GetMouseButtonUp(button))
        {
            isDragging = false;
        }

        if (!isDragging || !Input.GetMouseButton(button))
        {
            return;
        }

        Vector3 currentWorldPoint = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector3 difference = dragOrigin - currentWorldPoint;

        // 카메라는 Orthographic이므로 z는 건드리지 않고 x/y만 이동시킨다.
        transform.position += new Vector3(difference.x, difference.y, 0f);
    }

    private void HandleKeyboardPan()
    {
        // Input.GetAxis("Horizontal"/"Vertical")는 프로젝트 기본 설정상 WASD도 같이 잡히므로,
        // 방향키만 반응하도록 KeyCode를 직접 검사한다.
        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(KeyCode.LeftArrow))
        {
            horizontal -= 1f;
        }

        if (Input.GetKey(KeyCode.RightArrow))
        {
            horizontal += 1f;
        }

        if (Input.GetKey(KeyCode.DownArrow))
        {
            vertical -= 1f;
        }

        if (Input.GetKey(KeyCode.UpArrow))
        {
            vertical += 1f;
        }

        if (Mathf.Approximately(horizontal, 0f) && Mathf.Approximately(vertical, 0f))
        {
            return;
        }

        // 줌아웃할수록(orthographicSize가 클수록) 화면에 보이는 범위가 넓어지므로
        // 체감 이동 속도가 비슷하게 느껴지도록 orthographicSize에 비례시킨다.
        float speed = keyboardMoveSpeed * cam.orthographicSize * Time.deltaTime;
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
