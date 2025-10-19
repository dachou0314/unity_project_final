// CreateProjectFoldersEditor.cs
// 放置路徑建議： Assets/Scripts/Editor/CreateProjectFoldersEditor.cs
using System.IO;
using UnityEditor;
using UnityEngine;
using System;

public class CreateProjectFoldersEditor : EditorWindow
{
    private static readonly string[] foldersToCreate = new string[]
    {
        // Art & Icons
        "Assets/Art",
        "Assets/Art/Icons",
        "Assets/Art/Icons/Jutsu",
        "Assets/Art/Icons/Items",
        "Assets/Art/Icons/Statuses",

        // Editor import resources (JSONs, samples)
        "Assets/Editor",
        "Assets/Editor/Import",
        "Assets/Editor/Import/JutsuIcons",
        "Assets/Editor/Import/Items",
        "Assets/Editor/Import/Statuses",
        "Assets/Editor/Imgs",

        // Resources for runtime ScriptableObjects
        "Assets/Resources",
        "Assets/Resources/JutsuData",
        "Assets/Resources/JutsuIcons",
        "Assets/Resources/SkillEffects",
        "Assets/Resources/ItemData",
        "Assets/Resources/StatusData",

        // Scripts structure
        "Assets/Scripts",
        "Assets/Scripts/System",
        "Assets/Scripts/System/JutsuData",
        "Assets/Scripts/Runtime",
        "Assets/Scripts/Editor", // Editor C# scripts go here

        // Scenes / Prefabs / UI
        "Assets/Scenes",
        "Assets/Scenes/Prefabs",
        "Assets/Prefabs",
        "Assets/UI",

        // Optional helpful folders
        "Assets/Audio",
        "Assets/Materials",
        "Assets/Fonts",
        "Assets/Packages"
    };

    private bool createGitkeep = true;

    [MenuItem("Tools/Project Setup/Create Jutsu Project Folders")]
    public static void ShowWindow()
    {
        var window = GetWindow<CreateProjectFoldersEditor>("Create Folders");
        window.minSize = new Vector2(420, 180);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("建立專案建議資料夾", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        GUILayout.Label("此工具會建立以下資料夾（若已存在則略過）：", EditorStyles.label);
        EditorGUILayout.HelpBox(
            "Art/Icons、Editor/Import（放 JSON）、Resources (ScriptableObject assets)、\n" +
            "Scripts/System/（放 runtime code）與 Scripts/Editor/（放 Editor C#）等。",
            MessageType.Info);

        createGitkeep = EditorGUILayout.ToggleLeft("在每個新資料夾建立 .gitkeep（方便 Git 追蹤空資料夾）", createGitkeep);
        EditorGUILayout.Space();

        if (GUILayout.Button("建立資料夾"))
        {
            CreateFolders(createGitkeep);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("開啟 Assets 資料夾（檔案總管）"))
        {
            EditorUtility.RevealInFinder(Application.dataPath);
        }
    }

    private static void CreateFolders(bool createGitkeep)
    {
        int createdCount = 0;

        foreach (var path in foldersToCreate)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                // 建立資料夾（逐層建立）
                CreateFolderRecursive(path);
                createdCount++;
            }

            if (createGitkeep)
            {
                CreateGitkeepIfMissing(path);
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("建立完成", $"已建立 {createdCount} 個新資料夾（若有需要會建立 .gitkeep）。", "OK");
    }

    private static void CreateFolderRecursive(string fullPath)
    {
        // AssetDatabase.CreateFolder 需要 parent 與 newName，這裡逐層檢查建立
        string current = "";
        var parts = fullPath.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            if (i == 0)
            {
                current = parts[0]; // "Assets"
            }
            else
            {
                string parent = current;
                current = Path.Combine(current, parts[i]).Replace("\\", "/");
                if (!AssetDatabase.IsValidFolder(current))
                {
                    string newFolderName = parts[i];
                    AssetDatabase.CreateFolder(parent, newFolderName);
                }
            }
        }
    }

    private static void CreateGitkeepIfMissing(string folderPath)
    {
        try
        {
            // 計算專案根目錄，組出絕對路徑
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absFolder = Path.Combine(projectRoot, folderPath);
            if (!Directory.Exists(absFolder))
            {
                // 若資料夾不存在（應該已由 AssetDatabase 建立），就建立確保路徑存在
                Directory.CreateDirectory(absFolder);
            }

            string gitkeepPath = Path.Combine(absFolder, ".gitkeep");

            if (!File.Exists(gitkeepPath))
            {
                File.WriteAllText(gitkeepPath, "");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"建立 .gitkeep 失敗：{folderPath} ；例外：{e.Message}");
        }
    }
}
