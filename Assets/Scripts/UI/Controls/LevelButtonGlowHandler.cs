using UnityEngine;
using UnityEngine.EventSystems;

public class LevelButtonGlowHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private GameObject glowEffect;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (glowEffect != null)
            glowEffect.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (glowEffect != null)
            glowEffect.SetActive(false);
    }
}
