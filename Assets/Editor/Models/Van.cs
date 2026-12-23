using UnityEngine;

// The van of the friends: older than they are. Drives along +z, wheels turn on their own joints.
public static class Van
{
    public const float Seat = 0.98f;

    static readonly Paint Mustard = Paint.Of("#c98a26", 0.6f), Cream = Paint.Of("#e9dcc0", 0.55f), Rust = Paint.Of("#7a3d1c", 0.1f), Black = Paint.Of("#17161a", 0.3f), Steel = Paint.Of("#b5b8ba", 0.85f, 0.9f), Leather = Paint.Of("#7c3a2a", 0.35f),
        Lamp = Paint.Of("#fff0c0", 0.8f, 0f, 5f), Tail = Paint.Of("#d0201a", 0.7f, 0f, 1.6f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float z) => new Vector2(x, z);

    public static GameObject Build()
    {
        var model = new Model("Van");
        model.Part("Body", null, Vector3.zero, Shell());
        model.Part("Tailgate", null, V(0f, 0.46f, -2.29f), Tailgate());
        model.Part("Inside", null, Vector3.zero, Inside());
        model.Part("Luggage", null, Vector3.zero, Luggage());
        foreach (float side in Sides)
            foreach (float z in new[] { 1.45f, -1.45f }) model.Part($"Wheel {(z > 0f ? "F" : "B")}{(side < 0f ? "L" : "R")}", null, V(side * 0.92f, 0.36f, z), Wheel(side));
        return model.Save();
    }

    static Sculpt Shell()
    {
        var s = new Sculpt();
        s.Box(Black, V(0f, 0.5f, 0f), V(0.9f, 0.07f, 2.3f), 0.03f, null, 1);
        foreach (float side in Sides)
        {
            s.Box(Mustard, V(side * 0.93f, 0.8f, 0f), V(0.05f, 0.36f, 2.32f), 0.05f, null, 1);
            s.Box(Cream, V(side * 0.945f, 1.17f, 0f), V(0.05f, 0.045f, 2.32f), 0.02f, null, 1);
            foreach (float z in new[] { 1.12f, 0.02f, -1.1f, -2.24f }) s.Beam(Cream, V(side * 0.93f, 1.18f, z), V(side * 0.86f, 2.04f, z), 0.035f, 0.06f);
            s.Beam(Cream, V(side * 0.9f, 1.18f, 2.26f), V(side * 0.85f, 2.04f, 1.9f), 0.045f, 0.045f);
            foreach (float z in new[] { 1.45f, -1.45f })
            {
                var arch = new Vector3[9];
                for (int i = 0; i < arch.Length; i++) arch[i] = V(side * 0.98f, 0.42f + Mathf.Sin(i / 8f * Mathf.PI) * 0.42f, z + Mathf.Cos(i / 8f * Mathf.PI) * 0.45f);
                s.Tube(Black, arch, _ => 0.045f, 5);
                s.Lathe(Black, V(side * 0.86f, 0.42f, z), V(side, 0f, 0f), 14, H(0.42f, 0f), H(0.42f, 0.04f), H(0f, 0.041f));
            }
            s.Prism(Rust, V(side * 0.983f, 0.47f, -0.5f), H(0.004f, 0.3f), V(side * 0.983f, 0.62f, -0.6f), H(0.004f, 0.12f));
            s.Lathe(Steel, V(side * 0.6f, 0.88f, 2.33f), Vector3.forward, 14, H(0.19f, 0f), H(0.19f, 0.05f), H(0.15f, 0.06f));
            s.Lathe(Lamp, V(side * 0.6f, 0.88f, 2.33f), Vector3.forward, 14, H(0.15f, 0.05f), H(0.1f, 0.09f), H(0f, 0.11f));
            s.Tube(Steel, 0.012f, 5, V(side * 0.93f, 1.35f, 2.1f), V(side * 1.12f, 1.42f, 2.14f));
            s.Box(Black, V(side * 1.15f, 1.47f, 2.14f), V(0.075f, 0.11f, 0.02f), 0.02f, null, 1);
            s.Prism(Steel, V(side * 0.99f, 1f, 0.2f), H(0.01f, 0.09f), V(side * 0.99f, 1.03f, 0.2f), H(0.01f, 0.09f));
            // A nose like a V, as they had back then.
            s.Beam(Cream, V(0f, 0.6f, 2.34f), V(side * 0.86f, 1.17f, 2.32f), 0.03f, 0.03f);
        }
        s.Box(Mustard, V(0f, 0.8f, 2.27f), V(0.93f, 0.36f, 0.07f), 0.06f);
        s.Box(Cream, V(0f, 1.17f, 2.27f), V(0.93f, 0.045f, 0.09f), 0.03f, null, 1);
        foreach (float end in Sides) s.Box(Steel, V(0f, 0.46f, end * 2.4f), V(0.98f, 0.075f, 0.05f), 0.04f, null, 1);
        s.Box(Cream, V(0f, 2.1f, -0.18f), V(0.9f, 0.075f, 2.15f), 0.07f);
        s.Box(Black, V(0f, 1.2f, 2f), V(0.85f, 0.05f, 0.2f), 0.04f, null, 1);
        return s;
    }

    // Falls open backwards, around its lower edge.
    static Sculpt Tailgate()
    {
        var s = new Sculpt();
        s.Box(Mustard, V(0f, 0.34f, 0f), V(0.93f, 0.36f, 0.06f), 0.05f);
        s.Box(Cream, V(0f, 0.71f, 0f), V(0.93f, 0.045f, 0.07f), 0.03f, null, 1);
        s.Box(Paint.Of("#e8e4d4", 0.4f), V(0f, 0.2f, -0.07f), V(0.26f, 0.06f, 0.01f), 0.005f, null, 1);
        foreach (float side in Sides) s.Box(Tail, V(side * 0.78f, 0.49f, -0.07f), V(0.07f, 0.14f, 0.03f), 0.02f, null, 1);
        return s;
    }

    static Sculpt Inside()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
            foreach (float z in new[] { 0.75f, -0.55f })
            {
                s.Box(Leather, V(side * 0.43f, 0.78f, z), V(0.3f, 0.1f, 0.28f), 0.06f, null, 1);
                s.Box(Leather, V(side * 0.43f, 1.15f, z - 0.36f), V(0.28f, 0.32f, 0.07f), 0.06f, Quaternion.Euler(-10f, 0f, 0f), 1);
            }
        var wheel = new Vector3[17];
        for (int i = 0; i < wheel.Length; i++) wheel[i] = V(-0.43f, 1.32f, 1.52f) + Quaternion.Euler(-52f, 0f, 0f) * V(Mathf.Cos(i * Mathf.PI / 8f) * 0.19f, Mathf.Sin(i * Mathf.PI / 8f) * 0.19f, 0f);
        s.Tube(Black, wheel, _ => 0.016f, 5);
        s.Beam(Black, V(-0.43f, 1.1f, 1.85f), V(-0.43f, 1.32f, 1.52f), 0.02f, 0.02f);
        // Fuzzy dice: gamblers.
        foreach (float side in Sides)
        {
            Vector3 die = V(0.36f + side * 0.06f, 1.74f + side * 0.03f, 1.86f);
            s.Beam(Black, die, V(0.36f, 2.03f, 1.88f), 0.004f, 0.004f);
            s.Box(Paint.Of("#d8302a", 0.1f), die, V(0.05f, 0.05f, 0.05f), 0.015f, Quaternion.Euler(20f, side * 30f, 10f), 1);
        }
        return s;
    }

    // Packed for a month, staying one night.
    static Sculpt Luggage()
    {
        var s = new Sculpt();
        foreach (float side in Sides) s.Tube(Steel, 0.018f, 5, V(side * 0.72f, 2.15f, 0.9f), V(side * 0.72f, 2.29f, 0.9f), V(side * 0.72f, 2.29f, -1.8f), V(side * 0.72f, 2.15f, -1.8f));
        foreach (float z in new[] { 0.8f, -0.4f, -1.7f }) s.Beam(Steel, V(-0.75f, 2.24f, z), V(0.75f, 2.24f, z), 0.015f, 0.015f);
        void Case(string color, Vector3 at, Vector3 half, float turn)
        {
            Quaternion lying = Quaternion.Euler(0f, turn, 0f);
            s.Box(Paint.Of(color, 0.3f), at, half, 0.05f, lying, 1);
            foreach (float x in new[] { -0.5f, 0.5f }) s.Box(Black, at + lying * V(x * half.x, 0f, 0f), V(0.03f, half.y + 0.008f, half.z + 0.008f), 0.02f, lying, 1);
        }
        Case("#8a5426", V(-0.25f, 2.41f, 0.35f), V(0.42f, 0.15f, 0.3f), 6f);
        Case("#2f6f78", V(0.12f, 2.44f, -0.5f), V(0.52f, 0.18f, 0.34f), -5f);
        Case("#b83f5e", V(0.02f, 2.74f, -0.42f), V(0.36f, 0.12f, 0.26f), 14f);
        Case("#4d5a38", V(-0.1f, 2.4f, -1.3f), V(0.5f, 0.14f, 0.3f), 3f);
        // An inflatable flamingo. There is no pool.
        var ring = new Vector3[15];
        for (int i = 0; i < ring.Length; i++) ring[i] = V(0.05f, 2.62f, -1.3f) + V(Mathf.Cos(i * Mathf.PI / 7f) * 0.33f, 0f, Mathf.Sin(i * Mathf.PI / 7f) * 0.33f);
        Paint pink = Paint.Of("#f277a4", 0.6f);
        s.Tube(pink, ring, _ => 0.12f, 7);
        s.Tube(pink, new[] { V(0.05f, 2.64f, -1f), V(0.05f, 2.97f, -0.92f), V(0.05f, 3.14f, -1.02f), V(0.05f, 3.2f, -0.9f), V(0.05f, 3.08f, -0.8f) }, t => Mathf.Lerp(0.075f, 0.06f, t), 7);
        s.Tube(Black, new[] { V(0.05f, 3.08f, -0.79f), V(0.05f, 2.98f, -0.7f) }, t => Mathf.Lerp(0.05f, 0.015f, t), 6);
        return s;
    }

    static Sculpt Wheel(float side)
    {
        var s = new Sculpt();
        Vector3 outward = V(side, 0f, 0f);
        s.Lathe(Black, Vector3.zero, outward, 16, H(0.2f, -0.1f), H(0.33f, -0.1f), H(0.36f, -0.06f), H(0.36f, 0.06f), H(0.33f, 0.1f), H(0.22f, 0.1f));
        s.Lathe(Cream, Vector3.zero, outward, 14, H(0.22f, 0.09f), H(0.19f, 0.1f), H(0.1f, 0.07f));
        s.Lathe(Steel, Vector3.zero, outward, 10, H(0.1f, 0.07f), H(0.08f, 0.12f), H(0f, 0.13f));
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(i * 90f, 0f, 0f);
            s.Box(Black, turn * V(side * 0.1f, 0.145f, 0f), V(0.006f, 0.02f, 0.02f), 0.004f, turn, 1);
        }
        return s;
    }
}
