using System.Collections.Generic;
using UnityEngine;

public class JutsuManager : MonoBehaviour
{
    public static JutsuManager Instance;

    // 三個裝備忍術欄位
    public List<string> equippedJutsus = new List<string>(new string[3]);

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            // 改為對 root GameObject 呼叫 DontDestroyOnLoad，避免在非 root 上呼叫造成警告
            GameObject rootGO = (this.transform != null && this.transform.root != null) ? this.transform.root.gameObject : this.gameObject;
            DontDestroyOnLoad(rootGO);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 設定指定欄位的忍術名稱（0∼2）
    public void SetJutsuAt(int slotIndex, string jutsuName)
    {
        if (slotIndex >= 0 && slotIndex < equippedJutsus.Count)
        {
            equippedJutsus[slotIndex] = jutsuName;
        }
    }

    // 取得指定欄位的忍術名稱（0∼2）
    public string GetJutsuAt(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < equippedJutsus.Count)
        {
            return equippedJutsus[slotIndex];
        }
        return "";
    }
}
