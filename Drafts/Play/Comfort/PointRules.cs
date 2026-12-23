using UnityEngine;

// What pointing may do, without anything of the scene.
public class PointRules
{
    public const float Lasts = 3f;
    const float Most = 3f, Back = 2.5f, Pause = 0.4f;
    // On a screen that is 720 high: under the keys at the top, above the subtitles.
    public const float Side = 40f, Top = 270f, Bottom = -200f;

    float left = Most, since = Pause;

    public void Pass(float delta) => (left, since) = (Mathf.Min(Most, left + delta / Back), since + delta);

    // Three quickly after each other, and then one every two and a half seconds.
    public bool Try()
    {
        if (left < 1f || since < Pause) return false;
        (left, since) = (left - 1f, 0f);
        return true;
    }

    // Comes quickly and goes slowly. From 0 to 1.
    public static float Strength(float age) => age < 0f || age > Lasts ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Min(age / 0.15f, (Lasts - age) / 1.4f));

    // Where a place is on the screen, from the middle. What cannot be seen is at the edge on its own side. True: it is in the picture.
    public static bool Find(Vector3 seen, float fieldOfView, float aspect, out Vector2 at)
    {
        float edge = 360f * aspect - Side, scale = 360f / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad), deep = Mathf.Max(Mathf.Abs(seen.z), 0.3f);
        at = new Vector2(seen.x, seen.y) * (scale / deep);
        bool isAhead = seen.z > 0f;
        if (isAhead && Mathf.Abs(at.x) < edge && Mathf.Abs(at.y) < 360f - Side) return true;
        at = new Vector2(isAhead ? Mathf.Clamp(at.x, -edge, edge) : seen.x < 0f ? -edge : edge, Mathf.Clamp(at.y, Bottom, Top));
        return false;
    }
}
