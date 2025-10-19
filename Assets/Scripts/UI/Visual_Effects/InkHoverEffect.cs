using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public class InkHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("紅色筆刷選取圈（Image）")]
    public Image selectEffectImage;

    [Header("角色名稱 UI 組件（需掛上 CanvasGroup）")]
    public CanvasGroup nameBGGroup;
    public CanvasGroup nameTextLeftGroup;
    public CanvasGroup nameTextRightGroup;
    public CanvasGroup nameEffectGroup;

    private Coroutine currentCoroutine;
    private Coroutine nameCoroutine;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectEffectImage != null)
        {
            selectEffectImage.gameObject.SetActive(true);
            StartFillAnimation(true);
        }

        if (nameCoroutine != null)
            StopCoroutine(nameCoroutine);
        nameCoroutine = StartCoroutine(ShowNameSequence());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (selectEffectImage != null)
        {
            StartFillAnimation(false);
        }

        if (nameCoroutine != null)
            StopCoroutine(nameCoroutine);
        HideAllNameUI(); // 快速關閉所有名稱相關 UI
    }

    private void StartFillAnimation(bool fillIn)
    {
        if (currentCoroutine != null)
            StopCoroutine(currentCoroutine);

        currentCoroutine = StartCoroutine(AnimateFill(fillIn));
    }

    private System.Collections.IEnumerator AnimateFill(bool fillIn)
    {
        float duration = 0.2f;
        float time = 0f;
        float start = fillIn ? 0f : 1f;
        float end = fillIn ? 1f : 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            float value = Mathf.Lerp(start, end, t);
            selectEffectImage.fillAmount = value;
            yield return null;
        }

        selectEffectImage.fillAmount = end;

        if (!fillIn)
            selectEffectImage.gameObject.SetActive(false);
    }

    private IEnumerator ShowNameSequence()
    {
        // 顯示物件 + 初始化透明度
        SetGroupVisible(nameBGGroup, true, 0f);
        SetGroupVisible(nameTextLeftGroup, true, 0f);
        SetGroupVisible(nameTextRightGroup, true, 0f);
        SetGroupVisible(nameEffectGroup, true, 0f);

        yield return StartCoroutine(FadeIn(nameBGGroup, 0.15f));
        yield return StartCoroutine(FadeIn(nameTextLeftGroup, 0.1f));
        yield return StartCoroutine(FadeIn(nameTextRightGroup, 0.1f));
        yield return StartCoroutine(FadeIn(nameEffectGroup, 0.15f));
    }

    private void HideAllNameUI()
    {
        nameBGGroup.alpha = 0f;
        nameBGGroup.gameObject.SetActive(false);

        nameTextLeftGroup.alpha = 0f;
        nameTextLeftGroup.gameObject.SetActive(false);

        nameTextRightGroup.alpha = 0f;
        nameTextRightGroup.gameObject.SetActive(false);

        nameEffectGroup.alpha = 0f;
        nameEffectGroup.gameObject.SetActive(false);
    }

    private IEnumerator FadeIn(CanvasGroup group, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            group.alpha = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }
        group.alpha = 1f;
    }

    private void SetGroupVisible(CanvasGroup group, bool active, float alpha)
    {
        group.gameObject.SetActive(active);
        group.alpha = alpha;
    }
}
