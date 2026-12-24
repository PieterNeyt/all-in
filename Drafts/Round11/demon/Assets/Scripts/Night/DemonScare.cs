using UnityEngine;

// The two seconds of whoever he has. Your head is turned, nothing happens, and then his mouth opens. Everything follows from the time, so it is the same at every frame rate.
public class DemonScare
{
    // In seconds: his face is before you, he screams, he goes over you, black, and it is done.
    const float Turned = 0.32f, Screams = 0.85f, Swallows = 1.5f, Black = 1.74f;
    public const float Length = 2f, Silence = Screams;
    const float Tears = 0.11f, Far = 0.66f, Near = 0.31f, Inside = 0.06f;

    readonly Walker walker;
    readonly Vector3 eye, towards;
    readonly Quaternion before;
    readonly float floor, danger;
    readonly bool isCalm, isFewer;

    public float Time { get; private set; }
    public bool IsBlack => Time >= Black;
    public bool IsOver => Time >= Length;
    // How he looks now.
    public float Danger => Mathf.Lerp(danger, 1f, Torn);
    public float Open { get; private set; }
    public float Light => Mathf.Lerp(0.35f, 1.5f, Torn) * Mathf.Clamp01(Time / Turned);
    public Vector3 LampAt => eye + towards * 0.12f + Vector3.down * 0.3f;

    float Torn => Mathf.SmoothStep(0f, 1f, (Time - Screams) / Tears);

    // Calm keeps the camera still, fewer keeps him further away.
    public DemonScare(Walker walker, Transform view, float danger, bool isCalm, bool isFewer)
    {
        (this.walker, this.danger, this.isCalm, this.isFewer) = (walker, danger, isCalm, isFewer);
        (eye, before, floor) = (view.position, view.rotation, walker.transform.position.y);
        towards = Vector3.ProjectOnPlane(walker.transform.position - eye, Vector3.up).normalized;
        if (towards == Vector3.zero) towards = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
    }

    // The camera is written again every frame, because the player also does.
    public Quaternion Show(float delta)
    {
        Time += delta;
        float since = Time - Screams, over = Mathf.SmoothStep(0f, 1f, (Time - Swallows) / (Black - Swallows));
        // A little further than it can go, and then it trembles.
        Open = since < 0f ? 0f : since < Tears ? Mathf.SmoothStep(0f, 1.08f, since / Tears) : 1.02f + 0.045f * Mathf.Sin(Time * 71f) * Mathf.Sin(Time * 23f);
        float far = since < 0f ? Far : Mathf.Lerp(Mathf.Lerp(Far, Near, Mathf.SmoothStep(0f, 1f, since / 0.13f)), Inside, over);
        if (isFewer) far = Mathf.Max(far, 0.75f);
        float shake = since < 0f || isFewer ? 0f : 1f;
        // First his eyes are level with yours. Then the middle of the open mouth comes to you.
        float down = Mathf.Lerp(-0.045f, Mathf.Lerp(0.05f, 0.11f, over), Torn);
        Vector3 aside = Vector3.Cross(Vector3.up, towards), face = eye + towards * (far + 0.02f) + Vector3.up * down + aside * (0.012f * shake * Mathf.Sin(Time * 83f));
        float tilt = since < 0f ? 9f : Mathf.Lerp(9f, -7f, Torn) + 2.5f * shake * Mathf.Sin(Time * 57f);
        // His hands lie on both sides of your head.
        float close = Mathf.Lerp(0.5f, 0.3f, Torn);
        Vector3[] hands = { eye + aside * close + towards * 0.3f + Vector3.down * 0.02f, eye - aside * close + towards * 0.3f + Vector3.down * 0.09f };
        CatchPose.Bend(walker, face, eye - Vector3.up * (0.03f * Torn), floor, tilt, hands);
        for (int i = 0; i < 2; i++) walker.Arms[i].End.rotation = Quaternion.LookRotation(aside * (i == 0 ? -1f : 1f), -towards) * Quaternion.Euler(180f, 0f, 0f);
        // The view follows, once around and no strobe.
        Quaternion to = Quaternion.LookRotation(towards);
        Vector2 jolt = isCalm || isFewer || since < 0f ? Vector2.zero : new Vector2(Mathf.Sin(since * 47f), Mathf.Sin(since * 39f + 1f)) * (3.2f * Mathf.Exp(-since * 5f));
        return Quaternion.Slerp(before, to, Mathf.SmoothStep(0f, 1f, Time / Turned)) * Quaternion.Euler(jolt.x, jolt.y, 0f);
    }
}
