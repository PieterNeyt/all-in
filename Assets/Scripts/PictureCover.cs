using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The last picture stays, and melts into the first one of the next scene. Where both show the same room from the same place nothing happens at all.
// With steps: a pace ahead, through a door.
public class PictureCover : Cover
{
    const float Stepping = 0.5f, Melting = 0.7f, Ahead = 0.12f, Drift = 0.004f;

    readonly bool isStep;
    RenderTexture shot;
    RawImage picture;
    float near;

    public PictureCover(bool isStep) => this.isStep = isStep && !Settings.CalmCamera.IsOn;

    public override IEnumerator Shut(Transform canvas)
    {
        yield return new WaitForEndOfFrame();
        shot = Shoot();
        picture = Hang("Last picture", canvas, shot);
        if (!isStep) yield break;
        // Slows down to nothing, so that the long frame after it is a foot that comes to a stand.
        for (float t = 0f; t < 1f; t += Delta / Stepping)
        {
            Come(Ahead * (1f - (1f - t) * (1f - t)));
            yield return null;
        }
    }

    public override void Wait(float delta)
    {
        if (isStep) Come(near + Drift * Mathf.Min(delta, 0.05f));
    }

    public override IEnumerator Open()
    {
        for (float t = 0f; t < 1f; t += Delta / Melting)
        {
            picture.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, t));
            if (isStep) Come(near + Ahead * t * Delta / Melting);
            yield return null;
        }
    }

    public override void Clear()
    {
        if (picture != null) Object.Destroy(picture.gameObject);
        if (shot != null) shot.Release();
    }

    void Come(float to)
    {
        near = to;
        picture.transform.localScale = Vector3.one * (1f + near);
    }
}
