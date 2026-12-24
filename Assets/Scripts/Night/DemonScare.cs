using UnityEngine;

// The two seconds of whoever he has. Your head is torn round, he is already on his way, and his mouth opens; he bites, comes again and goes over you. Everything follows from the time, so it is the same at every frame rate.
// The light goes up once and down once: nothing flickers.
public class DemonScare
{
    // In seconds: his face is before you, he screams, he pulls back and bites, he goes over you, black, and it is done.
    const float Turned = 0.16f, Screams = 0.36f, Bites = 0.98f, Again = 1.1f, Swallows = 1.48f, Black = 1.76f;
    public const float Length = 2f, Silence = Screams;
    const float Tears = 0.1f, Far = 0.68f, Creeps = 0.44f, Near = 0.29f, Nearer = 0.225f, Inside = 0.05f;
    // How long the light around him takes to die, and how many metres you see before and after.
    const float Dies = 0.2f, SeenBefore = 16f, SeenAfter = 1.5f;

    readonly Walker walker;
    readonly Vector3 eye, towards;
    readonly Quaternion before;
    readonly float floor, danger, shake;
    readonly bool isCalm, isFewer;

    public float Time { get; private set; }
    public bool IsBlack => Time >= Black;
    public float Dark => Go(0f, Dies);
    public float Seen => Mathf.Lerp(SeenBefore, SeenAfter, Dark);
    public float SinceScream => Time - Screams;
    // Of the eyelids of whoever he has: 1 as long as it was black before.
    public float Shut => Go(Black - 0.16f, Black - 0.01f);
    public bool IsOver => Time >= Length;
    // How he looks now.
    public float Danger => Mathf.Lerp(danger, 1f, Torn);
    public float Open { get; private set; }
    // They swell a little.
    public float Bulge => 1f + Torn * (0.02f + 0.01f * Mathf.Sin(Time * 19f));
    public float Light => Mathf.Lerp(0.6f, 1.05f, Torn) * Mathf.Clamp01(Time / Turned);
    public Vector3 LampAt => eye + towards * 0.12f + Vector3.down * 0.3f;

    float Torn => Go(Screams, Screams + Tears);
    // 1 when he has pulled back with his teeth together.
    float Bite => isFewer ? 0f : Go(Bites, Bites + 0.08f) * (1f - Go(Again - 0.02f, Again + 0.07f));

    // Calm keeps the camera still, fewer keeps him further away.
    public DemonScare(Walker walker, Transform view, float danger, bool isCalm, bool isFewer)
    {
        (this.walker, this.danger, this.isCalm, this.isFewer) = (walker, danger, isCalm, isFewer);
        shake = isFewer ? 0f : isCalm ? 0.3f : 1f;
        (eye, before, floor) = (view.position, view.rotation, walker.transform.position.y);
        towards = Vector3.ProjectOnPlane(walker.transform.position - eye, Vector3.up).normalized;
        if (towards == Vector3.zero) towards = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
    }

    float Go(float from, float to) => Mathf.SmoothStep(0f, 1f, (Time - from) / (to - from));

    public Quaternion Dart(int eye)
    {
        // Both hold on to you, and shiver; now and then one jumps.
        float turn = Mathf.Floor(Time * 9f + eye * 0.5f), away = Mathf.Repeat(turn, 5f) < 4f ? 0f : 1f, shiver = 0.7f * Mathf.Sin(Time * 97f + eye);
        return Quaternion.Euler(7f * away * Mathf.Sin(turn * 12.9f) + shiver, 11f * away * Mathf.Sin(turn * 7.7f + eye), 0f);
    }

    // The camera is written again every frame, because the player also does.
    public Quaternion Show(float delta)
    {
        Time += delta;
        float torn = Torn, bite = Bite, over = Go(Swallows, Black), again = Go(Again, Again + 0.07f), tremble = torn * shake;
        // The jaw sags before it goes, then further than it can, and there it trembles.
        Open = Mathf.Lerp(0.22f * Go(Turned, Screams), 1f + 0.05f * again, torn) - 0.72f * bite + 0.05f * tremble * Mathf.Sin(Time * 41f) * Mathf.Sin(Time * 17f);
        float far = Mathf.Lerp(Mathf.Lerp(Far, Creeps, Go(0f, Screams)), Mathf.Lerp(Near - 0.045f * Mathf.InverseLerp(Screams + Tears, Bites, Time), Nearer, again), torn) + 0.11f * bite;
        far = isFewer ? Mathf.Max(far, 0.75f) : Mathf.Lerp(far, Inside, over);
        // First his eyes are level with yours. Then the middle of the open mouth comes to you.
        float down = Mathf.Lerp(-0.045f, Mathf.Lerp(0.05f, 0.13f, over), torn) - 0.05f * bite;
        Vector3 aside = Vector3.Cross(Vector3.up, towards);
        Vector3 face = eye + towards * (far + 0.02f) + Vector3.up * (down + 0.005f * tremble * Mathf.Sin(Time * 37f)) + aside * (0.008f * tremble * Mathf.Sin(Time * 44f));
        // Askew, over to the other side, and back with the bite.
        float tilt = Mathf.Lerp(14f * Go(0f, Screams), Mathf.Lerp(-9f, 11f, again), torn) + 2f * tremble * Mathf.Sin(Time * 31f);
        // His hands come in from both sides of your head.
        float close = Mathf.Lerp(0.42f, 0.27f, torn);
        Vector3[] hands = { eye + aside * close + towards * 0.3f + Vector3.up * 0.05f, eye - aside * close + towards * 0.3f + Vector3.down * 0.06f };
        CatchPose.Bend(walker, face, eye - Vector3.up * (0.03f * torn), floor, tilt, hands);
        for (int i = 0; i < 2; i++) walker.Arms[i].End.rotation = Quaternion.LookRotation(aside * (i == 0 ? -1f : 1f), -towards) * Quaternion.Euler(180f, 0f, 0f);
        // The view follows, once around, and is knocked twice.
        Quaternion to = Quaternion.LookRotation(towards);
        Vector2 jolt = isCalm || isFewer ? Vector2.zero : Knock(Time - Screams) + Knock(Time - Again);
        return Quaternion.Slerp(before, to, Go(0f, Turned)) * Quaternion.Euler(jolt.x, jolt.y, 0f);
    }

    static Vector2 Knock(float since) => since < 0f ? Vector2.zero : new Vector2(Mathf.Sin(since * 47f), Mathf.Sin(since * 39f + 1f)) * (3.2f * Mathf.Exp(-since * 6f));
}
