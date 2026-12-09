using System.Collections;
using UnityEngine;

// 管理一个区域内的敌人波次
[DisallowMultipleComponent]
[RequireComponent(typeof(StageRegionTrigger))]
public class StageRegionEnemyWave : MonoBehaviour
{
    [Header("Wave Settings")]

    // 按顺序激活的敌人组
    [SerializeField]
    private GameObject[] enemyWaves;

    // 两批敌人之间的等待时间
    [SerializeField]
    private float waveInterval = 1.5f;

    [Header("Runtime Information")]

    [SerializeField]
    private int currentWaveIndex = -1;

    [SerializeField]
    private int remainingEnemies;

    [SerializeField]
    private bool waveStarted;

    private StageRegionTrigger region;

    private Health[] currentEnemies;


    private void Awake()
    {
        region = GetComponent<StageRegionTrigger>();

        // 初始化时隐藏本区域全部敌人
        if (enemyWaves != null)
        {
            foreach (GameObject wave in enemyWaves)
            {
                if (wave != null)
                    wave.SetActive(false);
            }
        }

        // 监听区域激活事件
        region.OnRegionActivated += HandleRegionActivated;
    }


    // 玩家进入区域后开始战斗
    private void HandleRegionActivated(
        StageRegionTrigger activatedRegion)
    {
        if (waveStarted)
            return;

        if (enemyWaves == null ||
            enemyWaves.Length == 0)
        {
            Debug.LogError(
                $"No enemy waves configured: {region.RegionId}"
            );

            return;
        }

        waveStarted = true;

        StartCoroutine(ProcessWaves());
    }


    private IEnumerator ProcessWaves()
    {
        for (int i = 0; i < enemyWaves.Length; i++)
        {
            GameObject wave = enemyWaves[i];

            if (wave == null)
            {
                Debug.LogError("Missing enemy wave.");
                yield break;
            }

            currentWaveIndex = i;

            // 包含尚未激活的敌人
            currentEnemies =
                wave.GetComponentsInChildren<Health>(true);

            remainingEnemies = 0;

            // 在敌人激活之前监听死亡事件
            foreach (Health enemy in currentEnemies)
            {
                if (enemy == null || enemy.IsDead)
                    continue;

                remainingEnemies++;

                enemy.OnDeath += HandleEnemyDeath;
            }

            if (remainingEnemies == 0)
            {
                Debug.LogError(
                    $"Empty combat wave: {region.RegionId}"
                );

                yield break;
            }

            // 激活当前波次
            wave.SetActive(true);

            Debug.Log(
                $"Wave Started: {region.RegionId} | " +
                $"{i + 1}/{enemyWaves.Length} | " +
                $"Enemies: {remainingEnemies}"
            );

            // 等待当前波次所有敌人死亡
            yield return new WaitUntil(
                () => remainingEnemies <= 0
            );

            ClearEnemyListeners();

            Debug.Log(
                $"Wave Completed: {region.RegionId} | " +
                $"{i + 1}/{enemyWaves.Length}"
            );

            // 等待下一批敌人
            if (i < enemyWaves.Length - 1)
            {
                yield return new WaitForSeconds(
                    waveInterval
                );
            }
        }

        // 所有波次完成后，才允许完成区域
        yield return new WaitUntil(
            () => Time.timeScale > 0f
        );

        region.CompleteRegion();
    }


    private void HandleEnemyDeath()
    {
        remainingEnemies = Mathf.Max(
            0,
            remainingEnemies - 1
        );
    }


    private void ClearEnemyListeners()
    {
        if (currentEnemies == null)
            return;

        foreach (Health enemy in currentEnemies)
        {
            if (enemy != null)
            {
                enemy.OnDeath -= HandleEnemyDeath;
            }
        }

        currentEnemies = null;
    }


    private void OnDestroy()
    {
        ClearEnemyListeners();

        if (region != null)
        {
            region.OnRegionActivated -=
                HandleRegionActivated;
        }
    }
}