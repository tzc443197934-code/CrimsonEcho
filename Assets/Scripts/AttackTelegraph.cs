
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class AttackTelegraph : MonoBehaviour
{
    // 用于绘制扇形攻击预警的网格
    private Mesh mesh;

    private void InitializeMesh()
    {
        // 防止重复创建网格
        if (mesh != null)
            return;

        mesh = new Mesh();
        mesh.name = "Attack Telegraph";

        // 绑定网格并设置显示层级
        GetComponent<MeshFilter>().mesh = mesh;
        // 攻击预警绘制在怪物及武器下方
        GetComponent<MeshRenderer>().sortingOrder = -1;
    }

    public void Show(
        Vector2 worldDirection,
        float radius,
        float angle
    )
    {
        // 确保网格已经初始化
        InitializeMesh();

        // 圆弧分段数量，数值越大越平滑
        const int segments = 40;

        // 创建扇形所需的顶点与三角形数组
        Vector3[] vertices = new Vector3[segments + 2];
        int[] triangles = new int[segments * 3];

        // 扇形中心点
        vertices[0] = Vector3.zero;

        // 计算攻击方向的中心角度
        float centerAngle = Mathf.Atan2(
            worldDirection.y,
            worldDirection.x
        ) * Mathf.Rad2Deg;

        // 计算扇形的起始角度
        float startAngle = centerAngle - angle / 2f;

        // 生成与实际攻击范围一致的圆弧顶点
        for (int i = 0; i <= segments; i++)
        {
            float radians =
                (startAngle + angle * i / segments)
                * Mathf.Deg2Rad;

            Vector3 worldPoint = transform.position +
                new Vector3(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians),
                    0f
                ) * radius;

            // 将世界坐标转换为局部坐标
            vertices[i + 1] =
                transform.InverseTransformPoint(worldPoint);
        }

        // 将中心点与相邻圆弧顶点连接成三角形
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 2;
            triangles[i * 3 + 2] = i + 1;
        }

        // 更新扇形预警网格
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;

        // 重新计算网格边界和法线
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();

        // 显示攻击预警区域
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        // 隐藏攻击预警区域
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        // 清除运行时创建的网格，避免资源泄漏
        if (mesh != null)
            Destroy(mesh);
    }
}
