using UnityEngine;
using DG.Tweening;

public class ScrollAnimator : MonoBehaviour
{
    [Header("卷軸元件")]
    public RectTransform scrollMid;
    public RectTransform scrollRight;

    [Header("水墨遮罩元件")]
    public RectTransform inkMask; // ⬅️ InteractMask 的 RectTransform

    [Header("動畫設定")]
    public float scrollDuration = 1.2f;       // 卷軸展開時間
    public float scrollDistance = 1340f;      // 右側卷軸滑出距離
    public float inkRevealDuration = 1.7f;    // 水墨動畫時間
    public Vector2 inkTargetSize = new Vector2(1210f, 900f); // 遮罩展開目標尺寸

    // 初始狀態設置
    void Awake()
    {
        // 🔁 收起中段卷軸
        scrollMid.localScale = new Vector3(0.2f, 1f, 1f);

        // 🔁 將右側卷軸移回起點
        scrollRight.anchoredPosition = new Vector2(-573f, -13f);

        // 🔁 初始遮罩為 0（完全遮住角色圖）
        if (inkMask != null)
        {
            // ✅ 確保遮罩 GameObject 啟用
            inkMask.gameObject.SetActive(true);

            inkMask.sizeDelta = new Vector2(100f, 100f);
        }
    }

    // 播放動畫流程
    public void PlayScrollAnimation()
    {
        Sequence sequence = DOTween.Sequence();

        // ✅ 卷軸展開動畫（中段展開 + 右邊滑出）
        sequence.Append(scrollMid.DOScaleX(1f, scrollDuration).SetEase(Ease.OutSine));
        sequence.Join(scrollRight.DOAnchorPosX(scrollRight.anchoredPosition.x + scrollDistance, scrollDuration).SetEase(Ease.OutSine));

        // ✅ 當卷軸展開完畢後，播放水墨遮罩動畫
        if (inkMask != null)
        {
            // ✅ 再次保險啟用 GameObject
            if (!inkMask.gameObject.activeSelf)
            {
                inkMask.gameObject.SetActive(true);
            }

            inkMask.sizeDelta = Vector2.zero;

            sequence.AppendInterval(0.1f); // 可選延遲
            sequence.Append(inkMask.DOSizeDelta(inkTargetSize, inkRevealDuration).SetEase(Ease.OutSine));
        }
    }
}
