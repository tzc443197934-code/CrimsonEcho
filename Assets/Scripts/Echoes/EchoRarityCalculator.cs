using UnityEngine;

public static class EchoRarityCalculator
{
    // 根据奖励等级获取基础稀有度权重
    // 顺序：普通、优秀、稀有、史诗、传说
    public static float[] GetBaseWeights(int level)
    {
        level = Mathf.Clamp(level, 3, 60);

        if (level <= 6)
            return new float[] { 75, 24, 1, 0, 0 };

        if (level <= 12)
            return new float[] { 60, 35, 5, 0, 0 };

        if (level <= 18)
            return new float[] { 45, 42, 12, 1, 0 };

        if (level <= 24)
            return new float[] { 32, 43, 22, 3, 0 };

        if (level <= 30)
            return new float[] { 22, 40, 32, 6, 0 };

        if (level <= 36)
            return new float[] { 15, 35, 39, 10, 1 };

        if (level <= 42)
            return new float[] { 8, 25, 45, 19, 3 };

        if (level <= 45)
            return new float[] { 3, 17, 45, 28, 7 };

        if (level <= 48)
            return new float[] { 0, 10, 38, 37, 15 };

        if (level <= 54)
            return new float[] { 0, 5, 35, 45, 15 };

        return new float[] { 0, 0, 30, 55, 15 };
    }

    // 33级之后的传说动态补偿
    private const float LegendaryBonusPerMiss = 2f;

    // 获取计入传说补偿后的稀有度权重
    public static float[] GetAdjustedWeights(
        int level,
        int legendaryMissCount
    )
    {
        float[] weights = GetBaseWeights(level);

        if (level < 33 || legendaryMissCount <= 0)
            return weights;

        int legendaryIndex =
            (int)EchoRarity.Legendary;

        float originalLegendary =
            weights[legendaryIndex];

        // 每次未出现传说，额外增加2个百分点
        float newLegendary = Mathf.Min(
            100f,
            originalLegendary +
            LegendaryBonusPerMiss * legendaryMissCount
        );

        float originalOther =
            100f - originalLegendary;

        float newOther =
            100f - newLegendary;

        // 等比例缩减其他稀有度的概率
        if (originalOther > 0f)
        {
            float scale =
                newOther / originalOther;

            for (int i = 0;
                i < legendaryIndex;
                i++)
            {
                weights[i] *= scale;
            }
        }

        weights[legendaryIndex] = newLegendary;

        return weights;
    }

    // 判断对应稀有度是否已开放
    public static bool IsRarityUnlocked(
        EchoRarity rarity,
        int level
    )
    {
        float[] weights = GetBaseWeights(level);

        switch (rarity)
        {
            case EchoRarity.Common:
            case EchoRarity.Uncommon:
                return true;

            default:
                return weights[(int)rarity] > 0f;
        }
    }
}