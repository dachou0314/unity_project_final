using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 管理所有 Jutsu Icon Set SO（把 SO 收成字典，提供 GetIcon(id, levelIndex)）
/// 可手動把 SO 拉入 inspector 的 iconSets，或啟用 autoLoadFromResources 從 Resources 資料夾載入。
/// </summary>
public class JutsuIconDatabase : MonoBehaviour
{
    [Header("Source (手動或自動載入)")]
    [Tooltip("你可以把所有 JutsuIconSetSO 手動拖到這裡 (優先使用此列表)")]
    public JutsuIconSetSO[] iconSets;

    [Tooltip("若 iconSets 為空，且啟用此選項，會從 Resources.LoadAll<JutsuIconSetSO>(resourcesFolder) 載入")]
    public bool autoLoadFromResources = true;

    [Tooltip("Resources 底下的資料夾名稱（例如：Assets/Resources/JutsuIcons -> 輸入 'JutsuIcons'）")]
    public string resourcesFolder = "JutsuIcons";

    // internal map
    private Dictionary<string, JutsuIconSetSO> _map;

    // singleton 方便其它程式直接呼叫
    public static JutsuIconDatabase Instance { get; private set; }

    void Awake()
    {
        // singleton 處理
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 可選
        }
        else if (Instance != this)
        {
            Debug.LogWarning("[JutsuIconDatabase] Duplicate instance found - destroying the new one.");
            Destroy(gameObject);
            return;
        }

        BuildMap();
    }

    private void BuildMap()
    {
        _map = new Dictionary<string, JutsuIconSetSO>();

        // 若沒有手動指定，就自動從 Resources 載入
        if ((iconSets == null || iconSets.Length == 0) && autoLoadFromResources)
        {
            var loaded = Resources.LoadAll<JutsuIconSetSO>(resourcesFolder);
            if (loaded != null && loaded.Length > 0)
            {
                iconSets = loaded;
                Debug.Log($"[JutsuIconDatabase] Auto-loaded {loaded.Length} JutsuIconSetSO from Resources/{resourcesFolder}");
            }
            else
            {
                Debug.LogWarning($"[JutsuIconDatabase] No JutsuIconSetSO found in Resources/{resourcesFolder}.");
            }
        }

        if (iconSets == null || iconSets.Length == 0)
        {
            Debug.LogWarning("[JutsuIconDatabase] iconSets is empty - database will be empty.");
            return;
        }

        int added = 0;
        foreach (var set in iconSets)
        {
            if (set == null) continue;
            var id = set.JutsuId;
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning($"[JutsuIconDatabase] Found JutsuIconSetSO with empty JutsuId (SO: {set.name}). Skipping.");
                continue;
            }

            if (_map.ContainsKey(id))
            {
                Debug.LogWarning($"[JutsuIconDatabase] Duplicate JutsuId '{id}' found (SO: {set.name}). Overwriting previous entry.");
                _map[id] = set;
            }
            else
            {
                _map.Add(id, set);
            }
            added++;
        }

        Debug.Log($"[JutsuIconDatabase] Built map with {added} entries.");
    }

    /// <summary>
    /// 取得指定忍術 id、等級索引的 sprite。
    /// 若 levelIndex <= 0，直接回傳 BaseIcon。
    /// 若沒有 BaseIcon，退回 Icons[0]。
    /// </summary>
    public Sprite GetIcon(string jutsuId, int levelIndex)
    {
        if (string.IsNullOrEmpty(jutsuId) || _map == null) return null;

        if (!_map.TryGetValue(jutsuId, out var set) || set == null)
            return null;

        // 🔹 levelIndex <= 0 → 直接使用 BaseIcon（不顯示等級）
        if (levelIndex <= 0)
        {
            if (set.BaseIcon != null)
                return set.BaseIcon;

            // BaseIcon 為空時 fallback 回第一張
            if (set.Icons != null && set.Icons.Length > 0)
                return set.Icons[0];
        }

        // 🔹 一般情況（Lv1~Lv5）
        if (set.Icons != null && set.Icons.Length > 0)
        {
            int idx = Mathf.Clamp(levelIndex - 1, 0, set.Icons.Length - 1);
            var sprite = set.Icons[idx];
            if (sprite != null)
                return sprite;
        }

        // 🔹 最後防線
        return set.BaseIcon;
    }

    /// <summary>
    /// 取得完整 SO
    /// </summary>
    public JutsuIconSetSO GetIconSet(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId) || _map == null) return null;
        _map.TryGetValue(jutsuId, out var set);
        return set;
    }
}
