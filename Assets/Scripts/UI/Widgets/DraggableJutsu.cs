using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
public class DraggableJutsu : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Data")]
    public string jutsuId;
    public int jutsuLevel = 1;

    [Header("Settings")]
    public bool draggable = true;
    public Image glowImage;

    [Header("Icon Reference")]
    public Image iconImage;
    public Sprite iconSprite;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private Transform originalParent;
    private Vector2 originalAnchoredPos;
    private CanvasGroup canvasGroup;

    private bool isDragging = false;
    private EquippedSlotHandler originSlot = null;
    private bool isFromEquippedSlot = false;

    private GameObject draggedTempIcon;
    private JutsuIconGlowHandler glowHandler;
    private JutsuIconSetSO[] _iconSets;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        parentCanvas = GetComponentInParent<Canvas>();
        glowHandler = GetComponent<JutsuIconGlowHandler>();
        _iconSets = Resources.LoadAll<JutsuIconSetSO>("JutsuIcons");

        if (iconImage == null)
        {
            Transform img = transform.Find("JutsuImage");
            if (img != null)
                iconImage = img.GetComponent<Image>();
        }

        if (iconImage != null)
            iconSprite = iconImage.sprite;
    }

    // ================================
    // 開始拖曳
    // ================================
    public void OnBeginDrag(PointerEventData eventData)
    {
        Debug.Log($"🟡 OnBeginDrag 觸發於：{gameObject.name}");

        if (!draggable || parentCanvas == null)
        {
            Debug.Log("❌ draggable = false 或 parentCanvas 為空，無法開始拖曳");
            return;
        }

        originSlot = GetComponentInParent<EquippedSlotHandler>();
        isFromEquippedSlot = originSlot != null;

        if (isFromEquippedSlot && string.IsNullOrEmpty(originSlot.EquippedJutsuId))
        {
            Debug.Log("🟠 該格未裝備忍術，無法拖曳。");
            return;
        }

        if (string.IsNullOrEmpty(jutsuId))
        {
            Debug.Log("⚠️ jutsuId 為空，拖曳中止。");
            return;
        }

        isDragging = true;
        Debug.Log($"✅ 開始拖曳：{jutsuId}");

        originalParent = transform.parent;
        originalAnchoredPos = rectTransform.anchoredPosition;

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 1f;

        // 生成臨時拖曳圖示
        Sprite baseIcon = GetBaseIconById(jutsuId);
        if (baseIcon != null)
        {
            draggedTempIcon = new GameObject("DraggedIcon_Temp");
            Image img = draggedTempIcon.AddComponent<Image>();
            img.sprite = baseIcon;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0.8f);

            RectTransform tempRect = draggedTempIcon.GetComponent<RectTransform>();
            tempRect.sizeDelta = rectTransform.sizeDelta;
            draggedTempIcon.transform.SetParent(parentCanvas.transform, false);
            tempRect.position = Input.mousePosition;
        }

        glowHandler?.SetDragging(true);
        JutsuTooltipController.Instance?.Hide(); // 拖曳開始時清除 Tooltip
    }

    // ================================
    // 拖曳中
    // ================================
    public void OnDrag(PointerEventData eventData)
    {
        if (!draggable || parentCanvas == null || !isDragging)
            return;

        Vector2 moveDelta = eventData.delta / parentCanvas.scaleFactor;
        if (draggedTempIcon != null)
        {
            RectTransform tempRect = draggedTempIcon.GetComponent<RectTransform>();
            tempRect.anchoredPosition += moveDelta;
        }
    }

    // ================================
    // 拖曳結束（核心重構）
    // ================================
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!draggable || !isDragging)
            return;

        isDragging = false;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        EquippedSlotHandler targetSlot = GetSlotUnderPointer(eventData);

        if (isFromEquippedSlot)
        {
            if (targetSlot == null)
            {
                originSlot.UnequipJutsu();
                Debug.Log($"🟡 忍術 {jutsuId} 被卸下");
            }
            else if (targetSlot == originSlot)
            {
                Debug.Log("🟠 放回原格，不變更。");
            }
            else
            {
                if (!string.IsNullOrEmpty(targetSlot.EquippedJutsuId))
                {
                    string tempId = targetSlot.EquippedJutsuId;
                    int tempLv = targetSlot.EquippedLevel;

                    Debug.Log($"🟣 忍術交換：{originSlot.EquippedJutsuId} ↔ {tempId}");
                    targetSlot.EquipJutsu(originSlot.EquippedJutsuId);
                    originSlot.EquipJutsu(tempId);

                    targetSlot.SyncToDatabase();
                    originSlot.SyncToDatabase();
                }
                else
                {
                    targetSlot.EquipJutsu(originSlot.EquippedJutsuId);
                    originSlot.UnequipJutsu(false);
                    targetSlot.SyncToDatabase();
                    Debug.Log($"🟢 忍術 {jutsuId} 移動到空格");
                }
            }
        }
        else
        {
            if (targetSlot != null)
            {
                if (EquippedSlotManager.Instance != null &&
                    EquippedSlotManager.Instance.IsJutsuEquipped(jutsuId))
                {
                    Debug.Log("⚠️ 無法裝備重複忍術");
                }
                else
                {
                    targetSlot.EquipJutsu(jutsuId);
                    targetSlot.SyncToDatabase();
                    Debug.Log($"🟢 從忍術欄裝備：{jutsuId}");
                }
            }

            transform.SetParent(originalParent, false);
            rectTransform.anchoredPosition = originalAnchoredPos;
        }

        if (draggedTempIcon != null)
            Destroy(draggedTempIcon);

        glowHandler?.SetDragging(false);
        isFromEquippedSlot = false;
        originSlot = null;
    }

    // ================================
    // 滑鼠移入 / 移出
    // ================================
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(jutsuId))
            JutsuTooltipController.Instance?.ShowNameOnly(jutsuId);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        JutsuTooltipController.Instance?.Hide();
    }

    // ================================
    // 工具方法
    // ================================
    private EquippedSlotHandler GetSlotUnderPointer(PointerEventData eventData)
    {
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        foreach (var r in results)
        {
            // ✅ 改成安全檢查，不會報 Tag not defined 錯誤
            try
            {
                if (r.gameObject != null && r.gameObject.CompareTag("LevelButton"))
                    continue;
            }
            catch
            {
                // 若 Tag 不存在就直接忽略
            }

            EquippedSlotHandler slot = r.gameObject.GetComponentInParent<EquippedSlotHandler>();
            if (slot != null)
                return slot;
        }
        return null;
    }

    private Sprite GetBaseIconById(string id)
    {
        if (_iconSets == null || _iconSets.Length == 0) return null;
        foreach (var set in _iconSets)
            if (set != null && set.JutsuId == id)
                return set.BaseIcon;
        return null;
    }

    public void SetJutsu(string id, int level)
    {
        jutsuId = id;
        jutsuLevel = level;
    }
}
