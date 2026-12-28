using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// For the tasks of the kitchen, the torture room and the cellar.
public static class ChoreDeep
{
    public const string Spices = "Chore spice stand", Ladle = "Chore tasting spoon", Ham = "Chore runaway ham", KettleLid = "Chore kettle lid", LidStick = "Chore lid stick", KeyRing = "Chore key ring", Strap = "Chore rack strap", Guest = "Chore rack guest", Cradle = "Chore barrel cradle", Flood = "Chore flood", Boards = "Chore flood boards", Pour = "Chore bucket pour", Eyes = "Chore drowned eyes";
    public static string Bit(int kind) => $"Chore spice {kind}";
    public static string Face(int body) => $"Chore spoon face {body}";
    public static string Key(int i) => $"Chore maiden key {i}";

    // The top of the stand and where its bowls are; the rim of the kettle of ChoreDining.
    public const float SpicesHigh = 0.8f, KettleRim = 0.62f, KettleHalf = 0.41f;
    public static Vector3 BowlAt(int i) => V((i % 2 - 0.5f) * 0.3f, SpicesHigh, (i / 2 - 0.5f) * 0.26f);
    // Over whom the strap goes: how far to his middle and how high there.
    const float StrapLong = 0.42f, StrapHigh = 0.23f;

    static readonly Paint Oak = Paint.Of("#4a3322", 0.22f).With(Pattern.Wood, "#1d120b", 1f), Clay = Paint.Of("#8a5a3c", 0.4f), Salt = Paint.Of("#d9d6cc", 0.3f), Pepper = Paint.Of("#9c1a12", 0.6f), Green = Paint.Of("#45602a", 0.4f), Lemon = Paint.Of("#d9b32a", 0.5f), Pulp = Paint.Of("#e6d587", 0.7f), Honey = Paint.Of("#b06a12", 0.92f),
        Silver = Paint.Of("#a9a69c", 0.85f, 0.85f), Dull = Paint.Of("#5c5a57", 0.5f, 0.65f).With(Pattern.Metal, "#33291f", 3f), Brass = Paint.Of("#8a6a34", 0.5f, 0.75f), Black = Paint.Of("#1a1918", 0.35f, 0.45f).With(Pattern.Metal, "#0b0a0a", 0.7f), Raw = Paint.Of("#8e3d38", 0.62f), Fat = Paint.Of("#cdb299", 0.5f).With(Pattern.Skin, "#a07a66", 1f), Bone = Paint.Of("#cfc4a6", 0.35f), Hoof = Paint.Of("#2a201a", 0.4f),
        Leather = Paint.Of("#3f2617", 0.3f).With(Pattern.Leather, "#1a0f09", 4f), Linen = Paint.Of("#8f8876", 0.03f).With(Pattern.Cloth, "#4d4738", 1f), Stained = Paint.Of("#4b2620", 0.05f), Water = Paint.Of("#0b1218", 0.97f), Foam = Paint.Of("#54666c", 0.8f), Pale = Paint.Of("#cdd3bd", 0.9f, 0f, 0.35f), Pupil = Paint.Of("#070606", 0.8f);

    public static GameObject[] All() => new[] { SpicesModel(), LadleModel(), HamModel(), LidModel(), StickModel(), RingModel(), StrapModel(), GuestModel(), CradleModel(), FloodModel(), BoardsModel(), PourModel(), EyesModel() }
        .Concat(Enumerable.Range(0, SeasonSoup.Kinds).Select(BitModel)).Concat(Enumerable.Range(0, Crew.Most).Select(FaceModel)).Concat(Enumerable.Range(0, MaidenKeys.Many).Select(KeyModel)).ToArray();

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Part", null, Vector3.zero, s);
        return model.Save();
    }

    static void Egg(Sculpt s, Paint paint, Vector3 middle, Vector3 half, int rows = 4, int sides = 7, Quaternion? turn = null) => DrugParts.Egg(s, paint, middle, half, turn, rows, sides);

    // ---- The soup

    // Four clay bowls, each full of what one knows at once.
    static GameObject SpicesModel()
    {
        Seed(1601);
        var s = new Sculpt();
        Lean.Slab(s, Oak, V(0f, SpicesHigh - 0.02f, 0f), V(0.33f, 0.02f, 0.29f), 0.006f);
        foreach (float x in Sides) foreach (float z in Sides) s.Prism(Oak.Times(0.8f), V(x * 0.29f, 0f, z * 0.25f), H(0.022f, 0.022f), V(x * 0.26f, SpicesHigh - 0.04f, z * 0.22f), H(0.028f, 0.028f));
        s.Beam(Oak.Times(0.75f), V(-0.28f, 0.22f, 0f), V(0.28f, 0.22f, 0f), 0.035f, 0.025f);
        for (int i = 0; i < SeasonSoup.Kinds; i++)
        {
            Vector3 at = BowlAt(i);
            s.Lathe(Clay.Times(0.85f + 0.1f * i), at, Vector3.up, 12, H(0.05f, 0f), H(0.095f, 0.06f), H(0.1f, 0.075f), H(0.09f, 0.075f), H(0.08f, 0.055f));
            if (i == 0) s.Lathe(Salt, at, Vector3.up, 10, H(0.088f, 0.06f), H(0.045f, 0.095f), H(0f, 0.115f));
            else if (i == 3)
            {
                s.Lathe(Honey, at, Vector3.up, 12, H(0.09f, 0.066f), H(0f, 0.068f));
                Lean.Cord(s, Oak, new[] { at + V(0.02f, 0.06f, 0f), at + V(0.12f, 0.2f, 0.03f) }, _ => 0.007f, 5);
            }
            else for (int k = 0; k < 5; k++) Spice(s, i, at + Quaternion.Euler(0f, k * 72f, 0f) * V(k == 4 ? 0f : 0.045f, 0.075f + (k == 4 ? 0.03f : 0f), 0f), Quaternion.Euler(R(-20f, 20f), R(0f, 360f), 0f));
        }
        return One(Spices, s);
    }

    static void Spice(Sculpt s, int kind, Vector3 at, Quaternion turn)
    {
        if (kind == 1)
        {
            Lean.Cord(s, Pepper, new[] { at + turn * V(0f, 0f, 0.05f), at + turn * V(0f, 0.006f, 0.015f), at + turn * V(0f, 0.002f, -0.03f), at + turn * V(0.014f, -0.012f, -0.075f) }, t => 0.021f * (1f - 0.9f * t), 6);
            Lean.Cord(s, Green, new[] { at + turn * V(0f, 0f, 0.05f), at + turn * V(0f, 0.012f, 0.072f) }, _ => 0.004f, 4);
            return;
        }
        Vector3 up = turn * Vector3.up;
        s.Lathe(Lemon, at - up * 0.03f, up, 10, H(0f, 0f), H(0.022f, 0.01f), H(0.033f, 0.034f));
        s.Lathe(Pulp, at - up * 0.03f, up, 10, H(0.033f, 0.034f), H(0f, 0.035f));
        for (int i = 0; i < 4; i++) Lean.Stroke(s, Salt, at + up * 0.0055f, at + up * 0.0055f + turn * Quaternion.Euler(0f, i * 90f, 0f) * V(0.029f, 0f, 0f), up, 0.003f);
    }

    // What flies into the soup.
    static GameObject BitModel(int kind)
    {
        Seed(1610 + kind);
        var s = new Sculpt();
        if (kind == 0) for (int i = 0; i < 9; i++) s.Box(Salt, V(R(-0.05f, 0.05f), R(-0.04f, 0.04f), R(-0.05f, 0.05f)), Vector3.one * R(0.004f, 0.009f), 0f, Quaternion.Euler(i * 40f, i * 70f, 0f));
        else if (kind == 3) Lean.Cord(s, Honey, new[] { V(0f, 0.09f, 0f), V(0.004f, 0.03f, 0f), V(0f, -0.02f, 0f), V(0f, -0.055f, 0f) }, t => Mathf.Lerp(0.004f, 0.022f, t * t), 7);
        else Spice(s, kind, Vector3.zero, Quaternion.identity);
        return One(Bit(kind), s);
    }

    // The middle of its bowl is the origin, open to +y, and the handle goes up to -z.
    static GameObject LadleModel()
    {
        var s = new Sculpt();
        s.Lathe(Silver, V(0f, -0.028f, 0f), Vector3.up, 16, H(0f, 0f), H(0.034f, 0.006f), H(0.056f, 0.024f), H(0.062f, 0.036f), H(0.058f, 0.036f), H(0.05f, 0.024f), H(0.03f, 0.009f), H(0f, 0.005f));
        Lean.Cord(s, Silver.Times(0.8f), new[] { V(0f, 0.005f, -0.058f), V(0f, 0.03f, -0.1f), V(0f, 0.036f, -0.3f), V(0f, 0.02f, -0.36f), V(0f, 0.004f, -0.35f) }, _ => 0.007f, 6);
        return One(Ladle, s);
    }

    // As the bowl of the spoon shows it: broad, and with one of four looks. It looks along z.
    static GameObject FaceModel(int body)
    {
        Person who = TripBodies.Of((Speaker)body);
        var model = new Model(Face(body));
        var s = new Sculpt();
        const float wide = 0.041f, high = 0.047f;
        Egg(s, who.Skin, Vector3.zero, V(wide, high, 0.012f), 6, 12);
        Egg(s, who.Hair, V(0f, 0.018f, -0.003f), V(wide * 1.08f, high * 0.78f, 0.011f), 5, 12);
        foreach (float side in Sides) Egg(s, who.Skin.Times(0.85f), V(side * wide, -0.002f, -0.002f), V(0.007f, 0.011f, 0.005f), 3, 6);
        Egg(s, who.Skin.Times(1.1f), V(0f, -0.006f, 0.013f), V(0.0075f * who.Nose, 0.011f, 0.007f), 3, 6);
        model.Part("Head", null, Vector3.zero, s);
        for (int i = 0; i < SeasonSoup.Kinds; i++) model.Part($"Look {i}", null, Vector3.zero, Look(i, who));
        return model.Save();
    }

    // Bored without salt, blue with cold without pepper, sick of the sweet without lemon, and drawn together by the sour without honey.
    static Sculpt Look(int kind, Person who)
    {
        var s = new Sculpt();
        const float front = 0.0135f;
        void Line(Paint paint, float thick, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++) Lean.Stroke(s, paint, V(points[i - 1].x, points[i - 1].y, front + 0.001f), V(points[i].x, points[i].y, front + 0.001f), Vector3.forward, thick * 0.55f);
        }
        void Blush(string hue, float x, float y, float wide, float high) => Egg(s, Paint.Of(hue, 0.3f), V(x, y, 0.0075f), V(wide, high, 0.0045f), 3, 8);
        Paint brow = who.Hair.Times(0.7f), dark = Pupil, lip = Paint.Of("#6e2b28", 0.4f);
        foreach (float side in Sides)
        {
            Vector2 eye = H(side * 0.0155f, 0.008f);
            void Ball(float size, float up) { Egg(s, Salt, V(eye.x, eye.y, 0.009f), V(0.0085f, 0.0085f * size, 0.005f), 3, 8); Egg(s, dark, V(eye.x, eye.y + up, 0.0132f), V(0.0032f, 0.0032f, 0.0015f), 3, 6); }
            if (kind == 0)
            {
                Ball(0.75f, -0.002f);
                Egg(s, who.Skin.Times(0.8f), V(eye.x, eye.y + 0.0045f, 0.0105f), V(0.0098f, 0.0055f, 0.005f), 3, 8);
                Line(brow, 0.003f, eye + H(-0.009f, 0.013f), eye + H(0.009f, 0.013f));
            }
            else if (kind == 1)
            {
                Ball(1.15f, 0f);
                Blush("#7a96c4", side * 0.022f, -0.013f, 0.012f, 0.009f);
                Line(Salt, 0.0045f, eye + H(-side * 0.008f, 0.018f), eye + H(side * 0.009f, 0.012f));
            }
            else if (kind == 2)
            {
                Ball(1.05f, 0.0045f);
                Blush("#87a05a", side * 0.021f, -0.014f, 0.013f, 0.011f);
                Line(brow, 0.003f, eye + H(-side * 0.008f, 0.012f), eye + H(side * 0.009f, 0.017f));
            }
            else
            {
                Line(dark, 0.0028f, eye + H(side * 0.009f, 0.006f), eye + H(-side * 0.005f, 0f), eye + H(side * 0.009f, -0.006f));
                Line(brow, 0.0035f, eye + H(-side * 0.009f, 0.007f), eye + H(side * 0.009f, 0.013f));
            }
        }
        if (kind == 0) Line(lip, 0.0035f, H(-0.013f, -0.024f), H(0.013f, -0.025f));
        if (kind == 1)
        {
            // Teeth that do not meet.
            Egg(s, dark, V(0f, -0.024f, 0.0105f), V(0.0145f, 0.006f, 0.003f), 3, 8);
            for (int i = 0; i < 5; i++) Lean.Slab(s, Salt, V((i - 2f) * 0.005f, -0.0235f + (i % 2 == 0 ? 0.0022f : -0.0022f), front + 0.0005f), V(0.0021f, 0.0024f, 0.0008f), 0.0004f);
        }
        if (kind == 2)
        {
            Egg(s, dark, V(0f, -0.021f, 0.0105f), V(0.012f, 0.0055f, 0.003f), 3, 8);
            Egg(s, Paint.Of("#b0464a", 0.7f), V(0.002f, -0.031f, 0.0125f), V(0.007f, 0.011f, 0.003f), 4, 8);
        }
        if (kind == 3)
        {
            Egg(s, lip, V(0f, -0.022f, 0.013f), V(0.006f, 0.006f, 0.004f), 3, 8);
            Egg(s, dark, V(0f, -0.022f, 0.0168f), V(0.002f, 0.002f, 0.001f), 3, 5);
            for (int i = 0; i < 6; i++) { Vector2 way = H(Mathf.Cos(i * Mathf.PI / 3f), Mathf.Sin(i * Mathf.PI / 3f)); Line(who.Skin.Times(0.6f), 0.0013f, H(0f, -0.022f) + way * 0.0075f, H(0f, -0.022f) + way * 0.012f); }
        }
        return s;
    }

    // ---- The meat

    // A leg of pork on its own foot. Origin below the hoof, and the cut looks to +z.
    static GameObject HamModel()
    {
        Seed(1620);
        var s = new Sculpt();
        foreach (float side in Sides) Lean.Cord(s, Hoof, new[] { V(side * 0.014f, 0.002f, 0.035f), V(side * 0.014f, 0.03f, 0.012f), V(side * 0.01f, 0.06f, 0f) }, t => Mathf.Lerp(0.014f, 0.02f, t), 6);
        Lean.Cord(s, Fat, new[] { V(0f, 0.05f, 0f), V(0f, 0.12f, -0.01f), V(0f, 0.18f, -0.025f), V(0f, 0.27f, -0.02f), V(0f, 0.37f, 0.005f), V(0f, 0.46f, 0.02f), V(0f, 0.5f, 0.03f) }, t => t < 0.3f ? Mathf.Lerp(0.026f, 0.034f, t / 0.3f) : Mathf.Lerp(0.034f, 0.118f, Mathf.Sin((t - 0.3f) / 0.7f * Mathf.PI * 0.62f)), 11);
        Vector3 cut = V(0f, 0.505f, 0.035f), way = V(0f, 0.9f, 0.42f).normalized;
        s.Lathe(Fat.Times(1.1f), cut - way * 0.03f, way, 14, H(0.112f, 0f), H(0.107f, 0.034f), H(0.094f, 0.038f));
        s.Lathe(Raw, cut - way * 0.03f, way, 14, H(0.094f, 0.038f), H(0.06f, 0.043f), H(0.024f, 0.043f));
        s.Lathe(Bone, cut - way * 0.03f, way, 9, H(0.026f, 0.036f), H(0.025f, 0.058f), H(0.016f, 0.06f), H(0.01f, 0.052f), H(0f, 0.05f));
        return One(Ham, s);
    }

    // It turns on the back of the rim, and lies over the kettle to +z.
    static GameObject LidModel()
    {
        var s = new Sculpt();
        s.Lathe(Black, V(0f, 0f, KettleHalf), Vector3.up, 24, H(0.43f, 0f), H(0.43f, 0.014f), H(0.3f, 0.05f), H(0.1f, 0.072f), H(0f, 0.074f));
        s.Lathe(Black.Times(0.5f), V(0f, 0f, KettleHalf), Vector3.up, 24, H(0f, 0.05f), H(0.28f, 0.032f), H(0.43f, 0f));
        Lean.Cord(s, Dull, new[] { V(-0.06f, 0.066f, KettleHalf), V(-0.05f, 0.115f, KettleHalf), V(0.05f, 0.115f, KettleHalf), V(0.06f, 0.066f, KettleHalf) }, _ => 0.011f, 6);
        Lean.Cord(s, Dull, new[] { V(-0.14f, 0.012f, 0.8f), V(-0.12f, 0.02f, 0.86f), V(0.12f, 0.02f, 0.86f), V(0.14f, 0.012f, 0.8f) }, _ => 0.011f, 6);
        return One(KettleLid, s);
    }

    // From the rim to the lid that is up.
    static GameObject StickModel()
    {
        var s = new Sculpt();
        Lean.Cord(s, Oak.Times(1.4f), new[] { V(0f, 0f, 0f), V(0.012f, 0.22f, 0f), V(-0.008f, 0.45f, 0f), V(0f, 0.7f, 0f) }, t => Mathf.Lerp(0.018f, 0.013f, t), 6);
        return One(LidStick, s);
    }

    // ---- The torture room

    // The bow is the origin, the bit is at +z and looks down.
    static GameObject KeyModel(int i)
    {
        var s = new Sculpt();
        Paint iron = (i % 2 == 0 ? Dull : Brass).Times(0.75f + 0.1f * i);
        Ironwork.Hoop(s, iron, V(0f, 0f, -0.012f), Vector3.up, 0.015f + 0.0015f * (i % 3), 0.0035f, 10, 5);
        Lean.Cord(s, iron, 0.0042f, 6, V(0f, 0f, 0.002f), V(0f, 0f, 0.075f));
        // Not one of them has the teeth of another.
        for (int k = 0; k < 3; k++) Lean.Slab(s, iron, V(0f, -0.004f - 0.0035f * (1 + (i * (k + 2) + k) % 3), 0.052f + k * 0.0085f), V(0.0018f, 0.0035f * (1 + (i * (k + 2) + k) % 3), 0.003f), 0.0004f);
        return One(Key(i), s);
    }

    static GameObject RingModel()
    {
        var s = new Sculpt();
        Ironwork.Hoop(s, Dull, Vector3.zero, Vector3.forward, 0.055f, 0.0042f, 20, 5);
        return One(KeyRing, s);
    }

    // From its hinge at the edge over to the middle of whoever lies there, along z, with a buckle on it.
    static GameObject StrapModel()
    {
        var s = new Sculpt();
        Vector3 On(float t) => V(0f, StrapHigh * Mathf.Sin(Mathf.Pow(t, 0.75f) * Mathf.PI / 2f), t * StrapLong);
        const int pieces = 7;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 a = On(i / (float)pieces), b = On((i + 1f) / pieces);
            Lean.Slab(s, Leather, (a + b) / 2f, V(0.034f, 0.005f, (b - a).magnitude / 2f + 0.002f), 0.002f, Quaternion.LookRotation(b - a));
        }
        Vector3 at = On(0.4f), along = (On(0.47f) - On(0.33f)).normalized;
        Quaternion turn = Quaternion.LookRotation(along);
        foreach (float side in Sides)
        {
            Lean.Slab(s, Dull, at + turn * V(side * 0.043f, 0.009f, 0f), V(0.006f, 0.005f, 0.036f), 0.002f, turn);
            Lean.Slab(s, Dull, at + turn * V(0f, 0.009f, side * 0.032f), V(0.045f, 0.005f, 0.006f), 0.002f, turn);
        }
        Lean.Cord(s, Brass, 0.0035f, 5, at + turn * V(0f, 0.013f, -0.03f), at + turn * V(0f, 0.017f, 0.036f));
        // What is left over of it, through the loop.
        Lean.Slab(s, Leather.Times(0.8f), at + turn * V(0f, 0.016f, -0.09f), V(0.028f, 0.004f, 0.055f), 0.002f, turn * Quaternion.Euler(4f, 0f, 0f));
        return One(Strap, s);
    }

    // On the bed of the rack, under a sheet that was white: the feet at +x, and the head in a sack.
    static GameObject GuestModel()
    {
        Seed(1630);
        var model = new Model(Guest);
        var s = new Sculpt();
        HallFurniture.Soft(s, Linen, 13, 9, (r, c) =>
        {
            float x = Mathf.Lerp(-0.92f, 0.8f, r), z = Mathf.Lerp(1f, -1f, c), half = Mathf.Lerp(0.31f, 0.22f, r);
            float chest = Mathf.Exp(-(x + 0.62f) * (x + 0.62f) / 0.07f), feet = Mathf.Exp(-(x - 0.7f) * (x - 0.7f) / 0.006f), legs = Mathf.Clamp01((x + 0.1f) * 3f) * 0.03f * Mathf.Cos(z * Mathf.PI * 1.3f);
            return V(x, (0.1f + 0.075f * chest + 0.1f * feet - legs) * Mathf.Sqrt(Mathf.Max(0f, 1f - z * z)) + 0.005f * Mathf.Sin(x * 19f + z * 6f) * (1f - Mathf.Abs(z)), z * half);
        }, (r, c) => Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(c * Mathf.PI)));
        s.Shade(0, (at, way, color) => Color.Lerp(color, Stained.Color, 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.22f, 1631) - 0.56f) * 6f)));
        model.Part("Body", null, Vector3.zero, s);
        var head = new Sculpt();
        Egg(head, Linen.Times(0.9f), V(-0.14f, 0.045f, 0f), V(0.135f, 0.105f, 0.095f), 6, 9);
        // Tied below the chin.
        head.Lathe(Linen.Times(0.7f), V(-0.02f, 0.02f, 0f), V(1f, -0.1f, 0f), 9, H(0.06f, 0f), H(0.05f, 0.022f), H(0.075f, 0.06f));
        Ironwork.Hoop(head, Stained, V(0.002f, 0.018f, 0f), Vector3.right, 0.053f, 0.006f, 10, 4);
        head.Shade(0, (at, way, color) => Color.Lerp(color, Stained.Color, 0.85f * Mathf.Exp(-((at.x + 0.12f) * (at.x + 0.12f) + at.z * at.z) / 0.0025f) * Mathf.Clamp01(at.y * 12f)));
        model.Part("Head", null, V(-0.93f, 0.035f, 0f), head);
        return model.Save();
    }

    // ---- The cellar

    // Two beams with a hollow, across the way that the barrel comes.
    static GameObject CradleModel()
    {
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            Spare.Block(s, Oak, V(x * 0.32f, 0.03f, 0f), V(0.06f, 0.03f, 0.52f), 0.01f);
            foreach (float z in Sides) s.Prism(Oak.Times(0.85f), V(x * 0.32f, 0.055f, z * 0.4f), H(0.055f, 0.12f), V(x * 0.32f, 0.2f, z * 0.45f), H(0.05f, 0.035f));
        }
        return One(Cradle, s);
    }

    // As large as the cell. Origin in the middle of it.
    static GameObject FloodModel()
    {
        Seed(1640);
        var s = new Sculpt();
        s.Sheet(Water, (r, c) => (V((c - 0.5f) * 4.3f, 0f, (r - 0.5f) * 3.45f), Vector3.up), 2, 2);
        // Straw and foam that turn round on it.
        for (int i = 0; i < 9; i++) s.Lathe(Foam, V(R(-1.9f, 1.9f), 0.001f, R(-1.5f, 1.5f)), Vector3.up, 7, H(R(0.03f, 0.09f), 0f), H(0f, 0.003f));
        for (int i = 0; i < 7; i++) Lean.Stroke(s, Honey.Times(0.7f), V(R(-1.8f, 1.8f), 0.003f, R(-1.4f, 1.4f)), V(R(-1.8f, 1.8f), 0.003f, R(-1.4f, 1.4f)) * 0.05f + V(i * 0.5f - 1.5f, 0.003f, R(-1.3f, 1.3f)), Vector3.up, 0.006f);
        return One(Flood, s);
    }

    // Two boards on their side before the bars, that keep it in.
    static GameObject BoardsModel()
    {
        var s = new Sculpt();
        Spare.Block(s, Oak, V(0f, 0.05f, 0f), V(1.52f, 0.05f, 0.018f), 0.006f);
        Spare.Block(s, Oak.Times(1.25f), V(0.03f, 0.145f, 0.004f), V(1.5f, 0.045f, 0.018f), 0.006f, Quaternion.Euler(0f, 0f, 0.8f));
        return One(Boards, s);
    }

    // Falls from the origin, out of the bucket and into the drain.
    static GameObject PourModel()
    {
        var s = new Sculpt();
        Lean.Cord(s, Foam, new[] { V(0f, 0f, -0.1f), V(0f, -0.1f, -0.01f), V(0f, -0.4f, 0f), V(0f, -0.78f, 0f) }, t => Mathf.Lerp(0.07f, 0.045f, t), 7);
        s.Lathe(Foam, V(0f, -0.78f, 0f), Vector3.up, 10, H(0.16f, 0f), H(0.07f, 0.05f), H(0f, 0.06f));
        return One(Pour, s);
    }

    // For the face of ChoreBrews, that has only holes.
    static GameObject EyesModel()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Egg(s, Pale, V(side * 0.0108f, 0.009f, 0.0115f), V(0.0042f, 0.0034f, 0.003f), 4, 7);
            Egg(s, Pupil, V(side * 0.0108f, 0.009f, 0.0142f), V(0.0012f, 0.0012f, 0.0008f), 3, 5);
        }
        return One(Eyes, s);
    }
}
