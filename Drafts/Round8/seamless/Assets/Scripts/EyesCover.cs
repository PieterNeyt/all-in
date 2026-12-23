using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The eyes fall shut and open somewhere else. Behind the lids it is never black: what was seen last still glows there and floats away.
public class EyesCover : Cover
{
    const float Shutting = 0.45f, Opening = 1.5f, Half = 420f, Glow = 0.5f;
    static readonly Color Lid = new Color(0.72f, 0.36f, 0.28f);

    readonly RectTransform[] lids = new RectTransform[2];
    Image dark;
    RenderTexture soft;
    RawImage glow;
    float floats;

    public override IEnumerator Shut(Transform canvas)
    {
        yield return new WaitForEndOfFrame();
        RenderTexture shot = Shoot();
        // In two steps: small enough to be only light and shapes.
        RenderTexture half = RenderTexture.GetTemporary(Screen.width / 6, Screen.height / 6);
        soft = new RenderTexture(48, 27, 0);
        Graphics.Blit(shot, half);
        Graphics.Blit(half, soft);
        RenderTexture.ReleaseTemporary(half);
        shot.Release();
        dark = Paper.Block("Dark", canvas, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
        for (int i = 0; i < 2; i++) lids[i] = Paper.Block("Lid", canvas, Vector2.zero, new Vector2(4000f, Half * 2f), Color.black).rectTransform;
        glow = Hang("Still seen", canvas, soft);
        for (float t = 0f; t < 1f; t += Delta / Shutting)
        {
            Show(t);
            yield return null;
        }
        Show(1f);
    }

    public override void Wait(float delta)
    {
        floats += Mathf.Min(delta, 0.05f);
        glow.transform.localScale = Vector3.one * (1.15f + 0.05f * Mathf.Sin(floats * 0.9f));
        glow.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(floats * 0.7f) * 18f, floats * 6f);
    }

    public override IEnumerator Open()
    {
        for (float t = 1f; t > 0f; t -= Delta / Opening)
        {
            Show(t);
            Wait(Time.unscaledDeltaTime);
            yield return null;
        }
    }

    public override void Clear()
    {
        if (soft != null) soft.Release();
        if (dark != null) Object.Destroy(dark.gameObject);
        if (glow != null) Object.Destroy(glow.gameObject);
        foreach (RectTransform lid in lids) if (lid != null) Object.Destroy(lid.gameObject);
    }

    // 1 is shut. Whoever wants a calm picture gets no lids.
    void Show(float now)
    {
        dark.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, now * 1.4f));
        float apart = Settings.CalmCamera.IsOn ? 1f : Mathf.SmoothStep(1f, 0f, now);
        for (int i = 0; i < 2; i++) lids[i].anchoredPosition = new Vector2(0f, (i == 0 ? 1f : -1f) * Half * (1f + apart));
        glow.color = new Color(Lid.r, Lid.g, Lid.b, Glow * now * now);
    }
}
