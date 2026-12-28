using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// The table with the work that is not finished, and the shelf with the work that is.
public static partial class NurseryModel
{
    const float ShelfLow = 1.2f, RowHigh = 0.045f, FeetX = 2.35f, Between = 0.0325f;
    const int Rows = 7, HalfRow = 21;

    static void Table(Sculpt s)
    {
        const float halfX = 1.02f, halfZ = 0.82f, thick = 0.035f;
        for (int i = 0; i < 9; i++)
        {
            float z0 = -halfZ + 2f * halfZ * i / 9f, z1 = z0 + 2f * halfZ / 9f, high = TableHigh + R(-0.0012f, 0f);
            // Rounded edges, because a gap between two boards is a ditch when you are small.
            s.Box(TableWood.Times(R(0.82f, 1.12f)), V(R(-0.004f, 0.004f), high - thick / 2f, (z0 + z1) / 2f), V(halfX, thick / 2f, (z1 - z0) / 2f - 0.0008f), 0.0035f);
        }
        Block(s, Gap, -halfX + 0.02f, halfX - 0.02f, TableHigh - 0.03f, TableHigh - 0.012f, -halfZ + 0.02f, halfZ - 0.02f);
        foreach (float x in Sides)
        {
            Block(s, Dark, x * 0.9f - 0.012f, x * 0.9f + 0.012f, TableHigh - 0.14f, TableHigh - thick, -0.7f, 0.7f);
            foreach (float z in Sides) s.Lathe(Dark, V(x * 0.9f, 0f, z * 0.7f), Vector3.up, 14, H(0.03f, 0f), H(0.042f, 0.04f), H(0.028f, 0.09f), H(0.026f, 0.2f), H(0.045f, 0.33f), H(0.03f, 0.45f), H(0.045f, 0.5f), H(0.045f, TableHigh - thick));
        }
        foreach (float z in Sides) Block(s, Dark, -0.9f, 0.9f, TableHigh - 0.14f, TableHigh - thick, z * 0.7f - 0.012f, z * 0.7f + 0.012f);
        var top = new WallFace(V(0f, TableHigh, 0f), Vector3.right, Vector3.forward, Vector3.up);
        // Paint, ink, rings of cups, and cuts beside the place where he works.
        (string color, float x, float z, float size)[] stains = { ("#3a1210", 0.72f, -0.62f, 0.035f), ("#1a2230", -0.8f, 0.44f, 0.03f), ("#1b120c", 0.66f, 0.62f, 0.05f), ("#5b5442", -0.66f, -0.7f, 0.028f), ("#3a1210", 0.63f, -0.52f, 0.012f), ("#3a1210", 0.68f, -0.48f, 0.007f) };
        foreach (var stain in stains) Filth.Stain(s, Paint.Of(stain.color, 0.35f), top, stain.x, stain.z, 0.0004f, stain.size, stain.size * 0.8f);
        for (int i = 0; i < 26; i++)
        {
            Vector3 a = V(R(-0.5f, 0.85f), TableHigh + 0.0002f, R(-0.8f, -0.62f)), b = a + V(R(-0.07f, 0.07f), 0f, R(-0.02f, 0.02f));
            Lean.Stroke(s, Gap, a, b, Vector3.up, 0.0009f);
        }
        // Crumbs of dust, as large as shoes.
        for (int i = 0; i < 60; i++)
        {
            float x = R(-0.98f, 0.98f), z = R(-0.78f, 0.78f), size = R(0.0008f, 0.0035f);
            if (Mathf.Abs(x) < 0.58f && z > -0.61f && z < 0.54f) continue;
            s.Lathe(Cotton.Times(R(0.4f, 1f)), V(x, TableHigh, z), V(R(-0.5f, 0.5f), 1f, R(-0.5f, 0.5f)), 5, H(size, 0f), H(size * 0.8f, size), H(0f, size * 1.5f));
        }
        Crayons(s);
        Scissors(s);
    }

    static void Crayons(Sculpt s)
    {
        (string color, float x, float z, float yaw, float length)[] all =
        {
            ("#7a2320", -0.70f, -0.36f, 24f, 0.088f), ("#2f4a6a", -0.77f, -0.22f, -62f, 0.09f), ("#8a7a2c", -0.68f, -0.12f, 80f, 0.05f), ("#2f5236", -0.86f, -0.05f, 12f, 0.082f), ("#4a2c52", -0.72f, 0.05f, -31f, 0.07f), ("#15120f", -0.64f, -0.48f, 100f, 0.036f), ("#8c4a22", -0.89f, -0.4f, 145f, 0.09f),
        };
        foreach (var crayon in all)
        {
            Paint wax = Paint.Of(crayon.color, 0.32f), paper = wax.Times(0.72f), ink = Paint.Of("#15120f", 0.1f);
            Vector3 way = Quaternion.Euler(0f, crayon.yaw, 0f) * Vector3.right, at = V(crayon.x, TableHigh + 0.0056f, crayon.z);
            float end = crayon.length;
            s.Lathe(wax, at, way, 14, H(0f, 0f), H(0.0046f, 0.0003f), H(0.005f, 0.001f), H(0.005f, 0.006f));
            s.Lathe(paper, at, way, 14, H(0.0052f, 0.006f), H(0.0055f, 0.0062f), H(0.0055f, end - 0.012f), H(0.0051f, end - 0.0117f));
            foreach (float band in new[] { 0.011f, end - 0.018f }) s.Lathe(ink, at, way, 14, H(0.0056f, band), H(0.0057f, band + 0.0002f), H(0.0057f, band + 0.0016f), H(0.0056f, band + 0.0018f));
            s.Lathe(wax, at, way, 14, H(0.005f, end - 0.012f), H(0.005f, end - 0.009f), H(0.0043f, end - 0.0085f), H(0.0022f, end - 0.0008f), H(0f, end));
        }
        // The box they came out of, on its side.
        int from = s.Count;
        Paint card = Paint.Of("#77632f", 0.08f);
        foreach (float y in new[] { 0f, 0.021f }) Block(s, card, -0.045f, 0.045f, y, y + 0.0008f, -0.03f, 0.03f);
        foreach (float z in Sides) Block(s, card, -0.045f, 0.045f, 0f, 0.0215f, z * 0.03f - 0.0004f, z * 0.03f + 0.0004f);
        Block(s, card, -0.0454f, -0.0446f, 0f, 0.0215f, -0.03f, 0.03f);
        s.Prism(card, V(0.045f, 0.0215f, 0f), H(0.0004f, 0.03f), V(0.058f, 0.034f, 0f), H(0.0004f, 0.028f));
        Block(s, Red, -0.036f, 0.03f, 0.0218f, 0.0221f, -0.022f, 0.022f);
        for (int i = 0; i < 3; i++) s.Lathe(Paint.Of(new[] { "#7a2320", "#2f5236", "#8a7a2c" }[i], 0.3f), V(-0.02f, 0.0065f, -0.018f + i * 0.0125f), Vector3.right, 12, H(0.005f, 0f), H(0.005f, 0.06f), H(0.0022f, 0.069f), H(0f, 0.07f));
        s.Move(from, V(-0.87f, TableHigh, 0.21f), Quaternion.Euler(0f, 28f, 0f), 1f);
    }

    // Open. Long enough to lie along two rooms.
    static void Scissors(Sculpt s)
    {
        int from = s.Count;
        foreach (float side in Sides)
        {
            Quaternion open = Quaternion.Euler(0f, side * 11f, 0f);
            float y = side > 0f ? 0.0032f : 0.0008f;
            Vector3 P(float x, float high, float z) => open * V(x, y + high, z);
            Vector3 a = P(0.004f, 0f, side * -0.006f), b = P(0.004f, 0f, side * 0.007f), tip = P(0.112f, 0f, side * -0.004f), c = P(0.08f, 0f, side * 0.005f), up = Vector3.up * 0.0022f;
            Flat(s, Steel, Vector3.up, a + up, tip + up, c + up, b + up);
            Flat(s, Steel.Times(1.3f), -(open * V(0f, 0f, side)), a, tip, tip + up, a + up);
            Flat(s, Steel.Times(0.7f), open * V(0f, 0f, side), b, c, c + up, b + up);
            Flat(s, Steel.Times(0.7f), open * V(0.4f, 0f, side), c, tip, tip + up, c + up);
            s.Tube(Iron, 0.0034f, 8, P(0.006f, 0.002f, 0f), P(-0.02f, 0.002f, side * -0.004f), P(-0.045f, 0.002f, side * -0.012f));
            var ring = Enumerable.Range(0, 19).Select(i => P(-0.066f + 0.023f * Mathf.Cos(i * Mathf.PI / 9f), 0.002f, side * -0.018f + 0.0165f * Mathf.Sin(i * Mathf.PI / 9f))).ToArray();
            s.Tube(Iron, 0.0038f, 7, ring);
        }
        s.Lathe(Brass, V(0f, 0.005f, 0f), Vector3.up, 12, H(0.0052f, 0f), H(0.0052f, 0.0012f), H(0.003f, 0.0024f), H(0f, 0.0026f));
        Lean.Stroke(s, Gap, V(-0.0035f, 0.0078f, 0.001f), V(0.0035f, 0.0078f, -0.001f), Vector3.up, 0.0009f);
        s.Move(from, V(-0.18f, TableHigh, -0.705f), Quaternion.Euler(0f, 9f, 0f), 1f);
    }

    static void Sewing(Sculpt s)
    {
        void Spool(Vector3 at, Vector3 axis, string color, float full)
        {
            s.Lathe(TableWood.Times(1.4f), at, axis, 18, H(0f, 0f), H(0.0125f, 0f), H(0.0135f, 0.0015f), H(0.0125f, 0.0035f), H(0.0055f, 0.0065f));
            s.Lathe(TableWood.Times(1.4f), at, axis, 18, H(0.0055f, 0.0305f), H(0.0125f, 0.0335f), H(0.0135f, 0.0355f), H(0.0125f, 0.037f), H(0.0035f, 0.037f), H(0.0035f, 0.03f));
            var turns = new List<Vector2>();
            for (int i = 0; i <= 26; i++) turns.Add(H(full + (i % 2 == 0 ? 0f : 0.0006f), 0.0062f + i * 0.00095f));
            s.Lathe(Paint.Of(color, 0.12f), at, axis, 16, turns.ToArray());
        }
        Spool(V(0.66f, TableHigh, -0.3f), Vector3.up, "#5e1f1c", 0.0105f);
        Spool(V(0.705f, TableHigh, -0.275f), Vector3.up, "#1b1a1d", 0.009f);
        Spool(V(0.76f, TableHigh + 0.0135f, -0.43f), V(0.8f, 0f, 0.6f), "#8c8468", 0.0095f);
        // From the reel, over the edge of the board and through the eye of the needle.
        Vector3 from = V(0.776f, TableHigh + 0.022f, -0.4f), eye = V(0.655f, TableHigh + 0.0016f, -0.565f);
        var thread = new List<Vector3> { from, V(0.80f, TableHigh + 0.009f, -0.41f), V(0.84f, TableHigh + 0.0008f, -0.46f), V(0.83f, TableHigh + 0.0008f, -0.54f), V(0.76f, TableHigh + 0.0008f, -0.55f), V(0.735f, TableHigh + 0.0008f, -0.5f), V(0.70f, TableHigh + 0.0008f, -0.49f), V(0.675f, TableHigh + 0.0008f, -0.53f), eye, V(0.645f, TableHigh + 0.0008f, -0.585f), V(0.62f, TableHigh + 0.0008f, -0.59f) };
        Lean.Cord(s, Linen.Times(1.2f), Smooth(thread, 4), _ => 0.00055f, 5);
        void Needle(Vector3 hole, float yaw, float length)
        {
            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right, side = Vector3.Cross(Vector3.up, way);
            foreach (float x in Sides) s.Tube(Steel, 0.0004f, 5, hole - way * 0.0032f, hole + side * (x * 0.0009f), hole + way * 0.0032f);
            s.Tube(Steel, new[] { hole + way * 0.003f, hole + way * (length * 0.4f), hole + way * (length * 0.75f), hole + way * length }, t => Mathf.Lerp(0.0009f, 0.00012f, Mathf.Clamp01(t * 1.4f - 0.4f)), 7);
            s.Lathe(Steel, hole - way * 0.003f, -way, 7, H(0.0009f, 0f), H(0f, 0.0009f));
        }
        Needle(eye, 18f, 0.055f);
        Needle(V(0.9f, TableHigh + 0.0012f, -0.52f), 74f, 0.042f);
        // A cushion like a heart, with pins. Somebody has practised on it.
        Vector3 heart = V(0.80f, TableHigh + 0.017f, -0.2f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            s.Box(Red.Times(i % 2 == 0 ? 1f : 0.85f), heart + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.015f, V(0.019f, 0.0165f, 0.013f), 0.0125f, Quaternion.Euler(0f, -i * 45f, 0f));
        }
        for (int i = 0; i < 11; i++)
        {
            Vector3 way = V(R(-0.7f, 0.7f), 1f, R(-0.7f, 0.7f)).normalized, foot = heart + V(way.x * 0.022f, 0.012f, way.z * 0.022f);
            s.Tube(Steel, 0.00035f, 4, foot, foot + way * 0.022f);
            s.Lathe(i % 3 == 0 ? Teeth : i % 3 == 1 ? Red.Times(1.6f) : Iron, foot + way * 0.021f, way, 8, H(0f, 0f), H(0.0017f, 0.0008f), H(0.0021f, 0.0019f), H(0.0014f, 0.0034f), H(0f, 0.004f));
        }
        Vector3 thimble = V(0.87f, TableHigh, -0.34f);
        s.Lathe(Steel.Times(0.9f), thimble, Vector3.up, 16, H(0.0098f, 0f), H(0.0098f, 0.0016f), H(0.0088f, 0.002f), H(0.0078f, 0.014f), H(0.0062f, 0.0185f), H(0.003f, 0.0203f), H(0f, 0.0206f));
        // Buttons, two of each: they are for eyes.
        for (int i = 0; i < 10; i++)
        {
            Vector3 at = V(0.9f + 0.032f * (i % 2) + R(-0.006f, 0.006f), TableHigh, -0.18f + i / 2 * 0.042f + R(-0.006f, 0.006f));
            Paint paint = Paint.Of(new[] { "#1a1817", "#5a4a30", "#6a2420", "#8a8574", "#24303c" }[i / 2], 0.5f);
            s.Lathe(paint, at, Vector3.up, 18, H(0.0082f, 0f), H(0.0088f, 0.0008f), H(0.0086f, 0.0022f), H(0.0068f, 0.0024f), H(0.0062f, 0.0016f), H(0f, 0.0016f));
            foreach (float x in Sides) foreach (float z in Sides) s.Lathe(Void, at + V(x * 0.0017f, 0.0017f, z * 0.0017f), Vector3.up, 7, H(0.0009f, 0f), H(0f, 0.0001f));
        }
        // A tape to measure how tall somebody is.
        var tape = Smooth(new List<Vector3> { V(0.97f, TableHigh + 0.0006f, 0.1f), V(0.86f, TableHigh + 0.0006f, 0.13f), V(0.78f, TableHigh + 0.006f, 0.08f), V(0.70f, TableHigh + 0.0006f, 0.12f), V(0.64f, TableHigh + 0.0006f, 0.2f), V(0.65f, TableHigh + 0.012f, 0.27f), V(0.72f, TableHigh + 0.0006f, 0.32f) }, 6);
        Paint yellow = Paint.Of("#8f7f45", 0.1f);
        for (int i = 0; i < tape.Count - 1; i++)
        {
            Vector3 across = Vector3.Cross(Vector3.up, tape[i + 1] - tape[i]).normalized * 0.0075f, last = i == 0 ? across : Vector3.Cross(Vector3.up, tape[i] - tape[i - 1]).normalized * 0.0075f;
            Flat(s, yellow, Vector3.up, tape[i] - last, tape[i] + last, tape[i + 1] + across, tape[i + 1] - across);
            Lean.Stroke(s, Gap, tape[i] - last + Vector3.up * 0.0003f, tape[i] - last * (i % 3 == 0 ? -0.1f : 0.4f) + Vector3.up * 0.0003f, Vector3.up, 0.0007f);
        }
    }

    static List<Vector3> Smooth(List<Vector3> path, int steps)
    {
        var all = new List<Vector3>();
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Count - 1, i + 2)];
            for (int k = 0; k < steps; k++)
            {
                float t = k / (float)steps;
                all.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
            }
        }
        all.Add(path[path.Count - 1]);
        return all;
    }

    // A child drew the castle, and who is in it. One of the five has been scratched out.
    static void Drawing(Sculpt s)
    {
        int from = s.Count;
        Paint sheet = Paint.Of("#a39a82", 0.05f);
        s.Sheet(sheet, (r, c) =>
        {
            float curl = 0.02f * Mathf.Pow(Mathf.Clamp01(r + c - 1.35f) / 0.65f, 2f) + 0.0004f;
            return (V(-0.1f + 0.2f * c, curl, -0.07f + 0.14f * r), V(-curl * 9f, 1f, -curl * 9f).normalized);
        }, 9, 11);
        void Line(string color, params float[] points)
        {
            Paint wax = Paint.Of(color, 0.2f);
            for (int i = 0; i + 3 < points.Length; i += 2) Lean.Stroke(s, wax, V(points[i], 0.0009f, points[i + 1]), V(points[i + 2], 0.0009f, points[i + 3]), Vector3.up, R(0.0016f, 0.0026f));
        }
        const string black = "#1d1a18", red = "#7a2320", blue = "#2f4a6a", green = "#2f5236";
        Line(black, -0.05f, -0.005f, -0.05f, 0.03f, -0.035f, 0.045f, -0.02f, 0.03f, -0.02f, -0.004f);
        Line(black, -0.02f, 0.02f, 0.02f, 0.021f, 0.02f, -0.005f);
        Line(black, 0.02f, 0.03f, 0.034f, 0.046f, 0.05f, 0.029f, 0.049f, -0.005f);
        Line(red, -0.05f, 0.03f, -0.02f, 0.031f);
        Line(red, 0.02f, 0.03f, 0.05f, 0.03f);
        Line(green, -0.09f, -0.006f, -0.03f, -0.004f, 0.03f, -0.007f, 0.08f, -0.005f);
        string[] colors = { red, blue, green, black };
        for (int i = 0; i < 4; i++)
        {
            float x = -0.06f + i * 0.03f, z = -0.035f;
            var head = Enumerable.Range(0, 9).SelectMany(k => new[] { x + 0.005f * Mathf.Cos(k * Mathf.PI / 4f), z + 0.012f + 0.005f * Mathf.Sin(k * Mathf.PI / 4f) }).ToArray();
            Line(colors[i], head);
            Line(colors[i], x, z + 0.007f, x + 0.001f, z - 0.008f, x - 0.005f, z - 0.02f);
            Line(colors[i], x + 0.001f, z - 0.008f, x + 0.006f, z - 0.02f);
            Line(colors[i], x - 0.008f, z + 0.001f, x, z + 0.003f, x + 0.008f, z + 0.002f);
        }
        // The largest one holds the others by the hand.
        Line(black, 0.075f, 0.03f, 0.075f, -0.02f, 0.066f, -0.055f);
        Line(black, 0.075f, -0.02f, 0.084f, -0.055f);
        Line(black, 0.075f, 0.012f, 0.05f, -0.03f, 0.038f, -0.034f);
        Line(black, Enumerable.Range(0, 13).SelectMany(k => new[] { 0.075f + 0.011f * Mathf.Cos(k * Mathf.PI / 6f), 0.042f + 0.013f * Mathf.Sin(k * Mathf.PI / 6f) }).ToArray());
        Line(red, 0.068f, 0.039f, 0.075f, 0.034f, 0.083f, 0.04f);
        Line(red, Enumerable.Range(0, 12).SelectMany(k => new[] { -0.042f + 0.024f * (k % 2) + R(-0.002f, 0.002f), -0.055f + k * 0.0036f }).ToArray());
        s.Move(from, V(-0.76f, TableHigh, 0.56f), Quaternion.Euler(0f, 17f, 0f), 1f);
    }

    static void Teacup(Sculpt s)
    {
        Vector3 at = V(0.79f, TableHigh, 0.56f);
        s.Lathe(China, at, Vector3.up, 32, H(0f, 0.001f), H(0.026f, 0f), H(0.028f, 0.003f), H(0.05f, 0.007f), H(0.068f, 0.0155f), H(0.0685f, 0.017f), H(0.066f, 0.0168f), H(0.05f, 0.0095f), H(0.024f, 0.0065f), H(0f, 0.0065f));
        s.Lathe(China, at + Vector3.up * 0.006f, Vector3.up, 32, H(0.02f, 0f), H(0.021f, 0.004f), H(0.018f, 0.006f), H(0.031f, 0.02f), H(0.038f, 0.043f), H(0.0412f, 0.057f), H(0.0405f, 0.0578f), H(0.039f, 0.057f), H(0.0362f, 0.045f));
        s.Lathe(Paint.Of("#2a120a", 0.75f), at + Vector3.up * 0.05f, Vector3.up, 32, H(0.0368f, 0f), H(0f, 0.0001f));
        foreach (float high in new[] { 0.0245f, 0.054f }) s.Lathe(Red, at + Vector3.up * (high + 0.006f), Vector3.up, 32, high < 0.03f ? new[] { H(0.0328f, 0f), H(0.0341f, 0.0016f) } : new[] { H(0.0408f, 0f), H(0.0414f, 0.0012f) });
        s.Tube(China, 0.0034f, 9, Smooth(new List<Vector3> { at + V(0.036f, 0.052f, 0f), at + V(0.056f, 0.055f, 0f), at + V(0.061f, 0.04f, 0f), at + V(0.05f, 0.026f, 0f), at + V(0.032f, 0.0235f, 0f) }, 4).ToArray());
        // A crack, a chip and the mark of a mouth that is much too wide.
        for (int i = 0; i < 5; i++)
        {
            float a = -1.75f + 0.05f * Mathf.Sin(i * 2.6f), b = -1.75f + 0.05f * Mathf.Sin((i + 1) * 2.6f), low = 0.03f + i * 0.0058f;
            Vector3 On(float angle, float high) => at + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (Mathf.Lerp(0.0308f, 0.0413f, (high - 0.026f) / 0.037f) + 0.0006f) + Vector3.up * high;
            Lean.Stroke(s, Gap, On(a, low), On(b, low + 0.0058f), V(Mathf.Cos(a), 0f, Mathf.Sin(a)), 0.0006f);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = -2.7f + i * 0.09f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Box(Red.Times(0.8f), at + way * 0.0412f + Vector3.up * (0.0565f + 0.002f * Mathf.Sin(i * Mathf.PI / 8f)), V(0.0015f, 0.0035f, 0.0006f), 0.0005f, Quaternion.LookRotation(way), 1);
        }
        s.Tube(Steel, new[] { at + V(-0.03f, 0.012f, -0.06f), at + V(-0.045f, 0.018f, 0f), at + V(-0.05f, 0.0185f, 0.05f) }, t => 0.0014f + 0.0012f * t, 7);
        s.Box(Steel, at + V(-0.028f, 0.0105f, -0.075f), V(0.0105f, 0.0016f, 0.0165f), 0.0015f, Quaternion.Euler(-9f, 12f, 0f));
    }

    // Sits against the teacup. One button, and the other half still open.
    static void RagDoll(Sculpt s)
    {
        int from = s.Count;
        Paint skin = Paint.Of("#8d7a60", 0.04f).With(Pattern.Cloth, "#6b5a44", 0.05f), dress = Paint.Of("#4b2a2c", 0.04f).With(Pattern.Cloth, "#33191b", 0.05f);
        var body = new Volume();
        body.Limb(V(0f, 0.026f, 0f), V(0f, 0.085f, -0.004f), 0.03f, 0.021f, 0.012f);
        body.Skin(s, dress, 0.0064f);
        var rest = new Volume();
        rest.Ball(V(0.004f, 0.13f, 0f), V(0.034f, 0.033f, 0.029f)).Limb(V(0f, 0.09f, -0.004f), V(0.003f, 0.105f, 0f), 0.01f, 0.01f, 0.004f);
        foreach (float x in Sides) rest.Limb(V(x * 0.018f, 0.014f, -0.015f), V(x * 0.036f, 0.012f, -0.105f), 0.0125f, 0.0105f, 0.006f).Limb(V(x * 0.036f, 0.012f, -0.105f), V(x * 0.037f, 0.026f, -0.112f), 0.0105f, 0.009f, 0.006f);
        rest.Limb(V(-0.022f, 0.08f, -0.004f), V(-0.06f, 0.03f, -0.022f), 0.0095f, 0.0085f, 0.006f);
        rest.Skin(s, skin, 0.0064f);
        // Where the other arm has to come there is only cotton.
        for (int i = 0; i < 9; i++) s.Lathe(Cotton.Times(R(0.8f, 1.15f)), V(0.026f + R(0f, 0.012f), 0.076f + R(-0.008f, 0.01f), -0.004f + R(-0.01f, 0.01f)), V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)), 6, H(0f, -0.007f), H(0.006f, -0.003f), H(0.0068f, 0.002f), H(0f, 0.007f));
        Vector3 eye = V(-0.0105f, 0.137f, -0.0268f), hole = V(0.0165f, 0.1365f, -0.0272f);
        s.Lathe(Paint.Of("#0d0c0c", 0.6f), eye, V(-0.2f, 0.12f, -1f), 14, H(0.0066f, 0f), H(0.007f, 0.0012f), H(0.0055f, 0.0024f), H(0f, 0.002f));
        foreach (float x in Sides) Lean.Stroke(s, Teeth, eye + V(-0.003f, x * 0.003f, -0.0028f), eye + V(0.003f, -x * 0.003f, -0.0028f), V(-0.2f, 0.12f, -1f), 0.0008f);
        foreach (float x in Sides) Lean.Stroke(s, Red.Times(0.5f), hole + V(-0.005f, x * 0.005f, -0.0012f), hole + V(0.005f, -x * 0.005f, -0.0012f), V(0.3f, 0.12f, -1f), 0.0011f);
        s.Tube(Red, 0.0005f, 4, Smooth(new List<Vector3> { hole, hole + V(0.004f, -0.014f, -0.004f), hole + V(0.007f, -0.04f, -0.012f), hole + V(0.012f, -0.075f, -0.02f), hole + V(0.03f, -0.122f, -0.03f) }, 3).ToArray());
        // A mouth of stitches, from ear to ear.
        for (int i = 0; i < 11; i++)
        {
            float a = -1.05f + i * 0.21f;
            Vector3 at = V(0.004f + 0.031f * Mathf.Sin(a), 0.1175f + 0.007f * a * a, -0.0265f * Mathf.Cos(a) - 0.0015f), way = V(Mathf.Sin(a), -0.35f, -Mathf.Cos(a));
            Lean.Stroke(s, Gap, at - Vector3.up * 0.0032f, at + Vector3.up * 0.0032f, way, 0.0009f);
        }
        // Wool for hair, on one side only.
        for (int i = 0; i < 16; i++)
        {
            float a = -2.9f + i * 0.13f;
            Vector3 root = V(0.004f + 0.012f * Mathf.Cos(a), 0.161f, 0.004f + 0.012f * Mathf.Sin(a)), side = V(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.6f + 0.35f);
            s.Tube(Dark, 0.0022f, 5, root, root + side * 0.024f - Vector3.up * 0.007f, root + side * 0.03f - Vector3.up * 0.035f, root + side * 0.034f - Vector3.up * R(0.05f, 0.075f));
        }
        for (int i = 0; i < 7; i++) Lean.Stroke(s, Cotton, V(-0.006f, 0.04f + i * 0.007f, -0.0305f + i * 0.0014f), V(0.006f, 0.043f + i * 0.007f, -0.0305f + i * 0.0014f), Vector3.back, 0.0011f);
        s.Move(from, V(0.69f, TableHigh, 0.6f), Quaternion.Euler(-9f, 28f, 0f), 1f);
    }

    // They are as large as you are. Whoever lies here still has to get a head, or an arm, or a name.
    static Mesh HalfDolls()
    {
        var pile = new MeshPile();
        Vector3[] at = { V(0.70f, 0f, -0.645f), V(0.735f, 0f, -0.66f), V(0.775f, 0f, -0.645f), V(0.63f, 0f, -0.42f) };
        for (int i = 0; i < 4; i++)
        {
            (Mesh body, Mesh head, Vector3 neck) = TripMeshes.OfFriend(TripMeshes.Friends[i], TripMeshes.Stiff, person => TripMeshes.Apart(person, "Half " + i, 2, c => Color.Lerp(c, Color.gray * 0.35f, 0.35f)));
            Quaternion lies = Quaternion.Euler(-90f, 12f * i - 20f, 0f);
            pile.Add(body, 0, Matrix4x4.TRS(at[i] + Vector3.up * (TableHigh + 0.0022f), lies, Vector3.one / Scale));
            // The heads stand in a row and look at the bodies.
            pile.Add(head, 0, Matrix4x4.TRS(V(0.69f + i * 0.021f, TableHigh + 0.0008f + 0.12f / Scale, -0.708f), Quaternion.Euler(0f, 10f * i - 12f, 0f), Vector3.one / Scale));
        }
        return pile.ToMesh("Half dolls");
    }

    // ---- The shelf

    static float RowAt(int row) => ShelfLow + RowHigh * row;

    static void Planks(Sculpt s)
    {
        const float half = 0.72f, front = 2.325f, back = 2.45f;
        Paint dust = Paint.Of("#6a6152", 0.02f);
        for (int row = 0; row <= Rows; row++)
        {
            float y = RowAt(row);
            s.Box(Shelfwood.Times(R(0.85f, 1.15f)), V((front + back) / 2f, y - 0.001f, 0f), V((back - front) / 2f, 0.003f, half), 0.0008f, null, 1);
            // Dust lies where no feet are.
            if (row < Rows) Flat(s, dust.Times(0.55f), Vector3.up, V(2.336f, y + 0.0021f, -half + 0.01f), V(back, y + 0.0021f, -half + 0.01f), V(back, y + 0.0021f, half - 0.01f), V(2.336f, y + 0.0021f, half - 0.01f));
        }
        Block(s, Shelfwood.Times(0.6f), back, HalfX, ShelfLow - 0.02f, RowAt(Rows) + 0.05f, -half, half);
        foreach (float z in Sides) s.Box(Shelfwood, V(2.4f, ShelfLow + 0.16f, z * (half + 0.006f)), V(0.08f, 0.185f, 0.008f), 0.002f, null, 1);
        s.Box(Shelfwood.Times(1.2f), V(2.36f, RowAt(Rows) + 0.0175f, 0f), V(0.034f, 0.0165f, half + 0.014f), 0.003f, null, 1);
        // Uprights, or it would sag.
        foreach (float z in new[] { -0.3575f, 0.3575f }) Block(s, Shelfwood, 2.39f, back, ShelfLow, RowAt(Rows), z - 0.002f, z + 0.002f);
        for (int row = 0; row < Rows; row++)
            for (int i = -HalfRow; i <= HalfRow; i++)
            {
                if (row == 3 && i == 0 || Own(V(row, i, 0f), 5) < 0.06f) continue;
                Plate(s, V(front - 0.0004f, RowAt(row) - 0.001f, i * Between), 0.0062f, 0.0021f);
            }
        foreach (float z in Sides) Filth.Cobweb(s, V(2.334f, RowAt(5) + 0.02f, z * 0.69f), V(2.33f, RowAt(6), z * 0.712f), V(2.33f, RowAt(5) + 0.04f, z * 0.62f), V(2.33f, RowAt(5) + 0.003f, z * 0.66f), V(2.34f, RowAt(5) + 0.003f, z * 0.71f));
    }

    // Faces -x.
    static void Plate(Sculpt s, Vector3 middle, float half, float high)
    {
        Block(s, Brass, middle.x - 0.0006f, middle.x + 0.001f, middle.y - high, middle.y + high, middle.z - half, middle.z + half);
        foreach (float z in Sides) s.Lathe(Iron, middle + V(-0.0006f, 0f, z * (half - 0.0012f)), Vector3.left, 6, H(0.0005f, 0f), H(0f, 0.0003f));
    }

    // Two feet in the dust: somebody has stood here already.
    static void CleanFeet(Sculpt s)
    {
        foreach (float z in Sides)
        {
            var rim = Enumerable.Range(0, 12).Select(i => V(-0.0004f + 0.0024f * Mathf.Cos(i * Mathf.PI / 6f), 0.0002f, z * 0.0019f + (0.0009f + 0.0002f * Mathf.Cos(i * Mathf.PI / 6f)) * Mathf.Sin(i * Mathf.PI / 6f))).ToArray();
            Flat(s, Shelfwood.Times(0.55f), Vector3.up, rim);
        }
        s.Tube(Brass, 0.00022f, 5, V(0.005f, 0f, 0f), V(0.005f, 0.0155f, 0f), V(0.0036f, 0.016f, 0f));
        s.Tube(Brass, 0.00022f, 5, Enumerable.Range(0, 11).Select(i => V(0.0036f * Mathf.Cos((i - 5f) * 0.44f), 0.016f, 0.0036f * Mathf.Sin((i - 5f) * 0.44f))).ToArray());
    }

    // Everybody twice: once as they were, once as they have become. Any head can stand on any body.
    static void Dolls(DollShelf shelf)
    {
        Color Dusty(Color c) => Color.Lerp(c, new Color(0.16f, 0.14f, 0.11f), 0.3f);
        Color Grey(Color c) => Color.Lerp(Color.white * (c.grayscale * 0.8f), new Color(0.11f, 0.1f, 0.08f), 0.35f);
        var bodies = new List<Mesh>();
        var heads = new List<Mesh>();
        var necks = new List<Vector3>();
        string file = $"{Model.Folder}/{Name} dolls.asset";
        AssetDatabase.DeleteAsset(file);
        foreach (Func<Color, Color> faded in new Func<Color, Color>[] { Dusty, Grey })
            foreach (string friend in TripMeshes.Friends)
            {
                (Mesh body, Mesh head, Vector3 neck) = TripMeshes.OfFriend(friend, TripMeshes.Stiff, person => TripMeshes.Apart(person, "Doll", 1, faded));
                bodies.Add(body);
                heads.Add(head);
                necks.Add(neck);
            }
        // So that they are never quite lost in the dark.
        foreach (Mesh mesh in bodies.Concat(heads)) mesh.SetUVs(0, DollMesh.Channel(mesh, 0).ConvertAll(v => new Vector4(v.x, v.y, Mathf.Max(v.z, 0.35f), v.w)));
        AssetDatabase.CreateAsset(bodies[0], file);
        foreach (Mesh mesh in bodies.Skip(1).Concat(heads)) AssetDatabase.AddObjectToAsset(mesh, file);

        var dolls = new List<DollShelf.Doll>();
        for (int row = 0; row < Rows; row++)
            for (int i = -HalfRow; i <= HalfRow; i++)
            {
                if (row == 3 && i == 0) continue;
                Vector3 key = V(row, i, 1f);
                // The ones beside the empty place are not old yet.
                bool isNear = row == 3 && Mathf.Abs(i) <= 2;
                int friend = isNear ? i + 2 - (i > 0 ? 1 : 0) : Mathf.FloorToInt(Own(key, 1) * 8f), head = isNear || Own(key, 2) < 0.6f ? friend : Mathf.FloorToInt(Own(key, 3) * 8f);
                float odd = isNear ? 1f : Own(key, 4), size = 1f / Scale * (isNear ? 1f : Mathf.Lerp(0.86f, 1.06f, Own(key, 5)));
                bool hasFallen = odd < 0.02f;
                dolls.Add(new DollShelf.Doll
                {
                    Body = friend, Head = !hasFallen && odd < 0.045f ? -1 : head, Size = size, At = V(FeetX + (hasFallen ? 0.012f : 0.003f * (Own(key, 6) - 0.5f)), RowAt(row) + (hasFallen ? 0.0055f : 0.0021f), i * Between),
                    Turn = hasFallen ? V(0f, 0f, 82f) : V(-3f * Own(key, 7), -90f + (isNear ? 0f : 26f * (Own(key, 8) - 0.5f)), 5f * (Own(key, 9) - 0.5f)), Starts = Own(key, 10) < 0.08f ? 70f : Mathf.Lerp(9f, 34f, Own(key, 11)),
                });
            }
        (shelf.Clay, shelf.Bodies, shelf.Heads, shelf.Necks, shelf.Dolls) = (Model.Clay(), bodies.ToArray(), heads.ToArray(), necks.ToArray(), dolls.ToArray());
        shelf.Bounds = new Bounds(V(FeetX, ShelfLow + 0.16f, 0f), V(0.2f, 0.45f, 1.6f));
    }
}
