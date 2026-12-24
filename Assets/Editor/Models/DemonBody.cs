using UnityEngine;

// What hangs below the head of the demon: first the uniform with somebody in it, then somebody for whom it is much too small.
public static class DemonBody
{
    static readonly float[] Growth = { 0f, 0.38f, 0.8f, 1f };
    static readonly Paint Cloth = Paint.Of("#ffffff", 0.08f).With(Pattern.Cloth, "#0c0506", 4f), Gold = Paint.Of("#ffffff", 0.3f, 0.75f), Limbs = Paint.Of("#ffffff", 0.3f).With(Pattern.Leather, "#120406", 15f);
    static readonly Color Jacket = Flesh.Of("#481318"), Trousers = Flesh.Of("#1c181a"), Brass = Flesh.Of("#80622f"), Linen = Flesh.Of("#a39d8c"), Glove = Flesh.Of("#a8a293"), Shoe = Flesh.Of("#121013"), Own = Flesh.Of("#4d483c"), Claw = Flesh.Of("#0d0908"), Sinew = Flesh.Of("#7d4c3c");

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Lengths and places at every stage, for the joints and for the skin alike.
    public static float M(int stage, float before, float after) => Mathf.Lerp(before, after, Growth[stage]);
    public static float Thigh(int k) => M(k, 0.47f, 0.58f);
    public static float Shin(int k) => M(k, 0.45f, 0.58f);
    public static float Upper(int k) => M(k, 0.31f, 0.46f);
    public static float Lower(int k) => M(k, 0.3f, 0.52f);
    public static Vector3 Neck(int k) => V(0f, M(k, 0.604f, 0.7f), M(k, 0.055f, 0.2f));
    public static Vector3 Head(int k) => V(0f, M(k, 0.1f, 0.15f), M(k, 0.01f, 0.05f));
    public static Vector3 Shoulder(int k, float side) => V(side * M(k, 0.175f, 0.265f), M(k, 0.54f, 0.62f), M(k, 0.04f, 0.1f));
    public static Vector3 Hip(int k, float side) => V(side * M(k, 0.075f, 0.105f), 0f, 0f);

    // Raw meat with strings in it.
    static Color Raw(Vector3 p, Vector3 n, float strings)
    {
        Color skin = Color.Lerp(DemonHead.Meat * 0.9f, DemonHead.Bruise, Flesh.Step(0.35f, 0.75f, Flesh.Noise(p, 11f) * 0.6f + Flesh.Noise(p, 34f) * 0.4f));
        skin = Color.Lerp(skin, Sinew, 0.3f * Flesh.Step(0.55f, 0.95f, strings));
        skin = Color.Lerp(skin, DemonHead.Pit, 0.75f * Flesh.Step(0.45f, 0.05f, strings) + 0.35f * Flesh.Step(0f, -0.8f, n.y));
        return skin * (0.6f + 0.65f * Flesh.Noise(p, 60f));
    }

    static Color Worn(int k, Color cloth, Vector3 p) => Color.Lerp(cloth, DemonHead.Pit, Mathf.Clamp01(0.45f * Growth[k] + 0.6f * Growth[k] * Flesh.Step(0.35f, 0.7f, Flesh.Noise(p + V(5f, 0f, 0f), 12f)) + 0.25f * Flesh.Noise(p, 40f)));

    // ---- The trunk ----

    // Height, half width and half depth from the hem to the neck.
    static readonly Vector3[] Neat = { V(-0.06f, 0.112f, 0.08f), V(0.05f, 0.1f, 0.073f), V(0.2f, 0.115f, 0.08f), V(0.34f, 0.142f, 0.09f), V(0.45f, 0.168f, 0.078f), V(0.5f, 0.13f, 0.066f), V(0.525f, 0.062f, 0.055f) },
        Burst = { V(-0.1f, 0.135f, 0.1f), V(0.1f, 0.098f, 0.08f), V(0.28f, 0.17f, 0.14f), V(0.45f, 0.225f, 0.17f), V(0.6f, 0.265f, 0.15f), V(0.68f, 0.19f, 0.13f), V(0.72f, 0.09f, 0.08f) };
    static readonly Vector3[] Hunch = { V(0f, 0f, 0f), V(0f, 0f, -0.02f), V(0f, 0f, 0f), V(0f, 0f, 0.015f), V(0f, 0f, 0.05f), V(0f, 0f, 0.11f), V(0f, 0f, 0.17f) };

    // Above 0 the cloth is gone here. Around goes from -180 to 180, 0 is the front.
    static float Rip(int k, float r, float around)
    {
        Vector3 at = V(Mathf.Sin(around * Mathf.Deg2Rad), r * 3.2f, Mathf.Cos(around * Mathf.Deg2Rad));
        float rag = Flesh.Noise(at, 1.7f) * 0.6f + Flesh.Noise(at, 5f) * 0.4f;
        // It bursts over the chest and along the spine first.
        return rag + 0.45f * Flesh.Bell(around, 30f) * Growth[k] + 0.35f * Flesh.Bell(Mathf.Abs(around) - 180f, 26f) - new[] { 2f, 0.82f, 0.58f, 0.5f }[k];
    }

    static float Ribs(float y, float around) => Mathf.Sin((y + 0.0011f * Mathf.Abs(Mathf.Abs(around) - 95f)) / 0.058f * 2f * Mathf.PI) * 0.5f + 0.5f;

    public static Sculpt Chest(int k)
    {
        float g = Growth[k];
        var sculpt = new Sculpt();
        sculpt.Hide(Cloth, 23, 27, (r, c) =>
        {
            float around = (c * 2f - 1f) * 180f, angle = around * Mathf.Deg2Rad;
            Vector3 size = Vector3.Lerp(Flesh.Bent(Neat, r), Flesh.Bent(Burst, r), g);
            float y = size.x + (r < 0.06f ? 0.07f * g * (Flesh.Noise(V(around * 0.09f, 0f, 0f), 1f) - 0.5f) : 0f), rib = Flesh.Step(0.22f, 0.34f, r) * (1f - Flesh.Step(0.7f, 0.8f, r));
            float lift = 0.016f * g * rib * (Ribs(size.x, around) - 0.5f) - 0.014f * g * rib * Flesh.Bell(around, 11f) + 0.034f * g * Flesh.Bell(Mathf.Abs(around) - 180f, 9f) * (0.45f + 0.55f * Mathf.Sin(size.x / 0.062f * 2f * Mathf.PI));
            lift += 0.007f * g * Flesh.Step(0.03f, -0.03f, Rip(k, r, around)) + 0.006f * (1f - g) * (0.5f - Needle.Round(size.x * 60f + 1.5f * Mathf.Sin(angle * 2f))) * Flesh.Bell(size.x - 0.03f, 0.06f);
            float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
            return V((size.y + lift) * Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.88f), y, (size.z + lift) * Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.88f)) + Flesh.Bent(Hunch, r) * g;
        }, (p, n, r, c) =>
        {
            float around = (c * 2f - 1f) * 180f, rip = Rip(k, r, around);
            Color cloth = r > 0.93f && k < 2 ? Brass : Worn(k, Jacket, p);
            return Color.Lerp(Color.Lerp(cloth, DemonHead.Pit, 0.95f * Flesh.Bell(rip, 0.05f) * Mathf.Min(1f, g * 3f)), Raw(p, n, Ribs(p.y, around)), Flesh.Step(0f, 0.03f, rip));
        }, true);
        // Two rows of buttons and the cords between them. Some hold out.
        for (int i = 0; i < 5; i++)
        {
            float r = 0.24f + i * 0.125f, wide = 18f + i * 3f, left = i == 1 || i == 4 ? 1f : new[] { 1f, 0.9f, 0f, 0f }[k];
            Vector3 On(float around)
            {
                Vector3 size = Vector3.Lerp(Flesh.Bent(Neat, r), Flesh.Bent(Burst, r), g);
                float x = Mathf.Sin(around * Mathf.Deg2Rad), z = Mathf.Cos(around * Mathf.Deg2Rad);
                return V((size.y + 0.006f) * Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.88f), size.x, (size.z + 0.006f) * Mathf.Pow(z, 0.88f)) + Flesh.Bent(Hunch, r) * g;
            }
            float torn = new[] { 1f, 1f, 0f, 0f }[k];
            sculpt.Cord(Gold, 6, 4, t => On(Mathf.Lerp(-wide, wide, t)) - V(0f, 0.008f * Mathf.Sin(t * Mathf.PI), 0f), (a, b) => 0.004f * torn, Vector3.up, (p, n, a, b) => Brass);
            foreach (float side in DemonHead.Sides)
            {
                Vector3 at = On(side * wide * (1f + 0.6f * g));
                sculpt.Hide(Gold, 3, 8, (a, b) => at + V(Mathf.Cos(b * 2f * Mathf.PI), Mathf.Sin(b * 2f * Mathf.PI), 0f) * (0.012f * a * left) + V(0f, 0f, 0.009f * left * (1f - a * a)), (p, n, a, b) => Brass * (1f - 0.5f * g));
            }
        }
        // Shoulder pieces. One hangs, the other is gone.
        foreach (float side in DemonHead.Sides)
        {
            float left = side > 0f ? new[] { 1f, 1f, 0f, 0f }[k] : 1f;
            Vector3 top = V(side * M(k, 0.165f, 0.25f), M(k, 0.505f, 0.71f), M(k, 0.02f, 0.03f));
            Quaternion turn = Quaternion.Euler(0f, 0f, side * M(k, -14f, -46f));
            sculpt.Hide(Gold, 5, 11, (a, b) =>
            {
                float up = a * Mathf.PI * 0.62f, around = b * 2f * Mathf.PI;
                return top + turn * V(Mathf.Sin(up) * Mathf.Cos(around) * 0.056f, Mathf.Cos(up) * 0.017f - (a > 0.9f ? 0.026f : 0f), Mathf.Sin(up) * Mathf.Sin(around) * 0.05f) * left;
            }, (p, n, a, b) => Brass * ((a > 0.9f ? 0.55f + 0.45f * Mathf.Sin(b * 40f) : 1f) * (1f - 0.55f * g)), true);
        }
        return sculpt;
    }

    public static Sculpt Hips(int k)
    {
        float g = Growth[k];
        var sculpt = new Sculpt();
        sculpt.Hide(Cloth, 9, 17, (r, c) =>
        {
            float around = c * 2f * Mathf.PI, up = Mathf.Lerp(-Mathf.PI / 2f, Mathf.PI / 2f, r), flat = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(up)), 0.6f), crest = 0.03f * g * Flesh.Bell(Mathf.Abs(Mathf.Sin(around)) - 0.9f, 0.2f) * Flesh.Bell(r - 0.72f, 0.16f);
            return V(Mathf.Sin(around) * (M(k, 0.15f, 0.158f) * flat + crest), Mathf.Sin(up) * 0.1f + 0.015f, Mathf.Cos(around) * M(k, 0.088f, 0.092f) * flat);
        }, (p, n, r, c) => Worn(k, Trousers, p), true);
        return sculpt;
    }

    public static Sculpt Throat(int k)
    {
        float g = Growth[k], length = Head(k).magnitude + 0.05f;
        var sculpt = new Sculpt();
        sculpt.Hide(DemonHead.Skins, 11, 17, (r, c) =>
        {
            float around = c * 2f * Mathf.PI, front = Mathf.Cos(around), string1 = Mathf.Pow(Mathf.Abs(Mathf.Sin(around * M(k, 1f, 4f) + 0.6f * r)), 0.6f);
            float wide = Mathf.Lerp(M(k, 0.047f, 0.1f), M(k, 0.042f, 0.085f), r) + (0.004f + 0.015f * g) * (string1 - 0.5f) + 0.012f * Flesh.Bell(front - 1f, 0.12f) * Flesh.Bell(r - 0.45f, 0.12f);
            return V(Mathf.Sin(around) * wide, Mathf.Lerp(-0.06f, length, r), front * wide + M(k, 0.005f, 0.03f) * r - 0.03f * g * (1f - r));
        }, (p, n, r, c) => Color.Lerp(Own * (0.7f + 0.5f * Flesh.Noise(p, 60f)), Raw(p, n, Mathf.Pow(Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI * 4f + 0.6f * r)), 0.6f)), Mathf.Min(1f, g * 2f)), true);
        // The white collar. It hangs around him like a ring.
        sculpt.Cord(Cloth, 17, 5, t => V(Mathf.Sin(t * 2f * Mathf.PI) * M(k, 0.052f, 0.122f), M(k, 0.03f, 0.005f) + 0.02f * g * Mathf.Sin(t * 4f * Mathf.PI), Mathf.Cos(t * 2f * Mathf.PI) * M(k, 0.052f, 0.118f)), (r, c) => 0.0075f * (k == 3 && r > 0.8f ? 0.2f : 1f), Vector3.up, (p, n, r, c) => Color.Lerp(Linen, DemonHead.Blood, 0.7f * g * Flesh.Step(0.3f, 0.6f, Flesh.Noise(p, 30f))));
        return sculpt;
    }

    // ---- Arms and legs, each from its joint down ----

    // Bare gives where the cloth ends: 1 is nowhere. The knob is the elbow or the knee.
    static void Limb(Sculpt sculpt, int k, int rows, float length, float before, float beforeEnd, float after, float afterEnd, float bare, float side, Color cloth, float knob, int columns)
    {
        float g = Growth[k];
        // Three rows round off either end, the others share the rest.
        float Along(float row)
        {
            float end = 2f / (rows - 1f), near = Mathf.Min(row, 1f - row), r = near < end ? 0.08f * (1f - Mathf.Cos(near / end * Mathf.PI / 2f)) : Mathf.Lerp(0.08f, 0.5f, (near - end) / (0.5f - end));
            return row < 0.5f ? r : 1f - r;
        }
        float Rag(float c) => bare + 0.2f * (Flesh.Noise(V(Mathf.Sin(c * 2f * Mathf.PI) * 3f, Mathf.Cos(c * 2f * Mathf.PI) * 3f, side + length), 1.3f) - 0.5f);
        float Strings(float r, float c) => Mathf.Pow(Mathf.Abs(Mathf.Sin(c * 2f * Mathf.PI * 2.5f + r * 2.2f + side)), 0.7f);
        sculpt.Hide(bare < 1f ? Limbs : Cloth, rows, columns, (row, c) =>
        {
            float r = Along(row), around = c * 2f * Mathf.PI, muscle = Mathf.Sin(Mathf.Clamp01(r * 1.15f) * Mathf.PI);
            float thin = Mathf.Lerp(after, afterEnd, r) + 0.02f * muscle * Flesh.Step(0f, 0.4f, muscle) + knob * (Flesh.Bell(r, 0.09f) + Flesh.Bell(r - 1f, 0.08f)) + 0.012f * (Strings(r, c) - 0.5f);
            float wide = Mathf.Lerp(Mathf.Lerp(before, beforeEnd, r) + 0.004f * (0.5f - Needle.Round(r * 26f + Mathf.Sin(around + side))) * (Flesh.Bell(r, 0.2f) + Flesh.Bell(r - 1f, 0.2f)), thin, g);
            wide += 0.011f * g * Flesh.Step(0.03f, 0f, r - Rag(c));
            // Round ends, so that a joint may bend.
            float end = 0.045f, cap = r < 0.08f ? Mathf.Sqrt(1f - Mathf.Pow(1f - r / 0.08f, 2f)) : r > 0.92f ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((r - 0.92f) / 0.08f, 2f))) : 1f;
            return V(Mathf.Sin(around) * wide * cap, end - r * (length + end + 0.02f), Mathf.Cos(around) * wide * cap);
        }, (p, n, row, c) =>
        {
            float r = Along(row), past = r - Rag(c), string1 = Strings(r, c);
            // The sleeve ends in a dark wet edge.
            Color sleeve = Color.Lerp(Worn(k, cloth, p), DemonHead.Black, 0.95f * g * Flesh.Step(-0.16f, -0.02f, past));
            // Pale tendons with a dark groove beside them, and tears down to the bone.
            Color skin = Color.Lerp(Raw(p, n, string1), Sinew * 0.8f, 0.55f * g * Flesh.Step(0.8f, 1f, string1));
            float torn = Flesh.Step(0.6f, 0.68f, Flesh.Noise(V(p.x, p.y * 0.35f, p.z) + V(side, length, 0f), 26f));
            skin = Color.Lerp(skin, Color.Lerp(DemonHead.Blood, DemonHead.Black, Flesh.Noise(p, 80f)), 0.9f * torn * g);
            return Color.Lerp(sleeve, skin, k == 0 ? 0f : Flesh.Step(0f, 0.03f, past));
        });
    }

    public static Sculpt UpperArm(int k, float side)
    {
        var sculpt = new Sculpt();
        Limb(sculpt, k, 14, Upper(k), 0.056f, 0.046f, 0.05f, 0.034f, new[] { 1.4f, 1.4f, 0.8f, 0.55f }[k], side, Jacket, 0.01f, 17);
        return sculpt;
    }

    public static Sculpt LowerArm(int k, float side)
    {
        var sculpt = new Sculpt();
        Limb(sculpt, k, 17, Lower(k), 0.045f, 0.037f, 0.034f, 0.024f, new[] { 1.4f, 0.86f, -0.3f, -0.3f }[k], side, Jacket, 0.01f, 17);
        // Two golden rings and a clean white edge.
        foreach ((float y, float thick, Color color) in new[] { (0.24f, 0.0075f, Brass), (0.27f, 0.0075f, Brass), (0.301f, 0.0068f, Linen) })
        {
            float held = new[] { 1f, 1f, 0f, 0f }[k];
            sculpt.Cord(Gold, 9, 3, t => V(Mathf.Sin(t * 2f * Mathf.PI) * 0.0395f, -y * M(k, 1f, 0.7f), Mathf.Cos(t * 2f * Mathf.PI) * 0.0395f), (r, c) => thick * held, Vector3.up, (p, n, r, c) => Color.Lerp(color, DemonHead.Blood, 0.7f * g(k)));
        }
        return sculpt;
        static float g(int k) => Growth[k];
    }

    public static Sculpt UpperLeg(int k, float side)
    {
        var sculpt = new Sculpt();
        Limb(sculpt, k, 11, Thigh(k), 0.082f, 0.059f, 0.082f, 0.05f, 1.4f, side, Trousers, 0.01f, 12);
        Stripe(sculpt, k, side, 0.079f, 0.058f, Thigh(k));
        return sculpt;
    }

    public static Sculpt LowerLeg(int k, float side)
    {
        var sculpt = new Sculpt();
        Limb(sculpt, k, 13, Shin(k), 0.058f, 0.05f, 0.046f, 0.03f, new[] { 1.4f, 1.4f, 0.72f, 0.46f }[k], side, Trousers, 0.013f, 12);
        Stripe(sculpt, k, side, 0.057f, 0.05f, Shin(k));
        return sculpt;
    }

    static void Stripe(Sculpt sculpt, int k, float side, float from, float to, float length)
    {
        float left = new[] { 1f, 0.8f, 0f, 0f }[k];
        sculpt.Cord(Gold, 3, 3, t => V(side * Mathf.Lerp(from, to, t), Mathf.Lerp(-0.03f, -length + 0.02f, t), 0f), (r, c) => 0.005f * left, Vector3.forward, (p, n, r, c) => Brass);
    }

    // ---- Hands and feet ----

    // Fingers down, the palm looks inwards. In white gloves, until the fingers come through.
    public static Sculpt Hand(int k, float side)
    {
        float g = Growth[k];
        var sculpt = new Sculpt();
        Color Skin(Vector3 p, Vector3 n, float nail)
        {
            Color stain = Color.Lerp(Glove, DemonHead.Pit, 0.55f * Flesh.Step(0.4f, 0.75f, Flesh.Noise(p, 34f)) + 0.6f * Flesh.Step(-0.12f, -0.17f, p.y));
            float gone = k == 0 ? 0f : Flesh.Step(0f, 0.06f, Flesh.Noise(p + V(side, 0f, 0f), 30f) + new[] { 0f, -0.52f, -0.2f, 1f }[k] - 0.4f * Mathf.Min(0f, p.y + 0.1f));
            Color bare = Raw(p, n, Flesh.Noise(p, 90f)) * 0.85f;
            return Color.Lerp(Color.Lerp(stain, bare, gone), Claw, nail);
        }
        sculpt.Cord(DemonHead.Skins, 7, 10, t => V(0f, -t * M(k, 0.09f, 0.125f), 0f), (r, c) =>
        {
            float x = Mathf.Cos(c * 2f * Mathf.PI), z = Mathf.Sin(c * 2f * Mathf.PI), thin = M(k, 0.017f, 0.02f), wide = Mathf.Lerp(M(k, 0.026f, 0.03f), M(k, 0.043f, 0.058f), Mathf.Min(1f, r * 1.6f)) * (r > 0.95f ? 0.8f : 1f);
            return thin * wide / Mathf.Sqrt(wide * wide * x * x + thin * thin * z * z);
        }, Vector3.forward, (p, n, r, c) => Skin(p, n, 0f));
        for (int i = 0; i < 5; i++)
        {
            bool isThumb = i == 4;
            float spread = isThumb ? 0f : 1.5f - i, long1 = isThumb ? M(k, 0.07f, 0.2f) : M(k, 0.088f, 0.31f) * new[] { 0.9f, 1f, 0.95f, 0.8f }[i];
            Vector3 root = isThumb ? V(-side * 0.008f, -0.03f, M(k, 0.026f, 0.035f)) : V(0f, -M(k, 0.082f, 0.115f), spread * M(k, 0.0215f, 0.03f));
            // They hang half shut, each its own way.
            float curl = M(k, 0.3f, isThumb ? 0.75f : 1.15f + 0.22f * Mathf.Sin(i * 2.1f)), fan = (isThumb ? 0.85f : spread * M(k, 0.03f, 0.13f));
            var path = new Vector3[13];
            path[0] = root;
            for (int j = 1; j < path.Length; j++)
            {
                float t = j / (path.Length - 1f), bend = curl * (0.12f + 0.4f * Flesh.Step(0.28f, 0.42f, t) + 0.48f * Flesh.Step(0.6f, 0.74f, t)) - 0.35f * g * (1f - Flesh.Step(0.2f, 0.4f, t));
                Vector3 way = V(-side * Mathf.Sin(bend), -Mathf.Cos(bend) * Mathf.Cos(fan), Mathf.Sin(fan));
                path[j] = path[j - 1] + way * (long1 / (path.Length - 1f));
            }
            float thick = isThumb ? M(k, 0.012f, 0.0135f) : M(k, 0.0108f, 0.0118f);
            sculpt.Cord(DemonHead.Skins, 12, 6, t => Flesh.On(path, t), (r, c) =>
            {
                float bony = thick * (0.72f + 0.42f * (Flesh.Bell(r - 0.02f, 0.07f) + Flesh.Bell(r - 0.36f, 0.06f) + Flesh.Bell(r - 0.67f, 0.05f))) * (r > 0.76f ? Mathf.Pow(Mathf.Max(0f, (1f - r) / 0.24f), 0.75f) * 0.9f : 1f);
                return Mathf.Lerp(thick * (r > 0.97f ? 0.35f : r > 0.88f ? 0.85f : 1f), bony, Mathf.Clamp01(g * 1.1f)) + 1e-5f;
            }, V(0f, 0.1f, 1f), (p, n, r, c) => Skin(p, n, k < 2 ? 0f : Flesh.Step(0.7f, 0.78f, r)));
        }
        return sculpt;
    }

    // Polished shoes, and then no shoes.
    public static Sculpt Foot(int k, float side)
    {
        float g = Growth[k], toe = M(k, 0.17f, 0.15f);
        var sculpt = new Sculpt();
        Color Skin(Vector3 p, Vector3 n) => Color.Lerp(Shoe, Raw(p, n, Flesh.Noise(p, 70f)) * 0.7f, new[] { 0f, 0f, 0.65f, 1f }[k]);
        sculpt.Cord(DemonHead.Moist, 10, 11, t => V(0f, -0.045f - 0.012f * t, Mathf.Lerp(-0.055f, toe, t)), (r, c) =>
        {
            float y = -Mathf.Sin(c * 2f * Mathf.PI), x = Mathf.Cos(c * 2f * Mathf.PI), wide = M(k, 0.043f, 0.045f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Lerp(0.16f, 0.88f, r) * Mathf.PI)), 0.5f), high = Mathf.Lerp(0.05f, 0.022f, r) + 0.02f * Flesh.Bell(r - 0.25f, 0.15f);
            float far = wide * high / Mathf.Sqrt(high * high * x * x + wide * wide * y * y + 1e-9f) * (r < 0.02f || r > 0.98f ? 0.3f : 1f);
            // Flat below.
            float floor = 0.04f - 0.012f * r;
            return y < 0f ? Mathf.Min(far, floor / Mathf.Max(0.05f, -y)) : far;
        }, Vector3.up, (p, n, r, c) => Skin(p, n));
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1f) * 0.028f, length = M(k, 0.02f, 0.15f - 0.02f * Mathf.Abs(i - 1f));
            Vector3 from = V(x * M(k, 0.5f, 1f), -0.058f, toe - 0.045f), to = from + V(x * 0.9f * g, -0.018f * g, length);
            sculpt.Cord(DemonHead.Moist, 7, 5, t => Vector3.Lerp(from, to, t) + V(0f, 0.028f * g * Mathf.Sin(t * Mathf.PI), 0f), (r, c) => M(k, 0.004f, 0.016f) * (r > 0.6f ? Mathf.Pow((1f - r) / 0.4f, 0.8f) : 1f) + 1e-5f, Vector3.up, (p, n, r, c) => Color.Lerp(Skin(p, n), Claw, k < 2 ? 0f : Flesh.Step(0.55f, 0.65f, r)));
        }
        return sculpt;
    }
}
