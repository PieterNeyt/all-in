using UnityEngine;
using UnityEngine.UI;

// What hangs before your eyes when he has spat you out, and runs down off them.
public class WoodsSlime
{
    const int Wide = 384, High = 384;
    const float Comes = 0.12f, Hangs = 0.8f, Gone = 2.6f;

    readonly RawImage film;

    public WoodsSlime(Transform owner)
    {
        // Below the eyelids.
        Canvas canvas = Paper.Screen("Slime", 2);
        canvas.transform.SetParent(owner, false);
        film = new GameObject("Film").AddComponent<RawImage>();
        film.transform.SetParent(canvas.transform, false);
        (film.rectTransform.anchorMin, film.rectTransform.anchorMax, film.rectTransform.sizeDelta, film.raycastTarget) = (Vector2.zero, Vector2.one, Vector2.zero, false);
        film.texture = Paint();
        film.enabled = false;
    }

    // Seconds since it came.
    public void Show(float since, float calm)
    {
        bool isThere = since > 0f && since < Gone;
        if (film.enabled != isThere) film.enabled = isThere;
        if (!isThere) return;
        float runs = Mathf.Max(0f, since - 0.4f), much = Mathf.Clamp01(since / Comes) * (1f - Mathf.SmoothStep(0f, 1f, (since - Hangs) / (Gone - Hangs)));
        film.color = new Color(1f, 1f, 1f, much * Mathf.Lerp(0.6f, 1f, calm));
        // The film goes down, and is drawn out while it does.
        film.uvRect = new Rect(0f, 0.12f * runs * runs, 1f, 1f / (1f + 0.35f * runs));
    }

    // Thin and see-through: strings along the edges of the view, a few drops, open in the middle.
    static Texture2D Paint()
    {
        var made = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { name = "Slime", wrapMode = TextureWrapMode.Mirror };
        var thick = new float[Wide * High];
        for (int i = 0; i < thick.Length; i++) thick[i] = Thick(i % Wide / (Wide - 1f), i / Wide / (High - 1f));
        var colors = new Color[thick.Length];
        for (int i = 0; i < thick.Length; i++)
        {
            int right = i % Wide < Wide - 3 ? i + 3 : i, below = i >= 3 * Wide ? i - 3 * Wide : i;
            float light = Mathf.Clamp01((thick[i] - 0.5f * (thick[right] + thick[below])) * 5f);
            Color c = Color.Lerp(new Color(0.2f, 0.03f, 0.025f), new Color(0.42f, 0.12f, 0.08f), thick[i]);
            c = Color.Lerp(c, new Color(0.95f, 0.72f, 0.6f), 0.6f * light);
            c.a = 0.55f * thick[i] + 0.3f * light;
            colors[i] = c;
        }
        made.SetPixels(colors);
        made.Apply();
        return made;
    }

    static float Thick(float u, float v)
    {
        float edge = Mathf.Clamp01(new Vector2(u - 0.5f, 0.8f * (v - 0.5f)).magnitude * 2f), wavy = u + 0.03f * Mathf.PerlinNoise(u * 4f, v * 3f);
        float run = Mathf.PerlinNoise(wavy * 17f + 3f, v * 1.2f), drop = Mathf.PerlinNoise(u * 15f + 9f, v * 9f);
        return Mathf.Max(Mathf.SmoothStep(0f, 1f, (run - 0.92f + 0.45f * edge * edge) / 0.3f), 0.7f * Mathf.SmoothStep(0f, 1f, (drop - 0.8f) / 0.12f));
    }
}
