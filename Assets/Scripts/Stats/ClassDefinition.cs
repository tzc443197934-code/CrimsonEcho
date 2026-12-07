using UnityEngine;

// 创建可独立配置的职业数据资源
[CreateAssetMenu(
    fileName = "NewClassDefinition",
    menuName = "Crimson Echo/Character Class",
    order = 0)]
public class ClassDefinition : ScriptableObject
{
    [Header("Class Information")]

    public CharacterClass characterClass;

    public string className;

    [TextArea(2, 5)]
    public string description;

    [Header("Level 1 Attributes")]

    // 角色一级时的基础属性
    public StatValues baseStats = new StatValues();

    [Header("Level 50 Growth Targets")]

    // 50级时的目标属性
    public float level50Health = 840f;
    public float level50Attack = 192f;
    public float level50Defense = 83f;
    public float level50Mana = 0f;

    // 50级时额外获得的攻击速度倍率
    public float level50AttackSpeedBonus = 0f;

    [Header("Mana Growth")]

    // 每10级额外获得的法力恢复
    public float manaRegenPer10Levels = 0f;
}