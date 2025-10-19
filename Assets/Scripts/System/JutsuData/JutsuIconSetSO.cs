using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "JutsuIconSet", menuName = "Jutsu/Jutsu Icon Set", order = 11)]
public class JutsuIconSetSO : ScriptableObject
{
    [Header("忍術 ID (需與 JutsuDataSO.jutsuId 對應)")]
    [FormerlySerializedAs("jutsuId")]
    public string JutsuId;

    [Header("基礎圖示 (無等級字樣)")]
    [FormerlySerializedAs("baseIcon")]
    public Sprite BaseIcon;

    [Header("等級對應圖示 (index 0 = Lv1, index 4 = Lv5)")]
    [FormerlySerializedAs("icons")]
    public Sprite[] Icons = new Sprite[5];

    // --- 兼容舊程式碼（如果別處還用小寫欄位名稱） ---
    // 提供唯讀屬性讓原本用小寫名稱的程式也能存取到資料
    public string jutsuId => JutsuId;
    public Sprite baseIcon => BaseIcon;
    public Sprite[] icons => Icons;

    /// <summary>
    /// 根據等級取得對應的圖示 (level = 1~5)
    /// showLevel = true 會回傳對應等級圖示 (若該等級圖示為 null 則 fallback 到 baseIcon)
    /// showLevel = false 會回傳 baseIcon（無等級字樣）
    /// </summary>
    public Sprite GetIconByLevel(int level, bool showLevel)
    {
        // 如果不顯示等級，直接回傳 baseIcon（可能為 null）
        if (!showLevel)
            return BaseIcon;

        // 若沒有等級圖示資料，就 fallback 回 baseIcon
        if (Icons == null || Icons.Length == 0)
            return BaseIcon;

        int index = Mathf.Clamp(level - 1, 0, Icons.Length - 1);

        // 若指定等級沒有圖示，回傳 baseIcon 作為後備
        return Icons[index] != null ? Icons[index] : BaseIcon;
    }

    /// <summary>
    /// 預設行為：顯示等級圖示
    /// </summary>
    public Sprite GetIconByLevel(int level)
    {
        return GetIconByLevel(level, true);
    }
}
