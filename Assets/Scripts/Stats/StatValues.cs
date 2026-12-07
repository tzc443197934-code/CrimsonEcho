using System;
using UnityEngine;

// 一组可被Unity序列化的角色属性
[Serializable]
public class StatValues
{
    [Header("Base Attributes")]
    public float maxHealth = 150f;
    public float attackPower = 20f;
    public float defense = 12f;
    public float maxMana = 0f;

    [Header("Attack Attributes")]
    public float baseAttackInterval = 0.65f;
    public float attackSpeed = 1f;
    public float attackSpeedCap = 2.5f;

    [Range(0f, 1f)]
    public float criticalChance = 0.2f;

    public float criticalDamage = 1.6f;
    public float attackRange = 1.8f;
    public float attackAngle = 100f;

    [Header("Movement Attributes")]
    public float moveSpeed = 5f;
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 1.2f;

    [Header("Recovery Attributes")]
    public float healthRegeneration = 0f;
    public float manaRegeneration = 0f;

    [Range(0f, 1f)]
    public float lifeSteal = 0.05f;

    [Header("Special Attributes")]
    [Range(0f, 1f)]
    public float damageReduction = 0f;

    [Range(0f, 1f)]
    public float skillCooldownReduction = 0f;

    [Range(0f, 1f)]
    public float dashCooldownReduction = 0f;

    [Range(0f, 1f)]
    public float manaCostReduction = 0f;

    // 复制当前属性，避免修改原始职业数据
    public StatValues Clone()
    {
        return (StatValues)MemberwiseClone();
    }
}