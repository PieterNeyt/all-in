using UnityEngine;

// Seconds after the mouth got its tooth.
public static class ToothTimes
{
    public const float Tastes = 0.45f, Chews = 2.1f, Swallows = 4.35f, Yawns = 4.9f, Tears = 5.7f, Ends = 8.4f;
}

// How the mouth before the throne room stands: a ring of flesh that is cut below in the middle. Shut it is a grin before the door; torn open it lies around the arch, and everything of it is outside the opening.
// Origin on the floor in the middle of the door, x to the left of whoever stands before it, z to him.
public static class ToothShape
{
    // From the cut along the lower left teeth, a corner, the upper teeth and back on the other side.
    public const int Lowers = 5, Uppers = 13, Count = 2 * Lowers + Uppers + 8, FirstUpper = Lowers + 4, Hole = FirstUpper + 7;
    // Where the teeth meet, and the ends of the grin.
    public const float Bite = 1.3f, CornerX = 1.36f, Peels = 74f;
    const float UpperPitch = 0.17f, LowerPitch = 0.195f, Tall = 0.6f, Deep = 0.6f;
    // Of the opening: half as wide, where the arch begins and how high it is. Beside it the middle of the flesh is so far from the edge, and less at the top.
    const float Half = 1.2f, Spring = 1.55f, Top = 3.3f, Beside = 0.255f, Above = 0.21f, Lowest = 0.14f, CornerHigh = 1.18f;

    public struct Stance
    {
        // How far the teeth are apart in metres, and from 0 to 1 how far it is torn open.
        public float Gape, Torn;
        // The lower jaw aside and up, and how far all lips curl back in degrees.
        public float Slide, Lift, Curl;
        // From -1 to 1, and where along the ring it swallows, from 0 to 1.
        public float Breath, Wave;
        // Of everything, in metres.
        public float Shiver;
    }

    static readonly Vector2[] shut = new Vector2[Count], open = new Vector2[Count];
    static readonly float[] turnShut = new float[Count], turnOpen = new float[Count];

    static ToothShape()
    {
        for (int i = 0; i <= Count / 2; i++)
        {
            Vector2 at = Shut(i);
            (shut[i], shut[Count - 1 - i]) = (at, new Vector2(-at.x, at.y));
        }
        // It sneers on one side.
        for (int i = 0; i < Count; i++) shut[i].y += 0.045f * Mathf.Sin(shut[i].x * 2.3f + 0.9f) * (shut[i].y > Bite ? 1f : 0.55f);
        for (int i = 0; i <= Count / 2; i++)
        {
            Vector2 at = Around(Way(i), out float turn);
            (open[i], open[Count - 1 - i]) = (at, new Vector2(-at.x, at.y));
            (turnOpen[i], turnOpen[Count - 1 - i]) = (turn, 180f - turn);
        }
        for (int i = 0; i < Count; i++)
        {
            // The two ends lie against each other.
            Vector2 along = i == 0 || i == Count - 1 ? Vector2.left : shut[i + 1] - shut[i - 1];
            turnShut[i] = Mathf.Atan2(-along.x, along.y) * Mathf.Rad2Deg;
            turnShut[i] = turnOpen[i] + Mathf.DeltaAngle(turnOpen[i], turnShut[i]);
        }
    }

    public static bool IsUpper(int i) => i >= FirstUpper && i < FirstUpper + Uppers;
    public static bool HasTooth(int i) => IsUpper(i) || i >= 1 && i <= Lowers || i >= Count - 1 - Lowers && i <= Count - 2;

    // The half where x is below zero.
    static Vector2 Shut(int i)
    {
        if (i == 0) return new Vector2(-0.02f, Under(0f));
        if (i <= Lowers) return new Vector2(-(i - 0.5f) * LowerPitch, Under((i - 0.5f) * LowerPitch));
        if (i == Lowers + 1) return new Vector2(-1.17f, Bite - 0.31f);
        if (i == Lowers + 2) return new Vector2(-CornerX, Bite + 0.02f);
        if (i == Lowers + 3) return new Vector2(-1.2f, Bite + 0.36f);
        float x = (i - Count / 2) * UpperPitch;
        return new Vector2(x, Bite + Tall * Bow(x));
    }

    static float Under(float x) => Bite - Deep * Bow(x);
    static float Bow(float x) => Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(x) / 1.42f, 2.8f), 0.55f);

    // How far along the edge of the opening, from the floor, as a part of the way to the top.
    static float Way(int i)
    {
        if (i <= Lowers) return Mathf.Lerp(Lowest, 0.92f, i / (float)Lowers);
        if (i == Lowers + 1) return 1.06f;
        if (i == Lowers + 2) return CornerHigh;
        if (i == Lowers + 3) return 1.36f;
        return Mathf.Lerp(1.55f, Length, (i - FirstUpper) / (float)(Uppers / 2));
    }

    // The arch is a piece of a circle around this place beside it.
    const float Aside = (Top - Spring) * (Top - Spring) / (2f * Half) - Half / 2f, Radius = Half + Aside;
    static float Length => Spring + (Radius + Above) * Mathf.Acos(Aside / (Radius + Above));

    static Vector2 Around(float way, out float turn)
    {
        turn = 0f;
        if (way <= Spring) return new Vector2(-Half - Beside, way);
        float far = Radius + Mathf.Lerp(Beside, Above, (way - Spring) / (Length - Spring)), angle = (way - Spring) / (Length - Spring) * Mathf.Acos(Aside / (Radius + Above));
        turn = -angle * Mathf.Rad2Deg;
        return new Vector2(Aside - far * Mathf.Cos(angle), Spring + far * Mathf.Sin(angle));
    }

    // Along the shut ring, for the model: place from 0 to Count - 1. Inward is where the teeth point.
    public static Vector3 Along(float place, out Vector3 inward)
    {
        int i = Mathf.Clamp((int)place, 0, Count - 2);
        float f = place - i;
        Vector2 a = shut[Mathf.Max(i - 1, 0)], b = shut[i], c = shut[i + 1], d = shut[Mathf.Min(i + 2, Count - 1)];
        inward = Inward(Mathf.LerpAngle(turnShut[i], turnShut[i + 1], f));
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
    }

    static Vector3 Inward(float turn) => new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad), 0f);

    // Of a bone: y points where its tooth points, z to whoever stands before the door.
    public static void Place(int i, in Stance now, out Vector3 at, out Quaternion turn, out float size)
    {
        Vector2 a = shut[i], b = open[i], corner = new Vector2(Mathf.Sign(a.x) * CornerX, Bite);
        bool isLow = a.y < Bite;
        float middle = 1f - Mathf.Pow(Mathf.Clamp01(Mathf.Abs(a.x) / CornerX), 2f), torn = now.Torn, low = isLow ? Mathf.Clamp01((Bite - a.y) / 0.4f) : 0f;
        a += new Vector2(now.Slide * low, (isLow ? -0.55f : 0.45f) * now.Gape * middle + now.Lift * low);
        Vector2 flat;
        if (isLow)
        {
            // Half a jaw turns around its corner.
            Vector2 from = a - corner, to = b - corner;
            float angle = Mathf.LerpUnclamped(Mathf.Atan2(from.y, from.x), Near(Mathf.Atan2(to.y, to.x), Mathf.Atan2(from.y, from.x)), torn), far = Mathf.LerpUnclamped(from.magnitude, to.magnitude, torn);
            flat = corner + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
        }
        else flat = Vector2.LerpUnclamped(a, b, torn);
        float wave = Mathf.Exp(-Mathf.Pow((i / (Count - 1f) - now.Wave) / 0.07f, 2f)), own = i * 2.4f, much = Mathf.Clamp01(torn);
        at = new Vector3(flat.x, flat.y, 0.14f * Mathf.Sin(Mathf.PI * much) + 0.05f * wave + 0.012f * now.Breath * (0.6f + 0.4f * Mathf.Sin(own)));
        at += new Vector3(Mathf.Sin(own + Time.time * 41f), Mathf.Sin(own * 1.7f + Time.time * 37f), 0f) * now.Shiver;
        float peel = Mathf.LerpUnclamped(now.Curl + now.Gape * 34f * middle, Peels + 3f * now.Breath + 5f * Mathf.Sin(own), torn);
        turn = Quaternion.LookRotation(Vector3.forward, Inward(Mathf.LerpUnclamped(turnShut[i], turnOpen[i], torn))) * Quaternion.Euler(peel, 0f, 0f);
        size = 1f + 0.015f * now.Breath + 0.07f * wave;
    }

    static float Near(float angle, float to) => to + Mathf.DeltaAngle(to * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
}
