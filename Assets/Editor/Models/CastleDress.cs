using System.Collections.Generic;
using UnityEngine;

// Everything on the castle that is not needed to keep it standing: ivy, banners, flags, a balcony and somebody at a window.
public static partial class Castle
{
    public static readonly Paint Cloth = Paint.Of("#6e1420", 0.12f), Vine = Paint.Of("#a8381c", 0.1f), VineTwo = Paint.Of("#c9761f", 0.1f), Wax = Paint.Of("#e9dcc0", 0.45f, 0f, 0.12f), Shadow = Paint.Of("#0d0b10", 0.05f);

    static void Dress(Model model)
    {
        var ivy = new Sculpt();
        Ivy(ivy, V(-27.5f, 0f, -5.1f), 7f, 14f, 3200);
        Ivy(ivy, V(-15.5f, 0f, -5.1f), 4f, 9f, 1300);
        Ivy(ivy, V(26.5f, 0f, -5.1f), 6f, 18f, 3400);
        Ivy(ivy, V(11.5f, 0f, -10.1f), 2.6f, 24f, 2200);
        model.Part("Ivy", null, Vector3.zero, ivy);

        var cloth = new Sculpt();
        foreach (float side in Sides) Banner(cloth, V(side * 31.9f, 21.5f, -5.6f), 1.2f, 10f);
        // On the stone above the gate, clear of the leaves.
        Banner(cloth, V(0f, 10f, -44.75f), 0.7f, 1.5f);
        model.Part("Banners", null, Vector3.zero, cloth);

        var more = new Sculpt();
        // A balcony under the great tower, with a railing nobody trusts.
        Balcony(more);
        // Corners in heavier stone.
        foreach (float side in Sides)
            for (int i = 0; i < 9; i++)
                more.Prism(i % 2 == 0 ? Pale : Dark, V(side * (21f + 8.95f - i * 0.05f), i * 1.6f, -4.95f), H(i % 2 == 0 ? 0.75f : 0.5f, 0.14f), V(side * (21f + 8.95f - i * 0.05f), i * 1.6f + 1.4f, -4.95f), H(i % 2 == 0 ? 0.75f : 0.5f, 0.14f));
        // Flags on the hats.
        foreach ((Vector3 top, float size) in new[] { (V(-3.98f, 104f, 1f), 3.4f), (V(-25f, 70f, -2f), 2.2f), (V(21.6f, 74.5f, -1f), 2f), (V(-31.9f, 43.5f, -3f), 1.9f), (V(32.4f, 43.5f, -3f), 1.9f) })
        {
            more.Beam(Iron, top - Vector3.up * 2.5f, top + Vector3.up * size, 0.06f, 0.06f);
            int first = more.Add(top + Vector3.up * size, Vector3.back, Cloth);
            more.Add(top + V(size * 0.6f, size * 0.86f, -0.3f), Vector3.back, Cloth);
            more.Add(top + V(size * 1.35f, size * 0.62f, 0.1f), Vector3.back, Cloth);
            more.Add(top + V(size * 0.6f, size * 0.42f, -0.2f), Vector3.back, Cloth.Times(0.7f));
            more.Add(top + Vector3.up * size * 0.3f, Vector3.back, Cloth.Times(0.7f));
            for (int k = 1; k < 4; k++) more.BothSides(first, first + k, first + k + 1);
        }
        // Somebody watches from the second floor.
        Vector3 watcher = V(4.9f, 16.5f, -9.98f + 13.4f * 0.0387f - 0.2f);
        more.Prism(Shadow, watcher, H(0.36f, 0.02f), watcher + Vector3.up * 1.2f, H(0.24f, 0.02f));
        more.Lathe(Shadow, watcher + Vector3.up * 1.5f, Vector3.back, 12, H(0.2f, 0f), H(0f, 0.02f));
        List<Vector3> wicks = Welcome(more);
        model.Part("Dress", null, Vector3.zero, more);
        // Every flame is loose, so that it can flicker.
        var fire = new Sculpt();
        fire.Lathe(Light.Times(1.6f), Vector3.zero, Vector3.up, 8, H(0.012f, 0f), H(0.028f, 0.045f), H(0.014f, 0.1f), H(0f, 0.15f));
        Transform candle = model.Part("Candle", null, wicks[0], fire);
        for (int i = 1; i < wicks.Count; i++) model.Copy(candle, wicks[i]);
    }

    // A red carpet down the steps, and candles that somebody lights every evening.
    static List<Vector3> Welcome(Sculpt s)
    {
        var wicks = new List<Vector3>();
        for (int i = 0; i < 12; i++)
        {
            float front = -13f - (7.2f - i * 0.42f), top = 0.25f * (i + 1);
            foreach ((Paint paint, float half, float thick) in new[] { (Gold, 1.75f, 0.02f), (Cloth, 1.6f, 0.035f) })
            {
                s.Box(paint, V(0f, top, front + 0.2f), V(half, thick, thick > 0.03f ? 0.235f : 0.2f), 0.01f, null, 1);
                s.Box(paint, V(0f, top - 0.125f, front), V(half, 0.125f, thick), 0.01f, null, 1);
            }
            // None where the doors swing.
            if (i > 9) continue;
            foreach (float side in Sides)
                for (int k = 0; k < 4; k++)
                {
                    float high = R(0.14f, 0.5f), thick = R(0.05f, 0.09f);
                    Vector3 at = V(side * (2.15f + k * 0.24f + R(-0.05f, 0.05f)), top, front + R(0.12f, 0.3f));
                    s.Lathe(Wax, at, Vector3.up, 10, H(thick * 1.5f, 0f), H(thick, 0.04f), H(thick, high), H(thick * 0.6f, high - 0.02f), H(0f, high - 0.02f));
                    wicks.Add(at + Vector3.up * high);
                }
        }
        return wicks;
    }

    static void Balcony(Sculpt s)
    {
        Vector3 at = V(0f, 20f, -10.4f);
        s.Prism(Pale, at, H(3.6f, 1.5f), at + Vector3.up * 0.4f, H(3.8f, 1.7f));
        foreach (float x in new[] { -3f, -1f, 1f, 3f }) s.Prism(Dark, at + V(x, -1.6f, 0.9f), H(0.2f, 0.2f), at + V(x, 0f, 0f), H(0.25f, 1.3f));
        for (int i = 0; i <= 12; i++) s.Prism(Stone, at + V(-3.6f + i * 0.6f, 0.4f, -1.5f), H(0.09f, 0.09f), at + V(-3.6f + i * 0.6f, 1.4f, -1.5f), H(0.09f, 0.09f));
        s.Prism(Pale, at + V(0f, 1.4f, -1.5f), H(3.8f, 0.18f), at + V(0f, 1.6f, -1.5f), H(3.8f, 0.18f));
    }

    // Climbs from one root, denser and wider near the ground.
    static void Ivy(Sculpt s, Vector3 foot, float half, float high, int leaves)
    {
        for (int i = 0; i < leaves; i++)
        {
            float up = Mathf.Pow(R(0f, 1f), 1.5f), wide = half * (1f - up * 0.8f) * (0.7f + 0.3f * Mathf.Sin(up * 11f)), size = R(0.1f, 0.24f), turn = R(0f, 6.28f);
            Vector3 at = foot + V(R(-wide, wide), up * high, -R(0.02f, 0.3f) + up * high * 0.02f), x = V(Mathf.Cos(turn), Mathf.Sin(turn), R(-0.4f, 0.2f)) * size, y = V(-Mathf.Sin(turn), Mathf.Cos(turn), R(-0.4f, 0.2f)) * size * 0.7f;
            Paint paint = (random.NextDouble() < 0.65 ? Vine : VineTwo).Times(R(0.55f, 1.15f));
            int first = s.Add(at + x, V(0f, 0.5f, -1f).normalized, paint);
            s.Add(at + y, V(0f, 0.5f, -1f).normalized, paint);
            s.Add(at - x, V(0f, 0.5f, -1f).normalized, paint);
            s.Add(at - y, V(0f, 0.5f, -1f).normalized, paint);
            s.Triangle(first, first + 1, first + 2);
            s.Triangle(first, first + 2, first + 3);
        }
    }

    // Long red cloth with a golden clock on it: it is always midnight here.
    static void Banner(Sculpt s, Vector3 top, float half, float length)
    {
        const int rows = 8;
        Vector3 Point(float x, float t) => top + V(x * half, -t * length, -0.28f - Mathf.Sin(t * 7f + x) * 0.12f - t * length * 0.06f);
        s.Sheet(Cloth, (r, c) => (Point(c * 2f - 1f, r), Vector3.back), rows * 2 + 1, 9);
        s.Sheet(Cloth.Times(0.7f), (r, c) => (Point(c * 2f - 1f, r) + Vector3.forward * 0.03f, Vector3.forward), rows * 2 + 1, 9);
        int first = s.Add(Point(-1f, 1f), Vector3.back, Cloth);
        s.Add(Point(1f, 1f), Vector3.back, Cloth);
        s.Add(Point(0f, 1f) - Vector3.up * half, Vector3.back, Cloth);
        s.BothSides(first, first + 1, first + 2);
        s.Beam(Iron, top + V(-half * 1.2f, 0f, -0.28f), top + V(half * 1.2f, 0f, -0.28f), 0.07f, 0.07f);
        foreach (float side in Sides)
            for (int k = 0; k < rows; k++) s.Beam(Gold, Point(side * 0.86f, k / (float)rows) + Vector3.back * 0.04f, Point(side * 0.86f, (k + 1f) / rows) + Vector3.back * 0.04f, 0.04f, 0.015f);
        Vector3 dial = Point(0f, 0.42f) + Vector3.back * 0.1f;
        float size = half * 0.5f;
        s.Lathe(Gold, dial, Vector3.back, 24, H(size, -0.05f), H(size, 0.02f), H(size * 0.94f, 0.04f), H(0f, 0.04f));
        foreach ((float reach, float wide) in new[] { (0.8f, 0.05f), (0.55f, 0.09f) })
            s.Prism(Shadow, dial + V(0f, -size * 0.15f, -0.055f - wide * 0.1f), H(size * wide, 0.008f), dial + V(0f, size * reach, -0.055f - wide * 0.1f), H(size * wide * 0.4f, 0.008f), Quaternion.identity);
    }
}
