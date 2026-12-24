using System;
using UnityEngine;

// The pages of How to play. A page is one line in the list: take the line away and the page is gone. Nothing here tells what is in the castle.
// The drawings are 620 wide and 240 high around the middle.
public static class HowPages
{
    public class Page
    {
        public readonly string Words;
        // Asked again each time, because the player chooses the keys.
        public readonly Func<string[]> Caps;
        // The number says which of the three drawings it is.
        public readonly Action<Ink, int> Draw;

        public Page(string words, Action<Ink, int> draw, params Do[] keys) : this(words, draw, () => Array.ConvertAll(keys, k => Keys.Cap(k))) { }

        public Page(string words, Action<Ink, int> draw, Func<string[]> caps) => (Words, Draw, Caps) = (words, draw, caps);
    }

    const int Frames = 3;
    const float Floor = -100f, Line = 3f, Metre = 88f;

    static readonly Pen Dark = new Pen { Color = new Color32(42, 34, 38, 255) }, Red = new Pen { Color = new Color32(128, 28, 38, 255) }, Pale = new Pen { Color = new Color32(176, 154, 116, 255) }, White = new Pen { Color = Color.white };

    public static readonly Page[] All =
    {
        new Page("Walk.", Walk, () => Keys.IsPad ? new[] { Keys.Cap(Do.Forward) } : new[] { Keys.Cap(Do.Forward), Keys.Cap(Do.Left), Keys.Cap(Do.Back), Keys.Cap(Do.Right) }),
        new Page("Look around. Behind you as well.", Look, () => new[] { Keys.LookCap }),
        new Page("Run. Only forward, and never quietly.", Run, Do.Run),
        new Page("Crouch. Low, slow and quiet.", Crouch, Do.Crouch),
        new Page("Jump. It helps less than you hope.", Jump, Do.Jump),
        new Page("Use what has a word under the dot.", Use, Do.Use),
        new Page("Stuck? Hold it. What you can use lights up.", Focus, () => Keys.IsPad ? new[] { Keys.Cap(Do.Focus) } : new[] { Keys.Cap(Do.Focus, 0), Keys.Cap(Do.Focus, 1) }),
        new Page("Tall reaches high. Short fits under. You need both.", Sizes),
        new Page("Tied together: whoever walks on drags the other along.", Drag),
        new Page("Crouch to brace yourself. Then you are hard to drag.", Brace, Do.Crouch),
        new Page("Tug the chain. Your friend will notice.", Tug, Do.Tug),
        new Page("Point at something. Your friend sees it light up.", Point, Do.Point),
        new Page("When you look away, he can come closer.", Host),
        // Comes with Drafts/Play/Talk.
        new Page("Talk to your friend. Far away you sound softer.", Talk, Do.Talk),
        new Page("The host hears you too. Whisper.", Whisper),
        // Comes with Drafts/Play/Carry.
        new Page("Something in your hand? Press to put down, hold to throw.", Hands, Do.Put),
        new Page("Three slots. Press one to take it in your hand.", Slots, () => Keys.IsPad ? new[] { Keys.Cap(Do.LastPage), Keys.Cap(Do.NextPage) } : new[] { Keys.Cap(Do.Slot1), Keys.Cap(Do.Slot2), Keys.Cap(Do.Slot3) }),
        new Page("One more fits in the suitcase of the tall one.", Case, Do.Case),
        new Page("The tall one sits on the short one, when both say yes. Walk slowly.", Shoulders, Do.Use),
        // Comes with Drafts/Play/Book.
        new Page("Read the guest book. Hold to hand it over.", Book, Do.Book, Do.LastPage, Do.NextPage),
        // Comes with Drafts/Play/Notes.
        new Page("A paper only for you. Do it or do not. Hold to show your friend.", Note, Do.Note),
        // Comes with Drafts/Play/Hurt.cs.
        new Page("Hurt? Stay close to your friend until it passes.", Hurt),
        new Page("Caught? Your friend undoes the straps, one by one.", Caught, Do.Use),
        // Comes with Drafts/Play/Castle.
        new Page("When the clock strikes, doors lead somewhere else. The big black ones never do.", Clock),
    };

    public static Ink[] Draw(int page) => Make(page, All[page].Draw);

    // For the brightness: only a face, in white, so that its colour can be anything.
    public static Ink[] Face() => Make(99, (ink, f) => Head(ink, White, Vector2.zero, 92f, 5f));

    static Ink[] Make(int seed, Action<Ink, int> draw)
    {
        var frames = new Ink[Frames];
        for (int f = 0; f < Frames; f++)
        {
            frames[f] = new Ink(seed * 10 + f);
            draw(frames[f], f);
        }
        return frames;
    }

    // ---- The pencil ----

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static void Stroke(Ink ink, Pen pen, float wide, params Vector2[] points) => ink.Curve(pen, points, wide, 0.9f);

    static void Straight(Ink ink, Pen pen, float wide, Vector2 a, Vector2 b) => ink.Line(pen, a, b, wide, 0.9f);

    static void Round(Ink ink, Pen pen, float wide, Vector2 middle, float x, float y, float from = 0f, float to = 360f)
    {
        int steps = Mathf.Max(4, Mathf.CeilToInt((to - from) / 30f));
        var points = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
            points[i] = middle + V(Mathf.Cos(a) * x, Mathf.Sin(a) * y);
        }
        ink.Curve(pen, points, wide, 0.7f);
    }

    static void Dot(Ink ink, Pen pen, Vector2 at, float wide) => ink.Curve(pen, new[] { at - V(wide * 0.4f, 0f), at + V(wide * 0.4f, 0f) }, wide, 0.3f);

    static void Box(Ink ink, Pen pen, float left, float bottom, float right, float top)
    {
        Straight(ink, pen, Line, V(left, bottom), V(right, bottom));
        Straight(ink, pen, Line, V(right, bottom), V(right, top));
        Straight(ink, pen, Line, V(right, top), V(left, top));
        Straight(ink, pen, Line, V(left, top), V(left, bottom));
    }

    static void Arrow(Ink ink, Pen pen, Vector2 a, Vector2 b)
    {
        Straight(ink, pen, Line, a, b);
        Vector2 way = (b - a).normalized * 13f, side = V(-way.y, way.x) * 0.6f;
        Straight(ink, pen, Line, b, b - way + side);
        Straight(ink, pen, Line, b, b - way - side);
    }

    static void Ground(Ink ink) => Straight(ink, Pale, Line, V(-290f, Floor), V(290f, Floor));

    // Around what is loud or bright.
    static void Rays(Ink ink, Pen pen, Vector2 middle, float near, float far, int count, float turn = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (turn + i * 360f / count) * Mathf.Deg2Rad;
            Vector2 way = V(Mathf.Cos(a), Mathf.Sin(a));
            Straight(ink, pen, Line, middle + way * near, middle + way * far);
        }
    }

    // He smiles at everybody.
    static void Head(Ink ink, Pen pen, Vector2 at, float size, float wide)
    {
        Round(ink, pen, wide, at, size * 0.82f, size);
        foreach (float side in new[] { -1f, 1f })
        {
            Round(ink, pen, wide, at + V(side * size * 0.33f, size * 0.24f), size * 0.2f, size * 0.23f);
            Dot(ink, pen, at + V(side * size * 0.33f, size * 0.24f), wide * 1.5f);
        }
        Round(ink, pen, wide, at + V(0f, -size * 0.12f), size * 0.58f, size * 0.52f, 190f, 350f);
        Stroke(ink, pen, wide, at + V(-size * 0.56f, -size * 0.21f), at + V(0f, -size * 0.32f), at + V(size * 0.56f, -size * 0.21f));
        for (int i = -3; i <= 3; i++) Straight(ink, pen, wide * 0.7f, at + V(i * size * 0.13f, -size * 0.31f), at + V(i * size * 0.125f, -size * (0.62f - Mathf.Abs(i) * 0.045f)));
    }

    class Pose
    {
        // Way: 1 to the right. How far the legs are apart, how low (0 to 1), how far the body hangs over, how far from the floor.
        public float Way = 1f, Stride, Low, Lean, Lift;
        public Vector2? Hand, OtherHand;
        public bool IsSitting;
    }

    // The two you play: thin with glasses, or round and short. Gives where the waist is.
    static Vector2 Guest(Ink ink, bool isTall, float x, Pose pose)
    {
        float high = (isTall ? Mathf.Lerp(1.95f, 1.15f, pose.Low) : Mathf.Lerp(1.6f, 0.8f, pose.Low)) * Metre, size = isTall ? 15f : 18f, wide = isTall ? 9f : 23f;
        Vector2 feet = V(x, Floor + pose.Lift), over = V(pose.Lean * high, 0f);
        Vector2 hips = feet + V(0f, high * (pose.Low > 0.5f ? 0.3f : 0.4f)) + over * 0.4f, head = feet + V(pose.Way * 2f, high - size) + over, neck = head - V(pose.Way * 2f, size + 1f) - over * 0.08f;
        Vector2 middle = (hips + neck) / 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 foot = pose.IsSitting ? V(hips.x + pose.Way * 30f + side * 4f, feet.y) : feet + V(side * (6f + pose.Stride), 0f);
            Vector2 knee = pose.IsSitting ? V(foot.x, hips.y) : (hips + foot) / 2f + V(pose.Way * (4f + pose.Low * 16f + Mathf.Abs(pose.Stride) * 0.25f), pose.Low * 5f);
            Stroke(ink, Dark, Line, hips + V(side * wide * 0.4f, 0f), knee, foot);
            Straight(ink, Dark, Line, foot, foot + V(pose.Way * 9f, 0f));
        }
        float tall = Mathf.Max(10f, (neck.y - hips.y) / 2f + (isTall ? 2f : 5f));
        Round(ink, Dark, Line, middle, wide, tall);
        // A tie, or a striped shirt.
        if (isTall) Straight(ink, Red, Line, neck - V(0f, 4f), middle - V(0f, 3f));
        else foreach (float stripe in new[] { -0.25f, 0.25f }) Straight(ink, Red, Line, middle + V(-wide * 0.9f, tall * stripe), middle + V(wide * 0.9f, tall * stripe));

        Vector2 shoulder = middle + V(0f, tall * 0.62f), out1 = V(pose.Way * wide * 0.7f, 0f);
        Vector2 one = pose.Hand ?? shoulder + out1 + V(-pose.Stride * 0.9f, -high * 0.27f), two = pose.OtherHand ?? shoulder - out1 + V(pose.Stride * 0.9f, -high * 0.27f);
        Stroke(ink, Dark, Line, shoulder + out1, (shoulder + one) / 2f + V(pose.Way * 4f, -5f), one);
        Stroke(ink, Dark, Line, shoulder - out1, (shoulder + two) / 2f + V(-pose.Way * 4f, -5f), two);
        Skull(ink, isTall, head, size, pose.Way);
        return hips;
    }

    static void Skull(Ink ink, bool isTall, Vector2 head, float size, float facing)
    {
        Round(ink, Dark, Line, head, size * (isTall ? 0.85f : 1f), size);
        Vector2 eye = head + V(facing * size * 0.3f, size * 0.12f);
        foreach (float side in new[] { -1f, 1f })
        {
            Dot(ink, Dark, eye + V(side * size * 0.32f, 0f), 3f);
            if (isTall) Round(ink, Dark, 1.8f, eye + V(side * size * 0.34f, 0f), size * 0.3f, size * 0.32f);
        }
        Stroke(ink, Dark, 2.2f, eye + V(-size * 0.25f, -size * 0.55f), eye + V(size * 0.1f, -size * 0.6f), eye + V(size * 0.4f, -size * 0.5f));
        // Hair that was combed, or none to comb.
        if (isTall) Stroke(ink, Dark, Line, head + V(-size * 0.7f, size * 0.7f), head + V(0f, size * 1.15f), head + V(size * 0.8f, size * 0.6f));
        else foreach (float hair in new[] { -5f, 0f, 5f }) Straight(ink, Dark, 2f, head + V(hair * 0.6f, size), head + V(hair * 1.4f, size + 7f));
    }

    static void Owner(Ink ink, float x, float size = 1f)
    {
        float high = 2.05f * Metre * size;
        Vector2 feet = V(x, Floor), neck = feet + V(0f, high * 0.72f);
        Head(ink, Dark, neck + V(0f, high * 0.15f), high * 0.14f, 2.4f);
        foreach (float side in new[] { -1f, 1f })
        {
            Stroke(ink, Dark, Line, neck + V(side * high * 0.07f, 0f), feet + V(side * high * 0.12f, high * 0.3f), feet + V(side * high * 0.1f, 0f));
            // Hands folded.
            Stroke(ink, Dark, Line, neck + V(side * high * 0.08f, -5f), neck + V(side * high * 0.13f, -high * 0.2f), neck + V(side * -3f, -high * 0.27f));
            // A bow tie.
            Straight(ink, Red, Line, neck + V(-9f, side * 5f), neck + V(9f, side * -5f));
        }
        Straight(ink, Dark, Line, feet + V(-high * 0.1f, 0f), feet + V(high * 0.1f, 0f));
    }

    // From one wrist to the other. Slack hangs down.
    static void Links(Ink ink, Vector2 a, Vector2 b, float slack)
    {
        int count = Mathf.Max(3, Mathf.RoundToInt((b - a).magnitude / 15f));
        for (int i = 0; i < count; i++)
        {
            float t = (i + 0.5f) / count;
            Round(ink, Dark, 2.4f, Vector2.Lerp(a, b, t) + V(0f, -Mathf.Sin(t * Mathf.PI) * slack), 9f, i % 2 == 0 ? 5f : 2f);
        }
    }

    static float Swing(int f) => f == 0 ? 0f : f == 1 ? 12f : -12f;

    // ---- The pages ----

    static void Walk(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, 70f, new Pose { Stride = Swing(f) });
        Guest(ink, false, -90f, new Pose { Stride = -Swing(f) });
        Arrow(ink, Red, V(140f, 0f), V(200f + f * 6f, 0f));
    }

    static void Look(Ink ink, int f)
    {
        Ground(ink);
        float way = f == 1 ? -1f : 1f;
        Guest(ink, false, 0f, new Pose { Way = way });
        // What he sees.
        Straight(ink, Pale, Line, V(way * 36f, 30f), V(way * 170f, 85f));
        Straight(ink, Pale, Line, V(way * 36f, 20f), V(way * 170f, -45f));
        Round(ink, Red, Line, V(0f, 72f), 60f, 16f, 20f, 160f);
        Arrow(ink, Red, V(-50f, 84f), V(-64f, 68f));
        Arrow(ink, Red, V(50f, 84f), V(64f, 68f));
    }

    static void Run(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, 40f, new Pose { Stride = f == 0 ? 8f : Swing(f) * 2.2f, Lean = 0.16f, Lift = f == 0 ? 6f : 0f });
        for (int i = 0; i < 3; i++) Straight(ink, Red, Line, V(-150f + i * 18f - f * 8f, -50f + i * 42f), V(-60f + i * 8f - f * 8f, -50f + i * 42f));
    }

    static void Crouch(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -110f, new Pose { Stride = Swing(f) * 0.4f, Low = 1f });
        Guest(ink, false, 90f, new Pose { Stride = -Swing(f) * 0.4f, Low = 1f });
        Arrow(ink, Red, V(-190f, 70f), V(-190f, 5f - f * 4f));
        Arrow(ink, Red, V(170f, 40f), V(170f, -25f - f * 4f));
    }

    static void Jump(Ink ink, int f)
    {
        Ground(ink);
        float lift = f == 0 ? 0f : f == 1 ? 34f : 18f;
        var pose = new Pose { Lift = lift, Stride = f == 0 ? 0f : 7f };
        if (f > 0) (pose.Hand, pose.OtherHand) = (V(46f, 28f + lift), V(-46f, 28f + lift));
        Guest(ink, false, 0f, pose);
        foreach (float side in new[] { -1f, 1f }) Straight(ink, Red, Line, V(side * 48f, Floor + 8f), V(side * 34f, Floor + 14f + lift * 0.4f));
    }

    static void Use(Ink ink, int f)
    {
        Ground(ink);
        // A door that gives way a little.
        Box(ink, Dark, 60f, Floor, 160f, 95f);
        Straight(ink, Dark, Line, V(62f + f * 8f, Floor), V(62f + f * 8f, 95f));
        Dot(ink, Dark, V(74f + f * 8f, -8f), 8f);
        Guest(ink, true, -10f, new Pose { Hand = V(66f + f * 8f, -8f) });
        Dot(ink, Red, V(122f, 34f), 7f);
        Straight(ink, Red, Line, V(100f, 14f), V(146f, 14f));
    }

    static void Focus(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, false, -190f, new Pose());
        // The dark, and in it a door, a key on a table and a rug.
        for (int i = 0; i < 9; i++) Straight(ink, Pale, Line, V(-140f + i * 46f, 112f), V(-164f + i * 46f, 84f));
        Box(ink, Dark, -90f, Floor, -20f, 50f);
        Dot(ink, Red, V(-32f, -28f), 9f);
        Rays(ink, Red, V(-32f, -28f), 15f, 24f + f * 4f, 9, f * 13f);
        Straight(ink, Dark, 4f, V(40f, -30f), V(150f, -30f));
        foreach (float leg in new[] { 52f, 138f }) Straight(ink, Dark, Line, V(leg, -32f), V(leg, Floor));
        Round(ink, Red, Line, V(84f, -18f), 8f, 8f);
        Straight(ink, Red, Line, V(92f, -18f), V(114f, -18f));
        Straight(ink, Red, Line, V(112f, -18f), V(112f, -25f));
        Rays(ink, Red, V(96f, -14f), 26f, 36f + f * 4f, 6, f * 13f + 30f);
        Straight(ink, Red, 5f, V(180f, Floor + 6f), V(270f, Floor + 6f));
        Stroke(ink, Red, Line, V(180f, Floor + 6f), V(170f, Floor + 16f), V(182f, Floor + 24f));
        for (int i = 0; i < 3; i++) Straight(ink, Red, Line, V(200f + i * 25f, Floor + 18f), V(200f + i * 25f, Floor + 28f + f * 4f));
    }

    static void Sizes(Ink ink, int f)
    {
        Ground(ink);
        // Up on the shelf, and under the table.
        Straight(ink, Dark, 4f, V(-115f, 82f), V(-30f, 82f));
        Round(ink, Red, Line, V(-78f, 95f), 10f, 10f);
        Guest(ink, true, -160f, new Pose { Hand = V(-92f, 92f + f * 2f) });
        Straight(ink, Dark, 4f, V(70f, -14f), V(250f, -14f));
        foreach (float leg in new[] { 82f, 238f }) Straight(ink, Dark, Line, V(leg, -16f), V(leg, Floor));
        Guest(ink, false, 150f + f * 4f, new Pose { Low = 1f, Stride = Swing(f) * 0.4f });
    }

    static void Drag(Ink ink, int f)
    {
        Ground(ink);
        Vector2 a = V(-26f + f * 4f, 12f), b = V(50f, -4f);
        Guest(ink, false, 90f, new Pose { Stride = Swing(f), Lean = 0.16f, OtherHand = b });
        Guest(ink, true, -90f + f * 4f, new Pose { Lean = 0.22f, Stride = 4f, Hand = a, OtherHand = V(-60f, -34f) });
        Links(ink, a, b, 2f);
        Arrow(ink, Red, V(160f, 0f), V(220f + f * 5f, 0f));
        for (int i = 0; i < 2; i++) Straight(ink, Pale, Line, V(-150f - i * 30f, Floor + 7f), V(-128f - i * 30f, Floor + 7f));
    }

    static void Brace(Ink ink, int f)
    {
        Ground(ink);
        Vector2 a = V(-46f, -40f), b = V(52f - f * 3f, -8f);
        Guest(ink, false, -90f, new Pose { Low = 0.75f, Lean = -0.12f, Hand = a });
        Guest(ink, true, 80f - f * 3f, new Pose { Stride = Swing(f), Lean = 0.26f, OtherHand = b });
        Links(ink, a, b, 1f);
        Straight(ink, Red, 5f, V(-128f, Floor - 5f), V(-52f, Floor - 5f));
    }

    static void Tug(Ink ink, int f)
    {
        Ground(ink);
        float pull = f == 0 ? 0f : 10f;
        Vector2 a = V(-62f - pull * 2f, -28f), b = V(48f - pull * 1.8f, -26f + pull);
        Guest(ink, true, -100f - pull, new Pose { Hand = a, OtherHand = a - V(10f, 4f), Lean = -pull * 0.01f });
        // He turns around to see who that was.
        Guest(ink, false, 90f - pull, f == 0 ? new Pose { OtherHand = b } : new Pose { Way = -1f, Hand = b, Lean = -pull * 0.012f });
        Links(ink, a, b, f == 0 ? 26f : 3f);
        if (f > 0) Rays(ink, Red, V(0f, -30f), 16f, 28f + f * 3f, 7, 12f);
    }

    static void Point(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -170f, new Pose { Hand = V(-118f, 34f) });
        Guest(ink, false, -40f, new Pose());
        for (int i = 0; i < 6; i++) Straight(ink, Pale, Line, V(-100f + i * 46f, 64f + i * 3f), V(-78f + i * 46f, 66f + i * 3f));
        Round(ink, Red, Line, V(210f, 74f), 11f, 11f);
        Rays(ink, Red, V(210f, 74f), 21f, 32f + f * 3f, 9, f * 13f);
    }

    // Three moments: closer each time.
    static void Host(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, false, 200f, new Pose());
        Owner(ink, -200f + f * 130f, 0.82f + f * 0.08f);
        for (int i = 0; i < f; i++) Straight(ink, Pale, Line, V(-216f + i * 130f, Floor + 8f), V(-184f + i * 130f, Floor + 8f));
    }

    static void Talk(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -180f, new Pose());
        Guest(ink, false, 180f, new Pose { Way = -1f });
        for (int i = 0; i < 5; i++)
            if ((i + f) % 3 != 2) Round(ink, Red, Line, V(-150f + i * 54f, 52f - i * 6f), 20f - i * 3f, 34f - i * 6f, -55f, 55f);
    }

    static void Whisper(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, false, -190f, new Pose());
        for (int i = 0; i < 2 + f; i++) Round(ink, Red, Line, V(-160f, 14f), 18f + i * 24f, 14f + i * 14f, -40f, 40f);
        // Behind the wall.
        foreach (float wall in new[] { 0f, 16f }) Straight(ink, Dark, 4f, V(wall, Floor), V(wall, 110f));
        Owner(ink, 80f, 0.95f);
        if (f > 0) Rays(ink, Red, V(52f, 50f), 4f, 14f + f * 3f, 3, 100f);
    }

    static void Hands(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -130f, new Pose { Hand = f == 0 ? V(-150f, 26f) : V(-88f, 24f), Lean = f == 0 ? -0.06f : 0.06f });
        for (int i = 0; i < f * 4; i++)
        {
            float t = i / 8f;
            Dot(ink, Pale, V(Mathf.Lerp(-80f, 90f, t), 36f + Mathf.Sin(t * Mathf.PI) * 44f), 5f);
        }
        Round(ink, Red, Line, f == 0 ? V(-160f, 36f) : f == 1 ? V(5f, 80f) : V(84f, 44f), 10f, 10f);
        Guest(ink, false, 140f, new Pose { Way = -1f, Hand = V(98f, 34f), OtherHand = V(100f, 12f) });
    }

    static void Slots(Ink ink, int f)
    {
        Ground(ink);
        Vector2 hand = V(-118f, 24f);
        Guest(ink, true, -170f, new Pose { Hand = hand });
        // One of the three is in the hand, each time another.
        for (int i = 0; i < 3; i++)
        {
            float x = 20f + i * 90f;
            Box(ink, i == f ? Red : Dark, x - 36f, -36f, x + 36f, 36f);
            Vector2 at = i == f ? hand + V(8f, 14f) : V(x, 0f);
            float big = i == f ? 0.6f : 1f;
            if (i == 0)
            {
                Round(ink, Red, Line, at + V(-12f, 0f) * big, 9f * big, 9f * big);
                Stroke(ink, Red, Line, at + V(-3f, 0f) * big, at + V(20f, 0f) * big, at + V(20f, -8f) * big);
            }
            else if (i == 1) Round(ink, Red, Line, at, 15f * big, 15f * big);
            else
            {
                Straight(ink, Red, 5f, at + V(0f, -18f) * big, at + V(0f, 8f) * big);
                Stroke(ink, Red, Line, at + V(0f, 10f) * big, at + V(5f, 17f) * big, at + V(0f, 26f) * big);
            }
        }
        Arrow(ink, Pale, V(-22f + f * 90f, 62f), V(-90f, 50f));
    }

    static void Case(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -60f, new Pose { Hand = f == 0 ? V(-10f, 30f) : V(14f, -20f) });
        Box(ink, Dark, 10f, Floor, 120f, -36f);
        Round(ink, Dark, Line, V(65f, -36f), 15f, 11f, 0f, 180f);
        foreach (float strap in new[] { 32f, 98f }) Straight(ink, Pale, Line, V(strap, Floor + 3f), V(strap, -39f));
        if (f == 2) return;
        Round(ink, Red, Line, f == 0 ? V(-4f, 42f) : V(28f, -20f), 10f, 10f);
        if (f == 0) Arrow(ink, Red, V(22f, 40f), V(58f, -6f));
    }

    static void Shoulders(Ink ink, int f)
    {
        Ground(ink);
        float aside = Swing(f) * 0.35f;
        Guest(ink, false, 0f, new Pose { Stride = Swing(f) * 0.7f, Hand = V(20f, 12f), OtherHand = V(-20f, 12f) });
        // The one above, from the seat up.
        Vector2 seat = V(aside, 40f);
        foreach (float side in new[] { -1f, 1f }) Stroke(ink, Dark, Line, seat + V(side * 6f, 4f), seat + V(side * 24f, -8f), seat + V(side * 21f, -32f));
        Round(ink, Dark, Line, seat + V(0f, 20f), 9f, 19f);
        Straight(ink, Red, Line, seat + V(0f, 34f), seat + V(0f, 18f));
        Skull(ink, true, seat + V(2f, 52f), 13f, 1f);
        Stroke(ink, Dark, Line, seat + V(8f, 32f), V(48f, 78f), V(92f, 98f));
        Straight(ink, Dark, 4f, V(80f, 86f), V(170f, 86f));
        Round(ink, Red, Line, V(108f, 98f), 9f, 9f);
        // It wobbles.
        Round(ink, Red, Line, V(-20f, 66f), 60f, 40f, 155f, 205f);
        Round(ink, Red, Line, V(-20f, 66f), 76f, 52f, 160f, 200f);
    }

    static void Book(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -170f, new Pose { Hand = V(-124f, 4f), OtherHand = V(-128f, -4f) });
        Box(ink, Dark, -128f, -10f, -112f, 14f);
        Straight(ink, Pale, Line, V(-106f, 14f), V(-40f, 60f));
        Straight(ink, Pale, Line, V(-106f, -8f), V(-40f, -56f));
        // The same book, close by.
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float edge in new[] { 62f, -62f }) Stroke(ink, Dark, Line, V(90f, edge), V(90f + side * 50f, edge + 14f), V(90f + side * 110f, edge + 2f));
            Straight(ink, Dark, Line, V(90f + side * 110f, 64f), V(90f + side * 110f, -60f));
        }
        Straight(ink, Dark, Line, V(90f, 62f), V(90f, -62f));
        for (int i = 0; i < 4; i++) Stroke(ink, Pale, Line, V(-4f, 40f - i * 23f), V(35f, 48f - i * 23f), V(74f, 38f - i * 23f));
        // Somebody is still writing.
        for (int i = 0; i <= f; i++) Stroke(ink, Red, Line, V(108f, 38f - i * 23f), V(130f, 48f - i * 23f), V(150f, 38f - i * 23f), V(180f, 44f - i * 23f));
    }

    static void Note(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, false, -90f, new Pose { Way = -1f, Hand = V(-136f, 4f) });
        Box(ink, Dark, -164f, 0f, -138f, 34f);
        for (int i = 0; i < 3; i++) Straight(ink, Red, Line, V(-159f, 26f - i * 9f), V(-143f, 26f - i * 9f));
        // The other one would like to know.
        Guest(ink, true, 110f, new Pose { Way = -1f, Lean = -0.05f - f * 0.03f });
        Stroke(ink, Red, 4f, V(160f, 92f), V(172f, 104f), V(184f, 92f), V(172f, 78f), V(172f, 68f));
        Dot(ink, Red, V(172f, 56f), 5f);
    }

    static void Hurt(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, true, -45f, new Pose { Lean = 0.1f, Low = 0.15f, Hand = V(12f, -4f) });
        Guest(ink, false, 45f, new Pose { Way = -1f, Hand = V(-4f, 2f) });
        // Stars around his head.
        for (int i = 0; i < 3; i++) Dot(ink, Red, V(-28f + Mathf.Cos((f + i * 3) * 0.7f) * 30f, 88f + Mathf.Sin((f + i * 3) * 0.7f) * 8f), 6f);
        float big = f == 1 ? 1.25f : 1f;
        foreach (float side in new[] { -1f, 1f }) Stroke(ink, Red, Line, V(140f, 40f - 18f * big), V(140f + side * 19f * big, 42f), V(140f + side * 10f * big, 40f + 16f * big), V(140f, 40f + 7f * big));
    }

    static void Caught(Ink ink, int f)
    {
        Ground(ink);
        // A chair with a high back.
        Straight(ink, Dark, 4f, V(-122f, Floor), V(-122f, 70f));
        Straight(ink, Dark, 4f, V(-122f, -52f), V(-72f, -52f));
        Straight(ink, Dark, 4f, V(-74f, Floor), V(-74f, -52f));
        Guest(ink, true, -98f, new Pose { IsSitting = true, Low = 0.4f, Hand = V(-62f, -30f), OtherHand = V(-68f, -36f) });
        for (int i = f; i < 3; i++) Stroke(ink, Red, 5f, V(-124f, -32f + i * 16f), V(-98f, -37f + i * 16f), V(-78f, -32f + i * 16f));
        Guest(ink, false, 20f, new Pose { Way = -1f, Hand = V(-44f, -20f + f * 6f), Lean = -0.1f });
        if (f > 0) Rays(ink, Red, V(-60f, 14f), 8f, 15f, 5, 20f);
    }

    static void Clock(Ink ink, int f)
    {
        Ground(ink);
        Vector2 middle = V(-160f, 10f);
        Round(ink, Dark, 4f, middle, 58f, 58f);
        Rays(ink, Dark, middle, 45f, 52f, 12);
        Straight(ink, Dark, 4f, middle, middle + V(0f, 42f));
        float hour = (60f - f * 30f) * Mathf.Deg2Rad;
        Straight(ink, Red, 4f, middle, middle + V(Mathf.Cos(hour), Mathf.Sin(hour)) * 28f);
        Rays(ink, Red, middle, 70f, 78f + f * 4f, 9, f * 11f);
        // One door, each time with something else behind it.
        Box(ink, Dark, 60f, Floor, 170f, 90f);
        Straight(ink, Dark, Line, V(60f, 90f), V(24f, 76f));
        Straight(ink, Dark, Line, V(24f, 76f), V(24f, Floor - 6f));
        Straight(ink, Dark, Line, V(24f, Floor - 6f), V(60f, Floor));
        if (f == 0) for (int i = 0; i < 5; i++) Straight(ink, Pale, Line, V(78f + i * 9f, Floor + 14f + i * 18f), V(160f, Floor + 14f + i * 18f));
        else if (f == 1) for (int i = 0; i < 3; i++) Round(ink, Pale, Line, V(115f, 0f), 12f + i * 12f, 24f + i * 20f);
        else foreach (float x in new[] { 84f, 104f, 124f, 144f }) Straight(ink, Pale, 5f, V(x, Floor + 6f), V(x, 82f));
    }
}
