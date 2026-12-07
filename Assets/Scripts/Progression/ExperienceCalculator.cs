using UnityEngine;

public static class ExperienceCalculator
{
    // Demo的最高等级
    public const int MaxLevel = StatCalculator.MaxLevel;

    // 每隔多少级获得一次残响抽取机会
    public const int EchoRewardInterval = 3;

    // 经验成长曲线参数
    private const int BaseExperience = 200;
    private const int LinearGrowth = 40;
    private const int QuadraticGrowth = 3;

    // 计算当前等级升到下一级所需经验
    public static int GetRequiredExperience(int currentLevel)
    {
        currentLevel = Mathf.Clamp(
            currentLevel, 1, MaxLevel
        );

        // 满级后不再需要经验
        if (currentLevel >= MaxLevel)
            return 0;

        int growthLevel = currentLevel - 1;

        return BaseExperience
            + LinearGrowth * growthLevel
            + QuadraticGrowth * growthLevel * growthLevel;
    }

    // 计算达到指定等级需要的累计经验
    public static int GetTotalExperienceForLevel(int targetLevel)
    {
        targetLevel = Mathf.Clamp(
            targetLevel, 1, MaxLevel
        );

        int totalExperience = 0;

        for (int level = 1; level < targetLevel; level++)
        {
            totalExperience += GetRequiredExperience(level);
        }

        return totalExperience;
    }

    // 判断指定等级是否可以获得残响
    public static bool IsEchoRewardLevel(int level)
    {
        return level >= EchoRewardInterval
            && level <= MaxLevel
            && level % EchoRewardInterval == 0;
    }

    // 获取当前等级之后的下一个残响奖励等级
    public static int GetNextEchoRewardLevel(int currentLevel)
    {
        currentLevel = Mathf.Clamp(
            currentLevel, 1, MaxLevel
        );

        int nextLevel =
            (currentLevel / EchoRewardInterval + 1)
            * EchoRewardInterval;

        // 返回-1表示已经没有下一次奖励
        return nextLevel <= MaxLevel ? nextLevel : -1;
    }
}