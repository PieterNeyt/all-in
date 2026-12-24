using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The last picture stays, and in the middle of it is a keyhole with light behind it. You come closer while the next scene is put in place, and then you go through.
public class KeyholeCover : Cover
{
    // On the canvas: the hole when it is there and when you are through it. In seconds: until it is there, and through it.
    const float Small = 13f, Through = 1700f, Coming = 0.6f, Going = 1.5f, Closer = 0.05f, Drift = 0.012f, Darker = 0.75f;
    public static readonly Color Candle = new Color(1f, 0.6f, 0.27f), Moon = new Color(0.5f, 0.62f, 0.9f);

    readonly Color light;
    Canvas[] hidden = new Canvas[0];
    RenderTexture shot;
    Image glow;
    Keyhole hole;
    float near = 1f, waited;

    public KeyholeCover(Color light) => this.light = light;

    public override IEnumerator Shut(Transform canvas)
    {
        // The words and the paper of the old scene do not belong in the picture.
        hidden = System.Array.FindAll(Object.FindObjectsByType<Canvas>(), c => c.isRootCanvas && c.enabled && c.transform != canvas && c.renderMode == RenderMode.ScreenSpaceOverlay);
        foreach (Canvas words in hidden) words.enabled = false;
        yield return new WaitForEndOfFrame();
        shot = Shoot();
        GiveBack();
        glow = Paper.Block("Light behind the door", canvas, Vector2.zero, new Vector2(4000f, 2000f), light);
        hole = new GameObject("Keyhole").AddComponent<Keyhole>();
        hole.transform.SetParent(canvas, false);
        (hole.rectTransform.anchorMin, hole.rectTransform.anchorMax, hole.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
        (hole.Picture, hole.raycastTarget) = (shot, false);
        // Slows down to nothing, so that the long frame after it is somebody who holds still at the door.
        for (float t = 0f; t < 1f; t += Delta / Coming)
        {
            float gone = 1f - (1f - t) * (1f - t);
            near = 1f + Closer * gone;
            hole.Show(Small * gone * near, near);
            yield return null;
        }
        near = 1f + Closer;
        hole.Show(Small * near, near);
    }

    public override void Wait(float delta)
    {
        delta = Mathf.Min(delta, 0.05f);
        waited += delta;
        near += Drift * delta;
        // Somebody walks past the light on the other side.
        float passes = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(waited, 3.7f) - 2.4f) / 0.45f);
        Color behind = light * (1f - Darker * passes);
        behind.a = 1f;
        glow.color = behind;
        hole.Show(Small * near, near);
    }

    public override IEnumerator Open()
    {
        float before = near, most = Mathf.Log(Through / (Small * before));
        for (float t = 0f; t < 1f; t += Delta / Going)
        {
            // Even steps towards the door: everything grows alike, slowly at first.
            float larger = Mathf.Exp(most * t * t * (1.6f - 0.6f * t));
            near = before * larger;
            Color behind = glow.color;
            behind.a = Mathf.Clamp01(1f - t * 2.5f);
            glow.color = behind;
            hole.Show(Small * near, near);
            yield return null;
        }
    }

    public override void Clear()
    {
        GiveBack();
        if (glow != null) Object.Destroy(glow.gameObject);
        if (hole != null) Object.Destroy(hole.gameObject);
        if (shot != null) shot.Release();
    }

    void GiveBack()
    {
        foreach (Canvas words in hidden) if (words != null) words.enabled = true;
        hidden = new Canvas[0];
    }
}
