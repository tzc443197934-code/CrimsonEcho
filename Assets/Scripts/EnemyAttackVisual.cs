using UnityEngine;

// 负责怪物的程序化攻击动画
// 仅修改外观，不改变碰撞及伤害判定
[DisallowMultipleComponent]
public class EnemyAttackVisual : MonoBehaviour
{
    [Header("Visual References")]

    [SerializeField]
    private Transform visual;

    [SerializeField]
    private Transform weapon;


    [Header("Animation Settings")]

    // 向后蓄力的距离
    [SerializeField]
    private float windupOffset = 0.18f;

    // 挥击时身体向前移动的距离
    [SerializeField]
    private float strikeOffset = 0.25f;

    // 蓄力收缩程度
    [SerializeField]
    private float windupScale = 0.9f;

    // 武器挥动的角度
    [SerializeField]
    private float swingAngle = 100f;

    // 挥击动作持续时间
    [SerializeField]
    private float strikeDuration = 0.15f;


    private Vector3 originalPosition;
    private Vector3 originalScale;

    private Quaternion originalWeaponRotation;
    private Vector3 originalWeaponPosition;

    // 本次攻击锁定的世界方向
    private Vector2 direction =
        Vector2.right;

    private bool initialized;


    private void Awake()
    {
        if (visual == null)
        {
            Debug.LogError(
                "EnemyAttackVisual: Missing Visual.",
                this
            );

            return;
        }

        // 保存外观原始状态
        originalPosition =
            visual.localPosition;

        originalScale =
            visual.localScale;

        if (weapon != null)
        {
            originalWeaponRotation =
                weapon.localRotation;

            originalWeaponPosition =
                weapon.localPosition;
        }

        initialized = true;
    }


    // 开始攻击前摇
    public void BeginWindup(
        Vector2 attackDirection)
    {
        if (!initialized)
            return;

        ResetVisual();

        // 保存攻击系统已经锁定的方向
        if (attackDirection.sqrMagnitude > 0.0001f)
        {
            direction =
                attackDirection.normalized;
        }
    }


    // 更新蓄力动作
    public void UpdateWindup(float progress)
    {
        if (!initialized)
            return;

        progress = Mathf.Clamp01(progress);

        float smooth =
            Mathf.SmoothStep(
                0f, 1f, progress
            );

        // 蓄力时外观向后移动
        SetBodyOffset(
            -windupOffset * smooth
        );

        // 模拟身体收缩蓄力
        float scale = Mathf.Lerp(
            1f,
            windupScale,
            smooth
        );

        visual.localScale =
            originalScale * scale;

        // 武器向攻击方向的一侧蓄力
        SetWeaponAngle(
            -swingAngle / 2f * smooth
        );
    }


    // 攻击判定发生时进入挥击动作
    public void PlayStrike()
    {
        if (!initialized)
            return;

        SetBodyOffset(strikeOffset);

        visual.localScale =
            originalScale * 1.05f;

        SetWeaponAngle(
            -swingAngle / 2f
        );
    }


    // 更新攻击挥击与后摇恢复
    public void UpdateRecovery(
        float elapsedTime,
        float duration)
    {
        if (!initialized)
            return;

        duration = Mathf.Max(
            0.01f, duration
        );

        float swingTime = Mathf.Clamp(
            strikeDuration,
            0.01f,
            duration
        );

        // 攻击后的短时间内完成武器挥动
        if (elapsedTime < swingTime)
        {
            float t =
                elapsedTime / swingTime;

            SetWeaponAngle(
                Mathf.Lerp(
                    -swingAngle / 2f,
                    swingAngle / 2f,
                    t
                )
            );

            SetBodyOffset(
                Mathf.Lerp(
                    strikeOffset,
                    strikeOffset * 0.5f,
                    t
                )
            );

            return;
        }

        // 挥击结束后逐渐恢复原始状态
        float recoveryProgress =
            Mathf.Clamp01(
                (elapsedTime - swingTime)
                / Mathf.Max(
                    0.01f,
                    duration - swingTime
                )
            );

        SetBodyOffset(
            Mathf.Lerp(
                strikeOffset * 0.5f,
                0f,
                recoveryProgress
            )
        );

        visual.localScale =
            Vector3.Lerp(
                originalScale * 1.05f,
                originalScale,
                recoveryProgress
            );

        SetWeaponAngle(
            Mathf.Lerp(
                swingAngle / 2f,
                0f,
                recoveryProgress
            )
        );
    }


    // 仅移动外观，不移动根物体
    private void SetBodyOffset(float offset)
    {
        Vector3 worldOffset =
            (Vector3)direction * offset;

        Vector3 localOffset =
            visual.parent.InverseTransformVector(
                worldOffset
            );

        visual.localPosition =
            originalPosition + localOffset;
    }


    // 根据攻击方向旋转武器
    private void SetWeaponAngle(
        float extraAngle)
    {
        if (weapon == null)
            return;

        Vector3 localDirection =
            weapon.parent.InverseTransformDirection(
                (Vector3)direction
            );

        float angle =
            Mathf.Atan2(
                localDirection.y,
                localDirection.x
            ) * Mathf.Rad2Deg;

        Quaternion rotation =
            Quaternion.Euler(
                0f,
                0f,
                angle + extraAngle
            );

        // 保证武器在挥动时位于角色对应方向
        weapon.localPosition =
            rotation * originalWeaponPosition;

        weapon.localRotation =
            rotation * originalWeaponRotation;
    }


    // 恢复攻击前的外观状态
    public void ResetVisual()
    {
        if (!initialized)
            return;

        visual.localPosition =
            originalPosition;

        visual.localScale =
            originalScale;

        if (weapon != null)
        {
            weapon.localPosition =
                originalWeaponPosition;

            weapon.localRotation =
                originalWeaponRotation;
        }
    }


    private void OnDisable()
    {
        ResetVisual();
    }
}