using UnityEngine;
using UnityEngine.UI;

public class SwitchToggleController : MonoBehaviour
{
    public RectTransform maskBox;         // 滑動白色小框
    public Vector2 onPosition;            // 開啟狀態位置
    public Vector2 offPosition;           // 關閉狀態位置
    public bool isOn = false;             // 初始狀態（關閉）

    [Header("連結的 Webcam Viewer")]
    public WebcamViewer viewerTarget;     // ✅ 改為 WebcamViewer 控制者

    [Header("音效")]
    public AudioSource clickSound;

    private Vector2 targetPosition;

    void Start()
    {
        // ✅ 從記憶初始化狀態
        if (CameraSettingManager.Instance != null)
        {
            isOn = CameraSettingManager.Instance.isFlipped;
        }

        UpdateTargetPosition();

        // ✅ 呼叫 WebcamViewer 控制畫面翻轉
        if (viewerTarget != null)
        {
            viewerTarget.SetFlip(isOn);
        }
    }

    void Update()
    {
        if (maskBox != null)
        {
            maskBox.anchoredPosition = Vector2.Lerp(maskBox.anchoredPosition, targetPosition, Time.deltaTime * 10f);
        }
    }

    public void ToggleSwitch()
    {
        isOn = !isOn;
        UpdateTargetPosition();

        // ✅ 呼叫 WebcamViewer 套用翻轉與同步記憶
        if (viewerTarget != null)
        {
            viewerTarget.SetFlip(isOn);
        }

        if (clickSound != null)
        {
            clickSound.Play();
        }
    }

    void UpdateTargetPosition()
    {
        if (maskBox != null)
        {
            targetPosition = isOn ? onPosition : offPosition;
        }
    }
}
