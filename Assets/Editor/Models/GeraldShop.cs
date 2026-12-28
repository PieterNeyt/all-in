using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// Gerald, who left the only review, as he is now: a thin prisoner outside the middle window of the bedroom, on a board that hangs on two ropes, and the plank with his trade.
// Origin on the floor below the middle of the window, on the face of the wall; +z goes into the room, so whoever buys stands there and looks to -z.
public static partial class GeraldShop
{
    // Metres.
    public const float PlankTop = 1.166f, CrateTop = 0.42f, RainHigh = 2.6f;
    public static readonly Vector3 Hips = new Vector3(0.02f, 0.96f, -0.47f), Lantern = new Vector3(-0.2f, PlankTop, -0.12f),
        Scales = new Vector3(-0.265f, 2.08f, -0.05f), Tin = new Vector3(0.27f, PlankTop, -0.09f);
    // In the bedroom: the middle window of the bay.
    public static readonly Vector3 InBedroom = new Vector3(-5.3159f, 0f, 4.3159f);
    public const float TurnInBedroom = 135f;
    // Where everything lies on the plank and how it is turned, and where its tag stands.
    public static readonly (string name, Vector3 at, float turn, Vector3 tag)[] Wares =
    {
        ("Torch", new Vector3(0.62f, PlankTop, 0.36f), 40f, new Vector3(0.545f, PlankTop, 0.475f)), ("Horn", new Vector3(0.25f, PlankTop, 0.36f), -32f, new Vector3(0.4f, PlankTop, 0.45f)),
        ("Night goggles", new Vector3(-0.05f, PlankTop, 0.35f), 8f, new Vector3(-0.05f, PlankTop, 0.475f)), ("Spell", new Vector3(-0.34f, PlankTop, 0.33f), 190f, new Vector3(-0.34f, PlankTop, 0.475f)),
        ("Broom", new Vector3(0.02f, PlankTop, 0.055f), -90f, new Vector3(0.2f, PlankTop, 0.1f)), ("Welder", new Vector3(0.56f, PlankTop, 0.15f), 20f, new Vector3(0.55f, PlankTop, 0.235f)),
        ("Crowbar", new Vector3(0.1f, PlankTop, 0.185f), 84f, new Vector3(0.13f, PlankTop, 0.24f)),
        // On the crate below the plank.
        ("Rope", new Vector3(-0.27f, CrateTop, 0.25f), 20f, new Vector3(-0.09f, CrateTop, 0.38f)), ("Door wedge", new Vector3(0.13f, CrateTop, 0.17f), 160f, new Vector3(0.13f, CrateTop, 0.28f)),
        ("Wind-up mouse", new Vector3(-0.19f, PlankTop, 0.38f), 150f, new Vector3(-0.19f, PlankTop, 0.475f)), ("Homesick yarn", new Vector3(0.02f, CrateTop, 0.32f), 30f, new Vector3(0.02f, CrateTop, 0.4f)),
        ("Nosebleed tonic", new Vector3(0.18f, CrateTop, 0.35f), 170f, new Vector3(0.18f, CrateTop, 0.41f)),
        ("Chalk", new Vector3(0.36f, PlankTop, 0.42f), 70f, new Vector3(0.33f, PlankTop, 0.475f)),
        ("Soul wick", new Vector3(-0.1f, CrateTop, 0.17f), 52f, new Vector3(-0.005f, CrateTop, 0.4f)),
        ("Lonely heart", new Vector3(0.66f, 0f, 0.3f), 190f, new Vector3(0.6f, 0f, 0.47f)),
        // Too heavy for the plank.
        ("Golden tooth", new Vector3(0.44f, 0f, 0.27f), 24f, new Vector3(0.36f, 0f, 0.47f)),
        ("Compass", new Vector3(0.44f, PlankTop, 0.3f), 200f, new Vector3(0.47f, PlankTop, 0.4f)),
    };

    static readonly Paint Green = Paint.Of("#4c543e", 0.08f), Tan = Paint.Of("#654b3b", 0.08f), Pale = Paint.Of("#6b665d", 0.05f), Dark = Paint.Of("#1f1f22", 0.05f), Trousers = Paint.Of("#2a2620", 0.05f).With(Pattern.Cloth, "#14110e", 5f), Thread = Paint.Of("#120c0a", 0.1f),
        Eye = Paint.Of("#b8ae96", 0.55f), Pupil = Paint.Of("#070606", 0.6f), Beard = Paint.Of("#4c463c", 0.05f), Beard2 = Paint.Of("#2f2a23", 0.05f), Beard3 = Paint.Of("#686052", 0.05f),
        Iron = Paint.Of("#1d1b1b", 0.25f, 0.4f).With(Pattern.Metal, "#2e1a10", 5f), Rust = Paint.Of("#432617", 0.1f, 0.2f).With(Pattern.Metal, "#1d120c", 6f), Board = Paint.Of("#40301f", 0.08f).With(Pattern.Wood, "#1b130c", 2.4f), Rope = Paint.Of("#54462f", 0.05f), Card = Paint.Of("#7a6a4a", 0.05f).With(Pattern.Paper, "#55472d", 3f),
        Mark = Paint.Of("#120d0b", 0.1f), Sack = Paint.Of("#3d3526", 0.05f).With(Pattern.Cloth, "#1e1912", 1.4f), Coin = Paint.Of("#6f5a2a", 0.4f, 0.7f), Tinned = Paint.Of("#4a4a48", 0.25f, 0.5f).With(Pattern.Metal, "#3a2114", 5f),
        Flame = Paint.Of("#ffb45a", 0f, 0f, 3.2f), Drop = Paint.Of("#8fa0b0", 0.6f, 0f, 0.12f),
        Holiday = Paint.Of("#1f4442", 0.05f).With(Pattern.Flowers, "#6a5628", 14f), Straw = Paint.Of("#6a5631", 0.05f), Band = Paint.Of("#4c1510", 0.05f), Black = Paint.Of("#121114", 0.25f), Steel = Paint.Of("#55565a", 0.4f, 0.6f), Glass = Paint.Of("#2b3138", 0.7f), Hollow = Paint.Of("#040303", 0f);

    public static readonly Paint Gold = Paint.Of("#c99a2e", 0.75f, 0.85f, 0.25f);
    static readonly Paint Price = Paint.Of("#c2ab7d", 0.05f, 0f, 0.11f).With(Pattern.Paper, "#8c774e", 1.4f);

    static Vector3[] Bend(int pieces, Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).ToArray();

    public static GameObject[] All() => new[] { Prisoner(), Small(), Stall(), Behind(), GeraldCrutch(), GeraldChair(), GeraldCrumb() };

    // A hair or a thin rope: three sides and open ends that nobody sees.
    static void Strand(Sculpt s, Paint paint, Vector3[] path, Func<float, float> thick)
    {
        Vector3 aside = Vector3.Cross((path[path.Length - 1] - path[0]).normalized, V(0.31f, 0.2f, 0.93f)).normalized;
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (path.Length - 1));
            Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, outward = Quaternion.AngleAxis(c * 360f, along) * (aside - along * Vector3.Dot(aside, along)).normalized;
            return (path[i] + outward * thick(r), outward);
        }, path.Length, 4);
    }

    // What he has in his pockets, each in the space of the hand that uses it (GeraldArm.OffsetOf says where that touches), and the coins he counts.
    static GameObject Small()
    {
        Seed(613);
        var model = new Model("Gerald things");
        // An old rag, bunched up in the fist and spread out below it.
        var rag = new Sculpt();
        const int around = 15;
        float[] wide = { 0f, 0.02f, 0.034f, 0.05f, 0.064f }, deep = { 0.03f, 0.031f, 0.052f, 0.066f, 0.07f };
        rag.Sheet(Sack.Times(1.9f), (r, c) =>
        {
            int k = Mathf.RoundToInt(r * 4f);
            float a = c * 2f * Mathf.PI, torn = k == 4 ? 1f + 0.16f * Mathf.Sin(a * 3f + 1f) + 0.09f * Mathf.Sin(a * 7f) : 1f;
            return (V(Mathf.Cos(a) * wide[k] * torn * 1.15f, -0.085f + Mathf.Sin(a) * wide[k] * torn, deep[k] + 0.004f * Mathf.Sin(a * 4f) * r), V(Mathf.Cos(a) * 0.7f, Mathf.Sin(a) * 0.7f, -0.6f).normalized);
        }, 5, around);
        rag.Sheet(Sack.Times(1.5f), (r, c) => { float a = -c * 2f * Mathf.PI, torn = 1f + 0.16f * Mathf.Sin(a * 3f + 1f) + 0.09f * Mathf.Sin(a * 7f); return (V(Mathf.Cos(a) * 0.064f * torn * 1.15f * r, -0.085f + Mathf.Sin(a) * 0.064f * torn * r, 0.0735f), Vector3.forward); }, 3, around);
        model.Part("Rag", null, Vector3.zero, rag);

        Vector3 pinch = V(0.026f, -0.104f, 0.067f), point = V(-0.146f, -0.822f, 0.55f);
        var pencil = new Sculpt();
        pencil.Lathe(Band.Times(1.5f), pinch - point * 0.075f, point, 6, H(0f, 0f), H(0.0042f, 0f), H(0.0042f, 0.098f), H(0.0042f, 0.1f));
        pencil.Lathe(Card.Times(1.2f), pinch + point * 0.025f, point, 6, H(0.0042f, 0f), H(0.0014f, 0.016f));
        pencil.Lathe(Mark, pinch + point * 0.041f, point, 5, H(0.0014f, 0f), H(0f, 0.004f));
        model.Part("Pencil", null, Vector3.zero, pencil);

        Sculpt Money(Vector3 at, Vector3 axis)
        {
            var coin = new Sculpt();
            coin.Lathe(Coin.Times(1.25f), at, axis, 11, H(0f, -0.0013f), H(0.0135f, -0.0013f), H(0.0135f, 0.0013f), H(0f, 0.0013f));
            return coin;
        }
        model.Part("Coin", null, Vector3.zero, Money(pinch + V(0f, 0f, 0.009f), V(0.2f, 0.9f, 0.3f).normalized));
        for (int i = 0; i < 4; i++) model.Part("Counted " + i, null, V(0.1f + R(-0.002f, 0.002f), PlankTop + 0.0015f + 0.0028f * i, -0.2f + R(-0.002f, 0.002f)), Money(Vector3.zero, V(R(-0.04f, 0.04f), 1f, R(-0.04f, 0.04f)).normalized));

        // Along x through the left fist; the thumb is on the side of the bowl.
        var spoon = new Sculpt();
        Vector3 fist = V(0f, -0.092f, 0.028f);
        spoon.Tube(Steel.Times(1.3f), Bend(6, t => fist + V(Mathf.Lerp(0.055f, -0.1f, t), 0.004f * Mathf.Sin(t * 3f), 0f)), t => Mathf.Lerp(0.0052f, 0.0032f, t), 6);
        int bowl = spoon.Count;
        spoon.Lathe(Steel.Times(1.5f), Vector3.zero, Vector3.forward, 12, H(0f, 0.0075f), H(0.012f, 0.005f), H(0.0195f, 0f), H(0.0185f, -0.0008f), H(0.012f, 0.0035f), H(0f, 0.0058f));
        spoon.Move(bowl, fist + V(-0.12f, 0f, -0.003f), Quaternion.identity, 1.2f);
        model.Part("Spoon", null, Vector3.zero, spoon);

        // Open, in the left hand: thumb on the edge. Its pages look back along the fingers.
        var book = new Sculpt();
        Vector3 held = V(-0.026f, -0.104f, 0.067f);
        Lean.Slab(book, Band.Times(0.8f), held + V(0f, -0.006f, 0.07f), V(0.056f, 0.0022f, 0.082f), 0.001f);
        foreach (float half in Sides)
        {
            float middle = 0.07f + half * 0.039f;
            book.Sheet(Pale.Times(1.75f), (r, c) => { float x = Mathf.Lerp(-0.051f, 0.051f, c), z = Mathf.Lerp(-0.038f, 0.038f, r); return (held + V(x, 0.0035f - 0.006f * Mathf.Pow(z * half / 0.038f, 2f) * 0.5f, middle + z), Vector3.up); }, 5, 3);
            for (int i = 0; i < 7; i++)
            {
                float x = 0.038f - i * 0.0115f, wide2 = R(0.018f, 0.03f);
                if (half > 0f && i > 3) break;
                Lean.Stroke(book, Mark, held + V(x, 0.0048f, middle - wide2), held + V(x + R(-0.001f, 0.001f), 0.0048f, middle + wide2), Vector3.up, 0.0009f);
            }
        }
        model.Part("Book", null, Vector3.zero, book);

        var watch = new Sculpt();
        Vector3 hangs = held + V(0f, 0f, 0.036f);
        watch.Lathe(Coin.Times(1.1f), hangs - V(0f, 0.006f, 0f), Vector3.up, 16, H(0f, 0f), H(0.024f, 0.001f), H(0.0275f, 0.005f), H(0.0265f, 0.0105f), H(0.024f, 0.011f));
        watch.Lathe(Pale.Times(1.9f), hangs + V(0f, 0.0046f, 0f), Vector3.up, 16, H(0.024f, 0f), H(0f, 0.0004f));
        for (int i = 0; i < 12; i++) { Vector3 way = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward; Lean.Stroke(watch, Mark, hangs + way * 0.018f + V(0f, 0.0054f, 0f), hangs + way * 0.0215f + V(0f, 0.0054f, 0f), Vector3.up, i % 3 == 0 ? 0.0013f : 0.0007f); }
        Lean.Stroke(watch, Mark, hangs + V(0f, 0.0056f, 0f), hangs + V(0.004f, 0.0056f, 0.016f), Vector3.up, 0.0009f);
        Lean.Stroke(watch, Mark, hangs + V(0f, 0.0056f, 0f), hangs + V(-0.009f, 0.0056f, 0.005f), Vector3.up, 0.0013f);
        Ironwork.Hoop(watch, Coin, hangs - V(0f, 0f, 0.032f), Vector3.right, 0.0055f, 0.0014f, 8, 3);
        for (int i = 0; i < 7; i++) Ironwork.Ring(watch, Coin.Times(0.8f), held + V(-0.004f + 0.002f * i, -0.012f - i * 0.0125f, 0.002f), i % 2 == 0 ? Vector3.right : Vector3.forward, Vector3.down, 0.013f, 0.007f, 0.0015f, 6, 3);
        model.Part("Watch", null, Vector3.zero, watch);
        return model.Save();
    }

    // The straw hat of his holiday. Origin in the middle of its brim.
    static Sculpt Hat()
    {
        var s = new Sculpt();
        const int around = 24;
        Vector3 On(int i, float size, float y) { float a = i * 2f * Mathf.PI / around; return V(Mathf.Sin(a) * 0.115f * size, y, Mathf.Cos(a) * 0.125f * size); }
        void Row(int first, int i, bool isBoth)
        {
            int next = first + around + 1;
            foreach ((int a, int b, int c) in new[] { (first + i, next + i, next + i + 1), (first + i, next + i + 1, first + i + 1) }) if (isBoth) s.BothSides(a, b, c); else s.Triangle(a, c, b);
        }
        // The brim hangs, and something has bitten a piece out of it.
        for (int r = 0; r < 4; r++)
            for (int i = 0; i <= around; i++)
            {
                int k = i % around;
                float a = k * 2f * Mathf.PI / around, bite = k == 3 ? 0.62f : k == 4 ? 0.5f : k == 5 ? 0.78f : 1f, far = r / 3f * bite;
                s.Add(On(k, 1f + 0.66f * far * (1f + 0.05f * Mathf.Sin(k * 2.7f)), 0.004f + far * far * (0.016f * Mathf.Sin(a * 2f + 0.6f) + 0.007f * Mathf.Sin(a * 5f) - 0.012f)), V(Mathf.Sin(a) * 0.3f, 1f, Mathf.Cos(a) * 0.3f).normalized, Straw.Times((r % 2 == 0 ? 1f : 0.72f) * (r == 3 ? 0.6f : 1f)));
            }
        for (int r = 0; r < 3; r++) for (int i = 0; i < around; i++) Row(r * (around + 1), i, true);
        // The crown, dented, with a hole above the band.
        (float size, float y)[] rings = { (1f, 0f), (0.985f, 0.042f), (0.96f, 0.066f), (0.93f, 0.088f), (0.84f, 0.097f), (0f, 0.086f) };
        int crown = s.Count;
        for (int r = 0; r < rings.Length; r++)
            for (int i = 0; i <= around; i++)
            {
                float a = i * 2f * Mathf.PI / around, dent = 1f - 0.13f * Mathf.Exp((Mathf.Cos(a - 0.6f) - 1f) * 9f) * rings[r].y / 0.09f;
                s.Add(On(i, rings[r].size * dent, rings[r].y * (r > 2 ? dent : 1f)) + (r > 1 && r < 5 && i > 19 && i < 24 ? V(0.009f * Mathf.Sin(i * 4f + r * 2f), 0.008f * Mathf.Sin(i * 7f + r * 5f), 0f) : Vector3.zero), V(Mathf.Sin(a), r < 3 ? 0.1f : r == 3 ? 0.7f : 2f, Mathf.Cos(a)).normalized, Straw.Times(r % 2 == 0 ? 1f : 0.74f));
            }
        for (int r = 0; r < rings.Length - 1; r++)
            for (int i = 0; i < around; i++)
                if (!(r == 1 && (i == 21 || i == 22) || r == 2 && i >= 20 && i <= 22 || r == 3 && i == 21)) Row(crown + r * (around + 1), i, false);
        s.Lathe(Hollow, Vector3.zero, Vector3.up, 12, H(0.1f, 0.02f), H(0.1f, 0.07f), H(0.07f, 0.082f), H(0f, 0.08f));
        // Broken straws around the hole and the bite, and hair that comes out.
        for (int i = 0; i < 9; i++)
        {
            Vector3 root = On(20 + i % 4, 0.96f, i < 4 ? 0.046f : 0.085f);
            Strand(s, i % 4 == 3 ? Beard3 : Straw, new[] { root, root + V(R(-0.012f, 0.012f), i < 4 ? 0.012f : -0.012f, 0.006f), root + V(R(-0.022f, 0.022f), i < 4 ? 0.02f : -0.018f, R(0.008f, 0.022f)) }, q => 0.0018f * (1f - 0.8f * q));
        }
        for (int i = 0; i < 5; i++)
        {
            Vector3 root = On(3 + i / 2, 1.3f, 0f);
            Strand(s, Straw, new[] { root, root * 1.12f, root * R(1.2f, 1.32f) + V(R(-0.01f, 0.01f), -0.008f, 0f) }, q => 0.0017f * (1f - 0.8f * q));
        }
        // The red band.
        s.Sheet(Band, (r, c) => { int i = Mathf.RoundToInt(c * around); float a = c * 2f * Mathf.PI; return (On(i, 1.03f, Mathf.Lerp(0.004f, 0.041f + 0.003f * Mathf.Sin(a * 4f), r)), V(Mathf.Sin(a), 0f, Mathf.Cos(a))); }, 2, around + 1);
        s.Shade(0, (p, n, c) => c * Mathf.Lerp(0.45f, 1.15f, Mathf.PerlinNoise(p.x * 21f + 6f, p.z * 21f + p.y * 26f + 6f)));
        return s;
    }

    // A lock of hair that lies on something: a ridge that is open at the back.
    static void Lock(Sculpt s, Paint paint, Vector3[] path, Vector3 outward, float thick)
    {
        int first = s.Count, last = path.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            float t = i / (float)last, wide = thick * (1f - t * t);
            Vector3 across = Vector3.Cross(path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)], outward).normalized;
            s.Add(path[i] - across * wide, (outward * 0.45f - across).normalized, paint);
            s.Add(path[i] + outward * wide, outward, paint);
            s.Add(path[i] + across * wide, (outward * 0.45f + across).normalized, paint);
            if (i == 0) continue;
            for (int k = 0; k < 2; k++)
            {
                int a = first + (i - 1) * 3 + k;
                s.Triangle(a, a + 1, a + 4);
                s.Triangle(a, a + 4, a + 3);
            }
        }
    }

    static void Seam(Sculpt sculpt, Volume under, Vector3 from, Vector3 to, int count, float size = 1f)
    {
        Vector3[] line = Enumerable.Range(0, count).Select(i => under.Touch(Vector3.Lerp(from, to, i / (count - 1f)), Vector3.back) + Vector3.forward * (0.0012f * size)).ToArray();
        Lean.Cord(sculpt, Thread, line, _ => 0.0024f * size, 3);
        Vector3 across = Vector3.Cross((to - from).normalized, Vector3.forward) * (0.011f * size);
        for (int i = 1; i < count - 1; i++) Lean.Stroke(sculpt, Thread, line[i] - across + Vector3.forward * (0.0035f * size), line[i] + across + Vector3.forward * (0.0035f * size), Vector3.forward, 0.0019f * size);
    }

    // ---- What he sells on

    // Digits as somebody draws them who was never paid by the hour. Right is right for whoever reads it.
    static readonly string[] Digits =
    {
        ".5 1,.1 .8,0 .4,.3 0,.8 .1,1 .5,.8 .9,.5 1", ".2 .75,.55 1,.5 0", "0 .8,.4 1,.9 .8,.8 .5,0 0,1 .05", ".05 .95,.9 1,.4 .55,.9 .35,.6 0,0 .1", ".7 0,.75 1,0 .35,1 .4", ".9 1,.15 .95,.1 .55,.7 .6,.9 .25,.5 0,0 .1",
        ".8 1,.2 .6,.05 .2,.5 0,.9 .25,.6 .5,.1 .35", "0 .95,1 1,.35 0", ".5 .5,.1 .8,.5 1,.9 .8,.1 .25,.5 0,.95 .2,.5 .5", ".9 .7,.5 .5,.1 .75,.5 1,.9 .8,.7 0",
    };

    static void Marks(Sculpt s, Paint paint, string number, Vector3 middle, Vector3 right, Vector3 up, float high, float thick)
    {
        float wide = high * 0.6f, step = high * 0.86f;
        for (int i = 0; i < number.Length; i++)
        {
            Vector3 corner = middle + right * ((i - number.Length / 2f + 0.5f) * step - wide / 2f) - up * (high / 2f);
            Vector3[] line = Digits[number[i] - '0'].Split(',').Select(p => p.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(p => corner + right * (p[0] * wide) + up * (p[1] * high)).ToArray();
            for (int k = 1; k < line.Length; k++) s.Beam(paint, line[k - 1], line[k], thick, 0.0008f);
        }
    }

    // One of the two in the middle: how far it is pushed aside, over which height, and how far into the room.
    static void Upright(Sculpt s, float side, float aside, float over, float into, float high) => s.Tube(Iron, Bend(18, t =>
    {
        float y = Mathf.Lerp(1.1f, 3.32f, t), bent = Mathf.Exp(-Mathf.Pow((y - high) / over, 2f));
        return V(side * (0.105f + aside * bent), y, -0.1f + into * bent);
    }), _ => 0.0165f, 7);

    static GameObject Stall()
    {
        Seed(77);
        var model = new Model("Gerald stall");
        var s = new Sculpt();
        // Three crooked boards in the room and one that goes out through the bars.
        for (int i = 0; i < 3; i++)
        {
            float z = 0.1f + i * 0.155f, left = -0.56f + R(-0.03f, 0.02f), right = 0.73f + R(-0.03f, 0.04f);
            s.Box(Board.Times(0.85f + 0.13f * i), V((left + right) / 2f, PlankTop - 0.0135f + (i == 1 ? -0.003f : 0f), z), V((right - left) / 2f, 0.0125f, 0.0745f), 0.004f, Quaternion.Euler(R(-0.6f, 0.6f), R(-0.7f, 0.7f), R(-0.2f, 0.2f)), 1);
        }
        s.Box(Board.Times(0.7f), V(0.01f, PlankTop - 0.014f, -0.13f), V(0.37f, 0.012f, 0.155f), 0.004f, Quaternion.Euler(0f, 0.8f, 0f), 1);
        foreach (float x in new[] { -0.47f, 0.62f })
        {
            s.Box(Board.Times(0.6f), V(x, PlankTop - 0.045f, 0.24f), V(0.022f, 0.02f, 0.22f), 0.004f, null, 1);
            s.Beam(Board.Times(0.55f), V(x, PlankTop - 0.06f, 0.42f), V(x, 0.78f, 0.02f), 0.018f, 0.018f);
        }
        for (int i = 0; i < 12; i++) s.Lathe(Rust, V(i % 2 == 0 ? -0.47f : 0.62f, PlankTop - 0.001f, 0.06f + i / 2 * 0.075f), Vector3.up, 6, H(0.006f, 0f), H(0.004f, 0.003f), H(0f, 0.0035f));
        // What the rain and the wares left behind.
        s.Shade(0, (p, n, c) => c * (0.5f + 0.75f * Mathf.PerlinNoise(p.x * 9f + 3f, p.z * 14f + 8f)));
        model.Part("Plank", null, Vector3.zero, s);
        var crate = new Sculpt();
        for (int i = 0; i < 4; i++) crate.Box(Board.Times(0.65f + 0.09f * (i % 3)), V(-0.1f, CrateTop - 0.01f, 0.1f + i * 0.1f), V(0.33f, 0.01f, 0.047f), 0.003f, Quaternion.Euler(0f, R(-1f, 1f), 0f), 1);
        for (int i = 0; i < 3; i++) crate.Box(Board.Times(0.5f + 0.1f * i), V(-0.1f, 0.07f + i * 0.13f, 0.43f), V(0.31f, 0.055f, 0.009f), 0.003f, Quaternion.Euler(0f, 0f, R(-1f, 1f)), 1);
        foreach (float side in Sides) crate.Box(Board.Times(0.45f), V(-0.1f + side * 0.3f, 0.2f, 0.25f), V(0.01f, 0.2f, 0.17f), 0.003f, null, 1);
        model.Part("Crate", null, Vector3.zero, crate);

        foreach ((string name, _, _, Vector3 at) in Wares)
        {
            // A folded piece of cardboard that leans back a little.
            var tag = new Sculpt();
            Quaternion lean = Quaternion.Euler(-24f, R(-14f, 14f), R(-4f, 4f));
            tag.Box(Price.Times(R(0.85f, 1.05f)), lean * V(0f, 0.026f, 0f), V(0.036f, 0.026f, 0.0014f), 0.001f, lean, 1);
            tag.Box(Card.Times(0.5f), V(0f, 0.018f, -0.024f), V(0.03f, 0.022f, 0.0012f), 0.001f, Quaternion.Euler(28f, 0f, 0f), 1);
            model.Part("Tag " + name, null, at, tag);
        }

        // Bars as thick as a thumb. In the middle somebody has pulled at two of them for years.
        var bars = new Sculpt();
        const float deep = -0.1f, low = 1.1f;
        foreach (float side in Sides)
        {
            bars.Tube(Iron, 0.0165f, 7, V(side * 0.36f, low, deep), V(side * 0.36f, 2.92f, deep));
        }
        foreach (float y in new[] { 1.24f, 2.12f, 2.75f })
        {
            bars.Box(Iron, V(0f, y, deep), V(0.44f, 0.017f, 0.007f), 0.003f, null, 1);
            foreach (float x in new[] { -0.36f, -0.105f, 0.105f, 0.36f }) bars.Lathe(Iron, V(x, y, deep), Vector3.up, 7, H(0.0165f, -0.026f), H(0.026f, -0.02f), H(0.026f, 0.02f), H(0.0165f, 0.026f));
        }
        model.Part("Bars", null, Vector3.zero, bars);
        // He can push them away: see GeraldPlace.Bent.
        foreach (float side in Sides)
        {
            Sculpt Bar(bool isBent) { var bar = new Sculpt(); Upright(bar, side, isBent ? 0.2f : 0.085f, isBent ? 0.36f : 0.22f, isBent ? 0.11f : 0f, isBent ? 1.78f : 1.7f); return bar; }
            model.Living(side < 0f ? "Bar L" : "Bar R", null, Bar(false), Bar(true), ("Bent", Bar(true)), ("Straight", Bar(false)));
        }

        Lamp(model);
        Weighing(model);
        Money(model);
        return model.Save();
    }

    static void Lamp(Model model)
    {
        var s = new Sculpt();
        s.Lathe(Tinned, Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.058f, 0f), H(0.06f, 0.012f), H(0.05f, 0.03f), H(0.036f, 0.036f), H(0.03f, 0.046f), H(0f, 0.046f));
        s.Lathe(Tinned, V(0f, 0.158f, 0f), Vector3.up, 12, H(0f, -0.004f), H(0.032f, 0f), H(0.05f, 0.004f), H(0.032f, 0.03f), H(0.02f, 0.034f), H(0.024f, 0.05f), H(0f, 0.058f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
            s.Tube(Tinned, 0.0032f, 4, outward * 0.05f + V(0f, 0.03f, 0f), outward * 0.056f + V(0f, 0.095f, 0f), outward * 0.045f + V(0f, 0.162f, 0f));
        }
        Ironwork.Hoop(s, Tinned, V(0f, 0.098f, 0f), Vector3.up, 0.055f, 0.003f, 14, 4);
        s.Tube(Tinned, Bend(9, t => V(Mathf.Cos(t * Mathf.PI) * 0.062f, 0.1f + Mathf.Sin(t * Mathf.PI) * 0.155f, 0f)), _ => 0.0026f, 4);
        model.Part("Lantern", null, Lantern, s, Quaternion.Euler(0f, 20f, 0f));
        var flame = new Sculpt();
        flame.Lathe(Flame, Vector3.zero, Vector3.up, 7, H(0f, 0f), H(0.0095f, 0.012f), H(0.0105f, 0.022f), H(0.005f, 0.043f), H(0f, 0.058f));
        model.Part("Lantern flame", null, Lantern + V(0f, 0.05f, 0f), flame);
    }

    // Two dishes that are never level, on a hook in the bars.
    static void Weighing(Model model)
    {
        var s = new Sculpt();
        s.Tube(Rust, 0.004f, 5, V(0f, 0.045f, -0.045f), V(0f, 0.05f, 0f), V(0f, 0.01f, 0f));
        Ironwork.Hoop(s, Rust, Vector3.zero, Vector3.forward, 0.012f, 0.0035f, 10, 4);
        model.Part("Scales hook", null, Scales, s);
        var beam = new Sculpt();
        beam.Tube(Rust, Bend(6, t => V(Mathf.Lerp(-0.12f, 0.12f, t), -0.012f - 0.012f * Mathf.Cos(t * 6.28f), 0f)), t => 0.0048f, 5);
        beam.Prism(Rust, V(0f, -0.015f, 0f), H(0.006f, 0.002f), V(0f, -0.085f, 0f), H(0.0015f, 0.001f));
        model.Part("Scales beam", null, Scales, beam);
        foreach (float side in Sides)
        {
            var dish = new Sculpt();
            for (int i = 0; i < 3; i++) dish.Tube(Rust, 0.0013f, 3, Vector3.zero, Quaternion.Euler(0f, i * 120f, 0f) * V(0f, -0.17f, 0.052f));
            dish.Lathe(Rust, V(0f, -0.188f, 0f), Vector3.up, 13, H(0f, 0f), H(0.03f, 0.003f), H(0.054f, 0.018f), H(0.052f, 0.0185f), H(0.028f, 0.006f), H(0f, 0.004f));
            if (side < 0f) dish.Lathe(Tinned, V(0.006f, -0.184f, 0.004f), Vector3.up, 9, H(0f, 0f), H(0.017f, 0f), H(0.019f, 0.02f), H(0.009f, 0.027f), H(0.012f, 0.035f), H(0f, 0.038f));
            model.Part(side < 0f ? "Scales dish L" : "Scales dish R", null, Scales + V(side * 0.12f, -0.026f, 0f), dish);
        }
    }

    // An old tin for biscuits. The coins are one heap that comes up as there is more.
    static void Money(Model model)
    {
        var s = new Sculpt();
        s.Lathe(Tinned, Vector3.zero, Vector3.up, 14, H(0f, 0f), H(0.062f, 0f), H(0.064f, 0.004f), H(0.061f, 0.05f), H(0.064f, 0.092f), H(0.067f, 0.095f), H(0.063f, 0.097f), H(0.058f, 0.05f), H(0.06f, 0.004f), H(0f, 0.003f));
        s.Box(Card, V(0f, 0.05f, 0.066f), V(0.042f, 0.03f, 0.0012f), 0.001f, Quaternion.Euler(-3f, 0f, 4f), 1);
        model.Part("Money tin", null, Tin, s);
        var coins = new Sculpt();
        coins.Lathe(Coin.Times(0.5f), V(0f, -0.06f, 0f), Vector3.up, 12, H(0.056f, 0f), H(0.055f, 0.058f), H(0.03f, 0.066f), H(0f, 0.07f));
        for (int i = 0; i < 34; i++)
        {
            float a = i * 2.4f, r = 0.05f * Mathf.Sqrt((i + 0.5f) / 34f);
            coins.Lathe(Coin.Times(R(0.6f, 1.2f)), V(Mathf.Cos(a) * r, 0.0085f - r * 0.17f + (i % 3) * 0.002f, Mathf.Sin(a) * r), V(R(-0.7f, 0.7f), 1f, R(-0.7f, 0.7f)), 8, H(0f, -0.001f), H(0.0115f, -0.001f), H(0.0115f, 0.0012f), H(0f, 0.0012f));
        }
        model.Part("Money coins", null, Tin + V(0f, 0.012f, 0f), coins);
    }


    // Everything outside behind him: the wet night and what hangs there.
    static GameObject Behind()
    {
        Seed(12);
        var model = new Model("Gerald night");
        var night = new Sculpt();
        // The room wanders, so it has its own mist: thick below, with a pale spot where the moon should be.
        const float far = 3.5f, wide = far / 2.02f, eyes = 1.6f, middle = 1.348f;
        night.Sheet(Paint.Of("#ffffff", 0f, 0f, 1f), (r, c) => { float a = Mathf.Lerp(-0.72f, 0.72f, c); return (V(Mathf.Sin(a) * far, eyes + (Mathf.Lerp(0.7f, 4.1f, r) - eyes) * wide, middle - Mathf.Cos(a) * far), V(-Mathf.Sin(a), 0f, Mathf.Cos(a))); }, 22, 25);
        night.Shade(0, (p, n, c) =>
        {
            p = V(p.x / wide, eyes + (p.y - eyes) / wide, p.z);
            float moon = Mathf.Exp(-V(p.x + 0.18f, (p.y - 2.75f) * 0.9f, 0f).sqrMagnitude / 0.1f), low = Mathf.Exp(-Mathf.Max(0f, p.y - 1f) * 1.5f), drift = Mathf.PerlinNoise(p.x * 2.6f + 7f, p.y * 1.7f) * Mathf.PerlinNoise(p.x * 5f, p.y * 4f + 2f);
            float light = 0.0025f + 0.011f * low * (0.5f + drift) + 0.035f * moon * (0.6f + 0.8f * drift);
            return new Color(light * 0.72f, light * 0.86f, light);
        });
        model.Part("Mist", null, Vector3.zero, night);

        var hung = new Sculpt();
        void Hang(float x, float from, float to, float z) => hung.Tube(Rope, 0.006f, 4, V(x * 0.9f, 3.6f, z), V(x, from, z), V(x, to, z));
        // Two sacks that are full, a coil and two hooks.
        foreach ((float x, float y, float size) in new[] { (0.33f, 2.02f, 1f), (-0.37f, 2.38f, 0.8f) })
        {
            Hang(x, y + 0.3f, y + 0.16f * size, -0.62f);
            new Volume().Ball(V(x, y - 0.04f * size, -0.62f), V(0.1f, 0.12f, 0.075f) * size).Limb(V(x, y + 0.06f * size, -0.62f), V(x, y + 0.18f * size, -0.62f), 0.045f * size, 0.022f * size, 0.05f).Ball(V(x + 0.04f * size, y + 0.2f * size, -0.62f), V(0.04f, 0.022f, 0.03f) * size, 0.02f).Fold(p => 0.006f * Mathf.Sin(p.x * 70f + p.y * 20f)).Skin(hung, Sack, 0.024f);
            hung.Lathe(Rope, V(x, y + 0.15f * size, -0.62f), Vector3.up, 8, H(0.026f * size, -0.008f), H(0.034f * size, 0f), H(0.026f * size, 0.008f));
        }
        for (int i = 0; i < 4; i++) Ironwork.Hoop(hung, Rope.Times(0.8f + 0.1f * i), V(-0.16f + 0.006f * i, 2.5f, -0.6f + 0.012f * i), V(0.3f, 0.05f * i, 1f), 0.085f + 0.004f * (i % 2), 0.0075f, 16, 4);
        Hang(-0.16f, 2.8f, 2.58f, -0.58f);
        foreach ((float x, float y) in new[] { (0.12f, 2.42f), (0.2f, 2.68f) })
        {
            Hang(x, y + 0.2f, y + 0.05f, -0.55f);
            hung.Tube(Rust, Bend(8, t => V(x + Mathf.Sin(t * 4.4f) * 0.03f, y + 0.05f - t * 0.05f - Mathf.Sin(t * 3.1f) * 0.045f, -0.55f)), t => Mathf.Lerp(0.007f, 0.002f, t), 5);
        }
        model.Part("Hung", null, Vector3.zero, hung);


        // Twice as high as what one sees, so that it can fall for ever.
        var rain = new Sculpt();
        for (int i = 0; i < 80; i++)
        {
            Vector3 at = V(R(-0.55f, 0.55f), R(0f, RainHigh), R(-0.66f, -0.24f));
            float length = R(0.07f, 0.16f);
            foreach (float up in new[] { 0f, RainHigh }) rain.Prism(Drop, at + V(0f, up, 0f), H(0.0009f, 0.0009f), at + V(0.012f, up + length, 0f), H(0.0006f, 0.0006f));
        }
        model.Part("Rain", null, V(0f, 0.95f, 0f), rain);
        return model.Save();
    }
}
