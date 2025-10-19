using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

public class AvailableJutsuPanelController : MonoBehaviour
{
    [Header("UI")]
    public GameObject iconPrefab;
    public Transform iconsParent;
    public Button leftButton;
    public Button rightButton;

    [Header("Settings")]
    public string resourcesPath = "JutsuData";
    public int iconsPerPage = 5;

    [Header("Behavior")]
    public bool preferIconDatabase = true;

    private List<string> jutsuIds = new List<string>();
    private int currentPage = 0;
    private List<GameObject> instantiatedIcons = new List<GameObject>();
    private GlowManager glowManager;

    void Start()
    {
        glowManager = FindObjectOfType<GlowManager>();

        if (leftButton != null) leftButton.onClick.AddListener(PrevPage);
        if (rightButton != null) rightButton.onClick.AddListener(NextPage);

        LoadAllJutsuIds();
        EnsureSlotsExist();
        RefreshPage();
    }

    void OnDestroy()
    {
        if (leftButton != null) leftButton.onClick.RemoveListener(PrevPage);
        if (rightButton != null) rightButton.onClick.RemoveListener(NextPage);
    }

    void LoadAllJutsuIds()
    {
        jutsuIds.Clear();
        var assets = Resources.LoadAll(resourcesPath);
        if (assets != null)
        {
            foreach (var a in assets)
            {
                if (a != null) jutsuIds.Add(a.name);
            }
            jutsuIds.Sort();
        }
    }

    void EnsureSlotsExist()
    {
        if (iconPrefab == null || iconsParent == null)
        {
            Debug.LogError("[AvailableJutsuPanel] iconPrefab or iconsParent is not assigned.");
            return;
        }

        while (instantiatedIcons.Count < iconsPerPage)
        {
            var go = Instantiate(iconPrefab, iconsParent, false);
            go.name = $"JutsuIcon_Slot_{instantiatedIcons.Count}";

            // 移除白底
            var bgImage = go.GetComponent<Image>();
            if (bgImage != null)
            {
                var c = bgImage.color;
                c.a = 0f;
                bgImage.color = c;
            }

            // 確保尺寸一致
            var rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(153, 164);
            }

            // 🔹 自動掛上 Hover 監聽器（確保每個生成 icon 都能 Glow）
            var hover = go.GetComponent<JutsuHoverRelay>();
            if (hover == null)
                hover = go.AddComponent<JutsuHoverRelay>();

            hover.id = go.name;
            hover.manager = glowManager;

            instantiatedIcons.Add(go);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(iconsParent.GetComponent<RectTransform>());
    }

    public void SetAvailableIds(List<string> ids)
    {
        jutsuIds = ids != null ? new List<string>(ids) : new List<string>();
        currentPage = 0;
        RefreshPage();
    }

    public void RefreshPage()
    {
        if (instantiatedIcons == null || instantiatedIcons.Count == 0)
        {
            EnsureSlotsExist();
            if (instantiatedIcons == null || instantiatedIcons.Count == 0) return;
        }

        int pageCount = Mathf.Max(1, Mathf.CeilToInt((float)jutsuIds.Count / iconsPerPage));
        currentPage = Mathf.Clamp(currentPage, 0, pageCount - 1);

        int start = currentPage * iconsPerPage;
        for (int i = 0; i < iconsPerPage; i++)
        {
            var go = instantiatedIcons[i];
            if (go == null) continue;

            int dataIndex = start + i;
            if (dataIndex < jutsuIds.Count)
            {
                string id = jutsuIds[dataIndex];
                var ui = go.GetComponentInChildren<JutsuIconUI>();
                if (ui == null)
                    ui = go.GetComponent<JutsuIconUI>();

                int level = 1;
                Sprite sprite = null;

                if (preferIconDatabase && JutsuIconDatabase.Instance != null)
                    sprite = JutsuIconDatabase.Instance.GetIcon(id, 0);

                if (sprite == null)
                {
                    var r = Resources.Load<Sprite>($"{resourcesPath}/{id}");
                    if (r != null) sprite = r;
                }

                if (ui != null)
                {
                    if (sprite != null)
                        ui.Init(sprite, id);
                    else
                        ui.Init(id);
                }
                else
                {
                    var img = go.GetComponentInChildren<Image>();
                    if (img != null)
                    {
                        img.sprite = sprite;
                        img.enabled = sprite != null;
                    }
                }

                // 🔹 更新 Hover ID（對應 GlowManager 控制）
                var hover = go.GetComponent<JutsuHoverRelay>();
                if (hover != null)
                {
                    hover.id = id;
                    hover.manager = glowManager;
                }

                // 🔹 啟用拖曳
                var dj = go.GetComponentInChildren<DraggableJutsu>();
                if (dj != null)
                {
                    var mi = dj.GetType().GetMethod("SetJutsu", BindingFlags.Public | BindingFlags.Instance);
                    if (mi != null)
                        mi.Invoke(dj, new object[] { id, level });
                    dj.enabled = true;
                }

                go.SetActive(true);
            }
            else
            {
                go.SetActive(false);
            }
        }

        if (leftButton != null) leftButton.interactable = currentPage > 0;
        if (rightButton != null) rightButton.interactable = currentPage < pageCount - 1;
    }

    public void NextPage()
    {
        currentPage++;
        RefreshPage();
    }

    public void PrevPage()
    {
        currentPage--;
        RefreshPage();
    }

    public void ReloadAndRefresh() { LoadAllJutsuIds(); RefreshPage(); }
}
