using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 小圖示 UI 控制器：綁在每個可顯示忍術圖示的 UI 物件上（通常是 prefab 的 Image 上）
/// 支援：透過 id 從 Resources 載入 sprite，或直接傳入 sprite。
/// </summary>
[RequireComponent(typeof(Image))]
public class JutsuIconUI : MonoBehaviour
{
    [Header("Data")]
    [Tooltip("忍術 ID（若用 ID 初始化則填）")]
    public string jutsuId;

    [Header("References")]
    [Tooltip("用來顯示圖示的 Image（Inspector 指派或自動取得）")]
    public Image iconImage;

    [Tooltip("若需要拖曳，可指定一個 draggable prefab")]
    public GameObject draggablePrefab;

    [Tooltip("可選：如果 prefab 上已有 hover 處理，指向該 component")]
    public MonoBehaviour hoverComponent; // 不用強型別以避免編譯依賴問題

    [Header("Resources 設定")]
    [Tooltip("從 Resources/JutsuIcons/{id} 讀取，若留空則改用 Inspector 指派 sprite")]
    public string resourcesSubfolder = "JutsuIcons";

    void Reset()
    {
        iconImage = GetComponent<Image>();
    }

    void Awake()
    {
        if (iconImage == null)
            iconImage = GetComponent<Image>();
    }

    /// <summary>
    /// 以忍術 id 初始化（會嘗試從 Resources 加載 sprite）
    /// </summary>
    public void Init(string id)
    {
        jutsuId = id;
        if (string.IsNullOrEmpty(id))
            return;

        Sprite sp = Resources.Load<Sprite>($"{resourcesSubfolder}/{id}");
        if (sp != null)
        {
            SetIconSprite(sp);
        }
        else
        {
            Debug.LogWarning($"JutsuIconUI: 找不到 sprite for id '{id}' in Resources/{resourcesSubfolder}/");
        }

        TryAssignHoverId(id);
    }

    /// <summary>
    /// 直接以 sprite 初始化（例如從 ScriptableObject 拿到 sprite）
    /// </summary>
    public void Init(Sprite sprite, string id = null)
    {
        if (!string.IsNullOrEmpty(id))
            jutsuId = id;

        SetIconSprite(sprite);
        TryAssignHoverId(jutsuId);
    }

    /// <summary>
    /// 設定圖示 sprite，保持 prefab 設定的 RectTransform 大小（不再使用 SetNativeSize）
    /// </summary>
    public void SetIconSprite(Sprite sprite)
    {
        if (iconImage == null)
        {
            Debug.LogWarning("JutsuIconUI: iconImage is null.");
            return;
        }

        iconImage.sprite = sprite;
        iconImage.preserveAspect = true; // ✅ 維持比例但不改大小
    }

    /// <summary>
    /// 若 hover component 存在且有 jutsuId 欄位 (string)，嘗試設值
    /// </summary>
    void TryAssignHoverId(string id)
    {
        if (hoverComponent == null)
            return;

        var type = hoverComponent.GetType();
        var field = type.GetField("jutsuId");
        if (field != null && field.FieldType == typeof(string))
        {
            field.SetValue(hoverComponent, id);
            return;
        }

        var prop = type.GetProperty("jutsuId");
        if (prop != null && prop.PropertyType == typeof(string))
        {
            prop.SetValue(hoverComponent, id);
            return;
        }
    }
}
