using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DG.Tweening;

public class FunctionButtonManager : MonoBehaviour
{
    [System.Serializable]
    public class FunctionButtonInfo
    {
        public string buttonName;
        public GameObject glowImage;
        [TextArea(2, 3)]
        public string description;

        [HideInInspector] public CanvasGroup glowCanvasGroup;
        [HideInInspector] public Tween glowTween;
    }

    public List<FunctionButtonInfo> buttons;
    public DescriptionBoxController descriptionBox;

    void Start()
    {
        foreach (var btn in buttons)
        {
            if (btn.glowImage != null)
            {
                // 確保 Glow 有 CanvasGroup
                btn.glowCanvasGroup = btn.glowImage.GetComponent<CanvasGroup>();
                if (btn.glowCanvasGroup == null)
                    btn.glowCanvasGroup = btn.glowImage.AddComponent<CanvasGroup>();

                btn.glowCanvasGroup.alpha = 0f;
                btn.glowImage.SetActive(false);
            }
        }
    }

    public void OnButtonEnter(string buttonName)
    {
        foreach (var btn in buttons)
        {
            if (btn.buttonName == buttonName && btn.glowImage != null)
            {
                btn.glowImage.SetActive(true);
                btn.glowTween?.Kill();

                // 呼吸燈效果（Alpha 在 0.2 ~ 1.0 循環）
                btn.glowTween = btn.glowCanvasGroup.DOFade(1f, 0.8f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);

                if (descriptionBox != null)
                    descriptionBox.ShowDescription(btn.description);
            }
        }
    }

    public void OnButtonExit(string buttonName)
    {
        foreach (var btn in buttons)
        {
            if (btn.buttonName == buttonName && btn.glowImage != null)
            {
                btn.glowTween?.Kill();
                btn.glowCanvasGroup.DOFade(0f, 0.2f).OnComplete(() =>
                {
                    btn.glowImage.SetActive(false);
                });

                if (descriptionBox != null)
                    descriptionBox.HideDescription();
            }
        }
    }
}
