using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// 控制忍術圖示的發光效果（呼吸燈 + 拖曳亮度）
/// </summary>
public class JutsuIconGlowHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Glow 設定")]
    public Image glowObject;          // Glow 對應的 Image
    [Range(0f, 1f)] public float minAlpha = 0.2f;
    [Range(0f, 1f)] public float maxAlpha = 1f;
    [Range(0.1f, 5f)] public float period = 0.6f;

    private bool isHovering = false;
    private bool isDragging = false;
    private float currentAlpha;
    private Color glowColor;

    void Awake()
    {
        if (glowObject == null)
        {
            Transform glowChild = transform.Find("JutsuImage_Glow");
            if (glowChild != null)
                glowObject = glowChild.GetComponent<Image>();
        }

        if (glowObject != null)
        {
            glowObject.enabled = true;
            glowColor = glowObject.color;
            glowColor.a = 0f;
            glowObject.color = glowColor;
        }
    }

    void Update()
    {
        if (glowObject == null) return;

        if (isDragging)
        {
            // 拖曳中：保持全亮
            SetAlphaInstant(maxAlpha);
        }
        else if (isHovering)
        {
            // 滑鼠懸停：呼吸燈效果
            float t = (Mathf.Sin(Time.time * (2f * Mathf.PI / period)) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);
            SetAlphaInstant(alpha);
        }
        else
        {
            // 不再有漸暗或淡出效果，直接保持當前狀態
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        // 離開時直接關閉發光
        SetAlphaInstant(0f);
    }

    public void SetDragging(bool dragging)
    {
        isDragging = dragging;
        if (dragging)
            SetAlphaInstant(maxAlpha);
        else if (!isHovering)
            SetAlphaInstant(0f);
    }

    private void SetAlphaInstant(float alpha)
    {
        currentAlpha = Mathf.Clamp01(alpha);
        glowColor.a = currentAlpha;
        glowObject.color = glowColor;
    }
}
