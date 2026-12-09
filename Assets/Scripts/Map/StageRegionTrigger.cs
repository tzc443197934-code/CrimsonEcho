using System;
using UnityEngine;
using UnityEngine.Events;

// 管理地图区域触发及完成状态
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class StageRegionTrigger : MonoBehaviour
{
    public enum RegionState
    {
        Waiting,
        Active,
        Completed
    }


    [Header("Region Settings")]

    // 区域唯一标识
    [SerializeField]
    private string regionId = "Region_A";

    // 区域显示名称
    [SerializeField]
    private string regionName = "Region A";

    // 是否为必须完成的区域
    [SerializeField]
    private bool requiredForVictory = true;

    // 进入区域后是否立即完成
    // 用于简单探索目标及测试
    [SerializeField]
    private bool completeOnEnter = false;


    [Header("Prerequisites")]

    // 必须先完成的其他区域
    [SerializeField]
    private StageRegionTrigger[] prerequisiteRegions;


    [Header("Region Events")]

    // 区域触发时执行的事件
    [SerializeField]
    private UnityEvent onRegionActivated;

    // 区域完成时执行的事件
    [SerializeField]
    private UnityEvent onRegionCompleted;


    [Header("Runtime State")]

    [SerializeField]
    private RegionState currentState =
        RegionState.Waiting;


    // 对外提供区域信息
    public string RegionId => regionId;

    public string RegionName => regionName;

    public bool RequiredForVictory =>
        requiredForVictory;

    public RegionState CurrentState =>
        currentState;

    public bool IsCompleted =>
        currentState == RegionState.Completed;

    public bool IsActive =>
        currentState == RegionState.Active;


    // 为未来刷新怪物及剧情系统预留事件
    public event Action<StageRegionTrigger>
        OnRegionActivated;

    public event Action<StageRegionTrigger>
        OnRegionCompleted;


    private void Awake()
    {
        // 确保区域碰撞体为触发器
        GetComponent<BoxCollider2D>()
            .isTrigger = true;

        // 每次进入关卡重新初始化
        currentState = RegionState.Waiting;
    }


    private void OnTriggerEnter2D(
        Collider2D other
    )
    {
        TryActivateFromPlayer(other);
    }


    private void OnTriggerStay2D(
        Collider2D other
    )
    {
        // 玩家已进入区域但前置条件未满足时，
        // 持续检查是否已经允许触发
        TryActivateFromPlayer(other);
    }


    private void TryActivateFromPlayer(
        Collider2D other
    )
    {
        if (Time.timeScale <= 0f ||
            currentState != RegionState.Waiting)
        {
            return;
        }

        // 通过玩家移动组件识别玩家
        PlayerMovement player =
            other.GetComponentInParent
                <PlayerMovement>();

        if (player == null)
            return;

        Health playerHealth =
            player.GetComponent<Health>();

        // 死亡玩家无法触发地图事件
        if (playerHealth == null ||
            playerHealth.IsDead)
        {
            return;
        }

        TryActivate();
    }


    // 检查前置区域是否全部完成
    private bool ArePrerequisitesCompleted()
    {
        if (prerequisiteRegions == null)
            return true;

        foreach (StageRegionTrigger region
            in prerequisiteRegions)
        {
            if (region == null ||
                !region.IsCompleted)
            {
                return false;
            }
        }

        return true;
    }


    // 尝试触发当前区域
    public bool TryActivate()
    {
        if (currentState != RegionState.Waiting)
            return false;

        if (!ArePrerequisitesCompleted())
            return false;

        // 先记录状态，避免重复触发
        currentState = RegionState.Active;

        Debug.Log(
            $"Region Activated: {regionId}"
        );

        OnRegionActivated?.Invoke(this);

        onRegionActivated?.Invoke();

        // 普通探索目标可以立即完成
        if (completeOnEnter)
            CompleteRegion();

        return true;
    }


    // 完成当前区域
    // 未来由怪物波次或剧情系统调用
    public void CompleteRegion()
    {
        if (currentState != RegionState.Active)
            return;

        currentState =
            RegionState.Completed;

        Debug.Log(
            $"Region Completed: {regionId}"
        );

        OnRegionCompleted?.Invoke(this);

        onRegionCompleted?.Invoke();
    }


    // 开发阶段手动测试区域完成
    [ContextMenu("Debug/Complete Region")]
    private void DebugCompleteRegion()
    {
        if (!Application.isPlaying)
            return;

        CompleteRegion();
    }


    // 在Scene中显示区域范围
    private void OnDrawGizmosSelected()
    {
        BoxCollider2D box =
            GetComponent<BoxCollider2D>();

        if (box == null)
            return;

        Matrix4x4 oldMatrix =
            Gizmos.matrix;

        Gizmos.matrix =
            transform.localToWorldMatrix;

        Gizmos.color = requiredForVictory
            ? Color.yellow
            : Color.cyan;

        Gizmos.DrawWireCube(
            box.offset,
            new Vector3(
                box.size.x,
                box.size.y,
                0f
            )
        );

        Gizmos.matrix = oldMatrix;
    }
}