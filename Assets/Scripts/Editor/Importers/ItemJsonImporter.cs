// ItemJsonImporter.cs
// 放在 Editor 資料夾下 (e.g. Assets/Editor/ImporterScripts/)
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using JutsuSystem;
using UnityEditor;
using UnityEngine;

#if UNITY_EDITOR

public static class ItemJsonImporter
{
    [MenuItem("Tools/Import/Import Items (No Create)")]
    public static void ImportItems_NoCreate()
    {
        string importFolder = "Assets/Editor/Import/Items"; // 你放 JSON 的資料夾
        if (!Directory.Exists(importFolder))
        {
            EditorUtility.DisplayDialog("Import Items (No Create)", $"找不到資料夾: {importFolder}", "OK");
            return;
        }

        var jsonFiles = Directory.GetFiles(importFolder, "*.json", SearchOption.TopDirectoryOnly);
        int updated = 0;
        var errors = new List<string>();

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

                // 解析 JSON 到 DTO（使用非-nullable 欄位以配合 JsonUtility）
                ItemJsonDTO dto = JsonUtility.FromJson<ItemJsonDTO>(jsonText);
                if (dto == null || string.IsNullOrWhiteSpace(dto.itemId))
                {
                    errors.Add($"{Path.GetFileName(file)} -> JSON 解析失敗或缺少 itemId");
                    continue;
                }

                // 為了容錯：若 JSON 用大寫鍵或 JsonUtility 沒抓到，嘗試用 Regex 提取 isStackable / maxStacks
                // (接受 "maxStacks" 或 "MaxStacks" 等)
                if (!dto.hasIsStackableField)
                {
                    bool parsedBool;
                    if (TryExtractBool(jsonText, "isStackable", out parsedBool) ||
                        TryExtractBool(jsonText, "IsStackable", out parsedBool))
                    {
                        dto.isStackable = parsedBool;
                        dto.hasIsStackableField = true;
                    }
                }

                if (!dto.hasMaxStacksField)
                {
                    int parsedInt;
                    if (TryExtractInt(jsonText, "maxStacks", out parsedInt) ||
                        TryExtractInt(jsonText, "MaxStacks", out parsedInt))
                    {
                        dto.maxStacks = parsedInt;
                        dto.hasMaxStacksField = true;
                    }
                }

                // 期望資產已事先建立 (位於 Resources/ItemData) 或 Assets/Resources/ItemData/*.asset
                string resourcesPath = $"ItemData/{dto.itemId}";
                ItemDataSO so = Resources.Load<ItemDataSO>(resourcesPath);

                // 若沒在 Resources 找到，再嘗試 AssetDatabase 全域搜尋（但仍不建立新檔）
                if (so == null)
                {
                    string[] guids = AssetDatabase.FindAssets($"{dto.itemId} t:ItemDataSO");
                    if (guids != null && guids.Length > 0)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        so = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                    }
                }

                if (so == null)
                {
                    errors.Add($"{Path.GetFileName(file)} -> 找不到對應 ItemDataSO（id = {dto.itemId}）。請先在 Resources/ItemData 建立對應資產。");
                    continue;
                }

                // 更新 SO 欄位（只更新有提供的欄位）
                bool changed = false;
                if (!string.Equals(so.itemId, dto.itemId))
                {
                    so.itemId = dto.itemId;
                    changed = true;
                }
                if (!string.IsNullOrEmpty(dto.displayName) && so.displayName != dto.displayName)
                {
                    so.displayName = dto.displayName;
                    changed = true;
                }
                if (!string.IsNullOrEmpty(dto.description) && so.description != dto.description)
                {
                    so.description = dto.description;
                    changed = true;
                }
                // iconPath -> 嘗試以 AssetDatabase 載入 Sprite
                if (!string.IsNullOrEmpty(dto.iconPath))
                {
                    var spr = AssetDatabase.LoadAssetAtPath<Sprite>(dto.iconPath);
                    if (spr != null && so.icon != spr)
                    {
                        so.icon = spr;
                        changed = true;
                    }
                    else
                    {
                        // 如果 iconPath 指向 Resources 中的路徑，嘗試 Resources.Load
                        if (dto.iconPath.StartsWith("Assets/Resources/") || dto.iconPath.StartsWith("Resources/"))
                        {
                            string resourcePath = dto.iconPath.Replace("Assets/Resources/", "").Replace("Resources/", "");
                            int idx = resourcePath.LastIndexOf('.');
                            if (idx >= 0) resourcePath = resourcePath.Substring(0, idx);
                            var rs = Resources.Load<Sprite>(resourcePath);
                            if (rs != null && so.icon != rs)
                            {
                                so.icon = rs;
                                changed = true;
                            }
                        }
                    }
                }

                // isStackable / maxStacks（只有當 JSON 實際提供時才更新）
                if (dto.hasIsStackableField && so.isStackable != dto.isStackable)
                {
                    so.isStackable = dto.isStackable;
                    changed = true;
                }
                if (dto.hasMaxStacksField && so.maxStacks != dto.maxStacks)
                {
                    so.maxStacks = dto.maxStacks;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(so);
                    updated++;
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
            msg += $"\n有 {errors.Count} 則錯誤，請查看 Console";
            foreach (var e in errors) Debug.LogError("[ItemJsonImporter] " + e);
        }

        EditorUtility.DisplayDialog("Import Items (No Create)", msg, "OK");
    }

    // 嘗試偵測 BOM 與讀取編碼（若無 BOM 以 UTF8 嘗試）
    private static string ReadAllTextWithEncodingDetection(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes == null || bytes.Length == 0) return string.Empty;

        // Detect BOM
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2); // UTF-16 LE
        }
        else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2); // UTF-16 BE
        }
        else if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return Encoding.UTF32.GetString(bytes, 4, bytes.Length - 4); // UTF-32 BE
        }
        else if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4); // UTF-32 LE
        }
        else
        {
            // No BOM -> 嘗試 UTF8 (最常見)
            return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        }
    }

    // 簡單 Regex helper：尋找整數值（接受空白）
    private static bool TryExtractInt(string json, string key, out int value)
    {
        value = 0;
        try
        {
            var pattern = $"\"{Regex.Escape(key)}\"\\s*:\\s*(-?\\d+)";
            var m = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out value))
            {
                return true;
            }
        }
        catch { }
        return false;
    }

    // 簡單 Regex helper：尋找布林值 true/false
    private static bool TryExtractBool(string json, string key, out bool value)
    {
        value = false;
        try
        {
            var pattern = $"\"{Regex.Escape(key)}\"\\s*:\\s*(true|false)";
            var m = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
            if (m.Success && bool.TryParse(m.Groups[1].Value, out value))
            {
                return true;
            }
        }
        catch { }
        return false;
    }

    // DTO class（使用非 nullable 類型 + 額外 flag 標示是否原 JSON 有提供）
    [Serializable]
    private class ItemJsonDTO
    {
        public string itemId;
        public string displayName;
        public string description;
        public string type;
        public string iconPath;

        // 用非 nullable 欄位並加 flag 判斷是否原 JSON 有該欄位
        public bool isStackable = false;
        public bool hasIsStackableField = false;

        public int maxStacks = 0;
        public bool hasMaxStacksField = false;

        // JsonUtility 無法自動告訴是否欄位存在，因此我們用 regex 補抓並在外面設 flag
    }
}
#endif
