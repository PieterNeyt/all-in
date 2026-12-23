using UnityEngine;

// What stands around the castle. It tells what nobody says: guests come, their cars stay.
public static class Yard
{
    static readonly Paint Stone = Paint.Of("#8a8389", 0.12f).With(Pattern.Masonry, "#454047", 1.7f), Dark = Paint.Of("#55505a", 0.12f).With(Pattern.Masonry, "#2a262e", 1.7f), Moss = Paint.Of("#5d6b3a", 0.05f), Wood = Paint.Of("#6b4427", 0.15f), Iron = Paint.Of("#1f1e24", 0.4f, 0.6f), Fire = Paint.Of("#ff8a24", 0.3f, 0f, 5f),
        Orange = Paint.Of("#d9691c", 0.45f), Rust = Paint.Of("#6d3a1e", 0.08f), Glass = Paint.Of("#2a333b", 0.85f), Rubber = Paint.Of("#1a191c", 0.15f), Water = Paint.Of("#1d3336", 0.95f), Leaf = Paint.Of("#b4501c", 0.1f), Yellow = Paint.Of("#d99a2b", 0.1f);

    static readonly float[] Sides = { -1f, 1f };
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float z) => new Vector2(x, z);

    static GameObject Made(string name, Sculpt sculpt)
    {
        var model = new Model(name);
        model.Part(name, null, Vector3.zero, sculpt);
        return model.Save();
    }

    static void Leaves(Sculpt s, int count, int seed, Vector3 middle, Vector3 half)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < count; i++)
        {
            float turn = R(0f, 6.28f), size = R(0.06f, 0.11f);
            Vector3 at = middle + V(R(-half.x, half.x), R(0f, half.y), R(-half.z, half.z)), x = V(Mathf.Cos(turn), R(-0.3f, 0.3f), Mathf.Sin(turn)) * size, z = V(-Mathf.Sin(turn), R(-0.3f, 0.3f), Mathf.Cos(turn)) * size * 0.6f;
            Paint paint = (random.NextDouble() < 0.6 ? Leaf : Yellow).Times(R(0.7f, 1.2f));
            int first = s.Add(at + x, Vector3.up, paint);
            s.Add(at + z, Vector3.up, paint);
            s.Add(at - x, Vector3.up, paint);
            s.Add(at - z, Vector3.up, paint);
            s.Triangle(first, first + 1, first + 2);
            s.Triangle(first, first + 2, first + 3);
        }
    }

    // Carved by somebody who only knows one face.
    public static GameObject Pumpkin()
    {
        var s = new Sculpt();
        s.Sheet(Orange, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI, rib = 1f - 0.1f * Mathf.Abs(Mathf.Sin(around * 4f));
            Vector3 outward = V(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around));
            return (V(outward.x * 0.36f * rib, 0.26f + outward.y * 0.27f, outward.z * 0.36f * rib), outward);
        }, 8, 24);
        s.Tube(Moss, new[] { V(0f, 0.5f, 0f), V(0.02f, 0.6f, 0f), V(0.08f, 0.66f, 0.02f) }, t => Mathf.Lerp(0.045f, 0.025f, t), 6);
        foreach (float side in Sides) s.Prism(Fire, V(side * 0.13f, 0.3f, 0.325f), H(0.06f, 0.03f), V(side * 0.1f, 0.4f, 0.3f), H(0.005f, 0.03f));
        for (int i = -3; i <= 3; i++) s.Prism(Fire, V(i * 0.055f, 0.14f + i * i * 0.011f, 0.32f - i * i * 0.012f), H(0.026f, 0.03f), V(i * 0.055f, 0.23f + i * i * 0.007f, 0.33f - i * i * 0.012f), H(0.02f, 0.03f));
        return Made("Pumpkin", s);
    }

    public static GameObject Gargoyle()
    {
        var s = new Sculpt();
        var beast = new Volume().Ball(V(0f, 0.42f, 0f), V(0.26f, 0.34f, 0.24f)).Ball(V(0f, 0.86f, 0.2f), V(0.17f, 0.17f, 0.18f), 0.1f).Limb(V(0f, 0.8f, 0.32f), V(0f, 0.76f, 0.46f), 0.1f, 0.075f, 0.05f);
        foreach (float side in Sides)
            beast.Limb(V(side * 0.2f, 0.55f, 0.1f), V(side * 0.22f, 0.05f, 0.34f), 0.085f, 0.065f, 0.05f).Ball(V(side * 0.24f, 0.2f, -0.02f), V(0.13f, 0.2f, 0.2f), 0.05f).Limb(V(side * 0.1f, 0.98f, 0.16f), V(side * 0.22f, 1.2f, 0.06f), 0.05f, 0.012f, 0.02f)
                .CarveBall(V(side * 0.075f, 0.9f, 0.37f), V(0.04f, 0.03f, 0.05f), 0.01f);
        beast.Skin(s, Stone, 0.055f);
        foreach (float side in Sides)
        {
            Vector3 shoulder = V(side * 0.14f, 0.62f, -0.16f);
            Vector3[] rim = { V(side * 0.45f, 1.35f, -0.3f), V(side * 0.85f, 1.05f, -0.4f), V(side * 0.7f, 0.7f, -0.36f), V(side * 0.5f, 0.35f, -0.3f), V(side * 0.18f, 0.25f, -0.22f) };
            for (int i = 0; i < rim.Length - 1; i++)
            {
                int first = s.Add(shoulder, Vector3.forward, Dark);
                s.Add(rim[i], Vector3.forward, Stone);
                s.Add(Vector3.Lerp(Vector3.Lerp(rim[i], rim[i + 1], 0.5f), shoulder, 0.2f), Vector3.forward, Dark);
                s.Add(rim[i + 1], Vector3.forward, Stone);
                s.BothSides(first, first + 1, first + 2);
                s.BothSides(first, first + 2, first + 3);
                s.Tube(Stone, 0.022f, 5, shoulder, rim[i]);
            }
        }
        s.Prism(Dark, V(0f, -0.25f, 0.06f), H(0.42f, 0.5f), V(0f, 0.02f, 0.06f), H(0.38f, 0.46f));
        return Made("Gargoyle", s);
    }

    public static GameObject Pedestal()
    {
        var s = new Sculpt();
        s.Prism(Dark, V(0f, -0.4f, 0f), H(0.8f, 0.8f), V(0f, 0.3f, 0f), H(0.75f, 0.75f));
        s.Prism(Stone, V(0f, 0.3f, 0f), H(0.55f, 0.55f), V(0f, 1.7f, 0f), H(0.5f, 0.5f));
        s.Prism(Stone, V(0f, 1.7f, 0f), H(0.52f, 0.52f), V(0f, 1.95f, 0f), H(0.72f, 0.72f));
        return Made("Pedestal", s);
    }

    // Dry, except for what you would rather not touch.
    public static GameObject Fountain()
    {
        var s = new Sculpt();
        s.Lathe(Stone, V(0f, -0.3f, 0f), Vector3.up, 20, H(2.7f, 0f), H(2.6f, 0.9f), H(2.8f, 0.95f), H(2.8f, 1.15f), H(2.35f, 1.15f), H(2.3f, 0.7f));
        s.Lathe(Water, V(0f, 0.55f, 0f), Vector3.up, 20, H(2.35f, 0f), H(0f, 0.01f));
        s.Lathe(Stone, V(0f, 0f, 0f), Vector3.up, 14, H(0.55f, 0.4f), H(0.35f, 0.9f), H(0.3f, 1.7f), H(1.2f, 2.1f), H(1.25f, 2.25f), H(0.9f, 2.2f), H(0.25f, 2.1f), H(0.2f, 2.9f), H(0.5f, 3.1f), H(0.3f, 3.3f), H(0f, 3.8f));
        s.Lathe(Moss, V(0f, 0f, 0f), Vector3.up, 14, H(1.21f, 2.02f), H(1.27f, 2.16f));
        Leaves(s, 60, 4, V(0f, 0.58f, 0f), V(1.5f, 0.02f, 1.5f));
        return Made("Fountain", s);
    }

    // Parked a long time ago. The tyres gave up, the leaves did not.
    public static GameObject OldCar(string name, string color, int seed)
    {
        var s = new Sculpt();
        Paint body = Paint.Of(color, 0.2f);
        s.Box(body, V(0f, 0.52f, 0f), V(0.82f, 0.25f, 1.95f), 0.12f, null, 2);
        s.Prism(Glass, V(0f, 0.74f, -0.2f), H(0.72f, 1.1f), V(0f, 1.22f, -0.3f), H(0.58f, 0.72f));
        s.Box(body, V(0f, 1.25f, -0.3f), V(0.6f, 0.04f, 0.74f), 0.04f, null, 1);
        foreach (float x in Sides)
        {
            s.Beam(body, V(x * 0.7f, 0.76f, 0.88f), V(x * 0.58f, 1.24f, 0.4f), 0.035f, 0.035f);
            s.Beam(body, V(x * 0.72f, 0.76f, -0.25f), V(x * 0.6f, 1.24f, -0.3f), 0.04f, 0.05f);
            s.Beam(body, V(x * 0.7f, 0.76f, -1.28f), V(x * 0.58f, 1.24f, -1f), 0.04f, 0.06f);
            foreach (float z in new[] { 1.2f, -1.2f })
            {
                s.Lathe(Rubber, V(x * 0.7f, 0.24f, z), V(x, 0f, 0f), 12, H(0f, 0f), H(0.3f, 0f), H(0.32f, 0.1f), H(0.28f, 0.17f), H(0.16f, 0.17f));
                s.Lathe(Rust, V(x * 0.7f, 0.25f, z), V(x, 0f, 0f), 10, H(0.17f, 0.15f), H(0f, 0.17f));
            }
            s.Lathe(Glass, V(x * 0.58f, 0.58f, 1.94f), Vector3.forward, 10, H(0.12f, 0f), H(0f, 0.04f));
            s.Prism(Rust, V(x * 0.825f, 0.3f, 0.3f * x), H(0.006f, 0.5f), V(x * 0.825f, 0.5f, 0.2f), H(0.006f, 0.2f));
            s.Box(Rust, V(x * 0.62f, 0.55f, -1.95f), V(0.1f, 0.07f, 0.02f), 0.01f, null, 1);
        }
        s.Prism(Rust, V(0.2f, 0.77f, 1.35f), H(0.3f, 0.35f), V(0.2f, 0.785f, 1.35f), H(0.2f, 0.25f));
        s.Box(Iron, V(0f, 0.38f, 1.98f), V(0.8f, 0.06f, 0.04f), 0.03f, null, 1);
        Leaves(s, 34, seed, V(0f, 1.3f, -0.3f), V(0.55f, 0.03f, 0.7f));
        Leaves(s, 40, seed + 1, V(0f, 0.8f, 1.4f), V(0.7f, 0.03f, 0.45f));
        Leaves(s, 60, seed + 2, V(0f, 0.03f, 0f), V(1.35f, 0.1f, 2.4f));
        return Made(name, s);
    }

    // The luggage of those who did not need it any more.
    public static GameObject Luggage()
    {
        var random = new System.Random(6);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        string[] colors = { "#7a4a2a", "#39616a", "#8c3444", "#4d5a38", "#a88a4a", "#4a4456" };
        var s = new Sculpt();
        for (int i = 0; i < 26; i++)
        {
            float high = i / 26f, away = (1f - high) * 1.5f, angle = i * 2.4f;
            Vector3 half = V(R(0.3f, 0.5f), R(0.12f, 0.2f), R(0.22f, 0.34f)), at = V(Mathf.Cos(angle) * away, 0.16f + high * 1.5f, Mathf.Sin(angle) * away);
            Quaternion turn = Quaternion.Euler(R(-16f, 16f), R(0f, 360f), R(-16f, 16f));
            s.Box(Paint.Of(colors[i % colors.Length], 0.2f).Times(R(0.7f, 1f)), at, half, 0.05f, turn, 1);
            s.Box(Rubber, at, V(0.035f, half.y + 0.01f, half.z + 0.01f), 0.01f, turn, 1);
        }
        // Somebody was a child.
        new Volume().Ball(V(0.1f, 1.85f, 0.1f), V(0.13f, 0.15f, 0.12f)).Ball(V(0.1f, 2.05f, 0.13f), V(0.1f, 0.1f, 0.1f), 0.02f).Ball(V(0.02f, 2.14f, 0.12f), V(0.04f, 0.04f, 0.03f)).Ball(V(0.18f, 2.14f, 0.12f), V(0.04f, 0.04f, 0.03f)).Skin(s, Paint.Of("#8a6238", 0.05f), 0.04f);
        Leaves(s, 40, 9, V(0f, 0.04f, 0f), V(2.1f, 0.05f, 2.1f));
        return Made("Left luggage", s);
    }

    public static GameObject Torch()
    {
        var s = new Sculpt();
        s.Prism(Dark, V(0f, -0.3f, 0f), H(0.22f, 0.22f), V(0f, 0.25f, 0f), H(0.18f, 0.18f));
        s.Tube(Iron, 0.04f, 6, V(0f, 0.2f, 0f), V(0f, 1.9f, 0f));
        s.Lathe(Iron, V(0f, 1.85f, 0f), Vector3.up, 8, H(0.05f, 0f), H(0.26f, 0.22f), H(0.28f, 0.3f), H(0.2f, 0.28f));
        var fire = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            // Tongues that turn around each other, the hottest in the middle.
            float angle = i * 2.4f, away = i < 3 ? 0.05f : 0.19f, high = i < 3 ? 0.95f - i * 0.12f : 0.6f - i * 0.035f;
            Vector3 At(float t) => V(Mathf.Cos(angle + t * 2f) * away * (1f - t * 0.6f), t * high, Mathf.Sin(angle + t * 2f) * away * (1f - t * 0.6f));
            var path = new Vector3[8];
            for (int k = 0; k < 8; k++) path[k] = At(k / 7f);
            fire.Tube(i < 3 ? Fire.Times(1.5f) : Fire.Times(0.75f), path, t => 0.066f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.06f, 1f, t), 0.6f)) + 0.004f, 8);
        }
        var model = new Model("Torch");
        model.Part("Torch", null, Vector3.zero, s);
        model.Part("Flame", null, V(0f, 2.02f, 0f), fire);
        return model.Save();
    }

    public static GameObject Barrel()
    {
        var s = new Sculpt();
        s.Lathe(Wood, V(0f, 0f, 0f), Vector3.up, 12, H(0.28f, 0f), H(0.36f, 0.3f), H(0.36f, 0.6f), H(0.28f, 0.92f), H(0.25f, 0.92f), H(0f, 0.88f));
        foreach (float y in new[] { 0.14f, 0.45f, 0.76f }) s.Lathe(Iron, V(0f, y, 0f), Vector3.up, 12, H(y == 0.45f ? 0.372f : 0.335f, -0.03f), H(y == 0.45f ? 0.372f : 0.335f, 0.03f));
        return Made("Barrel", s);
    }

    public static GameObject Grave()
    {
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(-6f, 0f, 5f);
        s.Prism(Stone, V(0f, -0.2f, 0f), H(0.36f, 0.09f), lean * V(0f, 0.75f, 0f), H(0.34f, 0.08f), lean);
        s.Prism(Stone, lean * V(0f, 0.75f, 0f), H(0.34f, 0.08f), lean * V(0f, 1.05f, 0f), H(0.12f, 0.07f), lean);
        s.Prism(Moss, V(-0.12f, 0f, 0.09f), H(0.18f, 0.01f), lean * V(-0.14f, 0.3f, 0.09f), H(0.05f, 0.01f), lean);
        s.Box(Paint.Of("#4d3a26", 0.05f), V(0f, 0.02f, 0.9f), V(0.45f, 0.13f, 0.85f), 0.12f, null, 1);
        return Made("Grave", s);
    }
}
