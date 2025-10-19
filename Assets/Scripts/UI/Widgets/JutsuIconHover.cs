using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 監聽滑鼠懸停事件以顯示忍術 Tooltip（通常用於忍術欄）
/// </summary>
public class JutsuIconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("對應的 Jutsu ID (要和 Resources 裡的檔名一致)")]
    public string jutsuId;

    [Tooltip("可選，若未指定則自動尋找場景中的第一個 Tooltip Controller")]
    public JutsuTooltipController tooltip;

    [Tooltip("預設顯示的忍術等級（若無特別指定，維持 Lv.1）")]
    public int displayLevel = 1;

    void Start()
    {
        if (tooltip == null)
            tooltip = FindObjectOfType<JutsuTooltipController>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltip != null && !string.IsNullOrEmpty(jutsuId))
        {
            // 傳入等級參數（Tooltip 必須使用 ShowById(jutsuId, level)）
            tooltip.ShowById(jutsuId, displayLevel);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltip != null)
            tooltip.Hide();
    }
}
