using UnityEngine;

// 负责俯视角摄像机跟随及地图边界限制
[RequireComponent(typeof(Camera))]
public class CameraFollow2D : MonoBehaviour
{
    [Header("Follow Settings")]

    // 摄像机跟随目标
    [SerializeField]
    private Transform target;

    // 摄像机平滑移动时间
    [SerializeField, Min(0.01f)]
    private float smoothTime = 0.15f;

    [SerializeField]
    private Vector2 followOffset = Vector2.zero;


    [Header("Map Bounds")]

    // 是否限制摄像机移动范围
    [SerializeField]
    private bool useMapBounds = true;

    // 地图左下角世界坐标
    [SerializeField]
    private Vector2 mapMin = new Vector2(-10f, -6f);

    // 地图右上角世界坐标
    [SerializeField]
    private Vector2 mapMax = new Vector2(10f, 6f);


    private Camera followCamera;

    private Vector3 velocity;


    private void Awake()
    {
        followCamera = GetComponent<Camera>();
    }


    private void Start()
    {
        // 未手动绑定时自动寻找玩家
        if (target == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag(
                    "Player"
                );

            if (player != null)
                target = player.transform;
        }

        // 初次进入关卡直接定位到玩家
        if (target != null)
            transform.position = GetTargetPosition();
    }


    private void LateUpdate()
    {
        if (target == null ||
            Time.timeScale <= 0f)
        {
            return;
        }

        // 计算经过地图边界限制的位置
        Vector3 desiredPosition =
            GetTargetPosition();

        // 平滑跟随玩家
        Vector3 nextPosition =
            Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                smoothTime
            );

        transform.position =
            ClampToMapBounds(nextPosition);
    }


    // 计算摄像机目标位置
    private Vector3 GetTargetPosition()
    {
        Vector3 position = new Vector3(
            target.position.x + followOffset.x,
            target.position.y + followOffset.y,
            transform.position.z
        );

        return ClampToMapBounds(position);
    }


    // 防止摄像机显示地图外部区域
    private Vector3 ClampToMapBounds(
        Vector3 position
    )
    {
        if (!useMapBounds)
            return position;

        // 摄像机可见范围的一半
        float halfHeight =
            followCamera.orthographicSize;

        float halfWidth =
            halfHeight * followCamera.aspect;

        float minX = mapMin.x + halfWidth;
        float maxX = mapMax.x - halfWidth;

        float minY = mapMin.y + halfHeight;
        float maxY = mapMax.y - halfHeight;

        // 地图比摄像机显示范围更小时居中
        position.x = minX <= maxX
            ? Mathf.Clamp(
                position.x, minX, maxX)
            : (mapMin.x + mapMax.x) / 2f;

        position.y = minY <= maxY
            ? Mathf.Clamp(
                position.y, minY, maxY)
            : (mapMin.y + mapMax.y) / 2f;

        return position;
    }


    // 在Scene中显示地图边界
    private void OnDrawGizmosSelected()
    {
        if (!useMapBounds)
            return;

        Vector2 center =
            (mapMin + mapMax) / 2f;

        Vector2 size =
            mapMax - mapMin;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireCube(
            center,
            new Vector3(
                size.x,
                size.y,
                0f
            )
        );
    }
}