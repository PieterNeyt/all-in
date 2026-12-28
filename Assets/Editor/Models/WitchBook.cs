using System.Linq;
using UnityEngine;
using static Stonework;
using static DrugParts;
using static WitchParts;

// The book in which it is written, on a lectern that was somebody, before a wall on which every night was counted. Origin on the floor in the middle of the back, the front looks along +z.
public static class WitchBook
{
    public const string Name = "Witch book";
    const float Off = 0.023f, Half = 2.62f, PileX = 1.75f, PileHigh = 0.6f, PageWide = 0.38f, PageDeep = 0.27f, DrawnHigh = 2.25f, DrawnSize = 0.62f;

    static readonly Vector3 Lies = V(0f, 1.16f, 0.95f);
    static readonly Quaternion Leans = Quaternion.Euler(30f, 0f, 0f);
    static readonly Vector3[] Posts = { V(-0.56f, 0f, 0.8f), V(0.56f, 0f, 0.8f) };

    static readonly Paint Vellum = Paint.Of("#8a7c5c", 0.08f), Brown = Paint.Of("#1c0d09", 0.15f), Hide = Paint.Of("#2e1a14", 0.25f).With(Pattern.Leather, "#120906", 4f);

    public static RoomPlan.Piece Lectern(Vector3 at, float turn) => Piece(Name, at, turn, new[] { Solid("Lectern", -0.6f, 0.6f, 0f, 1.45f, 0.7f, 1.22f), Solid("Old books", PileX - 0.2f, PileX + 0.42f, 0f, PileHigh + 0.2f, 0.02f, 0.42f) });

    // ---- The book. Across is x, z comes to the reader, y stands on the page.

    static Vector3 InRoom(float x, float y, float z) => Lies + Leans * V(x, y, z);

    static float Bulge(float u) => 0.022f + 0.05f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.1f + 0.84f * Mathf.Clamp01(u))), 0.7f);

    // U from the fold to the edge, v from the far side to the reader.
    static Vector3 Page(float side, float u, float v, float lift = 0f) => InRoom(side * (0.006f + PageWide * u), Bulge(u) + lift, Mathf.Lerp(-PageDeep, PageDeep, v));

    static void Written(Sculpt s, float side, Vector2 from, Vector2 to, float wide)
    {
        // It follows the bend of the page.
        int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to.x - from.x) / 0.16f));
        for (int i = 0; i < pieces; i++)
        {
            Vector2 a = Vector2.Lerp(from, to, i / (float)pieces), b = Vector2.Lerp(from, to, (i + 1f) / pieces);
            Lean.Stroke(s, Brown, Page(side, a.x, a.y, 0.0022f), Page(side, b.x, b.y, 0.0022f), Leans * Vector3.up, wide);
        }
    }

    static Sculpt Book()
    {
        var s = new Sculpt();
        s.Box(Hide, InRoom(0f, 0.004f, 0f), V(0.42f, 0.01f, 0.3f), 0.006f, Leans, 1);
        foreach (float x in Sides) foreach (float z in Sides) s.Box(Brass, InRoom(x * 0.4f, 0.004f, z * 0.28f), V(0.028f, 0.0135f, 0.028f), 0.004f, Leans, 1);
        const int bends = 10;
        const float cover = 0.013f;
        foreach (float side in Sides)
        {
            for (int i = 0; i < bends; i++)
            {
                float a = i / (float)bends, b = (i + 1f) / bends;
                Flat(s, Vellum.Times(Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(a * 5f))), Leans * Vector3.up, Page(side, a, 0f), Page(side, b, 0f), Page(side, b, 1f), Page(side, a, 1f));
                // The thickness of all those pages, at the far side and at the reader.
                foreach (float v in new[] { 0f, 1f }) Flat(s, Vellum.Times(0.55f), Leans * V(0f, 0f, v * 2f - 1f), Page(side, a, v), Page(side, b, v), Page(side, b, v, cover - Bulge(b)), Page(side, a, v, cover - Bulge(a)));
            }
            Flat(s, Vellum.Times(0.5f), Leans * V(side, 0f, 0f), Page(side, 1f, 0f), Page(side, 1f, 1f), Page(side, 1f, 1f, cover - Bulge(1f)), Page(side, 1f, 0f, cover - Bulge(1f)));
        }
        // On the one page how it is done, on the other the room in which it is done.
        for (int row = 0; row < 6; row++)
            for (int k = 0; k < 5; k++)
            {
                Vector2 In(Vector2 p) => H(0.18f + 0.165f * k + p.x * 0.11f, 0.12f + 0.15f * row - p.y * 0.1f);
                foreach (Vector2[] line in ShopTools.Signs[(row * 5 + k * 3) % ShopTools.Signs.Length])
                    for (int i = 1; i < line.Length; i++) Written(s, -1f, In(line[i - 1]), In(line[i]), row == 0 ? 0.0028f : 0.0017f);
            }
        foreach ((Vector2 from, Vector2 to) in Map(1f)) Written(s, 1f, H(0.54f + from.x * 0.36f, 0.42f + from.y * 0.27f), H(0.54f + to.x * 0.36f, 0.42f + to.y * 0.27f), 0.0023f);
        for (int k = 0; k < 6; k++) Written(s, 1f, H(0.2f + 0.12f * k, 0.86f), H(0.27f + 0.12f * k, 0.8f + 0.05f * (k % 2)), 0.0018f);

        // One page is on its way over, and stays there.
        foreach (float back in new[] { 0f, 1f })
            HallFurniture.Soft(s, Vellum.Times(0.85f), 7, 4, (r, c) => InRoom(0.02f + 0.2f * r * r + 0.05f * Mathf.Sin(r * 2.6f) + 0.0015f * -back, 0.03f + 0.3f * Mathf.Sin(r * 1.35f), Mathf.LerpUnclamped(-PageDeep, PageDeep, back > 0f ? 1f - c : c) * (1f - 0.05f * r)), (r, c) => 0.7f + 0.3f * r);
        // Whoever read it last held it with a wet hand.
        Vector3 across = (Page(1f, 0.93f, 0.82f) - Page(1f, 0.67f, 0.82f)).normalized, away = Leans * Vector3.back;
        Filth.Hand(s, new WallFace(Page(1f, 0.8f, 0.82f, 0.004f), across, away, Vector3.Cross(across, away)), 0f, 0f, 0f, 20f, 0f, true);
        // The ribbon.
        Lean.Cord(s, Clotted.Times(1.6f), new[] { Page(1f, 0f, 0.1f, 0.03f), Page(1f, 0.02f, 0.6f, 0.012f), Page(1f, 0.05f, 1f, 0.004f), InRoom(0.04f, -0.05f, PageDeep + 0.03f), InRoom(0.05f, -0.2f, PageDeep - 0.03f) }, _ => 0.0045f, 4);
        return s;
    }

    static Sculpt Stand()
    {
        var s = new Sculpt();
        Vector3 heart = V(0f, 0f, 0.95f);
        s.Lathe(Weathered("#2b292d", "#111014", 0.4f), heart, Vector3.up, 6, H(0.42f, 0f), H(0.42f, 0.06f), H(0.36f, 0.1f), H(0f, 0.1f));
        // Three legs that were legs, and a back that was a back.
        for (int i = 0; i < 3; i++)
        {
            Quaternion way = Quaternion.Euler(0f, i * 120f + 20f, 0f);
            Vector3 foot = heart + way * V(0f, 0.09f, 0.27f), knee = heart + way * V(0.05f, 0.6f, -0.02f), top = heart + way * V(0f, 1.1f, -0.12f);
            RitualThings.Knuckle(s, OldBone.Times(0.8f + 0.12f * i), foot, knee, 0.026f);
            RitualThings.Knuckle(s, OldBone.Times(0.9f), knee, top, 0.022f);
        }
        Spine(s, OldBone, Enumerable.Range(0, 14).Select(i => heart + V(0.02f * Mathf.Sin(i * 0.5f), 0.14f + 0.068f * i, 0f)).ToArray(), Vector3.back, 0.06f);
        for (int k = 0; k < 4; k++) Ironwork.Hoop(s, Twine, heart + V(0f, 0.565f + 0.018f * k, 0f), V(0.05f * (k - 1.5f), 1f, 0.06f), 0.07f, 0.009f, 12, 4);
        // Ribs hold the book from below, like fingers.
        foreach (float side in Sides)
            for (int i = 0; i < 5; i++)
            {
                float z = -0.24f + 0.115f * i;
                Lean.Cord(s, OldBone.Times(0.75f + 0.08f * i), new[] { InRoom(0f, -0.06f, z * 0.4f), InRoom(side * 0.2f, -0.05f, z * 0.8f), InRoom(side * 0.4f, -0.028f, z), InRoom(side * 0.458f, 0.012f, z), InRoom(side * 0.435f, 0.055f, z), InRoom(side * 0.385f, 0.074f, z) }, t => Mathf.Lerp(0.015f, 0.005f, t), 6);
            }
        Lean.Cord(s, OldBone, 0.016f, 6, InRoom(-0.4f, -0.02f, 0.312f), InRoom(0.4f, -0.02f, 0.312f));
        // Two that stand by themselves, each with a light.
        foreach (Vector3 post in Posts)
        {
            RitualThings.Knuckle(s, OldBone, post, post + V(0f, 0.62f, 0f), 0.024f);
            RitualThings.Knuckle(s, OldBone.Times(0.9f), post + V(0f, 0.58f, 0f), post + V(0f, 1.24f, 0f), 0.021f);
            for (int k = 0; k < 3; k++) Ironwork.Hoop(s, Twine, post + V(0f, 0.58f + 0.018f * k, 0f), V(0.05f * (k - 1), 1f, 0.04f), 0.036f, 0.008f, 10, 4);
            for (int k = 0; k < 6; k++)
            {
                Vector3 way = Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward;
                Run(s, post + V(0f, 1.245f, 0f) + way * 0.024f, way, R(0.06f, 0.3f));
            }
        }
        return s;
    }

    // ---- The wall

    // Every night one stroke, and every fifth goes through the four before it. The lowest row is not finished.
    static void Tally(Sculpt[] parts)
    {
        const float across = 0.165f, down = 0.195f, top = 3.02f;
        const int rows = 13;
        int columns = Mathf.FloorToInt(2f * Half / across);
        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                float u = -Half + column * across, v = top - row * down;
                float C(int what) => Own(V(column, row, what), 361);
                // The further down the more often one was skipped, and all of them go around the drawing.
                if (H(u + 0.05f, v - 0.06f - DrawnHigh).magnitude < DrawnSize + 0.1f || C(0) < 0.05f + 0.035f * row) continue;
                Sculpt s = parts[Mathf.Min(parts.Length - 1, column * parts.Length / columns)];
                Paint paint = Scratched.Times(Mathf.Lerp(0.35f, 0.95f, C(1)));
                var f = new WallFace(V(u, v + 0.02f * (C(2) - 0.5f), Off), Vector3.right, Vector3.forward);
                for (int k = 0; k < (row == rows - 1 ? 3 : 4); k++)
                {
                    float lean = 0.02f * (C(3 + k) - 0.5f);
                    Lean.Stroke(s, paint, f.At(k * 0.028f, 0f), f.At(k * 0.028f + lean, -0.13f + lean), f.Out, 0.0045f);
                }
                if (row < rows - 1) Lean.Stroke(s, paint, f.At(-0.022f, -0.11f, 0.001f), f.At(0.11f, -0.02f, 0.001f), f.Out, 0.0045f);
            }
    }

    static Sculpt Drawing()
    {
        var s = new Sculpt();
        var f = new WallFace(V(0f, DrawnHigh, Off + 0.002f), Vector3.right, Vector3.forward);
        foreach ((Vector2 from, Vector2 to) in Map(DrawnSize)) Lean.Stroke(s, Clotted.Times(1.5f), f.At(from.x, from.y), f.At(to.x, to.y), f.Out, 0.015f);
        for (int i = 0; i < 6; i++) Sign(s, Clotted.Times(1.3f), f, DrawnSize * 0.72f * Mathf.Sin(i * Mathf.PI / 3f), DrawnSize * 0.72f * Mathf.Cos(i * Mathf.PI / 3f), 0.001f, 0.15f, i * 3 + 1, 0.007f);
        // The one in the middle was drawn over and over.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.2f, d = 0.001f + 0.0002f * i;
            Lean.Stroke(s, Clotted.Times(1.1f), f.At(0.13f * Mathf.Cos(a), 0.13f * Mathf.Sin(a), d), f.At(0.13f * Mathf.Cos(a + 2.6f), 0.13f * Mathf.Sin(a + 2.6f), d), f.Out, 0.006f);
        }
        Filth.Drips(s, f, -0.5f, 0.5f, -DrawnSize * 0.62f, 0f, 0.42f, 9);
        // With both hands, and then down.
        foreach (float side in Sides)
        {
            Filth.Hand(s, f, side * 0.86f, -0.62f, 0.002f, side * -14f, 0.4f, true);
            Filth.Nails(s, f, side * 1.5f, -0.75f, 0.002f, 0.6f, side * 0.15f);
        }
        return s;
    }

    static void Lying(Sculpt s, Vector3 foot, float half, float deep, float high, float turn, Paint paint)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Vector3 back = foot - way * V(half - 0.006f, 0f, 0f);
        foreach (float y in new[] { 0f, high - 0.01f }) s.Prism(paint, foot + V(0f, y, 0f), H(half, deep), foot + V(0f, y + 0.01f, 0f), H(half, deep), way);
        s.Prism(Vellum.Times(0.5f), foot + V(0f, 0.01f, 0f), H(half - 0.012f, deep - 0.012f), foot + V(0f, high - 0.01f, 0f), H(half - 0.012f, deep - 0.012f), way);
        s.Prism(paint.Times(0.8f), back, H(0.008f, deep), back + V(0f, high, 0f), H(0.008f, deep), way);
    }

    static Sculpt Pile()
    {
        var s = new Sculpt();
        const int count = 8;
        for (int i = 0; i < count; i++)
        {
            float C(int what) => Own(V(i, what, 0f), 362);
            Lying(s, V(PileX, i * PileHigh / count + 0.002f, 0.25f), Mathf.Lerp(0.15f, 0.185f, C(1)), Mathf.Lerp(0.13f, 0.165f, C(2)), PileHigh / count, 34f * (C(3) - 0.5f), Hide.Times(0.7f + 0.9f * C(4)));
        }
        for (int i = 0; i < 3; i++) Lying(s, V(PileX + 0.33f, 0.004f + 0.067f * i, 0.23f), 0.075f, 0.12f, 0.066f, 20f * i - 14f, Hide.Times(0.8f + 0.3f * i));
        // Torn out, because it did not work.
        Scars.Pages(s, V(0.95f, 0f, 1.25f), 0.12f, 0.6f, 11);
        return s;
    }

    public static GameObject Build()
    {
        Seed(79);
        var model = new Model(Name);
        model.Part("Book", null, Vector3.zero, Book());
        model.Part("Lectern", null, Vector3.zero, Stand());
        var nights = new[] { new Sculpt(), new Sculpt(), new Sculpt() };
        Tally(nights);
        foreach (Sculpt part in nights) Quiet(model.Part("Nights", null, Vector3.zero, part));
        Quiet(model.Part("Drawing", null, Vector3.zero, Drawing()));
        model.Part("Pile", null, Vector3.zero, Pile());
        WitchJars.LooseJar(model, 8, V(PileX - 0.03f, PileHigh + 0.004f, 0.26f), Quaternion.Euler(0f, -10f, 0f), 0.085f, 0.24f, JarKind.Finger, 613);
        WitchJars.LooseJar(model, 9, V(PileX + 0.33f, 0.207f, 0.23f), Quaternion.Euler(0f, 18f, 0f), 0.062f, 0.17f, JarKind.Bones, 614);

        var wax = new Sculpt();
        Vector3[] wicks = Posts.Select((post, i) => Stub(wax, post + V(0f, 1.235f, 0f), 0.12f + 0.06f * i, 0.027f)).ToArray();
        model.Part("Wax", null, Vector3.zero, wax);
        Lick(model, wicks);
        return model.Save();
    }
}
