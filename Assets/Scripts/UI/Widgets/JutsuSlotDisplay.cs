using UnityEngine;
using UnityEngine.UI;

public class JutsuSlotDisplay : MonoBehaviour
{
    [Header("Lv 圖片元件")]
    public Image levelImage;  // 拖入等級圖片的 Image（如 Lv1）

    [Header("五個等級對應圖片")]
    public Sprite[] levelSprites;  // 元素順序：Lv1 ~ Lv5

    [Header("目前等級")]
    [Range(1, 5)]
    public int currentLevel = 1;

    // 📌 參考：所在的裝備格
    private EquippedSlotHandler parentSlot;

    private void Awake()
    {
        parentSlot = GetComponentInParent<EquippedSlotHandler>();
    }

    // ===============================
    // 🔹 初始化顯示（從角色資料同步）
    // ===============================
    public void InitializeLevel(int savedLevel)
    {
        currentLevel = Mathf.Clamp(savedLevel, 1, 5);
        UpdateLevelDisplay();
    }

    // ===============================
    // 🔹 設定等級（外部可呼叫）
    // ===============================
    public void SetLevel(int newLevel)
    {
        currentLevel = Mathf.Clamp(newLevel, 1, 5);
        UpdateLevelDisplay();
        SendLevelUpdate();
    }

    // ===============================
    // 🔹 更新圖片顯示
    // ===============================
    private void UpdateLevelDisplay()
    {
        if (levelSprites != null && levelSprites.Length >= currentLevel)
        {
            levelImage.sprite = levelSprites[currentLevel - 1];
        }
        else
        {
            Debug.LogWarning($"⚠️ 等級圖片未設定或索引錯誤！（currentLevel={currentLevel}）");
        }
    }

    // ===============================
    // 🔺 上升等級按鈕
    // ===============================
    public void OnClick_LevelUp()
    {
        if (currentLevel < 5)
        {
            currentLevel++;
            UpdateLevelDisplay();
            SendLevelUpdate();
        }
    }

    // ===============================
    // 🔻 下降等級按鈕
    // ===============================
    public void OnClick_LevelDown()
    {
        if (currentLevel > 1)
        {
            currentLevel--;
            UpdateLevelDisplay();
            SendLevelUpdate();
        }
    }

    // ===============================
    // 🧠 傳遞等級資料給上層格子與角色資料庫
    // ===============================
    private void SendLevelUpdate()
    {
        if (parentSlot == null)
        {
            Debug.LogWarning("⚠️ 無法找到父層 EquippedSlotHandler，等級未回傳！");
            return;
        }

        parentSlot.UpdateEquippedJutsuLevel(currentLevel);

        // 嘗試更新 SlotIcon_Get 內的 DraggableJutsu
        DraggableJutsu draggable = parentSlot.GetComponentInChildren<DraggableJutsu>();
        if (draggable != null && !string.IsNullOrEmpty(draggable.jutsuId))
        {
            draggable.jutsuLevel = currentLevel;
        }

        Debug.Log($"🟢 已更新格子 {parentSlot.name} 的忍術等級為 Lv.{currentLevel}");
    }

    // ===============================
    // 🔹 初始化：確保一開始顯示正確等級
    // ===============================
    private void Start()
    {
        if (parentSlot != null)
        {
            // 若角色資料已同步回 Slot，則依照 EquippedLevel 顯示
            InitializeLevel(parentSlot.EquippedLevel);
        }
        else
        {
            UpdateLevelDisplay();
        }
    }
}
