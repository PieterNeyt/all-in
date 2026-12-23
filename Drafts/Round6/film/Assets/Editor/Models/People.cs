using System;
using UnityEngine;

public enum Role { Nerd, Belly, Tourist, Bro }

// What makes one friend different from the next.
public class Person
{
    public Role Role;
    public string Name;
    public float Tall = 1f, Wide = 1f, Arms = 1f, Legs = 1f, Head = 1f, Smile, EyeSize = 1f, LidsOpen = 25f, Nose = 1f;
    public Paint Skin, Shirt, Pants, Shoes, Hair;
}

// The friends who check in: four walking clichés. Loose limbs on joints, so an arm can go missing or be added.
public static class People
{
    const float Body = 0.036f, Fine = 0.0155f, Tiny = 0.0105f;

    static readonly Paint White = Paint.Of("#f1ede2", 0.75f), Black = Paint.Of("#0c0a0a", 0.85f), Mouth = Paint.Of("#4a1a1a", 0.35f), Sole = Paint.Of("#d9d4c6", 0.3f),
        Sock = Paint.Of("#f1ede2", 0.1f), Plastic = Paint.Of("#17130f", 0.75f), Steel = Paint.Of("#b5b8ba", 0.85f, 0.95f), Glass = Paint.Of("#1c2c3a", 0.95f);

    public static readonly Person[] Friends =
    {
        new Person
        {
            Role = Role.Nerd, Name = "1 The IT nerd", Tall = 1.2f, Wide = 0.72f, Arms = 0.72f, Legs = 0.74f, Head = 1.2f, Smile = 0.75f, EyeSize = 1.25f, LidsOpen = 38f, Nose = 1.25f,
            Skin = Paint.Of("#5f3722", 0.4f), Shirt = Paint.Of("#e9e6da", 0.12f), Pants = Paint.Of("#8a7a58", 0.12f), Shoes = Paint.Of("#4a2c18", 0.4f), Hair = Paint.Of("#17100d", 0.25f),
        },
        new Person
        {
            Role = Role.Belly, Name = "2 The big one", Tall = 0.86f, Wide = 1.45f, Arms = 1.35f, Legs = 1.3f, Head = 1.14f, Smile = 0.45f, EyeSize = 0.85f, LidsOpen = 12f, Nose = 1.6f,
            Skin = Paint.Of("#ecb396", 0.45f), Shirt = Paint.Of("#2f7f5f", 0.1f), Pants = Paint.Of("#74767c", 0.1f), Shoes = Paint.Of("#c9452f", 0.35f), Hair = Paint.Of("#6b3416", 0.25f),
        },
        new Person
        {
            Role = Role.Tourist, Name = "3 The tiny tourist", Tall = 0.7f, Wide = 0.82f, Arms = 0.8f, Legs = 0.85f, Head = 1.22f, Smile = -0.8f, EyeSize = 1.4f, LidsOpen = 58f, Nose = 0.8f,
            Skin = Paint.Of("#c98a5c", 0.35f), Shirt = Paint.Of("#d8452e", 0.15f).With(Pattern.Flowers, "#f6dc9a", 13f), Pants = Paint.Of("#c4ab7c", 0.12f), Shoes = Paint.Of("#7a4a24", 0.35f), Hair = Paint.Of("#221612", 0.45f),
        },
        new Person
        {
            Role = Role.Bro, Name = "4 The gym bro", Tall = 1.06f, Wide = 1.62f, Arms = 1.75f, Legs = 0.62f, Head = 0.92f, Smile = 0.95f, EyeSize = 0.8f, LidsOpen = 8f, Nose = 1.2f,
            Skin = Paint.Of("#d0854f", 0.62f), Shirt = Paint.Of("#e23a86", 0.2f), Pants = Paint.Of("#23262e", 0.4f), Shoes = Paint.Of("#c8f03a", 0.4f), Hair = Paint.Of("#d9ab4c", 0.35f),
        },
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly float[] Sides = { -1f, 1f };

    public static GameObject Build(Person who)
    {
        var model = new Model(who.Name);
        float thigh = 0.4f * who.Tall, shin = 0.37f * who.Tall, torso = 0.46f * Mathf.Lerp(1f, who.Tall, 0.6f), shoulder = 0.185f * who.Wide, arm = Mathf.Lerp(1f, who.Tall, 0.8f);
        // Muscles, or a belly, push the arms away.
        float spread = who.Role switch { Role.Bro => 27f, Role.Belly => 30f, Role.Nerd => 5f, _ => 12f };

        Transform body = model.Part("Body", null, V(0f, thigh + shin + 0.085f, 0f), Torso(who, torso, shoulder), Quaternion.Euler(who.Role == Role.Nerd ? 5f : 0f, 0f, 0f));
        Transform head = model.Joint("Head", body, V(0f, torso + 0.02f, who.Role == Role.Nerd ? 0.03f : 0.005f), Quaternion.Euler(who.Role == Role.Nerd ? -3f : 0f, 0f, 0f));
        head.localScale = Vector3.one * who.Head;
        HeadParts(model, head, who);
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            Transform upper = model.Part("Upper arm" + which, body, V(side * shoulder, torso - 0.06f, 0f), UpperArm(who, 0.265f * arm), Quaternion.Euler(4f, 0f, side * spread));
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -0.265f * arm, 0f), LowerArm(who, 0.245f * arm), Quaternion.Euler(-18f, 0f, side * -spread * 0.6f));
            Transform hand = model.Part("Hand" + which, lower, V(0f, -0.245f * arm, 0f), Hand(who.Skin, side), Quaternion.Euler(-6f, side * -14f, 0f));
            hand.localScale = Vector3.one * (who.Role == Role.Tourist ? 0.95f : 1.18f);
            // The hand of the suitcase. Gait shows the one or the other. In the film everybody carries.
            if (Model.ForFilm || who.Role == Role.Nerd && side < 0f) model.Part("Fist", hand, Vector3.zero, Fist(who.Skin, side)).gameObject.SetActive(false);
            Transform leg = model.Part("Upper leg" + which, body, V(side * 0.082f * Mathf.Lerp(1f, who.Wide, 0.55f), -0.01f, 0f), UpperLeg(who, thigh), Quaternion.Euler(who.Role == Role.Nerd ? -5f : 0f, side * 9f, side * 2.5f));
            Transform calf = model.Part("Lower leg" + which, leg, V(0f, -thigh, 0f), LowerLeg(who, shin), Quaternion.Euler(1f, 0f, side * -2.5f));
            model.Part("Foot" + which, calf, V(0f, -shin, 0f), Foot(who), Quaternion.Euler(-1f, side * 6f, 0f));
        }
        return model.Save();
    }

    static Sculpt Torso(Person who, float height, float shoulder)
    {
        var sculpt = new Sculpt();
        float wide = who.Wide;
        Vector3 left = V(-shoulder * 0.86f, height - 0.06f, 0f), right = V(shoulder * 0.86f, height - 0.06f, 0f);
        switch (who.Role)
        {
            case Role.Nerd:
            {
                var shirt = new Volume().Ball(V(0f, height * 0.28f, 0.01f), V(0.11f, 0.17f, 0.085f)).Ball(V(0f, height * 0.66f, -0.01f), V(0.12f, 0.16f, 0.085f), 0.07f)
                    .Limb(left, right, 0.05f, 0.05f, 0.07f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.015f, 0.012f), 0.06f, 0.052f, 0.03f);
                shirt.Skin(sculpt, who.Shirt, Body);
                // Trousers up to the ribs, with a belt.
                Trousers(sculpt, who, 0.13f, 0.112f, 0.1f);
                new Volume().Ring(V(0f, 0.135f, 0.004f), 0.108f, 0.09f, 0.015f, 0.01f, 1.4f).Skin(sculpt, Plastic, Fine);
                sculpt.Box(Steel, V(0f, 0.135f, 0.112f), V(0.022f, 0.018f, 0.005f), 0.004f, null, 1);
                Collar(sculpt, shirt, who.Shirt, height);
                // The pocket with every pen that was ever needed.
                Vector3 pocket = shirt.Touch(V(0.058f, height * 0.68f, 0.5f), Vector3.back);
                sculpt.Box(White, pocket + V(0f, 0f, 0.002f), V(0.032f, 0.036f, 0.007f), 0.005f, null, 1);
                string[] inks = { "#c22a20", "#1d49a8", "#151515", "#1f8a4a" };
                for (int i = 0; i < inks.Length; i++) sculpt.Tube(Paint.Of(inks[i], 0.6f), 0.0052f, 7, pocket + V(-0.021f + i * 0.014f, 0.01f, 0.006f), pocket + V(-0.021f + i * 0.014f, 0.052f + 0.008f * (i % 2), 0.007f));
                // Badge on a cord.
                Vector3 badge = shirt.Touch(V(-0.02f, height * 0.42f, 0.5f), Vector3.back) + V(0f, 0f, 0.008f);
                foreach (float side in Sides) Cord(sculpt, shirt, Paint.Of("#2a5ad0", 0.3f), V(side * 0.045f, height + 0.005f, 0f), badge + V(0f, 0.045f, 0f), 0.004f);
                sculpt.Box(White, badge, V(0.03f, 0.042f, 0.003f), 0.003f, null, 1);
                sculpt.Box(Paint.Of("#2a5ad0", 0.4f), badge + V(0f, 0.026f, 0.003f), V(0.026f, 0.01f, 0.002f), 0.001f, null, 1);
                sculpt.Box(Paint.Of("#5f3722", 0.4f), badge + V(-0.01f, -0.006f, 0.003f), V(0.011f, 0.014f, 0.002f), 0.001f, null, 1);
                break;
            }
            case Role.Belly:
            {
                // A jumper that hangs over the belly like a tent. The trousers go up inside it, so there is cloth from every side.
                Volume Jumper() => new Volume().Ball(V(0f, height * 0.36f, 0.07f), V(0.24f, 0.19f, 0.236f)).Ball(V(0f, height * 0.68f, 0f), V(0.218f, 0.165f, 0.142f), 0.07f)
                    .Limb(left, right, 0.066f, 0.066f, 0.07f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.02f, 0.004f), 0.082f, 0.072f, 0.03f).Ring(V(0f, 0.004f, 0.02f), 0.215f, 0.21f, 0.022f, 0.09f, 2.2f);
                Vector3 below = V(0f, -0.012f, 0.03f), slope = V(0f, -1f, 0.06f);
                Volume jumper = Jumper();
                Jumper().Cut(below, slope).Skin(sculpt, who.Shirt, Body);
                var hem = new Vector3[33];
                for (int i = 0; i < hem.Length; i++)
                {
                    // Along the slanted edge itself, a finger above it.
                    float angle = i * 2f * Mathf.PI / (hem.Length - 1);
                    Vector3 outward = V(Mathf.Sin(angle), 0.06f * Mathf.Cos(angle), Mathf.Cos(angle)).normalized;
                    hem[i] = jumper.Touch(below + Vector3.up * 0.012f + outward * 0.6f, -outward);
                }
                sculpt.Tube(who.Shirt.Times(0.72f), hem, _ => 0.0125f, 7);
                new Volume().Ring(V(0f, height + 0.025f, 0.004f), 0.066f, 0.064f, 0.014f, 0.01f, 1.4f).Skin(sculpt, who.Shirt.Times(0.72f), Fine * 1.2f);
                Trousers(sculpt, who, 0.06f, 0.18f, 0.15f);
                break;
            }
            case Role.Tourist:
            {
                var shirt = new Volume().Ball(V(0f, height * 0.3f, 0.012f), V(0.125f, 0.14f, 0.105f)).Ball(V(0f, height * 0.66f, 0f), V(0.125f, 0.13f, 0.09f), 0.07f)
                    .Limb(left, right, 0.05f, 0.05f, 0.06f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.01f, 0f), 0.055f, 0.05f, 0.03f).Ring(V(0f, 0.01f, 0f), 0.122f, 0.1f, 0.018f, 0.05f, 1.4f).Cut(V(0f, -0.005f, 0f), Vector3.down);
                shirt.Skin(sculpt, who.Shirt, Body * 0.85f);
                Trousers(sculpt, who, 0.04f, 0.115f, 0.095f);
                // A neck pillow for a flight of three hours, twice the size of the neck.
                var pillow = new Volume();
                for (int i = 0; i < 12; i++)
                {
                    float a = Mathf.Lerp(28f, 332f, i / 12f) * Mathf.Deg2Rad, b = Mathf.Lerp(28f, 332f, (i + 1) / 12f) * Mathf.Deg2Rad;
                    pillow.Limb(V(Mathf.Sin(a) * 0.1f, height + 0.012f, Mathf.Cos(a) * 0.1f), V(Mathf.Sin(b) * 0.1f, height + 0.012f, Mathf.Cos(b) * 0.1f), 0.05f, 0.05f, 0.01f);
                }
                pillow.Skin(sculpt, Paint.Of("#6f63c0", 0.12f), Body * 0.75f);
                // Camera, heavier than its owner.
                Vector3 camera = shirt.Touch(V(0f, height * 0.36f, 0.5f), Vector3.back) + V(0f, 0f, 0.028f);
                foreach (float side in Sides) Cord(sculpt, shirt, Plastic, V(side * 0.085f, height - 0.035f, 0.06f), camera + V(side * 0.068f, 0.025f, -0.01f), 0.005f);
                sculpt.Box(Plastic, camera, V(0.07f, 0.044f, 0.026f), 0.012f);
                sculpt.Box(Plastic, camera + V(0f, 0.048f, 0f), V(0.025f, 0.014f, 0.02f), 0.007f, null, 1);
                sculpt.Lathe(Plastic, camera + V(0f, -0.002f, 0.02f), Vector3.forward, 20, new Vector2(0.037f, 0f), new Vector2(0.037f, 0.045f), new Vector2(0.042f, 0.047f), new Vector2(0.042f, 0.062f), new Vector2(0.034f, 0.062f), new Vector2(0.034f, 0.05f));
                sculpt.Lathe(Glass, camera + V(0f, -0.002f, 0.074f), Vector3.forward, 20, new Vector2(0.035f, 0f), new Vector2(0.02f, 0.006f), new Vector2(0f, 0.008f));
                sculpt.Box(Paint.Of("#c22a20", 0.5f), camera + V(0.048f, 0.046f, 0f), V(0.009f, 0.004f, 0.009f), 0.003f, null, 1);
                break;
            }
            case Role.Bro:
            {
                Volume Muscles(float grow)
                {
                    var body = new Volume().Ball(V(0f, height * 0.25f, 0f), V(0.128f + grow, 0.17f, 0.092f + grow)).Ball(V(0f, height * 0.72f, -0.012f), V(0.262f + grow, 0.155f + grow, 0.135f + grow), 0.09f);
                    foreach (float side in Sides)
                    {
                        body.Ball(V(side * 0.105f, height * 0.72f, 0.085f), V(0.112f, 0.08f, 0.07f) + Vector3.one * grow, 0.018f, Quaternion.Euler(0f, 0f, side * 8f));
                        body.Limb(V(side * 0.035f, height + 0.035f, -0.015f), V(side * shoulder * 0.8f, height - 0.035f, -0.01f), 0.05f + grow, 0.07f + grow, 0.05f);
                        for (int i = 0; i < 3; i++) body.Ball(V(side * 0.036f, height * (0.44f - i * 0.115f), 0.083f - i * 0.004f), V(0.036f, 0.026f, 0.022f) + Vector3.one * grow * 0.7f, 0.014f);
                    }
                    return body;
                }
                Muscles(0f).Skin(sculpt, who.Skin, Body * 0.85f);
                // A vest that is mostly armhole.
                Volume vest = Muscles(0.007f).CarveBall(V(0f, height + 0.05f, 0.08f), V(0.092f, 0.16f, 0.2f), 0.02f);
                foreach (float side in Sides) vest.CarveBall(V(side * 0.3f, height * 0.74f, 0f), V(0.155f, 0.21f, 0.3f), 0.02f);
                vest.Cut(V(0f, 0.02f, 0f), Vector3.down).Skin(sculpt, who.Shirt, Body * 0.8f);
                Trousers(sculpt, who, 0.05f, 0.13f, 0.1f);
                break;
            }
            default: throw new ArgumentOutOfRangeException(nameof(who));
        }
        return sculpt;
    }

    static void Trousers(Sculpt sculpt, Person who, float waist, float x, float z) => new Volume()
        .Ball(V(0f, 0.02f, 0f), V(x * 1.06f, waist + 0.09f, z * 1.08f)).Limb(V(-x * 0.55f, -0.03f, 0f), V(x * 0.55f, -0.03f, 0f), 0.068f, 0.068f, 0.06f).Cut(V(0f, waist, 0f), Vector3.up).Skin(sculpt, who.Pants, Body);

    static void Cord(Sculpt sculpt, Volume over, Paint paint, Vector3 from, Vector3 to, float thick)
    {
        var path = new Vector3[8];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 straight = Vector3.Lerp(from, to, i / (path.Length - 1f));
            path[i] = i == path.Length - 1 ? to : over.Touch(V(straight.x, straight.y, 0.5f), Vector3.back) + V(0f, 0f, thick);
        }
        sculpt.Tube(paint, path, _ => thick, 6);
    }

    static void Collar(Sculpt sculpt, Volume shirt, Paint paint, float height)
    {
        foreach (float side in Sides)
        {
            Vector3 top = shirt.Touch(V(side * 0.03f, height - 0.012f, 0.5f), Vector3.back), tip = shirt.Touch(V(side * 0.045f, height - 0.066f, 0.5f), Vector3.back), wide = shirt.Touch(V(side * 0.082f, height - 0.036f, 0.5f), Vector3.back);
            new Volume().Limb(top, tip, 0.017f, 0.011f).Limb(tip, wide, 0.011f, 0.012f, 0.02f).Limb(top, wide, 0.017f, 0.012f, 0.03f).Limb(top, V(side * 0.06f, height + 0.014f, -0.005f), 0.018f, 0.014f, 0.01f).Skin(sculpt, paint, Fine);
        }
    }

    static void HeadParts(Model model, Transform joint, Person who)
    {
        float jaw = who.Role switch { Role.Belly => 1.22f, Role.Bro => 1.24f, Role.Nerd => 0.8f, _ => 0.95f }, neck = who.Role switch { Role.Bro => 0.088f, Role.Belly => 0.075f, Role.Nerd => 0.034f, _ => 0.042f };
        var head = new Volume()
            .Ball(V(0f, 0.185f, -0.002f), V(0.118f, 0.13f, 0.124f))
            .Ball(V(0f, 0.105f, 0.02f), V(0.092f * jaw, 0.075f, 0.092f * Mathf.Lerp(1f, jaw, 0.5f)), 0.05f)
            .Limb(V(0f, -0.045f, -0.005f), V(0f, 0.08f, 0f), neck, neck, 0.03f);
        if (who.Role == Role.Bro) head.Block(V(0f, 0.062f, 0.075f), V(0.062f, 0.026f, 0.03f), 0.022f, 0.03f).CarveBall(V(0f, 0.05f, 0.118f), V(0.004f, 0.02f, 0.012f), 0.008f);
        if (who.Role == Role.Belly) head.Ball(V(0f, 0.042f, 0.05f), V(0.09f, 0.034f, 0.07f), 0.012f);
        if (who.Role == Role.Nerd) head.Ball(V(0f, 0.02f, 0.032f), V(0.012f, 0.016f, 0.014f), 0.012f);
        float ears = who.Role == Role.Nerd ? 1.5f : 1f;
        foreach (float side in Sides)
        {
            head.Ball(V(side * 0.066f, 0.125f, 0.075f), V(0.034f, 0.03f, 0.03f) * (who.Role == Role.Belly ? 1.25f : 1f), 0.03f);
            head.Ball(V(side * (0.121f + (ears - 1f) * 0.022f), 0.158f, -0.006f), V(0.014f, 0.034f * ears, 0.024f * ears), 0.012f, Quaternion.Euler(0f, side * 20f * ears * ears, side * -8f));
            head.CarveBall(V(side * 0.046f, 0.18f, 0.128f), V(0.033f, 0.03f, 0.022f) * who.EyeSize, 0.02f);
        }
        head.Limb(V(0f, 0.178f, 0.112f), V(0f, 0.142f, 0.13f + 0.004f * who.Nose), 0.011f, 0.018f * who.Nose, 0.014f);
        if (who.Role == Role.Nerd || who.Role == Role.Bro) head.CarveBall(V(0f, 0.09f, 0.125f), V(0.036f, 0.018f, 0.02f), 0.012f);

        var skin = new Sculpt();
        head.Skin(skin, who.Skin, Fine);
        int jawed = skin.Count;
        TeethOn(skin, head, who);
        foreach (float side in Sides) Brow(skin, head, who, side);
        int browed = skin.Count;
        HairOn(skin, head, who);
        if (who.Role == Role.Nerd) GlassesOn(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(LipHeight))), ("Brows", skin.Bent(browed, Model.Brows(0.232f))));
        Sculpt wide = MouthOf(head, who, 1f, 1f);
        model.Living("Mouth", joint, MouthOf(head, who, 0f, 1f), wide, ("Open", wide), ("Round", MouthOf(head, who, 0.35f, 0.5f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            float size = 0.029f * who.EyeSize;
            Transform eye = model.Joint("Eye" + which, joint, V(side * Mathf.Max(0.045f, size + 0.004f), 0.181f, 0.104f - size * 0.24f));
            var ball = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * size).Skin(ball, White, Tiny * who.EyeSize);
            float pupil = who.Role == Role.Tourist ? 0.0085f : 0.0135f;
            new Volume().Ball(V(0f, 0f, size - 0.0045f), V(pupil, pupil, 0.0065f)).Skin(ball, Black, 0.006f);
            // The nerd's eyes do not agree with each other.
            model.Part("Ball", eye, Vector3.zero, ball, Quaternion.Euler(0f, who.Role == Role.Nerd ? side * -11f : side * -3f, 0f));
            // Turning the lid closes the eye.
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * (size + 0.0035f)).Cut(Vector3.zero, Vector3.down).Skin(lid, who.Skin.Times(0.85f), Tiny * who.EyeSize);
            model.Part("Lid" + which, eye, Vector3.zero, lid, Quaternion.Euler(-who.LidsOpen, 0f, side * -4f));
        }
    }

    const float LipHeight = 0.089f;
    static readonly Paint Throat = Paint.Of("#2a0a0c", 0.4f), Tongue = Paint.Of("#c2555a", 0.55f);

    static float Lip(Person who, float u) => LipHeight + who.Smile * 0.018f * (u * u - 0.4f) + (who.Role == Role.Tourist ? 0.0035f * Mathf.Sin(u * 9f) : 0f);

    // Open 0 is a line, open 1 is a shout. Always built in the same order, so one can turn into the other.
    static Sculpt MouthOf(Volume head, Person who, float open, float width)
    {
        var mouth = new Sculpt();
        // The strong one always shows teeth.
        bool isGrinning = who.Role == Role.Bro;
        if (isGrinning) open = Mathf.Lerp(0.42f, 1f, open);
        float half = (who.Role == Role.Tourist ? 0.03f : 0.038f) * width, deep = open * 0.036f, enamel = Mathf.Min(isGrinning ? 0.015f : 0.01f, deep * 0.5f);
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
        Strip(Tongue, u => Mathf.Lerp(Low(u), Top(u), 0.4f * Gap(u / 0.72f)), Low, 0.7f, 0.0036f);
        Strip(White, Top, u => Top(u) - enamel * Gap(u), 0.9f, 0.0042f);
        foreach (bool isTop in new[] { true, false })
        {
            var edge = new Vector3[21];
            for (int i = 0; i < edge.Length; i++)
            {
                float u = i / 10f - 1f;
                edge[i] = On(u, isTop ? Top(u) : Low(u), 0.002f);
            }
            mouth.Tube(Mouth, edge, t => 0.0045f * Mathf.Sqrt(Mathf.Max(0.12f, 1f - Mathf.Pow(t * 2f - 1f, 2f))), 7);
        }
        return mouth;
    }

    // What stays in place while the mouth moves.
    static void TeethOn(Sculpt sculpt, Volume head, Person who)
    {
        Vector3 On(float x, float y) => head.Touch(V(x, y, 0.5f), Vector3.back);
        if (who.Role == Role.Nerd)
            foreach (float side in Sides) sculpt.Box(White, On(side * 0.0088f, Lip(who, 0f) - 0.008f) + V(0f, -0.002f, 0.0065f), V(0.0082f, 0.0125f, 0.0035f), 0.0032f, Quaternion.Euler(-8f, 0f, side * 3f));
        if (who.Role != Role.Belly) return;
        var moustache = new Volume();
        foreach (float side in Sides)
        {
            Vector3 a = On(side * 0.008f, 0.113f), b = On(side * 0.045f, 0.1f), c = On(side * 0.07f, 0.078f);
            moustache.Limb(a, b, 0.017f, 0.018f, 0.008f).Limb(b, c, 0.018f, 0.007f, 0.008f);
        }
        moustache.Skin(sculpt, who.Hair, Tiny * 1.2f);
    }

    static void Brow(Sculpt sculpt, Volume head, Person who, float side)
    {
        // Height and slant towards the nose: frightened goes up, tough goes down.
        (float lift, float slant, float thick) = who.Role switch { Role.Tourist => (0.022f, 0.02f, 0.006f), Role.Bro => (-0.012f, -0.008f, 0.0095f), Role.Nerd => (0.022f, 0.004f, 0.0085f), _ => (0.004f, 0.006f, 0.009f) };
        var brow = new Vector3[5];
        for (int i = 0; i < brow.Length; i++)
        {
            float t = i / 4f;
            brow[i] = head.Touch(V(side * (0.018f + t * 0.054f), 0.222f + lift + slant * (1f - t) + Mathf.Sin(t * Mathf.PI) * 0.006f, 0.5f), Vector3.back) + V(0f, 0f, 0.002f);
        }
        sculpt.Tube(who.Hair, brow, t => Mathf.Lerp(thick, thick * 0.5f, t), 7);
    }

    static void HairOn(Sculpt sculpt, Volume head, Person who)
    {
        Vector3 skull = V(0f, 0.185f, -0.002f);
        switch (who.Role)
        {
            case Role.Nerd:
            {
                // Tall, square, and older than the haircut.
                var curls = new Volume();
                var random = new System.Random(4);
                for (int i = 0; i < 64; i++)
                {
                    // Spread evenly over a ball, then keep the face free.
                    float y = 1f - 2f * (i + 0.5f) / 64f, around = i * 2.39996f, flat = Mathf.Sqrt(1f - y * y);
                    var direction = V(Mathf.Cos(around) * flat, y, Mathf.Sin(around) * flat);
                    if (direction.y < 0f || (direction.z > 0.4f && direction.y < 0.5f)) continue;
                    curls.Ball(skull + V(direction.x * 0.118f, direction.y * 0.18f, direction.z * 0.118f - 0.005f), Vector3.one * (0.034f + 0.01f * (float)random.NextDouble()), 0.012f);
                }
                curls.Ball(skull + V(0f, 0.09f, -0.01f), V(0.1f, 0.075f, 0.1f), 0.02f).Skin(sculpt, who.Hair, Fine * 1.2f);
                break;
            }
            case Role.Belly:
                // Bald, with a wreath and three survivors.
                new Volume().Ball(skull + V(0f, -0.02f, -0.012f), V(0.13f, 0.07f, 0.13f)).Cut(V(0f, 0f, 0.02f), Vector3.forward).Cut(V(0f, 0.2f, 0f), Vector3.up).Cut(V(0f, 0.115f, 0f), Vector3.down).Skin(sculpt, who.Hair, Fine);
                foreach (float x in new[] { -0.014f, 0f, 0.015f })
                    sculpt.Tube(who.Hair, new[] { V(x, 0.312f, -0.01f), V(x * 2f, 0.345f, 0.005f), V(x * 3f + 0.012f, 0.335f, 0.045f) }, t => Mathf.Lerp(0.0036f, 0.0012f, t), 5);
                break;
            case Role.Tourist:
                new Volume().Ball(skull + V(0f, 0.008f, -0.012f), V(0.127f, 0.137f, 0.128f)).CarveBall(V(0f, 0.13f, 0.12f), V(0.108f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.02f, 0.02f), V(0.2f, 0.07f, 0.1f), 0.03f)
                    .Ball(skull + V(0f, 0.155f, -0.035f), V(0.058f, 0.053f, 0.058f), 0.014f).Skin(sculpt, who.Hair, Fine);
                new Volume().Ring(Vector3.zero, 0.04f, 0.04f, 0.011f).Skin(sculpt, Paint.Of("#2d8f86", 0.4f), Fine, skull + V(0f, 0.118f, -0.026f), Quaternion.Euler(-12f, 0f, 0f));
                break;
            case Role.Bro:
            {
                // Business in front, party in the back.
                var mullet = new Volume().Ball(skull + V(0f, 0.02f, -0.008f), V(0.124f, 0.13f, 0.126f)).CarveBall(V(0f, 0.12f, 0.12f), V(0.13f, 0.125f, 0.1f), 0.02f).CarveBall(V(0f, 0.03f, 0.05f), V(0.2f, 0.12f, 0.1f), 0.02f);
                for (int i = 0; i < 7; i++)
                {
                    float x = (i - 3f) * 0.028f;
                    mullet.Limb(V(x, 0.18f, -0.1f + Mathf.Abs(x) * 0.35f), V(x * 1.25f, 0f + Mathf.Abs(x) * 0.2f, -0.115f + Mathf.Abs(x) * 0.3f), 0.034f, 0.018f, 0.014f);
                    mullet.Limb(V(x * 0.8f, 0.3f - Mathf.Abs(x) * 0.3f, 0.06f), V(x * 0.9f, 0.335f - Mathf.Abs(x) * 0.35f, 0.045f), 0.02f, 0.01f, 0.012f);
                }
                mullet.Skin(sculpt, who.Hair, Fine * 1.1f);
                new Volume().Ring(Vector3.zero, 0.121f, 0.126f, 0.01f, 0.01f, 2.2f).Skin(sculpt, Paint.Of("#2bc7d0", 0.1f), Fine * 0.6f, V(0f, 0.248f, -0.003f), Quaternion.Euler(-10f, 0f, 0f));
                break;
            }
            default: throw new ArgumentOutOfRangeException(nameof(who));
        }
    }

    static void GlassesOn(Sculpt sculpt)
    {
        foreach (float side in Sides)
        {
            var rim = new Vector3[21];
            for (int i = 0; i < rim.Length; i++)
            {
                // Rounded squares.
                float angle = i * Mathf.PI / 10f, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                rim[i] = V(side * 0.052f + Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.6f) * 0.045f, 0.181f + Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 0.6f) * 0.04f, 0.143f);
            }
            sculpt.Tube(Plastic, rim, _ => 0.0078f, 7);
            sculpt.Tube(Plastic, 0.006f, 6, V(side * 0.097f, 0.192f, 0.14f), V(side * 0.124f, 0.19f, 0.08f), V(side * 0.128f, 0.185f, 0f));
        }
        // Held together with tape.
        sculpt.Tube(White, 0.0095f, 8, V(-0.0085f, 0.188f, 0.145f), V(0.0085f, 0.188f, 0.145f));
    }

    static Sculpt UpperArm(Person who, float length)
    {
        var sculpt = new Sculpt();
        float thick = who.Arms;
        switch (who.Role)
        {
            case Role.Belly:
                new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.056f * thick, 0.045f * thick).Skin(sculpt, who.Shirt, Body);
                break;
            case Role.Bro:
                new Volume().Ball(V(0f, 0f, 0f), Vector3.one * 0.092f).Limb(Vector3.zero, V(0f, -length, 0f), 0.06f, 0.05f, 0.03f).Ball(V(0f, -length * 0.55f, 0.022f), V(0.066f, 0.085f, 0.062f), 0.02f).Ball(V(0f, -length * 0.52f, -0.028f), V(0.06f, 0.09f, 0.052f), 0.02f)
                    .Skin(sculpt, who.Skin, Body * 0.8f);
                break;
            default:
                // Sleeves that are too wide for what is in them.
                new Volume().Limb(Vector3.zero, V(0f, -length * 0.62f, 0f), 0.056f * Mathf.Lerp(1f, thick, 0.6f), 0.066f * Mathf.Lerp(1f, thick, 0.4f)).Cut(V(0f, -length * 0.56f, 0f), Vector3.down).Skin(sculpt, who.Shirt, Body * 0.8f);
                new Volume().Limb(V(0f, -length * 0.35f, 0f), V(0f, -length, 0f), 0.042f * thick, 0.037f * thick).Skin(sculpt, who.Skin, Body * 0.65f);
                break;
        }
        return sculpt;
    }

    static Sculpt LowerArm(Person who, float length)
    {
        var sculpt = new Sculpt();
        float thick = who.Arms;
        if (who.Role == Role.Belly)
        {
            // Shrunk in the wash.
            new Volume().Limb(Vector3.zero, V(0f, -length * 0.6f, 0f), 0.045f * thick, 0.043f * thick).Cut(V(0f, -length * 0.55f, 0f), Vector3.down).Skin(sculpt, who.Shirt, Body * 0.8f);
            new Volume().Ring(V(0f, -length * 0.54f, 0f), 0.042f * thick, 0.042f * thick, 0.012f, 0.01f, 1.4f).Skin(sculpt, who.Shirt.Times(0.72f), Fine * 1.2f);
        }
        var arm = new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.036f * thick, Mathf.Lerp(0.026f, 0.026f * thick, 0.4f)).Ball(V(0f, -length * 0.28f, -0.004f), V(0.039f, 0.075f, 0.04f) * thick, 0.03f);
        // Only what comes out of the sleeve, or the elbow shows through it.
        if (who.Role == Role.Belly) arm.Cut(V(0f, -length * 0.5f, 0f), Vector3.up);
        arm.Skin(sculpt, who.Skin, Body * 0.65f);
        if (who.Role == Role.Bro) new Volume().Ring(V(0f, -length * 0.86f, 0f), 0.034f, 0.034f, 0.011f, 0.01f, 2f).Skin(sculpt, Paint.Of("#2bc7d0", 0.1f), Fine);
        if (who.Role == Role.Nerd) new Volume().Ring(V(0f, -length * 0.86f, 0f), 0.024f, 0.024f, 0.007f, 0.01f, 1.6f).Block(V(0f, -length * 0.86f, 0.032f), V(0.018f, 0.02f, 0.007f), 0.004f).Skin(sculpt, Plastic, Tiny);
        return sculpt;
    }

    // Palm towards the leg, thumb in front.
    public static Sculpt Hand(Paint skin, float side)
    {
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.026f, 0.028f).Block(V(0f, -0.058f, 0.002f), V(0.018f, 0.04f, 0.042f), 0.016f, 0.02f);
        float[] lengths = { 0.066f, 0.074f, 0.07f, 0.056f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 root = V(0f, -0.09f, 0.033f - i * 0.0215f), knuckle = root + V(-side * 0.008f, -lengths[i] * 0.52f, 0.002f), tip = knuckle + V(-side * 0.02f, -lengths[i] * 0.42f, 0f);
            hand.Limb(root, knuckle, 0.0125f, 0.0118f, 0.006f).Limb(knuckle, tip, 0.0118f, 0.0102f, 0.004f);
        }
        Vector3 ball = V(-side * 0.006f, -0.036f, 0.034f), joint = V(-side * 0.02f, -0.072f, 0.06f), end = V(-side * 0.026f, -0.104f, 0.064f);
        hand.Limb(ball, joint, 0.018f, 0.0135f, 0.014f).Limb(joint, end, 0.0135f, 0.0112f, 0.005f);
        var sculpt = new Sculpt();
        hand.Skin(sculpt, skin, 0.0125f);
        return sculpt;
    }

    // The same hand, closed around a handle that runs along z at Gait.Grip.
    static Sculpt Fist(Paint skin, float side)
    {
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.026f, 0.028f).Block(V(0f, -0.055f, 0.002f), V(0.018f, 0.038f, 0.042f), 0.016f, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float z = 0.033f - i * 0.0215f;
            Vector3 root = V(0f, -0.088f, z), knuckle = V(-side * 0.012f, -0.118f, z), bend = V(-side * 0.04f, -0.113f, z), tip = V(-side * 0.045f, -0.085f, z);
            hand.Limb(root, knuckle, 0.0128f, 0.0122f, 0.006f).Limb(knuckle, bend, 0.0122f, 0.0115f, 0.004f).Limb(bend, tip, 0.0115f, 0.0102f, 0.004f);
        }
        Vector3 ball = V(-side * 0.006f, -0.036f, 0.034f), joint = V(-side * 0.034f, -0.066f, 0.05f), end = V(-side * 0.052f, -0.094f, 0.04f);
        hand.Limb(ball, joint, 0.018f, 0.0135f, 0.014f).Limb(joint, end, 0.0135f, 0.0112f, 0.005f);
        var sculpt = new Sculpt();
        hand.Skin(sculpt, skin, 0.0125f);
        return sculpt;
    }

    static Sculpt UpperLeg(Person who, float length)
    {
        var sculpt = new Sculpt();
        float thick = who.Legs;
        if (who.Role == Role.Tourist || who.Role == Role.Bro)
        {
            float width = who.Role == Role.Bro ? 0.078f : 0.076f, end = who.Role == Role.Bro ? 0.55f : 0.86f;
            new Volume().Limb(Vector3.zero, V(0f, -length * end, 0f), 0.07f, width).Cut(V(0f, -length * (end - 0.03f), 0f), Vector3.down).Skin(sculpt, who.Pants, Body);
            new Volume().Limb(V(0f, -length * 0.3f, 0f), V(0f, -length, 0f), 0.056f * thick, 0.045f * thick).Skin(sculpt, who.Skin, Body * 0.8f);
        }
        else new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.074f * thick, 0.06f * thick).Skin(sculpt, who.Pants, Body);
        return sculpt;
    }

    static Sculpt LowerLeg(Person who, float length)
    {
        var sculpt = new Sculpt();
        float thick = who.Legs;
        switch (who.Role)
        {
            case Role.Belly:
                new Volume().Limb(Vector3.zero, V(0f, -length + 0.03f, 0f), 0.06f * thick, 0.056f * thick).Ring(V(0f, -length + 0.022f, 0f), 0.043f * thick, 0.045f * thick, 0.013f, 0.02f, 1.6f).Skin(sculpt, who.Pants, Body);
                break;
            case Role.Nerd:
                // Ready for a flood.
                new Volume().Limb(Vector3.zero, V(0f, -length * 0.66f, 0f), 0.06f * thick, 0.07f * thick).Cut(V(0f, -length * 0.62f, 0f), Vector3.down).Skin(sculpt, who.Pants, Body);
                new Volume().Limb(V(0f, -length * 0.45f, 0f), V(0f, -length, 0f), 0.034f, 0.033f).Skin(sculpt, Sock, Body * 0.7f);
                break;
            default:
                new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.045f * thick, 0.034f * Mathf.Lerp(1f, thick, 0.7f)).Ball(V(0f, -length * 0.3f, -0.01f), V(0.046f, 0.08f, 0.046f) * thick, 0.03f).Skin(sculpt, who.Skin, Body * 0.8f);
                float sock = who.Role == Role.Bro ? 0.78f : 0.5f, around = who.Role == Role.Bro ? 0.033f : 0.041f;
                new Volume().Limb(V(0f, -length * (sock - 0.06f), 0f), V(0f, -length, 0f), around, around).Cut(V(0f, -length * sock, 0f), Vector3.up).Skin(sculpt, Sock, Body * 0.7f);
                break;
        }
        return sculpt;
    }

    static Sculpt Foot(Person who)
    {
        var sculpt = new Sculpt();
        bool hasSandals = who.Role == Role.Nerd || who.Role == Role.Tourist;
        new Volume().Ball(V(0f, -0.03f, -0.012f), V(0.043f, 0.05f, 0.055f)).Ball(V(0f, -0.042f, 0.095f), V(0.051f, 0.038f, 0.068f), 0.03f).Limb(V(0f, -0.028f, 0f), V(0f, -0.036f, 0.08f), 0.04f, 0.036f, 0.03f)
            .Limb(V(0f, 0f, -0.008f), V(0f, 0.018f, -0.01f), 0.038f, 0.038f, 0.01f).Cut(V(0f, -0.07f, 0f), Vector3.down).Skin(sculpt, hasSandals ? Sock : who.Shoes, 0.021f);
        new Volume().Limb(V(0f, -0.069f, -0.018f), V(0f, -0.069f, 0.1f), 0.05f, 0.056f, 0.01f).Cut(V(0f, -0.085f, 0f), Vector3.down).Cut(V(0f, -0.058f, 0f), Vector3.up).Skin(sculpt, hasSandals ? who.Shoes : Sole, 0.021f);
        if (hasSandals)
        {
            foreach ((float z, float top) in new[] { (0.105f, -0.002f), (0.05f, 0.012f) })
                sculpt.Tube(who.Shoes, 0.0105f, 6, V(-0.053f, -0.064f, z), V(-0.049f, -0.03f, z), V(-0.026f, top - 0.002f, z), V(0.026f, top - 0.002f, z), V(0.049f, -0.03f, z), V(0.053f, -0.064f, z));
            return sculpt;
        }
        for (int i = 0; i < 3; i++)
        {
            float z = 0.028f + i * 0.02f, y = 0.0135f - i * 0.006f;
            sculpt.Tube(Sole, 0.0036f, 5, V(-0.024f, y - 0.008f, z), V(0f, y, z + 0.003f), V(0.024f, y - 0.008f, z));
        }
        return sculpt;
    }
}
