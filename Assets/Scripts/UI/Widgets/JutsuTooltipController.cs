using System.Collections.Generic;
using System.Linq;
using JutsuSystem;
using TMPro;
using UnityEngine;

/// <summary>
/// 控制忍術 Tooltip 顯示：名稱 + 說明（依照來源自動切換）
/// </summary>
public class JutsuTooltipController : MonoBehaviour
{
    public static JutsuTooltipController Instance;

    [Header("UI 組件")]
    public GameObject tooltipRoot;           // Tooltip 根節點（始終啟用，不關閉）
    public TextMeshProUGUI tooltipTitle;     // 顯示忍術名稱
    public TextMeshProUGUI tooltipDesc;      // 顯示簡短描述

    [Header("資料快取")]
    private Dictionary<string, JutsuDataSO> jutsuLookup;
    private JutsuDataSO[] allJutsuData;

    [Header("設定")]
    public float fadeSpeed = 8f;
    public bool debugLogs = false;

    private string currentJutsuId = "";
    private int currentLevel = 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // 嘗試預載所有忍術資料
        if (allJutsuData == null || allJutsuData.Length == 0)
            allJutsuData = Resources.LoadAll<JutsuDataSO>("JutsuDatabase");

        jutsuLookup = new Dictionary<string, JutsuDataSO>();
        foreach (var j in allJutsuData)
        {
            if (j != null && !jutsuLookup.ContainsKey(j.jutsuId))
                jutsuLookup.Add(j.jutsuId, j);
        }

        if (tooltipRoot != null)
            tooltipRoot.SetActive(true); // Tooltip 永不關閉，僅更新內容
        if (tooltipTitle != null)
            tooltipTitle.text = "";
        if (tooltipDesc != null)
            tooltipDesc.text = "";

        if (debugLogs)
            Debug.Log($"[Tooltip] 初始化完成，共載入 {jutsuLookup.Count} 筆忍術資料");
    }

    // ===============================================================
    // 🟢 顯示：只有名稱（用於忍術欄）
    // ===============================================================
    public void ShowNameOnly(string jutsuId)
    {
        if (string.IsNullOrEmpty(jutsuId)) return;
        if (!jutsuLookup.TryGetValue(jutsuId, out var data))
        {
            if (debugLogs) Debug.LogWarning($"[Tooltip] 找不到 jutsuId：{jutsuId}");
            return;
        }

        currentJutsuId = jutsuId;
        currentLevel = 1;

        tooltipTitle.text = data.displayName;
        tooltipDesc.text = "";
        if (debugLogs) Debug.Log($"🟢 顯示名稱：{data.displayName}");
    }

    // ===============================================================
    // 🟢 顯示：名稱 + 短說明（用於裝備格）
    // ===============================================================
    public void ShowById(string jutsuId, int level)
    {
        if (string.IsNullOrEmpty(jutsuId)) return;

        if (!jutsuLookup.TryGetValue(jutsuId, out var data))
        {
            if (debugLogs) Debug.LogWarning($"[Tooltip] 找不到 jutsuId：{jutsuId}");
            return;
        }

        currentJutsuId = jutsuId;
        currentLevel = Mathf.Clamp(level, 1, 5);

        string levelShort = GetShortDescription(data, currentLevel);

        tooltipTitle.text = data.displayName;
        tooltipDesc.text = levelShort;

        if (debugLogs)
            Debug.Log($"📘 顯示忍術：{data.displayName}（Lv.{currentLevel}） => {levelShort}");
    }

    // ===============================================================
    // 🟣 更新目前顯示內容（用於升級時即時刷新）
    // ===============================================================
    public void RefreshCurrent()
    {
        if (string.IsNullOrEmpty(currentJutsuId)) return;
        ShowById(currentJutsuId, currentLevel);
    }

    // ===============================================================
    // 🔹 清空文字（不關閉底板）
    // ===============================================================
    public void Hide()
    {
        if (tooltipTitle != null) tooltipTitle.text = "";
        if (tooltipDesc != null) tooltipDesc.text = "";
    }

    // ===============================================================
    // 🔸 工具方法：取出對應等級的簡短說明（修正版）
    // ===============================================================
    private string GetShortDescription(JutsuDataSO data, int level)
    {
        if (data == null) return "";

        // ✅ 使用 JutsuDataSO 提供的介面方法（而非直接屬性）
        List<string> shortList = data.GetDisplayShortLevels();
        if (shortList != null && shortList.Count >= level)
        {
            return shortList[level - 1];
        }

        string fallback = data.GetDisplayShort(level);
        return !string.IsNullOrEmpty(fallback) ? fallback : "";
    }

    // ===============================================================
    // 🧪 除錯輔助：強制測試某忍術顯示
    // ===============================================================
    [ContextMenu("Test Display Tooltip")]
    private void TestDisplay()
    {
        if (jutsuLookup.Count > 0)
        {
            var first = jutsuLookup.Values.FirstOrDefault();
            if (first != null)
                ShowById(first.jutsuId, 1);
        }
    }
}
