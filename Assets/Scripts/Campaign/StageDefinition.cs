using UnityEngine;

// 单个关卡的基础配置
[CreateAssetMenu(
    fileName = "NewStage",
    menuName = "Crimson Echo/Campaign/Stage Definition"
)]
public class StageDefinition : ScriptableObject
{
    [Header("Stage Identity")]

    // 关卡唯一ID，用于存档识别
    public string stageId;

    // 章节编号
    [Min(1)]
    public int chapterNumber = 1;

    // 章节内关卡编号
    [Min(1)]
    public int stageNumber = 1;

    // 关卡显示名称
    public string stageName;

    [Header("Stage Information")]

    [TextArea(3, 6)]
    public string description;

    // 建议等级，仅用于提示
    [Range(1, 60)]
    public int recommendedLevel = 1;

    // 实际加载的战斗场景
    public string battleSceneName = "Battle_Test";

    [Header("Stage Progression")]

    // 是否默认解锁
    public bool initiallyUnlocked;

    // 解锁该关卡所需通过的前置关卡ID
    public string[] prerequisiteStageIds;

    // 下一关ID
    public string nextStageId;

    [Header("Boss Settings")]

    // 是否为Boss关卡
    public bool isBossStage;

    // 是否为种族最终Boss关卡
    public bool isFinalBossStage;

    [Header("Visual Assets")]

    // 未来用于关卡选择和备战页面
    public Sprite previewImage;
}