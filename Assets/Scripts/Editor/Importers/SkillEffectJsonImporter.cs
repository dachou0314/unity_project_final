// 檔名: Assets/Editor/Importers/SkillEffectJsonImporter.cs
#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JutsuSystem.EditorImporters
{
    /// <summary>
    /// SkillEffect JSON 匯入器 (No Create)
    /// - 讀取 JSON 並更新已存在的 SkillEffectDataSO 資產
    /// - 支援 enum 名稱容錯 (大小寫 / 底線 / 空白)
    /// - 會嘗試在 Resources/SkillEffects 與 AssetDatabase 中尋找對應 asset
    /// </summary>
    public static class SkillEffectJsonImporter
    {
        private const string ImportFolder = "Assets/Editor/Import/SkillEffects";

        [MenuItem("Tools/Import/Import Skill Effects (No Create)")]
        public static void ImportSkillEffects_NoCreate()
        {
            if (!Directory.Exists(ImportFolder))
            {
                EditorUtility.DisplayDialog("Import Skill Effects", $"找不到匯入資料夾：{ImportFolder}", "OK");
                return;
            }

            string[] files = Directory.GetFiles(ImportFolder, "*.json", SearchOption.TopDirectoryOnly);
            int updated = 0;
            List<string> errors = new List<string>();

            foreach (var file in files)
            {
                try
                {
                    string json = ReadAllTextWithEncodingDetection(file);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        errors.Add($"{Path.GetFileName(file)} -> 空檔案");
                        continue;
                    }

                    SkillEffectDTO dto = JsonUtility.FromJson<SkillEffectDTO>(json);
                    if (dto == null || string.IsNullOrEmpty(dto.effectId))
                    {
                        // 嘗試從 JSON 抽欄位
                        string possible = TryExtractString(json, "effectId") ?? TryExtractString(json, "effectId".ToLower());
                        if (string.IsNullOrEmpty(possible))
                        {
                            errors.Add($"{Path.GetFileName(file)} -> 解析失敗或缺少 effectId");
                            continue;
                        }
                        dto = dto ?? new SkillEffectDTO();
                        dto.effectId = possible;
                    }

                    // 找 asset：先 Resources/SkillEffects/<id>，再 AssetDatabase 找檔名
                    UnityEngine.Object asset = Resources.Load($"SkillEffects/{dto.effectId}");
                    if (asset == null)
                    {
                        string[] guids = AssetDatabase.FindAssets($"{dto.effectId} t:SkillEffectDataSO");
                        if (guids != null && guids.Length > 0)
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                            asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                        }
                    }

                    if (asset == null)
                    {
                        errors.Add($"{Path.GetFileName(file)} -> 找不到 SkillEffectDataSO (effectId={dto.effectId})，匯入器設定為 No-Create，已跳過。");
                        continue;
                    }

                    SerializedObject so = new SerializedObject(asset);
                    bool changed = false;

                    changed |= TrySetPropString(so, new string[] { "effectId", "EffectId" }, dto.effectId);
                    changed |= TrySetPropString(so, new string[] { "skillName", "SkillName", "skillName" }, dto.skillName);
                    changed |= TrySetPropString(so, new string[] { "description", "Description" }, dto.description);

                    // enum: effectType
                    var etProp = FindPropIgnoreCase(so, new string[] { "effectType", "EffectType" });
                    if (etProp != null && !string.IsNullOrEmpty(dto.effectType))
                    {
                        if (!EnumTrySetEnumBySerializedProp(etProp, dto.effectType))
                        {
                            Debug.LogWarning($"[SkillEffectJsonImporter] {dto.effectId}: effectType '{dto.effectType}' 無法對應 enum");
                        }
                        changed = true;
                    }

                    // enum: effectClassification
                    var ecProp = FindPropIgnoreCase(so, new string[] { "effectClassification", "EffectClassification" });
                    if (ecProp != null && !string.IsNullOrEmpty(dto.effectClassification))
                    {
                        if (!EnumTrySetEnumBySerializedProp(ecProp, dto.effectClassification))
                        {
                            Debug.LogWarning($"[SkillEffectJsonImporter] {dto.effectId}: effectClassification '{dto.effectClassification}' 無法對應 enum");
                        }
                        changed = true;
                    }

                    TrySetPropBool(so, new string[] { "affectsDamageFormula", "AffectsDamageFormula" }, dto.affectsDamageFormula, ref changed);
                    TrySetPropInt(so, new string[] { "damagePerTurn", "DamagePerTurn" }, dto.damagePerTurn, ref changed);
                    TrySetPropFloat(so, new string[] { "defenseModifier", "DefenseModifier" }, dto.defenseModifier, ref changed);
                    TrySetPropInt(so, new string[] { "chakraChange", "ChakraChange" }, dto.chakraChange, ref changed);
                    TrySetPropFloat(so, new string[] { "damageMultiplier", "DamageMultiplier" }, dto.damageMultiplier, ref changed);
                    TrySetPropInt(so, new string[] { "healthRestore", "HealthRestore" }, dto.healthRestore, ref changed);
                    TrySetPropInt(so, new string[] { "chakraRestore", "ChakraRestore" }, dto.chakraRestore, ref changed);
                    changed |= TrySetPropString(so, new string[] { "formulaHint", "FormulaHint" }, dto.formulaHint);

                    // icon (optional) - 嘗試在 Resources/SkillEffects/Icons 或 Assets 搜尋同名 sprite
                    if (!string.IsNullOrEmpty(dto.iconName))
                    {
                        var iconProp = FindPropIgnoreCase(so, new string[] { "icon", "Icon" });
                        if (iconProp != null && iconProp.propertyType == SerializedPropertyType.ObjectReference)
                        {
                            UnityEngine.Object sp = TryFindSpriteByName(dto.iconName);
                            if (sp != null)
                            {
                                iconProp.objectReferenceValue = sp;
                                changed = true;
                            }
                            else
                            {
                                Debug.LogWarning($"[SkillEffectJsonImporter] {dto.effectId}: 找不到 icon '{dto.iconName}' (嘗試 Resources 與 AssetDatabase)");
                            }
                        }
                    }

                    if (changed)
                    {
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(asset);
                        updated++;
                        Debug.Log($"[SkillEffectJsonImporter] 更新 {dto.effectId}");
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"{Path.GetFileName(file)} -> Exception: {ex.Message}");
                }
            }

            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            string msg = $"匯入完成：更新 {updated} 筆";
            if (errors.Count > 0)
            {
                foreach (var e in errors) Debug.LogError("[SkillEffectJsonImporter] " + e);
                msg += $"\n有 {errors.Count} 則錯誤，請看 Console";
            }

            EditorUtility.DisplayDialog("Import Skill Effects (No Create)", msg, "OK");
        }

        #region Helpers

        private static SerializedProperty FindPropIgnoreCase(SerializedObject so, string[] names)
        {
            foreach (var n in names)
            {
                var p = so.FindProperty(n);
                if (p != null) return p;
            }
            // fallback: enumerate properties and compare name case-insensitive
            var it = so.GetIterator();
            if (it.NextVisible(true))
            {
                do
                {
                    foreach (var n in names)
                    {
                        if (string.Equals(it.name, n, StringComparison.OrdinalIgnoreCase))
                            return so.FindProperty(it.propertyPath);
                    }
                } while (it.NextVisible(false));
            }
            return null;
        }

        private static bool TrySetPropString(SerializedObject so, string[] names, string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            var prop = FindPropIgnoreCase(so, names);
            if (prop != null && prop.propertyType == SerializedPropertyType.String)
            {
                prop.stringValue = value;
                return true;
            }
            return false;
        }

        private static void TrySetPropBool(SerializedObject so, string[] names, bool value, ref bool changed)
        {
            var prop = FindPropIgnoreCase(so, names);
            if (prop != null && prop.propertyType == SerializedPropertyType.Boolean)
            {
                prop.boolValue = value;
                changed = true;
            }
        }

        private static void TrySetPropInt(SerializedObject so, string[] names, int value, ref bool changed)
        {
            var prop = FindPropIgnoreCase(so, names);
            if (prop != null && prop.propertyType == SerializedPropertyType.Integer)
            {
                prop.intValue = value;
                changed = true;
            }
        }

        private static void TrySetPropFloat(SerializedObject so, string[] names, float value, ref bool changed)
        {
            var prop = FindPropIgnoreCase(so, names);
            if (prop != null && prop.propertyType == SerializedPropertyType.Float)
            {
                prop.floatValue = value;
                changed = true;
            }
        }

        // enum mapping by SerializedProperty.enumNames
        private static bool EnumTrySetEnumBySerializedProp(SerializedProperty prop, string name)
        {
            if (prop == null || string.IsNullOrEmpty(name)) return false;
            try
            {
                var enumNames = prop.enumNames;
                for (int i = 0; i < enumNames.Length; i++)
                {
                    if (string.Equals(enumNames[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        prop.enumValueIndex = i;
                        return true;
                    }
                }
                // 容錯：移除空白與底線後再比對
                string normalized = name.Replace(" ", "").Replace("_", "");
                for (int i = 0; i < enumNames.Length; i++)
                {
                    if (string.Equals(enumNames[i].Replace(" ", "").Replace("_", ""), normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        prop.enumValueIndex = i;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static UnityEngine.Object TryFindSpriteByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            // 1) Resources/SkillEffects/Icons/<name> 或 Resources/SkillEffects/<name>
            var r = Resources.Load($"SkillEffects/Icons/{name}") ?? Resources.Load($"SkillEffects/{name}");
            if (r != null) return r;

            // 2) AssetDatabase 搜尋 sprite
            string[] guids = AssetDatabase.FindAssets($"{name} t:Sprite");
            foreach (var g in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var o = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p);
                if (o != null) return o;
            }
            return null;
        }

        private static string TryExtractString(string json, string key)
        {
            try
            {
                var pattern = $"\"{Regex.Escape(key)}\"\\s*:\\s*\"([^\"]+)\"";
                var m = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
                if (m.Success) return m.Groups[1].Value;
            }
            catch { }
            return null;
        }

        private static string ReadAllTextWithEncodingDetection(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes == null || bytes.Length == 0) return string.Empty;

            // BOM detect
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        }

        #endregion

        #region DTOs

        [Serializable]
        private class SkillEffectDTO
        {
            public string effectId;
            public string skillName;
            public string description;
            public string effectType;
            public string effectClassification;
            public bool affectsDamageFormula = false;
            public int damagePerTurn = 0;
            public float defenseModifier = 0f;
            public int chakraChange = 0;
            public float damageMultiplier = 1f;
            public int healthRestore = 0;
            public int chakraRestore = 0;
            public string formulaHint;
            public string iconName; // optional, 如果要匯入 icon，可放 icon 檔名
            public string notes;
        }

        #endregion
    }
}
#endif
