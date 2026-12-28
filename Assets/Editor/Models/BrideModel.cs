using System;
using UnityEngine;
using static Stonework;

// The stone bride: a statue off a grave, with a wreath and a veil of stone around her face. One dress, and for every BridePose its own head, arms and veil. Origin on the floor, looks along +z.
public static class BrideModel
{
    const string Name = "Stone bride";
    // Of what is seen at once: the dress and one pose.
    const int Budget = 12000;
    // The top of her neck, where the head turns.
    static readonly Vector3 Neck = new Vector3(0f, 1.39f, 0f);
    static readonly Paint Stone = Weathered("#77766c", "#55564b", 0.12f), Crack = Paint.Of("#15140f", 0.05f), Tooth = Paint.Of("#8b897c", 0.2f);
    static readonly Color Moss = Flesh.Of("#39452a"), Dirt = Flesh.Of("#2b261c"), Wet = Flesh.Of("#33342d"), Pale = Flesh.Of("#a3a194"), Black = Flesh.Of("#060504");

    public static string Make()
    {
        var model = new Model(Name);
        model.Part("Dress", null, Vector3.zero, Dress());
        foreach (BridePose pose in (BridePose[])Enum.GetValues(typeof(BridePose)))
        {
            Transform own = model.Joint(pose.ToString(), null, Vector3.zero);
            (Quaternion turn, float open, bool isVeiled) = HeadOf(pose);
            var s = new Sculpt();
            Head(s, turn, open, isVeiled);
            Sculpt.Lighten(1f, s);
            model.Part("Head", own, Neck, s, turn);
            var arms = new Sculpt();
            Arms(arms, pose);
            Sculpt.Lighten(0.5f, arms);
            Veil(arms, turn, isVeiled);
            model.Part("Arms", own, Vector3.zero, arms);
        }
        model.Joint("Face", null, Neck + HeadOf(BridePose.Holds).turn * V(0f, 0.125f, 0.09f));
        return Model.Report(model.Save(), Budget * 4);
    }

    // How far the mouth is open, from 0 to 1.
    static (Quaternion turn, float open, bool isVeiled) HeadOf(BridePose pose) => pose switch
    {
        BridePose.Prays => (Quaternion.Euler(24f, 0f, 0f), 0f, true),
        BridePose.Weeps => (Quaternion.Euler(30f, 0f, 0f), 0f, true),
        BridePose.Watches => (Quaternion.Euler(-3f, 0f, 7f), 0f, true),
        BridePose.Points => (Quaternion.Euler(12f, -6f, -11f), 0f, true),
        BridePose.Unveils => (Quaternion.Euler(14f, 4f, 9f), 0f, false),
        BridePose.Reaches => (Quaternion.Euler(6f, 0f, -14f), 0.85f, false),
        _ => (Quaternion.Euler(10f, 0f, 5f), 1f, false),
    };

    // ---- What the rain and the years did

    static void Weather(Sculpt s, int from, float high, Quaternion turn, float dark) => s.Shade(from, (p, way, color) =>
    {
        Vector3 at = turn * p + Vector3.up * high, up = turn * way;
        color *= Mathf.Lerp(0.5f, 1.25f, 0.6f * Flesh.Noise(at, 9f) + 0.4f * Flesh.Noise(at, 34f));
        color = Color.Lerp(color, Pale, 0.6f * Flesh.Step(0.55f, 0.7f, Flesh.Noise(at + Vector3.one * 3f, 17f)));
        // Water ran straight down for a hundred years.
        float runs = Flesh.Noise(V(at.x * 4f, at.y * 0.3f, at.z * 4f), 9f);
        color = Color.Lerp(color, Wet, dark * Flesh.Step(0.48f, 0.62f, runs) * Flesh.Step(0.9f, 0.2f, Mathf.Abs(up.y)));
        // Moss lies on what looks up and comes from the floor.
        float grows = Flesh.Step(0.35f, 0.6f, Flesh.Noise(at + Vector3.one * 7f, 8f));
        color = Color.Lerp(color, Moss, 0.62f * grows * Mathf.Clamp01(Mathf.Clamp01(up.y * 1.8f - 0.4f) + Flesh.Step(0.7f, 0.1f, at.y)));
        return Color.Lerp(color, Dirt, 0.75f * Flesh.Step(0.2f, 0f, at.y));
    });

    // Down the front of something.
    static Vector3[] Zigzag(Volume v, Vector3 from, Vector3 to, int steps, float wide, int seed)
    {
        var path = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++) path[i] = Vector3.Lerp(from, to, i / (float)steps) + Vector3.right * (Own(new Vector3(i, seed, 3f), seed) - 0.5f) * wide;
        for (int i = 0; i <= steps; i++) path[i] = v.Touch(path[i], Vector3.back);
        return path;
    }

    // ---- The dress

    static Sculpt Dress()
    {
        var s = new Sculpt();
        var v = new Volume().Ball(V(0f, 1.225f, 0.002f), V(0.138f, 0.12f, 0.088f)).Ball(V(0f, 1.08f, 0.004f), V(0.1f, 0.15f, 0.078f), 0.05f).Limb(V(-0.12f, 1.325f, -0.008f), V(0.12f, 1.325f, -0.008f), 0.043f, 0.043f, 0.05f).Limb(V(0f, 1.33f, -0.004f), V(0f, 1.42f, 0f), 0.05f, 0.04f, 0.03f)
            .Ball(V(0f, 1.19f, 0.058f), V(0.098f, 0.052f, 0.048f), 0.03f)
            .Limb(V(0f, 0.93f, 0f), V(0f, 0.72f, 0f), 0.115f, 0.215f, 0.05f).Limb(V(0f, 0.72f, 0f), V(0f, 0.05f, -0.03f), 0.215f, 0.33f, 0.05f)
            // A train that lies behind her: dragged stone.
            .Ball(V(0.03f, 0.03f, -0.32f), V(0.26f, 0.075f, 0.28f), 0.09f)
            .Cut(V(0f, 0f, 0f), Vector3.down);
        v.Fold(p =>
        {
            float around = Mathf.Atan2(p.x, p.z), low = Flesh.Step(0.96f, 0.5f, p.y);
            return 0.022f * low * Mathf.Sin(around * 12f + 1.2f * Mathf.Sin(p.y * 4f + around)) + 0.007f * low * Mathf.Sin(around * 27f + 3f * p.y);
        });
        // A piece broke off the hem.
        v.CarveBall(V(0.29f, 0.03f, 0.22f), V(0.11f, 0.085f, 0.1f), 0.01f);
        v.Dress(s, Stone, 0.021f, 0.8f);
        Weather(s, 0, 0f, Quaternion.identity, 0.6f);
        Sculpt.Lighten(0.6f, s);

        int from = s.Count;
        // Where the surface of the body is, seen from its middle, and a little out of it.
        Vector3 On(float a, float y, float off)
        {
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), at = V(0f, y, 0f) + way * 0.03f;
            for (int i = 0; i < 24; i++) at -= way * v.At(at) * 0.8f;
            return at + way * off;
        }
        Func<Vector3, Vector3, float, float, Color> plain = (_, _, _, _) => Stone.Color;
        const float round = 2f * Mathf.PI;
        // The bodice stands off her: seams of whalebone, and a point over the skirt.
        float Low(float a) => 0.962f - 0.075f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(0f, a * Mathf.Rad2Deg) / 34f, 2f));
        float Top(float a) => 1.262f + 0.018f * Mathf.Cos(a);
        s.Hide(Stone, 9, 41, (r, c) =>
        {
            float a = c * round, seam = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 5f)), 14f);
            return On(a, Mathf.Lerp(Top(a), Low(a), r), 0.009f + 0.0035f * seam + 0.004f * Flesh.Step(0.9f, 1f, r));
        }, (at, _, _, c) => Stone.Color * Mathf.Lerp(0.72f, 1.1f, Mathf.Pow(Mathf.Abs(Mathf.Cos(c * round * 5f)), 3f)));
        // Lace in two rows over her shoulders, and one that stands around her neck.
        void Lace(float inner, float outer, float yIn, float yOut, int scallops, float deep) => s.Hide(Stone, 4, scallops * 4 + 1, (r, c) =>
        {
            float a = c * round, wave = Mathf.Sin(a * scallops), edge = Mathf.Abs(Mathf.Sin(a * scallops / 2f));
            float far = Mathf.Lerp(inner, outer, r) + 0.006f * wave * r, y = Mathf.Lerp(yIn, yOut - deep * edge, r * r);
            return V(Mathf.Sin(a) * (far + 0.052f * r), y, Mathf.Cos(a) * (far * 0.74f + 0.028f * r) + 0.006f * r);
        }, (at, _, r, c) => Stone.Color * Mathf.Lerp(0.6f, 1.2f, r) * (Mathf.Repeat(c * scallops * 2f, 1f) is > 0.36f and < 0.64f && r is > 0.5f and < 0.9f ? 0.35f : 1f));
        Lace(0.062f, 0.118f, 1.372f, 1.262f, 18, 0.016f);
        Lace(0.056f, 0.09f, 1.386f, 1.318f, 16, 0.013f);
        s.Hide(Stone, 3, 33, (r, c) => V(Mathf.Sin(c * round) * (0.05f + 0.007f * r), 1.375f + 0.022f * r + 0.004f * Mathf.Abs(Mathf.Sin(c * round * 8f)) * r, Mathf.Cos(c * round) * (0.05f + 0.007f * r) - 0.002f), plain, true);
        // A girdle, and its ends down the front.
        s.Hide(Stone, 4, 41, (r, c) => On(c * round, Low(c * round) + 0.018f - 0.034f * r, 0.0145f + 0.006f * Mathf.Sin(r * Mathf.PI)), plain);
        foreach (float side in Sides)
            s.Hide(Stone, 10, 4, (r, c) => On(side * (0.05f + 0.06f * r) + (c - 0.5f) * 0.16f, 0.9f - 0.36f * r, 0.014f + 0.008f * Mathf.Sin(r * 9f + side) * r), plain);
        // A band of lace above the hem.
        s.Hide(Stone, 3, 97, (r, c) => On(c * round, 0.34f - (0.05f + 0.018f * Mathf.Abs(Mathf.Sin(c * round * 12f))) * r, 0.007f), (_, _, r, _) => Stone.Color * Mathf.Lerp(1.2f, 0.85f, r));
        // Small round buttons, and a rose where the girdle meets.
        for (int i = 0; i < 7; i++) DrugParts.Egg(s, Stone.Times(1.15f), On(0f, 1.235f - i * 0.041f, 0.013f), Vector3.one * 0.0062f, null, 4, 6);
        Rose(s, On(0f, 0.9f, 0.022f), V(0f, 0.1f, 1f), 0.03f);
        Weather(s, from, 0f, Quaternion.identity, 0.45f);
        return s;
    }

    // Petals in rings, open to the way it looks.
    static void Rose(Sculpt s, Vector3 at, Vector3 way, float size)
    {
        Quaternion turn = Quaternion.LookRotation(way);
        s.Hide(Stone, 6, 11, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wave = 1f + 0.16f * Mathf.Sin(a * 5f + r * 9f);
            return at + turn * V(Mathf.Cos(a) * r * wave, Mathf.Sin(a) * r * wave, 0.55f * Mathf.Sqrt(1f - r * r * 0.96f) + 0.14f * Mathf.Abs(Mathf.Sin(r * 8f))) * size;
        }, (_, _, r, _) => Stone.Color * Mathf.Lerp(0.75f, 1.2f, Mathf.Abs(Mathf.Sin(r * 8f))));
    }

    // ---- The head, from the top of the neck

    static Vector3 Eye(float side) => V(side * 0.031f, 0.146f, 0.083f);

    // With the veil down her eyes are shut and she sleeps. Without it there is nothing in them.
    static void Head(Sculpt s, Quaternion turn, float open, bool isVeiled)
    {
        // The jaw drops far more than a jaw can.
        float drop = 0.055f * open;
        Vector3 mouth = V(0f, 0.0715f - 0.45f * drop, 0.0865f);
        Volume v = Face(open, drop, mouth, isVeiled);
        v.Dress(s, Stone, 0.0064f, 0.6f);
        Weather(s, 0, Neck.y, turn, 0.25f);
        s.Shade(0, (at, way, color) =>
        {
            // Dirt stays where her hair is combed.
            color *= Mathf.Lerp(1f, 0.55f, Hair(at) * (0.6f + 0.4f * Mathf.Sin(Combs(at))));
            // Her face was polished once, and hands have touched it.
            float face = Flesh.Step(0.03f, 0.06f, at.z) * Flesh.Step(0.235f, 0.21f, at.y) * Flesh.Step(0.0f, 0.03f, at.y);
            color = Color.Lerp(color, Pale * 0.95f, 0.55f * face);
            foreach (float side in Sides)
            {
                Vector3 e = at - Eye(side);
                float lash = e.y + 0.0045f - 0.0035f * Mathf.Pow(e.x / 0.015f, 2f);
                color = isVeiled ? Color.Lerp(color, Black, 0.85f * Flesh.Bell(lash, 0.0018f) * Flesh.Step(0.0175f, 0.0145f, Mathf.Abs(e.x)) * Flesh.Step(0.03f, 0.05f, at.z)) : Color.Lerp(color, Black, Flesh.Step(1.25f, 0.85f, V(e.x / 0.0165f, e.y / 0.0125f, e.z / 0.03f).magnitude));
                // She has cried black.
                float runs = Flesh.Bell(Mathf.Abs(e.x - side * (0.003f + 0.02f * (0.14f - at.y))), isVeiled ? 0.0022f : 0.0042f);
                color = Color.Lerp(color, Black, (isVeiled ? 0.6f : 0.9f) * runs * Flesh.Step(0.142f, 0.137f, at.y) * Flesh.Step(isVeiled ? 0.07f : 0.0f, 0.1f, at.y) * Flesh.Step(0.03f, 0.055f, at.z));
            }
            Vector3 m = at - mouth;
            float line = Flesh.Bell(m.y - 0.0009f * Mathf.Cos(m.x * 420f), 0.0014f) * Flesh.Step(0.0185f, 0.015f, Mathf.Abs(m.x)) * Flesh.Step(-0.02f, -0.01f, m.z);
            return Color.Lerp(color, Black, open < 0.05f ? 0.8f * line : 0.98f * Flesh.Step(1.12f, 0.88f, V(m.x / (0.0165f + 0.008f * open), m.y / (0.0025f + 0.036f * open), (m.z + 0.024f) / 0.05f).magnitude));
        });
        if (open > 0.5f)
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 0.0052f, back = 0.012f + 0.9f * Mathf.Abs(x) * Mathf.Abs(x) * 30f, top = mouth.y + (0.0035f + 0.037f * open) * Mathf.Sqrt(1f - 0.55f * (x / 0.02f) * (x / 0.02f)), length = 0.009f + 0.005f * Own(new Vector3(i, 1f, 2f), 4);
                s.Prism(Tooth, V(x, top + 0.002f, mouth.z - back), H(0.0023f, 0.002f), V(x, top - length, mouth.z - back + 0.001f), H(0.0012f, 0.001f));
            }
        if (isVeiled) return;
        s.Line(v, Crack, 0.0016f, Zigzag(v, V(0.03f, 0.215f, 0.2f), V(0.044f, 0.165f, 0.2f), 7, 0.012f, 11));
        s.Line(v, Crack, 0.0014f, Zigzag(v, V(0.044f, 0.125f, 0.2f), V(0.034f, 0.045f - drop * 0.5f, 0.2f), 8, 0.012f, 13));
    }

    static float Hair(Vector3 p) => Mathf.Clamp01(Flesh.Step(0.012f, 0f, p.z - 0.028f - 0.45f * Mathf.Max(0f, p.y - 0.17f)) * Flesh.Step(0.05f, 0.075f, p.y + 0.4f * Mathf.Abs(p.x)) + Flesh.Step(0.218f, 0.228f, p.y + 0.35f * Mathf.Abs(p.x)));
    static float Combs(Vector3 p) => 230f * (p.y * 0.8f + 0.5f * Mathf.Abs(p.x) - 0.25f * p.z) + 3f * Mathf.Sin(p.z * 60f);

    static Volume Face(float open, float drop, Vector3 mouth, bool isAsleep)
    {
        var v = new Volume()
            .Ball(V(0f, 0.178f, -0.008f), V(0.071f, 0.082f, 0.09f))
            .Ball(V(0f, 0.112f - 0.4f * drop, 0.024f), V(0.0535f, 0.072f + 0.4f * drop, 0.061f), 0.035f)
            .Limb(V(0f, -0.06f, -0.014f), V(0f, 0.07f, -0.012f), 0.039f, 0.039f, 0.016f)
            .Ball(V(0f, 0.043f - drop, 0.066f - 0.25f * drop), V(0.0165f, 0.013f, 0.0155f), 0.022f)
            // A straight nose, right out of the brow.
            .Limb(V(0f, 0.165f, 0.079f), V(0f, 0.117f, 0.0985f), 0.0062f, 0.0072f, 0.011f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.047f, 0.092f, 0.012f), V(side * 0.014f, 0.041f - drop, 0.06f - 0.25f * drop), 0.014f, 0.012f, 0.025f);
            v.Ball(V(side * 0.038f, 0.112f, 0.054f), V(0.019f, 0.02f, 0.019f), 0.025f);
            // The brows go up in the middle: she grieves, and then she screams.
            v.Limb(V(side * 0.012f, 0.1665f, 0.08f), V(side * 0.047f, 0.161f, 0.064f), 0.0062f, 0.005f, 0.014f);
            v.Ball(V(side * 0.0078f, 0.1135f, 0.0925f), V(0.005f, 0.005f, 0.007f), 0.005f).CarveBall(V(side * 0.0042f, 0.109f, 0.0975f), V(0.0024f, 0.0032f, 0.004f), 0.003f);
            v.CarveBall(Eye(side) + V(0f, 0.001f, 0.005f), V(0.0175f, 0.0125f, 0.0165f), 0.01f);
            if (isAsleep) v.Ball(Eye(side) + V(0f, -0.0005f, -0.0125f), V(0.0165f, 0.0125f, 0.016f), 0.003f);
            else v.CarveBall(Eye(side) + V(0f, 0f, -0.003f), V(0.0145f, 0.0105f, 0.022f), 0.003f);
            // Full cheeks, until she screams.
            if (open < 0.5f) v.Ball(V(side * 0.035f, 0.09f, 0.047f), V(0.02f, 0.032f, 0.019f), 0.018f);
            else v.CarveBall(V(side * 0.052f, 0.082f - 0.4f * drop, 0.056f), V(0.011f, 0.026f + 0.5f * drop, 0.02f), 0.03f);
            // Hair, parted in the middle, in waves over her ears and together in her neck.
            v.Limb(V(side * 0.012f, 0.243f, 0.052f), V(side * 0.061f, 0.196f, 0.042f), 0.0165f, 0.021f, 0.007f).Limb(V(side * 0.061f, 0.196f, 0.042f), V(side * 0.071f, 0.128f, -0.004f), 0.021f, 0.0215f, 0.007f).Limb(V(side * 0.071f, 0.128f, -0.004f), V(side * 0.026f, 0.075f, -0.072f), 0.0215f, 0.025f, 0.01f);
        }
        v.Ball(V(0f, 0.186f, -0.018f), V(0.079f, 0.083f, 0.092f), 0.006f).Ball(V(0f, 0.09f, -0.095f), V(0.043f, 0.038f, 0.036f), 0.012f);
        // Lips around whatever the mouth does.
        float high = 0.0036f + 0.038f * open, wide = 0.0165f + 0.006f * open;
        foreach (float half in Sides)
        {
            float full = half < 0f ? 0.0052f : 0.0042f;
            v.Limb(mouth + V(-wide, half * high * 0.3f, -0.0135f), mouth + V(0f, half * high, -0.002f), 0.0028f, full, 0.005f).Limb(mouth + V(0f, half * high, -0.002f), mouth + V(wide, half * high * 0.3f, -0.0135f), full, 0.0028f, 0.005f);
        }
        if (open > 0.05f) v.CarveBall(mouth + V(0f, 0f, -0.012f), V(0.0145f + 0.009f * open, 0.002f + 0.037f * open, 0.032f), 0.004f);
        // Combed: only where it is hair.
        v.Fold(p => 0.0019f * Hair(p) * Mathf.Sin(Combs(p)));
        return v;
    }

    // A cloth of stone over her hair, open before her face. Its top turns with her head and the rest hangs straight down; thrown back it lies further to the back.
    static void Veil(Sculpt s, Quaternion turn, bool isDown)
    {
        int from = s.Count;
        Vector3 On(Vector3 p) => Neck + turn * p;
        // Three lines from front to back: over the middle of her head, along her ears, and where it ends.
        Vector3[] top = isDown ? new[] { On(V(0f, 0.262f, 0.074f)), On(V(0f, 0.288f, 0.01f)), On(V(0f, 0.262f, -0.075f)), On(V(0f, 0.165f, -0.137f)), V(0f, 1.36f, -0.135f), V(0f, 1.1f, -0.155f), V(0f, 0.84f, -0.225f) }
            : new[] { On(V(0f, 0.284f, -0.012f)), On(V(0f, 0.28f, -0.045f)), On(V(0f, 0.24f, -0.1f)), On(V(0f, 0.16f, -0.137f)), V(0f, 1.36f, -0.14f), V(0f, 1.1f, -0.16f), V(0f, 0.84f, -0.225f) };
        Vector3[] ear = isDown ? new[] { On(V(0.09f, 0.14f, 0.052f)), On(V(0.104f, 0.14f, 0.012f)), On(V(0.1f, 0.13f, -0.03f)), On(V(0.082f, 0.11f, -0.075f)), V(0.1f, 1.4f, -0.09f), V(0.125f, 1.16f, -0.13f), V(0.15f, 0.86f, -0.2f) }
            : new[] { On(V(0.101f, 0.15f, -0.03f)), On(V(0.1f, 0.14f, -0.045f)), On(V(0.092f, 0.13f, -0.065f)), On(V(0.075f, 0.11f, -0.09f)), V(0.09f, 1.38f, -0.105f), V(0.12f, 1.14f, -0.14f), V(0.15f, 0.86f, -0.2f) };
        Vector3[] end = isDown ? new[] { V(0.128f, 1.06f, 0.128f), V(0.2f, 1.07f, 0.085f), V(0.232f, 1.04f, 0.0f), V(0.225f, 0.99f, -0.08f), V(0.215f, 0.94f, -0.12f), V(0.2f, 0.88f, -0.16f), V(0.19f, 0.84f, -0.2f) }
            : new[] { V(0.15f, 1.13f, -0.115f), V(0.175f, 1.08f, -0.12f), V(0.195f, 1.03f, -0.13f), V(0.2f, 0.98f, -0.14f), V(0.205f, 0.93f, -0.15f), V(0.2f, 0.88f, -0.17f), V(0.19f, 0.84f, -0.2f) };
        Vector3 At(float r, float c, float off)
        {
            float across = c * 2f - 1f, side = across < 0f ? -1f : 1f, u = Mathf.Abs(across);
            Vector3 a = Flesh.Bent(top, r), b = Flesh.Bent(ear, r), d = Flesh.Bent(end, r);
            Vector3 p;
            if (u < 0.5f)
            {
                float t = u * Mathf.PI;
                p = V(b.x * Mathf.Sin(t), Mathf.Lerp(b.y, a.y, Mathf.Cos(t)), Mathf.Lerp(b.z, a.z, Mathf.Cos(t)));
            }
            else
            {
                float t = (u - 0.5f) * 2f;
                // Off her cheek it falls down first, and then over her shoulder.
                p = Vector3.Lerp(b, d, t) + V(-0.03f, 0f, 0.012f) * Mathf.Sin(t * Mathf.PI) * (isDown ? 1f - r : 0f);
            }
            float falls = Flesh.Step(0.42f, 0.8f, u) + Flesh.Step(0.45f, 0.75f, r);
            Vector3 way = V(p.x, 0f, p.z + 0.02f).normalized;
            // The top of her head leans aside, so its middle does too.
            p.x = side * p.x + a.x * Mathf.Clamp01(1f - u * 2f);
            way.x *= side;
            return p + way * (0.011f * Mathf.Clamp01(falls) * Mathf.Sin(r * 34f + 7f * u + side) + off);
        }
        Color Tint(Vector3 p, Vector3 n, float r, float c) => Stone.Color * (r < 0.03f || c is < 0.015f or > 0.985f ? 1.3f : Mathf.Lerp(0.75f, 1.05f, 0.5f + 0.5f * Mathf.Sin(r * 34f + 7f * Mathf.Abs(c * 2f - 1f))));
        s.Hide(Stone, 22, 27, (r, c) => At(r, c, 0f), Tint, true);
        s.Hide(Stone, 22, 27, (r, c) => At(r, c, -0.004f), (p, n, r, c) => Tint(p, n, r, c) * 0.5f);
        // Its edge is thick, and roses hold it.
        for (int k = 0; k < 2; k++) s.Hide(Stone, 3, 45, (r, c) => At(0f, c, 0.003f - 0.01f * r) + turn * V(0f, 0f, 0.004f * Mathf.Sin(r * Mathf.PI)), Tint, k == 0);
        for (int i = 0; i < 9; i++)
        {
            float t = Mathf.Lerp(-0.92f, 0.92f, i / 8f);
            Vector3 at = At(0.02f, 0.5f + 0.25f * t, -0.002f), heart = On(V(0f, 0.17f, -0.03f));
            Rose(s, at, (at - heart).normalized + turn * V(0f, 0f, 0.9f), 0.0155f + 0.006f * Own(new Vector3(i, 0f, 1f), 6));
        }
        Weather(s, from, 0f, Quaternion.identity, 0.35f);
    }

    // ---- Arms

    static void Arm(Volume v, float side, Vector3 elbow, Vector3 wrist, Vector3 along, Vector3 thumb, float bent)
    {
        Vector3 M(Vector3 p) => V(side * p.x, p.y, p.z);
        Vector3 shoulder = V(side * 0.15f, 1.32f, -0.005f), fold = M(elbow), hand = M(wrist);
        Vector3 puff = shoulder + (fold - shoulder) * 0.2f + V(side * 0.012f, 0.004f, 0f);
        // A sleeve that is wide at her shoulder, tight below her elbow, and ends in lace.
        v.Ball(puff, V(0.068f, 0.07f, 0.066f), 0.02f).Limb(puff, Vector3.Lerp(shoulder, fold, 0.62f), 0.062f, 0.041f, 0.015f).Limb(Vector3.Lerp(shoulder, fold, 0.6f), fold, 0.036f, 0.037f, 0.008f).Limb(fold, Vector3.Lerp(fold, hand, 0.8f), 0.037f, 0.025f, 0.012f)
            .Limb(Vector3.Lerp(fold, hand, 0.74f), Vector3.Lerp(fold, hand, 0.9f), 0.024f, 0.037f, 0.004f).CarveLimb(Vector3.Lerp(fold, hand, 0.88f), Vector3.Lerp(fold, hand, 1.1f), 0.026f, 0.04f, 0.003f)
            .Limb(Vector3.Lerp(fold, hand, 0.7f), hand, 0.02f, 0.0195f, 0.003f);
        WeddingWax.Hand(v, side, hand, M(along), M(thumb), bent, 0f);
    }

    static void Arms(Sculpt s, BridePose pose)
    {
        var v = new Volume();
        void Both(Vector3 elbow, Vector3 wrist, Vector3 along, Vector3 thumb, float bent)
        {
            foreach (float side in Sides) Arm(v, side, elbow, wrist, along, thumb, bent);
        }
        void Hangs(float side) => Arm(v, side, V(0.205f, 1.07f, -0.02f), V(0.225f, 0.84f, 0.07f), V(0.05f, -1f, 0.15f), V(0f, 0.1f, 1f), 12f);
        switch (pose)
        {
            case BridePose.Prays: Both(V(0.2f, 1.07f, 0.07f), V(0.0235f, 1.15f, 0.24f), V(-0.04f, 1f, 0.2f), V(0f, 0.1f, -1f), 2f); break;
            case BridePose.Weeps: Both(V(0.17f, 1.1f, 0.17f), V(0.052f, 1.3f, 0.255f), V(-0.1f, 1f, -0.13f), V(1f, 0.1f, 0f), 12f); break;
            case BridePose.Watches: Hangs(-1f); Hangs(1f); break;
            case BridePose.Points:
                Hangs(-1f);
                Arm(v, 1f, V(0.2f, 1.09f, 0.11f), V(0.13f, 1.17f, 0.33f), V(-0.1f, 0.14f, 1f), V(-1f, 0.35f, 0f), 16f);
                break;
            case BridePose.Unveils:
                Arm(v, 1f, V(0.2f, 1.15f, 0.19f), V(0.13f, 1.23f, 0.42f), V(-0.12f, 0.12f, 1f), V(-1f, 0.35f, 0f), 24f);
                Arm(v, -1f, V(0.25f, 1.24f, 0.2f), V(0.17f, 1.475f, 0.19f), V(-0.25f, 1f, -0.12f), V(0f, 0.15f, -1f), 38f);
                break;
            case BridePose.Reaches: Both(V(0.205f, 1.2f, 0.215f), V(0.135f, 1.29f, 0.44f), V(-0.12f, 0.16f, 1f), V(-1f, 0.4f, 0f), 27f); break;
            default: Both(V(0.24f, 1.25f, 0.22f), V(0.165f, 1.4f, 0.42f), V(-0.3f, 0.1f, 1f), V(0f, 1f, 0f), 30f); break;
        }
        v.Fold(p => 0.0045f * Flesh.Step(0.2f, 0.12f, (p - V(p.x > 0f ? 0.16f : -0.16f, 1.31f, 0f)).magnitude) * Mathf.Sin(Mathf.Atan2(p.z, Mathf.Abs(p.x) - 0.16f + 0.4f * (p.y - 1.3f)) * 9f));
        v.Dress(s, Stone, 0.0088f, 0.8f);
        Weather(s, 0, 0f, Quaternion.identity, 0.35f);
    }
}
