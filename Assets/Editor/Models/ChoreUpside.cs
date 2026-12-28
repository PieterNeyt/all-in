using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What the two tasks of the upside room need. Whatever belongs to the table is made upright, as it stands up there, and hangs turned over in the room.
public static class ChoreUpside
{
    public const string Cage = "Chore upside cage", Reel = "Chore upside reel", Hook = "Chore upside hook", Stand = "Chore upside stand", Claw = "Chore upside claw", Cup = "Chore upside cup", Shards = "Chore upside shards";
    public static readonly string[] Silver = { "Chore upside bell", "Chore upside mill", "Chore upside boat", "Chore upside mug" }, Trays = { "Chore upside plates", "Chore upside dish", "Chore upside glasses" };
    public const float CageHigh = 0.52f, TrayLong = 0.35f, TrayDeep = 0.17f, ClawHigh = 1.2f;

    static readonly Paint Metal = Paint.Of("#85867e", 0.65f, 0.65f), Iron = Paint.Of("#1d1e1e", 0.3f, 0.5f), Rust = Paint.Of("#3a2115", 0.1f), China = Paint.Of("#7f7969", 0.6f), Oak = Paint.Of("#3d291b", 0.35f).With(Pattern.Wood, "#1b100a", 1.4f), Hemp = Paint.Of("#6a5636", 0.05f).With(Pattern.Cloth, "#3a2d1a", 0.6f), Meat = Paint.Of("#3a1a14", 0.4f).With(Pattern.Meat, "#160706", 1f), Rot = Paint.Of("#241a14", 0.35f), Wine = Paint.Of("#1c0607", 0.7f);
    static readonly Color Tarnish = Paint.Of("#17140f").Color;

    public static GameObject[] All()
    {
        Seed(1703);
        return new[] { MakeCage(), MakeReel(), MakeHook(), MakeStand(), MakeClaw(), Bell(), Mill(), Boat(), Mug(), Plates(), Dish(), Glasses(), MakeCup(), MakeShards() };
    }

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part(name, null, Vector3.zero, s);
        return model.Save();
    }

    static void Old(Sculpt s) => s.Stain(0, (at, way, color) => Color.Lerp(color, Tarnish, 0.75f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.05f, 370) - 0.45f) / 0.35f)) * Mathf.Lerp(0.75f, 1.1f, Field(at, 0.02f, 371)));

    static Vector3[] Ring(Vector3 middle, Vector3 a, Vector3 b, float size, int points = 18) => Enumerable.Range(0, points + 1).Select(i => i * 2f * Mathf.PI / points).Select(t => middle + a * (Mathf.Cos(t) * size) + b * (Mathf.Sin(t) * size)).ToArray();

    // ---- Alone: the hook and the silver

    // Where the silver ends: it presses against the lid from below. One door hangs open.
    static GameObject MakeCage()
    {
        const float half = 0.24f, top = CageHigh;
        var s = new Sculpt();
        foreach (float y in new[] { 0.012f, 0.2f, 0.38f, top }) s.Tube(Iron, new[] { V(-half, y, -half), V(half, y, -half), V(half, y, half), V(-half, y, half), V(-half, y, -half) }, _ => 0.009f, 6);
        foreach (float x in Sides) foreach (float z in Sides) HallFurniture.Round(s, Iron, V(x * half, 0f, z * half), Vector3.up, H(0f, 0f), H(0.022f, 0.004f), H(0.012f, 0.03f), H(0.012f, top), H(0.02f, top + 0.012f), H(0f, top + 0.04f));
        for (int i = 1; i < 9; i++)
        {
            float a = Mathf.Lerp(-half, half, i / 9f);
            s.Tube(Iron, 0.0045f, 5, V(a, 0.012f, half), V(a + R(-0.006f, 0.006f), top / 2f, half + 0.004f), V(a, top, half));
            foreach (float x in Sides) s.Tube(Iron, 0.0045f, 5, V(x * half, 0.012f, a), V(x * half, top / 2f, a + R(-0.006f, 0.006f)), V(x * half, top, a));
            s.Tube(Iron, 0.0045f, 5, V(a, top, -half), V(a, top + 0.004f, 0f), V(a, top, half));
        }
        // The door, to the left and forward.
        Vector3 hinge = V(-half, 0f, -half), along = V(-0.55f, 0f, -0.84f);
        s.Tube(Iron, new[] { hinge + V(0f, 0.04f, 0f), hinge + along * 0.44f + V(0f, 0.04f, 0f), hinge + along * 0.44f + V(0f, top - 0.04f, 0f), hinge + V(0f, top - 0.04f, 0f), hinge + V(0f, 0.04f, 0f) }, _ => 0.008f, 6);
        for (int i = 1; i < 7; i++) s.Tube(Iron, 0.0045f, 5, hinge + along * (0.44f * i / 7f) + V(0f, 0.04f, 0f), hinge + along * (0.44f * i / 7f) + V(0f, top - 0.04f, 0f));
        s.Stain(0, (at, way, color) => Color.Lerp(color, Rust.Color, 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.09f, 372) - 0.4f) / 0.3f)));
        return One(Cage, s);
    }

    // Held by its two handles, along x; the line goes along the rod to its tip, and from there up.
    static GameObject MakeReel()
    {
        var s = new Sculpt();
        HallFurniture.Round(s, Oak, V(-0.17f, 0f, 0f), Vector3.right, H(0f, 0f), H(0.016f, 0.004f), H(0.018f, 0.05f), H(0.013f, 0.1f), H(0.013f, 0.24f), H(0.018f, 0.29f), H(0.016f, 0.336f), H(0f, 0.34f));
        foreach (float side in Sides) s.Lathe(Oak.Times(0.8f), V(side * 0.062f - 0.006f, 0f, 0f), Vector3.right, 28, H(0f, 0f), H(0.058f, 0f), H(0.062f, 0.004f), H(0.062f, 0.009f), H(0.058f, 0.013f), H(0f, 0.013f));
        s.Tube(Hemp, Enumerable.Range(0, 97).Select(i => i / 96f).Select(t => V(Mathf.Lerp(-0.05f, 0.05f, t), Mathf.Sin(t * 16f * Mathf.PI) * 0.041f, Mathf.Cos(t * 16f * Mathf.PI) * 0.041f)).ToArray(), _ => 0.0068f, 6);
        // The rod: half of a curtain pole, with an eye at its end and two on the way.
        Vector3 tip = HookSilver.Tip, along = tip.normalized, aside = Vector3.Cross(along, Vector3.right);
        s.Tube(Oak, new[] { along * -0.16f + aside * 0.055f, along * 0.3f + aside * 0.055f, along * 0.8f + aside * 0.03f, tip }, t => Mathf.Lerp(0.014f, 0.006f, t), 10);
        foreach (float t in new[] { 0.45f, 0.75f, 1f }) s.Tube(Iron, Ring(tip * t + aside * (0.045f * (1f - t)), Vector3.right, aside, 0.016f, 12), _ => 0.0028f, 6);
        s.Tube(Hemp, 0.0035f, 5, aside * -0.04f, tip * 0.45f, tip * 0.75f, tip);
        return One(Reel, s);
    }

    // It falls up, so its lead is above. The line is tied at the origin, below.
    static GameObject MakeHook()
    {
        var s = new Sculpt();
        s.Tube(Hemp, Ring(V(0f, 0.012f, 0f), Vector3.right, Vector3.up, 0.012f, 10), _ => 0.0035f, 6);
        HallFurniture.Round(s, Iron.Times(1.4f), V(0f, 0.02f, 0f), Vector3.up, H(0f, 0f), H(0.012f, 0.004f), H(0.022f, 0.03f), H(0.02f, 0.05f), H(0.007f, 0.066f), H(0.005f, 0.11f));
        // Three barbs.
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
            s.Tube(Iron.Times(1.6f), Enumerable.Range(0, 11).Select(k => k / 10f * 3.7f).Select(a => V(0f, 0.105f, 0f) + way * (0.026f - 0.026f * Mathf.Cos(a)) + Vector3.up * (0.026f * Mathf.Sin(a))).ToArray(), t => Mathf.Lerp(0.0045f, 0.0012f, t), 6);
        }
        return One(Hook, s);
    }

    // Every piece has a ring on top, at Eye above its foot: there the hook goes through.
    public const float Eye = 0.155f;
    static void Handle(Sculpt s) => s.Tube(Metal, Ring(V(0f, Eye, 0f), Vector3.right, Vector3.up, 0.018f), _ => 0.0038f, 7);

    static GameObject Bell()
    {
        var s = new Sculpt();
        s.Lathe(Metal, Vector3.zero, Vector3.up, 32, H(0.044f, 0.006f), H(0.05f, 0f), H(0.054f, 0.004f), H(0.047f, 0.02f), H(0.037f, 0.05f), H(0.031f, 0.07f), H(0.018f, 0.083f), H(0.008f, 0.088f), H(0.007f, 0.105f), H(0.013f, 0.113f), H(0.007f, 0.122f), H(0.006f, 0.138f), H(0f, 0.14f));
        Handle(s);
        Old(s);
        return One(Silver[0], s);
    }

    static GameObject Mill()
    {
        var s = new Sculpt();
        s.Lathe(Metal, Vector3.zero, Vector3.up, 28, H(0f, 0f), H(0.034f, 0f), H(0.037f, 0.006f), H(0.03f, 0.016f), H(0.02f, 0.034f), H(0.019f, 0.05f), H(0.03f, 0.066f), H(0.033f, 0.082f), H(0.028f, 0.094f), H(0.031f, 0.098f), H(0.024f, 0.116f), H(0.01f, 0.128f), H(0.006f, 0.139f), H(0f, 0.14f));
        for (int i = 0; i < 14; i++) s.Tube(Metal.Times(1.1f), 0.0025f, 5, Quaternion.Euler(0f, i * 360f / 14f, 0f) * V(0.0205f, 0.034f, 0f), Quaternion.Euler(0f, i * 360f / 14f, 0f) * V(0.0315f, 0.068f, 0f));
        Handle(s);
        Old(s);
        return One(Silver[1], s);
    }

    // For sauce, that went hard long ago.
    static GameObject Boat()
    {
        var s = new Sculpt();
        Vector3 Hull(float r, float c, float inside)
        {
            float a = c * 2f * Mathf.PI, x = Mathf.Cos(a), z = Mathf.Sin(a), wide = Mathf.Sin(Mathf.Lerp(0.35f, 1.5f, r));
            float lip = 0.022f * Mathf.Pow(Mathf.Max(0f, x), 4f) + 0.008f * Mathf.Pow(Mathf.Max(0f, -x), 3f);
            return V(x * (0.075f * wide + (x > 0f ? 0.03f * r * x * x * x : 0f)) * inside, 0.022f + 0.052f * r + lip * r, z * 0.04f * wide * (1f - 0.35f * Mathf.Pow(Mathf.Max(0f, x), 3f) * r) * inside);
        }
        HallFurniture.Soft(s, Metal, 9, 33, (r, c) => Hull(r, 1f - c, 1f), (r, c) => 1f);
        HallFurniture.Soft(s, Metal.Times(0.6f), 6, 33, (r, c) => Hull(1f - 0.45f * r, 1f - c, 0.95f), (r, c) => 1f - 0.5f * r);
        s.Lathe(Rot, V(0f, 0.05f, 0f), Vector3.up, 20, H(0.036f, 0f), H(0f, 0.002f));
        s.Lathe(Metal, Vector3.zero, Vector3.up, 26, H(0f, 0f), H(0.036f, 0f), H(0.038f, 0.005f), H(0.016f, 0.012f), H(0.014f, 0.024f), H(0.024f, 0.032f));
        // Its handle bends over it, up to the ring.
        s.Tube(Metal, Enumerable.Range(0, 15).Select(i => i / 14f).Select(t => V(-0.07f + 0.07f * t - 0.045f * Mathf.Sin(t * Mathf.PI), 0.062f + 0.076f * t, 0f)).ToArray(), t => Mathf.Lerp(0.007f, 0.0045f, t), 8);
        Handle(s);
        Old(s);
        return One(Silver[2], s);
    }

    static GameObject Mug()
    {
        var s = new Sculpt();
        s.Lathe(Metal, Vector3.zero, Vector3.up, 32, H(0f, 0f), H(0.042f, 0f), H(0.044f, 0.006f), H(0.037f, 0.014f), H(0.039f, 0.04f), H(0.041f, 0.043f), H(0.039f, 0.046f), H(0.036f, 0.092f), H(0.04f, 0.095f), H(0.039f, 0.103f), H(0.026f, 0.114f), H(0.01f, 0.12f), H(0.006f, 0.139f), H(0f, 0.14f));
        s.Tube(Metal, Enumerable.Range(0, 15).Select(i => i / 14f).Select(t => V(0.036f + 0.034f * Mathf.Sin(t * Mathf.PI), 0.086f - 0.062f * t, 0f)).ToArray(), t => 0.0045f + 0.0015f * Mathf.Cos(t * 6f), 8);
        Handle(s);
        Old(s);
        return One(Silver[3], s);
    }

    // ---- Together: three trays and what holds them down

    // Screwed to their ceiling: a foot, two posts beside the trays, and between them what is left of a dumb waiter.
    static GameObject MakeStand()
    {
        var s = new Sculpt();
        HallFurniture.Round(s, Iron, Vector3.zero, Vector3.up, H(0.3f, 0f), H(0.3f, 0.018f), H(0.27f, 0.026f), H(0.1f, 0.032f), H(0f, 0.034f));
        for (int i = 0; i < 6; i++) HallFurniture.Round(s, Rust, Quaternion.Euler(0f, 30f + i * 60f, 0f) * V(0f, 0.02f, 0.235f), Vector3.up, H(0.016f, 0f), H(0.015f, 0.008f), H(0f, 0.014f));
        foreach (float side in Sides)
        {
            s.Tube(Iron, new[] { V(0f, 0.03f, side * 0.06f), V(0f, 0.12f, side * 0.17f), V(0f, 0.24f, side * 0.235f), V(0f, 0.5f, side * 0.245f), V(0f, ClawHigh - 0.05f, side * 0.245f) }, _ => 0.015f, 10);
            foreach (float y in new[] { 0.3f, ClawHigh - 0.07f }) HallFurniture.Round(s, Iron, V(0f, y, side * 0.245f), Vector3.up, H(0.015f, 0f), H(0.026f, 0.01f), H(0.026f, 0.024f), H(0.015f, 0.034f));
            // The pin around which a claw turns.
            s.Tube(Iron, 0.009f, 10, V(-0.045f, ClawHigh - 0.02f, side * 0.245f), V(0.045f, ClawHigh - 0.02f, side * 0.245f));
        }
        s.Stain(0, (at, way, color) => Color.Lerp(color, Rust.Color, 0.8f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.12f, 373) - 0.42f) / 0.3f)));
        return One(Stand, s);
    }

    // From its pin over the edge of a tray, which is along +z. It turns back around x.
    static GameObject MakeClaw()
    {
        var s = new Sculpt();
        foreach (float x in Sides) s.Tube(Iron.Times(1.3f), new[] { V(x * 0.025f, 0f, 0f), V(x * 0.028f, 0.03f, 0f), V(x * 0.024f, 0.048f, 0.03f), V(x * 0.018f, 0.042f, 0.075f), V(x * 0.014f, 0.03f, 0.1f) }, t => Mathf.Lerp(0.011f, 0.004f, t), 8);
        s.Tube(Iron, 0.012f, 10, V(-0.034f, 0f, 0f), V(0.034f, 0f, 0f));
        return One(Claw, s);
    }

    // Its foot is y = 0: that stands on their table, and it is all that you see of it from above.
    static Sculpt Tray()
    {
        var s = new Sculpt();
        const int around = 72;
        // An oval with corners, and a rim that curls over.
        Vector3 On(float a, float size, float y)
        {
            float x = Mathf.Cos(a), z = Mathf.Sin(a);
            return V(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.55f) * (TrayLong - size), y, Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.55f) * (TrayDeep - size));
        }
        (float size, float y)[] under = { (0.17f, 0f), (0.032f, 0f), (0.022f, 0.004f), (0.006f, 0.02f), (0f, 0.024f), (0.003f, 0.028f) }, over = { (0.003f, 0.028f), (0.012f, 0.024f), (0.026f, 0.008f), (0.034f, 0.005f), (0.17f, 0.005f) };
        foreach ((float size, float y)[] rows in new[] { under, over })
            HallFurniture.Soft(s, Metal, rows.Length, around + 1, (r, c) => { float at = Mathf.Clamp01(r) * (rows.Length - 1); int i = Mathf.Min((int)at, rows.Length - 2); return On(-c * 2f * Mathf.PI, Mathf.Lerp(rows[i].size, rows[i + 1].size, at - i), Mathf.Lerp(rows[i].y, rows[i + 1].y, at - i)); }, (r, c) => 1f);
        // Grips at both ends, with their knots.
        foreach (float side in Sides)
        {
            s.Tube(Metal.Times(0.9f), Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => V(side * (TrayLong - 0.01f + 0.055f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.5f)), 0.026f, Mathf.Lerp(-0.085f, 0.085f, t))).ToArray(), t => 0.0075f + 0.0025f * Mathf.Sin(t * Mathf.PI), 8);
            foreach (float z in Sides) HallFurniture.Round(s, Metal, V(side * (TrayLong - 0.012f), 0.018f, z * 0.085f), Vector3.up, H(0f, 0f), H(0.013f, 0.004f), H(0.013f, 0.012f), H(0f, 0.02f));
        }
        Old(s);
        return s;
    }

    static GameObject Laid(string name, Sculpt load)
    {
        var model = new Model(name);
        model.Part("Tray", null, Vector3.zero, Tray());
        model.Part("Load", null, V(0f, 0.005f, 0f), load);
        return model.Save();
    }

    static void Plate(Sculpt s, Vector3 at, float size) => s.Lathe(China.Times(R(0.8f, 1.05f)), at, Vector3.up, 40, H(size * 0.5f, 0f), H(size * 0.6f, 0.005f), H(size * 0.96f, 0.015f), H(size, 0.018f), H(size * 0.95f, 0.019f), H(size * 0.7f, 0.01f), H(size * 0.62f, 0.006f), H(0f, 0.005f));

    static GameObject Plates()
    {
        var s = new Sculpt();
        for (int i = 0; i < 6; i++) Plate(s, V(-0.17f + R(-0.004f, 0.004f), i * 0.0085f, R(-0.004f, 0.004f)), 0.125f);
        for (int i = 0; i < 4; i++) Plate(s, V(0.1f + R(-0.004f, 0.004f), i * 0.0085f, R(-0.004f, 0.004f)), 0.1f);
        // Something was left between the last ones.
        for (int i = 0; i < 5; i++) s.Lathe(i % 2 == 0 ? Meat : Rot, V(0.1f + R(-0.045f, 0.045f), 0.036f, R(-0.045f, 0.045f)), Vector3.up, 12, H(R(0.012f, 0.026f), 0f), H(0.014f, 0.01f), H(0f, R(0.012f, 0.02f)));
        for (int i = 0; i < 5; i++)
        {
            float x = 0.22f + i * 0.014f;
            s.Tube(Metal.Times(R(0.6f, 1f)), new[] { V(x, 0.004f, -0.09f), V(x + 0.002f, 0.005f, 0f), V(x, 0.009f, 0.05f) }, t => Mathf.Lerp(0.0055f, 0.0035f, t), 7);
            s.Tube(Metal, Ring(V(x, 0.008f, 0.068f), Vector3.right * 0.6f, Vector3.forward, 0.016f, 12), _ => 0.003f, 6);
        }
        return Laid(Trays[0], s);
    }

    // Under a dome, and from below it a few fingers that did not fit.
    static GameObject Dish()
    {
        var s = new Sculpt();
        s.Lathe(Metal, V(-0.04f, 0f, 0f), Vector3.up, 48, H(0.145f, 0.004f), H(0.148f, 0f), H(0.152f, 0.006f), H(0.143f, 0.014f), H(0.14f, 0.05f), H(0.122f, 0.09f), H(0.088f, 0.12f), H(0.045f, 0.136f), H(0.012f, 0.14f), H(0.009f, 0.148f), H(0.02f, 0.158f), H(0.016f, 0.168f), H(0f, 0.171f));
        Old(s);
        for (int i = 0; i < 4; i++)
        {
            float z = -0.045f + i * 0.026f, far = 0.075f + 0.014f * Mathf.Sin(i * 1.4f);
            s.Tube(Meat, Enumerable.Range(0, 7).Select(k => k / 6f).Select(t => V(0.09f + far * t, 0.01f + 0.011f * Mathf.Sin(t * Mathf.PI), z + 0.012f * t * (i - 1.5f))).ToArray(), t => 0.0088f - 0.003f * t + 0.0014f * Mathf.Cos(t * 4f * Mathf.PI), 9);
        }
        for (int i = 0; i < 7; i++) s.Lathe(Rot.Times(R(0.7f, 1.4f)), V(0.25f + R(-0.03f, 0.03f), 0f, R(-0.08f, 0.08f)), Vector3.up, 14, H(0.006f, 0f), H(0.02f, 0.012f), H(0.019f, 0.025f), H(0.006f, 0.034f), H(0f, 0.032f));
        return Laid(Trays[1], s);
    }

    static GameObject Glasses()
    {
        var s = new Sculpt();
        foreach ((float x, float z) in new[] { (-0.24f, 0.05f), (-0.17f, -0.06f), (-0.1f, 0.055f), (0.12f, 0.05f), (0.2f, -0.055f) }) Goblet(s, V(x, 0f, z));
        // A jug, still full.
        s.Lathe(Metal, V(0.01f, 0f, -0.03f), Vector3.up, 36, H(0f, 0f), H(0.045f, 0f), H(0.047f, 0.006f), H(0.036f, 0.014f), H(0.055f, 0.04f), H(0.06f, 0.07f), H(0.045f, 0.105f), H(0.03f, 0.13f), H(0.034f, 0.155f), H(0.04f, 0.166f), H(0.036f, 0.164f), H(0.028f, 0.14f));
        s.Lathe(Wine, V(0.01f, 0.138f, -0.03f), Vector3.up, 24, H(0.029f, 0f), H(0f, 0.001f));
        s.Tube(Metal, Enumerable.Range(0, 13).Select(i => i / 12f).Select(t => V(0.045f + 0.045f * Mathf.Sin(t * Mathf.PI), 0.15f - 0.1f * t, -0.03f)).ToArray(), _ => 0.0055f, 8);
        Old(s);
        return Laid(Trays[2], s);
    }

    static void Goblet(Sculpt s, Vector3 at) => s.Lathe(Metal, at, Vector3.up, 28, H(0f, 0f), H(0.032f, 0f), H(0.031f, 0.004f), H(0.008f, 0.012f), H(0.006f, 0.05f), H(0.012f, 0.057f), H(0.007f, 0.064f), H(0.027f, 0.08f), H(0.034f, 0.105f), H(0.031f, 0.14f), H(0.029f, 0.14f), H(0.031f, 0.105f), H(0f, 0.088f));

    // The one that slides off.
    static GameObject MakeCup()
    {
        var s = new Sculpt();
        s.Lathe(China, Vector3.zero, Vector3.up, 32, H(0f, 0f), H(0.022f, 0f), H(0.024f, 0.006f), H(0.034f, 0.02f), H(0.041f, 0.045f), H(0.043f, 0.066f), H(0.04f, 0.066f), H(0.037f, 0.045f), H(0f, 0.014f));
        s.Tube(China, Enumerable.Range(0, 11).Select(i => i / 10f).Select(t => V(0.039f + 0.024f * Mathf.Sin(t * Mathf.PI), 0.055f - 0.034f * t, 0f)).ToArray(), _ => 0.004f, 8);
        return One(Cup, s);
    }

    static GameObject MakeShards()
    {
        var s = new Sculpt();
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, far = 0.025f + 0.017f * i * R(0.7f, 1f), size = R(0.012f, 0.03f);
            Vector3 at = V(Mathf.Cos(a) * far, 0.002f, Mathf.Sin(a) * far);
            Vector3 Corner(float turn, float up) => at + Quaternion.Euler(0f, a * 70f + turn, 0f) * V(size * R(0.6f, 1.1f), up, 0f);
            Vector3 p = Corner(0f, 0f), q = Corner(115f, R(0f, 0.012f)), r = Corner(230f, R(0.004f, 0.02f));
            Vector3 up = Vector3.Cross(q - p, r - p).normalized;
            if (up.y < 0f) up = -up;
            Flat(s, China.Times(R(0.8f, 1.1f)), up, p + up * 0.004f, q + up * 0.004f, r + up * 0.004f);
            foreach ((Vector3 from, Vector3 to) in new[] { (p, q), (q, r), (r, p) }) Flat(s, China.Times(0.5f), Vector3.Cross(up, to - from) * Mathf.Sign(Vector3.Dot(Vector3.Cross(up, to - from), (from + to) / 2f - at)), from, to, to + up * 0.004f, from + up * 0.004f);
        }
        return One(Shards, s);
    }
}
