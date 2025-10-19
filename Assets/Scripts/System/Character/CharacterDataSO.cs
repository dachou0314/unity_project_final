using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/CharacterDataSO", fileName = "CharacterDataSO_")]
public class CharacterDataSO : ScriptableObject
{
    [Header("基本識別")]
    public string characterId;       // ex: "char_fire_01"
    public string displayName;
    public Sprite portrait;

    [Header("基礎數值（模板）")]
    public BaseStats baseStats;      // 模板的基礎數值（readonly during runtime）

    [Header("可學/可擁有清單（模板）")]
    public List<string> availableJutsuIds = new List<string>();   // 可用忍術 id 列表（用於編輯器 / UI 列表）
    public List<string> availableTalentIds = new List<string>();  // 可學天賦 id 列表

    [Header("裝備設定")]
    public int defaultEquipSlotCount = 3;                         // 預設裝備格數（UI 可依此建立格位）

    [Header("其他靜態資料")]
    [TextArea(2, 5)]
    public string designNotes;

    [Serializable]
    public struct BaseStats
    {
        public int maxHp;
        public int attack;
        public int defense;
        public int maxChakra;
        public float chakraRegenPerTurn;
    }
}
