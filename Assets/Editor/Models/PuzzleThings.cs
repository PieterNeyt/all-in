using System;
using System.Linq;
using UnityEngine;

// The loose things of dinner and "Set the table". What lies or stands has its origin on the table; whoever looks at it stands at +z.
public static class PuzzleThings
{
    static readonly Paint Iron = Castle.Iron, Rust = Paint.Of("#4a2f22", 0.25f, 0.35f).With(Pattern.Metal, "#2a1a14", 3f), Gold = Paint.Of("#94743a", 0.5f, 0.75f).With(Pattern.Metal, "#5f4a26", 3f),
        China = Paint.Of("#d9d2c0", 0.7f), ChinaLine = Paint.Of("#6e2226", 0.6f), Wax = Paint.Of("#cfc3a4", 0.4f), Wick = Paint.Of("#120d0c", 0.2f), Flame = Castle.Light.Times(1.6f),
        Red = Paint.Of("#6d1f26", 0.1f).With(Pattern.Cloth, "#43141a", 3f), Thread = Paint.Of("#a08142", 0.3f, 0.2f),
        Jelly = Paint.Of("#3f8f63", 0.95f, 0f, 0.12f), Custard = Paint.Of("#ecc355", 0.6f, 0f, 0.25f), Cream = Paint.Of("#ece4cf", 0.35f), Cherry = Paint.Of("#a01f2a", 0.95f),
        Crust = Paint.Of("#b57a3a", 0.3f), Scale = Paint.Of("#7f97a0", 0.8f, 0.25f), Belly = Paint.Of("#c9cfc8", 0.75f, 0.1f), White = Paint.Of("#f1ede2", 0.8f), Black = Paint.Of("#0b0909", 0.9f), Lip = Paint.Of("#8a5a5c", 0.6f),
        Roast = Paint.Of("#a5602a", 0.75f), Bone = Paint.Of("#e4d9bf", 0.4f), Frill = Paint.Of("#eee9dc", 0.1f), Lettuce = Paint.Of("#6d9440", 0.4f), Card = Paint.Of("#cfc7b2", 0.35f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Vector3 Around(float share) => V(Mathf.Cos(share * 2f * Mathf.PI), 0f, Mathf.Sin(share * 2f * Mathf.PI));

    public static GameObject[] All() => new[] { Key(), Photo(), BellCord(), JellyCastle(), FishPie(), Bird(), CandleHolder() };

    // A smooth line through all the given points.
    static Vector3[] Curve(int pieces, params Vector3[] path) => Enumerable.Range(0, (path.Length - 1) * pieces + 1).Select(n =>
    {
        int i = Mathf.Min(n / pieces, path.Length - 2);
        float t = n / (float)pieces - i;
        Vector3 before = path[Mathf.Max(i - 1, 0)], from = path[i], to = path[i + 1], after = path[Mathf.Min(i + 2, path.Length - 1)];
        return 0.5f * (2f * from + (to - before) * t + (2f * before - 5f * from + 4f * to - after) * (t * t) + (3f * from - before - 3f * to + after) * (t * t * t));
    }).ToArray();

    static Vector3 Along(Vector3[] path, float t)
    {
        t = Mathf.Clamp01(t) * (path.Length - 1);
        int i = Mathf.Min((int)t, path.Length - 2);
        return Vector3.Lerp(path[i], path[i + 1], t - i);
    }

    // Turned on a wheel. Profile: x = radius, y = height, from bottom to top along the outside. Lobes are pressed into it.
    static void Turned(Sculpt s, Paint paint, Vector3 foot, Quaternion turn, int sides, int lobes, float deep, params Vector2[] profile)
    {
        Vector3[] soft = Curve(3, profile.Select(p => V(p.x, p.y, 0f)).ToArray());
        HallFurniture.Soft(s, paint, soft.Length, sides + 1, (r, c) =>
        {
            Vector3 p = Along(soft, r);
            return foot + turn * (Around(c) * Mathf.Max(p.x * (1f + deep * Mathf.Cos(c * lobes * 2f * Mathf.PI)), 0.0003f) + Vector3.up * p.y);
        }, (r, c) => 1f + deep * Mathf.Cos(c * lobes * 2f * Mathf.PI));
    }

    static void Turned(Sculpt s, Paint paint, Vector3 foot, int sides, params Vector2[] profile) => Turned(s, paint, foot, Quaternion.identity, sides, 0, 0f, profile);

    static void Ball(Sculpt s, Paint paint, Vector3 middle, float radius, int sides = 14) =>
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI;
            Vector3 outward = Around(c) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
            return (middle + outward * radius, outward);
        }, sides / 2 + 2, sides + 1);

    static void Plate(Sculpt s)
    {
        const float radius = 0.165f;
        Turned(s, China, Vector3.zero, 60, H(radius * 0.5f, 0f), H(radius * 0.6f, 0.002f), H(radius * 0.9f, 0.013f), H(radius, 0.02f), H(radius * 0.99f, 0.023f), H(radius * 0.8f, 0.016f), H(radius * 0.62f, 0.009f), H(0f, 0.008f));
        s.Tube(ChinaLine, Enumerable.Range(0, 73).Select(i => Around(i / 72f) * (radius * 0.985f) + Vector3.up * 0.0225f).ToArray(), _ => 0.0022f, 6);
    }

    // Lies flat, 0.25 long, with its beard towards +z. The bow is a clock at midnight.
    public static GameObject Key()
    {
        var model = new Model("Puzzle key");
        var s = new Sculpt();
        const float high = 0.0135f;
        Vector3 bow = V(0f, high, -0.085f);
        s.Tube(Gold, Enumerable.Range(0, 49).Select(i => bow + Around(i / 48f) * 0.036f).ToArray(), _ => 0.0062f, 12);
        for (int hour = 0; hour < 12; hour++) Ball(s, Gold, bow + Around(hour / 12f) * 0.0425f, hour % 3 == 0 ? 0.0072f : 0.0048f, 12);
        // Both hands point away from the beard.
        s.Tube(Rust, new[] { bow, bow + V(0f, 0.002f, -0.034f) }, t => Mathf.Lerp(0.004f, 0.0018f, t), 8);
        s.Tube(Rust, new[] { bow, bow + V(0f, 0.005f, -0.022f) }, t => Mathf.Lerp(0.0046f, 0.003f, t), 8);
        s.Tube(Rust, 0.003f, 8, bow, bow + V(0f, 0f, 0.036f));
        Ball(s, Gold, bow + Vector3.up * 0.002f, 0.0075f);
        Turned(s, Rust, V(0f, high, -0.049f), Quaternion.Euler(90f, 0f, 0f), 24, 0, 0f, H(0.006f, 0f), H(0.0125f, 0.003f), H(0.0125f, 0.007f), H(0.008f, 0.011f), H(0.011f, 0.016f), H(0.011f, 0.019f), H(0.0075f, 0.024f), H(0.0068f, 0.07f), H(0.0068f, 0.12f),
            H(0.0095f, 0.124f), H(0.0095f, 0.13f), H(0.0068f, 0.134f), H(0.0068f, 0.16f), H(0.0055f, 0.164f), H(0f, 0.165f));
        // The beard has battlements, like everything here.
        s.Box(Rust, V(0.022f, high, 0.094f), V(0.0165f, 0.0042f, 0.019f), 0.0015f);
        foreach (float z in new[] { 0.079f, 0.094f, 0.109f }) s.Box(Rust, V(0.043f, high, z), V(0.0065f, 0.0042f, 0.004f), 0.0015f);
        model.Part("Key", null, Vector3.zero, s);
        return model.Save();
    }

    static Color Parse(string hex)
    {
        if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new ArgumentException("Not a colour: " + hex);
        return color;
    }

    static float Blob(float x, float y, float wide, float high, float soft, float turn = 0f)
    {
        float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad);
        return Mathf.SmoothStep(1f, 0f, (H((x * cos + y * sin) / wide, (y * cos - x * sin) / high).magnitude - 1f + soft) / (2f * soft));
    }

    // From above, by night: the nerd on the left, the big one on the right. Across from -1.35 to 1.35, up from -1 to 1.
    static Color Asleep(float x, float y)
    {
        Color color = Parse("#14131c");
        void Lay(string hex, float much) => color = Color.Lerp(color, Parse(hex), Mathf.Clamp01(much));
        Lay("#2a1c18", Blob(x, y - 0.98f, 1.3f, 0.2f, 0.25f));
        foreach (float side in Sides) Lay("#77757c", Blob(x - side * 0.6f, y - 0.33f, 0.56f, 0.42f, 0.18f, side * -6f));
        // The nerd: long, dark and thin, and his glasses still on.
        Lay("#120c0a", Blob(x + 0.58f, y - 0.42f, 0.22f, 0.27f, 0.2f, 12f));
        Lay("#5a3826", Blob(x + 0.55f, y - 0.24f, 0.165f, 0.29f, 0.15f, 12f));
        foreach (float side in Sides)
        {
            float x0 = x + 0.56f - side * 0.085f, y0 = y - 0.27f + side * 0.018f;
            Lay("#b9bcc4", 0.75f * (Blob(x0, y0, 0.082f, 0.075f, 0.2f) - Blob(x0, y0, 0.052f, 0.046f, 0.3f)));
        }
        Lay("#1c0f0b", Blob(x + 0.52f, y - 0.06f, 0.05f, 0.016f, 0.5f, 12f));
        // The big one: round and pale, with his mouth open.
        Lay("#4a2412", Blob(x - 0.6f, y - 0.42f, 0.3f, 0.26f, 0.2f, -8f));
        Lay("#b08470", Blob(x - 0.58f, y - 0.2f, 0.27f, 0.29f, 0.14f, -8f));
        foreach (float side in Sides) Lay("#553428", Blob(x - 0.59f - side * 0.11f, y - 0.24f, 0.055f, 0.014f, 0.5f));
        Lay("#c08f78", Blob(x - 0.59f, y - 0.15f, 0.06f, 0.05f, 0.4f));
        Lay("#1d0c0c", Blob(x - 0.57f, y - 0.03f, 0.06f, 0.055f, 0.35f));
        float hem = -0.16f + 0.05f * Mathf.Sin(x * 5f);
        Lay("#4a1a21", Mathf.SmoothStep(0f, 1f, (hem - y) / 0.1f));
        Lay("#5f262d", 0.7f * Mathf.SmoothStep(0f, 1f, (hem - y) / 0.1f) * (0.5f + 0.5f * Mathf.Sin(x * 7f + y * 3f)));
        Lay("#8d8a8c", 0.8f * Mathf.Exp(-Mathf.Pow((y - hem + 0.04f) / 0.05f, 2f)));
        // The flash fades quickly.
        color *= Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(H(x / 1.5f, (y - 0.15f) / 1.2f).magnitude));
        // Whoever took it held a long yellow finger in front of the lens.
        Lay("#8f8128", 0.9f * Blob(x - 1.3f, y - 0.85f, 0.5f, 0.2f, 0.3f, 35f));
        return color;
    }

    // 0.17 by 0.13, its corners have curled up.
    public static GameObject Photo()
    {
        const float across = 0.085f, deep = 0.065f, border = 0.008f, sharp = 0.0002f;
        var model = new Model("Puzzle photo");
        var s = new Sculpt();
        // The picture ends in a sharp line, so two rows of points lie almost on top of each other there.
        float[] Steps(float half, int inside) => new[] { -half, -half + border }.Concat(Enumerable.Range(0, inside).Select(i => Mathf.Lerp(-half + border + sharp, half - border - sharp, i / (inside - 1f)))).Concat(new[] { half - border, half }).ToArray();
        float[] xs = Steps(across, 89), zs = Steps(deep, 67);
        Vector3 At(float x, float z) => V(x, 0.0015f + 0.011f * Mathf.Pow(Mathf.Abs(x / across), 5f) * Mathf.Pow(Mathf.Abs(z / deep), 3f) + 0.002f * x / across * x / across, z);
        for (int i = 0; i < zs.Length; i++)
            for (int k = 0; k < xs.Length; k++)
            {
                bool isPicture = i > 1 && k > 1 && i < zs.Length - 2 && k < xs.Length - 2;
                // Whoever looks stands at +z, so right is -x and up is -z.
                s.Add(At(xs[k], zs[i]), Vector3.up, isPicture ? Paint.Of("#" + ColorUtility.ToHtmlStringRGB(Asleep(-xs[k] / (across - border) * 1.35f, -zs[i] / (deep - border))), 0.7f) : Card);
            }
        for (int i = 0; i < zs.Length - 1; i++)
            for (int k = 0; k < xs.Length - 1; k++)
            {
                int a = i * xs.Length + k, b = a + xs.Length;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
        s.Sheet(Card.Times(0.8f), (r, c) => (At(Mathf.Lerp(-across, across, c), Mathf.Lerp(-deep, deep, r)) + Vector3.down * 0.0007f, Vector3.down), 13, 17);
        model.Part("Photo", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the wall behind the bracket. "Cord" may be pulled down, "Bell" swings on its own joint. The tassel ends 1.15 below the origin.
    public static GameObject BellCord()
    {
        var model = new Model("Puzzle bell cord");
        var bracket = new Sculpt();
        Turned(bracket, Iron, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 40, 8, 0.05f, H(0.06f, 0f), H(0.062f, 0.006f), H(0.055f, 0.012f), H(0.03f, 0.015f), H(0.022f, 0.024f), H(0f, 0.026f));
        bracket.Tube(Iron, Curve(6, V(0f, 0f, 0.015f), V(0f, 0.03f, 0.06f), V(0f, 0.035f, 0.11f), V(0f, 0f, 0.13f)), t => Mathf.Lerp(0.011f, 0.007f, t), 12);
        // A thin curl that carries the bell.
        bracket.Tube(Iron, Curve(6, V(0f, 0.02f, 0.045f), V(0f, 0.12f, 0.05f), V(0f, 0.18f, 0.09f), V(0f, 0.16f, 0.135f), V(0f, 0.13f, 0.12f)), t => Mathf.Lerp(0.007f, 0.004f, t), 10);
        model.Part("Bracket", null, Vector3.zero, bracket);

        var bell = new Sculpt();
        Turned(bell, Gold, V(0f, -0.055f, 0f), 32, H(0.036f, 0f), H(0.0365f, 0.003f), H(0.028f, 0.013f), H(0.022f, 0.032f), H(0.014f, 0.044f), H(0.004f, 0.048f), H(0.004f, 0.055f), H(0f, 0.056f));
        bell.Sheet(Gold.Times(0.3f), (r, c) => (V(0f, -0.055f + 0.035f * r, 0f) + Around(c) * Mathf.Lerp(0.0345f, 0.012f, r), (Vector3.down - Around(c)).normalized), 5, 33);
        Ball(bell, Iron, V(0f, -0.054f, 0f), 0.008f);
        model.Part("Bell", null, V(0f, 0.13f, 0.12f), bell);

        const float length = 0.88f;
        var cord = new Sculpt();
        for (int strand = 0; strand < 3; strand++)
        {
            float start = strand / 3f;
            cord.Tube(strand == 0 ? Thread : Red, Enumerable.Range(0, 111).Select(i => Around(start + i / 110f * 14f) * 0.0085f + Vector3.down * (length * i / 110f)).ToArray(), _ => 0.0085f, 7);
        }
        cord.Tube(Iron, 0.005f, 10, Enumerable.Range(0, 21).Select(i => V(0f, Mathf.Sin(i / 20f * 2f * Mathf.PI) * 0.018f, Mathf.Cos(i / 20f * 2f * Mathf.PI) * 0.018f)).ToArray());
        Turned(cord, Thread, V(0f, -length - 0.07f, 0f), Quaternion.identity, 48, 12, 0.05f, H(0.02f, 0f), H(0.026f, 0.008f), H(0.018f, 0.016f), H(0.03f, 0.028f), H(0.034f, 0.045f), H(0.026f, 0.062f), H(0.014f, 0.072f), H(0f, 0.078f));
        for (int i = 0; i < 30; i++)
        {
            Vector3 way = Around(i / 30f);
            float end = 0.17f + 0.012f * Mathf.Sin(i * 2.4f);
            cord.Tube(i % 5 == 0 ? Thread : Red, new[] { way * 0.018f + Vector3.down * (length + 0.06f), way * 0.03f + Vector3.down * (length + 0.1f), way * (0.034f + 0.004f * Mathf.Sin(i * 1.7f)) + Vector3.down * (length + 0.07f + end) }, t => Mathf.Lerp(0.0036f, 0.0048f, t), 5);
        }
        model.Part("Cord", null, V(0f, -0.012f, 0.13f), cord);
        return model.Save();
    }

    // Our castle in green jelly. It leans, and somebody is at home. Scale "Jelly" a little and it wobbles.
    public static GameObject JellyCastle()
    {
        var model = new Model("Dish jelly castle");
        var plate = new Sculpt();
        Plate(plate);
        for (int i = 0; i < 16; i++) Turned(plate, Cream, Around(i / 16f) * 0.104f + Vector3.up * 0.011f, Quaternion.Euler(0f, i * 31f, 0f), 10, 5, 0.14f, H(0.012f, 0f), H(0.0165f, 0.005f), H(0.011f, 0.012f), H(0.005f, 0.018f), H(0f, 0.022f));
        model.Part("Plate", null, Vector3.zero, plate);

        var s = new Sculpt();
        void Tower(float x, float z, float foot, float wide, float high, float hat)
        {
            Turned(s, Jelly, V(x, foot, z), Quaternion.identity, 24, 6, 0.045f, H(wide * 1.12f, 0f), H(wide, high * 0.15f), H(wide * 0.86f, high * 0.8f), H(wide * 1.02f, high * 0.94f), H(wide * 1.25f, high), H(wide * 1.28f, high + 0.004f),
                H(wide * 0.8f, high + hat * 0.28f), H(wide * 0.35f, high + hat * 0.68f), H(wide * 0.12f, high + hat * 0.93f), H(0f, high + hat));
            Vector3 outward = H(x, z).magnitude < 0.01f ? Vector3.forward : V(x, 0f, z).normalized;
            Ball(s, Custard, V(x, foot + high * 0.62f, z) + outward * (wide * 0.86f), wide * 0.24f, 10);
        }
        Turned(s, Jelly, Vector3.zero, Quaternion.identity, 64, 16, 0.035f, H(0.088f, 0f), H(0.089f, 0.008f), H(0.08f, 0.034f), H(0.074f, 0.041f), H(0.03f, 0.043f), H(0f, 0.043f));
        Tower(0f, 0f, 0.04f, 0.03f, 0.058f, 0.045f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = Around(i / 5f + 0.05f) * 0.056f;
            Tower(at.x, at.z, 0.036f, 0.0155f, 0.026f + 0.008f * (i % 3), 0.03f);
        }
        Ball(s, Cherry, V(0f, 0.149f, 0f), 0.0085f);
        for (int i = 0; i < s.Points.Count; i++) s.Points[i] += V(1.1f * s.Points[i].y * s.Points[i].y, 0f, 0f);
        model.Part("Jelly", null, Vector3.up * 0.009f, s);
        return model.Save();
    }

    // Five fish look up out of a pie, as if they heard the clock.
    public static GameObject FishPie()
    {
        var model = new Model("Dish fish pie");
        var s = new Sculpt();
        Plate(s);
        Turned(s, Crust, Vector3.up * 0.009f, Quaternion.identity, 72, 18, 0.022f, H(0.095f, 0f), H(0.105f, 0.012f), H(0.118f, 0.036f), H(0.128f, 0.04f), H(0.127f, 0.05f), H(0.115f, 0.053f), H(0.108f, 0.048f));
        Turned(s, Crust.Times(1.15f), Vector3.up * 0.009f, 40, H(0.112f, 0.045f), H(0.09f, 0.054f), H(0.05f, 0.061f), H(0f, 0.063f));
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Around(i / 5f + 0.05f), side = Vector3.Cross(Vector3.up, way);
            Vector3 foot = way * 0.06f + Vector3.up * 0.06f, up = (Vector3.up + way * 0.28f + side * (0.12f * Mathf.Sin(i * 2f))).normalized;
            float tall = 0.066f + 0.007f * Mathf.Sin(i * 2.4f);
            Vector3 mouth = foot + up * tall;
            new Volume().Limb(foot, foot + up * (tall * 0.45f), 0.021f, 0.0215f).Limb(foot + up * (tall * 0.45f), mouth, 0.0215f, 0.0105f, 0.01f).Skin(s, Scale, 0.0105f);
            new Volume().Limb(foot + way * 0.0125f, foot + way * 0.0105f + up * (tall * 0.78f), 0.0155f, 0.0095f).Skin(s, Belly, 0.0105f);
            Quaternion lean = Quaternion.FromToRotation(Vector3.up, up);
            Turned(s, Lip, mouth + up * 0.004f, lean, 16, 0, 0f, H(0.0085f, 0f), H(0.0115f, 0.004f), H(0.0095f, 0.0085f), H(0.0065f, 0.0075f));
            Turned(s, Black, mouth + up * 0.0095f, lean, 12, 0, 0f, H(0.0082f, 0f), H(0.004f, 0.0006f), H(0f, 0.0008f));
            foreach (float one in Sides)
            {
                Vector3 eye = foot + up * (tall * 0.68f) + side * (one * 0.0145f);
                Ball(s, White, eye, 0.0105f, 10);
                Ball(s, Black, eye + (side * one + up * 0.8f + way * 0.5f).normalized * 0.0064f, 0.0055f, 8);
                // Little fins, held up in surprise.
                HallFurniture.Soft(s, Scale, 5, 7, (r, c) => foot + up * (tall * 0.22f + r * 0.013f + (c - 0.5f) * (0.008f + 0.02f * r)) + side * (one * (0.018f + 0.02f * r)) + way * (0.004f * r), (r, c) => 0.8f + 0.2f * Mathf.Cos(c * 6f * Mathf.PI));
                HallFurniture.Soft(s, Scale, 5, 7, (r, c) => foot + up * (tall * 0.22f + r * 0.013f + (0.5f - c) * (0.008f + 0.02f * r)) + side * (one * (0.018f + 0.02f * r)) + way * (0.004f * r - 0.0012f), (r, c) => 0.7f + 0.2f * Mathf.Cos(c * 6f * Mathf.PI));
            }
            // A torn collar of crust.
            s.Tube(Crust, Enumerable.Range(0, 25).Select(k => foot + Vector3.up * (0.006f + 0.003f * Mathf.Sin(k * 2.1f + i)) + Around(k / 24f) * (0.0235f + 0.002f * Mathf.Sin(k * 1.57f))).ToArray(), _ => 0.0055f, 6);
        }
        model.Part("Dish", null, Vector3.zero, s);
        return model.Save();
    }

    // Everybody gets a leg. There are six.
    public static GameObject Bird()
    {
        var model = new Model("Dish bird");
        var s = new Sculpt();
        Plate(s);
        for (int i = 0; i < 9; i++)
        {
            int leaf = i;
            Quaternion turn = Quaternion.Euler(0f, leaf * 40f + 10f, 0f);
            HallFurniture.Soft(s, Lettuce, 9, 17, (r, c) =>
            {
                float wide = c * 2f - 1f, far = Mathf.Lerp(0.015f, 0.138f - 0.016f * wide * wide, r);
                return turn * V(wide * 0.052f * (0.35f + 0.75f * r), 0.018f + leaf % 3 * 0.003f + 0.016f * r * r + 0.006f * r * Mathf.Sin(wide * 11f + leaf), far);
            }, (r, c) => 0.7f + 0.5f * r - 0.3f * Mathf.Exp(-Mathf.Pow((c - 0.5f) * 16f, 2f)));
        }
        Volume body = new Volume().Ball(V(0f, 0.072f, 0f), V(0.056f, 0.047f, 0.086f)).Ball(V(0f, 0.09f, 0.022f), V(0.042f, 0.036f, 0.05f), 0.03f);
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, z = (i / 2 - 1) * 0.056f;
            Vector3 hip = V(side * 0.044f, 0.076f, z), knee = V(side * 0.082f, 0.094f, z * 1.2f), way = V(side * 0.7f, 0.65f, z * 3f).normalized, ankle = knee + way * 0.028f, end = ankle + way * 0.02f;
            body.Limb(hip, knee, 0.024f, 0.019f, 0.012f).Limb(knee, ankle, 0.019f, 0.0075f, 0.008f);
            s.Tube(Bone, 0.0048f, 10, ankle, end);
            Vector3 across = Vector3.Cross(way, Vector3.up).normalized;
            foreach (float half in Sides) Ball(s, Bone, end + across * (half * 0.0045f), 0.0065f, 10);
            // A paper frill, because it is a formal dinner.
            Turned(s, Frill, ankle - way * 0.003f, Quaternion.FromToRotation(Vector3.up, way), 21, 7, 0.13f, H(0.0085f, 0f), H(0.012f, 0.003f), H(0.0105f, 0.008f), H(0.0135f, 0.013f), H(0.006f, 0.0125f));
        }
        body.Skin(s, Roast, 0.0095f);
        model.Part("Dish", null, Vector3.zero, s);
        return model.Save();
    }

    // "Candle" is the flame, with its origin on the wick, as in the cluster in the hall. Hide it and the candle is out.
    public static GameObject CandleHolder()
    {
        const float high = 0.13f, foot = 0.056f;
        var model = new Model("Puzzle candle");
        var s = new Sculpt();
        Turned(s, Gold, Vector3.zero, 48, H(0.05f, 0f), H(0.062f, 0.002f), H(0.075f, 0.012f), H(0.08f, 0.017f), H(0.078f, 0.02f), H(0.07f, 0.013f), H(0.055f, 0.0075f), H(0.022f, 0.007f), H(0.015f, 0.012f), H(0.0135f, 0.022f), H(0.019f, 0.028f), H(0.019f, 0.032f), H(0.0145f, 0.036f), H(0.0155f, 0.052f), H(0.022f, 0.056f), H(0.022f, 0.059f), H(0.014f, 0.06f));
        // For one finger.
        s.Tube(Gold, Curve(6, V(0.074f, 0.016f, 0f), V(0.1f, 0.03f, 0f), V(0.118f, 0.02f, 0f), V(0.108f, 0.007f, 0f), V(0.082f, 0.0085f, 0f)), _ => 0.0048f, 10);
        Turned(s, Wax, Vector3.up * foot, Quaternion.identity, 28, 3, 0.03f, H(0.0145f, 0f), H(0.0138f, 0.02f), H(0.0132f, high * 0.7f), H(0.0142f, high * 0.96f), H(0.0125f, high), H(0.009f, high - 0.004f), H(0f, high - 0.006f));
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Around(i / 5f + 0.07f * Mathf.Sin(i * 3f));
            float length = 0.03f + 0.06f * Mathf.Abs(Mathf.Sin(i * 1.9f + 0.6f)), top = foot + high * 0.97f;
            s.Tube(Wax, new[] { way * 0.0115f + Vector3.up * top, way * 0.0142f + Vector3.up * (top - length * 0.4f), way * 0.0145f + Vector3.up * (top - length) }, t => Mathf.Lerp(0.0022f, 0.0042f, t), 8);
        }
        Turned(s, Wax, Vector3.up * 0.058f, Quaternion.identity, 28, 5, 0.12f, H(0.0225f, 0f), H(0.023f, 0.003f), H(0.017f, 0.007f), H(0.0125f, 0.013f));
        Vector3 wick = Vector3.up * (foot + high + 0.006f);
        s.Tube(Wick, 0.0014f, 6, wick + Vector3.down * 0.014f, wick);
        model.Part("Holder", null, Vector3.zero, s);
        var fire = new Sculpt();
        Turned(fire, Flame, Vector3.zero, 16, H(0f, -0.004f), H(0.0065f, 0.002f), H(0.0092f, 0.013f), H(0.0062f, 0.028f), H(0.0025f, 0.041f), H(0.0002f, 0.051f));
        model.Part("Candle", null, wick, fire);
        return model.Save();
    }
}
