using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The one line below the settings of the picture: how large it is drawn now.
public class SizeLine : MonoBehaviour
{
    Text words;

    public static void Add(Transform sheet, float high) => Paper.Write(sheet, "", 17, new Vector2(0f, high), new Vector2(620f, 30f), TextAnchor.MiddleCenter, Paper.Faded).gameObject.AddComponent<SizeLine>();

    void Awake() => words = GetComponent<Text>();

    void Update()
    {
        float share = UniversalRenderPipeline.asset.renderScale;
        string size = share < 1f ? $"Drawn at {(int)(Screen.width * share)} x {(int)(Screen.height * share)}, sharpened to {Screen.width} x {Screen.height}" : $"Drawn at the full {Screen.width} x {Screen.height}";
        words.text = AutoQuality.Pace > 0 ? $"{size}, for {AutoQuality.Pace} frames a second" : size;
    }
}
