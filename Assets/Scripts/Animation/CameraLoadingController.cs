using UnityEngine;
using UnityEngine.UI;

public class CameraLoadingController : MonoBehaviour
{
    public GameObject loadingPanel;     // 指向 loading 畫面 (比如 LoadingShuriken)
    public RawImage cameraDisplay;      // 指向 RawImage (顯示攝影機畫面)

    void Update()
    {
        // 每一幀動態抓取 RawImage 上的 WebCamTexture
        WebCamTexture webcamTexture = cameraDisplay.texture as WebCamTexture;

        if (webcamTexture != null)
        {
            if (webcamTexture.didUpdateThisFrame)
            {
                loadingPanel.SetActive(false); // 成功有畫面更新，關掉 loading 畫面
                enabled = false; // 成功後停用自己，節省運算
            }
        }
    }
}
