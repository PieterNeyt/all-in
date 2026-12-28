using UnityEngine;

// What he can be busy with. The first thirteen are chores: he picks them himself when nobody needs him.
public enum GeraldAct : byte { Wipe, Coins, Polish, Write, Scratch, Warm, Watch, Doze, Elbow, Door, Scales, Rain, Behind, Rest, Greet, Wave, Goods, Sold, Bought, TooDear, Freeze, Duck, Gift }

// Every act as a pose at a moment: seconds since it began in, what he wants out. Nothing in here remembers anything, so everybody sees the same. In the space of the window.
public static class GeraldActs
{
    public const int Chores = 13;
    const float Plank = GeraldPlace.Plank, Bars = GeraldPlace.Bars;

    static readonly Vector3 Up = Vector3.up, Down = Vector3.down, Ahead = Vector3.forward, Right = Vector3.right, Left = Vector3.left;
    static readonly float[] Lasts = { 9.5f, 0f, 9f, 11.5f, 5f, 9f, 8f, 13.5f, 11f, 7.5f, 7.5f, 7f, 5f, 0f, 3.1f, 3.2f, 0f, 5.2f, 3.6f, 2.9f, 0f, 0f, 0f };
    // Where his eyes go when they have nothing to do.
    static readonly Vector3[] Idly = { V(-1.6f, 0.4f, 3f), V(0.9f, 1.2f, 2.8f), V(0.25f, 1.2f, 0.2f), V(-0.2f, 1.25f, -0.12f), V(0.1f, 3.4f, 0.4f), V(2.4f, 1.6f, 1.8f), V(-0.35f, 1.2f, 0.2f), V(0.1f, 1.1f, -0.2f), V(-2.2f, 1.7f, 1.4f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static float Length(GeraldAct act) => Lasts[(int)act];

    // A number from 0 to 1 that is the same everywhere.
    public static float Chance(uint seed, uint which)
    {
        uint z = seed * 0x9E3779B9 + which * 0x85EBCA6B;
        z = (z ^ z >> 16) * 0x21F0AAAD;
        z = (z ^ z >> 15) * 0x735A2D97;
        return ((z ^ z >> 15) & 0xFFFFFF) / 16777216f;
    }

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    // 1 between the two, soft at both ends.
    static float While(float t, float from, float to, float soft = 0.3f) => Ease(from - soft, from, t) * (1f - Ease(to, to + soft, t));
    // Down and up again, so many times, less every time.
    static float Nods(float t, int count, float each = 0.42f)
    {
        if (t <= 0f || t >= count * each) return 0f;
        float s = Mathf.Sin(t / each * Mathf.PI);
        return s * s * (1f - 0.28f * Mathf.Floor(t / each));
    }

    static GeraldHand At(int place, Vector3 at, GeraldTouch with, Vector3 fingers, Vector3 palm, float open = 0f, GeraldThing holds = GeraldThing.None) =>
        new GeraldHand { Place = place, At = at, With = with, Fingers = fingers.normalized, Palm = palm, Open = open, Holds = holds, Haste = 1f, Pinch = with is GeraldTouch.Pinch or GeraldTouch.Point ? 1f : 0f };

    static GeraldHand Elbow(this GeraldHand hand, float x, float y, float z)
    {
        hand.Elbow = V(x, y, z);
        return hand;
    }

    static GeraldHand OnBarOf(this GeraldHand hand, float side)
    {
        hand.Bar = (int)side;
        return hand;
    }

    // Around the bar in the middle, which somebody has bent.
    static GeraldHand OnBar(float side, float high, float grip = 0f) => At(10 + Mathf.RoundToInt(high * 50f), V(side * GeraldPlace.BarAt(high), high, Bars), GeraldTouch.Fist, V(-side * 0.1f, 0.42f - 0.5f * (high - 1.5f), 0.9f), V(-side, 0.05f, 0f), 0.12f - grip).Elbow(side, -0.75f, -0.25f).OnBarOf(side);
    static GeraldHand OnPlank(float side, float x, float open = 0.8f) => At(200 + Mathf.RoundToInt(x * 50f), V(x, Plank, -0.205f), GeraldTouch.Palm, V(-side * 0.25f, 0.06f, 0.95f), Down, open).Elbow(side, -0.2f, -0.5f);

    // Nothing to do: how he sits this time.
    public static GeraldPose Rest(float t, uint seed, float clock)
    {
        float a = Chance(seed, 1), b = Chance(seed, 2), c = Chance(seed, 3);
        var p = new GeraldPose
        {
            Lean = 9f + 3f * c, Slump = 0.35f + 0.25f * Chance(seed, 4), Shift = V(0f, 0f, -0.01f), Follows = 0.82f, Breath = 1f, Lamp = 1f, Haste = 1f, Lids = 0.06f,
            Left = a < 0.75f ? OnBar(-1f, 1.44f + 0.06f * Mathf.Floor(a * 4f)) : OnPlank(-1f, -0.06f), Right = b < 0.65f ? OnBar(1f, 1.48f + 0.06f * Mathf.Floor(b * 4f)) : OnPlank(1f, 0.1f),
        };
        // Every few seconds something else, for ever.
        float warped = clock / 3.4f + 0.3f * Mathf.Sin(clock * 0.37f);
        p.Looks = Idly[(int)(Chance((uint)Mathf.FloorToInt(warped) + 7u, 5) * Idly.Length)];
        // A hand that has held on for long takes hold again.
        float again = Mathf.Repeat(clock, 7.3f + 2f * a);
        p.Left.Open += 0.35f * While(again, 0.2f, 0.35f, 0.15f);
        p.Right.Open += 0.35f * While(again, 3.4f, 3.55f, 0.15f);
        return p;
    }

    // Changes the pose of Rest into that of a chore or of an answer. Eye is whoever is in front of him.
    public static void Fill(ref GeraldPose p, GeraldAct act, float t, uint seed, GeraldBody he, Vector3 eye)
    {
        switch (act)
        {
            case GeraldAct.Wipe: Wipe(ref p, t, seed); break;
            case GeraldAct.Polish: Polish(ref p, t, eye); break;
            case GeraldAct.Write: Write(ref p, t); break;
            case GeraldAct.Scratch: Scratch(ref p, t, he); break;
            case GeraldAct.Warm: Warm(ref p, t); break;
            case GeraldAct.Watch: Watch(ref p, t, he); break;
            case GeraldAct.Doze: Doze(ref p, t); break;
            case GeraldAct.Elbow: LeanOnElbow(ref p, t, he); break;
            case GeraldAct.Door: Door(ref p, t); break;
            case GeraldAct.Scales: Scales(ref p, t); break;
            case GeraldAct.Rain: Rain(ref p, t); break;
            case GeraldAct.Behind: Behind(ref p, t, seed); break;
            case GeraldAct.Greet: Greet(ref p, t, he, eye); break;
            case GeraldAct.Wave: Wave(ref p, t, eye); break;
            case GeraldAct.TooDear: TooDear(ref p, t, eye); break;
        }
    }

    static void Wipe(ref GeraldPose p, float t, uint seed)
    {
        // The bar of his own cage, up and down, never quite the same, and then one spot that does not come off.
        float way = t * 4.1f + 0.7f * Mathf.Sin(t * 0.9f + seed % 7u), hard = While(t, 5.4f, 7.8f);
        float y = Mathf.Lerp(1.46f + 0.085f * Mathf.Sin(way), 1.53f + 0.014f * Mathf.Sin(t * 17f), hard);
        p.Right = At(30, V(GeraldPlace.BarAt(y) + 0.014f, y, Bars), GeraldTouch.Rag, V(-0.35f, 0.3f, 0.9f), V(-1f, 0.05f, -0.2f), 0f, GeraldThing.Rag).Elbow(1f, -0.4f, -0.4f).OnBarOf(1f);
        (p.Lean, p.Slump, p.Shift) = (6f + 3f * hard, 0.5f, V(-0.025f, 0f, -0.04f));
        p.Roll = (y - 1.46f) * 22f;
        // Leans back and looks at his work.
        float proud = While(t, 8.2f, 9.2f);
        p.Looks = V(GeraldPlace.BarAt(y), y, Bars);
        (p.Tilt, p.Brows, p.Squint, p.Lean) = (8f * hard - 9f * proud, 0.4f * proud, 0.4f * hard, p.Lean - 5f * proud);
    }

    static void Polish(ref GeraldPose p, float t, Vector3 eye)
    {
        // Rubs, holds it against the light, breathes on it, rubs again.
        float look = Mathf.Max(While(t, 3.2f, 4.7f), While(t, 7.2f, 8.4f)), rubs = Mathf.Sin(t * 10.5f + Mathf.Sin(t * 2.3f)) * (1f - look);
        Vector3 along = V(0.55f, 0.8f, 0.05f).normalized, spoon = V(-0.055f, 1.4f + 0.07f * look, -0.215f + 0.01f * look);
        p.Left = At(40, spoon, GeraldTouch.Fist, V(0.15f - 0.4f * look, 0.15f, 0.95f), Vector3.Cross(along, V(0.15f - 0.4f * look, 0.15f, 0.95f)), 0f, GeraldThing.Spoon).Elbow(-1f, -0.45f, -0.5f);
        p.Right = look > 0.5f ? At(42, V(0.15f, 1.3f, -0.2f), GeraldTouch.Fist, V(-0.3f, 0.3f, 0.9f), V(-1f, 0f, 0f), 0f, GeraldThing.Rag).Elbow(1f, -0.6f, -0.2f)
            : At(41, spoon + along * (0.125f + 0.03f * rubs) + V(0.012f, 0f, -0.004f), GeraldTouch.Rag, V(-0.35f, 0.45f, 0.8f), V(-0.8f, 0.35f, -0.5f), 0f, GeraldThing.Rag).Elbow(1f, -0.35f, -0.2f);
        (p.Lean, p.Slump, p.Shift) = (3f, 0.55f - 0.25f * look, V(0f, 0f, -0.05f));
        p.Looks = spoon + along * 0.13f;
        (p.Tilt, p.Squint) = (-11f * look, 0.55f * look);
        p.Roll = rubs * 0.8f;
    }

    static void Write(ref GeraldPose p, float t)
    {
        Quaternion lies = Quaternion.Euler(-24f, 0f, 0f);
        Vector3 middle = V(0.03f, 1.315f, -0.205f);
        // Three lines, and in between he has to think.
        float thinks = Mathf.Max(While(t, 4.3f, 5.6f), While(t, 8.6f, 9.4f));
        int line = t < 4.6f ? 0 : t < 7f ? 1 : 2;
        float along = Mathf.Repeat((t - (line == 0 ? 1.8f : line == 1 ? 5.9f : 7.3f)) / 2.4f, 1f), letters = Mathf.Sin(t * 23f) + 0.5f * Mathf.Sin(t * 37f);
        Vector3 tip = middle + lies * V(-0.035f + 0.085f * along, 0.004f, 0.022f - 0.016f * line + 0.003f * letters);
        p.Left = At(50, middle + lies * V(-0.082f, 0f, 0f), GeraldTouch.Pinch, lies * V(0f, -1f, 0.2f), lies * Right, 0.1f, GeraldThing.Book).Elbow(-1f, -0.35f, -0.35f);
        p.Right = thinks > 0.5f ? At(52, V(0.13f, 1.48f, -0.2f), GeraldTouch.Point, V(-0.5f, 0.45f, 0.6f), V(-0.9f, 0f, -0.4f), 0f, GeraldThing.Pencil).Elbow(1f, -0.8f, -0.1f)
            : At(51, tip, GeraldTouch.Point, V(-0.45f, -0.35f, 0.85f), V(-0.55f, -0.8f, -0.2f), 0f, GeraldThing.Pencil).Elbow(1f, -0.35f, -0.35f);
        (p.Lean, p.Slump, p.Shift) = (5f, 0.6f - 0.3f * thinks, V(-0.01f, 0f, -0.05f));
        p.Looks = t > 10.4f ? V(0.2f, 1.7f, 2f) : thinks > 0.5f ? V(0.5f, 2.5f, 0.6f) : tip;
        (p.Tilt, p.Brows) = (6f - 13f * thinks, 0.6f * thinks);
        // The full stop.
        p.Nod = 5f * Nods(t - 10.2f, 1, 0.3f);
    }

    static void Scratch(ref GeraldPose p, float t, GeraldBody he)
    {
        float busy = While(t, 0.8f, 2.3f, 0.2f) + While(t, 2.9f, 3.9f, 0.2f), up = Mathf.Sin(t * 27f) * 0.013f * busy;
        p.Right = t > 4.2f ? p.Right : At(60, he.OfBody(V(0.078f, 0.515f + up, -0.035f)), GeraldTouch.Tips, he.HeadTurn * V(-0.55f, 0.35f, -0.75f), he.HeadTurn * V(-0.7f, -0.6f, 0.1f), 0.5f).Elbow(1f, 0.15f, 0.35f);
        (p.Tilt, p.Lids, p.Shoulders) = (-13f * While(t, 0.7f, 4f), 0.5f * busy, 0.25f * While(t, 0.5f, 3.9f));
        p.Roll = -2.5f * While(t, 0.7f, 3.9f);
        p.Lean = 7f;
    }

    static void Warm(ref GeraldPose p, float t)
    {
        Vector3 fire = V(-0.2f, 1.27f, -0.12f);
        float rub = Mathf.Sin(t * 13f);
        // Around the glass, then against each other, then around the glass again.
        if (t < 4.4f || t > 6.9f)
        {
            float near = 0.012f * Mathf.Sin(t * 1.9f);
            p.Left = At(70, fire + V(-0.105f - near, 0.035f, -0.095f), GeraldTouch.Palm, V(0.1f, 0.35f, 0.9f), V(0.85f, -0.1f, 0.35f), 0.85f).Elbow(-1f, -0.1f, -0.5f);
            p.Right = At(71, fire + V(0.115f + near, 0.045f, -0.11f), GeraldTouch.Palm, V(-0.3f, 0.3f, 0.9f), V(-0.85f, -0.1f, 0.4f), 0.85f).Elbow(1f, -0.6f, -0.3f);
        }
        else
        {
            p.Left = At(72, V(-0.052f, 1.4f + 0.018f * rub, -0.2f + 0.012f * rub), GeraldTouch.Palm, V(0.35f, 0.75f, 0.5f), V(1f, -0.35f, 0f), 0.8f).Elbow(-1f, -0.6f, -0.3f);
            p.Right = At(73, V(-0.034f, 1.4f - 0.018f * rub, -0.2f - 0.012f * rub), GeraldTouch.Palm, V(-0.35f, 0.75f, 0.5f), V(-1f, -0.35f, 0f), 0.8f).Elbow(1f, -0.6f, -0.3f);
        }
        float blows = While(t, 4.9f, 5.7f);
        (p.Lean, p.Slump, p.Shift, p.Turn) = (5f, 0.6f, V(-0.035f, 0f, -0.045f), -7f);
        (p.Shoulders, p.Looks, p.Follows) = (0.45f + 0.25f * blows, t < 4.4f || t > 6.9f ? fire : V(-0.04f, 1.42f, -0.18f), 0.9f);
        p.Lids = 0.3f * While(t, 1.6f, 4f) + 0.35f * blows;
    }

    static void Watch(ref GeraldPose p, float t, GeraldBody he)
    {
        // It says something he does not believe. He knocks on it and holds it to his ear.
        bool isAtEar = t > 3.9f && t < 5.7f;
        Vector3 at = V(-0.05f, 1.43f, -0.2f), knock = V(0f, 0f, 0.022f * (While(t, 2.75f, 2.8f, 0.09f) + While(t, 3.1f, 3.15f, 0.09f) - 1f));
        p.Left = isAtEar ? At(81, he.OfHead(V(-0.155f, 0.12f, 0.035f)), GeraldTouch.Pinch, he.HeadTurn * V(0.3f, 0.85f, 0.35f), he.HeadTurn * V(0.75f, -0.5f, -0.1f), 0.1f, GeraldThing.Watch).Elbow(-1f, -0.5f, 0.2f)
            : At(80, at, GeraldTouch.Pinch, V(0.45f, 0.3f, 0.8f), V(0.75f, 0.45f, -0.45f), 0.1f, GeraldThing.Watch).Elbow(-1f, -0.1f, -0.5f);
        if (t > 2.1f && t < 3.7f) p.Right = At(82, at + V(0.065f, 0.02f, -0.02f) + knock, GeraldTouch.Tips, V(-0.6f, 0.2f, 0.75f), V(-0.6f, -0.6f, -0.4f), 0.45f).Elbow(1f, -0.6f, -0.2f);
        (p.Lean, p.Slump, p.Shift) = (3f, 0.5f, V(0f, 0f, -0.045f));
        p.Looks = isAtEar ? V(0.9f, 2.1f, 1.2f) : t < 6.8f ? at + V(0.03f, 0.01f, 0f) : V(0.1f, 1.7f, 2f);
        p.Tilt = 13f * While(t, 4.4f, 5.6f);
        p.Shake = 7f * Mathf.Sin((t - 5.9f) * 9f) * While(t, 6f, 6.7f, 0.2f);
        p.Brows = While(t, 1.4f, 3.6f) * 0.6f;
    }

    static void Doze(ref GeraldPose p, float t)
    {
        const float Wakes = 10.3f;
        // His head goes down in three steps, and comes up again a little after each.
        float sinks = 9f * Ease(1.6f, 3.4f, t) - 5f * While(t, 3.75f, 3.9f, 0.25f) + 11f * Ease(4.4f, 6f, t) - 6f * While(t, 6.35f, 6.5f, 0.25f) + 14f * Ease(7f, 9.2f, t), asleep = Ease(1f, 4.5f, t);
        if (t < Wakes)
        {
            (p.Looks, p.Follows) = (V(0f, 1.2f, 0.6f), 0.7f);
            (p.Nod, p.Lids, p.Slump, p.Breath, p.Roll, p.Tilt) = (sinks, Mathf.Lerp(0.25f, 1f, Mathf.Max(asleep, 0f)) - 0.35f * While(t, 3.75f, 3.9f, 0.2f), 0.4f + 0.8f * asleep, 1f - 0.45f * asleep, 3f * asleep, 9f * asleep);
            p.Left = OnBar(-1f, 1.5f);
            // One hand slowly lets go.
            p.Right = t < 7.4f ? OnBar(1f, 1.54f) : OnPlank(1f, 0.12f, 0.75f);
            p.Shoulders = -0.3f * asleep;
            return;
        }
        float since = t - Wakes;
        (p.Haste, p.Lids, p.Brows, p.Shoulders, p.Lean, p.Slump) = (2.4f - 1.4f * Ease(0f, 1f, since), -0.28f * (1f - Ease(0.9f, 1.8f, since)), 1f - Ease(0.8f, 1.6f, since), 0.8f - 0.8f * Ease(0.5f, 1.6f, since), 4f, 0.05f + 0.3f * Ease(1f, 2.4f, since));
        p.Nod = -9f * (1f - Ease(0.1f, 0.7f, since));
        p.Looks = since < 0.55f ? V(1.3f, 1.6f, 1.6f) : since < 1.2f ? V(-1.6f, 1.6f, 1.5f) : since < 1.7f ? V(0f, 1.6f, 2.4f) : V(0.1f, 1.1f, 0.1f);
        (p.Left, p.Right) = (OnBar(-1f, 1.5f, 0.1f), OnBar(1f, 1.56f, 0.1f));
        p.Breath = 2.2f - Ease(0.5f, 2.6f, since);
    }

    static void LeanOnElbow(ref GeraldPose p, float t, GeraldBody he)
    {
        float in_ = Ease(0f, 1.2f, t) * (1f - Ease(9.9f, 10.8f, t));
        (p.Lean, p.Slump, p.Roll, p.Shift, p.Turn) = (10f, 0.8f, -6f * in_, V(0.03f, -0.015f, -0.05f), -5f * in_);
        // His cheek on his fist, and four fingers that wait.
        if (t < 10f) p.Right = At(90, he.OfHead(V(0.088f, 0.032f, 0.05f)), GeraldTouch.Fist, V(-0.25f, 0.9f, 0.1f), V(-0.5f, 0f, -0.85f)).Elbow(0.9f, -1f, 0f);
        float beat = Mathf.Repeat(t, 1.7f), drums = beat < 0.75f ? Mathf.Abs(Mathf.Sin(beat / 0.75f * Mathf.PI * 3f)) : 0f;
        p.Left = At(91, V(-0.02f, 1.259f + 0.014f * drums, Bars), GeraldTouch.Tips, V(0.15f, -0.4f - 0.1f * drums, 0.9f), V(0f, -0.9f, -0.4f), 0.5f).Elbow(-1f, 0f, -0.5f);
        (p.Tilt, p.Lids, p.Follows) = (-10f * in_, 0.22f, 0.45f);
        // A long sigh.
        p.Breath = 1f + While(t, 5f, 6.2f);
        p.Shoulders = 0.4f * While(t, 5f, 5.7f, 0.5f);
        p.Nod = 3f * in_;
    }

    static void Door(ref GeraldPose p, float t)
    {
        // First only his eyes. Then he has to know.
        bool isBack = t > 3.3f && t < 4.5f;
        (p.Looks, p.Follows) = (isBack ? V(1.4f, 1.9f, -1.3f) : t < 6.4f ? GeraldPlace.Door : V(0f, 1.3f, 0.6f), t < 0.7f ? 0.15f : 0.85f);
        float afraid = While(t, 0.7f, 6.2f, 0.6f);
        (p.Lean, p.Slump, p.Shoulders, p.Lids, p.Brows, p.Breath) = (9f + 4f * afraid, 0.35f + 0.25f * afraid, 0.6f * afraid, -0.2f * afraid, 0.75f * afraid, 1f + 0.5f * afraid);
        (p.Left, p.Right) = (OnBar(-1f, 1.5f, 0.1f * afraid), OnBar(1f, 1.56f, 0.1f * afraid));
        p.Haste = isBack ? 1.7f : 1.1f;
        // Swallows.
        p.Nod = -4f * Nods(t - 5.4f, 1, 0.5f);
    }

    static void Scales(ref GeraldPose p, float t)
    {
        Vector3 dish = GeraldPlace.Dish;
        float push = While(t, 1.5f, 1.7f, 0.25f) + While(t, 3.4f, 5f, 0.4f);
        // One finger against the dish, until it hangs still. It never hangs straight.
        if (t < 5.6f) p.Left = At(110, dish + V(0f, 0.004f, -0.012f * (1f - push)), GeraldTouch.Tips, V(0.15f, 0.8f, 0.6f), V(0.2f, -0.55f, 0.8f), 0.7f).Elbow(-1f, -0.5f, 0.2f);
        (p.Lean, p.Slump, p.Roll, p.Shift) = (8f, 0.1f, 4f, V(-0.02f, 0.01f, 0f));
        (p.Looks, p.Follows) = (t < 5.4f ? dish : t < 6.6f ? dish + V(0.1f, 0.05f, 0f) : V(0f, 1.6f, 2f), 0.8f);
        p.Tilt = -10f * While(t, 2.2f, 3.2f) + 12f * While(t, 5.4f, 6.3f);
        p.Squint = 0.6f * While(t, 5.3f, 6.2f);
    }

    static void Rain(ref GeraldPose p, float t)
    {
        // Is it still raining? It is always raining.
        float shake = Mathf.Sin(t * 24f) * While(t, 4.3f, 4.9f, 0.15f);
        if (t < 5.2f) p.Right = At(120, V(0.31f + 0.02f * shake, 1.46f + 0.01f * shake, -0.36f), GeraldTouch.Palm, V(0.55f, 0.1f, 0.8f), t < 4.1f ? V(-0.1f, 1f, 0f) : V(-0.6f, 0.2f, 0f), 0.75f).Elbow(1f, -1f, -0.4f);
        (p.Looks, p.Follows, p.Tilt) = (t < 1.4f ? V(0.31f, 1.48f, -0.3f) : t < 3.2f ? V(0.35f, 3.6f, 0.1f) : t < 4.8f ? V(0.31f, 1.46f, -0.3f) : V(0f, 1.6f, 2.4f), 0.85f, 5f);
        p.Lids = 0.35f * While(t, 1.7f, 3f);
        p.Brows = 0.5f * While(t, 1.6f, 3f);
        p.Shoulders = 0.55f * While(t, 4.8f, 5.6f);
        p.Shake = 5f * shake;
    }

    static void Behind(ref GeraldPose p, float t, uint seed)
    {
        float side = Chance(seed, 9) < 0.5f ? -1f : 1f, turned = While(t, 0.6f, 3.4f, 0.6f);
        (p.Looks, p.Follows, p.Turn) = (t < 0.45f || t > 3.9f ? V(side * 1.2f, 1.6f, 1.2f) : V(side * 1.5f, 1.85f, -1.1f), t < 0.45f ? 0.2f : 1f, side * 13f * turned);
        (p.Roll, p.Shoulders, p.Lean) = (side * -2f * turned, 0.35f * turned, 9f - 4f * turned);
        p.Lids = -0.12f * turned;
    }

    static void Greet(ref GeraldPose p, float t, GeraldBody he, Vector3 eye)
    {
        if (he.IsBare)
        {
            // There is no hat any more. A hand on his heart, and his head goes down, and his eyes do not.
            float bows = While(t, 0.8f, 1.9f, 0.55f);
            if (t < 2.5f) p.Right = At(131, he.OfChest(V(0.07f, -0.06f, 0.17f)), GeraldTouch.Palm, V(-0.9f, 0.35f, 0.1f), V(-0.1f, 0f, -1f), 0.7f).Elbow(1f, -0.6f, 0f);
            (p.Looks, p.Follows, p.Nod, p.Lean, p.IsStaring) = (eye, 0.8f, 13f * bows, 9f + 3f * bows, true);
            return;
        }
        // Two fingers on what is left of the brim.
        float lifts = While(t, 0.95f, 1.75f, 0.28f);
        if (t < 2.25f) p.Right = At(130, he.OfHead(he.HatRest + V(0.085f, 0.045f * lifts, 0.143f)), GeraldTouch.Pinch, he.HeadTurn * V(-0.5f, 0.75f, 0.2f), he.HeadTurn * V(-0.75f, -0.35f, -0.5f), 0.1f).Elbow(1f, -0.35f, 0.1f);
        (p.Hat, p.Looks, p.Follows) = (0.045f * lifts, eye, 0.95f);
        p.Nod = 9f * While(t, 1.05f, 1.6f, 0.3f);
        (p.Lean, p.Brows, p.Tilt) = (9f, 0.5f * While(t, 0.3f, 2f), -4f * lifts);
    }

    static void Wave(ref GeraldPose p, float t, Vector3 eye)
    {
        float waves = Mathf.Sin((t - 0.5f) * 10.5f) * While(t, 0.7f, 2.1f, 0.25f);
        if (t < 2.4f) p.Right = At(140, V(0.29f + 0.022f * waves, 1.585f, -0.21f), GeraldTouch.Palm, V(0.1f + 0.38f * waves, 1f, 0.05f), V(-0.12f, 0f, 1f), 0.95f).Elbow(1f, -1f, 0f);
        (p.Looks, p.Follows, p.Tilt, p.Brows) = (eye, 0.95f, 7f * While(t, 0.5f, 2.4f), 0.45f);
        // The hand stays up a moment too long.
        p.Slump = 0.3f + 0.4f * Ease(2f, 3f, t);
    }

    static void TooDear(ref GeraldPose p, float t, Vector3 eye)
    {
        p.Shake = 15f * Mathf.Sin((t - 0.25f) * 8.6f) * While(t, 0.4f, 1.3f, 0.25f);
        float shows = While(t, 0.35f, 2f, 0.3f);
        if (t < 2.2f)
        {
            p.Left = At(150, V(-0.235f, 1.5f + 0.02f * shows, -0.15f), GeraldTouch.Palm, V(-0.35f, 0.1f, 0.9f), V(0.25f, 1f, 0f), 0.85f).Elbow(-1f, -0.4f, -0.4f);
            p.Right = At(151, V(0.24f, 1.45f + 0.02f * shows, -0.15f), GeraldTouch.Palm, V(0.35f, 0.1f, 0.9f), V(-0.25f, 1f, 0f), 0.85f).Elbow(1f, -0.4f, -0.4f);
        }
        (p.Looks, p.Follows, p.Shoulders, p.Lean, p.Shift) = (eye, 0.95f, 0.75f * While(t, 0.9f, 1.7f), 5f, V(0f, 0f, -0.03f));
        (p.Brows, p.Tilt, p.Lids) = (0.6f * shows, 8f * While(t, 1.2f, 2.3f), 0.18f);
    }

    // He comes to look at what you look at.
    public static void ShowGoods(ref GeraldPose p, float t, Vector3 place, Vector3 eye)
    {
        float in_ = Ease(0f, 0.7f, t);
        (p.Lean, p.Slump, p.Shift, p.Turn) = (9f + 5f * in_, 0.35f + 0.5f * in_, V(place.x * 0.12f, 0f, -0.01f), place.x * 12f);
        // The thing, you, the thing again.
        (p.Looks, p.Follows) = (Mathf.Repeat(t, 3.6f) < 1.9f ? place : eye, 0.8f);
        (p.Brows, p.Tilt) = (0.45f, 5f * Mathf.Sin(t * 0.8f));
        Vector3 open = V(Mathf.Clamp(place.x, 0.06f, 0.24f), 1.36f, -0.185f), way = place - open;
        p.Left = OnPlank(-1f, -0.05f);
        p.Right = At(160, open, GeraldTouch.Palm, V(way.x * 0.8f, -0.12f, 0.9f), V(-0.35f, 0.95f, 0f), 0.75f).Elbow(1f, -0.8f, -0.4f);
    }

    // Weight and shine. Dear is from 0 to 1, takes: he has it. Everything he does with it before he puts it away.
    public static void WeighGoods(ref GeraldPose p, float t, float dear, Vector3 eye)
    {
        const float Mine = 0.85f;
        float heft = Mathf.Sin((t - 1.75f) * 7.4f) * While(t, 1.8f, 2.55f, 0.2f), near = While(t, 2.9f, 4.1f, 0.35f);
        p.Right = t < Mine ? At(170, GeraldPlace.Hatch, GeraldTouch.Palm, V(0f, 0.12f, 1f), V(-0.1f, 1f, 0f), 0.75f).Elbow(1f, -0.9f, -0.3f)
            : t < 4.35f ? At(171, V(0.115f - 0.03f * near, 1.42f + 0.034f * heft + 0.035f * near, -0.195f), GeraldTouch.Palm, V(-0.25f - 0.35f * near, 0.1f, 0.9f), V(-0.12f, 1f, 0.1f * near), 0.62f, GeraldThing.Goods).Elbow(1f, -1f, -0.3f) : p.Right;
        // For something dear he needs both hands.
        if (dear > 0.5f && t > 2.7f && t < 4.35f) p.Left = At(172, V(-0.035f, 1.46f, -0.2f), GeraldTouch.Tips, V(0.6f, 0.55f, 0.55f), V(0.6f, -0.2f, 0.3f), 0.7f).Elbow(-1f, -0.7f, -0.2f);
        (p.Lean, p.Slump, p.Shift) = (t < Mine ? 12f : 3f, 0.55f + 0.2f * near, V(0f, -0.004f * heft, t < Mine ? 0.01f : -0.05f));
        p.Looks = t < 0.5f || t > 3.75f && t < 5.2f ? eye : t < Mine ? GeraldPlace.Hatch : V(0.1f, 1.45f, -0.18f);
        p.Follows = 0.85f;
        (p.Tilt, p.Squint) = (-9f * near, 0.5f * near * (1f - dear));
        (p.Brows, p.Lids) = (dear * While(t, 1.9f, 5f), -0.27f * dear * While(t, 1.9f, 4.6f));
        p.Nod = (4f + 9f * dear) * Nods(t - 3.95f, dear > 0.5f ? 2 : 1);
        p.Shoulders = 0.4f * dear * While(t, 2.6f, 3.4f);
    }

    public static void HandGoods(ref GeraldPose p, float t, Vector3 eye)
    {
        // Still has to come up from below: GeraldArm sees to that.
        float gives = Ease(1.35f, 1.9f, t);
        p.Right = t < 1.35f ? At(180, V(0.12f, 1.38f, -0.195f), GeraldTouch.Palm, V(-0.1f, 0.1f, 0.95f), V(-0.12f, 1f, 0f), 0.62f, GeraldThing.Goods).Elbow(1f, -1f, -0.3f)
            : t < 2.75f ? At(181, GeraldPlace.Hatch + V(0f, 0.01f, 0.05f), GeraldTouch.Palm, V(0f, 0.1f, 1f), V(-0.08f, 1f, 0f), 0.62f + 0.3f * Ease(2.2f, 2.5f, t), t < 2.35f ? GeraldThing.Goods : GeraldThing.None).Elbow(1f, -0.9f, -0.3f) : p.Right;
        (p.Lean, p.Slump, p.Shift) = (5f + 8f * gives, 0.5f, V(0.01f, 0f, -0.03f + 0.04f * gives));
        (p.Looks, p.Follows) = (t < 1.5f ? V(0.12f, 1.42f, -0.18f) : eye, 0.85f);
        p.Nod = 9f * Nods(t - 2.3f, 1);
        p.Brows = 0.4f * gives;
    }

    // Not a word, not a breath, one hand on the lantern.
    public static void Freeze(ref GeraldPose p, float t, float side)
    {
        (p.IsStill, p.Haste, p.Breath, p.Lamp) = (true, 1.7f, 0f, 0.3f);
        (p.Lean, p.Slump, p.Shoulders, p.Lids, p.Brows) = (7f, 0.55f, 0.6f, -0.28f, 0.7f);
        p.Left = At(190, V(-0.2f, 1.425f, -0.135f), GeraldTouch.Fist, V(0.1f, 0.05f, 0.95f), Down).Elbow(-1f, -0.5f, -0.3f);
        p.Right = OnBar(1f, 1.52f, 0.12f);
        // First the eyes, then very slowly the rest of it.
        (p.Looks, p.Follows) = (V(side * 1.9f, 1.75f, 0.25f), 0.25f + 0.65f * Ease(0.5f, 2.2f, t));
    }

    // Off his board and below the plank. He thinks that he cannot be seen: his hat still sticks out, and shakes. Up is 1 when his eyes come over the edge.
    public static void Duck(ref GeraldPose p, float t, float up, bool isPeeking, float since)
    {
        const float Flinch = 0.17f;
        p.Lids = isPeeking ? -0.25f : t < Flinch + 0.2f ? 1f : 0.1f;
        (p.Shoulders, p.Brows, p.Lamp) = (0.95f, 1f, 0.22f);
        if (t < Flinch)
        {
            // Away from it, with everything he has.
            (p.Haste, p.Lean, p.Slump, p.Nod, p.Shift) = (3f, 1f, 0.8f, 10f, V(0f, 0.02f, -0.07f));
            return;
        }
        float shiver = Mathf.Sin(since * 47f) * 0.0022f * (1f - up);
        (p.Haste, p.Shift) = (isPeeking ? 0.75f : 2.7f - 2f * up, V(0.0065f * Mathf.Sin(since * 31f) * (1f - up), Mathf.Lerp(-0.5f, -0.33f, up), -0.06f));
        (p.Lean, p.Slump, p.Nod, p.Breath) = (Mathf.Lerp(8f, 12f, up), Mathf.Lerp(0.9f, 0.6f, up), Mathf.Lerp(-6f, 0f, up), 2f);
        Hold(ref p.Left, -1f, shiver);
        Hold(ref p.Right, 1f, shiver);
        (p.Looks, p.Follows) = isPeeking ? (since < 0.9f ? GeraldPlace.Door : since < 1.9f ? V(-1.8f, 1.6f, 1.4f) : since < 2.7f ? V(1.7f, 1.7f, 1.4f) : V(0f, 1.6f, 2f), 0.45f) : (V(0f, 0.6f, 0.4f), 0.6f);
    }

    // Four fingers over the edge.
    static void Hold(ref GeraldHand hand, float side, float shiver) =>
        hand = At(195, V(side * 0.235f, Plank + 0.013f + shiver, GeraldPlace.Edge - 0.004f), GeraldTouch.Fist, V(0f, 1f, 0.12f), Ahead, 0.06f).Elbow(side, -0.6f, -0.3f);
}
