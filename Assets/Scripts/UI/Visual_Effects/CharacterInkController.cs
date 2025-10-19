using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CharacterInkController : MonoBehaviour, IPointerClickHandler
{
    [Header(" 水墨角色圖片 InteractImage")]
    public GameObject interactImage;

    [Header(" 紅色選取效果 InteractHighlight")]
    public GameObject interactHighlight;

    [Header(" 水墨消退動畫控制器")]
    public WaterInkMaskAnimator waterInkAnimator;

    [Header(" 角色名稱區塊 CanvasGroup（不消失）")]
    public CanvasGroup[] nameGroups;

    public void OnPointerClick(PointerEventData eventData)
    {
        // 關閉水墨圖片與紅框
        if (interactImage != null) interactImage.SetActive(false);
        if (interactHighlight != null) interactHighlight.SetActive(false);

        // 保留名稱區塊（此段可略）

        // 啟動水墨遮罩動畫
        if (waterInkAnimator != null)
            waterInkAnimator.ShowAndPlayMask(); // ← 這裡是正確的方法
    }
}
