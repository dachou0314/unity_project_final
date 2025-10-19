using UnityEngine;
using UnityEngine.EventSystems;

public class FunctionButtonHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string buttonName;
    public FunctionButtonManager buttonManager;

    public void OnPointerEnter(PointerEventData eventData)
    {
        buttonManager.OnButtonEnter(buttonName);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        buttonManager.OnButtonExit(buttonName);
    }
}
