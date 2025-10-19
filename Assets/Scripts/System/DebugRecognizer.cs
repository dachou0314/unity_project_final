using UnityEngine;

public class DebugRecognizer : MonoBehaviour
{
    private string lastLogged = "";

    void Update()
    {
        // 嘗試取得 RecognitionReceiver，如果沒掛就略過
        var receiver = GetComponent<RecognitionReceiver>();
        if (receiver == null || string.IsNullOrEmpty(receiver.LatestResult))
            return;

        if (receiver.LatestResult != lastLogged)
        {
            Debug.Log($"🧠 最新辨識結果：{receiver.LatestResult}");
            lastLogged = receiver.LatestResult;
        }
    }
}
