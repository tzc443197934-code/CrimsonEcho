// 定义属性修正的计算方式
public enum StatModifierType
{
    // 固定数值加成
    Flat = 0,

    // 同类百分比加算
    PercentAdditive = 1,

    // 独立百分比乘算
    PercentMultiplicative = 2
}