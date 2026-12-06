using UnityEngine;

// 禁止同一个物体重复挂载此组件
[DisallowMultipleComponent]

    public class DamagePopupSpawner : MonoBehaviour
{
    [Header("Damage Popup Settings")]

    // 伤害数字预制体
    [SerializeField] private DamageText damageTextPrefab;

    // 伤害数字生成位置的偏移量
    [SerializeField]
    private Vector3 spawnOffset =
        new Vector3(0f, 0.85f, -0.1f);

    // 伤害数字的显示颜色
    [SerializeField] private Color damageColor = Color.white;

    private Health health;

    private void Awake()
    {
        // 获取当前物体的生命值组件
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        // 监听受到伤害的事件
        if (health != null)
            health.OnDamaged += SpawnDamagePopup;
    }

    private void OnDisable()
    {
        // 取消事件监听
        if (health != null)
            health.OnDamaged -= SpawnDamagePopup;
    }

    private void SpawnDamagePopup(float damage)
    {
        // 未设置预制体时，不生成伤害数字
        if (damageTextPrefab == null)
            return;

        // 生成随机偏移，避免伤害数字完全重叠
        Vector3 randomOffset = new Vector3(
            Random.Range(-0.2f, 0.2f),
            Random.Range(0f, 0.15f),
            0f
        );

        // 计算伤害数字的生成位置
        Vector3 spawnPosition =
            transform.position + spawnOffset + randomOffset;

        // 生成独立的伤害数字
        DamageText popup = Instantiate(
            damageTextPrefab,
            spawnPosition,
            Quaternion.identity
        );

        // 设置伤害数值和显示颜色
        popup.Setup(damage, damageColor);
    }
}