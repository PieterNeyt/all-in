using System.Linq;
using UnityEngine;
using static Stonework;

// What Gerald sells. Everything lies as it lies on his plank: origin below the middle, the end that does the work points to +z.
public static class ShopTools
{
    static readonly Paint Rust = Paint.Of("#4a3022", 0.12f, 0.2f).With(Pattern.Metal, "#24150e", 6f), Dull = Paint.Of("#5c5f60", 0.3f, 0.5f).With(Pattern.Metal, "#2b211b", 5f), Black = Paint.Of("#16130f", 0.15f), Tape = Paint.Of("#6e6650", 0.1f), Rubber = Paint.Of("#1b1917", 0.1f),
        Brass = Paint.Of("#544422", 0.3f, 0.55f).With(Pattern.Metal, "#2c2a18", 5f), Stick = Paint.Of("#4d3a28", 0.1f).With(Pattern.Wood, "#241a11", 3f), Straw = Paint.Of("#6d5a37", 0.05f), Straw2 = Paint.Of("#4a3c25", 0.05f), Rope = Paint.Of("#6b5a40", 0.05f), Skin = Paint.Of("#33201b", 0.05f),
        Lens = Paint.Of("#c6d6de", 0.7f), Green = Paint.Of("#24452a", 0.7f), Leather = Paint.Of("#33231a", 0.15f).With(Pattern.Leather, "#170f0b", 3f), Paper = Paint.Of("#75684a", 0.05f).With(Pattern.Paper, "#5b4c30", 2f), Ink = Paint.Of("#2a0d0b", 0.1f), Bottle = Paint.Of("#3d4a3a", 0.2f, 0.3f).With(Pattern.Metal, "#2a1a11", 5f), Wax = Paint.Of("#4a0f10", 0.3f);

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part(name, null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject[] All() => new[] { One("Torch", Torch()), One("Night goggles", Goggles()), One("Horn", Horn()), One("Broom", Broom()), One("Dynamite", Dynamite()), One("Spell", Spell()), One("Welder", Welder()), One("Crowbar", Crowbar()) };

    static Vector3[] Bend(int pieces, System.Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).ToArray();

    // A dented tin tube, mended with tape.
    static Sculpt Torch()
    {
        var s = new Sculpt();
        const float r = 0.021f, high = 0.034f;
        s.Lathe(Dull, V(0f, high, -0.115f), Vector3.forward, 12, H(0f, 0f), H(r * 0.9f, 0.002f), H(r, 0.012f), H(r, 0.15f), H(0.033f, 0.185f), H(0.034f, 0.222f), H(0.029f, 0.224f), H(0.024f, 0.208f));
        s.Lathe(Lens, V(0f, high, 0.092f), Vector3.forward, 12, H(0.026f, 0f), H(0.014f, 0.005f), H(0f, 0.006f));
        for (int i = 0; i < 5; i++) s.Lathe(Rust, V(0f, high, -0.095f + i * 0.009f), Vector3.forward, 10, H(r, -0.0025f), H(r + 0.0022f, 0f), H(r, 0.0025f));
        foreach ((float z, float wide) in new[] { (-0.03f, 0.013f), (-0.008f, 0.009f) }) s.Lathe(Tape, V(0f, high, z), V(0.12f, 0.05f, 1f), 10, H(r, -wide), H(r + 0.002f, -wide), H(r + 0.0024f, wide), H(r, wide));
        s.Box(Black, V(0f, high + r + 0.002f, 0.015f), V(0.005f, 0.004f, 0.012f), 0.002f, null, 1);
        s.Tube(Rope, 0.0025f, 4, Bend(7, t => V(Mathf.Sin(t * 6.28f) * 0.018f, 0.032f - 0.028f * Mathf.Sin(t * Mathf.PI), -0.112f - Mathf.Sin(t * Mathf.PI) * 0.05f)));
        return s;
    }

    // Two old camera lenses on a welder's mask, with the battery hanging at the strap.
    static Sculpt Goggles()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Vector3 at = V(side * 0.036f, 0.042f, 0f);
            s.Lathe(Leather, at, Vector3.forward, 12, H(0.036f, -0.012f), H(0.037f, 0.004f), H(0.031f, 0.012f));
            s.Lathe(Brass, at, Vector3.forward, 12, H(0.03f, 0.005f), H(0.03f, 0.034f), H(0.033f, 0.036f), H(0.033f, 0.046f), H(0.026f, 0.047f), H(0.024f, 0.036f));
            s.Lathe(Green, at + V(0f, 0f, 0.037f), Vector3.forward, 12, H(0.026f, 0f), H(0.013f, 0.006f), H(0f, 0.007f));
            s.Lathe(Rust, at + V(side * 0.03f, 0.012f, 0.02f), V(side, 0f, 0f), 6, H(0.007f, 0f), H(0.007f, 0.01f), H(0f, 0.011f));
        }
        s.Box(Brass, V(0f, 0.045f, 0.014f), V(0.009f, 0.006f, 0.006f), 0.003f, null, 1);
        // The strap lies behind it in a loop that has slipped.
        Vector3[] strap = Bend(14, t => { float a = Mathf.Lerp(0.05f, 0.95f, t) * Mathf.PI; return V(Mathf.Cos(a) * 0.076f, Mathf.Lerp(0.042f, 0.017f, Mathf.Sin(a)), -0.004f - Mathf.Sin(a) * 0.115f); });
        for (int i = 0; i < strap.Length - 1; i++) s.Beam(Leather, strap[i], strap[i + 1], 0.0025f, 0.012f);
        s.Box(Bottle, V(0.062f, 0.018f, -0.085f), V(0.02f, 0.018f, 0.03f), 0.004f, Quaternion.Euler(0f, 25f, 0f), 1);
        s.Tube(Black, 0.0028f, 5, V(0.058f, 0.034f, -0.075f), V(0.095f, 0.045f, -0.04f), V(0.07f, 0.062f, 0.005f), V(0.045f, 0.076f, 0.012f));
        return s;
    }

    // From an old car: a trumpet with a ball that has cracked.
    static Sculpt Horn()
    {
        var s = new Sculpt();
        const float high = 0.056f;
        s.Lathe(Brass, V(0f, high, -0.06f), V(0f, 0.02f, 1f), 14, H(0.011f, 0f), H(0.011f, 0.05f), H(0.016f, 0.12f), H(0.03f, 0.175f), H(0.056f, 0.208f), H(0.054f, 0.21f), H(0.026f, 0.176f), H(0.008f, 0.12f));
        s.Lathe(Rust, V(0f, high, -0.06f), Vector3.forward, 10, H(0.017f, -0.006f), H(0.018f, 0.004f), H(0.012f, 0.01f));
        s.Lathe(Skin, V(0f, high - 0.012f, -0.062f), Vector3.back, 12, H(0.012f, 0f), H(0.025f, 0.012f), H(0.041f, 0.045f), H(0.042f, 0.068f), H(0.03f, 0.098f), H(0.012f, 0.111f), H(0f, 0.113f));
        s.Tube(Brass, 0.0045f, 5, V(0f, high - 0.008f, 0.02f), V(0f, 0.012f, 0.03f), V(0f, 0.006f, 0.06f), V(0f, 0.012f, 0.085f), V(0f, high - 0.018f, 0.09f));
        return s;
    }

    // A witch would be ashamed of it. 1.35 m.
    static Sculpt Broom()
    {
        Seed(71);
        var s = new Sculpt();
        Vector3 On(float z) => V(0.008f * Mathf.Sin(z * 5f), 0.034f + 0.006f * Mathf.Sin(z * 7f + 1f), z);
        s.Lathe(Stick, On(-0.72f), Vector3.back, 7, H(0.0135f, 0f), H(0.009f, 0.008f), H(0f, 0.009f));
        Lean.Cord(s, Stick, Bend(9, t => On(Mathf.Lerp(-0.72f, 0.3f, t))), t => 0.0135f + 0.0018f * Mathf.Sin(t * 19f), 7);
        Lean.Cord(s, Tape, new[] { On(-0.406f), On(-0.4f), On(-0.34f), On(-0.334f) }, t => t < 0.1f || t > 0.9f ? 0.013f : 0.0165f, 7);
        for (int i = 0; i < 48; i++)
        {
            float a = R(0f, 6.28f), wide = Mathf.Sqrt(R(0f, 1f)), length = R(0.27f, 0.37f) * (i % 9 == 0 ? 0.6f : 1f);
            Vector3 root = On(0.22f) + V(Mathf.Cos(a) * 0.02f * wide, Mathf.Sin(a) * 0.016f * wide, 0f), tip = V(Mathf.Cos(a) * 0.13f * wide + R(-0.015f, 0.015f), 0.034f + Mathf.Sin(a) * 0.029f * wide, 0.24f + length), half = Vector3.Lerp(root, tip, 0.45f) + V(Mathf.Cos(a) * 0.014f, 0f, 0f);
            Lean.Cord(s, i % 3 == 0 ? Straw2 : Straw, new[] { root, half, tip }, t => Mathf.Lerp(0.0065f, 0.0024f, t), 3);
        }
        foreach (float z in new[] { 0.245f, 0.285f, 0.33f }) s.Lathe(z > 0.3f ? Skin : Rope, V(0f, 0.034f, z), Vector3.forward, 8, H(0.02f + (z - 0.24f) * 0.3f, -0.006f), H(0.027f + (z - 0.24f) * 0.3f, 0f), H(0.02f + (z - 0.24f) * 0.3f, 0.006f));
        return s;
    }

    // Seven sticks that have been sweating for years.
    public static Sculpt Dynamite()
    {
        var s = new Sculpt();
        const float r = 0.0165f, half = 0.095f;
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.PI / 3f;
            Vector3 at = i == 6 ? Vector3.zero : V(Mathf.Cos(a), Mathf.Sin(a), 0f) * r * 2.03f;
            at += V(0f, 0.047f, (i % 3 - 1) * 0.004f);
            s.Lathe(Skin.Times(0.8f + 0.12f * (i % 4)).Worn(Pattern.Paper, 0.35f, 4f), at + V(0f, 0f, -half), Vector3.forward, 9, H(0f, 0f), H(r * 0.8f, 0f), H(r, 0.004f), H(r, half * 2f - 0.004f), H(r * 0.8f, half * 2f), H(0f, half * 2f - 0.003f));
            if (i % 2 == 0) s.Tube(Rope, 0.0022f, 3, at + V(0f, 0f, half), at + V(0f, 0.004f, half + 0.02f), V(0f, 0.062f, half + 0.045f));
        }
        foreach (float z in new[] { -0.05f, 0.045f })
            for (int k = 0; k < 2; k++) s.Tube(k == 0 ? Tape : Rope, Bend(12, t => V(Mathf.Cos(t * 6.28f) * 0.0515f, 0.047f + Mathf.Sin(t * 6.28f) * 0.047f, z + k * 0.013f)), _ => k == 0 ? 0.0035f : 0.0028f, 4);
        s.Tube(Rope, Bend(10, t => V(Mathf.Sin(t * 5f) * 0.03f, 0.062f + 0.035f * Mathf.Sin(t * Mathf.PI) - 0.05f * t, half + 0.045f + 0.07f * Mathf.Sin(t * 2.6f))), _ => 0.003f, 4);
        return s;
    }

    // Letters nobody taught anybody. Also for the seal on the door: strokes in a square of 1 by 1.
    public static readonly Vector2[][][] Signs = new[]
    {
        "0 1,0 0,.6 -.2|0 .5,.6 .7", "0 0,.5 1,1 0|.5 1,.5 -.3", "0 1,1 .6,0 .3,1 0", ".5 0,.5 1|0 .8,1 .8|.2 .35,.8 .5", "0 0,.2 1,.8 1,1 0|.5 .5,.5 -.2", "0 1,1 1,.3 0|.1 .5,.9 .4", ".1 0,.1 1,.9 .5,.1 .4|.6 .2,1 -.2", "0 .5,.5 1,1 .5,.5 0,0 .5|.5 .5,.5 .45",
    }.Select(sign => sign.Split('|').Select(line => line.Split(',').Select(p => { float[] n = p.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return H(n[0] - 0.5f, n[1] - 0.5f); }).ToArray()).ToArray()).ToArray();

    // Curled at the ends, brown at the edges. It lies flat; the wax hangs at the bottom.
    static Sculpt Spell()
    {
        var s = new Sculpt();
        float High(float x, float z) => 0.004f + 0.03f * Mathf.Pow(Mathf.Abs(z) / 0.12f, 6f) + 0.006f * Mathf.Pow(Mathf.Abs(x) / 0.08f, 4f) * (1f + Mathf.Sin(z * 40f));
        int first = s.Count;
        foreach (float side in Sides)
            s.Sheet(Paper, (r, c) =>
            {
                float torn = 1f + 0.05f * Mathf.Sin(r * 31f) * Mathf.Sin(r * 13f), x = (c * 2f - 1f) * 0.08f * torn, z = (r * 2f - 1f) * 0.12f;
                Vector3 slope = V(High(x - 0.002f, z) - High(x + 0.002f, z), 0.004f, High(x, z - 0.002f) - High(x, z + 0.002f)).normalized;
                return (V(x, High(x, z) + side * 0.0007f, z), slope * side);
            }, 15, 9);
        s.Shade(first, (p, n, c) => c * Mathf.Lerp(1f, 0.35f, Mathf.SmoothStep(0.055f, 0.082f, Mathf.Abs(p.x)) + Mathf.SmoothStep(0.09f, 0.125f, Mathf.Abs(p.z))));
        for (int i = 0; i < 20; i++)
            foreach (Vector2[] line in Signs[(i * 5 + i / 4) % Signs.Length])
                for (int k = 1; k < line.Length; k++)
                {
                    Vector3 On(Vector2 p) { float x = -0.048f + i % 5 * 0.024f + p.x * 0.015f, z = 0.07f - i / 5 * 0.034f + p.y * 0.019f; return V(x, High(x, z) + 0.0016f, z); }
                    s.Beam(Ink, On(line[k - 1]), On(line[k]), 0.0011f, 0.0006f);
                }
        s.Lathe(Wax, V(0.02f, 0.006f, -0.082f), Vector3.up, 11, H(0.018f, 0f), H(0.017f, 0.004f), H(0.012f, 0.0045f), H(0f, 0.0035f));
        return s;
    }

    // Two small bottles in a crate frame, a hose, and a burner that hangs over them.
    static Sculpt Welder()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Paint paint = side < 0f ? Bottle : Rust;
            Vector3 foot = V(side * 0.052f, 0.012f, -0.02f);
            s.Lathe(paint, foot, Vector3.up, 12, H(0.045f, 0f), H(0.045f, 0.2f), H(0.034f, 0.236f), H(0.014f, 0.25f), H(0.014f, 0.262f));
            s.Lathe(Brass, foot + V(0f, 0.262f, 0f), Vector3.up, 7, H(0.018f, 0f), H(0.018f, 0.014f), H(0.008f, 0.018f), H(0.008f, 0.03f), H(0.022f, 0.031f), H(0.022f, 0.038f), H(0f, 0.039f));
            Lean.Cord(s, side < 0f ? Black : Skin, Bend(9, t => Vector3.Lerp(foot + V(0f, 0.27f, 0.014f), V(side * 0.006f, 0.19f, 0.105f), t) + V(side * 0.035f, -0.06f, 0.055f) * Mathf.Sin(t * Mathf.PI)), _ => 0.0055f, 5);
        }
        foreach (float y in new[] { 0.05f, 0.18f }) for (int k = 0; k < 4; k++) { float a = k * 90f; Quaternion q = Quaternion.Euler(0f, a, 0f); bool isLong = k % 2 == 0; Lean.Slab(s, Dull, V(0f, y, -0.02f) + q * V(0f, 0f, isLong ? 0.05f : 0.101f), V(isLong ? 0.104f : 0.052f, 0.01f, 0.003f), 0.002f, q); }
        Lean.Slab(s, Dull, V(0f, 0.006f, -0.02f), V(0.104f, 0.052f, 0.006f), 0.003f, Quaternion.Euler(-90f, 0f, 0f));
        Lean.Cord(s, Dull, 0.006f, 6, V(-0.1f, 0.18f, -0.02f), V(-0.093f, 0.3f, -0.02f), V(-0.07f, 0.33f, -0.02f), V(0.07f, 0.33f, -0.02f), V(0.093f, 0.3f, -0.02f), V(0.1f, 0.18f, -0.02f));
        Lean.Cord(s, Brass, new[] { V(0f, 0.176f, 0.092f), V(0f, 0.18f, 0.095f), V(0f, 0.245f, 0.15f), V(0f, 0.249f, 0.153f) }, t => t < 0.1f || t > 0.9f ? 0f : 0.009f, 7);
        Lean.Cord(s, Dull, new[] { V(0f, 0.245f, 0.15f), V(0f, 0.274f, 0.174f), V(0f, 0.285f, 0.19f), V(0f, 0.284f, 0.208f), V(0f, 0.265f, 0.225f), V(0f, 0.263f, 0.2265f) }, t => t > 0.99f ? 0f : Mathf.Lerp(0.0065f, 0.0035f, t), 6);
        return s;
    }

    // 62 cm of iron that has opened more than doors.
    static Sculpt Crowbar()
    {
        var s = new Sculpt();
        Vector3[] line = { V(0f, 0.02f, -0.31f), V(0f, 0.011f, -0.26f), V(0f, 0.011f, 0.2f), V(0f, 0.02f, 0.25f), V(0f, 0.05f, 0.283f), V(0f, 0.085f, 0.28f), V(0f, 0.108f, 0.252f) };
        s.Tube(Rust, line, t => 0.0115f, 6);
        foreach (float side in Sides) s.Prism(Dull, line[6] + V(side * 0.006f, -0.004f, 0.004f), H(0.0052f, 0.009f), line[6] + V(side * 0.0085f, 0.012f, -0.038f), H(0.0045f, 0.002f));
        s.Prism(Dull, line[0] + V(0f, 0f, 0.012f), H(0.012f, 0.008f), line[0] + V(0f, 0.008f, -0.045f), H(0.016f, 0.0015f));
        s.Tube(Leather, 0.0132f, 6, V(0f, 0.012f, -0.2f), V(0f, 0.012f, -0.1f));
        // The last one who used it.
        s.Shade(0, (p, n, c) => p.z > 0.2f && Mathf.Sin(p.x * 900f + p.y * 300f + p.z * 200f) > 0.1f ? Color.Lerp(c, new Color(0.05f, 0.004f, 0.004f), 0.6f) : c);
        return s;
    }
}
