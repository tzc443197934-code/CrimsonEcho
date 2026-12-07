using System;
using System.Collections.Generic;
using UnityEngine;

// 管理玩家职业、等级、属性修正及最终属性
[DisallowMultipleComponent]
public class PlayerStats : MonoBehaviour
{
    [Header("Character Settings")]

    // 当前基础职业的数据
    [SerializeField]
    private ClassDefinition classDefinition;

    // 当前角色等级
    [SerializeField]
    [Range(1, StatCalculator.MaxLevel)]
    private int level = 1;

    [Header("Debug Modifiers")]

    // 用于测试残响、转职及临时属性加成
    [SerializeField]
    private List<StatModifier> modifiers =
        new List<StatModifier>();

    [Header("Calculated Stats")]

    // 当前等级下，不包含额外增益的属性
    [SerializeField]
    private StatValues baseStats;

    // 包含全部有效增益的最终属性
    [SerializeField]
    private StatValues finalStats;

    [Header("Calculated Combat Values")]

    [SerializeField]
    private float finalAttackInterval;

    [SerializeField]
    private float finalDashCooldown;

    // 对外提供只读访问
    public int Level => level;

    public ClassDefinition Definition =>
        classDefinition;

    public CharacterClass CurrentClass =>
        classDefinition.characterClass;

    public bool IsInitialized =>
        classDefinition != null &&
        finalStats != null;

    // 返回副本，防止其他脚本直接修改内部数据
    public StatValues BaseStats =>
        baseStats?.Clone();

    public StatValues FinalStats =>
        finalStats?.Clone();

    public float FinalAttackInterval =>
        finalAttackInterval;

    public float FinalDashCooldown =>
        finalDashCooldown;

    // 属性发生变化时通知其他系统
    public event Action OnStatsChanged;

    private void Awake()
    {
        if (classDefinition == null)
        {
            Debug.LogError(
                "PlayerStats: Class Definition is missing.",
                this
            );

            return;
        }

        // 游戏启动时计算初始属性
        RecalculateStats();
    }

    // 重新计算玩家的全部属性
    public void RecalculateStats()
    {
        if (classDefinition == null)
        {
            return;
        }

        level = Mathf.Clamp(
            level,
            1,
            StatCalculator.MaxLevel
        );

        // 计算当前等级下的基础属性
        baseStats =
            StatCalculator.CalculateFinalStats(
                classDefinition,
                level
            );

        // 从原始职业数据计算最终属性
        finalStats =
            StatCalculator.CalculateFinalStats(
                classDefinition,
                level,
                modifiers
            );

        // 计算实际攻击间隔
        finalAttackInterval =
            StatCalculator.GetAttackInterval(
                finalStats
            );

        // 计算实际冲刺冷却
        finalDashCooldown =
            StatCalculator.GetDashCooldown(
                finalStats
            );

        // 通知其他战斗系统更新数据
        OnStatsChanged?.Invoke();
    }

    // 设置玩家等级
    public void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(
            newLevel,
            1,
            StatCalculator.MaxLevel
        );

        RecalculateStats();
    }

    // 增加一级
    public void LevelUp()
    {
        if (level >= StatCalculator.MaxLevel)
        {
            return;
        }

        SetLevel(level + 1);
    }

    // 设置基础职业
    public void SetClass(
        ClassDefinition newDefinition)
    {
        if (newDefinition == null)
        {
            return;
        }

        classDefinition = newDefinition;

        // 更换基础职业时清空旧的属性修正
        modifiers.Clear();

        RecalculateStats();
    }

    // 添加一项属性修正
    public void AddModifier(
        StatModifier modifier)
    {
        if (modifier == null)
        {
            return;
        }

        // 保存独立副本，避免外部对象修改数据
        modifiers.Add(
            new StatModifier(
                modifier.statType,
                modifier.modifierType,
                modifier.value,
                modifier.sourceId
            )
        );

        RecalculateStats();
    }

    // 批量添加属性修正
    public void AddModifiers(
        IEnumerable<StatModifier> newModifiers)
    {
        if (newModifiers == null)
        {
            return;
        }

        foreach (StatModifier modifier in newModifiers)
        {
            if (modifier == null)
            {
                continue;
            }

            modifiers.Add(
                new StatModifier(
                    modifier.statType,
                    modifier.modifierType,
                    modifier.value,
                    modifier.sourceId
                )
            );
        }

        // 批量添加结束后只计算一次
        RecalculateStats();
    }

    // 移除指定来源的所有属性修正
    public void RemoveModifiersBySource(
        string sourceId)
    {
        if (string.IsNullOrEmpty(sourceId))
        {
            return;
        }

        int removedCount = modifiers.RemoveAll(
            modifier =>
                modifier != null &&
                modifier.sourceId == sourceId
        );

        if (removedCount > 0)
        {
            RecalculateStats();
        }
    }

    // 替换同一来源的属性修正
    public void ReplaceModifiersBySource(
        string sourceId,
        IEnumerable<StatModifier> newModifiers)
    {
        if (string.IsNullOrEmpty(sourceId))
        {
            return;
        }

        // 删除该来源的旧数值
        modifiers.RemoveAll(
            modifier =>
                modifier != null &&
                modifier.sourceId == sourceId
        );

        // 添加新的属性修正
        if (newModifiers != null)
        {
            foreach (StatModifier modifier
                in newModifiers)
            {
                if (modifier == null)
                {
                    continue;
                }

                modifiers.Add(
                    new StatModifier(
                        modifier.statType,
                        modifier.modifierType,
                        modifier.value,
                        sourceId
                    )
                );
            }
        }

        // 替换完成后统一计算
        RecalculateStats();
    }

    // 清除全部属性修正
    public void ClearModifiers()
    {
        modifiers.Clear();

        RecalculateStats();
    }

    // Inspector测试：重新计算属性
    [ContextMenu("Recalculate Stats")]
    private void DebugRecalculateStats()
    {
        RecalculateStats();
    }

    // Inspector测试：提升一级
    [ContextMenu("Level Up")]
    private void DebugLevelUp()
    {
        LevelUp();
    }

    // Inspector测试：清除所有增益
    [ContextMenu("Clear All Modifiers")]
    private void DebugClearModifiers()
    {
        ClearModifiers();
    }
}