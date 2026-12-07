using System;
using System.Collections.Generic;
using UnityEngine;

// 管理备战阶段的残响调整
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerProgression))]
[RequireComponent(typeof(PlayerSaveManager))]
[RequireComponent(typeof(EchoRewardManager))]
public class EchoPreparationManager : MonoBehaviour
{
    [Header("References")]

    [SerializeField]
    private EchoDatabase database;


    [Header("Debug Settings")]

    [SerializeField]
    private bool showDebugLog = true;

    // 用于Inspector测试的目标残响
    [SerializeField]
    private EchoDefinition debugTargetEcho;


    [Header("Runtime Information")]

    [SerializeField]
    private bool isPreparing;

    [SerializeField]
    private List<string> draftEquippedEchoIds =
        new List<string>();

    [SerializeField]
    private string lastOperationMessage;


    private PlayerStats playerStats;

    private PlayerProgression progression;

    private PlayerSaveManager saveManager;

    private EchoRewardManager rewardManager;

    private float previousTimeScale = 1f;


    // 对外提供当前备战状态
    public bool IsPreparing => isPreparing;

    // 获取当前可用的槽位数量
    public int SlotCapacity =>
        EchoLoadoutCalculator.GetSlotCapacity(
            playerStats.Level
        );

    // 返回只读的临时携带列表
    public IReadOnlyList<string> DraftEquippedEchoIds =>
        draftEquippedEchoIds.AsReadOnly();

    public string LastOperationMessage =>
        lastOperationMessage;


    // 供后续备战UI监听
    public event Action OnPreparationChanged;


    private void Awake()
    {
        playerStats =
            GetComponent<PlayerStats>();

        progression =
            GetComponent<PlayerProgression>();

        saveManager =
            GetComponent<PlayerSaveManager>();

        rewardManager =
            GetComponent<EchoRewardManager>();

        isPreparing = false;

        draftEquippedEchoIds.Clear();
    }


    // 进入备战阶段
    // 正式游戏中由关卡通关事件调用
    public bool EnterPreparation()
    {
        if (!Application.isPlaying
            || !isActiveAndEnabled
            || isPreparing
            || database == null
            || !playerStats.IsInitialized)
        {
            return false;
        }

        // 残响抽取期间禁止进入备战
        if (rewardManager.IsSelecting
            || progression.PendingEchoRewards > 0)
        {
            return ReportResult(
                false,
                "Finish pending Echo rewards first."
            );
        }

        // 避免与其他暂停菜单发生冲突
        if (Time.timeScale <= 0f)
        {
            return ReportResult(
                false,
                "The game is already paused."
            );
        }

        // 复制当前已携带残响
        EchoProgressData data =
            progression.EchoData;

        draftEquippedEchoIds =
            new List<string>(
                data.equippedEchoIds
            );

        isPreparing = true;

        // 保存原来的游戏速度
        previousTimeScale = Time.timeScale;

        // 暂停战斗
        Time.timeScale = 0f;

        return ReportResult(
            true,
            "Preparation started."
        );
    }


    // 备战阶段尝试装备残响
    public bool TryEquipEcho(string echoId)
    {
        if (!isPreparing)
        {
            return ReportResult(
                false,
                "Not in preparation."
            );
        }

        if (string.IsNullOrEmpty(echoId))
        {
            return ReportResult(
                false,
                "Invalid Echo ID."
            );
        }

        EchoProgressData data =
            progression.EchoData;

        // 只能装备已收藏的残响
        if (!data.OwnsEcho(echoId))
        {
            return ReportResult(
                false,
                "Echo is not owned."
            );
        }

        EchoDefinition newEcho =
            database.GetEchoById(echoId);

        if (newEcho == null)
        {
            return ReportResult(
                false,
                "Echo not found."
            );
        }

        // 检查基础职业限制
        if (!newEcho.IsAvailableForClass(
            playerStats.CurrentClass))
        {
            return ReportResult(
                false,
                "Echo class requirement not met."
            );
        }

        // 不允许携带尚未实现的正式残响
        if (!newEcho.IsEffectReady)
        {
            return ReportResult(
                false,
                "Echo effect is not implemented."
            );
        }

        // 检查最低等级要求
        if (playerStats.Level < newEcho.minimumLevel)
        {
            return ReportResult(
                false,
                "Echo level requirement not met."
            );
        }

        if (draftEquippedEchoIds.Contains(echoId))
        {
            return ReportResult(
                false,
                "Echo is already equipped."
            );
        }


        // 查找同系列残响所在槽位
        int replaceIndex = -1;

        for (int i = 0;
            i < draftEquippedEchoIds.Count;
            i++)
        {
            EchoDefinition equippedEcho =
                database.GetEchoById(
                    draftEquippedEchoIds[i]
                );

            if (equippedEcho == null)
            {
                return ReportResult(
                    false,
                    "Invalid equipped Echo."
                );
            }

            if (EchoLoadoutCalculator.IsSameSeries(
                newEcho,
                equippedEcho))
            {
                replaceIndex = i;
                break;
            }
        }


        // 创建候选配置，验证成功后才更新
        List<string> candidate =
            new List<string>(
                draftEquippedEchoIds
            );

        bool isReplacement =
            replaceIndex >= 0;

        if (isReplacement)
        {
            // 备战阶段允许同系列自由切换
            // 包括从高阶切换回低阶
            candidate[replaceIndex] = echoId;
        }
        else
        {
            // 不同系列需要空余槽位
            if (candidate.Count >= SlotCapacity)
            {
                return ReportResult(
                    false,
                    "No available Echo slots."
                );
            }

            candidate.Add(echoId);
        }


        // 检查整个候选配置是否合法
        if (!ValidateLoadout(
            candidate,
            out string validationMessage))
        {
            return ReportResult(
                false,
                validationMessage
            );
        }

        // 验证成功后更新临时配置
        draftEquippedEchoIds = candidate;

        return ReportResult(
            true,
            isReplacement
                ? $"Echo replaced: {newEcho.englishName}"
                : $"Echo equipped: {newEcho.englishName}"
        );
    }


    // 卸下指定残响
    public bool TryUnequipEcho(string echoId)
    {
        if (!isPreparing)
        {
            return ReportResult(
                false,
                "Not in preparation."
            );
        }

        // 只删除临时携带记录
        // 不删除玩家收藏
        if (!draftEquippedEchoIds.Remove(echoId))
        {
            return ReportResult(
                false,
                "Echo is not equipped."
            );
        }

        return ReportResult(
            true,
            $"Echo unequipped: {echoId}"
        );
    }


    // 恢复为进入备战前的残响配置
    public bool ResetDraftLoadout()
    {
        if (!isPreparing)
        {
            return false;
        }

        EchoProgressData data =
            progression.EchoData;

        draftEquippedEchoIds =
            new List<string>(
                data.equippedEchoIds
            );

        return ReportResult(
            true,
            "Draft loadout reset."
        );
    }


    // 验证完整残响配置
    private bool ValidateLoadout(
        List<string> echoIds,
        out string message)
    {
        message = "";

        if (echoIds == null)
        {
            message = "Invalid loadout.";
            return false;
        }

        // 检查槽位数量
        if (echoIds.Count > SlotCapacity)
        {
            message = "Echo slot limit exceeded.";
            return false;
        }

        EchoProgressData data =
            progression.EchoData;

        HashSet<string> uniqueIds =
            new HashSet<string>();

        List<EchoDefinition> validEchoes =
            new List<EchoDefinition>();

        foreach (string echoId in echoIds)
        {
            // 检查重复携带
            if (!uniqueIds.Add(echoId))
            {
                message = "Duplicate equipped Echo.";
                return false;
            }

            // 检查收藏归属
            if (!data.OwnsEcho(echoId))
            {
                message = "Echo is not owned.";
                return false;
            }

            EchoDefinition echo =
                database.GetEchoById(echoId);

            if (echo == null)
            {
                message = "Echo not found.";
                return false;
            }

            // 检查职业限制
            if (!echo.IsAvailableForClass(
                playerStats.CurrentClass))
            {
                message = "Echo class mismatch.";
                return false;
            }

            // 检查等级和效果状态
            if (playerStats.Level < echo.minimumLevel
                || !echo.IsEffectReady)
            {
                message = "Echo requirements not met.";
                return false;
            }

            // 检查与其他已验证残响的冲突
            foreach (EchoDefinition otherEcho
                in validEchoes)
            {
                if (EchoLoadoutCalculator.AreConflicting(
                    echo,
                    otherEcho))
                {
                    message =
                        $"Echo conflict: " +
                        $"{echo.englishName} / " +
                        $"{otherEcho.englishName}";

                    return false;
                }
            }

            validEchoes.Add(echo);
        }

        return true;
    }


    // 确认备战配置并正式保存
    public bool ConfirmPreparation()
    {
        if (!isPreparing)
        {
            return false;
        }

        // 不允许提交非法配置
        if (!ValidateLoadout(
            draftEquippedEchoIds,
            out string message))
        {
            return ReportResult(
                false,
                message
            );
        }

        EchoProgressData data =
            progression.EchoData;

        // 将临时携带列表写入数据副本
        data.equippedEchoIds =
            new List<string>(
                draftEquippedEchoIds
            );

        // 提交存档事务
        if (!saveManager.CommitEchoLoadout(data))
        {
            // 保存失败则继续保留备战界面
            return ReportResult(
                false,
                "Failed to save Echo loadout."
            );
        }

        // 保存成功后，其他属性与UI系统
        // 会通过已有事件自动刷新
        ExitPreparation();

        return ReportResult(
            true,
            "Preparation confirmed."
        );
    }


    // 放弃本次备战修改
    public bool CancelPreparation()
    {
        if (!isPreparing)
        {
            return false;
        }

        // 没有保存临时配置
        // 因此原来的残响与属性不会受到影响
        ExitPreparation();

        return ReportResult(
            true,
            "Preparation cancelled."
        );
    }


    // 退出备战状态
    private void ExitPreparation()
    {
        isPreparing = false;

        draftEquippedEchoIds.Clear();

        // 恢复进入备战之前的游戏速度
        Time.timeScale = previousTimeScale;
    }


    // 防止组件被销毁或禁用后游戏仍然暂停
    private void OnDisable()
    {
        if (isPreparing)
        {
            ExitPreparation();

            OnPreparationChanged?.Invoke();
        }
    }


    // 统一处理操作结果
    private bool ReportResult(
        bool success,
        string message)
    {
        lastOperationMessage = message;

        if (showDebugLog)
        {
            Debug.Log(
                $"Preparation | " +
                $"{(success ? "Success" : "Rejected")} | " +
                $"{message}"
            );
        }

        // 通知未来的备战UI更新
        OnPreparationChanged?.Invoke();

        return success;
    }


    // 以下为Unity编辑器开发测试入口
    // 不会被编译进正式玩家版本

#if UNITY_EDITOR

    [ContextMenu("Debug/Enter Preparation")]
    private void DebugEnterPreparation()
    {
        if (Application.isPlaying)
        {
            EnterPreparation();
        }
    }


    [ContextMenu("Debug/Equip Target Echo")]
    private void DebugEquipTargetEcho()
    {
        if (!Application.isPlaying
            || debugTargetEcho == null)
        {
            return;
        }

        TryEquipEcho(
            debugTargetEcho.echoId
        );
    }


    [ContextMenu("Debug/Unequip Target Echo")]
    private void DebugUnequipTargetEcho()
    {
        if (!Application.isPlaying
            || debugTargetEcho == null)
        {
            return;
        }

        TryUnequipEcho(
            debugTargetEcho.echoId
        );
    }


    [ContextMenu("Debug/Reset Draft")]
    private void DebugResetDraft()
    {
        if (Application.isPlaying)
        {
            ResetDraftLoadout();
        }
    }


    [ContextMenu("Debug/Confirm Preparation")]
    private void DebugConfirmPreparation()
    {
        if (Application.isPlaying)
        {
            ConfirmPreparation();
        }
    }


    [ContextMenu("Debug/Cancel Preparation")]
    private void DebugCancelPreparation()
    {
        if (Application.isPlaying)
        {
            CancelPreparation();
        }
    }

#endif
}