
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class PlayerAim : MonoBehaviour
{
    [SerializeField] private Transform aimPivot;

    private Camera mainCamera;

    public Vector2 AimDirection { get; private set; }
        = Vector2.right;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        // 战斗暂停期间，停止更新角色瞄准方向
        if (Time.timeScale <= 0f)
            return;

        if (mainCamera == null ||
            aimPivot == null ||
            Mouse.current == null)
        {
            return;
        }

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 mouseWorldPosition =
            mainCamera.ScreenToWorldPoint(
                new Vector3(
                    mousePosition.x,
                    mousePosition.y,
                    transform.position.z -
                    mainCamera.transform.position.z
                )
            );

        Vector2 direction =
            (Vector2)(mouseWorldPosition -
            transform.position);

        if (direction.sqrMagnitude < 0.0001f)
            return;

        AimDirection = direction.normalized;

        float angle = Mathf.Atan2(
            AimDirection.y,
            AimDirection.x
        ) * Mathf.Rad2Deg;

        aimPivot.rotation =
            Quaternion.Euler(0f, 0f, angle);
    }
}
