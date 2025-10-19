// SkillEffectDataSO.cs
using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JutsuSystem
{
    /// <summary>
    /// Skill effect 的邏輯型態（原本 Inspector 上的 Effect Type）
    /// </summary>
    public enum SkillEffectType
    {
        Buff,
        Debuff,
        DamageOverTime,
        Passive,
        DamageFormulaModifier
    }

    /// <summary>
    /// 用於 UI / 顯示群組的分類（決定這個 effect 在角色上屬於 Buff / Debuff / Neutral）
    /// </summary>
    public enum EffectClassification
    {
        Neutral, // 中性（既非增益也非減益）
        Buff,    // 顯示在增益列表
        Debuff   // 顯示在減益列表
    }

    [CreateAssetMenu(fileName = "SkillEffectData", menuName = "Jutsu/Create New Skill Effect", order = 220)]
    public class SkillEffectDataSO : ScriptableObject
    {
        [Header("基本資訊")]
        [Tooltip("技能效果 ID（建議與檔名一致）")]
        public string effectId;

        [Tooltip("顯示名稱")]
        public string skillName;

        [TextArea(2, 4)]
        [Tooltip("說明文字，會顯示在 Inspector 或 Tooltip")]
        public string description;

        [Header("類型")]
        [Tooltip("效果的邏輯類型（決定此 effect 在程式內如何被處理）")]
        public SkillEffectType effectType = SkillEffectType.Passive;

        [Tooltip("用於 UI / 顯示群組的分類：決定此 effect 是否視為 Buff 或 Debuff（或中性）")]
        public EffectClassification effectClassification = EffectClassification.Neutral;

        [Header("是否影響傷害計算公式")]
        [Tooltip("若勾選，表示此 effect 會在傷害計算公式中被考慮")]
        public bool affectsDamageFormula = false;

        [Header("特殊效果欄位（可選填）")]
        [Tooltip("每回合造成的傷害（用於 DOT，例如燃燒）")]
        public int damagePerTurn = 0;

        [Tooltip("防禦力變化（可為正/負），可用於表示業火、降低防禦等")]
        public float defenseModifier = 0f;

        [Tooltip("施放後或持續期間的查克拉變化")]
        public int chakraChange = 0;

        [Tooltip("傷害乘算（作為屬性倍率_技能加成_傷害 的乘數，ex:1.10 表示 +10%）")]
        public float damageMultiplier = 1f;

        [Header("回復類效果（可選填）")]
        [Tooltip("立即回復生命值（若為持續可配合其他邏輯）")]
        public int healthRestore = 0;

        [Tooltip("立即或持續回復查克拉")]
        public int chakraRestore = 0;

        [Header("進階 / 計算提示")]
        [Tooltip("可放用於 formula 的說明（例如：用於計算欄位或 editor hints）")]
        [TextArea(1, 3)]
        public string formulaHint;

        [Header("顯示用（非邏輯）")]
        [Tooltip("在 UI 顯示的小 icon（可選）")]
        public Sprite icon;

        // 便捷屬性（runtime / editor 用）
        public bool IsDisplayedAsDebuff => effectClassification == EffectClassification.Debuff;
        public bool IsDisplayedAsBuff => effectClassification == EffectClassification.Buff;

#if UNITY_EDITOR
        private void OnValidate()
        {
            // 防呆：確保 damageMultiplier 合理
            if (damageMultiplier <= 0f) damageMultiplier = 1f;

            // 自動填 effectId（若為空，嘗試使用檔名）
            if (string.IsNullOrWhiteSpace(effectId))
            {
                var path = AssetDatabase.GetAssetPath(this);
                if (!string.IsNullOrEmpty(path))
                {
                    var name = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (!string.IsNullOrEmpty(name))
                        effectId = name;
                }
            }

            // 若 effectType 是 DamageOverTime，但使用者沒有把 classification 設為 Debuff，提示一次（但不強制修改）
            if (effectType == SkillEffectType.DamageOverTime && effectClassification == EffectClassification.Neutral)
            {
                Debug.LogWarning($"[SkillEffectDataSO] 建議將 DOT '{skillName ?? effectId}' 標為 Debuff（或視專案規則調整 effectClassification）。");
            }
        }
#endif
    }
}
