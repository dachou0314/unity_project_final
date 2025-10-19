// GameBootstrapper.cs
using System.Reflection;
using UnityEngine;

public class GameBootstrapper : MonoBehaviour
{
    [Tooltip("要預載的角色 ID（範例：CT_fenming）")]
    public string characterId = "CT_fenming";

    [Tooltip("是否把這個物件標記為 DontDestroyOnLoad")]
    public bool keepAlive = true;

    void Awake()
    {
        if (keepAlive)
        {
            // 改為對 root GameObject 呼叫 DontDestroyOnLoad，避免在非 root 上呼叫造成警告
            GameObject rootGO = (this.transform != null && this.transform.root != null) ? this.transform.root.gameObject : this.gameObject;
            DontDestroyOnLoad(rootGO);
        }
    }

    void Start()
    {
        if (CharacterDatabase.Instance == null)
        {
            Debug.LogError("[Bootstrapper] CharacterDatabase.Instance is null. 確認 CharacterDatabaseGO 有掛 CharacterDatabase 並已 Awake 初始化。");
            return;
        }

        var db = CharacterDatabase.Instance;
        Debug.Log("[Bootstrapper] Found CharacterDatabase instance. Attempting to create character instance: " + characterId);

        object createdInstance = null;

        // 1) 優先嘗試呼叫 CreateBattleCopy(string id)
        var dbType = db.GetType();
        var createMethod = dbType.GetMethod("CreateBattleCopy", BindingFlags.Public | BindingFlags.Instance);
        if (createMethod != null)
        {
            Debug.Log("[Bootstrapper] Found CreateBattleCopy method on CharacterDatabase. Invoking...");
            try
            {
                createdInstance = createMethod.Invoke(db, new object[] { characterId });
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[Bootstrapper] Exception invoking CreateBattleCopy: " + ex);
            }
        }
        else
        {
            // 2) 嘗試透過 GetTemplateById + CharacterInstance.CreateFromTemplate(template)
            var getTemplate = dbType.GetMethod("GetTemplateById", BindingFlags.Public | BindingFlags.Instance);
            if (getTemplate != null)
            {
                Debug.Log("[Bootstrapper] CreateBattleCopy not found. Trying GetTemplateById -> CharacterInstance.CreateFromTemplate...");
                var template = getTemplate.Invoke(db, new object[] { characterId });
                if (template != null)
                {
                    var ciMethod = typeof(CharacterInstance).GetMethod("CreateFromTemplate", BindingFlags.Public | BindingFlags.Static);
                    if (ciMethod != null)
                    {
                        try
                        {
                            createdInstance = ciMethod.Invoke(null, new object[] { template });
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError("[Bootstrapper] Exception invoking CharacterInstance.CreateFromTemplate: " + ex);
                        }
                    }
                    else
                    {
                        Debug.LogError("[Bootstrapper] CharacterInstance.CreateFromTemplate method not found. Check CharacterInstance class.");
                    }
                }
                else
                {
                    Debug.LogError($"[Bootstrapper] GetTemplateById returned null for '{characterId}'. Check Resources/Character or your CharacterDatabase template path.");
                }
            }
            else
            {
                Debug.LogError("[Bootstrapper] Neither CreateBattleCopy nor GetTemplateById found on CharacterDatabase. Please implement one of them.");
            }
        }

        if (createdInstance != null)
        {
            Debug.Log($"[Bootstrapper] Successfully created character instance for '{characterId}'. Instance type: {createdInstance.GetType().Name}");
            // 若你要把 instance 存回 CharacterDatabase 或 PlayerManager，可以在這裡呼相對 API
            // ex: CharacterDatabase.Instance.SetActiveInstance(createdInstance) -- 視專案 API 而定
        }
        else
        {
            Debug.LogError($"[Bootstrapper] Failed to create character instance for '{characterId}'. See previous logs for details.");
        }
    }
}
