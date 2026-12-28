using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// The basket of the cleaning lady with what guests lost, in the great hall. Its back is at -z, against the wall. A part of the bomb lies on top of it, see LostBasket.
public static class LostBasketModel
{
    public const string Name = "Lost basket";
    // Of the rim.
    public const float Wide = 1.06f, Deep = 0.7f, High = 0.42f;
    const float Narrow = 0.86f, Filled = 0.24f;
    const int Bands = 6;

    static readonly Paint
        Willow = Paint.Of("#8a6a40", 0.12f), Shadow = Paint.Of("#1b130b", 0.03f), Linen = Paint.Of("#77715f", 0.03f).With(Pattern.Cloth, "#474234", 1.5f),
        Leather = Paint.Of("#3a2517", 0.45f), Black = Paint.Of("#1a1716", 0.5f), Red = Paint.Of("#7c2a26", 0.5f), Sole = Paint.Of("#120d0a", 0.1f), Inside = Paint.Of("#0b0807", 0.02f),
        Gum = Paint.Of("#a8514f", 0.7f), Tooth = Paint.Of("#d8ceae", 0.7f), Card = Paint.Of("#c7b88f", 0.05f), Ink = Paint.Of("#17120f", 0.2f), String = Paint.Of("#6d5a3a", 0.05f);

    static readonly float[] Sides = { -1f, 1f };

    [MenuItem("Hotel/Parts/Lost basket")]
    static void Make() => Debug.Log(All());

    public static string All()
    {
        Seed(41);
        var model = new Model(Name);
        var s = new Sculpt();
        Wicker(s);
        Laundry(s);
        Shoe(s, Leather, V(-0.38f, 0.25f, 0.2f), Quaternion.Euler(-12f, 62f, 8f), 0.29f);
        Shoe(s, Leather, V(-0.36f, 0.27f, -0.2f), Quaternion.Euler(6f, 118f, 84f), 0.29f);
        Shoe(s, Red, V(0.06f, 0.25f, 0.22f), Quaternion.Euler(-4f, 100f, -10f), 0.18f);
        Shoe(s, Black, V(0.38f, 0.25f, -0.17f), Quaternion.Euler(-18f, -35f, 6f), 0.27f);
        Teeth(s, V(0.33f, 0.268f, 0.2f), Quaternion.Euler(0f, 24f, 0f));
        Teeth(s, V(0f, 0.27f, -0.21f), Quaternion.Euler(8f, -40f, 0f));
        Tag(s);
        s.WithoutUnseen(Vector3.forward);
        model.Part("Basket", null, Vector3.zero, s);
        return Model.Report(model.Save(), 1600);
    }

    // On a side of the basket: along from -1 to 1, up from 0 to 1.
    static Vector3 On(bool isLong, float side, float along, float up, float outward)
    {
        float grows = Mathf.Lerp(Narrow, 1f, up), x = Wide / 2f * grows, z = Deep / 2f * grows;
        return isLong ? V(along * x, up * High, side * (z + outward)) : V(side * (x + outward), up * High, along * z);
    }

    // Bands that lean outwards at the bottom: their shadow lines make it woven. The stakes go over and under.
    static void Wicker(Sculpt s)
    {
        foreach (bool isLong in new[] { true, false })
            foreach (float side in Sides)
            {
                Vector3 outward = isLong ? V(0f, 0f, side) : V(side, 0f, 0f);
                int parts = isLong ? 5 : 3;
                for (int i = 0; i < Bands; i++)
                    for (int k = 0; k < parts; k++)
                    {
                        float from = k * 2f / parts - 1f, to = (k + 1) * 2f / parts - 1f, low = i / (float)Bands, high = (i + 1f) / Bands, bulge = (i + k) % 2 == 0 ? 0.013f : 0.002f;
                        Flat(s, Willow.Times(R(0.7f, 1.15f)), outward + Vector3.down * 0.25f, On(isLong, side, from, low, bulge + 0.006f), On(isLong, side, to, low, bulge + 0.006f), On(isLong, side, to, high, bulge), On(isLong, side, from, high, bulge));
                    }
                for (int k = 1; k < parts; k++)
                {
                    float at = k * 2f / parts - 1f;
                    Lean.Stroke(s, Willow.Times(0.55f), On(isLong, side, at, 0f, 0.021f), On(isLong, side, at, 1f, 0.016f), outward, 0.011f);
                }
                Flat(s, Shadow, -outward, On(isLong, side, -1f, Filled / High * 0.6f, -0.015f), On(isLong, side, 1f, Filled / High * 0.6f, -0.015f), On(isLong, side, 1f, 1f, -0.015f), On(isLong, side, -1f, 1f, -0.015f));
            }
        Vector3[] corners = { V(-1f, 1f, -1f), V(1f, 1f, -1f), V(1f, 1f, 1f), V(-1f, 1f, 1f) };
        foreach (Vector3 c in corners) Lean.Cord(s, Willow.Times(0.6f), 0.017f, 5, V(c.x * Wide / 2f * Narrow, 0f, c.z * Deep / 2f * Narrow), V(c.x * Wide / 2f, High, c.z * Deep / 2f));
        // The rim goes round and ends where it begins.
        const int steps = 20;
        Vector3 Rim(int i)
        {
            float a = i * 2f * Mathf.PI / steps, x = Mathf.Cos(a), z = Mathf.Sin(a), square = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 8f) + Mathf.Pow(Mathf.Abs(z), 8f), -0.125f);
            return V(x * square * Wide / 2f, High + 0.004f * Mathf.Sin(a * 3f), z * square * Deep / 2f);
        }
        Lean.Cord(s, Willow.Times(0.85f), Enumerable.Range(0, steps + 1).Select(Rim).ToArray(), _ => 0.023f, 6);
        foreach (float side in Sides) Lean.Cord(s, Willow.Times(0.75f), 0.014f, 5, V(side * Wide / 2f, High, -0.12f), V(side * (Wide / 2f + 0.045f), High + 0.05f, -0.07f), V(side * (Wide / 2f + 0.045f), High + 0.05f, 0.07f), V(side * Wide / 2f, High, 0.12f));
    }

    static float Heap(float x, float z) => Filled + 0.022f * Mathf.Sin(x * 9f + 1f) * Mathf.Cos(z * 11f) + 0.012f * Mathf.Sin(x * 21f + z * 14f);

    static void Laundry(Sculpt s) => s.Sheet(Linen, (r, c) =>
    {
        float x = Mathf.Lerp(-0.5f, 0.5f, c) * Wide * 0.95f, z = Mathf.Lerp(0.5f, -0.5f, r) * Deep * 0.95f;
        const float e = 0.01f;
        return (V(x, Heap(x, z), z), V(Heap(x - e, z) - Heap(x + e, z), 2f * e, Heap(x, z - e) - Heap(x, z + e)).normalized);
    }, 8, 11);

    // Rings from the heel to the toe; the toe looks along +z. Open at the ankle.
    static void Shoe(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float length)
    {
        // Along, half width, height, as parts of the length.
        Vector3[] rings = { V(-0.5f, 0.09f, 0.3f), V(-0.42f, 0.14f, 0.34f), V(-0.12f, 0.13f, 0.32f), V(0.06f, 0.16f, 0.22f), V(0.28f, 0.175f, 0.17f), V(0.44f, 0.12f, 0.12f), V(0.5f, 0.02f, 0.06f) };
        const int around = 8;
        s.Sheet(paint, (r, c) =>
        {
            Vector3 ring = rings[Mathf.RoundToInt(r * (rings.Length - 1))];
            float a = c * Mathf.PI;
            Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
            return (at + turn * (V(way.x * ring.y, way.y * ring.z, ring.x) * length), turn * V(way.x, way.y * 0.8f, r < 0.1f ? -1f : r > 0.8f ? 0.8f : 0.15f).normalized);
        }, rings.Length, around + 1);
        Flat(s, Sole, turn * Vector3.down, rings.Select(p => at + turn * (V(p.y * 1.08f, 0f, p.x) * length)).Concat(rings.Reverse().Select(p => at + turn * (V(-p.y * 1.08f, 0f, p.x) * length))).ToArray());
        Flat(s, Inside, turn * Vector3.up, new[] { (-0.09f, -0.4f), (0.09f, -0.4f), (0.1f, -0.2f), (0f, -0.08f), (-0.1f, -0.2f) }.Select(p => at + turn * (V(p.Item1, 0.345f, p.Item2) * length)).ToArray());
    }

    // An upper and a lower row, a little open.
    static void Teeth(Sculpt s, Vector3 at, Quaternion turn)
    {
        foreach (float row in Sides)
        {
            Vector3 On(float share, float size, float high)
            {
                float a = Mathf.Lerp(-100f, 100f, share) * Mathf.Deg2Rad;
                return at + turn * (V(Mathf.Sin(a) * 0.036f * size, 0.022f + row * high, Mathf.Cos(a) * 0.04f * size) + V(0f, row * 0.006f * Mathf.Cos(a), 0f));
            }
            Lean.Cord(s, Gum, Enumerable.Range(0, 8).Select(i => On(i / 7f, 1f, 0.014f)).ToArray(), _ => 0.009f, 5);
            for (int i = 0; i < 8; i++)
            {
                float from = (i + 0.08f) / 8f, to = (i + 0.92f) / 8f;
                Vector3 outward = (On((from + to) / 2f, 1f, 0.008f) - on(at, turn)).normalized;
                Flat(s, Tooth.Times(R(0.75f, 1.05f)), outward, On(from, 1.18f, 0.012f), On(to, 1.18f, 0.012f), On(to, 1.12f, 0.001f), On(from, 1.12f, 0.001f));
            }
        }

        static Vector3 on(Vector3 at, Quaternion turn) => at + turn * V(0f, 0.022f, 0f);
    }

    // On a string from the rim: LOST.
    static void Tag(Sculpt s)
    {
        Vector3 middle = V(-0.12f, 0.255f, Deep / 2f + 0.022f);
        Quaternion hangs = Quaternion.Euler(-6f, 0f, 4f);
        Vector3 At(float x, float y, float z = 0f) => middle + hangs * V(x, y, z);
        Flat(s, Card, hangs * Vector3.forward, At(-0.13f, -0.05f), At(0.13f, -0.05f), At(0.13f, 0.05f), At(-0.13f, 0.05f));
        foreach (float side in Sides) Lean.Stroke(s, String, At(side * 0.1f, 0.045f, 0.002f), V(middle.x + side * 0.05f, High, Deep / 2f + 0.025f), Vector3.forward, 0.003f);
        // Seen from +z the left is at +x.
        void Letter(float x, params (float x, float y)[] path)
        {
            for (int i = 0; i < path.Length - 1; i++) Lean.Stroke(s, Ink, At(x - path[i].x * 0.036f, (path[i].y - 0.5f) * 0.062f, 0.002f), At(x - path[i + 1].x * 0.036f, (path[i + 1].y - 0.5f) * 0.062f, 0.002f), hangs * Vector3.forward, 0.0045f);
        }
        Letter(0.11f, (0f, 1f), (0f, 0f), (1f, 0f));
        Letter(0.053f, (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f), (0f, 0f));
        Letter(-0.006f, (1f, 1f), (0f, 1f), (0f, 0.5f), (1f, 0.5f), (1f, 0f), (0f, 0f));
        Letter(-0.066f, (0f, 1f), (1f, 1f));
        Letter(-0.066f, (0.5f, 1f), (0.5f, 0f));
    }
}
