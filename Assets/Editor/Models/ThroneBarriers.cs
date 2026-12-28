using System.Linq;
using UnityEngine;

// What can be pushed over in the throne room, see ThronePillar. Both stand on their origin.
public static class ThroneBarriers
{
    // Of the pedestal: half its foot and its height. Of the cords: from the middle to a post, the foot of a post and its height.
    public const float Foot = 0.2f, High = 1.12f, Post = 0.7f, PostFoot = 0.155f, PostHigh = 1.02f;

    static readonly Paint Marble = Paint.Of("#a39a92", 0.5f).With(Pattern.Stone, "#6d646b", 0.4f), Dark = Paint.Of("#4a3238", 0.55f).With(Pattern.Stone, "#2a1b22", 0.5f), Gilt = Paint.Of("#a67c32", 0.6f, 0.8f).Worn(Pattern.Metal, 0.35f, 6f), Red = Paint.Of("#6b0f1c", 0.1f).With(Pattern.Cloth, "#33060d", 3f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float Spots(Vector3 p, float size) => Mathf.PerlinNoise(p.x * size + 31f, p.y * size + p.z * size * 0.7f + 17f);

    // A fluted half column with a gilded pine cone on it, as beside every important staircase.
    public static GameObject Pedestal()
    {
        var model = new Model("Throne pedestal");
        var s = new Sculpt();
        s.Box(Dark, V(0f, 0.045f, 0f), V(Foot, 0.045f, Foot), 0.008f, null, 3);
        s.Lathe(Marble, V(0f, 0.09f, 0f), Vector3.up, 40, H(0.178f, 0f), H(0.186f, 0.012f), H(0.186f, 0.024f), H(0.176f, 0.036f), H(0.158f, 0.041f), H(0.152f, 0.052f), H(0.157f, 0.062f), H(0.162f, 0.07f), H(0.157f, 0.08f), H(0.144f, 0.086f));
        // Twenty flutes that end round, above and below; it gets thinner to the top.
        s.Sheet(Marble, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wave = Mathf.Abs(Mathf.Sin(a * 10f)), ends = Mathf.Clamp01(Mathf.Min(r, 1f - r) * 14f), deep = 0.0125f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - wave, 2f))) * Mathf.SmoothStep(0f, 1f, ends), wide = Mathf.Lerp(0.14f, 0.124f, r * r) - deep;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), along = V(-way.z, 0f, way.x);
            return (way * wide + Vector3.up * Mathf.Lerp(0.172f, 0.78f, r), (way + along * (0.55f * Mathf.Cos(a * 10f) * Mathf.Sign(Mathf.Sin(a * 10f)) * ends)).normalized);
        }, 15, 161);
        s.Lathe(Gilt, V(0f, 0.775f, 0f), Vector3.up, 36, H(0.122f, 0f), H(0.134f, 0.006f), H(0.137f, 0.013f), H(0.134f, 0.02f), H(0.124f, 0.025f));
        s.Lathe(Marble, V(0f, 0.8f, 0f), Vector3.up, 40, H(0.124f, 0f), H(0.126f, 0.012f), H(0.146f, 0.026f), H(0.17f, 0.04f), H(0.178f, 0.052f));
        s.Box(Dark, V(0f, 0.868f, 0f), V(0.188f, 0.018f, 0.188f), 0.005f, null, 3);
        s.Lathe(Gilt, V(0f, 0.884f, 0f), Vector3.up, 28, H(0.085f, 0f), H(0.088f, 0.01f), H(0.07f, 0.02f), H(0.04f, 0.028f), H(0.034f, 0.04f), H(0.05f, 0.05f), H(0.058f, 0.056f));
        // The cone: scales in a spiral, each with its lip up.
        Vector3 Cone(float t, float a, float out_) { float wide = 0.075f * Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.62f, 3.05f, t)), 0.8f); return V(Mathf.Cos(a) * (wide + out_), 0.935f + 0.18f * t, Mathf.Sin(a) * (wide + out_)); }
        s.Sheet(Gilt, (r, c) => { float a = c * 2f * Mathf.PI; return (Cone(r, a, -0.006f), V(Mathf.Cos(a), 0.4f * (r - 0.3f), Mathf.Sin(a)).normalized); }, 14, 25);
        for (int i = 0; i < 88; i++)
        {
            float t = 0.02f + 0.94f * i / 88f, a = i * 2.39996f, size = 0.0165f * Mathf.Sqrt(Mathf.Max(0.12f, Mathf.Sin(Mathf.Lerp(0.6f, 2.9f, t))));
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Lathe(Gilt, Cone(t, a, -0.007f), (way + Vector3.up * 0.75f).normalized, 7, H(size, 0f), H(size * 0.85f, size * 0.7f), H(size * 0.35f, size * 1.25f), H(0f, size * 1.3f));
        }
        Worn(s, 0.02f);
        model.Part("Pedestal", null, Vector3.zero, s);
        return model.Save();
    }

    // Two posts and what hangs between them. Nobody ever stood behind it.
    public static GameObject Cords()
    {
        var model = new Model("Cord stand");
        var s = new Sculpt();
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 foot = V(side * Post, 0f, 0f);
            s.Lathe(Gilt, foot, Vector3.up, 40, H(0f, 0f), H(PostFoot, 0f), H(PostFoot, 0.008f), H(PostFoot - 0.008f, 0.014f), H(PostFoot - 0.02f, 0.017f), H(0.12f, 0.028f), H(0.075f, 0.042f), H(0.045f, 0.058f), H(0.03f, 0.08f), H(0.0215f, 0.1f), H(0.0215f, 0.115f), H(0.028f, 0.12f), H(0.028f, 0.13f), H(0.0195f, 0.136f));
            s.Lathe(Gilt, foot + Vector3.up * 0.135f, Vector3.up, 20, H(0.0185f, 0f), H(0.0185f, 0.3f), H(0.026f, 0.31f), H(0.028f, 0.325f), H(0.026f, 0.34f), H(0.0175f, 0.35f), H(0.0165f, 0.7f));
            s.Lathe(Gilt, foot + Vector3.up * 0.83f, Vector3.up, 24, H(0.0165f, 0f), H(0.03f, 0.008f), H(0.034f, 0.018f), H(0.034f, 0.042f), H(0.03f, 0.052f), H(0.02f, 0.06f), H(0.016f, 0.07f), H(0.022f, 0.078f));
            Vector2[] ball = Enumerable.Range(0, 11).Select(i => i / 10f * Mathf.PI).Select(a => H(Mathf.Sin(a) * 0.045f, 0.148f - Mathf.Cos(a) * 0.045f)).ToArray();
            s.Lathe(Gilt, foot + Vector3.up * 0.8f, Vector3.up, 24, ball);
            s.Lathe(Gilt, foot + Vector3.up * 0.985f, Vector3.up, 12, H(0.014f, 0f), H(0.009f, 0.01f), H(0.012f, 0.018f), H(0f, 0.034f));
            // The ring that the cord hangs from.
            Vector3 hook = foot + V(-side * 0.036f, 0.86f, 0f);
            s.Tube(Gilt, Enumerable.Range(0, 17).Select(i => i / 16f * 2f * Mathf.PI).Select(a => hook + V(-side * 0.012f + Mathf.Cos(a) * 0.017f, Mathf.Sin(a) * 0.017f, 0f)).ToArray(), _ => 0.0035f, 7);
        }
        Worn(s, 0.01f);
        // Thick as an arm and twisted, dark where it was touched most.
        const float reach = Post - 0.09f, sag = 0.3f;
        Vector3 At(float t) { float x = t * 2f - 1f; return V(x * reach, 0.835f - sag * (1f - x * x), 0.004f * Mathf.Sin(t * 9f)); }
        int cord = s.Count;
        s.Sheet(Red, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, turn = 3f * a - r * 2f * Mathf.PI * 30f;
            Vector3 along = (At(r + 0.01f) - At(r - 0.01f)).normalized, up = Vector3.Cross(along, Vector3.forward), out_ = up * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a);
            return (At(r) + out_ * (0.022f + 0.0034f * Mathf.Cos(turn)), (out_ + along * 0.45f * Mathf.Sin(turn)).normalized);
        }, 181, 19);
        s.Shade(cord, (p, n, c) => c * (0.6f + 0.6f * Spots(p, 30f)) * (n.y > 0.3f ? 1.12f : 0.9f));
        foreach (float t in new[] { 0f, 1f })
        {
            Vector3 way = (At(t) - At(t == 0f ? 0.03f : 0.97f)).normalized;
            s.Lathe(Gilt, At(t) - way * 0.02f, way, 16, H(0.027f, 0f), H(0.029f, 0.006f), H(0.027f, 0.03f), H(0.018f, 0.044f), H(0.008f, 0.052f), H(0.006f, 0.066f), H(0f, 0.068f));
        }
        model.Part("Cord stand", null, Vector3.zero, s);
        return model.Save();
    }

    // Dust on what lies up, dirt in every corner.
    static void Worn(Sculpt s, float low) => s.Shade(0, (p, n, c) =>
    {
        float dirt = Mathf.SmoothStep(0f, 1f, Spots(p, 24f) * 2.2f - 0.95f);
        Color own = Color.Lerp(c * (0.82f + 0.36f * Spots(p, 55f)), new Color(0.07f, 0.045f, 0.03f), 0.45f * dirt + 0.35f * Mathf.Clamp01((low + 0.04f - p.y) / 0.05f));
        own = Color.Lerp(own, new Color(0.42f, 0.38f, 0.34f), 0.3f * Mathf.Clamp01(n.y * 2f - 1f));
        return new Color(own.r, own.g, own.b, c.a);
    });
}
