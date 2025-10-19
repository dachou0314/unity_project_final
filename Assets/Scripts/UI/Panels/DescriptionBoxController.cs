using UnityEngine;
using TMPro; // ✅ 引入 TextMeshPro 命名空間

public class DescriptionBoxController : MonoBehaviour
{
    [Header("說明文字元件")]
    public TextMeshProUGUI descriptionLabel; // ✅ 改為 TextMeshProUGUI 型別

    /// <summary>
    /// 顯示說明文字
    /// </summary>
    public void ShowDescription(string text)
    {
        if (descriptionLabel != null)
        {
            descriptionLabel.text = text;
            descriptionLabel.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("DescriptionBoxController：descriptionLabel 尚未連接！");
        }
    }

    /// <summary>
    /// 隱藏說明文字
    /// </summary>
    public void HideDescription()
    {
        if (descriptionLabel != null)
        {
            descriptionLabel.text = "";
            descriptionLabel.gameObject.SetActive(false);
        }
    }
}
