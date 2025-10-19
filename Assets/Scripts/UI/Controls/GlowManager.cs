using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

[DisallowMultipleComponent]
public class GlowManager : MonoBehaviour
{
    [System.Serializable]
    public class GlowTarget
    {
        public string id;                     // 唯一識別字串（如 "JutsuIcon_1"）
        public GameObject glowObject;         // 該目標的 glow GameObject（通常是子物件，只顯示光暈）
        [HideInInspector] public CanvasGroup cg;
        [HideInInspector] public Tween tween;
    }

    [Header("目前 Glow 管理列表")]
    public List<GlowTarget> targets = new List<GlowTarget>();

    [Header("呼吸燈參數")]
    public float minAlpha = 0.2f;
    public float maxAlpha = 1f;
    public float period = 0.8f; // 往返半週時間（實際效果看調整）

    void Start()
    {
        // 初始化場景內既有 glow 物件
        foreach (var t in targets)
        {
            if (t.glowObject != null)
            {
                t.cg = t.glowObject.GetComponent<CanvasGroup>();
                if (t.cg == null) t.cg = t.glowObject.AddComponent<CanvasGroup>();

                // 起始隱藏
                t.cg.alpha = 0f;
                t.glowObject.SetActive(false);
            }
        }
    }

    // 🔹 動態註冊新生成的 Glow 物件
    public void AddDynamicTarget(string id, GameObject glowObj)
    {
        if (string.IsNullOrEmpty(id) || glowObj == null)
            return;

        // 避免重複註冊
        foreach (var t in targets)
        {
            if (t.id == id && t.glowObject == glowObj)
                return;
        }

        GlowTarget newTarget = new GlowTarget
        {
            id = id,
            glowObject = glowObj
        };

        newTarget.cg = glowObj.GetComponent<CanvasGroup>();
        if (newTarget.cg == null)
            newTarget.cg = glowObj.AddComponent<CanvasGroup>();

        newTarget.cg.alpha = 0f;
        glowObj.SetActive(false);

        targets.Add(newTarget);
        // Debug.Log($"[GlowManager] 動態註冊 Glow: {id}");
    }

    // 🔹 開始呼吸燈（滑入 / 拖曳開始都會用）
    public void OnEnter(string id)
    {
        var t = targets.Find(x => x.id == id);
        if (t == null || t.glowObject == null) return;

        t.glowObject.SetActive(true);
        t.tween?.Kill();

        // 確保從 minAlpha 開始再做循環
        t.cg.alpha = minAlpha;

        t.tween = t.cg.DOFade(maxAlpha, period)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }

    // 🔹 拖曳中的 icon 也持續呼吸（給 DraggableJutsu 用）
    public void KeepGlow(string id)
    {
        var t = targets.Find(x => x.id == id);
        if (t == null || t.glowObject == null) return;

        // 如果 tween 已存在就不重設，確保持續呼吸
        if (t.tween == null || !t.tween.IsActive())
        {
            OnEnter(id);
        }
    }

    // 🔹 滑出時停止並淡出（只有當確定離開時才呼叫）
    public void OnExit(string id)
    {
        var t = targets.Find(x => x.id == id);
        if (t == null || t.glowObject == null) return;

        t.tween?.Kill();
        // 快速淡到 0，完成後關掉物件
        t.cg.DOFade(0f, 0.15f).OnComplete(() =>
        {
            if (t.glowObject != null) t.glowObject.SetActive(false);
        });
    }

    // 🔹 停止所有 glow（切頁/關介面時用）
    public void StopAll()
    {
        foreach (var t in targets)
        {
            t.tween?.Kill();
            if (t.cg != null)
            {
                t.cg.alpha = 0f;
            }
            if (t.glowObject != null)
                t.glowObject.SetActive(false);
        }
    }

    void OnDisable()
    {
        StopAll();
    }
}
