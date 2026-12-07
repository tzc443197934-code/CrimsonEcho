using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public class EnemyExperienceReward : MonoBehaviour
{
    [Header("Enemy Experience Settings")]

    // 敌人的实际等级
    [SerializeField, Min(1)]
    private int enemyLevel = 1;

    // 敌人提供的基础经验值
    [SerializeField, Min(0f)]
    private float baseExperience = 100f;

    [Header("Debug Settings")]

    // 是否在Console中显示经验结算信息
    [SerializeField]
    private bool showDebugLog = true;

    private Health health;

    // 防止同一个敌人重复发放经验
    private bool experienceGranted;

    public int EnemyLevel => enemyLevel;

    public float BaseExperience => baseExperience;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        // 监听敌人的死亡事件
        if (health != null)
        {
            health.OnDeath += GrantExperience;
        }
    }

    private void OnDisable()
    {
        // 取消监听，避免重复订阅事件
        if (health != null)
        {
            health.OnDeath -= GrantExperience;
        }
    }

    // 敌人死亡时结算经验
    private void GrantExperience()
    {
        if (experienceGranted)
            return;

        experienceGranted = true;

        // 基础经验为0的敌人不提供经验
        if (baseExperience <= 0f)
            return;

        // 获取当前场景中的玩家成长系统
        PlayerProgression playerProgression =
            FindFirstObjectByType<PlayerProgression>();

        if (playerProgression == null)
        {
            Debug.LogWarning(
                "Cannot find PlayerProgression."
            );

            return;
        }

        // 使用玩家击杀敌人时的实际等级
        int playerLevel = playerProgression.CurrentLevel;

        if (playerProgression.IsMaxLevel)
            return;

        float multiplier =
            ExperienceRewardCalculator
                .GetExperienceMultiplier(
                    playerLevel,
                    enemyLevel
                );

        float finalExperience =
            ExperienceRewardCalculator
                .CalculateExperienceReward(
                    baseExperience,
                    playerLevel,
                    enemyLevel
                );

        // 发放经验
        if (finalExperience > 0f)
        {
            playerProgression.AddExperience(
                finalExperience
            );
        }

        // 输出经验结算结果
        if (showDebugLog)
        {
            Debug.Log(
                $"{gameObject.name} defeated! | " +
                $"Player Lv.{playerLevel} | " +
                $"Enemy Lv.{enemyLevel} | " +
                $"Base EXP: {baseExperience:F1} | " +
                $"Multiplier: {multiplier:P0} | " +
                $"Final EXP: {finalExperience:F1}"
            );
        }
    }

    // 供未来关卡生成系统配置敌人的经验
    public void ConfigureReward(
        int level,
        float experience
    )
    {
        enemyLevel = Mathf.Max(1, level);
        baseExperience = Mathf.Max(0f, experience);
    }
}