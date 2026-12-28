using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// A guest of the crypt who got up: dried out, two metres of him in a night shirt, with the mask of the house pushed up. How he moves is in VampirePoses, with these measures.
public static class VampireModel
{
    public const string Name = "Crypt vampire", DropName = "Crypt blood drop";
    const float Leg = 0.45f, Arm = 0.345f, HipsHigh = 0.94f;

    static readonly Paint Skin = Paint.Of("#71624e", 0.28f).With(Pattern.Leather, "#33241a", 7f), Pale = Skin.Times(1.12f), Nail = Paint.Of("#2a2018", 0.5f), Tooth = Paint.Of("#b3a273", 0.5f), Gum = Paint.Of("#2a0a0b", 0.8f), Black = Paint.Of("#050202", 0.02f), Eye = Paint.Of("#e9c46a", 0.7f, 0f, 1.25f),
        Shirt = Paint.Of("#6f6857", 0.03f).With(Pattern.Cloth, "#3b362b", 0.9f), Inside = Shirt.Times(0.32f), Mask = Paint.Of("#1c1a2a", 0.08f).With(Pattern.Cloth, "#0c0b14", 2f), Cap = Paint.Of("#5e5648", 0.03f).With(Pattern.Cloth, "#35302a", 2f), Thread = Paint.Of("#7e7460", 0.05f), Hair = Paint.Of("#201a15", 0.2f), Blood = Paint.Of("#4a0708", 0.85f);

    [MenuItem("Hotel/Parts/Vampire")]
    static void MakeAll() => Debug.Log(string.Join("\n", System.Array.ConvertAll(All(), m => Model.Report(m, 40000))));

    public static GameObject[] All() => new[] { Body(), Drop() };

    static GameObject Drop()
    {
        var model = new Model(DropName);
        var s = new Sculpt();
        s.Lathe(Blood, V(0f, 0f, -0.004f), Vector3.forward, 6, H(0f, 0f), H(0.0045f, 0.003f), H(0.004f, 0.006f), H(0f, 0.012f));
        model.Part("Drop", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Body()
    {
        var model = new Model(Name);
        Transform hips = model.Part("Hips", null, V(0f, HipsHigh, 0f), Pelvis());
        Transform chest = model.Part("Chest", hips, V(0f, 0.13f, 0f), Trunk());
        Transform head = model.Part("Head", chest, V(0f, 0.43f, 0.03f), Head());
        model.Part("Jaw", head, V(0f, 0.108f, 0.012f), LowerJaw(), Quaternion.Euler(6f, 0f, 0f));
        model.Part("Tail", head, V(0f, 0.262f, -0.05f), CapTail());
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            model.Part("Eye" + which, head, V(side * 0.0335f, 0.172f, 0.066f), Eyeball());
            Transform upper = model.Part("Upper arm" + which, chest, V(side * 0.168f, 0.33f, -0.005f), UpperArm(side));
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Arm, 0f), LowerArm(side));
            Transform hand = model.Part("Hand" + which, lower, V(0f, -Arm, 0f), Palm(side));
            Transform fingers = model.Part("Fingers" + which, hand, V(0f, -0.088f, 0f), Fingers(side), Quaternion.Euler(0f, 0f, -side * 20f));
            model.Part("Fingertips" + which, fingers, V(0f, -0.05f, 0f), Tips(side), Quaternion.Euler(0f, 0f, -side * 34f));
            model.Part("Thumb" + which, hand, V(-side * 0.006f, -0.022f, 0.028f), Thumb(side), Quaternion.Euler(-34f, 0f, -side * 24f));
            Transform thigh = model.Part("Upper leg" + which, hips, V(side * 0.078f, 0f, 0f), Thigh(side));
            Transform calf = model.Part("Lower leg" + which, thigh, V(0f, -Leg, 0f), Calf(side));
            model.Part("Foot" + which, calf, V(0f, -Leg, 0f), Foot(side));
        }
        // Its points are put by VampireShirt, so their order has to stay.
        Transform skirt = model.Living("Skirt", null, Skirt(), Skirt());
        skirt.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.up, Vector3.one * 3f);
        return model.Save();
    }

    // ---- Cloth

    static Sculpt Skirt()
    {
        var s = new Sculpt();
        foreach (bool isInside in new[] { false, true })
        {
            int first = s.Count;
            for (int r = 0; r < VampireShirt.Rows; r++)
                for (int c = 0; c < VampireShirt.Columns; c++)
                {
                    float angle = c * 2f * Mathf.PI / (VampireShirt.Columns - 1f), f = r / (VampireShirt.Rows - 1f);
                    Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    // The hem is dirty, and so is the back.
                    float light = Mathf.Lerp(1f, 0.5f, f * f) * (0.78f + 0.35f * Needle.Blotch(V(way.x, f, way.z), 6f)) * (0.86f + 0.14f * Mathf.Sin(angle * 9f));
                    s.Add(V(0f, HipsHigh + 0.05f - f * 0.75f, 0f) + way * 0.15f, isInside ? -way : way, (isInside ? Inside : Shirt).Times(light));
                }
            for (int r = 0; r < VampireShirt.Rows - 1; r++)
                for (int c = 0; c < VampireShirt.Columns - 1; c++)
                {
                    int a = first + r * VampireShirt.Columns + c, b = a + VampireShirt.Columns;
                    if (isInside) { s.Exactly(a, b, b + 1); s.Exactly(a, b + 1, a + 1); }
                    else { s.Exactly(a, b + 1, b); s.Exactly(a, a + 1, b + 1); }
                }
        }
        return s;
    }

    static Sculpt Pelvis()
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.02f, 0f), V(0.118f, 0.1f, 0.094f)).Ball(V(0f, 0.1f, 0f), V(0.1f, 0.1f, 0.082f), 0.04f).Rumple(0.07f, 0.06f, 0.006f, 0.05f, 3f).Dress(s, Shirt, 0.02f);
        return s;
    }

    // The shirt hangs on his ribs, and stands open down to the breastbone.
    static Sculpt Trunk()
    {
        var s = new Sculpt();
        var skin = new Volume().Ball(V(0f, 0.2f, 0f), V(0.118f, 0.16f, 0.086f)).Limb(V(0f, 0.31f, -0.012f), V(0f, 0.45f, 0.028f), 0.052f, 0.034f, 0.03f).Limb(V(0f, 0.34f, -0.05f), V(0f, 0.43f, -0.012f), 0.022f, 0.016f, 0.02f);
        foreach (float side in Sides)
        {
            // Collar bones, the two strings of the neck, and a hollow above them.
            skin.Limb(V(side * 0.012f, 0.335f, 0.068f), V(side * 0.13f, 0.35f, 0.02f), 0.0095f, 0.012f, 0.012f).Limb(V(side * 0.011f, 0.335f, 0.066f), V(side * 0.036f, 0.45f, 0.012f), 0.008f, 0.009f, 0.01f).CarveBall(V(side * 0.062f, 0.372f, 0.045f), V(0.034f, 0.018f, 0.026f), 0.012f);
            for (int i = 0; i < 4; i++) skin.Limb(V(side * 0.014f, 0.292f - i * 0.03f, 0.082f), V(side * 0.09f, 0.3f - i * 0.03f, 0.052f), 0.0055f, 0.0065f, 0.008f);
        }
        skin.CarveBall(V(0f, 0.355f, 0.075f), V(0.016f, 0.02f, 0.02f), 0.01f);
        skin.Dress(s, Skin, 0.0125f);
        s.Stain(0, "#241510", 0.6f, V(0f, 0.24f, 0.09f), V(0.03f, 0.08f, 0.03f));

        int cloth = s.Count;
        var shirt = new Volume().Ball(V(0f, 0.19f, -0.004f), V(0.146f, 0.19f, 0.112f)).Ball(V(0f, -0.02f, 0f), V(0.118f, 0.12f, 0.098f), 0.05f).Limb(V(-0.15f, 0.335f, -0.01f), V(0.15f, 0.335f, -0.01f), 0.055f, 0.055f, 0.04f).Ring(V(0f, 0.372f, -0.004f), 0.066f, 0.06f, 0.012f, 0.012f);
        // A slit that was once closed with three buttons, and wide around the neck.
        shirt.CarveBall(V(0f, 0.43f, 0.01f), V(0.062f, 0.075f, 0.056f), 0.008f).CarveLimb(V(0f, 0.4f, 0.13f), V(0f, 0.2f, 0.135f), 0.062f, 0.018f, 0.008f);
        shirt.Drape(0.02f, 0.16f, 0.009f, 11, 2f).Rumple(0.12f, 0.1f, 0.006f, 0.06f, 5f);
        shirt.Dress(s, Shirt, 0.0165f);
        s.Stain(cloth, "#2c2317", 0.6f, V(0f, 0.12f, 0.12f), V(0.09f, 0.13f, 0.05f));
        s.Stain(cloth, "#251d14", 0.7f, V(0.02f, 0.1f, -0.11f), V(0.1f, 0.18f, 0.06f));
        // What once ran down from his mouth, long dry.
        s.Stain(0, "#2b0c0a", 0.75f, V(0.03f, 0.27f, 0.1f), V(0.03f, 0.11f, 0.05f));
        foreach (float y in new[] { 0.165f, 0.115f }) s.Button(Thread, Hair, shirt.Touch(V(0.012f, y, 0.4f), Vector3.back), Vector3.forward, 0.009f);
        return s;
    }

    static Sculpt UpperArm(float side)
    {
        var s = new Sculpt();
        new Volume().Ball(V(0f, 0.005f, 0f), V(0.058f, 0.058f, 0.058f)).Limb(Vector3.zero, V(0f, -Arm, 0f), 0.046f, 0.047f, 0.03f).Rumple(-0.17f, 0.17f, 0.007f, 0.055f, side * 2f).Dress(s, Shirt, 0.0175f);
        s.Stain(0, "#2c2317", 0.5f, V(0f, -Arm, 0f), V(0.07f, 0.08f, 0.07f));
        return s;
    }

    // The sleeve ends halfway, wide and torn; below it there is not much left of him.
    static Sculpt LowerArm(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Arm, 0f), 0.024f, 0.0155f).Ball(V(0f, -0.09f, 0f), V(0.024f, 0.08f, 0.026f)).Ball(V(side * 0.009f, -Arm + 0.018f, -0.008f), Vector3.one * 0.012f, 0.008f)
            .Crease(0.005f, -0.0028f, V(-side * 0.006f, -0.16f, 0.02f), V(-side * 0.004f, -Arm + 0.02f, 0.014f)).Crease(0.005f, -0.0028f, V(-side * 0.012f, -0.17f, 0.008f), V(-side * 0.011f, -Arm + 0.02f, 0.006f)).Dress(s, Skin, 0.0115f);
        foreach (bool isInside in new[] { false, true })
            s.Sheet(isInside ? Inside : Shirt.Times(0.9f), (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, torn = 0.035f * Mathf.Abs(Mathf.Sin(angle * 3.5f + side)) + 0.02f * Mathf.Sin(angle * 8f);
                float wide = Mathf.Lerp(0.047f, 0.074f, r) + 0.006f * Mathf.Sin(angle * 6f) * r - (isInside ? 0.004f : 0f);
                // It hangs: more cloth below than above when the arm is out.
                Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                return (way * wide + V(0f, 0.03f - r * (0.19f + torn), 0f), isInside ? -way : (way + Vector3.up * 0.1f).normalized);
            }, 6, 23);
        return s;
    }

    // ---- What is left of him

    static Sculpt Palm(float side)
    {
        var s = new Sculpt();
        // Narrow through the hand: the palm looks inwards, so its width goes along z.
        var v = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.0145f, 0.016f).Block(V(side * 0.002f, -0.055f, 0f), V(0.0115f, 0.036f, 0.036f), 0.01f, 0.018f).Limb(V(0f, -0.01f, 0.01f), V(-side * 0.006f, -0.034f, 0.032f), 0.012f, 0.012f, 0.014f);
        for (int f = 0; f < 4; f++) v.Limb(V(side * 0.009f, -0.018f, 0.007f - f * 0.005f), V(side * 0.0115f, -0.086f, 0.0275f - f * 0.0185f), 0.003f, 0.0058f, 0.005f);
        v.Dress(s, Skin, 0.0095f);
        s.Stain(0, "#2a1c13", 0.6f, V(-side * 0.012f, -0.06f, 0f), V(0.012f, 0.04f, 0.035f));
        return s;
    }

    static readonly float[] Lengths = { 0.92f, 1.06f, 1f, 0.8f };

    static Sculpt Fingers(float side)
    {
        var s = new Sculpt();
        for (int f = 0; f < 4; f++)
        {
            float z = 0.0275f - f * 0.0185f;
            new Volume().Limb(V(0f, 0.006f, z), V(0f, -0.05f, z * 1.08f), 0.0092f, 0.0072f).Ball(V(side * 0.001f, -0.05f, z * 1.08f), V(0.0092f, 0.0095f, 0.009f), 0.005f).Dress(s, Skin, 0.0085f, 0.8f);
        }
        return s;
    }

    static Sculpt Tips(float side)
    {
        var s = new Sculpt();
        for (int f = 0; f < 4; f++)
        {
            float z = (0.0275f - f * 0.0185f) * 1.08f, length = 0.052f * Lengths[f];
            new Volume().Limb(V(0f, 0f, z), V(0f, -length, z * 1.12f), 0.0074f, 0.0058f).Ball(V(side * 0.0008f, -length * 0.45f, z * 1.06f), V(0.0076f, 0.0075f, 0.0078f), 0.004f).Dress(s, Skin, 0.0085f, 0.8f);
            Claw(s, V(side * 0.003f, -length + 0.006f, z * 1.12f), V(0f, -1f, 0f), V(-side, 0f, 0f), 0.05f, 0.0052f);
        }
        return s;
    }

    static Sculpt Thumb(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -0.036f, 0.004f), 0.0115f, 0.0085f).Limb(V(0f, -0.036f, 0.004f), V(-side * 0.004f, -0.068f, 0.004f), 0.0088f, 0.0066f, 0.005f).Dress(s, Skin, 0.0095f, 0.8f);
        Claw(s, V(-side * 0.002f, -0.063f, 0.004f), V(-side * 0.1f, -1f, 0f), V(-side, 0f, 0f), 0.036f, 0.0055f);
        return s;
    }

    static void Claw(Sculpt s, Vector3 root, Vector3 way, Vector3 bends, float length, float wide) =>
        s.Tube(Nail, new[] { root, root + way * (length * 0.45f) + bends * (length * 0.05f), root + way * (length * 0.8f) + bends * (length * 0.2f), root + way * length + bends * (length * 0.36f) }, t => Mathf.Lerp(wide, 0.0008f, t * t), 5);

    static Sculpt Thigh(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Leg, 0f), 0.056f, 0.032f).Ball(V(0f, -Leg, 0.008f), V(0.039f, 0.044f, 0.042f), 0.014f).Dress(s, Skin, 0.019f);
        return s;
    }

    static Sculpt Calf(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Leg, 0f), 0.031f, 0.019f).Ball(V(0f, -0.13f, -0.016f), V(0.028f, 0.1f, 0.026f)).Limb(V(0f, -0.04f, 0.022f), V(0f, -Leg + 0.05f, 0.012f), 0.013f, 0.009f, 0.012f).Ball(V(side * 0.012f, -Leg + 0.006f, 0f), Vector3.one * 0.015f, 0.01f).Ball(V(-side * 0.014f, -Leg + 0.014f, 0.002f), Vector3.one * 0.014f, 0.01f)
            .Crease(0.005f, -0.0025f, V(side * 0.02f, -0.2f, 0.012f), V(side * 0.012f, -0.3f, 0.016f), V(side * 0.004f, -0.38f, 0.018f)).Dress(s, Skin, 0.0145f);
        s.Stain(0, "#271a12", 0.55f, V(0f, -Leg, 0f), V(0.05f, 0.14f, 0.05f));
        return s;
    }

    // Bare, long, with nails that were never cut. The sole lies 0.075 below the ankle.
    static Sculpt Foot(float side)
    {
        const float sole = -0.075f;
        var s = new Sculpt();
        var v = new Volume().Limb(V(0f, 0.012f, 0f), V(0f, -0.03f, 0.005f), 0.021f, 0.027f).Ball(V(0f, -0.048f, -0.026f), V(0.027f, 0.027f, 0.034f)).Limb(V(0f, -0.028f, 0.02f), V(-side * 0.006f, -0.058f, 0.115f), 0.024f, 0.015f, 0.02f).Limb(V(side * 0.012f, -0.058f, 0f), V(side * 0.02f, -0.063f, 0.1f), 0.015f, 0.012f, 0.02f);
        for (int t = 0; t < 5; t++)
        {
            float x = -side * 0.026f + side * t * 0.0135f, z = 0.148f - 0.0085f * t - (t == 0 ? 0.002f : 0f), thick = t == 0 ? 0.011f : 0.0078f;
            v.Limb(V(x * 0.55f, -0.036f, 0.035f), V(x, -0.06f, 0.112f - t * 0.006f), 0.0035f, 0.0048f, 0.006f).Limb(V(x, -0.0635f, 0.108f - t * 0.006f), V(x * 1.06f, sole + thick, z), thick * 0.9f, thick, 0.005f);
        }
        v.Cut(V(0f, sole, 0f), Vector3.down).Dress(s, Skin, 0.0105f);
        s.Stain(0, "#1a120c", 0.75f, V(0f, sole, 0.05f), V(0.06f, 0.02f, 0.14f));
        for (int t = 0; t < 5; t++)
        {
            float x = (-side * 0.026f + side * t * 0.0135f) * 1.06f, z = 0.153f - 0.0085f * t;
            Claw(s, V(x, sole + 0.013f, z), V(0f, -0.12f, 1f), Vector3.down, t == 0 ? 0.03f : 0.024f, t == 0 ? 0.0062f : 0.0044f);
        }
        return s;
    }

    // ---- The head. Its joint is the top of the neck, the face looks along +z.

    static readonly Vector3 SkullAt = V(0f, 0.18f, 0f);

    static Volume Skull()
    {
        var v = new Volume().Ball(SkullAt, V(0.076f, 0.098f, 0.093f)).Ball(V(0f, 0.125f, 0.042f), V(0.056f, 0.06f, 0.05f), 0.03f).Limb(V(0f, -0.04f, -0.018f), V(0f, 0.12f, -0.02f), 0.033f, 0.045f, 0.03f);
        // The upper lip is drawn up from the teeth.
        for (int i = 0; i < 8; i++) v.Limb(Lip(i / 4f - 1f, 0.012f), Lip((i + 1) / 4f - 1f, 0.012f), 0.0095f, 0.0095f, 0.012f);
        // A long nose with a hook in it.
        v.Limb(V(0f, 0.19f, 0.083f), V(0f, 0.15f, 0.11f), 0.0085f, 0.0105f, 0.012f).Limb(V(0f, 0.15f, 0.11f), V(0f, 0.127f, 0.108f), 0.0105f, 0.009f, 0.008f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.008f, 0.202f, 0.09f), V(side * 0.058f, 0.21f, 0.066f), 0.0105f, 0.009f, 0.014f);
            v.Limb(V(side * 0.036f, 0.139f, 0.082f), V(side * 0.072f, 0.153f, 0.03f), 0.0115f, 0.0105f, 0.013f);
            v.Ball(V(side * 0.0095f, 0.132f, 0.098f), V(0.0085f, 0.0085f, 0.011f), 0.006f).CarveBall(V(side * 0.0072f, 0.124f, 0.104f), V(0.0042f, 0.006f, 0.007f), 0.003f);
            // Eyes far down in their holes, cheeks and temples fallen in.
            v.CarveBall(V(side * 0.0335f, 0.172f, 0.092f), V(0.0215f, 0.0175f, 0.03f), 0.011f, Quaternion.Euler(0f, 0f, side * -10f));
            v.CarveBall(V(side * 0.066f, 0.108f, 0.056f), V(0.02f, 0.032f, 0.036f), 0.02f).CarveBall(V(side * 0.082f, 0.19f, 0.046f), V(0.018f, 0.03f, 0.03f), 0.016f);
            v.CarveBall(V(side * 0.021f, 0.114f, 0.11f), V(0.005f, 0.014f, 0.01f), 0.006f);
        }
        return v;
    }

    // Along the mouth, u from -1 to 1.
    static Vector3 Lip(float u, float up)
    {
        float angle = u * 62f * Mathf.Deg2Rad;
        return V(Mathf.Sin(angle) * 0.041f, 0.083f + up + 0.004f * u * u, 0.04f + Mathf.Cos(angle) * 0.046f);
    }

    static Sculpt Head()
    {
        var s = new Sculpt();
        Volume v = Skull();
        v.Crease(0.0035f, 0.0022f, V(-0.04f, 0.235f, 0.09f), V(0f, 0.239f, 0.1f), V(0.04f, 0.235f, 0.09f)).Crease(0.0035f, 0.0022f, V(-0.035f, 0.224f, 0.09f), V(0f, 0.227f, 0.1f), V(0.036f, 0.223f, 0.09f)).Crease(0.003f, 0.003f, V(0.007f, 0.2f, 0.1f), V(0.005f, 0.22f, 0.1f)).Crease(0.003f, 0.003f, V(-0.007f, 0.2f, 0.1f), V(-0.005f, 0.22f, 0.1f));
        v.Dress(s, Skin, 0.0105f);
        foreach (float side in Sides)
        {
            s.Stain(0, "#0a0504", 1f, V(side * 0.0335f, 0.172f, 0.076f), V(0.025f, 0.021f, 0.024f));
            s.Stain(0, "#241510", 0.65f, V(side * 0.036f, 0.15f, 0.08f), V(0.026f, 0.016f, 0.03f));
            s.Stain(0, "#2a1a12", 0.6f, V(side * 0.062f, 0.11f, 0.055f), V(0.02f, 0.034f, 0.036f));
            // Ears that go on to a point.
            new Volume().Ball(V(side * 0.08f, 0.16f, -0.004f), V(0.0085f, 0.03f, 0.02f), 0.01f, Quaternion.Euler(-14f, side * 24f, 0f)).Limb(V(side * 0.083f, 0.178f, -0.012f), V(side * 0.1f, 0.226f, -0.036f), 0.0115f, 0.0035f, 0.012f).CarveBall(V(side * 0.09f, 0.168f, 0.004f), V(0.0065f, 0.022f, 0.011f), 0.005f, Quaternion.Euler(-14f, side * 24f, 0f)).Dress(s, Pale, 0.0085f);
        }
        s.Stain(0, "#1d0b0a", 0.8f, V(0f, 0.088f, 0.085f), V(0.05f, 0.012f, 0.04f));
        // Behind the teeth.
        new Volume().Ball(V(0f, 0.082f, 0.036f), V(0.034f, 0.022f, 0.036f)).Skin(s, Black, 0.012f);
        s.Tube(Gum, Enumerable.Range(0, 13).Select(i => Lip(i / 6f - 1f, 0.004f)).ToArray(), _ => 0.0052f, 5);
        for (int i = 0; i < 12; i++)
        {
            float u = (i + 0.5f) / 6f - 1f;
            bool isFang = i == 4 || i == 7;
            // One of the small ones is gone.
            if (i == 9) continue;
            float length = isFang ? 0.031f : 0.0105f + 0.003f * (i * 5 % 3), wide = isFang ? 0.0046f : 0.0036f;
            Vector3 root = Lip(u, 0.002f) + V(0f, 0f, 0.001f);
            s.Tube(Tooth.Times(isFang ? 1.05f : 0.6f + 0.1f * (i % 4)), new[] { root, root + V(0f, -length * 0.5f, 0.0015f), root + V(-Mathf.Sign(u) * (isFang ? 0.0015f : 0f), -length, isFang ? -0.0015f : 0f) }, t => Mathf.Lerp(wide, isFang ? 0.0006f : 0.0024f, t * t), 5);
        }

        // The mask of the house, pushed up on his forehead, with its band.
        s.Sheet(Mask, (r, c) =>
        {
            float a = Mathf.Lerp(-1.7f, 1.7f, c), high = Mathf.Lerp(-0.024f, 0.024f, r) * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(1.5f - Mathf.Abs(a)));
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            // Askew.
            return (SkullAt + V(way.x * 0.079f, 0.056f + high + 0.008f * Mathf.Sin(a), way.z * (0.089f - high * 0.5f)), (way + Vector3.up * 0.5f).normalized);
        }, 5, 17);
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                Vector3 On(int k) { float a = side * (0.25f + 0.13f * k); return SkullAt + V(Mathf.Sin(a) * 0.081f, 0.056f - 0.008f * Mathf.Sin(k / 4f * Mathf.PI) + 0.008f * Mathf.Sin(a), Mathf.Cos(a) * 0.0915f); }
                Lean.Stroke(s, Thread, On(i), On(i + 1), (On(i) - SkullAt).normalized, 0.0022f);
            }
        // The cap on the back of his head, its hem and the hair that comes out below it.
        new Volume().Ball(SkullAt + V(0f, 0.035f, -0.022f), V(0.088f, 0.088f, 0.088f)).Cut(SkullAt + V(0f, 0.05f, 0f), V(0f, -1f, 0.32f)).Rumple(0.26f, 0.06f, 0.004f, 0.03f, 4f).Dress(s, Cap, 0.014f);
        Lean.Cord(s, Cap.Times(1.25f), Enumerable.Range(0, 19).Select(i => { float a = i * Mathf.PI / 9f; float z = Mathf.Cos(a) * 0.092f - 0.022f; return SkullAt + V(Mathf.Sin(a) * 0.09f, 0.052f + z * 0.32f, z); }).ToArray(), _ => 0.0125f, 6);
        var random = new System.Random(6);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < 26; i++)
        {
            float a = Some(1.25f, 5.03f);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), root = SkullAt + V(way.x * 0.078f, 0.012f, way.z * 0.088f), end = root + way * Some(0.004f, 0.02f) + V(0f, -Some(0.06f, 0.17f), -0.01f);
            s.Tube(Hair, Needle.Bow(root, Vector3.Lerp(root, end, 0.5f) + way * 0.014f, end), t => Mathf.Lerp(0.0022f, 0.0005f, t), 4);
        }
        return s;
    }

    static Sculpt LowerJaw()
    {
        // From its own joint, below the ears.
        Vector3 joint = V(0f, -0.108f, -0.012f);
        var s = new Sculpt();
        Vector3 Low(float u, float up) => Lip(u, up) + V(0f, -0.004f, -0.004f);
        var v = new Volume();
        for (int i = 0; i < 8; i++) v.Limb(Low(i / 4f - 1f, -0.012f), Low((i + 1) / 4f - 1f, -0.012f), 0.0085f, 0.0085f, 0.012f);
        v.Limb(V(-0.012f, 0.046f, 0.079f), V(0.012f, 0.046f, 0.079f), 0.0145f, 0.0145f, 0.014f).Ball(V(0f, 0.058f, 0.04f), V(0.035f, 0.013f, 0.04f), 0.014f);
        foreach (float side in Sides) v.Limb(V(side * 0.057f, 0.104f, 0.01f), V(side * 0.045f, 0.066f, 0.03f), 0.012f, 0.0125f, 0.014f).Limb(V(side * 0.045f, 0.066f, 0.03f), V(side * 0.018f, 0.05f, 0.075f), 0.0125f, 0.013f, 0.014f);
        v.Crease(0.004f, 0.004f, V(0f, 0.052f, 0.1f), V(0f, 0.034f, 0.095f)).Dress(s, Skin, 0.0105f);
        s.Stain(0, "#2b0c0a", 0.8f, V(0.008f, 0.052f, 0.09f), V(0.016f, 0.03f, 0.03f));
        s.Stain(0, "#1d0b0a", 0.7f, V(0f, 0.073f, 0.083f), V(0.045f, 0.01f, 0.03f));
        s.Tube(Gum, Enumerable.Range(0, 13).Select(i => Low(i / 6f - 1f, -0.004f)).ToArray(), _ => 0.0045f, 5);
        for (int i = 0; i < 10; i++)
        {
            if (i == 2) continue;
            float u = ((i + 0.5f) / 5f - 1f) * 0.92f, length = i == 3 || i == 6 ? 0.017f : 0.009f + 0.002f * (i * 7 % 3);
            Vector3 root = Low(u, -0.005f);
            s.Tube(Tooth.Times(0.55f + 0.1f * (i % 4)), new[] { root, root + V(0f, length, 0.001f) }, t => Mathf.Lerp(0.0035f, length > 0.015f ? 0.0007f : 0.0022f, t * t), 5);
        }
        new Volume().Limb(V(0f, 0.07f, 0.02f), V(0f, 0.074f, 0.066f), 0.014f, 0.009f).Skin(s, Gum.Times(1.3f), 0.011f);
        s.Move(0, joint, Quaternion.identity, 1f);
        return s;
    }

    static Sculpt CapTail()
    {
        var s = new Sculpt();
        Lean.Cord(s, Cap, new[] { V(0f, -0.02f, 0.01f), V(0f, 0.035f, -0.018f), V(0f, 0.05f, -0.07f), V(0f, 0.02f, -0.12f), V(0f, -0.04f, -0.145f), V(0f, -0.1f, -0.15f) }, t => Mathf.Lerp(0.062f, 0.011f, Mathf.Sqrt(t)), 11);
        new Volume().Ball(V(0f, -0.115f, -0.15f), V(0.021f, 0.025f, 0.021f)).Drape(-0.115f, 0.03f, 0.004f, 9, 1f).Dress(s, Cap.Times(1.3f), 0.009f);
        return s;
    }

    // Around its own middle, because it follows you when the head does not. A pin prick in the middle.
    static Sculpt Eyeball()
    {
        var s = new Sculpt();
        new Volume().Ball(Vector3.zero, Vector3.one * 0.0118f).Skin(s, Eye, 0.0045f);
        s.Shade(0, (p, _, c) => c * (p.z > 0.0112f ? 0.02f : Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(0.1f, 0.9f, p.z / 0.0118f))));
        return s;
    }
}
