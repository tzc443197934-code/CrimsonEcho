using System;
using System.Collections.Generic;
using UnityEngine;

// 为敌人提供地图网格及A*寻路
[DisallowMultipleComponent]
public class EnemyNavigationGrid : MonoBehaviour
{
    public static EnemyNavigationGrid Instance
    {
        get;
        private set;
    }

    [Header("Grid Settings")]

    // 地图世界坐标范围
    [SerializeField]
    private Vector2 mapMin = new Vector2(-15f, -10f);

    [SerializeField]
    private Vector2 mapMax = new Vector2(15f, 10f);

    // 每个寻路节点的尺寸
    [SerializeField]
    private float cellSize = 0.5f;

    // 墙壁、建筑及其他不可通行物体
    [SerializeField]
    private LayerMask obstacleLayer;

    [Header("Debug Settings")]

    [SerializeField]
    private bool showGrid = false;

    private int width;
    private int height;

    private static readonly Vector2Int[] directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),

        new Vector2Int(1, 1),
        new Vector2Int(-1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, -1)
    };


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;

        cellSize = Mathf.Max(0.1f, cellSize);

        width = Mathf.Max(1, Mathf.CeilToInt(
            (mapMax.x - mapMin.x) / cellSize
        ));

        height = Mathf.Max(1, Mathf.CeilToInt(
            (mapMax.y - mapMin.y) / cellSize
        ));
    }


    // 世界坐标转换为网格坐标
    private Vector2Int WorldToCell(Vector2 position)
    {
        return new Vector2Int(
            Mathf.FloorToInt(
                (position.x - mapMin.x) / cellSize
            ),
            Mathf.FloorToInt(
                (position.y - mapMin.y) / cellSize
            )
        );
    }


    // 网格坐标转换为世界坐标
    private Vector2 CellToWorld(Vector2Int cell)
    {
        return mapMin + new Vector2(
            (cell.x + 0.5f) * cellSize,
            (cell.y + 0.5f) * cellSize
        );
    }


    private bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 &&
               cell.x < width &&
               cell.y >= 0 &&
               cell.y < height;
    }


    // 判断怪物身体能否处于指定位置
    public bool IsPositionWalkable(
        Vector2 position,
        float agentRadius)
    {
        agentRadius = Mathf.Max(0.01f, agentRadius);

        if (position.x - agentRadius < mapMin.x ||
            position.x + agentRadius > mapMax.x ||
            position.y - agentRadius < mapMin.y ||
            position.y + agentRadius > mapMax.y)
        {
            return false;
        }

        return Physics2D.OverlapCircle(
            position,
            agentRadius,
            obstacleLayer
        ) == null;
    }


    private bool IsCellWalkable(
        Vector2Int cell,
        float agentRadius)
    {
        return IsInside(cell) &&
               IsPositionWalkable(
                   CellToWorld(cell),
                   agentRadius
               );
    }


    // 判断两个位置之间是否存在攻击障碍
    public bool HasLineOfSight(
        Vector2 from,
        Vector2 target)
    {
        return Physics2D.Linecast(
            from,
            target,
            obstacleLayer
        ).collider == null;
    }


    // 判断怪物能否沿直线安全移动
    public bool HasClearMovement(
        Vector2 from,
        Vector2 target,
        float agentRadius)
    {
        if (!IsPositionWalkable(target, agentRadius))
            return false;

        Vector2 difference = target - from;

        if (difference.sqrMagnitude < 0.0001f)
            return true;

        RaycastHit2D hit = Physics2D.CircleCast(
            from,
            Mathf.Max(0.01f, agentRadius),
            difference.normalized,
            difference.magnitude,
            obstacleLayer
        );

        return hit.collider == null;
    }


    // A*启发式估价
    private float Heuristic(
        Vector2Int a,
        Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);

        int diagonal = Mathf.Min(dx, dy);
        int straight = Mathf.Max(dx, dy) - diagonal;

        return diagonal * 1.414214f + straight;
    }


    // 寻找可通行的移动路线
    public bool TryFindPath(
    Vector2 startPosition,
    Vector2 targetPosition,
    float agentRadius,
    out List<Vector2> path,
    Func<Vector2, float> dynamicCost = null)
    {
        path = new List<Vector2>();

        Vector2Int start = WorldToCell(startPosition);
        Vector2Int goal = WorldToCell(targetPosition);

        if (!IsInside(start) ||
            !IsCellWalkable(goal, agentRadius) ||
            !IsPositionWalkable(
                targetPosition, agentRadius))
        {
            return false;
        }

        // 只有直线路径没有明显拥堵时，
        // 才跳过完整的 A* 搜索
        if (HasClearMovement(
            startPosition,
            targetPosition,
            agentRadius) &&
            CalculateSegmentCrowdCost(
                startPosition,
                targetPosition,
                dynamicCost
            ) < 0.01f)
        {
            path.Add(targetPosition);
            return true;
        }

        List<Vector2Int> open =
            new List<Vector2Int>();

        HashSet<Vector2Int> closed =
            new HashSet<Vector2Int>();

        Dictionary<Vector2Int, Vector2Int> parents =
            new Dictionary<Vector2Int, Vector2Int>();

        Dictionary<Vector2Int, float> costs =
            new Dictionary<Vector2Int, float>();

        open.Add(start);
        costs[start] = 0f;

        while (open.Count > 0)
        {
            Vector2Int current = open[0];

            float bestScore = costs[current] +
                Heuristic(current, goal);

            // 找到当前综合成本最低的节点
            foreach (Vector2Int node in open)
            {
                float score = costs[node] +
                    Heuristic(node, goal);

                if (score < bestScore)
                {
                    current = node;
                    bestScore = score;
                }
            }

            if (current == goal)
            {
                List<Vector2> rawPath = RebuildPath(
                    start,
                    goal,
                    parents,
                    targetPosition
                );

                path = SmoothPath(
                    startPosition,
                    rawPath,
                    agentRadius,
                    dynamicCost
                );

                return path.Count > 0;
            }

            open.Remove(current);
            closed.Add(current);

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;

                if (closed.Contains(next) ||
                    !IsCellWalkable(next, agentRadius))
                {
                    continue;
                }

                Vector2 currentPosition =
                    current == start
                    ? startPosition
                    : CellToWorld(current);

                // 防止怪物贴着障碍物边缘穿行
                if (!HasClearMovement(
                    currentPosition,
                    CellToWorld(next),
                    agentRadius))
                {
                    continue;
                }

                bool diagonal =
                    direction.x != 0 &&
                    direction.y != 0;

                // 禁止从两个障碍物的角落穿过去
                if (diagonal)
                {
                    Vector2Int sideA = current +
                        new Vector2Int(direction.x, 0);

                    Vector2Int sideB = current +
                        new Vector2Int(0, direction.y);

                    if (!IsCellWalkable(sideA, agentRadius) ||
                        !IsCellWalkable(sideB, agentRadius))
                    {
                        continue;
                    }
                }

                float moveCost =
    diagonal ? 1.414214f : 1f;

                // 计算下一个节点的动态拥堵代价
                float crowdCost = 0f;

                if (dynamicCost != null)
                {
                    Vector2 nextPosition = CellToWorld(next);

                    Vector2 middlePosition =
                        (currentPosition + nextPosition) * 0.5f;

                    crowdCost = Mathf.Max(
                        dynamicCost(nextPosition),
                        dynamicCost(middlePosition)
                    );
                }

                // 基础移动代价与动态拥堵代价结合
                float newCost =
                    costs[current] +
                    moveCost * (1f + crowdCost);

                if (costs.TryGetValue(next, out float oldCost) &&
                    newCost >= oldCost)
                {
                    continue;
                }

                costs[next] = newCost;
                parents[next] = current;

                if (!open.Contains(next))
                    open.Add(next);
            }
        }

        // 无法找到安全路线
        return false;
    }


    // 根据父节点重建完整路径
    private List<Vector2> RebuildPath(
        Vector2Int start,
        Vector2Int goal,
        Dictionary<Vector2Int, Vector2Int> parents,
        Vector2 targetPosition)
    {
        List<Vector2> result =
            new List<Vector2>();

        Vector2Int current = goal;

        while (current != start)
        {
            result.Add(CellToWorld(current));
            current = parents[current];
        }

        result.Reverse();

        result.Add(targetPosition);

        return result;
    }


    // 删除不必要的中间节点，使移动更加自然
    // 计算一段路线的动态拥堵代价
    private float CalculateSegmentCrowdCost(
        Vector2 from,
        Vector2 target,
        Func<Vector2, float> dynamicCost)
    {
        if (dynamicCost == null)
            return 0f;

        float distance =
            Vector2.Distance(from, target);

        int samples = Mathf.Max(
            1,
            Mathf.CeilToInt(
                distance / (cellSize * 0.5f)
            )
        );

        float cost = 0f;

        for (int i = 1; i <= samples; i++)
        {
            Vector2 position = Vector2.Lerp(
                from,
                target,
                (float)i / samples
            );

            cost += Mathf.Max(
                0f,
                dynamicCost(position)
            );
        }

        return cost / samples * distance;
    }


    // 删除不必要的路径节点
    // 同时保留合理的动态绕行路线
    private List<Vector2> SmoothPath(
        Vector2 startPosition,
        List<Vector2> rawPath,
        float agentRadius,
        Func<Vector2, float> dynamicCost = null)
    {
        List<Vector2> result =
            new List<Vector2>();

        Vector2 anchor = startPosition;

        int index = 0;

        while (index < rawPath.Count)
        {
            int furthest = -1;

            for (int i = rawPath.Count - 1;
                 i >= index;
                 i--)
            {
                if (!HasClearMovement(
                    anchor,
                    rawPath[i],
                    agentRadius))
                {
                    continue;
                }

                // 计算简化后的路线代价
                float directCost =
                    Vector2.Distance(
                        anchor,
                        rawPath[i]
                    ) +
                    CalculateSegmentCrowdCost(
                        anchor,
                        rawPath[i],
                        dynamicCost
                    );

                // 计算原路线代价
                float originalCost = 0f;

                Vector2 previous = anchor;

                for (int j = index; j <= i; j++)
                {
                    originalCost +=
                        Vector2.Distance(
                            previous,
                            rawPath[j]
                        ) +
                        CalculateSegmentCrowdCost(
                            previous,
                            rawPath[j],
                            dynamicCost
                        );

                    previous = rawPath[j];
                }

                // 避免平滑路径重新穿过拥堵区域
                if (directCost >
                    originalCost + 0.05f)
                {
                    continue;
                }

                furthest = i;
                break;
            }

            if (furthest < index)
            {
                result.Clear();
                return result;
            }

            anchor = rawPath[furthest];

            result.Add(anchor);

            index = furthest + 1;
        }

        return result;
    }


    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    // 在Scene视图中显示寻路网格
    private void OnDrawGizmosSelected()
    {
        if (!showGrid || cellSize <= 0f)
            return;

        for (float x = mapMin.x + cellSize / 2f;
             x < mapMax.x;
             x += cellSize)
        {
            for (float y = mapMin.y + cellSize / 2f;
                 y < mapMax.y;
                 y += cellSize)
            {
                Vector2 position = new Vector2(x, y);

                bool walkable = IsPositionWalkable(
                    position, 0.3f
                );

                Gizmos.color = walkable
                    ? new Color(0.2f, 0.8f, 0.3f, 0.25f)
                    : new Color(1f, 0.2f, 0.2f, 0.65f);

                Gizmos.DrawWireCube(
                    position,
                    new Vector3(
                        cellSize,
                        cellSize,
                        0f
                    )
                );
            }
        }
    }
}