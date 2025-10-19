using UnityEngine;
using DG.Tweening;

public class FullBodyMaskAnimator : MonoBehaviour
{
    [Header("立繪遮罩區塊")]
    public RectTransform fullBodyMask;

    [Header("角色資訊 UI 區塊")]
    public GameObject characterDetailsUI;

    [Header("UI 淡入控制器")]
    public UIDetailsFader detailsFader; // ✅ 新增：控制淡入效果

    [Header("動畫設定")]
    public float revealDuration = 1.2f;   // 展開動畫時間
    public float targetWidth = 1920f;     // 展開後的寬度

    private float originalHeight;

    void Awake()
    {
        if (fullBodyMask != null)
        {
            originalHeight = fullBodyMask.sizeDelta.y;
            fullBodyMask.sizeDelta = new Vector2(0f, originalHeight); // 一開始為0寬
            fullBodyMask.gameObject.SetActive(false); // 一開始關閉
        }

        // ✅ 一開始將角色資訊 UI 隱藏
        if (characterDetailsUI != null)
        {
            characterDetailsUI.SetActive(false);
        }
    }

    /// <summary>
    /// 外部呼叫用：打開物件並開始展開動畫
    /// </summary>
    public void ShowAndReveal()
    {
        if (fullBodyMask != null)
        {
            fullBodyMask.gameObject.SetActive(true); // 開啟遮罩

            fullBodyMask.DOSizeDelta(new Vector2(targetWidth, originalHeight), revealDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() =>
                {
                    // ✅ 動畫結束後顯示角色 UI（以淡入方式）
                    if (detailsFader != null)
                    {
                        detailsFader.ShowDetails();
                    }
                    else if (characterDetailsUI != null)
                    {
                        characterDetailsUI.SetActive(true); // 備用：沒有 fade 控制器就直接顯示
                    }
                });
        }
    }
}
