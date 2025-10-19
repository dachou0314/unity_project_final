using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

/// <summary>
/// 讓每個忍術 icon 自己控制發光（不需 GlowManager）
/// 掛在 JutsuItem_Prefab 上，並指定 JutsuImage_Glow
/// </summary>
[DisallowMultipleComponent]
public class JutsuIconGlowController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Glow 設定")]
    public GameObject glowObject;      // 指向 JutsuImage_Glow
    public float minAlpha = 0.2f;      // 呼吸燈最暗
    public float maxAlpha = 1f;        // 呼吸燈最亮
    public float period = 0.8f;        // 呼吸週期時間（秒）

    private CanvasGroup glowGroup;     // 控制透明度
    private Tween glowTween;           // 動畫控制
    private bool isDragging = false;   // 拖曳中標記

    void Awake()
    {
        // 自動尋找子物件
        if (glowObject == null)
            glowObject = transform.Find("JutsuImage_Glow")?.gameObject;

        // 準備 CanvasGroup
        if (glowObject != null)
        {
            glowGroup = glowObject.GetComponent<CanvasGroup>();
            if (glowGroup == null) glowGroup = glowObject.AddComponent<CanvasGroup>();

            glowGroup.alpha = 0f;
            glowObject.SetActive(false);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging || glowObject == null) return;
        StartBreathingGlow();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging || glowObject == null) return;
        StopGlow();
    }

    /// <summary>
    /// 拖曳中保持亮度（恆亮，不呼吸）
    /// </summary>
    public void SetDragging(bool state)
    {
        isDragging = state;
        if (state)
        {
            // 拖曳中 → 停止呼吸效果，直接恆亮
            glowTween?.Kill();
            if (glowObject != null)
            {
                glowObject.SetActive(true);
                glowGroup.DOFade(1f, 0.15f);
            }
        }
        else
        {
            // 拖曳結束 → 若滑鼠仍在上方恢復呼吸燈，否則漸滅
            if (glowObject == null) return;

            if (IsPointerOver())
                StartBreathingGlow();
            else
                StopGlow();
        }
    }

    /// <summary>
    /// 啟動呼吸燈效果
    /// </summary>
    private void StartBreathingGlow()
    {
        if (glowObject == null) return;

        glowObject.SetActive(true);
        glowTween?.Kill();
        glowGroup.alpha = minAlpha;

        glowTween = glowGroup.DOFade(maxAlpha, period)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    /// <summary>
    /// 停止發光
    /// </summary>
    private void StopGlow()
    {
        if (glowObject == null) return;

        glowTween?.Kill();
        glowGroup.DOFade(0f, 0.25f)
            .OnComplete(() => glowObject.SetActive(false));
    }

    /// <summary>
    /// 判定滑鼠是否仍在圖示上方（防止拖曳結束後誤關閉）
    /// </summary>
    private bool IsPointerOver()
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            transform as RectTransform,
            Input.mousePosition,
            Camera.main
        );
    }
}
