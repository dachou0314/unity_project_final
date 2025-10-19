using UnityEngine;
using UnityEngine.UI;

public class CameraZoomController : MonoBehaviour
{
    public RectTransform rawImageRect; // 拖 RawImage 進來
    private float currentZoom = 100f;

    public void SetZoom(float value)
    {
        currentZoom = value;
        UpdateZoom(); // 每次滑桿變動時呼叫
    }

    void UpdateZoom()
    {
        if (rawImageRect != null)
        {
            float scale = currentZoom / 100f;
            rawImageRect.localScale = new Vector3(scale, scale, 1);
            Debug.Log("Zoom scale set to: " + rawImageRect.localScale);
        }
    }
}
