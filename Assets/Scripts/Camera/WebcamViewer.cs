using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class WebcamViewer : MonoBehaviour
{
    [Header("基本設定")]
    public RawImage webcamDisplay;

    [Header("畫面翻轉控制")]
    public bool isFlipped = false;

    [Header("畫面縮放控制")]
    public Slider zoomSlider;
    public TextMeshProUGUI zoomValueText;
    public Vector2 baseSize = new Vector2(800, 800);
    public float minZoom = 0.5f;
    public float maxZoom = 2.0f;

    [Header("畫面平移控制")]
    public Slider moveX_Slider;
    public TextMeshProUGUI moveX_ValueText;
    public Slider moveY_Slider;
    public TextMeshProUGUI moveY_ValueText;

    [Header("延遲設定")]
    public float startupDelay = 2f;

    private float currentZoom = 1.0f;
    private float normalizedOffsetX = 0f;
    private float normalizedOffsetY = 0f;

    private bool isTextureReady = false;

    void Start()
    {
        if (CameraSettingManager.Instance != null)
        {
            isFlipped = CameraSettingManager.Instance.isFlipped;
            currentZoom = CameraSettingManager.Instance.zoom;
            normalizedOffsetX = CameraSettingManager.Instance.moveX;
            normalizedOffsetY = CameraSettingManager.Instance.moveY;
        }

        InitZoomSlider();
        InitMoveXSlider();
        InitMoveYSlider();

        // ✅ 初始化顯示為整數
        if (zoomValueText != null)
            zoomValueText.text = Mathf.RoundToInt(currentZoom * 100f).ToString();
        if (moveX_ValueText != null)
            moveX_ValueText.text = Mathf.RoundToInt(normalizedOffsetX * 100f).ToString();
        if (moveY_ValueText != null)
            moveY_ValueText.text = Mathf.RoundToInt(normalizedOffsetY * 100f).ToString();

        if (webcamDisplay != null && CameraSettingManager.Instance != null)
        {
            float x = CameraSettingManager.Instance.isFlipped ? -1f : 1f;
            webcamDisplay.rectTransform.localScale = new Vector3(x, 1f, 1f);
        }

        StartCoroutine(InitWebcamDelayed());
    }

    IEnumerator InitWebcamDelayed()
    {
        yield return new WaitForSeconds(startupDelay);

        if (webcamDisplay != null && WebcamManager.Instance != null)
        {
            var tex = WebcamManager.Instance.GetWebcamTexture();
            if (tex != null && !tex.isPlaying)
                tex.Play();

            webcamDisplay.texture = tex;
            isTextureReady = true;

            ApplyFlip();
            ApplyAllSettings();
        }
    }

    void InitZoomSlider()
    {
        if (zoomSlider != null)
        {
            zoomSlider.minValue = minZoom;
            zoomSlider.maxValue = maxZoom;
            zoomSlider.SetValueWithoutNotify(currentZoom);
            zoomSlider.onValueChanged.AddListener(UpdateZoom);
        }
    }

    void InitMoveXSlider()
    {
        if (moveX_Slider != null)
        {
            moveX_Slider.minValue = -1f;
            moveX_Slider.maxValue = 1f;
            moveX_Slider.SetValueWithoutNotify(normalizedOffsetX);
            moveX_Slider.onValueChanged.AddListener(UpdateMoveX);
        }
    }

    void InitMoveYSlider()
    {
        if (moveY_Slider != null)
        {
            moveY_Slider.minValue = -1f;
            moveY_Slider.maxValue = 1f;
            moveY_Slider.SetValueWithoutNotify(normalizedOffsetY);
            moveY_Slider.onValueChanged.AddListener(UpdateMoveY);
        }
    }

    public void SetFlip(bool flip)
    {
        isFlipped = flip;
        ApplyFlip();

        if (CameraSettingManager.Instance != null)
            CameraSettingManager.Instance.isFlipped = isFlipped;
    }

    void ApplyFlip()
    {
        if (webcamDisplay != null)
        {
            float flipX = isFlipped ? -1f : 1f;
            webcamDisplay.rectTransform.localScale = new Vector3(flipX, 1f, 1f);
        }
    }

    public void UpdateZoom(float value)
    {
        currentZoom = Mathf.Max(value, minZoom);
        UpdateUVRect();

        if (zoomValueText != null)
            zoomValueText.text = Mathf.RoundToInt(currentZoom * 100f).ToString();

        if (CameraSettingManager.Instance != null)
            CameraSettingManager.Instance.zoom = currentZoom;
    }

    public void UpdateMoveX(float normalizedOffset)
    {
        normalizedOffsetX = Mathf.Clamp(normalizedOffset, -1f, 1f);
        UpdateUVRect();

        if (moveX_ValueText != null)
            moveX_ValueText.text = Mathf.RoundToInt(normalizedOffsetX * 100f).ToString();

        if (CameraSettingManager.Instance != null)
            CameraSettingManager.Instance.moveX = normalizedOffsetX;
    }

    public void UpdateMoveY(float normalizedOffset)
    {
        normalizedOffsetY = Mathf.Clamp(normalizedOffset, -1f, 1f);
        UpdateUVRect();

        if (moveY_ValueText != null)
            moveY_ValueText.text = Mathf.RoundToInt(normalizedOffsetY * 100f).ToString();

        if (CameraSettingManager.Instance != null)
            CameraSettingManager.Instance.moveY = normalizedOffsetY;
    }

    void ApplyAllSettings()
    {
        UpdateZoom(currentZoom);
        UpdateMoveX(normalizedOffsetX);
        UpdateMoveY(normalizedOffsetY);
        ApplyFlip();
    }

    void UpdateUVRect()
    {
        if (webcamDisplay == null || webcamDisplay.texture == null || !isTextureReady)
            return;

        float size = 1f / currentZoom;

        float limit = (1f - size) / 2f;
        float offsetX = limit * normalizedOffsetX;
        float offsetY = limit * normalizedOffsetY;

        float uvX = 0.5f - size / 2f + offsetX;
        float uvY = 0.5f - size / 2f + offsetY;

        uvX = Mathf.Clamp(uvX, 0f, 1f - size);
        uvY = Mathf.Clamp(uvY, 0f, 1f - size);

        webcamDisplay.uvRect = new Rect(uvX, uvY, size, size);
    }

    void Update()
    {
        if (CameraSettingManager.Instance != null)
            CameraSettingManager.Instance.isFlipped = isFlipped;
    }
}
