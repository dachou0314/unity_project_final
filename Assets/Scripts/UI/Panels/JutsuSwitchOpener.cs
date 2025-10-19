using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Reflection;

namespace UI.Panels
{
    // 掛在切換按鈕（或放在一個 UI Manager）上
    public class JutsuSwitchOpener : MonoBehaviour
    {
        [Header("UI (assign)")]
        [Tooltip("要顯示/隱藏的切換面板 (e.g. JutsuSwitchOverlay)")]
        public GameObject jutsuSwitchPanel;

        [Tooltip("可選：若你有 AvailableJutsuPanelController，可把它拖進來，開啟面板時會嘗試呼叫 Init/Show 第一頁")]
        public MonoBehaviour availableJutsuController; // optional

        [Header("UI Selection (optional)")]
        [Tooltip("開啟面板後要自動選取的按鈕或物件 (可避免鍵盤/手把焦點問題)")]
        public GameObject defaultSelectedOnOpen;

        [Tooltip("關閉面板後要自動選取的按鈕或物件 (回到前一個 UI 焦點)")]
        public GameObject defaultSelectedOnClose;

        [Header("Events (optional)")]
        public UnityEvent onOpen;
        public UnityEvent onClose;

        // 嘗試在 controller 上呼叫常見的初始化/顯示方法
        void CallInitOnController()
        {
            if (availableJutsuController == null) return;

            var type = availableJutsuController.GetType();
            string[] candidates = { "ShowPage", "Show", "Init", "Initialize", "Open", "Refresh", "LoadPage" };

            foreach (var name in candidates)
            {
                var method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method != null)
                {
                    var ps = method.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(int))
                        method.Invoke(availableJutsuController, new object[] { 0 });
                    else
                        method.Invoke(availableJutsuController, null);
                    return;
                }
            }
        }

        // Button 的 OnClick 指向這個方法 (或你在程式中直接呼叫)
        public void TogglePanel()
        {
            if (jutsuSwitchPanel == null)
            {
                Debug.LogWarning("[JutsuSwitchOpener] jutsuSwitchPanel 未指定");
                return;
            }

            bool willOpen = !jutsuSwitchPanel.activeSelf;
            jutsuSwitchPanel.SetActive(willOpen);

            if (willOpen)
                HandleOpen();
            else
                HandleClose();
        }

        // 直接叫開（確保顯示並初始化）
        public void OpenPanel()
        {
            if (jutsuSwitchPanel == null) return;
            jutsuSwitchPanel.SetActive(true);
            HandleOpen();
        }

        // 直接關閉
        public void ClosePanel()
        {
            if (jutsuSwitchPanel == null) return;
            jutsuSwitchPanel.SetActive(false);
            HandleClose();
        }

        void HandleOpen()
        {
            // 嘗試通知 availableJutsuController 初始化第一頁
            CallInitOnController();

            // 觸發事件（可在 Inspector 指派額外動作）
            onOpen?.Invoke();

            // 選取指定物件以取得焦點（若有）
            if (defaultSelectedOnOpen != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(defaultSelectedOnOpen);
            }
        }

        void HandleClose()
        {
            onClose?.Invoke();

            if (defaultSelectedOnClose != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(defaultSelectedOnClose);
            }
            else if (EventSystem.current != null)
            {
                // 清除選取（避免閒置焦點）
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
