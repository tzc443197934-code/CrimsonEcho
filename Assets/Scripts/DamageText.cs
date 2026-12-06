
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshPro))]
public class DamageText : MonoBehaviour
{
    [Header("Animation Settings")]

    // 数字向上移动的速度
    [SerializeField] private float floatSpeed = 1.2f;

    // 数字存在的时间
    [SerializeField] private float lifetime = 0.7f;

    private TextMeshPro textMesh;
    private float timer;

    private void Awake()
    {
        // 获取文字组件
        textMesh = GetComponent<TextMeshPro>();

        // 确保数字显示在其他对象前方
        GetComponent<MeshRenderer>().sortingOrder = 20;
    }

    public void Setup(float damage, Color color)
    {
        // 设置伤害数值与显示颜色
        textMesh.text = damage.ToString("0.#");
        textMesh.color = color;

        timer = 0f;
    }

    private void Update()
    {
        // 让伤害数字逐渐向上飘动
        transform.position +=
            Vector3.up * floatSpeed * Time.deltaTime;

        timer += Time.deltaTime;

        // 根据存在时间逐渐降低透明度
        Color color = textMesh.color;

        color.a = 1f -
            Mathf.Clamp01(timer / lifetime);

        textMesh.color = color;

        // 动画结束后销毁数字对象
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
