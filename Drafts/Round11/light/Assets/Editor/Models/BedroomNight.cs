using System.Linq;
using UnityEngine;

// What the nights add to the bedroom: places where the key can lie, the ropes on the bed, the scratches inside the door and the stains on the blanket.
public static partial class Bedroom
{
    static readonly Paint Rope = Paint.Of("#8a7a5a", 0.05f).With(Pattern.Cloth, "#4c4029", 0.6f), RopeEnd = Paint.Of("#a0906c", 0.02f), Splinter = Paint.Of("#9b7b57", 0.05f), Gouge = Paint.Of("#1a100a", 0.05f), OldBlood = Paint.Of("#2a0d0b", 0.1f);

    public static GameObject[] NightThings() => new[]
    {
        // Under the round top of the bedroom table. The front looks along -z.
        Single("Night drawer", m =>
        {
            var s = new Sculpt();
            foreach (float side in Sides) s.Box(Wood, V(side * 0.158f, 0f, 0f), V(0.009f, 0.058f, 0.15f), 0.004f, null, 1);
            s.Box(Lying, V(0f, 0.053f, 0f), V(0.16f, 0.006f, 0.15f), 0.003f, null, 1);
            s.Box(Lying, V(0f, -0.053f, 0f), V(0.16f, 0.006f, 0.15f), 0.003f, null, 1);
            s.Box(Wood, V(0f, 0f, 0.144f), V(0.15f, 0.05f, 0.006f), 0.003f, null, 1);
            m.Part("Case", null, Vector3.zero, s);
            m.Part("Drawer", null, V(0f, 0f, -0.145f), Drawer(0.144f, 0.044f, 0.26f, Wood, Lying));
        }),
        // In the apron of the writing desk, in the turned desk's own places: the front looks along +z there, so along -z here.
        Single("Night desk drawer", m => m.Part("Drawer", null, Vector3.zero, Drawer(0.27f, 0.043f, 0.3f, Painted.Times(1.15f), Lying))),
        Single("Night box", m => m.Part("Box", null, Vector3.zero, Box())),
        // By number of the body, as thick as each of them is on the chest, the belly, the knees and the shins.
        Single("Night ropes 0", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.44f, new[] { -0.1f, 0.12f, 0.4f, 0.66f }, new[] { 0.43f, 0.46f, 0.27f, 0.19f }))),
        Single("Night ropes 1", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.23f, new[] { -0.1f, 0.12f, 0.42f, 0.78f }, new[] { 0.28f, 0.29f, 0.25f, 0.16f }))),
        Single("Night ropes 2", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.26f, new[] { -0.1f, 0.08f, 0.3f, 0.52f }, new[] { 0.27f, 0.37f, 0.24f, 0.18f }))),
        Single("Night ropes 3", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.44f, new[] { -0.1f, 0.12f, 0.42f, 0.78f }, new[] { 0.33f, 0.27f, 0.29f, 0.14f }))),
        Single("Night scratches", m => m.Part("Scratches", null, Vector3.zero, Scratches())),
    };

    // Open at the top. Origin in the middle of the front, that looks along -z; the rest is behind it.
    static Sculpt Drawer(float half, float high, float deep, Paint front, Paint inside)
    {
        var s = new Sculpt();
        s.Box(front, Vector3.zero, V(half, high, 0.01f), 0.006f, null, 1);
        foreach (float edge in Sides) s.Tube(Rubbed, 0.003f, 4, V(0.03f - half, edge * (high - 0.016f), -0.0105f), V(half - 0.03f, edge * (high - 0.016f), -0.0105f));
        foreach (float side in Sides) s.Box(inside, V(side * (half - 0.012f), -0.006f, deep / 2f), V(0.006f, high - 0.012f, deep / 2f), 0.002f, null, 1);
        s.Box(inside, V(0f, -0.006f, deep), V(half - 0.01f, high - 0.012f, 0.006f), 0.002f, null, 1);
        s.Box(inside, V(0f, 0.006f - high, deep / 2f), V(half - 0.01f, 0.005f, deep / 2f), 0.002f, null, 1);
        s.Lathe(Brass, V(0f, 0f, -0.009f), Vector3.back, 10, H(0.009f, 0f), H(0.007f, 0.01f), H(0.016f, 0.018f), H(0.014f, 0.027f), H(0f, 0.031f));
        return s;
    }

    // A crate without a lid that somebody pushed under the bed. The front looks along -z.
    static Sculpt Box()
    {
        const float x = 0.26f, z = 0.3f, high = 0.2f;
        var s = new Sculpt();
        s.Box(Raw.Times(0.55f), V(0f, 0.02f, 0f), V(x - 0.01f, 0.012f, z - 0.01f), 0.004f, null, 1);
        for (int row = 0; row < 2; row++)
        {
            float y = 0.055f + row * 0.095f;
            foreach (float side in Sides)
            {
                s.Box(Raw.Times(R(0.55f, 0.75f)), V(side * x, y, 0f), V(0.009f, 0.043f, z), 0.004f, Quaternion.Euler(0f, R(-0.6f, 0.6f), 0f), 1);
                s.Box(Raw.Times(R(0.55f, 0.75f)), V(0f, y, side * z), V(x + 0.008f, 0.043f, 0.009f), 0.004f, Quaternion.Euler(0f, 0f, R(-0.8f, 0.8f)), 1);
            }
        }
        foreach (float a in Sides) foreach (float b in Sides) s.Box(Raw.Times(0.45f), V(a * (x - 0.022f), high / 2f, b * (z - 0.022f)), V(0.013f, high / 2f - 0.004f, 0.013f), 0.003f, null, 1);
        // Something to pull at.
        s.Tube(Rope, Enumerable.Range(0, 9).Select(i => V(-0.08f + i * 0.02f, 0.13f - 0.05f * Mathf.Sin(i * Mathf.PI / 8f), -z - 0.012f - 0.012f * Mathf.Sin(i * Mathf.PI / 8f))).ToArray(), _ => 0.007f, 6);
        return s;
    }

    // Four times over whoever lies there. Origin on the blanket below the chest, the feet along +z.
    static Sculpt Ropes(float half, float[] at, float[] highs)
    {
        var s = new Sculpt();
        Vector3 Over(float t, float high, float z, float lean) { float a = t * Mathf.PI; return V(-half * Mathf.Cos(a) * (1f + 0.04f * Mathf.Sin(a * 3f)), high * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f) - 0.02f, z + lean * (t - 0.5f)); }
        float[] leans = { 0.06f, -0.08f, 0.09f, -0.06f };
        for (int i = 0; i < at.Length; i++)
        {
            float z = at[i], lean = leans[i], high = highs[i] + 0.02f;
            // Twice around the chest and the belly.
            for (int turn = 0; turn < (i < 2 ? 2 : 1); turn++)
                Lean.Cord(s, Rope, Enumerable.Range(0, 11).Select(k => Over(k / 10f, high, z + turn * 0.026f, lean * (turn == 0 ? 1f : 0.8f))).ToArray(), _ => 0.013f, 5);
        }
        // The knot, on the belly.
        Vector3 knot = V(0.02f, highs[1] + 0.015f, at[1] + 0.01f);
        for (int i = 0; i < 3; i++) Lean.Cord(s, Rope, Enumerable.Range(0, 8).Select(k => knot + Quaternion.Euler(R(-40f, 40f), i * 62f, R(-30f, 30f)) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.024f, 0f)).ToArray(), _ => 0.012f, 4);
        foreach (float side in Sides)
        {
            Vector3 end = knot + V(side * 0.11f, -0.03f, 0.09f);
            Lean.Cord(s, Rope, new[] { knot, knot + V(side * 0.05f, 0.025f, 0.03f), end, end + V(side * 0.008f, -0.003f, 0.007f) }, t => t > 0.99f ? 0f : 0.011f, 4);
            for (int i = 0; i < 2; i++) Lean.Cord(s, RopeEnd, 0.004f, 3, end, end + V(side * 0.03f + R(-0.015f, 0.015f), -0.012f + R(-0.01f, 0.01f), 0.025f + R(-0.015f, 0.015f)));
        }
        return s;
    }

    // Four nails at a time, from the inside. In the places of the leaf of the hall door: x from the hinge, and into the room along -z.
    static Sculpt Scratches()
    {
        var s = new Sculpt();
        void Nails(float x, float y, float length, float lean, float deep)
        {
            for (int nail = 0; nail < 4; nail++)
            {
                float from = y + (nail == 0 || nail == 3 ? -0.022f : 0f) + R(-0.012f, 0.012f), long_ = length * R(0.7f, 1f), wide = deep * R(0.75f, 1.1f), phase = R(0f, 6f), across = x + (nail - 1.5f) * 0.021f;
                Vector3 Along(float t) => V(across + lean * t * long_ + 0.0035f * Mathf.Sin(t * 5f + phase), from - t * long_, 0f);
                float Wide(float t) => wide * Mathf.Sin(Mathf.Clamp01(t * 1.15f + 0.06f) * Mathf.PI * 0.93f);
                const int steps = 9;
                for (int k = 0; k < steps; k++)
                {
                    float a = k / (float)steps, b = (k + 1f) / steps;
                    foreach ((Paint paint, float more, float off, float z) in new[] { (Splinter, 0.003f, 0.0016f, -0.004f), (Gouge, 0f, 0f, -0.005f) })
                        Flat(s, paint, Vector3.back, Along(a) + V(off - Wide(a) - more, 0f, z), Along(a) + V(off + Wide(a) + more, 0f, z), Along(b) + V(off + Wide(b) + more, 0f, z), Along(b) + V(off - Wide(b) - more, 0f, z));
                }
            }
        }
        // Around the ring where the lock is, and low down, where somebody had no strength left to stand.
        for (int i = 0; i < 9; i++) Nails(R(1.65f, 2.3f), R(1.62f, 1.78f), R(0.18f, 0.34f), R(-0.25f, 0.25f), R(0.0035f, 0.0055f));
        for (int i = 0; i < 6; i++) Nails(R(0.9f, 1.9f), R(0.92f, 1.08f), R(0.14f, 0.36f), R(-0.2f, 0.2f), R(0.003f, 0.0048f));
        for (int i = 0; i < 4; i++) Nails(R(1.5f, 2.2f), R(0.36f, 0.42f), R(0.12f, 0.2f), R(-0.35f, 0.35f), R(0.003f, 0.0045f));
        return s;
    }

    // Old, dry and never washed out: somebody lay here, and somebody else beside him.
    static Sculpt Soiled(Sculpt blanket)
    {
        (Vector2 at, Vector2 half, float much)[] spots = { (H(0.62f, 1.35f), H(0.42f, 0.34f), 1f), (H(0.5f, 1.85f), H(0.2f, 0.42f), 0.8f), (H(-0.75f, 1.6f), H(0.32f, 0.24f), 0.9f), (H(-0.35f, 2.35f), H(0.36f, 0.24f), 0.75f), (H(1.05f, 2.2f), H(0.2f, 0.36f), 0.8f) };
        blanket.Shade(0, (p, _, c) =>
        {
            float rough = 0.3f * Needle.Blotch(p, 9f) + 0.14f * Needle.Blotch(p, 31f), much = 0f;
            foreach (var spot in spots)
            {
                float far = new Vector2((p.x - spot.at.x) / spot.half.x, (p.z - spot.at.y) / spot.half.y).magnitude + rough;
                // Darkest at its edge, where it dried last.
                much = Mathf.Max(much, spot.much * (Mathf.SmoothStep(1f, 0f, (far - 0.92f) / 0.08f) * (0.72f + 0.28f * Mathf.SmoothStep(0f, 1f, (far - 0.6f) / 0.3f))));
            }
            return Color.Lerp(c, OldBlood.Color, much);
        });
        return blanket;
    }
}
