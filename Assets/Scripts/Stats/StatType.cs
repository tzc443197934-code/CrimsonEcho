// 统一定义角色拥有的各类属性
public enum StatType
{
    // 基础战斗属性
    MaxHealth = 0,
    AttackPower = 1,
    Defense = 2,
    MaxMana = 3,

    // 攻击属性
    AttackSpeed = 4,
    CriticalChance = 5,
    CriticalDamage = 6,
    AttackRange = 7,
    AttackAngle = 8,

    // 移动属性
    MoveSpeed = 9,
    DashSpeed = 10,
    DashDuration = 11,
    DashCooldown = 12,

    // 恢复属性
    HealthRegeneration = 13,
    ManaRegeneration = 14,
    LifeSteal = 15,

    // 特殊战斗属性
    DamageReduction = 16,
    SkillCooldownReduction = 17,
    DashCooldownReduction = 18,
    ManaCostReduction = 19,

    // 属性上限及基础攻击间隔
    AttackSpeedCap = 20,
    BaseAttackInterval = 21
}