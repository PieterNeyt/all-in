using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What rolled down the stairs, and who watched it from the wall.
public static partial class SplitStairs
{
    static readonly Paint Leather = Paint.Of("#4a2c1a", 0.35f).With(Pattern.Skin, "#1f110a", 1f), Strap = Paint.Of("#1d120c", 0.35f), Lining = Paint.Of("#6a5a48", 0.05f).With(Pattern.Paper, "#4a3d30", 3f), Brass = Ironwork.Brass,
        Linen = Paint.Of("#8d8371", 0.05f).With(Pattern.Cloth, "#4e473b", 1f), Wine = Paint.Of("#4b1519", 0.1f).With(Pattern.Cloth, "#210709", 1f), Moss = Paint.Of("#37402c", 0.05f).With(Pattern.Cloth, "#191e13", 1f), Card = Paint.Of("#6b5a63", 0.15f).With(Pattern.Paper, "#40343b", 3f);

    // Way, how far along, height on the wall. In every stair one of them did something else.
    static (float side, float along)[] Little => new[] { (-1f, 1.7f), (-1f, 4.1f), (-1f, 6.5f), (1f, 1.7f), (1f, 3.7f), (1f, 5.7f) };
    const float LittleHigh = 1.45f, CaseAt = First + 6.5f * Going, HatAt = First + 9.5f * Going, ChildAt = First + 12.5f * Going;
    static Vector3 TrunkAt => V(-1.32f, 0f, -0.2f);

    static float StepTop(float side, float along) => -side * Rise * Mathf.Clamp(Mathf.Floor((along - First) / Going) + 1f, 0f, Steps);
    static Vector3 Step(float side, float along, float aside) { Vector3 p = On(side, along, aside); return V(p.x, StepTop(side, along), p.z); }
    // On the way up: +z goes up the stairs, +x to the wall away from the bend.
    static float Way(float side, float along) { Vector3 way = On(side, along + 0.05f, 0f) - On(side, along - 0.05f, 0f); return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg; }

    static IEnumerable<RoomPlan.Box> SolidThings()
    {
        yield return new RoomPlan.Box("Trunk", TrunkAt + V(0f, 0.25f, 0f), V(0.94f, 0.5f, 0.46f), V(0f, TrunkTurn, 0f));
        yield return new RoomPlan.Box("Suitcase", Step(-1f, CaseAt, Half - 0.24f) + V(0f, 0.2f, 0f), V(0.3f, 0.4f, 0.5f), V(0f, Way(-1f, CaseAt), 0f));
        foreach ((float side, float along) in Little) yield return new RoomPlan.Box("Bracket", On(side, along, -Half + 0.1f, LittleHigh + 0.2f), V(0.24f, 0.75f, 0.24f), V(0f, Way(side, along), 0f));
    }

    const float TrunkTurn = 192f;

    static void Luggage(Model model)
    {
        void Group(string name, Vector3 at, float turn, Action<Sculpt> what)
        {
            var part = new Sculpt();
            what(part);
            model.Part(name, null, at, part, Quaternion.Euler(0f, turn, 0f));
        }
        void OnStep(string name, float along, float aside, float turn, Action<Sculpt> what) => Group(name, Step(-1f, along, aside), Way(-1f, along) + turn, what);

        Group("Trunk", TrunkAt, TrunkTurn, Trunk);
        Group("Poured out", TrunkAt, TrunkTurn, Poured);
        Group("Clothes on the steps", Vector3.zero, 0f, Clothes);
        OnStep("Suitcase", CaseAt, Half - 0.24f, 0f, Suitcase);
        OnStep("Hatbox", HatAt, 0.95f, 25f, Hatbox);
        OnStep("Shoe", First + 3.5f * Going, 0.62f, 140f, s => Shoes.Put(s, Shoes.Kinds[3], 1f, Vector3.zero, Quaternion.identity));
        OnStep("Shoe", First + 8.5f * Going, 1.2f, 0f, s => Shoes.Put(s, Shoes.Kinds[3], -1f, V(0f, 0.045f, 0f), Quaternion.Euler(0f, 70f, 88f)));
        // These two did not fall. They stand with their toes to the wall.
        OnStep("Small shoes", ChildAt, Half - 0.14f, 90f, s => Shoes.Pair(s, Shoes.Kinds[6], Vector3.zero, 0f, 0.6f));
        Group("Loose rope", Vector3.zero, 0f, LooseRope);
        for (int i = 0; i < Little.Length; i++)
        {
            (float side, float along) = Little[i];
            int own = i;
            Vector3 at = On(side, along, -Half, LittleHigh), out_ = On(side, along, 0f) - On(side, along, -Half);
            Group("Little guide", at, Mathf.Atan2(out_.x, out_.z) * Mathf.Rad2Deg, s => Bracket(s, own));
        }
    }

    // It landed on its side with the lid open: the lid lies towards +z, and what was the bottom is the back.
    static void Trunk(Sculpt s)
    {
        const float wide = 0.46f, high = 0.5f, deep = 0.22f, thick = 0.014f;
        s.Box(Leather, V(0f, high / 2f, -deep), V(wide, high / 2f, thick), 0.012f);
        s.Box(Lining.Times(0.5f), V(0f, high / 2f, -deep + thick + 0.002f), V(wide - 0.02f, high / 2f - 0.02f, 0.002f), 0.001f, null, 1);
        foreach (float y in new[] { thick, high - thick }) s.Box(Leather, V(0f, y, 0f), V(wide, thick, deep), 0.012f);
        foreach (float side in Sides)
        {
            s.Box(Leather, V(side * (wide - thick), high / 2f, 0f), V(thick, high / 2f, deep), 0.012f);
            // Brass at the corners, wooden ribs, and a grip that broke on one side.
            foreach (float y in new[] { 0.035f, high - 0.035f }) foreach (float z in Sides) s.Box(Brass.Times(0.7f), V(side * (wide - 0.03f), y, z * (deep - 0.03f)), V(0.038f, 0.04f, 0.036f), 0.012f, null, 2);
            s.Tube(Strap, side < 0f ? new[] { V(-wide, 0.17f, 0f), V(-wide - 0.035f, 0.2f, 0f), V(-wide - 0.035f, 0.3f, 0f), V(-wide, 0.33f, 0f) } : new[] { V(wide, 0.33f, 0f), V(wide + 0.03f, 0.3f, 0f), V(wide + 0.02f, 0.2f, 0.01f), V(wide + 0.012f, 0.1f, 0.03f) }, _ => 0.012f, 6);
        }
        foreach (float x in new[] { -0.24f, 0.24f })
        {
            s.Box(Strap, V(x, high + 0.002f, 0f), V(0.028f, 0.006f, deep), 0.004f, null, 1);
            s.Box(Strap, V(x, high / 2f, -deep - thick), V(0.028f, high / 2f, 0.006f), 0.004f, null, 1);
            // Torn, over the edge.
            s.Tube(Strap, new[] { V(x, high + 0.006f, deep - 0.01f), V(x, high - 0.005f, deep + 0.02f), V(x + 0.02f, high - 0.12f, deep + 0.025f), V(x + 0.01f, high - 0.2f, deep + 0.04f) }, t => Mathf.Lerp(0.014f, 0.01f, t), 5);
        }
        // The lid, round on its outside; that lies on the floor now.
        const float reach = 0.48f;
        (float z, float y) Round(float t) => (deep + 0.02f + reach * t, 0.09f - 0.085f * Mathf.Sin(t * Mathf.PI));
        HallFurniture.Soft(s, Lining, 11, 9, (r, c) => { var (z, y) = Round(r); return V(Mathf.Lerp(-wide + 0.02f, wide - 0.02f, c), y + 0.012f, z); }, (r, c) => 0.75f + 0.25f * r);
        HallFurniture.Soft(s, Leather, 11, 9, (r, c) => { var (z, y) = Round(r); return V(Mathf.Lerp(wide, -wide, c), y, z); }, (r, c) => 0.8f);
        foreach (float x in Sides)
        {
            float edge = x * (wide - 0.01f);
            for (int i = 0; i < 8; i++)
            {
                var (a, b) = (Round(i / 8f), Round((i + 1f) / 8f));
                s.Beam(Leather, V(edge, (a.y + 0.1f) / 2f, a.z), V(edge, (b.y + 0.1f) / 2f, b.z), 0.022f, 0.1f - Mathf.Min(a.y, b.y));
            }
        }
        s.Box(Leather, V(0f, 0.095f, deep + 0.02f + reach), V(wide, 0.012f, 0.012f), 0.008f);
        s.Box(Brass, V(0f, 0.1f, deep + 0.045f + reach), V(0.045f, 0.03f, 0.008f), 0.006f);
        foreach (float x in new[] { -0.3f, 0.3f }) s.Lathe(Brass, V(x - 0.04f, 0.045f, deep + 0.012f), Vector3.right, 8, H(0f, 0f), H(0.012f, 0f), H(0.012f, 0.08f), H(0f, 0.08f));
        s.Shade(0, (p, n, now) => now * (0.7f + 0.5f * Flesh.Noise(p, 11f)));
    }

    // Out of the trunk, over the lid and on over the floor, one over the other.
    static void Poured(Sculpt s)
    {
        void Heap(Paint paint, float from, float to, float x, float wide, float top, float seed) => HallFurniture.Soft(s, paint, 25, 25, (r, c) =>
        {
            float u = (c - 0.5f) * 2f, z = Mathf.Lerp(from, to, r), over = z < 0.24f ? 0.03f : z < 0.74f ? 0.115f : 0.012f, edge = Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.4f), end = Mathf.Clamp01((1f - r) * 6f);
            float body = top * Mathf.Lerp(1f, 0.12f, Mathf.SmoothStep(0f, 1f, r * 1.15f)), fold = 0.75f + 0.25f * Mathf.Sin(u * 7f + r * 5f + seed) + 0.12f * Mathf.Sin(u * 17f - r * 8f + seed);
            float side = x + u * wide * (0.75f + 0.3f * r + 0.08f * Mathf.Sin(r * 11f + seed));
            return V(Mathf.Clamp(side, z < 0.24f ? -0.43f : -1f, z < 0.24f ? 0.43f : 1f), over + body * edge * fold * end, z + 0.03f * Mathf.Sin(u * 5f + seed) * r);
        }, (r, c) => 0.65f + 0.4f * Mathf.Abs(Mathf.Sin((c - 0.5f) * 7f + r * 2.5f + seed * 0.5f)));
        Heap(Moss, -0.19f, 0.62f, -0.17f, 0.27f, 0.3f, 1f);
        Heap(Linen, -0.19f, 0.98f, 0.17f, 0.24f, 0.34f, 3f);
        Heap(Wine, -0.16f, 0.8f, -0.02f, 0.19f, 0.4f, 5f);
    }

    // The steps as something soft lies on them: over the edge of each, and in front of its face.
    static Vector3 Over(float along, float aside, float up)
    {
        float step = (along - First) / Going, whole = Mathf.Floor(step);
        Vector3 p = On(-1f, along, aside);
        return V(p.x, Rise * Mathf.Clamp(whole + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.97f, step - whole)) + 1f, 0f, Steps) + up, p.z);
    }

    static void Lay(Sculpt s, Paint paint, float along, float aside, float turn, float length, float up, Func<float, float> half)
    {
        float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad);
        HallFurniture.Soft(s, paint, Mathf.CeilToInt(length / 0.035f), 17, (r, c) =>
        {
            float x = (c - 0.5f) * 2f * half(Mathf.Clamp01(r)), z = (r - 0.5f) * length, a = along + z * cos - x * sin, b = aside + z * sin + x * cos;
            return Over(a, b, up + 0.016f * Mathf.Abs(Mathf.Sin(x * 34f + 3f * z)) + 0.008f * Mathf.Sin(z * 19f + x * 9f));
        }, (r, c) => 0.7f + 0.4f * Mathf.Abs(Mathf.Sin((c - 0.5f) * 68f * half(Mathf.Clamp01(r)) + 3f * (r - 0.5f) * length)));
    }

    static void Clothes(Sculpt s)
    {
        // A dress, on her back, with her arms up the stairs.
        Lay(s, Wine, 1.35f, 0.85f, 8f, 1.15f, 0.014f, t => Mathf.Lerp(0.34f, 0.11f, Mathf.SmoothStep(0f, 1f, t * 1.35f)) + 0.05f * Flesh.Bell(t - 0.92f, 0.1f));
        Lay(s, Wine.Times(0.9f), 1.98f, 1.12f, 38f, 0.46f, 0.02f, t => Mathf.Lerp(0.06f, 0.045f, t));
        Lay(s, Wine.Times(0.9f), 2.02f, 0.76f, -28f, 0.44f, 0.02f, t => Mathf.Lerp(0.06f, 0.045f, t));
        // A shirt, a stocking, and further up a towel.
        Lay(s, Linen, 2.95f, 0.62f, -35f, 0.6f, 0.012f, t => 0.2f - 0.03f * Mathf.Sin(t * 3f));
        Lay(s, Linen.Times(0.92f), 3.0f, 0.95f, 60f, 0.42f, 0.02f, t => Mathf.Lerp(0.07f, 0.05f, t));
        Lay(s, Moss, 4.75f, 0.95f, 16f, 0.75f, 0.012f, t => 0.17f);
        Lay(s, Paint.Of("#1a1719", 0.1f), 5.68f, 0.7f, 87f, 0.55f, 0.01f, t => t > 0.8f ? 0.03f : 0.04f + 0.012f * t);
    }

    // Closed, on its short side against the wall, with a sleeve between the lids.
    static void Suitcase(Sculpt s)
    {
        int first = s.Count;
        foreach (float side in Sides) s.Box(Leather.Times(side < 0f ? 1.2f : 1.1f), V(side * 0.042f, 0.17f, 0f), V(0.04f, 0.17f, 0.24f), 0.022f);
        foreach (float z in new[] { -0.13f, 0.13f })
        {
            foreach (float side in Sides) s.Box(Strap, V(side * 0.084f, 0.17f, z), V(0.003f, 0.17f, 0.017f), 0.002f, null, 1);
            s.Box(Strap, V(0f, 0.342f, z), V(0.084f, 0.003f, 0.017f), 0.002f, null, 1);
            s.Box(Brass, V(-0.09f, 0.26f, z), V(0.004f, 0.02f, 0.024f), 0.003f, null, 1);
        }
        s.Tube(Strap, new[] { V(0f, 0.34f, -0.06f), V(0f, 0.375f, -0.05f), V(0f, 0.38f, 0f), V(0f, 0.375f, 0.05f), V(0f, 0.34f, 0.06f) }, _ => 0.01f, 7);
        foreach (float y in new[] { 0.03f, 0.31f }) foreach (float z in Sides) foreach (float side in Sides) s.Box(Strap.Times(1.4f), V(side * 0.062f, y, z * 0.218f), V(0.024f, 0.034f, 0.026f), 0.012f, null, 1);
        HallFurniture.Soft(s, Linen, 14, 9, (r, c) => V(-0.004f - 0.075f * Mathf.Sin(r * 2.2f), 0.335f + 0.03f * Mathf.Sin(Mathf.Min(1f, r * 5f) * Mathf.PI / 2f) - 0.02f * r, -0.2f) + V(-0.02f * r + 0.004f * Mathf.Sin(c * 14f), -0.2f * r * r, (c - 0.5f) * (0.07f + 0.05f * r)), (r, c) => 0.75f + 0.3f * Mathf.Abs(Mathf.Sin(c * 9f)));
        s.Move(first, V(0.03f, 0.02f, 0f), Quaternion.Euler(0f, 6f, -14f), 1f);
    }

    static void Hatbox(Sculpt s)
    {
        int box = s.Count;
        s.Lathe(Card, Vector3.zero, Vector3.up, 26, H(0f, 0f), H(0.165f, 0f), H(0.168f, 0.004f), H(0.168f, 0.17f), H(0.162f, 0.17f), H(0.16f, 0.006f), H(0f, 0.006f));
        foreach (float y in new[] { 0.035f, 0.14f }) Ironwork.Hoop(s, Wine, V(0f, y, 0f), Vector3.up, 0.169f, 0.0035f, 26, 4);
        s.Move(box, V(0f, 0.17f, 0.02f), Quaternion.Euler(-94f, 0f, 0f), 1f);
        int lid = s.Count;
        s.Lathe(Card, Vector3.zero, Vector3.up, 26, H(0f, 0.042f), H(0.172f, 0.042f), H(0.175f, 0.038f), H(0.175f, 0f), H(0.17f, 0f), H(0.169f, 0.034f), H(0f, 0.034f));
        s.Move(lid, V(-0.36f, 0.003f, 0.0f), Quaternion.identity, 1f);
        // Tissue paper, and no hat.
        HallFurniture.Soft(s, Linen.Times(1.3f), 10, 21, (r, c) => { float a = c * 2f * Mathf.PI, wide = 0.15f * (1f - r) + 0.012f * Mathf.Sin(a * 6f + r * 7f); return V(Mathf.Cos(a) * wide, 0.17f + Mathf.Sin(a) * wide, -0.12f - 0.09f * Mathf.Sin(r * 2.6f) - 0.018f * Mathf.Sin(a * 5f)); }, (r, c) => 0.8f + 0.25f * Mathf.Sin(c * 31f));
    }

    // It gave way when somebody hung on it.
    static void LooseRope(Sculpt s)
    {
        const float ring = 0.5f + 3f * 1.5f;
        float[] along = { ring, ring - 0.02f, ring - 0.05f, ring - 0.12f, ring - 0.3f, ring - 0.5f, ring - 0.62f, ring - 0.8f, ring - 1f, ring - 1.2f, ring - 1.3f, ring - 1.5f }, aside = { 1.4f, 1.41f, 1.42f, 1.36f, 1.2f, 1.22f, 1.05f, 0.92f, 0.98f, 0.78f, 0.66f, 0.7f };
        var fine = new List<Vector3> { On(-1f, ring, aside[0], 1.03f), On(-1f, ring - 0.02f, aside[1], 0.55f) };
        const int cuts = 12;
        for (int i = 2; i < along.Length - 1; i++) for (int k = 0; k < cuts; k++) fine.Add(Over(Mathf.Lerp(along[i], along[i + 1], k / (float)cuts) + 0.035f, Mathf.Lerp(aside[i], aside[i + 1], k / (float)cuts), 0.026f));
        s.Tube(Rope, fine.ToArray(), t => t > 0.96f ? 0.032f : 0.022f, 6);
    }

    // A bracket with a small one of him on it. The fourth turned away, the second lost his head, the last one looks down at who passes.
    static void Bracket(Sculpt s, int which)
    {
        Paint stone = which > 2 ? Statue.Times(0.75f) : Statue;
        s.Box(Pale.Times(0.9f), V(0f, -0.03f, 0.105f), V(0.13f, 0.03f, 0.115f), 0.014f, null, 2);
        s.Box(Pale.Times(0.8f), V(0f, -0.09f, 0.08f), V(0.1f, 0.035f, 0.09f), 0.014f, null, 2);
        s.Box(Pale.Times(0.7f), V(0f, -0.15f, 0.05f), V(0.065f, 0.035f, 0.06f), 0.014f, null, 2);
        bool isHeadless = which == 1;
        int first = s.Count;
        s.Lathe(stone.Times(0.8f), Vector3.zero, Vector3.up, 12, H(0.095f, 0f), H(0.095f, 0.018f), H(0f, 0.02f));
        HallFurniture.Soft(s, stone, 12, 33, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, t = Mathf.Clamp01(r), wide = Mathf.Lerp(0.085f, 0.058f, Mathf.SmoothStep(0f, 1f, t * 1.4f)), close = Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.InverseLerp(0.84f, 1.02f, t), 2f)));
            return V(Mathf.Cos(a) * (wide + 0.007f * Mathf.Sin(a * 9f + t) * (1f - 0.6f * t)) * close, 0.018f + 0.34f * r, Mathf.Sin(a) * 0.8f * (wide + 0.007f * Mathf.Sin(a * 9f + t) * (1f - 0.6f * t)) * close);
        }, (r, c) => 0.75f + 0.25f * Mathf.Sin(c * 18f * Mathf.PI));
        // Hands together in the sleeves.
        foreach (float side in Sides) s.Tube(stone, new[] { V(side * 0.055f, 0.31f, 0f), V(side * 0.07f, 0.24f, 0.035f), V(side * 0.005f, 0.225f, 0.075f) }, t => 0.022f + 0.006f * t, 8);
        if (isHeadless) s.Lathe(Pale.Times(1.15f), V(0f, 0.352f, 0f), V(0.2f, 1f, 0.1f), 9, H(0.034f, -0.012f), H(0.03f, 0.008f), H(0.012f, 0.002f), H(0f, 0.01f));
        else
        {
            float low = which == 5 ? 0.035f : 0f;
            new Volume().Ball(V(0f, 0.405f - low, 0.004f + low), V(0.05f, 0.062f, 0.055f)).Limb(V(0f, 0.34f, 0f), V(0f, 0.385f - low, 0.004f + low), 0.05f, 0.042f, 0.02f).Limb(V(0f, 0.45f - low, 0f + low), V(0f, 0.47f - low, -0.03f + low), 0.02f, 0.008f, 0.016f).CarveBall(V(0f, 0.396f - low * 1.3f, 0.055f + low), V(0.033f, 0.048f, 0.04f), 0.005f).Skin(s, stone, 0.011f);
            s.Lathe(Black, V(0f, 0.396f - low * 1.3f, 0.026f + low), Vector3.forward, 12, H(0.036f, 0f), H(0f, 0.001f));
        }
        s.Shade(first, (p, n, now) => now * (0.65f + 0.55f * Flesh.Noise(p, 15f)));
        s.Move(first, V(0f, 0f, 0.115f), Quaternion.Euler(0f, which == 3 ? 168f : which == 5 ? 14f : 0f, 0f), 1f);
        // His head lies next to his feet.
        if (isHeadless) new Volume().Ball(V(0.095f, 0.046f, 0.17f), V(0.045f, 0.05f, 0.055f)).CarveBall(V(0.1f, 0.055f, 0.225f), V(0.03f, 0.036f, 0.04f), 0.005f).Skin(s, stone, 0.012f);
        Sculpt.Lighten(0.35f, s);
    }
}
