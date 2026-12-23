using UnityEngine;
using UnityEngine.UI;

// Frames a second, very small in the top right corner of every scene.
public class FrameCounter : MonoBehaviour
{
    const float Every = 0.5f;

    Text number;
    int frames;
    float since;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        var root = new GameObject("Frame counter");
        DontDestroyOnLoad(root);
        var canvas = root.AddComponent<Canvas>();
        (canvas.renderMode, canvas.sortingOrder) = (RenderMode.ScreenSpaceOverlay, 1000);
        var scaler = root.AddComponent<CanvasScaler>();
        (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new Vector2(1280f, 720f), 1f);
        var text = new GameObject("Number").AddComponent<Text>();
        text.transform.SetParent(root.transform, false);
        RectTransform place = text.rectTransform;
        place.anchorMin = place.anchorMax = place.pivot = Vector2.one;
        (place.anchoredPosition, place.sizeDelta) = (new Vector2(-6f, -4f), new Vector2(60f, 16f));
        (text.font, text.fontSize, text.alignment, text.raycastTarget) = (Fonts.Words, 11, TextAnchor.UpperRight, false);
        text.color = new Color(1f, 1f, 1f, 0.55f);
        root.AddComponent<FrameCounter>().number = text;
    }

    void Update()
    {
        frames++;
        since += Time.unscaledDeltaTime;
        if (since < Every) return;
        number.text = Mathf.RoundToInt(frames / since).ToString();
        (frames, since) = (0, 0f);
    }
}
