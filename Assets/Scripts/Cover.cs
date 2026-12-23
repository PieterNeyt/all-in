using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// What is in front of the eyes while one scene makes place for the next. Whoever wants another movement makes another Cover and gives it to Session.Take.
// It draws on the canvas it gets, which outlives the scenes; nothing it holds on to may belong to a scene.
public abstract class Cover
{
    // The old scene is still there. After this nobody may see any of it.
    public abstract IEnumerator Shut(Transform canvas);
    // Every frame between the two. Putting a scene in place holds one frame for long: be in a place where standing still looks right.
    public virtual void Wait(float delta) { }
    // The new scene is there and everybody is in it.
    public abstract IEnumerator Open();
    // Everything it made is gone.
    public abstract void Clear();

    // What is on the screen now, words included. Only at the end of a frame.
    protected static RenderTexture Shoot()
    {
        var shot = new RenderTexture(Screen.width, Screen.height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(shot);
        return shot;
    }

    protected static RawImage Hang(string name, Transform canvas, Texture picture)
    {
        var image = new GameObject(name).AddComponent<RawImage>();
        image.rectTransform.SetParent(canvas, false);
        (image.rectTransform.anchorMin, image.rectTransform.anchorMax, image.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
        (image.texture, image.raycastTarget) = (picture, false);
        // Such a picture is upside down where textures begin at the top.
        if (SystemInfo.graphicsUVStartsAtTop) image.uvRect = new Rect(0f, 1f, 1f, -1f);
        return image;
    }

    // A slow frame may not eat the movement.
    protected static float Delta => Mathf.Min(Time.unscaledDeltaTime, 0.05f);
}
