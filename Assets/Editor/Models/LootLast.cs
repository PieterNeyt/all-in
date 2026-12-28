using System;
using System.Linq;
using UnityEngine;
using static LootGore;
using static LootModels;

// Loot of which the owner did not let go by himself. Every shape has only the points it needs from the start. In decimetres.
public static class LootLast
{
    public static readonly string[] Names = { "Gilded spectacles", "Bloody paintbox", "Judge's gavel", "Perfume bottle", "Golden cogwheel", "Bone mortar", "Signet ring", "Dusty medal", "Silver baby shoe" };

    static readonly Paint
        Oak = Paint.Of("#3a2416", 0.4f).With(Pattern.Wood, "#1a0f08", 5f), Rosewood = Paint.Of("#2f1a10", 0.45f).With(Pattern.Wood, "#120805", 6f), Hair = Paint.Of("#150e0a", 0.5f), Lid = Paint.Of("#a5876f", 0.35f), Paper = Paint.Of("#a08c62", 0.08f).With(Pattern.Paper, "#6d5a38", 10f),
        Canvas = Paint.Of("#8c7c5c", 0.05f), Crust = Paint.Of("#2a0807", 0.25f), Stone = Paint.Of("#4d4a45", 0.15f).With(Pattern.Stone, "#1e1c1a", 5f), Paste = Paint.Of("#300a07", 0.4f), Meat = Paint.Of("#5a1512", 0.5f).With(Pattern.Meat, "#240506", 7f), Wax = Paint.Of("#5c0a0c", 0.5f), Writing = Paint.Of("#1d0f0a", 0.1f),
        Silk = Paint.Of("#6a0410", 0.2f).With(Pattern.Weave, "#2c0206", 20f), Stripe = Paint.Of("#8d7a4c", 0.25f), Enamel = Paint.Of("#0d0c0f", 0.9f), Tarnish = Paint.Of("#8a867c", 0.55f, 0.5f).With(Pattern.Metal, "#1d1a17", 7f), Milk = Paint.Of("#b5a88a", 0.6f), Glassy = Paint.Of("#6b5550", 0.9f), Scent = Paint.Of("#6d3a12", 0.4f),
        Hide = Paint.Of("#4d1512", 0.5f).With(Pattern.Leather, "#1f0706", 12f), Coat = Paint.Of("#46506a", 0.05f).With(Pattern.Weave, "#1c2130", 16f);

    public static GameObject[] All() => new[] { Spectacles(), Paintbox(), Gavel(), Perfume(), Cogwheel(), Mortar(), Signet(), Medal(), Shoe() };

    static GameObject Save(int which, Sculpt s, float dirt, float worth) => LootDead.Finish(Names[which], s, dirt, worth);

    // Glass or what is in it, with every triangle that it was given.
    static void Pane(Model model, string name, Sculpt s, Material look)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        var renderer = LootStrange.Whole(model, name, Vector3.zero, s, 1f).GetComponent<MeshRenderer>();
        (renderer.sharedMaterial, renderer.shadowCastingMode) = (look, UnityEngine.Rendering.ShadowCastingMode.Off);
    }

    // ---- The library

    // They were on him when he was dragged away from his book. One ear came along, and one eyelid.
    static GameObject Spectacles()
    {
        var s = new Sculpt();
        const float wide = 0.3f, x = 0.39f, y = 0.325f, z = 0.4f;
        Quaternion lean = Quaternion.Euler(-9f, 0f, 0f);
        Vector3 On(float side, float a, float b, float far = 0f) => V(side * x, y, z) + lean * V(a, b, far);
        foreach (float side in Sides)
        {
            Rod(s, Gilt, Circle(On(side, 0f, 0f), lean * V(wide, 0f, 0f), lean * V(0f, wide, 0f), 16), _ => 0.03f, 4);
            // The hinge and what it is screwed with.
            Block(s, Gilt, On(side, side * (wide + 0.05f), 0.07f, -0.02f), V(0.05f, 0.035f, 0.045f));
            Egg(s, Gilt, On(side, side * (wide + 0.05f), 0.115f, -0.02f), V(0.02f, 0.012f, 0.02f), null, 3, 5);
            Vector3 from = On(side, side * (wide + 0.07f), 0.07f, -0.04f);
            Rod(s, Gilt, Bend(8, from, from + V(side * 0.03f, 0.02f, -0.55f), V(side * 0.73f, 0.4f, -0.72f), V(side * 0.7f, 0.12f, -0.98f)), t => 0.022f + 0.008f * t, 4);
            Rod(s, Gilt, 0.012f, 3, On(side, -side * wide, -0.05f), On(side, -side * (wide - 0.02f), -0.15f, -0.09f));
            Egg(s, Bone, On(side, -side * (wide - 0.03f), -0.16f, -0.1f), V(0.022f, 0.06f, 0.035f), null, 4, 5);
        }
        Rod(s, Gilt, Bend(5, On(-1f, wide, 0.04f), On(-1f, wide + 0.03f, 0.13f, 0.02f), On(1f, -wide - 0.03f, 0.13f, 0.02f), On(1f, -wide, 0.04f)), _ => 0.03f, 4);
        // Skin of his nose under the bridge.
        int first = s.Count;
        new Volume().Limb(On(-1f, wide + 0.03f, 0.07f, -0.06f), On(1f, -wide - 0.03f, 0.05f, -0.06f), 0.045f, 0.05f).Limb(On(1f, -wide - 0.05f, 0.05f, -0.06f), On(1f, -wide - 0.09f, -0.14f, -0.1f), 0.045f, 0.012f).Fold(p => 0.02f * Flesh.Noise(p, 16f)).Skin(s, Skin, 0.035f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#57100c"), Flesh.Step(0.4f, 0.24f, p.y + 0.12f * Flesh.Noise(p, 12f))));
        // His ear, still behind the wire.
        Vector3 ear = V(0.77f, 0.34f, -0.86f);
        first = s.Count;
        var v = new Volume().Ball(ear, V(0.06f, 0.29f, 0.18f), 0.02f, Quaternion.Euler(-12f, 0f, 0f)).Ball(ear + V(0.01f, -0.25f, 0.07f), V(0.055f, 0.085f, 0.08f), 0.05f);
        Vector3[] rim = Enumerable.Range(0, 9).Select(i => (i * 28f - 20f) * Mathf.Deg2Rad).Select(a => ear + V(0.055f, 0.27f * Mathf.Sin(a) + 0.02f, 0.18f * Mathf.Cos(a) - 0.02f)).ToArray();
        for (int i = 0; i < 8; i++) v.Limb(rim[i], rim[i + 1], 0.04f, 0.04f, 0.015f);
        v.CarveBall(ear + V(0.1f, 0f, 0.02f), V(0.09f, 0.15f, 0.09f), 0.02f).CarveLimb(ear + V(0.09f, 0.15f, 0.07f), ear + V(0.09f, 0.15f, -0.07f), 0.032f, 0.025f, 0.02f).Skin(s, Skin, 0.032f);
        s.Shade(first, (p, n, now) =>
        {
            now = Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 11f)), Flesh.Of("#50394f"), 0.55f * Flesh.Step(0.1f, 0.24f, Mathf.Abs(p.y - ear.y)));
            now = Color.Lerp(now, Flesh.Of("#160606"), Flesh.Bell((p - ear - V(0.01f, 0f, 0.02f)).magnitude, 0.08f));
            return Color.Lerp(now, Flesh.Of("#4d0808"), Flesh.Step(ear.x - 0.005f, ear.x - 0.04f, p.x + 0.04f * Flesh.Noise(p, 13f)));
        });
        // It stands off his head, so whoever holds it sees into it.
        s.Reshape(first, s.Count, (p, n) => (ear + Quaternion.Euler(0f, -48f, 0f) * (p - ear), Quaternion.Euler(0f, -48f, 0f) * n));
        Drip(s, Blood, 0.026f, ear + V(0.02f, 0f, 0.05f), ear + V(0.04f, -0.13f, 0.09f), ear + V(0.03f, -0.29f, 0.09f));
        Drip(s, Blood, 0.03f, ear + V(-0.05f, -0.1f, -0.02f), ear + V(-0.07f, -0.22f, 0.02f), V(0.71f, 0.02f, -0.8f));
        Spill(s, Blood, V(0.74f, 0f, -0.8f), 0.2f, 41);
        // The lid sits against the glass, with its lashes.
        Patch(s, Raw, On(-1f, 0.02f, 0.03f, -0.02f), lean * V(0.225f, 0.02f, 0f), lean * V(-0.01f, 0.165f, 0f), 11, a => 0.8f + 0.4f * Own((int)(a * 1.7f), 110));
        Patch(s, Lid, On(-1f, 0.02f, 0.02f, -0.012f), lean * V(0.2f, 0.02f, 0f), lean * V(-0.01f, 0.135f, 0f), 11, a => 0.85f + 0.3f * Own((int)(a * 1.7f), 111));
        for (int i = 0; i < 9; i++)
        {
            float a = -0.16f + 0.04f * i, low = -0.055f + 1.9f * a * a;
            Stroke(s, Hair, On(-1f, 0.02f + a, low, 0.012f), On(-1f, 0.02f + a * 1.35f, low - 0.12f, 0.012f), lean * Vector3.forward, 0.009f);
        }
        Stroke(s, Crust, On(-1f, -0.15f, 0.0f, 0.011f), On(-1f, 0.19f, 0.0f, 0.011f), lean * Vector3.forward, 0.014f);
        foreach (float a in new[] { -0.09f, 0.0f, 0.1f }) Drip(s, Blood, 0.02f, On(-1f, a, -0.06f, 0.01f), On(-1f, a + 0.01f, -0.2f, 0.012f), On(-1f, a + 0.01f, -0.29f - 0.02f * Own((int)(a * 90f), 112), 0.035f));
        // Something went through the other one.
        Vector3 hole = On(1f, 0.05f, 0.04f, 0.008f);
        Patch(s, Hollow, hole, lean * V(0.05f, 0f, 0f), lean * V(0f, 0.045f, 0f), 7, a => 0.6f + 0.8f * Own((int)(a * 3f), 113));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 0.7f + 0.4f * Own(i, 114), far = 0.12f + 0.12f * Own(i, 115);
            Vector3 middle = On(1f, 0.05f + Mathf.Cos(a) * far * 0.5f, 0.04f + Mathf.Sin(a + 0.2f) * far * 0.5f, 0.008f), end = On(1f, 0.05f + Mathf.Cos(a) * far, 0.04f + Mathf.Sin(a) * far, 0.008f);
            Stroke(s, Shine, hole, middle, lean * Vector3.forward, 0.006f);
            Stroke(s, Shine, middle, end, lean * Vector3.forward, 0.004f);
        }
        var model = new Model(Names[0]);
        LootCurious.Part(model, "Body", Vector3.zero, s, 0.12f, 1f);
        var glass = new Sculpt();
        foreach (float side in Sides) foreach (float face in Sides) Patch(glass, Glassy, On(side, 0f, 0f), lean * V(wide * face, 0f, 0f), lean * V(0f, wide, 0f), 14);
        Pane(model, "Glass", glass, LootRare.Clear("Lens glass", new Color(0.42f, 0.42f, 0.32f, 0.16f), 0.95f, 0));
        return model.Save();
    }

    // ---- The portrait gallery

    // He only ever used one colour. The brush is of somebody he knew.
    static GameObject Paintbox()
    {
        var s = new Sculpt();
        const float wide = 0.95f, deep = 0.55f, high = 0.24f;
        Block(s, Oak, V(0f, 0.04f, 0f), V(wide, 0.04f, deep));
        foreach (float side in Sides)
        {
            Block(s, Oak, V(side * (wide - 0.035f), high / 2f + 0.03f, 0f), V(0.035f, high / 2f - 0.01f, deep));
            Block(s, Oak, V(0f, high / 2f + 0.03f, side * (deep - 0.035f)), V(wide, high / 2f - 0.01f, 0.035f));
            foreach (float back in Sides) Block(s, Gilt, V(side * (wide - 0.07f), 0.14f, back * (deep - 0.05f)), V(0.09f, 0.135f, 0.065f));
        }
        Block(s, Rosewood, V(0f, 0.12f, 0.12f), V(wide - 0.05f, 0.05f, 0.33f));
        // Eight wells: dry, cracked, and all of them the same.
        string[] reds = { "#6d0a08", "#4a0406", "#2a0405", "#7c2114", "#1a0304", "#59080a", "#3a0c08", "#8a3a22" };
        for (int i = 0; i < 8; i++)
        {
            Vector3 at = V(-0.66f + 0.44f * (i % 4), 0.172f, 0.27f - 0.31f * (i / 4));
            Turned(s, Bone, at, Quaternion.identity, 4, 9, P(0.175f, 0f), P(0.17f, 0.03f), P(0.145f, 0.03f), P(0.13f, 0.005f));
            Patch(s, Paint.Of(reds[i], i % 3 == 0 ? 0.6f : 0.2f), at + V(0f, 0.018f, 0f), V(0f, 0f, 0.15f), V(0.15f, 0f, 0f), 9);
            for (int k = 0; k < 4; k++)
            {
                float a = 1.6f * k + 5f * Own(i, 120);
                if (i % 3 != 0) Stroke(s, Hollow, at + V(0.02f, 0.021f, 0.01f), at + V(Mathf.Cos(a) * 0.13f, 0.021f, Mathf.Sin(a) * 0.13f), Vector3.up, 0.008f);
            }
        }
        // It ran over, and down the front.
        Spill(s, Blood, V(-0.62f, 0.168f, 0.36f), 0.17f, 43);
        foreach (float x in new[] { -0.78f, -0.7f, -0.6f, -0.5f, 0.3f }) Drip(s, Blood, 0.036f, V(x, 0.235f, 0.44f), V(x, 0.27f, 0.535f), V(x + 0.01f, 0.2f, 0.56f), V(x + 0.01f, 0.17f - 0.14f * Own((int)(x * 50f), 121), 0.56f));
        Smear(s, Blood, p => V(p.x, 0.262f, p.y), P(-0.64f, 0.515f), P(0.2f, 0.035f), Vector3.up, 44, 10);
        // The lid, with the last thing that he painted.
        Quaternion open = Quaternion.Euler(-14f, 0f, 0f);
        Vector3 hinge = V(0f, high + 0.03f, -deep + 0.02f);
        Vector3 On(float x, float y, float far) => hinge + open * V(x, y, far);
        Block(s, Oak, On(0f, 0.55f, -0.04f), V(wide, 0.55f, 0.035f), open);
        foreach (float side in Sides)
        {
            Block(s, Oak, On(side * (wide - 0.035f), 0.55f, 0.03f), V(0.035f, 0.55f, 0.045f), open);
            Block(s, Gilt, On(side * 0.5f, 0.015f, 0.01f), V(0.11f, 0.05f, 0.03f), open);
        }
        Block(s, Oak, On(0f, 1.065f, 0.03f), V(wide, 0.035f, 0.045f), open);
        s.Sheet(Canvas, (r, c) => (On(Mathf.Lerp(-0.84f, 0.84f, c), Mathf.Lerp(1f, 0.08f, r), 0.006f + (c > 0.9f && r < 0.2f ? 0.1f : 0f)), open * Vector3.forward), 6, 9);
        // He signed it with his whole hand, and slid down.
        Print(s, Blood, p => On(p.x, p.y, 0.002f), P(-0.05f, 0.46f), 0.36f, 8f, open * Vector3.forward, 122);
        for (int i = 0; i < 4; i++) Drip(s, Blood, 0.022f, On(-0.15f + 0.07f * i, 0.38f, 0.008f), On(-0.15f + 0.07f * i, 0.26f, 0.01f), On(-0.145f + 0.07f * i, 0.22f - 0.12f * Own(i, 123), 0.01f));
        for (int i = 0; i < 9; i++) Smear(s, Blood, p => On(p.x, p.y, 0f), P(0.25f + 0.5f * Own(i, 124), 0.25f + 0.65f * Own(i, 125)), P(0.018f + 0.035f * Own(i, 126), 0.02f + 0.05f * Own(i, 126)), open * Vector3.forward, i, 6);
        // A finger with a tuft of hair in it, and one of wood that broke.
        Vector3[] bones = { V(0.86f, 0.33f, 0.52f), V(0.5f, 0.31f, 0.42f), V(0.26f, 0.3f, 0.33f), V(0.09f, 0.28f, 0.25f) };
        for (int i = 0; i < 3; i++) Long(s, bones[i], bones[i + 1], 0.045f - 0.006f * i);
        Vector3 dips = (bones[3] - bones[2]).normalized;
        Rod(s, Gilt, 0.036f, 6, bones[3] - dips * 0.02f, bones[3] + dips * 0.07f);
        Rod(s, Hair, new[] { bones[3] + dips * 0.06f, bones[3] + dips * 0.14f, bones[3] + dips * 0.3f - V(0f, 0.05f, 0f) }, t => t < 0.7f ? 0.045f : 0.006f, 6);
        Rod(s, Blood, new[] { bones[3] + dips * 0.17f - V(0f, 0.02f, 0f), bones[3] + dips * 0.31f - V(0f, 0.052f, 0f) }, t => 0.036f - 0.026f * t, 5);
        Rod(s, Oak, 0.026f, 5, V(-0.8f, 0.31f, -0.26f), V(-0.1f, 0.3f, -0.34f));
        Tooth(s, Bone, V(0.66f, 0.2f, -0.03f), V(0.3f, 0.6f, 0.5f).normalized, Vector3.right, 0.1f);
        return Save(1, s, 0.25f, 1f);
    }

    // ---- The chair room

    // Guilty. He did not wait for the rope.
    static GameObject Gavel()
    {
        var s = new Sculpt();
        int first = s.Count;
        Turned(s, Rosewood, Vector3.zero, Quaternion.identity, 7, 18, P(0f, 0.005f), P(0.6f, 0f), P(0.63f, 0.06f), P(0.56f, 0.11f), P(0.55f, 0.17f), P(0.5f, 0.2f), P(0f, 0.2f));
        Vector3 head = V(-0.12f, 0.47f, 0f), away = V(0.93f, -0.17f, 0.32f).normalized, axis = Vector3.Cross(away, Vector3.up).normalized;
        Quaternion lies = Quaternion.LookRotation(away, axis);
        Turned(s, Rosewood, head, lies, 13, 12, P(0f, -0.5f), P(0.2f, -0.5f), P(0.265f, -0.46f), P(0.27f, -0.36f), P(0.2f, -0.31f), P(0.23f, -0.2f), P(0.255f, 0f), P(0.23f, 0.2f), P(0.2f, 0.31f), P(0.27f, 0.36f), P(0.265f, 0.46f), P(0.2f, 0.5f), P(0f, 0.5f));
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#5c0508"), 0.97f * Flesh.Step(0.12f, 0.3f, Vector3.Dot(p - head, axis) + 0.2f * (Flesh.Noise(p, 6f) - 0.5f)) * Flesh.Step(0.24f, 0.4f, p.y)));
        foreach (float at in new[] { -0.09f, 0.09f }) Rod(s, Gilt, Circle(head + axis * at, away * 0.26f, Vector3.Cross(axis, away) * 0.26f, 12), _ => 0.022f, 4);
        Vector3 end = head + away * 2.35f;
        Turned(s, Rosewood, head + away * 0.2f, Quaternion.FromToRotation(Vector3.up, away), 9, 8, P(0.1f, 0f), P(0.075f, 0.14f), P(0.06f, 0.5f), P(0.085f, 1.1f), P(0.095f, 1.45f), P(0.065f, 1.75f), P(0.1f, 1.88f), P(0.085f, 2.02f), P(0f, 2.05f));
        // Split where it came down hardest.
        Vector3 top = Vector3.Cross(axis, away).normalized;
        if (top.y < 0f) top = -top;
        Vector3 Skinned(float along, float a) => head + axis * along + (top * Mathf.Cos(a) + away * Mathf.Sin(a)) * (0.262f - 0.05f * Flesh.Bell(Mathf.Abs(along) - 0.31f, 0.04f));
        float[] cracks = { 0.48f, 0.38f, 0.29f, 0.17f, 0.02f, -0.14f };
        for (int i = 0; i < 5; i++) Stroke(s, Hollow, Skinned(cracks[i], 0.35f + 0.16f * (i % 2)), Skinned(cracks[i + 1], 0.35f + 0.16f * ((i + 1) % 2)), Skinned(cracks[i], 0.4f) - head, 0.024f - 0.003f * i);
        // What stayed in it: teeth, bone, and a piece of scalp with the hair.
        Vector3 face = head + axis * 0.5f;
        Tooth(s, Bone, face - away * 0.15f + top * 0.1f, (axis - away * 0.6f + top * 0.5f).normalized, top, 0.14f, 0.9f);
        Tooth(s, Bone, face - away * 0.17f - top * 0.05f, (axis - away * 0.9f).normalized, top, 0.11f, 0.9f);
        Smear(s, Raw, p => face + away * p.x + top * p.y, P(0.02f, -0.01f), P(0.2f, 0.19f), axis, 45, 10);
        first = s.Count;
        new Volume().Ball(face + top * 0.12f + away * 0.13f, V(0.13f, 0.1f, 0.11f), 0.02f).Limb(face + top * 0.1f + away * 0.13f, face + axis * 0.06f - top * 0.15f + away * 0.1f, 0.06f, 0.025f, 0.03f).Fold(p => 0.03f * Flesh.Noise(p, 14f)).Skin(s, Raw, 0.04f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#7c6450"), 0.8f * Flesh.Step(0.35f, 0.9f, n.y)));
        for (int i = 0; i < 9; i++)
        {
            Vector3 from = face + top * 0.2f + away * (0.24f - 0.03f * i), over = axis * (0.12f + 0.1f * Own(i, 130)) + away * (0.2f * (Own(i, 131) - 0.5f));
            Rod(s, Hair, new[] { from, from + over * 0.6f + top * 0.03f, from + over - top * (0.22f + 0.2f * Own(i, 132)) }, t => 0.012f * (1f - 0.5f * t), 3);
        }
        Spill(s, Blood, face + V(0f, 0.2f - face.y, 0f) - axis * 0.12f, 0.27f, 47);
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 24f * (i - 1), 0f) * V(axis.x, 0f, axis.z).normalized;
            Drip(s, Blood, 0.036f, way * 0.42f + V(0f, 0.2f, 0f), way * 0.54f + V(0f, 0.19f, 0f), way * 0.58f + V(0f, 0.12f, 0f), way * 0.64f + V(0f, 0.07f - 0.04f * Own(i, 133), 0f));
        }
        Tooth(s, Bone, V(0.28f, 0.24f, 0.24f), V(0.7f, 0.3f, 0.6f).normalized, Vector3.up, 0.11f, 0.8f);
        foreach (float a in new[] { 0.6f, 2f }) s.Prism(Skull, V(0.1f + 0.3f * Mathf.Cos(a), 0.2f, 0.3f * Mathf.Sin(a)), P(0.075f, 0.05f), V(0.12f + 0.3f * Mathf.Cos(a), 0.225f, 0.3f * Mathf.Sin(a)), P(0.03f, 0.045f), Quaternion.Euler(0f, a * 80f, 0f));
        s.Move(0, V(0f, 0f, 0f), Quaternion.Euler(0f, 25f, 0f), 1f);
        return Save(2, s, 0.2f, 1f);
    }

    // ---- The bath house

    // It smells of roses, and of him.
    static GameObject Perfume()
    {
        var model = new Model(Names[3]);
        var s = new Sculpt();
        Turned(s, Gilt, V(0f, 0.98f, 0f), Quaternion.identity, 8, 10, P(0.2f, -0.03f), P(0.21f, 0.05f), P(0.13f, 0.08f), P(0.13f, 0.2f), P(0.17f, 0.23f), P(0.1f, 0.29f), P(0.05f, 0.38f), P(0f, 0.42f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 60f * i, 0f) * Vector3.forward;
            Rod(s, Gilt, new[] { way * 0.2f + V(0f, 1.0f, 0f), way * 0.27f + V(0f, 0.9f, 0f), way * 0.33f + V(0f, 0.76f, 0f) }, t => 0.036f * (1f - 0.8f * t), 4);
        }
        Rod(s, Gilt, 0.04f, 5, V(-0.1f, 1.12f, 0f), V(-0.27f, 1.13f, 0f));
        Rod(s, Blood, new[] { V(-0.27f, 1.11f, 0f), V(-0.285f, 1.05f, 0f), V(-0.285f, 0.99f, 0f) }, t => 0.012f + 0.012f * t, 4);
        // A windpipe, and at the end a leather ball to squeeze.
        Vector3[] pipe = { V(0.13f, 1.12f, 0f), V(0.42f, 1.18f, 0.06f), V(0.72f, 0.9f, 0.16f), V(0.8f, 0.52f, 0.22f) };
        int first = s.Count;
        Rod(s, Bone, Bend(18, pipe), t => 0.062f + (Mathf.RoundToInt(t * 18f) % 2 == 0 ? 0.014f : -0.012f), 6);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#6e2019"), 0.45f + 0.5f * Flesh.Step(0.95f, 0.6f, p.y)));
        Vector3 ball = V(0.82f, 0f, 0.24f);
        Vector2[] round = { P(0f, 0.012f), P(0.15f, 0.02f), P(0.25f, 0.12f), P(0.275f, 0.25f), P(0.22f, 0.38f), P(0.1f, 0.47f), P(0.07f, 0.5f) };
        Turned(s, Hide, ball, Quaternion.identity, 7, 12, round);
        Turned(s, Gilt, ball, Quaternion.identity, 4, 8, P(0.1f, 0.45f), P(0.12f, 0.48f), P(0.11f, 0.54f), P(0.06f, 0.56f));
        // Sewn from six pieces, all around the same.
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 60f * i + 30f, 0f) * Vector3.forward;
            Rod(s, Cord, round.Skip(1).Take(5).Select(p => ball + way * p.x + V(0f, p.y, 0f)).ToArray(), _ => 0.013f, 4);
        }
        // Its tassel is hair.
        for (int i = 0; i < 9; i++) Rod(s, Hair, Bend(4, ball + V(0.1f, 0.47f, 0.05f), ball + V(0.27f, 0.42f, 0.08f + 0.01f * i), ball + V(0.33f, 0.2f, 0.02f + 0.03f * i), ball + V(0.34f + 0.06f * Own(i, 134), 0.03f, 0.04f * i)), t => 0.016f * (1f - 0.5f * t), 3);
        Egg(s, Gilt, ball + V(0.27f, 0.41f, 0.11f), V(0.035f, 0.03f, 0.05f), null, 4, 6);
        Spill(s, Blood, V(0.7f, 0f, 0.42f), 0.17f, 51);
        LootCurious.Part(model, "Body", Vector3.zero, s, 0.15f, 1f);
        // What it is made of: somebody's nose.
        var inside = new Sculpt();
        Vector3 nose = V(0f, 0.4f, 0.03f);
        new Volume().Limb(nose + V(0f, 0.18f, -0.03f), nose + V(0f, -0.06f, 0.1f), 0.05f, 0.085f).Ball(nose + V(-0.085f, -0.09f, 0.03f), V(0.06f, 0.055f, 0.075f), 0.03f).Ball(nose + V(0.085f, -0.09f, 0.03f), V(0.06f, 0.055f, 0.075f), 0.03f).Ball(nose + V(0f, 0f, -0.06f), V(0.16f, 0.2f, 0.05f), 0.05f)
            .CarveBall(nose + V(-0.055f, -0.15f, 0.06f), V(0.035f, 0.05f, 0.045f)).CarveBall(nose + V(0.055f, -0.15f, 0.06f), V(0.035f, 0.05f, 0.045f)).Skin(inside, Skin, 0.035f);
        inside.Move(0, V(0f, 0.12f, 0f), Quaternion.Euler(-8f, 14f, 10f), 1f);
        LootCurious.Part(model, "Nose", Vector3.zero, inside, 0f, 1f);
        // Cut glass: six sides.
        var fluid = new Sculpt();
        Turned(fluid, Scent, Vector3.zero, Quaternion.Euler(0f, 30f, 0f), 6, 6, P(0f, 0.07f), P(0.27f, 0.07f), P(0.46f, 0.36f), P(0.42f, 0.62f), P(0.4f, 0.64f), P(0f, 0.64f));
        Pane(model, "Scent", fluid, LootRare.Clear("Perfume", new Color(0.42f, 0.07f, 0.02f, 0.5f), 0.3f, -1));
        var glass = new Sculpt();
        Turned(glass, Glassy, Vector3.zero, Quaternion.Euler(0f, 30f, 0f), 8, 6, P(0.3f, 0f), P(0.36f, 0.015f), P(0.38f, 0.05f), P(0.53f, 0.36f), P(0.44f, 0.68f), P(0.22f, 0.88f), P(0.17f, 0.95f), P(0.2f, 1.0f));
        Pane(model, "Glass", glass, LootRare.Clear("Perfume glass", new Color(0.6f, 0.45f, 0.42f, 0.16f), 0.95f, 0));
        return model.Save();
    }

    // ---- The clock room

    // The clockmaker ran out of gold for the teeth.
    static GameObject Cogwheel()
    {
        var s = new Sculpt();
        const int count = 16;
        Turned(s, Gilt, Vector3.zero, Quaternion.identity, 9, 24, P(0.56f, -0.07f), P(0.72f, -0.08f), P(0.75f, -0.05f), P(0.75f, 0.05f), P(0.72f, 0.08f), P(0.68f, 0.045f), P(0.62f, 0.045f), P(0.56f, 0.07f), P(0.56f, -0.07f));
        Turned(s, Gilt, Vector3.zero, Quaternion.identity, 7, 12, P(0.2f, -0.09f), P(0.21f, 0.08f), P(0.15f, 0.12f), P(0.13f, 0.1f), P(0.09f, 0.1f), P(0.09f, 0.2f), P(0f, 0.21f));
        Turned(s, Rust, Vector3.zero, Quaternion.identity, 4, 8, P(0.09f, -0.05f), P(0.09f, -0.3f), P(0.05f, -0.36f), P(0f, -0.36f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f;
            Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward, aside = Vector3.Cross(Vector3.up, way);
            // One spoke is broken.
            if (i == 3)
            {
                Rod(s, Gilt, new[] { way * 0.18f, way * 0.3f + V(0f, 0.01f, 0f), way * 0.36f + V(0f, 0.06f, 0f) }, t => 0.055f - 0.03f * t, 4);
                Rod(s, Gilt, new[] { way * 0.58f, way * 0.5f, way * 0.44f + aside * 0.03f }, t => 0.045f - 0.03f * t, 4);
                continue;
            }
            Rod(s, Gilt, new[] { way * 0.18f, way * 0.36f + aside * 0.05f, way * 0.58f }, t => 0.06f - 0.045f * t * (1f - t) * 2f, 4);
        }
        // Real ones, hammered in, and the gums that came with them.
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.5f) * 360f / count;
            Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward, aside = Vector3.Cross(Vector3.up, way);
            if (i == 6) continue;
            Egg(s, i % 3 == 0 ? Raw : Crust, way * 0.765f, V(0.085f, 0.075f, 0.05f), Quaternion.LookRotation(way), 4, 6);
            if (i == 11) continue;
            Vector3 leans = (way + aside * (0.35f * (Own(i, 140) - 0.5f)) + Vector3.up * (0.3f * (Own(i, 141) - 0.5f))).normalized;
            Tooth(s, i == 2 ? Gilt : Bone, way * 0.84f, leans, aside, 0.2f + 0.04f * Own(i, 142), i == 2 ? 0f : 0.35f + 0.6f * Own(i, 143));
        }
        // It caught somebody by the hair.
        Rod(s, Hair, Enumerable.Range(0, 17).Select(k => k * 1.15f).Select(a => V(Mathf.Cos(a) * 0.225f, -0.03f + 0.008f * a, Mathf.Sin(a) * 0.225f)).ToArray(), _ => 0.022f, 3);
        Vector3 spoke = Quaternion.Euler(0f, 72f, 0f) * Vector3.forward, across = Vector3.Cross(Vector3.up, spoke);
        for (int i = 0; i < 7; i++)
        {
            Vector3 from = V(0.2f * Mathf.Cos(i * 0.5f), 0.06f, 0.2f * Mathf.Sin(i * 0.5f));
            Rod(s, Hair, Bend(4, from, spoke * (0.3f + 0.03f * i) + V(0f, 0.12f, 0f), spoke * 0.55f + across * (0.18f * (Own(i, 144) - 0.5f)) + V(0f, 0.12f, 0f)), _ => 0.01f, 3);
        }
        int first = s.Count;
        new Volume().Ball(spoke * 0.64f + V(0f, 0.1f, 0f), V(0.2f, 0.05f, 0.15f), 0.02f, Quaternion.Euler(0f, 72f, 8f)).Ball(spoke * 0.78f + across * 0.1f + V(0f, 0.07f, 0f), V(0.1f, 0.05f, 0.1f), 0.06f).Limb(spoke * 0.76f - across * 0.07f + V(0f, 0.07f, 0f), spoke * 0.8f - across * 0.14f - V(0f, 0.1f, 0f), 0.05f, 0.02f, 0.04f).Fold(p => 0.03f * Flesh.Noise(p, 10f)).Skin(s, Skin, 0.04f);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#520b0a"), Flesh.Step(0.75f, 0.35f, n.y + 0.5f * (Flesh.Noise(p, 9f) - 0.5f))));
        for (int i = 0; i < 3; i++) Patch(s, Blood, V(0f, 0.083f, 0f) + spoke * (0.7f - 0.02f * i) + across * (0.22f + 0.13f * i), spoke * 0.05f, -across * 0.07f, 7);
        // It leans on its axle.
        s.Move(0, Vector3.zero, Quaternion.Euler(17f, 0f, 6f), 1f);
        s.Move(0, V(0f, -s.Points.Min(p => p.y), 0f), Quaternion.identity, 1f);
        return Save(4, s, 0.3f, 1f);
    }

    // ---- The drug room

    // Two spoons before going to sleep.
    static GameObject Mortar()
    {
        var s = new Sculpt();
        int first = s.Count;
        Turned(s, Stone, Vector3.zero, Quaternion.identity, 17, 16, P(0f, 0.005f), P(0.44f, 0f), P(0.47f, 0.07f), P(0.36f, 0.15f), P(0.42f, 0.28f), P(0.58f, 0.62f), P(0.63f, 0.95f), P(0.7f, 1.0f), P(0.69f, 1.07f), P(0.58f, 1.08f), P(0.52f, 0.95f), P(0.47f, 0.7f));
        s.Reshape(first, s.Count, (p, n) =>
        {
            // A lip to pour from, and a piece that is gone.
            float a = Mathf.Atan2(p.z, p.x), high = Flesh.Step(0.85f, 1.05f, p.y);
            return (p + V(p.x, 0f, p.z) * (0.16f * high * Flesh.Bell(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 150f), 20f)) - V(0f, 0.2f * high * Flesh.Bell(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 48f), 15f), 0f), n);
        });
        s.Shade(first, (p, n, now) =>
        {
            float inside = Flesh.Step(0.62f, 0.5f, new Vector2(p.x, p.z).magnitude) * Flesh.Step(0.6f, 0.75f, p.y);
            return Color.Lerp(now * (0.75f + 0.5f * Flesh.Noise(p, 5f)), Flesh.Of("#36070a"), Mathf.Max(0.9f * inside, 0.8f * Flesh.Step(0.55f, 0.65f, Flesh.Noise(V(p.x, p.y * 0.25f, p.z), 5f)) * Flesh.Step(0.3f, 0.9f, p.y)));
        });
        // Split, and held together with wire.
        Vector3 On(float a, float y, float more = 0.03f) => V(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (Mathf.Lerp(0.42f, 0.62f, Mathf.InverseLerp(0.28f, 0.9f, y)) + more) + V(0f, y, 0f);
        float[] splits = { 0.28f, 0.4f, 0.31f, 0.42f, 0.36f, 0.44f };
        for (int i = 0; i < 5; i++) Stroke(s, Hollow, On(splits[i], 0.98f - 0.13f * i), On(splits[i + 1], 0.85f - 0.13f * i), V(0.35f, 0f, 1f), 0.026f - 0.003f * i);
        foreach (float y in new[] { 0.48f, 0.68f, 0.86f }) Rod(s, Rust, 0.016f, 4, On(0.2f, y, -0.01f), On(0.24f, y + 0.01f, 0.03f), On(0.48f, y - 0.01f, 0.03f), On(0.52f, y, -0.01f));
        // It is nearly fine enough.
        first = s.Count;
        s.Sheet(Paste, (r, c) => { float a = c * 2f * Mathf.PI, far = 0.53f * r; Vector3 p = V(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far); return (p + V(0f, 0.8f + 0.1f * Flesh.Noise(p, 6f) * (1f - r * r), 0f), Vector3.up); }, 5, 13);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#8a6f4a"), 0.75f * Flesh.Step(0.5f, 0.72f, Flesh.Noise(p, 8f))));
        for (int i = 0; i < 5; i++) Tooth(s, Bone, V(-0.3f + 0.6f * Own(i, 154), 0.87f, 0.38f - 0.35f * Own(i, 150)), V(Own(i, 151) - 0.5f, 0.6f, Own(i, 152) - 0.2f).normalized, Vector3.right, 0.1f, 0.8f);
        // What it is ground with, from the thigh, and what is still waiting.
        Vector3 low = V(0.06f, 0.75f, -0.02f), high_ = V(0.62f, 1.95f, -0.3f), way = (high_ - low).normalized;
        first = s.Count;
        Rod(s, Skull, new[] { low, low + way * 0.25f, low + way * 0.8f, low + way * 1.15f, high_ }, t => t < 0.2f ? 0.13f : t < 0.9f ? 0.088f : 0.13f, 8);
        Egg(s, Skull, high_ + V(-0.09f, 0.05f, 0.03f), V(0.13f, 0.12f, 0.12f), null, 5, 7);
        Egg(s, Skull, high_ + V(0.1f, 0.0f, -0.02f), V(0.12f, 0.11f, 0.12f), null, 5, 7);
        s.Shade(first, (p, n, now) => Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 7f)), Flesh.Of("#3a0b09"), Flesh.Step(1.3f, 0.95f, p.y + 0.35f * (Flesh.Noise(p, 6f) - 0.5f))));
        Rod(s, Dried, Bend(5, low + way * 1.2f + V(0f, 0f, 0.1f), low + way * 0.9f + V(0.02f, 0f, 0.1f), low + way * 0.62f + V(0f, -0.04f, 0.09f)), t => 0.03f * (1f - 0.6f * t), 4);
        first = s.Count;
        Vector3[] finger = { V(-0.24f, 0.78f, -0.1f), V(-0.33f, 1.05f, -0.02f), V(-0.44f, 1.22f, 0.06f), V(-0.62f, 1.2f, 0.16f) };
        Rod(s, Skin, Bend(8, finger), t => 0.075f + 0.014f * (Flesh.Bell(t - 0.36f, 0.08f) + Flesh.Bell(t - 0.68f, 0.07f)) - 0.02f * t, 7);
        s.Shade(first, (p, n, now) => Color.Lerp(Color.Lerp(now * (0.75f + 0.4f * Flesh.Noise(p, 11f)), Flesh.Of("#4a3550"), 0.6f * Flesh.Step(1.1f, 1.25f, p.y)), Flesh.Of("#3a0708"), Flesh.Step(1.05f, 0.9f, p.y)));
        Egg(s, Nail, V(-0.585f, 1.262f, 0.142f), V(0.036f, 0.012f, 0.055f), Quaternion.LookRotation(V(-0.85f, -0.1f, 0.5f), V(-0.1f, 1f, 0f)), 4, 6);
        // Over the edge.
        foreach (float a in new[] { -0.72f, -0.5f, 0.85f, 1.02f, 2.6f, 3.4f }) Drip(s, Blood, 0.036f, On(a, 1.0f, -0.08f), On(a, 1.09f, 0.03f), On(a, 0.98f, 0.085f), On(a, 0.88f - 0.45f * Own((int)(a * 40f), 153), 0.02f));
        return Save(5, s, 0.25f, 1f);
    }

    // ---- The throne room

    // It has thorns on the inside. Whoever was king stayed king.
    static GameObject Signet()
    {
        var s = new Sculpt();
        // A folded letter, with one corner up.
        s.Sheet(Paper, (r, c) =>
        {
            float x = Mathf.Lerp(0.56f, -0.56f, c), z = Mathf.Lerp(-0.4f, 0.4f, r);
            return (V(x, 0.035f + 0.09f * Mathf.Clamp01((x + z) - 0.66f) * 4f + 0.008f * Flesh.Noise(V(x, 0f, z), 9f), z), Vector3.up);
        }, 6, 8);
        Block(s, Paper, V(0f, 0.014f, 0f), V(0.55f, 0.014f, 0.39f));
        foreach (float side in Sides) Stroke(s, Dried, V(side * 0.55f, 0.044f, -0.38f), V(side * 0.02f, 0.047f, 0.06f), Vector3.up, 0.007f);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 4 - i % 2; k++) Stroke(s, Writing, V(-0.46f + 0.12f * k, 0.046f, -0.33f + 0.06f * i), V(-0.37f + 0.12f * k, 0.046f, -0.335f + 0.06f * i), Vector3.up, 0.008f);
        // Too much wax, and it is not only wax.
        int first = s.Count;
        Turned(s, Wax, V(0f, 0.03f, 0.06f), Quaternion.identity, 7, 16, P(0.34f, 0f), P(0.35f, 0.035f), P(0.3f, 0.07f), P(0.24f, 0.075f), P(0.2f, 0.045f), P(0.1f, 0.05f), P(0f, 0.052f));
        s.Reshape(first, s.Count, (p, n) => (V(p.x * (0.85f + 0.4f * Flesh.Noise(V(p.x, 0f, p.z).normalized, 2f)), p.y, 0.06f + (p.z - 0.06f) * (0.85f + 0.4f * Flesh.Noise(V(p.x, 0f, p.z).normalized, 2.3f))), n));
        Drip(s, Wax, 0.06f, V(0.2f, 0.045f, 0.22f), V(0.27f, 0.045f, 0.33f), V(0.3f, 0.035f, 0.41f), V(0.31f, 0.015f, 0.5f));
        // The ring stands in it.
        const float size = 0.2f;
        Vector3 at = V(0f, 0.06f + size, 0.06f);
        Quaternion turn = Quaternion.Euler(-12f, 24f, 0f);
        Vector3 x_ = turn * Vector3.right, y_ = turn * Vector3.up, z_ = turn * Vector3.forward;
        s.Sheet(Gilt, (r, c) =>
        {
            // Wide at the top, narrow below.
            float a = c * 2f * Mathf.PI, b = r * 2f * Mathf.PI, wide = 0.045f + 0.05f * Mathf.Pow(Mathf.Clamp01(Mathf.Sin(a)), 2f), thick = 0.026f;
            Vector3 way = x_ * Mathf.Cos(a) + y_ * Mathf.Sin(a);
            return (at + way * (size + thick * Mathf.Cos(b)) + z_ * (wide * Mathf.Sin(b)), (way * Mathf.Cos(b) + z_ * Mathf.Sin(b) * 0.7f).normalized);
        }, 7, 19);
        // Its seal: a crown upside down on black stone.
        Quaternion flat = Quaternion.LookRotation(z_, y_);
        Vector3 top = at + y_ * (size + 0.02f);
        Turned(s, Gilt, top, flat, 5, 8, P(0.09f, 0f), P(0.135f, 0.03f), P(0.14f, 0.065f), P(0.115f, 0.075f), P(0.105f, 0.06f));
        Patch(s, Lacquer, top + y_ * 0.064f, z_ * 0.108f, x_ * 0.108f, 8);
        for (int i = -1; i < 2; i++) Rod(s, Gilt, new[] { top + y_ * 0.068f + x_ * (0.05f * i) + z_ * 0.035f, top + y_ * 0.075f + x_ * (0.066f * i) - z_ * 0.055f }, t => 0.017f * (1f - 0.8f * t), 3);
        Rod(s, Gilt, 0.012f, 3, top + y_ * 0.07f - x_ * 0.065f + z_ * 0.045f, top + y_ * 0.07f + x_ * 0.065f + z_ * 0.045f);
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2f * Mathf.PI / 11f;
            Vector3 way = x_ * Mathf.Cos(a) + y_ * Mathf.Sin(a), from = at + way * (size - 0.02f) + z_ * (0.025f * (i % 2 * 2 - 1));
            first = s.Count;
            Rod(s, Gilt, new[] { from, from - way * 0.085f }, t => 0.017f * (1f - 0.92f * t), 4);
            s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#4a0406"), Flesh.Step(0.17f, 0.12f, (p - at).magnitude)));
        }
                Spill(s, Blood, at - y_ * size + z_ * 0.06f, 0.13f, 57);
        // His thumb was wet.
        Vector3 print = V(-0.36f, 0.05f, 0.2f);
        for (int i = 1; i < 4; i++) Rod(s, Blood, Circle(print, V(0.02f * i, 0f, 0.008f * i), V(-0.012f * i, 0f, 0.03f * i), 9), _ => 0.006f, 3);
        Patch(s, Blood, print + V(0f, 0.002f, 0f), V(0f, 0f, 0.02f), V(0.014f, 0f, 0f), 5);
        return Save(6, s, 0.2f, 1f);
    }

    // For courage. They pinned it straight on him.
    static GameObject Medal()
    {
        var s = new Sculpt();
        // The corner of his coat, torn off with it.
        Vector3 Cloth(float r, int k)
        {
            float a = k * 2f * Mathf.PI / 22f, x = Mathf.Cos(a), z = Mathf.Sin(a), square = 1f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), far = r * Mathf.Min(square, 1.3f) * (k % 2 == 0 ? 1.04f : 0.78f + 0.2f * Own(k, 160));
            return V(0.37f * x * far, 0.03f + 0.02f * Mathf.Sin(9f * x * far + 2f * z * far), -0.46f - 0.25f * z * far);
        }
        int first = s.Count;
        s.Sheet(Coat, (r, c) => (Cloth(r, Mathf.RoundToInt(c * 22f) % 22), Vector3.up), 4, 23);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#3a0607"), 0.95f * Flesh.Step(0.3f, 0.2f, new Vector2(p.x - 0.12f, p.z + 0.38f).magnitude + 0.12f * (Flesh.Noise(p, 8f) - 0.5f))));
        s.Sheet(Coat, (r, c) => (Cloth(r, (22 - Mathf.RoundToInt(c * 22f)) % 22) - V(0f, 0.012f, 0f), Vector3.down), 2, 23);
        // Threads at the tear, and a button that held on.
        for (int i = 0; i < 9; i++)
        {
            Vector3 from = Cloth(0.95f, i * 5 % 22), out_ = V(from.x, 0f, from.z + 0.46f).normalized;
            Rod(s, i % 3 == 0 ? Raw : Coat, new[] { from, from + out_ * 0.07f, from + out_ * (0.1f + 0.08f * Own(i, 161)) + V(0.05f * (Own(i, 162) - 0.5f), -0.02f, 0f) }, _ => 0.007f, 3);
        }
        Turned(s, Gilt, V(-0.29f, 0.045f, -0.61f), Quaternion.Euler(8f, 0f, 6f), 4, 9, P(0.062f, 0f), P(0.066f, 0.02f), P(0.045f, 0.022f), P(0f, 0.035f));
        // The pin goes in and comes out again.
        Rod(s, Gilt, 0.017f, 4, V(-0.38f, 0.1f, -0.5f), V(-0.27f, 0.035f, -0.49f));
        Rod(s, Gilt, 0.017f, 4, V(0.26f, 0.035f, -0.47f), V(0.44f, 0.12f, -0.46f));
        foreach (float x in new[] { -0.27f, 0.27f }) Egg(s, Raw, V(x, 0.05f, -0.48f), V(0.055f, 0.022f, 0.04f), null, 4, 7);
        Block(s, Gilt, V(0f, 0.085f, -0.44f), V(0.23f, 0.022f, 0.04f));
        // The ribbon: two layers with a fold, rotten at the edge.
        void Ribbon(Paint paint, float from, float to, float up, bool isTorn) => s.Sheet(paint, (r, c) =>
        {
            float z = Mathf.Lerp(-0.44f, 0.28f, r), x = Mathf.Lerp(from, to, c) * (1f - 0.42f * Flesh.Step(0.6f, 1f, r));
            return (V(x + (isTorn ? 0.03f * (Own((int)(r * 9f), 163) - 0.5f) : 0f), 0.08f + up + 0.035f * Mathf.Sin(r * 9f), z), (Vector3.up + V(0f, 0f, -0.6f * Mathf.Cos(r * 9f))).normalized);
        }, 9, 3);
        Ribbon(Silk, 0.2f, -0.2f, 0f, true);
        foreach (float x in new[] { -0.1f, 0.1f }) Ribbon(Stripe, x + 0.025f, x - 0.025f, 0.004f, false);
        Patch(s, Hollow, V(0.09f, 0.12f, -0.2f), V(0f, 0f, 0.045f), V(0.03f, 0f, 0f), 7, a => 0.6f + 0.7f * Own((int)(a * 3f), 164));
        Rod(s, Gilt, Circle(V(0f, 0.09f, 0.31f), V(0.06f, 0f, 0f), V(0f, 0.02f, 0.06f), 9), _ => 0.016f, 4);
        // Eight points, and each of them has two sides.
        first = s.Count;
        Vector3 star = V(0f, 0.05f, 0.68f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f, far = i % 2 == 0 ? 0.4f : 0.27f;
            // The one at the bottom is bent.
            Vector3 tip = star + Quaternion.Euler(0f, a, 0f) * Vector3.forward * far + V(0f, i == 0 ? 0.08f : -0.02f, 0f);
            foreach (float side in Sides)
            {
                Vector3 inner = star + Quaternion.Euler(0f, a + side * 22.5f, 0f) * Vector3.forward * 0.17f - V(0f, 0.02f, 0f), top = star + V(0f, 0.05f, 0f), n = Vector3.Cross(tip - top, inner - top).normalized;
                if (n.y < 0f) n = -n;
                s.Triangle(s.Add(top, n, Gilt), s.Add(tip, n, Gilt), s.Add(inner, n, Gilt));
                s.Triangle(s.Add(star - V(0f, 0.045f, 0f), Vector3.down, Gilt), s.Add(tip, Vector3.down, Gilt), s.Add(inner, Vector3.down, Gilt));
            }
            Egg(s, i % 2 == 0 ? Gilt : Ruby, tip, Vector3.one * (i % 2 == 0 ? 0.026f : 0.032f), null, 4, 5);
        }
        Turned(s, Gilt, star + V(0f, 0.03f, 0f), Quaternion.identity, 4, 12, P(0.17f, -0.03f), P(0.17f, 0.035f), P(0.145f, 0.04f), P(0.135f, 0.025f));
        Patch(s, Enamel, star + V(0f, 0.058f, 0f), V(0f, 0f, 0.14f), V(0.14f, 0f, 0f), 12);
        // A skull with two bones, as they wore them.
        Vector3 skull = star + V(0f, 0.065f, -0.02f);
        foreach (float side in Sides) Rod(s, Bone, 0.013f, 4, star + V(-0.09f * side, 0.065f, 0.085f), star + V(0.09f * side, 0.065f, 0.02f));
        Egg(s, Bone, skull, V(0.058f, 0.03f, 0.05f), null, 5, 8);
        Block(s, Bone, skull + V(0f, 0f, 0.052f), V(0.03f, 0.018f, 0.022f));
        foreach (float side in Sides) Egg(s, Hollow, skull + V(side * 0.024f, 0.026f, 0.016f), V(0.017f, 0.008f, 0.015f), null, 3, 6);
        for (int i = 0; i < 3; i++) Stroke(s, Hollow, skull + V(-0.015f + 0.015f * i, 0.0195f, 0.04f), skull + V(-0.015f + 0.015f * i, 0.0195f, 0.072f), Vector3.up, 0.003f);
        s.Move(first, V(0f, 0f, -0.07f), Quaternion.identity, 1.25f);
        // Sixty years of dust.
        s.Shade(0, (p, n, now) => Color.Lerp(now, Flesh.Of("#6a6048"), 0.3f * Mathf.Clamp01(n.y) * Flesh.Step(0.5f, 0.8f, Flesh.Noise(p, 7f)) * Flesh.Step(0.2f, 0.4f, p.z)));
        s.Move(0, V(0f, 0f, -0.08f), Quaternion.identity, 1.1f);
        return Save(7, s, 0.1f, 1.2f);
    }

    // ---- The corridors

    // They had it dipped in silver, with everything that was still of him.
    static GameObject Shoe()
    {
        var s = new Sculpt();
        // Rings from the toe over the instep to the ankle: height, depth, half its width, and how far it goes up and down along a line that leans more and more.
        (float y, float z, float wide, float up, float down, float leans)[] rings =
        {
            (0.13f, 0.7f, 0.02f, 0.02f, 0.02f, 0f), (0.14f, 0.67f, 0.13f, 0.1f, 0.08f, 0f), (0.15f, 0.56f, 0.21f, 0.16f, 0.09f, 0f), (0.16f, 0.38f, 0.245f, 0.18f, 0.1f, 4f), (0.18f, 0.18f, 0.215f, 0.24f, 0.12f, 16f), (0.24f, 0.0f, 0.19f, 0.27f, 0.25f, 34f), (0.38f, -0.16f, 0.195f, 0.18f, 0.3f, 58f), (0.52f, -0.22f, 0.185f, 0.16f, 0.2f, 78f), (0.7f, -0.25f, 0.205f, 0.2f, 0.19f, 84f), (0.72f, -0.25f, 0.17f, 0.165f, 0.155f, 84f), (0.5f, -0.23f, 0.15f, 0.12f, 0.15f, 80f),
        };
        Vector3 On(int ring, float a, float more = 0f)
        {
            var (y, z, wide, up, down, leans) = rings[ring];
            float to = leans * Mathf.Deg2Rad, high = Mathf.Sin(a) * ((Mathf.Sin(a) > 0f ? up : down) + more);
            Vector3 p = V(Mathf.Cos(a) * (wide + more), y + Mathf.Cos(to) * high, z + Mathf.Sin(to) * high);
            return V(p.x, Mathf.Max(0.055f, p.y), p.z);
        }
        int first = s.Count;
        s.Sheet(Tarnish, (r, c) =>
        {
            int ring = Mathf.RoundToInt(r * (rings.Length - 1));
            float a = c * 2f * Mathf.PI;
            Vector3 p = On(ring, a), middle = V(0f, rings[ring].y, rings[ring].z);
            // The leather sagged before it was dipped.
            float dent = ring > 1 && ring < 8 ? 0.03f * (Flesh.Noise(p, 9f) - 0.4f) : 0f;
            return (p - (p - middle).normalized * dent, (ring > 8 ? middle - p : p - middle).normalized);
        }, rings.Length, 15);
        s.Shade(first, (p, n, now) => Color.Lerp(now, Flesh.Of("#17120e"), 0.9f * Mathf.Max(Flesh.Step(0.5f, 0.66f, Flesh.Noise(p, 6f)), Flesh.Step(0.18f, 0.07f, p.y))));
        // Seams: the cap over his toes, the heel, and the edge at the top.
        foreach (int ring in new[] { 2, 8 }) Rod(s, Tarnish, Enumerable.Range(0, 15).Select(k => k * Mathf.PI / 7f).Select(a => On(ring, a, 0.004f)).ToArray(), _ => ring == 8 ? 0.026f : 0.014f, 4);
        for (int i = 0; i < 6; i++) Stroke(s, Hollow, On(2, 0.35f + 0.4f * i, 0.014f) + V(0f, 0f, 0.018f), On(2, 0.35f + 0.4f * i, 0.014f) + V(0f, 0.004f, -0.045f), V(Mathf.Cos(0.35f + 0.4f * i), Mathf.Sin(0.35f + 0.4f * i), 0f), 0.008f);
        // Worn through at the toe, and he is still in it.
        Vector3 hole = V(-0.1f, 0.16f, 0.655f), looks = V(-0.45f, 0.15f, 0.9f).normalized, aside = Vector3.Cross(Vector3.up, looks).normalized;
        Patch(s, Hollow, hole + looks * 0.02f, aside * 0.09f, Vector3.Cross(looks, aside) * 0.06f, 9, a => 0.75f + 0.5f * Own((int)(a * 2f), 175));
        for (int i = 0; i < 3; i++) Long(s, hole + aside * (0.06f * (i - 1)) - looks * 0.02f, hole + aside * (0.07f * (i - 1)) + looks * (0.12f - 0.03f * Mathf.Abs(i - 1)) - V(0f, 0.03f, 0f), 0.019f, 4);
        // The sole has let go at the front, like a mouth.
        s.Sheet(Leather, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, z = Mathf.Cos(a), wide = z > 0f ? 0.265f : 0.205f;
            Vector3 p = V(Mathf.Sin(a) * wide * r, 0.06f, (z > 0f ? 0.7f : 0.45f) * z * r);
            return (p - V(0f, 0.045f * Flesh.Step(0.3f, 0.65f, p.z), 0f), Vector3.up);
        }, 3, 15);
        s.Sheet(Leather, (r, c) =>
        {
            float a = -c * 2f * Mathf.PI, z = Mathf.Cos(a), wide = z > 0f ? 0.265f : 0.205f, far = r < 0.6f ? 0.96f : 1f;
            Vector3 p = V(Mathf.Sin(a) * wide * (r == 0f ? 0f : far), r < 0.9f ? 0.002f : 0.06f, (z > 0f ? 0.7f : 0.45f) * z * (r == 0f ? 0f : far));
            return (p - V(0f, r < 0.9f ? 0f : 0.045f * Flesh.Step(0.3f, 0.65f, p.z), 0f), r < 0.9f ? Vector3.down : V(Mathf.Sin(a), 0f, z));
        }, 3, 15);
        for (int i = 0; i < 6; i++) Rod(s, Rust, new[] { V(-0.17f + 0.07f * i, 0.03f, 0.6f - 0.35f * Mathf.Pow(-0.17f + 0.07f * i, 2f) * 8f), V(-0.17f + 0.07f * i, 0.085f, 0.61f - 0.35f * Mathf.Pow(-0.17f + 0.07f * i, 2f) * 8f) }, t => 0.012f * (1f - 0.8f * t), 3);
        // Laces, tied by somebody else.
        for (int i = 0; i < 3; i++)
        {
            float half = Mathf.PI / 2f;
            Rod(s, Cord, 0.017f, 4, On(4 + i, half - 0.75f), On(4 + i, half - 0.3f, 0.02f), On(4 + i, half + 0.3f, 0.02f), On(4 + i, half + 0.75f));
            foreach (float side in Sides) Egg(s, Gilt, On(4 + i, half + side * 0.78f), Vector3.one * 0.024f, null, 3, 6);
        }
        Vector3 knot = On(7, Mathf.PI / 2f, 0.03f);
        Egg(s, Cord, knot, Vector3.one * 0.03f, null, 4, 5);
        foreach (float side in Sides)
        {
            Rod(s, Cord, Bend(6, knot, knot + V(side * 0.13f, 0.08f, 0.03f), knot + V(side * 0.18f, 0.0f, 0.06f), knot + V(side * 0.03f, -0.01f, 0.02f)), _ => 0.013f, 3);
            Rod(s, Cord, Bend(4, knot, knot + V(side * 0.07f, -0.05f, 0.07f), knot + V(side * 0.12f, -0.24f, 0.1f)), _ => 0.012f, 3);
        }
        // His first teeth, up to the edge, and one that fell.
        Patch(s, Crust, V(0f, 0.6f, -0.24f), V(0f, 0f, 0.16f), V(0.16f, 0f, 0f), 10);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, far = 0.12f * Mathf.Sqrt(i / 9f);
            Tooth(s, Milk, V(Mathf.Cos(a) * far, 0.66f + 0.03f * Own(i, 170), -0.25f + Mathf.Sin(a) * far), V(Own(i, 171) - 0.5f, 0.4f + Own(i, 172) * 0.5f, Own(i, 173) - 0.4f).normalized, Vector3.right, 0.085f, 0.95f);
        }
        Tooth(s, Milk, V(-0.42f, 0.045f, 0.42f), V(0.4f, 0.2f, 0.8f).normalized, Vector3.up, 0.09f, 0.95f);
        // A lock of his hair, with a ribbon.
        Vector3 lies = V(0.12f, 0.66f, -0.2f);
        for (int i = 0; i < 5; i++) Rod(s, Paint.Of("#6a4a22", 0.35f), Bend(6, lies + V(-0.02f, -0.04f, 0f), lies + V(0.12f, 0.02f + 0.01f * i, 0.02f * i - 0.03f), lies + V(0.2f, -0.13f, 0.035f * i - 0.05f), lies + V(0.14f + 0.02f * i, -0.27f, 0.05f * i - 0.08f), lies + V(0.22f, -0.33f - 0.02f * i, 0.055f * i - 0.08f)), t => 0.02f * (1f - 0.75f * t), 4);
        Egg(s, Silk, lies + V(0.1f, 0f, 0.01f), V(0.035f, 0.045f, 0.06f), null, 4, 6);
        s.Move(0, Vector3.zero, Quaternion.Euler(0f, -38f, 0f), 1f);
        return Save(8, s, 0.3f, 1f);
    }
}
