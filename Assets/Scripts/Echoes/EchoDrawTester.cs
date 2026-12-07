using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class EchoDrawTester : MonoBehaviour
{
    [Header("Database")]

    [SerializeField]
    private EchoDatabase database;

    [Header("Test Context")]

    [SerializeField]
    private EchoDrawContext context =
        new EchoDrawContext();

    [Header("Random Settings")]

    // 使用固定种子，便于复现测试
    [SerializeField]
    private int randomSeed = 12345;

    private System.Random random;

    // 查看当前全部合法候选
    [ContextMenu("Debug/Print Candidate Pool")]
    private void PrintCandidatePool()
    {
        if (database == null)
        {
            Debug.LogError("Echo Database is missing.");
            return;
        }

        List<EchoDefinition> candidates =
            EchoDrawCalculator.BuildCandidatePool(
                database,
                context
            );

        StringBuilder message =
            new StringBuilder();

        message.AppendLine(
            $"Candidate Pool: {candidates.Count}"
        );

        foreach (EchoDefinition echo in candidates)
        {
            message.AppendLine(
                $"{echo.englishName} | " +
                $"{echo.rarity} | " +
                $"{echo.echoId}"
            );
        }

        Debug.Log(message.ToString());
    }

    // 测试一轮五选一
    [ContextMenu("Debug/Generate Choices")]
    private void GenerateChoices()
    {
        if (database == null)
        {
            Debug.LogError("Echo Database is missing.");
            return;
        }

        if (!Application.isPlaying)
        {
            Debug.LogWarning(
                "Enter Play Mode before drawing."
            );

            return;
        }

        if (random == null)
        {
            random = new System.Random(randomSeed);
        }

        List<EchoDefinition> choices =
            EchoDrawCalculator.GenerateChoices(
                database,
                context,
                random
            );

        StringBuilder message =
            new StringBuilder();

        message.AppendLine(
            $"Echo Draw | Lv.{context.rewardLevel} | " +
            $"{context.characterClass}"
        );

        message.AppendLine(
            $"Choices: {choices.Count}"
        );

        HashSet<string> uniqueIds =
            new HashSet<string>();

        foreach (EchoDefinition echo in choices)
        {
            message.AppendLine(
                $"[{echo.rarity}] {echo.englishName} | " +
                $"ID: {echo.echoId}"
            );

            if (!uniqueIds.Add(echo.echoId))
            {
                Debug.LogError(
                    $"Duplicate choice: {echo.echoId}"
                );
            }
        }

        message.AppendLine(
            $"Legendary Miss Count: " +
            $"{context.drawState.legendaryMissCount}"
        );

        Debug.Log(message.ToString());

        if (choices.Count < EchoDrawCalculator.ChoiceCount)
        {
            Debug.LogWarning(
                "Not enough legal Echo candidates."
            );
        }
    }

    // 重置抽取历史和随机种子
    // 不影响真实玩家或存档
    [ContextMenu("Debug/Reset Draw State")]
    private void ResetDrawState()
    {
        context.drawState = new EchoDrawState();

        random = new System.Random(randomSeed);

        Debug.Log("Echo draw test state reset.");
    }

    // 查看当前稀有度权重
    [ContextMenu("Debug/Print Rarity Weights")]
    private void PrintRarityWeights()
    {
        float[] weights =
            EchoRarityCalculator.GetAdjustedWeights(
                context.rewardLevel,
                context.drawState.legendaryMissCount
            );

        StringBuilder message =
            new StringBuilder();

        message.AppendLine(
            $"Rarity Weights | Lv.{context.rewardLevel}"
        );

        float total = 0f;

        for (int i = 0; i < weights.Length; i++)
        {
            message.AppendLine(
                $"{(EchoRarity)i}: {weights[i]:F2}%"
            );

            total += weights[i];
        }

        message.AppendLine(
            $"Total: {total:F2}%"
        );

        Debug.Log(message.ToString());
    }
}