using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootGore;
using static LootModels;

// Loot that somebody kept on purpose. Drawn ten times as large, in decimetres.
public static class LootCurious
{
    public static readonly string[] Names = { "Stuffed toad", "Bone hourglass", "Soap with hair", "Thumbscrew", "Hand mirror", "Restless bottle" };

    static readonly Paint
        Toad = Paint.Of("#565026", 0.45f).With(Pattern.Skin, "#2f2a12", 22f), Straw = Paint.Of("#9a7f42", 0.1f), Oak = Paint.Of("#3a2416", 0.4f).With(Pattern.Wood, "#1a0f08", 5f), Meal = Paint.Of("#b3a584", 0.05f),
        Soap = Paint.Of("#b89a86", 0.62f), China = Paint.Of("#a8a69a", 0.86f), Hair = Paint.Of("#120c09", 0.6f), Mirror = Paint.Of("#59636a", 0.85f, 0.25f), Glassy = Paint.Of("#39443a", 0.85f), Fluid = Paint.Of("#3d4a1c", 0.4f),
        Cork = Paint.Of("#6d5030", 0.08f), Wax = Paint.Of("#4d0d0c", 0.6f), Worm = Paint.Of("#a77f78", 0.88f).With(Pattern.Skin, "#7d4c4a", 30f);

    public static GameObject[] All() => new[] { StuffedToad(), Hourglass(), HairySoap(), Thumbscrew(), HandMirror(), Bottle() };

    public static Transform Part(Model model, string name, Vector3 place, Sculpt s, float dirt, float worth, Material look = null)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        if (dirt > 0f) Soil(s, 0, dirt);
        s.WithoutUnseen();
        Transform part = LootStrange.Part(model, name, place * Small, s, worth);
        if (look != null) (part.GetComponent<MeshRenderer>().sharedMaterial, part.GetComponent<MeshRenderer>().shadowCastingMode) = (look, UnityEngine.Rendering.ShadowCastingMode.Off);
        return part;
    }

    static GameObject Save(int which, Sculpt s, float dirt, float worth)
    {
        var model = new Model(Names[which]);
        Part(model, "Body", Vector3.zero, s, dirt, worth);
        return model.Save();
    }

    // ---- The drug room

    // Whoever stuffed him was in a hurry: he has burst at the side.
    static GameObject StuffedToad()
    {
        var s = new Sculpt();
        Turned(s, Oak, Vector3.zero, Quaternion.identity, 22, 48, P(0f, 0.004f), P(0.78f, 0.004f), P(0.8f, 0.03f), P(0.74f, 0.07f), P(0.72f, 0.11f), P(0.68f, 0.13f), P(0f, 0.132f));
        Block(s, Gilt, V(0f, 0.065f, 0.755f), V(0.19f, 0.034f, 0.012f));
        var v = new Volume().Ball(V(0f, 0.47f, -0.14f), V(0.42f, 0.33f, 0.46f), 0.02f, Quaternion.Euler(-14f, 0f, 0f)).Ball(V(0f, 0.62f, 0.25f), V(0.35f, 0.2f, 0.28f), 0.1f);
        foreach (float side in Sides)
        {
            v.Ball(V(side * 0.2f, 0.77f, 0.24f), Vector3.one * 0.115f, 0.05f).Ball(V(side * 0.3f, 0.66f, -0.02f), V(0.1f, 0.06f, 0.15f), 0.04f)
             .Limb(V(side * 0.33f, 0.44f, 0.14f), V(side * 0.52f, 0.33f, 0.24f), 0.105f, 0.075f, 0.05f).Limb(V(side * 0.52f, 0.33f, 0.24f), V(side * 0.42f, 0.165f, 0.4f), 0.075f, 0.055f, 0.03f)
             .Limb(V(side * 0.3f, 0.35f, -0.34f), V(side * 0.6f, 0.42f, -0.08f), 0.15f, 0.11f, 0.06f).Limb(V(side * 0.6f, 0.42f, -0.08f), V(side * 0.52f, 0.2f, -0.34f), 0.1f, 0.06f, 0.03f).Limb(V(side * 0.52f, 0.2f, -0.34f), V(side * 0.6f, 0.16f, -0.06f), 0.055f, 0.045f, 0.03f);
            for (int k = 0; k < 4; k++)
            {
                float a = side * (-25f + 27f * k) * Mathf.Deg2Rad;
                Vector3 front = V(side * 0.42f, 0.155f, 0.4f), back = V(side * 0.6f, 0.155f, -0.06f), way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                foreach ((Vector3 foot, float long_) in new[] { (front, 0.19f), (back, 0.26f) }) Rod(s, Toad, new[] { foot - way * 0.03f + V(0f, 0.015f, 0f), foot + way * long_ * 0.8f, foot + way * long_ }, t => t < 0.3f ? 0.03f : t < 0.7f ? 0.018f : 0.028f, 4);
            }
            for (int k = 0; k < 6; k++)
            {
                Vector3 Lip(float t) => V(side * 0.33f * Mathf.Sin(t * 1.5f), 0.585f + 0.05f * t * t, 0.25f + 0.29f * Mathf.Cos(t * 1.5f));
                v.CarveLimb(Lip(k / 6f), Lip((k + 1) / 6f), 0.013f, 0.013f, 0.012f);
            }
            v.CarveBall(V(side * 0.05f, 0.7f, 0.5f), Vector3.one * 0.016f);
        }
        // Where he burst.
        Vector3 hole = V(0.385f, 0.55f, -0.06f);
        v.CarveBall(hole, V(0.07f, 0.06f, 0.17f), 0.015f, Quaternion.Euler(24f, 20f, 0f));
        int first = s.Count;
        v.Fold(p => 0.01f * Flesh.Noise(p, 11f) + 0.005f * Flesh.Noise(p, 30f)).Skin(s, Toad, 0.036f);
        s.Shade(first, (p, n, now) =>
        {
            now = Color.Lerp(now, Flesh.Of("#8d7f50"), 0.8f * Flesh.Step(0.1f, 0.7f, -n.y + 0.4f * (0.45f - p.y)));
            now = Color.Lerp(now, Flesh.Of("#2a1c0c"), 0.75f * Flesh.Step(0.52f, 0.66f, Flesh.Noise(p, 5f)) * Mathf.Clamp01(n.y + 0.5f));
            return Color.Lerp(now, Flesh.Of("#1a0d06"), 0.9f * Flesh.Bell((p - hole).magnitude, 0.1f)) * (0.75f + 0.5f * Flesh.Noise(p, 19f));
        });
        // One eye of a toad, and one that they had lying around.
        var eyes = new Sculpt();
        Eye(eyes, V(-0.235f, 0.8f, 0.285f), 0.088f, V(-0.3f, 0.3f, 0.9f), "#b0791a");
        Eye(eyes, V(0.235f, 0.8f, 0.285f), 0.095f, V(0.12f, 0.45f, 0.9f), "#5d7f8c");
        for (int i = 0; i < 13; i++)
        {
            Vector3 from = hole + V(-0.03f, 0.05f * (Own(i, 62) - 0.5f), -0.12f + 0.02f * i), way = V(0.9f, Own(i, 63) - 0.6f, 0.9f * (Own(i, 64) - 0.3f)).normalized;
            Rod(s, Straw, new[] { from, from + way * 0.12f, from + way * 0.22f + V(0f, -0.09f, 0f) }, _ => 0.009f, 3);
        }
        // They tried to close it.
        for (int i = 0; i < 4; i++) Rod(s, Hair, 0.01f, 3, hole + V(-0.04f, 0.09f, -0.1f + 0.07f * i), hole + V(0.045f, 0.02f, -0.09f + 0.07f * i), hole + V(0.02f, -0.1f, -0.11f + 0.07f * i));
        // Warts, some of them ripe.
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.4f, up = Mathf.Lerp(0.25f, 0.98f, Own(i, 60)), size_ = Mathf.Lerp(0.025f, 0.055f, Own(i, 61));
            Vector3 n = V(Mathf.Cos(a) * Mathf.Sqrt(1f - up * up), up, Mathf.Sin(a) * Mathf.Sqrt(1f - up * up)), at = V(0f, 0.47f, -0.14f) + Quaternion.Euler(-14f, 0f, 0f) * Vector3.Scale(n, V(0.42f, 0.33f, 0.46f));
            if ((at - hole).magnitude < 0.16f || at.z > 0.12f) continue;
            first = s.Count;
            Egg(s, Toad, at, Vector3.one * size_, null, 4, 5);
            bool isRipe = i % 3 == 0;
            s.Shade(first, (p, q, now) => Color.Lerp(now, Flesh.Of(isRipe ? "#a08a3c" : "#7a4a2c"), 0.8f * Flesh.Step(-0.2f, 0.8f, Vector3.Dot(p - at, n) / size_)));
        }
        // His mouth had to stay shut.
        foreach (float side in Sides) for (int k = 0; k < 4; k++)
        {
            float t = 0.12f + 0.2f * k;
            Vector3 lip = V(side * 0.345f * Mathf.Sin(t * 1.5f), 0.59f + 0.05f * t * t, 0.25f + 0.3f * Mathf.Cos(t * 1.5f)), out_ = V(side * Mathf.Sin(t * 1.5f), 0f, Mathf.Cos(t * 1.5f));
            Rod(s, Hair, 0.011f, 3, lip + V(side * 0.025f, 0.06f, 0f) - out_ * 0.02f, lip + out_ * 0.02f, lip + V(-side * 0.015f, -0.06f, 0f) - out_ * 0.02f);
        }
        Drip(s, Paint.Of("#1c0d08", 0.7f), 0.026f, V(0.05f, 0.57f, 0.545f), V(0.055f, 0.48f, 0.53f), V(0.05f, 0.4f, 0.48f));
        // Pins of whoever studied him.
        for (int i = 0; i < 3; i++)
        {
            Vector3 foot = V(-0.12f + 0.14f * i, 0.74f, -0.12f - 0.1f * i), top = foot + V(-0.05f + 0.05f * i, 0.2f, -0.05f);
            Rod(s, Shine, 0.008f, 3, foot, top);
            Egg(s, Ruby, top, Vector3.one * 0.028f, null, 4, 6);
        }
        var model = new Model(Names[0]);
        Part(model, "Body", Vector3.zero, s, 0.3f, 0.35f);
        Exact(model, "Eyes", eyes);
        return model.Save();
    }

    // The thing in it does not like being carried.
    static GameObject Bottle()
    {
        var model = new Model(Names[5]);
        Vector2[] outside = { P(0f, 0.03f), P(0.2f, 0.02f), P(0.4f, 0f), P(0.45f, 0.05f), P(0.46f, 0.2f), P(0.46f, 0.9f), P(0.42f, 1.1f), P(0.24f, 1.26f), P(0.15f, 1.38f), P(0.14f, 1.62f), P(0.18f, 1.65f), P(0.18f, 1.72f), P(0.14f, 1.74f) };
        var s = new Sculpt();
        Turned(s, Cork, V(0f, 1.6f, 0f), Quaternion.identity, 10, 24, P(0f, 0f), P(0.115f, 0.01f), P(0.125f, 0.2f), P(0.115f, 0.27f), P(0f, 0.275f));
        // Sealed with wax that ran down, and tied with wire.
        Turned(s, Wax, V(0f, 1.66f, 0f), Quaternion.identity, 14, 32, P(0.187f, -0.05f), P(0.2f, 0f), P(0.195f, 0.07f), P(0.15f, 0.11f), P(0.14f, 0.2f), P(0.1f, 0.24f), P(0f, 0.245f));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f, low = 0.1f + 0.35f * Own(i, 65);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
Drip(s, Wax, 0.04f, way * 0.19f + V(0f, 1.68f, 0f), way * 0.2f + V(0f, 1.61f, 0f), way * 0.165f + V(0f, 1.6f - low * 0.6f, 0f));
        }
        foreach (float y in new[] { 1.44f, 1.47f, 1.5f }) Rod(s, Rust, Circle(V(0f, y, 0f), V(0.155f, 0f, 0f), V(0f, 0.01f, 0.155f), 24), _ => 0.009f, 6);
        // Whoever caught it, warned.
        Vector3 On(Vector2 p) => V(-Mathf.Sin(p.x / 0.46f) * 0.464f, p.y, Mathf.Cos(p.x / 0.46f) * 0.464f);
        s.Sheet(Paint.Of("#9b8558", 0.08f), (r, c) => (On(P(Mathf.Lerp(-0.36f, 0.36f, c), Mathf.Lerp(0.42f - (c > 0.8f ? 0.1f : 0f), 0.08f + (c < 0.2f ? 0.06f : 0f), r))), On(P(Mathf.Lerp(-0.36f, 0.36f, c), 0f))), 2, 7);
        void Line(float x, float y, float toX, float toY, float wide = 0.017f) => Stroke(s, Hollow, On(P(x, y)) * 1.012f, On(P(toX, toY)) * 1.012f, On(P((x + toX) / 2f, 0f)), wide);
        foreach (float x in new[] { -0.22f, 0.02f })
        {
            Line(x, 0.34f, x, 0.22f);
            if (x < 0f) { Line(x, 0.33f, x + 0.13f, 0.23f); Line(x + 0.13f, 0.34f, x + 0.13f, 0.22f); }
            else { Line(x, 0.33f, x + 0.13f, 0.33f); Line(x + 0.13f, 0.34f, x + 0.13f, 0.22f); Line(x + 0.13f, 0.23f, x, 0.23f); }
        }
        Line(-0.25f, 0.16f, 0.25f, 0.17f, 0.01f);
        Smear(s, Dried, On, P(0.25f, 0.15f), P(0.09f, 0.07f), Vector3.forward, 87, 8);
        // From the inside.
        for (int i = 0; i < 4; i++) Stroke(s, White, On(P(-0.1f + 0.06f * i, 0.93f - 0.02f * i)) * 0.99f, On(P(-0.17f + 0.06f * i, 0.62f + 0.05f * Own(i, 88))) * 0.99f, Vector3.forward, 0.012f);
        Part(model, "Body", Vector3.zero, s, 0.2f, 0.48f);

        var thing = new Sculpt();
        Vector3[] coil = Enumerable.Range(0, 14).Select(i => V(Mathf.Cos(i * 0.95f) * (0.23f - 0.007f * i), -0.4f + i * 0.06f, Mathf.Sin(i * 0.95f) * (0.23f - 0.007f * i))).ToArray();
        thing.Cord(Worm, 60, 9, t => Flesh.Bent(coil, t), (t, c) => (0.02f + 0.085f * Mathf.Pow(t, 0.7f)) * Mathf.Sqrt(Mathf.Max(0.001f, 1f - Mathf.Pow(t, 18f))) * (1f + 0.09f * Mathf.Sin(t * 150f)), Vector3.up,
            (p, n, t, c) => Color.Lerp(Color.Lerp(Worm.Color, Flesh.Of("#5c2a3a"), 0.8f * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p, 9f))), Flesh.Of("#c9b79a"), 0.5f * Flesh.Bell(c - 0.5f, 0.15f)));
        Vector3 head = coil[13], ahead = (coil[13] - coil[12]).normalized, aside = Vector3.Cross(Vector3.up, ahead).normalized;
        foreach (float side in Sides) Eye(thing, head + aside * (side * 0.066f) + V(0f, 0.045f, 0f) - ahead * 0.03f, 0.04f, (aside * side + ahead * 0.8f + V(0f, 0.3f, 0f)).normalized, "#8f1a10");
        // A mouth full of needles, and small hands.
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f;
            Vector3 way = aside * Mathf.Cos(a) + Vector3.Cross(ahead, aside) * Mathf.Sin(a);
            Rod(thing, Bone, new[] { head + way * 0.05f - ahead * 0.01f, head + way * 0.045f + ahead * 0.045f, head + way * 0.02f + ahead * 0.075f }, t => 0.011f * (1f - 0.9f * t), 6);
        }
        foreach (float side in Sides)
        {
            Vector3 shoulder = coil[11] + V(0f, 0.02f, 0f), wrist = shoulder * 1.25f + V(0f, 0.12f * side, 0f);
            Rod(thing, Worm, Bend(6, shoulder, shoulder * 1.2f + V(0f, 0.03f * side, 0f), wrist), _ => 0.02f, 8);
            for (int k = 0; k < 4; k++) Rod(thing, Worm, 0.008f, 5, wrist, wrist + Quaternion.Euler(0f, 35f * (k - 1.5f), 0f) * V(wrist.x, 0f, wrist.z).normalized * 0.05f, wrist + Quaternion.Euler(0f, 45f * (k - 1.5f), 0f) * V(wrist.x, 0f, wrist.z).normalized * 0.07f + V(0f, -0.02f, 0f));
        }
        model.Root.AddComponent<BottleThing>().Thing = Part(model, "Thing", V(0f, 0.62f, 0f), thing, 0f, 0.45f);

        var fluid = new Sculpt();
        Turned(fluid, Fluid, Vector3.zero, Quaternion.identity, 8, 18, P(0f, 0.05f), P(0.38f, 0.05f), P(0.42f, 0.1f), P(0.43f, 0.5f), P(0.43f, 0.95f), P(0.42f, 1.03f), P(0.4f, 1.04f), P(0f, 1.035f));
        Part(model, "Fluid", Vector3.zero, fluid, 0f, 0.4f, LootRare.Clear("Bottle fluid", new Color(0.24f, 0.3f, 0.03f, 0.42f), 0.6f, -1));
        var glass = new Sculpt();
        Turned(glass, Glassy, Vector3.zero, Quaternion.identity, 25, 18, outside);
        Part(model, "Glass", Vector3.zero, glass, 0f, 0.6f, LootRare.Clear("Bottle glass", new Color(0.35f, 0.55f, 0.3f, 0.16f), 0.95f, 0));
        return model.Save();
    }

    // ---- The clock room

    // It runs on somebody. What did not go through the mill lies on top.
    static GameObject Hourglass()
    {
        var model = new Model(Names[1]);
        var s = new Sculpt();
        foreach (float y in new[] { 0f, 1.72f })
            Turned(s, Oak, V(0f, y, 0f), Quaternion.identity, 8, 20, P(0f, 0.004f), P(0.57f, 0.004f), P(0.6f, 0.04f), P(0.56f, 0.075f), P(0.55f, 0.1f), P(0.59f, 0.13f), P(0.56f, 0.16f), P(0f, 0.164f));
        // Held up by the bones of three fingers.
        for (int i = 0; i < 3; i++)
        {
            float a = (i + 0.25f) * 2f * Mathf.PI / 3f;
            Vector3 at = V(Mathf.Cos(a) * 0.49f, 0f, Mathf.Sin(a) * 0.49f);
            float[] ends = { 0.17f, 0.85f, 1.34f, 1.7f };
            for (int k = 0; k < 3; k++) Long(s, at + V(0f, ends[k], 0f), at + V(0f, ends[k + 1], 0f), 0.043f - 0.004f * k, 6);
            foreach (float y in new[] { 0.85f, 1.34f }) Rod(s, Gilt, Circle(at + V(0f, y, 0f), V(0.066f, 0f, 0f), V(0f, 0f, 0.066f), 9), _ => 0.016f, 4);
        }
        int first = s.Count;
        Turned(s, Meal, Vector3.zero, Quaternion.identity, 12, 18, P(0f, 0.18f), P(0.3f, 0.18f), P(0.365f, 0.26f), P(0.385f, 0.36f), P(0.33f, 0.42f), P(0.17f, 0.52f), P(0.05f, 0.61f), P(0f, 0.625f));
        Turned(s, Meal, Vector3.zero, Quaternion.identity, 11, 18, P(0.012f, 0.945f), P(0.05f, 1.03f), P(0.19f, 1.13f), P(0.33f, 1.27f), P(0.365f, 1.37f), P(0.25f, 1.33f), P(0.1f, 1.27f), P(0f, 1.25f));
        s.Shade(first, (p, n, now) => Color.Lerp(now * (0.7f + 0.6f * Flesh.Noise(p, 60f)), Flesh.Of("#5e1c14"), 0.55f * Flesh.Step(0.62f, 0.74f, Flesh.Noise(p, 9f))));
        Rod(s, Meal, 0.008f, 6, V(0f, 0.6f, 0f), V(0f, 0.8f, 0f), V(0f, 0.96f, 0f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * 2.4f, far = 0.13f + 0.13f * Own(i, 66);
            bool isTop = i < 4;
            Tooth(s, Bone, V(Mathf.Cos(a) * far, isTop ? 1.31f + 0.25f * far : 0.63f - 0.62f * far, Mathf.Sin(a) * far), V(Own(i, 67) - 0.5f, 0.6f, Own(i, 68) - 0.2f).normalized, Vector3.right, 0.085f, 0.8f);
        }
        // This one was not ground at all.
        Vector3[] finger = { V(0.13f, 0.42f, 0.13f), V(0.15f, 0.6f, 0.16f), V(0.1f, 0.74f, 0.17f), V(0.02f, 0.78f, 0.16f) };
        first = s.Count;
        Rod(s, Dead, Bend(7, finger), t => 0.05f + 0.01f * (Flesh.Bell(t - 0.36f, 0.08f) + Flesh.Bell(t - 0.68f, 0.07f)) - 0.014f * t, 6);
        Egg(s, Nail, finger[3] + V(0.02f, 0.034f, 0.004f), V(0.035f, 0.008f, 0.024f), Quaternion.Euler(0f, 0f, 24f), 4, 6);
        // Dried on the inside of the glass, where he hit it.
        Vector3 Glass(float a, float y, float far) => V(Mathf.Sin(a) * far, y, Mathf.Cos(a) * far);
        Smear(s, Dried, p => Glass(p.x, p.y, 0.405f), P(-0.35f, 1.5f), P(0.24f, 0.09f), Vector3.forward, 71, 9);
        foreach (float a in new[] { -0.5f, -0.36f, -0.22f }) Drip(s, Dried, 0.018f, Glass(a, 1.47f, 0.4f), Glass(a, 1.38f, 0.385f), Glass(a, 1.32f, 0.355f));
        Part(model, "Body", Vector3.zero, s, 0.3f, 0.55f);
        var glass = new Sculpt();
        Turned(glass, Glassy, Vector3.zero, Quaternion.identity, 23, 18, P(0.28f, 0.165f), P(0.4f, 0.24f), P(0.425f, 0.4f), P(0.36f, 0.6f), P(0.17f, 0.78f), P(0.045f, 0.9f), P(0.045f, 0.98f), P(0.17f, 1.1f), P(0.36f, 1.28f), P(0.425f, 1.48f), P(0.4f, 1.64f), P(0.28f, 1.715f));
        Part(model, "Glass", Vector3.zero, glass, 0f, 0.6f, LootRare.Clear("Jar glass", new Color(0.62f, 0.7f, 0.58f, 0.09f), 0.95f, 0));
        return model.Save();
    }

    // ---- The bath house

    // Nobody here has hair like this.
    static GameObject HairySoap()
    {
        var s = new Sculpt();
        var dish = new Volume().Ball(V(0f, 0.24f, 0f), V(0.72f, 0.24f, 0.52f)).CarveBall(V(0f, 0.31f, 0f), V(0.66f, 0.24f, 0.46f), 0.02f).Cut(V(0f, 0.22f, 0f), Vector3.up, 0.02f).Ball(V(0f, 0.035f, 0f), V(0.36f, 0.035f, 0.26f), 0.03f);
        for (int i = 0; i < 26; i++) dish.Ball(V(Mathf.Cos(i * Mathf.PI / 13f) * 0.71f, 0.215f, Mathf.Sin(i * Mathf.PI / 13f) * 0.51f), Vector3.one * 0.05f, 0.02f);
        int first = s.Count;
        dish.Skin(s, China, 0.034f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#4a3a22"), 0.8f * Flesh.Bell(Flesh.Noise(p, 3.5f) - 0.5f, 0.014f) + 0.5f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p, 5f)) * (1f - Flesh.Step(0.1f, 0.2f, p.y))));
        var bar = new Volume().Block(V(0f, 0.24f, 0f), V(0.44f, 0.13f, 0.28f), 0.11f, 0.02f, Quaternion.Euler(3f, 8f, -4f)).CarveBall(V(0.05f, 0.47f, 0.02f), V(0.42f, 0.13f, 0.22f), 0.05f);
        for (int i = 0; i < 5; i++) bar.CarveLimb(V(-0.36f + 0.12f * i, 0.37f, -0.26f + 0.1f * Own(i, 69)), V(-0.28f + 0.16f * i, 0.36f, -0.05f + 0.25f * Own(i, 70)), 0.009f, 0.004f, 0.01f);
        first = s.Count;
        bar.Fold(p => 0.012f * Flesh.Noise(p, 6f)).Skin(s, Soap, 0.034f);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#d3c3a5"), 0.6f * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p, 4f))), Flesh.Of("#7c2a26"), 0.55f * Flesh.Step(0.6f, 0.75f, Flesh.Noise(p + V(3f, 0f, 0f), 6f))));
        // What did not go down the drain.
        s.Sheet(Paint.Of("#3d0b0a", 0.85f), (r, c) => (V(Mathf.Cos(c * 2f * Mathf.PI) * 0.6f * r, 0.155f, Mathf.Sin(c * 2f * Mathf.PI) * 0.42f * r), Vector3.up), 2, 17);
        // Long black hair, wet and in locks: in it, over it and out of the dish.
        Vector3[][] locks =
        {
            new[] { V(0.1f, 0.33f, 0f), V(0.18f, 0.385f, 0.16f), V(0.22f, 0.32f, 0.3f), V(0.14f, 0.2f, 0.34f), V(-0.06f, 0.19f, 0.36f), V(-0.28f, 0.2f, 0.33f), V(-0.42f, 0.22f, 0.24f) },
            new[] { V(-0.05f, 0.33f, -0.05f), V(-0.26f, 0.385f, 0.05f), V(-0.41f, 0.32f, 0.08f), V(-0.49f, 0.2f, 0.06f), V(-0.5f, 0.21f, -0.1f), V(-0.4f, 0.21f, -0.26f), V(-0.2f, 0.22f, -0.33f) },
        };
        for (int k = 0; k < 2; k++) for (int i = 0; i < 7; i++)
        {
            Vector3 off = V(0.05f * (Own(i, 71 + k) - 0.5f), 0.012f * (i % 3), 0.05f * (Own(i, 74 + k) - 0.5f));
            int own = i;
            Rod(s, Hair, Bend(11, locks[k].Select((p, n) => p + off * (1f + 0.5f * n) + V(0.05f * (Own(own * 7 + n, 77) - 0.5f), 0f, 0.05f * (Own(own * 7 + n, 78) - 0.5f))).ToArray()), t => 0.012f * (1f - 0.6f * t), 3);
        }
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f, wide = 0.09f + 0.16f * Own(i, 79);
            Rod(s, Hair, Circle(V(0.04f + 0.08f * (Own(i, 83) - 0.5f), 0.375f + 0.006f * i, 0.01f), V(wide, 0.01f, 0.05f * Mathf.Sin(a)), V(0.05f * Mathf.Cos(a), 0f, wide * 0.62f), 9), _ => 0.011f, 3);
        }
        // And what it was attached to.
        Egg(s, Nail, V(-0.24f, 0.385f, 0.12f), V(0.075f, 0.014f, 0.055f), Quaternion.Euler(24f, 40f, 14f), 4, 8);
        Egg(s, Raw, V(-0.24f, 0.37f, 0.12f), V(0.085f, 0.014f, 0.065f), Quaternion.Euler(18f, 40f, 10f), 4, 8);
        Tooth(s, Bone, V(0.31f, 0.31f, 0.255f), V(0.1f, 0.35f, 0.9f).normalized, Vector3.right, 0.1f, 0.8f);
        Tooth(s, Bone, V(0.39f, 0.25f, 0.2f), V(0.7f, 0.2f, 0.7f).normalized, Vector3.up, 0.095f, 0.8f);
        foreach (float x in new[] { -0.33f, -0.24f, -0.17f }) Drip(s, Blood, 0.028f, V(x, 0.36f, 0.2f), V(x, 0.33f, 0.275f), V(x + 0.01f, 0.24f - 0.05f * Own((int)(x * 99f), 84), 0.29f));
        for (int i = 0; i < 14; i++) Egg(s, i % 3 == 0 ? Blood : Soap, V(-0.5f + 0.2f * Own(i, 74), 0.17f + 0.05f * Own(i, 75), -0.12f + 0.42f * Own(i, 76)), Vector3.one * Mathf.Lerp(0.02f, 0.05f, Own(i, 77)), null, 4, 6);
        return Save(2, s, 0.12f, 0.34f);
    }

    // ---- The torture room

    // They took it off the shelf in a hurry. One thumb stayed behind.
    static GameObject Thumbscrew()
    {
        var s = new Sculpt();
        const float low = 0.13f, high = 0.5f;
        var bars = new Volume().Block(V(0f, low, 0f), V(0.72f, 0.075f, 0.15f), 0.025f).Block(V(0f, high, 0f), V(0.68f, 0.06f, 0.14f), 0.025f);
        foreach (float side in Sides) bars.Ball(V(side * 0.72f, low, 0f), V(0.12f, 0.08f, 0.17f), 0.03f).Ball(V(side * 0.68f, high, 0f), V(0.1f, 0.065f, 0.155f), 0.03f).Limb(V(side * 0.55f, 0.03f, -0.13f), V(side * 0.55f, 0.03f, 0.13f), 0.05f, 0.05f, 0.02f);
        int first = s.Count;
        bars.Cut(V(0f, 0.002f, 0f), Vector3.down).Fold(p => 0.012f * Flesh.Noise(p, 6f) + 0.006f * Flesh.Noise(p, 18f)).Skin(s, Rust, 0.032f);
        s.Shade(first, (p, n, now) =>
        {
            now = Color.Lerp(now, Flesh.Of("#6b3214"), 0.7f * Flesh.Step(0.48f, 0.7f, Flesh.Noise(p, 7f)));
            return Color.Lerp(now, Flesh.Of("#3d0506"), 0.95f * Flesh.Bell(p.x + 0.25f, 0.16f) * Flesh.Step(0.35f, 0.55f, Flesh.Noise(V(p.x, p.y * 0.3f, p.z), 13f)));
        });
        foreach (float side in Sides)
        {
            Turned(s, Rust, V(side * 0.56f, 0.1f, 0f), Quaternion.identity, 40, 8, Enumerable.Range(0, 40).Select(k => P(k == 39 ? 0f : k % 2 == 0 ? 0.052f : 0.038f, k * 0.0195f)).ToArray());
            // Nuts with six sides.
            Turned(s, Rust, V(side * 0.56f, high + 0.06f, 0f), Quaternion.identity, 8, 6, P(0.05f, 0f), P(0.105f, 0.004f), P(0.105f, 0.085f), P(0.05f, 0.09f));
        }
        Turned(s, Rust, V(0f, high - 0.02f, 0f), Quaternion.identity, 31, 9, Enumerable.Range(0, 31).Select(k => P(k == 30 ? 0f : k % 2 == 0 ? 0.075f : 0.057f, k * 0.02f)).ToArray());
        // The wing by which it is turned.
        foreach (float side in Sides) Rod(s, Rust, Bend(14, V(0f, 1.02f, 0f), V(side * 0.14f, 1.02f, 0f), V(side * 0.26f, 1.13f, 0f), V(side * 0.17f, 1.26f, 0f), V(side * 0.03f, 1.15f, 0f)), _ => 0.034f, 6);
        Egg(s, Rust, V(0f, 1.06f, 0f), V(0.08f, 0.09f, 0.08f), null, 9, 14);
        for (int i = 0; i < 9; i++) foreach (float z in Sides)
        {
            Vector3 at = V(-0.4f + 0.1f * i, low + 0.06f, z * 0.06f);
            Rod(s, i % 3 == 0 ? Blood : Rust, new[] { at, at + V(0f, 0.1f, 0f) }, t => 0.034f * (1f - 0.9f * t), 5);
        }

        var thumb = new Volume().Limb(V(-0.25f, 0.33f, -0.3f), V(-0.25f, 0.33f, -0.02f), 0.095f, 0.085f).Limb(V(-0.25f, 0.33f, 0.06f), V(-0.24f, 0.31f, 0.29f), 0.1f, 0.085f, 0.03f).Ball(V(-0.25f, 0.32f, 0.02f), V(0.135f, 0.085f, 0.11f), 0.03f);
        thumb.Cut(V(-0.25f, 0.33f, -0.27f), V(0.1f, 0.1f, -1f), 0.01f);
        first = s.Count;
        thumb.Fold(p => 0.007f * Flesh.Noise(p, 14f) + 0.006f * Flesh.Noise(V(p.x, p.y, p.z * 3f), 12f)).Skin(s, Skin, 0.018f);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now, Flesh.Of("#4b2440"), 0.85f * Flesh.Step(-0.02f, 0.2f, p.z)), Flesh.Of("#4a0607"), Mathf.Clamp01(1.1f * Flesh.Bell(p.z, 0.08f) + 1f - Flesh.Step(-0.27f, -0.18f, p.z))));
        // The nail came up first.
        Egg(s, Raw, V(-0.24f, 0.385f, 0.25f), V(0.07f, 0.02f, 0.1f), Quaternion.Euler(14f, 6f, 5f), 4, 8);
        Egg(s, Nail, V(-0.225f, 0.425f, 0.235f), V(0.058f, 0.014f, 0.085f), Quaternion.Euler(-12f, 14f, -16f), 5, 8);
        Rod(s, Bone, 0.036f, 10, V(-0.25f, 0.33f, -0.22f), V(-0.252f, 0.335f, -0.32f), V(-0.253f, 0.338f, -0.34f));
        for (int i = 0; i < 5; i++) Drip(s, Blood, 0.03f, V(-0.38f + 0.065f * i, 0.25f, 0.08f), V(-0.38f + 0.065f * i, 0.205f, 0.155f), V(-0.38f + 0.065f * i, 0.16f, 0.165f), V(-0.375f + 0.065f * i, 0.11f - 0.09f * Own(i, 78), 0.165f));
        foreach (float x in new[] { -0.33f, -0.2f }) Drip(s, Blood, 0.026f, V(x, 0.45f, 0.13f), V(x, 0.42f, 0.145f), V(x + 0.01f, 0.35f, 0.135f));
        // The one before him left something too.
        first = s.Count;
        Egg(s, Skin, V(0.24f, 0.225f, 0.02f), V(0.12f, 0.03f, 0.15f), Quaternion.Euler(0f, 20f, 0f), 5, 9);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#2b0b0c"), 0.5f + 0.5f * Flesh.Noise(p, 9f)));
        for (int i = 0; i < 4; i++) Drip(s, Blood, 0.024f, V(0.14f + 0.06f * i, 0.225f, 0.12f), V(0.14f + 0.06f * i, 0.2f, 0.16f), V(0.14f + 0.06f * i, 0.13f - 0.06f * Own(i, 79), 0.162f));
        Spill(s, Blood, V(-0.26f, 0f, 0.27f), 0.2f, 12);
        return Save(3, s, 0.35f, 0.42f);
    }

    // ---- The corridors

    // Look long enough and it is not you.
    static GameObject HandMirror()
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, 0.1f, -0.42f);
        const float wide = 0.46f, deep = 0.6f;
        Vector3 Oval(float a, float grow) => middle + V(Mathf.Sin(a) * wide * grow, 0f, Mathf.Cos(a) * deep * grow);
        // The back, then the glass with somebody in it.
        s.Sheet(Shine, (r, c) => (Oval(c * 2f * Mathf.PI, r) + V(0f, -0.085f + 0.05f * r * r, 0f), Vector3.down), 7, 49);
        var glass = new Sculpt();
        glass.Sheet(Mirror, (r, c) => (Oval(c * 2f * Mathf.PI, r) + V(0f, 0.012f, 0f), Vector3.up), 17, 33);
        glass.Shade(0, (p, n, now) =>
        {
            // The handle is below: the face looks up at whoever holds it.
            float x = (p.x - middle.x) / 0.25f, y = -(p.z - middle.z) / 0.36f, away = x * x + y * y + 0.35f * Mathf.Max(0f, -y) * x * x;
            float face = 1f - Flesh.Step(0.75f, 1.25f, away), eyes = Flesh.Bell(new Vector2((Mathf.Abs(x) - 0.4f) / 1.2f, y - 0.18f).magnitude, 0.21f), mouth = Flesh.Bell(new Vector2(x * 1.15f, (y + 0.55f) * 0.62f).magnitude, 0.2f), nose = Flesh.Bell(new Vector2((Mathf.Abs(x) - 0.08f) * 1.5f, y + 0.14f).magnitude, 0.07f);
            now = Color.Lerp(now * 0.35f, Flesh.Of("#d5d8c8"), 0.95f * face * (0.75f + 0.35f * Flesh.Noise(p, 14f)));
            now = Color.Lerp(now, Flesh.Of("#040405"), Mathf.Clamp01(1.2f * eyes + 1.25f * mouth + 0.7f * nose));
            float spots = Flesh.Step(0.62f, 0.72f, Flesh.Noise(p, 24f)) * Flesh.Step(0.55f, 1f, new Vector2((p.x - middle.x) / wide, (p.z - middle.z) / deep).magnitude);
            return Color.Lerp(now, Flesh.Of("#17120c"), spots);
        });
        // Broken from one place, where a fist came down.
        Vector3 hit = middle + V(0.2f, 0.0135f, 0.24f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + 0.3f * Own(i, 80);
            Vector3 at = hit;
            for (int k = 0; k < 4; k++)
            {
                Vector3 next = at + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.06f + 0.07f * Own(i * 9 + k, 81));
                Vector2 on = new Vector2((next.x - middle.x) / wide, (next.z - middle.z) / deep);
                if (on.magnitude > 0.96f) break;
                Stroke(s, White, at, next, Vector3.up, 0.007f);
                at = next;
                a += 0.7f * (Own(i * 9 + k, 82) - 0.5f);
            }
        }
        Rod(s, Shine, Enumerable.Range(0, 37).Select(i => Oval(i * Mathf.PI / 18f, 1.04f)).ToArray(), t => 0.062f, 6);
        Rod(s, Shine, Enumerable.Range(0, 37).Select(i => Oval(i * Mathf.PI / 18f, 0.95f) + V(0f, 0.02f, 0f)).ToArray(), _ => 0.02f, 4);
        // Leaves of silver around it, like thorns.
        for (int i = 0; i < 20; i++)
        {
            float a = (i + 0.5f) * Mathf.PI / 10f;
            if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 0f)) < 20f) continue;
            Rod(s, Shine, Bend(3, Oval(a, 1.06f), Oval(a + 0.05f, 1.2f) + V(0f, 0.02f, 0f), Oval(a + 0.2f, 1.27f)), t => 0.048f * (1f - 0.95f * t), 4);
        }
        Turned(s, Shine, middle + V(0f, 0f, deep * 1.02f), Quaternion.Euler(90f, 0f, 0f), 44, 20, P(0.13f, 0f), P(0.1f, 0.06f), P(0.05f, 0.12f), P(0.075f, 0.17f), P(0.05f, 0.22f), P(0.06f, 0.36f), P(0.075f, 0.5f), P(0.055f, 0.64f), P(0.045f, 0.68f), P(0.085f, 0.74f), P(0.07f, 0.81f), P(0f, 0.84f));
        // The one before you held on until the end.
        Print(s, Blood, p => middle + V(-p.x, 0.004f, -p.y), P(0.2f, 0.32f), 0.2f, -30f, Vector3.up, 85);
        for (int i = 0; i < 4; i++) Drip(s, Blood, 0.02f, middle + V(0.1f + 0.055f * i, 0.014f, 0.2f), middle + V(0.09f + 0.055f * i, 0.014f, 0.32f), middle + V(0.075f + 0.045f * i, 0.014f, 0.4f + 0.05f * Own(i, 86)));
        foreach (float side in Sides) Drip(s, Blood, 0.026f, middle + V(side * 0.05f, 0.09f, deep + 0.05f), middle + V(side * 0.06f, 0.06f, deep + 0.22f), middle + V(side * 0.055f, 0.055f, deep + 0.36f));
        var model = new Model(Names[4]);
        Part(model, "Body", Vector3.zero, s, 0.12f, 0.6f);
        Exact(model, "Mirror", glass);
        return model.Save();
    }
}
