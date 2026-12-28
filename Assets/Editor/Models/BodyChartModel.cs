using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;
using Real = ShopReal;

// An old anatomical print on rollers, of Gerald seen from behind, so that all four parts are on it. BodyChart lets the red ink flow.
// Origin in the middle of the sheet, read from +z. Everything on it is drawn in centimetres, x to the right of whoever reads it.
public static class BodyChartModel
{
    public const string Name = "Gerald body chart", InkName = "Ink ";
    // Half of the sheet, in centimetres.
    const float Wide = 27f, High = 40f;

    static readonly Paint
        Sheet = Paint.Of("#b9a474", 0.06f, 0f, 0.1f).With(Pattern.Paper, "#8c774e", 1.6f), Wood = Paint.Of("#2a1a10", 0.35f).Worn(Pattern.Wood, 0.4f, 8f), Knob = Paint.Of("#5d4a24", 0.45f, 0.5f), Cord = Paint.Of("#54462f", 0.05f), Nail = Paint.Of("#2b2624", 0.35f, 0.6f),
        Ink = Paint.Of("#1d130d", 0.1f), Thin = Paint.Of("#463425", 0.08f), Pale = Paint.Of("#75603f", 0.06f), Red = Paint.Of("#7d0d0e", 0.55f, 0f, 0.09f);
    static readonly Color Foxed = Paint.Of("#7a5a30").Color, Soaked = Paint.Of("#6b4d2a").Color, Deep = Paint.Of("#3a0506").Color;

    // The paper never hangs flat.
    static float Hang(float x, float y) => 0.0035f * Mathf.Sin(x * 0.11f + 0.6f) * (0.5f + 0.5f * Mathf.Sin(y * 0.05f)) + 0.0022f * Mathf.Sin(y * 0.13f + x * 0.05f);
    static Vector3 On(Vector2 p, float over) => V(-p.x * 0.01f, p.y * 0.01f, Hang(p.x, p.y) + over);

    public static GameObject Make()
    {
        Stonework.Seed(1887);
        var model = new Model(Name);
        model.Part("Sheet", null, Vector3.zero, Paper());
        model.Part("Rollers", null, Vector3.zero, Rollers());
        var lines = new Sculpt();
        Figure(lines);
        Labels(lines);
        // As it is: fine strokes on a flat sheet have nothing to spare.
        model.Living("Lines", null, lines, lines);
        foreach ((Good part, Sculpt ink) in new[] { (Good.Brain, Brain()), (Good.Leg, Leg()), (Good.GeraldHeart, Heart()), (Good.Behind, Behind()) }) model.Living(InkName + part, null, ink, ink);
        return model.Save();
    }

    // ---- The sheet

    static Sculpt Paper()
    {
        var s = new Sculpt();
        const int rows = 54, columns = 38;
        // A corner is gone, and the sides are frayed.
        float Edge(float y) => 0.25f * Mathf.Sin(y * 1.7f) + 0.15f * Mathf.Sin(y * 4.1f);
        s.Sheet(Sheet, (r, c) =>
        {
            float y = Mathf.Lerp(-High, High, r), side = c * 2f - 1f, x = side * (Wide + Edge(y) * Mathf.Abs(side));
            float torn = Mathf.Max(0f, 7f - (x + Wide) - (High - y) * 0.9f);
            if (x < 0f) x += torn * 0.75f * Mathf.Abs(side);
            return (On(P(x, y), 0f), Vector3.forward);
        }, rows, columns);
        s.Shade(0, (p, n, c) =>
        {
            float x = -p.x * 100f, y = p.y * 100f, edge = Mathf.Max(Mathf.Abs(x) / Wide, Mathf.Abs(y) / High);
            c = Real.Mix(c, Foxed, 0.65f * Real.Step(0.62f, 0.8f, Patches(p, 26f)) + 0.45f * Real.Step(0.8f, 1f, edge));
            // It has been wet from below once.
            float line = -24f + 3.5f * Mathf.Sin(x * 0.16f) + 2f * Mathf.Sin(x * 0.41f + 1f);
            c = Real.Mix(c, Soaked, y < line ? 0.4f : 0f);
            // Rolled up for years: a fold every so often.
            return c * (1f - 0.16f * Mathf.Pow(Mathf.Abs(Mathf.Sin(y * 0.155f)), 14f));
        });
        return s;
    }

    static Sculpt Rollers()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float y = side * (High + 0.6f) * 0.01f;
            Real.Turn(s, Wood, V(-0.3f, y, 0.004f), Vector3.right, 18, new[] { P(0f, 0f), P(0.0105f, 0.001f), P(0.0115f, 0.006f), P(0.0115f, 0.594f), P(0.0105f, 0.599f), P(0f, 0.6f) }, 0.002f, 0.06f);
            foreach (float end in Sides) Real.Turn(s, Knob, V(end * 0.299f, y, 0.004f), Vector3.right * end, 18, new[] { P(0.0075f, 0f), P(0.0065f, 0.006f), P(0.0135f, 0.013f), P(0.0145f, 0.02f), P(0.0095f, 0.029f), P(0f, 0.031f) }, 0.0012f, 0.006f);
        }
        // A nail in the wall, and a cord over it.
        Vector3 nail = V(0.012f, 0.545f, 0.004f);
        foreach (float end in Sides) Real.Rope(s, Cord, Real.Along(18, t => Vector3.Lerp(V(end * 0.255f, 0.416f, 0.006f), nail + Vector3.up * 0.004f, t) + Vector3.down * (0.008f * Mathf.Sin(t * Mathf.PI))), 0.0022f, 14f, 8);
        Real.Turn(s, Nail, nail - Vector3.forward * 0.012f, V(0f, 0.18f, 1f), 12, new[] { P(0.0022f, 0f), P(0.0022f, 0.022f), P(0.0065f, 0.0225f), P(0.006f, 0.0245f), P(0f, 0.0255f) }, 0.0004f, 0.01f);
        return s;
    }

    // ---- The pen

    // Round through all points, thin where the pen lands and leaves.
    static void Pen(Sculpt s, Paint paint, float wide, params Vector2[] points)
    {
        Vector3[] path = Real.Curve(Mathf.Max(6, points.Length * 7), points.Select(p => (Vector3)p).ToArray());
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * (path.Length - 1));
            Vector2 way = ((Vector2)(path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)])).normalized, at = path[i];
            float much = wide * (0.35f + 0.65f * Mathf.Sqrt(Mathf.Sin(Mathf.Clamp01(r * 0.96f + 0.02f) * Mathf.PI))) * (0.85f + 0.3f * Mathf.PerlinNoise(at.x * 0.8f + 30f, at.y * 0.8f + 30f));
            return (On(at + new Vector2(-way.y, way.x) * (much * (c - 0.5f)), 0.0013f), Vector3.forward);
        }, path.Length, 2);
    }

    static Vector2[] Mirrored(Vector2[] points) => points.Select(p => P(-p.x, p.y)).ToArray();
    static void Both(Sculpt s, Paint paint, float wide, params Vector2[] points)
    {
        Pen(s, paint, wide, points);
        Pen(s, paint, wide, Mirrored(points));
    }

    // Short strokes beside each other, as an engraver makes a shadow: from one line towards another.
    static void Hatch(Sculpt s, Vector2[] edge, Vector2[] inner, int count, float deep)
    {
        Vector3[] a = Real.Curve(count, edge.Select(p => (Vector3)p).ToArray()), b = Real.Curve(count, inner.Select(p => (Vector3)p).ToArray());
        for (int i = 1; i < count; i++)
        {
            float much = deep * Stonework.R(0.65f, 1.15f);
            Vector2 from = a[i], to = Vector2.Lerp(a[i], b[i], much);
            Pen(s, Thin, 0.13f, from, Vector2.Lerp(from, to, 0.5f) + Vector2.down * 0.12f, to);
        }
    }

    // ---- Gerald

    static readonly Vector2[]
        ArmOut = { P(9.4f, 9.3f), P(11.2f, 7.6f), P(12f, 4f), P(12.6f, 0.5f), P(13.6f, -2f), P(14.4f, -6f), P(15.1f, -10f) },
        ArmIn = { P(8.4f, 3.6f), P(9.5f, 0.5f), P(10.4f, -2f), P(11.6f, -6f), P(12.9f, -9.8f) },
        Side = { P(8.4f, 3.6f), P(7.9f, 0.5f), P(7f, -3f), P(7.4f, -6f), P(8.4f, -9f), P(8.9f, -12.4f), P(8.5f, -17f), P(7.3f, -21.6f), P(7.6f, -25f), P(6.6f, -29f), P(5.2f, -33f), P(5.6f, -35f) },
        LegIn = { P(0.5f, -14.6f), P(1.3f, -17f), P(2.3f, -21.4f), P(1.9f, -25f), P(2.5f, -29f), P(2.9f, -33f), P(2.3f, -34.8f) },
        Lobe = { P(0.15f, -5.6f), P(3.4f, -5.2f), P(6.8f, -7f), P(8f, -10.2f), P(6.6f, -13.4f), P(3.6f, -14.7f), P(1f, -13.9f), P(0.1f, -11.6f) },
        // Of the heart, from the notch around. It hangs to the left of the spine, and is seen past the ribs.
        HeartLine = { P(-3.6f, 6.2f), P(-2.1f, 7f), P(-0.9f, 5.8f), P(-1.1f, 3.6f), P(-2.6f, 1.2f), P(-4.4f, -0.4f), P(-6f, 2f), P(-6.6f, 4.6f), P(-5.6f, 6.6f), P(-4.3f, 6.9f) };

    static void Figure(Sculpt s)
    {
        const float bold = 0.34f, fine = 0.17f;
        // The head, sawn open: the lid of it hangs above with dotted lines to where it belongs.
        Both(s, Ink, bold, P(4.4f, 20.6f), P(4.6f, 18.6f), P(4f, 16.4f), P(2.9f, 14.6f), P(2.8f, 12.6f), P(4.6f, 10.9f), P(9.4f, 9.3f));
        Both(s, Ink, fine, P(4.5f, 19.4f), P(5.4f, 20f), P(5.6f, 18.4f), P(4.8f, 17f), P(4.3f, 17.2f));
        Pen(s, Ink, bold * 0.8f, P(-4.4f, 20.6f), P(-2f, 19.7f), P(0f, 19.5f), P(2f, 19.7f), P(4.4f, 20.6f));
        Both(s, Ink, fine, P(4f, 28f), P(3.6f, 30.2f), P(2f, 31.6f), P(0f, 32f));
        Pen(s, Ink, fine, P(-4f, 28f), P(-2f, 27.3f), P(0f, 27.1f), P(2f, 27.3f), P(4f, 28f));
        foreach (float x in new[] { -4.2f, 4.2f }) for (int i = 0; i < 5; i++) Pen(s, Thin, 0.12f, P(x, 21.4f + i * 1.4f), P(x, 22.1f + i * 1.4f));
        // The hair at the back of his head that he still had.
        for (int i = 0; i < 17; i++)
        {
            float x = -3.7f + i * 0.46f;
            Pen(s, Thin, 0.14f, P(x, 18.9f - 0.05f * x * x + Stonework.R(-0.3f, 0.3f)), P(x * 0.95f + 0.12f, 17.3f - 0.03f * x * x), P(x * 0.82f, 15.6f + Stonework.R(-0.4f, 0.4f)));
        }
        BrainLines(s);

        Both(s, Ink, bold, ArmOut);
        Both(s, Ink, bold, ArmIn);
        Both(s, Ink, bold, Side);
        Both(s, Ink, bold, LegIn);
        // Hands with the palms turned back, and the heels.
        Both(s, Ink, bold * 0.8f, P(15.1f, -10f), P(16.2f, -12f), P(16.5f, -14f), P(15.9f, -15.8f), P(15.3f, -14.2f));
        Both(s, Ink, bold * 0.8f, P(12.9f, -9.8f), P(12.2f, -12f), P(11.7f, -13.4f), P(12.4f, -13.7f), P(13f, -12.6f));
        foreach (float x in new[] { 13.1f, 13.9f, 14.7f }) Both(s, Ink, fine, P(x, -12.6f), P(x + 0.1f, -14.6f), P(x + 0.45f, -16.6f), P(x + 0.8f, -14.8f), P(x + 0.75f, -13.4f));
        Both(s, Ink, bold, P(2.3f, -34.8f), P(2.2f, -36.3f), P(3.4f, -36.8f), P(5f, -36.8f), P(6.6f, -36.6f), P(8.4f, -36.3f), P(8f, -35.4f), P(5.6f, -34.6f));
        Both(s, Ink, fine, P(3.3f, -33.4f), P(3.2f, -35.2f), P(3.7f, -36.2f));
        // Elbows, the hollow of the knees, and the calves.
        Both(s, Ink, fine, P(11.2f, -1.2f), P(11.9f, -1.9f), P(12.7f, -1.6f));
        Both(s, Ink, fine, P(3.2f, -21.9f), P(4.8f, -22.4f), P(6.3f, -21.8f));
        Both(s, Ink, fine, P(4.9f, -23.2f), P(5f, -25.6f), P(4.4f, -28.6f), P(4.2f, -32f));
        Both(s, Ink, fine, P(4.6f, -15.8f), P(4.9f, -18f), P(4.6f, -20.6f));

        // The spine, the shoulder blades and the ribs, which part where the heart is.
        for (int i = 0; i < 17; i++)
        {
            float y = 12.4f - i * 1.05f, wide = 0.55f + 0.035f * i;
            Pen(s, Ink, 0.16f, P(-wide, y), P(-wide * 0.6f, y - 0.36f), P(0f, y - 0.42f), P(wide * 0.6f, y - 0.36f), P(wide, y));
            Pen(s, Thin, 0.12f, P(-0.2f, y - 0.1f), P(0f, y - 0.6f), P(0.2f, y - 0.1f));
        }
        Both(s, Ink, fine, P(6.9f, 8.6f), P(3.6f, 7.7f), P(3.2f, 6.2f), P(5f, 2.6f), P(6.4f, 4.6f), P(7.4f, 8f));
        for (int i = 0; i < 7; i++)
        {
            float y = 8.2f - i * 1.62f, wide = 5.6f + 1.4f * Mathf.Sin((i + 1) * 0.42f);
            foreach (float half in new[] { 0f, 0.5f }) Pen(s, half == 0f ? Ink : Thin, 0.16f, P(0.9f, y - half), P(wide * 0.55f, y + 0.35f - half), P(wide, y - 0.9f - half), P(wide * 0.97f, y - 1.7f - half * 0.5f));
            // On this side they were cut to look inside.
            bool isCut = i > 0 && i < 6;
            foreach (float half in new[] { 0f, 0.5f })
            {
                if (!isCut) Pen(s, half == 0f ? Ink : Thin, 0.16f, P(-0.9f, y - half), P(-wide * 0.55f, y + 0.35f - half), P(-wide, y - 0.9f - half), P(-wide * 0.97f, y - 1.7f - half * 0.5f));
                else Pen(s, Thin, 0.16f, P(-wide - 0.15f, y - 0.55f - half), P(-wide * 1.02f, y - 1.2f - half), P(-wide * 0.97f, y - 1.7f - half * 0.5f));
            }
        }
        HeartLines(s);

        Pen(s, Ink, bold, Lobe);
        Pen(s, Ink, bold, Mirrored(Lobe));
        Both(s, Ink, fine, P(1.1f, -4.4f), P(1.7f, -5f), P(1.4f, -5.6f));
        foreach ((float x, float y) in new[] { (5.6f, -12.4f), (6.1f, -11.8f), (6.5f, -11.1f) }) Both(s, Thin, 0.13f, P(x - 1.4f, y - 0.5f), P(x - 0.5f, y - 0.1f), P(x + 0.4f, y + 0.7f));

        // Light from the left: the shadow lies on the right of everything.
        Hatch(s, Side.Skip(1).Take(5).ToArray(), new[] { P(4f, 0.5f), P(3.6f, -3f), P(4f, -6f), P(6f, -9f), P(7f, -12f) }, 26, 0.3f);
        Hatch(s, Side.Skip(5).ToArray(), LegIn, 44, 0.32f);
        Hatch(s, ArmOut, ArmIn, 34, 0.4f);
        Hatch(s, Mirrored(LegIn), Mirrored(Side.Skip(5).ToArray()), 40, 0.24f);
        Hatch(s, Mirrored(ArmIn), Mirrored(ArmOut), 26, 0.34f);
        Hatch(s, new[] { P(2.8f, 14.4f), P(2.8f, 12.6f), P(4.6f, 10.9f), P(8f, 9.8f) }, new[] { P(0f, 14f), P(0f, 12f), P(2f, 10f), P(5f, 8.4f) }, 16, 0.4f);
        // The ground he stands on.
        for (int i = 0; i < 9; i++) Pen(s, Thin, 0.14f, P(-9f + i * 0.4f, -36.9f - i * 0.16f), P(0f, -37.05f - i * 0.15f), P(10.5f - i * 0.7f, -36.9f - i * 0.16f));
    }

    const float BrainX = 4.1f, BrainY = 3.3f;
    static readonly Vector2 BrainAt = P(0f, 23.4f);
    static Vector2 BrainEdge(float a) => BrainAt + P(Mathf.Cos(a) * BrainX, Mathf.Sin(a) * BrainY) * (1f + 0.035f * Mathf.Sin(a * 9f)) + Vector2.down * (0.7f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, -90f) / 26f, 2f)));

    static void BrainLines(Sculpt s)
    {
        Pen(s, Ink, 0.28f, Enumerable.Range(0, 37).Select(i => BrainEdge(i * Mathf.PI / 18f)).ToArray());
        Pen(s, Ink, 0.24f, P(0.1f, 26.6f), P(-0.12f, 25f), P(0.12f, 23.6f), P(0f, 21.6f));
        // The folds, as they wind.
        Both(s, Ink, 0.17f, P(0.7f, 26f), P(1.5f, 25.2f), P(0.8f, 24.5f), P(1.7f, 24f), P(0.9f, 23.2f), P(1.6f, 22.6f), P(0.8f, 22.1f));
        Both(s, Ink, 0.17f, P(1.7f, 26.1f), P(2.3f, 25.3f), P(1.9f, 24.6f), P(2.8f, 24.3f), P(2.2f, 23.5f), P(2.9f, 23f), P(2.1f, 22.3f));
        Both(s, Ink, 0.15f, P(2.9f, 25.4f), P(3.2f, 24.6f), P(3.7f, 24.2f), P(3.2f, 23.4f), P(3.7f, 22.8f), P(3f, 22f));
        Both(s, Thin, 0.13f, P(0.4f, 21.3f), P(1.3f, 21.6f), P(2.4f, 21.4f));
        Both(s, Thin, 0.13f, P(0.4f, 20.8f), P(1.2f, 21.1f), P(2f, 20.9f));
    }

    static void HeartLines(Sculpt s)
    {
        Pen(s, Ink, 0.28f, HeartLine.Append(HeartLine[0]).ToArray());
        // The great vessels, cut short, and the vein across it.
        Pen(s, Ink, 0.2f, P(-3.9f, 6.4f), P(-4f, 7.8f), P(-3f, 8.6f), P(-1.9f, 8f), P(-1.8f, 6.8f));
        Pen(s, Ink, 0.2f, P(-3.1f, 6.6f), P(-3.1f, 7.4f), P(-2.7f, 7.7f), P(-2.5f, 7f));
        Pen(s, Ink, 0.18f, P(-5.4f, 6.6f), P(-5.9f, 7.7f), P(-5.2f, 7.9f), P(-4.8f, 6.8f));
        Pen(s, Ink, 0.16f, P(-3.7f, 5.8f), P(-3.4f, 4f), P(-4f, 2.2f), P(-4.3f, 0.6f));
        Pen(s, Thin, 0.13f, P(-3.45f, 4.2f), P(-2.4f, 3.6f), P(-2f, 2.6f));
        Pen(s, Thin, 0.13f, P(-3.7f, 3f), P(-5f, 2.8f), P(-5.7f, 3.4f));
        for (int i = 0; i < 6; i++) Pen(s, Thin, 0.12f, P(-1.2f - i * 0.42f, 3.9f - i * 0.62f), P(-1.7f - i * 0.4f, 3.7f - i * 0.5f), P(-2.2f - i * 0.38f, 3.8f - i * 0.45f));
    }

    // ---- What is written on it

    static void Labels(Sculpt s)
    {
        void Words(string words, Vector2 middle, float size, Paint paint)
        {
            var ink = new Ink(words.Length);
            float wide = global::Ink.Wide(words) * size;
            ink.Write(new global::Pen { Lean = 0.12f, Shake = 0.12f, Wide = 0.7f }, words, middle + P(-wide / 2f, global::Ink.LineHigh * size / 2f), size, wide * 1.2f);
            int from = s.Count;
            foreach (Vector3 p in ink.Points) s.Add(On(p, 0.0013f), Vector3.forward, paint);
            for (int i = 0; i < ink.Triangles.Count; i += 3) s.Triangle(from + ink.Triangles[i], from + ink.Triangles[i + 1], from + ink.Triangles[i + 2]);
        }
        // From the part to its name, with a dot where it touches.
        void Names(string word, Vector2 part, Vector2 name)
        {
            Vector2 way = name - part;
            for (int i = 0; i < 14; i++) if (i % 2 == 0) Pen(s, Ink, 0.12f, part + way * (i / 14f), part + way * ((i + 1f) / 14f));
            Words(word, name + P(Mathf.Sign(way.x) * (global::Ink.Wide(word) * 0.115f + 0.7f), 0f), 0.23f, Ink);
        }
        Names("Brain", BrainEdge(0.35f), P(12f, 27f));
        Names("Heart", HeartLine[7], P(-15.6f, 11f));
        Names("Behind", P(-7.6f, -8.4f), P(-15.6f, -17.6f));
        Names("Leg", P(7.6f, -24.6f), P(15f, -26.5f));
        Words("GERALD", P(0f, 36.6f), 0.36f, Ink);
        Words("from behind, before he was spread", P(0f, 33.6f), 0.135f, Thin);
        foreach (float side in Sides) Pen(s, Ink, 0.2f, P(side * 9f, 36.4f), P(side * 12f, 36.9f), P(side * 15f, 36f), P(side * 18f, 36.6f));
        // The frame of the plate.
        foreach (float over in new[] { 0f, 0.7f })
        {
            float x = Wide - 2f - over, y = High - 1.4f - over;
            foreach (float side in Sides)
            {
                Pen(s, over == 0f ? Thin : Pale, 0.14f, P(-x + (side > 0f ? 5.4f : 0f), side * y), P(0f, side * y + 0.05f), P(x, side * y));
                Pen(s, over == 0f ? Thin : Pale, 0.14f, P(side * x, -y), P(side * x + 0.04f, 0f), P(side * x, y - (side < 0f ? 6f : 0f)));
            }
        }
    }

    // ---- The red ink. Its triangles stand in the order in which it flows, so that BodyChart can stop it anywhere.

    // At: a place for how far along and across. Rim is darker, as where a wash dries.
    static void Wash(Sculpt s, Func<float, float, Vector2> at, Func<float, float, float> rim, int rows, int columns, Vector2 source)
    {
        int from = s.Count;
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                float u = r / (float)rows, v = c / (float)columns;
                Vector2 p = at(u, v);
                float dark = Mathf.Clamp01(0.75f * Mathf.Pow(rim(u, v), 7f) + 0.5f * Patches(p * 0.05f, 9f) - 0.1f);
                s.Add(On(p, 0.0007f), Vector3.forward, Red);
                int own = s.Count - 1;
                s.Shade(own, (_, _, c0) => Real.Mix(c0, Deep, dark * 0.7f));
            }
        var all = new List<(float far, int a, int b, int c)>();
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int a = from + r * (columns + 1) + c, b = a + columns + 1;
                foreach ((int i, int j, int k) in new[] { (a, b, b + 1), (a, b + 1, a + 1) })
                {
                    Vector3 middle = (s.Points[i] + s.Points[j] + s.Points[k]) / 3f * 100f;
                    Vector2 p = P(-middle.x, middle.y);
                    // Along the fibres of the paper it runs ahead.
                    all.Add(((p - source).magnitude * (0.6f + 0.8f * Mathf.PerlinNoise(p.x * 0.9f + 50f, p.y * 0.6f + 50f)), i, j, k));
                }
            }
        foreach ((_, int a, int b, int c) in all.OrderBy(t => t.far)) s.Triangle(a, b, c);
    }

    // What was too much runs down: the last thing it does.
    static void Drip(Sculpt s, Vector2 from, float length, float wide) => Wash(s, (u, v) =>
    {
        float much = wide * (u < 0.06f ? 2.2f - 20f * u : u > 0.86f ? 1f + 1.1f * Mathf.Sin((u - 0.86f) / 0.14f * Mathf.PI) : 1f) * (u > 0.97f ? 0.4f : 1f);
        return from + P((v - 0.5f) * much + 0.12f * Mathf.Sin(u * 9f), -u * length);
    }, (u, v) => Mathf.Abs(v * 2f - 1f), 26, 4, from + Vector2.up * 2f);

    // From the middle of a closed line to that line.
    static void Blot(Sculpt s, Vector2 middle, Func<float, Vector2> edge, int rows, int columns, Vector2 source) =>
        Wash(s, (u, v) => Vector2.Lerp(middle, edge(v), u * 1.015f), (u, _) => u, rows, columns, source);

    static Func<float, Vector2> Closed(Vector2[] line)
    {
        Vector3[] smooth = Real.Curve(line.Length * 8, line.Append(line[0]).Select(p => (Vector3)p).ToArray());
        return t =>
        {
            float x = Mathf.Repeat(t, 1f) * (smooth.Length - 1);
            int i = Mathf.Min((int)x, smooth.Length - 2);
            return Vector2.Lerp(smooth[i], smooth[i + 1], x - i);
        };
    }

    static Sculpt Brain()
    {
        var s = new Sculpt();
        Blot(s, BrainAt, t => BrainEdge(t * 2f * Mathf.PI), 16, 60, BrainAt + P(0.8f, 1f));
        Drip(s, P(-2.4f, 20.6f), 5.2f, 0.34f);
        return s;
    }

    static Sculpt Heart()
    {
        var s = new Sculpt();
        Blot(s, P(-3.6f, 3.9f), Closed(HeartLine), 16, 60, P(-3.2f, 5f));
        Drip(s, P(-4.35f, 0.1f), 7.6f, 0.36f);
        Drip(s, P(-3.5f, 0.9f), 3.4f, 0.26f);
        return s;
    }

    static Sculpt Behind()
    {
        var s = new Sculpt();
        foreach (float side in Sides) Blot(s, P(side * 3.9f, -9.9f), Closed(side > 0f ? Lobe : Mirrored(Lobe)), 14, 56, P(side * 3f, -8.6f));
        Drip(s, P(-3.2f, -14.4f), 6.4f, 0.36f);
        return s;
    }

    // The leg on the right, from the fold down.
    static Sculpt Leg()
    {
        var s = new Sculpt();
        Vector2[] outer = Side.Skip(5).ToArray(), inner = LegIn;
        Vector3[] a = Real.Curve(60, outer.Append(P(8.2f, -36.2f)).Select(p => (Vector3)p).ToArray()), b = Real.Curve(60, inner.Append(P(2.6f, -36.5f)).Select(p => (Vector3)p).ToArray());
        Wash(s, (u, v) =>
        {
            int i = Mathf.RoundToInt(u * 60f);
            Vector2 p = Vector2.Lerp(b[i], a[i], v);
            // Below the fold of what sits above it.
            return i == 0 ? P(p.x, Mathf.Lerp(-14.5f, -12.6f, v * v)) : p;
        }, (u, v) => Mathf.Max(Mathf.Abs(v * 2f - 1f), Mathf.Abs(u * 2f - 1f)), 60, 12, P(5.4f, -18f));
        Drip(s, P(3.4f, -30f), 4.2f, 0.3f);
        return s;
    }
}
