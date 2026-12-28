using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// What the cleaning lady drags along: the cart with a sack that a person fits in, a bucket that made nothing clean, the mop and the signs.
public static class MaidThings
{
    public const string CartName = "Maid cart", MopName = "Maid mop", SignName = "Wet floor sign";

    static readonly Paint Frame = Paint.Of("#6f6a5a", 0.35f, 0.2f).With(Pattern.Metal, "#3d2112", 2.2f), Rust = Paint.Of("#4a2a18", 0.15f, 0.3f).With(Pattern.Metal, "#1f0f08", 2f), Zinc = Paint.Of("#6c6d68", 0.45f, 0.7f).With(Pattern.Metal, "#3a2c20", 2f), Iron = Paint.Of("#35302d", 0.35f, 0.5f).With(Pattern.Metal, "#24120b", 2f),
        Wood = Paint.Of("#5a432c", 0.25f).With(Pattern.Wood, "#23170d", 1.4f), Tyre = Paint.Of("#171514", 0.25f), Canvas = Paint.Of("#77694c", 0.05f).With(Pattern.Cloth, "#443a27", 1.2f), Inside = Paint.Of("#2c261b", 0.03f).With(Pattern.Cloth, "#15110b", 1.2f),
        Yellow = Paint.Of("#b98f1e", 0.45f), Ink = Paint.Of("#12100e", 0.3f), String = Paint.Of("#6f6650", 0.12f), Bristle = Paint.Of("#6b5a38", 0.1f),
        Water = Paint.Of("#1d1a10", 0.97f), Scum = Paint.Of("#57503a", 0.5f), Flame = Paint.Of("#ffb050", 0f, 0f, 3f), Pane = Paint.Of("#8a6a34", 0.8f, 0f, 0.7f);

    static readonly float[] Sides = { -1f, 1f };
    static System.Random random;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

    static void Grubby(Sculpt s, int from, float much, float often = 16f) => s.Shade(from, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(much * (1.7f * (Flesh.Noise(p, often) - 0.35f) + 0.5f * (Flesh.Noise(p, often * 3.3f) - 0.4f)))));

    static Vector3[] Ring(Vector3 middle, Vector3 a, Vector3 b, int steps = 16) => Enumerable.Range(0, steps + 1).Select(i => middle + a * Mathf.Cos(i * 2f * Mathf.PI / steps) + b * Mathf.Sin(i * 2f * Mathf.PI / steps)).ToArray();

    // ---- The cart. Its handle is at +z, where she is; the sack and the two big wheels are at the other end. It tips over those.

    const float HalfWide = 0.28f, Rail = 0.21f, Top = 0.92f, SackFar = -0.55f, SackNear = 0.2f;

    public static GameObject Cart()
    {
        random = new System.Random(12);
        var model = new Model(CartName);
        Transform tilt = model.Joint("Tilt", null, V(0f, MaidCart.Wheel, MaidCart.AxleZ));
        Vector3 off = -V(0f, MaidCart.Wheel, MaidCart.AxleZ);
        model.Part("Frame", tilt, off, Bones());
        model.Part("Sack", tilt, off, Sack());
        model.Part("Bucket", tilt, off, Bucket());
        model.Part("Hung", tilt, off, Hung());
        model.Part("Signs", tilt, off, Folded());
        var water = new Sculpt();
        water.Lathe(Water, Vector3.zero, Vector3.up, 24, new Vector2(0.132f, 0f), new Vector2(0.09f, 0.0015f), new Vector2(0f, 0.002f));
        for (int i = 0; i < 9; i++) water.Tube(Scum, new[] { V(R(-0.08f, 0.08f), 0.002f, R(-0.08f, 0.08f)), V(R(-0.09f, 0.09f), 0.002f, R(-0.09f, 0.09f)) }, _ => 0.003f, 4);
        model.Part("Water", tilt, off + MaidCart.WaterAt, water);
        model.Joint("Seat", tilt, off + V(0f, 0.36f, -0.2f));
        model.Joint("Handle L", tilt, off + V(-0.13f, MaidCart.HandleHigh, MaidCart.HandleZ));
        model.Joint("Handle R", tilt, off + V(0.13f, MaidCart.HandleHigh, MaidCart.HandleZ));
        Transform lantern = model.Part("Lantern", tilt, off + V(-0.31f, 0.98f, 0.36f), Lantern());
        model.Joint("Light", lantern, V(0f, -0.16f, 0f));
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            model.Part("Wheel" + which, null, V(side * 0.335f, MaidCart.Wheel, MaidCart.AxleZ), BigWheel());
            Transform fork = model.Part("Caster" + which, tilt, off + V(side * 0.2f, Rail - 0.02f, MaidCart.CasterZ), Fork());
            model.Part("Small wheel" + which, fork, V(0f, MaidCart.SmallWheel - Rail + 0.02f, -0.03f), SmallWheel(side < 0f));
        }
        return model.Save();
    }

    static Sculpt Bones()
    {
        var s = new Sculpt();
        const float thick = 0.0125f;
        foreach (float side in Sides)
        {
            float x = side * HalfWide;
            s.Tube(Frame, thick, 8, V(x, Rail, SackFar), V(x, Rail, 0.6f));
            // Up from the platform to the handle, bent where she leans on it.
            s.Tube(Frame, thick, 8, V(x, Rail, 0.58f), V(x, 0.45f, 0.625f), V(x, 0.8f, 0.7f), V(x, MaidCart.HandleHigh - 0.02f, MaidCart.HandleZ - 0.012f), V(x, MaidCart.HandleHigh, MaidCart.HandleZ));
            s.Tube(Frame, thick, 8, V(x, Top, SackNear), V(x, Top - 0.02f, 0.5f), V(x, 0.8f, 0.7f));
            foreach (float z in new[] { SackFar, SackNear }) s.Tube(Frame, thick, 8, V(x, Rail - 0.01f, z), V(x, Top, z));
            s.Tube(Frame, thick, 8, V(x, Top, SackFar), V(x, Top, SackNear));
            // Braces, one of them made of wire.
            s.Tube(side > 0f ? Rust : Frame, side > 0f ? 0.005f : 0.008f, 6, V(x, Rail, SackFar), V(x, 0.56f, (SackFar + SackNear) / 2f), V(x, Rail, SackNear));
            // From the axle to the frame.
            s.Tube(Iron, 0.009f, 6, V(x, Rail, MaidCart.AxleZ + 0.1f), V(side * 0.3f, MaidCart.Wheel, MaidCart.AxleZ), V(x, Rail, MaidCart.AxleZ - 0.1f));
            foreach (float z in new[] { SackFar, SackNear, 0.6f }) new Volume().Ball(V(x, Rail, z), Vector3.one * 0.019f).Dress(s, Rust, 0.011f);
            foreach (float z in new[] { SackFar, SackNear }) new Volume().Ball(V(x, Top, z), Vector3.one * 0.018f).Dress(s, Rust, 0.011f);
        }
        foreach ((float y, float z) in new[] { (Rail, SackFar), (Rail, SackNear), (Rail, 0.6f), (Top, SackFar), (Top, SackNear) }) s.Tube(Frame, thick, 8, V(-HalfWide, y, z), V(HalfWide, y, z));
        s.Tube(Iron, 0.011f, 8, V(-0.35f, MaidCart.Wheel, MaidCart.AxleZ), V(0.35f, MaidCart.Wheel, MaidCart.AxleZ));
        // The grip, worn thin in two places by the same two hands.
        s.Tube(Wood, Enumerable.Range(0, 25).Select(i => V(Mathf.Lerp(-HalfWide, HalfWide, i / 24f), MaidCart.HandleHigh, MaidCart.HandleZ)).ToArray(), t => 0.0175f - 0.0045f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(t * 2f - 1f) - 0.46f) / 0.13f, 2f)), 10);
        // Planks of the platform.
        for (int i = 0; i < 4; i++) s.Box(Wood.Times(R(0.6f, 0.95f)), V(R(-0.004f, 0.004f), Rail + 0.016f, 0.262f + i * 0.095f), V(HalfWide - 0.004f, 0.008f, 0.044f), 0.004f, Quaternion.Euler(R(-0.6f, 0.6f), R(-0.8f, 0.8f), 0f), 1);
        for (int i = 0; i < 5; i++) s.Box(Wood.Times(R(0.45f, 0.7f)), V(0f, Rail + 0.012f, SackFar + 0.08f + i * 0.148f), V(HalfWide - 0.006f, 0.008f, 0.062f), 0.004f, Quaternion.Euler(0f, R(-1f, 1f), 0f), 1);
        // String around what broke.
        for (int i = 0; i < 7; i++) s.Tube(Bristle, Ring(V(HalfWide, 0.8f + i * 0.0075f, 0.7f + i * 0.0014f), Vector3.right * 0.0165f, Vector3.forward * 0.0165f, 8), _ => 0.0038f, 4);
        Grubby(s, 0, 0.75f, 13f);
        return s;
    }

    // Round the four posts, but round corners; the rim is laced to the frame and hangs through between the laces.
    static Vector3 SackSide(float angle, float down)
    {
        float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), square = Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 5f) + Mathf.Pow(Mathf.Abs(sin), 5f), -0.2f), middle = (SackFar + SackNear) / 2f, long1 = (SackNear - SackFar) / 2f;
        float belly = 0.028f * Mathf.Sin(down * Mathf.PI) + 0.012f * Mathf.Sin(angle * 4f + 1f) * down, fold = 0.007f * Mathf.Sin(angle * 17f + down * 3f) * (1f - down) + 0.006f * Mathf.Sin(angle * 9f - down * 5f), narrow = 1f - 0.1f * Mathf.Pow(down, 5f);
        float hangs = 0.014f * Mathf.Abs(Mathf.Sin(angle * 7f)) * (1f - down);
        return V(cos * square * (HalfWide - 0.026f + belly + fold) * narrow, Mathf.Lerp(Top - 0.022f - hangs, Rail + 0.03f, down), middle + sin * square * (long1 - 0.026f + belly + fold) * narrow);
    }

    static Sculpt Sack()
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, 0.6f, (SackFar + SackNear) / 2f);
        MaidClothes.Cloth(s, Canvas, Inside, 25, 97, (r, c) => SackSide(c * 2f * Mathf.PI, r), p => V(p.x, 0f, p.z - middle.z), (_, _) => false);
        MaidClothes.Cloth(s, Inside, Canvas, 9, 25, (r, c) => Vector3.Lerp(V(0f, Rail + 0.045f + 0.012f * Mathf.Sin(c * 40f) * r, middle.z), SackSide(c * 2f * Mathf.PI, 1f), r), _ => Vector3.up, (_, _) => false);
        s.Tube(Canvas.Times(0.8f), Enumerable.Range(0, 65).Select(i => SackSide(i / 32f * Mathf.PI, 0f)).ToArray(), _ => 0.0085f, 6);
        // What did not come out of it, seen from outside.
        s.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(1.3f * (Flesh.Noise(p, 9f) - 0.42f) + 0.7f * Mathf.InverseLerp(0.55f, 0.24f, p.y) * (0.5f + Flesh.Noise(p, 5f)))));
        foreach ((float x, float y, float z, float wide, float high) in new[] { (0.29f, 0.5f, -0.3f, 0.13f, 0.2f), (-0.29f, 0.4f, -0.05f, 0.17f, 0.17f), (-0.05f, 0.42f, -0.57f, 0.17f, 0.22f), (0.29f, 0.32f, 0.05f, 0.11f, 0.1f) }) s.Stain(0, "#24100b", 0.85f, V(x, y, z), V(wide, high, wide));
        // Somebody held on to the rim. Four fingers, down the side.
        for (int i = 0; i < 4; i++) s.Stain(0, "#1c0b08", 0.9f, V(-0.28f, 0.8f - 0.01f * (i % 2), -0.34f + i * 0.024f), V(0.05f, 0.085f + 0.015f * (i % 3), 0.0085f));
        for (int i = 0; i < 22; i++)
        {
            Vector3 rim = SackSide(i * Mathf.PI / 11f, 0.01f), bar = V(Mathf.Clamp(rim.x * 1.12f, -HalfWide, HalfWide), Top, Mathf.Clamp((rim.z - middle.z) * 1.09f + middle.z, SackFar, SackNear));
            s.Tube(Bristle, new[] { rim, bar + Vector3.up * 0.015f, bar + (bar - middle).normalized * 0.013f, rim + Vector3.down * 0.02f }, _ => 0.0032f, 4);
        }
        // Rags on the bottom, on which one sits.
        for (int i = 0; i < 7; i++)
        {
            Vector3 at = V(R(-0.07f, 0.07f), Rail + 0.058f + 0.011f * i, R(-0.36f, 0.02f));
            float turn = R(0f, 360f);
            Paint rag = Paint.Of(new[] { "#4d4636", "#3f3a35", "#54432f", "#393c3a" }[i % 4], 0.05f).With(Pattern.Cloth, "#1e1a13", 2f);
            new Volume().Ball(at, V(R(0.12f, 0.18f), R(0.012f, 0.02f), R(0.09f, 0.14f)), 0.004f, Quaternion.Euler(R(-6f, 6f), turn, R(-6f, 6f))).Fold(p => 0.012f * (0.5f - Needle.Round(p.x * 60f + 25f * p.z + 2f * Mathf.Sin(p.z * 50f + turn)))).Dress(s, rag, 0.0125f);
        }
        return s;
    }

    static Sculpt Bucket()
    {
        var s = new Sculpt();
        Vector3 foot = V(MaidCart.WaterAt.x, Rail + 0.025f, MaidCart.WaterAt.z);
        s.Lathe(Zinc, foot, Vector3.up, 28, new Vector2(0.001f, 0f), new Vector2(0.112f, 0f), new Vector2(0.118f, 0.02f), new Vector2(0.133f, 0.12f), new Vector2(0.139f, 0.128f), new Vector2(0.137f, 0.138f), new Vector2(0.155f, 0.27f), new Vector2(0.161f, 0.276f), new Vector2(0.155f, 0.284f), new Vector2(0.15f, 0.276f), new Vector2(0.13f, 0.12f), new Vector2(0.112f, 0.02f));
        s.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(1.4f * (Flesh.Noise(p, 15f) - 0.35f) + 0.8f * Mathf.Exp(-Mathf.Pow((p.y - MaidCart.WaterAt.y) / 0.03f, 2f)))));
        foreach (float side in Sides)
        {
            s.Tube(Iron, Ring(foot + V(side * 0.162f, 0.24f, 0f), V(0.004f * side, 0.014f, 0f), V(0f, 0f, 0.014f), 10), _ => 0.0035f, 5);
            s.Tube(Iron, 0.004f, 6, foot + V(side * 0.164f, 0.24f, 0f), foot + V(side * 0.16f, 0.22f, 0.1f), foot + V(side * 0.09f, 0.19f, 0.165f), foot + V(0f, 0.18f, 0.18f));
        }
        // The wringer: slats that come together, and a lever to pull on.
        int from = s.Count;
        Vector3 cone = foot + V(0f, 0.3f, -0.055f);
        s.Tube(Zinc, Ring(cone + Vector3.up * 0.05f, Vector3.right * 0.098f, Vector3.forward * 0.072f), _ => 0.006f, 6);
        s.Tube(Zinc, Ring(cone + Vector3.down * 0.09f, Vector3.right * 0.045f, Vector3.forward * 0.032f), _ => 0.0045f, 6);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8f;
            s.Beam(Zinc, cone + V(Mathf.Cos(a) * 0.045f, -0.09f, Mathf.Sin(a) * 0.032f), cone + V(Mathf.Cos(a) * 0.098f, 0.05f, Mathf.Sin(a) * 0.072f), 0.0055f, 0.0018f);
        }
        s.Tube(Iron, 0.007f, 7, cone + V(-0.1f, 0.05f, 0f), cone + V(-0.125f, 0.16f, -0.03f), cone + V(-0.13f, 0.26f, -0.07f));
        s.Tube(Wood, 0.012f, 8, cone + V(-0.129f, 0.25f, -0.066f), cone + V(-0.132f, 0.33f, -0.098f));
        Grubby(s, from, 0.9f, 22f);
        return s;
    }

    // Whatever hangs on the outside.
    static Sculpt Hung()
    {
        var s = new Sculpt();
        // A scrubbing brush and a hand broom on the left.
        Vector3 hook = V(-HalfWide - 0.016f, Top - 0.02f, -0.12f);
        s.Tube(Iron, 0.0028f, 5, V(-HalfWide, Top + 0.014f, hook.z), hook + V(-0.012f, 0.01f, 0f), hook + V(-0.012f, -0.03f, 0f), hook + V(-0.024f, -0.036f, 0f), hook + V(-0.028f, -0.022f, 0f));
        s.Tube(Wood, new[] { hook + V(-0.022f, -0.02f, 0f), hook + V(-0.024f, -0.12f, 0.004f), hook + V(-0.026f, -0.24f, 0.012f) }, t => 0.0085f + 0.004f * Mathf.Sin(t * 4f), 8);
        s.Box(Wood, hook + V(-0.027f, -0.29f, 0.014f), V(0.014f, 0.055f, 0.032f), 0.008f, Quaternion.Euler(3f, 0f, 0f));
        for (int i = 0; i < 70; i++)
        {
            Vector3 root = hook + V(-0.038f, -0.29f + R(-0.05f, 0.05f), 0.014f + R(-0.027f, 0.027f));
            s.Tube(Bristle.Times(R(0.3f, 1f)), new[] { root, root + V(-0.035f, R(-0.012f, 0.004f), R(-0.008f, 0.008f)) }, t => 0.0024f * (1f - 0.5f * t), 3);
        }
        // Bottles in a wire basket at the far end, and what was in them ran down.
        const float back = SackFar - 0.075f;
        foreach (float y in new[] { 0.6f, 0.68f, 0.76f }) s.Tube(Iron, 0.003f, 5, V(-0.2f, y, SackFar - 0.012f), V(-0.2f, y, back - 0.045f), V(0.2f, y, back - 0.045f), V(0.2f, y, SackFar - 0.012f));
        for (int i = 0; i < 9; i++) s.Tube(Iron, 0.0022f, 4, V(-0.2f + i * 0.05f, 0.76f, back - 0.045f), V(-0.2f + i * 0.05f, 0.6f, back - 0.045f), V(-0.2f + i * 0.05f, 0.6f, SackFar - 0.012f));
        foreach ((float x, string colour, float high, float wide) in new[] { (-0.145f, "#26351f", 0.23f, 0.036f), (-0.05f, "#3d2410", 0.17f, 0.04f), (0.045f, "#5f5b4d", 0.2f, 0.034f), (0.135f, "#1f2d33", 0.25f, 0.038f) })
        {
            int from = s.Count;
            var paint = Paint.Of(colour, 0.85f);
            Vector3 at = V(x, 0.605f, back);
            s.Lathe(paint, at, Quaternion.Euler(R(-5f, 5f), 0f, R(-7f, 7f)) * Vector3.up, 16, new Vector2(0.001f, 0f), new Vector2(wide, 0.001f), new Vector2(wide, high * 0.6f), new Vector2(wide * 0.8f, high * 0.7f), new Vector2(wide * 0.36f, high * 0.8f), new Vector2(wide * 0.36f, high), new Vector2(0.001f, high));
            s.Sheet(Paint.Of("#8a7d5c", 0.05f), (r, c) => { float a = Mathf.Lerp(3.9f, 5.5f, c); return (at + V(Mathf.Cos(a) * (wide + 0.0015f), high * Mathf.Lerp(0.5f, 0.18f, r), Mathf.Sin(a) * (wide + 0.0015f)), V(Mathf.Cos(a), 0f, Mathf.Sin(a))); }, 3, 7);
            Grubby(s, from, 0.8f, 40f);
        }
        // Wet rags over the bar, and gloves of somebody before her.
        foreach ((float x, float z, float turn, float wide, float length, string colour) in new[] { (HalfWide, 0.06f, 90f, 0.1f, 0.21f, "#5a5343"), (HalfWide, -0.44f, 90f, 0.075f, 0.3f, "#4a3a33"), (-HalfWide, -0.4f, 90f, 0.09f, 0.24f, "#51564e") })
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            MaidClothes.Cloth(s, Paint.Of(colour, 0.12f).With(Pattern.Cloth, "#241f16", 1.7f), Paint.Of(colour, 0.12f).Times(0.7f), 21, 11, (r, c) =>
            {
                float along = (r - 0.42f) * length * 2f, over = Mathf.Clamp(along / 0.02f, -1.57f, 1.57f), hangs = Mathf.Max(0f, Mathf.Abs(along) - 0.031f);
                return V(x, Top, z) + way * V((c - 0.5f) * wide * (1f + 0.25f * hangs) + 0.012f * Mathf.Sin(r * 9f), Mathf.Cos(over) * 0.02f - hangs * (0.85f + 0.25f * Mathf.Sin(c * 6f + x * 9f)), Mathf.Sin(over) * (0.02f + 0.02f * hangs + 0.012f * hangs * 6f * Mathf.Sin(c * 11f)));
            }, p => V(p.x - x, 0.3f * (p.y - Top + 0.02f), p.z - z), (_, _) => false);
        }
        Grubby(s, 0, 0.5f, 20f);
        return s;
    }

    // A stable lantern. Its joint is the hook it swings on.
    static Sculpt Lantern()
    {
        var s = new Sculpt();
        s.Tube(Iron, 0.005f, 6, V(0.035f, -0.07f, 0f), V(0.03f, 0.014f, 0f), V(0f, 0.02f, 0f));
        s.Tube(Iron, Ring(V(0f, -0.045f, 0f), Vector3.right * 0.042f, Vector3.up * 0.048f), _ => 0.0026f, 5);
        s.Lathe(Rust, V(0f, -0.24f, 0f), Vector3.up, 18, new Vector2(0.001f, 0f), new Vector2(0.056f, 0f), new Vector2(0.058f, 0.02f), new Vector2(0.04f, 0.034f), new Vector2(0.034f, 0.04f));
        s.Lathe(Pane, V(0f, -0.2f, 0f), Vector3.up, 18, new Vector2(0.033f, 0f), new Vector2(0.041f, 0.03f), new Vector2(0.038f, 0.07f), new Vector2(0.026f, 0.095f));
        s.Shade(0, (p, _, c) => p.y > -0.2f && p.y < -0.1f && new Vector2(p.x, p.z).magnitude < 0.0425f ? Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(0.4f + 0.9f * Mathf.InverseLerp(-0.15f, -0.11f, p.y) + 0.5f * (Flesh.Noise(p, 60f) - 0.5f))) : c);
        s.Lathe(Rust, V(0f, -0.108f, 0f), Vector3.up, 18, new Vector2(0.03f, 0f), new Vector2(0.047f, 0.004f), new Vector2(0.03f, 0.026f), new Vector2(0.026f, 0.044f), new Vector2(0.001f, 0.05f));
        for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2f + 0.6f; s.Tube(Iron, 0.0025f, 4, V(Mathf.Cos(a) * 0.046f, -0.222f, Mathf.Sin(a) * 0.046f), V(Mathf.Cos(a) * 0.049f, -0.16f, Mathf.Sin(a) * 0.049f), V(Mathf.Cos(a) * 0.044f, -0.104f, Mathf.Sin(a) * 0.044f)); }
        return s;
    }

    static Sculpt BigWheel()
    {
        var s = new Sculpt();
        const float rim = MaidCart.Wheel - 0.011f;
        s.Tube(Tyre, Ring(Vector3.zero, Vector3.up * rim, Vector3.forward * rim, 28), _ => 0.0115f, 8);
        s.Tube(Rust, Ring(Vector3.zero, Vector3.up * (rim - 0.012f), Vector3.forward * (rim - 0.012f), 28), _ => 0.006f, 6);
        s.Tube(Iron, 0.018f, 10, V(-0.022f, 0f, 0f), V(0.022f, 0f, 0f));
        for (int i = 0; i < 11; i++)
        {
            // One spoke is gone, and one is bent.
            if (i == 4) continue;
            float a = i * 2f * Mathf.PI / 11f;
            Vector3 way = V(0f, Mathf.Cos(a), Mathf.Sin(a));
            s.Tube(Rust, 0.0028f, 5, way * 0.014f + Vector3.right * (i % 2 == 0 ? 0.012f : -0.012f), way * 0.07f + (i == 8 ? V(0.02f, 0.006f, 0.006f) : Vector3.zero), way * (rim - 0.012f));
        }
        // What went round with it: hair.
        for (int i = 0; i < 16; i++) { float a = R(0f, 6f); s.Tube(Ink, Enumerable.Range(0, 7).Select(k => V(R(-0.02f, 0.02f), Mathf.Cos(a + k * 0.7f) * R(0.019f, 0.024f), Mathf.Sin(a + k * 0.7f) * R(0.019f, 0.024f))).ToArray(), _ => 0.0008f, 3); }
        Grubby(s, 0, 0.6f, 26f);
        return s;
    }

    static Sculpt Fork()
    {
        var s = new Sculpt();
        const float down = MaidCart.SmallWheel - Rail + 0.02f;
        s.Lathe(Iron, V(0f, -0.022f, 0f), Vector3.up, 12, new Vector2(0.001f, 0f), new Vector2(0.024f, 0f), new Vector2(0.024f, 0.012f), new Vector2(0.012f, 0.014f), new Vector2(0.012f, 0.03f));
        foreach (float side in Sides) s.Tube(Iron, 0.006f, 6, V(side * 0.016f, -0.02f, 0f), V(side * 0.021f, down * 0.5f, -0.014f), V(side * 0.021f, down, -0.03f));
        s.Tube(Iron, 0.005f, 6, V(-0.027f, down, -0.03f), V(0.027f, down, -0.03f));
        Grubby(s, 0, 0.7f, 30f);
        return s;
    }

    // The left one is no longer round. That is the one you hear.
    static Sculpt SmallWheel(bool isWorn)
    {
        var s = new Sculpt();
        s.Lathe(Tyre, V(-0.012f, 0f, 0f), Vector3.right, 20, new Vector2(0.001f, 0f), new Vector2(MaidCart.SmallWheel - 0.006f, 0f), new Vector2(MaidCart.SmallWheel, 0.006f), new Vector2(MaidCart.SmallWheel, 0.018f), new Vector2(MaidCart.SmallWheel - 0.006f, 0.024f), new Vector2(0.001f, 0.024f));
        foreach (float side in Sides) s.Lathe(Rust, V(side * 0.012f, 0f, 0f), Vector3.right * side, 12, new Vector2(0.022f, 0f), new Vector2(0.018f, 0.004f), new Vector2(0.001f, 0.004f));
        for (int i = 0; i < 5; i++) { float a = i * 1.257f; s.Box(Rust.Times(0.6f), V(0.0145f, Mathf.Cos(a) * 0.034f, Mathf.Sin(a) * 0.034f), V(0.0015f, 0.004f, 0.004f), 0.001f, null, 1); }
        if (isWorn) s.Move(0, V(0f, 0.004f, 0f), Quaternion.Euler(0f, 7f, 5f), 1f);
        Grubby(s, 0, 0.6f, 40f);
        return s;
    }

    // ---- The mop. Its joint is where the strings are tied; the stick goes up from there.

    public static GameObject Mop()
    {
        random = new System.Random(31);
        var model = new Model(MopName);
        var stick = new Sculpt();
        stick.Tube(Wood, new[] { V(0f, 0.02f, 0f), V(0.002f, 0.4f, 0.003f), V(-0.002f, 0.85f, -0.003f), V(0f, MaidMop.Long, 0f) }, _ => 0.0125f, 9);
        for (int i = 0; i < 9; i++) stick.Tube(Bristle, Ring(V(0f, 0.6f + i * 0.0065f, 0f), Vector3.right * 0.0135f, Vector3.forward * 0.0135f, 8), _ => 0.0034f, 4);
        new Volume().Ball(V(0f, MaidMop.Long, 0f), V(0.0155f, 0.012f, 0.0155f)).Dress(stick, Wood, 0.008f);
        stick.Lathe(Rust, V(0f, -0.012f, 0f), Vector3.up, 14, new Vector2(0.03f, 0f), new Vector2(0.036f, 0.012f), new Vector2(0.03f, 0.03f), new Vector2(0.018f, 0.045f), new Vector2(0.017f, 0.1f), new Vector2(0.013f, 0.104f));
        stick.Tube(Iron, 0.004f, 6, V(-0.05f, 0.004f, 0f), V(0.05f, 0.004f, 0f));
        Grubby(stick, 0, 0.8f, 14f);
        stick.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, 0.6f * Mathf.InverseLerp(0.5f, 0f, p.y)));
        model.Part("Stick", null, Vector3.zero, stick);

        // The strings hang straight down here; MaidMop spreads them over a floor.
        var strings = new Sculpt();
        for (int i = 0; i < 74; i++)
        {
            float a = i * 2.39996f, far = Mathf.Sqrt((i + 0.5f) / 74f), length = MaidMop.Strings * R(0.8f, 1.06f) * (1f - 0.12f * far);
            Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.8f), root = aside * (0.028f * far) + Vector3.up * 0.004f;
            float bends = R(-0.012f, 0.012f), turns = R(0f, 6f);
            Strand(strings, String.Times(R(0.28f, 0.95f)), root, aside * far, length, bends, turns);
        }
        strings.Shade(0, (p, _, c) => Color.Lerp(c, Paint.Of("#1b1509").Color, Mathf.Clamp01(0.25f + 0.75f * Mathf.InverseLerp(-0.08f, -MaidMop.Strings, p.y) + 1.2f * (Flesh.Noise(p, 40f) - 0.5f))));
        // Something that is not string.
        for (int i = 0; i < 12; i++) { float a = R(0f, 6.28f); Vector3 at = V(Mathf.Cos(a) * R(0.03f, 0.06f), R(-0.06f, -0.2f), Mathf.Sin(a) * R(0.03f, 0.05f)); strings.Tube(Ink, Needle.Bow(at, at + V(R(-0.05f, 0.05f), -0.05f, R(-0.05f, 0.05f)), at + V(R(-0.03f, 0.03f), -R(0.08f, 0.16f), R(-0.03f, 0.03f))), _ => 0.0007f, 3); }
        Transform cloth = model.Part("Strings", null, Vector3.zero, strings), top = model.Joint("Tied", null, Vector3.zero), end = model.Joint("Ends", null, V(0f, -MaidMop.Strings, 0f));
        GameObject whole = model.Root;
        MaidModel.Skinned(whole.transform, cloth, new[] { top, end }, p => { float low = Mathf.Pow(Mathf.InverseLerp(0f, -MaidMop.Strings, p.y), 1.3f); return new[] { 1f - low, low }; });
        cloth.GetComponent<SkinnedMeshRenderer>().localBounds = new Bounds(Vector3.zero, Vector3.one * 1.2f);
        return model.Save();
    }

    static void Strand(Sculpt s, Paint paint, Vector3 root, Vector3 aside, float length, float bends, float turns) =>
        s.Tube(paint, Enumerable.Range(0, 9).Select(k => { float t = k / 8f; return root + aside * (0.045f * Mathf.Sin(t * 1.9f)) + V(bends * Mathf.Sin(t * 5f + turns), -length * t, bends * Mathf.Cos(t * 6f + turns)); }).ToArray(), t => 0.0046f + 0.0016f * t, 5);

    // ---- The sign

    const float SignHigh = 0.62f, SignFoot = 0.155f, SignHead = 0.095f, Leans = 15f;

    static GameObject Sign()
    {
        random = new System.Random(8);
        var model = new Model(SignName);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            int from = s.Count;
            Panel(s, side > 0f);
            s.Move(from, V(0f, 0f, side * SignHigh * Mathf.Sin(Leans * Mathf.Deg2Rad)), Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f) * Quaternion.Euler(-Leans, 0f, 0f), 1f);
        }
        // The hinge, and a string so that it cannot slide open.
        s.Tube(Yellow.Times(0.6f), 0.012f, 8, V(-SignHead + 0.01f, SignHigh * Mathf.Cos(Leans * Mathf.Deg2Rad) - 0.004f, 0f), V(SignHead - 0.01f, SignHigh * Mathf.Cos(Leans * Mathf.Deg2Rad) - 0.004f, 0f));
        foreach (float side in Sides) s.Tube(Bristle, new[] { V(side * 0.12f, 0.2f, -0.105f), V(side * 0.122f, 0.185f, 0f), V(side * 0.12f, 0.2f, 0.105f) }, _ => 0.0022f, 4);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    // One half, standing up from its foot with the words to +z.
    static void Panel(Sculpt s, bool isWhole)
    {
        int from = s.Count;
        float Half(float y) => Mathf.Lerp(SignFoot, SignHead, y / SignHigh);
        Vector3 At(float x, float y) => V(x, y, 0.0062f);
        const float hole = SignHigh - 0.055f;
        // Two feet with air between them, the board, and a hole to carry it by.
        new Volume().Block(V(0f, SignHigh / 2f, 0f), V(SignFoot, SignHigh / 2f, 0.006f), 0.0055f).Cut(V(SignFoot, 0f, 0f), V(SignHigh, SignFoot - SignHead, 0f)).Cut(V(-SignFoot, 0f, 0f), V(-SignHigh, SignFoot - SignHead, 0f)).CarveLimb(V(-0.07f, 0f, 0f), V(0.07f, 0f, 0f), 0.03f, 0.03f, 0.004f).CarveLimb(V(-0.03f, hole, 0f), V(0.03f, hole, 0f), 0.013f, 0.013f, 0.003f).Skin(s, Yellow, 0.0085f);
        // A border, a triangle with somebody who slips, and the words.
        s.Tube(Ink, new[] { At(-Half(0.07f) + 0.014f, 0.07f), At(-Half(0.53f) + 0.014f, 0.53f), At(Half(0.53f) - 0.014f, 0.53f), At(Half(0.07f) - 0.014f, 0.07f), At(-Half(0.07f) + 0.014f, 0.07f) }, _ => 0.0017f, 4);
        Ironwork.Write(s, Ink, "CAUTION", At(0f, 0.492f), Vector3.forward, Vector3.up, 0.028f, 0.0026f);
        s.Tube(Ink, new[] { At(-0.083f, 0.278f), At(0f, 0.443f), At(0.083f, 0.278f), At(-0.083f, 0.278f) }, _ => 0.0042f, 5);
        void Limb(float thick, params float[] xy) => s.Tube(Ink, thick, 6, Enumerable.Range(0, xy.Length / 2).Select(i => At(xy[i * 2], xy[i * 2 + 1])).ToArray());
        Limb(0.0085f, 0.012f, 0.392f, 0.0121f, 0.3921f);
        Limb(0.0068f, 0.006f, 0.371f, -0.011f, 0.332f);
        Limb(0.0038f, 0.006f, 0.367f, 0.03f, 0.362f, 0.041f, 0.347f);
        Limb(0.0038f, 0.003f, 0.366f, -0.02f, 0.372f, -0.03f, 0.358f);
        Limb(0.0046f, -0.011f, 0.332f, 0.014f, 0.324f, 0.036f, 0.309f);
        Limb(0.0046f, -0.011f, 0.332f, -0.014f, 0.31f, -0.036f, 0.299f);
        s.Tube(Ink, Enumerable.Range(0, 13).Select(i => At(-0.055f + i * 0.0092f, 0.29f + 0.0022f * Mathf.Sin(i * 1.6f))).ToArray(), _ => 0.0022f, 4);
        Ironwork.Write(s, Ink, "WET", At(0f, 0.213f), Vector3.forward, Vector3.up, 0.052f, 0.0052f);
        Ironwork.Write(s, Ink, "FLOOR", At(0f, 0.132f), Vector3.forward, Vector3.up, 0.052f, 0.0052f);
        // It stood in the wet for a long time.
        s.Shade(from, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(0.95f * Mathf.InverseLerp(0.2f, 0f, p.y) * (0.4f + Flesh.Noise(p, 25f)) + 0.6f * (Flesh.Noise(V(p.x * 3f, p.y * 0.7f, p.z), 13f) - 0.4f))));
        s.Stain(from, "#2c100b", isWhole ? 0.8f : 0f, At(0.06f, 0.44f), V(0.045f, 0.075f, 0.05f));
    }

    // Two more of them, shut, beside the bucket.
    static Sculpt Folded()
    {
        var s = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            int from = s.Count;
            Panel(s, i == 3);
            s.Move(from, V(0.2f + i * 0.0145f, Rail + 0.026f, MaidCart.WaterAt.z + 0.008f * (i / 2)), Quaternion.Euler(0f, i % 2 == 0 ? -90f : 90f, 0f) * Quaternion.Euler(i % 2 == 0 ? 1.5f : -1.5f, 0f, 0f), 0.93f);
        }
        s.Tube(Iron, 0.0045f, 6, V(HalfWide, 0.42f, 0.33f), V(0.185f, 0.42f, 0.3f), V(0.185f, 0.42f, 0.54f), V(HalfWide, 0.42f, 0.52f));
        return s;
    }

    // One flat square: the shader makes the water in it, with a radius of 1. MaidFloor scales it.
    static GameObject Puddle()
    {
        const float half = 1.36f;
        var model = new Model("Wet spot");
        var s = new Sculpt();
        int Corner(float x, float z) => s.Add(V(x * half, 0f, z * half), Vector3.up, Paint.Of("#000000"));
        (int a, int b, int c, int d) = (Corner(-1f, -1f), Corner(-1f, 1f), Corner(1f, 1f), Corner(1f, -1f));
        s.Triangle(a, b, c);
        s.Triangle(a, c, d);
        var renderer = model.Part("Film", null, Vector3.zero, s).GetComponent<MeshRenderer>();
        const string path = Model.Folder + "/Puddle.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/Puddle")) { enableInstancing = true }, path);
        (renderer.sharedMaterial, renderer.shadowCastingMode) = (material, UnityEngine.Rendering.ShadowCastingMode.Off);
        return model.Save();
    }

    // ---- All of it

    [MenuItem("Hotel/Night/Maid")]
    static void Again() => Debug.Log(All());

    public static string All()
    {
        GameObject[] made = { MaidModel.Build(), Cart(), Mop(), Sign(), Puddle() };
        return string.Join("\n", made.Select(Told));
    }

    static string Told(GameObject made)
    {
        Mesh[] meshes = made.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Concat(made.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(f => f.sharedMesh)).ToArray();
        return $"{made.name}: {meshes.Length} parts, {meshes.Sum(m => (long)m.GetIndexCount(0) / 3):N0} triangles; " + string.Join(", ", meshes.Select(m => $"{m.name} {m.GetIndexCount(0) / 3} ({m.lodCount})"));
    }
}
