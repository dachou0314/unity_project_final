using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class SettingsTabController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("設定內容區塊（會被顯示/隱藏）")]
    public GameObject cameraSettingsContent;
    public GameObject musicSettingsContent;

    [Header("發光特效")]
    public GameObject cameraGlow;
    public GameObject musicGlow;

    [Header("音效")]
    public AudioSource hoverSound;
    public AudioSource clickSound;

    [Header("目前是攝影機模式？")]
    public bool isCameraTab = true;

    private Coroutine flickerCoroutine;
    private bool initialized = false;         // 防止 Start 時誤觸音效
    private bool isPointerInside = false;     // 點擊時避免重複播放 hover

    void Start()
    {
        // 只做初始化狀態設定，不播音效
        if (isCameraTab)
        {
            cameraSettingsContent.SetActive(true);
            musicSettingsContent.SetActive(false);
            cameraGlow.SetActive(true);
            musicGlow.SetActive(false);
        }
        else
        {
            cameraSettingsContent.SetActive(false);
            musicSettingsContent.SetActive(true);
            cameraGlow.SetActive(false);
            musicGlow.SetActive(true);
        }

        initialized = true; // 初始化完成
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!initialized) return;

        isPointerInside = true;

        GameObject glow = isCameraTab ? cameraGlow : musicGlow;
        if (glow != null)
        {
            glow.SetActive(true);
            flickerCoroutine = StartCoroutine(FlickerGlow(glow));
        }

        if (hoverSound != null)
            hoverSound.Play();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;
        StopGlow();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!initialized) return;

        StopGlow(); // 點擊會停止 hover 動畫

        if (clickSound != null)
            clickSound.Play();

        // 切換畫面內容與發光
        if (isCameraTab)
        {
            cameraSettingsContent.SetActive(true);
            musicSettingsContent.SetActive(false);
            cameraGlow.SetActive(true);
            musicGlow.SetActive(false);
        }
        else
        {
            cameraSettingsContent.SetActive(false);
            musicSettingsContent.SetActive(true);
            cameraGlow.SetActive(false);
            musicGlow.SetActive(true);
        }
    }

    void StopGlow()
    {
        GameObject glow = isCameraTab ? cameraGlow : musicGlow;
        if (glow != null) glow.SetActive(false);

        if (flickerCoroutine != null)
        {
            StopCoroutine(flickerCoroutine);
            flickerCoroutine = null;
        }
    }

    IEnumerator FlickerGlow(GameObject glowGroup)
    {
        Image[] images = glowGroup.GetComponentsInChildren<Image>(true);
        float alpha = 0.5f;
        float speed = 1f;
        bool increasing = true;

        while (true)
        {
            alpha += Time.deltaTime * speed * (increasing ? 1 : -1);
            alpha = Mathf.Clamp(alpha, 0.3f, 1f);
            if (alpha >= 1f) increasing = false;
            if (alpha <= 0.3f) increasing = true;

            foreach (Image img in images)
            {
                Color c = img.color;
                c.a = alpha;
                img.color = c;
            }

            yield return null;
        }
    }
}
