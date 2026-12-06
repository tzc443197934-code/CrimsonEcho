
using UnityEngine;
using System.Collections;

public class TrainingDummy : MonoBehaviour
{
    // 受击颜色与闪烁持续时间
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        // 获取图像组件并保存原始颜色
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    public void TakeDamage(float damage)
    {
        // 在控制台输出本次受到的伤害
        Debug.Log(gameObject.name + " took " + damage + " damage.");

        // 防止多次受击闪烁互相干扰
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(HitFlash());
    }

    private IEnumerator HitFlash()
    {
        // 短暂改变颜色，表示成功受击
        spriteRenderer.color = hitColor;

        yield return new WaitForSeconds(flashDuration);

        // 恢复原始颜色
        spriteRenderer.color = originalColor;
        flashCoroutine = null;
    }
}
