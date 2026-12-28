using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// People of wax, who sat too near to the candles for too long: heads, hands and dressed bodies for the wedding hall. Where one looks from close by they have all the shape they need; Slim makes the rest light and far away lighter still.
public static class WeddingWax
{
    public enum Look { Black, Plum, Lace, Bride }

    static readonly Paint Skin = Paint.Of("#84745a", 0.46f).With(Pattern.Skin, "#574631", 0.7f), Glassy = Paint.Of("#6a6450", 0.95f), Iris = Paint.Of("#171d1a", 0.95f), Tooth = Paint.Of("#7d6d4c", 0.4f);
    static readonly Paint[] Hairs = { Paint.Of("#120d0a", 0.3f).With(Pattern.Strands, "#2a1f17", 9f), Paint.Of("#28170d", 0.3f).With(Pattern.Strands, "#442a1a", 9f), Paint.Of("#4b463d", 0.2f).With(Pattern.Strands, "#6a6354", 9f), Paint.Of("#1c120c", 0.3f).With(Pattern.Strands, "#38261a", 9f) };
    static readonly Color Brown = Flesh.Of("#2e1c10"), Rouge = Flesh.Of("#6b2f2a"), Dust = Flesh.Of("#6d6455"), Soot = Flesh.Of("#0d0a08");

    // The side of the face that ran down.
    static float Melted(Look who) => who == Look.Plum || who == Look.Bride ? -1f : 1f;

    // ---- The head

    // Origin at the top of the neck, looks along +z; the chin at 0.03 and the crown at 0.27. One eye still looks, on the other side there is only what ran out of it.
    public static void Head(Sculpt s, Look who)
    {
        float m = Melted(who), old = who == Look.Lace ? 1f : 0f, broad = who == Look.Black ? 1.07f : 0.98f;
        Volume head = Shape(who, m, old, broad);
        int from = s.Count;
        head.Dress(s, Skin, 0.0075f, 0.9f);
        s.Shade(from, (at, way, color) =>
        {
            // Yellow and brown came up out of the wax, and somebody once painted a blush on it.
            color = Color.Lerp(color, Brown, 0.5f * Flesh.Step(0.48f, 0.75f, Flesh.Noise(at + Vector3.one * (int)who, 23f)));
            color = Color.Lerp(color, Dust, 0.45f * Mathf.Clamp01(way.y * 1.5f - 0.6f));
            float cheek = Flesh.Bell((V(Mathf.Abs(at.x), at.y, at.z) - V(0.045f, 0.112f, 0.07f)).magnitude, 0.02f), lips = Flesh.Bell(Mathf.Abs(at.y - 0.071f), 0.013f) * Flesh.Step(0.03f, 0.018f, Mathf.Abs(at.x)) * Flesh.Step(0.06f, 0.075f, at.z);
            color = Color.Lerp(color, Rouge, Mathf.Clamp01(0.35f * cheek + 0.75f * lips) * Flesh.Step(0.25f, 0.6f, Flesh.Noise(at, 60f)));
            foreach (float side in Sides)
            {
                Vector3 e = at - Eye(side, m);
                color = Color.Lerp(color, Soot, (side == m ? 0.97f : 0.8f) * Flesh.Step(1.25f, 0.75f, V(e.x / 0.017f, e.y / 0.0125f, (e.z + 0.004f) / 0.017f).magnitude));
                // What ran down from it left its colour.
                color = Color.Lerp(color, Brown, 0.55f * Flesh.Bell(Mathf.Abs(at.x - Eye(side, m).x - 0.002f), 0.006f) * Flesh.Step(0.14f, 0.12f, at.y) * Flesh.Step(0.02f, 0.05f, at.y) * Flesh.Step(0.02f, 0.05f, at.z));
            }
            // Black inside the mouth.
            Vector3 mouth = at - Mouth(m);
            return Color.Lerp(color, Soot, 0.97f * Flesh.Step(1.1f, 0.9f, V(mouth.x / 0.02f, (mouth.y + 0.003f) / 0.02f, (mouth.z + 0.022f) / 0.02f).magnitude));
        });
        // The eye of glass, sunk too deep to close over it.
        Vector3 eye = Eye(-m, m) + V(0f, 0f, -0.0085f), looks = V(-m * 0.06f, -0.03f, 1f).normalized;
        s.Lathe(Glassy, eye, looks, 10, H(0.0128f, 0f), H(0.0108f, 0.0072f), H(0.0066f, 0.0111f));
        s.Lathe(Iris, eye, looks, 10, H(0.0066f, 0.0112f), H(0.0026f, 0.0128f), H(0f, 0.013f));
        // Real teeth, a few. The maker was proud of those.
        foreach (float x in new[] { -0.0085f, -0.003f, 0.0078f }) s.Prism(Tooth.Times(0.7f + 25f * Mathf.Abs(x)), Mouth(m) + V(x, 0.0115f, -0.006f), H(0.0024f, 0.0018f), Mouth(m) + V(x, 0.0035f - 0.2f * Mathf.Abs(x), -0.005f), H(0.0021f, 0.0012f));
        Hair(s, who, m);
        Sculpt.Lighten(0.55f, s);
    }

    static Vector3 Eye(float side, float melted) => side == melted ? V(side * 0.0315f, 0.139f, 0.083f) : V(side * 0.031f, 0.1475f, 0.085f);
    static Vector3 Mouth(float melted) => V(melted * 0.004f, 0.069f, 0.091f);

    static Volume Shape(Look who, float m, float old, float broad)
    {
        var v = new Volume()
            .Ball(V(0f, 0.182f, -0.008f), V(0.074f, 0.088f, 0.094f))
            .Ball(V(0f, 0.105f, 0.026f), V(0.055f * broad, 0.066f, 0.062f), 0.035f)
            .Limb(V(0f, -0.07f, -0.014f), V(0f, 0.07f, -0.012f), 0.043f * broad, 0.044f * broad, 0.02f)
            .Ball(V(0f, 0.04f, 0.066f), V(0.021f * broad, 0.016f, 0.018f), 0.02f)
            // A forehead that comes forward, the bridge of the nose and its tip.
            .Limb(V(-0.028f, 0.175f, 0.066f), V(0.028f, 0.175f, 0.066f), 0.017f, 0.017f, 0.03f)
            .Limb(V(0f, 0.156f, 0.083f), V(0.001f, 0.13f, 0.095f), 0.0065f, 0.0075f, 0.012f)
            .Limb(V(0.001f, 0.13f, 0.095f), V(0.002f, 0.111f, 0.101f), 0.0078f, 0.0098f, 0.008f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.05f * broad, 0.095f, 0.01f), V(side * 0.017f, 0.038f, 0.06f), 0.015f, 0.0125f, 0.022f);
            v.Ball(V(side * 0.0435f * broad, 0.12f, 0.056f), V(0.02f, 0.0125f, 0.02f), 0.018f);
            // The brow over the eye, and an ear.
            v.Limb(V(side * 0.014f, 0.163f, 0.087f), V(side * 0.05f, 0.166f, 0.066f), 0.0065f, 0.006f, 0.01f);
            Vector3 ear = V(side * 0.0745f, 0.133f, -0.008f);
            Quaternion turn = Quaternion.Euler(0f, side * 24f, side * -8f);
            v.Ball(ear, V(0.007f, 0.029f, 0.0175f), 0.006f, turn).CarveBall(ear + turn * V(side * 0.008f, 0.003f, 0.003f), V(0.005f, 0.018f, 0.009f), 0.004f, turn);
            v.Ball(V(side * 0.0098f, 0.1075f, 0.092f), V(0.0062f, 0.006f, 0.0085f), 0.005f).CarveBall(V(side * 0.0055f, 0.1025f, 0.0985f), V(0.0032f, 0.0045f, 0.0045f), 0.003f);
            // Hollow cheeks, and temples.
            v.CarveBall(V(side * 0.0575f * broad, 0.082f, 0.054f), V(0.013f, 0.026f, 0.024f) * (1f + 0.25f * old), 0.03f).CarveBall(V(side * 0.079f, 0.182f, 0.045f), V(0.013f, 0.022f, 0.022f), 0.03f);
            v.CarveBall(Eye(side, m) + V(0f, 0f, 0.004f), side == m ? V(0.0185f, 0.0155f, 0.024f) : V(0.0165f, 0.0125f, 0.018f), 0.008f);
        }
        // The lid that is left, half down, and the bag under it.
        Vector3 whole = Eye(-m, m);
        v.Limb(whole + V(-0.014f, 0.0068f, -0.0035f), whole + V(0.014f, 0.0062f, -0.0045f), 0.0062f, 0.0058f, 0.004f).Limb(whole + V(-0.0125f, -0.0125f, -0.007f), whole + V(0.0125f, -0.0125f, -0.007f), 0.0035f, 0.0035f, 0.005f);
        // A mouth that fell open to one side.
        Vector3 mouth = Mouth(m);
        v.Limb(mouth + V(-0.021f, 0.0125f + 0.002f * m, -0.012f), mouth + V(0f, 0.0155f, -0.0015f), 0.0045f, 0.0062f, 0.007f).Limb(mouth + V(0f, 0.0155f, -0.0015f), mouth + V(0.021f, 0.0125f - 0.002f * m, -0.012f), 0.0062f, 0.0045f, 0.007f);
        v.Limb(mouth + V(-0.018f, -0.01f - 0.004f * m, -0.012f), mouth + V(m * 0.005f, -0.0165f, -0.004f), 0.0045f, 0.0065f, 0.007f).Limb(mouth + V(m * 0.005f, -0.0165f, -0.004f), mouth + V(0.018f, -0.01f + 0.004f * m, -0.012f), 0.0065f, 0.0045f, 0.007f);
        v.CarveBall(mouth + V(0f, -0.0005f, -0.006f), V(0.0165f, 0.0115f, 0.022f), 0.005f).CarveBall(mouth + V(m * 0.008f, -0.005f, -0.004f), V(0.009f, 0.0105f, 0.016f), 0.005f);
        // Down over the cheek, off the jaw and the chin: it grew cold on the way.
        v.Limb(V(m * 0.036f, 0.126f, 0.078f), V(m * 0.041f, 0.086f, 0.0725f), 0.0055f, 0.0075f, 0.007f).Limb(V(m * 0.041f, 0.086f, 0.0725f), V(m * 0.043f, 0.02f, 0.052f), 0.0075f, 0.0046f, 0.007f).Limb(V(m * 0.043f, 0.02f, 0.052f), V(m * 0.043f, -0.016f, 0.051f), 0.0042f, 0.0016f, 0.003f);
        v.Limb(V(m * 0.03f, 0.13f, 0.08f), V(m * 0.026f, 0.097f, 0.0815f), 0.0035f, 0.0042f, 0.005f);
        v.Limb(V(m * 0.007f, 0.036f, 0.078f), V(m * 0.008f, -0.004f, 0.075f), 0.0068f, 0.0036f, 0.007f).Limb(V(m * 0.008f, -0.004f, 0.075f), V(m * 0.008f, -0.034f, 0.0745f), 0.0036f, 0.0013f, 0.002f);
        v.Limb(V(m * -0.012f, 0.032f, 0.07f), V(m * -0.013f, 0.004f, 0.068f), 0.0052f, 0.0017f, 0.005f).Limb(V(m * 0.024f, 0.034f, 0.062f), V(m * 0.026f, -0.012f, 0.058f), 0.0055f, 0.0016f, 0.005f);
        // The corner of the mouth to the nose, the forehead, and cords in the neck.
        foreach (float side in Sides) v.Crease(0.0045f, 0.0022f + 0.0015f * old, V(side * 0.0125f, 0.108f, 0.09f), V(side * 0.025f, 0.09f, 0.083f), V(side * 0.0275f, 0.066f, 0.078f));
        for (int i = 0; i < 2 + (int)old; i++) v.Crease(0.0035f, 0.0014f + 0.001f * old, V(-0.035f, 0.194f + 0.013f * i, 0.079f), V(0f, 0.198f + 0.013f * i, 0.088f - 0.006f * i), V(0.035f, 0.194f + 0.013f * i, 0.079f));
        foreach (float side in Sides) v.Limb(V(side * 0.012f, -0.06f, 0.028f), V(side * 0.036f, 0.06f, -0.004f), 0.0065f, 0.0065f, 0.012f);
        return v;
    }



    static void Hair(Sculpt s, Look who, float m)
    {
        Paint paint = Hairs[(int)who];
        int from = s.Count;
        var v = new Volume().Ball(V(0f, 0.19f, -0.017f), V(0.0795f, 0.0895f, 0.0955f));
        if (who != Look.Black) v.Ball(V(0f, 0.115f, -0.05f), V(0.07f, 0.06f, 0.05f), 0.02f);
        if (who == Look.Bride || who == Look.Lace) v.Ball(V(0f, 0.17f, -0.118f), V(0.041f, 0.041f, 0.032f), 0.012f);
        // Free of the face and of the ears; over the ruined side it slid off.
        v.CarveBall(V(0f, 0.105f, 0.082f), V(0.085f, 0.112f, 0.078f), 0.012f).CarveBall(V(m * 0.075f, 0.232f, 0.045f), V(0.032f, 0.026f, 0.038f), 0.012f);
        if (who == Look.Black) v.Cut(V(0f, 0.105f, 0f), Vector3.down);
        foreach (float side in Sides) v.CarveBall(V(side * 0.082f, 0.13f, 0.002f), V(0.022f, 0.034f, 0.026f), 0.008f);
        v.Fold(p => 0.0018f * Mathf.Sin(Mathf.Atan2(p.x - 0.018f, p.y - 0.2f) * 34f + 40f * p.z));
        v.Skin(s, paint, 0.0125f);
        s.Shade(from, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.6f, 1.3f, Flesh.Noise(at, 70f)), Dust, 0.3f * Mathf.Clamp01(way.y * 1.6f - 0.7f)));
    }

    // ---- The hands

    // Two of them, given in the place of the wrists and the way they point. Down: where the wax ran to.
    public static void Hand(Volume v, float side, Vector3 wrist, Vector3 along, Vector3 thumb, float bent, float runs)
    {
        along.Normalize();
        thumb = Vector3.ProjectOnPlane(thumb, along).normalized;
        Vector3 palm = Vector3.Cross(along, thumb) * side;
        Vector3 At(float a, float t, float p) => wrist + along * a + thumb * t + palm * p;
        v.Limb(At(-0.05f, 0f, 0f), At(0.012f, 0f, 0f), 0.021f, 0.0215f, 0.01f).Ball(At(0.05f, 0f, 0.002f), V(0.001f, 0.001f, 0.001f), 0.001f);
        for (int i = 0; i < 4; i++)
        {
            float t = (1.5f - i) * 0.0185f, length = new[] { 0.9f, 1f, 0.95f, 0.76f }[i], more = bent * (1f + 0.12f * i);
            Vector3 heel = At(0.012f, t * 0.62f, 0f), root = At(0.082f - 0.004f * Mathf.Abs(i - 1.2f), t, -0.004f);
            Vector3 Bend(float degrees) => (along + thumb * (1.5f - i) * 0.07f).normalized * Mathf.Cos(degrees * Mathf.Deg2Rad) + palm * Mathf.Sin(degrees * Mathf.Deg2Rad);
            Vector3 knuckle = root + Bend(more) * 0.041f * length, joint = knuckle + Bend(more * 1.9f) * 0.026f * length, tip = joint + Bend(more * 2.5f) * 0.02f * length;
            v.Limb(heel, root, 0.0145f, 0.0118f, 0.012f).Ball(root, Vector3.one * 0.0118f, 0.004f);
            v.Limb(root, knuckle, 0.0092f, 0.0078f, 0.003f).Ball(knuckle, Vector3.one * 0.0093f, 0.003f).Limb(knuckle, joint, 0.0077f, 0.0068f, 0.003f).Limb(joint, tip, 0.0069f, 0.0058f, 0.003f);
            // The first ones ran on past their nails.
            if (runs > 0f && i != 2) v.Limb(tip, tip + Vector3.down * runs * new[] { 1f, 0.55f, 0f, 0.8f }[i], 0.0054f, 0.0014f, 0.004f);
        }
        Vector3 ball = At(0.022f, 0.021f, 0.004f), bend = At(0.055f, 0.043f, 0.01f), end = At(0.083f, 0.046f, 0.018f);
        v.Limb(ball, bend, 0.0145f, 0.0095f, 0.012f).Limb(bend, end, 0.0092f, 0.0068f, 0.004f);
    }

    public static void Hands(Sculpt s, Volume v)
    {
        int from = s.Count;
        v.Dress(s, Skin, 0.0072f, 0.9f);
        s.Shade(from, (at, way, color) => Color.Lerp(Color.Lerp(color, Brown, 0.55f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(at, 31f))), Dust, 0.35f * Mathf.Clamp01(way.y * 1.5f - 0.7f)));
    }

    // ---- The body

    // Cloth that is old: dust on every shoulder and lap, moth, and damp from below.
    static void Aged(Sculpt s, int from, float seed) => s.Shade(from, (at, way, color) =>
    {
        float damp = Flesh.Step(0.5f, 0.05f, at.y + 0.25f * Flesh.Noise(at, 7f)), bald = Flesh.Step(0.58f, 0.72f, Flesh.Noise(at + Vector3.one * seed, 13f));
        color = Color.Lerp(color * Mathf.Lerp(0.55f, 1.25f, Flesh.Noise(at, 9f)), Dust * 0.55f, 0.35f * bald);
        color = Color.Lerp(color, Brown * 0.5f, 0.6f * damp);
        return Color.Lerp(color, Dust, 0.5f * Mathf.Clamp01(way.y * 1.7f - 0.75f) * Flesh.Step(0.2f, 0.6f, Flesh.Noise(at, 21f)));
    });

    // The dress of the bride, without arms. Origin on the floor, looks along +z.
    public static void Standing(Sculpt s, Paint cloth)
    {
        var v = new Volume().Ball(V(0f, 1.24f, 0f), V(0.142f, 0.13f, 0.09f)).Ball(V(0f, 1.06f, 0.004f), V(0.105f, 0.14f, 0.082f), 0.05f).Limb(V(-0.125f, 1.335f, -0.008f), V(0.125f, 1.33f, -0.008f), 0.046f, 0.046f, 0.05f).Limb(V(0f, 1.34f, -0.004f), V(0f, 1.395f, 0f), 0.056f, 0.046f, 0.03f)
            .Limb(V(0f, 0.92f, 0f), V(0f, 0.72f, 0f), 0.12f, 0.2f, 0.06f).Limb(V(0f, 0.72f, 0f), V(0f, 0.04f, -0.02f), 0.2f, 0.35f, 0.05f).Cut(V(0f, 0.012f, 0f), Vector3.down);
        foreach (float side in Sides) v.Ball(V(side * 0.062f, 1.21f, 0.068f), V(0.058f, 0.058f, 0.045f), 0.03f);
        v.Fold(p =>
        {
            float around = Mathf.Atan2(p.x, p.z), low = Flesh.Step(0.92f, 0.45f, p.y);
            return 0.02f * low * Mathf.Sin(around * 13f + 1.3f * Mathf.Sin(p.y * 5f + around)) + 0.003f * Flesh.Step(0.9f, 1f, p.y) * Mathf.Sin(p.y * 70f + 26f * Mathf.Abs(p.x));
        });
        int from = s.Count;
        v.Skin(s, cloth, 0.024f);
        Aged(s, from, 4f);
    }

    // A man in a tailcoat, without arms and head: his neck ends at 1.48. Origin on the floor, looks along +z.
    public static void Suited(Sculpt s, Paint cloth)
    {
        var v = new Volume().Ball(V(0f, 1.3f, 0f), V(0.158f, 0.14f, 0.1f)).Ball(V(0f, 1.1f, 0.004f), V(0.13f, 0.16f, 0.09f), 0.05f).Ball(V(0f, 0.92f, 0f), V(0.133f, 0.12f, 0.1f), 0.05f)
            .Limb(V(-0.15f, 1.41f, -0.008f), V(0.15f, 1.405f, -0.008f), 0.052f, 0.052f, 0.05f).Limb(V(0f, 1.41f, -0.004f), V(0f, 1.475f, 0.004f), 0.066f, 0.062f, 0.03f);
        foreach (float side in Sides)
            v.Limb(V(side * 0.07f, 0.88f, 0f), V(side * 0.085f, 0.5f, 0.012f), 0.083f, 0.062f, 0.02f).Limb(V(side * 0.085f, 0.5f, 0.012f), V(side * 0.095f, 0.1f, -0.012f), 0.062f, 0.053f, 0.015f)
                .Limb(V(side * 0.095f, 0.05f, -0.02f), V(side * 0.112f, 0.036f, 0.13f), 0.041f, 0.032f, 0.008f).Block(V(side * 0.068f, 0.74f, -0.115f), V(0.052f, 0.24f, 0.008f), 0.008f, 0.025f, Quaternion.Euler(-4f, 0f, side * 3f));
        v.Cut(V(0f, 0.006f, 0f), Vector3.down);
        v.Fold(p => 0.0045f * Flesh.Step(0.85f, 0.7f, p.y) * Mathf.Sin(p.x * 60f + 1.5f * Mathf.Sin(p.y * 9f)) + 0.003f * Flesh.Step(0.85f, 1f, p.y) * Mathf.Sin(p.y * 58f + 30f * Mathf.Abs(p.x)));
        int from = s.Count;
        v.Skin(s, cloth, 0.021f);
        // A shirt that was white once.
        s.Shade(from, (at, way, color) => Color.Lerp(color, Dust * 1.2f, Flesh.Step(0.01f, -0.004f, Mathf.Abs(at.x) - 0.17f * (at.y - 1.08f)) * Flesh.Step(0.02f, 0.045f, at.z) * Flesh.Step(1.44f, 1.42f, at.y)));
        Aged(s, from, 7f);
    }

    // Origin on the floor below the back of a seat at 0.56; looks along +z. Leans to one side, the way people do who fell asleep.
    public static void Seated(Sculpt s, Look who, Paint cloth)
    {
        bool isMan = who == Look.Black;
        float bent = who == Look.Lace ? 0.06f : 0f, broad = isMan ? 1.08f : 0.94f;
        var v = new Volume()
            .Ball(V(0f, 0.68f, 0.17f), V(0.165f, 0.12f, 0.125f)).Ball(V(0f, 0.87f, 0.165f + bent * 0.3f), V(isMan ? 0.145f : 0.12f, 0.16f, 0.1f), 0.05f)
            .Ball(V(0f, 1.05f, 0.16f + bent * 0.7f), V(0.155f * broad, 0.14f, 0.1f), 0.05f).Limb(V(-0.135f * broad, 1.145f, 0.15f + bent), V(0.135f * broad, 1.14f, 0.15f + bent), 0.052f, 0.052f, 0.05f).Limb(V(0f, 1.15f, 0.155f + bent), V(0f, 1.215f, 0.175f + bent), 0.06f, 0.047f, 0.03f);
        if (!isMan) foreach (float side in Sides) v.Ball(V(side * 0.065f, 1.03f, 0.235f + bent * 0.7f), V(0.062f, 0.06f, 0.05f), 0.03f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.175f * broad, 1.135f, 0.15f + bent), V(side * 0.235f, 0.885f, 0.19f), 0.052f, 0.043f, 0.02f).Limb(V(side * 0.235f, 0.885f, 0.19f), V(side * 0.085f, 0.79f, 0.415f), 0.043f, 0.035f, 0.015f);
            v.Limb(V(side * 0.085f, 0.655f, 0.2f), V(side * 0.1f, 0.65f, 0.54f), 0.083f, 0.066f, isMan ? 0.025f : 0.06f);
            if (!isMan) continue;
            v.Limb(V(side * 0.1f, 0.65f, 0.54f), V(side * 0.105f, 0.12f, 0.55f), 0.064f, 0.05f, 0.015f);
            v.Limb(V(side * 0.107f, 0.05f, 0.55f), V(side * 0.118f, 0.04f, 0.66f), 0.043f, 0.034f, 0.008f);
        }
        if (!isMan) v.Block(V(0f, 0.34f, 0.51f), V(0.19f, 0.33f, 0.085f), 0.07f, 0.07f).Ball(V(0f, 0.07f, 0.53f), V(0.24f, 0.075f, 0.14f), 0.08f);
        v.Cut(V(0f, 0.012f, 0f), Vector3.down);
        // Pulled tight from the shoulders to the elbows, and hanging down from the knees.
        float seed = (int)who * 2.1f;
        v.Fold(p =>
        {
            float low = Flesh.Step(0.68f, 0.5f, p.y), lap = Flesh.Bell(p.y - 0.7f, 0.08f) * Flesh.Step(0.25f, 0.4f, p.z), chest = Flesh.Step(0.72f, 0.85f, p.y);
            float hangs = Mathf.Sin(p.x * (isMan ? 60f : 46f) + 1.4f * Mathf.Sin(p.y * 6f + seed) + p.z * 9f + seed), across = Mathf.Sin(p.y * 62f + 34f * Mathf.Abs(p.x) + 2f * Mathf.Sin(p.x * 18f + seed));
            return (isMan ? 0.004f : 0.0125f) * low * hangs + 0.0045f * lap * Mathf.Sin(p.z * 40f + p.x * 21f + seed) + 0.0038f * chest * across * Flesh.Step(0.06f, 0.14f, Mathf.Abs(p.x));
        });
        int from = s.Count;
        v.Skin(s, cloth, 0.021f);
        Aged(s, from, seed);
        // As light as cloth can be from two metres.
        Sculpt.Lighten(0.6f, s);
    }
}
