using UnityEngine;
using UnityEngine.UI;

public class CameraFlipController : MonoBehaviour
{
    public RawImage webcamRawImage;  // 顯示攝影機畫面的 RawImage
    public Toggle flipToggle;        // 控制水平翻轉的 Toggle

    void Start()
    {
        // 監聽 Toggle 變化
        flipToggle.onValueChanged.AddListener(OnFlipToggleChanged);
    }

    void OnFlipToggleChanged(bool isOn)
    {
        if (webcamRawImage != null)
        {
            webcamRawImage.rectTransform.localScale = new Vector3(isOn ? -1 : 1, 1, 1);
        }
    }
}
