using System;
using System.Linq;
using UnityEngine;

// What is in his chest and what grows out of it: the heart, and a root for every player.
public static class WoodsTrunkCore
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- The heart

    // The middle and half the size of it, as the Heart of the host, so it lies in the same hands.
    public static readonly Vector3 Middle = V(-0.006f, 0.0997f, 0.0018f), Half = V(0.0752f, 0.0997f, 0.066f);

    // Flesh below and wood above: its vessels have become roots, and bark grows down over it.
    public static Sculpt Heart()
    {
        var bare = new Volume()
            .Ball(V(-0.014f, -0.008f, -0.008f), V(0.045f, 0.06f, 0.044f), 0.02f, Quaternion.Euler(0f, 0f, -24f)).Ball(V(0.014f, 0f, 0.014f), V(0.05f, 0.044f, 0.037f), 0.012f, Quaternion.Euler(0f, 0f, -38f))
            .Limb(V(-0.024f, -0.03f, 0f), V(-0.036f, -0.058f, 0.004f), 0.03f, 0.0165f, 0.02f).Ball(V(0.04f, 0.036f, -0.004f), V(0.026f, 0.03f, 0.029f), 0.008f).Ball(V(-0.043f, 0.036f, 0.004f), V(0.014f, 0.018f, 0.018f), 0.005f)
            .Ball(V(-0.012f, 0.04f, -0.02f), V(0.038f, 0.026f, 0.024f), 0.01f).Limb(V(-0.004f, 0.03f, 0.012f), V(-0.006f, 0.07f, 0.01f), 0.021f, 0.016f, 0.012f);
        float Wood(Vector3 p, out float crack, out float own)
        {
            crack = WoodsTrunkShape.Crack(p, 0.0075f, out own);
            return Flesh.Step(0.42f, 0.62f, Flesh.Step(-0.02f, 0.062f, p.y) + 0.7f * (Flesh.Noise(p, 34f) - 0.5f) + 0.3f * (own - 0.5f));
        }
        float Fibre(Vector3 p) => Flesh.Noise(V((p.x * 0.6f + p.y * 0.8f) * 230f, (p.y * 0.6f - p.x * 0.8f) * 34f, p.z * 110f), 1f);
        // The bare form stays, rays have to meet it without its lumps.
        var full = new Volume().Ball(V(0f, 0.006f, 0f), V(0.1f, 0.1f, 0.1f)).Fold(p =>
        {
            float at = bare.At(p), ball = (p - V(0f, 0.006f, 0f)).magnitude - 0.1f;
            if (Mathf.Abs(at) < 0.01f) at += 0.0035f * Wood(p, out float crack, out float own) * (0.4f - Flesh.Step(0f, 0.3f, crack) - own) + 0.0012f * (Fibre(p) - 0.5f) - 0.002f * (Flesh.Noise(p, 60f) - 0.5f);
            return at - ball;
        });
        var s = new Sculpt();
        full.Skin(s, Sculpt.Living, 0.0036f);
        Color flesh = Flesh.Of("#5e1412"), deep = Flesh.Of("#220406"), pale = Flesh.Of("#94453a"), clot = Flesh.Of("#120304"), high = Flesh.Of("#4d3a2c"), low = Flesh.Of("#0e0706"), fat = Flesh.Of("#8f7a4c");
        s.Coat(0, (p, n) =>
        {
            float wood = Wood(p, out float crack, out float own), furrow = Flesh.Bell(p.y - 0.021f + 0.12f * p.x, 0.007f) * Flesh.Step(0.35f, 0.6f, Flesh.Noise(p, 90f));
            Color meat = Color.Lerp(Color.Lerp(flesh, deep, 0.8f * Flesh.Step(0.4f, 0.75f, Flesh.Noise(p, 42f))), pale, 0.45f * Flesh.Step(0.5f, 0.85f, Fibre(p)));
            meat = Color.Lerp(Color.Lerp(meat, fat, 0.7f * furrow), clot, 0.75f * Flesh.Step(0.2f, 0.6f, wood) + 0.5f * Mathf.Clamp01(-n.y));
            return (Color.Lerp(meat, Color.Lerp(low, high * (0.6f + 0.8f * own), Flesh.Step(0.02f, 0.3f, crack)), wood), Mathf.Lerp(0.93f, 0.4f, wood), 0f);
        });
        int fresh = s.Count;
        Vector3 On(float a, float y)
        {
            Vector3 way = V(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad));
            return bare.Touch(V(y < 0f ? y * 0.5f : 0f, y, 0f) + way * 0.2f, -way);
        }
        for (int i = 0; i < 16; i++)
        {
            float a = i * 137.5f, own = Flesh.Noise(V(i * 3.3f, 1f, 1f), 1f), y = Mathf.Lerp(0.03f, 0f, own), turn = 70f * (own - 0.5f);
            Vector3[] path = Enumerable.Range(0, 7).Select(k => On(a + turn * k / 6f + 9f * Mathf.Sin(k * 1.7f + i), y - 0.058f * k / 6f * (0.6f + 0.5f * own))).ToArray();
            s.Cord(Sculpt.Living, 12, 5, t => Flesh.Bent(path, t), (r, c) => Mathf.Lerp(0.0028f, 0.0007f, r), Vector3.forward, (p, n, r, c) => Color.white);
        }
        s.Coat(fresh, (p, n) => (Color.Lerp(Flesh.Of("#2a0c18"), Flesh.Of("#66100f"), Flesh.Noise(p, 60f)), 0.9f, 0f));
        fresh = s.Count;
        // Torn roots where the great vessels were.
        (Vector3 at, Vector3 way, float thick)[] stumps = { (V(-0.005f, 0.055f, 0.01f), V(-0.3f, 1f, 0.2f), 0.0125f), (V(0.012f, 0.05f, -0.004f), V(0.35f, 1f, -0.1f), 0.013f), (V(0.042f, 0.05f, -0.008f), V(0.7f, 0.9f, 0.1f), 0.009f), (V(-0.035f, 0.045f, -0.01f), V(-0.8f, 0.8f, -0.1f), 0.0085f), (V(0.045f, 0.02f, -0.015f), V(1f, 0.25f, -0.4f), 0.007f), (V(-0.045f, 0.03f, 0.01f), V(-1f, 0.35f, 0.3f), 0.006f), (V(0f, 0.045f, -0.03f), V(0.1f, 0.7f, -0.8f), 0.008f) };
        for (int i = 0; i < stumps.Length; i++)
            for (int b = 0; b < 3; b++)
            {
                (Vector3 at, Vector3 way, float thick) = stumps[i];
                float own = Flesh.Noise(V(i * 4.1f, b * 2.3f, 6f), 1f), other = Flesh.Noise(V(i * 2.7f, b * 5.9f, 1f), 1f);
                way = way.normalized;
                Vector3 off = V(own - 0.5f, 0.3f * other, other - 0.5f);
                Vector3[] path = b == 0 ? new[] { at - way * 0.012f, at + way * 0.02f, at + way * 0.036f + off * 0.012f, at + way * 0.052f + off * 0.03f } : new[] { at + way * 0.014f, at + way * 0.03f + off * 0.02f, at + way * 0.048f + off * 0.06f, at + way * 0.055f + off * 0.1f };
                WoodsTrunkFace.Branch(s, path, thick * (b == 0 ? 1f : 0.42f), thick * (b == 0 ? 0.35f : 0.08f), b == 0 ? 14 : 10, b == 0 ? 10 : 5, i * 3 + b);
            }
        s.Coat(fresh, (p, n) => (Color.Lerp(low, high, Flesh.Noise(V(p.x, p.y * 0.4f, p.z), 190f)) * (0.7f + 0.6f * Flesh.Noise(p, 70f)), 0.45f, 0f));
        Vector3 least = s.Points[0], most = least;
        foreach (Vector3 p in s.Points) (least, most) = (Vector3.Min(least, p), Vector3.Max(most, p));
        Vector3 size = V(2f * Half.x / (most.x - least.x), 2f * Half.y / (most.y - least.y), 2f * Half.z / (most.z - least.z)), from = (least + most) / 2f;
        for (int i = 0; i < s.Count; i++) s.Points[i] = Middle + Vector3.Scale(s.Points[i] - from, size);
        return s;
    }

    // ---- The roots

    const float Long = WoodsTrunkRoot.Long, Inside = WoodsTrunkRoot.Inside;
    static float Meat(Vector3 p) => Flesh.Step(Inside + 0.45f, Inside - 0.2f, p.z + 0.5f * (Flesh.Noise(V(p.x * 3f, p.y * 3f, p.z), 6f) - 0.5f));

    // Along +z from deep in his chest to its end on the ground, in metres of the woods.
    public static Sculpt Root(int number)
    {
        var s = new Sculpt();
        float Thick(float t) => 0.056f * Mathf.Lerp(0.6f, 1f, Flesh.Step(0.28f, 0.6f, t)) * Mathf.Lerp(1f, 0.22f, Flesh.Step(0.62f, 1f, t)) * (0.78f + 0.44f * Flesh.Noise(V(t * 14f, number * 5f, 1f), 1f));
        Vector3 Wind(float t) => V(0.045f * (Flesh.Noise(V(t * 9f, number * 3f, 1f), 1f) - 0.5f), 0.045f * (Flesh.Noise(V(t * 9f, number * 3f, 6f), 1f) - 0.5f), t * Long);
        s.Cord(Sculpt.Living, 110, 14, Wind, (r, c) =>
        {
            Vector3 on = V(Mathf.Cos(c * 6.2832f), Mathf.Sin(c * 6.2832f), 0f);
            float turn = (c + r * 2.2f) * 2f * Mathf.PI, strings = 0.13f * Mathf.Abs(Mathf.Sin(turn * 2.5f + number)) + 0.1f * Mathf.Abs(Mathf.Sin(turn * 1.5f)), crack = Flesh.Step(0f, 0.3f, WoodsTrunkShape.Crack(V(on.x * 0.06f, r * Long, on.y * 0.06f + number), 0.018f, out _));
            return Thick(r) * (0.82f + strings + 0.14f * crack);
        }, V(0.1f, 1f, 0f), (p, n, r, c) => Color.white);
        for (int i = 0; i < 34; i++)
        {
            float own = Flesh.Noise(V(i * 3.7f, number, 1f), 1f), t = Mathf.Lerp(0.2f, 0.97f, (i + own) / 34f), a = i * 137.5f * Mathf.Deg2Rad, reach = Mathf.Lerp(0.06f, 0.26f, own);
            Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a), 0f), at = Wind(t);
            Vector3[] path = { at, at + way * (Thick(t) + reach * 0.3f) + V(0f, 0f, reach * 0.3f), at + way * (Thick(t) + reach * 0.5f) + V(0f, -reach * 0.35f, reach * 0.8f) };
            WoodsTrunkFace.Branch(s, path, Thick(t) * 0.22f, 0.002f, 9, 5, i);
        }
        Color flesh = Flesh.Of("#4f0f0d"), pale = Flesh.Of("#8a5140"), deep = Flesh.Of("#1a0304"), high = Flesh.Of("#57463a"), low = Flesh.Of("#0f0a08");
        s.Coat(0, (p, n) =>
        {
            float meat = Meat(p), crack = WoodsTrunkShape.Crack(V(p.x, p.z, p.y + number), 0.018f, out float own), fibre = Flesh.Noise(V(p.x * 2f, p.y * 2f, p.z * 0.12f), 85f);
            Color red = Color.Lerp(Color.Lerp(flesh, deep, Flesh.Step(0.35f, 0.7f, Flesh.Noise(p, 21f))), pale, 0.6f * Flesh.Step(0.5f, 0.8f, fibre)), tree = Color.Lerp(low, high * (0.6f + 0.7f * own), Flesh.Step(0.02f, 0.3f, crack));
            // Blood that ran on over the wood.
            float bled = 0.8f * Flesh.Step(Inside + 1.3f, Inside + 0.2f, p.z) * Flesh.Step(0.4f, 0.6f, fibre);
            return (Color.Lerp(Color.Lerp(tree, deep, bled), red, meat) * (0.75f + 0.45f * Flesh.Noise(p, 60f)), Mathf.Lerp(Mathf.Lerp(0.25f, 0.8f, bled), 0.93f, meat), 0f);
        });
        return s;
    }

    // Strings of meat between him and a root, straight along z over one metre. They are drawn out until they break.
    public static Sculpt Strings(int number)
    {
        var s = new Sculpt();
        for (int i = 0; i < 7; i++)
        {
            float own = Flesh.Noise(V(i * 3.1f, number * 7f, 2f), 1f), a = i * 2.4f + number, wide = Mathf.Lerp(0.05f, 0.1f, own);
            Vector3[] path = { V(Mathf.Cos(a) * wide, Mathf.Sin(a) * wide, 0f), V(Mathf.Cos(a) * wide * 0.75f, Mathf.Sin(a) * wide * 0.75f - 0.012f, 0.35f), V(Mathf.Cos(a + 0.5f) * 0.05f, Mathf.Sin(a + 0.5f) * 0.05f - 0.012f, 0.7f), V(Mathf.Cos(a + 0.8f) * 0.045f, Mathf.Sin(a + 0.8f) * 0.045f, 1f) };
            // Thin in the middle, as something that is about to break.
            s.Cord(Sculpt.Living, 12, 5, t => Flesh.Bent(path, t), (r, c) => Mathf.Lerp(0.0045f, 0.017f, Mathf.Pow(Mathf.Abs(2f * r - 1f), 1.7f)) * (0.6f + 0.7f * own), Vector3.up, (p, n, r, c) => Color.white);
        }
        s.Coat(0, (p, n) => (Color.Lerp(Flesh.Of("#7a1a15"), Flesh.Of("#a4564a"), Flesh.Bell(p.z - 0.5f, 0.25f)) * (0.6f + 0.7f * Flesh.Noise(p, 30f)), 0.95f, 0f));
        return s;
    }
}
