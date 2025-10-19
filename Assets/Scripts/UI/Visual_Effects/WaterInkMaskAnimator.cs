using UnityEngine;
using DG.Tweening;

public class WaterInkMaskAnimator : MonoBehaviour
{
    [Header("水墨遮罩（掛有 Mask 的物件）")]
    public RectTransform inkMaskWater;

    [Header("遮罩內的圖片（角色水墨圖）")]
    public GameObject waterRevealImage;

    [Header("角色立繪遮罩動畫控制器")]
    public FullBodyMaskAnimator fullBodyAnimator;

    [Header("動畫設定")]
    public float shrinkDuration = 1.0f; // 遮罩收縮時間
    public float finalWidth = 30f;      // 收縮後的寬度（接近看不到）

    private float originalHeight;
    private float originalWidth;
    private bool isAnimating = false;

    void Awake()
    {
        if (inkMaskWater != null)
        {
            inkMaskWater.gameObject.SetActive(true); // ✅ 強制啟用遮罩物件
            originalHeight = inkMaskWater.sizeDelta.y;
            originalWidth = inkMaskWater.sizeDelta.x;
            inkMaskWater.sizeDelta = new Vector2(originalWidth, originalHeight);
        }

        if (waterRevealImage != null)
        {
            waterRevealImage.SetActive(true);       // ✅ 確保圖片物件被啟用
            waterRevealImage.SetActive(false);      // 再手動關閉，確保動畫控制
        }
    }

    /// <summary>
    /// 外部觸發用：顯示圖片並播放遮罩收縮動畫
    /// </summary>
    public void ShowAndPlayMask()
    {
        if (!isAnimating && inkMaskWater != null && waterRevealImage != null)
        {
            waterRevealImage.SetActive(true);
            isAnimating = true;

            inkMaskWater.DOSizeDelta(new Vector2(finalWidth, originalHeight), shrinkDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(() =>
                {
                    isAnimating = false;

                    // 👉 結束後觸發角色立繪遮罩展開
                    if (fullBodyAnimator != null)
                        fullBodyAnimator.ShowAndReveal();
                });
        }
    }

    /// <summary>
    /// 重置遮罩與圖片（如需重播動畫）
    /// </summary>
    public void ResetMask()
    {
        if (inkMaskWater != null)
        {
            inkMaskWater.sizeDelta = new Vector2(originalWidth, originalHeight);
        }

        if (waterRevealImage != null)
        {
            waterRevealImage.SetActive(false);
        }

        isAnimating = false;
    }
}
