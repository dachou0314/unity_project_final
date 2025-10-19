using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class EquippedSlotHandler : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("格子視覺組件")]
    public Image SlotIcon;
    public Image SlotIcon_Get;
    public Image SlotGlow;
    public TextMeshProUGUI SlotLabel;

    [Header("格子屬性")]
    [Tooltip("此格子的固定索引（從 0 開始）")]
    public int slotIndex;
    public string EquippedJutsuId;
    public JutsuIconSetSO EquippedJutsuData;
    public int EquippedLevel = 1;

    private JutsuIconSetSO[] _iconSets;
    private CanvasGroup iconCanvasGroup;

    public bool HasNoJutsu => string.IsNullOrEmpty(EquippedJutsuId);

    private void Awake()
    {
        if (SlotGlow != null)
            SlotGlow.gameObject.SetActive(false);

        _iconSets = Resources.LoadAll<JutsuIconSetSO>("JutsuIcons");

        if (SlotIcon_Get != null)
        {
            iconCanvasGroup = SlotIcon_Get.GetComponent<CanvasGroup>();
            if (iconCanvasGroup == null)
                iconCanvasGroup = SlotIcon_Get.gameObject.AddComponent<CanvasGroup>();

            iconCanvasGroup.alpha = 0f;
            SlotIcon_Get.sprite = null;
            SlotIcon_Get.color = Color.white;
            SlotIcon_Get.raycastTarget = true;
        }

        if (SlotIcon != null)
        {
            SlotIcon.gameObject.SetActive(true);
            SlotIcon.raycastTarget = true;
        }
    }

    // ================== 滑鼠事件 ==================
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SlotGlow != null)
            SlotGlow.gameObject.SetActive(true);

        // 🟢 顯示 Tooltip（顯示名稱 + 等級短描述）
        if (!string.IsNullOrEmpty(EquippedJutsuId))
        {
            JutsuTooltipController.Instance?.ShowById(EquippedJutsuId, EquippedLevel);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (SlotGlow != null)
            SlotGlow.gameObject.SetActive(false);

        // 🟢 滑鼠離開時僅清文字，不關閉底板
        JutsuTooltipController.Instance?.Hide();
    }

    // ================== 裝備邏輯 ==================
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DraggableJutsu dragged = eventData.pointerDrag.GetComponent<DraggableJutsu>();
        if (dragged == null) return;

        // 若來源本身是裝備格 → 不處理（由 DraggableJutsu 自己交換）
        if (dragged.GetComponentInParent<EquippedSlotHandler>() != null) return;

        // 檢查是否重複裝備
        if (EquippedSlotManager.Instance != null &&
            EquippedSlotManager.Instance.IsJutsuEquipped(dragged.jutsuId))
        {
            ShowDuplicateMessage();
            return;
        }

        EquipJutsu(dragged.jutsuId);
    }

    public void EquipJutsu(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId)) return;

        // 若已有裝備 → 先卸下舊的
        if (!string.IsNullOrEmpty(EquippedJutsuId))
            EquippedSlotManager.Instance?.UnequipJutsu(EquippedJutsuId);

        // 再檢查重複裝備
        if (EquippedSlotManager.Instance != null &&
            EquippedSlotManager.Instance.IsJutsuEquipped(jutsuId))
        {
            ShowDuplicateMessage();
            return;
        }

        EquippedJutsuId = jutsuId;
        EquippedSlotManager.Instance?.RegisterEquippedJutsu(jutsuId, this);
        EquippedJutsuData = GetDataById(jutsuId);

        // 更新圖示
        Sprite jutsuSprite = GetBaseIconById(jutsuId);
        if (SlotIcon_Get != null && jutsuSprite != null)
        {
            SlotIcon_Get.sprite = jutsuSprite;
            iconCanvasGroup.alpha = 1f;
            SlotIcon_Get.raycastTarget = true;

            DraggableJutsu draggable = SlotIcon_Get.GetComponent<DraggableJutsu>();
            if (draggable != null)
            {
                draggable.SetJutsu(jutsuId, EquippedLevel);
                Debug.Log($"🟢 DraggableJutsu 已同步 jutsuId = {jutsuId}");
            }
        }

        if (SlotIcon != null)
        {
            SlotIcon.gameObject.SetActive(false);
            SlotIcon.raycastTarget = false;
        }

        Debug.Log($"✅ 已裝備忍術：{jutsuId}");
        SyncToDatabase();
    }

    public void UnequipJutsu(bool syncNow = true)
    {
        if (string.IsNullOrEmpty(EquippedJutsuId))
        {
            Debug.Log("⚠️ 該格未裝備忍術，略過卸除。");
            return;
        }

        EquippedSlotManager.Instance?.UnequipJutsu(EquippedJutsuId);
        EquippedJutsuId = string.Empty;
        EquippedJutsuData = null;
        EquippedLevel = 1;

        if (iconCanvasGroup != null)
            iconCanvasGroup.alpha = 0f;

        if (SlotIcon_Get != null)
        {
            SlotIcon_Get.sprite = null;
            SlotIcon_Get.raycastTarget = true;

            DraggableJutsu draggable = SlotIcon_Get.GetComponent<DraggableJutsu>();
            if (draggable != null)
                draggable.SetJutsu(string.Empty, 0);
        }

        if (SlotIcon != null)
        {
            SlotIcon.gameObject.SetActive(true);
            SlotIcon.raycastTarget = true;
        }

        Debug.Log("❎ 已卸下忍術");

        if (syncNow)
            SyncToDatabase();
    }

    // ================== 更新忍術等級 ==================
    public void UpdateEquippedJutsuLevel(int newLevel)
    {
        EquippedLevel = Mathf.Clamp(newLevel, 1, 5);
        Debug.Log($"🟢 已更新格子 {name} 的忍術等級為 Lv.{EquippedLevel}");

        DraggableJutsu draggable = SlotIcon_Get?.GetComponent<DraggableJutsu>();
        if (draggable != null && !string.IsNullOrEmpty(draggable.jutsuId))
        {
            draggable.jutsuLevel = EquippedLevel;
            Debug.Log($"🟣 同步更新 DraggableJutsu {draggable.jutsuId} 的等級至 Lv.{EquippedLevel}");
        }

        SyncToDatabase();
    }

    // ================== 同步資料至角色資料庫 ==================
    public void SyncToDatabase()
    {
        if (EquippedSlotManager.Instance != null)
            EquippedSlotManager.Instance.UpdateSlotData(slotIndex, EquippedJutsuId, EquippedLevel);

        if (CharacterDatabase.Instance != null)
        {
            var charData = CharacterDatabase.Instance.GetCurrentCharacter();
            if (charData != null)
            {
                charData.UpdateEquippedJutsu(slotIndex, EquippedJutsuId, EquippedLevel);
                Debug.Log($"🧠 已更新角色 [{charData.characterId}] Slot {slotIndex} ➜ {EquippedJutsuId} Lv.{EquippedLevel}");
            }
        }
    }

    // ================== 工具方法 ==================
    private Sprite GetBaseIconById(string jutsuId)
    {
        if (_iconSets == null) return null;
        foreach (var set in _iconSets)
            if (set != null && set.JutsuId == jutsuId)
                return set.BaseIcon;
        return null;
    }

    private JutsuIconSetSO GetDataById(string jutsuId)
    {
        if (_iconSets == null) return null;
        foreach (var set in _iconSets)
            if (set != null && set.JutsuId == jutsuId)
                return set;
        return null;
    }

    private void ShowDuplicateMessage()
    {
        if (UIMessagePopup.Instance != null)
            UIMessagePopup.Instance.Show("無法裝備重複忍術", 2f);
        else
            Debug.LogWarning("⚠️ 找不到 UIMessagePopup 實例！");
    }
}
