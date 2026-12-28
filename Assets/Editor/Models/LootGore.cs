using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;

// Loot of which something was once part of somebody. Drawn ten times as large, in decimetres.
public static class LootGore
{
    public static readonly string[] Names = { "Pen through an eye", "Watching book", "Skull goblet", "Served hand", "Iron mask", "Ring finger" };
    public const float Small = 0.1f;

    public static readonly Paint
        Shine = Paint.Of("#8b8780", 0.62f, 0.6f).With(Pattern.Metal, "#2b2622", 9f), Gilt = Paint.Of("#96702a", 0.6f, 0.55f).With(Pattern.Metal, "#33200c", 7f), Rust = Paint.Of("#4a4442", 0.35f, 0.4f).With(Pattern.Metal, "#4f2813", 6f),
        White = Paint.Of("#cfc5ad", 0.94f), Skin = Paint.Of("#a08c78", 0.4f).With(Pattern.Skin, "#7c6655", 40f), Dead = Paint.Of("#5d4632", 0.35f).With(Pattern.Leather, "#2b1b10", 30f), Raw = Paint.Of("#5e1210", 0.9f).With(Pattern.Meat, "#2a0506", 8f),
        Skull = Paint.Of("#a8946a", 0.35f), Lacquer = Paint.Of("#15120f", 0.88f), Ink = Paint.Of("#12060a", 0.95f), Blood = Paint.Of("#4a0406", 0.82f), Cover = Paint.Of("#4a2219", 0.42f).With(Pattern.Leather, "#1f0d09", 14f), Pages = Paint.Of("#a08c62", 0.1f).With(Pattern.Paper, "#6d5a38", 10f),
        Ruby = Paint.Of("#4e020a", 0.97f), Nail = Paint.Of("#8f7a55", 0.55f), Green = Paint.Of("#2c3a16", 0.3f), Lash = Paint.Of("#120c09", 0.5f);

    public static GameObject[] All() => new[] { PenEye(), WatchingBook(), SkullGoblet(), ServedHand(), IronMask(), RingFinger() };

    static GameObject Save(int which, Sculpt s, float dirt, float worth, Sculpt eye = null)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        Soil(s, 0, dirt);
        var model = new Model(Names[which]);
        s.WithoutUnseen();
        LootStrange.Part(model, "Body", Vector3.zero, s, worth);
        if (eye != null) Exact(model, "Eye", eye);
        return model.Save();
    }

    // Every triangle it was given that can be seen: for what is only colour.
    public static void Exact(Model model, string name, Sculpt s)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        s.WithoutUnseen();
        LootStrange.Whole(model, name, Vector3.zero, s, 150f);
    }

    public static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 9.5f), 1f);
    public static Vector3[] Bend(int pieces, params Vector3[] p) => Enumerable.Range(0, pieces + 1).Select(i => Flesh.Bent(p, i / (float)pieces)).ToArray();

    // Turned on a lathe: how wide and how high, up the outside and down the inside.
    public static void Turned(Sculpt s, Paint paint, Vector3 at, Quaternion turn, int rows, int sides, params Vector2[] shape)
    {
        Vector3[] line = shape.Select(p => V(p.x, p.y, 0f)).ToArray();
        s.Sheet(paint, (r, c) =>
        {
            Vector3 p = Flesh.Bent(line, r), way = Flesh.Bent(line, Mathf.Min(1f, r + 0.004f)) - Flesh.Bent(line, Mathf.Max(0f, r - 0.004f));
            float a = c * 2f * Mathf.PI;
            Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            return (at + turn * (aside * Mathf.Max(0f, p.x) + Vector3.up * p.y), turn * (aside * way.y - Vector3.up * way.x).normalized);
        }, rows, sides + 1);
    }

    // From the pupil to the back: a ring on every border between two colours, so that it needs no fine net.
    static readonly float[] EyeRings = { 0f, 0.17f, 0.21f, 0.28f, 0.36f, 0.45f, 0.5f, 0.62f, 0.8f, 1.1f, 1.6f, 2.3f, Mathf.PI };

    public static void Eye(Sculpt s, Vector3 at, float size, Vector3 looks, string iris)
    {
        Quaternion to = Quaternion.LookRotation(looks);
        int first = s.Count;
        s.Sheet(White, (r, c) =>
        {
            float up = EyeRings[Mathf.RoundToInt(r * (EyeRings.Length - 1))], a = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Sin(up) * Mathf.Cos(a), Mathf.Sin(up) * Mathf.Sin(a), Mathf.Cos(up));
            // The cornea stands out.
            return (at + to * n * size * (1f + 0.08f * Flesh.Bell(up, 0.42f)), to * n);
        }, EyeRings.Length, 19);
        Color ring = Flesh.Of(iris);
        s.Shade(first, (p, n, now) =>
        {
            Vector3 q = Quaternion.Inverse(to) * (p - at) / size;
            float far = Mathf.Acos(Mathf.Clamp(q.normalized.z, -1f, 1f)), a = Mathf.Atan2(q.y, q.x);
            float vein = Flesh.Step(0.35f, 0.6f, 1f - Mathf.Abs(Flesh.Noise(V(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, far * 0.9f), 2.2f) - 0.5f) * 4.5f) * Flesh.Step(0.5f, 1f, far);
            Color white = Color.Lerp(Color.Lerp(now, Flesh.Of("#a88a4a"), 0.35f * Flesh.Noise(q, 3f)), Flesh.Of("#7e120f"), 0.9f * vein + 0.6f * Flesh.Step(1.1f, 2.1f, far));
            Color eye = Color.Lerp(ring * (0.55f + 0.9f * Flesh.Noise(V(Mathf.Cos(a) * 9f, Mathf.Sin(a) * 9f, far), 1.3f)), Flesh.Of("#0c0a08"), Flesh.Step(0.36f, 0.46f, far));
            return Color.Lerp(Color.Lerp(Color.black, eye, Flesh.Step(0.17f, 0.21f, far)), white, Flesh.Step(0.44f, 0.5f, far));
        });
    }

    // Flat, with a round edge.
    public static void Spill(Sculpt s, Paint paint, Vector3 at, float wide, int seed) => s.Sheet(paint, (r, c) =>
    {
        float a = c * 2f * Mathf.PI, far = wide * (0.7f + 0.7f * Flesh.Noise(V(Mathf.Cos(a), Mathf.Sin(a), seed), 1.7f)) * r;
        return (at + V(Mathf.Cos(a) * far, 0.004f + 0.022f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 6f))), Mathf.Sin(a) * far), (Vector3.up + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Pow(r, 8f)).normalized);
    }, 10, 37);

    // Flat, on a plane with this middle and these two sides.
    public static void Patch(Sculpt s, Paint paint, Vector3 at, Vector3 x, Vector3 y, int sides, Func<float, float> edge = null)
    {
        Vector3 up = Vector3.Cross(x, y).normalized;
        s.Sheet(paint, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = r * (edge == null ? 1f : edge(a));
            return (at + x * (Mathf.Cos(a) * far) + y * (Mathf.Sin(a) * far), up);
        }, 2, sides + 1);
    }

    // A tooth with its root: crown towards way.
    public static void Tooth(Sculpt s, Paint paint, Vector3 at, Vector3 way, Vector3 aside, float size, float rot = 0.6f)
    {
        Quaternion turn = Quaternion.LookRotation(Vector3.Cross(aside, way), way);
        int first = s.Count;
        float[] high = { -1.15f, -0.4f, 0.05f, 0.62f, 0.8f, 0.7f }, wide = { 0.1f, 0.32f, 0.42f, 0.5f, 0.34f, 0f };
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * 5f);
            float a = c * 2f * Mathf.PI;
            return (at + turn * V(Mathf.Cos(a) * wide[i], high[i], Mathf.Sin(a) * wide[i] * 0.8f) * size, turn * V(Mathf.Cos(a), i > 3 ? 1.5f : 0f, Mathf.Sin(a)).normalized);
        }, 6, 7);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#2b1509"), rot * Flesh.Step(0.25f, -0.7f, Vector3.Dot(p - at, way) / size)));
    }

    // What runs down and hangs in a drop.
    public static void Drip(Sculpt s, Paint paint, float wide, params Vector3[] path) => Rod(s, paint, Bend(5, path), t => wide * (t < 0.1f ? 0.45f : 0.6f + 0.55f * Flesh.Bell(t - 0.85f, 0.14f)), 5);

    // A stain or a finger mark that follows whatever it is on. On gives the surface, out_ the way it looks.
    public static void Smear(Sculpt s, Paint paint, Func<Vector2, Vector3> on, Vector2 at, Vector2 half, Vector3 out_, int seed, int sides = 8, float turn = 0f) => s.Sheet(paint, (r, c) =>
    {
        float a = c * 2f * Mathf.PI, far = r * (0.75f + 0.5f * Flesh.Noise(V(Mathf.Cos(a), Mathf.Sin(a), seed), 1.8f)), x = Mathf.Cos(a) * half.x * far, y = Mathf.Sin(a) * half.y * far, t = turn * Mathf.Deg2Rad;
        return (on(at + P(x * Mathf.Cos(t) - y * Mathf.Sin(t), x * Mathf.Sin(t) + y * Mathf.Cos(t))) + out_ * 0.012f, out_);
    }, 3, sides + 1);

    // Four fingers and a thumb. Size is the length of the longest finger.
    public static void Print(Sculpt s, Paint paint, Func<Vector2, Vector3> on, Vector2 at, float size, float turn, Vector3 out_, int seed)
    {
        Vector2 To(float x, float y) { float t = turn * Mathf.Deg2Rad; return at + P(x * Mathf.Cos(t) - y * Mathf.Sin(t), x * Mathf.Sin(t) + y * Mathf.Cos(t)) * size; }
        Smear(s, paint, on, To(0.17f, -0.12f), P(0.3f, 0.44f) * size, out_, seed, 8, turn);
        Smear(s, paint, on, To(-0.13f, 0f), P(0.32f, 0.38f) * size, out_, seed + 1, 8, turn + 10f);
        for (int i = 0; i < 5; i++)
        {
            float lean = i == 4 ? 62f : 14f - 11f * i, length = i == 4 ? 0.62f : new[] { 0.86f, 1f, 0.94f, 0.74f }[i], x = i == 4 ? 0.42f : 0.36f - 0.24f * i, y = i == 4 ? -0.02f : 0.36f - 0.05f * Mathf.Abs(i - 1.3f);
            Vector2 way = P(Mathf.Sin(lean * Mathf.Deg2Rad), Mathf.Cos(lean * Mathf.Deg2Rad));
            foreach (Vector2 bit in i == 4 ? new[] { P(0.3f, 0.26f), P(0.76f, 0.23f) } : new[] { P(0.16f, 0.17f), P(0.47f, 0.165f), P(0.83f, 0.18f) }) Smear(s, paint, on, To(x + way.x * bit.x * length, y + way.y * bit.x * length), P(0.095f, bit.y * length) * size, out_, seed + i, 7, turn - lean);
        }
    }

    // ---- The library

    // A fountain pen, all the way through. It lies on its cap, and it has written with this.
    static GameObject PenEye()
    {
        var s = new Sculpt();
        Vector3 eye = V(-0.25f, 0.2f, 0f), end = V(1f, 0.085f, 0.28f), way = (end - eye).normalized, nib = eye - way * 0.52f;
        Quaternion along = Quaternion.FromToRotation(Vector3.up, way);
        var ball = new Sculpt();
        Eye(ball, eye, 0.2f, V(-0.12f, 0.62f, 0.78f), "#5d7f8c");
        // Swollen where the pen goes in and out.
        foreach (float side in Sides) Turned(s, Raw, eye + way * (side * 0.175f), side > 0f ? along : along * Quaternion.Euler(180f, 0f, 0f), 9, 20, P(0.12f, -0.02f), P(0.1f, 0.03f), P(0.07f, 0.045f), P(0.045f, 0.03f));
        Turned(s, Lacquer, nib, along, 34, 24, P(0.034f, 0.22f), P(0.05f, 0.3f), P(0.055f, 0.42f), P(0.068f, 0.8f), P(0.072f, 1.1f), P(0.076f, 1.7f), P(0.066f, 1.8f), P(0.03f, 1.84f), P(0f, 1.845f));
        foreach (float at in new[] { 0.98f, 1.03f, 1.66f }) Turned(s, Gilt, nib, along, 7, 24, P(0.07f, at), P(0.083f, at + 0.008f), P(0.083f, at + 0.026f), P(0.07f, at + 0.034f));
        Vector3 top = Vector3.ProjectOnPlane(Vector3.up, way).normalized;
        Rod(s, Gilt, Bend(8, nib + way * 1.68f + top * 0.08f, nib + way * 1.6f + top * 0.115f, nib + way * 1.25f + top * 0.09f), t => 0.014f + 0.006f * Flesh.Bell(t - 1f, 0.15f), 8);
        // The nib: a gold leaf, bent and split.
        s.Sheet(Gilt, (r, c) =>
        {
            float wide = 0.045f * Mathf.Pow(r, 0.7f), x = (c - 0.5f) * 2f;
            Vector3 aside = Vector3.Cross(way, top);
            return (nib + way * (0.26f * r) + aside * (x * wide) + top * (0.02f - 0.03f * x * x * r), (top + aside * x * 0.8f).normalized);
        }, 10, 9);
        Rod(s, Gilt, Bend(4, nib, nib + way * 0.14f - top * 0.01f, nib + way * 0.27f), t => 0.004f + 0.024f * t, 8);
        Stroke(s, Ink, nib + way * 0.16f + top * 0.024f, nib + top * 0.024f, top, 0.006f);
        // The ink has gone into it.
        ball.Shade(0, (p, n, now) => Color.Lerp(now, Flesh.Of("#12060c"), 0.9f * Flesh.Step(0.15f, 0.07f, Mathf.Min((p - eye - way * 0.2f).magnitude, (p - eye + way * 0.2f).magnitude) + 0.11f * (Flesh.Noise(p, 15f) - 0.5f))));
        Drip(s, Blood, 0.026f, nib + way * 0.24f, nib + way * 0.2f - V(0f, 0.08f, 0f), V(nib.x + 0.1f, 0.03f, 0f));
        Drip(s, Blood, 0.02f, nib + way * 0.02f, nib - V(0f, 0.07f, 0f), nib - V(0f, 0.13f, 0f));
        // What it hung on.
        Rod(s, Raw, Bend(14, eye - V(0.04f, 0.1f, 0.1f), V(-0.42f, 0.05f, 0.08f), V(-0.4f, 0.04f, 0.3f), V(-0.16f, 0.035f, 0.36f), V(-0.02f, 0.03f, 0.28f), V(0.1f, 0.025f, 0.34f)), t => 0.045f - 0.018f * t + 0.008f * Mathf.Sin(t * 30f), 6);
        foreach (float side in Sides) Rod(s, Raw, new[] { V(0.07f, 0.03f, 0.31f), V(0.13f, 0.025f, 0.34f + side * 0.03f), V(0.19f, 0.008f, 0.37f + side * 0.07f) }, t => 0.018f * (1f - 0.7f * t), 4);
        Spill(s, Blood, V(-0.42f, 0f, 0.04f), 0.3f, 3);
        Spill(s, Ink, V(-0.78f, 0f, -0.1f), 0.12f, 5);
        return Save(0, s, 0.35f, 0.7f, ball);
    }

    // It has grown an eye in its cover, and it follows what you read.
    static GameObject WatchingBook()
    {
        var s = new Sculpt();
        const float wide = 0.62f, deep = 0.85f;
        new Volume().Block(V(0.03f, 0.17f, 0f), V(wide - 0.05f, 0.115f, deep - 0.05f), 0.01f).CarveLimb(V(wide + 0.13f, 0.17f, -1f), V(wide + 0.13f, 0.17f, 1f), 0.17f, 0.17f, 0.01f)
            .Fold(p => 0.008f * Mathf.Sin(p.y * 190f) + 0.01f * Flesh.Noise(p, 6f)).Skin(s, Pages, 0.03f);
        Vector3 eye = V(0.02f, 0.27f, 0.02f);
        var cover = new Volume().Block(V(0f, 0.032f, 0f), V(wide, 0.032f, deep), 0.028f, 0.004f).Block(V(0f, 0.31f, 0f), V(wide, 0.034f, deep), 0.03f, 0.004f);
        cover.Limb(V(-wide + 0.02f, 0.17f, -deep + 0.03f), V(-wide + 0.02f, 0.17f, deep - 0.03f), 0.165f, 0.165f, 0.02f).Cut(V(0f, 0f, 0f), Vector3.down).Cut(V(0f, 0f, deep), Vector3.forward, 0.01f).Cut(V(0f, 0f, -deep), Vector3.back, 0.01f);
        foreach (float z in new[] { -0.58f, -0.2f, 0.2f, 0.58f }) cover.Limb(V(-wide - 0.13f, 0.1f, z), V(-wide - 0.13f, 0.26f, z), 0.04f, 0.04f, 0.03f).Limb(V(-wide - 0.1f, 0.3f, z), V(-wide + 0.12f, 0.345f, z), 0.03f, 0.02f, 0.03f);
        // The leather pulls towards him, and has lids.
        cover.Ball(V(eye.x, 0.3f, eye.z), V(0.36f, 0.13f, 0.27f), 0.12f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + 0.3f * Own(i, 1);
            Vector3 from = V(eye.x + Mathf.Cos(a) * 0.3f, 0.355f, eye.z + Mathf.Sin(a) * 0.23f), to = V(eye.x + Mathf.Cos(a + 0.25f) * 0.56f, 0.34f, eye.z + Mathf.Sin(a + 0.25f) * (0.5f + 0.25f * Own(i, 2)));
            cover.Limb(from, to, 0.028f, 0.008f, 0.03f);
        }
        cover.CarveBall(V(eye.x, 0.45f, eye.z), V(0.215f, 0.13f, 0.095f), 0.02f).CarveBall(eye, Vector3.one * 0.185f, 0.01f);
        int first = s.Count;
        cover.Fold(p => 0.012f * Flesh.Noise(p, 9f) + 0.006f * Flesh.Noise(p, 27f)).Skin(s, Cover, 0.032f);
        s.Shade(first, (p, n, now) =>
        {
            float x = (p.x - eye.x) / 0.3f, z = (p.z - eye.z) / 0.2f, near = p.y > 0.3f ? 1f - Flesh.Step(0.6f, 1.5f, Mathf.Sqrt(x * x + z * z)) : 0f;
            return Color.Lerp(now, Flesh.Of("#8c3530"), 0.9f * near) * (0.75f + 0.5f * Flesh.Noise(p, 12f));
        });
        var ball = new Sculpt();
        Eye(ball, eye, 0.18f, V(0.12f, 0.86f, 0.42f), "#a8761c");
        // Iron on the corners, and two locks that hold it shut.
        foreach (float z in Sides)
        {
            Block(s, Rust, V(wide - 0.09f, 0.335f, z * (deep - 0.09f)), V(0.11f, 0.022f, 0.11f));
            Block(s, Rust, V(wide - 0.09f, 0.012f, z * (deep - 0.09f)), V(0.11f, 0.02f, 0.11f));
            Egg(s, Gilt, V(wide - 0.1f, 0.365f, z * (deep - 0.1f)), V(0.03f, 0.025f, 0.03f), null, 7, 12);
            Vector3 clasp = V(wide + 0.012f, 0f, z * 0.42f);
            Rod(s, Rust, Bend(10, clasp + V(-0.16f, 0.352f, 0f), clasp + V(0.01f, 0.345f, 0f), clasp + V(0.03f, 0.18f, 0f), clasp + V(0.01f, 0.03f, 0f)), _ => 0.03f, 8);
            Egg(s, Gilt, clasp + V(0.045f, 0.18f, 0f), V(0.03f, 0.055f, 0.055f), null, 8, 14);
        }
        // It cries.
        Vector3 Cheek(float x, float z) => V(x, Mathf.Max(0.35f, 0.3f + 0.13f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((x - eye.x) / 0.36f, 2f) - Mathf.Pow((z - eye.z) / 0.27f, 2f)))) + 0.004f, z);
        foreach (float x in new[] { -0.08f, 0.03f, 0.13f }) Drip(s, Blood, 0.026f, Cheek(x, 0.1f), Cheek(x + 0.01f, 0.19f), Cheek(x + 0.02f, 0.28f), Cheek(x + 0.01f, 0.38f + 0.2f * Own((int)(x * 90f), 8)));
        for (int i = 0; i < 9; i++)
        {
            float x = eye.x - 0.17f + 0.0425f * i, z = eye.z - 0.105f + 1.1f * (x - eye.x) * (x - eye.x);
            Rod(s, Lash, new[] { V(x, 0.385f, z), V(eye.x + (x - eye.x) * 1.25f, 0.43f, z - 0.05f), V(eye.x + (x - eye.x) * 1.5f, 0.45f, z - 0.02f) }, t => 0.009f * (1f - 0.8f * t), 3);
        }
        // The cover is more than one person.
        Vector3[] seam = { V(-0.5f, 0.347f, 0.4f), V(-0.32f, 0.35f, 0.46f), V(-0.12f, 0.35f, 0.62f), V(-0.06f, 0.347f, 0.84f) };
        Rod(s, Raw, Bend(6, seam), _ => 0.014f, 3);
        for (int i = 0; i < 8; i++)
        {
            Vector3 on = Flesh.Bent(seam, (i + 0.5f) / 8f), way = (Flesh.Bent(seam, (i + 0.7f) / 8f) - on).normalized, aside = Vector3.Cross(way, Vector3.up);
            Rod(s, Lash, 0.008f, 3, on - aside * 0.055f, on + V(0f, 0.018f, 0f), on + aside * 0.055f + way * 0.012f);
        }
        // A braid of her hair keeps the page.
        Vector3[] braid = { V(0.36f, 0.19f, 0.6f), V(0.36f, 0.2f, 0.88f), V(0.38f, 0.12f, 1.02f), V(0.44f, 0.025f, 1.16f) };
        for (int i = 0; i < 3; i++) Rod(s, Lash, Enumerable.Range(0, 13).Select(k => Flesh.Bent(braid, k / 12f) + V(0.03f * Mathf.Sin(k * 1.3f + i * 2.1f), 0.012f * Mathf.Cos(k * 2.6f + i * 4.2f), 0f)).ToArray(), _ => 0.022f, 4);
        Rod(s, Blood, new[] { braid[3] - V(0.01f, 0f, 0.03f), braid[3] + V(0.005f, 0f, 0.02f) }, _ => 0.042f, 5);
        for (int i = 0; i < 5; i++) Rod(s, Lash, new[] { braid[3], braid[3] + V(0.02f * (i - 1.5f), -0.01f, 0.13f) }, t => 0.012f * (1f - 0.7f * t), 3);
        return Save(1, s, 0.4f, 0.38f, ball);
    }

    // ---- The dining hall

    static void Teeth(Sculpt s, int count, Vector3 middle, float wide, float deep, float high, int seed, params int[] gone)
    {
        for (int i = 0; i < count; i++)
        {
            if (gone.Contains(i)) continue;
            float a = Mathf.Lerp(-1.15f, 1.15f, i / (count - 1f));
            int first = s.Count;
            float length = high * (0.8f + 0.4f * Own(i, seed));
            Egg(s, Bone, middle + V(Mathf.Sin(a) * wide, -length * 0.5f, Mathf.Cos(a) * deep), V(0.042f, length * 0.62f, 0.032f), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 16f * (Own(i, seed + 1) - 0.5f)), 5, 7);
            s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#3b210d"), 0.8f * Flesh.Step(middle.y - 0.5f * length, middle.y, p.y)));
        }
    }

    // Somebody's head, sawn open and set in gold. There is still some in it.
    static GameObject SkullGoblet()
    {
        var s = new Sculpt();
        Turned(s, Gilt, Vector3.zero, Quaternion.identity, 60, 40, P(0f, 0.01f), P(0.44f, 0.005f), P(0.47f, 0.04f), P(0.4f, 0.075f), P(0.2f, 0.12f), P(0.075f, 0.24f), P(0.06f, 0.4f), P(0.15f, 0.49f), P(0.15f, 0.55f), P(0.06f, 0.62f), P(0.09f, 0.75f), P(0.25f, 0.86f), P(0.3f, 0.95f));
        // Claws that hold it.
        for (int i = 0; i < 5; i++)
        {
            float a = (i + 0.75f) * 2f * Mathf.PI / 5f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Rod(s, Gilt, Bend(9, way * 0.12f + V(0f, 0.78f, 0f), way * 0.3f + V(0f, 0.88f, 0f), way * 0.42f + V(0f, 1.1f, 0f), way * 0.44f + V(0f, 1.25f, 0f)), t => 0.034f * (1.1f - 0.85f * t), 9);
        }
        Vector3 head = V(0f, 1.42f, -0.06f);
        var v = new Volume().Ball(head, V(0.44f, 0.46f, 0.53f)).Ball(V(0f, 1.13f, 0.2f), V(0.27f, 0.24f, 0.24f), 0.1f).Block(V(0f, 1f, 0.27f), V(0.17f, 0.09f, 0.12f), 0.07f, 0.06f);
        foreach (float side in Sides)
            v.Limb(V(side * 0.09f, 1.47f, 0.45f), V(side * 0.33f, 1.45f, 0.33f), 0.05f, 0.05f, 0.05f)
             .Limb(V(side * 0.21f, 1.18f, 0.39f), V(side * 0.42f, 1.2f, 0.1f), 0.055f, 0.03f, 0.05f)
             .CarveBall(V(side * 0.42f, 1.36f, 0.24f), V(0.07f, 0.13f, 0.13f), 0.05f)
             .CarveBall(V(side * 0.17f, 1.33f, 0.46f), V(0.115f, 0.1f, 0.17f), 0.025f, Quaternion.Euler(0f, side * 12f, side * -10f))
             .CarveBall(V(side * 0.034f, 1.155f, 0.47f), V(0.036f, 0.085f, 0.12f), 0.012f, Quaternion.Euler(0f, 0f, side * 13f))
             .CarveBall(V(side * 0.2f, 1.07f, 0.4f), V(0.07f, 0.05f, 0.05f), 0.04f);
        v.Cut(V(0f, 1.6f, 0f), Vector3.up, 0.012f);
        int first = s.Count;
        v.Fold(p => 0.012f * Flesh.Noise(p, 7f) + 0.006f * Flesh.Noise(p, 23f) + 0.014f * Flesh.Bell(Flesh.Noise(V(p.x, p.y, p.z), 3.4f) - 0.5f, 0.012f)).Skin(s, Skull, 0.04f);
        s.Shade(first, (p, n, now) =>
        {
            float socket = Mathf.Max(Flesh.Bell((V(Mathf.Abs(p.x), p.y, p.z) - V(0.17f, 1.33f, 0.36f)).magnitude, 0.12f), Flesh.Bell((p - V(0f, 1.15f, 0.36f)).magnitude, 0.09f));
            now = Color.Lerp(now, Flesh.Of("#4d3115"), 0.75f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(p, 5f)) + 0.5f * Flesh.Bell(Flesh.Noise(p, 3.4f) - 0.5f, 0.02f));
            return Color.Lerp(now, Flesh.Of("#0b0604"), Mathf.Clamp01(1.25f * socket));
        });
        Teeth(s, 10, V(0f, 0.95f, 0.2f), 0.16f, 0.2f, 0.11f, 20, 2, 7);
        // A rim of gold where the saw went, and a stone where he looked.
        Turned(s, Gilt, V(0f, 1.62f, -0.055f), Quaternion.identity, 11, 48, P(0.365f, -0.045f), P(0.44f, -0.04f), P(0.455f, 0f), P(0.43f, 0.035f), P(0.37f, 0.03f), P(0.35f, -0.03f));
        s.Prism(Ruby, V(0.165f, 1.33f, 0.31f), P(0.06f, 0.06f), V(0.172f, 1.33f, 0.37f), P(0.035f, 0.035f), Quaternion.Euler(0f, 0f, 45f) * Quaternion.Euler(90f, 0f, 0f));
        s.Sheet(Blood, (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * 0.37f * r, 1.615f, -0.055f + Mathf.Sin(c * 2f * Mathf.PI) * 0.37f * r), Vector3.up), 2, 21);
        // Around the head: to the side and up, in degrees.
        Vector3 On(Vector2 p) => head + Vector3.Scale(Quaternion.Euler(-p.y, p.x, 0f) * Vector3.forward, V(0.45f, 0.47f, 0.54f));
        // It ran over the rim, and into his eyes.
        foreach (Vector2 run in new[] { P(-36f, 2f), P(-25f, 11f), P(8f, 6f), P(50f, -14f), P(76f, 2f), P(-72f, -6f), P(150f, -10f) })
        {
            Vector3 way = Quaternion.Euler(0f, run.x, 0f) * Vector3.forward, rim = V(0f, 1.62f, -0.055f);
            Drip(s, Blood, 0.034f, rim + way * 0.4f + V(0f, 0.035f, 0f), rim + way * 0.462f, On(P(run.x, 17f)) + way * 0.01f, On(P(run.x + 1f, (17f + run.y) / 2f)), On(P(run.x + 1f, run.y)));
        }
        // Split by the blow that did it, and stapled with gold.
        Vector3 Out(Vector2 p) => (On(p) - head).normalized;
        Vector2[] crack = { P(30f, 20f), P(24f, 15f), P(32f, 9f), P(25f, 3f), P(34f, -4f) };
        for (int i = 0; i < 4; i++) Stroke(s, Hollow, On(crack[i]) + Out(crack[i]) * 0.012f, On(crack[i + 1]) + Out(crack[i + 1]) * 0.012f, Out(crack[i]), 0.03f - 0.004f * i);
        foreach (int i in new[] { 0, 1, 2 })
        {
            Vector2 on = (crack[i] + crack[i + 1]) / 2f;
            Rod(s, Gilt, 0.012f, 4, On(on - P(9f, 0f)) - Out(on) * 0.01f, On(on - P(7f, 0f)) + Out(on) * 0.02f, On(on + P(7f, 0f)) + Out(on) * 0.02f, On(on + P(9f, 0f)) - Out(on) * 0.01f);
        }
        Drip(s, Blood, 0.026f, V(-0.17f, 1.29f, 0.43f), V(-0.175f, 1.2f, 0.45f), V(-0.17f, 1.08f, 0.44f));
        return Save(2, s, 0.3f, 0.5f);
    }

    // Dinner is served: the bell has slid off, and what is under it still beckons.
    static GameObject ServedHand()
    {
        var s = new Sculpt();
        Turned(s, Shine, Vector3.zero, Quaternion.identity, 40, 56, P(0f, 0.01f), P(0.7f, 0.01f), P(0.8f, 0.03f), P(1.08f, 0.1f), P(1.12f, 0.125f), P(1.08f, 0.135f), P(0.82f, 0.075f), P(0.72f, 0.05f), P(0f, 0.045f));
        for (int i = 0; i < 44; i++) Egg(s, Shine, V(Mathf.Cos(i * Mathf.PI / 22f) * 1.1f, 0.13f, Mathf.Sin(i * Mathf.PI / 22f) * 1.1f), V(0.034f, 0.026f, 0.034f), null, 4, 6);
        // The bell leans against the edge behind it.
        Quaternion lean = Quaternion.Euler(-58f, 0f, 0f);
        Vector3 bell = V(0f, 0.72f, -0.52f);
        Turned(s, Shine, bell, lean, 46, 56, P(0.74f, 0f), P(0.77f, 0.015f), P(0.74f, 0.04f), P(0.72f, 0.2f), P(0.6f, 0.45f), P(0.36f, 0.62f), P(0.1f, 0.68f), P(0.05f, 0.72f), P(0.045f, 0.77f), P(0.09f, 0.83f), P(0.07f, 0.9f), P(0f, 0.92f));
        Turned(s, Shine, bell, lean, 26, 56, P(0f, 0.65f), P(0.34f, 0.59f), P(0.57f, 0.43f), P(0.69f, 0.19f), P(0.72f, 0.02f), P(0.74f, 0f));

        // The hand, on its back.
        int handFrom = s.Count;
        var hand = new Volume().Block(V(0f, 0.17f, 0.12f), V(0.21f, 0.075f, 0.22f), 0.07f).Limb(V(0f, 0.16f, -0.05f), V(0f, 0.16f, -0.36f), 0.13f, 0.115f, 0.06f).Ball(V(-0.16f, 0.21f, 0.03f), V(0.1f, 0.08f, 0.17f), 0.06f);
        var tips = new List<(Vector3 at, Vector3 way)>();
        for (int i = 0; i < 4; i++)
        {
            float x = -0.16f + 0.107f * i, curl = i == 1 ? 1.25f : 0.62f + 0.22f * i, length = new[] { 0.19f, 0.215f, 0.2f, 0.155f }[i], thick = i == 3 ? 0.044f : 0.052f;
            Vector3 at = V(x, 0.18f, 0.32f);
            float up = 0.15f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 way = V(x * 0.25f, Mathf.Sin(up), Mathf.Cos(up)).normalized, next = at + way * length * (1f - 0.22f * k);
                hand.Limb(at, next, thick * (1f - 0.1f * k), thick * (0.9f - 0.1f * k), 0.025f).Ball(at, Vector3.one * thick * (1.08f - 0.1f * k), 0.02f);
                if (k == 2) tips.Add((next, way));
                at = next;
                up += curl * (k == 0 ? 0.9f : 0.7f);
            }
        }
        Vector3 thumb = V(-0.31f, 0.29f, 0.2f), end = V(-0.33f, 0.37f, 0.36f);
        hand.Limb(V(-0.18f, 0.2f, 0.02f), thumb, 0.07f, 0.056f, 0.04f).Limb(thumb, end, 0.055f, 0.045f, 0.025f);
        tips.Add((end, (end - thumb).normalized));
        hand.Cut(V(0f, 0f, -0.33f), Vector3.back, 0.01f);
        for (int i = 0; i < 3; i++) hand.CarveLimb(V(-0.2f, 0.262f + 0.004f * i, 0.02f + 0.1f * i), V(0.2f, 0.262f, 0.1f + 0.075f * i), 0.012f, 0.006f, 0.015f);
        int first = s.Count;
        hand.Fold(p => 0.008f * Flesh.Noise(p, 13f) + 0.005f * Flesh.Noise(p, 34f)).Skin(s, Skin, 0.025f);
        s.Shade(first, (p, n, now) =>
        {
            now = Color.Lerp(now, Flesh.Of("#5a4660"), 0.65f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(p, 4f)));
            now = Color.Lerp(now, Flesh.Of("#3a2430"), 0.75f * tips.Max(t => Flesh.Bell((p - t.at).magnitude, 0.09f)));
            return Color.Lerp(now, Flesh.Of("#4d0a0a"), 1f - Flesh.Step(-0.32f, -0.17f, p.z + 0.12f * (Flesh.Noise(p, 14f) - 0.5f)));
        });
        foreach ((Vector3 at, Vector3 way) in tips)
        {
            // The nails are on the side of the back of the hand.
            Vector3 back = Vector3.ProjectOnPlane(V(0f, -1f, 0.6f), way).normalized;
            Egg(s, Nail, at + back * 0.034f, V(0.03f, 0.011f, 0.045f), Quaternion.LookRotation(way, back), 7, 10);
        }
        // Somebody began.
        Vector3 stuck = V(0.02f, 0.24f, 0.12f), fork = V(0.25f, 0.9f, 0.18f).normalized, wideFork = V(0.9f, -0.25f, 0f).normalized;
        for (int i = 0; i < 4; i++) Rod(s, Shine, new[] { stuck + wideFork * (0.028f * (i - 1.5f)) - fork * 0.03f, stuck + wideFork * (0.028f * (i - 1.5f)) + fork * 0.16f }, _ => 0.008f, 4);
        LootDead.Plate(s, Shine, 3, 6, r => (stuck + fork * (0.15f + 0.05f * r), wideFork * 0.052f, 0.01f));
        Rod(s, Shine, new[] { stuck + fork * 0.19f, stuck + fork * 0.36f, stuck + fork * 0.6f }, t => 0.012f + 0.012f * t, 5);
        Egg(s, Raw, stuck + V(0f, 0.005f, 0f), V(0.075f, 0.02f, 0.045f), null, 4, 8);
        foreach (float x in new[] { -0.05f, 0.03f, 0.08f }) Drip(s, Blood, 0.018f, stuck + V(x * 0.5f, 0.015f, 0.03f), stuck + V(x, 0.02f, 0.1f), stuck + V(x * 1.4f, 0f, 0.2f));
        // Cut with a saw.
        Turned(s, Raw, V(0f, 0.16f, -0.325f), Quaternion.Euler(-90f, 0f, 0f), 9, 24, P(0.115f, -0.01f), P(0.1f, 0.02f), P(0.05f, 0.012f), P(0f, 0.02f));
        foreach (float side in Sides) Rod(s, Bone, 0.034f, 10, V(side * 0.05f, 0.16f, -0.3f), V(side * 0.05f, 0.165f, -0.38f), V(side * 0.052f, 0.168f, -0.4f));
        Spill(s, Blood, V(0.02f, 0.05f, -0.34f), 0.34f, 8);
        Spill(s, Blood, V(-0.26f, 0.052f, 0.05f), 0.17f, 9);
        s.Move(handFrom, V(0f, -0.028f, -0.1f), Quaternion.Euler(0f, -14f, 0f), 1.55f);
        // Parsley.
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.4f, far = 0.12f * Mathf.Sqrt(i / 26f);
            Egg(s, Green, V(0.6f + Mathf.Cos(a) * far, 0.09f + 0.05f * Own(i, 31), 0.28f + Mathf.Sin(a) * far), V(0.045f, 0.018f, 0.03f), Quaternion.Euler(80f * (Own(i, 32) - 0.5f), 360f * Own(i, 33) * 2f, 80f * (Own(i, 34) - 0.5f)), 4, 6);
        }
        return Save(3, s, 0.25f, 0.38f);
    }

    // ---- The torture room

    // Screwed shut from behind. Whoever wore it bit through the bars.
    static GameObject IronMask()
    {
        var s = new Sculpt();
        var v = new Volume().Ball(V(0f, 1.05f, 0f), V(0.6f, 0.82f, 0.62f)).Limb(V(0f, 0.45f, 0.05f), V(0f, 0.06f, 0f), 0.36f, 0.42f, 0.12f).Limb(V(0f, 1.28f, 0.58f), V(0f, 0.98f, 0.76f), 0.06f, 0.095f, 0.06f);
        foreach (float side in Sides) v.Limb(V(side * 0.08f, 1.34f, 0.6f), V(side * 0.42f, 1.36f, 0.42f), 0.055f, 0.05f, 0.05f).Limb(V(side * 0.3f, 1.05f, 0.5f), V(side * 0.18f, 0.55f, 0.48f), 0.06f, 0.05f, 0.1f);
        v.Ball(V(0f, 1.06f, 0f), V(0.61f, 0.09f, 0.63f), 0.03f);
        foreach (float side in Sides)
            v.CarveLimb(V(side * 0.13f, 1.2f, 0.4f), V(side * 0.13f, 1.2f, 0.9f), 0.042f, 0.042f, 0.012f).CarveLimb(V(side * 0.13f, 1.2f, 0.75f), V(side * 0.31f, 1.22f, 0.75f), 0.042f, 0.036f, 0.012f)
             .CarveBall(V(side * 0.22f, 1.21f, 0.52f), V(0.13f, 0.042f, 0.25f), 0.012f);
        // Beaten from outside.
        for (int i = 0; i < 7; i++)
        {
            float a = 0.5f + i * 0.83f, up = 0.25f + 0.5f * Own(i, 40);
            Vector3 n = V(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up));
            v.CarveBall(V(0f, 1.05f, 0f) + Vector3.Scale(n, V(0.6f, 0.82f, 0.62f)) + n * 0.175f, Vector3.one * 0.2f, 0.03f);
        }
        v.CarveBall(V(0f, 0.7f, 0.6f), V(0.23f, 0.1f, 0.3f), 0.015f).Cut(V(0f, 0.015f, 0f), Vector3.down, 0.01f);
        int first = s.Count;
        v.Fold(p => 0.022f * Flesh.Noise(p, 4f) + 0.007f * Flesh.Noise(p, 13f)).Skin(s, Rust, 0.06f);
        s.Shade(first, (p, n, now) =>
        {
            now = Color.Lerp(now, Flesh.Of("#6b3214"), 0.85f * Flesh.Step(0.45f, 0.7f, Flesh.Noise(p, 6f)) * (0.4f + 0.8f * Flesh.Noise(p, 25f)));
            float eyes = Flesh.Bell(Mathf.Abs(p.x) - 0.2f, 0.09f) * Flesh.Step(0.55f, 1.18f, p.y) * (p.y < 1.2f ? 1f : 0f), mouth = Flesh.Bell(p.x, 0.16f) * Flesh.Step(0.1f, 0.62f, p.y) * (p.y < 0.66f ? 1f : 0f);
            float runs = p.z > 0.2f ? Mathf.Max(eyes, mouth) * Flesh.Step(0.38f, 0.58f, Flesh.Noise(V(p.x, p.y * 0.12f, 0f), 17f)) : 0f;
            return Color.Lerp(now, Flesh.Of("#3a0607"), 0.95f * runs);
        });
        // Behind the slits it is dark: nobody sees that it is solid.
        foreach (float side in Sides) Egg(s, Hollow, V(side * 0.225f, 1.205f, 0.535f), V(0.135f, 0.05f, 0.05f), Quaternion.Euler(0f, side * 24f, side * -8f), 4, 9);
        Egg(s, Hollow, V(0f, 0.7f, 0.5f), V(0.2f, 0.09f, 0.055f), null, 4, 10);
        // Bars, one bent outwards.
        for (int i = 0; i < 5; i++)
        {
            float x = -0.16f + 0.08f * i, bent = i == 3 ? 0.1f : 0f, z = 0.585f - 0.6f * x * x;
            Rod(s, Rust, Bend(7, V(x, 0.83f, z), V(x + bent * 0.4f, 0.7f, z + 0.02f + bent), V(x, 0.58f, z - 0.04f)), _ => 0.022f, 5);
        }
        Teeth(s, 8, V(0f, 0.8f, 0.24f), 0.15f, 0.2f, 0.1f, 50, 5);
        // The band around it with its rivets, and the screw at his temple.
        for (int i = 0; i < 20; i++)
        {
            float a = i * Mathf.PI / 10f;
            Egg(s, Rust, V(Mathf.Cos(a) * 0.612f, 1.06f, Mathf.Sin(a) * 0.632f), V(0.034f, 0.034f, 0.034f), null, 3, 5);
        }
        foreach (float side in Sides)
        {
            Turned(s, Rust, V(side * 0.56f, 1.42f, 0f), Quaternion.Euler(0f, 0f, side * -90f), 16, 8, Enumerable.Range(0, 16).Select(k => P(k == 15 ? 0f : k % 2 == 0 ? 0.045f : 0.032f, k * 0.018f)).ToArray());
            Block(s, Rust, V(side * 0.85f, 1.42f, 0f), V(0.022f, 0.11f, 0.03f), Quaternion.Euler(side * 35f, 0f, 0f));
        }
        Vector3 On(float a, float up, float more = 0f) => V(0f, 1.05f, 0f) + Vector3.Scale(Quaternion.Euler(-up, a, 0f) * Vector3.forward, V(0.6f + more, 0.82f + more, 0.62f + more));
        // Nailed on, one by one.
        for (int i = 0; i < 6; i++)
        {
            float a = -50f + 20f * i, up = 40f + 9f * Own(i, 54);
            Vector3 foot = On(a, up, -0.03f), out_ = (On(a, up, 0.4f) - On(a, up)).normalized, top = foot + out_ * (0.16f + 0.13f * Own(i, 55)) + V(0.03f * (Own(i, 56) - 0.5f), 0f, 0f);
            Rod(s, Rust, 0.026f, 4, foot, top);
            Turned(s, Rust, top, Quaternion.FromToRotation(Vector3.up, out_), 4, 7, P(0f, -0.005f), P(0.06f, 0f), P(0.055f, 0.03f), P(0f, 0.04f));
            Drip(s, Blood, 0.03f, On(a, up, 0f), On(a, up - 7f, 0.01f), On(a, up - 14f - 12f * Own(i, 57), 0.012f));
        }
        // Out of the eyes and the mouth.
        foreach (float side in Sides) foreach (float x in new[] { 0.15f, 0.22f, 0.29f })
        {
            float a = Mathf.Asin(x / 0.6f) * Mathf.Rad2Deg * side, low = 0.96f - 0.42f * Own((int)(x * 100f), side < 0f ? 58 : 59);
            float Up(float y) => Mathf.Asin((y - 1.05f) / 0.82f) * Mathf.Rad2Deg;
            Drip(s, Blood, 0.026f, On(a, Up(1.17f), 0.0f), On(a, Up((1.17f + low) / 2f), 0.012f), On(a, Up(low), 0.012f));
        }
        foreach (float x in new[] { -0.12f, -0.03f, 0.09f }) Drip(s, Blood, 0.03f, V(x, 0.63f, 0.53f), V(x, 0.53f, 0.5f), V(x * 1.1f, 0.36f - 0.12f * Own((int)(x * 99f), 60), 0.43f));
        return Save(4, s, 0.45f, 0.35f);
    }

    // ---- The crypt

    // They could not get the ring off.
    static Vector3[] Finger(Sculpt s)
    {
        Vector3[] bones = { V(-0.42f, 0.085f, 0f), V(-0.06f, 0.13f, 0.02f), V(0.2f, 0.115f, 0.01f), V(0.4f, 0.055f, -0.02f) };
        var v = new Volume().Limb(bones[0], bones[1], 0.075f, 0.066f, 0.01f).Limb(bones[1], bones[2], 0.062f, 0.055f, 0.02f).Limb(bones[2], bones[3], 0.055f, 0.042f, 0.02f);
        foreach (int i in new[] { 1, 2 }) v.Ball(bones[i], V(0.075f, 0.078f, 0.08f) * (i == 1 ? 1f : 0.86f), 0.02f);
        for (int i = 0; i < 9; i++) v.CarveLimb(V(-0.1f + 0.02f * (i % 5) + (i > 4 ? 0.265f : 0f), 0.2f, -0.09f), V(-0.1f + 0.02f * (i % 5) + (i > 4 ? 0.265f : 0f), 0.2f, 0.09f), 0.007f, 0.007f, 0.008f);
        v.Cut(bones[0] + V(0.03f, 0f, 0f), V(-1f, 0.12f, 0.1f), 0.006f);
        int first = s.Count;
        v.Fold(p => 0.009f * Flesh.Noise(V(p.x * 0.35f, p.y, p.z), 32f) + 0.006f * Flesh.Noise(p, 20f)).Skin(s, Dead, 0.017f);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#8a7350"), 0.5f * Flesh.Noise(p, 9f)), Flesh.Of("#1d0a07"), 0.9f * (1f - Flesh.Step(-0.38f, -0.29f, p.x + 0.06f * Flesh.Noise(p, 22f))) + 0.85f * Flesh.Step(0.1f, 0.4f, p.x + 0.15f * (Flesh.Noise(p, 12f) - 0.5f)) + 0.6f * Flesh.Bell(p.x + 0.14f, 0.05f)));
        Egg(s, Hollow, V(0.37f, 0.095f, -0.017f), V(0.092f, 0.016f, 0.041f), Quaternion.Euler(0f, 3f, -20f), 4, 9);
        Egg(s, Nail, V(0.365f, 0.103f, -0.016f), V(0.085f, 0.016f, 0.036f), Quaternion.Euler(0f, 3f, -20f), 9, 12);
        Long(s, V(-0.5f, 0.085f, 0f), V(-0.3f, 0.095f, 0.005f), 0.026f, 12);
        // The saw was blunt, and the skin has split over the knuckle.
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.9f;
            Vector3 on = bones[0] + V(0.03f, Mathf.Cos(a) * 0.066f, Mathf.Sin(a) * 0.066f);
            Rod(s, Raw, new[] { on + V(0.03f, 0f, 0f), on - V(0.015f, 0f, 0f), on - V(0.05f + 0.05f * Own(i, 61), 0.012f, 0f) }, t => 0.026f * (1f - 0.6f * t), 4);
        }
        Drip(s, Blood, 0.018f, V(-0.41f, 0.1f, 0.066f), V(-0.42f, 0.05f, 0.075f), V(-0.43f, 0.012f, 0.085f));
        Spill(s, Blood, V(-0.46f, 0f, 0.06f), 0.11f, 11);
        return bones;
    }

    static GameObject RingFinger()
    {
        var s = new Sculpt();
        Vector3[] bones = Finger(s);
        // A signet ring: heavy, with a red stone in claws.
        Vector3 at = V(-0.235f, 0.108f, 0.01f), way = (bones[1] - bones[0]).normalized;
        Quaternion along = Quaternion.FromToRotation(Vector3.up, way);
        Turned(s, Gilt, at, along, 17, 40, P(0.066f, -0.034f), P(0.09f, -0.036f), P(0.1f, -0.02f), P(0.103f, 0f), P(0.1f, 0.02f), P(0.09f, 0.036f), P(0.066f, 0.034f));
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, way).normalized;
        Quaternion set = Quaternion.LookRotation(Vector3.Cross(up, way), up);
        Turned(s, Gilt, at + up * 0.085f, set, 13, 28, P(0.04f, 0f), P(0.07f, 0.02f), P(0.078f, 0.045f), P(0.07f, 0.055f), P(0.055f, 0.048f), P(0f, 0.045f));
        // Cut flat on top, with straight sides.
        s.Prism(Ruby, at + up * 0.128f, P(0.05f, 0.05f), at + up * 0.165f, P(0.03f, 0.03f), set * Quaternion.Euler(0f, 45f, 0f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 aside = set * V(Mathf.Cos(i * Mathf.PI / 2f), 0f, Mathf.Sin(i * Mathf.PI / 2f));
            Rod(s, Gilt, 0.009f, 7, at + up * 0.125f + aside * 0.068f, at + up * 0.15f + aside * 0.058f, at + up * 0.166f + aside * 0.038f);
        }
        return Save(5, s, 0.3f, 0.8f);
    }
}
