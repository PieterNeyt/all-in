using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What keeps doors shut: the front door of the hall, tied up by somebody who was never sure, and the seal, the seams and the planks on the doors of the rooms.
// Every origin is on the floor in the middle of the doorway; +z goes to whoever stands before it.
public static class GreatLock
{
    // The leaves of the hall: half as wide, and how high.
    public const float Half = 2.2f, High = 3.985f;

    static readonly Paint Iron = Paint.Of("#1b1919", 0.25f, 0.4f).With(Pattern.Metal, "#2c1810", 4f), Rust = Paint.Of("#3f2416", 0.1f, 0.2f).With(Pattern.Metal, "#1b110b", 5f), Dull = Paint.Of("#3d3c3a", 0.25f, 0.5f).With(Pattern.Metal, "#2a1810", 4f), Brass = Paint.Of("#4b3c1f", 0.3f, 0.5f).With(Pattern.Metal, "#231c10", 4f),
        Wood = Paint.Of("#3c2d1e", 0.06f).With(Pattern.Wood, "#19120b", 2f), Pale = Paint.Of("#51402b", 0.06f).With(Pattern.Wood, "#241a11", 2f), Rope = Paint.Of("#4c3f2a", 0.05f), Wax = Paint.Of("#430d0d", 0.3f), Card = Paint.Of("#6d5f43", 0.05f).With(Pattern.Paper, "#4b3f28", 3f), Dark = Paint.Of("#060505", 0.05f),
        Sign = Paint.Of("#3a0f0c", 0.1f), Glowing = Paint.Of("#ff4a1c", 0f, 0f, 2.6f), Hot = Paint.Of("#ffd9a0", 0f, 0f, 4f), Heart = Paint.Of("#e8f4ff", 0f, 0f, 6f), Blue = Paint.Of("#2f6dff", 0f, 0f, 2.5f), Stone = Paint.Of("#2e2b28", 0.08f).With(Pattern.Stone, "#171513", 1.5f);

    static Vector3[] Bend(int pieces, Func<float, Vector3> at) => Ironwork.Curve(pieces, at);

    public static GameObject[] All() => new[] { Ties(), Porch(), Bundle(), Seal(), Weld(), Planks(), Spark(), Flame() };

    // ---- The front door

    // One piece for every plank, with all that hangs near it: at the bang each flies off on its own. The plank lies along x of its piece.
    static GameObject Ties()
    {
        Seed(666);
        var model = new Model("Great door ties");
        (float lean, float[] ends)[] woods = Enumerable.Range(0, 3).Select(_ => (R(-3f, 3f), Enumerable.Range(0, 4).Select(__ => R(0.03f, 0.11f)).ToArray())).ToArray();
        var pieces = new (Vector3 at, Quaternion turn, Sculpt s)[13];

        void Put(int piece, Action<Sculpt> make, Vector3 place, float roll, float yaw = 0f, float size = 1f)
        {
            (Vector3 at, Quaternion turn, Sculpt s) = pieces[piece];
            Quaternion back = Quaternion.Inverse(turn);
            int from = s.Count;
            make(s);
            s.Move(from, back * (place - at), back * Quaternion.Euler(0f, yaw, roll), size);
        }
        // The piece that has the least, of the four that are as high as this.
        int Near(float y) => Enumerable.Range(0, pieces.Length).OrderBy(i => Mathf.Abs(pieces[i].at.y - y)).Take(4).OrderBy(i => pieces[i].s.Count).First();

        // From the wood to the front: bands, planks, ropes, chains, wire, and the locks and seals over all of it.
        var bands = new List<(Vector3 at, float roll, float size)>();
        for (int i = 0; i < 7; i++) bands.Add((V(0f, 0.3f + i * 0.57f, 0.115f), R(-3f, 3f), 1f));
        foreach (float x in new[] { -1.55f, -0.65f, 0.7f, 1.6f }) bands.Add((V(x, 2f, 0.128f), 90f + R(-4f, 4f), 0.9f));
        for (int i = 0; i < pieces.Length; i++)
        {
            float roll = i % 3 == 0 ? R(24f, 48f) * (i % 2 == 0 ? 1f : -1f) : R(-9f, 9f);
            Vector3 at = V(R(-0.55f, 0.55f), 0.35f + i * 0.275f, 0.155f + 0.034f * (i % 3));
            pieces[i] = (at, Quaternion.Euler(0f, 0f, roll), new Sculpt());
            int kind = i % 3;
            float half = 1.5f + 0.35f * kind;
            Put(i, s => Timber(s, half, 0.13f - 0.02f * kind, kind == 1 ? Pale : Wood, woods[kind].lean, woods[kind].ends), at, roll);
            // Crooked, and one more for luck.
            foreach (float side in new[] { -1f, -0.9f, 0.92f, 1f }) Put(i, Nail, at + Quaternion.Euler(0f, 0f, roll) * V(side * (half - 0.1f), R(-0.06f, 0.06f), 0.02f), R(0f, 360f), R(-14f, 14f));
        }
        foreach ((Vector3 at, float roll, float size) in bands) Put(Near(at.y), Band, at, roll, 0f, size);
        for (int i = 0; i < 5; i++) { float y = 0.8f + i * 0.62f; Put(Near(y), Tied, V(R(-0.3f, 0.3f), y, 0.26f), R(-22f, 22f)); }
        for (int i = 0; i < 9; i++)
        {
            float y = 0.55f + i * 0.41f, sag = i % 2 == 0 ? 0.16f : 0.34f;
            Put(Near(y), s => Hang(s, 4.3f, sag), V(0f, y, 0.3f + 0.012f * (i % 4)), i % 3 == 1 ? R(26f, 40f) * (i % 2 == 0 ? 1f : -1f) : R(-10f, 10f));
        }
        for (int i = 0; i < 5; i++) { Vector3 at = V(R(-1.4f, 1.4f), R(1.2f, 3.2f), 0.33f); Put(Near(at.y), s => Hang(s, 2.1f, 0.1f), at, R(50f, 130f)); }
        for (int i = 0; i < 6; i++) { float y = 0.5f + i * 0.62f; Put(Near(y), Barbed, V(0f, y, 0.36f), R(-17f, 17f)); }
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, far = Mathf.Sqrt((i + 0.4f) / 17f);
            Vector3 at = V(Mathf.Cos(a) * far * 1.7f, 1.75f + Mathf.Sin(a) * far * 1.45f, 0.37f);
            (Paint paint, float size) = i % 3 == 0 ? (Iron, 1f) : (Brass, 0.7f);
            Put(Near(at.y), s => Padlock(s, paint, size), at, R(-16f, 16f), R(-20f, 20f), i == 0 ? 1.7f : R(0.8f, 1.15f));
        }
        for (int i = 0; i < 12; i++) { Vector3 at = V(R(-1.8f, 1.8f), R(0.7f, 3.4f), 0.41f); Put(Near(at.y), Sealed, at, R(-25f, 25f), 0f, R(0.8f, 1.4f)); }
        for (int i = 0; i < pieces.Length; i++) model.Part("Tied " + (i + 1), null, pieces[i].at, pieces[i].s, pieces[i].turn);
        return model.Save();
    }

    // Links on a line that sags. Along x, from the middle.
    static void Hang(Sculpt s, float wide, float sag)
    {
        const float link = 0.122f;
        Vector3 On(float t) => V((t - 0.5f) * wide, sag * (4f * (t - 0.5f) * (t - 0.5f) - 0.6f), 0.02f * Mathf.Sin(t * 17f));
        int count = Mathf.RoundToInt(wide / (link * 1.5f));
        for (int i = 0; i < count; i++)
        {
            Vector3 a = On(i / (float)count), b = On((i + 1f) / count);
            Lean.Link(s, Rust, (a + b) / 2f, b - a, link, 0.0165f, i % 2 == 0);
        }
    }

    static void Band(Sculpt s)
    {
        Lean.Slab(s, Iron, V(0f, 0f, 0f), V(2.17f, 0.042f, 0.006f), 0.004f);
        for (int i = 0; i < 6; i++) Lean.Head(s, Rust, V(-2.05f + i * 0.82f, 0f, 0.006f), Vector3.forward, 0.024f, 0.018f);
    }

    static void Nail(Sculpt s)
    {
        Lean.Head(s, Rust, V(0f, 0f, 0f), V(0.25f, 0.35f, 1f), 0.016f, 0.012f);
    }

    static void Padlock(Sculpt s, Paint paint, float size)
    {
        Lean.Cord(s, Dull, Bend(5, t => V(Mathf.Cos(t * Mathf.PI) * 0.036f, 0.045f + Mathf.Sin(t * Mathf.PI) * 0.055f, 0f) * size), _ => 0.0105f * size, 3);
        Lean.Slab(s, paint, V(0f, 0f, 0f), V(0.062f, 0.05f, 0.021f) * size, 0.009f * size);
        Lean.Head(s, Dark, V(0f, 0.008f, 0.0212f) * size, Vector3.forward, 0.011f * size, 0.0005f);
        Lean.Stroke(s, Dark, V(0f, 0.004f, 0.0214f) * size, V(0f, -0.027f, 0.0214f) * size, Vector3.forward, 0.004f * size);
    }

    // Broken at one end.
    static void Timber(Sculpt s, float half, float wide, Paint paint, float lean, float[] ends)
    {
        int from = s.Count;
        Lean.Slab(s, paint, Vector3.zero, V(half, wide * 0.5f, 0.016f), 0.007f, Quaternion.Euler(lean, 0f, 0f));
        for (int i = 0; i < 4; i++)
        {
            float y = wide * (-0.38f + i * 0.25f);
            Flat(s, paint, Vector3.forward, V(half - 0.01f, y - wide * 0.12f, 0.013f), V(half - 0.01f, y + wide * 0.12f, 0.013f), V(half + ends[i], y, 0.004f));
            Flat(s, paint, Vector3.back, V(half - 0.01f, y - wide * 0.12f, -0.013f), V(half - 0.01f, y + wide * 0.12f, -0.013f), V(half + ends[i], y, 0.004f));
        }
        s.Shade(from, (p, n, c) => c * (0.6f + 0.6f * Mathf.PerlinNoise(p.x * 3f + 5f, p.y * 25f)));
    }

    static void Plank(Sculpt s, float half, float wide, Paint paint)
    {
        s.Box(paint, Vector3.zero, V(half, wide * 0.5f, 0.016f), 0.006f, Quaternion.Euler(R(-3f, 3f), 0f, 0f), 1);
        // Broken at one end.
        for (int i = 0; i < 4; i++) s.Prism(paint, V(half - 0.01f, wide * (-0.38f + i * 0.25f), 0f), H(0.013f, wide * 0.11f), V(half + R(0.03f, 0.11f), wide * (-0.38f + i * 0.25f), 0.004f), H(0.002f, 0.002f));
        s.Shade(0, (p, n, c) => c * (0.6f + 0.6f * Mathf.PerlinNoise(p.x * 3f + 5f, p.y * 25f)));
    }

    // Three times around, and a knot that nobody gets out.
    static void Tied(Sculpt s)
    {
        for (int k = 0; k < 3; k++)
        {
            int own = k;
            Lean.Cord(s, Rope, Bend(6, t => V((t - 0.5f) * 4.2f, 0.05f * (own - 1) + 0.03f * Mathf.Sin(t * 5f + own) - 0.06f * Mathf.Sin(t * Mathf.PI), 0.014f * Mathf.Sin(t * 13f + own * 2f))), _ => 0.0165f, 3);
        }
        s.Lathe(Rope, V(0.3f, -0.05f, 0.03f), V(0.9f, 0.35f, 0.25f), 6, H(0f, -0.075f), H(0.05f, -0.045f), H(0.058f, 0.03f), H(0f, 0.075f));
        foreach (float side in Sides) Lean.Cord(s, Rope, 0.0145f, 3, V(0.3f, -0.07f, 0.05f), V(0.3f + side * 0.07f, -0.2f, 0.06f), V(0.3f + side * 0.05f, -0.38f, 0.04f));
    }

    static void Barbed(Sculpt s)
    {
        Vector3 On(float t) => V((t - 0.5f) * 4.2f, 0.09f * Mathf.Sin(t * 21f), 0.03f * Mathf.Cos(t * 21f));
        Lean.Cord(s, Rust, Bend(13, On), _ => 0.0042f, 3);
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = On((i + 0.5f) / 8f);
            foreach (float side in Sides)
            {
                Vector3 from = at - V(0.012f, side * 0.02f, 0f), to = at + V(0.012f, side * 0.032f, 0.01f), across = V(0.0028f, side * -0.0014f, 0f);
                s.BothSides(s.Add(from - across, Vector3.forward, Dull), s.Add(from + across, Vector3.forward, Dull), s.Add(to, Vector3.forward, Dull));
            }
        }
    }

    static void Sealed(Sculpt s)
    {
        foreach (float side in Sides)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, side * 9f);
            Vector3 at = V(side * 0.017f, -0.085f, 0f);
            foreach (Vector3 way in new[] { Vector3.forward, Vector3.back }) Flat(s, Card, way, at + turn * V(-0.013f, -0.075f, 0f), at + turn * V(0.013f, -0.075f, 0f), at + turn * V(0.013f, 0.075f, 0f), at + turn * V(-0.013f, 0.075f, 0f));
        }
        s.Lathe(Wax, V(0f, 0f, 0f), Vector3.forward, 7, H(0.047f, 0f), H(0.038f, 0.011f), H(0f, 0.008f));
        foreach (Vector2[] line in ShopTools.Signs[3]) for (int k = 1; k < line.Length; k++) Lean.Stroke(s, Dark, (Vector3)(line[k - 1] * 0.036f) + Vector3.forward * 0.0115f, (Vector3)(line[k] * 0.036f) + Vector3.forward * 0.0115f, Vector3.forward, 0.003f);
    }

    // Outside: a step, and then nothing. Only seen after the bang.
    static GameObject Porch()
    {
        Seed(3);
        var model = new Model("Great door porch");
        var s = new Sculpt();
        s.Box(Stone, V(0f, -0.06f, -1.9f), V(2.9f, 0.06f, 1.9f), 0.02f, null, 1);
        // Black on all sides, seen from inside.
        void Wall(Vector3 middle, Vector3 half) => s.Box(Dark, middle, half, 0f, null, 1);
        Wall(V(0f, 2.4f, -3.85f), V(2.95f, 2.6f, 0.05f));
        foreach (float side in Sides) Wall(V(side * 2.95f, 2.4f, -1.95f), V(0.05f, 2.6f, 1.95f));
        Wall(V(0f, 5f, -1.95f), V(2.95f, 0.05f, 1.95f));
        model.Part("Porch", null, Vector3.zero, s);
        return model.Save();
    }

    // The dynamite between the chains, with its fuse.
    static GameObject Bundle()
    {
        var model = new Model("Great door bundle");
        model.Part("Bundle", null, Vector3.zero, ShopReal.Dynamite(), Quaternion.Euler(0f, 90f, 0f));
        return model.Save();
    }

    // ---- The doors of the rooms: 1.9 wide and 2.9 high.

    // Signs around one that is bigger, over a crossed ribbon with wax. The same signs once more, that glow.
    static GameObject Seal()
    {
        Seed(30);
        var model = new Model("Lock seal");
        var s = new Sculpt();
        void Ribbon(Vector3 from, Vector3 to)
        {
            Vector3 along = (to - from).normalized, across = Vector3.Cross(Vector3.forward, along);
            s.Sheet(Card, (r, c) => (Vector3.Lerp(from, to, r) + across * ((c - 0.5f) * 0.1f) + Vector3.forward * (0.012f + 0.012f * Mathf.Sin(r * 23f)), Vector3.forward), 14, 2);
        }
        Ribbon(V(-0.93f, 0.55f, 0f), V(0.93f, 2.5f, 0f));
        Ribbon(V(0.93f, 0.55f, 0.004f), V(-0.93f, 2.5f, 0.004f));
        foreach ((float x, float y) in new[] { (-0.86f, 0.62f), (0.86f, 0.62f), (-0.86f, 2.43f), (0.86f, 2.43f) }) s.Lathe(Wax, V(x, y, 0.02f), Vector3.forward, 11, H(0.085f, -0.02f), H(0.08f, 0.012f), H(0.058f, 0.016f), H(0.054f, 0.009f), H(0f, 0.009f));
        model.Part("Ribbon", null, Vector3.zero, s);
        foreach (bool isLit in new[] { false, true })
        {
            var signs = new Sculpt();
            Paint paint = isLit ? Glowing : Sign;
            float deep = isLit ? 0.048f : 0.044f, thick = isLit ? 0.0085f : 0.011f;
            void One(int which, Vector2 middle, float size, float turn)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, turn);
                foreach (Vector2[] line in ShopTools.Signs[which % ShopTools.Signs.Length])
                    for (int k = 1; k < line.Length; k++) signs.Beam(paint, V(middle.x, middle.y, deep) + q * (Vector3)(line[k - 1] * size), V(middle.x, middle.y, deep) + q * (Vector3)(line[k] * size), thick, 0.002f);
            }
            for (int i = 0; i < 14; i++) { float a = i * 360f / 14f; One(i * 3 + i / 5, new Vector2(Mathf.Sin(a * Mathf.Deg2Rad) * 0.66f, 1.52f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.66f), 0.17f, -a); }
            One(3, new Vector2(0f, 1.52f), 0.52f, 0f);
            foreach (float size in new[] { 0.53f, 0.79f })
            {
                Vector3[] ring = Bend(36, t => V(Mathf.Sin(t * 6.283f) * size, 1.52f + Mathf.Cos(t * 6.283f) * size, deep));
                for (int k = 1; k < ring.Length; k++) signs.Beam(paint, ring[k - 1], ring[k], thick * 0.7f, 0.002f);
            }
            model.Part(isLit ? "Signs lit" : "Signs", null, Vector3.zero, signs);
        }
        return model.Save();
    }

    // Plates over the crack and the hinges, all of them melted to the door and to each other. Each is a part of its own that falls by itself; the first two are the plate that WeldAct burns through.
    static GameObject Weld()
    {
        Seed(70);
        var model = new Model("Lock weld");
        foreach (float side in Sides)
        {
            var half = new Sculpt();
            half.Box(Dull, V(side * 0.078f, 0f, 0f), V(0.077f, 0.21f, 0.008f), 0.003f, null, 1);
            foreach (float b in Sides) Ironwork.Rivet(half, Iron, V(side * 0.125f, b * 0.165f, 0.008f), Vector3.forward, 0.02f);
            for (float u = -0.19f; u < 0.2f; u += 0.05f) half.Lathe(Dull, V(side * 0.155f, u + R(-0.01f, 0.01f), -0.006f), V(side * 0.5f, 0f, 1f), 5, H(R(0.018f, 0.028f), 0f), H(0.014f, 0.011f), H(0f, 0.014f));
            model.Part(side < 0f ? "Cut plate L" : "Cut plate R", null, V(0f, 1.1f, 0.069f), half);
        }
        int count = 0;
        foreach ((float x, float y, float wide, float high, float turn) in new[] { (0f, 1.45f, 0.95f, 0.13f, 2f), (0f, 0.62f, 0.95f, 0.1f, -4f), (0f, 2.3f, 0.95f, 0.11f, -1.5f), (0.03f, 1.45f, 0.14f, 1.22f, 1f), (-0.6f, 1.1f, 0.12f, 0.5f, 33f), (0.62f, 1.9f, 0.1f, 0.46f, 28f) })
        {
            Quaternion q = Quaternion.Euler(0f, 0f, turn);
            var s = new Sculpt();
            Vector3 at = Vector3.zero;
            s.Box(R(0f, 1f) < 0.5f ? Dull : Rust, at, V(wide, high, 0.007f), 0.004f, q, 1);
            foreach (float a in Sides) foreach (float b in Sides) Ironwork.Rivet(s, Iron, at + q * V(a * (wide - 0.05f), b * (high - 0.04f), 0.007f), Vector3.forward, 0.022f);
            // The seam: blobs that ran.
            foreach (float b in Sides)
                for (float u = -wide; u < wide; u += 0.075f) s.Lathe(Dull, at + q * V(u + R(-0.01f, 0.01f), b * high, 0.002f), V(0f, b * 0.5f, 1f), 5, H(R(0.022f, 0.036f), 0f), H(0.018f, 0.014f), H(0f, 0.018f));
            model.Part("Plate " + count++, null, V(x, y, 0.03f + R(0f, 0.016f)), s);
        }
        return model.Save();
    }

    // Over the red doors of the dining hall: 2.7 wide and 3.35 high. The first two parts are the plank that PryAct breaks: each turns around its own nails.
    static GameObject Planks()
    {
        Seed(120);
        var model = new Model("Lock planks");
        Broken(model);
        for (int i = 0; i < LockBoards.All.Length; i++)
        {
            if (i == LockBoards.Loose) continue;
            (float half, float wide, float up, float deep, float roll) = LockBoards.All[i];
            var one = new Sculpt();
            Plank(one, half, wide, i % 3 == 1 ? Pale : Wood);
            foreach (float side in Sides) foreach (float edge in Sides) Ironwork.Rivet(one, Rust, V(side * (half - 0.09f), edge * wide * 0.26f, 0.016f), Vector3.forward, 0.016f);
            model.Part("Plank " + i, null, V(0f, up, deep), one, Quaternion.Euler(0f, 0f, roll));
        }
        return model.Save();
    }

    // Splinters of both halves lie between each other, so that together they are one plank with a crack.
    static void Broken(Model model)
    {
        const float breaks = 0.14f;
        const int splinters = 6;
        (float half, float wide, float up, float deep, float roll) = LockBoards.All[LockBoards.Loose];
        Quaternion turn = Quaternion.Euler(0f, 0f, roll);
        float nails = half - 0.09f, thin = wide / splinters;
        var ends = new float[splinters];
        for (int i = 0; i < splinters; i++) ends[i] = R(-0.07f, 0.07f);
        foreach (float side in Sides)
        {
            var one = new Sculpt();
            float from = side * 0.09f, to = breaks - side * nails + side * 0.08f;
            one.Box(Wood, V((from + to) / 2f, 0f, 0f), V(Mathf.Abs(to - from) / 2f, wide / 2f, 0.016f), 0.004f, null, 1);
            for (int i = 0; i < splinters; i++)
            {
                float y = -wide / 2f + thin * (i + 0.5f), tip = breaks - side * nails + ends[i] - side * 0.003f;
                one.Prism(i % 2 == 0 ? Wood : Pale, V(to, y, 0f), H(thin * 0.5f, 0.0155f), V(to, y + Mathf.Abs(tip - to), 0f), H(thin * 0.46f, 0.0145f), Quaternion.FromToRotation(Vector3.up, V(-side, 0f, 0f)));
            }
            foreach (float edge in Sides) Ironwork.Rivet(one, Rust, V(0f, edge * wide * 0.26f, 0.016f), Vector3.forward, 0.016f);
            one.Shade(0, (p, n, c) => c * (0.6f + 0.6f * Mathf.PerlinNoise((p.x + side * nails) * 3f + 5f, p.y * 25f)));
            model.Part(side < 0f ? "Loose plank L" : "Loose plank R", null, V(0f, up, deep) + turn * V(side * nails, 0f, 0f), one, turn);
        }
    }

    // Of the burner, along z from its mouth: a white heart and a blue tongue.
    static GameObject Flame()
    {
        var model = new Model("Lock flame");
        var s = new Sculpt();
        s.Lathe(Heart, Vector3.zero, Vector3.forward, 8, H(0.0032f, 0f), H(0.0034f, 0.004f), H(0f, 0.013f));
        s.Lathe(Blue, Vector3.zero, Vector3.forward, 8, H(0.0028f, 0.0065f), H(0.0034f, 0.011f), H(0.002f, 0.022f), H(0f, 0.034f));
        model.Part("Flame", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Spark()
    {
        var model = new Model("Lock spark");
        var s = new Sculpt();
        s.Prism(Hot, V(0f, 0f, -0.018f), H(0.0009f, 0.0009f), V(0f, 0f, 0.018f), H(0.0018f, 0.0018f));
        model.Part("Spark", null, Vector3.zero, s);
        return model.Save();
    }
}
