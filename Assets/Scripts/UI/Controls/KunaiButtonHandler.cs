using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;  // ✅ 為了使用 TextMeshProUGUI

public class KunaiButtonHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public GameObject glowGroup;
    private Coroutine flickerCoroutine;

    public AudioSource hoverAudioSource;  // 滑過音效來源
    public AudioSource clickAudioSource;  // 點擊音效來源

    public string sceneToLoad; // 若設定這個，就在點擊後切場景

    [TextArea]
    public string tooltipMessage; // ✅ 提示訊息內容
    public TextMeshProUGUI tooltipTextTarget; // ✅ 連接提示顯示欄位

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (glowGroup != null)
        {
            glowGroup.SetActive(true);
            flickerCoroutine = StartCoroutine(FlickerGlow());
        }

        if (hoverAudioSource != null)
            hoverAudioSource.Play();

        // ✅ 顯示提示訊息
        if (tooltipTextTarget != null)
            tooltipTextTarget.text = tooltipMessage;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideGlowEffect();

        // ✅ 清除提示訊息
        if (tooltipTextTarget != null)
            tooltipTextTarget.text = "";
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        HideGlowEffect();

        // ✅ 清除提示訊息
        if (tooltipTextTarget != null)
            tooltipTextTarget.text = "";

        if (clickAudioSource != null)
        {
            clickAudioSource.Play();
            float delay = clickAudioSource.clip.length;
            if (!string.IsNullOrEmpty(sceneToLoad))
                StartCoroutine(DelayedSceneLoad(delay));
        }
        else
        {
            if (!string.IsNullOrEmpty(sceneToLoad))
                SceneManager.LoadScene(sceneToLoad);
        }
    }


    private void HideGlowEffect()
    {
        if (glowGroup != null)
            glowGroup.SetActive(false);

        if (flickerCoroutine != null)
        {
            StopCoroutine(flickerCoroutine);
            flickerCoroutine = null;
        }
    }

    private IEnumerator DelayedSceneLoad(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(sceneToLoad);
    }

    private IEnumerator FlickerGlow()
    {
        Image[] images = glowGroup.GetComponentsInChildren<Image>(true);

        float alpha = 0.5f;
        float speed = 1f;
        bool increasing = true;

        while (true)
        {
            if (increasing)
                alpha += Time.deltaTime * speed;
            else
                alpha -= Time.deltaTime * speed;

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
