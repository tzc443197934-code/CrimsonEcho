using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerProgression))]
[RequireComponent(typeof(PlayerStats))]
[RequireComponent(typeof(PlayerSaveManager))]
public class EchoRewardManager : MonoBehaviour
{
    [Header("References")]

    // 残响数据库
    [SerializeField]
    private EchoDatabase database;

    // 残响选择界面
    [SerializeField]
    private EchoSelectionUI selectionUI;

    [Header("Debug")]

    [SerializeField]
    private bool showDebugLog = true;

    private PlayerProgression progression;
    private PlayerStats playerStats;
    private PlayerSaveManager saveManager;

    private System.Random random;

    // 当前展示的候选残响
    private List<EchoDefinition> currentChoices =
        new List<EchoDefinition>();

    // 当前处理的奖励等级
    private int currentRewardLevel;

    // 是否正在等待玩家选择
    private bool isSelecting;

    // 防止重复点击
    private bool processingSelection;

    // 是否存在需要检查的奖励
    private bool rewardCheckRequested = true;

    // 记录暂停前的游戏速度
    private float previousTimeScale = 1f;

    // 标记本组件是否负责暂停
    private bool ownsPause;

    public bool IsSelecting => isSelecting;

    private void Awake()
    {
        progression =
            GetComponent<PlayerProgression>();

        playerStats =
            GetComponent<PlayerStats>();

        saveManager =
            GetComponent<PlayerSaveManager>();

        random = new System.Random();
    }

    private void Start()
    {
        progression.OnExperienceChanged +=
            HandleProgressionChanged;
    }

    private void OnDestroy()
    {
        if (progression != null)
        {
            progression.OnExperienceChanged -=
                HandleProgressionChanged;
        }

        ResumeBattle();
    }

    // 成长数据改变时请求检查新奖励
    private void HandleProgressionChanged(
        float currentExperience,
        int requiredExperience
    )
    {
        rewardCheckRequested = true;
    }

    private void LateUpdate()
    {
        // 在本帧所有经验结算之后处理奖励
        // 避免连续升级过程中提前弹出界面
        if (!rewardCheckRequested
            || isSelecting
            || processingSelection)
        {
            return;
        }

        rewardCheckRequested = false;

        TryOpenNextReward();
    }

    // 尝试处理最早的一次残响奖励
    private void TryOpenNextReward()
    {
        if (database == null || selectionUI == null)
        {
            Debug.LogError(
                "EchoRewardManager references missing."
            );

            ResumeBattle();
            return;
        }

        if (progression.PendingEchoRewards <= 0)
        {
            ResumeBattle();
            return;
        }

        currentRewardLevel =
            progression.PendingEchoRewardLevels[0];

        EchoProgressData data =
            progression.EchoData;

        currentChoices.Clear();

        // 优先恢复尚未完成的旧选择
        if (data.pendingSelectionLevel != 0)
        {
            if (data.pendingSelectionLevel
                != currentRewardLevel)
            {
                Debug.LogError(
                    "Saved Echo reward level mismatch."
                );

                ResumeBattle();
                return;
            }

            foreach (string echoId
                in data.pendingChoiceIds)
            {
                EchoDefinition echo =
                    database.GetEchoById(echoId);

                if (echo == null
                    || !echo.IsEffectReady
                    || !echo.IsAvailableForClass(
                        playerStats.CurrentClass)
                    || data.OwnsEcho(echoId)
                    || currentChoices.Contains(echo))
                {
                    Debug.LogError(
                        $"Invalid saved Echo: {echoId}"
                    );

                    ResumeBattle();
                    return;
                }

                currentChoices.Add(echo);
            }
        }
        else
        {
            // 创建本轮抽取上下文
            EchoDrawContext context =
                new EchoDrawContext
                {
                    rewardLevel = currentRewardLevel,

                    characterClass =
                        playerStats.CurrentClass,

                    ownedEchoIds =
                        new List<string>(
                            data.ownedEchoIds
                        ),

                    equippedEchoIds =
                        new List<string>(
                            data.equippedEchoIds
                        ),

                    drawState = data.drawState
                };

            // 生成候选残响
            currentChoices =
                EchoDrawCalculator.GenerateChoices(
                    database,
                    context,
                    random
                );

            // 数据库候选不足时保留奖励
            if (currentChoices.Count == 0)
            {
                Debug.LogWarning(
                    "No legal Echo choices available. " +
                    "Reward has been preserved."
                );

                ResumeBattle();
                return;
            }

            // 保存本轮已经生成的候选
            data.pendingSelectionLevel =
                currentRewardLevel;

            data.pendingChoiceIds.Clear();

            foreach (EchoDefinition echo
                in currentChoices)
            {
                data.pendingChoiceIds.Add(
                    echo.echoId
                );
            }

            data.drawState = context.drawState;

            // 显示界面前先保存，防止退出重抽
            if (!saveManager.CommitEchoTransaction(
                data,
                currentRewardLevel,
                false))
            {
                Debug.LogError(
                    "Unable to save Echo choices."
                );

                ResumeBattle();
                return;
            }
        }

        if (currentChoices.Count == 0)
        {
            Debug.LogWarning(
                "Saved Echo selection is empty."
            );

            ResumeBattle();
            return;
        }

        isSelecting = true;

        PauseBattle();

        selectionUI.Show(
            currentRewardLevel,
            currentChoices,
            HandleEchoSelected
        );

        if (showDebugLog)
        {
            Debug.Log(
                $"Echo selection opened | " +
                $"Lv.{currentRewardLevel} | " +
                $"Choices: {currentChoices.Count}"
            );
        }
    }

    // 玩家完成残响选择
    private void HandleEchoSelected(
        EchoDefinition selectedEcho
    )
    {
        if (!isSelecting
            || processingSelection
            || selectedEcho == null
            || !currentChoices.Contains(selectedEcho))
        {
            return;
        }

        processingSelection = true;

        EchoProgressData data =
            progression.EchoData;

        // 再次检查当前奖励及收藏
        if (data.pendingSelectionLevel
                != currentRewardLevel
            || !data.pendingChoiceIds.Contains(
                selectedEcho.echoId)
            || data.OwnsEcho(
                selectedEcho.echoId))
        {
            processingSelection = false;
            return;
        }

        // 将残响加入收藏
        data.ownedEchoIds.Add(
            selectedEcho.echoId
        );

        // 根据当前角色等级与携带情况，
        // 尝试自动装备或替换残响
        EchoEquipResult equipResult =
            EchoLoadoutCalculator.TryAutoEquip(
                selectedEcho,
                data,
                database,
                playerStats.CurrentClass,
                playerStats.Level
            );

        // 清除已经完成的选择
        data.ClearPendingSelection();

        // 同时保存收藏并消耗本次奖励
        bool success =
            saveManager.CommitEchoTransaction(
                data,
                currentRewardLevel,
                true
            );

        if (!success)
        {
            processingSelection = false;

            selectionUI.ShowStatus(
                "Save failed. Please try again."
            );

            return;
        }

        // 输出残响携带结果
        if (showDebugLog)
        {
            Debug.Log(
                $"Echo Equip Result: {equipResult}"
            );

            Debug.Log(
                $"Echo Slots: " +
                $"{data.equippedEchoIds.Count}/" +
                $"{EchoLoadoutCalculator.GetSlotCapacity(playerStats.Level)}"
            );
        }

        isSelecting = false;
        processingSelection = false;

        currentChoices.Clear();

        selectionUI.Hide();

        // 如果还有奖励，继续处理下一轮
        // 保持战斗暂停
        if (progression.PendingEchoRewards > 0)
        {
            rewardCheckRequested = true;
        }
        else
        {
            ResumeBattle();
        }
    }

    // 暂停战斗时间
    private void PauseBattle()
    {
        if (ownsPause)
            return;

        previousTimeScale = Time.timeScale;

        Time.timeScale = 0f;
        ownsPause = true;
    }

    // 恢复暂停前的游戏时间
    private void ResumeBattle()
    {
        if (!ownsPause)
            return;

        Time.timeScale = previousTimeScale;
        ownsPause = false;
    }

    // 调试：显示玩家当前残响收藏
    [ContextMenu("Debug/Print Owned Echoes")]
    private void PrintOwnedEchoes()
    {
        PlayerProgression player =
            GetComponent<PlayerProgression>();

        EchoProgressData data =
            player.EchoData;

        Debug.Log(
            $"Owned Echoes: " +
            $"{data.ownedEchoIds.Count}\n" +
            string.Join("\n", data.ownedEchoIds)
        );
    }

    // 调试：重新检查未完成的残响奖励
    [ContextMenu("Debug/Check Pending Rewards")]
    private void CheckPendingRewards()
    {
        if (Application.isPlaying)
        {
            rewardCheckRequested = true;
        }
    }

    // Inspector 调试功能：查看当前携带残响
    [ContextMenu("Print Equipped Echoes")]
    private void DebugPrintEquippedEchoes()
    {
        if (progression == null
            || playerStats == null
            || database == null)
        {
            Debug.LogWarning(
                "Echo system is not initialized."
            );

            return;
        }

        // 获取当前残响存档数据的副本
        EchoProgressData data =
            progression.EchoData;

        // 获取当前最大槽位数量
        int capacity =
            EchoLoadoutCalculator.GetSlotCapacity(
                playerStats.Level
            );

        Debug.Log(
            $"===== Equipped Echoes ====="
        );

        Debug.Log(
            $"Player Level: {playerStats.Level}"
        );

        Debug.Log(
            $"Slots: " +
            $"{data.equippedEchoIds.Count}/{capacity}"
        );

        // 遍历所有已携带残响
        for (int i = 0; i < capacity; i++)
        {
            // 尚未装备残响的空槽
            if (i >= data.equippedEchoIds.Count)
            {
                Debug.Log(
                    $"Slot {i + 1}: Empty"
                );

                continue;
            }

            string echoId =
                data.equippedEchoIds[i];

            EchoDefinition echo =
                database.GetEchoById(echoId);

            if (echo == null)
            {
                Debug.LogWarning(
                    $"Slot {i + 1}: Invalid Echo " +
                    $"{echoId}"
                );

                continue;
            }

            // 输出残响名称、阶级及稀有度
            Debug.Log(
                $"Slot {i + 1}: " +
                $"{echo.englishName} | " +
                $"Tier {echo.tier} | " +
                $"{echo.rarity}"
            );
        }

        Debug.Log(
            $"Total Owned Echoes: " +
            $"{data.ownedEchoIds.Count}"
        );

        Debug.Log(
            "==========================="
        );
    }

}