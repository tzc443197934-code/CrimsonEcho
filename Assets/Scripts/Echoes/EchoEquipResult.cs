// 残响自动携带的处理结果
public enum EchoEquipResult
{
    // 成功装备到空余槽位
    Equipped,

    // 成功替换同系列低阶残响
    Replaced,

    // 槽位不足，仅加入收藏
    StoredNoSlot,

    // 存在携带冲突，仅加入收藏
    StoredConflict,

    // 不属于合法的进阶替换
    StoredSameSeries,

    // 已经携带该残响
    AlreadyEquipped,

    // 无效的残响数据
    Invalid
}