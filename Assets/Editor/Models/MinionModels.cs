using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Who drags you away, the hole he comes out of and the hook or the cross he hangs you on.
public static class MinionModels
{
    const float Thigh = 0.24f, Shin = 0.24f, Upper = 0.35f, Lower = 0.35f, Hip = 0.43f, JawX = 0.1f, JawZ = 0.115f;

    static readonly Paint Skin = Paint.Of("#7d6a5e", 0.4f).With(Pattern.Leather, "#2a1715", 9f), Claw = Paint.Of("#17110f", 0.5f), Rag = Paint.Of("#3b3024", 0.04f).With(Pattern.Cloth, "#1a140e", 1f), Cord = Paint.Of("#6b5838", 0.05f), Black = Paint.Of("#040202", 0f),
        Gum = Paint.Of("#210a0a", 0.85f), Tooth = Paint.Of("#8f8058", 0.5f), Eye = Paint.Of("#dfe6d2", 0.8f, 0f, 1.5f), Tongue = Paint.Of("#2c1012", 0.85f), Hair = Paint.Of("#0f0b0a", 0.3f), Burnt = Paint.Of("#0d0605", 0.3f),
        Meat = Paint.Of("#4d0c0d", 0.93f).With(Pattern.Meat, "#1a0304", 1f), Raw = Paint.Of("#5a0f11", 0.93f), Clot = Paint.Of("#1f0304", 0.95f), Bone = Paint.Of("#a5946c", 0.4f).With(Pattern.Metal, "#4a1a14", 3f), Slime = Paint.Of("#5b4a32", 0.95f),
        Torn = Paint.Of("#1a0d10", 0.5f).With(Pattern.Leather, "#050203", 5f), Ember = Paint.Of("#e0301a", 0.2f, 0f, 2.4f), Deep = Paint.Of("#ffffff", 0f, 0f, 1.6f),
        Iron = Paint.Of("#35302d", 0.35f, 0.5f).With(Pattern.Metal, "#24120b", 2f), Wood = Paint.Of("#4a3524", 0.1f).With(Pattern.Wood, "#1c120b", 1.4f), Rope = Paint.Of("#8a7a5a", 0.05f).With(Pattern.Cloth, "#4c4029", 0.6f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Parts/Minion")]
    static void MakeAll() => Debug.Log(string.Join("\n", System.Array.ConvertAll(All(), m => Model.Report(m, 40000))));

    public static GameObject[] All() => new[] { Minion(), Portal(), HookMount(), HookChain(HookLink, 1), HookChain(HookLinks, LongPairs), HookIron(), Cross() };

    // ---- The minion

    // The setting "Gore": the skin of a part is there twice, whole and torn, and MinionRig shows one of the two.
    static void Skins(Model model, Transform part, Sculpt whole, Sculpt torn)
    {
        if (whole != null) model.Part("Whole", part, Vector3.zero, whole).gameObject.SetActive(false);
        model.Part("Torn", part, Vector3.zero, torn);
    }

    // How he moves is in MinionPoses, with these same measures. Legs and arms hang down, a foot stands on 0.04 below its ankle.
    static GameObject Minion()
    {
        var model = new Model("Minion");
        Transform body = model.Part("Body", null, V(0f, Hip, 0f), Sack());
        Skins(model, body, Body(false), Body(true));
        Transform head = model.Part("Head", body, V(0f, 0.35f, 0.17f), Mouth(), Quaternion.Euler(4f, 0f, 7f));
        Skins(model, head, Head(false), Head(true));
        // Threads between the teeth: MinionRig makes them as long as his mouth is open.
        Skins(model, model.Joint("Strings", head, V(0f, StringsHigh, 0f)), null, Strings());
        Transform jaw = model.Part("Jaw", head, V(0f, 0.06f, 0.02f), LowerMouth(), Quaternion.Euler(9f, 0f, 0f));
        Skins(model, jaw, Jaw(false), Jaw(true));
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            model.Part("Eye" + which, head, V(side * 0.046f, 0.14f, 0.122f), Eyeball(side < 0f ? 0.0105f : 0.0075f));

            var upper = new Sculpt();
            new Volume().Ball(Vector3.zero, V(0.034f, 0.038f, 0.034f)).Limb(Vector3.zero, V(0f, -Upper, 0f), 0.023f, 0.014f).Ball(V(0f, -0.1f, 0.006f), V(0.022f, 0.06f, 0.023f)).Ball(V(0f, -Upper, -0.008f), V(0.022f, 0.026f, 0.025f), 0.01f).Dress(upper, Skin, 0.0135f);
            Transform arm = model.Part("Upper arm" + which, body, V(side * 0.112f, 0.29f, 0.09f), upper, Quaternion.Euler(50f, 0f, side * 18f));
            Transform fore = model.Joint("Lower arm" + which, arm, V(0f, -Upper, 0f), Quaternion.Euler(-98f, 0f, side * -9f));
            // The arm that has you is the one without skin: that is the one you look at.
            Skins(model, fore, Forearm(false), Forearm(side > 0f));
            Transform hand = model.Part("Hand" + which, fore, V(0f, -Lower, 0f), Palm(side), Quaternion.Euler(14f, 0f, 0f));
            Skins(model, hand, null, Dripping(side));
            Transform fingers = model.Part("Fingers" + which, hand, V(0f, -0.075f, 0f), Fingers(), Quaternion.Euler(0f, 0f, side * -22f));
            model.Part("Fingertips" + which, fingers, V(0f, -Finger, 0f), Fingertips(side), Quaternion.Euler(0f, 0f, side * -38f));
            model.Part("Thumb" + which, hand, V(side * -0.004f, -0.012f, 0.02f), Thumb(side), Quaternion.Euler(-40f, 0f, side * -25f));

            var thigh = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.036f, 0.02f).Ball(V(0f, -0.08f, 0.008f), V(0.031f, 0.07f, 0.034f)).Ball(V(0f, -Thigh, 0.008f), Vector3.one * 0.03f, 0.01f).Dress(thigh, Skin, 0.0145f);
            Transform leg = model.Part("Upper leg" + which, body, V(side * 0.058f, 0f, 0f), thigh, Quaternion.Euler(-40f, side * 14f, 0f));
            Transform calf = model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), Calf(), Quaternion.Euler(75f, 0f, 0f));
            model.Part("Foot" + which, calf, V(0f, -Shin, 0f), Foot(), Quaternion.Euler(-35f, 0f, 0f));
        }
        return model.Save();
    }

    static readonly Vector3[] Spine = { V(0f, 0.02f, -0.045f), V(0.009f, 0.07f, -0.056f), V(0.016f, 0.12f, -0.062f), V(0.013f, 0.17f, -0.062f), V(0f, 0.22f, -0.052f), V(-0.012f, 0.27f, -0.032f), V(-0.013f, 0.315f, 0f), V(-0.006f, 0.35f, 0.045f), V(0f, 0.37f, 0.1f) };

    static Volume Trunk()
    {
        var v = new Volume().Ball(V(0f, 0.01f, 0f), V(0.076f, 0.055f, 0.056f)).Limb(Vector3.zero, V(0f, 0.15f, -0.012f), 0.045f, 0.045f, 0.03f).Ball(V(0f, 0.235f, 0.035f), V(0.096f, 0.095f, 0.08f), 0.03f)
            .CarveBall(V(0f, 0.115f, 0.085f), V(0.062f, 0.05f, 0.05f), 0.03f).Limb(V(0f, 0.29f, 0.07f), V(0f, 0.36f, 0.175f), 0.045f, 0.029f, 0.03f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.03f, 0.3f, 0.09f), V(side * 0.112f, 0.29f, 0.09f), 0.022f, 0.034f, 0.016f);
            // A shoulder blade like a wing that was taken off, and the bone of the hip.
            v.Limb(V(side * 0.09f, 0.3f, 0.02f), V(side * 0.05f - 0.006f, 0.2f - side * 0.012f, -0.058f), 0.02f, 0.01f, 0.012f);
            v.Ball(V(side * 0.062f, 0.055f, 0.03f), V(0.016f, 0.024f, 0.018f), 0.012f);
        }
        return v;
    }

    // One rib around the chest, on whatever is there.
    static Vector3[] Rib(Volume on, float side, int i)
    {
        float y = 0.29f - i * 0.026f + side * 0.004f;
        Vector3[] ways = { V(side * 0.012f, y - 0.016f, 0.3f), V(side * 0.05f, y - 0.022f, 0.25f), V(side * 0.12f, y - 0.012f, 0.16f), V(side * 0.2f, y + 0.004f, 0.03f), V(side * 0.16f, y + 0.016f, -0.1f), V(side * 0.09f, y + 0.02f, -0.2f) };
        Vector3 middle = V(0f, y, 0.025f);
        return System.Array.ConvertAll(ways, w => on.Touch(w, middle - w));
    }

    static readonly Vector3 Wound = V(0.062f, 0.225f, 0.07f), WoundHalf = V(0.056f, 0.066f, 0.075f);

    static Sculpt Body(bool isTorn)
    {
        var s = new Sculpt();
        Volume v = Trunk(), whole = Trunk();
        if (isTorn)
        {
            // The right side of the chest lies open, and the back over the whole spine.
            v.CarveBall(Wound + V(0.02f, 0f, 0.016f), WoundHalf, 0.006f, Quaternion.Euler(0f, 0f, 14f));
            for (int i = 1; i < 7; i++) v.CarveLimb(Spine[i] + Vector3.back * 0.012f, Spine[i + 1] + Vector3.back * 0.012f, 0.014f + 0.005f * (i % 2), 0.019f - 0.005f * (i % 2), 0.004f);
        }
        else for (int i = 0; i < Spine.Length; i++) v.Ball(Spine[i], V(0.011f, 0.013f, 0.02f), 0.006f);
        v.Dress(s, Skin, 0.022f);
        s.Stain(0, "#1a0b0a", 0.65f, V(0f, 0.12f, 0.05f), V(0.09f, 0.045f, 0.07f));
        if (isTorn)
        {
            // Everything that was cut is wet, and around it the skin is dark with old blood.
            Vector3[] outside = s.Points.ToArray();
            int at = 0;
            s.Shade(0, (p, _, c) =>
            {
                float deep = -whole.At(outside[at++]);
                return deep > 0.005f ? Color.Lerp(Raw.Color, Clot.Color, Mathf.InverseLerp(0.006f, 0.026f, deep)) : c;
            });
            s.Stain(0, "#2a0505", 0.85f, V(0.066f, 0.15f, 0.08f), V(0.04f, 0.09f, 0.06f));
            s.Stain(0, "#2a0505", 0.8f, V(0.004f, 0.16f, -0.06f), V(0.034f, 0.16f, 0.03f));
            // Strings of muscle in the hole, not one the same.
            for (int i = 0; i < 6; i++)
                new Volume().Limb(V(0.024f + i * 0.009f, 0.285f - i * 0.004f, 0.062f - i * 0.004f), V(0.03f + i * 0.01f, 0.165f + i * 0.006f, 0.052f - i * 0.005f), 0.008f + 0.002f * (i % 3), 0.006f + 0.002f * (i % 2), 0.004f).Dress(s, Meat, 0.011f);
            // The spine itself.
            for (int i = 1; i < 8; i++)
            {
                Vector3 along = (Spine[Mathf.Min(i + 1, 8)] - Spine[i - 1]).normalized;
                new Volume().Ball(Spine[i] + Vector3.forward * 0.002f, V(0.0115f, 0.0095f, 0.012f), 0.004f, Quaternion.FromToRotation(Vector3.up, along)).Limb(Spine[i], Spine[i] + V(0f, -0.006f, -0.021f), 0.006f, 0.003f, 0.004f).Limb(Spine[i] + V(-0.017f, 0.002f, 0.002f), Spine[i] + V(0.017f, 0.001f, 0.002f), 0.0035f, 0.0035f, 0.003f).Dress(s, Bone, 0.0115f);
            }
            s.Tube(Clot, System.Array.ConvertAll(Spine[1..8], b => b + Vector3.forward * 0.006f), _ => 0.0075f, 5);
            Staples(s, v, V(-0.075f, 0.29f, 0.3f), V(-0.02f, 0.2f, 0.3f), 6);
            Staples(s, v, V(-0.01f, 0.15f, 0.3f), V(0.02f, 0.085f, 0.3f), 4);
        }
        foreach (float side in Sides)
            for (int i = 0; i < 6; i++)
            {
                Vector3[] path = Rib(whole, side, i);
                bool isBare = isTorn && side > 0f && i < 5;
                if (isBare)
                {
                    // One is broken off.
                    if (i == 3) path = new[] { path[4], path[3], Vector3.Lerp(path[3], path[2], 0.7f) };
                    s.Tube(Bone, System.Array.ConvertAll(path, p => Vector3.Lerp(p, V(0f, p.y, 0.03f), 0.05f)), t => 0.0052f - 0.0012f * Mathf.Abs(t * 2f - 1f), 5);
                }
                else s.Tube(Skin.Times(0.92f), System.Array.ConvertAll(path, p => Vector3.Lerp(p, V(0f, p.y, 0.03f), 0.035f)), t => Mathf.Lerp(0.0064f, 0.0025f, Mathf.Abs(t * 2f - 1f)), 5);
            }
        if (isTorn)
            for (int i = 0; i < 9; i++)
            {
                // Skin that hangs from the edge.
                float angle = (200f + i * 27f) * Mathf.Deg2Rad;
                Vector3 edge = whole.Touch(Wound + V(Mathf.Cos(angle) * 0.045f, Mathf.Sin(angle) * 0.06f, 0f) + V(0.12f, 0f, 0.2f), V(-0.12f, 0f, -0.2f));
                s.Tube(Skin.Stained("#3a0808", 0.7f), new[] { edge, edge + V(0.006f, -0.006f, 0.007f), edge + V(0.008f, -0.016f - 0.004f * (i % 4), 0.006f) }, t => Mathf.Lerp(0.0055f, 0.0012f, t), 4);
            }
        return s;
    }

    // Skin that was put together again with iron.
    static void Staples(Sculpt s, Volume on, Vector3 from, Vector3 to, int count)
    {
        Vector3 across = Vector3.Cross((to - from).normalized, Vector3.forward);
        var seam = new Vector3[count * 2 + 1];
        for (int i = 0; i < seam.Length; i++) seam[i] = on.Touch(Vector3.Lerp(from, to, i / (seam.Length - 1f)), Vector3.back);
        s.Tube(Clot, seam, _ => 0.0028f, 4);
        for (int i = 0; i < count; i++)
        {
            Vector3 middle = Vector3.Lerp(from, to, (i + 0.5f) / count), lean = (to - from) * (0.02f * (i % 3 - 1));
            Vector3 a = on.Touch(middle + across * 0.011f + lean, Vector3.back), b = on.Touch(middle - across * 0.011f - lean, Vector3.back), up = Vector3.forward * 0.0035f;
            s.Tube(Iron, 0.0014f, 5, a - up, a + up, b + up, b - up);
        }
    }

    // A sack that he never takes off.
    static Sculpt Sack()
    {
        var s = new Sculpt();
        s.Sheet(Rag, (r, c) => Skirt(r, c, 1f), 5, 37);
        s.Sheet(Rag.Times(0.35f), (r, c) => { (Vector3 p, Vector3 n) = Skirt(r, c, 0.96f); return (p, -n); }, 5, 37);
        for (int k = 0; k < 2; k++) s.Tube(Cord, Circle(V(0f, 0.058f + k * 0.011f, 0.002f), Vector3.right * 0.077f, Vector3.forward * 0.071f), _ => 0.0065f, 5);
        s.Tube(Cord, 0.0055f, 6, V(0.03f, 0.055f, 0.074f), V(0.036f, 0.02f, 0.088f), V(0.032f, -0.045f, 0.092f));
        return s;
    }

    static (Vector3, Vector3) Skirt(float r, float c, float size)
    {
        float angle = c * 2f * Mathf.PI, wave = 0.007f * Mathf.Sin(angle * 9f) * r, long1 = 0.125f + 0.03f * Mathf.Abs(Mathf.Sin(angle * 5.5f)) + 0.02f * Mathf.Sin(angle * 13f);
        float wide = (Mathf.Lerp(0.074f, 0.105f, r) + wave) * size;
        Vector3 outward = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        return (V(outward.x * wide, 0.065f - r * long1, outward.z * wide * 0.95f), (outward + Vector3.up * 0.2f).normalized);
    }

    // Along the lips, u from -1 at the left ear to 1 at the right one. The corners go up to the cheeks.
    static Vector3 Lip(float u, float up, float outward = 0f)
    {
        float angle = u * 86f * Mathf.Deg2Rad;
        return V(Mathf.Sin(angle) * (JawX + outward), 0.036f + 0.058f * u * u + 0.007f * u + up, 0.035f + Mathf.Cos(angle) * (JawZ + outward));
    }

    static float Open(float u) => 0.052f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);

    const float StringsHigh = 0.036f;

    // Teeth, gums and what is behind them, the same with every skin.
    static Sculpt Mouth()
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.058f, 0.05f), V(0.074f, 0.045f, 0.066f)).Skin(s, Black, 0.02f);
        Teeth(s, 21, true, 4);
        return s;
    }

    // A long skull with skin over it. The neck goes deep into the shoulders, so that it can stretch.
    static Volume Skull()
    {
        var v = new Volume().Ball(V(0.004f, 0.168f, 0.01f), V(0.087f, 0.1f, 0.112f)).Ball(V(0f, 0.12f, 0.075f), V(0.072f, 0.07f, 0.07f), 0.03f).Limb(V(0f, -0.055f, -0.02f), V(0f, 0.09f, -0.005f), 0.024f, 0.045f, 0.03f);
        const int steps = 12;
        for (int i = 0; i < steps; i++) v.Limb(Lip(i * 2f / steps - 1f, 0.018f, -0.008f), Lip((i + 1) * 2f / steps - 1f, 0.018f, -0.008f), 0.0125f, 0.0125f, 0.02f);
        foreach (float side in Sides)
        {
            // Cheekbones, holes with an eye far down in them, and of the nose only the bone is left.
            v.Limb(V(side * 0.045f, 0.108f, 0.13f), V(side * 0.09f, 0.125f, 0.06f), 0.011f, 0.013f, 0.014f);
            v.CarveBall(V(side * 0.045f, 0.143f, 0.146f), V(0.029f, 0.03f + side * 0.003f, 0.046f), 0.014f, Quaternion.Euler(0f, 0f, side * 14f));
            v.CarveLimb(V(side * 0.004f, 0.118f, 0.16f), V(side * 0.013f, 0.088f, 0.158f), 0.0045f, 0.0085f, 0.005f);
            v.CarveBall(V(side * 0.096f, 0.095f, 0.1f), V(0.018f, 0.012f, 0.036f), 0.012f).CarveBall(V(side * 0.105f, 0.175f, 0.06f), V(0.024f, 0.035f, 0.04f), 0.02f);
            // What is left of his ears.
            v.Limb(V(side * 0.082f, 0.135f, 0.005f), V(side * 0.1f, 0.152f + side * 0.012f, -0.016f), 0.015f, 0.005f, 0.01f);
        }
        return v;
    }

    static Sculpt Head(bool isTorn)
    {
        var s = new Sculpt();
        Volume v = Skull(), whole = Skull();
        Vector3 scalp = V(-0.06f, 0.225f, 0.07f), cheek = V(0.088f, 0.085f, 0.07f);
        // The scalp is off on one side, and one cheek is torn up to the ear.
        if (isTorn) v.CarveBall(scalp + V(-0.014f, 0.018f, 0.012f), V(0.05f, 0.042f, 0.062f), 0.004f).CarveBall(cheek + V(0.014f, 0f, 0f), V(0.03f, 0.02f, 0.05f), 0.005f);
        else v.Crease(0.006f, 0.005f, V(-0.05f, 0.23f, 0.1f), V(-0.035f, 0.26f, 0.05f), V(-0.045f, 0.262f, 0f), V(-0.03f, 0.24f, -0.06f));
        v.Dress(s, Skin, 0.0175f);
        foreach (float side in Sides)
        {
            s.Stain(0, "#030101", 1f, V(side * 0.045f, 0.143f, 0.118f), V(0.034f, 0.036f, 0.034f));
            s.Stain(0, "#060202", 1f, V(side * 0.0095f, 0.1f, 0.15f), V(0.01f, 0.022f, 0.02f));
            s.Stain(0, "#1d0b0a", 0.75f, V(side * 0.09f, 0.075f, 0.075f), V(0.034f, 0.032f, 0.055f));
        }
        s.Stain(0, "#1d0b0a", 0.7f, V(0f, 0.05f, 0.15f), V(0.09f, 0.018f, 0.05f));
        if (isTorn)
        {
            Vector3[] points = s.Points.ToArray();
            int at = 0;
            s.Shade(0, (p, _, c) =>
            {
                float deep = -whole.At(points[at++]);
                return deep > 0.003f && (p - scalp).magnitude < 0.09f || deep > 0.003f && (p - cheek).magnitude < 0.06f ? Color.Lerp(Raw.Color, Clot.Color, Mathf.InverseLerp(0.004f, 0.02f, deep)) : c;
            });
            // The bone below, cracked.
            var bare = new Volume().Ball(V(0.004f, 0.166f, 0.012f), V(0.079f, 0.092f, 0.104f)).CarveBall(V(0.05f, 0.14f, -0.01f), V(0.1f, 0.12f, 0.12f), 0.004f).CarveBall(V(0f, 0.09f, 0.06f), V(0.12f, 0.085f, 0.12f), 0.004f).Crease(0.003f, 0.004f, V(-0.09f, 0.2f, 0.07f), V(-0.066f, 0.222f, 0.06f), V(-0.06f, 0.23f, 0.09f), V(-0.03f, 0.25f, 0.06f));
            int from = s.Count;
            bare.Dress(s, Bone, 0.011f);
            s.Stain(from, "#3a0808", 0.7f, V(-0.05f, 0.185f, 0.08f), V(0.05f, 0.02f, 0.06f));
            foreach (float side in Sides)
            {
                // It came out of his eyes, and below his mouth nothing is dry.
                s.Stain(0, "#2a0405", 0.9f, V(side * 0.05f, 0.105f, 0.13f), V(0.009f, 0.034f, 0.03f));
                Vector3 eye = V(side * 0.052f, 0.115f, 0.3f);
                s.Tube(Clot, new[] { v.Touch(eye, Vector3.back), v.Touch(eye + V(side * 0.003f, -0.018f, 0f), Vector3.back), v.Touch(eye + V(side * 0.001f, -0.04f, 0f), Vector3.back) }, t => Mathf.Lerp(0.0016f, 0.0026f, t), 5);
            }
            s.Stain(0, "#2a0405", 0.95f, V(0f, 0.052f, 0.15f), V(0.1f, 0.02f, 0.06f));
            // What still holds the cheek together.
            for (int i = 0; i < 5; i++)
            {
                Vector3 up = V(0.082f - i * 0.002f, 0.106f - i * 0.001f, 0.035f + i * 0.017f), down = up + V(0.004f, -0.034f, 0.004f);
                s.Tube(Meat, new[] { up, Vector3.Lerp(up, down, 0.5f) + V(0.004f, 0f, 0f), down }, t => 0.0026f + 0.0028f * Mathf.Abs(t * 2f - 1f), 4);
            }
            Staples(s, v, V(0.02f, 0.235f, 0.3f), V(0.05f, 0.185f, 0.3f), 4);
        }
        // A few hairs that never fell out.
        var random = new System.Random(3);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < 22; i++)
        {
            Vector3 way = V(Some(-0.35f, 1f), Some(0.15f, 1f), Some(-1f, 0f)).normalized, root = v.Touch(V(0f, 0.16f, 0f) + way * 0.4f, -way), fall = V(way.x * 0.02f, -Some(0.05f, 0.13f), -Some(0.01f, 0.035f));
            s.Tube(Hair, Needle.Bow(root - way * 0.004f, root + way * 0.03f + fall * 0.15f, root + fall + way * 0.022f), t => Mathf.Lerp(0.0013f, 0.0004f, t), 4);
        }
        return s;
    }

    // From one row of teeth to the other, as long as his mouth is when it is nearly shut. The joint is where they begin.
    static Sculpt Strings()
    {
        var s = new Sculpt();
        var random = new System.Random(8);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < 11; i++)
        {
            float u = (i + 0.5f) / 11f * 1.7f - 0.85f, down = u + Some(-0.07f, 0.07f), thick = Some(0.0009f, 0.0021f);
            Vector3 from = Lip(u, 0f, 0.004f) + Vector3.down * StringsHigh, to = Lip(down, -Open(down), 0.002f) + Vector3.down * StringsHigh;
            bool isLoose = i % 4 == 2;
            if (isLoose) to = Vector3.Lerp(from, to, 0.75f);
            s.Tube(i % 3 == 0 ? Raw : i % 3 == 1 ? Clot : Slime, new[] { from, Vector3.Lerp(from, to, 0.3f), Vector3.Lerp(from, to, 0.7f), to }, t => isLoose ? thick * (0.7f + 1.6f * t * t) : thick * (0.55f + 1.4f * Mathf.Abs(t * 2f - 1f)), 4);
        }
        return s;
    }

    // Small lights in deep holes, with nothing in them. Around its own middle, because they follow you when the head does not.
    static Sculpt Eyeball(float size)
    {
        var s = new Sculpt();
        new Volume().Ball(Vector3.zero, Vector3.one * size).Skin(s, Eye, 0.006f);
        s.Shade(0, (p, _, c) => c * Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(0.2f, 0.95f, p.z / size)));
        return s;
    }

    // Its own joint lies behind the cheeks, so everything of the face moves back by that much.
    static readonly Vector3 JawJoint = V(0f, -0.06f, -0.02f);

    static Sculpt LowerMouth()
    {
        var s = new Sculpt();
        new Volume().Limb(V(0f, -0.02f, 0.04f), V(0.006f, -0.014f, 0.112f), 0.02f, 0.012f).Skin(s, Tongue, 0.014f);
        Teeth(s, 18, false, 9);
        s.Move(0, JawJoint, Quaternion.identity, 1f);
        return s;
    }

    static Sculpt Jaw(bool isTorn)
    {
        var s = new Sculpt();
        var v = new Volume();
        const int steps = 12;
        for (int i = 0; i < steps; i++)
        {
            float a = i * 2f / steps - 1f, b = (i + 1) * 2f / steps - 1f;
            v.Limb(Lip(a, -Open(a) - 0.013f, -0.008f), Lip(b, -Open(b) - 0.013f, -0.008f), 0.014f, 0.014f, 0.016f);
        }
        v.Ball(V(0f, -0.036f, 0.07f), V(0.06f, 0.012f, 0.06f), 0.02f).Limb(V(-0.01f, -0.044f, 0.135f), V(0.012f, -0.046f, 0.135f), 0.017f, 0.015f, 0.016f);
        // Split through the chin.
        if (isTorn) v.CarveLimb(V(0.004f, -0.01f, 0.17f), V(-0.002f, -0.075f, 0.14f), 0.0085f, 0.013f, 0.003f).CarveLimb(V(0f, -0.07f, 0.15f), V(0f, -0.06f, 0.08f), 0.012f, 0.005f, 0.003f);
        v.Dress(s, Skin, 0.0175f);
        s.Stain(0, "#1d0b0a", 0.75f, V(0f, -0.01f, 0.13f), V(0.1f, 0.022f, 0.06f));
        if (isTorn)
        {
            s.Stain(0, "#2a0405", 0.97f, V(0f, -0.04f, 0.14f), V(0.06f, 0.045f, 0.06f));
            s.Stain(0, "#4d0c0d", 0.95f, V(0.001f, -0.045f, 0.145f), V(0.018f, 0.045f, 0.035f));
            // Two ends of bone, threads between them, and what drips from it.
            foreach (float side in Sides) new Volume().Limb(V(side * 0.022f, -0.043f, 0.132f), V(side * 0.0075f, -0.041f + side * 0.003f, 0.141f), 0.0065f, 0.0045f).Dress(s, Bone, 0.011f);
            for (int i = 0; i < 4; i++)
            {
                float y = -0.026f - i * 0.011f;
                s.Tube(i % 2 == 0 ? Meat : Slime, new[] { V(-0.013f, y, 0.142f - i * 0.004f), V(0.001f, y - 0.005f, 0.145f - i * 0.004f), V(0.014f, y + 0.002f, 0.142f - i * 0.004f) }, t => 0.0012f + 0.0022f * Mathf.Abs(t * 2f - 1f), 4);
            }
            for (int i = 0; i < 7; i++) Hangs(s, V(-0.048f + i * 0.016f, -0.05f + 0.01f * Mathf.Abs(i - 3f) / 3f, 0.135f - 0.006f * Mathf.Abs(i - 3f)), 0.018f + 0.013f * (i * 5 % 4), 0.0021f + 0.0005f * (i % 3));
        }
        s.Move(0, JawJoint, Quaternion.identity, 1f);
        return s;
    }

    // A thread with a drop at its end.
    static void Hangs(Sculpt s, Vector3 from, float length, float thick) =>
        s.Tube(Clot, new[] { from + Vector3.up * 0.006f, from, from + V(0.0008f, -length * 0.55f, 0f), from + V(0f, -length * 0.85f, 0f), from + V(0f, -length, 0f) }, t => t < 0.6f ? Mathf.Lerp(thick * 1.7f, thick * 0.5f, t / 0.6f) : Mathf.Lerp(thick * 0.5f, thick * 1.5f, (t - 0.6f) / 0.4f), 5);

    static void Teeth(Sculpt s, int count, bool isUpper, int seed)
    {
        var random = new System.Random(seed);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var gum = new Vector3[25];
        for (int i = 0; i < gum.Length; i++)
        {
            float u = i / 12f - 1f;
            gum[i] = Lip(u, isUpper ? 0.004f : -Open(u) - 0.001f, 0.004f);
        }
        s.Tube(Gum, gum, _ => 0.0056f, 5);
        // Long and thin, no two the same; some are gone and some broke off.
        for (int i = 0; i < count; i++)
        {
            float u = ((i + Some(0.25f, 0.75f)) / count * 2f - 1f) * 0.95f, way = isUpper ? -1f : 1f, kind = Some(0f, 1f), thick = Some(0.0036f, 0.006f);
            if (kind < 0.08f) continue;
            bool isBroken = kind < 0.24f;
            float length = Mathf.Max(0.011f, Open(u) * (isBroken ? 0.3f : Some(0.55f, 1.05f)));
            Vector3 root = Lip(u, isUpper ? 0.002f : -Open(u), 0.005f), outward = Vector3.ProjectOnPlane(root, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, outward);
            Vector3 tip = root + Vector3.up * (way * length) + aside * Some(-0.009f, 0.009f) + outward * (isUpper ? Some(0.001f, 0.007f) : Some(-0.006f, 0.001f));
            s.Tube(Tooth.Times(Some(0.45f, 1.05f)), new[] { root, Vector3.Lerp(root, tip, 0.5f) + aside * Some(-0.002f, 0.002f), tip }, t => Mathf.Lerp(thick, isBroken ? thick * 0.7f : 0.0011f, t * t), 5);
        }
    }

    static Sculpt Forearm(bool isBare)
    {
        var s = new Sculpt();
        var v = new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.02f, 0.0135f).Ball(V(0f, -0.08f, 0f), V(0.022f, 0.07f, 0.023f)).Ball(V(0.006f, -Lower + 0.012f, -0.008f), Vector3.one * 0.013f, 0.008f)
            .Crease(0.004f, -0.0025f, V(0.006f, -0.16f, 0.014f), V(0.004f, -0.34f, 0.012f)).Crease(0.004f, -0.0025f, V(-0.006f, -0.18f, 0.013f), V(-0.005f, -0.34f, 0.01f));
        // A sleeve of skin that ends below the elbow, and one of it left at the wrist.
        if (isBare) v.CarveLimb(V(0.006f, -0.135f, 0.004f), V(0f, -0.29f, 0f), 0.032f, 0.03f, 0.006f);
        v.Dress(s, Skin, 0.0115f);
        // Burnt black up to the elbow.
        s.Shade(0, (p, _, c) => Color.Lerp(c, Burnt.Color, 0.92f * Mathf.InverseLerp(-0.12f, -0.3f, p.y)));
        if (!isBare) return s;
        s.Stain(0, "#3a0607", 1f, V(0f, -0.12f, 0f), V(0.04f, 0.04f, 0.04f));
        s.Stain(0, "#3a0607", 1f, V(0f, -0.31f, 0f), V(0.03f, 0.03f, 0.03f));
        // Two bones, the strings along them, and what is left of the meat.
        new Volume().Limb(V(0.004f, -0.05f, -0.008f), V(0.003f, -0.33f, -0.0075f), 0.0075f, 0.0055f).Dress(s, Bone, 0.0115f);
        new Volume().Limb(V(-0.004f, -0.05f, 0.009f), V(-0.003f, -0.33f, 0.0075f), 0.006f, 0.0068f).Dress(s, Bone, 0.0115f);
        new Volume().Ball(V(0.004f, -0.115f, 0.002f), V(0.015f, 0.05f, 0.0155f)).Limb(V(0.004f, -0.13f, 0f), V(0.007f, -0.2f, 0.001f), 0.0115f, 0.003f, 0.01f).Dress(s, Meat, 0.0115f);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.3f + 0.4f;
            Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Tube(i == 3 ? Slime : Meat, new[] { aside * 0.012f + Vector3.down * 0.12f, aside * (0.0135f + 0.002f * (i % 2)) + Vector3.down * 0.21f, aside * 0.0105f + Vector3.down * 0.315f }, _ => 0.0021f + 0.0004f * (i % 3), 4);
        }
        for (int i = 0; i < 7; i++)
        {
            // The edge of the sleeve, in rags.
            float a = i * 0.9f;
            Vector3 aside = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), edge = aside * 0.0165f + Vector3.down * 0.105f;
            s.Tube(Skin.Stained("#3a0607", 0.75f), new[] { edge, edge + aside * 0.004f + Vector3.down * 0.016f, edge + aside * 0.006f + Vector3.down * (0.026f + 0.008f * (i * 3 % 4)) }, t => Mathf.Lerp(0.0058f, 0.0012f, t), 4);
        }
        return s;
    }

    // Blood over the back of the hand, between the knuckles, and hanging from it.
    static Sculpt Dripping(float side)
    {
        var s = new Sculpt();
        new Volume().Ball(V(side * 0.0045f, -0.05f, 0.004f), V(0.0115f, 0.027f, 0.024f)).Limb(V(side * 0.006f, -0.03f, -0.006f), V(side * 0.008f, 0.012f, -0.004f), 0.009f, 0.004f).Limb(V(side * 0.005f, -0.06f, 0.012f), V(side * 0.006f, -0.088f, 0.01f), 0.009f, 0.005f).Limb(V(side * 0.005f, -0.06f, -0.01f), V(side * 0.006f, -0.096f, -0.009f), 0.009f, 0.004f).Dress(s, Clot, 0.0105f, 0.4f);
        for (int i = 0; i < 3; i++) Hangs(s, V(side * 0.004f, -0.082f, -0.018f + i * 0.018f), 0.02f + 0.012f * (i * 2 % 3), 0.0024f);
        return s;
    }

    // The palm looks to the other side of him. Fingers and tips turn around z to close, the thumb goes over them.
    const float Finger = 0.085f;

    static Sculpt Palm(float side)
    {
        var s = new Sculpt();
        var v = new Volume().Limb(V(0f, 0.004f, 0f), V(0f, -0.03f, 0f), 0.0135f, 0.012f).Ball(V(side * 0.002f, -0.045f, 0f), V(0.0115f, 0.036f, 0.029f), 0.012f);
        for (int i = 0; i < 4; i++) v.Ball(V(side * 0.003f, -0.075f, FingerAt(i)), V(0.0105f, 0.011f, 0.0095f), 0.006f);
        v.Dress(s, Burnt, 0.0105f);
        return s;
    }

    static float FingerAt(int i) => -0.027f + i * 0.018f;
    static float FingerLong(int i) => i == 0 ? 0.82f : i == 2 ? 1f : 0.94f;

    static Sculpt Fingers()
    {
        var s = new Sculpt();
        for (int i = 0; i < 4; i++) new Volume().Limb(V(0f, 0f, FingerAt(i)), V(0f, -Finger, FingerAt(i) * 1.12f), 0.0082f, 0.0062f).Ball(V(0f, -Finger, FingerAt(i) * 1.12f), Vector3.one * 0.0082f, 0.004f).Dress(s, Burnt, 0.0105f);
        return s;
    }

    static Sculpt Fingertips(float side)
    {
        var s = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            Vector3 root = V(0f, 0f, FingerAt(i) * 1.12f), end = V(0f, -0.062f * FingerLong(i), FingerAt(i) * 1.15f);
            new Volume().Limb(root, end, 0.0066f, 0.0052f).Dress(s, Burnt, 0.0105f);
            s.Tube(Claw, new[] { end, end + V(-side * 0.005f, -0.016f, 0f), end + V(-side * 0.016f, -0.03f, 0f) }, t => Mathf.Lerp(0.0056f, 0.0007f, t), 5);
        }
        return s;
    }

    static Sculpt Thumb(float side)
    {
        var s = new Sculpt();
        Vector3 middle = V(0f, -0.05f, 0f), end = V(-side * 0.012f, -0.088f, 0f);
        new Volume().Limb(Vector3.zero, middle, 0.0105f, 0.0078f).Limb(middle, end, 0.0085f, 0.0058f, 0.004f).Dress(s, Burnt, 0.0105f);
        s.Tube(Claw, new[] { end, end + V(-side * 0.008f, -0.014f, 0f), end + V(-side * 0.02f, -0.024f, 0f) }, t => Mathf.Lerp(0.006f, 0.0008f, t), 5);
        return s;
    }

    static Sculpt Calf()
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Shin, 0f), 0.023f, 0.0135f).Ball(V(0f, -0.075f, -0.012f), V(0.02f, 0.06f, 0.021f)).Crease(0.005f, -0.003f, V(0f, -0.04f, 0.022f), V(0f, -0.21f, 0.014f)).Dress(s, Skin, 0.0125f);
        s.Shade(0, (p, _, c) => Color.Lerp(c, Burnt.Color, 0.9f * Mathf.InverseLerp(-0.06f, -0.2f, p.y)));
        return s;
    }

    static Sculpt Foot()
    {
        var s = new Sculpt();
        var v = new Volume().Ball(Vector3.zero, Vector3.one * 0.0165f).Limb(Vector3.zero, V(0f, -0.022f, -0.028f), 0.0155f, 0.017f, 0.01f);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 toe = V(i * 0.038f, -0.03f, 0.125f - 0.014f * Mathf.Abs(i));
            v.Limb(V(i * 0.006f, -0.01f, 0.005f), toe, 0.016f, 0.0085f, 0.01f);
            s.Tube(Claw, new[] { toe, toe + V(i * 0.004f, 0.003f, 0.015f), toe + V(i * 0.007f, -0.007f, 0.032f) }, t => Mathf.Lerp(0.0072f, 0.0009f, t), 5);
        }
        v.Dress(s, Burnt, 0.018f);
        return s;
    }

    // ---- The portal: stands around its own middle and opens towards +z.

    static GameObject Portal()
    {
        var model = new Model("Minion portal");
        var ring = new Sculpt();
        var random = new System.Random(11);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        const int tears = 23;
        for (int i = 0; i < tears; i++)
        {
            // Every tear is a flap that has been bent outwards, and it still burns along the edge.
            float middle = i * 2f * Mathf.PI / tears + Some(-0.05f, 0.05f), half = Some(0.13f, 0.21f), length = Some(0.09f, 0.19f), lean = Some(-0.25f, 0.25f), up = Some(0.03f, 0.1f);
            Vector3 At(float r, float c, float lift)
            {
                float side = c * 2f - 1f, angle = middle + side * half * (1f - Mathf.Pow(r, 0.8f)) + lean * r * r, away = Edge(angle) + length * r;
                return V(Mathf.Cos(angle) * away, Mathf.Sin(angle) * away, 0.012f + up * Mathf.Sin(r * 2.4f) + lift * (1f - side * side) * (1f - r));
            }
            ring.Sheet(Torn.Times(Some(0.7f, 1.4f)), (r, c) => (At(r, c, 0.02f), Vector3.forward), 6, 7);
            ring.Sheet(Torn.Times(0.5f), (r, c) => (At(r, c, 0.02f) + Vector3.back * 0.006f, Vector3.back), 6, 7);
            var edge = new List<Vector3>();
            for (int k = 0; k <= 5; k++) edge.Add(At(k / 5f, 0f, 0f));
            for (int k = 4; k >= 0; k--) edge.Add(At(k / 5f, 1f, 0f));
            ring.Tube(Ember.Times(Some(0.35f, 1f)), edge, t => 0.0045f * (1.1f - Mathf.Abs(t * 2f - 1f) * 0.4f), 5);
        }
        var lip = new Vector3[73];
        for (int i = 0; i < lip.Length; i++)
        {
            float angle = i * 2f * Mathf.PI / 72f;
            lip[i] = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Edge(angle) + Vector3.forward * 0.012f;
        }
        ring.Tube(Ember, lip, t => 0.009f + 0.004f * Mathf.Sin(t * 62.83f), 6);
        // Threads that did not tear yet.
        for (int i = 0; i < 7; i++)
        {
            float a = Some(0f, 6.28f), b = a + Some(0.5f, 1.1f);
            Vector3 from = V(Mathf.Cos(a), Mathf.Sin(a), 0f) * Edge(a), to = V(Mathf.Cos(b), Mathf.Sin(b), 0f) * Edge(b);
            ring.Tube(Torn, new[] { from + Vector3.forward * 0.02f, (from + to) * 0.47f + Vector3.forward * 0.03f, to + Vector3.forward * 0.02f }, t => Mathf.Lerp(0.004f, 0.011f, Mathf.Abs(t * 2f - 1f)), 5);
        }
        model.Part("Ring", null, Vector3.zero, ring);

        var hole = new Sculpt();
        foreach (float way in Sides)
            hole.Sheet(Deep, (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, away = r * (Edge(angle) + 0.004f);
                return (V(Mathf.Cos(angle) * away, Mathf.Sin(angle) * away, 0.004f * way), Vector3.forward * way);
            }, 17, 97);
        // Black in the middle, and what turns around it glows.
        Color fire = Paint.Of("#c42312").Color, night = Paint.Of("#0a0103").Color;
        hole.Shade(0, (p, _, c) =>
        {
            float away = new Vector2(p.x, p.y).magnitude / 0.45f, angle = Mathf.Atan2(p.y, p.x), arm = 0.5f + 0.5f * Mathf.Sin(angle * 5f + away * 9f), fine = 0.5f + 0.5f * Mathf.Sin(angle * 11f + away * 17f + 1f);
            return Color.Lerp(night, fire, Mathf.Clamp01((away - 0.22f) * 1.2f) * (0.75f * Mathf.Pow(arm, 3f) + 0.25f * Mathf.Pow(fine, 4f)));
        });
        // Living, because it keeps all points of a flat thing: the colours need them.
        model.Living("Hole", null, hole, hole);
        return model.Save();
    }

    static float Edge(float angle) => 0.445f + 0.016f * Mathf.Sin(angle * 3f + 1f) + 0.012f * Mathf.Sin(angle * 7f) + 0.009f * Mathf.Sin(angle * 13f + 2f);

    // ---- The hook, in pieces that HookSetup hangs below each other: every ceiling gets a chain of its own length. The ankle goes in the iron band, up to the sole there is 0.18 m.

    public const string HookPlate = "Hook mount", HookLink = "Hook chain", HookLinks = "Hook chain long", HookEnd = "Hook iron";
    // From the ceiling to where the chain hangs in its eye, how long two links are, how many of those the long piece has, and from the last link to the middle of the band.
    public const float PlateDrop = 0.09f, PairLong = 0.178f, IronLong = 0.47f;
    public const int LongPairs = 6;
    const float LinkHalf = 0.053f, LinkWide = 0.03f, LinkThick = 0.0085f, BowlAt = -0.235f, BowlSize = 0.062f, BandWide = 0.072f, BailWide = 0.08f;

    static readonly Paint Rust = Paint.Of("#43271b", 0.16f, 0.3f).With(Pattern.Metal, "#170c08", 5f), Bare = Paint.Of("#4b4642", 0.42f, 0.6f).With(Pattern.Metal, "#2b1710", 3f), Crust = Paint.Of("#240607", 0.22f);

    // Against the ceiling, which is y = 0, and it hangs down.
    static GameObject HookMount()
    {
        var model = new Model(HookPlate);
        var s = new Sculpt();
        s.Box(Rust.Times(0.8f), V(0f, -0.004f, 0f), V(0.082f, 0.009f, 0.082f), 0.004f, Quaternion.Euler(0f, 7f, 0f), 1);
        foreach (float x in Sides) foreach (float z in Sides) Nail(s, V(x * 0.058f, -0.013f, z * 0.058f), V(x * 0.05f, -1f, z * 0.04f), 0.004f, 1.7f);
        s.Lathe(Rust, Vector3.zero, Vector3.down, 12, new Vector2(0.03f, 0.012f), new Vector2(0.026f, 0.022f), new Vector2(0.013f, 0.03f), new Vector2(0.013f, 0.044f));
        Ironwork.Hoop(s, Rust.Times(1.1f), V(0f, -0.07f, 0f), Vector3.forward, 0.03f, 0.01f, 20, 8);
        s.Stain(0, "#1a0c07", 0.7f, V(0f, -0.09f, 0f), V(0.03f, 0.014f, 0.03f));
        model.Part("Plate", null, Vector3.zero, s);
        return model.Save();
    }

    // Two links after each other, one across the other. The first hangs from y = 0.
    static GameObject HookChain(string name, int pairs)
    {
        var model = new Model(name);
        var s = new Sculpt();
        var random = new System.Random(pairs + 20);
        for (int i = 0; i < pairs * 2; i++)
        {
            float lean = Mathf.Lerp(-9f, 9f, (float)random.NextDouble()), light = Mathf.Lerp(0.65f, 1.25f, (float)random.NextDouble());
            Ironwork.Ring(s, Rust.Times(light), V(0f, -(i + 0.5f) * PairLong / 2f, 0f), Quaternion.Euler(0f, lean, 0f) * (i % 2 == 0 ? Vector3.right : Vector3.forward), Vector3.up, LinkHalf, LinkWide, LinkThick, 14, 6);
        }
        model.Part("Chain", null, Vector3.zero, s);
        return model.Save();
    }

    // A swivel, the hook of a butcher, and hanging in it the iron for one ankle. Toes along +z.
    static GameObject HookIron()
    {
        var model = new Model(HookEnd);
        var s = new Sculpt();
        Ironwork.Hoop(s, Rust, V(0f, -0.018f, 0f), Vector3.right, 0.026f, 0.008f, 18, 7);
        s.Lathe(Rust.Times(0.9f), Vector3.zero, Vector3.up, 14, new Vector2(0f, -0.122f), new Vector2(0.013f, -0.12f), new Vector2(0.017f, -0.113f), new Vector2(0.017f, -0.088f), new Vector2(0.011f, -0.083f), new Vector2(0.011f, -0.074f),
            new Vector2(0.016f, -0.069f), new Vector2(0.016f, -0.053f), new Vector2(0.008f, -0.046f), new Vector2(0f, -0.045f));

        // The bottom of the bowl lies straight below the chain. The point looks up and outwards.
        var hook = new List<Vector3> { V(0f, -0.112f, 0f), V(0f, -0.135f, -0.005f), V(0f, -0.16f, -0.02f), V(0f, -0.19f, -0.042f), V(0f, -0.215f, -0.057f) };
        for (int i = 0; i <= 12; i++) hook.Add(V(0f, BowlAt - Mathf.Sin(i * Mathf.PI / 12f) * BowlSize, -Mathf.Cos(i * Mathf.PI / 12f) * BowlSize));
        hook.AddRange(new[] { V(0f, -0.212f, 0.064f), V(0f, -0.19f, 0.068f), V(0f, -0.168f, 0.076f) });
        int from = s.Count;
        s.Tube(Bare, hook, t => t < 0.7f ? 0.0105f : Mathf.Lerp(0.0105f, 0.0009f, Mathf.Pow((t - 0.7f) / 0.3f, 1.4f)), 9);
        s.Stain(from, "#240607", 0.95f, V(0f, -0.285f, 0.02f), V(0.05f, 0.05f, 0.075f));
        s.Stain(from, "#240607", 0.8f, V(0f, -0.185f, 0.068f), V(0.03f, 0.05f, 0.03f));
        // What dried in the bowl and never fell.
        s.Tube(Crust, new[] { V(0.003f, -0.279f, -0.046f), V(0.004f, -0.297f, -0.022f), V(-0.002f, -0.303f, 0.004f), V(0.003f, -0.294f, 0.029f), V(0f, -0.272f, 0.052f) }, t => 0.0108f + 0.0016f * Mathf.Sin(t * 17f), 8);
        foreach ((float z, float length) in new[] { (-0.012f, 0.018f), (0.008f, 0.031f), (0.024f, 0.013f) })
            s.Tube(Crust, new[] { V(0f, -0.304f, z), V(0.001f, -0.31f - length * 0.5f, z), V(0f, -0.31f - length, z) }, t => Mathf.Lerp(0.0036f, 0.0013f, t), 5);

        // A bow over the foot, and the band around the ankle: two halves on a pin, shut with a bolt.
        from = s.Count;
        var bail = new List<Vector3> { V(-BailWide, -IronLong + 0.012f, 0f) };
        for (int i = 0; i <= 14; i++)
        {
            float angle = Mathf.PI * (1f - i / 14f);
            bail.Add(V(Mathf.Cos(angle) * BailWide, -0.34f + Mathf.Sin(angle) * 0.0605f, 0f));
        }
        bail.Add(V(BailWide, -IronLong + 0.012f, 0f));
        s.Tube(Rust.Times(1.15f), bail, _ => 0.007f, 8);
        s.Lathe(Rust.Times(0.95f), V(0f, -IronLong, 0f), Vector3.up, 28, new Vector2(BandWide - 0.007f, -0.021f), new Vector2(BandWide, -0.021f), new Vector2(BandWide, 0.021f), new Vector2(BandWide - 0.007f, 0.021f), new Vector2(BandWide - 0.007f, -0.021f));
        foreach (float side in Sides)
        {
            Ironwork.Hoop(s, Rust, V(side * BailWide, -IronLong, 0f), Vector3.right, 0.012f, 0.005f, 12, 6);
            Nail(s, V(side * BandWide, -IronLong, 0f), Vector3.right * side, 0.012f, 1.3f);
            s.Box(Rust.Times(0.85f), V(side * 0.009f, -IronLong, BandWide + 0.008f), V(0.005f, 0.019f, 0.013f), 0.003f, null, 1);
        }
        s.Lathe(Rust, V(0f, -IronLong - 0.03f, -BandWide - 0.002f), Vector3.up, 9, new Vector2(0f, 0f), new Vector2(0.007f, 0.001f), new Vector2(0.007f, 0.059f), new Vector2(0f, 0.06f));
        Nail(s, V(0.014f, -IronLong, BandWide + 0.011f), Vector3.right, 0.004f, 1.2f);
        Nail(s, V(-0.014f, -IronLong, BandWide + 0.011f), Vector3.left, 0.004f, 1.2f);
        // It wore the skin off everybody who was in it.
        s.Stain(from, "#240607", 0.9f, V(0.02f, -IronLong - 0.014f, 0.02f), V(0.09f, 0.018f, 0.09f));
        s.Stain(from, "#1d0806", 0.6f, V(-0.05f, -0.4f, 0f), V(0.05f, 0.06f, 0.02f));
        model.Part("Iron", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The cross: planks for on a wall, and ropes that are only there when somebody hangs in them.

    public const string WallCross = "Wall cross";
    const float CrossMiddle = 1.07f, CrossSlope = 0.405f / 0.94f, Front = 0.112f;

    static Vector3 OnCross(float side, float y) => V(side * Mathf.Abs(y - CrossMiddle) * CrossSlope, y, 0f);

    static GameObject Cross()
    {
        var model = new Model(WallCross);
        var s = new Sculpt();
        var random = new System.Random(5);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        // Two short boards on the wall carry it.
        foreach (float y in new[] { 0.42f, 1.72f }) s.Box(Wood.Times(0.6f), V(Some(-0.02f, 0.02f), y, 0.022f), V(0.4f, 0.055f, 0.022f), 0.006f, Quaternion.Euler(0f, 0f, Some(-2f, 2f)), 1);
        foreach (float side in Sides)
        {
            Vector3 foot = V(-side * 0.405f, 0.13f, 0f), top = V(side * 0.405f, 2.01f, 0f), along = (top - foot).normalized, across = Vector3.Cross(along, Vector3.forward);
            Quaternion turn = Quaternion.LookRotation(Vector3.forward, along);
            float front = side < 0f ? 0f : -0.009f;
            for (int k = 0; k < 2; k++)
            {
                Vector3 a = foot + along * Some(0f, 0.05f) + across * ((k - 0.5f) * 0.094f), b = top - along * Some(0f, 0.06f) + across * ((k - 0.5f) * 0.094f);
                float deep = Some(0f, 0.005f);
                int from = s.Count;
                s.Box(Wood.Times(Some(0.8f, 1.15f)), (a + b) / 2f + Vector3.forward * (0.075f + front + deep), V(0.045f, (b - a).magnitude / 2f, 0.031f), 0.007f, turn * Quaternion.Euler(0f, Some(-2f, 2f), Some(-0.25f, 0.25f)), 1);
                // Splintered ends.
                for (int j = 0; j < 5; j++)
                {
                    float at = (j - 2f) * 0.0165f;
                    foreach (bool isTop in new[] { true, false })
                    {
                        Vector3 root = (isTop ? b - along * 0.01f : a + along * 0.01f) + across * at + Vector3.forward * (0.075f + front + Some(-0.012f, 0.012f)), way = isTop ? along : -along;
                        s.Prism(Wood.Times(1.3f), root, new Vector2(0.007f, 0.011f), root + Vector3.up * Some(0.02f, 0.042f), new Vector2(0.001f, 0.003f), Quaternion.FromToRotation(Vector3.up, way));
                    }
                }
            }
            // Cross pieces that hold the two boards of one arm together, each with its nails.
            foreach (float t in new[] { 0.27f, 0.73f })
            {
                Vector3 at = Vector3.Lerp(foot, top, t) + Vector3.forward * (Front + front);
                s.Box(Wood.Times(0.75f), at, V(0.088f, 0.028f, 0.009f), 0.004f, turn * Quaternion.Euler(0f, 0f, Some(-7f, 7f)), 1);
                foreach (float x in new[] { -0.062f, -0.03f, 0.034f, 0.064f }) Nail(s, at + across * x + along * Some(-0.01f, 0.01f) + Vector3.forward * 0.009f, V(Some(-0.3f, 0.3f), Some(-0.3f, 0.3f), 1f), Some(0.004f, 0.014f));
            }
        }
        // Where the arms cross: one iron plate and four bolts.
        s.Box(Iron, V(0f, CrossMiddle, Front + 0.002f), V(0.075f, 0.075f, 0.006f), 0.003f, Quaternion.Euler(0f, 0f, 4f), 1);
        foreach (float x in Sides) foreach (float y in Sides) Nail(s, V(x * 0.05f, CrossMiddle + y * 0.05f, Front + 0.007f), Vector3.forward, 0.006f, 1.6f);

        foreach (float side in Sides)
            foreach (bool isWrist in new[] { true, false })
            {
                string name = (isWrist ? "Wrist" : "Ankle") + (side < 0f ? " L" : " R");
                Vector3 at = OnCross(side, isWrist ? 1.86f : 0.27f) + Vector3.forward * Front, along = V(side * CrossSlope, isWrist ? 1f : -1f, 0f).normalized, across = Vector3.Cross(along, Vector3.forward);
                s.Stain(0, "#1d0806", 0.7f, at + Vector3.down * 0.07f, V(0.075f, 0.17f, 0.05f));
                foreach (float x in Sides)
                {
                    // A staple in the wood and a ring that hangs in it.
                    Vector3 eye = at + across * (x * 0.066f);
                    s.Tube(Iron, 0.006f, 6, eye + along * 0.018f - Vector3.forward * 0.02f, eye + along * 0.016f + Vector3.forward * 0.02f, eye + Vector3.forward * 0.03f, eye - along * 0.016f + Vector3.forward * 0.02f, eye - along * 0.018f - Vector3.forward * 0.02f);
                    s.Tube(Iron, Circle(eye + V(0f, -0.026f, 0.022f), V(x * 0.034f, 0f, 0.008f), V(0f, 0.034f, 0.006f)), _ => 0.0062f, 7);
                }
                Transform place = model.Joint(name, null, at + Vector3.forward * 0.045f, Quaternion.LookRotation(Vector3.forward, along));
                var rope = new Sculpt();
                // Around the limb and through both rings. Up is the way the limb goes on.
                for (int k = 0; k < 4; k++) rope.Tube(Rope, Circle(V(0f, (k - 1.5f) * 0.017f, -0.002f), V(0.06f, Some(-0.008f, 0.008f), 0f), V(0f, Some(-0.006f, 0.006f), 0.05f)), _ => 0.0088f, 7);
                foreach (float x in Sides) rope.Tube(Rope, 0.0085f, 7, V(x * 0.05f, 0.012f, 0.02f), V(x * 0.074f, 0f, 0.002f), V(x * 0.07f, -0.012f, -0.03f));
                rope.Box(Rope, V(0.012f, 0f, 0.052f), V(0.017f, 0.022f, 0.012f), 0.01f, Quaternion.Euler(0f, 0f, 24f));
                rope.Tube(Rope, 0.007f, 6, V(0.018f, 0f, 0.056f), V(0.034f, isWrist ? -0.05f : 0.05f, 0.06f), V(0.04f, isWrist ? -0.11f : 0.11f, 0.05f));
                model.Part("Rope " + name.ToLower(), place, Vector3.zero, rope).name = "Rope";
            }
        model.Part("Planks", null, Vector3.zero, s);
        return model.Save();
    }

    static void Nail(Sculpt s, Vector3 at, Vector3 way, float outward, float size = 1f) =>
        s.Lathe(Iron, at, way, 8, new Vector2(0.0035f, -0.01f) * size, new Vector2(0.0035f * size, outward), new Vector2(0.009f * size, outward), new Vector2(0.008f * size, outward + 0.004f * size), new Vector2(0.0001f, outward + 0.0055f * size));

    static Vector3[] Circle(Vector3 middle, Vector3 a, Vector3 b)
    {
        var path = new Vector3[25];
        for (int i = 0; i < path.Length; i++) path[i] = middle + a * Mathf.Cos(i * Mathf.PI / 12f) + b * Mathf.Sin(i * Mathf.PI / 12f);
        return path;
    }
}
