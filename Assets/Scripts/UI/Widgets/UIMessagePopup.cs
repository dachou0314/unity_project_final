using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIMessagePopup : MonoBehaviour
{
    // ✅ 單例實例
    public static UIMessagePopup Instance { get; private set; }

    [Header("UI 元件")]
    public CanvasGroup PopupCanvas;
    public TextMeshProUGUI MessageText;

    private Coroutine currentRoutine;

    private void Awake()
    {
        // 保留唯一實例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (PopupCanvas != null)
            PopupCanvas.alpha = 0;
    }

    // ✅ 改為實例方法（不再是 static）
    public void Show(string message, float duration = 2f)
    {
        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        currentRoutine = StartCoroutine(ShowMessageRoutine(message, duration));
    }

    private IEnumerator ShowMessageRoutine(string message, float duration)
    {
        if (MessageText != null)
            MessageText.text = message;

        if (PopupCanvas == null)
            yield break;

        // 淡入
        PopupCanvas.alpha = 0;
        float fadeInTime = 0.3f;
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            PopupCanvas.alpha = Mathf.Lerp(0, 1, t / fadeInTime);
            yield return null;
        }

        yield return new WaitForSeconds(duration);

        // 淡出
        float fadeOutTime = 0.5f;
        t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            PopupCanvas.alpha = Mathf.Lerp(1, 0, t / fadeOutTime);
            yield return null;
        }
        PopupCanvas.alpha = 0;

    }
}
