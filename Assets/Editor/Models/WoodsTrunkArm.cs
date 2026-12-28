using System;
using UnityEngine;

// The arm that comes loose, straight down from the shoulder at the origin, the palm to +z and the thumb to -x. In metres of a man. WoodsTrunkGrip bends it.
public static class WoodsTrunkArm
{
    public const float Upper = WoodsTrunkGrip.Upper, Lower = WoodsTrunkGrip.Lower;
    // Bones in this order: upper, lower, hand, and then of every finger its two joints, the thumb last.
    public const int Bones = 13;
    static readonly (Vector3 root, float length, float thick, float aside)[] fingers =
    {
        (V(-0.03f, -0.097f, 0f), 0.092f, 0.0086f, -5f), (V(-0.0095f, -0.102f, 0f), 0.102f, 0.0088f, -1f), (V(0.0115f, -0.098f, 0f), 0.095f, 0.0084f, 3f), (V(0.0305f, -0.088f, 0f), 0.076f, 0.0074f, 9f), (V(-0.034f, -0.03f, 0.01f), 0.088f, 0.0102f, -42f),
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static readonly Vector3 Hand = V(0f, -Upper - Lower, 0f);

    static Vector3 Way(int finger) => Quaternion.Euler(0f, 0f, fingers[finger].aside) * Vector3.down;
    public static Vector3 Joint(int bone)
    {
        if (bone < 3) return bone == 0 ? Vector3.zero : bone == 1 ? V(0f, -Upper, 0f) : Hand;
        int finger = (bone - 3) / 2;
        return Hand + fingers[finger].root + Way(finger) * ((bone - 3) % 2 * 0.46f * fingers[finger].length);
    }

    static Volume Shape()
    {
        var v = new Volume()
            .Limb(V(0f, 0.03f, 0f), V(0f, -Upper, 0f), 0.03f, 0.019f).Ball(V(0f, -0.11f, 0.012f), V(0.022f, 0.07f, 0.021f), 0.02f).Ball(V(0f, -0.13f, -0.012f), V(0.021f, 0.075f, 0.019f), 0.02f)
            // The elbow is a knob, below it two bones with a groove between them.
            .Ball(V(0f, -Upper, -0.004f), V(0.025f, 0.027f, 0.026f), 0.014f).Ball(V(0f, -Upper + 0.002f, -0.024f), V(0.014f, 0.02f, 0.012f), 0.01f)
            .Limb(V(-0.008f, -Upper, 0f), V(-0.0125f, -Upper - Lower, 0f), 0.017f, 0.0118f, 0.02f).Limb(V(0.009f, -Upper, 0f), V(0.012f, -Upper - Lower, -0.002f), 0.016f, 0.0112f, 0.02f)
            .Ball(V(-0.004f, -Upper - 0.08f, 0.006f), V(0.023f, 0.065f, 0.02f), 0.02f).Ball(Hand + V(0.0165f, 0.008f, -0.012f), V(0.009f, 0.011f, 0.008f), 0.008f);
        // The strings of the wrist stand out.
        v.Limb(Hand + V(-0.006f, 0.1f, 0.0125f), Hand + V(-0.004f, 0f, 0.0105f), 0.003f, 0.0034f, 0.008f).Limb(Hand + V(0.004f, 0.09f, 0.0125f), Hand + V(0.005f, 0f, 0.01f), 0.003f, 0.003f, 0.008f).Limb(Hand + V(0f, 0.03f, 0f), Hand + V(0f, -0.03f, 0f), 0.0135f, 0.012f, 0.014f);
        v.Ball(Hand + V(0f, -0.052f, 0f), V(0.037f, 0.05f, 0.0125f), 0.014f).Ball(Hand + V(-0.024f, -0.04f, 0.009f), V(0.014f, 0.03f, 0.012f), 0.012f).Ball(Hand + V(0.024f, -0.045f, 0.007f), V(0.011f, 0.032f, 0.01f), 0.012f);
        for (int f = 0; f < fingers.Length; f++)
        {
            (Vector3 root, float length, float thick, _) = fingers[f];
            Vector3 way = Way(f), knuckle = Hand + root, middle = knuckle + way * (length * 0.46f), last = knuckle + way * (length * 0.76f), tip = knuckle + way * length;
            v.Limb(knuckle, middle, thick, thick * 0.86f, 0.006f).Limb(middle, last, thick * 0.86f, thick * 0.78f, 0.003f).Limb(last, tip, thick * 0.78f, thick * 0.62f, 0.003f);
            v.Ball(knuckle + V(0f, 0f, -0.0035f), V(1f, 1f, 0.95f) * (thick * 1.18f), 0.005f).Ball(middle, V(1.06f, 0.9f, 1.08f) * (thick * 0.98f), 0.003f).Ball(last, V(1.05f, 0.9f, 1.05f) * (thick * 0.86f), 0.003f);
            // Nails that went on growing, and the string over the back of the hand.
            v.Limb(tip + V(0f, 0f, -0.0028f) - way * 0.006f, tip + way * 0.012f + V(0f, 0f, 0.001f), 0.0034f, 0.0012f, 0.0012f);
            if (f < 4) v.Limb(Hand + V(root.x * 0.35f, -0.01f, -0.0115f), knuckle + V(0f, 0f, -0.0105f), 0.0024f, 0.003f, 0.005f);
        }
        v.Fold(p => 0.0042f * Bark(p, out float crack, out float own) * (0.5f - Flesh.Step(0f, 0.32f, crack) - 0.6f * (own - 0.5f)) - 0.0011f * Vein(p) + 0.0007f * (Flesh.Noise(p, 130f) - 0.5f));
        return v;
    }

    // From the shoulder down he is still tree, his hand is almost his own.
    static float Bark(Vector3 p, out float crack, out float own)
    {
        crack = WoodsTrunkShape.Crack(p, 0.011f, out own);
        float down = -p.y / (Upper + Lower), much = Mathf.Lerp(0.85f, 0.2f, Flesh.Step(0.05f, 0.95f, down)) + 1.05f * (Flesh.Noise(p, 21f) - 0.5f) + 0.25f * (own - 0.5f) + 0.1f * Flesh.Step(0.16f, 0f, crack);
        return Flesh.Step(0.34f, 0.6f, much) * Flesh.Step(1.22f, 1.05f, down);
    }

    static float Vein(Vector3 p)
    {
        Vector3 q = p + 0.012f * V(Flesh.Noise(p, 30f), 0f, Flesh.Noise(p + Vector3.one, 30f));
        return Flesh.Bell(Flesh.Noise(V(q.x, q.y * 0.35f, q.z), 34f) - 0.5f, 0.045f) * Flesh.Step(0.004f, -0.006f, p.z);
    }

    public static Sculpt Build()
    {
        var s = new Sculpt();
        Volume v = Shape();
        v.Skin(s, Sculpt.Living, 0.0058f);
        Color pale = Flesh.Of("#a5937c"), sick = Flesh.Of("#75704f"), bruise = Flesh.Of("#432a38"), sore = Flesh.Of("#5b1a18"), high = Flesh.Of("#5b4a3b"), low = Flesh.Of("#120c09"), nail = Flesh.Of("#3a2f1c");
        s.Coat(0, (p, n) =>
        {
            float bark = Bark(p, out float crack, out float own), deep = Mathf.Clamp(0.35f + 0.65f * v.At(p + n * 0.012f) / 0.012f, 0.25f, 1f), end = Flesh.Step(0.13f, 0.2f, Hand.y - p.y);
            Color skin = Color.Lerp(Color.Lerp(pale, sick, 0.7f * Flesh.Noise(p, 23f)), bruise, 0.6f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p, 37f)) + 0.45f * Vein(p) + 0.35f * end);
            for (int f = 0; f < fingers.Length; f++)
            {
                Vector3 tip = Hand + fingers[f].root + Way(f) * fingers[f].length;
                skin = Color.Lerp(skin, nail, 0.9f * Flesh.Step(0.004f, 0.001f, (p - tip - V(0f, 0f, -0.002f) - Way(f) * Mathf.Clamp(Vector3.Dot(p - tip, Way(f)), -0.004f, 0.014f)).magnitude - 0.002f));
                // Sore over the knuckles.
                skin = Color.Lerp(skin, sore, 0.45f * Flesh.Bell((p - Hand - fingers[f].root - V(0f, 0f, -0.012f)).magnitude, 0.009f));
            }
            skin = Color.Lerp(skin, sore, 0.6f * Flesh.Step(0f, 0.45f, bark));
            Color tree = Color.Lerp(low, high * (0.6f + 0.7f * own), Flesh.Step(0.02f, 0.3f, crack));
            return (Color.Lerp(skin, tree, bark) * (deep * (0.8f + 0.3f * Flesh.Noise(p, 160f))), Mathf.Lerp(0.55f, 0.24f, bark), 0f);
        });
        return s;
    }

    // Which bones hold a point.
    public static BoneWeight Weight(Vector3 p)
    {
        float elbow = Flesh.Step(-Upper + 0.035f, -Upper - 0.035f, p.y), wrist = Flesh.Step(Hand.y + 0.022f, Hand.y - 0.018f, p.y);
        if (wrist <= 0f) return new BoneWeight { boneIndex0 = 0, weight0 = 1f - elbow, boneIndex1 = 1, weight1 = elbow };
        int near = 0;
        float best = 9f;
        for (int f = 0; f < fingers.Length; f++)
        {
            Vector3 from = Hand + fingers[f].root, way = Way(f);
            float far = (p - from - way * Mathf.Clamp(Vector3.Dot(p - from, way), 0f, fingers[f].length + 0.02f)).magnitude - fingers[f].thick;
            if (far < best) (best, near) = (far, f);
        }
        float along = Vector3.Dot(p - Hand - fingers[near].root, Way(near)), length = fingers[near].length, on = Flesh.Step(-0.007f, 0.007f, along) * Flesh.Step(0.008f, 0.003f, best), end = Flesh.Step(0.46f * length - 0.006f, 0.46f * length + 0.006f, along);
        return new BoneWeight { boneIndex0 = 1, weight0 = 1f - wrist, boneIndex1 = 2, weight1 = wrist * (1f - on), boneIndex2 = 3 + near * 2, weight2 = wrist * on * (1f - end), boneIndex3 = 4 + near * 2, weight3 = wrist * on * end };
    }
}
