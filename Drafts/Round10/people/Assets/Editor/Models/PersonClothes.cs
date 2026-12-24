using System;
using UnityEngine;

// What the friends wear on their bodies, and what it says about them.
public static class PersonClothes
{
    const float Cloth = 0.0235f, Fine = 0.0155f;

    static readonly Paint Black = Paint.Of("#15120f", 0.28f), Belt = Paint.Of("#1b1511", 0.3f).Worn(Pattern.Leather, 0.4f, 3f), Steel = Paint.Of("#6d6c66", 0.42f, 0.8f), Glass = Paint.Of("#0e1518", 0.7f), Paper = Paint.Of("#a59c84", 0.1f), Ink = Paint.Of("#141b38", 0.12f),
        Dark = Paint.Of("#1a1512", 0.05f), Thread = Paint.Of("#6f6650", 0.05f), Red = Paint.Of("#5c1f1a", 0.1f), Horn = Paint.Of("#8d8468", 0.25f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static Paint Woven(Paint paint) => paint.Worn(Pattern.Cloth, 0.45f, 4f);
    public static Paint Knitted(Paint paint) => paint.Worn(Pattern.Cloth, 0.38f, 1.5f);
    public static Paint Hide(Paint skin) => skin.Worn(Pattern.Leather, 0.7f, 8f);

    public static Sculpt Torso(Person who, float height, float shoulder)
    {
        var sculpt = new Sculpt();
        Vector3 left = V(-shoulder * 0.86f, height - 0.06f, 0f), right = V(shoulder * 0.86f, height - 0.06f, 0f);
        switch (who.Role)
        {
            case Role.Nerd: Shirt(sculpt, who, height, left, right); break;
            case Role.Belly: Jumper(sculpt, who, height, left, right); break;
            case Role.Tourist: Holiday(sculpt, who, height, left, right); break;
            case Role.Bro: Muscles(sculpt, who, height, shoulder); break;
            default: throw new ArgumentOutOfRangeException(nameof(who));
        }
        return sculpt;
    }

    // Ironed once, by somebody else.
    static void Shirt(Sculpt sculpt, Person who, float height, Vector3 left, Vector3 right)
    {
        Paint cloth = Woven(who.Shirt);
        var shirt = new Volume().Ball(V(0f, height * 0.28f, 0.01f), V(0.11f, 0.17f, 0.085f)).Ball(V(0f, height * 0.66f, -0.01f), V(0.12f, 0.16f, 0.085f), 0.07f)
            .Limb(left, right, 0.05f, 0.05f, 0.07f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.015f, 0.012f), 0.06f, 0.052f, 0.03f);
        // It bags over the belt, and pulls from the armpits to the last button.
        shirt.Drape(0.16f, 0.1f, 0.013f, 11, 0.4f).Rumple(height * 0.4f, 0.07f, 0.008f, 0.045f, 2f);
        foreach (float side in Sides)
            shirt.Crease(0.011f, 0.007f, V(side * 0.12f, height * 0.78f, 0.05f), V(side * 0.06f, height * 0.6f, 0.085f)).Crease(0.01f, 0.006f, V(side * 0.115f, height * 0.68f, 0.05f), V(side * 0.05f, height * 0.47f, 0.09f)).Crease(0.011f, 0.007f, V(side * 0.1f, height * 0.8f, -0.075f), V(side * 0.03f, height * 0.55f, -0.095f));
        shirt.Dress(sculpt, cloth, Cloth);
        foreach (float side in Sides) sculpt.Stain(0, "#4a4026", 0.6f, V(side * 0.125f, height * 0.72f, 0f), V(0.05f, 0.075f, 0.07f));
        // Buttons, and thread where one is gone.
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = shirt.Front(0.004f, height * (0.86f - i * 0.125f))[0], normal = shirt.Normal(at);
            if (i != 3) sculpt.Button(Horn, Dark, at, normal, 0.0062f);
            else sculpt.Stitch(shirt, Dark, 0.004f, 0.009f, 2, at, at + V(0.002f, -0.012f, 0f));
        }
        sculpt.Line(shirt, Dark, 0.0022f, shirt.Front(0.016f, height * 0.92f, 0.017f, height * 0.8f, 0.016f, height * 0.66f, 0.017f, height * 0.52f, 0.015f, height * 0.38f));
        sculpt.Line(shirt, Dark, 0.0024f, shirt.Around(V(0f, height * 0.8f, 0f), 10, 120f, 240f));

        // Trousers up to the ribs, with a belt that was made for somebody wider.
        Trousers(sculpt, who, 0.13f, 0.112f, 0.1f);
        new Volume().Ring(V(0f, 0.135f, 0.004f), 0.108f, 0.09f, 0.015f, 0.01f, 1.4f).Dress(sculpt, Belt, Fine);
        sculpt.Box(Steel, V(0f, 0.135f, 0.112f), V(0.022f, 0.018f, 0.004f), 0.003f, null, 1);
        sculpt.Box(Belt.Times(0.6f), V(0f, 0.135f, 0.1145f), V(0.014f, 0.011f, 0.0035f), 0.002f, null, 1);
        sculpt.Box(Belt, V(0.058f, 0.121f, 0.105f), V(0.034f, 0.0125f, 0.004f), 0.003f, Quaternion.Euler(0f, 28f, -24f), 1);
        Collar(sculpt, shirt, cloth, height);

        // The pocket with every pen that was ever needed. One has leaked for years.
        Vector3 pocket = shirt.Touch(V(0.058f, height * 0.68f, 0.5f), Vector3.back);
        int from = sculpt.Count;
        sculpt.Box(cloth.Times(0.9f), pocket + V(0f, 0f, 0.002f), V(0.033f, 0.036f, 0.007f), 0.005f, null, 3);
        sculpt.Stain(from, "#10152e", 0.95f, pocket + V(-0.006f, -0.018f, 0.008f), V(0.02f, 0.024f, 0.02f));
        sculpt.Stitch(shirt, Thread, 0.009f, 0.007f, 9, pocket + V(-0.033f, 0.03f, 0f), pocket + V(-0.031f, -0.036f, 0f), pocket + V(0.031f, -0.036f, 0f), pocket + V(0.033f, 0.03f, 0f));
        sculpt.Line(shirt, Ink, 0.006f, pocket + V(-0.01f, -0.036f, 0f), pocket + V(-0.012f, -0.055f, 0f), pocket + V(-0.011f, -0.072f, 0f));
        string[] inks = { "#5e1c17", "#1c2c55", "#131110", "#234a30" };
        for (int i = 0; i < inks.Length; i++) sculpt.Tube(Paint.Of(inks[i], 0.35f), 0.0046f, 6, pocket + V(-0.021f + i * 0.014f, 0.01f, 0.006f), pocket + V(-0.021f + i * 0.0145f, 0.05f + 0.009f * (i % 2), 0.007f + 0.002f * (i % 3)));

        // Badge on a cord, with a photograph.
        Paint cord = Paint.Of("#232f4a", 0.1f), blue = Paint.Of("#2a3a5e", 0.15f);
        Vector3 badge = shirt.Touch(V(-0.02f, height * 0.42f, 0.5f), Vector3.back) + V(0f, 0f, 0.008f);
        foreach (float side in Sides) Cord(sculpt, shirt, cord, V(side * 0.045f, height + 0.005f, 0f), badge + V(0f, 0.045f, 0f), 0.0035f);
        Quaternion turn = Quaternion.Euler(0f, 0f, 5f);
        sculpt.Box(Paper, badge, V(0.03f, 0.042f, 0.003f), 0.003f, turn, 1);
        sculpt.Box(blue, badge + turn * V(0f, 0.027f, 0.002f), V(0.026f, 0.009f, 0.002f), 0.001f, turn, 1);
        sculpt.Box(Paint.Of("#6f6a58", 0.1f), badge + turn * V(-0.01f, -0.003f, 0.002f), V(0.0125f, 0.0155f, 0.002f), 0.001f, turn, 1);
        sculpt.Lathe(Paint.Of("#3d2a1f", 0.1f), badge + turn * V(-0.01f, 0.0005f, 0.004f), Vector3.forward, 9, new Vector2(0.0065f, 0f), new Vector2(0f, 0.0004f));
        foreach (float y in new[] { 0.006f, -0.003f, -0.024f, -0.031f }) sculpt.Box(Dark, badge + turn * V(y < -0.02f ? 0f : 0.0145f, y, 0.003f), V(y < -0.02f ? 0.021f : 0.008f, 0.0012f, 0.0006f), 0.0004f, turn, 1);
    }

    // It hangs over the belly like a tent. Somebody used to mend it.
    static void Jumper(Sculpt sculpt, Person who, float height, Vector3 left, Vector3 right)
    {
        Paint wool = Knitted(who.Shirt), rib = wool.Times(0.66f);
        Volume Whole()
        {
            var made = new Volume().Ball(V(0f, height * 0.36f, 0.07f), V(0.24f, 0.19f, 0.236f)).Ball(V(0f, height * 0.68f, 0f), V(0.218f, 0.165f, 0.142f), 0.07f)
                .Limb(left, right, 0.066f, 0.066f, 0.07f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.02f, 0.004f), 0.082f, 0.072f, 0.03f).Ring(V(0f, 0.004f, 0.02f), 0.215f, 0.21f, 0.022f, 0.09f, 2.2f);
            // Pulled tight over the belly, loose everywhere else.
            made.Drape(0.03f, 0.07f, 0.02f, 13, 1.3f);
            foreach (float side in Sides)
                made.Crease(0.015f, 0.011f, V(side * 0.21f, height * 0.74f, 0.08f), V(side * 0.13f, height * 0.6f, 0.2f)).Crease(0.014f, 0.01f, V(side * 0.225f, height * 0.62f, 0.05f), V(side * 0.17f, height * 0.46f, 0.21f))
                    .Crease(0.016f, 0.012f, V(side * 0.19f, height * 0.72f, -0.1f), V(side * 0.05f, height * 0.5f, -0.14f)).Crease(0.015f, 0.01f, V(side * 0.21f, height * 0.5f, -0.06f), V(side * 0.07f, height * 0.3f, -0.15f));
            return made.Crease(0.015f, 0.009f, V(-0.1f, height * 0.83f, 0.12f), V(0f, height * 0.77f, 0.15f), V(0.1f, height * 0.83f, 0.12f));
        }
        Vector3 below = V(0f, -0.012f, 0.03f), slope = V(0f, -1f, 0.06f);
        Volume jumper = Whole();
        // The trousers go up inside it, so there is cloth from every side.
        Whole().Cut(below, slope).Dress(sculpt, wool, 0.034f, 1.1f);
        // What he ate, and what he leaned against.
        sculpt.Stain(0, "#1a1710", 0.7f, V(0.05f, height * 0.42f, 0.3f), V(0.06f, 0.045f, 0.07f));
        sculpt.Stain(0, "#14160f", 0.6f, V(0f, 0f, 0.05f), V(0.32f, 0.05f, 0.32f));
        var hem = new Vector3[41];
        for (int i = 0; i < hem.Length; i++)
        {
            // Along the slanted edge itself, a finger above it.
            float angle = i * 2f * Mathf.PI / (hem.Length - 1);
            Vector3 outward = V(Mathf.Sin(angle), 0.06f * Mathf.Cos(angle), Mathf.Cos(angle)).normalized;
            hem[i] = jumper.Touch(below + Vector3.up * 0.012f + outward * 0.6f, -outward);
        }
        sculpt.Tube(rib, hem, _ => 0.0125f, 7);
        new Volume().Ring(V(0f, height + 0.025f, 0.004f), 0.069f, 0.066f, 0.014f, 0.01f, 1.4f).Fold(p => 0.002f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 30f)).Dress(sculpt, rib, Fine);
        // The collar of a shirt that nobody was meant to see.
        Points(sculpt, jumper, Woven(Paint.Of("#7c776a", 0.1f)), height + 0.012f);
        // Moths, repairs, two colours of thread.
        sculpt.Patch(jumper, Woven(Paint.Of("#4b3a26", 0.08f)), Thread, V(-0.115f, height * 0.36f, 0.26f), V(0.97f, 0.12f, 0.25f), V(-0.12f, 0.97f, 0.1f), 0.036f, 4);
        Vector3[] tear = jumper.Front(0.1f, height * 0.72f, 0.108f, height * 0.65f, 0.105f, height * 0.58f);
        sculpt.Line(jumper, Dark, 0.007f, tear);
        sculpt.Stitch(jumper, Red, 0.0095f, 0.024f, 8, tear);
        foreach (Vector3 hole in new[] { V(-0.05f, height * 0.7f, 0.5f), V(-0.066f, height * 0.655f, 0.5f), V(0.15f, height * 0.3f, 0.6f) })
        {
            Vector3 at = jumper.Touch(hole, Vector3.back), normal = jumper.Normal(at);
            sculpt.Lathe(Dark, at + normal * 0.001f, normal, 7, new Vector2(0.0065f, 0f), new Vector2(0f, 0.0003f));
        }
        Trousers(sculpt, who, 0.06f, 0.18f, 0.15f);
    }

    static void Holiday(Sculpt sculpt, Person who, float height, Vector3 left, Vector3 right)
    {
        var shirt = new Volume().Ball(V(0f, height * 0.3f, 0.012f), V(0.125f, 0.14f, 0.105f)).Ball(V(0f, height * 0.66f, 0f), V(0.125f, 0.13f, 0.09f), 0.07f)
            .Limb(left, right, 0.05f, 0.05f, 0.06f).Limb(V(0f, height - 0.03f, 0f), V(0f, height + 0.01f, 0f), 0.055f, 0.05f, 0.03f).Ring(V(0f, 0.01f, 0f), 0.122f, 0.1f, 0.018f, 0.05f, 1.4f);
        shirt.Drape(0.04f, 0.1f, 0.017f, 10, 2.1f).Rumple(height * 0.5f, 0.06f, 0.006f, 0.04f, 1f).Cut(V(0f, -0.005f, 0f), Vector3.down);
        shirt.Dress(sculpt, who.Shirt, Cloth * 0.92f);
        // Buttoned one hole too far, all day long.
        sculpt.Line(shirt, Dark, 0.0026f, shirt.Front(0.012f, height * 0.88f, 0.014f, height * 0.7f, 0.004f, height * 0.4f, 0.012f, height * 0.2f, 0.022f, 0.012f));
        foreach (float y in new[] { 0.62f, 0.16f, 0.05f })
        {
            Vector3 at = shirt.Front(0.004f, height * y)[0];
            sculpt.Button(Horn, Dark, at, shirt.Normal(at), 0.0065f);
        }
        Trousers(sculpt, who, 0.04f, 0.115f, 0.095f);
        // A neck pillow for a flight of three hours, twice the size of the neck. It has been slept on, and bitten.
        var pillow = new Volume();
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Lerp(28f, 332f, i / 12f) * Mathf.Deg2Rad, b = Mathf.Lerp(28f, 332f, (i + 1) / 12f) * Mathf.Deg2Rad;
            pillow.Limb(V(Mathf.Sin(a) * 0.1f, height + 0.012f, Mathf.Cos(a) * 0.1f), V(Mathf.Sin(b) * 0.1f, height + 0.012f, Mathf.Cos(b) * 0.1f), 0.049f, 0.049f, 0.01f);
        }
        pillow.Fold(p => 0.005f * (0.5f - Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.x, p.z) * 8f + p.y * 20f))));
        Vector3[] welt = pillow.Around(V(0f, height + 0.014f, 0f), 24, 36f, 324f);
        pillow.Crease(0.006f, 0.005f, welt);
        int from = sculpt.Count;
        pillow.Dress(sculpt, Paint.Of("#4a4560", 0.08f).Worn(Pattern.Cloth, 0.45f, 2.5f), 0.028f);
        sculpt.Stain(from, "#211d1c", 0.65f, V(-0.09f, height + 0.03f, 0.05f), V(0.05f, 0.05f, 0.06f));
        sculpt.Stitch(pillow, Thread, 0.016f, 0.013f, 6, welt);
        // Camera, heavier than its owner.
        Vector3 camera = shirt.Touch(V(0f, height * 0.36f, 0.5f), Vector3.back) + V(0f, 0f, 0.028f);
        foreach (float side in Sides) Cord(sculpt, shirt, Belt, V(side * 0.085f, height - 0.035f, 0.06f), camera + V(side * 0.068f, 0.025f, -0.01f), 0.005f);
        sculpt.Box(Black.Worn(Pattern.Leather, 0.5f, 4f), camera, V(0.07f, 0.036f, 0.026f), 0.01f);
        sculpt.Box(Steel.Times(0.7f), camera + V(0f, 0.038f, 0f), V(0.069f, 0.0085f, 0.025f), 0.005f, null, 1);
        sculpt.Box(Black, camera + V(0f, 0.052f, 0f), V(0.025f, 0.012f, 0.02f), 0.006f, null, 1);
        sculpt.Box(Glass, camera + V(0f, 0.053f, 0.019f), V(0.014f, 0.006f, 0.002f), 0.001f, null, 1);
        sculpt.Lathe(Black, camera + V(0f, -0.002f, 0.02f), Vector3.forward, 18, new Vector2(0.037f, 0f), new Vector2(0.037f, 0.018f), new Vector2(0.0345f, 0.02f), new Vector2(0.0345f, 0.024f), new Vector2(0.037f, 0.026f), new Vector2(0.037f, 0.045f), new Vector2(0.042f, 0.047f), new Vector2(0.042f, 0.062f), new Vector2(0.034f, 0.062f), new Vector2(0.034f, 0.05f));
        sculpt.Lathe(Glass, camera + V(0f, -0.002f, 0.074f), Vector3.forward, 18, new Vector2(0.035f, 0f), new Vector2(0.02f, 0.006f), new Vector2(0f, 0.008f));
        sculpt.Lathe(Steel, camera + V(-0.045f, 0.045f, 0f), Vector3.up, 10, new Vector2(0.011f, 0f), new Vector2(0.011f, 0.008f), new Vector2(0f, 0.009f));
        sculpt.Box(Red, camera + V(0.048f, 0.048f, 0f), V(0.007f, 0.004f, 0.007f), 0.003f, null, 1);
    }

    // Stuffed as far as the seams would go.
    static void Muscles(Sculpt sculpt, Person who, float height, float shoulder)
    {
        Volume Whole(float grow)
        {
            var body = new Volume().Ball(V(0f, height * 0.25f, 0f), V(0.128f + grow, 0.17f, 0.092f + grow)).Ball(V(0f, height * 0.72f, -0.012f), V(0.262f + grow, 0.155f + grow, 0.135f + grow), 0.09f);
            foreach (float side in Sides)
            {
                body.Ball(V(side * 0.105f, height * 0.72f, 0.085f), V(0.112f, 0.08f, 0.07f) + Vector3.one * grow, 0.018f, Quaternion.Euler(0f, 0f, side * 8f));
                body.Limb(V(side * 0.035f, height + 0.035f, -0.015f), V(side * shoulder * 0.8f, height - 0.035f, -0.01f), 0.05f + grow, 0.07f + grow, 0.05f);
                for (int i = 0; i < 3; i++) body.Ball(V(side * 0.036f, height * (0.44f - i * 0.115f), 0.083f - i * 0.004f), V(0.036f, 0.026f, 0.022f) + Vector3.one * grow * 0.7f, 0.014f);
                body.Ball(V(side * 0.09f, height * 0.72f, -0.1f), V(0.085f, 0.1f, 0.05f) + Vector3.one * grow, 0.02f);
            }
            return body;
        }
        // Opened from the throat down, and closed again.
        Volume bare = Whole(0f);
        Vector3[] seam = bare.Front(0.004f, height * 0.99f, -0.003f, height * 0.93f, 0.003f, height * 0.87f, 0f, height * 0.8f, 0.002f, height * 0.72f);
        bare.Crease(0.006f, 0.004f, seam).Dress(sculpt, Hide(who.Skin), Cloth * 1.12f);
        sculpt.Line(bare, Dark, 0.004f, seam);
        sculpt.Stitch(bare, Dark, 0.0155f, 0.021f, 11, seam);
        // A vest that is mostly armhole, and too often too wet.
        Volume vest = Whole(0.007f).CarveBall(V(0f, height + 0.05f, 0.08f), V(0.092f, 0.16f, 0.2f), 0.02f);
        foreach (float side in Sides) vest.CarveBall(V(side * 0.3f, height * 0.74f, 0f), V(0.155f, 0.21f, 0.3f), 0.02f);
        vest.Rumple(height * 0.13f, 0.06f, 0.011f, 0.032f, 0.7f);
        foreach (float side in Sides) vest.Crease(0.012f, 0.007f, V(side * 0.13f, height * 0.62f, 0.12f), V(side * 0.02f, height * 0.56f, 0.12f));
        vest.Cut(V(0f, 0.02f, 0f), Vector3.down);
        int from = sculpt.Count;
        vest.Dress(sculpt, Woven(who.Shirt), Cloth * 0.92f);
        sculpt.Stain(from, "#260d16", 0.72f, V(0f, height * 0.74f, 0.15f), V(0.05f, 0.17f, 0.1f));
        sculpt.Stain(from, "#260d16", 0.6f, V(0f, height * 0.7f, -0.14f), V(0.07f, 0.2f, 0.08f));
        // Five more, counted in chalk.
        Paint chalk = Paint.Of("#9a8f86", 0.05f);
        for (int i = 0; i < 4; i++)
        {
            float x = 0.048f + i * 0.011f;
            sculpt.Line(vest, chalk, 0.004f, vest.Front(x, height * 0.79f, x + 0.002f, height * 0.75f, x, height * 0.71f));
        }
        sculpt.Line(vest, chalk, 0.004f, vest.Front(0.038f, height * 0.725f, 0.062f, height * 0.75f, 0.09f, height * 0.775f));
        Trousers(sculpt, who, 0.05f, 0.13f, 0.1f);
    }

    static void Trousers(Sculpt sculpt, Person who, float waist, float x, float z)
    {
        var trousers = new Volume().Ball(V(0f, 0.02f, 0f), V(x * 1.06f, waist + 0.09f, z * 1.08f)).Limb(V(-x * 0.55f, -0.03f, 0f), V(x * 0.55f, -0.03f, 0f), 0.068f, 0.068f, 0.06f);
        // Everything pulls towards the middle.
        foreach (float side in Sides)
            foreach (float y in new[] { 0.02f, -0.03f })
                trousers.Crease(0.013f, 0.007f, V(side * 0.022f, y * 0.7f - 0.015f, z * 1.12f), V(side * x * 0.85f, y + 0.02f, z * 0.85f));
        trousers.Crease(0.005f, 0.005f, V(0f, waist, z * 1.15f), V(0f, -0.05f, z * 1.15f)).Crease(0.008f, 0.009f, V(0f, waist * 0.6f, -z * 1.15f), V(0f, -0.06f, -z)).Cut(V(0f, waist, 0f), Vector3.up);
        trousers.Dress(sculpt, Woven(who.Pants), Cloth);
        if (who.Role != Role.Nerd) return;
        // Pockets.
        foreach (float side in Sides) sculpt.Line(trousers, Dark, 0.0035f, trousers.Front(side * 0.062f, 0.1f, side * 0.076f, 0.075f, side * 0.088f, 0.05f));
    }

    static void Cord(Sculpt sculpt, Volume over, Paint paint, Vector3 from, Vector3 to, float thick)
    {
        var path = new Vector3[8];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 straight = Vector3.Lerp(from, to, i / (path.Length - 1f));
            path[i] = i == path.Length - 1 ? to : over.Touch(V(straight.x, straight.y, 0.5f), Vector3.back) + V(0f, 0f, thick);
        }
        sculpt.Tube(paint, path, _ => thick, 5);
    }

    // The band around the neck, and two points that never lay flat.
    static void Collar(Sculpt sculpt, Volume shirt, Paint paint, float height)
    {
        new Volume().Ring(V(0f, height + 0.016f, 0.008f), 0.054f, 0.054f, 0.0115f, 0.01f, 1.7f).CarveBall(V(0f, height + 0.03f, 0.07f), V(0.022f, 0.04f, 0.03f), 0.004f).Dress(sculpt, paint, 0.0165f);
        Points(sculpt, shirt, paint, height);
    }

    static void Points(Sculpt sculpt, Volume shirt, Paint paint, float height)
    {
        foreach (float side in Sides)
        {
            // A leaf of cloth: from the band down to a point, thickest just inside its edge.
            float curl = side > 0f ? 0.012f : 0.004f;
            int from = sculpt.Count;
            sculpt.Sheet(paint, (r, c) =>
            {
                float x = Mathf.Lerp(Mathf.Lerp(0.02f, 0.036f, r), Mathf.Lerp(0.046f, 0.074f, r), c), y = Mathf.Lerp(0.004f, Mathf.Lerp(-0.074f, -0.036f, c), r);
                Vector3 at = shirt.Touch(V(side * x, height + y, 0.5f), Vector3.back), normal = shirt.Normal(at);
                bool isEdge = r == 1f || c == 0f || c == 1f;
                return (at + normal * (isEdge ? -0.001f : 0.0075f + curl * r * r * (1f - c)), isEdge ? (normal + V(side * (c - 0.5f), r - 0.5f > 0.4f ? -1f : 0f, 0f)).normalized : normal);
            }, 9, 7);
            sculpt.Shade(from, (p, _, c) => c * (0.88f + 0.12f * Needle.Blotch(p, 80f)));
        }
    }
}
