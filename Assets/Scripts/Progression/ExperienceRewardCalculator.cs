using UnityEngine;

public static class ExperienceRewardCalculator
{
    // 越级击杀的经验奖励倍率
    private static readonly float[] BonusMultipliers =
    {
        1.05f,
        1.10f,
        1.15f,
        1.25f,
        1.35f,
        1.50f,
        1.65f,
        1.80f,
        1.90f,
        2.00f
    };

    // 玩家超过敌人4级之后的经验惩罚
    private static readonly float[] PenaltyMultipliers =
    {
        0.90f,
        0.80f,
        0.65f,
        0.50f,
        0.35f,
        0.25f,
        0.15f,
        0.10f,
        0.05f
    };

    // 允许正常获得经验的等级差
    private const int FreeLevelDifference = 3;

    // 超过该等级后取消经验惩罚
    private const int PenaltyRemovalLevel = 50;

    // 根据玩家和敌人的等级计算经验倍率
    public static float GetExperienceMultiplier(
        int playerLevel,
        int enemyLevel
    )
    {
        playerLevel = Mathf.Clamp(
            playerLevel,
            1,
            ExperienceCalculator.MaxLevel
        );

        enemyLevel = Mathf.Max(1, enemyLevel);

        // 满级后不再获取经验
        if (playerLevel >= ExperienceCalculator.MaxLevel)
            return 0f;

        int levelDifference = playerLevel - enemyLevel;

        // 玩家等级低于敌人：越级击杀奖励
        if (levelDifference < 0)
        {
            int bonusIndex = Mathf.Clamp(
                -levelDifference - 1,
                0,
                BonusMultipliers.Length - 1
            );

            return BonusMultipliers[bonusIndex];
        }

        // 50级之后取消低等级经验惩罚
        if (playerLevel > PenaltyRemovalLevel)
            return 1f;

        // 等级差在允许范围内
        if (levelDifference <= FreeLevelDifference)
            return 1f;

        // 玩家等级过高：经验惩罚
        int penaltyIndex = Mathf.Clamp(
            levelDifference - FreeLevelDifference - 1,
            0,
            PenaltyMultipliers.Length - 1
        );

        return PenaltyMultipliers[penaltyIndex];
    }

    // 计算敌人最终提供的经验值
    public static float CalculateExperienceReward(
        float baseExperience,
        int playerLevel,
        int enemyLevel
    )
    {
        if (baseExperience <= 0f
            || float.IsNaN(baseExperience)
            || float.IsInfinity(baseExperience))
        {
            return 0f;
        }

        float multiplier = GetExperienceMultiplier(
            playerLevel,
            enemyLevel
        );

        return baseExperience * multiplier;
    }
}