using System.Linq;
using UnityEngine;
using static Stonework;

// What Gerald sells by two. As in ShopTools: origin below the middle, as it lies on his crate.
public static class ShopPairs
{
    static readonly Paint Rope = Paint.Of("#665638", 0.05f), Dark = Paint.Of("#40351f", 0.05f), Brass = Paint.Of("#544422", 0.3f, 0.55f).With(Pattern.Metal, "#2c2a18", 5f), Wood = Paint.Of("#35241a", 0.15f).With(Pattern.Wood, "#170e08", 3f), Leather = Paint.Of("#33231a", 0.15f).With(Pattern.Leather, "#170f0b", 3f), Red = Paint.Of("#4a1310", 0.05f);

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part(name, null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject[] All() => new[] { One("Rope", Coil()), One("Rope strung", Strung()), One("Bell", Bell()) };

    // Off the scaffold in the yard. Five times round, tied in two places; the hand takes it at +z.
    static Sculpt Coil()
    {
        var s = new Sculpt();
        const int Steps = 70;
        Lean.Cord(s, Rope, Enumerable.Range(0, Steps + 1).Select(i =>
        {
            float a = i / 14f * 2f * Mathf.PI, turn = i / 14f, far = 0.122f + 0.009f * Mathf.Sin(turn * 2.4f) + 0.004f * Mathf.Sin(a * 3f);
            return V(Mathf.Sin(a) * far, 0.012f + 0.0095f * turn + 0.004f * Mathf.Sin(a * 2f + turn), Mathf.Cos(a) * far);
        }).ToArray(), _ => 0.0105f, 5);
        // Every other strand is darker, so that it looks turned.
        s.Shade(0, (p, n, c) => c * (0.72f + 0.38f * Mathf.Clamp01(Mathf.Sin(Mathf.Atan2(p.x, p.z) * 46f + n.y * 2.6f) + 0.5f)));
        foreach (float side in Sides)
            for (int k = 0; k < 3; k++)
                Lean.Cord(s, Dark, Enumerable.Range(0, 8).Select(i => { float a = i / 7f * 2f * Mathf.PI; return V(side * (0.122f + Mathf.Cos(a) * 0.026f), 0.035f + Mathf.Sin(a) * 0.036f, (k - 1) * 0.011f); }).ToArray(), _ => 0.005f, 4);
        // The end with a red rag, for whoever has to find it in the dark.
        Lean.Cord(s, Rope, new[] { V(0.02f, 0.05f, -0.12f), V(0.05f, 0.03f, -0.15f), V(0.03f, 0.012f, -0.185f), V(-0.02f, 0.011f, -0.19f) }, _ => 0.0105f, 5);
        Lean.Cord(s, Red, new[] { V(-0.018f, 0.011f, -0.19f), V(-0.024f, 0.011f, -0.19f), V(-0.036f, 0.011f, -0.191f), V(-0.05f, 0.006f, -0.2f) }, t => t < 0.5f ? 0.0145f : 0.009f, 6);
        return s;
    }

    // One metre, for Tools to make as long as it has to be.
    static Sculpt Strung()
    {
        var s = new Sculpt();
        Lean.Cord(s, Rope, 0.011f, 6, V(0f, 0f, 0f), V(0f, 1f, 0f));
        return s;
    }

    // To call servants with. Somebody took the tongue out of it, and it still answers the other one.
    static Sculpt Bell()
    {
        var s = new Sculpt();
        s.Lathe(Brass, Vector3.zero, Vector3.up, 16, H(0.043f, 0.006f), H(0.047f, 0f), H(0.0485f, 0.004f), H(0.038f, 0.022f), H(0.031f, 0.045f), H(0.027f, 0.062f), H(0.016f, 0.073f), H(0.008f, 0.077f));
        foreach (float high in new[] { 0.018f, 0.052f }) s.Lathe(Brass.Times(0.7f), V(0f, high, 0f), Vector3.up, 14, H(high > 0.03f ? 0.029f : 0.0395f, -0.0018f), H(high > 0.03f ? 0.0315f : 0.042f, 0f), H(high > 0.03f ? 0.029f : 0.0395f, 0.0018f));
        s.Lathe(Wood, V(0f, 0.075f, 0f), Vector3.up, 10, H(0.0085f, 0f), H(0.013f, 0.004f), H(0.0085f, 0.012f), H(0.012f, 0.04f), H(0.0135f, 0.062f), H(0.0095f, 0.08f), H(0.014f, 0.088f), H(0.012f, 0.1f), H(0f, 0.105f));
        // A strap for around a wrist.
        Lean.Cord(s, Leather, Enumerable.Range(0, 11).Select(i => { float a = i / 10f * 2f * Mathf.PI; return V(Mathf.Sin(a) * 0.026f, 0.158f - (1f - Mathf.Cos(a)) * 0.034f, 0.014f + (1f - Mathf.Cos(a)) * 0.006f); }).ToArray(), _ => 0.0032f, 4);
        // Dents.
        s.Shade(0, (p, n, c) => c * (0.7f + 0.45f * Mathf.PerlinNoise(p.x * 60f + 9f, p.y * 45f + p.z * 50f + 4f)));
        return s;
    }
}
