using UnityEngine;

// What she looks like in every moment of what she does. Everything in the places of her own body; seconds count from the moment the pose began.
public static class MaidPoses
{
    // Of Mop, that goes so many times as fast as its seconds here: first she turns to her bucket and wrings the mop out, then the floor gets it, and it is wet.
    public const float Wrings = 3.4f, Stroke = 2.7f, MopsFast = 2f;
    // Of PlaceSign: she has it, it stands, she is up again.
    public const float TakesSign = 0.85f, SignStands = 2.05f, SignLasts = 2.8f;
    // Of Pull: she has you, you are off your feet, you fall into the sack.
    public const float Has = 0.75f, Lifted = 1.5f, Drops = 2.45f, PullLasts = 3f;
    // Of Tip: the sack is over and you are out, the cart stands again.
    public const float Spills = 1.05f, TipLasts = 2.6f;
    // Of Stare: as tall as she really is.
    public const float Unfolds = 2.6f;

    // Metres in front of her: where the sign stands, where the mop goes, where whoever hides is.
    public const float SignAhead = 0.72f, MopAhead = 0.8f, Reaches = 0.95f;

    public static float In(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    public static float Stays(float t, float a, float b, float c, float d) => In(t, a, b) * (1f - In(t, c, d));
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // From -1 to 1: holds still, and is somewhere else at once.
    static float Jerk(float t, float often, float seed)
    {
        float at = t * often + 0.3f * Mathf.Sin(t * 1.7f + seed), whole = Mathf.Floor(at);
        float Some(float i) { float x = Mathf.Sin(i * 12.99f + seed * 78.2f) * 43758.55f; return (x - Mathf.Floor(x)) * 2f - 1f; }
        return Mathf.Lerp(Some(whole - 1f), Some(whole), In(at - whole, 0f, 0.16f));
    }

    // ---- Hands

    // Around something: a place on it, the way it goes on, where the palm looks and where the fingers go over it.
    static void Holds(MaidFrame now, int k, Vector3 at, Vector3 along, Vector3 palm, Vector3 over, Vector3 elbow, float shut = 0.92f)
    {
        palm = Vector3.ProjectOnPlane(palm, along).normalized;
        Vector3 fingers = Vector3.Cross(along, palm).normalized;
        if (Vector3.Dot(fingers, over) < 0f) fingers = -fingers;
        now.Hand(k, at - palm * 0.032f - fingers * 0.078f, fingers, palm, elbow, shut);
    }

    // Arms that are too long. Up: how far she has unfolded.
    public static void Hangs(MaidFrame now, int k, float up, float time)
    {
        float side = MaidFrame.Side(k), twitch = Jerk(time, 1.3f, k * 3f + 1f);
        Vector3 wrist = V(side * Mathf.Lerp(0.25f, 0.21f, up), Mathf.Lerp(0.6f, 0.78f, up), Mathf.Lerp(0.34f, 0.07f, up));
        now.Hand(k, wrist, V(0f, -1f, 0.12f + 0.05f * twitch), Vector3.right * -side, V(side * 0.35f, 0f, -1f), 0.22f + 0.13f * twitch);
    }

    // One hand on the handle behind her.
    public static void Drags(MaidFrame now, int k, Vector3 handle) => Holds(now, k, handle, Vector3.right, V(0f, -0.35f, -1f), Vector3.down, V(MaidFrame.Side(k) * 0.8f, 0.5f, -0.4f));

    public static void Pushes(MaidFrame now, int k, Vector3 handle) => Holds(now, k, handle, Vector3.right, V(0f, -0.75f, 0.65f), V(0f, -0.4f, 1f), V(MaidFrame.Side(k), 0.12f, -0.55f));

    // The left hand is the lower one while she mops.
    public static void HoldsMop(MaidFrame now, int k, Vector3 at, Vector3 along) => Holds(now, k, at, along, k == 0 ? V(0.5f, 0.1f, -0.9f) : V(-0.4f, -0.4f, 0.9f), k == 0 ? V(1f, 0f, 0.4f) : V(-1f, 0f, 0f), V(MaidFrame.Side(k), -0.1f, -0.5f));

    // The mop over her shoulder, or standing beside her.
    public static void Carries(MaidFrame now, Vector3 at, Vector3 along) => Holds(now, 0, at, along, V(1f, 0.2f, -0.3f), V(0.2f, 0f, 1f), V(-0.9f, -0.6f, -0.2f));

    // ---- The mop, where it is and which way the stick goes

    public const float ShoulderGrip = 1.27f;

    // Over her left shoulder, with the strings up behind her head.
    public static (Vector3 at, Vector3 up) MopOnShoulder(float over, float rises)
    {
        Vector3 shoulder = V(-0.185f + 0.012f * over, 1.455f + 0.014f * rises, 0.17f), grip = V(-0.2f + 0.012f * over, 1.02f + 0.01f * rises, 0.52f), up = (grip - shoulder).normalized;
        return (shoulder - up * 0.72f, up);
    }

    // From side to side, slowly, on a floor that is no longer dirty. After every second stroke she stops and listens.
    public static float Strokes(float t, out float listens)
    {
        float round = Stroke * 2f + 1.5f, at = Mathf.Repeat(t, round);
        listens = Stays(at, Stroke * 2f - 0.1f, Stroke * 2f + 0.12f, round - 0.3f, round);
        float turn = Mathf.Min(at, Stroke * 2f) / Stroke * 2f * Mathf.PI;
        return Mathf.Sin(turn - 0.22f * Mathf.Sin(2f * turn));
    }

    public static (Vector3 at, Vector3 up) MopOnFloor(float stroke)
    {
        Vector3 at = V(0.36f * stroke, MaidMop.High, MopAhead - 0.07f * stroke * stroke), hand = V(0.07f + 0.05f * stroke, 1.1f, 0.4f);
        return (at, (hand - at).normalized);
    }

    // Twice down in the bucket, then into the wringer, and round.
    public static (Vector3 at, Vector3 up) MopInBucket(float t, Vector3 water)
    {
        float plunges = 0.13f * Stays(t, 0.75f, 0.95f, 1.05f, 1.25f) + 0.13f * Stays(t, 1.25f, 1.45f, 1.55f, 1.8f), wrings = Wringing(t);
        Vector3 at = water + V(0.01f * Mathf.Sin(t * 11f) * wrings, 0.2f - plunges - 0.03f * wrings, 0f);
        return (at, V(0.1f + 0.06f * Mathf.Sin(t * 9f) * wrings, 1f, -0.42f).normalized);
    }

    static float Wringing(float t) => Stays(t, 1.9f, 2.1f, 2.65f, 2.85f);

    // ---- The body

    static void Walks(MaidFrame now, float over, float rises, float hip)
    {
        now.Hips = V(0.03f * over, hip + 0.016f * rises, -0.02f);
        now.Bend *= Quaternion.Euler(0f, 0f, -2.5f * over);
        now.Chest *= Quaternion.Euler(0f, 5f * over, 4f * over);
        now.Head *= Quaternion.Euler(4f * rises, 0f, -4f * over);
    }

    static void Breathes(MaidFrame now, float time) => now.Chest *= Quaternion.Euler(1.6f * Mathf.Sin(time * 1.5f), 0f, 0f);

    // Bent low, eyes on the floor, and now and then her head goes up without a reason.
    public static void Walk(MaidFrame now, float time, float over, float rises, float pace, bool isWatching)
    {
        float going = Mathf.Clamp01(pace / 0.3f), twitch = Jerk(time, 0.45f, 2f);
        now.Stoop(12f, 21f, 27f, 38f);
        Walks(now, over * going, rises * going, 0.955f);
        Breathes(now, time);
        now.Head *= Quaternion.Euler(0f, 16f * twitch * (1f - going * 0.4f), 5f * twitch);
        (now.Aims, now.Tilt, now.Jaw) = (isWatching ? 0.75f : 0f, isWatching ? 9f : 0f, 0.04f + 0.05f * Mathf.Abs(Jerk(time, 3.1f, 5f)));
    }

    public static void Mop(MaidFrame now, float t, float stroke, float listens, float over)
    {
        float mops = In(t, Wrings - 0.6f, Wrings), leans = Stays(t, 0.75f, 0.95f, 1.55f, 1.85f) + 0.7f * Wringing(t);
        now.Stoop(17f + 7f * leans, 24f, 28f, 34f);
        now.Hips = V(0.03f * over + 0.04f * stroke * mops, 0.93f - 0.05f * leans, -0.05f);
        now.Waist *= Quaternion.Euler(0f, 13f * stroke * mops, 0f);
        now.Chest *= Quaternion.Euler(0f, 9f * stroke * mops, -5f * stroke * mops + 6f * Mathf.Sin(t * 9f) * Wringing(t));
        // At once, and the rest of her does not move with it.
        now.Head *= Quaternion.Euler(-24f * listens, 0f, 0f);
        (now.Aims, now.Tilt, now.Jaw) = (0.95f * listens, 21f * listens, 0.05f + 0.1f * listens);
    }

    // Out of the cart, and down in front of her with stiff legs.
    public static void PlaceSign(MaidFrame now, float t, float time, Vector3 grip)
    {
        float takes = Stays(t, 0.45f, 0.7f, 0.8f, 1.05f), down = Stays(t, 1.15f, 1.85f, 2.15f, 2.7f), pats = Stays(t, 2.06f, 2.12f, 2.16f, 2.24f);
        now.Stoop(14f + 30f * down + 6f * takes, 22f + 18f * down, 27f, 36f + 26f * down);
        now.Hips = V(0f, 0.95f - 0.13f * down, -0.03f - 0.13f * down);
        Breathes(now, time);
        (now.Aims, now.Tilt, now.Jaw) = (0.9f * In(t, 2.2f, 2.35f), 13f * In(t, 2.2f, 2.4f), 0.05f);
        for (int k = 0; k < 2; k++)
        {
            float side = MaidFrame.Side(k);
            Hangs(now, k, 0f, time);
            var there = new MaidFrame();
            Holds(there, k, grip + V(side * 0.055f, -0.05f * pats, 0f), Vector3.right, V(0f, -1f, 0.25f), V(0f, -0.25f, 1f), V(side, 0.1f, -0.6f), 0.7f);
            now.MixHand(k, now, there, Stays(t, 0.35f, 0.7f, 2.16f, 2.45f));
        }
    }

    // She bends down to where you hide, her face comes first, and then you are lifted by your collar.
    public static void Pull(MaidFrame now, float t, Vector3 collar, Vector3 handleL, Vector3 handleR)
    {
        float reaches = In(t, 0.05f, 0.6f), has = In(t, Has - 0.1f, Has), lifts = In(t, Has + 0.1f, Lifted), lets = In(t, Drops, Drops + 0.25f), low = reaches * (1f - lifts), puts = Stays(t, 2.1f, 2.4f, 2.5f, 2.9f);
        now.Stoop(14f + 26f * low - 10f * lifts + 18f * puts, 22f + 16f * low - 12f * lifts + 10f * puts, 26f + 8f * low - 10f * lifts + 8f * puts, 36f + 32f * low - 14f * lifts);
        now.Hips = V(0.02f, 0.95f - 0.17f * low + 0.03f * lifts, -0.04f - 0.05f * low + 0.05f * lifts);
        now.Chest *= Quaternion.Euler(0f, 14f * lifts * (1f - lets), 0f);
        (now.Aims, now.Tilt, now.Jaw) = (0.95f, 28f * Stays(t, 0.3f, 0.7f, 2.3f, 2.8f), 0.12f + 0.88f * Stays(t, 0.35f, 0.72f, 1.2f, 1.9f) + 0.25f * lifts * (1f - lets));
        for (int k = 0; k < 2; k++)
        {
            float side = MaidFrame.Side(k);
            // Open claws first, then shut.
            now.Hand(k, V(side * 0.3f, 0.75f, 0.35f), V(0f, -0.5f, 1f), V(-side * 0.6f, -0.7f, 0f), V(side, 0.4f, -0.5f), 0.1f);
            var there = new MaidFrame();
            there.Hand(k, collar + V(side * 0.075f, 0.06f, -0.13f), V(-side * 0.25f, -0.3f, 1f), V(-side, -0.25f, 0f), V(side, 0.45f, -0.4f), Mathf.Lerp(-0.25f, 0.85f, has) * (1f - lets) - 0.15f * lets);
            now.MixHand(k, now, there, reaches);
        }
        var pushes = new MaidFrame();
        Pushes(pushes, 0, handleL);
        Pushes(pushes, 1, handleR);
        for (int k = 0; k < 2; k++) now.MixHand(k, now, pushes, In(t, Drops + 0.2f, PullLasts));
    }

    // Stretched out by the collar, on the way to her cart. Up: how far he is off the floor.
    public static void Carry(MaidFrame now, float time, float up, float over, float rises, float pace, Vector3 collar)
    {
        float going = Mathf.Clamp01(pace / 0.3f);
        now.Stoop(4f, 10f, 16f, 22f);
        Walks(now, over * going, rises * going, 0.98f);
        now.Chest *= Quaternion.Euler(0f, -12f, 0f);
        (now.Aims, now.Tilt, now.Jaw) = (0.95f, 16f, 1f - 0.6f * up + 0.05f * Jerk(time, 3f, 6f));
        for (int k = 0; k < 2; k++) now.Hand(k, collar + V(MaidFrame.Side(k) * 0.075f, 0.06f, -0.13f), V(-MaidFrame.Side(k) * 0.25f, -0.3f, 1f), V(-MaidFrame.Side(k), -0.25f, 0f), V(MaidFrame.Side(k), 0.45f, -0.4f), 0.85f);
    }

    // Up at once, the mop above her head and her mouth as far open as it goes.
    public static void Warn(MaidFrame now, float t, float time)
    {
        float up = In(t, 0f, 0.28f), shivers = Mathf.Sin(time * 47f) * up;
        now.Stoop(Mathf.Lerp(12f, -4f, up), Mathf.Lerp(21f, -6f, up), Mathf.Lerp(27f, 4f, up), Mathf.Lerp(38f, -8f, up));
        now.Hips = V(0f, Mathf.Lerp(0.955f, 0.99f, up), -0.02f);
        now.Chest *= Quaternion.Euler(1.2f * shivers, 0f, 1.5f * shivers);
        (now.Aims, now.Tilt, now.Jaw) = (0.95f, 12f * up + 2f * shivers, up);
        Claws(now, up, shivers);
    }

    // Head first, one long arm out before her.
    public static void Lunge(MaidFrame now, float time, float over, float rises)
    {
        now.Stoop(16f, 18f, 12f, -4f);
        Walks(now, over, rises, 0.93f);
        now.Chest *= Quaternion.Euler(0f, -14f, 0f);
        (now.Aims, now.Tilt, now.Jaw) = (0.95f, 10f * Jerk(time, 4f, 3f), 0.85f + 0.15f * Mathf.Sin(time * 31f));
        Claws(now, 1f, Mathf.Sin(time * 23f));
    }

    static void Claws(MaidFrame now, float up, float shivers) => now.Hand(1, V(0.24f + 0.02f * shivers, Mathf.Lerp(0.75f, 1.38f, up), Mathf.Lerp(0.3f, 0.62f, up)), V(-0.15f, -0.1f, 1f), V(-0.3f, -1f, 0f), V(1f, -0.3f, -0.4f), -0.15f + 0.1f * shivers);

    // High behind her head, ready to come down.
    public static (Vector3 at, Vector3 up) MopRaised(float shivers)
    {
        Vector3 grip = V(-0.26f, 1.72f + 0.02f * shivers, 0.2f), up = V(0.12f, -0.62f, 0.72f).normalized;
        return (grip - up * RaisedGrip, up);
    }

    public const float RaisedGrip = 1.05f;

    // Behind the handle, with her face over it, to whoever sits there.
    public static void Push(MaidFrame now, float time, float over, float rises, float pace)
    {
        float going = Mathf.Clamp01(pace / 0.3f), twitch = Jerk(time, 0.35f, 7f);
        now.Stoop(17f, 23f, 24f, 30f);
        Walks(now, over * going, rises * going, 0.945f);
        now.Hips += V(0f, 0f, -0.1f);
        Breathes(now, time);
        (now.Aims, now.Tilt, now.Jaw) = (0.92f, 17f * twitch, 0.16f + 0.16f * Mathf.Max(0f, twitch) + 0.03f * Mathf.Sin(time * 1.5f));
    }

    // How far the cart is over: a heave, and then she shakes it out.
    public static float Tipped(float t) => Stays(t, 0.4f, Spills, 1.75f, 2.35f) * (1f + 0.07f * Mathf.Sin(t * 21f) * Stays(t, 1.05f, 1.12f, 1.5f, 1.7f));

    public static void Tip(MaidFrame now, float t)
    {
        float up = Tipped(t), low = Stays(t, 0.05f, 0.35f, 0.42f, 0.8f);
        now.Stoop(17f + 12f * low - 11f * up, 23f + 6f * low - 15f * up, 24f - 12f * up, 30f - 8f * up);
        now.Hips = V(0f, 0.945f - 0.1f * low + 0.035f * up, -0.1f - 0.04f * low + 0.05f * up);
        (now.Aims, now.Tilt, now.Jaw) = (0.85f, -14f * up, 0.14f + 0.45f * up);
    }

    // Everything stops. Then she gets up, and up, and her head goes over to one side, and her mouth comes open as far as the string lets it.
    public static void Stare(MaidFrame now, float t, float time)
    {
        float up = In(t, 0.7f, Unfolds), late = In(t, 2.2f, 6f);
        now.Stoop(Mathf.Lerp(12f, 1f, up), Mathf.Lerp(21f, 2f, up), Mathf.Lerp(27f, 7f, up), Mathf.Lerp(40f, 4f, up));
        now.Hips = V(0f, Mathf.Lerp(0.955f, 0.985f, up), -0.01f);
        now.Chest *= Quaternion.Euler(0.8f * Mathf.Sin(time * 1.1f), 0f, 0f);
        (now.Aims, now.Tilt, now.Jaw) = (In(t, 0f, 0.14f), 34f * In(t, 1.6f, 4.6f) + 1.5f * Jerk(time, 1.7f, 4f) * late, 0.05f + 0.7f * late * late + 0.02f * Jerk(time, 4f, 2f) * late);
    }
}
