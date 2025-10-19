using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class EquippedSlotManager : MonoBehaviour
{
    public static EquippedSlotManager Instance;

    // 🔹 所有裝備格與忍術對應關係
    private Dictionary<string, EquippedSlotHandler> equippedJutsuDict = new Dictionary<string, EquippedSlotHandler>();
    private List<EquippedSlotHandler> allSlots = new List<EquippedSlotHandler>();

    private void Awake()
    {
        // 單例模式
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 自動收集所有裝備格
        allSlots.Clear();
        var foundSlots = FindObjectsOfType<EquippedSlotHandler>(true);
        foreach (var slot in foundSlots)
        {
            if (!allSlots.Contains(slot))
                allSlots.Add(slot);
        }

        // 🔹 依 slotIndex 排序，確保順序一致
        allSlots.Sort((a, b) => a.slotIndex.CompareTo(b.slotIndex));

        Debug.Log($"📦 已登錄裝備格數量：{allSlots.Count}");
    }

    private void Start()
    {
        // 🟢 啟動時嘗試同步角色資料到各 Slot
        SyncSlotsFromCharacter();
    }

    // =======================================================
    // 📍 查找特定忍術所在格子
    // =======================================================
    public EquippedSlotHandler GetSlotForJutsu(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId)) return null;
        equippedJutsuDict.TryGetValue(jutsuId, out var slot);
        return slot;
    }

    // =======================================================
    // 📍 註冊已裝備的忍術（自動防重複）
    // =======================================================
    public void RegisterEquippedJutsu(string jutsuId, EquippedSlotHandler slot)
    {
        if (string.IsNullOrEmpty(jutsuId) || slot == null)
            return;

        // 若該忍術已綁定其他格，先移除舊引用
        foreach (var kvp in equippedJutsuDict.ToList())
        {
            if (kvp.Key == jutsuId && kvp.Value != slot)
            {
                equippedJutsuDict.Remove(kvp.Key);
                Debug.Log($"🧹 清除舊綁定：{jutsuId}");
            }
        }

        equippedJutsuDict[jutsuId] = slot;
        Debug.Log($"📘 登錄裝備忍術：{jutsuId}（於格：{slot.name}）");
    }

    // =======================================================
    // 📍 卸下忍術（從字典中移除）
    // =======================================================
    public void UnequipJutsu(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId)) return;

        if (equippedJutsuDict.ContainsKey(jutsuId))
        {
            equippedJutsuDict.Remove(jutsuId);
            Debug.Log($"❎ 已卸下忍術：{jutsuId}");
        }
    }

    // =======================================================
    // 📍 檢查是否已裝備該忍術
    // =======================================================
    public bool IsJutsuEquipped(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId))
            return false;

        return equippedJutsuDict.ContainsKey(jutsuId);
    }

    // =======================================================
    // 📍 重置所有格
    // =======================================================
    public void ResetAllSlots()
    {
        foreach (var slot in allSlots)
        {
            if (slot != null)
                slot.UnequipJutsu(false);
        }

        equippedJutsuDict.Clear();
        Debug.Log("🔁 已重置所有裝備格");
    }

    // =======================================================
    // 🧠 啟動時同步角色裝備資料到格子
    // =======================================================
    public void SyncSlotsFromCharacter()
    {
        if (CharacterDatabase.Instance == null)
        {
            Debug.LogWarning("⚠️ 無法同步，CharacterDatabase.Instance 為 null");
            return;
        }

        var currentChar = CharacterDatabase.Instance.GetCurrentCharacter();
        if (currentChar == null || currentChar.equippedSlots == null)
        {
            Debug.LogWarning("⚠️ 無法同步，找不到當前角色或裝備資料。");
            return;
        }

        for (int i = 0; i < allSlots.Count && i < currentChar.equippedSlots.Count; i++)
        {
            var slotData = currentChar.equippedSlots[i];
            var slotUI = allSlots[i];

            if (!string.IsNullOrEmpty(slotData.jutsuId))
            {
                slotUI.EquippedJutsuId = slotData.jutsuId;
                slotUI.EquippedLevel = slotData.jutsuLevel;
                slotUI.EquipJutsu(slotData.jutsuId);
                Debug.Log($"🔄 同步 Slot {i}：{slotData.jutsuId} Lv.{slotData.jutsuLevel}");
            }
        }

        Debug.Log("✅ 已從角色資料同步所有裝備格。");
    }

    // =======================================================
    // 🟢 更新格子資料並同步角色資料庫
    // =======================================================
    public void UpdateSlotData(int slotIndex, string jutsuId, int jutsuLevel)
    {
        if (slotIndex < 0 || slotIndex >= allSlots.Count)
        {
            Debug.LogWarning($"⚠️ UpdateSlotData：無效的 slotIndex = {slotIndex}");
            return;
        }

        EquippedSlotHandler slot = allSlots[slotIndex];
        if (slot == null)
        {
            Debug.LogWarning($"⚠️ UpdateSlotData：Slot_{slotIndex} 為空，無法更新。");
            return;
        }

        // 🔹 更新 SlotHandler 內部資料
        slot.EquippedJutsuId = jutsuId;
        slot.EquippedLevel = jutsuLevel;

        Debug.Log($"✅ 已同步 Slot_{slotIndex}：{jutsuId} Lv.{jutsuLevel}");

        // 🔹 若有角色資料庫，進一步同步資料
        if (CharacterDatabase.Instance != null)
        {
            var currentChar = CharacterDatabase.Instance.GetCurrentCharacter();
            if (currentChar != null)
            {
                currentChar.UpdateEquippedJutsu(slotIndex, jutsuId, jutsuLevel);
                Debug.Log($"🧠 已更新角色資料庫：Slot {slotIndex} ➜ {jutsuId} Lv.{jutsuLevel}");

                // 自動儲存
                if (CharacterDatabase.Instance.autoSaveOnEquip)
                    CharacterDatabase.Instance.SaveCharacterInstance(currentChar);
            }
        }
        else
        {
            Debug.LogWarning("⚠️ 未找到 CharacterDatabase.Instance，暫不更新角色資料。");
        }
    }
}
