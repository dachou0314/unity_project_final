using UnityEngine;

namespace JutsuSystem
{
    [CreateAssetMenu(fileName = "ItemData", menuName = "Item/Item Data", order = 210)]
    public class ItemDataSO : ScriptableObject
    {
        [Header("道具識別 (用於判定)")]
        [Tooltip("唯一 ID，用於程式判斷 (範例: chakra_knife, item_1)")]
        public string itemId;

        [Tooltip("編輯器顯示名稱")]
        public string displayName;

        [TextArea(2, 4)]
        public string description;

        [Tooltip("道具圖示 (選填)")]
        public Sprite icon;

        [Header("其他 (選填)")]
        [Tooltip("是否可堆疊")]
        public bool isStackable = false;
        [Tooltip("若可堆疊，最大堆疊數")]
        public int maxStacks = 1;
    }
}
