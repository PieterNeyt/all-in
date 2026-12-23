using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Ironwork;

// What makes the rooms below stairs differ from each other: pipes, lanterns, signs of the host, and what guests of before left behind.
// Every model lies in the room itself, so it is put at zero. Nothing here is solid: it hangs above, stands in a corner or lies on a wall that does not breathe.
public static class CellarDress
{
    const float InX = 3.9f, OutX = 8.5f, MiddleZ = 0.2f, WallN = 1.15f, CornerX = 9.7f, SignZ = 1.4f;

    static readonly Paint Lead = Paint.Of("#77726e", 0.45f, 0.4f).With(Pattern.Metal, "#5a3a28", 1.6f), OldCopper = Paint.Of("#a8643e", 0.5f, 0.6f).With(Pattern.Metal, "#4f7f6c", 1.3f), Rusty = Paint.Of("#7a4a30", 0.25f, 0.3f).With(Pattern.Metal, "#3a2219", 2f), ValveRed = Paint.Of("#8c2420", 0.4f), Beam = Paint.Of("#6a4c33", 0.2f).With(Pattern.Wood, "#2a1b10", -1.4f), Post = Paint.Of("#6a4c33", 0.2f).With(Pattern.Wood, "#2a1b10", 1.4f);
    static readonly Paint Rim = Paint.Of("#7c1822", 0.5f), Root = Paint.Of("#7a6248", 0.2f).With(Pattern.Wood, "#33261a", 2.2f), Yellow = Paint.Of("#f0c23a", 0.6f), Beak = Paint.Of("#d8662a", 0.5f), Chalk = Paint.Of("#d6d2c2", 0.05f), Slate = Paint.Of("#4b4a50", 0.3f), Glow = Paint.Of("#7fe0a8", 0.3f, 0f, 1.5f), Stem = Paint.Of("#c9d6b8", 0.3f), WaterFall = Paint.Of("#8fb0b4", 0.95f);
    static readonly Paint[] Cloths = { Linen, Paint.Of("#8f3f4a", 0.05f).With(Pattern.Cloth, "#5e2530", 1f), Paint.Of("#5f7f8c", 0.05f).With(Pattern.Cloth, "#3c5560", 1f), Paint.Of("#c9a860", 0.05f).With(Pattern.Cloth, "#8a7038", 1f) };

    // The colour of each tunnel, on the thing around the corner and in the way in.
    public static readonly (string color, Vector3 at, float range, float power)[][] Lamps =
    {
        new[] { ("#ffe6b0", V(9.1f, 2.05f, 0.2f), 3.4f, 1.3f), ("#ffe6b0", V(InX, 2.55f, -4.75f), 4f, 1.4f) },
        new[] { ("#ff9a5c", V(9.15f, 2f, 0.2f), 3.4f, 1.5f), ("#b9a0d2", V(InX, 2.55f, -4.75f), 4f, 1.5f) },
        new[] { ("#8fe8a8", V(9.1f, 2.05f, 0.2f), 3.4f, 1.4f), ("#7fd8a0", V(InX, 2.55f, -4.75f), 4f, 1.7f) },
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Stonework.R(a, b);
    static readonly float[] Sides = { -1f, 1f };

    public static GameObject[] OfCellar() => new[] { Vault(), Tunnel(0), Tunnel(1), Tunnel(2) };
    public static GameObject[] OfBelow() => new[] { KitchenPipes(), ComfortPipes() };

    // ---- What many places have

    static void Pipe(Sculpt s, Paint paint, float thick, params Vector3[] path)
    {
        for (int i = 0; i < path.Length - 1; i++)
        {
            Vector3 way = (path[i + 1] - path[i]).normalized;
            float length = (path[i + 1] - path[i]).magnitude;
            s.Lathe(paint, path[i], way, 14, H(thick, 0f), H(thick, length));
            // Pieces of different lengths, as they were at hand.
            for (float at = R(0.25f, 0.6f); at < length - 0.12f; at += R(0.9f, 1.9f))
                s.Lathe(paint.Times(R(0.7f, 1.1f)), path[i] + way * at, way, 14, H(thick, -0.045f), H(thick * 1.4f, -0.04f), H(thick * 1.4f, 0.04f), H(thick, 0.045f));
        }
        for (int i = 1; i < path.Length - 1; i++) Ball(s, paint.Times(0.9f), path[i], thick * 1.35f);
    }

    static void Ball(Sculpt s, Paint paint, Vector3 at, float size) =>
        s.Lathe(paint, at, Vector3.up, 14, Enumerable.Range(0, 9).Select(i => H(Mathf.Sin(i * Mathf.PI / 8f) * size, -Mathf.Cos(i * Mathf.PI / 8f) * size)).ToArray());

    static void Valve(Sculpt s, Vector3 at, Vector3 outward)
    {
        s.Lathe(Lead, at, outward, 12, H(0.03f, 0f), H(0.022f, 0.06f), H(0.012f, 0.11f), H(0f, 0.11f));
        Vector3 middle = at + outward * 0.1f, side = Vector3.Cross(outward, Vector3.up).normalized;
        Hoop(s, ValveRed, middle, outward, 0.09f, 0.011f, 28, 8);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * Mathf.PI / 3f + 0.3f;
            Vector3 way = (side * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * 0.09f;
            s.Tube(ValveRed, 0.008f, 7, middle - way, middle + way);
        }
    }

    // Hangs from its top. The light itself is a lamp of the room.
    static void Lantern(Sculpt s, Vector3 top, float rod, string color)
    {
        s.Lathe(Iron, top, Vector3.down, 14, H(0.05f, 0f), H(0.045f, 0.02f), H(0.008f, 0.03f), H(0.008f, rod));
        Vector3 at = top + Vector3.down * rod;
        s.Lathe(Iron, at, Vector3.down, 18, H(0.01f, 0f), H(0.05f, 0.015f), H(0.09f, 0.045f), H(0.085f, 0.05f), H(0f, 0.05f));
        s.Lathe(Paint.Of(color, 0.4f, 0f, 1.7f), at, Vector3.down, 18, H(0.05f, 0.05f), H(0.06f, 0.09f), H(0.055f, 0.17f), H(0.03f, 0.2f), H(0f, 0.205f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.right;
            s.Tube(Iron, 0.0055f, 6, at + way * 0.08f + Vector3.down * 0.05f, at + way * 0.083f + Vector3.down * 0.15f, at + way * 0.03f + Vector3.down * 0.225f);
        }
        Hoop(s, Iron, at + Vector3.down * 0.13f, Vector3.up, 0.085f, 0.0055f, 24, 6);
    }

    static void WallLantern(Sculpt s, Vector3 wall, Vector3 outward, string color)
    {
        s.Box(Iron, wall, V(0.05f, 0.13f, 0.02f), 0.01f, Quaternion.LookRotation(outward));
        Vector3 end = wall + outward * 0.24f + Vector3.up * 0.1f;
        s.Tube(Iron, 0.012f, 8, wall + Vector3.down * 0.08f, wall + outward * 0.12f + Vector3.up * 0.05f, end);
        s.Tube(Iron, 0.009f, 8, wall + Vector3.up * 0.1f, end);
        Lantern(s, end, 0.05f, color);
    }

    // A plate of the host, rusting from its screws. Lines from top to bottom.
    static void Plate(Sculpt s, Vector3 middle, Vector3 outward, float halfWide, float halfHigh, float tilt, params (string words, float high)[] lines)
    {
        Quaternion turn = Quaternion.LookRotation(outward) * Quaternion.Euler(0f, 0f, tilt);
        s.Box(Rim, middle, V(halfWide, halfHigh, 0.012f), 0.012f, turn, 3);
        s.Box(Enamel, middle + outward * 0.006f, V(halfWide - 0.025f, halfHigh - 0.025f, 0.012f), 0.01f, turn, 3);
        foreach (float x in Sides)
            foreach (float y in Sides)
            {
                Vector3 screw = middle + turn * V(x * (halfWide - 0.05f), y * (halfHigh - 0.05f), 0.0175f);
                Rivet(s, Rusty, screw, outward, 0.011f);
                Drips(s, Rusty, screw - turn * V(0.004f, 0f, 0f), screw + turn * V(0.004f, 0f, 0f), outward, 1, 0.07f);
            }
        float at = (lines.Sum(l => l.high) + (lines.Length - 1) * 0.035f) / 2f;
        foreach ((string words, float high) in lines)
        {
            Write(s, Letter, words, middle + turn * V(0f, at - high / 2f, 0.0195f), outward, turn * Vector3.up, high, high * 0.06f);
            at -= high + 0.035f;
        }
    }

    // Written by a guest, on a stone that was flat enough.
    static void Scratched(Sculpt s, Vector3 middle, Vector3 outward, float halfWide, float halfHigh, params (string words, float high)[] lines)
    {
        s.Box(Slate, middle, V(halfWide, halfHigh, 0.05f), 0.03f, Quaternion.LookRotation(outward), 3);
        float at = (lines.Sum(l => l.high) + (lines.Length - 1) * 0.05f) / 2f;
        foreach ((string words, float high) in lines)
        {
            Write(s, Chalk, words, middle + V(0f, at - high / 2f, 0f) + outward * 0.051f, outward, Vector3.up, high, 0.0035f, 0.32f);
            at -= high + 0.05f;
        }
    }

    static void Case(Sculpt s, Vector3 foot, Vector3 half, float turn, string color, float lean = 0f)
    {
        Quaternion q = Quaternion.Euler(0f, turn, lean);
        Paint leather = Paint.Of(color, 0.35f).With(Pattern.Leather, "#2a180e", 3f), strap = Paint.Of("#3a2415", 0.4f);
        Vector3 middle = foot + V(0f, half.y, 0f);
        s.Box(leather, middle, half, 0.035f, q, 3);
        foreach (float x in Sides)
        {
            s.Box(strap, middle + q * V(x * half.x * 0.55f, 0f, 0f), V(0.018f, half.y + 0.004f, half.z + 0.004f), 0.004f, q);
            foreach (float y in Sides) s.Box(Brass, middle + q * V(x * (half.x - 0.025f), y * (half.y - 0.025f), half.z - 0.012f), V(0.03f, 0.03f, 0.016f), 0.006f, q);
        }
        s.Tube(strap, 0.011f, 8, middle + q * V(-0.07f, half.y, 0f), middle + q * V(-0.05f, half.y + 0.035f, 0f), middle + q * V(0.05f, half.y + 0.035f, 0f), middle + q * V(0.07f, half.y, 0f));
        s.Box(Linen, middle + q * V(half.x * 0.2f, -half.y * 0.15f, half.z + 0.006f), V(0.045f, 0.028f, 0.003f), 0.002f, q * Quaternion.Euler(0f, 0f, 9f), 1);
    }

    static void LongBone(Sculpt s, Vector3 from, Vector3 to, float thick = 1f)
    {
        Vector3 way = (to - from).normalized;
        float length = (to - from).magnitude;
        s.Lathe(Bone, from, way, 10, H(0f, -0.012f * thick), H(0.022f * thick, 0f), H(0.02f * thick, 0.02f), H(0.011f * thick, 0.05f), H(0.011f * thick, length - 0.05f), H(0.02f * thick, length - 0.02f), H(0.022f * thick, length), H(0f, length + 0.012f * thick));
    }

    // ---- The cellar

    public static GameObject Vault()
    {
        Stonework.Seed(71);
        var model = new Model("Cellar dress");
        var iron = new Sculpt();
        const float pipeZ = 3.73f, high = 2.31f;
        Pipe(iron, OldCopper, 0.055f, V(-9.45f, high, pipeZ), V(9.45f, high, pipeZ));
        Pipe(iron, Lead, 0.032f, V(-9.45f, high + 0.13f, pipeZ + 0.02f), V(5.95f, high + 0.13f, pipeZ + 0.02f), V(5.95f, 0.02f, pipeZ + 0.02f));
        Pipe(iron, OldCopper, 0.045f, V(5.6f, high, pipeZ), V(5.6f, 1.25f, pipeZ), V(5.6f, 0.02f, pipeZ));
        Valve(iron, V(5.6f, 1.25f, pipeZ - 0.05f), Vector3.back);
        // The way on: the only cold light in here.
        foreach (float z in new[] { -1.42f, 2.72f }) WallLantern(iron, V(-9.42f, 2.2f, z), Vector3.right, "#a8f0e0");
        WallLantern(iron, V(4.7f, 2f, 3.6f), Vector3.back, "#ffc070");
        model.Part("Pipes", null, Vector3.zero, iron);

        var signs = new Sculpt();
        Plate(signs, V(-9.41f, 1.5f, 3.1f), Vector3.right, 0.4f, 0.2f, 1.5f, ("THIS WAY", 0.1f), ("PLEASE", 0.07f));
        Plate(signs, V(-5.02f, 1.62f, -5.55f), Vector3.left, 0.52f, 0.33f, -2f, ("YOUR SUITE", 0.095f), ("MINIBAR: BUCKET", 0.055f), ("CHECK-OUT: NO", 0.055f), ("PLEASE DO NOT RATTLE", 0.045f));
        // On the bars: outside for the host, inside for the guest.
        Vector3 card = V(-5.7f, 0.94f, -2.85f);
        Hoop(signs, Linen, card + V(0f, 0.2f, 0f), Vector3.forward, 0.045f, 0.008f, 20, 6);
        signs.Box(Linen, card, V(0.095f, 0.155f, 0.004f), 0.003f, null, 1);
        foreach (float way in Sides)
        {
            string[] words = way > 0f ? new[] { "DO NOT", "DISTURB", "HIM" } : new[] { "PLEASE", "MAKE UP", "MY CELL" };
            for (int i = 0; i < 3; i++) Write(signs, i == 2 ? Rim : Letter, words[i], card + V(0f, 0.08f - i * 0.075f, way * 0.0055f), Vector3.forward * way, Vector3.up, 0.035f, 0.0025f);
        }
        Scratched(signs, V(-2.35f, 1.42f, -6.47f), Vector3.forward, 0.62f, 0.27f, ("ROOM SERVICE", 0.1f), ("IS VERY SLOW", 0.1f));
        model.Part("Signs", null, Vector3.zero, signs);

        var luggage = new Sculpt();
        const float z0 = -2.2f;
        Case(luggage, V(1.45f, 0f, z0), V(0.42f, 0.17f, 0.23f), 4f, "#7a4a2a");
        Case(luggage, V(1.5f, 0.34f, z0), V(0.36f, 0.13f, 0.21f), -7f, "#4f5f4a");
        Case(luggage, V(1.42f, 0.6f, z0 + 0.01f), V(0.27f, 0.1f, 0.18f), 12f, "#8f3a34");
        Case(luggage, V(2.28f, 0f, z0 - 0.02f), V(0.3f, 0.24f, 0.2f), -3f, "#8a6a3c");
        Case(luggage, V(2.3f, 0.48f, z0), V(0.33f, 0.12f, 0.2f), 6f, "#3f4a5c");
        Case(luggage, V(2.98f, 0.02f, z0), V(0.13f, 0.32f, 0.2f), 0f, "#6b3a26", -9f);
        luggage.Lathe(Paint.Of("#b08a94", 0.2f), V(2.28f, 0.72f, z0), Vector3.up, 28, H(0.17f, 0f), H(0.17f, 0.17f), H(0.18f, 0.17f), H(0.18f, 0.22f), H(0f, 0.225f));
        Bear(luggage, V(1.42f, 0.8f, z0 + 0.02f), 20f);
        luggage.Box(Beam, V(2.66f, 0.42f, z0 + 0.225f), V(0.02f, 0.42f, 0.012f), 0.005f, Quaternion.Euler(-4f, 0f, 0f));
        Plate(luggage, V(2.66f, 0.98f, z0 + 0.25f), Vector3.forward, 0.36f, 0.14f, -3f, ("LEFT LUGGAGE", 0.07f), ("THEY LEFT. IT DID NOT.", 0.034f));
        model.Part("Luggage", null, Vector3.zero, luggage);

        // In the gap in the pile of barrels lies the one who asked for a tasting.
        var guest = new Sculpt();
        foreach (float side in Sides)
            for (int i = 0; i < 5; i++)
                guest.Tube(Bone, 0.0095f, 6, V(3.3f, 1.13f, 5.42f + i * 0.055f), V(3.3f + side * 0.1f, 1.1f, 5.42f + i * 0.055f), V(3.3f + side * 0.125f, 1.02f, 5.4f + i * 0.055f), V(3.3f + side * 0.06f, 0.95f, 5.39f + i * 0.055f));
        guest.Tube(Bone, 0.016f, 8, V(3.3f, 1.13f, 5.32f), V(3.3f, 1.14f, 5.75f));
        LongBone(guest, V(3.17f, 1.08f, 5.4f), V(3.08f, 1.08f, 5.1f));
        foreach (float x in Sides) LongBone(guest, V(3.08f + x * 0.014f, 1.07f, 5.08f), V(3.06f + x * 0.012f, 0.8f, 5f), 0.65f);
        for (int i = 0; i < 4; i++) guest.Tube(Bone, 0.0065f, 6, V(3.035f + i * 0.017f, 0.785f, 4.995f), V(3.03f + i * 0.02f, 0.73f, 4.975f), V(3.035f + i * 0.017f, 0.7f, 4.99f));
        guest.Lathe(Paint.Of("#9fb0a8", 0.95f), V(3.06f, 0.67f, 4.965f), Vector3.up, 18, H(0.032f, 0f), H(0.004f, 0.006f), H(0.004f, 0.075f), H(0.034f, 0.105f), H(0.038f, 0.15f), H(0.032f, 0.18f), H(0.03f, 0.18f), H(0f, 0.12f));
        PartyHat(guest, V(3.3f, 1.09f, 5.2f), Quaternion.Euler(-14f, 0f, 16f));
        model.Part("Guest in the barrels", null, Vector3.zero, guest);
        model.Joint("Skull place", null, V(3.3f, 0.99f, 5.2f), Quaternion.Euler(8f, 172f, 10f));
        return model.Save();
    }

    static void Bear(Sculpt s, Vector3 foot, float turn)
    {
        Paint fur = Paint.Of("#9a7448", 0.05f).With(Pattern.Cloth, "#6a4c2c", 1.4f);
        Quaternion q = Quaternion.Euler(0f, turn, 0f);
        var bear = new Volume().Ball(V(0f, 0.075f, 0f), V(0.065f, 0.08f, 0.055f)).Ball(V(0.01f, 0.18f, 0.005f), V(0.055f, 0.052f, 0.05f)).Ball(V(0.01f, 0.168f, 0.05f), V(0.024f, 0.02f, 0.02f));
        foreach (float side in Sides) bear.Ball(V(0.01f + side * 0.045f, 0.225f, 0f), V(0.02f, 0.02f, 0.012f)).Limb(V(side * 0.06f, 0.11f, 0.01f), V(side * 0.1f, 0.05f, 0.04f), 0.021f, 0.02f).Limb(V(side * 0.04f, 0.025f, 0.02f), V(side * 0.06f, 0.025f, 0.11f), 0.026f, 0.025f);
        bear.Skin(s, fur, 0.018f, foot, q);
        // One eye is left.
        s.Lathe(Black, foot + q * V(0.03f, 0.19f, 0.05f), q * V(0.3f, 0.1f, 1f).normalized, 10, H(0.008f, 0f), H(0f, 0.006f));
    }

    static void PartyHat(Sculpt s, Vector3 foot, Quaternion turn)
    {
        Vector3 up = turn * Vector3.up;
        s.Lathe(Cloths[1], foot, up, 20, H(0.062f, 0f), H(0.04f, 0.07f), H(0.004f, 0.17f), H(0f, 0.17f));
        foreach (float at in new[] { 0.03f, 0.08f }) Hoop(s, Yellow, foot + up * at, up, 0.065f - at * 0.36f, 0.005f, 20, 6);
        Ball(s, Yellow, foot + up * 0.175f, 0.016f);
    }

    // ---- The tunnels, each with a trade of its own

    public static GameObject Tunnel(int i)
    {
        Stonework.Seed(80 + i);
        Cellar.random = new System.Random(90 + i);
        var model = new Model("Cellar tunnel dress " + (i + 1));
        var all = new Sculpt();
        Lantern(all, V(InX, 4.32f, -4.85f), 1.15f, new[] { "#ffe9bc", "#e0b0f0", "#a8f0c0" }[i]);
        Lantern(all, V(6.2f, 2.68f, MiddleZ), 0.06f, "#b8f0ea");
        Lantern(all, V(OutX, 2.68f, 2.8f), 0.06f, "#b8f0ea");
        Lantern(all, V(OutX, 4.32f, 4.85f), 1.05f, "#d8f4ee");
        // How far you are.
        Plate(all, V(InX, 2.33f, SignZ - 0.07f), Vector3.back, 0.24f, 0.2f, new[] { 0f, 4f, -9f }[i], (new[] { "I", "II", "III" }[i], 0.24f));
        model.Part("Lanterns", null, Vector3.zero, all);
        var own = new Sculpt();
        if (i == 0) Laundry(own);
        else if (i == 1) Bones(model, own);
        else Roots(own);
        model.Part(new[] { "Laundry", "Bones", "Roots" }[i], null, Vector3.zero, own);
        return model.Save();
    }

    // Timber holds the roof, and the washing of guests who do not need it any more hangs to dry.
    static void Laundry(Sculpt s)
    {
        foreach (float x in new[] { 5.68f, 6.65f })
        {
            float low = Cellar.R(-0.01f, 0.01f);
            foreach (float side in Sides)
            {
                s.Box(Post, V(x + side * 0.015f, 0.87f, MiddleZ + side * 0.865f), V(0.065f, 0.87f, 0.055f), 0.014f, Quaternion.Euler(side, 0f, low * 60f), 3);
                s.Beam(Beam, V(x, 1.72f, MiddleZ + side * 0.84f), V(x, 2.3f, MiddleZ + side * 0.42f), 0.055f, 0.055f);
            }
            s.Box(Beam, V(x, 2.34f + low, MiddleZ), V(0.075f, 0.065f, 0.53f), 0.014f, Quaternion.Euler(low * 200f, 0f, 0f), 3);
        }
        Pipe(s, OldCopper, 0.035f, V(5.52f, 1.42f, WallN - 0.09f), V(6.88f, 1.42f, WallN - 0.09f));
        // Above everybody's head.
        Vector3 Line(float t) => V(Mathf.Lerp(2.24f, 5.56f, t), 3.05f - 0.16f * Mathf.Sin(t * Mathf.PI), -4.62f);
        s.Tube(Linen, 0.006f, 6, Curve(16, Line));
        Hang(s, Line(0.12f), 0.24f, 0.5f, Cloths[0]);
        Sock(s, Line(0.27f), Cloths[1]);
        Sock(s, Line(0.33f), Cloths[2]);
        Drawers(s, Line(0.5f), Cloths[0]);
        Sock(s, Line(0.66f), Cloths[3]);
        Hang(s, Line(0.82f), 0.27f, 0.44f, Cloths[2]);

        // Around the corner: three bags on hooks. One is not finished.
        s.Box(Beam, V(CornerX - 0.075f, 1.98f, MiddleZ), V(0.018f, 0.06f, 0.82f), 0.008f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 hook = V(CornerX - 0.13f, 1.95f, MiddleZ + (i - 1) * 0.54f);
            s.Tube(Iron, 0.009f, 7, hook + V(0.05f, 0.02f, 0f), hook + V(-0.02f, -0.03f, 0f), hook + V(-0.03f, 0.02f, 0f));
            float size = new[] { 1f, 1.18f, 0.9f }[i], lump = i * 2.3f;
            HallFurniture.Soft(s, Cloths[i == 1 ? 0 : i + 1], 18, 33, (r, c) =>
            {
                float angle = c * -2f * Mathf.PI, wide = 0.03f + 0.15f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(r * 1.02f) * Mathf.PI * 0.94f), 0.6f) * Mathf.Clamp01(r * 3f) * (1f + 0.12f * Mathf.Sin(angle * 3f + r * 7f + lump));
                return hook + V(-0.03f + Mathf.Cos(angle) * wide * 0.62f, -0.03f - r * 0.72f * size, Mathf.Sin(angle) * wide * size);
            }, (r, c) => 0.72f + 0.34f * r);
        }
        // The toe of a shoe looks out of the middle one.
        s.Box(Paint.Of("#2d211b", 0.55f), V(CornerX - 0.19f, 1.86f, MiddleZ + 0.03f), V(0.03f, 0.075f, 0.036f), 0.025f, Quaternion.Euler(0f, 0f, 14f), 4);
        Plate(s, V(CornerX - 0.07f, 2.32f, MiddleZ), Vector3.left, 0.44f, 0.14f, 1f, ("LAUNDRY", 0.09f), ("OWNERS NOT INCLUDED", 0.034f));
    }

    static void Hang(Sculpt s, Vector3 top, float half, float high, Paint cloth)
    {
        foreach (float side in Sides)
        {
            s.Sheet(cloth, (r, c) =>
            {
                float x = c * 2f - 1f, fold = 0.018f * Mathf.Sin(side * x * 7f + 1f) * (0.3f + r);
                return (top + V(side * x * half, 0.01f - r * high, side * 0.004f + fold), (V(-Mathf.Cos(side * x * 7f + 1f) * 0.45f, 0f, 1f) * side).normalized);
            }, 7, 15);
            s.Box(Beam, top + V(side * half * 0.85f, 0.01f, 0f), V(0.009f, 0.04f, 0.012f), 0.004f);
        }
    }

    static void Sock(Sculpt s, Vector3 top, Paint cloth)
    {
        s.Tube(cloth, new[] { top, top + V(0f, -0.14f, 0f), top + V(0.005f, -0.25f, 0f), top + V(0.05f, -0.31f, 0f), top + V(0.12f, -0.32f, 0f) }, t => 0.036f - 0.008f * Mathf.Abs(t - 0.6f), 12);
        s.Box(Beam, top, V(0.009f, 0.04f, 0.045f), 0.004f);
    }

    static void Drawers(Sculpt s, Vector3 top, Paint cloth)
    {
        s.Box(cloth, top + V(0f, -0.1f, 0f), V(0.17f, 0.11f, 0.025f), 0.024f, null, 4);
        foreach (float side in Sides)
        {
            s.Tube(cloth, new[] { top + V(side * 0.09f, -0.15f, 0f), top + V(side * 0.115f, -0.4f, 0.012f), top + V(side * 0.12f, -0.62f, 0f) }, t => Mathf.Lerp(0.078f, 0.05f, t), 14);
            s.Box(Beam, top + V(side * 0.13f, 0f, 0f), V(0.009f, 0.04f, 0.032f), 0.004f);
        }
        foreach ((float x, float y, float z) in new[] { (-0.09f, -0.09f, -0.024f), (0.06f, -0.13f, -0.024f), (0.12f, -0.36f, -0.05f), (-0.12f, -0.42f, -0.05f) }) s.Lathe(Rim, top + V(x, y, z), Vector3.back, 10, H(0.02f, 0f), H(0f, 0.006f));
    }

    // Ribs of cut stone, and the wall of fame.
    static void Bones(Model model, Sculpt s)
    {
        foreach (float x in new[] { 5.72f, 6.68f })
        {
            const int pieces = 13;
            Vector3 On(float along, float a)
            {
                float across = Mathf.Sin(a * Mathf.PI / 2f) * 0.92f;
                return V(along, 1.6f + 1.07f * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(across) / 0.92f), 2.2f)), MiddleZ + across);
            }
            for (int k = 0; k < pieces; k++)
            {
                float a = k * 2f / pieces - 1f, b = (k + 1f) * 2f / pieces - 1f;
                Vector3 p = On(x - 0.11f, a), q = On(x + 0.11f, a), r = On(x + 0.11f, b), t = On(x - 0.11f, b);
                Cellar.Stone(s, Cellar.Rib.Times(Cellar.R(0.85f, 1.15f)), p, q, r, t, Cellar.Down(q - t, r - p), -0.06f, 0.07f, 0.025f, 0.006f);
            }
            foreach (float side in Sides) s.Prism(Cellar.Rib, V(x, 1.32f, MiddleZ + side * 0.9f), H(0.05f, 0.03f), V(x, 1.6f, MiddleZ + side * 0.86f), H(0.13f, 0.085f));
        }
        Vector3 stand = V(2.42f, 0f, -4.42f);
        s.Lathe(Brass, stand, Vector3.up, 24, H(0.1f, 0f), H(0.115f, 0.02f), H(0.1f, 0.1f), H(0.125f, 0.42f), H(0.13f, 0.43f), H(0.118f, 0.43f), H(0.095f, 0.1f), H(0f, 0.1f));
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 1.05f;
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            LongBone(s, stand + way * 0.03f + V(0f, 0.12f, 0f), stand + way * 0.085f + V(0f, 0.66f + 0.05f * (i % 3), 0f), 1.15f);
        }
        Plate(s, V(2.26f, 1.35f, -4.72f), Vector3.right, 0.3f, 0.12f, 2f, ("WALKING STICKS", 0.05f), ("TAKE ONE", 0.04f));

        const float shelf = 1.42f;
        s.Box(Beam, V(CornerX - 0.16f, shelf, MiddleZ), V(0.14f, 0.022f, 0.86f), 0.008f);
        foreach (float side in Sides) s.Box(Iron, V(CornerX - 0.12f, shelf - 0.09f, MiddleZ + side * 0.62f), V(0.085f, 0.012f, 0.012f), 0.004f, Quaternion.Euler(0f, 0f, 40f));
        string[] months = { "MAY", "JUNE", "JULY" };
        for (int i = 0; i < 3; i++)
        {
            Vector3 at = V(CornerX - 0.17f, shelf + 0.125f, MiddleZ + (1 - i) * 0.5f);
            model.Joint("Skull place", null, at, Quaternion.Euler(0f, -90f + (i - 1) * 14f, 0f));
            if (i == 0) PartyHat(s, at + V(0f, 0.105f, 0f), Quaternion.Euler(9f, 0f, 6f));
            else if (i == 1) PillboxHat(s, at + V(0f, 0.095f, 0f));
            else BathCap(s, at + V(0f, 0.075f, 0f));
            s.Box(Brass, V(CornerX - 0.315f, shelf - 0.002f, at.z), V(0.006f, 0.034f, 0.11f), 0.004f);
            Write(s, Letter, months[i], V(CornerX - 0.3225f, shelf - 0.002f, at.z), Vector3.left, Vector3.up, 0.04f, 0.0032f);
        }
        foreach (float side in Sides)
        {
            Vector3 foot = V(CornerX - 0.2f, shelf + 0.02f, MiddleZ + side * 0.25f);
            s.Lathe(Linen.Times(1.1f), foot, Vector3.up, 14, H(0.034f, 0f), H(0.027f, 0.02f), H(0.024f, 0.09f), H(0.02f, 0.1f), H(0f, 0.096f));
            s.Lathe(Paint.Of("#ffc070", 0.3f, 0f, 3f), foot + V(0f, 0.1f, 0f), Vector3.up, 10, H(0f, 0f), H(0.008f, 0.012f), H(0.005f, 0.032f), H(0f, 0.05f));
        }
        Plate(s, V(CornerX - 0.07f, 2.08f, MiddleZ), Vector3.left, 0.62f, 0.17f, -1.5f, ("GUEST OF THE MONTH", 0.08f), ("THEY STAYED LONGEST", 0.04f));
    }

    static void PillboxHat(Sculpt s, Vector3 foot)
    {
        s.Lathe(Rim, foot, V(-0.1f, 1f, 0.12f).normalized, 24, H(0.066f, 0f), H(0.07f, 0.055f), H(0.064f, 0.062f), H(0f, 0.064f));
        Hoop(s, Brass, foot + V(0f, 0.012f, 0f), V(-0.1f, 1f, 0.12f), 0.068f, 0.005f, 28, 6);
    }

    static void BathCap(Sculpt s, Vector3 foot) =>
        HallFurniture.Soft(s, Cloths[2], 12, 33, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, up = r * Mathf.PI / 2f, size = 0.1f + 0.006f * Mathf.Sin(angle * 9f) * (1f - r);
            return foot + V(Mathf.Cos(angle) * Mathf.Cos(up) * size * 1.12f, Mathf.Sin(up) * 0.065f, Mathf.Sin(angle) * Mathf.Cos(up) * size);
        }, (r, c) => 0.85f + 0.2f * r);

    // The garden has come through the roof, and the pipe through the wall.
    static void Roots(Sculpt s)
    {
        void Grow(Vector3 from, Vector3 way, float thick, float length, int depth)
        {
            const int pieces = 7;
            var path = new List<Vector3> { from };
            Vector3 at = from;
            for (int k = 0; k < pieces; k++)
            {
                way = (way + V(R(-0.4f, 0.4f), R(-0.3f, 0.1f), R(-0.4f, 0.4f))).normalized;
                at += way * (length / pieces);
                // Along the vault and the walls, never into the way.
                float across = Mathf.Clamp(at.z - MiddleZ, -0.9f, 0.9f), roof = 1.6f + 1.1f * (1f - Mathf.Pow(Mathf.Abs(across) / 0.95f, 2.2f)) - thick * 0.6f - 0.02f;
                if (Mathf.Abs(across) < 0.8f || at.y > roof) at.y = roof;
                else across = Mathf.Sign(across) * (0.92f - thick * 0.5f);
                at = V(Mathf.Clamp(at.x, 5.55f, 6.85f), Mathf.Max(0.25f, at.y), MiddleZ + across);
                path.Add(at);
                if (depth > 0 && k > 0 && k % 2 == 0) Grow(at, (way + V(R(-1f, 1f), -0.4f, R(-0.8f, 0.8f))).normalized, thick * 0.6f, length * 0.6f, depth - 1);
            }
            s.Tube(Root.Times(R(0.8f, 1.1f)), path.ToArray(), t => Mathf.Lerp(thick, thick * 0.25f, t), 9);
        }
        foreach ((float x, float side) in new[] { (5.75f, 1f), (6.1f, -1f), (6.6f, 1f), (6.75f, -1f) }) Grow(V(x, 2.72f, MiddleZ + side * 0.1f), V(R(-0.3f, 0.3f), -0.3f, side), 0.06f, 2f, 2);
        for (int i = 0; i < 9; i++)
        {
            float x = Mathf.Lerp(2.4f, 5.4f, (i + R(0.2f, 0.8f)) / 9f), far = R(0.5f, 1.25f), z = R(-5.1f, -4.4f);
            s.Tube(Root.Times(R(0.7f, 1f)), new[] { V(x, 4.4f, z), V(x + R(-0.08f, 0.08f), 4.2f - far * 0.4f, z), V(x + R(-0.12f, 0.12f), 4.1f - far, z + R(-0.05f, 0.05f)) }, t => Mathf.Lerp(0.03f, 0.005f, t), 7);
        }
        foreach ((float x, float y, float side) in new[] { (5.7f, 0.35f, 1f), (5.82f, 0.5f, 1f), (6.45f, 0.3f, -1f), (6.6f, 0.42f, -1f), (6.52f, 0.62f, -1f), (6.3f, 0.95f, 1f), (6.42f, 1.06f, 1f) })
        {
            Vector3 wall = V(x, y, MiddleZ + side * 0.93f), end = wall + V(R(-0.02f, 0.02f), 0.05f, -side * 0.09f);
            float size = R(0.03f, 0.055f);
            s.Tube(Stem, 0.009f, 7, wall, wall + V(0f, 0.005f, -side * 0.06f), end);
            s.Lathe(Glow, end, V(0f, 1f, -side * 0.25f).normalized, 16, H(size, 0f), H(size * 0.95f, size * 0.25f), H(size * 0.55f, size * 0.7f), H(0f, size * 0.85f));
        }

        // Around the corner: the pool.
        Vector3 mouth = V(CornerX - 0.04f, 1.42f, MiddleZ);
        s.Lathe(Rusty, mouth, Vector3.left, 28, H(0.27f, 0f), H(0.27f, 0.05f), H(0.2f, 0.055f), H(0.2f, 0.2f), H(0.215f, 0.205f), H(0.165f, 0.2f), H(0.165f, 0.02f), H(0f, 0.02f));
        for (int i = 0; i < 8; i++) Rivet(s, Rusty, mouth + V(-0.05f, Mathf.Sin(i * Mathf.PI / 4f) * 0.235f, Mathf.Cos(i * Mathf.PI / 4f) * 0.235f), Vector3.left, 0.018f);
        for (int i = 0; i < 5; i++)
        {
            float z = (i - 2) * 0.045f, high = -0.13f + 0.02f * Mathf.Abs(i - 2);
            s.Tube(WaterFall, Curve(8, t => mouth + V(-0.17f - 0.1f * Mathf.Sqrt(t), high - 1.27f * t * t, z * (1f - 0.35f * t))), t => 0.026f - 0.006f * t, 8);
        }
        Cellar.Puddle(s, V(CornerX - 0.45f, 0.003f, MiddleZ - 0.05f), 0.52f);
        Duck(s, V(CornerX - 0.42f, 0.01f, MiddleZ - 0.33f), 235f);
        Plate(s, V(CornerX - 0.07f, 2.05f, MiddleZ), Vector3.left, 0.46f, 0.17f, 3f, ("HEATED POOL", 0.075f), ("NOT TODAY", 0.045f));
    }

    static void Duck(Sculpt s, Vector3 at, float turn)
    {
        Quaternion q = Quaternion.Euler(0f, turn, 0f);
        new Volume().Ball(V(0f, 0.04f, 0f), V(0.05f, 0.04f, 0.068f)).Ball(V(0f, 0.103f, 0.035f), V(0.036f, 0.036f, 0.036f), 0.02f).Limb(V(0f, 0.055f, -0.05f), V(0f, 0.085f, -0.085f), 0.022f, 0.008f).Skin(s, Yellow, 0.014f, at, q);
        s.Box(Beak, at + q * V(0f, 0.098f, 0.077f), V(0.017f, 0.006f, 0.014f), 0.005f, q);
        foreach (float side in Sides) Ball(s, Black, at + q * V(side * 0.019f, 0.115f, 0.063f), 0.006f);
    }

    // ---- Below: the kitchen and the comfort room

    public static GameObject KitchenPipes()
    {
        Stonework.Seed(95);
        var model = new Model("Kitchen dress");
        var s = new Sculpt();
        const float wall = -4.5f, z = wall + 0.13f;
        Pipe(s, Copper, 0.05f, V(-7.45f, 3.95f, z), V(7.45f, 3.95f, z));
        Pipe(s, Lead, 0.035f, V(-6.75f, 4.02f, z - 0.03f), V(-6.75f, 2.35f, z - 0.03f), V(-6.75f, 1f, z - 0.03f));
        Pipe(s, Copper, 0.045f, V(5.85f, 3.95f, z), V(5.85f, 1.3f, z), V(5.85f, 0.05f, z));
        Valve(s, V(5.85f, 1.3f, z + 0.04f), Vector3.forward);
        Drips(s, Rusty, V(5.7f, 2.2f, wall + 0.045f), V(6.02f, 2.2f, wall + 0.045f), Vector3.forward, 7, 0.8f);
        Plate(s, V(-5.9f, 1.62f, wall + 0.05f), Vector3.forward, 0.5f, 0.2f, -1.5f, ("WASH YOUR HANDS", 0.07f), ("THEN RETURN THEM", 0.05f));
        Plate(s, V(4.95f, 2.45f, wall + 0.09f), Vector3.forward, 0.52f, 0.26f, 1f, ("DAYS SINCE", 0.055f), ("A COMPLAINT", 0.055f), ("ALL OF THEM", 0.09f));
        model.Part("Pipes", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject ComfortPipes()
    {
        Stonework.Seed(96);
        var model = new Model("Comfort dress");
        var s = new Sculpt();
        const float wall = -6.5f, z = wall + 0.14f;
        Pipe(s, Copper, 0.06f, V(-7.45f, 4.35f, z), V(7.45f, 4.35f, z));
        Pipe(s, Lead, 0.04f, V(-7.45f, 4.52f, z - 0.02f), V(5.35f, 4.52f, z - 0.02f), V(5.35f, 0.05f, z - 0.02f));
        Pipe(s, Copper, 0.05f, V(5.6f, 4.35f, z), V(5.6f, 1.45f, z), V(5.6f, 0.05f, z));
        Valve(s, V(5.6f, 1.45f, z + 0.045f), Vector3.forward);
        // The needle has gone round once already.
        Vector3 dial = V(5.6f, 2.05f, z + 0.05f);
        s.Lathe(Brass, dial, Vector3.forward, 26, H(0.12f, 0f), H(0.125f, 0.04f), H(0.108f, 0.045f), H(0.108f, 0.03f));
        s.Lathe(Enamel, dial + Vector3.forward * 0.03f, Vector3.forward, 26, H(0.11f, 0f), H(0f, 0.001f));
        for (int i = 0; i < 9; i++)
        {
            Quaternion mark = Quaternion.Euler(0f, 0f, 120f - i * 30f);
            s.Tube(i > 5 ? Rim : Letter, 0.0035f, 6, dial + mark * V(0f, 0.08f, 0.033f), dial + mark * V(0f, 0.1f, 0.033f));
        }
        s.Tube(Rim, 0.0045f, 7, dial + V(0f, 0f, 0.036f), dial + Quaternion.Euler(0f, 0f, -148f) * V(0f, 0.085f, 0.036f));
        Drips(s, Rusty, V(5.25f, 2.6f, wall + 0.05f), V(5.7f, 2.6f, wall + 0.05f), Vector3.forward, 8, 0.9f);
        Plate(s, V(4.25f, 1.95f, wall + 0.06f), Vector3.forward, 0.62f, 0.36f, 1f, ("HOW WAS YOUR STAY", 0.07f), ("GOOD", 0.055f), ("VERY GOOD", 0.055f), ("SILENT", 0.055f));
        model.Part("Pipes", null, Vector3.zero, s);
        return model.Save();
    }
}
