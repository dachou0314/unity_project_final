using UnityEngine;

public class CameraSettingManager : MonoBehaviour
{
    public static CameraSettingManager Instance;

    public bool isFlipped = false;
    public float zoom = 1f;
    public float moveX = 0f;
    public float moveY = 0f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 不銷毀物件，跨場景使用
        }
        else
        {
            Destroy(gameObject); // 防止重複建立
        }
    }
}
