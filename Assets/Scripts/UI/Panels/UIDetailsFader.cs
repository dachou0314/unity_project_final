using UnityEngine;
using System.Collections;

public class UIDetailsFader : MonoBehaviour
{
    public CanvasGroup detailsGroup; // ©ì¦² UI_CharacterDetails ¶i¨Ó
    public float fadeDuration = 0.3f;

    private Coroutine currentFade;

    public void ShowDetails()
    {
        if (currentFade != null)
            StopCoroutine(currentFade);

        gameObject.SetActive(true);
        currentFade = StartCoroutine(FadeCanvasGroup(0f, 1f));
    }

    public void HideDetails()
    {
        if (currentFade != null)
            StopCoroutine(currentFade);

        currentFade = StartCoroutine(FadeCanvasGroup(1f, 0f, () => gameObject.SetActive(false)));
    }

    private IEnumerator FadeCanvasGroup(float from, float to, System.Action onComplete = null)
    {
        float time = 0f;
        detailsGroup.alpha = from;

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            detailsGroup.alpha = Mathf.Lerp(from, to, time / fadeDuration);
            yield return null;
        }

        detailsGroup.alpha = to;
        onComplete?.Invoke();
    }
}
