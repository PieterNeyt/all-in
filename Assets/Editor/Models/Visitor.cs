using UnityEngine;

// The night porter: a bellhop of the hotel, much too tall, on bare feet. See NightPorter.
public static class Visitor
{
    const float Body = 0.04f, Fine = 0.018f, Tiny = 0.013f;
    const float Thigh = 0.62f, Shin = 0.62f, Ankle = 0.1f, Torso = 0.66f, Upper = 0.56f, Lower = 0.6f;

    public static readonly Paint Skin = Paint.Of("#86847a", 0.18f).Worn(Pattern.Leather, 0.55f, 5f), Cloth = Paint.Of("#481318", 0.08f).Worn(Pattern.Cloth, 0.45f, 4f), Dark = Paint.Of("#1c181a", 0.08f).Worn(Pattern.Cloth, 0.5f, 4f), Gold = Paint.Of("#80622f", 0.3f, 0.75f),
        Nail = Paint.Of("#2a201a", 0.3f), Hollow = Paint.Of("#120d0c", 0.15f), Glow = Paint.Of("#fff2c8", 0.5f, 0f, 6f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("The Visitor");
        Transform Part(string name, Transform parent, Vector3 at, Sculpt sculpt, Quaternion? turn = null)
        {
            Sculpt.Lighten(name.StartsWith("Hand") ? 15f : 60f, sculpt);
            return model.Part(name, parent, at, sculpt, turn);
        }
        Transform hips = Part("Hips", null, V(0f, Thigh + Shin + Ankle - 0.02f, 0f), Hips());
        Transform chest = Part("Chest", hips, V(0f, 0.1f, 0f), Chest(), Quaternion.Euler(20f, 0f, 0f));
        Transform neck = Part("Neck", chest, V(0f, Torso - 0.02f, 0.01f), Neck(), Quaternion.Euler(28f, 0f, 0f));
        Transform head = model.Joint("Head", neck, V(0f, 0.21f, 0.01f), Quaternion.Euler(-40f, 0f, 9f));
        Head(model, head);
        foreach (float side in new[] { -1f, 1f })
        {
            string which = side < 0f ? " L" : " R";
            Transform upper = Part("Upper arm" + which, chest, V(side * 0.215f, Torso - 0.085f, 0f), UpperArm(), Quaternion.Euler(-30f, 0f, side * 13f));
            Transform lower = Part("Lower arm" + which, upper, V(0f, -Upper, 0f), LowerArm(), Quaternion.Euler(-24f, 0f, side * -9f));
            Part("Hand" + which, lower, V(0f, -Lower, 0f), Hand(side), Quaternion.Euler(12f, side * -50f, 0f));
            Transform leg = Part("Upper leg" + which, hips, V(side * 0.1f, -0.02f, 0f), UpperLeg(), Quaternion.Euler(-9f, side * 8f, side * 3f));
            Transform calf = Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), LowerLeg(), Quaternion.Euler(17f, 0f, side * -3f));
            Part("Foot" + which, calf, V(0f, -Shin, 0f), Foot(side), Quaternion.Euler(-8f, 0f, 0f));
        }
        return model.Save();
    }

    static Sculpt Hips()
    {
        var sculpt = new Sculpt();
        new Volume().Ball(V(0f, 0.04f, 0f), V(0.15f, 0.12f, 0.1f)).Limb(V(-0.09f, -0.03f, 0f), V(0.09f, -0.03f, 0f), 0.072f, 0.072f, 0.05f).Dress(sculpt, Dark, Body);
        return sculpt;
    }

    public static Sculpt Chest()
    {
        var sculpt = new Sculpt();
        var jacket = new Volume()
            .Ball(V(0f, 0.12f, 0f), V(0.128f, 0.2f, 0.09f))
            .Ball(V(0f, Torso * 0.68f, 0f), V(0.178f, 0.2f, 0.112f), 0.1f)
            .Limb(V(-0.19f, Torso - 0.085f, -0.01f), V(0.19f, Torso - 0.085f, -0.01f), 0.068f, 0.068f, 0.06f)
            .Ring(V(0f, -0.045f, 0f), 0.135f, 0.095f, 0.022f, 0.06f, 1.8f)
            .Limb(V(0f, Torso - 0.05f, 0f), V(0f, Torso + 0.01f, 0.01f), 0.075f, 0.062f, 0.03f)
            .Cut(V(0f, -0.075f, 0f), Vector3.down, 0.01f);
        // Tight at the buttons, loose under the arms.
        jacket.Rumple(0.03f, 0.05f, 0.007f, 0.045f, 1f);
        foreach (float side in new[] { -1f, 1f })
            foreach (float y in new[] { 0.2f, 0.32f, 0.43f }) jacket.Crease(0.012f, 0.007f, V(side * 0.05f, y, 0.11f), V(side * 0.15f, y + 0.055f, 0.06f));
        jacket.Crease(0.014f, 0.008f, V(-0.14f, 0.5f, -0.08f), V(-0.02f, 0.36f, -0.11f)).Crease(0.014f, 0.008f, V(0.14f, 0.5f, -0.08f), V(0.02f, 0.36f, -0.11f)).Crease(0.005f, 0.005f, V(0f, 0.6f, -0.12f), V(0f, -0.08f, -0.11f));
        jacket.Dress(sculpt, Cloth, 0.0285f);
        // It has been brushed every evening, but not everything comes out.
        sculpt.Stain(0, "#1b0a0b", 0.6f, V(-0.09f, 0.16f, 0.1f), V(0.05f, 0.07f, 0.06f));
        sculpt.Stain(0, "#1b0a0b", 0.5f, V(0f, -0.06f, 0f), V(0.2f, 0.045f, 0.16f));
        foreach (float side in new[] { -1f, 1f })
        {
            // Two rows of buttons, joined by cords.
            for (int i = 0; i < 5; i++)
            {
                float y = 0.06f + i * 0.095f, x = 0.04f + i * 0.0135f;
                Vector3 at = jacket.Touch(V(side * x, y, 0.6f), Vector3.back), normal = jacket.Normal(at);
                // One of them hangs by its thread.
                if (side > 0f && i == 3) sculpt.Tube(Dark, 0.0011f, 4, at, at + V(0.004f, -0.016f, 0.008f));
                else
                    sculpt.Lathe(Gold, at - normal * 0.003f, normal, 14, new Vector2(0.016f, 0f), new Vector2(0.016f, 0.006f), new Vector2(0.01f, 0.012f), new Vector2(0f, 0.014f));
                if (side > 0f) continue;
                var cord = new Vector3[7];
                for (int k = 0; k < cord.Length; k++) cord[k] = jacket.Touch(V(Mathf.Lerp(-x, x, k / 6f), y - Mathf.Sin(k / 6f * Mathf.PI) * 0.008f, 0.6f), Vector3.back);
                sculpt.Tube(Gold, cord, _ => 0.005f, 6);
            }
            // Fringed shoulder pieces.
            Vector3 top = V(side * 0.2f, Torso - 0.018f, -0.01f);
            new Volume().Ball(top, V(0.07f, 0.018f, 0.062f), 0.01f, Quaternion.Euler(0f, 0f, side * -14f)).Dress(sculpt, Gold, Fine);
            for (int i = 0; i < 9; i++)
            {
                float angle = Mathf.Lerp(-80f, 80f, i / 8f) * Mathf.Deg2Rad;
                Vector3 root = top + V(side * Mathf.Cos(angle) * 0.066f, -0.016f, Mathf.Sin(angle) * 0.06f);
                sculpt.Tube(Gold, 0.006f, 6, root, root + V(side * 0.01f, i == 6 ? -0.02f : -0.048f, 0f));
            }
        }
        new Volume().Ring(V(0f, Torso + 0.005f, 0.008f), 0.062f, 0.06f, 0.012f, 0.01f, 2.6f).Skin(sculpt, Gold, Fine);
        return sculpt;
    }

    static Sculpt Neck()
    {
        var sculpt = new Sculpt();
        var neck = new Volume().Limb(V(0f, -0.06f, 0f), V(0f, 0.22f, 0f), 0.046f, 0.04f);
        foreach (float side in new[] { -1f, 1f }) neck.Limb(V(side * 0.016f, -0.04f, 0.034f), V(side * 0.034f, 0.2f, 0.012f), 0.012f, 0.01f, 0.012f);
        for (int i = 0; i < 5; i++) neck.Ball(V(0f, 0.01f + i * 0.045f, -0.042f), Vector3.one * 0.014f, 0.012f);
        neck.Ball(V(0f, 0.09f, 0.042f), V(0.013f, 0.02f, 0.012f), 0.012f).Dress(sculpt, Skin, Fine);
        return sculpt;
    }

    static void Head(Model model, Transform joint)
    {
        var head = new Volume()
            .Ball(V(0f, 0.235f, 0f), V(0.112f, 0.13f, 0.128f))
            .Ball(V(0f, 0.09f, 0.03f), V(0.104f, 0.115f, 0.1f), 0.06f)
            .Ball(V(0f, -0.005f, 0.05f), V(0.05f, 0.032f, 0.05f), 0.05f);
        foreach (float side in new[] { -1f, 1f })
        {
            head.Ball(V(side * 0.082f, 0.165f, 0.07f), V(0.034f, 0.024f, 0.038f), 0.02f);
            head.CarveBall(V(side * 0.046f, 0.212f, 0.125f), V(0.035f, 0.032f, 0.04f), 0.016f, Quaternion.Euler(0f, 0f, side * 14f));
            head.CarveBall(V(side * 0.118f, 0.25f, 0.045f), V(0.02f, 0.05f, 0.04f), 0.04f);
            head.Ball(V(side * 0.115f, 0.17f, -0.01f), V(0.013f, 0.05f, 0.026f), 0.012f, Quaternion.Euler(0f, side * 25f, side * -12f));
        }
        // No nose left, only the holes.
        head.Limb(V(0f, 0.2f, 0.118f), V(0f, 0.172f, 0.127f), 0.01f, 0.013f, 0.016f);
        foreach (float side in new[] { -1f, 1f }) head.CarveLimb(V(side * 0.008f, 0.163f, 0.145f), V(side * 0.005f, 0.178f, 0.14f), 0.0065f, 0.004f, 0.004f);

        var skin = new Sculpt();
        head.Dress(skin, Skin, Fine * 0.8f);
        (Vector3, Vector3) Face(float x, float y)
        {
            // Around the jaw instead of straight ahead, so the corners reach the ears.
            float angle = x / 0.105f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.4f, y, 0.02f + Mathf.Cos(angle) * 0.4f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        Grin.On(skin, Face, 0.135f, 0.035f, 0.085f, 0.095f, 17, "#d8cda0", 3);
        Hat(skin);
        Strap(skin);
        Sculpt.Lighten(12f, skin);
        model.Part("Face", joint, Vector3.zero, skin);

        foreach (float side in new[] { -1f, 1f })
        {
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.029f).Skin(eye, Hollow, Tiny * 1.6f);
            new Volume().Ball(V(0f, 0f, 0.0265f), V(0.0062f, 0.0062f, 0.004f)).Skin(eye, Glow, 0.004f);
            model.Part(side < 0f ? "Eye L" : "Eye R", joint, V(side * 0.044f, 0.21f, 0.082f), eye);
        }
    }

    public static void Hat(Sculpt sculpt)
    {
        Quaternion turn = Quaternion.Euler(-6f, 0f, -13f);
        Vector3 foot = V(0.022f, 0.335f, -0.012f), up = turn * Vector3.up;
        sculpt.Lathe(Cloth, foot, up, 28, new Vector2(0f, 0f), new Vector2(0.082f, 0f), new Vector2(0.086f, 0.07f), new Vector2(0.08f, 0.078f), new Vector2(0f, 0.082f));
        sculpt.Lathe(Gold, foot, up, 28, new Vector2(0.082f, 0.004f), new Vector2(0.088f, 0.006f), new Vector2(0.088f, 0.018f), new Vector2(0.082f, 0.02f));
        sculpt.Lathe(Gold, foot + up * 0.08f, up, 12, new Vector2(0.012f, 0f), new Vector2(0.012f, 0.008f), new Vector2(0f, 0.016f));
    }

    static void Strap(Sculpt sculpt)
    {
        foreach (float side in new[] { -1f, 1f })
            sculpt.Tube(Dark, 0.0035f, 6, V(side * 0.09f + 0.022f, 0.34f - side * 0.02f, 0.003f), V(side * 0.128f, 0.25f, 0.02f), V(side * 0.125f, 0.12f, 0.035f), V(side * 0.075f, 0.005f, 0.055f), V(0f, -0.036f, 0.06f));
    }

    static Sculpt UpperArm()
    {
        var sculpt = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.062f, 0.047f).Dress(sculpt, Cloth, Body);
        return sculpt;
    }

    static Sculpt LowerArm()
    {
        var sculpt = new Sculpt();
        // The sleeve ends far too early.
        new Volume().Limb(Vector3.zero, V(0f, -Lower * 0.55f, 0f), 0.047f, 0.05f).Cut(V(0f, -Lower * 0.52f, 0f), Vector3.down, 0.008f).Dress(sculpt, Cloth, Body);
        new Volume().Ring(V(0f, -Lower * 0.5f, 0f), 0.047f, 0.047f, 0.008f, 0.01f, 2.4f).Skin(sculpt, Gold, Fine);
        new Volume().Limb(V(0f, -Lower * 0.3f, 0f), V(0f, -Lower, 0f), 0.034f, 0.026f).Limb(V(0.012f, -Lower * 0.5f, 0.012f), V(0.01f, -Lower * 0.98f, 0.008f), 0.014f, 0.012f, 0.012f).Dress(sculpt, Skin, Fine * 1.2f);
        return sculpt;
    }

    static Sculpt Hand(float side)
    {
        var sculpt = new Sculpt();
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.05f, 0f), 0.026f, 0.03f).Block(V(0f, -0.09f, 0f), V(0.018f, 0.055f, 0.045f), 0.017f, 0.025f);
        void Finger(Vector3 root, Vector3 out1, Vector3 out2, Vector3 out3)
        {
            Vector3 a = root + out1, b = a + out2, c = b + out3;
            hand.Limb(root, a, 0.0125f, 0.0115f, 0.01f).Ball(a, Vector3.one * 0.0145f, 0.006f).Limb(a, b, 0.0105f, 0.0095f, 0.005f).Ball(b, Vector3.one * 0.0125f, 0.006f).Limb(b, c, 0.0095f, 0.007f, 0.004f);
            sculpt.Tube(Nail, new[] { c - out3 * 0.35f, c + out3 * 0.2f, c + out3 * 0.75f + V(-side * 0.006f, 0f, 0f) }, t => Mathf.Lerp(0.0078f, 0.001f, t), 7);
        }
        float[] lengths = { 0.92f, 1.08f, 1f, 0.82f };
        for (int i = 0; i < 4; i++)
        {
            float z = 0.036f - i * 0.024f, spread = (1.5f - i) * 0.018f;
            Finger(V(0f, -0.135f, z), V(-side * 0.006f, -0.095f, spread) * lengths[i], V(-side * 0.03f, -0.075f, spread * 0.6f) * lengths[i], V(-side * 0.038f, -0.045f, 0f) * lengths[i]);
        }
        Finger(V(-side * 0.008f, -0.06f, 0.036f), V(-side * 0.014f, -0.045f, 0.045f), V(-side * 0.02f, -0.06f, 0.018f), V(-side * 0.018f, -0.04f, -0.002f));
        hand.Dress(sculpt, Skin, Fine * 0.85f);
        return sculpt;
    }

    static Sculpt UpperLeg()
    {
        var sculpt = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.077f, 0.054f).Dress(sculpt, Dark, Body);
        foreach (float side in new[] { -1f, 1f }) sculpt.Tube(Gold, 0.004f, 6, V(side * 0.074f, -0.04f, 0f), V(side * 0.052f, -Thigh + 0.02f, 0f));
        return sculpt;
    }

    static Sculpt LowerLeg()
    {
        var sculpt = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Shin * 0.5f, 0f), 0.054f, 0.056f).Cut(V(0f, -Shin * 0.47f, 0f), V(0.25f, -1f, 0.1f), 0.008f).Dress(sculpt, Dark, Body);
        new Volume().Limb(V(0f, -Shin * 0.25f, 0f), V(0f, -Shin, 0f), 0.04f, 0.029f).Limb(V(0f, -Shin * 0.3f, 0.02f), V(0f, -Shin * 0.95f, 0.012f), 0.022f, 0.016f, 0.012f)
            .Limb(V(0f, -Shin * 0.55f, -0.018f), V(0f, -Shin, -0.028f), 0.014f, 0.013f, 0.012f).Dress(sculpt, Skin, Fine * 1.3f);
        return sculpt;
    }

    // Seen from under the bed, so this gets the detail.
    static Sculpt Foot(float side)
    {
        var sculpt = new Sculpt();
        var foot = new Volume()
            .Limb(V(0f, 0.02f, 0f), V(0f, -0.03f, 0.005f), 0.032f, 0.034f)
            .Ball(V(0f, -0.055f, -0.035f), V(0.032f, 0.036f, 0.038f), 0.025f)
            .Limb(V(0f, -0.04f, 0.02f), V(0f, -0.068f, 0.15f), 0.034f, 0.024f, 0.03f);
        foreach (float bump in new[] { -1f, 1f }) foot.Ball(V(bump * 0.033f, -0.01f, -0.002f), V(0.013f, 0.016f, 0.016f), 0.012f);
        for (int i = 0; i < 5; i++)
        {
            // Big toe on the inside, all of them long enough to grip.
            float t = i / 4f, x = -side * Mathf.Lerp(0.034f, -0.04f, t), length = Mathf.Lerp(0.1f, 0.062f, t), thick = Mathf.Lerp(0.0165f, 0.0105f, Mathf.Sqrt(t));
            Vector3 root = V(x, -0.07f, 0.15f - t * 0.02f), direction = V(-side * Mathf.Lerp(0.12f, -0.42f, t), 0f, 1f).normalized;
            Vector3 knuckle = root + direction * length * 0.5f + V(0f, 0.022f, 0f), tip = root + direction * length + V(0f, -0.012f, 0f);
            foot.Limb(V(x * 0.4f, -0.04f, 0.05f), root + V(0f, 0.006f, 0f), 0.012f, thick * 0.8f, 0.014f);
            foot.Limb(root, knuckle, thick, thick * 0.95f, 0.012f).Ball(knuckle, Vector3.one * thick * 1.15f, 0.006f).Limb(knuckle, tip, thick * 0.9f, thick * 0.85f, 0.005f);
            sculpt.Tube(Nail, new[] { tip + V(0f, thick * 0.35f, -0.004f), tip + direction * 0.026f + V(0f, thick * 0.3f, 0f), tip + direction * 0.052f + V(0f, -0.009f, 0f) }, s => Mathf.Lerp(thick * 0.75f, 0.0012f, s), 8);
        }
        foot.Cut(V(0f, -Ankle + 0.006f, 0f), Vector3.down, 0.008f).Dress(sculpt, Skin, Fine * 0.8f);
        return sculpt;
    }
}
