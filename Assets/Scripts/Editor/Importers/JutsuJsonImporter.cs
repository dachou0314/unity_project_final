// 檔名: Assets/Editor/Importers/JutsuJsonImporter.cs
#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace JutsuSystem
{
    /// <summary>
    /// JSON 匯入器（Jutsu） - 支援 display/template mapping 與 binding.timing 推斷
    /// 已修正：Level 的 first-use 欄位會寫回 JutsuDataSO（firstUseHasOverride / firstUseChakraCostOverride / firstUseIsFree）
    /// 並擴充：條件判斷可包含 itemId，binding 支援多狀態檢查與對應的增傷/減回合欄位
    /// </summary>
    public static class JutsuJsonImporter
    {
        private const string ImportFolder = "Assets/Editor/Import/Jutsudata";

        [MenuItem("Tools/Import/Import Jutsu (No Create)")]
        public static void ImportJutsu_NoCreate()
        {
            if (!Directory.Exists(ImportFolder))
            {
                EditorUtility.DisplayDialog("Import Jutsu (No Create)", $"找不到資料夾: {ImportFolder}", "OK");
                return;
            }

            string[] jsonFiles = Directory.GetFiles(ImportFolder, "*.json", SearchOption.TopDirectoryOnly);
            int updatedCount = 0;
            List<string> errors = new List<string>();

            foreach (var file in jsonFiles)
            {
                try
                {
                    string jsonText = ReadAllTextWithEncodingDetection(file);
                    if (string.IsNullOrWhiteSpace(jsonText))
                    {
                        errors.Add($"{Path.GetFileName(file)} -> 內容為空");
                        continue;
                    }

                    JutsuDTO dto = JsonUtility.FromJson<JutsuDTO>(jsonText);
                    if (dto == null || string.IsNullOrEmpty(dto.jutsuId))
                    {
                        string possibleId = TryExtractString(jsonText, "jutsuId") ?? TryExtractString(jsonText, "id");
                        if (string.IsNullOrEmpty(possibleId))
                        {
                            errors.Add($"{Path.GetFileName(file)} -> JSON 解析失敗或缺少 jutsuId");
                            continue;
                        }
                        dto = dto ?? new JutsuDTO();
                        dto.jutsuId = possibleId;
                    }

                    // 找對應 JutsuDataSO（先 Resources，再 AssetDatabase）
                    UnityEngine.Object so = Resources.Load($"JutsuData/{dto.jutsuId}");
                    if (so == null)
                    {
                        string[] guids = AssetDatabase.FindAssets($"{dto.jutsuId} t:JutsuDataSO");
                        if (guids != null && guids.Length > 0)
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                            so = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                        }
                    }

                    if (so == null)
                    {
                        errors.Add($"{Path.GetFileName(file)} -> 找不到對應 JutsuDataSO (jutsuId = {dto.jutsuId})。匯入器設定為 No-Create，已跳過。");
                        continue;
                    }

                    SerializedObject soObj = new SerializedObject(so);
                    bool changed = false;

                    // 基本欄位映射（容錯匹配）
                    changed |= TrySetSerializedString(soObj, new string[] { "jutsuId", "JutsuId", "id" }, dto.jutsuId);
                    changed |= TrySetSerializedString(soObj, new string[] { "displayName", "DisplayName", "name" }, dto.displayName);
                    if (!string.IsNullOrEmpty(dto.element))
                    {
                        var elemProp = FindPropertyIgnoreCase(soObj, new string[] { "element", "Element", "elementType" });
                        if (elemProp != null && elemProp.propertyType == SerializedPropertyType.Enum)
                        {
                            if (!EnumTrySetEnumBySerializedProp(elemProp, dto.element))
                                Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId}: element '{dto.element}' 無法對應 enum (欄位: {elemProp.propertyPath})");
                            changed = true;
                        }
                    }
                    changed |= TrySetSerializedString(soObj, new string[] { "designNotes", "notes", "Notes", "description" }, dto.designNotes);
                    if (dto.sealTimeLimit > 0f) changed |= TrySetSerializedFloat(soObj, new string[] { "sealTimeLimit", "SealTimeLimit" }, dto.sealTimeLimit);

                    // sealSequence (HandSeal list)
                    if (dto.sealSequence != null && dto.sealSequence.Length > 0)
                    {
                        var seqProp = FindPropertyIgnoreCase(soObj, new string[] { "sealSequence", "seal_sequence", "seals", "sealSequenceList" });
                        if (seqProp != null && seqProp.isArray)
                        {
                            seqProp.arraySize = dto.sealSequence.Length;
                            for (int i = 0; i < dto.sealSequence.Length; i++)
                            {
                                var elem = seqProp.GetArrayElementAtIndex(i);
                                if (elem.propertyType == SerializedPropertyType.Enum)
                                {
                                    if (!EnumTrySetEnumBySerializedProp(elem, dto.sealSequence[i]))
                                    {
                                        if (elem.propertyType == SerializedPropertyType.String)
                                            elem.stringValue = dto.sealSequence[i];
                                        else
                                            Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId}: sealSequence[{i}] 無法對應 enum '{dto.sealSequence[i]}'");
                                    }
                                }
                                else if (elem.propertyType == SerializedPropertyType.String)
                                {
                                    elem.stringValue = dto.sealSequence[i];
                                }
                            }
                            changed = true;
                        }
                    }

                    // Levels
                    if (dto.levels != null && dto.levels.Length > 0)
                    {
                        var levelsProp = FindPropertyIgnoreCase(soObj, new string[] { "levels", "Levels", "levelData", "LevelList" });
                        if (levelsProp != null && levelsProp.isArray)
                        {
                            levelsProp.arraySize = dto.levels.Length;
                            for (int i = 0; i < dto.levels.Length; i++)
                            {
                                var elem = levelsProp.GetArrayElementAtIndex(i);

                                // 基本欄位
                                TrySetPropertyOnElement(elem, "level", dto.levels[i].level);
                                TrySetPropertyOnElement(elem, "basePower", dto.levels[i].basePower);
                                TrySetPropertyOnElement(elem, "chakraCost", dto.levels[i].chakraCost);

                                // enum 欄位：targetScope/targetSelection/attackPattern
                                bool ok;
                                ok = TrySetPropertyOnElement(elem, "targetScope", dto.levels[i].targetScope);
                                if (!ok)
                                {
                                    var p = elem.FindPropertyRelative("targetScope") ?? elem.FindPropertyRelative("TargetScope");
                                    if (p != null && p.propertyType == SerializedPropertyType.Enum)
                                    {
                                        if (!EnumTrySetEnumBySerializedProp(p, dto.levels[i].targetScope))
                                            Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId} Lv{dto.levels[i].level}: targetScope '{dto.levels[i].targetScope}' 無法對應 enum");
                                    }
                                    else if (p == null)
                                    {
                                        Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId} Lv{dto.levels[i].level}: 找不到 targetScope 欄位於 JutsuDataSO");
                                    }
                                }

                                ok = TrySetPropertyOnElement(elem, "targetSelection", dto.levels[i].targetSelection);
                                if (!ok)
                                {
                                    var p = elem.FindPropertyRelative("targetSelection") ?? elem.FindPropertyRelative("TargetSelection");
                                    if (p != null && p.propertyType == SerializedPropertyType.Enum)
                                    {
                                        if (!EnumTrySetEnumBySerializedProp(p, dto.levels[i].targetSelection))
                                            Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId} Lv{dto.levels[i].level}: targetSelection '{dto.levels[i].targetSelection}' 無法對應 enum");
                                    }
                                }

                                ok = TrySetPropertyOnElement(elem, "attackPattern", dto.levels[i].attackPattern);
                                if (!ok)
                                {
                                    var p = elem.FindPropertyRelative("attackPattern") ?? elem.FindPropertyRelative("AttackPattern");
                                    if (p != null && p.propertyType == SerializedPropertyType.Enum)
                                    {
                                        if (!EnumTrySetEnumBySerializedProp(p, dto.levels[i].attackPattern))
                                            Debug.LogWarning($"[JutsuJsonImporter] {dto.jutsuId} Lv{dto.levels[i].level}: attackPattern '{dto.levels[i].attackPattern}' 無法對應 enum");
                                    }
                                }

                                TrySetPropertyOnElement(elem, "hitCount", dto.levels[i].hitCount);

                                // 一般 effectBindings
                                var bindsProp = elem.FindPropertyRelative("effectBindings");
                                if (bindsProp != null && bindsProp.isArray)
                                {
                                    var binds = dto.levels[i].effectBindings ?? new EffectBindingDTO[0];
                                    bindsProp.arraySize = binds.Length;
                                    for (int bi = 0; bi < binds.Length; bi++)
                                    {
                                        var be = bindsProp.GetArrayElementAtIndex(bi);
                                        FillEffectBindingFromDTO(be, binds[bi], dto.jutsuId, i + 1, errors);
                                    }
                                    changed = true;
                                }

                                // conditionalBindings（遞迴處理 true/false bindings）
                                var condsProp = elem.FindPropertyRelative("conditionalBindings");
                                if (condsProp != null && condsProp.isArray)
                                {
                                    var conds = dto.levels[i].conditionalBindings ?? new ConditionalBindingDTO[0];
                                    condsProp.arraySize = conds.Length;
                                    for (int ci = 0; ci < conds.Length; ci++)
                                    {
                                        var ce = condsProp.GetArrayElementAtIndex(ci);

                                        // condition fields （EffectCondition 物件）
                                        var conditionProp = ce.FindPropertyRelative("condition");
                                        if (conditionProp != null)
                                        {
                                            // 將 JSON 的 conditionType/statusId/hpRatio/itemId 映射回去
                                            var condDto = conds[ci].condition ?? new EffectConditionDTO()
                                            {
                                                conditionType = conds[ci].conditionType,
                                                statusId = conds[ci].statusId,
                                                hpRatio = conds[ci].hpRatio,
                                                // 若 ConditionalBindingDTO 含 itemId，也用它當備援
                                                // (這樣兼容更老的 JSON 格式)
                                                // note: conds[ci].itemId 可能為 null
                                            };
                                            // 如果 ConditionalBindingDTO 本身有 itemId，覆寫
                                            if (!string.IsNullOrEmpty(conds[ci].itemId))
                                                condDto.itemId = conds[ci].itemId;

                                            TrySetPropertyOnElement(conditionProp, "conditionType", condDto.conditionType ?? conds[ci].conditionType);
                                            TrySetPropertyOnElement(conditionProp, "statusId", condDto.statusId ?? conds[ci].condition?.statusId ?? conds[ci].statusId);
                                            TrySetPropertyOnElement(conditionProp, "hpRatio", condDto.hpRatio != 0 ? condDto.hpRatio : (conds[ci].condition?.hpRatio ?? conds[ci].hpRatio));
                                            // 新增: itemId
                                            if (!string.IsNullOrEmpty(condDto.itemId))
                                            {
                                                TrySetPropertyOnElement(conditionProp, "itemId", condDto.itemId);
                                            }
                                        }

                                        // trueBindings
                                        var tbinds = ce.FindPropertyRelative("trueBindings");
                                        var dtoTrue = conds[ci].trueBindings ?? new EffectBindingDTO[0];
                                        if (tbinds != null && tbinds.isArray)
                                        {
                                            tbinds.arraySize = dtoTrue.Length;
                                            for (int t = 0; t < dtoTrue.Length; t++)
                                            {
                                                FillEffectBindingFromDTO(tbinds.GetArrayElementAtIndex(t), dtoTrue[t], dto.jutsuId, i + 1, errors);
                                            }
                                        }

                                        // falseBindings
                                        var fbinds = ce.FindPropertyRelative("falseBindings");
                                        var dtoFalse = conds[ci].falseBindings ?? new EffectBindingDTO[0];
                                        if (fbinds != null && fbinds.isArray)
                                        {
                                            fbinds.arraySize = dtoFalse.Length;
                                            for (int f = 0; f < dtoFalse.Length; f++)
                                            {
                                                FillEffectBindingFromDTO(fbinds.GetArrayElementAtIndex(f), dtoFalse[f], dto.jutsuId, i + 1, errors);
                                            }
                                        }

                                        // conditional-level 的控制欄位寫回 SerializedProperty
                                        TrySetPropertyOnElement(ce, "removeTargetStatusOnTrue", conds[ci].removeTargetStatusOnTrue);
                                        TrySetPropertyOnElement(ce, "statusToRemoveOnTrue", conds[ci].statusToRemoveOnTrue);
                                        TrySetPropertyOnElement(ce, "removeDebuffsFromCasterAfterComputed", conds[ci].removeDebuffsFromCasterAfterComputed);
                                        var debuffsArrayProp = ce.FindPropertyRelative("debuffsToRemoveFromCaster");
                                        if (debuffsArrayProp != null && conds[ci].debuffsToRemoveFromCaster != null)
                                        {
                                            debuffsArrayProp.ClearArray();
                                            debuffsArrayProp.arraySize = conds[ci].debuffsToRemoveFromCaster.Length;
                                            for (int d = 0; d < conds[ci].debuffsToRemoveFromCaster.Length; d++)
                                            {
                                                var elemStr = debuffsArrayProp.GetArrayElementAtIndex(d);
                                                if (elemStr.propertyType == SerializedPropertyType.String)
                                                    elemStr.stringValue = conds[ci].debuffsToRemoveFromCaster[d];
                                            }
                                        }
                                    }
                                    changed = true;
                                }

                                // --- display/template mapping ---
                                TrySetPropertyOnElement(elem, "displayShort", dto.levels[i].displayShort);
                                TrySetPropertyOnElement(elem, "displayFull", dto.levels[i].displayFull);
                                TrySetPropertyOnElement(elem, "descriptionTemplate", dto.levels[i].descriptionTemplate);

                                if (dto.levels[i].templateTokens != null && dto.levels[i].templateTokens.Length > 0)
                                {
                                    var tokensProp = elem.FindPropertyRelative("templateTokens");
                                    if (tokensProp != null && tokensProp.isArray)
                                    {
                                        tokensProp.ClearArray();
                                        tokensProp.arraySize = dto.levels[i].templateTokens.Length;
                                        for (int tk = 0; tk < dto.levels[i].templateTokens.Length; tk++)
                                        {
                                            var tElem = tokensProp.GetArrayElementAtIndex(tk);
                                            var keyProp = tElem.FindPropertyRelative("key");
                                            var valProp = tElem.FindPropertyRelative("value");
                                            if (keyProp != null && keyProp.propertyType == SerializedPropertyType.String)
                                                keyProp.stringValue = dto.levels[i].templateTokens[tk].key;
                                            if (valProp != null && valProp.propertyType == SerializedPropertyType.String)
                                                valProp.stringValue = dto.levels[i].templateTokens[tk].value;
                                        }
                                    }
                                    else
                                    {
                                        errors.Add($"{dto.jutsuId} Lv{dto.levels[i].level}: templateTokens 欄位在 SO 中不存在或型態不支援");
                                    }
                                    changed = true;
                                }

                                // --- **關鍵修正**：寫回 Level 的 first-use 欄位（對應 Inspector 的 First Use 區塊） ---
                                TrySetPropertyOnElement(elem, "firstUseHasOverride", dto.levels[i].firstUseHasOverride);
                                TrySetPropertyOnElement(elem, "firstUseChakraCostOverride", dto.levels[i].firstUseChakraCostOverride);
                                TrySetPropertyOnElement(elem, "firstUseIsFree", dto.levels[i].firstUseIsFree);

                                // 兼容舊欄位（備援）
                                TrySetPropertyOnElement(elem, "firstCastChakraCostReduction", dto.levels[i].firstCastChakraCostReduction);
                                TrySetPropertyOnElement(elem, "firstCastNoChakra", dto.levels[i].firstCastNoChakra);
                            }
                        }
                        else
                        {
                            // fallback: 存 raw json（若有需要）
                            string levelsJson = JsonUtility.ToJson(new LevelsWrapper() { levels = dto.levels }, true);
                            if (TrySetSerializedString(soObj, new string[] { "rawJson", "rawData", "jsonData", "jutsuJson" }, levelsJson))
                                changed = true;
                        }
                    }

                    if (changed)
                    {
                        soObj.ApplyModifiedProperties();
                        EditorUtility.SetDirty(so);
                        updatedCount++;
                        Debug.Log($"[JutsuJsonImporter] 更新: {dto.jutsuId}");
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"{Path.GetFileName(file)} -> Exception: {ex.Message}");
                }
            }

            if (updatedCount > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            string msg = $"匯入完成：更新 {updatedCount} 筆";
            if (errors.Count > 0)
            {
                msg += $"\n有 {errors.Count} 則錯誤，請查看 Console";
                foreach (var e in errors) Debug.LogError("[JutsuJsonImporter] " + e);
            }

            EditorUtility.DisplayDialog("Import Jutsu (No Create)", msg, "OK");
        }

        // ---------- helper: 填寫 EffectBinding 的 SerializedProperty ----------
        private static void FillEffectBindingFromDTO(SerializedProperty be, EffectBindingDTO dto, string jutsuId, int levelIndex, List<string> errors)
        {
            if (be == null || dto == null) return;

            // 1) effect (object reference)
            string effectName = dto.effect ?? dto.effectId ?? dto.effectName;
            if (!string.IsNullOrEmpty(effectName))
            {
                UnityEngine.Object effectAsset = TryFindSkillEffectAsset(effectName);
                var effectProp = be.FindPropertyRelative("effect");
                if (effectProp != null && effectProp.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (effectAsset != null)
                    {
                        effectProp.objectReferenceValue = effectAsset;
                    }
                    else
                    {
                        errors.Add($"Jutsu {jutsuId} Lv{levelIndex} binding effect '{effectName}' 找不到 SkillEffectDataSO 資產");
                    }
                }
            }

            // 2) mode (enum BindingMode)
            if (!string.IsNullOrEmpty(dto.mode))
            {
                var modeProp = be.FindPropertyRelative("mode");
                if (modeProp != null && modeProp.propertyType == SerializedPropertyType.Enum)
                {
                    if (!EnumTrySetEnumBySerializedProp(modeProp, dto.mode))
                        Debug.LogWarning($"[JutsuJsonImporter] {jutsuId} Lv{levelIndex}: binding.mode '{dto.mode}' 無法對應 enum");
                }
            }

            // 3) overrideDuration, duration, procChance
            TrySetPropertyOnElement(be, "overrideDuration", dto.overrideDuration);
            TrySetPropertyOnElement(be, "duration", dto.duration);
            TrySetPropertyOnElement(be, "procChance", dto.procChance);

            // 4) isComputedDamage and computed-related fields
            TrySetPropertyOnElement(be, "isComputedDamage", dto.isComputedDamage);
            TrySetPropertyOnElement(be, "damagePerBurn", dto.damagePerBurn);
            TrySetPropertyOnElement(be, "hasStatusUseAlternate", dto.hasStatusUseAlternate);
            TrySetPropertyOnElement(be, "hasStatusCheck", dto.hasStatusCheck);
            TrySetPropertyOnElement(be, "damagePerBurnIfHasStatus", dto.damagePerBurnIfHasStatus);
            TrySetPropertyOnElement(be, "burningOffsetIfHasStatus", dto.burningOffsetIfHasStatus);
            TrySetPropertyOnElement(be, "removeTargetStatusAfterComputed", dto.removeTargetStatusAfterComputed);

            // binding-level 移除施放者 debuff 支援
            TrySetPropertyOnElement(be, "removeDebuffsFromCasterAfterComputed", dto.removeDebuffsFromCasterAfterComputed);
            var debuffsArrayPropBinding = be.FindPropertyRelative("debuffsToRemoveFromCaster");
            if (debuffsArrayPropBinding != null && dto.debuffsToRemoveFromCaster != null)
            {
                debuffsArrayPropBinding.ClearArray();
                debuffsArrayPropBinding.arraySize = dto.debuffsToRemoveFromCaster.Length;
                for (int d = 0; d < dto.debuffsToRemoveFromCaster.Length; d++)
                {
                    var elemStr = debuffsArrayPropBinding.GetArrayElementAtIndex(d);
                    if (elemStr.propertyType == SerializedPropertyType.String)
                        elemStr.stringValue = dto.debuffsToRemoveFromCaster[d];
                }
            }

            // 額外傷害欄位合併（支援 add 或 multiplier）
            float resolvedExtraMul = 1f;
            if (Math.Abs(dto.extraDamageAdd) > 1e-6f)
            {
                resolvedExtraMul = 1f + dto.extraDamageAdd;
            }
            else if (Math.Abs(dto.extraDamageMultiplier - 1f) > 1e-6f)
            {
                resolvedExtraMul = dto.extraDamageMultiplier;
            }
            TrySetPropertyOnElement(be, "extraDamageMultiplier", resolvedExtraMul);

            // applyToCaster
            TrySetPropertyOnElement(be, "applyToCaster", dto.applyToCaster);

            // notes fallback
            TrySetPropertyOnElement(be, "notes", dto.notes);

            // timing
            bool timingSet = false;
            if (!string.IsNullOrEmpty(dto.timing))
            {
                if (TrySetPropertyOnElement(be, "timing", dto.timing))
                {
                    timingSet = true;
                }
                else
                {
                    var p = be.FindPropertyRelative("timing");
                    if (p != null && p.propertyType == SerializedPropertyType.Enum)
                    {
                        if (!EnumTrySetEnumBySerializedProp(p, dto.timing))
                        {
                            Debug.LogWarning($"[JutsuJsonImporter] {jutsuId} Lv{levelIndex}: binding.timing '{dto.timing}' 無法對應 enum");
                        }
                        else
                        {
                            timingSet = true;
                        }
                    }
                }
            }

            if (!timingSet && !string.IsNullOrEmpty(effectName))
            {
                var p = be.FindPropertyRelative("timing");
                if (p != null && p.propertyType == SerializedPropertyType.Enum)
                {
                    string n = effectName.ToLowerInvariant();
                    if (n.Contains("burn") || n.Contains("burning") || n.Contains("burnimmunity"))
                    {
                        EnumTrySetEnumBySerializedProp(p, "AfterDamage");
                    }
                    else if (n.Contains("counter") || n.Contains("reprisal") || n.Contains("pierce"))
                    {
                        EnumTrySetEnumBySerializedProp(p, "BeforeDamage");
                    }
                    // 其他 heuristics 可再擴充
                }
            }

            // --- 新增：支援多狀態檢查陣列映射 ---
            var checksProp = be.FindPropertyRelative("hasStatusChecksList");
            if (checksProp != null && dto.hasStatusChecksList != null)
            {
                checksProp.ClearArray();
                checksProp.arraySize = dto.hasStatusChecksList.Length;
                for (int k = 0; k < dto.hasStatusChecksList.Length; k++)
                {
                    var e = checksProp.GetArrayElementAtIndex(k);
                    if (e.propertyType == SerializedPropertyType.String)
                        e.stringValue = dto.hasStatusChecksList[k];
                }
            }

            var damagePerStatusProp = be.FindPropertyRelative("damagePerStatusIfHasList");
            if (damagePerStatusProp != null && dto.damagePerStatusIfHasList != null)
            {
                damagePerStatusProp.ClearArray();
                damagePerStatusProp.arraySize = dto.damagePerStatusIfHasList.Length;
                for (int k = 0; k < dto.damagePerStatusIfHasList.Length; k++)
                {
                    var e = damagePerStatusProp.GetArrayElementAtIndex(k);
                    if (e.propertyType == SerializedPropertyType.Integer)
                        e.intValue = dto.damagePerStatusIfHasList[k];
                }
            }

            var statusToReduceProp = be.FindPropertyRelative("statusToReduceIfHas");
            if (statusToReduceProp != null && dto.statusToReduceIfHas != null)
            {
                statusToReduceProp.ClearArray();
                statusToReduceProp.arraySize = dto.statusToReduceIfHas.Length;
                for (int k = 0; k < dto.statusToReduceIfHas.Length; k++)
                {
                    var e = statusToReduceProp.GetArrayElementAtIndex(k);
                    if (e.propertyType == SerializedPropertyType.String)
                        e.stringValue = dto.statusToReduceIfHas[k];
                }
            }

            var statusReduceAmountProp = be.FindPropertyRelative("statusReduceAmountIfHas");
            if (statusReduceAmountProp != null && dto.statusReduceAmountIfHas != null)
            {
                statusReduceAmountProp.ClearArray();
                statusReduceAmountProp.arraySize = dto.statusReduceAmountIfHas.Length;
                for (int k = 0; k < dto.statusReduceAmountIfHas.Length; k++)
                {
                    var e = statusReduceAmountProp.GetArrayElementAtIndex(k);
                    if (e.propertyType == SerializedPropertyType.Integer)
                        e.intValue = dto.statusReduceAmountIfHas[k];
                }
            }
        }

        // ---------- asset 查找 helper ----------
        private static UnityEngine.Object TryFindSkillEffectAsset(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;

            // Resources/SkillEffects/<name>
            var r = Resources.Load($"SkillEffects/{name}");
            if (r != null) return r;

            // AssetDatabase 查找
            string[] guids = AssetDatabase.FindAssets($"{name} t:SkillEffectDataSO");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                if (obj != null) return obj;
            }

            // 以名稱模糊查找
            string[] guidsAny = AssetDatabase.FindAssets(name);
            foreach (var g in guidsAny)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var o = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p);
                if (o != null && o.GetType().Name == "SkillEffectDataSO") return o;
            }

            return null;
        }

        // ---------- 小工具 helpers ----------
        private static SerializedProperty FindPropertyIgnoreCase(SerializedObject soObj, string[] names)
        {
            foreach (var n in names)
            {
                var p = soObj.FindProperty(n);
                if (p != null) return p;
            }
            return null;
        }

        private static bool TrySetSerializedString(SerializedObject soObj, string[] names, string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (var n in names)
            {
                var prop = soObj.FindProperty(n);
                if (prop != null && prop.propertyType == SerializedPropertyType.String)
                {
                    prop.stringValue = value;
                    return true;
                }
            }
            return false;
        }

        private static bool TrySetSerializedFloat(SerializedObject soObj, string[] names, float value)
        {
            foreach (var n in names)
            {
                var prop = soObj.FindProperty(n);
                if (prop != null && prop.propertyType == SerializedPropertyType.Float)
                {
                    prop.floatValue = value;
                    return true;
                }
            }
            return false;
        }

        private static bool TrySetPropertyOnElement(SerializedProperty element, string propName, object value)
        {
            try
            {
                if (element == null) return false;
                var prop = element.FindPropertyRelative(propName);
                if (prop == null)
                {
                    string alt = char.ToUpper(propName[0]) + propName.Substring(1);
                    prop = element.FindPropertyRelative(alt);
                }
                if (prop == null) return false;

                if (prop.propertyType == SerializedPropertyType.Enum && value is string sVal)
                {
                    bool ok = EnumTrySetEnumBySerializedProp(prop, sVal);
                    if (!ok)
                    {
                        if (int.TryParse(sVal, out int idx))
                        {
                            if (idx >= 0 && idx < prop.enumNames.Length)
                            {
                                prop.enumValueIndex = idx;
                                return true;
                            }
                        }
                    }
                    return ok;
                }

                if (value is string s && prop.propertyType == SerializedPropertyType.String)
                {
                    prop.stringValue = s;
                    return true;
                }
                if (value is int i && prop.propertyType == SerializedPropertyType.Integer)
                {
                    prop.intValue = i;
                    return true;
                }
                if (value is float f && prop.propertyType == SerializedPropertyType.Float)
                {
                    prop.floatValue = f;
                    return true;
                }
                if (value is double d && prop.propertyType == SerializedPropertyType.Float)
                {
                    prop.floatValue = (float)d;
                    return true;
                }
                if (value is bool b && prop.propertyType == SerializedPropertyType.Boolean)
                {
                    prop.boolValue = b;
                    return true;
                }

                // 支援陣列寫入：string[] / int[] / float[]
                if (prop.isArray)
                {
                    if (value is string[] arrS)
                    {
                        prop.ClearArray();
                        prop.arraySize = arrS.Length;
                        for (int idx = 0; idx < arrS.Length; idx++)
                        {
                            var elem = prop.GetArrayElementAtIndex(idx);
                            if (elem.propertyType == SerializedPropertyType.String)
                                elem.stringValue = arrS[idx];
                        }
                        return true;
                    }
                    if (value is int[] arrI)
                    {
                        prop.ClearArray();
                        prop.arraySize = arrI.Length;
                        for (int idx = 0; idx < arrI.Length; idx++)
                        {
                            var elem = prop.GetArrayElementAtIndex(idx);
                            if (elem.propertyType == SerializedPropertyType.Integer)
                                elem.intValue = arrI[idx];
                        }
                        return true;
                    }
                    if (value is float[] arrF)
                    {
                        prop.ClearArray();
                        prop.arraySize = arrF.Length;
                        for (int idx = 0; idx < arrF.Length; idx++)
                        {
                            var elem = prop.GetArrayElementAtIndex(idx);
                            if (elem.propertyType == SerializedPropertyType.Float)
                                elem.floatValue = arrF[idx];
                        }
                        return true;
                    }
                }

                if (prop.propertyType == SerializedPropertyType.Integer && value is string s2)
                {
                    if (int.TryParse(s2, out int v))
                    {
                        prop.intValue = v;
                        return true;
                    }
                }

                if (prop.propertyType == SerializedPropertyType.Enum && value is int idxVal)
                {
                    if (idxVal >= 0 && idxVal < prop.enumNames.Length)
                    {
                        prop.enumValueIndex = idxVal;
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JutsuJsonImporter] TrySetPropertyOnElement exception for {propName}: {ex.Message}");
            }
            return false;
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

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
                return Encoding.UTF32.GetString(bytes, 4, bytes.Length - 4);
            if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
                return new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4);

            return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        }

        private static bool EnumTrySetEnumBySerializedProp(SerializedProperty enumProp, string name)
        {
            if (enumProp == null || string.IsNullOrEmpty(name)) return false;
            try
            {
                var names = enumProp.enumNames;
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        enumProp.enumValueIndex = i;
                        return true;
                    }
                }

                string normalized = name.Replace(" ", "").Replace("_", "");
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(names[i].Replace(" ", "").Replace("_", ""), normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        enumProp.enumValueIndex = i;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        // DTOs
        [Serializable]
        private class JutsuDTO
        {
            public string jutsuId;
            public string displayName;
            public string element;
            public string category;
            public string[] sealSequence;
            public float sealTimeLimit;
            public string designNotes;
            public LevelDTO[] levels;
        }

        [Serializable]
        private class LevelDTO
        {
            public int level;
            public int basePower;
            public int chakraCost;
            public string targetScope;
            public string targetSelection;
            public string attackPattern;
            public int hitCount;
            public EffectBindingDTO[] effectBindings;
            public ConditionalBindingDTO[] conditionalBindings;

            // UI / template 欄位
            public string displayShort;
            public string displayFull;
            public string descriptionTemplate;
            public TemplateTokenDTO[] templateTokens;

            // ** 新增：first-use 欄位（對應 Inspector） **
            public bool firstUseHasOverride = false;
            public int firstUseChakraCostOverride = 0;
            public bool firstUseIsFree = false;

            // 兼容備援（舊欄位）
            public int firstCastChakraCostReduction = 0;
            public bool firstCastNoChakra = false;
        }

        [Serializable]
        private class TemplateTokenDTO
        {
            public string key;
            public string value;
        }

        [Serializable]
        private class EffectBindingDTO
        {
            public string effect;
            public string effectId;
            public string effectName;
            public string mode;
            public bool overrideDuration;
            public int duration;
            public float procChance = 1.0f;
            public bool isComputedDamage;
            public int damagePerBurn;
            public bool hasStatusUseAlternate;
            public string hasStatusCheck;
            public int damagePerBurnIfHasStatus;
            public int burningOffsetIfHasStatus;
            public string removeTargetStatusAfterComputed;
            public string notes;

            public bool applyToCaster = false;
            public float extraDamageMultiplier = 1.0f;
            public float extraDamageAdd = 0.0f;
            public string timing;
            public bool removeDebuffsFromCasterAfterComputed = false;
            public string[] debuffsToRemoveFromCaster;

            // 新增：支援多狀態檢查陣列
            public string[] hasStatusChecksList;
            public int[] damagePerStatusIfHasList;
            public string[] statusToReduceIfHas;
            public int[] statusReduceAmountIfHas;
        }

        [Serializable]
        private class ConditionalBindingDTO
        {
            public EffectConditionDTO condition;
            public EffectBindingDTO[] trueBindings;
            public EffectBindingDTO[] falseBindings;

            // backward simple fields
            public string conditionType;
            public string statusId;
            public string itemId; // 新增備援：允許把 itemId 放在 conditional 層
            public float hpRatio;

            // conditional-level 控制欄位
            public bool removeTargetStatusOnTrue = false;
            public string statusToRemoveOnTrue = "";

            public bool removeDebuffsFromCasterAfterComputed = false;
            public string[] debuffsToRemoveFromCaster;
        }

        [Serializable]
        private class EffectConditionDTO
        {
            public string conditionType;
            public string statusId;
            public string itemId; // 新增：支援 itemId 判斷
            public float hpRatio;
        }

        [Serializable]
        private class LevelsWrapper
        {
            public LevelDTO[] levels;
        }
    }
}
#endif
