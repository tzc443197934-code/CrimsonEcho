using System;

// 保存一项角色属性修正
[Serializable]
public class StatModifier
{
    public StatType statType;

    public StatModifierType modifierType;

    public float value;

    // 记录属性修正的来源
    public string sourceId;

    public StatModifier(
        StatType statType,
        StatModifierType modifierType,
        float value,
        string sourceId)
    {
        this.statType = statType;
        this.modifierType = modifierType;
        this.value = value;
        this.sourceId = sourceId;
    }
}