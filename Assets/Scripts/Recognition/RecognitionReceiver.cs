using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class RecognitionReceiver : MonoBehaviour
{
    [Header("TCP 設定")]
    public string serverIP = "127.0.0.1";
    public int serverPort = 5006;

    private TcpClient client;
    private NetworkStream stream;
    private Thread receiveThread;

    [Header("辨識結果 (ReadOnly)")]
    [SerializeField] private string latestResult = "";

    public string LatestResult => latestResult;

    void Start()
    {
        ConnectToServer();
    }

    void ConnectToServer()
    {
        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log("🟢 已連線至 Python 辨識結果伺服器");
        }
        catch (Exception e)
        {
            Debug.LogError("❌ 辨識接收端無法連線：" + e.Message);
        }
    }

    void ReceiveLoop()
    {
        byte[] buffer = new byte[1024];
        StringBuilder sb = new StringBuilder();

        try
        {
            while (true)
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

                // 每當接收到換行就處理一筆結果
                while (sb.ToString().Contains("\n"))
                {
                    string[] parts = sb.ToString().Split(new[] { '\n' }, 2);
                    string result = parts[0].Trim();

                    latestResult = result;
                    Debug.Log("🟡 接收到辨識結果：" + result);

                    sb.Clear();
                    if (parts.Length > 1)
                        sb.Append(parts[1]);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("⚠️ 接收執行緒中斷：" + e.Message);
        }
    }

    void OnApplicationQuit()
    {
        try
        {
            receiveThread?.Abort();
            stream?.Close();
            client?.Close();
        }
        catch { }
    }
}
