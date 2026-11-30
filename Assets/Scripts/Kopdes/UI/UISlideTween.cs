using System;
using UnityEngine;

// Slides a UI panel up from below the screen on open and back down on close, driven by iTween's
// ValueTo. One component is added to a panel the first time it is animated; the panel's authored
// anchoredPosition is remembered so every later open/close returns to the exact same spot.
public class UISlideTween : MonoBehaviour
{
    public float duration = 0.35f;
    public iTween.EaseType ease = iTween.EaseType.easeOutCubic;

    RectTransform rect;
    Vector2 shownPos;
    bool initialized;
    bool slidingOut;
    Action onComplete;

    public void Initialize(RectTransform target)
    {
        rect = target;
        if (initialized || rect == null) return;
        shownPos = rect.anchoredPosition;
        initialized = true;
    }

    public void SlideIn(Action done = null, float overrideDuration = 0f)
    {
        if (rect == null) { done?.Invoke(); return; }

        iTween.Stop(gameObject);
        slidingOut = false;
        onComplete = done;

        gameObject.SetActive(true);
        float hiddenY = HiddenY();
        rect.anchoredPosition = new Vector2(shownPos.x, hiddenY);

        iTween.ValueTo(gameObject, iTween.Hash(
            "from", hiddenY,
            "to", shownPos.y,
            "time", overrideDuration > 0f ? overrideDuration : duration,
            "easetype", ease,
            "onupdate", "SetY",
            "onupdatetarget", gameObject,
            "oncomplete", "OnTweenComplete",
            "oncompletetarget", gameObject));
    }

    public void SlideOut(Action done = null, float overrideDuration = 0f)
    {
        if (rect == null || !gameObject.activeSelf) { done?.Invoke(); return; }

        iTween.Stop(gameObject);
        slidingOut = true;
        onComplete = done;

        iTween.ValueTo(gameObject, iTween.Hash(
            "from", rect.anchoredPosition.y,
            "to", HiddenY(),
            "time", overrideDuration > 0f ? overrideDuration : duration,
            "easetype", ease,
            "onupdate", "SetY",
            "onupdatetarget", gameObject,
            "oncomplete", "OnTweenComplete",
            "oncompletetarget", gameObject));
    }

    // Called by iTween through SendMessage, so it must stay public.
    public void SetY(float y)
    {
        if (rect == null) return;
        Vector2 p = rect.anchoredPosition;
        p.y = y;
        rect.anchoredPosition = p;
    }

    // Called by iTween through SendMessage, so it must stay public.
    public void OnTweenComplete()
    {
        if (slidingOut) gameObject.SetActive(false);
        Action done = onComplete;
        onComplete = null;
        done?.Invoke();
    }

    // Far enough below the panel's authored spot to be fully off screen at any resolution.
    float HiddenY()
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float screenHeightInCanvasUnits = Screen.height / scale;
        return shownPos.y - screenHeightInCanvasUnits - rect.rect.height - 40f;
    }
}

public static class UISlide
{
    public static void In(GameObject panel, Action done = null, float duration = 0f) => Get(panel).SlideIn(done, duration);

    public static void Out(GameObject panel, Action done = null, float duration = 0f)
    {
        if (panel == null) { done?.Invoke(); return; }
        Get(panel).SlideOut(done, duration);
    }

    static UISlideTween Get(GameObject panel)
    {
        UISlideTween t = panel.GetComponent<UISlideTween>();
        if (t == null) t = panel.AddComponent<UISlideTween>();
        t.Initialize(panel.GetComponent<RectTransform>());
        return t;
    }
}
