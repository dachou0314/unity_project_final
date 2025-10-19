using UnityEngine;
using UnityEngine.UI;

public class LoadingShurikenAnimator : MonoBehaviour
{
    public Sprite[] shurikenSprites; // 這裡必須是 public

    public float interval = 0.5f;

    private Image imageComponent;
    private int currentIndex = 0;
    private float timer = 0f;

    void Start()
    {
        imageComponent = GetComponent<Image>();
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            currentIndex = (currentIndex + 1) % shurikenSprites.Length;
            imageComponent.sprite = shurikenSprites[currentIndex];
        }
    }
}
