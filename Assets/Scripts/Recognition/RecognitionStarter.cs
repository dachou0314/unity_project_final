using System.Diagnostics;
using UnityEngine;

public class RecognitionStarter : MonoBehaviour
{
    private static bool hasStarted = false;
    private static Process batProcess = null;

    void Start()
    {
        if (hasStarted)
        {
            UnityEngine.Debug.Log("⚠️ Python 辨識系統已經啟動，略過重複執行");
            return;
        }

        hasStarted = true;

        // ✅ 路徑指向 bat 檔
        string batFilePath = @"C:\Users\mark1\Desktop\senior_project\run_tcp_server.bat";

        ProcessStartInfo startInfo = new ProcessStartInfo();
        startInfo.FileName = batFilePath;
        startInfo.UseShellExecute = true;         // ✅ 讓外部 cmd 執行
        startInfo.CreateNoWindow = false;         // ✅ 顯示 cmd 視窗（可看 debug）

        try
        {
            batProcess = Process.Start(startInfo);
            UnityEngine.Debug.Log("🔵 已啟動 Python 辨識系統（透過 .bat）");
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"❌ 無法啟動 Python：{ex.Message}");
        }
    }

    void OnApplicationQuit()
    {
        // ❌ 無法 Kill：bat 是由 shell 開啟，Unity 拿不到內部 python.exe
        UnityEngine.Debug.Log("🟡 Unity 結束，但 bat 方式無法自動關閉 Python");
    }
}
