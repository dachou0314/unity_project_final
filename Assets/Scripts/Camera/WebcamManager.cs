using UnityEngine;

public class WebcamManager : MonoBehaviour
{
    public static WebcamManager Instance;

    private WebCamTexture webcamTexture;

    [Header("自動啟動攝影機")]
    public bool autoStartOnAwake = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 保留物件

            if (webcamTexture == null)
            {
                webcamTexture = new WebCamTexture();
            }

            if (autoStartOnAwake)
            {
                StartWebcam(); // ✅ 主動播放
            }
        }
        else
        {
            Destroy(gameObject); // 避免重複
        }
    }

    void OnApplicationFocus(bool focus)
    {
        // ✅ 防止攝影機被系統暫停後無法恢復
        if (focus && webcamTexture != null && !webcamTexture.isPlaying)
        {
            webcamTexture.Play();
            Debug.Log("[WebcamManager] 恢復攝影機播放（OnFocus）");
        }
    }

    public void StartWebcam()
    {
        if (webcamTexture == null)
        {
            webcamTexture = new WebCamTexture();
        }

        if (!webcamTexture.isPlaying)
        {
            webcamTexture.Play();
            Debug.Log("[WebcamManager] 攝影機啟動");
        }
    }

    public void StopWebcam()
    {
        if (webcamTexture != null && webcamTexture.isPlaying)
        {
            webcamTexture.Stop();
            Debug.Log("[WebcamManager] 攝影機已關閉");
        }
    }

    public WebCamTexture GetWebcamTexture()
    {
        // ✅ 確保使用前都有 Play
        if (webcamTexture != null && !webcamTexture.isPlaying)
        {
            webcamTexture.Play();
        }
        return webcamTexture;
    }
}
