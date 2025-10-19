using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ZoomSliderController : MonoBehaviour
{
    public Slider slider;              // 滑桿本體
    public TextMeshProUGUI valueText;  // 顯示數字的 Text（掛在 Handle 裡）

    void Start()
    {
        slider.onValueChanged.AddListener(UpdateDisplay);
        UpdateDisplay(slider.value);  // 啟動時同步顯示一次
    }

    void UpdateDisplay(float value)
    {
        int percentage = Mathf.RoundToInt(value * 100f);
        valueText.text = percentage.ToString();
    }
}
