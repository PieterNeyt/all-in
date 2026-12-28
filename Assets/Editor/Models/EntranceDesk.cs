using System.Linq;
using UnityEngine;
using static Stonework;

// The reception of the castle in its entrance corridor: a counter with one name in its book, pigeonholes without keys, and a line of guests of whom only the shoes still wait.
public static class EntranceDesk
{
    public const string Desk = "Entrance reception", Holes = "Entrance pigeonholes", Queue = "Entrance queue";
    const float Half = 0.85f, Deep = 0.24f, High = 1.06f;

    static readonly Paint Wood = Paint.Of("#4a2c1a", 0.35f).With(Pattern.Wood, "#201009", 1f), Dark = Paint.Of("#2a1810", 0.3f).With(Pattern.Wood, "#120906", 1f), Black = Paint.Of("#0b0908", 0.05f), Brass = Paint.Of("#8a6a34", 0.6f, 0.75f).With(Pattern.Metal, "#3f2d12", 2f), Page = Paint.Of("#a3967a", 0.05f).With(Pattern.Paper, "#6e6148", 1f), Old = Paint.Of("#5a4c36", 0.02f), Ink = Paint.Of("#15110f", 0.1f), Fresh = Paint.Of("#3a0a0a", 0.6f),
        Red = Paint.Of("#5a161c", 0.25f).With(Pattern.Leather, "#2a080b", 1f), Hide = Paint.Of("#2b1c14", 0.4f).With(Pattern.Leather, "#110a07", 1f), Tan = Paint.Of("#5b3b22", 0.35f).With(Pattern.Leather, "#2c1a0e", 1f), Grey = Paint.Of("#3b3833", 0.25f).With(Pattern.Leather, "#1b1917", 1f), Wine = Paint.Of("#4d1a22", 0.4f).With(Pattern.Leather, "#230a0e", 1f), Tapestry = Paint.Of("#4a4a34", 0.05f).With(Pattern.Flowers, "#6a2a22", 1.6f), Skin = Paint.Of("#7d7462", 0.2f).With(Pattern.Skin, "#4a4438", 1f), Wax = Paint.Of("#b9a982", 0.4f), Flame = Paint.Of("#ffb050", 0f, 0f, 6f);

    public static GameObject[] All() => new[] { DeskModel(), HolesModel(), QueueModel() };

    public static RoomPlan.Piece[] Pieces(float wall) => new[]
    {
        DrugParts.Piece(Desk, V(-0.98f, 0f, 0f), 90f, new[] { DrugParts.Solid("Reception", -Half, Half, 0f, High, -Deep, Deep) }),
        DrugParts.Piece(Holes, V(-wall, 0f, 0f), 90f, new[] { DrugParts.Solid("Pigeonholes", -0.95f, 0.95f, 1.24f, 2.95f, 0f, 0.2f) }),
        DrugParts.Piece(Queue, Vector3.zero, 0f, new[] { DrugParts.Solid("Suitcase", -1.1f, -0.86f, 0f, 0.44f, 1.83f, 2.45f), DrugParts.Solid("Carpet bag", -1.12f, -0.82f, 0f, 0.36f, 2.72f, 3.2f) }),
    };

    // ---- The counter. Origin on the floor in the middle; guests stand at +z.

    static GameObject DeskModel()
    {
        Seed(1121);
        var model = new Model(Desk);
        var s = new Sculpt();
        Joinery.Board(s, Dark, -Half + 0.03f, Half - 0.03f, 0f, 0.1f, -Deep + 0.05f, Deep - 0.02f);
        Joinery.Board(s, Wood, -Half + 0.04f, Half - 0.04f, 0.1f, High - 0.06f, 0.1f, Deep - 0.05f);
        foreach (float side in Sides)
        {
            Joinery.Board(s, Wood, side * (Half - 0.06f) - 0.02f, side * (Half - 0.06f) + 0.02f, 0.1f, High - 0.06f, -Deep + 0.04f, 0.1f);
            s.Lathe(Wood, V(side * (Half - 0.07f), 0.1f, Deep - 0.055f), Vector3.up, 18, H(0.05f, 0f), H(0.056f, 0.03f), H(0.036f, 0.06f), H(0.042f, 0.12f), H(0.05f, 0.4f), H(0.036f, 0.68f), H(0.054f, 0.74f), H(0.05f, 0.8f));
            for (int i = 0; i < 9; i++) s.Tube(Brass.Times(0.7f), 0.0035f, 4, Enumerable.Range(0, 9).Select(k => k / 8f).Select(t => V(side * (Half - 0.07f), 0.23f + 0.5f * t, Deep - 0.055f) + Quaternion.Euler(0f, i * 40f + 150f * t, 0f) * V(0f, 0f, 0.043f + 0.008f * Mathf.Sin(t * Mathf.PI))).ToArray());
        }
        // Panels with a diamond in the middle one, and the mark that knees and toes left below.
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 0.29f;
            Lean.Slab(s, Dark, V(x, 0.53f, Deep - 0.046f), V(0.125f, 0.37f, 0.006f), 0.006f);
            Lean.Slab(s, Wood.Times(1.15f), V(x, 0.53f, Deep - 0.034f), V(0.1f, 0.33f, 0.014f), 0.022f);
            s.Lathe(Brass, V(x, 0.53f, Deep - 0.02f), Vector3.forward, 16, H(0.04f, 0f), H(0.034f, 0.01f), H(0.018f, 0.012f), H(0.014f, 0.02f), H(0f, 0.024f));
        }
        s.Box(Dark, V(0f, High - 0.04f, 0f), V(Half + 0.02f, 0.02f, Deep + 0.015f), 0.012f);
        s.Box(Wood.Times(0.85f), V(0f, High - 0.012f, 0f), V(Half + 0.05f, 0.012f, Deep + 0.045f), 0.01f);
        s.Tube(Brass, 0.016f, 12, V(-Half + 0.03f, 0.16f, Deep + 0.06f), V(Half - 0.03f, 0.16f, Deep + 0.06f));
        foreach (float x in new[] { -0.7f, 0f, 0.7f }) s.Tube(Brass, 0.01f, 8, V(x, 0.07f, Deep - 0.04f), V(x, 0.09f, Deep + 0.03f), V(x, 0.16f, Deep + 0.06f));

        // Somebody was pulled over it, to the back.
        var top = new WallFace(V(0f, High, 0f), Vector3.right, Vector3.back, Vector3.up);
        for (int i = 0; i < 5; i++) Lean.Cord(s, Page.Times(0.45f), new[] { top.At(-0.62f + 0.022f * i, -0.19f + 0.01f * (i % 3), -0.001f), top.At(-0.615f + 0.024f * i, 0f, 0f), top.At(-0.6f + 0.027f * i, 0.17f - 0.02f * (i % 2), -0.001f) }, t => 0.0032f * Mathf.Sin(0.2f + t * 2.8f), 4);
        for (int i = 0; i < 5; i++) Lean.Cord(s, Page.Times(0.45f), new[] { top.At(-0.42f + 0.02f * i, -0.14f + 0.012f * (i % 2), -0.001f), top.At(-0.43f + 0.021f * i, 0.04f, 0f), top.At(-0.44f + 0.024f * i, 0.19f, -0.001f) }, t => 0.0028f * Mathf.Sin(0.2f + t * 2.8f), 4);

        Book(s, V(0.16f, High, 0.005f), Quaternion.Euler(0f, 4f, 0f));
        // A well with a pen that still stands in it.
        s.Lathe(Paint.Of("#1b2326", 0.9f), V(-0.24f, High, -0.05f), Vector3.up, 18, H(0.036f, 0f), H(0.04f, 0.012f), H(0.036f, 0.034f), H(0.016f, 0.044f), H(0.018f, 0.054f), H(0.011f, 0.054f), H(0f, 0.04f));
        Vector3 nib = V(-0.24f, High + 0.03f, -0.05f), away = V(-0.35f, 1f, -0.25f).normalized;
        s.Tube(Page, 0.0028f, 6, nib, nib + away * 0.23f);
        foreach (float side in Sides)
            HallFurniture.Soft(s, Page.Times(0.9f), 9, 6, (r, c) =>
            {
                float at = side > 0f ? c : 1f - c, wide = 0.026f * Mathf.Sin(Mathf.Clamp01(r * 0.95f + 0.05f) * Mathf.PI) + 0.002f;
                return nib + away * (0.085f + 0.165f * r) + V(0.7f, 0f, -0.7f) * ((at - 0.5f) * 2f * wide) + V(0f, 0f, 0.005f * Mathf.Abs(at - 0.5f) + 0.0004f * side) + V(-0.03f, 0f, -0.02f) * (r * r);
            }, (r, c) => 0.85f + 0.2f * Mathf.Sin(r * 30f + c * 4f));
        // The candle was new when the first of them came in.
        s.Lathe(Brass, V(0.68f, High, -0.08f), Vector3.up, 22, H(0.07f, 0f), H(0.078f, 0.012f), H(0.066f, 0.008f), H(0.02f, 0.012f), H(0.022f, 0.045f), H(0.017f, 0.045f));
        HallFurniture.Candle(s, V(0.68f, High + 0.03f, -0.08f), 0.075f, 0.018f, 3);
        s.Lathe(Flame, V(0.68f, High + 0.112f, -0.08f), Vector3.up, 9, H(0f, 0f), H(0.008f, 0.014f), H(0.005f, 0.032f), H(0f, 0.05f));
        // A card that stands by itself.
        Quaternion lean = Quaternion.Euler(-18f, 0f, 0f);
        Vector3 card = V(-0.2f, High, 0.17f);
        Vector3 Card(float x, float y, float z) => card + lean * V(x, y, z);
        Flat(s, Page, lean * Vector3.forward, Card(-0.085f, 0f, 0f), Card(0.085f, 0f, 0f), Card(0.085f, 0.085f, 0f), Card(-0.085f, 0.085f, 0f));
        Flat(s, Page.Times(0.6f), lean * Vector3.back, Card(-0.085f, 0f, -0.001f), Card(0.085f, 0f, -0.001f), Card(0.085f, 0.085f, -0.001f), Card(-0.085f, 0.085f, -0.001f));
        DrugParts.Words(s, Ink, Pen.Round, "Back in a minute", new WallFace(card, Vector3.left, lean * Vector3.up, lean * Vector3.forward), 0f, 0.045f, 0.001f, 0.0023f, 0.15f);
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(at.y / 0.5f)) * (way.y > 0.9f && Mathf.Abs(at.y - High) < 0.004f ? Mathf.Lerp(0.7f, 1.25f, Field(at, 0.25f, 1122)) : 1f));
        model.Part("Desk", null, Vector3.zero, s);
        return model.Save();
    }

    // Wide open on a rest. Whoever stands at +z reads one name, over and over; the last time it was not finished.
    static void Book(Sculpt s, Vector3 foot, Quaternion turn)
    {
        const float wide = 0.27f, half = 0.185f, tilt = 13f;
        Quaternion way = turn * Quaternion.Euler(tilt, 0f, 0f);
        Vector3 middle = foot + V(0f, 0.062f, 0f);
        Vector3 On(float x, float y, float z) => middle + way * V(x, y, z);
        foreach (float side in Sides) s.Prism(Dark, foot + turn * V(side * 0.16f, 0f, -0.13f), H(0.012f, 0.03f), foot + turn * V(side * 0.16f, 0.085f, -0.13f), H(0.012f, 0.012f), turn);
        s.Box(Red, On(0f, -0.004f, 0f), V(wide + 0.014f, 0.004f, half + 0.012f), 0.004f, way, 1);
        foreach (float side in Sides)
            foreach (float z in Sides) s.Lathe(Brass, On(side * (wide - 0.004f), 0.001f, z * (half - 0.008f)), way * Vector3.up, 8, H(0.014f, 0f), H(0.012f, 0.003f), H(0f, 0.004f));
        float Bulge(float u) => 0.008f + 0.034f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(1f - Mathf.Abs(u) / wide) * Mathf.PI * 0.5f), 0.7f) * Mathf.Clamp01(Mathf.Abs(u) / 0.035f + 0.15f);
        foreach (float side in Sides)
        {
            HallFurniture.Soft(s, Page, 3, 17, (r, c) =>
            {
                float u = side * wide * (side > 0f ? c : 1f - c);
                return On(u, Bulge(u), (r * 2f - 1f) * half);
            }, (r, c) => 0.85f + 0.15f * Mathf.Clamp01((side > 0f ? c : 1f - c) * 5f));
            Flat(s, Page.Times(0.55f), way * V(side, 0f, 0f), On(side * wide, 0f, -half), On(side * wide, 0f, half), On(side * wide, Bulge(wide), half), On(side * wide, Bulge(wide), -half));
            foreach (float z in Sides)
                for (int i = 0; i < 8; i++)
                {
                    float a = side * wide * i / 8f, b = side * wide * (i + 1f) / 8f;
                    Flat(s, Page.Times(0.55f), way * V(0f, 0f, z), On(a, 0f, z * half), On(b, 0f, z * half), On(b, Bulge(b), z * half), On(a, Bulge(a), z * half));
                }
        }
        // To the right of the reader is -x, and up on the page is away from him.
        var face = new WallFace((u, v, d) => On(-u, Bulge(u) + d, -v), way * Vector3.left, way * Vector3.back, way * Vector3.up);
        const int lines = 9;
        for (int page = 0; page < 2; page++)
            for (int i = 0; i < lines; i++)
            {
                if (page == 1 && i > 5) break;
                bool isLast = page == 1 && i == 5;
                float u = (page * 2 - 1) * 0.145f, v = 0.145f - i * 0.036f;
                Paint ink = isLast ? Fresh : page == 0 ? i < 4 ? Old : Old.Times(0.6f) : Ink;
                DrugParts.Words(s, ink, Pen.Round, isLast ? "E. Hollo" : "E. Holloway", face, isLast ? u - 0.028f : u, v, 0.0012f, 0.0027f, 0.22f);
                if (isLast) Lean.Cord(s, Fresh, new[] { face.At(u + 0.014f, v - 0.002f, 0.001f), face.At(u + 0.06f, v - 0.03f, 0.001f), face.At(u + 0.1f, v - 0.12f, 0.001f) }, t => 0.0018f * (1f - 0.7f * t), 3);
            }
        HallFurniture.Cord(s, Red, new[] { On(0f, 0.014f, -half), On(0.004f, 0.016f, 0f), On(-0.003f, 0.014f, half), On(-0.012f, -0.02f, half + 0.03f), On(-0.02f, -0.045f, half + 0.055f) }, _ => 0.0035f, 5);
    }

    // ---- For letters and keys. Origin on the wall, on the floor below its middle; looks along +z.

    static GameObject HolesModel()
    {
        Seed(1123);
        var model = new Model(Holes);
        var s = new Sculpt();
        const float half = 0.86f, low = 1.34f, high = 2.74f, deep = 0.16f;
        const int across = 8, tall = 5;
        Flat(s, Black, new WallFace(V(0f, 0f, 0.012f), Vector3.right, Vector3.forward), -half, half, low, high);
        for (int i = 0; i <= across; i++)
        {
            float x = Mathf.Lerp(-half, half, i / (float)across);
            Joinery.Board(s, Wood, x - 0.009f, x + 0.009f, low, high, 0.012f, deep - 0.004f);
        }
        for (int k = 0; k <= tall; k++)
        {
            float y = Mathf.Lerp(low, high, k / (float)tall);
            Joinery.Board(s, Wood, -half, half, y - 0.009f, y + 0.009f, 0.012f, deep);
        }
        foreach (float side in Sides)
        {
            Joinery.Board(s, Dark, side * (half + 0.035f) - 0.035f, side * (half + 0.035f) + 0.035f, low - 0.06f, high + 0.04f, 0f, deep + 0.02f);
            s.Lathe(Brass, V(side * (half + 0.035f), high + 0.16f, deep - 0.05f), Vector3.up, 14, H(0.022f, 0f), H(0.034f, 0.02f), H(0.016f, 0.04f), H(0.032f, 0.075f), H(0.012f, 0.12f), H(0f, 0.14f));
        }
        Joinery.Board(s, Dark, -half - 0.09f, half + 0.09f, low - 0.1f, low - 0.02f, 0f, deep + 0.035f);
        Joinery.Board(s, Dark, -half - 0.07f, half + 0.07f, high + 0.03f, high + 0.09f, 0f, deep + 0.03f);
        Joinery.Board(s, Wood, -half - 0.1f, half + 0.1f, high + 0.09f, high + 0.16f, 0f, deep + 0.06f);
        for (int i = 0; i < across; i++)
            for (int k = 0; k < tall; k++)
            {
                float x = Mathf.Lerp(-half, half, (i + 0.5f) / across), y = Mathf.Lerp(low, high, k / (float)tall) + 0.009f, own = Own(V(i, k, 0f), 1124);
                // A plate for the number, and a hook. Nobody ever brought a key back; one was never given out.
                Lean.Slab(s, Brass, V(x, y - 0.012f, deep + 0.002f), V(0.022f, 0.009f, 0.003f), 0.003f);
                if (k > 0) s.Tube(Brass.Times(0.8f), 0.003f, 4, V(x, y + 0.235f, deep - 0.01f), V(x, y + 0.225f, deep + 0.012f), V(x, y + 0.24f, deep + 0.018f));
                if (own > 0.62f)
                    for (int n = 0; n < 1 + (int)(own * 9f) % 3; n++)
                    {
                        // Letters that lean against the side.
                        float foot = x - 0.06f + 0.022f * n, lean = 0.03f + 0.012f * n, tip = 0.15f + 0.02f * (n % 2);
                        Vector3 a = V(foot, y, deep - 0.03f - 0.01f * n), b = V(foot + lean, y + tip, deep - 0.03f - 0.01f * n), c = b - V(0f, 0f, 0.09f), d = a - V(0f, 0f, 0.09f), out1 = Vector3.Cross(b - a, d - a).normalized;
                        Flat(s, Page.Times(0.9f), out1, a, b, c, d);
                        Flat(s, Page.Times(0.7f), -out1, a, b, c, d);
                        Flat(s, Page, Vector3.forward, a, b, b + V(0.005f, 0f, 0f), a + V(0.005f, 0f, 0f));
                    }
                if (i == 5 && k == 1)
                {
                    Vector3 hang = V(x, y + 0.228f, deep + 0.016f);
                    Ironwork.Ring(s, Brass, hang + V(0f, -0.02f, 0f), Vector3.forward, Vector3.right, 0.016f, 0.02f, 0.003f, 16, 5);
                    s.Tube(Brass, 0.0038f, 6, hang + V(0f, -0.04f, 0f), hang + V(0.003f, -0.1f, 0f));
                    Joinery.Board(s, Brass, x + 0.003f, x + 0.02f, y + 0.132f, y + 0.148f, deep + 0.0145f, deep + 0.0175f);
                    Joinery.Board(s, Red, x - 0.034f, x - 0.006f, y + 0.12f, y + 0.185f, deep + 0.012f, deep + 0.016f);
                }
            }
        // In the row that nobody looks at.
        float hole = Mathf.Lerp(-half, half, 1.5f / across), floor = Mathf.Lerp(low, high, 0.8f) + 0.009f;
        DrugParts.Hand(s, Skin, V(hole + 0.005f, floor + 0.03f, 0.035f), V(0.05f, 0.1f, 1f), Vector3.down, 0.55f, 1f);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.06f, 0.05f, 0.042f), 0.5f * Mathf.Clamp01(way.y) + 0.3f * Mathf.Clamp01(Field(at, 0.3f, 1125) * 1.7f - 0.6f)) * (at.z < deep - 0.02f ? Mathf.Lerp(0.3f, 1f, at.z / deep) : 1f));
        model.Part("Holes", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- They wait where they were told to. Origin of the room.

    static GameObject QueueModel()
    {
        Seed(1126);
        var model = new Model(Queue);
        var s = new Sculpt();
        const float carpet = 0.02f;
        // The last one did not look at the counter any more.
        foreach ((float x, float z, float turn, float size, Paint paint, float shaft) in new[]
        {
            (-0.52f, 0.02f, 270f, 1f, Hide, 0f), (-0.42f, 0.74f, 212f, 0.88f, Wine, 0.1f), (-0.5f, 1.45f, 183f, 1.04f, Tan, 0.2f), (-0.5f, 2.15f, 176f, 0.98f, Grey, 0f), (-0.22f, 2.2f, 190f, 0.56f, Wine, 0.05f), (-0.48f, 2.92f, 184f, 0.92f, Hide, 0.14f), (-0.5f, 3.62f, 8f, 1.02f, Tan, 0f),
        })
            foreach (float side in Sides) Shoe(s, V(x, carpet, z) + Quaternion.Euler(0f, turn, 0f) * V(side * 0.075f * size, 0f, 0.02f * side), turn + side * 7f, size, paint, shaft, side);

        // A suitcase with a coat over it, and a bag of carpet.
        var lid = new WallFace(V(-0.86f, 0f, 2.14f), Vector3.back, Vector3.right);
        s.Box(Tan, V(-0.98f, 0.21f, 2.14f), V(0.11f, 0.2f, 0.29f), 0.022f);
        s.Box(Black, V(-0.98f, 0.21f, 2.14f), V(0.004f, 0.202f, 0.292f), 0.002f, null, 1);
        foreach (float side in Sides)
        {
            float z = 2.14f + side * 0.17f;
            s.Tube(Hide, new[] { V(-0.866f, 0.02f, z), V(-0.866f, 0.4f, z), V(-0.885f, 0.415f, z), V(-1.075f, 0.415f, z), V(-1.094f, 0.4f, z), V(-1.094f, 0.02f, z) }, _ => 0.009f, 6);
            Lean.Slab(s, Brass, V(-0.98f, 0.417f, 2.14f + side * 0.09f), V(0.02f, 0.006f, 0.014f), 0.003f);
            foreach (float y in new[] { 0.045f, 0.375f }) foreach (float x in new[] { -0.868f, -1.092f }) DrugParts.Egg(s, Brass, V(x, y, 2.14f + side * 0.265f), V(0.012f, 0.03f, 0.03f), null, 6, 9);
        }
        HallFurniture.Cord(s, Hide, new[] { V(-0.98f, 0.415f, 2.07f), V(-0.98f, 0.45f, 2.085f), V(-0.98f, 0.455f, 2.14f), V(-0.98f, 0.45f, 2.195f), V(-0.98f, 0.415f, 2.21f) }, _ => 0.01f, 8);
        Flat(s, Page, lid, -0.07f, 0.07f, 0.17f, 0.26f, 0.004f);
        DrugParts.Words(s, Ink, Pen.Neat, "E. Holloway", lid, 0f, 0.215f, 0.0055f, 0.0016f, 0.13f);

        Shrouded.Cover(s, Tapestry, new[]
        {
            (V(-0.97f, 0.345f, 2.96f), 0.012f, 0.19f, 0.19f), (V(-0.97f, 0.335f, 2.96f), 0.022f, 0.2f, 0.2f), (V(-0.97f, 0.27f, 2.96f), 0.06f, 0.215f, 0.215f), (V(-0.97f, 0.17f, 2.96f), 0.112f, 0.235f, 0.235f), (V(-0.97f, 0.08f, 2.96f), 0.13f, 0.24f, 0.24f), (V(-0.97f, 0.015f, 2.96f), 0.118f, 0.225f, 0.225f), (V(-0.97f, 0.004f, 2.96f), 0.1f, 0.2f, 0.2f),
        }, 29, 2f, 0.025f);
        s.Tube(Brass, 0.008f, 7, V(-0.97f, 0.35f, 2.77f), V(-0.97f, 0.355f, 2.96f), V(-0.97f, 0.35f, 3.15f));
        foreach (float side in Sides) HallFurniture.Cord(s, Hide, new[] { V(-0.97f + side * 0.02f, 0.33f, 2.86f), V(-0.97f + side * 0.035f, 0.42f, 2.89f), V(-0.97f + side * 0.045f, 0.445f, 2.96f), V(-0.97f + side * 0.035f, 0.42f, 3.03f), V(-0.97f + side * 0.02f, 0.33f, 3.06f) }, _ => 0.009f, 7);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.075f, 0.066f, 0.055f), Mathf.Clamp01(way.y) * (0.25f + 0.5f * Field(at, 0.12f, 1127))));
        model.Part("Queue", null, Vector3.zero, s);
        return model.Save();
    }

    // Shaft: how far it goes up the leg. Origin on the ground below the middle; the toe is at +z.
    static void Shoe(Sculpt s, Vector3 at, float turn, float size, Paint paint, float shaft, float side)
    {
        int first = s.Count;
        float Wide(float r) => 0.034f + 0.014f * Flesh.Bell(r - 0.7f, 0.24f) - 0.004f * Flesh.Bell(r - 0.35f, 0.15f);
        float Aside(float r) => -side * 0.01f * Mathf.Pow(r, 2f);
        HallFurniture.Soft(s, paint, 14, 19, (r, c) =>
        {
            float a = (1f - c) * 2f * Mathf.PI, end = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(r * 2f - 1f), 4.5f)), 0.5f), high = Mathf.Lerp(0.082f, 0.044f, Flesh.Step(0.3f, 0.72f, r)) + 0.004f * Mathf.Sin(r * 45f) * Flesh.Bell(r - 0.62f, 0.08f);
            return V(Aside(r) + Mathf.Cos(a) * Wide(r) * end, 0.02f + Mathf.Max(0f, 0.5f + 0.62f * Mathf.Sin(a)) * high * Mathf.Lerp(0.55f, 1f, end), Mathf.Lerp(-0.135f, 0.15f, r));
        }, (r, c) => 0.85f + 0.2f * Mathf.Sin(r * 9f));
        // The sole and the heel.
        for (int i = 0; i < 12; i++)
        {
            Vector3 Rim(int k, float y)
            {
                float r = k <= 6 ? k / 6f : (12 - k) / 6f, end = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(r * 2f - 1f), 5f)), 0.5f);
                return V(Aside(r) + (k <= 6 ? 1f : -1f) * (Wide(r) + 0.004f) * Mathf.Max(end, 0.35f), y, Mathf.Lerp(-0.138f, 0.154f, r));
            }
            Vector3 p = Rim(i, 0.012f), q = Rim((i + 1) % 13, 0.012f), out1 = V((p.x + q.x) / 2f, 0f, (p.z + q.z) / 2f - 0.01f).normalized;
            Flat(s, Black, out1, p, q, q + Vector3.up * 0.013f, p + Vector3.up * 0.013f);
        }
        Joinery.Board(s, Black, -0.03f, 0.03f, 0f, 0.022f, -0.133f, -0.07f);
        float mouth = 0.092f + shaft;
        if (shaft > 0f)
            HallFurniture.Soft(s, paint, 7, 17, (r, c) =>
            {
                float a = (1f - c) * 2f * Mathf.PI, wide = Mathf.Lerp(0.042f + 0.012f * shaft / 0.2f, 0.036f, r) + 0.002f * Mathf.Sin(r * 14f + a * 2f);
                return V(Mathf.Cos(a) * wide, Mathf.Lerp(mouth, 0.055f, r), -0.075f + 0.01f * r + Mathf.Sin(a) * wide * 1.25f);
            }, (r, c) => 1f - 0.2f * r);
        float round = shaft > 0f ? 0.042f + 0.012f * shaft / 0.2f : 0.031f, long1 = shaft > 0f ? round * 1.25f : 0.052f, middle = shaft > 0f ? -0.075f : -0.066f;
        Ironwork.Ring(s, paint.Times(0.8f), V(0f, mouth, middle), Vector3.up, Vector3.right, round, long1, 0.0045f, 18, 5);
        // Nobody in it.
        Flat(s, Black, Vector3.up, Enumerable.Range(0, 14).Select(i => i / 14f * 2f * Mathf.PI).Select(a => V(Mathf.Cos(a) * round, mouth - 0.002f, middle + Mathf.Sin(a) * long1)).ToArray());
        for (int i = 0; i < 4; i++)
        {
            float z = 0.004f + 0.017f * i, y = 0.103f - 0.0115f * i;
            if (shaft < 0.12f) s.Tube(Page.Times(0.35f), 0.0024f, 4, V(-0.02f, y - 0.008f, z), V(0f, y, z + 0.004f), V(0.02f, y - 0.008f, z));
        }
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), size);
    }
}
