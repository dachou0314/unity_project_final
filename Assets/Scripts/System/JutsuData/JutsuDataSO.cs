// 檔名: JutsuDataSO.cs
using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JutsuSystem
{
    public enum ElementType { None, Fire, Water, Wind, Earth, Lightning }
    public enum JutsuCategory { Attack, Support, Control, Defense, Special }
    public enum HandSeal { 子, 丑, 寅, 卯, 辰, 巳, 午, 未, 申, 酉, 戌, 亥 }

    public enum TargetScope { All = 0, Single = 1, Medium = 2, Large = 4 }
    public enum TargetSelectionType { Auto, Random }
    public enum AttackPattern { SingleHit, AoE_Once, AoE_PerTarget, MultiHit_Random, MultiHit_PerTarget }
    public enum BindingMode { Auto, AsDOT, AsFormula, AsBuff, AsDebuff, AsPassive }

    public enum ConditionType
    {
        HasStatus,
        NotHasStatus,
        CasterHpBelow,
        CasterHpAbove,
        TargetHpBelow,
        CasterHasItem,
        TargetHasItem
    }

    public enum BindingTiming { AfterDamage = 0, BeforeDamage = 1 }

    [Serializable]
    public class TemplateToken
    {
        public string key;
        [TextArea(1, 3)] public string value;
    }

    [Serializable]
    public class EffectBinding
    {
        [Header("被綁定的 SkillEffect (若為 null 且 isComputedDamage=true 則使用 computed damage 設定)")]
        public SkillEffectDataSO effect;

        [Header("處理模式（Auto 採 effect 型態；或 AsDOT/AsFormula/AsBuff...）")]
        public BindingMode mode = BindingMode.Auto;

        [Header("Timing: 套用時機（BeforeDamage / AfterDamage）")]
        public BindingTiming timing = BindingTiming.AfterDamage;

        [Header("覆寫持續回合（僅對 DOT/持續型 effect 有意義）")]
        public bool overrideDuration = false;
        public int duration = 0;

        [Header("觸發機率 (0~1)")]
        [Range(0f, 1f)] public float procChance = 1.0f;

        [Header("計算型傷害參數（非來源傷害）")]
        public bool isComputedDamage = false;
        public int damagePerBurn = 0;

        [Header("若目標有指定狀態則採備用計算")]
        public bool hasStatusUseAlternate = false;
        public string hasStatusCheck = "";
        public int damagePerBurnIfHasStatus = 0;
        public int burningOffsetIfHasStatus = 0;

        [Header("多重狀態檢查 / 加成設定")]
        public string[] hasStatusChecksList = new string[0];
        public int[] damagePerStatusIfHasList = new int[0];
        public string[] statusToReduceIfHas = new string[0];
        public int[] statusReduceAmountIfHas = new int[0];

        [Header("結算後移除狀態設定")]
        public string removeTargetStatusAfterComputed = "";
        public bool removeDebuffsFromCasterAfterComputed = false;
        public string[] debuffsToRemoveFromCaster = new string[0];

        [Header("施放者自身效果設定")]
        public bool applyToCaster = false;
        public float extraDamageMultiplier = 1.0f;

        [TextArea(1, 3)] public string notes = "";

        public override string ToString()
        {
            if (isComputedDamage)
            {
                string alt = (hasStatusUseAlternate ? $" alt:{damagePerBurnIfHasStatus} chk:{hasStatusCheck}" : "");
                return $"ComputedDamage perBurn:{damagePerBurn}{alt} timing:{timing}";
            }
            string n = effect != null ? effect.name : "(none)";
            string checks = (hasStatusChecksList != null && hasStatusChecksList.Length > 0)
                ? $" checks:{string.Join(",", hasStatusChecksList)}"
                : "";
            return $"{n} mode:{mode} dur:{(overrideDuration ? duration : -1)} proc:{procChance} caster:{applyToCaster} multi:{extraDamageMultiplier} timing:{timing}{checks}";
        }
    }

    [Serializable]
    public class EffectCondition
    {
        public ConditionType conditionType = ConditionType.HasStatus;
        public string statusId = "";
        public string itemId = "";
        [Range(0f, 1f)] public float hpRatio = 0.5f;
    }

    [Serializable]
    public class ConditionalEffectBinding
    {
        [Header("判定條件")]
        public EffectCondition condition = new EffectCondition();

        [Header("條件為 True 執行這些綁定")]
        public List<EffectBinding> trueBindings = new List<EffectBinding>();

        [Header("條件為 False 執行這些綁定 (可空)")]
        public List<EffectBinding> falseBindings = new List<EffectBinding>();

        [Header("True 分支後移除 target 特定狀態")]
        public bool removeTargetStatusOnTrue = false;
        public string statusToRemoveOnTrue = "";

        public override string ToString()
        {
            return $"Cond {condition.conditionType}({condition.statusId}/{condition.itemId}/{condition.hpRatio}) T:{trueBindings?.Count} F:{falseBindings?.Count}";
        }
    }

    [Serializable]
    public class JutsuLevelData
    {
        [Header("等級基本數值")]
        public int level = 1;
        public int basePower = 0;
        public int chakraCost = 0;

        [Header("目標設定")]
        public TargetScope targetScope = TargetScope.Single;
        public TargetSelectionType targetSelection = TargetSelectionType.Auto;
        public AttackPattern attackPattern = AttackPattern.SingleHit;
        public int hitCount = 1;

        [Header("Effect 綁定")]
        public List<EffectBinding> effectBindings = new List<EffectBinding>();
        public List<ConditionalEffectBinding> conditionalBindings = new List<ConditionalEffectBinding>();

        [Header("顯示用文字（UI 直接讀取）")]
        [TextArea(1, 3)] public string displayShort = "";
        [TextArea(3, 8)] public string displayFull = "";

        [Header("描述模板與 token")]
        [TextArea(2, 6)] public string descriptionTemplate = "";
        public List<TemplateToken> templateTokens = new List<TemplateToken>();

        [Header("首次施放覆寫設定")]
        public bool firstUseHasOverride = false;
        public int firstUseChakraCostOverride = 0;
        public bool firstUseIsFree = false;

        public override string ToString()
        {
            return $"Lv{level} BP{basePower} CP{chakraCost} Scope{targetScope} Hits{hitCount}";
        }
    }

    [CreateAssetMenu(fileName = "JutsuData", menuName = "Jutsu/Jutsu Data", order = 10)]
    public class JutsuDataSO : ScriptableObject
    {
        [Header("基本識別")]
        public string jutsuId;
        public string displayName;

        [Header("分類 / 屬性")]
        public ElementType element = ElementType.Fire;
        public JutsuCategory category = JutsuCategory.Attack;
        public Sprite iconFallback;

        [Header("等級資料（至少一筆 Lv1）")]
        public List<JutsuLevelData> levels = new List<JutsuLevelData>() { new JutsuLevelData { level = 1 } };

        [Header("結印需求")]
        public List<HandSeal> sealSequence = new List<HandSeal>();
        public float sealTimeLimit = 15f;

        [Header("圖示連結")]
        public JutsuIconSetSO iconSet;

        [TextArea(2, 6)]
        public string designNotes;

        // ======================================================
        // 🟢 Tooltip 專用介面 (新增)
        // ======================================================

        public string GetDisplayShort(int level)
        {
            if (levels == null || levels.Count == 0) return "";
            int idx = Mathf.Clamp(level - 1, 0, levels.Count - 1);
            return levels[idx].displayShort;
        }

        public List<string> GetDisplayShortLevels()
        {
            List<string> list = new List<string>();
            if (levels == null) return list;
            foreach (var lv in levels)
                list.Add(lv.displayShort);
            return list;
        }

        // ======================================================
        // 🧠 原本功能保留
        // ======================================================
        public JutsuLevelData GetLevelData(int level)
        {
            if (levels == null || levels.Count == 0) return null;
            int idx = Mathf.Clamp(level - 1, 0, levels.Count - 1);
            return levels[idx];
        }

        public List<EffectBinding> GetBindingsForLevel(int level)
        {
            var l = GetLevelData(level);
            return l != null ? l.effectBindings : new List<EffectBinding>();
        }

        public List<ConditionalEffectBinding> GetConditionalBindingsForLevel(int level)
        {
            var l = GetLevelData(level);
            return l != null ? l.conditionalBindings : new List<ConditionalEffectBinding>();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (levels == null) levels = new List<JutsuLevelData>();
            if (levels.Count == 0) levels.Add(new JutsuLevelData { level = 1 });

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) levels[i] = new JutsuLevelData();
                levels[i].level = i + 1;
                if (levels[i].effectBindings == null) levels[i].effectBindings = new List<EffectBinding>();
                if (levels[i].conditionalBindings == null) levels[i].conditionalBindings = new List<ConditionalEffectBinding>();
                if (levels[i].templateTokens == null) levels[i].templateTokens = new List<TemplateToken>();
                if (levels[i].hitCount < 1) levels[i].hitCount = 1;
            }

            if (sealTimeLimit < 0f) sealTimeLimit = 0f;

            if (string.IsNullOrWhiteSpace(jutsuId))
            {
                var path = AssetDatabase.GetAssetPath(this);
                if (!string.IsNullOrEmpty(path))
                {
                    var name = System.IO.Path.GetFileNameWithoutExtension(path);
                    if (!string.IsNullOrEmpty(name))
                        jutsuId = name;
                }
            }
        }
#endif
    }
}
