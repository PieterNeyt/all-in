using System;
using System.Linq;
using UnityEngine;

// What a hundred years left in the hall, for who looks twice.
public static class HallDecay
{
    static readonly Paint Linen = Paint.Of("#9b9585", 0.08f).With(Pattern.Cloth, "#7d7767", 2.5f), Fluff = Paint.Of("#8f8b80", 0.05f, 0f, 0.05f), Faded = Paint.Of("#5f2a2b", 0.1f).With(Pattern.Cloth, "#431c1e", 2.5f), OldGold = Paint.Of("#7d6634", 0.4f, 0.7f).With(Pattern.Metal, "#554524", 2f),
        Fur = Paint.Of("#1b151b", 0.25f), Stripe = Paint.Of("#5b2a4a", 0.2f), White = Paint.Of("#ddd6bd", 0.8f, 0f, 0.1f), Ink = Paint.Of("#0c0a0a", 0.85f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject[] All() => new[] { CobwebCorner(), CobwebWide(), CobwebStrands(), DustSheet(), CandleCluster(), TornBanner(), HalfBanner(), Spider(), StairCandles.Build() };

    static Vector3 OnSpoke(Vector3 hub, Vector3 anchor, float t, float sag) => Vector3.Lerp(hub, anchor, t) + Vector3.down * (sag * 2.4f * t * (1f - t));

    // Spokes from the hub to every anchor, and rings that hang through between them. The last anchor meets the first one again.
    static void Orb(Sculpt s, Vector3 hub, Vector3[] anchors, int rings, float sag, float thick, Func<int, int, bool> isGone)
    {
        foreach (Vector3 anchor in anchors) HallFurniture.Thread(s, hub, anchor, sag * 0.6f, thick * 1.3f, 5);
        for (int i = 0; i < anchors.Length; i++)
            for (int ring = 1; ring <= rings; ring++)
            {
                if (isGone(i, ring)) continue;
                // A spiral: every ring ends where the next one begins.
                Vector3 On(int spoke, float turns) => OnSpoke(hub, anchors[spoke % anchors.Length], turns / (rings + 1.4f), sag);
                HallFurniture.Thread(s, On(i, ring + i / (float)anchors.Length), On(i + 1, ring + (i + 1f) / anchors.Length), sag * (0.15f + 0.45f * ring / rings) * (1f + 0.6f * Mathf.Sin(i * 2.3f + ring * 1.7f)), thick, 2);
            }
    }

    static void Tuft(Sculpt s, Vector3 end, float size) =>
        HallFurniture.Round(s, Fluff, end + Vector3.down * 0.03f * size, V(0.2f, 1f, 0.1f), H(0f, 0f), H(0.007f * size, 0.01f * size), H(0.005f * size, 0.025f * size), H(0f, 0.045f * size));

    // The origin is where two walls and the ceiling meet: along +x, +z and -y.
    public static GameObject CobwebCorner()
    {
        var model = new Model("Cobweb corner");
        var s = new Sculpt();
        Vector3[] Around(float size)
        {
            var corners = new[] { V(size, 0f, 0f), V(0f, 0f, size), V(0f, -size, 0f) };
            // Between two edges the threads are stuck to the wall, a little closer to the corner.
            return Enumerable.Range(0, 18).Select(i => Vector3.Lerp(corners[i / 6], corners[(i / 6 + 1) % 3], i % 6 / 6f) * (i % 6 == 0 ? 1f : 1f - 0.09f * (i * 5 % 3))).ToArray();
        }
        Vector3 hub = V(0.36f, -0.4f, 0.38f);
        Vector3[] large = Around(1.4f);
        Orb(s, hub, large, 12, 0.05f, 0.0014f, (spoke, ring) => (spoke * 7 + ring * 5) % 23 == 0 || (spoke == 13 || spoke == 14) && ring > 7 || spoke == 4 && ring > 9);
        Orb(s, V(0.15f, -0.17f, 0.14f), Around(0.62f), 7, 0.025f, 0.0012f, (spoke, ring) => (spoke * 5 + ring * 3) % 13 == 0 || spoke == 8 && ring > 4);
        for (int i = 0; i < 9; i++)
        {
            Vector3 top = OnSpoke(hub, large[i], 0.25f + i % 3 * 0.25f, 0.05f), end = top + V(0.02f * Mathf.Sin(i * 2f), -0.12f - 0.07f * (i * 4 % 7), 0.015f * Mathf.Sin(i));
            HallFurniture.Thread(s, top, end, 0f, 0.0011f, 1);
            if (i % 2 == 0) Tuft(s, end, 0.6f + 0.1f * i);
        }
        // Loose ends that caught on the wall and on each other.
        for (int i = 0; i < 14; i++) HallFurniture.Thread(s, OnSpoke(hub, large[i], 0.4f + 0.04f * (i * 3 % 7), 0.05f), OnSpoke(hub, large[i + 4], 0.55f + 0.04f * (i * 5 % 9), 0.05f), 0.05f + 0.015f * (i % 4), 0.0009f, 4);
        model.Part("Web", null, Vector3.zero, s);
        return model.Save();
    }

    // Flat in x and y, with a hole where something went through.
    public static GameObject CobwebWide()
    {
        var model = new Model("Cobweb wide");
        var s = new Sculpt();
        Vector3[] anchors = Enumerable.Range(0, 19).Select(i => Quaternion.Euler(0f, 0f, i * 360f / 19f + 7f * Mathf.Sin(i * 2.1f)) * V(1.1f + 0.12f * Mathf.Sin(i * 1.7f), 0f, 0.03f * Mathf.Sin(i * 3f))).ToArray();
        Vector3 hub = V(0.06f, 0.05f, 0.02f);
        Orb(s, hub, anchors, 15, 0.045f, 0.0014f, (spoke, ring) => (spoke == 12 || spoke == 13) && ring > 6 || spoke == 14 && ring > 10 || spoke == 11 && ring > 12 || (spoke * 7 + ring * 3) % 29 == 0);
        for (int i = 0; i < 12; i++)
        {
            Vector3 loose = OnSpoke(hub, anchors[12 + i % 3], 0.42f + 0.045f * i, 0.045f);
            HallFurniture.Thread(s, loose, loose + V(0.03f, -0.2f - 0.09f * (i * 3 % 4), 0.015f), 0f, 0.0011f, 1);
        }
        for (int i = 0; i < 10; i++) Tuft(s, OnSpoke(hub, anchors[i * 7 % 19], 0.3f + 0.05f * (i * 3 % 10), 0.045f) + Vector3.down * 0.012f, 0.45f);
        model.Part("Web", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject CobwebStrands()
    {
        var model = new Model("Cobweb strands");
        var s = new Sculpt();
        Vector3 Hang(int i, float t)
        {
            float length = 0.35f + 0.85f * (i * 7 % 26) / 25f, angle = i * 2.4f, away = 0.02f + 0.0055f * i;
            return V(Mathf.Cos(angle) * away + 0.025f * Mathf.Sin(t * 5f + i), -t * length, Mathf.Sin(angle) * away * 0.6f + 0.02f * Mathf.Sin(t * 4f + i * 2f));
        }
        for (int i = 0; i < 45; i++)
        {
            for (int k = 0; k < 5; k++) HallFurniture.Thread(s, Hang(i, k / 5f), Hang(i, (k + 1f) / 5f), 0f, i % 4 == 0 ? 0.0017f : 0.0013f, 1);
            for (int k = 0; k < 2; k++) HallFurniture.Thread(s, Hang(i, 0.15f + 0.3f * k), Hang(i + 3, 0.22f + 0.3f * k), 0.04f + 0.03f * k, 0.0011f, 3);
            // Dust gathers where a thread ends.
            if (i % 3 == 0) Tuft(s, Hang(i, 1f), 1f);
        }
        model.Part("Strands", null, Vector3.zero, s);
        return model.Save();
    }

    // Somebody covered the chair. It does not look as if the chair was empty.
    public static GameObject DustSheet()
    {
        const int levels = 60, around = 120;
        const float top = 1.325f, middle = -0.13f;
        var model = new Model("Dust sheet");
        var below = new Volume().Block(V(0f, 0.3f, -0.02f), V(0.38f, 0.3f, 0.34f), 0.06f).Block(V(0f, 0.6f, 0.05f), V(0.34f, 0.055f, 0.33f), 0.05f, 0.06f).Block(V(0f, 0.7f, -0.31f), V(0.34f, 0.4f, 0.07f), 0.06f, 0.05f)
            .Ball(V(0.025f, 1.2f, -0.13f), V(0.1f, 0.13f, 0.11f), 0.02f).Limb(V(0.01f, 1.05f, -0.14f), V(0f, 0.6f, -0.14f), 0.08f, 0.17f, 0.05f).Limb(V(-0.17f, 0.95f, -0.15f), V(0.18f, 0.965f, -0.15f), 0.075f, 0.075f, 0.05f);
        foreach (float side in Sides)
            below.Limb(V(side * 0.37f, 0.6f, -0.25f), V(side * 0.38f, 0.6f, 0.26f), 0.07f, 0.07f, 0.04f).Limb(V(side * 0.09f, 0.6f, -0.1f), V(side * 0.12f, 0.62f, 0.34f), 0.09f, 0.075f, 0.04f).Limb(V(side * 0.12f, 0.6f, 0.35f), V(side * 0.12f, 0.1f, 0.38f), 0.07f, 0.06f, 0.04f);

        // Cloth goes out over what is under it and never back in.
        var radius = new float[levels, around];
        Vector3 Way(float turn) => V(Mathf.Cos(turn * 2f * Mathf.PI), 0f, Mathf.Sin(turn * 2f * Mathf.PI));
        float High(float level) => Mathf.Lerp(top, 0.012f, level / (levels - 1f));
        for (int i = 0; i < levels; i++)
            for (int k = 0; k < around; k++)
            {
                Vector3 axis = V(0.02f, High(i), middle), way = Way(k / (float)around);
                radius[i, k] = Mathf.Max((below.Touch(axis + way * 1.2f, -way) - axis).magnitude + 0.012f, i == 0 ? 0f : radius[i - 1, k] + 0.0035f);
            }
        // And it spans the hollows.
        float Taut(int i, int k) => Mathf.Max(radius[i, k], Enumerable.Range(-6, 13).Average(n => radius[i, (k + n + around) % around]));
        Vector3 At(float r, float c)
        {
            float level = Mathf.Clamp01(r) * (levels - 1), turn = (c + 1f) % 1f * around;
            int i = Mathf.Min((int)level, levels - 2), k = (int)turn % around, next = (k + 1) % around;
            float across = turn - (int)turn, fall = Mathf.SmoothStep(0f, 1f, (0.75f - High(level)) / 0.7f);
            float far = Mathf.Lerp(Mathf.Lerp(Taut(i, k), Taut(i, next), across), Mathf.Lerp(Taut(i + 1, k), Taut(i + 1, next), across), level - i);
            return V(0.02f, High(level), middle) + Way(c) * (far + fall * (0.022f * Mathf.Sin(c * 2f * Mathf.PI * 15f) + 0.014f * Mathf.Sin(c * 2f * Mathf.PI * 7f + 1f)));
        }
        var s = new Sculpt();
        // Sewn together from two old sheets, with a hem along the floor.
        HallFurniture.Soft(s, Linen, levels, around + 1, (r, c) => At(1f - r, c), (r, c) => 0.86f + 0.12f * Mathf.Sin(c * 2f * Mathf.PI * 15f) * (1f - r) + 0.05f * Mathf.Sin(r * 11f + c * 13f));
        foreach (float side in new[] { 0.004f, 0.012f }) s.Tube(Linen.Times(0.72f), Enumerable.Range(0, 60).Select(i => At(0.02f + i / 61f, 0.18f + side)).ToArray(), t => 0.0022f, 5);
        s.Tube(Linen.Times(0.8f), Enumerable.Range(0, 121).Select(i => At(0.965f, i / 120f)).ToArray(), t => 0.0035f, 6);
        // The last bit over the head.
        HallFurniture.Round(s, Linen.Times(0.9f), V(0.02f, top - 0.004f, middle), Vector3.up, H(0.05f, -0.004f), H(0.03f, 0.007f), H(0f, 0.011f));
        // Two shoes stick out.
        foreach (float side in Sides) new Volume().Limb(V(side * 0.13f, 0.045f, 0.38f), V(side * 0.15f, 0.04f, 0.55f), 0.045f, 0.04f).Cut(V(0f, 0.004f, 0f), Vector3.down).Skin(s, Ink, 0.014f);
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }

    // Every flame is loose, so that it can flicker. Its origin is the wick.
    public static GameObject CandleCluster()
    {
        var model = new Model("Candle cluster");
        var s = new Sculpt();
        (float x, float z, float high, float thick)[] candles =
        {
            (0f, -0.04f, 0.46f, 0.062f), (0.16f, 0.02f, 0.3f, 0.07f), (-0.15f, -0.03f, 0.34f, 0.055f), (0.06f, 0.15f, 0.17f, 0.075f), (-0.1f, 0.14f, 0.22f, 0.058f),
            (0.27f, 0.14f, 0.1f, 0.065f), (-0.27f, 0.08f, 0.13f, 0.07f), (0.1f, -0.19f, 0.24f, 0.05f), (-0.2f, -0.2f, 0.18f, 0.062f), (0.21f, 0.28f, 0.055f, 0.06f),
        };
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        Transform flame = null;
        for (int i = 0; i < candles.Length; i++)
        {
            (float x, float z, float high, float thick) = candles[i];
            Vector3 foot = V(x, 0f, z);
            HallFurniture.Candle(s, foot, high, thick, i);
            if (i == 0) flame = model.Part("Candle", null, foot + Vector3.up * high, fire);
            else model.Copy(flame, foot + Vector3.up * high);
        }
        // Yellow, with the dirt of the floor in it: only the top lets the light through.
        s.Shade(0, (p, n, c) => new Color(c.r * Mathf.Lerp(0.42f, 0.85f, p.y / 0.4f), c.g * Mathf.Lerp(0.32f, 0.68f, p.y / 0.4f), c.b * Mathf.Lerp(0.2f, 0.46f, p.y / 0.4f), c.a));
        model.Part("Wax", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs from its rod at the origin, the front looks along +z.
    public static GameObject TornBanner() => Banner("Torn banner", x => 3.35f - 0.32f * Mathf.Abs(x));

    // Somebody hung on to it.
    static GameObject HalfBanner() => Banner("Half banner", x => 2.2f + 1.05f * x + 0.1f * Mathf.Sin(x * 9f));

    static GameObject Banner(string name, Func<float, float> long_)
    {
        const float half = 0.62f;
        var model = new Model(name);
        var s = new Sculpt();
        // The hem has worn away in threads.
        float Hem(float x) => long_(x) + 0.03f * Mathf.Sin(x * 31f) + 0.02f * Mathf.Sin(x * 53f + 1f);
        Vector3 Cloth(float x, float t)
        {
            float y = t * Hem(x), narrow = 1f - 0.05f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            return V(x * half * narrow, -y, (0.035f + 0.03f * t) * Mathf.Sin(x * 6f + t * 3f) * Mathf.Clamp01(t * 6f) + 0.015f * Mathf.Sin(t * 9f));
        }
        float Worn(float x, float t) => 0.85f + 0.13f * Mathf.Sin(x * 6f + t * 3f) + 0.22f * t * t;
        HallFurniture.Soft(s, Faded, 61, 41, (r, c) => Cloth(r * 2f - 1f, 1f - c), (r, c) => Worn(r * 2f - 1f, 1f - c));
        HallFurniture.Soft(s, Faded, 31, 41, (r, c) => Cloth(1f - r * 2f, 1f - c), (r, c) => 0.6f);
        for (int i = 0; i < 70; i++)
        {
            float x = (i + 0.5f) / 35f - 1f;
            Vector3 end = Cloth(x, 1f);
            Vector3 tip = end + V(0.012f * Mathf.Sin(i * 2.7f), -0.05f - 0.035f * Mathf.Abs(Mathf.Sin(i * 1.9f)), 0.01f * Mathf.Sin(i));
            s.Tube(Faded.Times(0.9f), new[] { end + Vector3.up * 0.01f, Vector3.Lerp(end, tip, 0.5f) + Vector3.right * (0.004f * Mathf.Sin(i * 3.3f)), tip }, t => 0.0034f - 0.0022f * t, 5);
        }
        foreach (float side in Sides) s.Tube(OldGold, Enumerable.Range(0, 61).Select(i => Cloth(side * 0.88f, i / 61.5f) + Vector3.forward * 0.013f).ToArray(), t => 0.012f, 10);
        foreach (float side in Sides) s.Tube(OldGold.Times(0.8f), Enumerable.Range(0, 61).Select(i => Cloth(side * (0.8f + 0.012f * Mathf.Sin(i * 1.1f)), i / 61.5f) + Vector3.forward * 0.008f).ToArray(), t => 0.005f, 7);

        // Always midnight.
        Vector3 dial = Cloth(0f, 0.4f) + Vector3.forward * 0.02f;
        const float size = 0.26f;
        HallFurniture.Round(s, OldGold, dial, Vector3.forward, H(size, -0.02f), H(size, 0.015f), H(size * 0.94f, 0.025f), H(0f, 0.025f));
        foreach ((float reach, float wide, float high) in new[] { (0.8f, 0.05f, 0.034f), (0.55f, 0.09f, 0.044f) })
            s.Tube(Castle.Shadow, new[] { dial + V(0f, -size * 0.15f, high), dial + V(0f, size * reach * 0.6f, high), dial + V(0f, size * reach, high) }, t => size * wide * Mathf.Lerp(0.7f, 0.15f, t * t), 10);
        for (int i = 0; i < 12; i++) s.Tube(Castle.Shadow, 0.007f, 8, dial + Quaternion.Euler(0f, 0f, i * 30f) * V(0f, size * (i % 3 == 0 ? 0.74f : 0.8f), 0.026f), dial + Quaternion.Euler(0f, 0f, i * 30f) * V(0f, size * 0.87f, 0.026f));
        HallFurniture.Round(s, OldGold, dial + V(0f, 0f, 0.025f), Vector3.forward, H(0.024f, 0f), H(0.022f, 0.035f), H(0f, 0.045f));

        s.Tube(Castle.Iron, 0.026f, 18, V(-0.76f, 0f, 0f), V(0.76f, 0f, 0f));
        // Up into the vault.
        foreach (float side in Sides) for (int i = 0; i < 9; i++) Lean.Link(s, Castle.Iron, V(side * 0.68f, 0.12f + i * 0.19f, 0f), Vector3.up, 0.115f, 0.016f, i % 2 == 0);
        foreach (float side in Sides)
        {
            HallFurniture.Round(s, Castle.Iron, V(side * 0.76f, 0f, 0f), V(side, 0f, 0f), H(0.026f, 0f), H(0.05f, 0.02f), H(0.026f, 0.05f), H(0.045f, 0.08f), H(0f, 0.2f));
            HallFurniture.Thread(s, V(side * 0.74f, -0.02f, 0.01f), Cloth(side * 0.98f, 0.06f), 0.02f, 0.0012f, 8);
            HallFurniture.Thread(s, V(side * 0.86f, -0.02f, 0.01f), Cloth(side * 0.98f, 0.1f), 0.04f, 0.001f, 8);
        }
        for (int i = 0; i < 9; i++) s.Tube(Castle.Iron, Enumerable.Range(0, 21).Select(k => V(-0.56f + i * 0.14f, Mathf.Sin(k * Mathf.PI / 10f) * 0.036f, Mathf.Cos(k * Mathf.PI / 10f) * 0.036f)).ToArray(), t => 0.007f, 8);
        model.Part("Banner", null, Vector3.zero, s);
        return model.Save();
    }

    // Stands on its own eight feet and looks along +z. Every leg turns at its hip and points along its own +z.
    public static GameObject Spider()
    {
        var model = new Model("Spider");
        var body = new Sculpt();
        Vector3 hips = V(0f, 0.062f, 0.012f);
        new Volume().Ball(V(0f, 0.085f, -0.062f), V(0.05f, 0.046f, 0.06f)).Ball(V(0f, 0.066f, 0.02f), V(0.034f, 0.029f, 0.036f), 0.012f).Skin(body, Fur, 0.0085f);
        for (int i = 0; i < 3; i++)
        {
            float z = -0.04f - i * 0.024f, wide = 0.05f * Mathf.Sqrt(1f - Mathf.Pow((z + 0.062f) / 0.06f, 2f));
            body.Tube(Stripe, Enumerable.Range(0, 21).Select(k => V(Mathf.Cos(k * Mathf.PI / 20f) * wide, 0.085f + Mathf.Sin(k * Mathf.PI / 20f) * wide * 0.92f, z)).ToArray(), t => 0.0045f, 9);
        }
        for (int i = 0; i < 26; i++)
        {
            Vector3 way = (Quaternion.Euler(-15f - i * 37 % 95, i * 137f, 0f) * Vector3.forward).normalized, root = V(0f, 0.085f, -0.062f) + V(way.x * 0.048f, way.y * 0.044f, way.z * 0.058f);
            HallFurniture.Round(body, Fur, root, way, H(0.0016f, 0f), H(0f, 0.017f));
        }
        // Eight eyes, and no two of them agree.
        (float x, float y, float size)[] eyes = { (-0.013f, 0.082f, 0.0125f), (0.014f, 0.08f, 0.0105f), (-0.028f, 0.076f, 0.006f), (0.028f, 0.077f, 0.007f), (-0.007f, 0.098f, 0.006f), (0.009f, 0.097f, 0.0075f), (-0.024f, 0.091f, 0.005f), (0.024f, 0.092f, 0.0045f) };
        for (int i = 0; i < eyes.Length; i++)
        {
            (float x, float y, float size) = eyes[i];
            Vector3 at = V(x, y, 0.05f - Mathf.Abs(x) * 0.55f - (y - 0.08f) * 0.9f), look = V(x * 9f + 0.35f * Mathf.Sin(i * 2.6f), 0.25f * Mathf.Sin(i * 1.4f), 1f).normalized;
            HallFurniture.Round(body, White, at, look, H(size * 0.7f, -size * 0.7f), H(size, 0f), H(size * 0.72f, size * 0.7f), H(0f, size));
            HallFurniture.Round(body, Ink, at + look * size * 0.86f, look, H(size * 0.42f, -size * 0.05f), H(size * 0.3f, size * 0.2f), H(0f, size * 0.26f));
        }
        // It is glad to see you.
        for (int i = 0; i < 5; i++) body.Box(White.Times(0.8f), V((i - 2) * 0.0082f, 0.0565f + Mathf.Abs(i - 2) * 0.0017f, 0.0545f - Mathf.Abs(i - 2) * 0.003f), V(0.0037f, 0.0055f, 0.003f), 0.0018f, null, 2);
        foreach (float side in Sides) body.Tube(Ink, new[] { V(side * 0.017f, 0.055f, 0.045f), V(side * 0.021f, 0.043f, 0.056f), V(side * 0.012f, 0.027f, 0.058f) }, t => 0.006f * (1f - t) + 0.0007f, 10);
        model.Part("Body", null, Vector3.zero, body);

        for (int i = 0; i < 8; i++)
        {
            float side = i < 4 ? -1f : 1f, turn = 38f + i % 4 * 33f, reach = i % 4 == 1 ? 0.86f : 1f;
            Vector3 hip = hips + Quaternion.Euler(0f, side * turn, 0f) * V(0f, 0f, 0.022f);
            var leg = new Sculpt();
            Vector3 knee = V(0f, 0.062f, 0.062f * reach), ankle = V(0f, -0.012f, 0.118f * reach), foot = V(0f, 0.004f - hips.y, 0.152f * reach);
            HallFurniture.Cord(leg, Fur, new[] { Vector3.zero, knee * 0.55f, knee, Vector3.Lerp(knee, ankle, 0.5f), ankle, foot }, t => 0.0085f - 0.0062f * t, 10);
            HallFurniture.Round(leg, Stripe, knee - V(0f, 0.004f, 0.004f), V(0f, 0.2f, 1f), H(0.004f, -0.006f), H(0.0098f, 0f), H(0.0098f, 0.008f), H(0.004f, 0.014f));
            for (int k = 0; k < 6; k++)
                foreach (float across in Sides) HallFurniture.Round(leg, Fur, Vector3.Lerp(knee, ankle, k / 6f), V(across, 0.7f, 0.5f), H(0.0013f, 0f), H(0f, 0.013f));
            model.Part("Leg " + (i + 1), null, hip, leg, Quaternion.Euler(0f, side * turn, 0f));
        }
        return model.Save();
    }
}
