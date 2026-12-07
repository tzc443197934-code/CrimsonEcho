using System.Collections.Generic;
using UnityEngine;

// 统一负责角色成长、属性修正和属性限制
public static class StatCalculator
{
    public const int MaxLevel = 60;
    public const int MainGrowthLevel = 50;

    // 计算当前等级的成长系数
    public static float GetGrowthFactor(int level)
    {
        level = Mathf.Clamp(level, 1, MaxLevel);

        float t =
            (Mathf.Min(level, MainGrowthLevel) - 1f)
            / (MainGrowthLevel - 1f);

        // 1-50级使用二次曲线成长
        float growth = 0.55f * t + 0.45f * t * t;

        // 51-60级大幅降低属性成长
        if (level > MainGrowthLevel)
        {
            growth +=
                (level - MainGrowthLevel) * 0.004f;
        }

        return growth;
    }

    // 根据职业数据计算等级基础属性
    public static StatValues CalculateBaseStats(
        ClassDefinition definition,
        int level)
    {
        if (definition == null)
        {
            throw new System.ArgumentNullException(
                nameof(definition)
            );
        }

        level = Mathf.Clamp(level, 1, MaxLevel);

        // 复制数据，避免修改原始职业资源
        StatValues stats = definition.baseStats.Clone();

        float growth = GetGrowthFactor(level);

        // 计算生命值成长
        stats.maxHealth = Mathf.LerpUnclamped(
            definition.baseStats.maxHealth,
            definition.level50Health,
            growth
        );

        // 计算攻击力成长
        stats.attackPower = Mathf.LerpUnclamped(
            definition.baseStats.attackPower,
            definition.level50Attack,
            growth
        );

        // 计算防御力成长
        stats.defense = Mathf.LerpUnclamped(
            definition.baseStats.defense,
            definition.level50Defense,
            growth
        );

        // 计算最大法力值成长
        stats.maxMana = Mathf.LerpUnclamped(
            definition.baseStats.maxMana,
            definition.level50Mana,
            growth
        );

        // 攻速成长在50级后停止
        float attackSpeedGrowth =
            (Mathf.Min(level, 50) - 1f) / 49f;

        stats.attackSpeed +=
            definition.level50AttackSpeedBonus
            * attackSpeedGrowth;

        // 每10级提升一次基础法力恢复
        int manaGrowthSteps =
            Mathf.Min(level, 50) / 10;

        stats.manaRegeneration +=
            manaGrowthSteps
            * definition.manaRegenPer10Levels;

        return stats;
    }

    // 计算单项属性的所有修正
    public static float CalculateStat(
        float baseValue,
        StatType statType,
        IEnumerable<StatModifier> modifiers)
    {
        float flatBonus = 0f;
        float additiveBonus = 0f;
        float multiplier = 1f;

        if (modifiers != null)
        {
            foreach (StatModifier modifier in modifiers)
            {
                if (modifier == null ||
                    modifier.statType != statType)
                {
                    continue;
                }

                switch (modifier.modifierType)
                {
                    case StatModifierType.Flat:

                        flatBonus += modifier.value;
                        break;

                    case StatModifierType.PercentAdditive:

                        additiveBonus += modifier.value;
                        break;

                    case StatModifierType.PercentMultiplicative:

                        multiplier *=
                            1f + modifier.value;
                        break;
                }
            }
        }

        // 固定值 → 百分比加算 → 独立乘算
        return (baseValue + flatBonus)
            * (1f + additiveBonus)
            * multiplier;
    }

    // 计算角色最终属性
    public static StatValues CalculateFinalStats(
        ClassDefinition definition,
        int level,
        IEnumerable<StatModifier> modifiers = null)
    {
        StatValues stats =
            CalculateBaseStats(definition, level);

        // 基础战斗属性
        stats.maxHealth = CalculateStat(
            stats.maxHealth,
            StatType.MaxHealth,
            modifiers
        );

        stats.attackPower = CalculateStat(
            stats.attackPower,
            StatType.AttackPower,
            modifiers
        );

        stats.defense = CalculateStat(
            stats.defense,
            StatType.Defense,
            modifiers
        );

        stats.maxMana = CalculateStat(
            stats.maxMana,
            StatType.MaxMana,
            modifiers
        );

        // 攻击属性
        stats.attackSpeed = CalculateStat(
            stats.attackSpeed,
            StatType.AttackSpeed,
            modifiers
        );

        stats.attackSpeedCap = CalculateStat(
            stats.attackSpeedCap,
            StatType.AttackSpeedCap,
            modifiers
        );

        stats.criticalChance = CalculateStat(
            stats.criticalChance,
            StatType.CriticalChance,
            modifiers
        );

        stats.criticalDamage = CalculateStat(
            stats.criticalDamage,
            StatType.CriticalDamage,
            modifiers
        );

        stats.attackRange = CalculateStat(
            stats.attackRange,
            StatType.AttackRange,
            modifiers
        );

        stats.attackAngle = CalculateStat(
            stats.attackAngle,
            StatType.AttackAngle,
            modifiers
        );

        stats.baseAttackInterval = CalculateStat(
            stats.baseAttackInterval,
            StatType.BaseAttackInterval,
            modifiers
        );

        // 移动属性
        stats.moveSpeed = CalculateStat(
            stats.moveSpeed,
            StatType.MoveSpeed,
            modifiers
        );

        stats.dashSpeed = CalculateStat(
            stats.dashSpeed,
            StatType.DashSpeed,
            modifiers
        );

        stats.dashDuration = CalculateStat(
            stats.dashDuration,
            StatType.DashDuration,
            modifiers
        );

        stats.dashCooldown = CalculateStat(
            stats.dashCooldown,
            StatType.DashCooldown,
            modifiers
        );

        // 恢复属性
        stats.healthRegeneration = CalculateStat(
            stats.healthRegeneration,
            StatType.HealthRegeneration,
            modifiers
        );

        stats.manaRegeneration = CalculateStat(
            stats.manaRegeneration,
            StatType.ManaRegeneration,
            modifiers
        );

        stats.lifeSteal = CalculateStat(
            stats.lifeSteal,
            StatType.LifeSteal,
            modifiers
        );

        // 特殊属性
        stats.damageReduction = CalculateStat(
            stats.damageReduction,
            StatType.DamageReduction,
            modifiers
        );

        stats.skillCooldownReduction = CalculateStat(
            stats.skillCooldownReduction,
            StatType.SkillCooldownReduction,
            modifiers
        );

        stats.dashCooldownReduction = CalculateStat(
            stats.dashCooldownReduction,
            StatType.DashCooldownReduction,
            modifiers
        );

        stats.manaCostReduction = CalculateStat(
            stats.manaCostReduction,
            StatType.ManaCostReduction,
            modifiers
        );

        // 应用所有属性限制
        ApplyStatLimits(stats, definition, level);

        return stats;
    }

    // 限制属性上下限，避免异常数值
    private static void ApplyStatLimits(
        StatValues stats,
        ClassDefinition definition,
        int level)
    {
        stats.maxHealth = Mathf.Max(
            1f, stats.maxHealth
        );

        stats.attackPower = Mathf.Max(
            0f, stats.attackPower
        );

        stats.defense = Mathf.Max(
            0f, stats.defense
        );

        stats.maxMana = Mathf.Max(
            0f, stats.maxMana
        );

        // 攻速允许通过特殊技能和转职突破常规上限
        stats.attackSpeedCap = Mathf.Clamp(
            stats.attackSpeedCap, 0.1f, 3.3f
        );

        stats.attackSpeed = Mathf.Clamp(
            stats.attackSpeed,
            0.1f,
            stats.attackSpeedCap
        );

        // 暴击率最高75%
        stats.criticalChance = Mathf.Clamp(
            stats.criticalChance, 0f, 0.75f
        );

        stats.criticalDamage = Mathf.Max(
            1f, stats.criticalDamage
        );

        stats.attackRange = Mathf.Max(
            0.1f, stats.attackRange
        );

        stats.attackAngle = Mathf.Clamp(
            stats.attackAngle, 0f, 360f
        );

        stats.baseAttackInterval = Mathf.Max(
            0.05f, stats.baseAttackInterval
        );

        // 移动与冲刺属性
        stats.moveSpeed = Mathf.Max(
            0f, stats.moveSpeed
        );

        stats.dashSpeed = Mathf.Max(
            0f, stats.dashSpeed
        );

        stats.dashDuration = Mathf.Max(
            0.01f, stats.dashDuration
        );

        stats.dashCooldown = Mathf.Max(
            0.1f, stats.dashCooldown
        );

        // 自然回血最高为最大生命值的1%/秒
        stats.healthRegeneration = Mathf.Clamp(
            stats.healthRegeneration, 0f, 0.01f
        );

        // 法力恢复增幅最高100%
        if (stats.maxMana > 0f)
        {
            float baseManaRegen =
                definition.baseStats.manaRegeneration
                + Mathf.Min(
                    Mathf.Clamp(level, 1, 60), 50
                ) / 10
                * definition.manaRegenPer10Levels;

            stats.manaRegeneration = Mathf.Clamp(
                stats.manaRegeneration,
                0f,
                Mathf.Max(0f, baseManaRegen * 2f)
            );
        }
        else
        {
            stats.manaRegeneration = 0f;
        }

        // 吸血率最高50%
        stats.lifeSteal = Mathf.Clamp(
            stats.lifeSteal, 0f, 0.5f
        );

        // 通用直接伤害减免最高25%
        stats.damageReduction = Mathf.Clamp(
            stats.damageReduction, 0f, 0.25f
        );

        // 技能冷却缩减最高40%
        stats.skillCooldownReduction = Mathf.Clamp(
            stats.skillCooldownReduction, 0f, 0.4f
        );

        // 冲刺冷却缩减最高30%
        stats.dashCooldownReduction = Mathf.Clamp(
            stats.dashCooldownReduction, 0f, 0.3f
        );

        // 法力消耗缩减最高40%
        stats.manaCostReduction = Mathf.Clamp(
            stats.manaCostReduction, 0f, 0.4f
        );

        // 基础数值统一取整
        stats.maxHealth = Mathf.Round(stats.maxHealth);
        stats.attackPower = Mathf.Round(stats.attackPower);
        stats.defense = Mathf.Round(stats.defense);
        stats.maxMana = Mathf.Round(stats.maxMana);
    }

    // 获取最终普通攻击间隔
    public static float GetAttackInterval(
        StatValues stats)
    {
        return stats.baseAttackInterval
            / stats.attackSpeed;
    }

    // 获取实际冲刺冷却
    public static float GetDashCooldown(
        StatValues stats)
    {
        return stats.dashCooldown
            * (1f - stats.dashCooldownReduction);
    }

    // 获取实际主动技能冷却
    public static float GetSkillCooldown(
        float baseCooldown,
        StatValues stats)
    {
        return Mathf.Max(0f, baseCooldown)
            * (1f - stats.skillCooldownReduction);
    }
}