using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Joinery;
using static Stonework;

// What the tasks of the chair room, the library and the bath house need. Origin on the floor, the front looks along +z.
public static class ChairLibraryBathModels
{
    public const string ShyChair = "Chore shy chair", JudgeChair = "Chore judge chair", JudgeTable = "Chore judge table", BookCase = "Chore return case", Book = "Chore book ", Rack = "Chore list rack", Line = "Chore line ", List = "Chore list", Drain = "Chore drain", Feet = "Chore wet feet", Pipe = "Chore pipe", Fire = "Chore boiler fire";
    public const float TableHigh = 0.78f, TableHalf = 1.12f, TableDeep = 0.44f, PageLean = 24f, CrackApart = 0.36f, PipeHigh = 1.12f, PipeOut = 0.24f;

    // The colours of the books, each with one band more than the last.
    static readonly (string cover, string dark)[] Colours = { ("#8a1f24", "#3a0a0d"), ("#1f6a48", "#0b2a1c"), ("#28509a", "#0e1f42"), ("#b0801f", "#4d3408") };

    static readonly Paint Oak = Paint.Of("#5a3d26", 0.12f).With(Pattern.Wood, "#2a1a0f", 1f), Broken = Paint.Of("#a08254", 0.06f).With(Pattern.Wood, "#6a5230", 1f), Dark = Paint.Of("#1d1411", 0.14f).With(Pattern.Wood, "#0b0706", 1f), Black = Paint.Of("#0a0807", 0.05f), Cushion = Paint.Of("#6a1418", 0.06f).With(Pattern.Cloth, "#380a0c", 1f), Cloth = Paint.Of("#3b0d10", 0.04f).With(Pattern.Cloth, "#1a0506", 1f);
    static readonly Paint Brass = Paint.Of("#a5813a", 0.4f, 0.6f), Iron = Paint.Of("#1c1e1d", 0.25f, 0.45f), Copper = Paint.Of("#6a4029", 0.25f, 0.45f).With(Pattern.Metal, "#2c5244", 1.3f), Pages = Paint.Of("#b9a982", 0.04f).With(Pattern.Paper, "#8d7c55", 1f), Ink = Paint.Of("#160d0a", 0.1f), Gold = Paint.Of("#d9b14f", 0.45f, 0.4f, 0.12f), Wax = Paint.Of("#a8987a", 0.35f), Flame = Paint.Of("#ff7a1c", 0.4f, 0f, 3f);
    static readonly Paint Hair = Paint.Of("#070606", 0.35f), Slime = Paint.Of("#0b0f0b", 0.8f), Wet = Paint.Of("#0d1210", 0.75f), Water = Paint.Of("#9fb4ac", 0.8f, 0f, 0.25f), Enamel = Paint.Of("#b9b49a", 0.4f);

    [MenuItem("Hotel/Night/Models for the tasks of chair room, library and bath house")]
    static void Again() => Debug.Log(All());

    public static string All()
    {
        Seed(41);
        GameObject[] made = new[] { Chair(), Judge(), Table(), Case(), Shelf(), Ledger(), Grate(), Prints(), Pipes(), Embers() }
            .Concat(Colours.Select((c, i) => Volume(i))).Concat(SearchChore.Says.Select((_, i) => Written(i))).ToArray();
        return string.Join("\n", made.Select(m => $"{m.name}: {m.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3)} triangles"));
    }

    static void Leg(Sculpt s, Paint paint, Vector3 foot, Vector3 top, float r)
    {
        float l = (top - foot).magnitude;
        s.Lathe(paint, foot, top - foot, 10, H(0f, 0f), H(r * 0.7f, 0f), H(r * 0.95f, l * 0.3f), H(r * 1.35f, l * 0.38f), H(r * 0.85f, l * 0.46f), H(r * 1.15f, l * 0.75f), H(r, l), H(0f, l));
    }

    static void Rod(Sculpt s, Paint paint, Vector3 from, Vector3 to, float r) => s.Lathe(paint, from, to - from, 8, H(0f, 0f), H(r * 0.75f, 0f), H(r, (to - from).magnitude / 2f), H(r * 0.75f, (to - from).magnitude), H(0f, (to - from).magnitude));

    static Transform Flames(Model model, string name, Transform parent, Vector3 at, float size = 1f)
    {
        var s = new Sculpt();
        s.Lathe(Flame, Vector3.zero, Vector3.up, 7, H(0f, 0.002f * size), H(0.0105f * size, 0.018f * size), H(0.0125f * size, 0.03f * size), H(0.008f * size, 0.058f * size), H(0f, 0.095f * size));
        return model.Part(name, parent, at, s);
    }

    static void Candle(Sculpt s, Vector3 foot, float high)
    {
        s.Lathe(Brass, foot, Vector3.up, 14, H(0f, 0f), H(0.045f, 0f), H(0.048f, 0.006f), H(0.02f, 0.012f), H(0.018f, 0.022f));
        s.Lathe(Wax, foot + Vector3.up * 0.012f, Vector3.up, 10, H(0.019f, 0f), H(0.016f, 0.02f), H(0.015f, high - 0.01f), H(0.009f, high), H(0f, high - 0.004f));
        s.Tube(Ink, 0.0018f, 4, foot + Vector3.up * (high + 0.005f), foot + Vector3.up * (high + 0.026f));
    }

    // ---- The chair room

    // Its front leg, on the right for whoever stands before it, has come off. Fresh wood where it broke.
    static GameObject Chair()
    {
        var model = new Model(ShyChair);
        Transform rocks = model.Joint("Rocks", null, Vector3.zero);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Tube(Oak, new[] { V(side * 0.18f, 0.012f, -0.21f), V(side * 0.18f, 0.46f, -0.19f), V(side * 0.177f, 0.8f, -0.22f), V(side * 0.17f, 1.12f, -0.28f) }, t => Mathf.Lerp(0.022f, 0.016f, t), 8);
            s.Lathe(Oak, V(side * 0.17f, 1.11f, -0.278f), Vector3.up, 8, H(0.016f, 0f), H(0.025f, 0.012f), H(0.021f, 0.035f), H(0f, 0.05f));
            Rod(s, Oak, V(side * 0.18f, 0.2f, -0.2f), V(side * 0.19f, 0.2f, 0.18f), 0.011f);
        }
        Leg(s, Oak, V(0.195f, 0f, 0.185f), V(0.19f, 0.44f, 0.18f), 0.021f);
        Rod(s, Oak, V(-0.18f, 0.24f, -0.2f), V(0.18f, 0.24f, -0.2f), 0.011f);
        for (int i = 0; i < 3; i++) Slat(s, Oak, 0.62f + 0.14f * i);
        s.Box(Oak, V(0f, 0.435f, 0f), V(0.215f, 0.018f, 0.208f), 0.012f);
        s.Box(Cushion, V(0f, 0.462f, 0f), V(0.195f, 0.02f, 0.188f), 0.02f);
        // Splinters around the hole.
        for (int i = 0; i < 7; i++)
        {
            float turn = i * 51f;
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 0.017f;
            s.Prism(Broken, V(-0.19f, 0.418f, 0.18f) + way, H(0.0035f, 0.0035f), V(-0.19f, R(0.375f, 0.4f), 0.18f) + way * 1.3f, H(0.0008f, 0.0008f));
        }
        model.Part("Body", rocks, Vector3.zero, s);

        var leg = new Sculpt();
        Leg(leg, Oak, V(0f, -0.42f, 0.005f), Vector3.zero, 0.021f);
        for (int i = 0; i < 5; i++) leg.Prism(Broken, Quaternion.Euler(0f, i * 72f, 0f) * V(0f, -0.006f, 0.012f), H(0.005f, 0.005f), Quaternion.Euler(0f, i * 72f, 0f) * V(0f, R(0.012f, 0.028f), 0.008f), H(0.001f, 0.001f));
        model.Part("Leg", rocks, V(-0.19f, 0.42f, 0.18f), leg);
        return model.Save();
    }

    static void Slat(Sculpt s, Paint paint, float high)
    {
        float back = -0.19f - 0.27f * Mathf.Pow(Mathf.Max(0f, high - 0.5f), 1.6f);
        for (int i = 0; i < 4; i++)
        {
            float a = i / 4f * 2f - 1f, b = (i + 1f) / 4f * 2f - 1f;
            Vector3 At(float x) => V(x * 0.172f, high + 0.014f * (1f - x * x), back - 0.028f * (1f - x * x));
            Vector3 from = At(a), to = At(b);
            s.Box(paint, (from + to) / 2f, V((to - from).magnitude / 2f + 0.002f, 0.034f, 0.0065f), 0.004f, Quaternion.LookRotation(Vector3.Cross(to - from, Vector3.up), Vector3.up), 1);
        }
    }

    // Taller than all others, black, with red velvet and a pair of scales in brass at the top.
    static GameObject Judge()
    {
        var model = new Model(JudgeChair);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Leg(s, Dark, V(side * 0.21f, 0f, 0.2f), V(side * 0.2f, 0.42f, 0.19f), 0.024f);
            s.Prism(Dark, V(side * 0.2f, 0f, -0.23f), H(0.02f, 0.022f), V(side * 0.19f, 0.46f, -0.2f), H(0.024f, 0.024f));
            s.Prism(Dark, V(side * 0.19f, 0.46f, -0.2f), H(0.024f, 0.024f), V(side * 0.178f, 1.26f, -0.27f), H(0.019f, 0.019f));
            s.Lathe(Brass, V(side * 0.178f, 1.255f, -0.27f), Vector3.up, 10, H(0.026f, 0f), H(0.026f, 0.014f), H(0.011f, 0.024f), H(0.024f, 0.05f), H(0.017f, 0.075f), H(0f, 0.1f));
            Rod(s, Dark, V(side * 0.2f, 0.17f, -0.21f), V(side * 0.205f, 0.17f, 0.19f), 0.012f);
        }
        Rod(s, Dark, V(-0.2f, 0.17f, 0f), V(0.2f, 0.17f, 0f), 0.012f);
        s.Box(Dark, V(0f, 0.41f, 0f), V(0.222f, 0.03f, 0.215f), 0.012f);
        s.Box(Cushion, V(0f, 0.448f, 0.006f), V(0.205f, 0.03f, 0.195f), 0.028f);
        Vector3 Back(float x, float y, float d) => V(x, y, -0.2f - 0.0875f * (y - 0.46f) + d);
        Quaternion lean = Quaternion.Euler(-5f, 0f, 0f);
        s.Box(Cushion, Back(0f, 0.83f, 0.004f), V(0.158f, 0.25f, 0.018f), 0.017f, lean);
        foreach (float y in new[] { 0.55f, 1.11f }) s.Box(Dark, Back(0f, y, 0f), V(0.19f, 0.03f, 0.016f), 0.008f, lean, 1);
        s.Tube(Dark, Ironwork.Curve(10, t => Back(Mathf.Lerp(-0.176f, 0.176f, t), 1.13f + 0.13f * Mathf.Sin(t * Mathf.PI), 0f)), _ => 0.018f, 7);
        for (int i = 0; i < 26; i++)
        {
            float t = i / 26f * 4f, u = t % 1f * 2f - 1f;
            Vector2 at = t < 1f ? H(u * 0.15f, -0.24f) : t < 2f ? H(0.15f, u * 0.24f) : t < 3f ? H(-u * 0.15f, 0.24f) : H(-0.15f, -u * 0.24f);
            s.Lathe(Brass, Back(at.x, 0.83f + at.y, 0.02f), Vector3.forward, 6, H(0.0075f, 0f), H(0.005f, 0.005f), H(0f, 0.006f));
        }
        // The scales.
        s.Tube(Brass, 0.005f, 6, Back(0f, 1.135f, 0.02f), Back(0f, 1.225f, 0.02f));
        s.Tube(Brass, 0.0045f, 6, Back(-0.07f, 1.205f, 0.02f), Back(0f, 1.215f, 0.02f), Back(0.07f, 1.195f, 0.02f));
        foreach (float side in Sides)
        {
            Vector3 hook = Back(side * 0.07f, 1.2f - side * 0.005f, 0.02f), pan = hook + Vector3.down * 0.045f;
            foreach (float edge in Sides) s.Tube(Brass, 0.0018f, 4, hook, pan + Vector3.right * edge * 0.022f);
            s.Lathe(Brass, pan, Vector3.up, 10, H(0f, -0.008f), H(0.018f, -0.005f), H(0.025f, 0.002f));
        }
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    // Under a red cloth to the floor, with a candle before every place, his papers and the gavel.
    static GameObject Table()
    {
        var model = new Model(JudgeTable);
        var s = new Sculpt();
        const float high = TableHigh, x = TableHalf, z = TableDeep, round = 0.12f;
        s.Box(Dark, V(0f, high - 0.02f, 0f), V(x - 0.02f, 0.016f, z - 0.02f), 0.01f);
        s.Box(Cloth, V(0f, high - 0.004f, 0f), V(x, 0.005f, z), 0.004f);
        float around = 4f * (x + z);
        Vector3 Edge(float c, float outward)
        {
            float way = Mathf.Repeat(c, 1f) * around;
            Vector3 p = way < 2f * x ? V(way - x, 0f, -z) : way < 2f * x + 2f * z ? V(x, 0f, way - 2f * x - z) : way < 4f * x + 2f * z ? V(3f * x + 2f * z - way, 0f, z) : V(-x, 0f, 4f * x + 3f * z - way);
            Vector3 heart = V(Mathf.Clamp(p.x, -x + round, x - round), 0f, Mathf.Clamp(p.z, -z + round, z - round)), off = p - heart;
            return heart + off.normalized * (Mathf.Min(off.magnitude, round) + outward);
        }
        HallFurniture.Soft(s, Cloth, 9, 132, (r, c) =>
        {
            float fold = 0.022f * Mathf.Sin(c * 88f * Mathf.PI) + 0.012f * Mathf.Sin(c * 34f * Mathf.PI + 1f);
            return Edge(1f - c, r * r * 0.05f + fold * Mathf.Sqrt(r) + 0.004f) + Vector3.up * Mathf.Lerp(high, 0.035f + 0.02f * Mathf.Sin(c * 34f * Mathf.PI), r);
        }, (r, c) => (0.8f + 0.28f * Mathf.Sin(c * 88f * Mathf.PI)) * Mathf.Lerp(1.05f, 0.6f, r));
        // Old wax and old blood on it.
        var top = new WallFace(V(0f, high + 0.0015f, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Filth.Hand(s, top, -0.2f, -0.12f, 0f, 160f, 0.3f, true);
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = V(R(-0.35f, 0.1f), high + 0.002f + i * 0.0014f, R(-0.05f, 0.14f));
            s.Box(Pages.Times(R(0.8f, 1.05f)), at, V(0.105f, 0.0006f, 0.148f), 0.0005f, Quaternion.Euler(0f, R(-28f, 28f), 0f), 1);
        }
        for (int i = 0; i < 8; i++) s.Box(Ink, V(-0.14f + R(-0.01f, 0.01f), high + 0.0098f, 0.12f - i * 0.018f), V(R(0.05f, 0.08f), 0.0003f, 0.0016f), 0.0002f, Quaternion.Euler(0f, 6f, 0f), 1);
        s.Lathe(Dark, V(0.42f, high, 0.02f), Vector3.up, 20, H(0f, 0f), H(0.07f, 0f), H(0.072f, 0.02f), H(0.062f, 0.03f), H(0f, 0.031f));
        Vector3 head = V(0.42f, high + 0.063f, 0.02f);
        s.Lathe(Dark, head - Vector3.forward * 0.055f, Vector3.forward, 14, H(0f, 0f), H(0.03f, 0f), H(0.034f, 0.012f), H(0.027f, 0.022f), H(0.027f, 0.088f), H(0.034f, 0.098f), H(0.03f, 0.11f), H(0f, 0.11f));
        foreach (float d in Sides) s.Lathe(Brass, head + Vector3.forward * (d * 0.018f - 0.003f), Vector3.forward, 14, H(0.027f, 0f), H(0.029f, 0.003f), H(0.027f, 0.006f));
        s.Lathe(Dark, head, V(1f, -0.13f, 0.25f), 8, H(0.009f, 0f), H(0.008f, 0.1f), H(0.012f, 0.2f), H(0f, 0.22f));
        // The bell for silence.
        s.Lathe(Brass, V(-0.62f, high, -0.03f), Vector3.up, 16, H(0f, 0f), H(0.045f, 0f), H(0.045f, 0.008f), H(0.012f, 0.012f), H(0.012f, 0.03f), H(0.05f, 0.032f), H(0.042f, 0.06f), H(0.02f, 0.08f), H(0.006f, 0.085f), H(0.008f, 0.1f), H(0f, 0.105f));
        model.Part("Table", null, Vector3.zero, s);
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = CandleAt(i);
            var candle = new Sculpt();
            Candle(candle, at, 0.09f + 0.05f * Own(at, 3));
            candle.Box(Brass, V(at.x, high + 0.004f, at.z) + V(0.09f, 0f, 0f), V(0.036f, 0.004f, 0.012f), 0.002f, null, 1);
            Transform stick = model.Part($"Candle {i}", null, Vector3.zero, candle);
            Flames(model, $"Flame {i}", stick, at + Vector3.up * (0.09f + 0.05f * Own(at, 3) + 0.018f));
        }
        return model.Save();
    }

    static Vector3 CandleAt(int place) => V(place % 2 == 0 ? -0.56f : 0.56f, TableHigh, place < 2 ? -0.3f : 0.3f);

    // Where the chairs of the judge belong, seen from the table: two on each side.
    public static (Vector3 at, float turn) PlaceAt(int place) => (V(place % 2 == 0 ? -0.56f : 0.56f, 0f, (place < 2 ? -1f : 1f) * (TableDeep + 0.26f)), place < 2 ? 0f : 180f);

    // ---- The library

    const float CaseHalf = 0.56f, CaseDeep = 0.17f, CaseHigh = 1.52f;

    public static Vector3 HoleAt(int colour) => CompartmentAt(colour) + V(0f, -0.192f, 0.11f);
    public static Vector3 CompartmentAt(int colour) => V(colour % 2 == 0 ? 0.28f : -0.28f, colour / 2 == 0 ? 1.21f : 0.75f, 0.02f);

    // Each of its four compartments is lined with the colour of its books, and has as many bands on its edge.
    static GameObject Case()
    {
        var model = new Model(BookCase);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Dark, side * CaseHalf - 0.022f, side * CaseHalf + 0.022f, 0.34f, CaseHigh, -CaseDeep, CaseDeep);
            foreach (float end in Sides) Leg(s, Dark, V(side * (CaseHalf - 0.02f), 0f, end * 0.13f), V(side * (CaseHalf - 0.02f), 0.36f, end * 0.13f), 0.028f);
        }
        Board(s, Dark, -0.018f, 0.018f, 0.52f, CaseHigh - 0.04f, -CaseDeep + 0.01f, CaseDeep - 0.006f);
        foreach (float y in new[] { 0.52f, 0.98f }) Board(s, Dark, -CaseHalf, CaseHalf, y, y + 0.034f, -CaseDeep + 0.01f, CaseDeep);
        Board(s, Dark, -CaseHalf - 0.05f, CaseHalf + 0.05f, CaseHigh - 0.05f, CaseHigh, -CaseDeep - 0.02f, CaseDeep + 0.04f);
        Board(s, Dark, -CaseHalf - 0.03f, CaseHalf + 0.03f, CaseHigh - 0.075f, CaseHigh - 0.05f, -CaseDeep, CaseDeep + 0.02f);
        Board(s, Dark, -CaseHalf, CaseHalf, 0.36f, 0.52f, -CaseDeep, CaseDeep - 0.02f);
        Pull(s, Brass, V(0f, 0.46f, CaseDeep - 0.02f), 0.026f);
        for (int c = 0; c < 4; c++)
        {
            Vector3 at = CompartmentAt(c);
            Paint lining = Paint.Of(Colours[c].cover, 0.06f).With(Pattern.Cloth, Colours[c].dark, 1f);
            float low = c / 2 == 0 ? 1.014f : 0.554f, high = low + 0.42f, x0 = at.x - 0.262f, x1 = at.x + 0.262f;
            Board(s, lining, x0, x1, low, high, -CaseDeep + 0.01f, -CaseDeep + 0.022f);
            Board(s, lining.Times(0.7f), x0, x0 + 0.004f, low, high, -CaseDeep + 0.022f, CaseDeep - 0.01f);
            Board(s, lining.Times(0.7f), x1 - 0.004f, x1, low, high, -CaseDeep + 0.022f, CaseDeep - 0.01f);
            Board(s, lining, at.x - 0.13f, at.x + 0.13f, low - 0.031f, low - 0.003f, CaseDeep, CaseDeep + 0.006f);
            for (int b = 0; b <= c; b++) Board(s, Gold, at.x + (b - c / 2f) * 0.032f - 0.008f, at.x + (b - c / 2f) * 0.032f + 0.008f, low - 0.03f, low - 0.004f, CaseDeep + 0.006f, CaseDeep + 0.011f);
        }
        // Fingers went along its side, to the floor.
        Filth.Nails(s, new WallFace(V(CaseHalf + 0.0222f, 0f, 0f), Vector3.back, Vector3.right), 0f, 1.15f, 0f, 0.4f, 0.1f);
        model.Part("Case", null, Vector3.zero, s);
        var light = new Sculpt();
        Candle(light, V(0.3f, CaseHigh, 0f), 0.16f);
        Transform candle = model.Part("Candle", null, Vector3.zero, light);
        Flames(model, "Flame", candle, V(0.3f, CaseHigh + 0.18f, 0f), 1.2f);
        return model.Save();
    }

    // Its back looks along +z, and it stands on the shelf.
    static GameObject Volume(int colour)
    {
        var model = new Model(Book + colour);
        var s = new Sculpt();
        const float wide = 0.085f, high = 0.34f, deep = 0.23f;
        Paint cover = Paint.Of(Colours[colour].cover, 0.35f).With(Pattern.Leather, Colours[colour].dark, 1f);
        s.Box(cover, V(0f, high / 2f, -0.012f), V(wide / 2f, high / 2f, 0.014f), 0.013f);
        foreach (float side in Sides) s.Box(cover, V(side * (wide / 2f - 0.004f), high / 2f, -deep / 2f - 0.004f), V(0.004f, high / 2f, deep / 2f), 0.0025f, null, 1);
        s.Box(Pages, V(0f, high / 2f, -deep / 2f - 0.004f), V(wide / 2f - 0.007f, high / 2f - 0.008f, deep / 2f - 0.007f), 0.002f, null, 1);
        // The bands go around, so that they are also seen when it lies flat.
        for (int b = 0; b <= colour; b++)
        {
            float y = high / 2f + (b - colour / 2f) * 0.055f;
            s.Box(Gold, V(0f, y, -0.01f), V(wide / 2f + 0.0015f, 0.009f, 0.0145f), 0.002f, null, 1);
            foreach (float side in Sides) s.Box(Gold, V(side * (wide / 2f + 0.0004f), y, -0.12f), V(0.0012f, 0.009f, 0.1f), 0.0005f, null, 1);
        }
        model.Part("Book", null, Vector3.zero, s);
        return model.Save();
    }

    // Three above three, their backs to whoever stands before it, and on top the ones that were found.
    public static Vector3 SlotAt(int slot) => V((slot % 3 - 1) * -0.36f, slot < 3 ? 1.324f : 0.904f, 0.12f);
    public static Vector3 LedgeAt(int found) => V((found - 1f) * -0.36f, 1.754f, 0.1f);

    static GameObject Shelf()
    {
        var model = new Model(Rack);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Dark, side * 0.57f - 0.02f, side * 0.57f + 0.02f, 0f, 1.75f, -0.16f, 0.16f);
            s.Box(Dark, V(side * 0.57f, 0.03f, 0f), V(0.04f, 0.03f, 0.2f), 0.014f, null, 1);
        }
        foreach (float y in new[] { 0.87f, 1.29f, 1.72f }) Board(s, Dark, -0.57f, 0.57f, y, y + 0.034f, -0.15f, 0.15f);
        Board(s, Oak, -0.55f, 0.55f, 0.75f, 1.74f, -0.155f, -0.145f);
        Board(s, Dark, -0.55f, 0.55f, 0.3f, 0.36f, -0.02f, 0.02f);
        model.Part("Rack", null, Vector3.zero, s);
        for (int i = 0; i < SearchChore.Listed; i++)
        {
            Vector3 at = LedgeAt(i) + V(0.16f, 0f, -0.02f);
            var light = new Sculpt();
            Candle(light, at, 0.1f + 0.02f * i);
            Transform candle = model.Part($"Candle {i}", null, Vector3.zero, light);
            Flames(model, $"Flame {i}", candle, at + Vector3.up * (0.118f + 0.02f * i));
        }
        return model.Save();
    }

    // Written on a page that lies: seen from above, by whoever stands towards +z.
    static GameObject Written(int sound)
    {
        var model = new Model(Line + sound);
        var s = new Sculpt();
        Ironwork.Write(s, Ink, "THE BOOK THAT", V(0f, 0.0015f, -0.026f), Vector3.up, Vector3.back, 0.02f, 0.0016f);
        Ironwork.Write(s, Ink, SearchChore.Says[sound].ToUpperInvariant(), V(0f, 0.0015f, 0.016f), Vector3.up, Vector3.back, 0.036f, 0.0028f, 0.1f);
        model.Part("Line", null, Vector3.zero, s);
        return model.Save();
    }

    // A high desk with a large book. Whoever reads stands towards +z. Its cover falls shut by itself.
    static GameObject Ledger()
    {
        var model = new Model(List);
        var s = new Sculpt();
        s.Prism(Dark, V(0f, 0.05f, 0f), H(0.1f, 0.1f), V(0f, 0.98f, 0f), H(0.06f, 0.06f));
        s.Box(Dark, V(0f, 0.03f, 0f), V(0.24f, 0.03f, 0.2f), 0.015f);
        s.Box(Dark, V(0f, 0.09f, 0f), V(0.15f, 0.03f, 0.14f), 0.015f);
        model.Part("Foot", null, Vector3.zero, s);
        Transform slope = model.Joint("Slope", null, V(0f, 1.02f, 0f), Quaternion.Euler(PageLean, 0f, 0f));
        var desk = new Sculpt();
        desk.Box(Dark, V(0f, -0.02f, 0f), V(0.4f, 0.016f, 0.26f), 0.01f);
        desk.Box(Dark, V(0f, 0.01f, 0.25f), V(0.4f, 0.022f, 0.012f), 0.006f);
        // The left cover, the pages and the back; its pages are bound along z.
        Paint leather = Paint.Of("#2f1614", 0.25f).With(Pattern.Leather, "#120706", 1f);
        desk.Box(leather, V(-0.155f, 0.002f, 0f), V(0.155f, 0.005f, 0.21f), 0.004f, null, 1);
        desk.Box(leather, V(0f, 0.02f, 0f), V(0.012f, 0.022f, 0.21f), 0.011f, null, 1);
        for (int i = 0; i < 4; i++) desk.Box(Pages.Times(0.82f + 0.06f * i), V(-0.15f + 0.001f * i, 0.011f + 0.007f * i, 0f), V(0.145f, 0.0034f, 0.2f), 0.002f, Quaternion.Euler(0f, 0.6f * (i % 2), 0f), 1);
        // Chained, like the best ones.
        for (int i = 0; i < 9; i++) desk.Box(Iron, V(0.37f, -0.02f - 0.024f * i, -0.2f), V(i % 2 == 0 ? 0.008f : 0.002f, 0.015f, i % 2 == 0 ? 0.002f : 0.008f), 0.0015f, null, 1);
        model.Part("Book", slope, Vector3.zero, desk);
        var cover = new Sculpt();
        cover.Box(leather, V(-0.155f, 0.006f, 0f), V(0.157f, 0.005f, 0.212f), 0.004f, null, 1);
        // Inside of it a page, which is seen when it lies open.
        cover.Box(Pages.Times(0.95f), V(-0.15f, -0.001f, 0f), V(0.143f, 0.002f, 0.2f), 0.001f, null, 1);
        foreach (float a in Sides) foreach (float b in Sides) cover.Box(Brass, V(-0.155f + a * 0.135f, 0.0115f, b * 0.19f), V(0.02f, 0.0012f, 0.02f), 0.001f, null, 1);
        cover.Lathe(Brass, V(-0.155f, 0.011f, 0f), Vector3.up, 16, H(0.045f, 0f), H(0.042f, 0.004f), H(0.03f, 0.003f), H(0.026f, 0.006f), H(0f, 0.007f));
        model.Part("Cover", slope, V(0f, 0.037f, 0f), cover);
        model.Joint("Page", slope, V(-0.15f, 0.0365f, 0.03f));
        var light = new Sculpt();
        Candle(light, V(-0.35f, -0.004f, -0.2f), 0.13f);
        Transform candle = model.Part("Candle", slope, Vector3.zero, light);
        Flames(model, "Flame", candle, V(-0.35f, 0.142f, -0.2f));
        return model.Save();
    }

    // ---- The bath house

    // The iron of the drain, the black water that stands on it, and the hair that lies beside it when it is out.
    static GameObject Grate()
    {
        var model = new Model(Drain);
        var s = new Sculpt();
        s.Lathe(Black, V(0f, 0.004f, 0f), Vector3.up, 24, H(0.15f, 0f), H(0f, 0f));
        s.Lathe(Iron, Vector3.zero, Vector3.up, 28, H(0.18f, 0f), H(0.175f, 0.014f), H(0.15f, 0.016f), H(0.145f, 0.004f));
        for (int i = 0; i < 7; i++)
        {
            float x = (i - 3f) * 0.043f, half = Mathf.Sqrt(0.147f * 0.147f - x * x);
            // Two of them are bent apart by what wanted out.
            if (i == 3) continue;
            float bend = i == 2 ? -0.012f : i == 4 ? 0.012f : 0f;
            s.Tube(Iron, 0.0065f, 6, V(x, 0.011f, -half), V(x + bend, 0.013f + Mathf.Abs(bend) * 1.5f, 0f), V(x, 0.011f, half));
        }
        model.Part("Grate", null, Vector3.zero, s);
        var puddle = new Sculpt();
        const int around = 40;
        Vector3 Rim(int i, float part)
        {
            float a = i * 2f * Mathf.PI / around, r = 0.72f * part * (1f + 0.13f * Mathf.Sin(a * 3f + 1f) + 0.07f * Mathf.Sin(a * 5f + 2f));
            return V(Mathf.Cos(a) * r, part < 1f ? 0.02f : 0.002f, Mathf.Sin(a) * r);
        }
        for (int i = 0; i < around; i++)
        {
            Flat(puddle, Slime, Vector3.up, Rim(i, 0f), Rim(i, 0.95f), Rim(i + 1, 0.95f));
            Flat(puddle, Slime.Times(1.3f), Vector3.up, Rim(i, 0.95f), Rim(i, 1f), Rim(i + 1, 1f), Rim(i + 1, 0.95f));
        }
        // Scum that shows how it turns.
        for (int i = 0; i < 16; i++)
        {
            float turn = i * 0.9f, r = 0.16f + 0.028f * i;
            puddle.Tube(Paint.Of("#3a3f2e", 0.3f), Ironwork.Curve(6, t => V(Mathf.Cos(turn + t * 0.8f) * (r + 0.04f * t), 0.0205f, Mathf.Sin(turn + t * 0.8f) * (r + 0.04f * t))), t => 0.001f + 0.005f * Mathf.Sin(t * Mathf.PI), 4);
        }
        model.Part("Puddle", null, Vector3.zero, puddle);
        var heap = new Sculpt();
        for (int i = 0; i < 46; i++)
        {
            float a = i * 2.4f, wide = 0.05f + 0.15f * Own(V(i, 0f, 0f), 11), high = 0.03f + 0.1f * Own(V(i, 1f, 0f), 12) * (1f - wide * 3.5f), shift = R(0f, 6f);
            heap.Tube(Hair.Times(0.7f + 0.9f * Own(V(i, 2f, 0f), 13)), Ironwork.Curve(11, t =>
            {
                float turn = a + t * R(3.4f, 3.5f) + 0.4f * Mathf.Sin(t * 5f + shift), far = wide * (0.6f + 0.6f * t);
                return V(Mathf.Cos(turn) * far, 0.012f + high * Mathf.Sin(t * Mathf.PI) + 0.006f * Mathf.Sin(t * 9f + shift), Mathf.Sin(turn) * far);
            }), t => 0.0075f * Mathf.Sin(Mathf.Lerp(0.15f, 0.95f, t) * Mathf.PI) + 0.0015f, 4);
        }
        // Something came along.
        heap.Lathe(Enamel, V(0.05f, 0.1f, 0.03f), V(0.6f, 0.5f, 0.3f), 8, H(0f, 0f), H(0.006f, 0.002f), H(0.0075f, 0.01f), H(0.004f, 0.016f), H(0.003f, 0.024f), H(0f, 0.027f));
        model.Part("Heap", null, V(0.5f, 0f, 0.12f), heap);
        return model.Save();
    }

    // The two feet of somebody who just stepped out of the water.
    static GameObject Prints()
    {
        var model = new Model(Feet);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Vector3 at = V(side * 0.09f, 0f, side * 0.06f);
            void Blot(float x, float z, float wide, float deep)
            {
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 2f * Mathf.PI / 14f, b = (i + 1) * 2f * Mathf.PI / 14f;
                    Vector3 middle = at + V(x * side, 0.001f, z);
                    Flat(s, Wet, Vector3.up, middle, middle + V(Mathf.Cos(b) * wide, 0f, Mathf.Sin(b) * deep), middle + V(Mathf.Cos(a) * wide, 0f, Mathf.Sin(a) * deep));
                }
            }
            Blot(0f, -0.09f, 0.032f, 0.036f);
            Blot(0.012f, -0.02f, 0.02f, 0.055f);
            Blot(0f, 0.055f, 0.044f, 0.036f);
            for (int toe = 0; toe < 5; toe++) Blot(-0.034f + 0.018f * toe, 0.108f - 0.0055f * toe * toe * 0.7f, 0.011f - 0.001f * toe, 0.014f - 0.0015f * toe);
        }
        model.Part("Feet", null, Vector3.zero, s);
        return model.Save();
    }

    // On the wall, which is behind it: up out of the floor, along the wall and down again, with a dial. The middle has burst in three places.
    static GameObject Pipes()
    {
        var model = new Model(Pipe);
        const float half = 0.62f, y = PipeHigh, z = PipeOut, r = 0.062f;
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Tube(Copper, Ironwork.Curve(12, t => t < 0.6f ? V(side * half, Mathf.Lerp(0f, y - 0.14f, t / 0.6f), z) : V(side * (half - 0.14f * (1f - Mathf.Cos((t - 0.6f) / 0.4f * Mathf.PI / 2f))), y - 0.14f + 0.14f * Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI / 2f), z)), _ => r, 16);
            s.Lathe(Brass, V(side * half, 0f, z), Vector3.up, 20, H(0.12f, 0f), H(0.12f, 0.025f), H(0.085f, 0.04f), H(0.08f, 0.09f));
            s.Lathe(Brass, V(side * half, 0.62f, z), Vector3.up, 20, H(r, 0f), H(0.085f, 0.008f), H(0.085f, 0.04f), H(r, 0.048f));
            s.Box(Iron, V(side * half, 0.5f, z / 2f), V(0.02f, 0.02f, z / 2f), 0.006f, null, 1);
        }
        model.Part("Stands", null, Vector3.zero, s);
        var pipe = new Sculpt();
        pipe.Lathe(Copper, V(-half + 0.13f, 0f, 0f), Vector3.right, 18, H(r, 0f), H(r, 2f * half - 0.26f));
        foreach (float side in Sides) pipe.Lathe(Brass, V(side * (half - 0.15f) - 0.025f, 0f, 0f), Vector3.right, 18, H(r, 0f), H(0.088f, 0.006f), H(0.088f, 0.044f), H(r, 0.05f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = V((1 - i) * CrackApart * 0.82f, 0.012f, r);
            // Torn open: dark inside, with the lips bent out.
            pipe.Box(Black, at + V(0f, 0f, -0.003f), V(0.044f, 0.009f, 0.004f), 0.003f, Quaternion.Euler(0f, 0f, 12f - 14f * i), 1);
            for (int k = 0; k < 8; k++)
            {
                float u = (k % 4 - 1.5f) * 0.022f, up = k < 4 ? 1f : -1f;
                Quaternion turn = Quaternion.Euler(0f, 0f, 12f - 14f * i);
                pipe.Prism(Copper.Times(1.5f), at + turn * V(u, up * 0.012f, -0.002f), H(0.009f, 0.004f), at + turn * V(u * 1.2f, up * R(0.02f, 0.03f), R(0.012f, 0.022f)), H(0.002f, 0.001f), turn);
            }
            Filth.Drips(pipe, new WallFace(V(0f, 0f, r + 0.001f), Vector3.right, Vector3.forward), at.x - 0.04f, at.x + 0.04f, -0.02f, -0.01f, 0.05f, 3);
        }
        // An old bandage that did not help.
        pipe.Lathe(Paint.Of("#5a5344", 0.05f).With(Pattern.Cloth, "#2c281f", 1f), V(0.045f, 0f, 0f), Vector3.right, 16, H(r, 0f), H(r + 0.012f, 0.006f), H(r + 0.009f, 0.03f), H(r + 0.014f, 0.045f), H(r + 0.008f, 0.07f), H(r, 0.075f));
        Transform joint = model.Part("Pipe", null, V(0f, y, z), pipe);
        for (int i = 0; i < 3; i++) model.Joint($"Crack {i}", joint, V((1 - i) * CrackApart * 0.82f, 0.012f, r + 0.004f));

        // The dial on its neck, with a red end.
        var dial = new Sculpt();
        dial.Tube(Brass, 0.018f, 10, V(0f, y + r - 0.01f, z), V(0f, y + 0.2f, z));
        Vector3 face = V(0f, y + 0.36f, z);
        dial.Lathe(Brass, face - Vector3.forward * 0.03f, Vector3.forward, 32, H(0f, 0f), H(0.15f, 0f), H(0.165f, 0.02f), H(0.165f, 0.06f), H(0.15f, 0.068f), H(0.145f, 0.05f));
        dial.Lathe(Enamel, face, Vector3.forward, 32, H(0.147f, 0.018f), H(0f, 0.019f));
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.Lerp(-120f, 120f, i / 12f) * Mathf.Deg2Rad;
            Vector3 way = V(-Mathf.Sin(a), Mathf.Cos(a), 0f);
            Paint zone = Paint.Of(i < 5 ? "#2f7a3a" : i < 9 ? "#c08a1c" : "#c01a16", 0.3f, 0f, i < 9 ? 0.15f : 0.7f);
            dial.Tube(zone, i % 3 == 0 ? 0.007f : 0.005f, 5, face + way * (i % 3 == 0 ? 0.095f : 0.108f) + Vector3.forward * 0.021f, face + way * 0.134f + Vector3.forward * 0.021f);
        }
        model.Part("Dial", null, Vector3.zero, dial);
        var needle = new Sculpt();
        needle.Prism(Paint.Of("#a01010", 0.4f, 0f, 0.4f), V(0f, -0.035f, 0f), H(0.008f, 0.002f), V(0f, 0.12f, 0f), H(0.0018f, 0.0015f));
        needle.Lathe(Brass, V(0f, 0f, -0.002f), Vector3.forward, 14, H(0.017f, 0f), H(0.013f, 0.008f), H(0f, 0.01f));
        model.Part("Needle", null, face + Vector3.forward * 0.029f, needle);

        // Water that shoots along +z and falls, 0.9 m far.
        var spray = new Sculpt();
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.4f, wide = 0.16f * Mathf.Sqrt(i / 26f), far = R(0.55f, 0.95f), from = R(0f, 0.3f), to = from + R(0.25f, 0.6f);
            spray.Tube(Water, Ironwork.Curve(4, t => { float k = Mathf.Min(1f, Mathf.Lerp(from, to, t)); return V(Mathf.Cos(a) * wide * k, Mathf.Sin(a) * wide * k - 0.12f * k * k, far * k); }), t => 0.0005f + 0.0032f * Mathf.Sin(t * Mathf.PI), 3);
        }
        model.Part("Spray", null, V(0f, y, z + r), spray).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var pool = new Sculpt();
        Puddle(pool, Slime.Times(1.3f), V(0f, 0.004f, 0f), 0.85f, 0.75f);
        model.Part("Puddle", null, V(0f, 0f, 0.95f), pool);
        return model.Save();
    }

    // What the boiler shows through its door when it has its pressure again.
    static GameObject Embers()
    {
        var model = new Model(Fire);
        var s = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            float x = (i - 4f) * 0.045f, high = 0.13f + 0.1f * Own(V(i, 0f, 0f), 5) - 0.02f * Mathf.Abs(i - 4);
            s.Tube(Paint.Of(i % 2 == 0 ? "#ff6a14" : "#ffa52c", 0.3f, 0f, 3f), new[] { V(x, 0f, 0f), V(x + R(-0.02f, 0.02f), high * 0.45f, 0.012f), V(x + R(-0.02f, 0.02f), high, 0.004f) }, t => Mathf.Lerp(0.017f, 0.001f, t * t), 6);
        }
        model.Part("Fire", null, Vector3.zero, s).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return model.Save();
    }
}
