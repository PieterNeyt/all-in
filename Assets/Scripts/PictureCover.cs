using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The last picture stays as sharp as it was, and melts into the first one of the next scene.
public class PictureCover : Cover
{
    const float Melting = 0.7f;

    RenderTexture shot;
    RawImage picture;

    public override IEnumerator Shut(Transform canvas)
    {
        yield return new WaitForEndOfFrame();
        shot = Shoot();
        picture = Hang("Last picture", canvas, shot);
    }

    public override IEnumerator Open()
    {
        for (float t = 0f; t < 1f; t += Delta / Melting)
        {
            picture.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
    }

    public override void Clear()
    {
        if (picture != null) Object.Destroy(picture.gameObject);
        if (shot != null) shot.Release();
    }
}
