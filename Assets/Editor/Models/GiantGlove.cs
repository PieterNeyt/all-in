using System;
using UnityEngine;

// A hand of the giant in a glove that was white this morning. Wrist at the origin, fingers along -y, palm towards +z, the thumb on the outside.
public static class GiantGlove
{
    static readonly Paint Cotton = Paint.Of("#c9c3b0", 0.1f).With(Pattern.Weave, "#4a4030", 1f), Thread = Paint.Of("#a89f86", 0.15f).With(Pattern.Weave, "#2c251a", 1.6f), Skin = Paint.Of("#4d463c", 0.3f).With(Pattern.Meat, "#22130f", 1f), Raw = Paint.Of("#5a1a18", 0.85f).With(Pattern.Meat, "#22060a", 1f),
        Nail = Paint.Of("#8a7a54", 0.55f).With(Pattern.Enamel, "#1c1008", 1f), Pearl = Paint.Of("#c9bfa4", 0.75f);

    // From the palm to the tip, one straight line in rest. The thumb is 0, the first finger 1.
    public struct Finger
    {
        public Vector3 Root, Along, Pad;
        public float[] Links, Thick;
        public float Length => Links[0] + Links[1] + Links[2];
        public Vector3 At(float far) => Root + Along * far;
        public float Joint(int i) => i == 0 ? 0f : i == 1 ? Links[0] : Links[0] + Links[1];
        public Quaternion Turn => Quaternion.LookRotation(Pad, -Along);
        public float Wide(float far)
        {
            int i = far < Links[0] ? 0 : far < Links[0] + Links[1] ? 1 : 2;
            return Mathf.Lerp(Thick[i], Thick[i + 1], Mathf.Clamp01((far - Joint(i)) / Links[i]));
        }
    }

    // After the fingers.
    public const int Wrist = 31, Fore = 32;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Smooth(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - from) / (to - from)));

    static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));

    static float Melt(float a, float b, float k) { float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k); return Mathf.Lerp(b, a, h) - k * h * (1f - h); }

    public static Finger[] Fingers(float side)
    {
        Finger Make(Vector3 root, Vector3 along, Vector3 pad, float a, float b, float c, params float[] thick)
        {
            along.Normalize();
            return new Finger { Root = root, Along = along, Pad = (pad - along * Vector3.Dot(pad, along)).normalized, Links = new[] { a, b, c }, Thick = thick };
        }
        return new[]
        {
            Make(V(side * 0.021f, -0.03f, 0.009f), V(side * 0.6f, -0.78f, 0.2f), V(side * -0.62f, -0.2f, 0.75f), 0.052f, 0.043f, 0.037f, 0.0165f, 0.0128f, 0.0122f, 0.0098f),
            Make(V(side * 0.0325f, -0.104f, 0.001f), V(side * 0.09f, -1f, 0f), Vector3.forward, 0.054f, 0.036f, 0.030f, 0.0112f, 0.0103f, 0.0096f, 0.0080f),
            Make(V(side * 0.0110f, -0.110f, 0f), V(side * 0.02f, -1f, 0f), Vector3.forward, 0.061f, 0.041f, 0.032f, 0.0113f, 0.0104f, 0.0097f, 0.0081f),
            Make(V(side * -0.0105f, -0.107f, 0f), V(side * -0.05f, -1f, 0f), Vector3.forward, 0.057f, 0.039f, 0.031f, 0.0109f, 0.0100f, 0.0093f, 0.0078f),
            Make(V(side * -0.0310f, -0.097f, 0.001f), V(side * -0.13f, -1f, 0f), Vector3.forward, 0.044f, 0.030f, 0.027f, 0.0100f, 0.0090f, 0.0084f, 0.0071f),
        };
    }

    // How far along the finger, and from its middle line to here.
    static (float far, Vector3 off) On(Finger f, Vector3 p)
    {
        float far = Mathf.Clamp(Vector3.Dot(p - f.Root, f.Along), 0f, f.Length);
        return (far, p - f.At(far));
    }

    static float Shape(Finger f, Vector3 p, float seed)
    {
        (float far, Vector3 off) = On(f, p);
        float away = off.magnitude;
        if (away > 0.05f) return away - 0.012f;
        Vector3 way = off / Mathf.Max(away, 1e-6f);
        float pad = Vector3.Dot(way, f.Pad), wide = f.Wide(far), around = Mathf.Atan2(Vector3.Dot(way, Vector3.Cross(f.Along, f.Pad)), pad);
        for (int j = 1; j < 3; j++)
        {
            float from = far - f.Joint(j);
            // Bones under the cloth, and cloth that has been bent the same way all day: deep on the inside, bunched on the back.
            wide += 0.0009f * Bell(from, 0.009f);
            for (int k = -1; k < 2; k++) wide -= 0.0013f * Bell(from - k * 0.0044f - 0.0012f * Mathf.Sin(around * 2f + seed + k * 4f), 0.0011f) * Smooth(-0.25f, 0.6f, pad);
            wide += 0.0006f * Mathf.Sin(from * 1500f + 1.3f * Mathf.Sin(around * 3f + seed)) * Bell(from, 0.0085f) * Smooth(0.35f, -0.5f, pad);
        }
        // The soft side of every link, cloth that is a little too wide, and a seam down both sides.
        for (int i = 0; i < 3; i++) wide += 0.0011f * Bell(far - f.Joint(i) - f.Links[i] * 0.52f, f.Links[i] * 0.3f) * Mathf.Max(0f, pad);
        wide += 0.00055f * Mathf.Sin(far * 330f + around * 2f + seed * 3f) * (0.4f + Flesh.Noise(p + V(seed, 0f, 0f), 70f));
        return away - wide + 0.0007f * Bell(Mathf.Abs(around) - 1.62f, 0.09f);
    }

    static float Palm(Vector3 p, float side)
    {
        float x = p.x * side;
        // Narrow at the wrist, wide where the fingers begin, hollow in the middle.
        float t = Mathf.Clamp01(-p.y / 0.1f), half = Mathf.Lerp(0.0215f, 0.0405f, Mathf.SmoothStep(0f, 1f, t)), deep = Mathf.Lerp(0.0185f, 0.0128f, t), high = Mathf.Max(p.y - 0.022f, -0.103f - p.y - 0.004f * Mathf.Cos(x * 45f));
        var q = new Vector2(Mathf.Abs(x + 0.001f) - (half - deep), p.z);
        float d = Mathf.Max(q.x > 0f ? q.magnitude - deep : Mathf.Abs(q.y) - deep, high);
        d = Melt(d, V(x - 0.021f, (p.y + 0.042f) / 1.7f, (p.z - 0.011f) / 0.9f).magnitude - 0.0165f, 0.012f);
        d = Melt(d, V((x + 0.024f) / 0.9f, (p.y + 0.05f) / 2.2f, (p.z - 0.008f) / 0.9f).magnitude - 0.0135f, 0.014f);
        d += 0.0035f * Bell(x, 0.013f) * Bell(p.y + 0.062f, 0.026f) * Smooth(0f, 0.01f, p.z);
        if (p.z > 0f)
        {
            // The lines a fortune teller would ask about.
            d += 0.0019f * Bell(Away(x, p.y, 0.032f, -0.066f, 0.004f, -0.05f), 0.0012f) + 0.0019f * Bell(Away(x, p.y, 0.004f, -0.05f, -0.002f, -0.016f), 0.0012f);
            d += 0.0016f * Bell(Away(x, p.y, 0.03f, -0.071f, -0.03f, -0.062f), 0.0011f) + 0.0016f * Bell(Away(x, p.y, 0.02f, -0.09f, -0.034f, -0.079f), 0.0011f);
        }
        else
        {
            // Three darts on the back, and the cords of the hand between them.
            for (int i = 0; i < 3; i++) d -= 0.0016f * Bell(Away(x, p.y, 0.0215f - i * 0.0215f, -0.09f, 0.0115f - i * 0.0125f, -0.036f), 0.0011f);
            for (int i = 0; i < 4; i++) d -= 0.0011f * Bell(Away(x, p.y, 0.0325f - i * 0.0213f, -0.1f, 0.012f - i * 0.0085f, -0.02f), 0.0042f);
        }
        // Pulled together where it is buttoned.
        return d + 0.0014f * Mathf.Sin(Mathf.Atan2(p.z, x) * 11f + 2f * Mathf.Sin(p.y * 90f)) * Bell(p.y - 0.004f, 0.013f) + 0.0012f * (Flesh.Noise(p, 48f) - 0.5f);
    }

    static float Away(float x, float y, float ax, float ay, float bx, float by)
    {
        Vector2 p = new Vector2(x - ax, y - ay), along = new Vector2(bx - ax, by - ay);
        return (p - along * Mathf.Clamp01(Vector2.Dot(p, along) / along.sqrMagnitude)).magnitude;
    }

    // Which finger came through.
    static int TornOf(float side) => side > 0f ? 1 : 3;

    // Below zero where the cloth of the torn finger still is. Further open over the nail.
    static float Tear(Finger f, Vector3 p)
    {
        Vector3 off = On(f, p).off;
        float around = Mathf.Atan2(Vector3.Dot(off, Vector3.Cross(f.Along, f.Pad)), Vector3.Dot(off, f.Pad));
        return Vector3.Dot(p - f.Root, f.Along) - (f.Length - 0.0125f + 0.0058f * Mathf.Cos(around) + 0.0016f * Mathf.Sin(around * 5f + 1f) + 0.0011f * Mathf.Sin(around * 13f));
    }

    static float Cloth(Finger[] fingers, Vector3 p, float side)
    {
        float near = 1f;
        for (int i = 0; i < fingers.Length; i++)
        {
            float d = Shape(fingers[i], p, i * 1.7f);
            // The knuckle on the back.
            if (i > 0) d = Melt(d, (p - fingers[i].Root - V(0f, 0.004f, -0.0045f)).magnitude - 0.0098f, 0.006f);
            if (i == TornOf(side)) d = Mathf.Max(d, Tear(fingers[i], p));
            near = Melt(near, d, 0.0016f);
        }
        return Melt(Palm(p, side), near, 0.0085f);
    }

    public static GiantCast Build(float side)
    {
        Finger[] fingers = Fingers(side);
        Volume cloth = GiantHead.Of(V(-0.12f, -0.265f, -0.034f), V(0.12f, 0.026f, 0.055f), p => Cloth(fingers, p, side));
        Func<Vector3, BoneWeight> bones = p => Turning(Bones(fingers, p), p.y);
        var glove = new Sculpt();
        cloth.Fine(glove, Cotton, 0.0013f);
        glove.Shade(0, (p, n, c) => Dirty(fingers, side, p, c));
        GiantCast cast = new GiantCast().Add(glove, 21000, p => Worn(fingers, p), bones);

        // Small stitches down both seams of every finger.
        var sewn = new Sculpt();
        for (int i = 0; i < 5; i++)
            foreach (float way in new[] { -1f, 1f })
                for (float far = i == 0 ? 0.02f : 0.012f; far < fingers[i].Length - (i == TornOf(side) ? 0.018f : 0.002f); far += 0.0034f)
                {
                    Finger f = fingers[i];
                    Vector3 off = Quaternion.AngleAxis(way * 93f, f.Along) * f.Pad;
                    Vector3 At(float s, float lift) { Vector3 p = f.At(s) + off * 0.02f; for (int k = 0; k < 24; k++) p -= off * (Shape(f, p, i * 1.7f) * 0.8f); return p + off * lift; }
                    Vector3 beside = Vector3.Cross(f.Along, off) * 0.0004f, top = At(far + 0.0012f, 0.0006f);
                    int k0 = sewn.Add(At(far, -0.0003f), off, Thread), k1 = sewn.Add(top, off, Thread), k2 = sewn.Add(At(far + 0.0024f, -0.0003f), off, Thread);
                    foreach (float edge in new[] { -1f, 1f })
                    {
                        int k = sewn.Add(top + beside * edge - off * 0.0007f, (off + beside.normalized * edge).normalized, Thread);
                        sewn.Triangle(k0, k1, k);
                        sewn.Triangle(k1, k2, k);
                    }
                }
        cast.Add(sewn, int.MaxValue, p => 0.35f, bones);
        Through(cast, fingers[TornOf(side)], TornOf(side), bones);
        Sleeve(cast, side);
        return cast;
    }

    // What touched everything today: the tips are the worst.
    static float Worn(Finger[] fingers, Vector3 p)
    {
        float worn = 0.16f + 0.25f * Flesh.Noise(p, 31f) + 0.3f * Smooth(0.002f, 0.012f, p.z) * Bell(p.y + 0.09f, 0.03f);
        foreach (Finger f in fingers)
        {
            (float far, Vector3 off) = On(f, p);
            if (off.magnitude < 0.016f) worn += 0.55f * Smooth(f.Length - 0.045f, f.Length, far) * (0.6f + 0.4f * Mathf.Clamp01(Vector3.Dot(off, f.Pad) * 200f));
        }
        return Mathf.Clamp01(worn);
    }

    static Color Dirty(Finger[] fingers, float side, Vector3 p, Color color)
    {
        Color dry = Flesh.Of("#2b100c"), soot = Flesh.Of("#3b342a");
        for (int i = 0; i < fingers.Length; i++)
        {
            Finger f = fingers[i];
            (float far, Vector3 off) = On(f, p);
            if (off.magnitude > 0.016f) continue;
            // Old blood that climbed up in the cloth, higher on the fingers he uses. It dries darkest at its edge.
            float high = f.Length - (i < 3 ? 0.03f : 0.014f) + 0.013f * (Flesh.Noise(p, 95f) - 0.5f) + 0.008f * (Flesh.Noise(p, 210f) - 0.5f);
            color = Color.Lerp(color, dry, 0.86f * Smooth(high, high + 0.011f, far));
            color = Color.Lerp(color, dry * 0.7f, 0.5f * Bell(far - high - 0.004f, 0.0022f));
            for (int j = 1; j < 3; j++) color = Color.Lerp(color, soot, 0.5f * Bell(far - f.Joint(j), 0.0045f) * Smooth(-0.2f, 0.7f, Vector3.Dot(off.normalized, f.Pad)));
        }
        // Something ran down into the palm.
        Vector3 q = p - V(side * -0.008f, -0.074f, 0.012f);
        float spill = V(q.x / 0.019f, q.y / 0.024f, q.z / 0.02f).magnitude + 0.6f * (Flesh.Noise(p, 85f) - 0.5f);
        return Color.Lerp(color, dry, 0.7f * Smooth(1f, 0.8f, spill)) * (0.88f + 0.2f * Flesh.Noise(p, 26f));
    }

    // The finger under the glove, which nobody should have seen: grey, torn, and a nail that never stopped.
    static void Through(GiantCast cast, Finger f, int seed, Func<Vector3, BoneWeight> bones)
    {
        Vector3 across = Vector3.Cross(f.Along, f.Pad);
        float from = f.Length - 0.032f, end = f.Length + 0.001f;
        var skin = new Sculpt();
        skin.Away(f.At((from + end) / 2f), Skin, 32, 29, (r, c) =>
        {
            float far = Mathf.Lerp(from, end, r), around = c * 2f * Mathf.PI, pad = Mathf.Cos(around), up = Mathf.Sin(around);
            float round = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Clamp01((far - end + 0.0085f) / 0.0085f), 2.4f))), wide = f.Wide(far) * 0.84f * round;
            // Pulp in front, and flesh that swells around the nail.
            wide += 0.0009f * Mathf.Max(0f, pad) * Bell(far - end + 0.009f, 0.007f) * round - 0.0012f * Bell(up, 0.55f) * Smooth(0f, -0.6f, pad) * Smooth(end - 0.016f, end - 0.012f, far) * round;
            wide += 0.0002f * Mathf.Sin(far * 2600f + 2f * Mathf.Sin(around * 2f)) * Smooth(end - 0.012f, end - 0.02f, far);
            return f.At(far) + (f.Pad * pad + across * up) * wide;
        }, (p, n, r, c) =>
        {
            float far = Mathf.Lerp(from, end, r);
            Color skinColor = Color.Lerp(Skin.Color, Flesh.Of("#201a17"), Smooth(end - 0.014f, end, far) * 0.75f);
            // Raw where the nail begins.
            return Color.Lerp(skinColor, Raw.Color, 0.8f * Bell(far - end + 0.0155f, 0.0024f) * Smooth(0f, -0.5f, Mathf.Cos(c * 2f * Mathf.PI))) * (0.75f + 0.5f * Flesh.Noise(p, 170f));
        });
        cast.Add(skin, int.MaxValue, null, bones);

        // Thick, bent over like a claw, split at the end. How far behind the middle line it lies, at x from -1 to 1.
        float tip = f.Wide(f.Length);
        float Arch(float x, float far) { float over = Mathf.Clamp01((far - end) / 0.0155f); return tip * 0.95f - 0.0036f * x * x * (1f + 0.4f * over) - 0.0085f * over * over; }
        var nail = new Sculpt();
        nail.Away(f.At(f.Length) + f.Pad * 0.02f, Nail, 25, 19, (r, c) =>
        {
            float x = c * 2f - 1f, far = Mathf.Lerp(end - 0.0158f, end + 0.0155f, r), wide = tip * Mathf.Lerp(0.8f, 0.42f, Smooth(0.35f, 1f, r));
            float split = 0.0042f * Mathf.Max(0f, 1f - Mathf.Abs(x - 0.32f) / 0.13f) * Smooth(0.72f, 1f, r) + 0.0016f * Mathf.Sin(x * 9f + seed) * Smooth(0.8f, 1f, r);
            return f.At(far - split) - f.Pad * (Arch(x, far) + 0.00022f * Mathf.Sin(x * 24f) - 0.0012f * Smooth(0.1f, 0f, r)) + across * (x * wide);
        }, (p, n, r, c) => Color.Lerp(Color.Lerp(Raw.Color, Nail.Color, Smooth(0.02f, 0.2f, r)), Flesh.Of("#2a1c0e"), 0.75f * Smooth(0.45f, 0.95f, r)) * (0.8f + 0.35f * Flesh.Noise(p, 150f)));
        // The same once more from below, a little deeper.
        nail.Away(f.At(f.Length) - f.Pad * 0.04f, Nail, 13, 13, (r, c) =>
        {
            float x = c * 2f - 1f, far = Mathf.Lerp(end - 0.004f, end + 0.0152f, r);
            return f.At(far - 0.0016f * Smooth(0.8f, 1f, r)) - f.Pad * (Arch(x, far) - Mathf.Lerp(0.0024f, 0.0005f, r)) + across * (x * tip * Mathf.Lerp(0.75f, 0.42f, r));
        }, (p, n, r, c) => Flesh.Of("#120a06"));
        cast.Add(nail, int.MaxValue, p => Mathf.Lerp(0.3f, 0.85f, Smooth(end - 0.004f, end + 0.014f, Vector3.Dot(p - f.Root, f.Along))), bones);

        // Threads that let go around the hole.
        var frayed = new Sculpt();
        for (int i = 0; i < 19; i++)
        {
            float around = i / 19f * 2f * Mathf.PI + 0.3f * Mathf.Sin(i * 7f), own = Flesh.Noise(V(i * 2.3f, seed, 0f), 1f), length = 0.0022f + 0.0068f * own * own;
            Vector3 off = f.Pad * Mathf.Cos(around) + across * Mathf.Sin(around), at = f.At(f.Length - 0.0125f + 0.0058f * Mathf.Cos(around)) + off * (f.Wide(f.Length - 0.012f) * 0.96f), bent = Vector3.Cross(f.Along, off) * Mathf.Sin(i * 5f);
            frayed.Tube(Cotton.Times(0.62f), Needle.Bow(at - f.Along * 0.0016f, at + f.Along * length * 0.5f + off * 0.0011f, at + f.Along * length + off * (0.0016f * Mathf.Sin(i * 3f)) + bent * length * 0.5f), t => Mathf.Lerp(0.0004f, 0.00016f, t), 3);
        }
        cast.Add(frayed, int.MaxValue, p => 0.7f, bones);
    }

    // A clean white edge, always exactly as wide. Then the sleeve.
    static void Sleeve(GiantCast cast, float side)
    {
        var hem = new Sculpt();
        var ring = new Vector3[49];
        for (int i = 0; i < ring.Length; i++) ring[i] = V(Mathf.Sin(i * Mathf.PI / 24f) * 0.0215f, 0.0215f, Mathf.Cos(i * Mathf.PI / 24f) * 0.0178f);
        hem.Tube(Cotton, ring, _ => 0.0016f, 8);
        // One pearl button on the inside of the wrist.
        hem.Lathe(Pearl, V(0f, 0.008f, 0.0185f), Vector3.forward, 22, new Vector2(0.0058f, 0f), new Vector2(0.0062f, 0.0014f), new Vector2(0.0052f, 0.0026f), new Vector2(0.0028f, 0.0021f), new Vector2(0f, 0.0021f));
        cast.Add(hem, int.MaxValue, p => 0.5f, p => Turning(GiantCast.Between(0, 0, 0f), p.y));
        Func<Vector3, BoneWeight> hangs = p => GiantCast.Between(Fore, Fore, 0f);
        var linen = new Sculpt();
        linen.Away(V(0f, 0.034f, 0f), GiantBody.Linen, 9, 57, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, inside = Mathf.Clamp01(1f - r / 0.25f);
            return V(Mathf.Sin(a) * (0.0315f - 0.015f * inside), 0.018f + 0.034f * Mathf.Clamp01((r - 0.25f) / 0.75f) + 0.014f * inside, Mathf.Cos(a) * (0.0275f - 0.0135f * inside));
        }, (p, n, r, c) => GiantBody.Linen.Color * (r < 0.2f ? 0.55f : 1f));
        cast.Add(linen, int.MaxValue, p => 0.2f + 0.5f * Smooth(0.023f, 0.018f, p.y), hangs);

        // Shut at the wrist, so that nobody looks into it whatever the hand does. Folds only where the elbow bends.
        var sleeve = new Volume().Limb(V(0f, 0.052f, 0f), V(0f, Giant.ForeLong, 0f), 0.0345f, 0.0505f).Cut(V(0f, 0.032f, 0f), Vector3.down, 0.003f);
        sleeve.Rumple(Giant.ForeLong - 0.045f, 0.045f, 0.004f, 0.022f, side + 3f).Fold(p => 0.0014f * (Flesh.Noise(p, 26f) - 0.5f) - 0.0011f * Bell(Mathf.Atan2(p.x * side, p.z) + 2.5f, 0.06f));
        var cloth = new Sculpt();
        sleeve.Fine(cloth, GiantBody.Uniform, 0.0028f);
        cloth.Shade(0, (p, n, c) => c * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(sleeve.At(p + n * 0.012f) / 0.011f)));
        cast.Add(cloth, 5600, p => 0.3f + 0.5f * Flesh.Noise(p, 22f), hangs);

        var gold = new Sculpt();
        foreach (float y in new[] { 0.046f, 0.0545f })
        {
            Vector3[] around = sleeve.Around(V(0f, y, 0f), 48);
            GiantBody.Braid(gold, 46, 0.0021f, t => Flesh.On(around, t));
        }
        // Three buttons at the back, one of them is not his.
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = V(side * -0.6f, 0f, -0.8f), at = sleeve.Touch(V(0f, 0.069f + i * 0.0165f, 0f) + way * 0.2f, -way), normal = sleeve.Normal(at);
            gold.Lathe(i == 2 ? Pearl.Times(0.5f) : GiantBody.Gold, at - normal * 0.0006f, normal, 22, new Vector2(0.0062f, 0f), new Vector2(0.007f, 0.0011f), new Vector2(0.0064f, 0.0026f), new Vector2(0.0052f, 0.0024f), new Vector2(0.0035f, 0.0042f), new Vector2(0f, 0.0048f));
        }
        cast.Add(gold, int.MaxValue, p => 0.35f, hangs);
    }

    // ---- Bones. 0 is the palm; every finger has six: two for each of its joints, which share the bend.

    public static int Bone(int finger, int joint, int half) => 1 + finger * 6 + joint * 2 + half;

    static BoneWeight Bones(Finger[] fingers, Vector3 p)
    {
        BoneWeight bones = Bent(fingers, p, out int finger, out float away, out float far);
        // The cloth between thumb and palm belongs to both.
        float held = finger == 0 ? Smooth(0.002f, 0.016f, away) * Smooth(0.05f, 0.01f, far) : 0f;
        (bones.weight0, bones.weight1, bones.boneIndex2, bones.weight2) = (bones.weight0 * (1f - held), bones.weight1 * (1f - held), 0, held);
        return bones;
    }

    // The cloth of the wrist goes along with the sleeve, half of it halfway.
    static BoneWeight Turning(BoneWeight bones, float high)
    {
        float share = Smooth(-0.016f, 0.002f, high);
        if (share <= 0f) return bones;
        if (high > 0.002f) return GiantCast.Between(Wrist, Fore, Smooth(0.002f, 0.015f, high));
        (bones.weight0, bones.weight1, bones.weight2) = (bones.weight0 * (1f - share), bones.weight1 * (1f - share), bones.weight2 * (1f - share));
        (bones.boneIndex3, bones.weight3) = (Wrist, share);
        return bones;
    }

    static BoneWeight Bent(Finger[] fingers, Vector3 p, out int best, out float least, out float far)
    {
        (best, least) = (0, float.MaxValue);
        for (int i = 0; i < fingers.Length; i++)
        {
            (float at, Vector3 off) = On(fingers[i], p);
            float d = off.magnitude - fingers[i].Wide(at);
            if (d < least) (least, best) = (d, i);
        }
        Finger f = fingers[best];
        far = Vector3.Dot(p - f.Root, f.Along);
        // The thumb takes a large piece of the palm along.
        if (far < 0f) return GiantCast.Between(0, Bone(best, 0, 0), best == 0 ? Smooth(-0.026f, 0f, far) : Smooth(-0.013f, 0f, far));
        int joint = far < f.Joint(1) / 2f ? 0 : far < (f.Joint(1) + f.Joint(2)) / 2f ? 1 : 2, own = Bone(best, joint, 0);
        float from = far - f.Joint(joint), reach = f.Wide(f.Joint(joint)) * 1.05f;
        return joint == 0 || from > 0f ? GiantCast.Between(own, own + 1, Smooth(0f, reach, from)) : GiantCast.Between(own - 1, own, Smooth(-reach, 0f, from));
    }
}
