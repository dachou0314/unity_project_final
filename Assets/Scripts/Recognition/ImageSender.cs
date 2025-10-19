using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class ImageSender : MonoBehaviour
{
    [Header("基本設定")]
    public RawImage webcamDisplay;
    public string serverIP = "127.0.0.1";
    public int serverPort = 5005;
    public int sendRate = 15;

    private TcpClient client;
    private NetworkStream stream;
    private Thread receiveThread;

    private string latestResult = "";
    private string lastLogged = "";

    public string LatestResult => latestResult;

    void Start()
    {
        TryConnect();
        StartCoroutine(SendLoop());
        Debug.Log("初始辨識狀態：" + latestResult);
    }

    void TryConnect()
    {
        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log("成功連接到 Python TCP Server");
        }
        catch (Exception e)
        {
            Debug.LogError("無法連接到 Python：" + e.Message);
        }
    }

    System.Collections.IEnumerator SendLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(1f / sendRate);

        while (true)
        {
            yield return wait;

            if (client == null || !client.Connected || webcamDisplay.texture == null)
                continue;

            SendImageFromRawImage();
        }
    }

    void SendImageFromRawImage()
    {
        try
        {
            Texture src = webcamDisplay.texture;
            RenderTexture rt = new RenderTexture(src.width, src.height, 0);
            Graphics.Blit(src, rt);

            RenderTexture.active = rt;
            Texture2D screenTexture = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            screenTexture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            screenTexture.Apply();
            RenderTexture.active = null;
            rt.Release();

            byte[] imageBytes = screenTexture.EncodeToJPG();
            byte[] lengthPrefix = BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder(imageBytes.Length));

            byte[] packet = new byte[lengthPrefix.Length + imageBytes.Length];
            Buffer.BlockCopy(lengthPrefix, 0, packet, 0, lengthPrefix.Length);
            Buffer.BlockCopy(imageBytes, 0, packet, lengthPrefix.Length, imageBytes.Length);

            stream.Write(packet, 0, packet.Length);
            Debug.Log($"傳送圖片成功（{imageBytes.Length} bytes）");

            Destroy(screenTexture);
        }
        catch (Exception e)
        {
            Debug.LogError("傳送影像失敗：" + e.Message);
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
                string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                sb.Append(chunk);

                while (sb.ToString().Contains("\n"))
                {
                    string[] parts = sb.ToString().Split(new[] { '\n' }, 2);
                    string result = parts[0].Trim();

                    latestResult = result;

                    if (result != lastLogged)
                    {
                        Debug.Log("最新辨識結果：" + result);
                        lastLogged = result;
                    }

                    sb.Clear();
                    if (parts.Length > 1)
                        sb.Append(parts[1]);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("接收執行緒中斷：" + e.Message);
        }
    }

    void OnApplicationQuit()
    {
        try
        {
            receiveThread?.Abort();
            stream?.Close();
            client?.Close();
            Debug.Log("已關閉與 Python 的連線");
        }
        catch { }
    }
}
