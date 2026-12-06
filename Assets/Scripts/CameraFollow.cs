
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Map Bounds")]
    [SerializeField] private bool limitToMap = true;
    [SerializeField] private Vector2 mapMin = new Vector2(-15f, -10f);
    [SerializeField] private Vector2 mapMax = new Vector2(15f, 10f);

    private Vector3 velocity = Vector3.zero;
    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 targetPosition = new Vector3(
            target.position.x,
            target.position.y,
            transform.position.z
        );

        if (limitToMap)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float minX = mapMin.x + halfWidth;
            float maxX = mapMax.x - halfWidth;

            float minY = mapMin.y + halfHeight;
            float maxY = mapMax.y - halfHeight;

            targetPosition.x = minX <= maxX
                ? Mathf.Clamp(targetPosition.x, minX, maxX)
                : (mapMin.x + mapMax.x) / 2f;

            targetPosition.y = minY <= maxY
                ? Mathf.Clamp(targetPosition.y, minY, maxY)
                : (mapMin.y + mapMax.y) / 2f;
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothTime
        );
    }
}
