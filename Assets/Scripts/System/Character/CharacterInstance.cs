using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 🧠 運行時角色實例（用於儲存 / 存檔 / 傳遞給戰鬥系統）
/// 這個類別是可以序列化成 JSON 的 POCO，切勿把 SO reference 當作會被 runtime 修改的欄位。
/// </summary>
[Serializable]
public class CharacterInstance
{
    // 基本識別
    public string characterId;     // 與 template (CharacterDataSO.characterId) 對應
    public string templateId;      // 可選：直接存 template 的 id

    // current stats (runtime 可變)
    public int currentHp;
    public int currentChakra;

    // 基礎數值複製（從 template 拷貝出來作為基準）
    public CharacterDataSO.BaseStats baseStats;

    // 道具、背包（簡化）
    public Dictionary<string, int> items = new Dictionary<string, int>();

    // ==========================================================
    // 裝備格子狀態（persist 到存檔）
    // ==========================================================
    [Serializable]
    public class EquippedSlot
    {
        public int slotIndex;
        public string jutsuId;      // null or "" 表示空
        public int jutsuLevel;

        // 首次使用 override（此欄位屬於 instance 層，不在 template）
        [Serializable]
        public class FirstUseState
        {
            public bool hasOverride = false;
            public int chakraCostOverride = 0;
            public bool isFree = false;
            public bool consumed = false; // 一旦首次使用被消耗就設 true，並 persist
        }

        public FirstUseState firstUseState = new FirstUseState();
    }

    public List<EquippedSlot> equippedSlots = new List<EquippedSlot>();

    // ==========================================================
    // 忍術熟練度 / 經驗
    // ==========================================================
    [Serializable]
    public class JutsuProficiency
    {
        public string jutsuId;
        public int exp;
        public int level;
    }
    public List<JutsuProficiency> jutsuProficiencies = new List<JutsuProficiency>();

    // ==========================================================
    // 天賦狀態（已解鎖 / 等級 / battle flags）
    // ==========================================================
    [Serializable]
    public class TalentState
    {
        public string talentId;
        public bool unlocked = false;
        public int level = 0;
        public bool usedThisBattle = false; // 戰鬥內短期 flag
    }
    public List<TalentState> talents = new List<TalentState>();

    // 泛用 flag（如 firstBattleFreeUsed）
    public Dictionary<string, bool> flags = new Dictionary<string, bool>();

    // metadata
    public string lastSavedISO;
    public int schemaVersion = 1;

    // ==========================================================
    // 🧩 工具 / 工廠方法
    // ==========================================================
    public static CharacterInstance CreateFromTemplate(CharacterDataSO template)
    {
        var inst = new CharacterInstance();
        inst.characterId = template.characterId;
        inst.templateId = template.characterId;
        inst.baseStats = template.baseStats;
        inst.currentHp = template.baseStats.maxHp;
        inst.currentChakra = template.baseStats.maxChakra;

        // 設定預設裝備格
        inst.equippedSlots = new List<EquippedSlot>();
        for (int i = 0; i < template.defaultEquipSlotCount; i++)
        {
            inst.equippedSlots.Add(new EquippedSlot()
            {
                slotIndex = i,
                jutsuId = null,
                jutsuLevel = 0
            });
        }

        return inst;
    }

    // ==========================================================
    // 🟢 新增：更新裝備格資料（供 CharacterDatabase 呼叫）
    // ==========================================================
    public void UpdateEquippedJutsu(int slotIndex, string jutsuId, int jutsuLevel)
    {
        if (equippedSlots == null)
            equippedSlots = new List<EquippedSlot>();

        // 若 slotIndex 超出範圍，自動補空格
        while (equippedSlots.Count <= slotIndex)
        {
            equippedSlots.Add(new EquippedSlot()
            {
                slotIndex = equippedSlots.Count,
                jutsuId = string.Empty,
                jutsuLevel = 0
            });
        }

        if (slotIndex < 0 || slotIndex >= equippedSlots.Count)
        {
            Debug.LogWarning($"⚠️ CharacterInstance.UpdateEquippedJutsu：slotIndex {slotIndex} 超出範圍！");
            return;
        }

        var slot = equippedSlots[slotIndex];
        slot.jutsuId = jutsuId;
        slot.jutsuLevel = jutsuLevel;
        equippedSlots[slotIndex] = slot;

        Debug.Log($"🧩 角色 [{characterId}] 的 Slot {slotIndex} ➜ {jutsuId} Lv.{jutsuLevel}");
    }

    // ==========================================================
    // 🟢 新增：清空全部裝備格
    // ==========================================================
    public void ResetAllEquippedSlots()
    {
        if (equippedSlots == null) return;

        foreach (var slot in equippedSlots)
        {
            slot.jutsuId = string.Empty;
            slot.jutsuLevel = 0;
            slot.firstUseState = new EquippedSlot.FirstUseState();
        }

        Debug.Log($"♻️ 已重置角色 [{characterId}] 的所有裝備。");
    }

    // ==========================================================
    // 深複製（透過 JSON 做簡易 deep copy）
    // ==========================================================
    public CharacterInstance DeepClone()
    {
        var wrapper = new _SerializationWrapper(this);
        string json = JsonUtility.ToJson(wrapper);
        var cloneWrapper = JsonUtility.FromJson<_SerializationWrapper>(json);
        return cloneWrapper.ToInstance();
    }

    // ==========================================================
    // 內部 wrapper 幫助序列化 dictionary
    // ==========================================================
    [Serializable]
    private class _SerializationWrapper
    {
        public CharacterInstance instance;
        public List<KeyValuePairStrInt> itemsList = new List<KeyValuePairStrInt>();
        public List<KeyValuePairStrBool> flagsList = new List<KeyValuePairStrBool>();

        public _SerializationWrapper() { instance = new CharacterInstance(); }
        public _SerializationWrapper(CharacterInstance inst)
        {
            instance = inst;

            itemsList = new List<KeyValuePairStrInt>();
            if (inst.items != null)
            {
                foreach (var kv in inst.items)
                    itemsList.Add(new KeyValuePairStrInt() { Key = kv.Key, Value = kv.Value });
            }

            flagsList = new List<KeyValuePairStrBool>();
            if (inst.flags != null)
            {
                foreach (var kv in inst.flags)
                    flagsList.Add(new KeyValuePairStrBool() { Key = kv.Key, Value = kv.Value });
            }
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
}
