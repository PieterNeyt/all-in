using System;
using UnityEngine;

// The heads of the friends: worn leather over a carved shape, sewn shut where it had to be.
public static class PersonHead
{
    const float Fine = 0.0128f, Tiny = 0.0105f, LipHeight = 0.089f;

    static readonly Paint White = Paint.Of("#948a6e", 0.4f), Black = Paint.Of("#070606", 0.55f), Plastic = Paint.Of("#14110f", 0.3f), Throat = Paint.Of("#150607", 0.15f), Tongue = Paint.Of("#5e2a2b", 0.2f),
        Enamel = Paint.Of("#8a7c5c", 0.22f), Tape = Paint.Of("#a39b86", 0.1f), Crack = Paint.Of("#8f9a9c", 0.4f), Thread = Paint.Of("#1b1310", 0.1f), Seam = Paint.Of("#0d0807", 0.05f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static Paint Hide(Person who) => who.Skin.Worn(Pattern.Skin, 0.6f, 7.5f);

    static float EyeRadius(Person who) => 0.029f * who.EyeSize;

    public static Vector3 EyeAt(Person who, float side) => V(side * Mathf.Max(0.045f, EyeRadius(who) + 0.004f), 0.181f, 0.1f - EyeRadius(who) * 0.42f);

    public static void Build(Model model, Transform joint, Person who)
    {
        Volume head = Shape(who);
        Vector3[] seam = SeamOf(head, who), neck = head.Around(V(0f, -0.006f, 0f), 16, -150f, 150f);
        head.Crease(0.005f, 0.0035f, seam).Crease(0.005f, 0.003f, neck);

        var skin = new Sculpt();
        head.Dress(skin, Hide(who), Fine);
        Weather(skin, who);
        foreach (Vector3[] path in new[] { seam, neck }) skin.Line(head, Seam, 0.0035f, path);
        skin.Stitch(head, Thread, 0.0135f, 0.0145f, 3, seam);
        skin.Stitch(head, Thread, 0.017f, 0.014f, 5, neck);
        int jawed = skin.Count;
        TeethOn(skin, head, who);
        foreach (float side in Sides) Brow(skin, head, who, side);
        int browed = skin.Count;
        foreach (float side in Sides) LowerLid(skin, who, side);
        HairOn(skin, head, who);
        if (who.Role == Role.Nerd) GlassesOn(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(LipHeight))), ("Brows", skin.Bent(browed, Model.Brows(0.232f))));
        Sculpt wide = MouthOf(head, who, 1f, 1f);
        model.Living("Mouth", joint, MouthOf(head, who, 0f, 1f), wide, ("Open", wide), ("Round", MouthOf(head, who, 0.35f, 0.5f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            float size = EyeRadius(who);
            Transform eye = model.Joint("Eye" + which, joint, EyeAt(who, side));
            (string iris, float pupil) = who.Role switch { Role.Tourist => ("#434c38", 13f), Role.Belly => ("#4d6470", 15f), Role.Bro => ("#5d6a62", 13f), _ => ("#4a2f1a", 16f) };
            // The nerd's eyes do not agree with each other.
            Sculpt ball = Eye(size, White.Stained("#cbc3aa", 0.5f * who.Rested), Paint.Of(iris, 0.45f), Black, 29f, pupil, Mathf.Lerp(0.85f, 0.4f, who.Rested));
            if (who.Rested > 0f) Glint(ball, size);
            model.Part("Ball", eye, Vector3.zero, ball, Quaternion.Euler(0f, who.Role == Role.Nerd ? side * -8f : side * -3f, 0f));
            // Turning the lid closes the eye.
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * (size + 0.0042f)).Cut(Vector3.zero, Vector3.down).Skin(lid, Hide(who), Tiny * who.EyeSize);
            // Thin skin: darker in the fold, nearly black along the edge.
            lid.Shade(0, (p, _, c) => c * (Mathf.Lerp(0.62f, 0.82f, who.Rested) - 0.4f * Mathf.SmoothStep(1f, 0f, p.y / 0.008f)));
            model.Part("Lid" + which, eye, Vector3.zero, lid, Quaternion.Euler(-who.LidsOpen, 0f, side * (who.Role == Role.Tourist ? 7f : -5f)));
        }
    }

    // The light of a candle in his eye.
    static void Glint(Sculpt eye, float size)
    {
        Vector3 way = V(-0.17f, 0.2f, 1f).normalized;
        eye.Lathe(Paint.Of("#e8d6b4", 0.6f, 0f, 0.35f), way * (size + 0.0012f), way, 8, new Vector2(size * 0.1f, 0f), new Vector2(0f, 0.0008f));
    }

    // A ball with a painted iris. Yellowed, and red where it goes into the head: sore is how much, from 0 to 1.
    public static Sculpt Eye(float size, Paint white, Paint iris, Paint black, float irisWide, float pupil, float sore)
    {
        var eye = new Sculpt();
        Vector2 On(float degrees, float lift) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * (size + lift);
        var ball = new Vector2[13];
        for (int i = 0; i < ball.Length; i++) ball[i] = On(180f - i * 15f, 0f);
        eye.Lathe(white, Vector3.zero, Vector3.forward, 20, ball);
        eye.Shade(0, (p, _, c) => Color.Lerp(c, Paint.Of("#3a1d16").Color, sore * Mathf.SmoothStep(0f, 1f, (Mathf.Acos(Mathf.Clamp(p.z / size, -1f, 1f)) * Mathf.Rad2Deg - 18f) / 48f)));
        int from = eye.Count;
        eye.Lathe(iris, Vector3.zero, Vector3.forward, 22, On(irisWide, 0.0002f), On(irisWide * 0.8f, 0.0008f), On(irisWide * 0.55f, 0.0008f), On(1f, 0.0008f));
        eye.Shade(from, (p, _, c) =>
        {
            float out1 = new Vector2(p.x, p.y).magnitude / (size * Mathf.Sin(irisWide * Mathf.Deg2Rad));
            return c * (out1 > 0.93f ? 0.2f : 0.75f + 0.5f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y, p.x) * 7f)));
        });
        eye.Lathe(black, Vector3.zero, Vector3.forward, 18, On(pupil, 0.0012f), On(pupil * 0.6f, 0.0016f), On(0f, 0.0016f));
        return eye;
    }

    public static Volume Shape(Person who)
    {
        float jaw = who.Role switch { Role.Belly => 1.22f, Role.Bro => 1.24f, Role.Nerd => 0.8f, _ => 0.95f }, neck = who.Role switch { Role.Bro => 0.088f, Role.Belly => 0.075f, Role.Nerd => 0.034f, _ => 0.042f };
        var head = new Volume()
            .Ball(V(0f, 0.185f, -0.002f), V(0.118f, 0.13f, 0.124f))
            .Ball(V(0f, 0.105f, 0.02f), V(0.092f * jaw, 0.075f, 0.092f * Mathf.Lerp(1f, jaw, 0.5f)), 0.05f)
            .Limb(V(0f, -0.045f, -0.005f), V(0f, 0.08f, 0f), neck, neck, 0.03f);
        switch (who.Role)
        {
            case Role.Bro:
                head.Block(V(0f, 0.062f, 0.075f), V(0.062f, 0.026f, 0.03f), 0.022f, 0.03f).CarveBall(V(0f, 0.05f, 0.118f), V(0.004f, 0.02f, 0.012f), 0.008f);
                foreach (float side in Sides) head.Limb(V(side * 0.05f, -0.045f, 0.045f), V(side * 0.075f, 0.075f, 0f), 0.024f, 0.02f, 0.02f);
                break;
            case Role.Belly:
                head.Ball(V(0f, 0.042f, 0.05f), V(0.09f, 0.034f, 0.07f), 0.012f);
                foreach (float side in Sides) head.Ball(V(side * 0.082f, 0.072f, 0.05f), V(0.032f, 0.036f, 0.04f), 0.02f);
                break;
            case Role.Nerd:
                head.Ball(V(0f, 0.02f, 0.032f), V(0.012f, 0.016f, 0.014f), 0.012f).Ball(V(0f, 0.04f, 0.082f), V(0.022f, 0.016f, 0.016f), 0.02f);
                foreach (float side in Sides) head.Limb(V(side * 0.014f, -0.045f, 0.03f), V(side * 0.03f, 0.05f, 0.015f), 0.008f, 0.008f, 0.012f);
                break;
            case Role.Tourist:
                // Round cheeks: the youngest of the four.
                head.Ball(V(0f, 0.044f, 0.082f), V(0.024f, 0.017f, 0.016f), 0.02f);
                foreach (float side in Sides) head.Ball(V(side * 0.062f, 0.096f, 0.062f), V(0.036f, 0.036f, 0.038f), 0.03f);
                break;
        }
        float ears = who.Role == Role.Nerd ? 1.35f : 1f;
        foreach (float side in Sides)
        {
            head.Ball(V(side * 0.066f, 0.125f, 0.075f), V(0.034f, 0.03f, 0.03f) * (who.Role == Role.Belly ? 1.25f : 1f), 0.03f);
            // Ears with a hollow in them.
            Vector3 ear = V(side * (0.121f + (ears - 1f) * 0.022f), 0.158f, -0.006f);
            Quaternion turn = Quaternion.Euler(0f, side * 20f * ears * ears, side * -8f);
            head.Ball(ear, V(0.014f, 0.034f * ears, 0.024f * ears), 0.012f, turn);
            head.CarveBall(ear + turn * V(side * 0.014f, 0.004f, 0.004f), V(0.009f, 0.022f * ears, 0.013f * ears), 0.006f, turn);
            // Sunken eyes under a heavy brow, hollow cheeks.
            float lift = 0.004f * who.Rested, hollow = Mathf.Lerp(0.9f, 0.55f, who.Rested);
            head.Limb(V(side * 0.018f, 0.216f + lift, 0.108f), V(side * 0.078f, 0.213f + lift, 0.078f), 0.012f - 0.5f * lift, 0.01f, 0.024f);
            Vector3 eye = EyeAt(who, side);
            head.CarveBall(V(eye.x, 0.18f, 0.126f + 0.006f * who.Rested), V(0.036f, 0.028f, 0.036f) * Mathf.Lerp(1f, who.EyeSize, 0.8f), 0.014f);
            if (who.Role == Role.Nerd || who.Role == Role.Bro) head.CarveBall(V(side * 0.092f * Mathf.Lerp(1f, jaw, 0.7f), 0.088f, 0.085f), V(0.022f, 0.03f, 0.03f) * hollow, 0.04f);
        }
        // A nose with a bridge, wings and holes.
        float nose = who.Nose;
        float crooked = who.Role == Role.Bro ? 0.006f : who.Role == Role.Nerd ? -0.003f : 0f;
        head.Limb(V(0f, 0.198f, 0.108f), V(crooked, 0.168f, 0.122f), 0.0095f, 0.0105f, 0.014f).Limb(V(crooked, 0.168f, 0.122f), V(0f, 0.142f, 0.129f + 0.004f * nose), 0.0105f, 0.0145f * nose, 0.012f);
        foreach (float side in Sides)
        {
            head.Ball(V(side * 0.0135f * nose, 0.138f, 0.12f), V(0.0085f, 0.0085f, 0.011f) * nose, 0.007f);
            head.CarveBall(V(side * 0.0075f * nose, 0.1335f - 0.004f * (nose - 1f), 0.129f + 0.003f * nose), V(0.0045f, 0.006f, 0.006f) * nose, 0.004f);
        }
        if (who.Role == Role.Nerd || who.Role == Role.Bro) head.CarveBall(V(0f, 0.09f, 0.125f), V(0.036f, 0.018f, 0.02f), 0.012f);

        // What a face gets from worrying. Taken from the shape without creases.
        float old = who.Role switch { Role.Belly => 1.25f, Role.Tourist => 0.4f, _ => 0.75f } * Mathf.Lerp(1f, 0.55f, who.Rested);
        foreach (float side in Sides)
        {
            float outer = who.Role == Role.Belly || who.Role == Role.Bro ? 1.15f : 1f;
            Vector3[] bag = head.Front(side * 0.02f, 0.158f, side * 0.032f, 0.146f, side * 0.05f, 0.141f, side * 0.07f, 0.149f), laugh = head.Front(side * 0.024f, 0.135f, side * 0.038f * outer, 0.118f, side * 0.049f * outer, 0.097f, side * 0.05f * outer, 0.077f);
            head.Crease(0.0055f, 0.004f * old, bag).Crease(0.007f, 0.0055f * old, laugh);
        }
        float worried = who.Role == Role.Tourist ? 0.008f : 0f;
        foreach (float y in new[] { 0.249f, 0.266f })
            head.Crease(0.005f, 0.003f * old, head.Front(-0.06f, y - 0.004f - worried, -0.028f, y + 0.002f, 0f, y - 0.002f + worried, 0.03f, y + 0.003f, 0.058f, y - 0.004f - worried));
        // Between the eyebrows, and under the lip.
        foreach (float side in Sides) head.Crease(0.004f, 0.003f * old, head.Front(side * 0.008f, 0.222f, side * 0.0065f, 0.205f));
        return head.Crease(0.007f, 0.0035f, head.Front(-0.018f, 0.066f, 0f, 0.063f, 0.018f, 0.066f));
    }

    // Each of them was opened somewhere else.
    static Vector3[] SeamOf(Volume head, Person who) => who.Role switch
    {
        // Over the bald skull, from the forehead to the neck.
        Role.Belly => head.Over(V(0.022f, 0.17f, -0.01f), 20, 32f, 200f),
        // Along the jaw.
        Role.Bro => Array.ConvertAll(new[] { V(0f, 0.128f, 0.028f), V(0f, 0.108f, 0.026f), V(0f, 0.088f, 0.03f), V(0f, 0.07f, 0.04f), V(0f, 0.056f, 0.054f) }, p => head.Touch(p + V(0.4f, 0f, 0f), Vector3.left)),
        // From the corner of the mouth to the cheek.
        Role.Tourist => head.Front(-0.034f, 0.098f, -0.045f, 0.103f, -0.056f, 0.11f, -0.066f, 0.12f, -0.075f, 0.133f),
        // From the ear to the chin.
        _ => Array.ConvertAll(new[] { V(0f, 0.107f, 0.02f), V(0f, 0.095f, 0.028f), V(0f, 0.083f, 0.038f), V(0f, 0.071f, 0.05f), V(0f, 0.059f, 0.062f) }, p => head.Touch(p + V(-0.4f, 0f, 0f), Vector3.right)),
    };

    // Colours that a life leaves in a face.
    public static void Weather(Sculpt skin, Person who)
    {
        foreach (float side in Sides)
        {
            Vector3 eye = EyeAt(who, side);
            skin.Stain(0, "#1a0d0e", Mathf.Lerp(0.72f, 0.36f, who.Rested), V(eye.x, 0.176f, 0.115f), V(0.052f, 0.042f, 0.05f));
            skin.Stain(0, "#5a241c", 0.28f, V(side * 0.12f, 0.155f, 0f), V(0.03f, 0.05f, 0.04f));
        }
        skin.Stain(0, "#5f261d", who.Role == Role.Belly ? 0.5f : 0.22f, V(0f, 0.14f, 0.135f), V(0.03f, 0.025f, 0.035f));
        switch (who.Role)
        {
            case Role.Belly:
                // Three days without a razor, and the spots of a bald head.
                skin.Stain(0, "#2f2622", 0.5f, V(0f, 0.062f, 0.07f), V(0.115f, 0.05f, 0.09f));
                foreach (Vector3 spot in new[] { V(-0.05f, 0.295f, 0.04f), V(-0.075f, 0.27f, 0.05f), V(0.07f, 0.28f, -0.01f), V(-0.02f, 0.312f, -0.02f) }) skin.Stain(0, "#5b3a28", 0.6f, spot, V(0.015f, 0.015f, 0.015f));
                break;
            case Role.Bro:
                skin.Stain(0, "#2c1d14", 0.55f, V(0f, 0.058f, 0.08f), V(0.085f, 0.042f, 0.07f));
                break;
            case Role.Tourist:
                skin.Stain(0, "#7a2f22", 0.3f, V(0f, 0.13f, 0.11f), V(0.09f, 0.025f, 0.05f));
                break;
        }
    }

    // What hangs under a tired eye.
    static void LowerLid(Sculpt sculpt, Person who, float side)
    {
        float size = EyeRadius(who);
        int from = sculpt.Count;
        Vector3 eye = EyeAt(who, side);
        float high = who.Role == Role.Tourist ? 0.5f : Mathf.Lerp(0.42f, 0.5f, who.Rested);
        new Volume().Ball(eye, Vector3.one * (size + 0.0038f)).Cut(eye - Vector3.up * size * high, V(side * 0.16f, 1f, 0.12f)).Cut(eye, Vector3.back).Skin(sculpt, Hide(who).Stained("#4a1f1c", Mathf.Lerp(0.35f, 0.15f, who.Rested)), Tiny);
        sculpt.Shade(from, (_, normal, c) => c * (normal.y > 0.6f ? 0.45f : Mathf.Lerp(0.72f, 0.9f, who.Rested)));
    }

    static float Lip(Person who, float u) => LipHeight + who.Smile * 0.018f * (u * u - 0.4f) + who.Role switch { Role.Tourist => 0.0012f * Mathf.Sin(u * 9f), Role.Nerd => 0.0035f * u, Role.Belly => -0.002f * u, _ => 0f };

    // Open 0 is a line, open 1 is a shout. Always built in the same order, so one can turn into the other.
    static Sculpt MouthOf(Volume head, Person who, float open, float width)
    {
        var mouth = new Sculpt();
        // The strong one always shows teeth.
        bool isGrinning = who.Role == Role.Bro;
        if (isGrinning) open = Mathf.Lerp(0.42f, 1f, open);
        float half = (who.Role == Role.Tourist ? 0.03f : 0.038f) * width, deep = open * 0.036f, enamel = Mathf.Min(isGrinning ? 0.0135f : who.Role == Role.Tourist ? 0.0065f : 0.0095f, deep * 0.5f);
        float Gap(float u) => Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);
        Vector3 On(float u, float y, float lift)
        {
            Vector3 point = head.Touch(V(u * half, y, 0.5f), Vector3.back);
            return point + V(0f, 0f, lift);
        }
        float Top(float u) => Lip(who, u) + deep * 0.12f * Gap(u);
        float Low(float u) => Lip(who, u) - deep * 0.88f * Gap(u);
        void Strip(Paint paint, Func<float, float> high, Func<float, float> low, float share, float lift) => mouth.Sheet(paint, (r, c) =>
        {
            float u = (c * 2f - 1f) * share;
            return (On(u, Mathf.Lerp(low(u), high(u), r), lift), Vector3.forward);
        }, 6, 21);
        Strip(Throat, Top, Low, 1f, 0.0025f);
        Strip(Tongue, u => Mathf.Lerp(Low(u), Top(u), 0.36f * Gap(u / 0.72f)), Low, 0.7f, 0.0036f);
        // Teeth, no two alike.
        var random = new System.Random(who.Name.Length + (int)who.Role * 7);
        float Odd() => (float)random.NextDouble();
        int teeth = isGrinning ? 8 : who.Role == Role.Tourist ? 5 : 7;
        foreach (float way in new[] { -1f, 1f })
            for (int i = 0; i < teeth; i++)
            {
                float middle = ((i + 0.5f) / teeth * 2f - 1f) * 0.88f, wide = 0.88f / teeth * (0.84f + 0.14f * Odd()), length = enamel * (way < 0f ? 0.78f + 0.3f * Odd() : 0.45f + 0.3f * Odd()), slant = (Odd() - 0.5f) * 0.05f;
                Paint tooth = Enamel.Times(0.62f + 0.45f * Odd());
                mouth.Sheet(tooth, (r, c) =>
                {
                    float x = c * 2f - 1f, u = middle + x * wide * (1f - 0.12f * r) + slant * r, root = way < 0f ? Top(u) : Low(u);
                    // Rounded at the end.
                    float y = root + way * length * Gap(u) * r * (1f - 0.08f * x * x);
                    return (On(u, y, 0.0044f + 0.0012f * (1f - x * x)), V(x * 0.5f, way * 0.3f * r, 1f).normalized);
                }, 3, 4);
            }
        Paint lips = who.Skin.Stained("#3a1414", 0.55f);
        foreach (bool isTop in new[] { true, false })
        {
            var edge = new Vector3[21];
            for (int i = 0; i < edge.Length; i++)
            {
                float u = i / 10f - 1f;
                edge[i] = On(u, isTop ? Top(u) : Low(u), 0.0015f);
            }
            mouth.Tube(isTop ? lips.Times(0.75f) : lips, edge, t => (isTop ? 0.0044f : 0.0056f) * Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Pow(t * 2f - 1f, 2f))), 6);
        }
        return mouth;
    }

    // What stays in place while the mouth moves.
    public static void TeethOn(Sculpt sculpt, Volume head, Person who)
    {
        Vector3 On(float x, float y) => head.Touch(V(x, y, 0.5f), Vector3.back);
        if (who.Role == Role.Nerd)
        {
            // Two that never fitted. One lost a corner.
            sculpt.Box(Enamel.Times(0.85f), On(-0.0072f, Lip(who, 0f) - 0.006f) + V(0f, -0.001f, 0.0055f), V(0.0062f, 0.0082f, 0.003f), 0.0024f, Quaternion.Euler(-8f, 0f, -5f));
            sculpt.Box(Enamel.Times(0.65f), On(0.0075f, Lip(who, 0f) - 0.005f) + V(0f, 0.0008f, 0.005f), V(0.0056f, 0.0062f, 0.003f), 0.0024f, Quaternion.Euler(-6f, 6f, 8f));
        }
        if (who.Role != Role.Belly) return;
        // Yarn, combed by hand.
        var moustache = new Volume();
        foreach (float side in Sides)
        {
            Vector3 a = On(side * 0.008f, 0.114f), b = On(side * 0.045f, 0.1f), c = On(side * 0.072f, 0.072f + 0.012f * who.Rested);
            moustache.Limb(a, b, 0.0165f, 0.018f, 0.006f).Limb(b, c, 0.018f, 0.006f, 0.008f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 on = i < 4 ? Vector3.Lerp(a, b, i / 4f) : Vector3.Lerp(b, c, (i - 4) / 3f);
                moustache.Crease(0.0032f, 0.0052f, on + V(side * -0.003f, 0.015f, 0.013f), on + V(side * 0.004f, 0f, 0.0175f), on + V(side * 0.01f, -0.016f, 0.012f));
            }
        }
        moustache.Dress(sculpt, who.Hair.Worn(Pattern.Cloth, 0.4f, 2.5f), 0.0092f, 1.2f);
    }

    public static void Brow(Sculpt sculpt, Volume head, Person who, float side)
    {
        // Height and slant towards the nose: frightened goes up, tough goes down.
        (float lift, float slant, float thick) = who.Role switch { Role.Tourist => (0.014f, 0.019f, 0.006f), Role.Bro => (-0.01f, -0.008f, 0.0085f), Role.Nerd => (0.016f, 0.01f, 0.0075f), _ => (0f, 0.009f, 0.0095f) };
        // Nobody who slept keeps them up or down for long.
        (lift, slant) = (Mathf.Lerp(lift, 0.009f, 0.6f * who.Rested), Mathf.Lerp(slant, 0.007f, 0.7f * who.Rested));
        // Short threads, one beside the other.
        const int Hairs = 11;
        for (int i = 0; i < Hairs; i++)
        {
            float t = i / (Hairs - 1f), long1 = thick * (1.5f - 0.6f * t);
            Vector3 middle = head.Touch(V(side * (0.015f + t * 0.056f), 0.22f + lift + slant * (1f - t) + Mathf.Sin(t * Mathf.PI) * 0.005f, 0.5f), Vector3.back), normal = head.Normal(middle), lean = V(side * Mathf.Lerp(0.35f, 1f, t), Mathf.Lerp(0.9f, 0.1f, t) + 0.25f * Mathf.Sin(i * 5f), 0f).normalized * long1;
            sculpt.Tube(who.Hair.Times(0.8f + 0.3f * Mathf.Abs(Mathf.Sin(i * 3f))), new[] { middle - lean + normal * 0.0005f, middle + normal * 0.004f, middle + lean + normal * 0.0015f }, s => Mathf.Lerp(thick * 0.55f, 0.0012f, s), 4);
        }
    }

    public static void HairOn(Sculpt sculpt, Volume head, Person who)
    {
        Vector3 skull = V(0f, 0.185f, -0.002f);
        Paint yarn = who.Hair.Worn(Pattern.Cloth, 0.35f, 1.7f);
        switch (who.Role)
        {
            case Role.Nerd:
            {
                // Tall, square, and older than the haircut.
                var curls = new Volume();
                var random = new System.Random(4);
                const int Many = 150;
                for (int i = 0; i < Many; i++)
                {
                    // Spread evenly over a ball, then keep the face free.
                    float y = 1f - 2f * (i + 0.5f) / Many, around = i * 2.39996f, flat = Mathf.Sqrt(1f - y * y);
                    var direction = V(Mathf.Cos(around) * flat, y, Mathf.Sin(around) * flat);
                    if (direction.y < -0.12f || (direction.z > 0.4f && direction.y < 0.52f) || (direction.z > 0f && direction.y < 0.3f)) continue;
                    curls.Ball(skull + V(direction.x * 0.126f, direction.y * 0.19f, direction.z * 0.126f - 0.005f), Vector3.one * (0.019f + 0.009f * (float)random.NextDouble()), 0.005f);
                }
                curls.Ball(skull + V(0f, 0.09f, -0.01f), V(0.108f, 0.082f, 0.108f), 0.012f).Ball(skull + V(0f, 0.02f, -0.045f), V(0.115f, 0.07f, 0.085f), 0.012f).Dress(sculpt, yarn, 0.0152f, 1.1f);
                break;
            }
            case Role.Belly:
            {
                // Bald, with a wreath and three survivors.
                var wreath = new Volume().Ball(skull + V(0f, -0.02f, -0.012f), V(0.131f, 0.07f, 0.131f)).Fold(p => 0.0045f * (Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9f + p.y * 30f)) - 0.6f));
                wreath.Cut(V(0f, 0.15f, -0.012f), V(0f, 0.3f, 1f)).Cut(V(0f, 0.198f, 0f), V(0f, 1f, 0.2f)).Cut(V(0f, 0.112f, 0f), Vector3.down).Dress(sculpt, yarn, Fine, 1.2f);
                foreach (float x in new[] { -0.014f, 0f, 0.015f })
                    sculpt.Tube(who.Hair, Needle.Bow(V(x, 0.308f, -0.01f), V(x * 2f, 0.362f, -0.002f), V(x * 3.4f + 0.012f, 0.322f, 0.05f)), t => Mathf.Lerp(0.0026f, 0.0011f, t), 5);
                break;
            }
            case Role.Tourist:
            {
                // Pulled back so tight that it hurts.
                float Combed(Vector3 p) => 0.0022f * (0.5f - Needle.Round(Mathf.Atan2(p.x, p.y - 0.17f) * 9f)) * Mathf.Clamp01(new Vector2(p.x, p.y - 0.17f).magnitude / 0.08f);
                new Volume().Ball(skull + V(0f, 0.008f, -0.012f), V(0.126f, 0.136f, 0.127f)).Fold(Combed).CarveBall(V(0f, 0.13f, 0.12f), V(0.108f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.02f, 0.02f), V(0.2f, 0.07f, 0.1f), 0.03f).Dress(sculpt, yarn, 0.0148f);
                new Volume().Ball(skull + V(0f, 0.155f, -0.035f), V(0.056f, 0.05f, 0.056f)).Fold(p => 0.005f * (Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.x, p.z + 0.037f) * 3f + (p.y - 0.34f) * 60f)) - 0.6f)).Dress(sculpt, yarn, Fine);
                new Volume().Ring(Vector3.zero, 0.04f, 0.04f, 0.011f).Fold(p => 0.003f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 12f)).Skin(sculpt, Paint.Of("#274d49", 0.15f).Worn(Pattern.Cloth, 0.4f, 3f), Fine, skull + V(0f, 0.118f, -0.026f), Quaternion.Euler(-12f, 0f, 0f));
                // What came loose today.
                foreach ((float x, float bend) in new[] { (-0.1f, -0.012f), (0.104f, 0.014f), (0.088f, 0.024f), (-0.03f, 0.01f) })
                    sculpt.Tube(who.Hair, Needle.Bow(V(x * 0.85f, 0.285f, 0.03f), V(x * 1.5f, 0.24f, 0.062f), V(x * 1.08f + bend, 0.115f, 0.055f)), t => Mathf.Lerp(0.0024f, 0.0009f, t), 4);
                break;
            }
            case Role.Bro:
            {
                // Business in front, party in the back.
                var mullet = new Volume().Ball(skull + V(0f, 0.02f, -0.008f), V(0.124f, 0.13f, 0.126f)).CarveBall(V(0f, 0.12f, 0.12f), V(0.13f, 0.125f, 0.1f), 0.02f).CarveBall(V(0f, 0.03f, 0.05f), V(0.2f, 0.12f, 0.1f), 0.02f);
                for (int i = 0; i < 9; i++)
                {
                    float x = (i - 4f) * 0.0225f;
                    mullet.Limb(V(x, 0.18f, -0.1f + Mathf.Abs(x) * 0.35f), V(x * 1.25f + 0.006f * Mathf.Sin(i * 4f), 0.004f + Mathf.Abs(x) * 0.2f + 0.018f * Mathf.Sin(i * 7f), -0.118f + Mathf.Abs(x) * 0.3f), 0.026f, 0.009f, 0.008f);
                    mullet.Limb(V(x * 0.8f, 0.3f - Mathf.Abs(x) * 0.3f, 0.06f), V(x * 0.9f, 0.322f - Mathf.Abs(x) * 0.3f + 0.004f * Mathf.Sin(i * 5f), 0.035f), 0.017f, 0.012f, 0.016f);
                }
                mullet.Fold(p => 0.005f * (0.5f - Needle.Round(Mathf.Atan2(p.x, p.z + 0.02f) * 10f + p.y * 9f)) * Mathf.Clamp01(new Vector2(p.x, p.z + 0.02f).magnitude / 0.07f)).Dress(sculpt, yarn, 0.0145f, 1.1f);
                int from = sculpt.Count;
                new Volume().Ring(Vector3.zero, 0.121f, 0.126f, 0.01f, 0.01f, 2.2f).Skin(sculpt, Paint.Of("#294a4c", 0.1f).Worn(Pattern.Cloth, 0.4f, 1.6f), 0.0105f, V(0f, 0.248f, -0.003f), Quaternion.Euler(-10f, 0f, 0f));
                // Sweat has come through it.
                sculpt.Stain(from, "#121d1e", 0.7f, V(0.01f, 0.262f, 0.125f), V(0.075f, 0.02f, 0.05f));
                break;
            }
            default: throw new ArgumentOutOfRangeException(nameof(who));
        }
    }

    public static void GlassesOn(Sculpt sculpt)
    {
        foreach (float side in Sides)
        {
            var rim = new Vector3[25];
            for (int i = 0; i < rim.Length; i++)
            {
                // Rounded squares.
                float angle = i * Mathf.PI / 12f, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                rim[i] = V(side * 0.051f + Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.6f) * 0.043f, 0.181f + Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.6f) * 0.036f, 0.141f);
            }
            sculpt.Tube(Plastic, rim, _ => 0.0064f, 6);
            sculpt.Tube(Plastic, 0.005f, 6, V(side * 0.094f, 0.192f, 0.139f), V(side * 0.122f, 0.19f, 0.08f), V(side * 0.126f, 0.183f, -0.005f), V(side * 0.12f, 0.16f, -0.028f));
        }
        // Held together with tape, wound a few times too often.
        sculpt.Tube(Tape, new[] { V(-0.011f, 0.187f, 0.1415f), V(-0.004f, 0.1885f, 0.142f), V(0.003f, 0.1875f, 0.142f), V(0.0105f, 0.1885f, 0.1415f) }, t => 0.0076f + 0.0007f * Mathf.Sin(t * 14f), 7);
        // One glass has cracked.
        Vector3 hit = V(0.072f, 0.196f, 0.143f);
        foreach (Vector3 end in new[] { V(0.09f, 0.174f, 0.142f), V(0.05f, 0.211f, 0.142f), V(0.058f, 0.168f, 0.142f), V(0.088f, 0.206f, 0.142f) })
            sculpt.Tube(Crack, 0.0006f, 3, hit, Vector3.Lerp(hit, end, 0.5f) + V(0.002f, 0.003f, 0f), end);
    }
}
