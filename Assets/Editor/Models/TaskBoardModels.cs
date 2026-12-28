using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;
using Real = ShopReal;

// The board that tells who does what tonight, in the space of a door of a room as the bricks are: z goes out of the room, everything is read from -z.
public static class TaskBoardModels
{
    public const string Board = "Task board", Note = "Task note";
    // Of the black of the board, and the middles of what is on it.
    public const float Front = -0.79f, NotesHigh = 1.6f, TitleHigh = 2.52f, BelowHigh = 0.71f;
    const float HalfWide = 1.27f, Low = 0.6f, High = 2.68f;

    static readonly Paint
        Wall = Paint.Of("#3a2a1d", 0.1f).With(Pattern.Wood, "#1a110b", 1f), Oak = Paint.Of("#4d3725", 0.22f).With(Pattern.Wood, "#21150d", 1f), OakAcross = Paint.Of("#4d3725", 0.22f).With(Pattern.Wood, "#21150d", -1f),
        Slate = Paint.Of("#1d211d", 0.12f).With(Pattern.Wood, "#121512", -1f), Iron = Paint.Of("#2a2624", 0.35f, 0.5f).With(Pattern.Metal, "#2c160c", 8f), Chalk = Paint.Of("#b9b5a8", 0.02f), Pink = Paint.Of("#9c5a55", 0.02f),
        Sheet = Paint.Of("#a8946b", 0.05f).With(Pattern.Paper, "#8a744c", 1.6f), Scrap = Paint.Of("#7d6d4e", 0.05f).With(Pattern.Paper, "#5b4c33", 2f), Rag = Paint.Of("#6b6354", 0.03f).With(Pattern.Cloth, "#3d372c", 1.5f), Twine = Paint.Of("#6d5a3a", 0.05f), Black = Paint.Of("#141211", 0.3f);

    static readonly Color Dust = Paint.Of("#6f7169").Color, Grime = Paint.Of("#0f0a07").Color, Blood = Paint.Of("#2c0705").Color, Stain = Paint.Of("#5a4526").Color;
    static readonly float[] Sides = { -1f, 1f };

    [MenuItem("Hotel/Parts/Task board")]
    static void Make() => Debug.Log(All());

    // The scene needs them; make them before NightSetup.Build.
    public static string All() => string.Join("\n", Enumerable.Range(1, Crew.Most).Select(NoteOf).Prepend(BoardModel()).Append(WallDrawingSetup.Make()).Select(m => Model.Report(m, 40000)));

    static Vector2 P(float x, float y) => new Vector2(x, y);
    static float Spots(Vector3 p, float size) => LootModels.Patches(p, size);

    // ---- The board

    static GameObject BoardModel()
    {
        Seed(98);
        var model = new Model(Board);
        model.Part("Planks", null, Vector3.zero, Planks());
        model.Part("Board", null, Vector3.zero, Panel());
        model.Part("On it", null, Vector3.zero, OnIt());
        return model.Save();
    }

    // The doorway is nailed shut from the floor to the point, over the place where the leaf hung.
    static Sculpt Planks()
    {
        var s = new Sculpt();
        const float half = 1.3f;
        float Reach(float y) => y < 1.7f ? half : half * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((y - 1.7f) / 1.95f, 2f)));
        Flat(s, Black, Vector3.back, V(-half, 0f, -0.58f), V(half, 0f, -0.58f), V(half, 3.3f, -0.58f), V(-half, 3.3f, -0.58f));
        for (float y = 0f; y < 3.4f;)
        {
            float high = R(0.15f, 0.23f), wide = Reach(y + high) + R(-0.015f, 0.015f), deep = R(-0.655f, -0.625f), lean = R(-0.7f, 0.7f);
            s.Box(Wall.Times(R(0.7f, 1.25f)), V(0f, y + high / 2f, deep + 0.02f), V(wide, high / 2f - 0.004f, 0.02f), 0.006f, Quaternion.Euler(0f, 0f, lean), 1);
            foreach (float side in Sides) for (int i = 0; i < 2; i++) Lean.Head(s, Iron, V(side * (wide - 0.07f - i * R(0.02f, 0.05f)), y + high * (0.28f + 0.44f * i), deep - 0.001f), Vector3.back, 0.009f, 0.004f, 7);
            y += high;
        }
        s.Shade(0, (p, n, c) => Real.Mix(Real.Mix(c, Grime, 0.75f * Real.Step(0.5f, 0f, p.y) + 0.4f * Real.Step(0.5f, 0.75f, Spots(p, 2.2f))), Dust, 0.16f * Real.Step(0.55f, 0.8f, Spots(p + V(3f, 1f, 0f), 3f))));
        return s;
    }

    static Sculpt Panel()
    {
        var s = new Sculpt();
        // Seven wide boards, painted black once.
        const int boards = 7;
        float each = (High - Low) / boards;
        for (int i = 0; i < boards; i++)
        {
            float y = Low + each * (i + 0.5f), sunk = i % 2 == 0 ? 0f : 0.0022f;
            int first = s.Count;
            const int across = 90, up = 12;
            s.Sheet(Slate.Times(R(0.85f, 1.15f)), (r, c) =>
            {
                float x = Mathf.Lerp(-HalfWide, HalfWide, c), v = (r - 0.5f) * (each - 0.003f), edge = Mathf.Max(0f, Mathf.Abs(r - 0.5f) * 2f - 0.93f) / 0.07f;
                return (V(x, y + v, Front + sunk + 0.004f * edge * edge), V(0f, Mathf.Sign(r - 0.5f) * edge * 0.7f, -1f).normalized);
            }, up, across);
            Flat(s, Black, Vector3.back, V(-HalfWide, y - each / 2f, Front + 0.009f), V(HalfWide, y - each / 2f, Front + 0.009f), V(HalfWide, y + each / 2f, Front + 0.009f), V(-HalfWide, y + each / 2f, Front + 0.009f));
        }
        s.Shade(0, (p, n, c) =>
        {
            // Wiped a thousand times in the same arcs, and never washed.
            float arc = Mathf.Sin((P(p.x + 0.5f, p.y - 0.4f).magnitude + 0.05f * Spots(p, 4f)) * 60f), wiped = Real.Step(0.4f, 0.8f, Spots(p, 1.7f)) * (0.55f + 0.45f * arc);
            Color dusty = Real.Mix(c, Dust, 0.34f * wiped + 0.3f * Real.Step(Low + 0.35f, Low, p.y) * Spots(p, 6f));
            float ran = Real.Step(0.075f, 0.02f, Mathf.Abs(p.x - 1.02f - 0.02f * Mathf.Sin(p.y * 9f))) * Real.Step(0.9f, 1.4f, p.y) * Real.Step(0.35f, 0.6f, Spots(V(p.x * 6f, p.y * 0.6f, 0f), 3f));
            return Real.Mix(dusty, Grime, 0.7f * ran + 0.5f * Real.Step(HalfWide - 0.12f, HalfWide, Mathf.Abs(p.x)));
        });
        int frame = s.Count;
        const float wide = 0.058f;
        // The frame was mended on the right with another piece.
        foreach (float y in new[] { Low - wide * 0.6f, High + wide * 0.6f }) s.Box(OakAcross.Times(R(0.85f, 1.1f)), V(0f, y, Front - 0.004f), V(HalfWide + wide, wide, 0.034f), 0.008f, Quaternion.Euler(0f, 0f, R(-0.25f, 0.25f)), 2);
        s.Box(Oak, V(-HalfWide - wide * 0.4f, (Low + High) / 2f, Front - 0.001f), V(wide, (High - Low) / 2f + 0.01f, 0.032f), 0.008f, null, 2);
        s.Box(Oak.Times(0.8f), V(HalfWide + wide * 0.4f, Low + 0.62f, Front - 0.001f), V(wide, 0.62f, 0.032f), 0.008f, Quaternion.Euler(0f, 0f, 0.4f), 2);
        s.Box(Oak.Times(1.5f), V(HalfWide + wide * 0.35f, High - 0.41f, Front - 0.003f), V(wide * 0.94f, 0.42f, 0.03f), 0.006f, Quaternion.Euler(0f, 0f, -0.8f), 2);
        s.Shade(frame, (p, n, c) => Real.Mix(c * (0.8f + 0.4f * Spots(p, 9f)), Grime, 0.65f * Real.Step(0.5f, 0.75f, Spots(p, 5f))));
        foreach (float x in Sides)
            foreach (float y in new[] { Low - 0.03f, High + 0.03f })
            {
                float inward = y < 1f ? 1f : -1f;
                s.Box(Iron, V(x * (HalfWide - 0.06f), y, Front - 0.04f), V(0.13f, 0.022f, 0.003f), 0.002f, null, 1);
                s.Box(Iron, V(x * (HalfWide + 0.022f), y + inward * 0.09f, Front - 0.0395f), V(0.022f, 0.11f, 0.003f), 0.002f, null, 1);
                foreach ((float dx, float dy) in new[] { (0.02f, 0f), (0.15f, 0f), (-0.022f, 0.15f) }) Lean.Head(s, Iron.Times(1.6f), V(x * (HalfWide - dx), y + inward * dy, Front - 0.043f), Vector3.back, 0.011f, 0.006f, 8);
            }
        // Four large nails through the frame into the planks.
        foreach (float x in new[] { -0.7f, 0.72f }) foreach (float y in new[] { Low - 0.03f, High + 0.035f }) Lean.Head(s, Iron, V(x, y, Front - 0.038f), Vector3.back, 0.017f, 0.009f, 9);
        // The ledge.
        int ledge = s.Count;
        s.Box(OakAcross.Times(0.9f), V(0f, Low - 0.085f, Front - 0.07f), V(HalfWide * 0.93f, 0.012f, 0.055f), 0.005f, null, 1);
        s.Box(OakAcross.Times(0.8f), V(0f, Low - 0.073f, Front - 0.122f), V(HalfWide * 0.93f, 0.021f, 0.007f), 0.004f, null, 1);
        s.Shade(ledge, (p, n, c) => Real.Mix(c, Dust, 0.7f * Mathf.Clamp01(n.y) * Spots(p, 12f)));
        return s;
    }

    // Chalk, a rag, old nails with what hung on them, and a string.
    static Sculpt OnIt()
    {
        var s = new Sculpt();
        const float shelf = Low - 0.073f;
        foreach ((float x, float turn, float length, Paint paint) in new[] { (-0.86f, 12f, 0.035f, Chalk), (-0.76f, -31f, 0.022f, Chalk), (-0.68f, 74f, 0.016f, Pink), (0.42f, -8f, 0.041f, Chalk) })
        {
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.right;
            Real.Turn(s, paint, V(x, shelf + 0.0085f, Front - 0.075f) - way * length, way, 14, new[] { P(0f, 0f), P(0.0062f, 0.0005f), P(0.0085f, 0.004f), P(0.0083f, length * 2f - 0.006f), P(0.005f, length * 2f), P(0f, length * 2f - 0.001f) }, 0.0012f, 0.01f);
        }
        // The rag hangs over the edge.
        int rag = s.Count;
        s.Sheet(Rag, (r, c) =>
        {
            float x = 0.8f + (c - 0.5f) * (0.24f - 0.05f * r), fold = 0.011f * Mathf.Sin(c * 17f + r * 2f) * (0.4f + r), t = r * 0.3f;
            Vector3 at = t < 0.1f ? V(x, shelf + 0.012f + 0.012f * Mathf.Sin(c * 9f) * (1f - r), Front - 0.035f - t) : V(x + 0.012f * r, shelf + 0.03f - (t - 0.1f) - 0.02f * Mathf.Sin(c * 5f), Front - 0.138f + fold);
            return (at, (t < 0.1f ? V(0f, 1f, -0.3f) : V(-Mathf.Cos(c * 17f + r * 2f) * 0.6f, 0f, -1f)).normalized);
        }, 18, 30);
        s.Shade(rag, (p, n, c) => Real.Mix(c, Dust, 0.6f * Real.Step(0.4f, 0.7f, Spots(p, 14f))) * (0.7f + 0.5f * Spots(p, 30f)));
        // Corners of notes that were torn off, still under their nails.
        foreach ((float x, float y, float turn, float size) in new[] { (-1.17f, 2.55f, 12f, 0.075f), (-0.98f, 2.44f, -20f, 0.05f), (1.12f, 2.52f, -9f, 0.09f), (0.9f, 2.6f, 24f, 0.04f), (-1.2f, 0.72f, 7f, 0.05f), (1.17f, 0.75f, -16f, 0.065f), (0f, 2.02f, 31f, 0.035f) })
        {
            int first = s.Count;
            Quaternion way = Quaternion.Euler(0f, 0f, turn);
            s.Sheet(Scrap.Times(R(0.7f, 1.2f)), (r, c) =>
            {
                float torn = 1f + 0.35f * Mathf.Sin(c * 19f + x * 40f) * r + 0.2f * Mathf.Sin(c * 43f) * r;
                Vector3 at = V((c - 0.5f) * size * 1.7f, -r * size * torn, -0.004f - 0.016f * r * r);
                return (V(x, y, Front) + way * at, way * V(0f, 0.3f * r, -1f).normalized);
            }, 7, 14);
            s.Shade(first, (p, n, c) => Real.Mix(c, Stain, 0.7f * Spots(p, 25f)));
            Nail(s, V(x, y - 0.012f, Front - 0.003f), R(-14f, 14f));
        }
        foreach ((float x, float y) in new[] { (-0.62f, 2.58f), (0.55f, 2.63f), (0.02f, 0.86f), (-0.06f, 1.62f), (0.61f, 0.79f) }) Nail(s, V(x, y, Front), R(-25f, 25f));
        // From nail to nail, slack.
        Lean.Cord(s, Twine, Real.Curve(20, V(0.55f, 2.63f, Front - 0.018f), V(0.72f, 2.585f, Front - 0.02f), V(0.9f, 2.585f, Front - 0.02f)), _ => 0.0022f, 5);
        Lean.Cord(s, Twine, Real.Curve(12, V(0.55f, 2.63f, Front - 0.018f), V(0.535f, 2.56f, Front - 0.012f), V(0.55f, 2.48f, Front - 0.01f)), t => 0.0022f * (1f - 0.5f * t), 5);
        // Somebody leaned on the frame with a wet hand.
        for (int i = 0; i < 4; i++) Lean.Stroke(s, Paint.Of("#2c0705", 0.5f), V(-HalfWide - 0.045f + i * 0.021f, 1.32f + 0.012f * (i % 3), Front - 0.0345f), V(-HalfWide - 0.05f + i * 0.023f, 1.17f - 0.04f * (i % 2), Front - 0.0345f), Vector3.back, 0.0065f);
        return s;
    }

    static void Nail(Sculpt s, Vector3 at, float lean)
    {
        Vector3 way = Quaternion.Euler(lean, lean * 0.7f, 0f) * Vector3.back;
        s.Lathe(Iron.Times(1.5f), at, way, 8, P(0.0026f, 0f), P(0.0026f, 0.013f), P(0.0085f, 0.0135f), P(0.0085f, 0.0155f), P(0.005f, 0.0172f), P(0f, 0.0176f));
    }

    // ---- A note, 1.1 by 0.74, its middle in the origin

    static GameObject NoteOf(int number)
    {
        Seed(980 + number);
        const float halfX = 0.545f, halfY = 0.365f;
        var s = new Sculpt();
        float own = number * 7.3f, lean = R(-1.1f, 1.1f);
        float Curl(float x, float y) => 0.03f * Mathf.Pow(Mathf.Clamp01((x * Mathf.Sign(number % 2 - 0.5f) / halfX - y / halfY - 1.45f) / 0.55f), 2f) + 0.0018f * Mathf.Sin(x * 11f + own) * Mathf.Sin(y * 9f + own);
        Vector3 At(float r, float c)
        {
            float x = (c * 2f - 1f) * halfX, y = (r * 2f - 1f) * halfY, edgeX = Mathf.Pow(Mathf.Abs(c * 2f - 1f), 12f), edgeY = Mathf.Pow(Mathf.Abs(r * 2f - 1f), 12f);
            // Torn, not cut.
            x += edgeX * 0.013f * (Mathf.Sin(y * 71f + own) + 0.6f * Mathf.Sin(y * 173f + own * 2f));
            y += edgeY * 0.011f * (Mathf.Sin(x * 64f + own) + 0.7f * Mathf.Sin(x * 151f + own));
            return V(x, y, -0.007f - Curl(x, y));
        }
        s.Sheet(Sheet.Times(0.94f + 0.05f * (number % 3)), (r, c) =>
        {
            Vector3 right = At(r, Mathf.Min(1f, c + 0.01f)) - At(r, Mathf.Max(0f, c - 0.01f)), up = At(Mathf.Min(1f, r + 0.01f), c) - At(Mathf.Max(0f, r - 0.01f), c);
            return (At(r, c), Vector3.Cross(up * 100f, right * 100f).normalized);
        }, 44, 66);
        s.Shade(0, (p, n, c) =>
        {
            float edge = Mathf.Max(Mathf.Abs(p.x) / halfX, Mathf.Abs(p.y) / halfY), ring = Mathf.Abs(P(p.x - 0.33f, p.y + 0.02f + 0.03f * (number % 3)).magnitude - 0.075f);
            float dark = 0.75f * Real.Step(0.86f, 1.02f, edge + 0.1f * Spots(p + V(own, 0f, 0f), 12f)) + 0.35f * Real.Step(0.55f, 0.8f, Spots(p + V(own, own, 0f), 5f)) + 0.3f * Real.Step(0.007f, 0.002f, ring);
            // Folded in four once.
            float fold = Real.Step(0.006f, 0f, Mathf.Min(Mathf.Abs(p.x + 0.01f), Mathf.Abs(p.y - 0.004f)));
            return Real.Mix(c, Stain, Mathf.Clamp01(dark)) * (1f - 0.16f * fold);
        });
        foreach (float side in Sides) Nail(s, V(side * (halfX - 0.05f), halfY - 0.03f, -0.006f), R(-18f, 18f));
        s.Move(0, Vector3.zero, Quaternion.Euler(0f, 0f, lean), 1f);
        var model = new Model($"{Note} {number}");
        model.Part("Paper", null, Vector3.zero, s);
        return model.Save();
    }
}
