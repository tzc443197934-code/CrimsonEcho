using System.Collections.Generic;

// 根据职业、等级和残响计算备战属性
// 不依赖战斗场景中的Player对象
public static class PreparationStatCalculator
{
    public static StatValues Calculate(
        ClassDefinition classDefinition,
        int level,
        EchoProgressData echoData,
        EchoDatabase database)
    {
        if (classDefinition == null)
            return null;

        // 保存当前携带残响提供的属性修正
        List<StatModifier> modifiers =
            new List<StatModifier>();

        // 防止同一个残响被重复计算
        HashSet<string> processedIds =
            new HashSet<string>();

        if (echoData != null
            && database != null
            && echoData.equippedEchoIds != null
            && echoData.ownedEchoIds != null)
        {
            foreach (string echoId
                in echoData.equippedEchoIds)
            {
                // 跳过无效及重复残响
                if (string.IsNullOrEmpty(echoId)
                    || !processedIds.Add(echoId))
                {
                    continue;
                }

                // 未拥有的残响不参与属性计算
                if (!echoData.OwnsEcho(echoId))
                    continue;

                // 从数据库读取残响定义
                EchoDefinition echo =
                    database.GetEchoById(echoId);

                if (echo == null)
                    continue;

                // 检查职业限制和效果实现状态
                if (!echo.IsAvailableForClass(
                    classDefinition.characterClass)
                    || !echo.IsEffectReady)
                {
                    continue;
                }

                // 复用实际战斗系统的残响属性转换
                List<StatModifier> echoModifiers =
                    echo.CreateStatModifiers();

                if (echoModifiers != null)
                {
                    modifiers.AddRange(
                        echoModifiers
                    );
                }
            }
        }

        // 使用统一属性计算器
        // 保证备战与战斗使用相同成长和加成公式
        return StatCalculator.CalculateFinalStats(
            classDefinition,
            level,
            modifiers
        );
    }
}