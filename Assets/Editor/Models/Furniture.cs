using UnityEngine;

// What stands in the hotel room. Everything stands on y = 0 and looks along +z.
public static class Furniture
{
    static readonly Paint Wood = Paint.Of("#5a3019", 0.5f), WoodUp = Paint.Of("#5a3019", 0.5f),
        Brass = Paint.Of("#b98a3a", 0.75f, 0.9f), Sheet = Paint.Of("#e6dfcf", 0.12f), Pillow = Paint.Of("#efe9dc", 0.12f), Blanket = Paint.Of("#6e1a22", 0.12f),
        Porcelain = Paint.Of("#e8e4d8", 0.88f), Steel = Paint.Of("#b5b8ba", 0.85f, 0.95f), Rubber = Paint.Of("#9c2f1e", 0.45f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // High legs: somebody has to fit underneath.
    public static GameObject Bed()
    {
        const float half = 0.8f, length = 1f, under = 0.36f;
        var model = new Model("Bed");
        var frame = new Sculpt();
        foreach (float side in new[] { -1f, 1f })
        {
            frame.Box(Wood, V(side * half, under + 0.06f, 0f), V(0.025f, 0.075f, length), 0.01f, null, 1);
            foreach (float end in new[] { -1f, 1f })
            {
                float high = end < 0f ? 1.12f : 0.68f;
                frame.Box(WoodUp, V(side * half, high / 2f, end * length), V(0.04f, high / 2f, 0.04f), 0.012f, null, 1);
                frame.Lathe(WoodUp, V(side * half, high, end * length), Vector3.up, 11, new Vector2(0.03f, 0f), new Vector2(0.022f, 0.012f), new Vector2(0.036f, 0.035f), new Vector2(0.038f, 0.05f), new Vector2(0.03f, 0.07f), new Vector2(0f, 0.082f));
            }
        }
        frame.Box(Wood, V(0f, 0.76f, -length), V(half, 0.24f, 0.022f), 0.012f);
        frame.Tube(Wood, new[] { V(-half + 0.02f, 1.02f, -length), V(-half * 0.5f, 1.07f, -length), V(0f, 1.13f, -length), V(half * 0.5f, 1.07f, -length), V(half - 0.02f, 1.02f, -length) }, _ => 0.04f, 9);
        frame.Box(Wood, V(0f, 0.98f, -length), V(half - 0.05f, 0.07f, 0.02f), 0.01f);
        frame.Box(Wood, V(0f, 0.5f, length), V(half, 0.12f, 0.022f), 0.012f);
        frame.Box(Wood.Times(0.5f), V(0f, under + 0.03f, 0f), V(half - 0.02f, 0.012f, length - 0.02f), 0.004f);
        model.Part("Frame", null, Vector3.zero, frame);

        var bedding = new Sculpt();
        bedding.Box(Sheet, V(0f, 0.52f, 0f), V(half - 0.03f, 0.11f, length - 0.035f), 0.06f, null, 2);
        model.Part("Mattress", null, Vector3.zero, bedding);

        // One cloth from side to side, with folds and a hanging edge.
        var cover = new Sculpt();
        const float top = 0.655f, hang = 0.21f, across = half + 0.03f;
        Vector3 Cloth(float r, float c)
        {
            float walk = Mathf.Lerp(-across - hang, across + hang, c), z = Mathf.Lerp(-0.42f, length - 0.05f, r), over = Mathf.Max(0f, Mathf.Abs(walk) - across);
            float fold = Mathf.Sin(walk * 7f + z * 5f + 2f * Mathf.Sin(z * 4f)) * 0.009f + Mathf.Sin(walk * 3f - z * 9f) * 0.008f;
            float x = Mathf.Sign(walk) * Mathf.Min(Mathf.Abs(walk), across), y = top + (over > 0f ? 0f : fold) - over - 0.03f * Mathf.Pow(Mathf.Abs(x) / across, 14f);
            return V(x + Mathf.Sign(walk) * over * (0.06f + 0.1f * Mathf.Sin(z * 17f)), y, z);
        }
        cover.Sheet(Blanket, (r, c) =>
        {
            const float e = 0.004f;
            Vector3 normal = Vector3.Cross(Cloth(r + e, c) - Cloth(r - e, c), Cloth(r, c + e) - Cloth(r, c - e)).normalized;
            return (Cloth(r, c), normal);
        }, 12, 22);
        cover.Box(Sheet, V(0f, top + 0.004f, -0.4f), V(across - 0.004f, 0.024f, 0.12f), 0.022f);
        model.Part("Blanket", null, Vector3.zero, cover);

        foreach (float side in new[] { -1f, 1f })
        {
            var pillow = new Sculpt();
            var shape = new Volume().Ball(Vector3.zero, V(0.3f, 0.085f, 0.19f)).Block(Vector3.zero, V(0.32f, 0.036f, 0.2f), 0.034f, 0.06f).CarveBall(V(0.03f * side, 0.115f, 0.01f), V(0.17f, 0.045f, 0.1f), 0.05f);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) shape.Limb(V(x * 0.27f, 0f, z * 0.16f), V(x * 0.345f, 0f, z * 0.215f), 0.03f, 0.008f, 0.03f);
            shape.Skin(pillow, Pillow, 0.042f);
            model.Part(side < 0f ? "Pillow L" : "Pillow R", null, V(side * 0.38f, 0.69f, -0.73f), pillow, Quaternion.Euler(-17f, side * -5f, 0f));
        }
        return model.Save();
    }

    public static GameObject Toilet()
    {
        var model = new Model("Toilet");
        var sculpt = new Sculpt();
        // From the foot up over the rim and back down inside: half width, half depth, middle, height.
        Oval(sculpt, Porcelain, 26, 28, new Vector4(0.115f, 0.17f, -0.01f, 0f), new Vector4(0.108f, 0.162f, -0.01f, 0.04f), new Vector4(0.085f, 0.13f, 0f, 0.14f), new Vector4(0.105f, 0.155f, 0.03f, 0.21f), new Vector4(0.165f, 0.215f, 0.08f, 0.29f),
            new Vector4(0.185f, 0.238f, 0.09f, 0.36f), new Vector4(0.192f, 0.246f, 0.09f, 0.395f), new Vector4(0.175f, 0.23f, 0.09f, 0.412f), new Vector4(0.152f, 0.207f, 0.09f, 0.4f), new Vector4(0.146f, 0.2f, 0.09f, 0.36f));
        sculpt.Box(Porcelain, V(0f, 0.345f, -0.18f), V(0.125f, 0.06f, 0.1f), 0.03f);
        sculpt.Box(Porcelain, V(0f, 0.59f, -0.235f), V(0.2f, 0.19f, 0.085f), 0.035f, null, 3);
        sculpt.Box(Porcelain, V(0f, 0.8f, -0.235f), V(0.215f, 0.022f, 0.1f), 0.018f, null, 3);
        sculpt.Lathe(Steel, V(0.05f, 0.82f, -0.235f), Vector3.up, 20, new Vector2(0.026f, 0f), new Vector2(0.026f, 0.008f), new Vector2(0f, 0.01f));
        model.Part("Bowl", null, Vector3.zero, sculpt);

        // Up to the rim: clogged.
        var water = new Sculpt();
        Oval(water, Paint.Of("#4b3a17", 0.96f), 2, 24, new Vector4(0.152f, 0.207f, 0.09f, 0.378f), new Vector4(0.0005f, 0.0005f, 0.09f, 0.379f));
        var filth = new Volume();
        foreach ((float x, float z, float size) in new[] { (-0.05f, 0.03f, 0.04f), (0.03f, 0.1f, 0.05f), (0.075f, 0.02f, 0.032f), (-0.03f, 0.15f, 0.036f), (0.01f, 0.05f, 0.05f) })
            filth.Ball(V(x, 0.376f, z + 0.03f), V(size, 0.026f, size * 0.85f), 0.012f);
        filth.Skin(water, Paint.Of("#cfc3a2", 0.35f), 0.022f);
        new Volume().Limb(V(-0.075f, 0.385f, 0.17f), V(-0.02f, 0.395f, 0.2f), 0.02f, 0.017f).Limb(V(0.05f, 0.388f, 0.17f), V(0.085f, 0.39f, 0.12f), 0.018f, 0.015f, 0.005f).Skin(water, Paint.Of("#3a2110", 0.7f), 0.0165f);
        model.Part("Clog", null, Vector3.zero, water);

        var seat = new Sculpt();
        var oval = new Vector3[25];
        for (int i = 0; i < oval.Length; i++) oval[i] = V(Mathf.Cos(i * Mathf.PI / 12f) * 0.158f, 0f, 0.235f + Mathf.Sin(i * Mathf.PI / 12f) * 0.205f);
        seat.Tube(WoodUp, oval, _ => 0.026f, 8);
        model.Part("Seat", null, V(0f, 0.43f, -0.14f), seat);
        var lid = new Sculpt();
        Oval(lid, WoodUp, 12, 28, new Vector4(0.0005f, 0.0005f, 0.24f, -0.012f), new Vector4(0.18f, 0.225f, 0.24f, -0.012f), new Vector4(0.192f, 0.237f, 0.24f, 0f), new Vector4(0.18f, 0.225f, 0.24f, 0.012f), new Vector4(0.0005f, 0.0005f, 0.24f, 0.016f));
        model.Part("Lid", null, V(0f, 0.462f, -0.093f), lid, Quaternion.Euler(-91f, 0f, 0f));

        // Somebody has already tried.
        var plunger = new Sculpt();
        plunger.Lathe(Rubber, Vector3.zero, Vector3.up, 22, new Vector2(0.07f, 0f), new Vector2(0.078f, 0.012f), new Vector2(0.07f, 0.045f), new Vector2(0.045f, 0.075f), new Vector2(0.02f, 0.09f), new Vector2(0.018f, 0.12f), new Vector2(0f, 0.122f));
        plunger.Tube(WoodUp, 0.012f, 8, V(0f, 0.1f, 0f), V(0f, 0.56f, 0f));
        model.Part("Plunger", null, V(0.36f, 0f, 0.05f), plunger, Quaternion.Euler(-3f, 0f, 4f));
        return model.Save();
    }

    // Ovals on top of each other, joined smoothly.
    static void Oval(Sculpt sculpt, Paint paint, int rows, int cols, params Vector4[] rings)
    {
        Vector3 At(float r, float c)
        {
            float t = Mathf.Clamp01(r) * (rings.Length - 1);
            int i = Mathf.Min((int)t, rings.Length - 2);
            float s = Mathf.SmoothStep(0f, 1f, t - i), angle = c * 2f * Mathf.PI;
            Vector4 ring = Vector4.Lerp(rings[i], rings[i + 1], Mathf.Lerp(t - i, s, 0.3f));
            return V(Mathf.Cos(angle) * ring.x, ring.w, ring.z + Mathf.Sin(angle) * ring.y);
        }
        sculpt.Sheet(paint, (r, c) =>
        {
            const float e = 0.02f;
            return (At(r, c), Vector3.Cross(At(r + e, c) - At(r - e, c), At(r, c + e) - At(r, c - e)).normalized);
        }, rows, cols);
    }

    public static GameObject Nightstand()
    {
        var model = new Model("Nightstand");
        var sculpt = new Sculpt();
        sculpt.Box(Wood, V(0f, 0.545f, 0f), V(0.25f, 0.018f, 0.21f), 0.01f);
        sculpt.Box(Wood, V(0f, 0.4f, 0f), V(0.22f, 0.13f, 0.18f), 0.008f);
        sculpt.Box(Wood.Times(1.25f), V(0f, 0.41f, 0.183f), V(0.19f, 0.085f, 0.012f), 0.008f);
        sculpt.Lathe(Brass, V(0f, 0.41f, 0.194f), Vector3.forward, 16, new Vector2(0.01f, 0f), new Vector2(0.009f, 0.012f), new Vector2(0.018f, 0.022f), new Vector2(0.014f, 0.032f), new Vector2(0f, 0.036f));
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f }) sculpt.Tube(WoodUp, new[] { V(x * 0.19f, 0.29f, z * 0.15f), V(x * 0.21f, 0.012f, z * 0.17f) }, t => Mathf.Lerp(0.024f, 0.013f, t), 10);
        model.Part("Cabinet", null, Vector3.zero, sculpt);

        var lamp = new Sculpt();
        lamp.Lathe(Brass, Vector3.zero, Vector3.up, 24, new Vector2(0.075f, 0f), new Vector2(0.075f, 0.012f), new Vector2(0.03f, 0.028f), new Vector2(0.022f, 0.05f), new Vector2(0.05f, 0.1f), new Vector2(0.045f, 0.15f), new Vector2(0.014f, 0.19f), new Vector2(0.012f, 0.25f));
        Paint shade = Paint.Of("#e0a860", 0.1f, 0f, 1.5f);
        lamp.Lathe(shade, V(0f, 0.21f, 0f), Vector3.up, 28, new Vector2(0.145f, 0f), new Vector2(0.085f, 0.18f));
        lamp.Lathe(shade, V(0f, 0.21f, 0f), Vector3.up, 28, new Vector2(0.083f, 0.18f), new Vector2(0.143f, 0f));
        lamp.Lathe(Paint.Of("#8a2a24", 0.2f), V(0f, 0.205f, 0f), Vector3.up, 28, new Vector2(0.144f, 0f), new Vector2(0.148f, 0.004f), new Vector2(0.144f, 0.016f), new Vector2(0.138f, 0.012f));
        model.Part("Lamp", null, V(0f, 0.563f, -0.02f), lamp);
        return model.Save();
    }

    public static GameObject Suitcase() => Suitcase("Suitcase", "#8a5426");

    public static GameObject Suitcase(string name, string color)
    {
        var model = new Model(name);
        var sculpt = new Sculpt();
        Paint leather = Paint.Of(color, 0.4f), strap = Paint.Of("#3a2010", 0.4f);
        sculpt.Box(leather, V(0f, 0.255f, 0f), V(0.33f, 0.215f, 0.1f), 0.045f, null, 4);
        sculpt.Box(strap, V(0f, 0.255f, 0f), V(0.333f, 0.218f, 0.006f), 0.004f);
        foreach (float side in new[] { -1f, 1f })
        {
            sculpt.Box(strap, V(side * 0.18f, 0.255f, 0f), V(0.022f, 0.219f, 0.104f), 0.012f);
            sculpt.Box(Brass, V(side * 0.18f, 0.36f, 0.105f), V(0.03f, 0.022f, 0.005f), 0.004f);
            foreach (float z in new[] { -1f, 1f }) sculpt.Lathe(strap, V(side * 0.27f - 0.012f, 0.028f, z * 0.06f), Vector3.right, 14, new Vector2(0f, 0f), new Vector2(0.028f, 0f), new Vector2(0.028f, 0.024f), new Vector2(0f, 0.024f));
        }
        sculpt.Tube(strap, 0.012f, 8, V(-0.08f, 0.465f, 0f), V(-0.07f, 0.505f, 0f), V(-0.035f, 0.522f, 0f), V(0.035f, 0.522f, 0f), V(0.07f, 0.505f, 0f), V(0.08f, 0.465f, 0f));
        // Stickers of better holidays.
        sculpt.Lathe(Paint.Of("#2f7f8c", 0.5f), V(-0.02f, 0.29f, 0.0995f), Vector3.forward, 22, new Vector2(0.055f, 0f), new Vector2(0.055f, 0.0015f), new Vector2(0f, 0.0016f));
        sculpt.Lathe(Paint.Of("#e8c65a", 0.5f), V(-0.02f, 0.29f, 0.101f), Vector3.forward, 22, new Vector2(0.028f, 0f), new Vector2(0.028f, 0.0015f), new Vector2(0f, 0.0016f));
        sculpt.Box(Paint.Of("#d9d2bd", 0.4f), V(0.075f, 0.18f, 0.1005f), V(0.05f, 0.03f, 0.0015f), 0.001f, Quaternion.Euler(0f, 0f, 14f), 1);
        sculpt.Box(Paint.Of("#c23b2c", 0.4f), V(0.075f, 0.18f, 0.1025f), V(0.04f, 0.009f, 0.0015f), 0.001f, Quaternion.Euler(0f, 0f, 14f), 1);
        model.Part("Case", null, Vector3.zero, sculpt);
        return model.Save();
    }
}
