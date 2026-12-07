using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEcho",
    menuName = "Crimson Echo/Echo Definition"
)]
public class EchoDefinition : ScriptableObject
{
    [Header("Basic Information")]

    // 唯一ID，用于数据库查询和存档
    public string echoId;

    // 中文名称
    public string echoName;

    // 英文名称
    public string englishName;

    // 残响效果描述
    [TextArea(3, 6)]
    public string description;

    // 卡片图标，后续美术阶段绑定
    public Sprite icon;

    [Header("Classification")]

    // 通用或职业专属
    public EchoType echoType =
        EchoType.Universal;

    // 残响稀有度
    public EchoRarity rarity =
        EchoRarity.Common;

    // 通用残响所属类别
    public EchoCategory category =
        EchoCategory.None;

    // 职业专属残响的职业限制
    public CharacterClass requiredClass =
        CharacterClass.Warrior;

    // 支持一个残响同时关联多个流派
    public List<EchoArchetype> archetypes =
        new List<EchoArchetype>();

    [Header("Acquisition Settings")]

    // 普通、进阶、融合或融合核心
    public EchoAcquisitionType acquisitionType =
        EchoAcquisitionType.Independent;

    // 可以进入抽取池的最低等级
    [Min(1)]
    public int minimumLevel = 3;

    // 残响在合法候选中的基础权重
    [Min(0.01f)]
    public float drawWeight = 1f;

    // 是否允许进入抽取池
    public bool canBeDrawn = true;

    [Header("Progression Settings")]

    // 同一进阶链使用相同Series ID
    public string seriesId;

    // 当前残响在进阶链中的阶段
    [Min(1)]
    public int tier = 1;

    // 进阶或固定融合需要的前置残响
    // 玩家拥有即可，不要求装备
    public List<EchoDefinition> prerequisites =
        new List<EchoDefinition>();

    // 固定融合覆盖的材料系列
    public List<string> conflictingSeriesIds =
        new List<string>();

    [Header("Fusion Core Settings")]

    // 自由融合核心的最大材料数
    [Range(2, 3)]
    public int maxFusionMaterials = 2;

    // 两件材料时，每件效果的继承比例
    [Range(0f, 1f)]
    public float twoMaterialInheritance = 0.8f;

    // 三件材料时，每件效果的继承比例
    [Range(0f, 1f)]
    public float threeMaterialInheritance = 0.85f;

    [Header("Equipment Settings")]

    // 是否替换原始主动技能
    public bool replacesActiveSkill;

    // 是否提供额外主动技能
    public bool grantsActiveSkill;

    // 配置额外的互斥组
    public string exclusiveGroupId;

    [Header("Stat Effects")]

    // 残响提供的基础属性修正
    public List<EchoStatEffect> statEffects =
        new List<EchoStatEffect>();

    [Header("Special Effects")]

    // 特殊战斗效果的唯一ID
    // 例如 warrior_ember_blade
    public string specialEffectId;

    // 特效是否已经实现并完成配置
    // 未实现的特殊残响不会进入有效抽取池
    public bool specialEffectImplemented;

    // 判断是否属于职业专属残响
    public bool IsClassSpecific =>
        echoType == EchoType.ClassSpecific;

    // 判断是否具有特殊战斗效果
    public bool HasSpecialEffect =>
        !string.IsNullOrWhiteSpace(specialEffectId)
        || replacesActiveSkill
        || grantsActiveSkill;

    // 供后续抽取系统检查效果是否可用
    public bool IsEffectReady =>
        !HasSpecialEffect
        || specialEffectImplemented;

    // 根据稀有度计算流派契合度
    public int AffinityPoints
    {
        get
        {
            if (!IsClassSpecific)
                return 0;

            switch (rarity)
            {
                case EchoRarity.Common:
                case EchoRarity.Uncommon:
                    return 1;

                case EchoRarity.Rare:
                    return 2;

                case EchoRarity.Epic:
                    return 3;

                case EchoRarity.Legendary:
                    return 4;

                default:
                    return 0;
            }
        }
    }

    // 检查指定职业能否获得此残响
    public bool IsAvailableForClass(
        CharacterClass characterClass
    )
    {
        if (echoType == EchoType.Universal)
            return true;

        return requiredClass == characterClass;
    }

    // 根据稀有度返回UI颜色
    public Color GetRarityColor()
    {
        string hexColor;

        switch (rarity)
        {
            case EchoRarity.Uncommon:
                hexColor = "#6EAF79";
                break;

            case EchoRarity.Rare:
                hexColor = "#629FCB";
                break;

            case EchoRarity.Epic:
                hexColor = "#B290DB";
                break;

            case EchoRarity.Legendary:
                hexColor = "#DEB36C";
                break;

            default:
                hexColor = "#969BA5";
                break;
        }

        if (ColorUtility.TryParseHtmlString(
            hexColor, out Color result))
        {
            return result;
        }

        return Color.white;
    }

    // 将残响属性转换成统一属性系统的修正项
    public List<StatModifier> CreateStatModifiers()
    {
        List<StatModifier> modifiers =
            new List<StatModifier>();

        foreach (EchoStatEffect effect in statEffects)
        {
            if (effect == null)
                continue;

            modifiers.Add(
                new StatModifier(
                    effect.statType,
                    effect.modifierType,
                    effect.value,
                    "echo:" + echoId
                )
            );
        }

        return modifiers;
    }
}

// 单项残响属性修正
[Serializable]
public class EchoStatEffect
{
    public StatType statType;

    public StatModifierType modifierType;

    public float value;
}