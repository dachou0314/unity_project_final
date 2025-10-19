using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Character 資料庫 manager（singleton）。
/// - 編輯器運作：可從 Resources 載入 CharacterDataSO 模板
/// - runtime：Save/Load CharacterInstance JSON（存於 Application.persistentDataPath）
/// 
/// 此版本新增：
/// - autoSaveOnEquip: 裝備/卸除時自動存檔（預設 true）
/// - ActiveCharacterId / SetActiveInstance / GetActiveInstance 方便 UI 綁定
/// - 更明確的 Debug log 與錯誤處理
/// </summary>
public class CharacterDatabase : MonoBehaviour
{
    public static CharacterDatabase Instance { get; private set; }

    [Header("Persistence Settings")]
    [Tooltip("裝備/卸除時是否自動儲存（EquipJutsu / UnEquipJutsu）")]
    public bool autoSaveOnEquip = true;

    [Tooltip("當前選定的角色 ID (供 UI 綁定)")]
    public string ActiveCharacterId;

    private Dictionary<string, CharacterInstance> instanceCache = new Dictionary<string, CharacterInstance>();
    private Dictionary<string, CharacterDataSO> templateCache = new Dictionary<string, CharacterDataSO>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this.gameObject); return; }
        Instance = this;

        GameObject rootGO = (this.transform != null && this.transform.root != null) ? this.transform.root.gameObject : this.gameObject;
        DontDestroyOnLoad(rootGO);
    }

    #region Template Loading (Resources)
    public CharacterDataSO LoadTemplate(string templateId)
    {
        if (string.IsNullOrEmpty(templateId)) return null;
        if (templateCache.TryGetValue(templateId, out var t)) return t;

        var so = Resources.Load<CharacterDataSO>($"Character/{templateId}");
        if (so == null)
        {
            Debug.LogWarning($"[CharacterDB] 找不到 CharacterDataSO for id '{templateId}' (Resources/Character/{templateId})");
            return null;
        }
        templateCache[templateId] = so;
        return so;
    }
    #endregion

    #region Persistence (JSON Save / Load)
    private string GetSavePath(string characterId)
    {
        return Path.Combine(Application.persistentDataPath, $"character_{characterId}.json");
    }

    public void SaveCharacterInstance(CharacterInstance inst)
    {
        if (inst == null)
        {
            Debug.LogWarning("[CharacterDB] SaveCharacterInstance called with null inst");
            return;
        }

        try
        {
            inst.lastSavedISO = DateTime.UtcNow.ToString("o");
            inst.schemaVersion = 1;

            var dto = new CharacterSaveDTO(inst);
            string dtoJson = JsonUtility.ToJson(dto, true);

            string path = GetSavePath(inst.characterId);
            File.WriteAllText(path, dtoJson);
            instanceCache[inst.characterId] = inst;
            Debug.Log($"[CharacterDB] Saved character '{inst.characterId}' -> {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CharacterDB] SaveCharacterInstance error: {ex}");
        }
    }

    public CharacterInstance LoadCharacterInstance(string characterId)
    {
        if (string.IsNullOrEmpty(characterId)) return null;

        if (instanceCache.TryGetValue(characterId, out var cached)) return cached;

        string path = GetSavePath(characterId);
        if (File.Exists(path))
        {
            try
            {
                string json = File.ReadAllText(path);
                var dto = JsonUtility.FromJson<CharacterSaveDTO>(json);
                var inst = dto.ToInstance();
                instanceCache[characterId] = inst;
                Debug.Log($"[CharacterDB] Loaded character '{characterId}' from save file.");
                return inst;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterDB] LoadCharacterInstance parse error for '{characterId}': {ex}");
                return null;
            }
        }
        else
        {
            var template = LoadTemplate(characterId);
            if (template != null)
            {
                var inst = CharacterInstance.CreateFromTemplate(template);
                instanceCache[characterId] = inst;
                Debug.Log($"[CharacterDB] No save found for '{characterId}', created from template.");
                return inst;
            }
            Debug.LogWarning($"[CharacterDB] No save and no template found for '{characterId}'.");
            return null;
        }
    }

    public void SaveCachedCharacter(string characterId)
    {
        if (instanceCache.TryGetValue(characterId, out var inst))
        {
            SaveCharacterInstance(inst);
        }
        else
        {
            Debug.LogWarning($"[CharacterDB] SaveCachedCharacter: no cached instance for '{characterId}'.");
        }
    }
    #endregion

    #region API: Active Instance 管理
    public CharacterInstance GetActiveInstance()
    {
        if (string.IsNullOrEmpty(ActiveCharacterId)) return null;
        return LoadCharacterInstance(ActiveCharacterId);
    }

    public CharacterInstance SetActiveInstance(string characterId)
    {
        if (string.IsNullOrEmpty(characterId)) return null;
        ActiveCharacterId = characterId;
        return LoadCharacterInstance(characterId);
    }
    #endregion

    #region API: Equip / UnEquip / GetEquipped
    public void EquipJutsu(string characterId, int slotIndex, string jutsuId, int jutsuLevel)
    {
        var inst = LoadCharacterInstance(characterId);
        if (inst == null)
        {
            Debug.LogWarning($"[CharacterDB] EquipJutsu: instance null for '{characterId}'");
            return;
        }
        if (slotIndex < 0 || slotIndex >= inst.equippedSlots.Count)
        {
            Debug.LogWarning($"[CharacterDB] EquipJutsu: invalid slotIndex {slotIndex} for '{characterId}'");
            return;
        }

        var slot = inst.equippedSlots[slotIndex];
        if (slot.jutsuId != jutsuId || slot.jutsuLevel != jutsuLevel)
        {
            slot.jutsuId = jutsuId;
            slot.jutsuLevel = jutsuLevel;
            slot.firstUseState = new CharacterInstance.EquippedSlot.FirstUseState();
            instanceCache[characterId] = inst;

            if (autoSaveOnEquip)
                SaveCharacterInstance(inst);

            Debug.Log($"[CharacterDB] EquipJutsu: '{jutsuId}' Lv.{jutsuLevel} -> slot {slotIndex} for '{characterId}'");
        }
    }

    public void UnEquipJutsu(string characterId, int slotIndex)
    {
        var inst = LoadCharacterInstance(characterId);
        if (inst == null) { Debug.LogWarning($"[CharacterDB] UnEquipJutsu: instance null for '{characterId}'"); return; }
        if (slotIndex < 0 || slotIndex >= inst.equippedSlots.Count) { Debug.LogWarning($"[CharacterDB] UnEquipJutsu: invalid slotIndex {slotIndex}"); return; }

        var slot = inst.equippedSlots[slotIndex];
        if (!string.IsNullOrEmpty(slot.jutsuId) || slot.jutsuLevel != 0)
        {
            slot.jutsuId = null;
            slot.jutsuLevel = 0;
            slot.firstUseState = new CharacterInstance.EquippedSlot.FirstUseState();
            instanceCache[characterId] = inst;

            if (autoSaveOnEquip)
                SaveCharacterInstance(inst);

            Debug.Log($"[CharacterDB] UnEquipJutsu: cleared slot {slotIndex} for '{characterId}'");
        }
    }

    public List<CharacterInstance.EquippedSlot> GetEquippedSlots(string characterId)
    {
        var inst = LoadCharacterInstance(characterId);
        return inst != null ? inst.equippedSlots : new List<CharacterInstance.EquippedSlot>();
    }
    #endregion

    #region 🟢 新增：供遊戲 UI 呼叫的通用 API
    /// <summary>
    /// 取得目前角色（若 ActiveCharacterId 為空則回傳快取第一個）
    /// </summary>
    public CharacterInstance GetCurrentCharacter()
    {
        if (!string.IsNullOrEmpty(ActiveCharacterId))
            return LoadCharacterInstance(ActiveCharacterId);

        if (instanceCache.Count > 0)
        {
            foreach (var kv in instanceCache)
                return kv.Value;
        }

        Debug.LogWarning("[CharacterDB] GetCurrentCharacter: 未設定 ActiveCharacterId！");
        return null;
    }

    /// <summary>
    /// 更新目前角色的裝備格資料（供 EquippedSlotManager 呼叫）
    /// </summary>
    public void UpdateEquippedJutsu(int slotIndex, string jutsuId, int jutsuLevel)
    {
        var current = GetCurrentCharacter();
        if (current == null)
        {
            Debug.LogWarning("[CharacterDB] UpdateEquippedJutsu: 沒有當前角色資料！");
            return;
        }

        if (slotIndex < 0 || slotIndex >= current.equippedSlots.Count)
        {
            Debug.LogWarning($"[CharacterDB] UpdateEquippedJutsu: 無效 slotIndex {slotIndex}");
            return;
        }

        current.equippedSlots[slotIndex].jutsuId = jutsuId;
        current.equippedSlots[slotIndex].jutsuLevel = jutsuLevel;
        instanceCache[current.characterId] = current;

        if (autoSaveOnEquip)
            SaveCharacterInstance(current);

        Debug.Log($"🧠 已更新角色 [{current.characterId}] Slot {slotIndex} ➜ {jutsuId} Lv.{jutsuLevel}");
    }
    #endregion

    #region Battle copy helper
    public CharacterInstance CreateBattleCopy(string characterId)
    {
        var inst = LoadCharacterInstance(characterId);
        if (inst == null) return null;
        return inst.DeepClone();
    }

    public void ApplyBattleResult(string characterId, CharacterInstance postBattleInstance)
    {
        var inst = LoadCharacterInstance(characterId);
        if (inst == null) { Debug.LogWarning($"[CharacterDB] ApplyBattleResult: instance null for '{characterId}'"); return; }

        inst.jutsuProficiencies = postBattleInstance.jutsuProficiencies;
        for (int i = 0; i < inst.equippedSlots.Count && i < postBattleInstance.equippedSlots.Count; i++)
        {
            inst.equippedSlots[i].firstUseState = postBattleInstance.equippedSlots[i].firstUseState;
        }
        inst.items = postBattleInstance.items;
        inst.talents = postBattleInstance.talents;

        SaveCharacterInstance(inst);
        Debug.Log($"[CharacterDB] ApplyBattleResult: synced and saved '{characterId}'");
    }
    #endregion

    #region DTO & helper
    [Serializable]
    private class CharacterSaveDTO
    {
        public CharacterInstance instance;
        public List<KeyValuePairStrInt> itemsList = new List<KeyValuePairStrInt>();
        public List<KeyValuePairStrBool> flagsList = new List<KeyValuePairStrBool>();

        public CharacterSaveDTO() { instance = new CharacterInstance(); }

        public CharacterSaveDTO(CharacterInstance inst)
        {
            instance = inst;
            if (inst.items != null)
                foreach (var kv in inst.items) itemsList.Add(new KeyValuePairStrInt() { Key = kv.Key, Value = kv.Value });
            if (inst.flags != null)
                foreach (var kv in inst.flags) flagsList.Add(new KeyValuePairStrBool() { Key = kv.Key, Value = kv.Value });
        }

        public CharacterInstance ToInstance()
        {
            var inst = instance;
            inst.items = new Dictionary<string, int>();
            foreach (var kv in itemsList) inst.items[kv.Key] = kv.Value;
            inst.flags = new Dictionary<string, bool>();
            foreach (var kv in flagsList) inst.flags[kv.Key] = kv.Value;
            return inst;
        }
    }

    [Serializable]
    private struct KeyValuePairStrInt { public string Key; public int Value; }
    [Serializable]
    private struct KeyValuePairStrBool { public string Key; public bool Value; }
    #endregion
}
