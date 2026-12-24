# Assets/Editor/Models/Paint.cs

Leather and cloth on a colour that is only known later.

old
```
    public Paint Times(float light) =>
```
new
```
    // The same colour, and darker where the pattern goes deep.
    public Paint Worn(Pattern pattern, float dark, float scale) => new Paint(Color, Gloss, Metal, Glow, pattern, Color * dark, scale);

    public Paint Times(float light) =>
```

# Assets/Editor/Models/Volume.cs

Folds in cloth and creases in a face.

old
```
    enum Way { Join, Carve, Cut }
```
new
```
    enum Way { Join, Carve, Cut, Fold }
```
old
```
    static Func<Vector3, float> LimbShape(Vector3 a, Vector3 b, float ra, float rb)
```
new
```
    // Pushes the surface in by this many metres, or out below zero. Only for less than the cells of the skin.
    public Volume Fold(Func<Vector3, float> deep)
    {
        parts.Add((deep, 0f, Way.Fold));
        return this;
    }

    static Func<Vector3, float> LimbShape(Vector3 a, Vector3 b, float ra, float rb)
```
old
```
                Way.Carve => -Melt(-distance, other, parts[i].melt),
```
new
```
                Way.Carve => -Melt(-distance, other, parts[i].melt),
                Way.Fold => distance + other,
```

# Assets/Editor/Models/Sculpt.cs

Dirt, stains and depth go into the colours of the points.

old
```
    public int Count => points.Count;
```
new
```
    // Paints over what is there from this point on.
    public void Shade(int from, Func<Vector3, Vector3, Color, Color> how)
    {
        for (int i = from; i < points.Count; i++) colors[i] = how(points[i], normals[i], colors[i]);
    }

    public int Count => points.Count;
```

# Assets/Editor/Models/Grin.cs

The clock and the host laugh with dry teeth.

old
```
    static readonly Paint Dark = Paint.Of("#0b0203", 0.6f), Gums = Paint.Of("#5c1418", 0.7f);
```
new
```
    static readonly Paint Dark = Paint.Of("#0b0203", 0.15f), Gums = Paint.Of("#35100f", 0.25f);
```
old
```
        Paint enamelPaint = Paint.Of(enamel, 0.8f);
```
new
```
        Paint enamelPaint = Paint.Of(enamel, 0.32f);
```

# Assets/Editor/ScareModels.cs

The hand in the glove belongs to the host.

old
```
Glove = Paint.Of("#eae6da", 0.15f),
```
new
```
Glove = Paint.Of("#a8a293", 0.06f).Worn(Pattern.Cloth, 0.6f, 6f),
```
old
```
        model.Part("Hand", null, Vector3.zero, People.Hand(Glove, 1f),
```
new
```
        model.Part("Hand", null, Vector3.zero, People.Glove(Glove, 1f),
```

# Assets/Editor/Ending/EndingModels.cs

The guests of the ending in the same muted cloth and dull skin.

old
```
Paint.Of("#5a3b52", 0.12f), Paint.Of("#a9a196", 0.2f))),
```
new
```
Paint.Of("#40303d", 0.06f), Paint.Of("#7d776d", 0.08f))),
```
old
```
Paint.Of("#e0b594", 0.4f), Paint.Of("#6d6a4a", 0.12f), Paint.Of("#7a3a1c", 0.2f))),
```
new
```
Paint.Of("#97806f", 0.18f), Paint.Of("#4d4b38", 0.06f), Paint.Of("#4a2b1d", 0.08f))),
```
old
```
Paint.Of("#8c5a3a", 0.35f), Paint.Of("#39566b", 0.12f), Paint.Of("#d8d2c4", 0.2f))),
```
new
```
Paint.Of("#6f5545", 0.18f), Paint.Of("#2f3f4b", 0.06f), Paint.Of("#8f8a80", 0.08f))),
```

# Assets/Editor/Models/Gore.cs

old
```
Skin = Paint.Of(skin, 0.22f), Shirt = friend.Shirt.Times(0.62f)
```
new
```
Skin = Paint.Of(skin, 0.12f), Shirt = friend.Shirt.Times(0.75f)
```

# Assets/Editor/Models/Visitor.cs

The same body, dull: gloss down, weave, folds, and one button on its thread.
old
```
    public static readonly Paint Skin = Paint.Of("#a9a797", 0.45f), Cloth = Paint.Of("#5a0f14", 0.2f), Dark = Paint.Of("#1a1416", 0.2f), Gold = Paint.Of("#c08a2c", 0.7f, 0.9f),
        Nail = Paint.Of("#2a201a", 0.75f), Hollow = Paint.Of("#120d0c", 0.3f), Glow = Paint.Of("#fff2c8", 0.5f, 0f, 6f);
```
new
```
    public static readonly Paint Skin = Paint.Of("#86847a", 0.18f).Worn(Pattern.Leather, 0.55f, 5f), Cloth = Paint.Of("#481318", 0.08f).Worn(Pattern.Cloth, 0.45f, 4f), Dark = Paint.Of("#1c181a", 0.08f).Worn(Pattern.Cloth, 0.5f, 4f), Gold = Paint.Of("#80622f", 0.3f, 0.75f),
        Nail = Paint.Of("#2a201a", 0.3f), Hollow = Paint.Of("#120d0c", 0.15f), Glow = Paint.Of("#fff2c8", 0.5f, 0f, 6f);
```
old
```
        new Volume().Ball(V(0f, 0.04f, 0f), V(0.15f, 0.12f, 0.1f)).Limb(V(-0.09f, -0.03f, 0f), V(0.09f, -0.03f, 0f), 0.072f, 0.072f, 0.05f).Skin(sculpt, Dark, Body);
```
new
```
        new Volume().Ball(V(0f, 0.04f, 0f), V(0.15f, 0.12f, 0.1f)).Limb(V(-0.09f, -0.03f, 0f), V(0.09f, -0.03f, 0f), 0.072f, 0.072f, 0.05f).Dress(sculpt, Dark, Body);
```
old
```
        jacket.Skin(sculpt, Cloth, Body);
```
new
```
        // Tight at the buttons, loose under the arms.
        jacket.Rumple(0.03f, 0.05f, 0.007f, 0.045f, 1f);
        foreach (float side in new[] { -1f, 1f })
            foreach (float y in new[] { 0.2f, 0.32f, 0.43f }) jacket.Crease(0.012f, 0.007f, V(side * 0.05f, y, 0.11f), V(side * 0.15f, y + 0.055f, 0.06f));
        jacket.Crease(0.014f, 0.008f, V(-0.14f, 0.5f, -0.08f), V(-0.02f, 0.36f, -0.11f)).Crease(0.014f, 0.008f, V(0.14f, 0.5f, -0.08f), V(0.02f, 0.36f, -0.11f)).Crease(0.005f, 0.005f, V(0f, 0.6f, -0.12f), V(0f, -0.08f, -0.11f));
        jacket.Dress(sculpt, Cloth, 0.0285f);
        // It has been brushed every evening, but not everything comes out.
        sculpt.Stain(0, "#1b0a0b", 0.6f, V(-0.09f, 0.16f, 0.1f), V(0.05f, 0.07f, 0.06f));
        sculpt.Stain(0, "#1b0a0b", 0.5f, V(0f, -0.06f, 0f), V(0.2f, 0.045f, 0.16f));
```
old
```
                if (side < 0f || i != 3)
```
new
```
                // One of them hangs by its thread.
                if (side > 0f && i == 3) sculpt.Tube(Dark, 0.0011f, 4, at, at + V(0.004f, -0.016f, 0.008f));
                else
```
old
```
            new Volume().Ball(top, V(0.07f, 0.018f, 0.062f), 0.01f, Quaternion.Euler(0f, 0f, side * -14f)).Skin(sculpt, Gold, Fine);
```
new
```
            new Volume().Ball(top, V(0.07f, 0.018f, 0.062f), 0.01f, Quaternion.Euler(0f, 0f, side * -14f)).Dress(sculpt, Gold, Fine);
```
old
```
                sculpt.Tube(Gold, 0.006f, 6, root, root + V(side * 0.01f, -0.048f, 0f));
```
new
```
                sculpt.Tube(Gold, 0.006f, 6, root, root + V(side * 0.01f, i == 6 ? -0.02f : -0.048f, 0f));
```
old
```
        neck.Ball(V(0f, 0.09f, 0.042f), V(0.013f, 0.02f, 0.012f), 0.012f).Skin(sculpt, Skin, Fine);
```
new
```
        neck.Ball(V(0f, 0.09f, 0.042f), V(0.013f, 0.02f, 0.012f), 0.012f).Dress(sculpt, Skin, Fine);
```
old
```
        head.Skin(skin, Skin, Fine * 0.8f);
```
new
```
        head.Dress(skin, Skin, Fine * 0.8f);
```
old
```
        new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.062f, 0.047f).Skin(sculpt, Cloth, Body);
```
new
```
        new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.062f, 0.047f).Dress(sculpt, Cloth, Body);
```
old
```
        new Volume().Limb(Vector3.zero, V(0f, -Lower * 0.55f, 0f), 0.047f, 0.05f).Cut(V(0f, -Lower * 0.52f, 0f), Vector3.down, 0.008f).Skin(sculpt, Cloth, Body);
```
new
```
        new Volume().Limb(Vector3.zero, V(0f, -Lower * 0.55f, 0f), 0.047f, 0.05f).Cut(V(0f, -Lower * 0.52f, 0f), Vector3.down, 0.008f).Dress(sculpt, Cloth, Body);
```
old
```
        new Volume().Limb(V(0f, -Lower * 0.3f, 0f), V(0f, -Lower, 0f), 0.034f, 0.026f).Limb(V(0.012f, -Lower * 0.5f, 0.012f), V(0.01f, -Lower * 0.98f, 0.008f), 0.014f, 0.012f, 0.012f).Skin(sculpt, Skin, Fine * 1.2f);
```
new
```
        new Volume().Limb(V(0f, -Lower * 0.3f, 0f), V(0f, -Lower, 0f), 0.034f, 0.026f).Limb(V(0.012f, -Lower * 0.5f, 0.012f), V(0.01f, -Lower * 0.98f, 0.008f), 0.014f, 0.012f, 0.012f).Dress(sculpt, Skin, Fine * 1.2f);
```
old
```
        hand.Skin(sculpt, Skin, Fine * 0.85f);
```
new
```
        hand.Dress(sculpt, Skin, Fine * 0.85f);
```
old
```
        new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.077f, 0.054f).Skin(sculpt, Dark, Body);
```
new
```
        new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.077f, 0.054f).Dress(sculpt, Dark, Body);
```
old
```
        new Volume().Limb(Vector3.zero, V(0f, -Shin * 0.5f, 0f), 0.054f, 0.056f).Cut(V(0f, -Shin * 0.47f, 0f), V(0.25f, -1f, 0.1f), 0.008f).Skin(sculpt, Dark, Body);
```
new
```
        new Volume().Limb(Vector3.zero, V(0f, -Shin * 0.5f, 0f), 0.054f, 0.056f).Cut(V(0f, -Shin * 0.47f, 0f), V(0.25f, -1f, 0.1f), 0.008f).Dress(sculpt, Dark, Body);
```
old
```
            .Limb(V(0f, -Shin * 0.55f, -0.018f), V(0f, -Shin, -0.028f), 0.014f, 0.013f, 0.012f).Skin(sculpt, Skin, Fine * 1.3f);
```
new
```
            .Limb(V(0f, -Shin * 0.55f, -0.018f), V(0f, -Shin, -0.028f), 0.014f, 0.013f, 0.012f).Dress(sculpt, Skin, Fine * 1.3f);
```
old
```
        foot.Cut(V(0f, -Ankle + 0.006f, 0f), Vector3.down, 0.008f).Skin(sculpt, Skin, Fine * 0.8f);
```
new
```
        foot.Cut(V(0f, -Ankle + 0.006f, 0f), Vector3.down, 0.008f).Dress(sculpt, Skin, Fine * 0.8f);
```

# Assets/Editor/Models/People.cs

Written anew as a whole.

old
```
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
```
new
```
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

// The friends who check in: four walking clichés, sewn together from what was left. Loose limbs on joints, so an arm can go missing or be added.
public static class People
{
    const float Cloth = 0.0235f, Fine = 0.0155f, Tiny = 0.0105f;

    static readonly Paint Sole = Paint.Of("#7d7560", 0.12f), Sock = Paint.Of("#8f8a78", 0.05f).Worn(Pattern.Cloth, 0.45f, 3f), Plastic = Paint.Of("#14110f", 0.3f), Nail = Paint.Of("#8a7458", 0.3f), Mud = Paint.Of("#1d1813", 0.05f),
        Thread = Paint.Of("#1b1310", 0.05f), Mend = Paint.Of("#6f6650", 0.05f), Seam = Paint.Of("#0d0807", 0.05f), Gold = Paint.Of("#8a6a2e", 0.45f, 0.8f), Tape = Paint.Of("#8b826c", 0.08f);

    public static readonly Person[] Friends =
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
            // The hand of the suitcase. Gait shows the one or the other. In the film everybody carries.
            if (Model.ForFilm || who.Role == Role.Nerd && side < 0f) model.Part("Fist", hand, Vector3.zero, Fist(PersonClothes.Hide(who.Skin), side)).gameObject.SetActive(false);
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
```

# Assets/Editor/Models/Host.cs

Written anew as a whole.

old
```
using UnityEngine;

// The host, before midnight. Same uniform as the visitor. Almost nothing is wrong with him.
public static class Host
{
    const float Body = 0.036f, Fine = 0.0145f, Tiny = 0.01f;
    const float Thigh = 0.47f, Shin = 0.45f, Upper = 0.31f, Lower = 0.3f, ChestSize = 0.8f;

    // Jaundiced, with something greenish around the eyes.
    static readonly Paint Skin = Paint.Of("#e2c95f", 0.5f), Tired = Paint.Of("#8f8148", 0.4f), Eye = Paint.Of("#efe6b4", 0.85f), Pupil = Paint.Of("#0c0a0a", 0.9f), Hair = Paint.Of("#15120f", 0.75f), Glove = Paint.Of("#eae6da", 0.15f), Shoe = Paint.Of("#121013", 0.85f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("The Host");
        var pelvis = new Sculpt();
        new Volume().Limb(V(-0.07f, 0.02f, 0f), V(0.07f, 0.02f, 0f), 0.085f, 0.085f).Limb(Vector3.zero, V(0f, 0.11f, 0f), 0.09f, 0.09f, 0.05f).Skin(pelvis, Visitor.Dark, Body);
        Transform hips = model.Part("Hips", null, V(0f, Thigh + Shin + 0.085f, 0f), pelvis);
        // Bent forward a little, as if he listens too closely.
        Transform chest = model.Part("Chest", hips, V(0f, 0.08f, 0f), Visitor.Chest(), Quaternion.Euler(5f, 0f, 0f));
        chest.localScale = V(ChestSize * 0.98f, ChestSize, ChestSize * 1.05f);
        var throat = new Sculpt();
        new Volume().Limb(V(0f, -0.04f, 0f), V(0f, 0.15f, 0.005f), 0.05f, 0.044f).Ball(V(0f, 0.07f, 0.043f), V(0.012f, 0.018f, 0.012f), 0.012f).Skin(throat, Skin, Fine);
        Transform neck = model.Part("Neck", hips, V(0f, 0.08f + 0.655f * ChestSize, 0.055f), throat, Quaternion.Euler(4f, 0f, 0f));
        Head(model, model.Joint("Head", neck, V(0f, 0.1f, 0.01f), Quaternion.Euler(-3f, 0f, 11f)));

        foreach (float side in new[] { -1f, 1f })
        {
            string which = side < 0f ? " L" : " R";
            // One hand behind the back. The other has been waving for a while.
            bool isWaving = side > 0f;
            var sleeve = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.056f, 0.044f).Skin(sleeve, Visitor.Cloth, Body * 0.85f);
            Transform upper = model.Part("Upper arm" + which, hips, V(side * 0.175f, 0.08f + 0.575f * ChestSize, 0.04f), sleeve, isWaving ? Quaternion.Euler(-12f, 0f, 62f) : Quaternion.Euler(28f, 0f, -14f));
            var cuff = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.044f, 0.036f).Skin(cuff, Visitor.Cloth, Body * 0.8f);
            foreach (float y in new[] { 0.9f, 0.8f }) new Volume().Ring(V(0f, -Lower * y, 0f), 0.041f, 0.041f, 0.0085f).Skin(cuff, Visitor.Gold, Fine);
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), cuff, isWaving ? Quaternion.Euler(-10f, 0f, 104f) : Quaternion.Euler(-32f, 0f, 60f));
            // Fingers a little too long.
            Transform hand = model.Part("Hand" + which, lower, V(0f, -Lower, 0f), People.Hand(Glove, side), isWaving ? Quaternion.Euler(0f, -90f, 8f) : Quaternion.identity);
            hand.localScale = V(1.05f, 1.3f, 1.05f);

            var thigh = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.082f, 0.058f).Skin(thigh, Visitor.Dark, Body);
            Stripe(thigh, side, 0.079f, 0.057f, Thigh);
            Transform leg = model.Part("Upper leg" + which, hips, V(side * 0.075f, 0f, 0f), thigh, Quaternion.Euler(0f, side * 4f, side * 0.5f));
            var calf = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Shin + 0.01f, 0f), 0.058f, 0.05f).Cut(V(0f, -Shin - 0.01f, 0f), Vector3.down).Skin(calf, Visitor.Dark, Body);
            Stripe(calf, side, 0.057f, 0.05f, Shin);
            Transform shin = model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), calf);
            var shoe = new Sculpt();
            new Volume().Ball(V(0f, -0.04f, -0.01f), V(0.04f, 0.045f, 0.05f)).Limb(V(0f, -0.045f, 0.02f), V(0f, -0.057f, 0.15f), 0.038f, 0.026f, 0.03f).Cut(V(0f, -0.082f, 0f), Vector3.down).Skin(shoe, Shoe, 0.02f);
            model.Part("Foot" + which, shin, V(0f, -Shin, 0f), shoe);
        }
        return model.Save();
    }

    static void Stripe(Sculpt sculpt, float side, float from, float to, float length) => sculpt.Tube(Visitor.Gold, 0.005f, 5, V(side * from, -0.03f, 0f), V(side * to, -length + 0.02f, 0f));

    static void Head(Model model, Transform joint)
    {
        var head = new Volume()
            .Ball(V(0f, 0.225f, 0f), V(0.108f, 0.128f, 0.122f))
            .Ball(V(0f, 0.1f, 0.025f), V(0.082f, 0.105f, 0.086f), 0.06f)
            .Ball(V(0f, 0.008f, 0.062f), V(0.034f, 0.026f, 0.032f), 0.04f)
            .Limb(V(0f, 0.205f, 0.112f), V(0f, 0.14f, 0.148f), 0.011f, 0.019f, 0.014f);
        foreach (float side in new[] { -1f, 1f })
        {
            head.Ball(V(side * 0.07f, 0.145f, 0.07f), V(0.03f, 0.024f, 0.03f), 0.025f);
            head.CarveBall(V(side * 0.083f, 0.085f, 0.075f), V(0.02f, 0.035f, 0.03f), 0.035f);
            head.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.037f, 0.034f, 0.024f), 0.018f);
            head.Ball(V(side * 0.116f, 0.175f, -0.008f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
        }
        var skin = new Sculpt();
        head.Skin(skin, Skin, Fine);
        int jawed = skin.Count;
        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.092f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.4f, y, 0.02f + Mathf.Cos(angle) * 0.4f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        // The grin of later, still folded up. Polite, and a few teeth too many.
        Sculpt Laugh(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Face, 0.076f, 0.068f, 0.036f, 0.026f, 16, "#e6dba6", 5, drop);
            return grin;
        }
        model.Living("Mouth", joint, Laugh(0f), Laugh(0f), ("Open", Laugh(0.03f)), ("Round", Laugh(0.008f)));
        foreach (float side in new[] { -1f, 1f })
        {
            var bag = new Vector3[6];
            var brow = new Vector3[5];
            for (int i = 0; i < bag.Length; i++)
            {
                float t = i / 5f;
                bag[i] = head.Touch(V(side * (0.02f + t * 0.052f), 0.166f - Mathf.Sin(t * Mathf.PI) * 0.009f, 0.5f), Vector3.back);
            }
            // Eyebrows that never come down.
            for (int i = 0; i < brow.Length; i++)
            {
                float t = i / 4f;
                brow[i] = head.Touch(V(side * (0.022f + t * 0.05f), 0.252f + Mathf.Sin(t * Mathf.PI) * 0.012f + (side > 0f ? 0.008f : 0f), 0.5f), Vector3.back);
            }
            skin.Tube(Tired, bag, t => Mathf.Lerp(0.004f, 0.0075f, Mathf.Sin(t * Mathf.PI)), 6);
            skin.Tube(Hair, brow, t => Mathf.Lerp(0.006f, 0.003f, t), 6);
        }
        // Oiled hair under the hat.
        new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f).Skin(skin, Hair, Fine);
        Visitor.Hat(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.068f))), ("Brows", skin.Bent(skin.Count, Model.Brows(0.26f))));

        foreach (float side in new[] { -1f, 1f })
        {
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.03f).Skin(eye, Eye, Tiny);
            new Volume().Ball(V(0f, 0f, 0.0262f), V(0.0075f, 0.0075f, 0.005f)).Skin(eye, Pupil, 0.0038f);
            // One eye looks at you, the other at whoever stands behind you.
            model.Part(side < 0f ? "Eye L" : "Eye R", joint, V(side * 0.044f, 0.2f, 0.096f), eye, Quaternion.Euler(side > 0f ? -4f : 2f, side > 0f ? 9f : 1f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.0335f).Cut(Vector3.zero, Vector3.down).Skin(lid, Tired, Tiny);
            model.Part(side < 0f ? "Lid L" : "Lid R", joint, V(side * 0.044f, 0.2f, 0.096f), lid, Quaternion.Euler(side > 0f ? -30f : -20f, 0f, 0f));
        }
    }
}
```
new
```
using UnityEngine;

// The host, before midnight. Same uniform as the visitor. He wears a friendly face over his own, tied at the back with a neat bow.
public static class Host
{
    const float Body = 0.026f, Fine = 0.0138f, Tiny = 0.0105f;
    const float Thigh = 0.47f, Shin = 0.45f, Upper = 0.31f, Lower = 0.3f, ChestSize = 0.8f;

    // Painted wood, the colour of old piano keys. What is under it has not seen the sun for a long time.
    static readonly Paint Mask = Paint.Of("#a89e85", 0.2f), Own = Paint.Of("#4d483c", 0.12f).Worn(Pattern.Leather, 0.45f, 6f), Rouge = Paint.Of("#6e2a24"), Inside = Paint.Of("#070506", 0.05f), Crack = Paint.Of("#2a2016", 0.05f),
        White = Paint.Of("#a59c80", 0.45f), Iris = Paint.Of("#6f7a72", 0.5f), Pupil = Paint.Of("#050404", 0.6f), Hair = Paint.Of("#141110", 0.34f), Silk = Paint.Of("#2a0d10", 0.22f),
        Glove = Paint.Of("#a8a293", 0.06f).Worn(Pattern.Cloth, 0.6f, 6f), Shoe = Paint.Of("#121013", 0.42f), Linen = Paint.Of("#a39d8c", 0.06f), Brass = Visitor.Gold;

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("The Host");
        var pelvis = new Sculpt();
        new Volume().Limb(V(-0.07f, 0.02f, 0f), V(0.07f, 0.02f, 0f), 0.085f, 0.085f).Limb(Vector3.zero, V(0f, 0.11f, 0f), 0.09f, 0.09f, 0.05f).Crease(0.012f, 0.007f, V(0.02f, 0.0f, 0.09f), V(0.1f, 0.03f, 0.06f)).Crease(0.012f, 0.007f, V(-0.02f, 0.0f, 0.09f), V(-0.1f, 0.03f, 0.06f)).Dress(pelvis, Visitor.Dark, Body);
        Transform hips = model.Part("Hips", null, V(0f, Thigh + Shin + 0.085f, 0f), pelvis);
        // Bent forward a little, as if he listens too closely.
        Transform chest = model.Part("Chest", hips, V(0f, 0.08f, 0f), Visitor.Chest(), Quaternion.Euler(5f, 0f, 0f));
        chest.localScale = V(ChestSize * 0.98f, ChestSize, ChestSize * 1.05f);
        Transform neck = model.Part("Neck", hips, V(0f, 0.08f + 0.655f * ChestSize, 0.055f), Throat(), Quaternion.Euler(4f, 0f, 0f));
        Head(model, model.Joint("Head", neck, V(0f, 0.1f, 0.01f), Quaternion.Euler(-3f, 0f, 11f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            // One hand behind the back. The other has been waving for a while.
            bool isWaving = side > 0f;
            var sleeve = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.056f, 0.044f).Rumple(-Upper, 0.06f, 0.009f, 0.036f, side).Rumple(-0.02f, 0.05f, 0.008f, 0.04f, side + 2f).Dress(sleeve, Visitor.Cloth, Body * 0.9f);
            Transform upper = model.Part("Upper arm" + which, hips, V(side * 0.175f, 0.08f + 0.575f * ChestSize, 0.04f), sleeve, isWaving ? Quaternion.Euler(-12f, 0f, 62f) : Quaternion.Euler(28f, 0f, -14f));
            var cuff = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.044f, 0.036f).Rumple(0f, 0.055f, 0.009f, 0.036f, side + 1f).Dress(cuff, Visitor.Cloth, Body * 0.9f);
            foreach (float y in new[] { 0.9f, 0.8f }) new Volume().Ring(V(0f, -Lower * y, 0f), 0.041f, 0.041f, 0.0085f).Dress(cuff, Brass, Fine);
            // A clean white edge, always exactly as wide.
            cuff.Hoop(Linen, V(0f, -Lower * 1.005f, 0f), 0.033f, 0.0068f);
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), cuff, isWaving ? Quaternion.Euler(-10f, 0f, 104f) : Quaternion.Euler(-32f, 0f, 60f));
            // Fingers a little too long, in gloves that were white this morning.
            Sculpt glove = People.Glove(Glove, side);
            glove.Shade(0, (p, _, c) => Color.Lerp(c, Paint.Of("#241310").Color, 0.8f * Mathf.SmoothStep(0f, 1f, (-0.128f - p.y + 0.012f * Needle.Blotch(p, 90f)) / 0.034f)));
            Transform hand = model.Part("Hand" + which, lower, V(0f, -Lower, 0f), glove, isWaving ? Quaternion.Euler(0f, -90f, 8f) : Quaternion.identity);
            hand.localScale = V(1.05f, 1.3f, 1.05f);

            var thigh = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.082f, 0.058f).Rumple(-Thigh, 0.06f, 0.008f, 0.036f, side).Crease(0.008f, -0.005f, V(0f, -0.05f, 0.08f), V(0f, -Thigh + 0.06f, 0.062f)).Dress(thigh, Visitor.Dark, Body);
            Stripe(thigh, side, 0.079f, 0.057f, Thigh);
            Transform leg = model.Part("Upper leg" + which, hips, V(side * 0.075f, 0f, 0f), thigh, Quaternion.Euler(0f, side * 4f, side * 0.5f));
            var calf = new Sculpt();
            // Pressed so sharply that the crease can be seen in the dark.
            new Volume().Limb(Vector3.zero, V(0f, -Shin + 0.01f, 0f), 0.058f, 0.05f).Rumple(0f, 0.06f, 0.008f, 0.036f, side + 1f).Crease(0.008f, -0.006f, V(0f, -0.07f, 0.058f), V(0f, -Shin, 0.051f)).Cut(V(0f, -Shin - 0.01f, 0f), Vector3.down).Dress(calf, Visitor.Dark, Body);
            Stripe(calf, side, 0.057f, 0.05f, Shin);
            Transform shin = model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), calf);
            var shoe = new Sculpt();
            new Volume().Ball(V(0f, -0.04f, -0.01f), V(0.04f, 0.045f, 0.05f)).Limb(V(0f, -0.045f, 0.02f), V(0f, -0.057f, 0.15f), 0.038f, 0.026f, 0.03f)
                .Crease(0.004f, 0.004f, V(-0.04f, -0.06f, 0.075f), V(-0.02f, -0.02f, 0.095f), V(0.02f, -0.02f, 0.095f), V(0.04f, -0.06f, 0.075f)).Cut(V(0f, -0.076f, 0f), Vector3.down).Dress(shoe, Shoe, 0.0165f);
            new Volume().Limb(V(0f, -0.076f, -0.012f), V(0f, -0.076f, 0.148f), 0.044f, 0.031f).Cut(V(0f, -0.085f, 0f), Vector3.down).Cut(V(0f, -0.074f, 0f), Vector3.up).Skin(shoe, Inside, 0.018f);
            model.Part("Foot" + which, shin, V(0f, -Shin, 0f), shoe);
        }
        return model.Save();
    }

    static void Stripe(Sculpt sculpt, float side, float from, float to, float length) => sculpt.Tube(Brass, 0.005f, 5, V(side * from, -0.03f, 0f), V(side * to, -length + 0.02f, 0f));

    // Strings and a throat, and a collar that is too tight for both.
    static Sculpt Throat()
    {
        var sculpt = new Sculpt();
        var neck = new Volume().Limb(V(0f, -0.04f, 0f), V(0f, 0.15f, 0.005f), 0.047f, 0.041f).Ball(V(0f, 0.07f, 0.043f), V(0.012f, 0.018f, 0.012f), 0.012f);
        foreach (float side in Sides) neck.Limb(V(side * 0.014f, -0.04f, 0.036f), V(side * 0.036f, 0.14f, 0.012f), 0.0095f, 0.009f, 0.01f);
        neck.Dress(sculpt, Own, Fine);
        sculpt.Hoop(Linen, V(0f, 0.034f, 0.001f), 0.05f, 0.0075f);
        return sculpt;
    }

    // Face and mask have the same shape, the mask lies just over it.
    static Volume Shape()
    {
        var head = new Volume()
            .Ball(V(0f, 0.225f, 0f), V(0.108f, 0.128f, 0.122f))
            .Ball(V(0f, 0.1f, 0.025f), V(0.082f, 0.105f, 0.086f), 0.06f)
            .Ball(V(0f, 0.008f, 0.062f), V(0.034f, 0.026f, 0.032f), 0.04f);
        foreach (float side in Sides)
        {
            head.Ball(V(side * 0.07f, 0.145f, 0.07f), V(0.03f, 0.024f, 0.03f), 0.025f);
            head.CarveBall(V(side * 0.083f, 0.085f, 0.075f), V(0.02f, 0.035f, 0.03f), 0.035f);
        }
        return head;
    }

    static void Head(Model model, Transform joint)
    {
        Volume own = Shape(), mask = Shape();
        mask.Limb(V(0f, 0.212f, 0.11f), V(0f, 0.14f, 0.142f), 0.0095f, 0.015f, 0.012f);
        foreach (float side in Sides)
        {
            own.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.04f, 0.036f, 0.04f), 0.012f);
            own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
            own.CarveBall(V(side * 0.128f, 0.178f, -0.002f), V(0.008f, 0.026f, 0.014f), 0.006f, Quaternion.Euler(0f, side * 28f, side * -8f));
            // A carved smile line and the slots of a jaw that can move.
            mask.CarveBall(V(side * 0.045f, 0.202f, 0.138f), V(0.038f, 0.028f, 0.02f), 0.016f);
            mask.Crease(0.006f, 0.0045f, mask.Front(side * 0.019f, 0.15f, side * 0.044f, 0.133f, side * 0.066f, 0.108f));
        }
        mask.Fold(_ => -0.0045f);
        var slots = new Vector3[2][];
        for (int k = 0; k < 2; k++) slots[k] = mask.Front(Sides[k] * 0.034f, 0.06f, Sides[k] * 0.031f, 0.035f, Sides[k] * 0.026f, 0.01f, Sides[k] * 0.021f, -0.012f);
        foreach (Vector3[] slot in slots) mask.Crease(0.0042f, 0.007f, slot);
        // Holes for the eyes, cut a little too large.
        foreach (float side in Sides) mask.CarveBall(V(side * 0.045f, 0.2f, 0.12f), V(0.029f, 0.0225f, 0.06f), 0.004f, Quaternion.Euler(0f, 0f, side * 9f));
        mask.Cut(V(0f, 0.15f, 0.022f), V(0f, 0.16f, -1f), 0.003f);

        var skin = new Sculpt();
        own.Dress(skin, Own, Fine * 1.1f);
        int from = skin.Count;
        mask.Dress(skin, Mask, Fine * 0.92f, 0.95f);
        skin.Shade(from, (p, n, c) =>
        {
            // The back of the wood is dark, and so is the edge that nobody was meant to see.
            float back = Mathf.SmoothStep(0f, 1f, (0.045f - p.z + 0.16f * (p.y - 0.15f)) / 0.02f);
            // Old varnish: yellow where hands have held it, grey where they never came.
            Color wood = Color.Lerp(c, Paint.Of("#57492f").Color, 0.5f * Needle.Blotch(p, 34f) * Needle.Blotch(p, 90f) + 0.75f * back);
            float cheek = new Vector2((Mathf.Abs(p.x) - 0.062f) / 0.026f, (p.y - 0.142f) / 0.021f).magnitude;
            return Color.Lerp(wood, Rouge.Color, 0.42f * Mathf.SmoothStep(1f, 0f, (cheek - 0.45f) / 0.65f));
        });
        foreach (float side in Sides) skin.Stain(from, "#17100d", 0.85f, V(side * 0.045f, 0.2f, 0.112f), V(0.034f, 0.028f, 0.022f));
        foreach (Vector3[] slot in slots) skin.Line(mask, Inside, 0.0032f, slot);
        // It has been dropped once.
        skin.Line(mask, Crack, 0.0022f, mask.Front(0.03f, 0.323f, 0.036f, 0.302f, 0.031f, 0.284f, 0.041f, 0.266f, 0.039f, 0.25f, 0.047f, 0.236f));
        skin.Line(mask, Crack, 0.0016f, mask.Front(0.031f, 0.284f, 0.02f, 0.276f, 0.016f, 0.266f));
        int jawed = skin.Count;

        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.092f;
            Vector3 point = mask.Touch(V(Mathf.Sin(angle) * 0.4f, y, 0.02f + Mathf.Cos(angle) * 0.4f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, mask.Normal(point));
        }
        // The grin of later, still folded up. Polite, and a few teeth too many.
        Sculpt Laugh(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Face, 0.076f, 0.068f, 0.036f, 0.023f, 17, "#a89c78", 5, drop);
            return grin;
        }
        model.Living("Mouth", joint, Laugh(0f), Laugh(0f), ("Open", Laugh(0.03f)), ("Round", Laugh(0.008f)));
        // Eyebrows that never come down, in one stroke of the brush each.
        foreach (float side in Sides)
        {
            var brow = new float[14];
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                (brow[i * 2], brow[i * 2 + 1]) = (side * (0.02f + t * 0.054f), 0.248f + Mathf.Sin(t * Mathf.PI) * 0.015f + (side > 0f ? 0.009f : 0f));
            }
            skin.Tube(Hair, mask.Front(brow), t => Mathf.Lerp(0.0045f, 0.0012f, Mathf.Abs(t * 1.6f - 0.6f)), 5);
        }
        // Oiled hair under the hat, combed in straight lines.
        new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).Fold(p => 0.003f * (0.5f - Needle.Round(p.x * 210f + p.z * 25f))).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f).Dress(skin, Hair, Fine);
        Visitor.Hat(skin);
        Ribbon(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.068f))), ("Brows", skin.Bent(skin.Count, Model.Brows(0.26f))));

        foreach (float side in Sides)
        {
            // Far behind the holes, and never quite where they should be. One looks at you, the other at whoever stands behind you.
            Vector3 at = V(side * 0.044f, 0.2f, 0.086f);
            model.Part(side < 0f ? "Eye L" : "Eye R", joint, at, PersonHead.Eye(0.029f, White, Iris, Pupil, 24f, 8.5f), Quaternion.Euler(side > 0f ? -4f : 2f, side > 0f ? 9f : 1f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.0325f).Cut(Vector3.zero, Vector3.down).Skin(lid, Own.Times(0.6f), Tiny);
            model.Part(side < 0f ? "Lid L" : "Lid R", joint, at, lid, Quaternion.Euler(side > 0f ? -36f : -26f, 0f, 0f));
        }
    }

    // From the edge of the mask around the head, and tied by somebody who takes his time.
    static void Ribbon(Sculpt sculpt)
    {
        Vector3 knot = V(0f, 0.205f, -0.139f);
        void Band(params Vector3[] path) { foreach (float up in new[] { -0.0045f, 0f, 0.0045f }) sculpt.Tube(Silk, System.Array.ConvertAll(path, p => p + V(0f, up, 0f)), _ => 0.0028f, 5); }
        foreach (float side in Sides)
        {
            var around = new Vector3[9];
            for (int i = 0; i < around.Length; i++)
            {
                float angle = Mathf.Lerp(64f, 180f, i / 8f) * Mathf.Deg2Rad;
                around[i] = V(side * Mathf.Sin(angle) * 0.1205f, Mathf.Lerp(0.222f, 0.205f, i / 8f), -0.012f + Mathf.Cos(angle) * 0.1255f);
            }
            Band(around);
            // One loop and one end on each side, all four the same length.
            Band(knot, knot + V(side * 0.022f, 0.02f, -0.012f), knot + V(side * 0.045f, 0.018f, -0.01f), knot + V(side * 0.05f, 0.004f, -0.004f), knot + V(side * 0.03f, -0.006f, -0.006f), knot);
            Band(knot, knot + V(side * 0.012f, -0.024f, -0.008f), knot + V(side * 0.021f, -0.052f, -0.002f), knot + V(side * 0.024f, -0.082f, 0.004f));
        }
        sculpt.Box(Silk, knot + V(0f, 0f, -0.004f), V(0.0085f, 0.0085f, 0.006f), 0.004f, null, 1);
    }
}
```
