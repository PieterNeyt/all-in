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
        new Page("Crouch. Slow, but he does not hear your steps.", Crouch, Do.Crouch),
        new Page("Jump. It helps less than you hope.", Jump, Do.Jump),
        new Page("Open, take and touch what the words at the bottom name.", Use, Do.Use),
        new Page("Use what is in your hand: blow the horn, light the torch, eat the shroom.", Slots, Do.Tool),
        new Page("Take what is worth something. Bring it to your room.", Loot, Do.Use),
        new Page("Two slots for tools and three for loot, four for the Nerd. Press one to take it in your hand.", Slots, () => Keys.IsPad ? new[] { Keys.Cap(Do.LastPage), Keys.Cap(Do.NextPage) } : new[] { Keys.Cap(Do.Slot1), Keys.Cap(Do.Slot2), Keys.Cap(Do.Slot3), Keys.Cap(Do.Slot4), Keys.Cap(Do.Slot5) }),
        new Page("Only the Driver honks the car, the Tourist blinds him, the Bro bags a heavy thing, and the Nerd has a slot more.", Skills, Do.Skill),
        new Page("Put down what you carry, or hold the key to throw it. Big things fill both arms: no running, no cupboards.", PutDown, Do.Put),
        new Page("A night is eight minutes, the first one six. Be in your room before midnight, with the door shut.", Clock),
        new Page("At midnight he is whole. Whoever is not in the room at one o'clock dies.", Clock),
        new Page("The later it gets, the worse he is.", Later),
        new Page("He growls when he sees you. Hide where he did not see you go.", Hide, Do.Use),
        new Page("Talk to your friends. Far away you sound softer.", Talk, Do.Talk),
        new Page("Lost? Whistle. Friends hear it three rooms away, and so does he.", Talk, Do.Whistle),
        new Page("Say it without words. Hold the key and choose what you act out. It ends when you walk away.", Talk, Do.Emote),
        new Page("He hears you too. Whisper.", Whisper),
        new Page("Caught? You hang on a hook or a cross. Left and right in turn, until the ropes give way.", Caught, Do.Left, Do.Right),
        new Page("A friend is faster: three seconds. Call, they hear you from far away.", Caught, Do.Use),
        new Page("Three lives a night. The third time he kills you. Everybody dead: half of your coins is gone.", Lives),
        new Page("Dead? Carry the body to the witch room, below the stairs of the hall. Lay it on the circle.", Circle),
        new Page("Light the kettle with a Soul wick of Gerald. The witch book says what goes in. Throw the brew on the body.", Kettle, Do.Use),
        new Page("Everybody in and the door shut: the night is over. Now Gerald buys and sells.", Shop, Do.Use),
        new Page("Ready? Open the door. The next night begins.", Ready, Do.Use),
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

    // Two of those you play: thin with glasses, or round and short. Gives where the waist is.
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

    // A camera that flashes, the key of a car, and a bag.
    static void Skills(Ink ink, int f)
    {
        Ground(ink);
        Box(ink, Dark, -235f, -50f, -135f, 18f);
        Box(ink, Dark, -205f, 18f, -165f, 32f);
        Round(ink, Dark, Line, V(-185f, -16f), 24f, 24f);
        Round(ink, Dark, Line, V(-185f, -16f), 11f, 11f);
        if (f == 1) Rays(ink, Red, V(-185f, 62f), 8f, 26f, 5, 18f);

        Box(ink, Dark, -36f, -50f, 6f, 10f);
        Dot(ink, Red, V(-15f, -8f), f == 2 ? 13f : 8f);
        Stroke(ink, Dark, Line, V(-22f, 10f), V(-22f, 60f), V(-15f, 68f), V(-8f, 60f), V(-8f, 10f));
        foreach (float tooth in new[] { 34f, 48f }) Straight(ink, Dark, Line, V(-8f, tooth), V(0f, tooth));
        if (f == 2) for (int i = 0; i < 2; i++) Round(ink, Red, Line, V(10f, -8f), 20f + i * 16f, 22f + i * 14f, -45f, 45f);

        float full = f * 3f;
        Stroke(ink, Dark, Line, V(172f, 22f), V(142f - full, -20f), V(140f - full, -66f), V(185f, -78f), V(230f + full, -66f), V(228f + full, -20f), V(198f, 22f));
        Stroke(ink, Dark, Line, V(172f, 22f), V(160f, 44f), V(185f, 36f), V(210f, 44f), V(198f, 22f));
        Straight(ink, Red, 4f, V(168f, 22f), V(202f, 22f));
    }

    static void Loot(Ink ink, int f)
    {
        Ground(ink);
        float x = -130f + f * 60f;
        Guest(ink, true, x, new Pose { Stride = Swing(f), Hand = V(x + 40f, 2f), OtherHand = V(x + 34f, -8f) });
        // A golden cup.
        Vector2 cup = V(x + 48f, 6f);
        Stroke(ink, Red, Line, cup + V(-12f, 22f), cup + V(-9f, 6f), cup, cup + V(9f, 6f), cup + V(12f, 22f));
        Straight(ink, Red, Line, cup + V(-12f, 22f), cup + V(12f, 22f));
        Straight(ink, Red, Line, cup, cup - V(0f, 11f));
        Straight(ink, Red, Line, cup + V(-8f, -11f), cup + V(8f, -11f));
        // The own bed behind the door.
        Box(ink, Dark, 160f, Floor, 280f, 90f);
        Straight(ink, Dark, 4f, V(182f, -62f), V(272f, -62f));
        foreach (float leg in new[] { 184f, 270f }) Straight(ink, Dark, Line, V(leg, Floor), V(leg, leg > 200f ? -20f : -58f));
        Round(ink, Dark, Line, V(250f, -52f), 14f, 7f);
        Arrow(ink, Red, V(86f, 50f), V(138f + f * 4f, 50f));
    }

    static void PutDown(Ink ink, int f)
    {
        Ground(ink);
        Guest(ink, false, -40f, new Pose { Lean = f * 0.06f, Hand = V(2f + f * 6f, -30f - f * 14f) });
        Round(ink, Red, Line, V(16f + f * 6f, f == 2 ? Floor + 11f : -38f - f * 14f), 11f, 11f);
        Arrow(ink, Red, V(76f, -10f), V(76f, -60f));
    }

    static void Clock(Ink ink, int f)
    {
        Ground(ink);
        Vector2 middle = V(-150f, 10f);
        Round(ink, Dark, 4f, middle, 62f, 62f);
        Rays(ink, Dark, middle, 48f, 56f, 12);
        // Almost, almost, twelve.
        float hour = (110f - f * 10f) * Mathf.Deg2Rad, minute = (150f - f * 30f) * Mathf.Deg2Rad;
        Straight(ink, Red, 5f, middle, middle + V(Mathf.Cos(hour), Mathf.Sin(hour)) * 28f);
        Straight(ink, Red, 3f, middle, middle + V(Mathf.Cos(minute), Mathf.Sin(minute)) * 44f);
        if (f == 2) Rays(ink, Red, middle, 74f, 88f, 9);
        Guest(ink, true, 70f + f * 26f, new Pose { Stride = 8f + Swing(f), Lean = 0.16f });
        Box(ink, Dark, 200f, Floor, 280f, 80f);
        // Every stroke a candle less.
        for (int i = 0; i < 3; i++)
        {
            float x = -20f + i * 26f;
            Straight(ink, Dark, 5f, V(x, 74f), V(x, 90f));
            if (i >= f) Stroke(ink, Red, Line, V(x, 94f), V(x + 5f, 101f), V(x, 110f));
        }
    }

    // Three times the same man.
    static void Later(Ink ink, int f)
    {
        Ground(ink);
        for (int i = 0; i < 3; i++)
        {
            float x = -170f + i * 150f, size = 0.72f + i * 0.14f, high = 2.05f * Metre * size;
            Owner(ink, x, size);
            Vector2 head = V(x, Floor + high * 0.87f);
            if (i == 0) continue;
            foreach (float side in new[] { -1f, 1f })
            {
                // Horns, and hands that reach the knees.
                Stroke(ink, i == 2 ? Red : Dark, 4f, head + V(side * high * 0.08f, high * 0.1f), head + V(side * high * 0.17f, high * (0.12f + i * 0.02f)), head + V(side * high * 0.15f, high * (0.12f + i * 0.06f) + f * i));
                if (i == 2) for (int nail = -1; nail <= 1; nail++) Straight(ink, Red, Line, V(x + side * high * 0.2f, Floor + high * 0.3f), V(x + side * (high * 0.24f + f * 2f) + nail * 7f, Floor + high * 0.16f));
            }
            if (i == 2) foreach (float side in new[] { -1f, 1f }) Stroke(ink, Red, Line, V(x + side * high * 0.08f, Floor + high * 0.7f), V(x + side * high * 0.22f, Floor + high * 0.52f), V(x + side * high * 0.2f, Floor + high * 0.3f));
        }
    }

    static void Hide(Ink ink, int f)
    {
        Ground(ink);
        // A wardrobe that is not quite shut.
        Box(ink, Dark, 70f, Floor + 8f, 190f, 106f);
        Straight(ink, Dark, Line, V(130f, Floor + 8f), V(130f, 106f));
        Straight(ink, Dark, Line, V(140f, Floor + 8f), V(140f, 106f));
        foreach (float eye in new[] { 132f, 138f }) if (f != 1) Dot(ink, Red, V(eye, 34f), 4f);
        foreach (float leg in new[] { 78f, 182f }) Straight(ink, Dark, Line, V(leg, Floor), V(leg, Floor + 8f));
        Owner(ink, -120f + f * 30f, 1f);
        Stroke(ink, Red, 4f, V(-52f + f * 30f, 92f), V(-42f + f * 30f, 104f), V(-32f + f * 30f, 92f), V(-42f + f * 30f, 78f), V(-42f + f * 30f, 70f));
        Dot(ink, Red, V(-42f + f * 30f, 58f), 5f);
    }

    static void Caught(Ink ink, int f)
    {
        Ground(ink);
        // The beam, the chain, and one ankle in the ring.
        Straight(ink, Pale, 5f, V(-170f, 112f), V(10f, 112f));
        float sway = Swing(f) * 0.5f;
        Vector2 ring = V(-80f + sway * 0.4f, 62f), hips = V(-80f + sway * 0.8f, 6f), neck = V(-80f + sway, -42f);
        for (int i = 0; i < 4; i++) Round(ink, Red, Line, Vector2.Lerp(V(-80f, 106f), ring + V(0f, 8f), i / 3f), 4f, 7f);
        Stroke(ink, Dark, Line, ring, (ring + hips) / 2f + V(3f, 0f), hips);
        // The other leg falls where it wants.
        Stroke(ink, Dark, Line, hips + V(6f, 0f), hips + V(26f, 22f), hips + V(30f + sway * 0.3f, -6f));
        Round(ink, Dark, Line, (hips + neck) / 2f, 9f, 24f);
        foreach (float side in new[] { -1f, 1f }) Stroke(ink, Dark, Line, neck + V(side * 8f, 8f), neck + V(side * 18f, -10f), neck + V(side * 14f + sway * 0.4f, -34f));
        Vector2 head = neck + V(sway * 0.1f, -17f);
        Round(ink, Dark, Line, head, 13f, 15f);
        foreach (float side in new[] { -1f, 1f }) Dot(ink, Dark, head + V(side * 5f, -2f), 3f);
        Stroke(ink, Dark, 2.2f, head + V(-5f, 7f), head + V(0f, 5f), head + V(5f, 7f));
        Guest(ink, false, 30f, new Pose { Way = -1f, Hand = V(-34f + f * 3f, 30f + f * 2f) });
    }

    // Every time one candle less.
    static void Lives(Ink ink, int f)
    {
        Ground(ink);
        for (int i = 0; i < 3; i++)
        {
            float x = -150f + i * 70f;
            bool burns = i < 3 - f;
            Box(ink, burns ? Dark : Pale, x - 14f, Floor, x + 14f, burns ? 20f : 0f);
            if (burns) Stroke(ink, Red, 4f, V(x, 26f), V(x - 10f, 38f), V(x, 62f), V(x + 10f, 38f), V(x, 26f));
            else Stroke(ink, Pale, Line, V(x, 6f), V(x + 7f, 20f), V(x - 6f, 36f), V(x + 4f, 54f));
        }
        Owner(ink, 150f + f * 10f);
    }

    static void Circle(Ink ink, int f)
    {
        Ground(ink);
        Vector2 middle = V(-60f, Floor + 26f);
        Round(ink, Red, 4f, middle, 150f, 24f);
        Round(ink, Red, 2f, middle, 122f, 18f);
        // Somebody lies in it.
        Stroke(ink, Dark, Line, middle + V(-60f, 6f), middle + V(0f, 12f), middle + V(66f, 4f));
        Round(ink, Dark, Line, middle + V(-6f, 12f), 34f, 11f);
        Skull(ink, true, middle + V(-74f, 14f), 14f, 1f);
        foreach (float x in new[] { -190f, -110f, -10f, 70f })
        {
            Straight(ink, Dark, 5f, V(x, Floor + 40f), V(x, Floor + 62f));
            Stroke(ink, Red, Line, V(x, Floor + 66f), V(x + 5f - f * 3f, Floor + 74f), V(x, Floor + 84f));
        }
        Guest(ink, false, 170f, new Pose { Way = -1f, Hand = V(128f, -20f + f * 6f), Low = 0.2f });
    }

    // A pot on the fire, and somebody who stirs.
    static void Kettle(Ink ink, int f)
    {
        Ground(ink);
        Vector2 rim = V(-40f, -8f);
        Round(ink, Dark, 4f, rim, 66f, 12f);
        Round(ink, Dark, Line, rim, 66f, 62f, 180f, 360f);
        foreach (float side in new[] { -1f, 1f }) Straight(ink, Dark, 5f, rim + V(side * 42f, -48f), V(rim.x + side * 52f, Floor));
        foreach (float x in new[] { -62f, -40f, -18f }) Stroke(ink, Red, Line, V(x, Floor + 2f), V(x - 6f, Floor + 9f), V(x + (f - 1) * 4f, Floor + 23f), V(x + 6f, Floor + 9f), V(x, Floor + 2f));
        for (int i = 0; i < 3; i++)
        {
            float x = -78f + i * 34f, bend = i % 2 == f % 2 ? 7f : -7f;
            Stroke(ink, Pale, Line, V(x, 20f), V(x + bend, 42f), V(x - bend, 66f), V(x + bend, 90f));
        }
        Vector2 hand = V(48f - f * 8f, 34f);
        Straight(ink, Dark, 5f, hand + V(6f, 8f), rim + V(26f - f * 14f, 0f));
        Guest(ink, true, 96f, new Pose { Way = -1f, Hand = hand });
    }

    static void Shop(Ink ink, int f)
    {
        Ground(ink);
        // He hangs behind the bars and never lets go.
        Box(ink, Dark, 40f, -40f, 200f, 112f);
        Round(ink, Dark, Line, V(120f, 40f), 26f, 32f);
        foreach (float side in new[] { -1f, 1f })
        {
            Dot(ink, Dark, V(120f + side * 10f, 48f), 5f);
            Stroke(ink, Dark, Line, V(120f + side * 20f, 6f), V(120f + side * 44f, -14f), V(120f + side * 40f, 18f));
        }
        Stroke(ink, Dark, Line, V(110f, 26f), V(120f, 21f), V(131f, 27f));
        foreach (float bar in new[] { 66f, 102f, 138f, 174f }) Straight(ink, Pale, 5f, V(bar, -38f), V(bar, 110f));
        Guest(ink, true, -110f, new Pose { Hand = V(-52f, 14f) });
        // A cup one way, coins the other.
        Round(ink, Red, Line, V(-38f + f * 26f, 24f), 9f, 12f);
        for (int i = 0; i < 3; i++) Round(ink, Red, Line, V(10f - f * 18f, -52f + i * 9f), 11f, 4f);
        Arrow(ink, Red, V(-20f, 62f), V(24f, 62f));
        Arrow(ink, Red, V(24f, -74f), V(-20f, -74f));
    }

    static void Ready(Ink ink, int f)
    {
        Ground(ink);
        float open = f * 18f;
        Box(ink, Dark, 30f, Floor, 150f, 100f);
        Straight(ink, Dark, 4f, V(30f + open, Floor - open * 0.2f), V(30f + open, 100f - open * 0.4f));
        Straight(ink, Dark, Line, V(150f, 100f), V(30f + open, 100f - open * 0.4f));
        for (int i = 0; i < f * 2; i++) Straight(ink, Dark, Line, V(34f, Floor + 24f + i * 46f), V(26f + open, Floor + 34f + i * 44f));
        Guest(ink, false, -30f, new Pose { Hand = V(26f + open, -10f) });
        Guest(ink, true, -130f, new Pose { Lean = -0.04f });
        // Something is out there.
        if (f == 2) foreach (float eye in new[] { 42f, 54f }) Dot(ink, Red, V(eye, 62f), 5f);
    }
}
