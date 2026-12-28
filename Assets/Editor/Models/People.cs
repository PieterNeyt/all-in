using System;
using UnityEngine;

public enum Role { Nerd, Belly, Tourist, Bro }

// What makes one friend different from the next.
public class Person
{
    public Role Role;
    public string Name;
    public float Tall = 1f, Wide = 1f, Arms = 1f, Legs = 1f, Head = 1f, Smile, EyeSize = 1f, LidsOpen = 25f, Nose = 1f;
    // From 0 to 1: how well he slept. Less sunken eyes and cheeks, calm brows, a glint.
    public float Rested;
    public Paint Skin, Shirt, Pants, Shoes, Hair;

    public Person But(Action<Person> change)
    {
        var other = (Person)MemberwiseClone();
        change(other);
        return other;
    }
}

// The friends who check in: four walking clichés, sewn together from what was left. Loose limbs on joints, so an arm can go missing or be added.
public static class People
{
    const float Cloth = 0.0235f, Fine = 0.0155f, Tiny = 0.0105f;

    static readonly Paint Sole = Paint.Of("#7d7560", 0.12f), Sock = Paint.Of("#8f8a78", 0.05f).Worn(Pattern.Cloth, 0.45f, 3f), Plastic = Paint.Of("#14110f", 0.3f), Nail = Paint.Of("#8a7458", 0.3f), Mud = Paint.Of("#1d1813", 0.05f),
        Thread = Paint.Of("#1b1310", 0.05f), Mend = Paint.Of("#6f6650", 0.05f), Seam = Paint.Of("#0d0807", 0.05f), Gold = Paint.Of("#8a6a2e", 0.45f, 0.8f), Tape = Paint.Of("#8b826c", 0.08f);

    // As the castle leaves them: the dead and the old guests come from these.
    public static readonly Person[] Weary =
    {
        new Person
        {
            Role = Role.Nerd, Name = "1 The IT nerd", Tall = 1.2f, Wide = 0.72f, Arms = 0.72f, Legs = 0.74f, Head = 1.2f, Smile = 0.3f, EyeSize = 1.12f, LidsOpen = 15f, Nose = 1.15f,
            Skin = Paint.Of("#6b5245", 0.18f), Shirt = Paint.Of("#8f8a76", 0.08f), Pants = Paint.Of("#453f34", 0.08f), Shoes = Paint.Of("#33261d", 0.2f), Hair = Paint.Of("#1f1815", 0.08f),
        },
        new Person
        {
            Role = Role.Belly, Name = "2 The big one", Tall = 0.86f, Wide = 1.45f, Arms = 1.35f, Legs = 1.3f, Head = 1.14f, Smile = 0f, EyeSize = 0.88f, LidsOpen = 14f, Nose = 1.5f,
            Skin = Paint.Of("#94796b", 0.18f), Shirt = Paint.Of("#2b3b35", 0.06f), Pants = Paint.Of("#3f4046", 0.08f), Shoes = Paint.Of("#3e2824", 0.18f), Hair = Paint.Of("#41301f", 0.08f),
        },
        new Person
        {
            Role = Role.Tourist, Name = "3 The tiny tourist", Tall = 0.7f, Wide = 0.82f, Arms = 0.8f, Legs = 0.85f, Head = 1.22f, Smile = -0.8f, EyeSize = 1.02f, LidsOpen = 27f, Nose = 0.95f,
            Skin = Paint.Of("#806554", 0.18f), Shirt = Paint.Of("#473030", 0.08f).With(Pattern.Flowers, "#6b6148", 13f), Pants = Paint.Of("#655a45", 0.08f), Shoes = Paint.Of("#4a2f1c", 0.2f), Hair = Paint.Of("#211915", 0.1f),
        },
        new Person
        {
            Role = Role.Bro, Name = "4 The gym bro", Tall = 1.06f, Wide = 1.62f, Arms = 1.75f, Legs = 0.62f, Head = 0.92f, Smile = 0.95f, EyeSize = 0.86f, LidsOpen = 10f, Nose = 1.2f,
            Skin = Paint.Of("#7d5d4b", 0.18f), Shirt = Paint.Of("#4b2a38", 0.08f), Pants = Paint.Of("#1f2027", 0.15f), Shoes = Paint.Of("#54583a", 0.15f), Hair = Paint.Of("#695b43", 0.1f),
        },
    };

    // As they are played.
    public static readonly Person[] Friends =
    {
        Weary[0].But(p => (p.Rested, p.Smile, p.LidsOpen, p.Skin, p.Shirt, p.Pants) = (1f, 0.48f, 20f, Paint.Of("#86654f", 0.18f), Paint.Of("#a29c84", 0.08f), Paint.Of("#4d4636", 0.08f))),
        Weary[1].But(p => (p.Rested, p.Smile, p.LidsOpen, p.Skin, p.Shirt) = (1f, 0.7f, 21f, Paint.Of("#a9836d", 0.18f), Paint.Of("#33503f", 0.06f))),
        Weary[2].But(p => (p.Rested, p.Smile, p.LidsOpen, p.Skin, p.Shirt) = (1f, 0.45f, 27f, Paint.Of("#96705a", 0.18f), Paint.Of("#6e3b2e", 0.08f).With(Pattern.Flowers, "#978860", 13f))),
        Weary[3].But(p => (p.Rested, p.Smile, p.LidsOpen, p.Skin, p.Shirt) = (1f, 0.95f, 19f, Paint.Of("#936953", 0.18f), Paint.Of("#5c2d46", 0.08f))),
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly float[] Sides = { -1f, 1f };

    public static GameObject Build(Person who)
    {
        var model = new Model(who.Name);
        float thigh = 0.4f * who.Tall, shin = 0.37f * who.Tall, torso = 0.46f * Mathf.Lerp(1f, who.Tall, 0.6f), shoulder = 0.185f * who.Wide, arm = Mathf.Lerp(1f, who.Tall, 0.8f);
        // Muscles, or a belly, push the arms away.
        float spread = who.Role switch { Role.Bro => 27f, Role.Belly => 30f, Role.Nerd => 5f, _ => 12f };

        Transform body = model.Part("Body", null, V(0f, thigh + shin + 0.085f, 0f), PersonClothes.Torso(who, torso, shoulder), Quaternion.Euler(who.Role == Role.Nerd ? 5f : 0f, 0f, 0f));
        Transform head = model.Joint("Head", body, V(0f, torso + 0.02f, who.Role == Role.Nerd ? 0.03f : 0.005f), Quaternion.Euler(who.Role == Role.Nerd ? -3f : 0f, 0f, 0f));
        head.localScale = Vector3.one * who.Head;
        PersonHead.Build(model, head, who);
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            Transform upper = model.Part("Upper arm" + which, body, V(side * shoulder, torso - 0.06f, 0f), UpperArm(who, 0.265f * arm, side), Quaternion.Euler(4f, 0f, side * spread));
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -0.265f * arm, 0f), LowerArm(who, 0.245f * arm, side), Quaternion.Euler(-18f, 0f, side * -spread * 0.6f));
            Transform hand = model.Part("Hand" + which, lower, V(0f, -0.245f * arm, 0f), Bare(who, side), Quaternion.Euler(-6f, side * -14f, 0f));
            hand.localScale = Vector3.one * (who.Role == Role.Tourist ? 0.95f : 1.18f);
            // The hand that has something. Gait shows the one or the other.
            model.Part("Fist", hand, Vector3.zero, Fist(PersonClothes.Hide(who.Skin), side)).gameObject.SetActive(false);
            Transform leg = model.Part("Upper leg" + which, body, V(side * 0.082f * Mathf.Lerp(1f, who.Wide, 0.55f), -0.01f, 0f), UpperLeg(who, thigh, side), Quaternion.Euler(who.Role == Role.Nerd ? -5f : 0f, side * 9f, side * 2.5f));
            Transform calf = model.Part("Lower leg" + which, leg, V(0f, -thigh, 0f), LowerLeg(who, shin, side), Quaternion.Euler(1f, 0f, side * -2.5f));
            model.Part("Foot" + which, calf, V(0f, -shin, 0f), Foot(who, side), Quaternion.Euler(-1f, side * 6f, 0f));
        }
        return model.Save();
    }

    static Sculpt UpperArm(Person who, float length, float side)
    {
        var sculpt = new Sculpt();
        float thick = who.Arms, seed = side + 2f;
        Paint hide = PersonClothes.Hide(who.Skin);
        switch (who.Role)
        {
            case Role.Belly:
                new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.056f * thick, 0.045f * thick).Rumple(-length * 0.9f, 0.07f, 0.013f, 0.036f, seed).Rumple(-length * 0.15f, 0.06f, 0.01f, 0.05f, seed + 1f).Dress(sculpt, PersonClothes.Knitted(who.Shirt), Cloth);
                break;
            case Role.Bro:
            {
                var arm = new Volume().Ball(V(0f, 0f, 0f), Vector3.one * 0.092f).Limb(Vector3.zero, V(0f, -length, 0f), 0.06f, 0.05f, 0.03f).Ball(V(0f, -length * 0.55f, 0.022f), V(0.066f, 0.085f, 0.062f), 0.02f).Ball(V(0f, -length * 0.52f, -0.028f), V(0.06f, 0.09f, 0.052f), 0.02f);
                // The seam that holds the biceps in.
                var seam = new Vector3[7];
                for (int i = 0; i < seam.Length; i++) seam[i] = arm.Touch(V(side * 0.5f, -length * (0.18f + 0.11f * i), 0.034f - 0.006f * Mathf.Abs(i - 3f)), V(-side, 0f, 0f));
                arm.Crease(0.006f, 0.0045f, seam).Dress(sculpt, hide, Cloth * 0.95f);
                sculpt.Line(arm, Seam, 0.0035f, seam);
                sculpt.Stitch(arm, Thread, 0.0155f, 0.018f, 21, seam);
                break;
            }
            default:
                // Sleeves that are too wide for what is in them.
                Volume sleeve = new Volume().Limb(Vector3.zero, V(0f, -length * 0.62f, 0f), 0.056f * Mathf.Lerp(1f, thick, 0.6f), 0.066f * Mathf.Lerp(1f, thick, 0.4f))
                    .Drape(-length * 0.5f, 0.09f, 0.012f, 7, seed).Rumple(-length * 0.1f, 0.05f, 0.007f, 0.035f, seed).Cut(V(0f, -length * 0.56f, 0f), Vector3.down);
                sleeve.Dress(sculpt, who.Role == Role.Tourist ? who.Shirt : PersonClothes.Woven(who.Shirt), Cloth * 0.85f);
                sculpt.Stitch(sleeve, Mend, 0.012f, 0.002f, 5, sleeve.Around(V(0f, -length * 0.5f, 0f), 18));
                new Volume().Limb(V(0f, -length * 0.35f, 0f), V(0f, -length, 0f), 0.042f * thick, 0.037f * thick).Dress(sculpt, hide, Cloth);
                break;
        }
        return sculpt;
    }

    static Sculpt LowerArm(Person who, float length, float side)
    {
        var sculpt = new Sculpt();
        float thick = who.Arms, seed = side * 2f + 5f;
        if (who.Role == Role.Belly)
        {
            // Shrunk in the wash, and one elbow is new.
            Paint wool = PersonClothes.Knitted(who.Shirt);
            Volume sleeve = new Volume().Limb(Vector3.zero, V(0f, -length * 0.6f, 0f), 0.045f * thick, 0.043f * thick).Rumple(-length * 0.08f, 0.05f, 0.011f, 0.034f, seed).Rumple(-length * 0.46f, 0.045f, 0.012f, 0.03f, seed + 1f).Cut(V(0f, -length * 0.55f, 0f), Vector3.down);
            sleeve.Dress(sculpt, wool, Cloth);
            if (side < 0f) sculpt.Patch(sleeve, PersonClothes.Woven(Paint.Of("#4b3a26", 0.08f)), Mend, V(0f, -length * 0.14f, -0.06f), Vector3.left, Vector3.up, 0.027f, 7);
            new Volume().Ring(V(0f, -length * 0.54f, 0f), 0.042f * thick, 0.042f * thick, 0.012f, 0.01f, 1.4f).Fold(p => 0.002f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 24f)).Dress(sculpt, wool.Times(0.66f), Fine * 1.15f);
        }
        var arm = new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.036f * thick, Mathf.Lerp(0.026f, 0.026f * thick, 0.4f)).Ball(V(0f, -length * 0.28f, -0.004f), V(0.039f, 0.075f, 0.04f) * thick, 0.03f);
        // The bone of the elbow and the strings to the hand.
        arm.Ball(V(0f, -0.004f, -0.03f * thick), Vector3.one * (0.014f * Mathf.Sqrt(thick)), 0.02f);
        foreach (float x in Sides) arm.Crease(0.0045f, -0.003f, V(x * 0.011f, -length * 0.62f, 0.025f), V(x * 0.009f, -length * 0.98f, 0.026f));
        // Only what comes out of the sleeve, or the elbow shows through it.
        if (who.Role == Role.Belly) arm.Cut(V(0f, -length * 0.5f, 0f), Vector3.up);
        arm.Dress(sculpt, PersonClothes.Hide(who.Skin), Cloth * 0.92f);
        if (who.Role == Role.Bro)
        {
            new Volume().Ring(V(0f, -length * 0.86f, 0f), 0.034f, 0.034f, 0.011f, 0.01f, 2f).Dress(sculpt, Paint.Of("#294a4c", 0.08f).Worn(Pattern.Cloth, 0.4f, 1.6f), Fine);
            Vector3[] seam = arm.Front(side * -0.02f, -length * 0.12f, side * -0.012f, -length * 0.3f, side * -0.006f, -length * 0.5f, 0f, -length * 0.68f);
            sculpt.Line(arm, Seam, 0.003f, seam);
            sculpt.Stitch(arm, Thread, 0.0165f, 0.015f, 23, seam);
        }
        // The other wrist is for the chain.
        if (who.Role == Role.Nerd && side < 0f)
        {
            new Volume().Ring(V(0f, -length * 0.86f, 0f), 0.024f, 0.024f, 0.006f, 0.01f, 1.8f).Block(V(0f, -length * 0.86f, 0.032f), V(0.018f, 0.02f, 0.007f), 0.004f).Skin(sculpt, Plastic, Tiny);
            // It stopped at one to twelve.
            sculpt.Box(Paint.Of("#6c7259", 0.3f), V(0f, -length * 0.86f, 0.0385f), V(0.0125f, 0.0095f, 0.0015f), 0.001f, null, 1);
            foreach (float x in new[] { -0.0085f, -0.0045f, 0.0035f, 0.008f }) sculpt.Box(Seam, V(x, -length * 0.86f, 0.04f), V(0.0012f, 0.0055f, 0.0005f), 0.0004f, null, 1);
        }
        return sculpt;
    }

    static readonly float[] Fingers = { 0.066f, 0.074f, 0.07f, 0.056f };

    static (Vector3 root, Vector3 knuckle, Vector3 tip) Finger(int i, float side)
    {
        Vector3 root = V(0f, -0.09f, 0.033f - i * 0.0215f), knuckle = root + V(-side * 0.008f, -Fingers[i] * 0.52f, 0.002f);
        return (root, knuckle, knuckle + V(-side * 0.02f, -Fingers[i] * 0.42f, 0f));
    }

    // Palm towards the leg, thumb in front.
    static Volume HandShape(float side)
    {
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.026f, 0.028f).Block(V(0f, -0.058f, 0.002f), V(0.018f, 0.04f, 0.042f), 0.016f, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            (Vector3 root, Vector3 knuckle, Vector3 tip) = Finger(i, side);
            hand.Limb(root, knuckle, 0.0115f, 0.0108f, 0.005f).Ball(knuckle, Vector3.one * 0.0128f, 0.005f).Limb(knuckle, tip, 0.0112f, 0.0092f, 0.004f).Ball(root + V(side * 0.007f, 0.004f, 0f), Vector3.one * 0.0115f, 0.008f);
        }
        Vector3 ball = V(-side * 0.006f, -0.036f, 0.034f), joint = V(-side * 0.02f, -0.072f, 0.06f), end = V(-side * 0.026f, -0.104f, 0.064f);
        hand.Limb(ball, joint, 0.0175f, 0.0125f, 0.014f).Ball(joint, Vector3.one * 0.0142f, 0.006f).Limb(joint, end, 0.0128f, 0.0104f, 0.005f);
        // Between the cords on the back, and the line of life.
        for (int i = 0; i < 3; i++) hand.Crease(0.006f, 0.0035f, V(side * 0.02f, -0.086f, 0.0225f - i * 0.0215f), V(side * 0.018f, -0.05f, 0.018f - i * 0.017f));
        return hand.Crease(0.004f, 0.0035f, V(-side * 0.019f, -0.045f, 0.02f), V(-side * 0.0185f, -0.062f, -0.004f), V(-side * 0.0175f, -0.07f, -0.035f));
    }

    public static Sculpt Hand(Paint skin, float side)
    {
        var sculpt = new Sculpt();
        HandShape(side).Dress(sculpt, skin, 0.0118f);
        return sculpt;
    }

    // Three lines of thread on the back, as gloves have.
    public static Sculpt Glove(Paint cloth, float side)
    {
        Sculpt sculpt = Hand(cloth, side);
        Volume hand = HandShape(side);
        for (int i = 0; i < 3; i++)
        {
            float z = 0.0225f - i * 0.0215f;
            Vector3 On(float y, float share) => hand.Touch(V(side * 0.3f, y, z * share), V(-side, 0f, 0f));
            sculpt.Line(hand, cloth.Times(0.3f), 0.0024f, On(-0.082f, 1f), On(-0.058f, 0.9f), On(-0.036f, 0.75f));
        }
        return sculpt;
    }

    // With nails, and the seam where it was sewn to the arm.
    static Sculpt Bare(Person who, float side)
    {
        Sculpt sculpt = Hand(PersonClothes.Hide(who.Skin), side);
        Volume hand = HandShape(side);
        for (int i = 0; i < 5; i++)
        {
            (_, Vector3 knuckle, Vector3 tip) = i < 4 ? Finger(i, side) : (Vector3.zero, V(-side * 0.02f, -0.072f, 0.06f), V(-side * 0.026f, -0.104f, 0.064f));
            Vector3 along = (tip - knuckle).normalized, back = i < 4 ? V(side, 0f, 0f) : V(side * 0.7f, 0f, 0.7f);
            back = (back - along * Vector3.Dot(back, along)).normalized;
            Vector3 middle = hand.Touch(tip + back * 0.1f - along * 0.0005f, -back), across = Vector3.Cross(along, back) * 0.0062f;
            sculpt.Sheet(Nail.Times(0.75f + 0.12f * (i % 3)), (r, c) =>
            {
                float x = c * 2f - 1f, y = r * 2f - 1f;
                return (middle + across * (x * (1f - 0.2f * y * y)) + along * (y * 0.0078f) + back * (0.0018f - 0.0022f * x * x - 0.0008f * y * y), (back + across * (x * 60f)).normalized);
            }, 4, 4);
        }
        Vector3[] wrist = hand.Around(V(0f, -0.006f, 0f), 12);
        sculpt.Line(hand, Seam, 0.0025f, wrist);
        sculpt.Stitch(hand, Thread, 0.015f, 0.0115f, 17 + (int)who.Role, wrist);
        // He never took it off.
        if (who.Role == Role.Belly && side < 0f) Around(2, 0.42f, Gold, 0.0056f);
        // Tape for the weights.
        if (who.Role == Role.Bro) foreach (int i in new[] { 1, 2 }) Around(i, 0.35f, Tape, 0.013f);
        return sculpt;

        void Around(int finger, float share, Paint paint, float wide)
        {
            (Vector3 root, Vector3 knuckle, _) = Finger(finger, side);
            sculpt.Lathe(paint, Vector3.Lerp(root, knuckle, share), knuckle - root, 14, new Vector2(0.0108f, 0f), new Vector2(0.0132f, 0.0008f), new Vector2(0.0132f, wide - 0.0008f), new Vector2(0.0108f, wide));
        }
    }

    // The same hand, closed around a handle that runs along z at Gait.Grip.
    static Sculpt Fist(Paint skin, float side)
    {
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.026f, 0.028f).Block(V(0f, -0.055f, 0.002f), V(0.018f, 0.038f, 0.042f), 0.016f, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float z = 0.033f - i * 0.0215f;
            Vector3 root = V(0f, -0.088f, z), knuckle = V(-side * 0.012f, -0.118f, z), bend = V(-side * 0.04f, -0.113f, z), tip = V(-side * 0.045f, -0.085f, z);
            hand.Limb(root, knuckle, 0.012f, 0.0115f, 0.005f).Ball(knuckle, Vector3.one * 0.0132f, 0.005f).Limb(knuckle, bend, 0.0118f, 0.011f, 0.004f).Limb(bend, tip, 0.011f, 0.0095f, 0.004f);
        }
        Vector3 ball = V(-side * 0.006f, -0.036f, 0.034f), joint = V(-side * 0.034f, -0.066f, 0.05f), end = V(-side * 0.052f, -0.094f, 0.04f);
        hand.Limb(ball, joint, 0.018f, 0.0135f, 0.014f).Limb(joint, end, 0.0135f, 0.0112f, 0.005f);
        var sculpt = new Sculpt();
        hand.Dress(sculpt, skin, 0.0118f);
        return sculpt;
    }

    // The sun, or what came out of a bottle, never got as far as his legs.
    static Paint Leg(Person who) => PersonClothes.Hide(who.Role == Role.Bro ? who.Skin.Stained("#a08b7c", 0.6f) : who.Skin);

    static Sculpt UpperLeg(Person who, float length, float side)
    {
        var sculpt = new Sculpt();
        float thick = who.Legs, seed = side * 3f, cell = Cloth * Mathf.Max(1.05f, Mathf.Lerp(1f, thick, 0.6f));
        Paint cloth = PersonClothes.Woven(who.Pants);
        if (who.Role == Role.Tourist || who.Role == Role.Bro)
        {
            float width = who.Role == Role.Bro ? 0.078f : 0.076f, end = who.Role == Role.Bro ? 0.55f : 0.86f;
            Volume shorts = new Volume().Limb(Vector3.zero, V(0f, -length * end, 0f), 0.07f, width).Drape(-length * end, 0.12f, 0.013f, 8, seed).Rumple(-0.05f, 0.05f, 0.008f, 0.03f, seed).Cut(V(0f, -length * (end - 0.03f), 0f), Vector3.down);
            shorts.Dress(sculpt, cloth, Cloth);
            sculpt.Stitch(shorts, Mend, 0.014f, 0.002f, 5, shorts.Around(V(0f, -length * (end - 0.09f), 0f), 18));
            new Volume().Limb(V(0f, -length * 0.3f, 0f), V(0f, -length, 0f), 0.056f * thick, 0.045f * thick).Dress(sculpt, Leg(who), Cloth);
            return sculpt;
        }
        new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.074f * thick, 0.06f * thick).Rumple(-length, 0.075f, 0.012f, 0.034f, seed + 1f).Rumple(-0.03f, 0.07f, 0.012f, 0.036f, seed)
            .Crease(0.02f, 0.006f, V(side * 0.03f, -length * 0.25f, 0.06f), V(-side * 0.02f, -length * 0.7f, 0.05f)).Dress(sculpt, cloth, cell);
        return sculpt;
    }

    static Sculpt LowerLeg(Person who, float length, float side)
    {
        var sculpt = new Sculpt();
        float thick = who.Legs, seed = side * 3f + 1f;
        Paint cloth = PersonClothes.Woven(who.Pants);
        switch (who.Role)
        {
            case Role.Belly:
                // Two sizes too long, so they stand on his shoes.
                new Volume().Limb(Vector3.zero, V(0f, -length + 0.03f, 0f), 0.06f * thick, 0.056f * thick).Ring(V(0f, -length + 0.022f, 0f), 0.043f * thick, 0.045f * thick, 0.013f, 0.02f, 1.6f)
                    .Rumple(-length + 0.05f, 0.075f, 0.014f, 0.037f, seed).Rumple(0f, 0.06f, 0.012f, 0.034f, seed).Dress(sculpt, cloth, Cloth);
                sculpt.Stain(0, "#17130f", 0.7f, V(0f, -length, 0f), V(0.12f, 0.07f, 0.12f));
                break;
            case Role.Nerd:
                // Ready for a flood.
                Volume pipe = new Volume().Limb(Vector3.zero, V(0f, -length * 0.66f, 0f), 0.06f * thick, 0.07f * thick).Rumple(0f, 0.07f, 0.011f, 0.032f, seed).Drape(-length * 0.6f, 0.13f, 0.011f, 7, seed).Cut(V(0f, -length * 0.62f, 0f), Vector3.down);
                pipe.Dress(sculpt, cloth, Cloth);
                sculpt.Stain(0, "#1c1811", 0.55f, V(0f, -length * 0.62f, 0f), V(0.1f, 0.05f, 0.1f));
                sculpt.Stitch(pipe, Mend, 0.013f, 0.002f, 5, pipe.Around(V(0f, -length * 0.56f, 0f), 18));
                new Volume().Limb(V(0f, -length * 0.45f, 0f), V(0f, -length, 0f), 0.034f, 0.033f).Rumple(-length * (side < 0f ? 0.86f : 0.74f), 0.055f, 0.01f, 0.026f, seed).Dress(sculpt, Sock, 0.02f);
                break;
            default:
            {
                Volume calf = new Volume().Limb(Vector3.zero, V(0f, -length, 0f), 0.045f * thick, 0.034f * Mathf.Lerp(1f, thick, 0.7f)).Ball(V(0f, -length * 0.3f, -0.01f), V(0.046f, 0.08f, 0.046f) * thick, 0.03f).Ball(V(0f, -0.004f, 0.03f * thick), V(0.026f, 0.03f, 0.018f) * thick, 0.02f);
                calf.Dress(sculpt, Leg(who), Cloth);
                // One has slid down.
                float sock = who.Role == Role.Bro ? 0.78f : side > 0f ? 0.63f : 0.5f, around = who.Role == Role.Bro ? 0.033f : 0.041f;
                new Volume().Limb(V(0f, -length * (sock - 0.06f), 0f), V(0f, -length, 0f), around, around).Rumple(-length * (sock + 0.12f), 0.045f, 0.01f, 0.024f, seed).Cut(V(0f, -length * sock, 0f), V(0f, 1f, 0.1f * side)).Dress(sculpt, Sock, 0.02f);
                if (who.Role != Role.Tourist || side > 0f) break;
                // The first thing he did on holiday was fall.
                Vector3 knee = calf.Touch(V(0.004f, -0.022f, 0.3f), Vector3.back);
                foreach (float turn in new[] { 42f, -38f })
                {
                    Vector3 half = Quaternion.Euler(0f, 0f, turn) * V(0.021f, 0f, 0f);
                    sculpt.Line(calf, Tape, 0.0125f, knee - half, knee - half * 0.4f, knee + half * 0.4f, knee + half);
                }
                break;
            }
        }
        return sculpt;
    }

    static Sculpt Foot(Person who, float side)
    {
        var sculpt = new Sculpt();
        bool hasSandals = who.Role == Role.Nerd || who.Role == Role.Tourist;
        Paint leather = who.Shoes.Worn(Pattern.Leather, 0.4f, 4f);
        var foot = new Volume().Ball(V(0f, -0.03f, -0.012f), V(0.043f, 0.05f, 0.055f)).Ball(V(0f, -0.042f, 0.095f), V(0.051f, 0.038f, 0.068f), 0.03f).Limb(V(0f, -0.028f, 0f), V(0f, -0.036f, 0.08f), 0.04f, 0.036f, 0.03f)
            .Limb(V(0f, 0f, -0.008f), V(0f, 0.018f, -0.01f), 0.038f, 0.038f, 0.01f);
        if (hasSandals) foot.Rumple(-0.005f, 0.03f, 0.007f, 0.02f, side);
        else
        {
            // Where the shoe has bent ten thousand times, the edge of the toecap, and the tongue.
            foreach (float z in new[] { 0.062f, 0.076f }) foot.Crease(0.0055f, 0.0045f, V(-0.05f, -0.035f, z - 0.008f), V(0f, 0f, z + 0.004f), V(0.05f, -0.035f, z - 0.008f));
            foot.Crease(0.004f, 0.0045f, V(-0.055f, -0.05f, 0.1f), V(-0.03f, -0.01f, 0.112f), V(0.03f, -0.01f, 0.112f), V(0.055f, -0.05f, 0.1f));
            foreach (float x in Sides) foot.Crease(0.004f, 0.004f, V(x * 0.022f, 0.02f, 0.03f), V(x * 0.02f, -0.004f, 0.078f));
        }
        foot.Cut(V(0f, -0.07f, 0f), Vector3.down).Dress(sculpt, hasSandals ? Sock : leather, 0.0185f);
        // Wherever they walk now, it is dirty.
        sculpt.Shade(0, (p, _, c) => Color.Lerp(c, Mud.Color, 0.75f * Mathf.SmoothStep(1f, 0f, (p.y + 0.07f + 0.012f * Needle.Blotch(p, 55f)) / 0.034f)));
        int sole = sculpt.Count;
        new Volume().Limb(V(0f, -0.069f, -0.018f), V(0f, -0.069f, 0.1f), 0.05f, 0.056f, 0.01f).Cut(V(0f, -0.085f, 0f), Vector3.down).Cut(V(0f, -0.058f, 0f), Vector3.up).Dress(sculpt, hasSandals ? leather : Sole, 0.018f);
        sculpt.Shade(sole, (p, _, c) => Color.Lerp(c, Mud.Color, 0.35f + 0.5f * Needle.Blotch(p, 70f)));
        if (hasSandals)
        {
            foreach ((float z, float top) in new[] { (0.105f, -0.002f), (0.05f, 0.012f) })
            {
                foreach (float at in new[] { z - 0.0065f, z + 0.0065f }) sculpt.Tube(leather, 0.0085f, 6, V(-0.053f, -0.064f, at), V(-0.049f, -0.03f, at), V(-0.026f, top - 0.002f, at), V(0.026f, top - 0.002f, at), V(0.049f, -0.03f, at), V(0.053f, -0.064f, at));
                sculpt.Box(Gold.Times(0.5f), V(side * 0.03f, top + 0.004f, z), V(0.008f, 0.004f, 0.0125f), 0.002f, Quaternion.Euler(0f, 0f, side * -32f), 1);
            }
            // A toe that wanted to see something of the world.
            if (who.Role == Role.Nerd && side < 0f) new Volume().Ball(V(0.014f, -0.04f, 0.152f), V(0.0145f, 0.0135f, 0.0145f)).Dress(sculpt, PersonClothes.Hide(who.Skin), Tiny);
            return sculpt;
        }
        for (int i = 0; i < 3; i++)
        {
            float z = 0.028f + i * 0.02f, y = 0.0135f - i * 0.006f;
            sculpt.Tube(Sole.Times(0.8f), 0.0032f, 5, V(-0.024f, y - 0.008f, z), V(0f, y, z + 0.003f), V(0.024f, y - 0.008f, z + (i == 1 ? 0.008f : 0f)));
        }
        // One lace has come undone.
        if (side > 0f) sculpt.Tube(Sole.Times(0.8f), 0.003f, 5, Needle.Bow(V(0.022f, 0.006f, 0.028f), V(0.062f, -0.012f, 0.04f), V(0.064f, -0.081f, 0.082f)));
        return sculpt;
    }
}
