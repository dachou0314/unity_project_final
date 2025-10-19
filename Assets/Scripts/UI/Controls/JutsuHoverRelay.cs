using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class JutsuHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("識別資料")]
    public string id; // 唯一ID（由 AvailableJutsuPanelController 指派）

    [Header("Glow 管理器（自動尋找）")]
    public GlowManager manager;

    private GameObject glowObject;
    private bool isRegistered = false;

    void OnEnable()
    {
        if (manager == null)
            manager = FindObjectOfType<GlowManager>();

        // 嘗試找到子物件 "JutsuImage_Glow"
        glowObject = transform.Find("JutsuImage_Glow")?.gameObject;

        TryRegister();
    }

    void Start()
    {
        // 保險再註冊一次（有時 Start 時機較晚）
        TryRegister();
    }

    private void TryRegister()
    {
        if (isRegistered) return;
        if (manager == null || glowObject == null) return;

        manager.AddDynamicTarget(id, glowObject);
        isRegistered = true;
    }

    // 滑鼠移入 → 亮起並開始呼吸燈
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (manager != null)
        {
            manager.OnEnter(id);
        }
    }

    // 滑鼠移出 → 停止呼吸燈並淡出
    public void OnPointerExit(PointerEventData eventData)
    {
        if (manager != null)
        {
            manager.OnExit(id);
        }
    }

    // 讓 DraggableJutsu 呼叫，用於拖曳中維持亮度
    public void KeepGlowActive()
    {
        if (manager != null)
        {
            manager.KeepGlow(id);
        }
    }
}
