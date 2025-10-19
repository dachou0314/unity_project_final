// CharacterJsonImporter.cs
// 放到 Assets/Editor/Importers/ 或 Assets/Editor/
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public class CharacterJsonImporter : EditorWindow
{
    // 可視需要修改這兩個路徑
    private const string JSON_FOLDER = "Assets/Editor/Import/Character";
    private const string OUTPUT_ASSET_FOLDER = "Assets/Resources/Character"; // 會放 <id>.asset

    // UI fields
    private bool createMissingAssets = false;
    private Vector2 scrollPos;

    [MenuItem("Tools/Import/Import Characters (No Create)")]
    public static void ImportCharacters_NoCreateMenu()
    {
        ImportAll(jsonFolder: JSON_FOLDER, outputFolder: OUTPUT_ASSET_FOLDER, createMissing: false);
    }

    [MenuItem("Tools/Import/Import Characters (Create)")]
    public static void ImportCharacters_CreateMenu()
    {
        ImportAll(jsonFolder: JSON_FOLDER, outputFolder: OUTPUT_ASSET_FOLDER, createMissing: true);
    }

    [MenuItem("Tools/Import/Character JSON 匯入器 Window")]
    public static void ShowWindow()
    {
        GetWindow<CharacterJsonImporter>("Character JSON 匯入器");
    }

    private void OnGUI()
    {
        GUILayout.Label("Character JSON 匯入器", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("JSON 資料夾（可改程式內常數）", JSON_FOLDER);
        EditorGUILayout.LabelField("輸出 Asset 資料夾（可改程式內常數）", OUTPUT_ASSET_FOLDER);

        createMissingAssets = EditorGUILayout.Toggle("若找不到就建立 Asset (Create)", createMissingAssets);

        if (GUILayout.Button("匯入所有 JSON"))
        {
            ImportAll(JSON_FOLDER, OUTPUT_ASSET_FOLDER, createMissingAssets);
        }

        GUILayout.Space(8);
        GUILayout.Label("說明：", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("- Import Characters (No Create)：只更新已存在 .asset，找不到跳過。");
        EditorGUILayout.LabelField("- Import Characters (Create)：找不到就建立新的 CharacterDataSO asset。");
    }

    /// <summary>
    /// 核心批次匯入流程
    /// </summary>
    public static void ImportAll(string jsonFolder, string outputFolder, bool createMissing)
    {
        if (!Directory.Exists(jsonFolder))
        {
            Debug.LogError($"[CharacterJsonImporter] JSON 資料夾不存在：{jsonFolder}");
            return;
        }

        EnsureOutputFolderExists(outputFolder);

        string[] files = Directory.GetFiles(jsonFolder, "*.json", SearchOption.TopDirectoryOnly);
        var errors = new List<string>();
        var createdList = new List<string>();
        var updatedList = new List<string>();
        var skippedList = new List<string>();

        foreach (var file in files)
        {
            try
            {
                string raw = File.ReadAllText(file, Encoding.UTF8);
                // 去掉可能的 BOM 頭
                raw = raw.Trim('\uFEFF', '\u200B');

                var dto = JsonUtility.FromJson<SimpleCharacterDTO>(raw);

                // 容錯：若 json 解析後沒 id，嘗試 regex 抽取
                if (dto == null || string.IsNullOrEmpty(dto.characterId))
                {
                    var id = TryExtractString(raw, "characterId") ?? TryExtractString(raw, "id");
                    if (string.IsNullOrEmpty(id))
                    {
                        errors.Add($"{Path.GetFileName(file)} -> 無 characterId，跳過");
                        continue;
                    }
                    if (dto == null) dto = new SimpleCharacterDTO();
                    dto.characterId = id;
                    try { JsonUtility.FromJsonOverwrite(raw, dto); } catch { /* ignore */ }
                }

                string outPath = $"{outputFolder}/{dto.characterId}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<CharacterDataSO>(outPath);
                CharacterDataSO so = existing;

                if (so == null)
                {
                    if (!createMissing)
                    {
                        skippedList.Add(dto.characterId);
                        errors.Add($"{Path.GetFileName(file)} -> 找不到 asset 且為 No-Create 模式 ({dto.characterId})");
                        continue;
                    }

                    // 建立新的 SO
                    so = ScriptableObject.CreateInstance<CharacterDataSO>();
                    so.characterId = dto.characterId;
                    // 初始化避免 null
                    so.availableJutsuIds = new List<string>();
                    so.availableTalentIds = new List<string>();
                    AssetDatabase.CreateAsset(so, outPath);
                    createdList.Add(dto.characterId);
                    Debug.Log($"[CharacterJsonImporter] 建立新的 CharacterDataSO: {outPath}");
                }

                // 寫入欄位（僅寫入 JSON 明確提供的欄位）
                bool changed = false;

                if (!string.IsNullOrEmpty(dto.displayName) && so.displayName != dto.displayName)
                {
                    so.displayName = dto.displayName;
                    changed = true;
                }

                if (!string.IsNullOrEmpty(dto.designNotes) && so.designNotes != dto.designNotes)
                {
                    so.designNotes = dto.designNotes;
                    changed = true;
                }

                if (dto.defaultEquipSlotCount != 0 && so.defaultEquipSlotCount != dto.defaultEquipSlotCount)
                {
                    so.defaultEquipSlotCount = dto.defaultEquipSlotCount;
                    changed = true;
                }

                // portrait 支援兩種：AssetPath 或 Resources path — 只有在 JSON 明確指定時才嘗試覆寫
                if (!string.IsNullOrEmpty(dto.portrait))
                {
                    Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(dto.portrait);
                    if (spr == null)
                    {
                        // 嘗試 Resources.Load（刪除可能的 Assets/Resources/ 前置路徑與副檔名）
                        string resPath = dto.portrait;
                        if (resPath.StartsWith("Assets/Resources/")) resPath = resPath.Substring("Assets/Resources/".Length);
                        resPath = Path.ChangeExtension(resPath, null);
                        spr = Resources.Load<Sprite>(resPath);
                    }

                    if (spr != null && so.portrait != spr)
                    {
                        so.portrait = spr;
                        changed = true;
                    }
                    else if (spr == null)
                    {
                        Debug.LogWarning($"[CharacterJsonImporter] {dto.characterId} portrait 找不到 (path:{dto.portrait}). 請檢查 Asset 路徑或 Resources 路徑。");
                    }
                }

                // baseStats：只有 JSON 有該 object 時才覆寫對應值
                if (dto.baseStats != null)
                {
                    var s = so.baseStats;
                    if (s.maxHp != dto.baseStats.maxHp) { s.maxHp = dto.baseStats.maxHp; changed = true; }
                    if (s.attack != dto.baseStats.attack) { s.attack = dto.baseStats.attack; changed = true; }
                    if (s.defense != dto.baseStats.defense) { s.defense = dto.baseStats.defense; changed = true; }
                    if (s.maxChakra != dto.baseStats.maxChakra) { s.maxChakra = dto.baseStats.maxChakra; changed = true; }
                    if (Math.Abs(s.chakraRegenPerTurn - dto.baseStats.chakraRegenPerTurn) > 0.0001f) { s.chakraRegenPerTurn = dto.baseStats.chakraRegenPerTurn; changed = true; }
                    so.baseStats = s;
                }

                // lists：僅在 JSON 有提供才覆寫（避免把現存 list 清空）
                if (dto.availableJutsuIds != null)
                {
                    // 若要保留現有並合併，可改為 union。這裡直接覆寫為 JSON 所定義（較直觀）
                    so.availableJutsuIds = new List<string>(dto.availableJutsuIds);
                    changed = true;
                }

                if (dto.availableTalentIds != null)
                {
                    so.availableTalentIds = new List<string>(dto.availableTalentIds);
                    changed = true;
                }

                // 反射寫入可選欄位（若 SO 有這些欄位才寫）
                TryReflectiveAssign(so, "startingJutsu", dto.startingJutsu);
                TryReflectiveAssign(so, "startingItems", dto.startingItems);
                TryReflectiveAssign(so, "startingTalents", dto.startingTalents);
                TryReflectiveAssign(so, "defaultPassiveModifiers", dto.defaultPassiveModifiers);
                TryReflectiveAssign(so, "jutsuInventory", dto.jutsuInventory);

                if (changed)
                {
                    EditorUtility.SetDirty(so);
                    updatedList.Add(dto.characterId);
                }
                else
                {
                    // 未修改，但仍視為已處理
                }
            }
            catch (Exception ex)
            {
                errors.Add($"{Path.GetFileName(file)} -> Exception: {ex.Message}");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Log summary
        Debug.Log($"[CharacterJsonImporter] 匯入完成: 新建={createdList.Count}, 更新={updatedList.Count}, 跳過={skippedList.Count}, 錯誤={errors.Count}");
        if (createdList.Any()) Debug.Log($"[CharacterJsonImporter] 建立: {string.Join(", ", createdList)}");
        if (updatedList.Any()) Debug.Log($"[CharacterJsonImporter] 更新: {string.Join(", ", updatedList)}");
        if (skippedList.Any()) Debug.LogWarning($"[CharacterJsonImporter] 跳過 (NoCreate 模式): {string.Join(", ", skippedList)}");
        foreach (var e in errors) Debug.LogError("[CharacterJsonImporter] " + e);
    }

    private static void EnsureOutputFolderExists(string outputFolder)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(outputFolder))
        {
            // create nested folder
            string parent = Path.GetDirectoryName(outputFolder);
            string last = Path.GetFileName(outputFolder);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                AssetDatabase.CreateFolder("Assets/Resources", Path.GetFileName(parent));
            }
            if (!AssetDatabase.IsValidFolder(outputFolder))
            {
                AssetDatabase.CreateFolder(parent, last);
            }
        }
    }

    #region Helpers & DTOs

    private static string TryExtractString(string json, string key)
    {
        try
        {
            var m = System.Text.RegularExpressions.Regex.Match(json, $"\"{key}\"\\s*:\\s*\"([^\"]+)\"");
            if (m.Success) return m.Groups[1].Value;
        }
        catch { }
        return null;
    }

    /// <summary>
    /// 反射寫入：若 SO 有 field 或 property，嘗試將 JSON 的 value 轉換賦值
    /// 支援 List<T>, arrays, 以及直接 JsonUtility.FromJsonOverwrite 的 complex type
    /// </summary>
    private static void TryReflectiveAssign(object soObj, string fieldName, object value)
    {
        if (value == null) return;
        var t = soObj.GetType();
        var field = t.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
        if (field != null)
        {
            try
            {
                var converted = ConvertToTarget(value, field.FieldType);
                if (converted != null) field.SetValue(soObj, converted);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterJsonImporter] Reflective assign '{fieldName}' failed: {ex.Message}");
            }
            return;
        }

        var prop = t.GetProperty(fieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
        if (prop != null && prop.CanWrite)
        {
            try
            {
                var converted = ConvertToTarget(value, prop.PropertyType);
                if (converted != null) prop.SetValue(soObj, converted);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CharacterJsonImporter] Reflective assign prop '{fieldName}' failed: {ex.Message}");
            }
            return;
        }

        // 找不到欄位/屬性時靜默跳過（若需要可改為顯示 log）
    }

    private static object ConvertToTarget(object src, Type targetType)
    {
        if (src == null) return null;
        if (targetType.IsInstanceOfType(src)) return src;

        // List<T>
        if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(List<>))
        {
            var elemType = targetType.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(targetType);

            if (src is IList srcList)
            {
                foreach (var it in srcList)
                {
                    list.Add(ConvertSimpleTo(it, elemType));
                }
                return list;
            }

            // 如果 src 是單一值，嘗試包成一個元素
            list.Add(ConvertSimpleTo(src, elemType));
            return list;
        }

        // Array
        if (targetType.IsArray)
        {
            var elemType = targetType.GetElementType();
            if (src is IList srcList)
            {
                var arr = Array.CreateInstance(elemType, srcList.Count);
                for (int i = 0; i < srcList.Count; i++)
                {
                    arr.SetValue(ConvertSimpleTo(srcList[i], elemType), i);
                }
                return arr;
            }
        }

        // 嘗試用 JsonUtility 做覆寫轉換（當 src 是可以序列化的物件）
        try
        {
            string json = JsonUtility.ToJson(src);
            var instance = Activator.CreateInstance(targetType);
            JsonUtility.FromJsonOverwrite(json, instance);
            return instance;
        }
        catch { }

        // fallback simple convert
        return ConvertSimpleTo(src, targetType);
    }

    private static object ConvertSimpleTo(object value, Type targetType)
    {
        if (value == null) return null;

        // 若目標是 string
        if (targetType == typeof(string)) return value.ToString();

        // 若 source 是 long/double 等基本數字型別，嘗試轉型
        try
        {
            if (targetType == typeof(int)) return Convert.ToInt32(value);
            if (targetType == typeof(float)) return Convert.ToSingle(value);
            if (targetType == typeof(double)) return Convert.ToDouble(value);
            if (targetType == typeof(bool)) return Convert.ToBoolean(value);
            if (targetType.IsEnum)
            {
                // 嘗試用 string 轉 enum
                var s = value.ToString();
                try { return Enum.Parse(targetType, s); } catch { }
            }
        }
        catch { }

        // 最後嘗試 JsonUtility 轉換成 complex type
        try
        {
            string json = JsonUtility.ToJson(value);
            var inst = Activator.CreateInstance(targetType);
            JsonUtility.FromJsonOverwrite(json, inst);
            return inst;
        }
        catch { }

        return null;
    }

    // 簡化 DTO，對應你提供的 JSON 結構
    [Serializable]
    private class SimpleCharacterDTO
    {
        public string characterId;
        public string displayName;
        public string portrait;
        public string designNotes;
        public BaseStatsDTO baseStats;
        public int defaultEquipSlotCount;
        public List<string> availableJutsuIds;
        public List<string> availableTalentIds;
        public List<SimpleJutsuStarter> startingJutsu;
        public List<SimpleItemStack> startingItems;
        public List<SimpleTalentStarter> startingTalents;
        public List<SimplePassiveMod> defaultPassiveModifiers;
        public List<string> jutsuInventory;
    }

    [Serializable] private class BaseStatsDTO { public int maxHp; public int attack; public int defense; public int maxChakra; public float chakraRegenPerTurn; }
    [Serializable] private class SimpleJutsuStarter { public string jutsuId; public int startLevel; }
    [Serializable] private class SimpleItemStack { public string itemId; public int count; }
    [Serializable] private class SimpleTalentStarter { public string talentId; public int level; }
    [Serializable] private class SimplePassiveMod { public string key; public float value; public string source; }

    #endregion
}
