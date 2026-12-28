using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands and hangs in the theatre of the jesters. Nothing here has a face.
public static class TheatreThings
{
    public const string HoopName = "Theatre hoop", CapName = "Theatre jester cap", SconceName = "Theatre sconce", FootlightName = "Theatre footlight", CurtainName = "Theatre curtain", MirrorName = "Theatre candle mirror", HeadPart = "Mirror head", ShinePart = "Shine";
    // Of a half of the curtain, and how high the middle of the mirror is.
    public const float CurtainWide = 4.42f, CurtainHigh = 4.36f, MirrorHigh = 1.2f;

    static readonly Paint Velvet = Paint.Of("#6b1218", 0.12f).With(Pattern.Cloth, "#2e0609", 1f), Worn = Paint.Of("#8a5a44", 0.05f).With(Pattern.Cloth, "#43261c", 1f), Fringe = Paint.Of("#8a6a34", 0.2f), Wax = Paint.Of("#b9a982", 0.4f), Tin = Paint.Of("#6a675f", 0.6f, 0.7f).With(Pattern.Metal, "#2c2620", 2f), Silver = Paint.Of("#c9cdd0", 0.9f, 0.9f), Oak = Paint.Of("#3a2517", 0.2f).With(Pattern.Wood, "#1a0f08", 1f),
        Flame = Paint.Of("#ffb050", 0f, 0f, 6f), Shine = Paint.Of("#ffe2a8", 0f, 0f, 4f), Night = Paint.Of("#1c2440", 0.04f).With(Pattern.Cloth, "#10142a", 1.2f), Moon = Paint.Of("#b9ae86", 0.04f).With(Pattern.Cloth, "#7d7353", 1.2f), Hill = Paint.Of("#12151f", 0.04f).With(Pattern.Cloth, "#080a10", 1.2f), Castle = Paint.Of("#0a0b10", 0.04f), Window = Paint.Of("#8a6a34", 0.04f);

    public static GameObject[] All() => new[] { HoopModel(), CapModel(), SconceModel(), FootlightModel(), CurtainModel(), MirrorModel() };

    // Gives the place of its flame.
    public static Vector3 Candle(Sculpt s, Vector3 foot, float high)
    {
        s.Lathe(Wax, foot, Vector3.up, 12, H(0.02f, 0f), H(0.016f, 0.02f), H(0.015f, high), H(0f, high + 0.003f));
        return foot + Vector3.up * (high + 0.006f);
    }

    public static Sculpt Fire()
    {
        var s = new Sculpt();
        s.Lathe(Flame, Vector3.zero, Vector3.up, 9, H(0f, 0f), H(0.0075f, 0.013f), H(0f, 0.042f));
        return s;
    }

    // From the ceiling; its flames are 2.3 lower.
    static GameObject HoopModel()
    {
        var model = new Model(HoopName);
        var s = new Sculpt();
        var wicks = new List<Vector3>();
        const float down = -2.4f, size = 0.95f;
        Ironwork.Hoop(s, Ironwork.Iron, V(0f, down, 0f), Vector3.up, size, 0.028f, 40, 8);
        for (int i = 0; i < 4; i++) Lean.Cord(s, Ironwork.Iron, 0.011f, 7, Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * size + Vector3.up * down, Vector3.up * (down + 1.25f));
        Lean.Cord(s, Ironwork.Iron, 0.016f, 8, Vector3.up * (down + 1.25f), Vector3.zero);
        s.Lathe(Ironwork.Iron, Vector3.zero, Vector3.down, 20, H(0.11f, 0f), H(0.08f, 0.04f), H(0f, 0.05f));
        // One place is empty.
        for (int i = 0; i < 8; i++)
        {
            Vector3 on = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * size + Vector3.up * (down + 0.02f);
            s.Lathe(Ironwork.Iron, on, Vector3.up, 14, H(0f, 0f), H(0.045f, 0.012f), H(0.05f, 0.02f), H(0f, 0.012f));
            wicks.Add(Candle(s, on + Vector3.up * 0.014f, Mathf.Lerp(0.05f, 0.15f, Own(on, 721))));
        }
        model.Part("Hoop", null, Vector3.zero, s);
        HallFurniture.Burn(model, Fire(), wicks);
        return model.Save();
    }

    // Three horns with bells, and nobody in it. Hangs on the frame, its middle on the edge; looks along +z.
    static GameObject CapModel()
    {
        var model = new Model(CapName);
        var s = new Sculpt();
        Paint[] halves = { Paint.Of("#7a1a1e", 0.12f).With(Pattern.Cloth, "#390a0d", 1f), Paint.Of("#8a6a34", 0.12f).With(Pattern.Cloth, "#4a381a", 1f), Paint.Of("#3d2440", 0.12f).With(Pattern.Cloth, "#1f1122", 1f) };
        Vector3[][] horns =
        {
            new[] { V(-0.12f, 0.08f, 0f), V(-0.36f, 0.33f, 0.03f), V(-0.64f, 0.34f, 0.07f), V(-0.78f, 0.12f, 0.1f) },
            new[] { V(0f, 0.08f, 0.06f), V(0.02f, 0.3f, 0.12f), V(0.07f, 0.34f, 0.27f), V(0.12f, 0.12f, 0.34f) },
            new[] { V(0.12f, 0.08f, 0f), V(0.36f, 0.33f, 0.03f), V(0.64f, 0.34f, 0.07f), V(0.78f, 0.12f, 0.1f) },
        };
        for (int i = 0; i < 3; i++)
        {
            Lean.Cord(s, halves[i], horns[i], t => Mathf.Lerp(0.19f, 0.03f, Mathf.Pow(t, 0.8f)), 8);
            s.Lathe(ThroneRoom.Gold, horns[i][3] + Vector3.down * 0.075f, Vector3.up, 8, H(0f, 0f), H(0.05f, 0.025f), H(0.055f, 0.05f), H(0.03f, 0.085f), H(0f, 0.09f));
        }
        // The rim, in points.
        for (int i = 0; i < 6; i++)
        {
            float a = -0.3f + i * 0.1f, b = a + 0.1f;
            Vector3 On(float x, float y) => V(x, y, 0.2f - 0.9f * x * x);
            Flat(s, halves[i % 3].Times(1.15f), Vector3.forward, On(a, 0.12f), On(b, 0.12f), On((a + b) / 2f, -0.08f));
        }
        model.Part("Cap", null, Vector3.zero, s);
        return model.Save();
    }

    // Origin on the wall, below the flame.
    static GameObject SconceModel()
    {
        var model = new Model(SconceName);
        var s = new Sculpt();
        s.Lathe(Tin, V(0f, 0.16f, 0.006f), Vector3.forward, 28, H(0.15f, 0f), H(0.15f, 0.012f), H(0.12f, 0.02f), H(0f, 0.01f));
        Lean.Cord(s, Ironwork.Iron, 0.012f, 8, V(0f, 0f, 0f), V(0f, -0.05f, 0.08f), V(0f, 0.01f, 0.14f));
        s.Lathe(Ironwork.Iron, V(0f, 0.01f, 0.14f), Vector3.up, 16, H(0f, 0f), H(0.05f, 0.01f), H(0.054f, 0.022f), H(0f, 0.012f));
        Vector3 wick = Candle(s, V(0f, 0.022f, 0.14f), 0.11f);
        model.Part("Sconce", null, Vector3.zero, s);
        model.Part("Candle", null, wick, Fire());
        return model.Save();
    }

    // A tin shell that throws the light of its candle on the stage; its back, along +z, is for the public.
    static GameObject FootlightModel()
    {
        var model = new Model(FootlightName);
        var s = new Sculpt();
        const int ribs = 6;
        for (int i = 0; i < ribs; i++)
        {
            float a = Mathf.Lerp(-80f, 80f, i / (float)ribs) * Mathf.Deg2Rad, b = Mathf.Lerp(-80f, 80f, (i + 1f) / ribs) * Mathf.Deg2Rad;
            Vector3 On(float turn, float far, float high) => V(Mathf.Sin(turn) * far, high, Mathf.Cos(turn) * far);
            foreach (float side in Sides) Flat(s, side < 0f ? Silver.Times(0.8f) : Tin.Times(0.8f), On((a + b) / 2f, side, 0f), On(a, 0.1f, 0f), On(b, 0.1f, 0f), On(b, 0.13f, 0.17f), On(a, 0.13f, 0.17f));
        }
        Vector3 wick = Candle(s, Vector3.zero, 0.07f);
        model.Part("Shell", null, Vector3.zero, s);
        model.Part("Candle", null, wick, Fire());
        return model.Save();
    }

    // Cloth that is seen from the hall and from the stage.
    static void TwoSided(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<float, float, float> light)
    {
        HallFurniture.Soft(s, paint, rows, columns, at, light);
        HallFurniture.Soft(s, paint, rows, columns, (r, c) => at(r, 1f - c), (r, c) => light(r, 1f - c));
    }

    // One half. It hangs from the origin at its outer end and goes along +x; TheatreCurtain pushes it together.
    static GameObject CurtainModel()
    {
        var model = new Model(CurtainName);
        var s = new Sculpt();
        const int folds = 13;
        TwoSided(s, Velvet, 5, folds * 4, (r, c) => V(c * CurtainWide, -r * (CurtainHigh - 0.05f - 0.06f * Mathf.Sin(c * 9f + 1f) * r), 0.075f * Mathf.Sin(c * folds * 2f * Mathf.PI) * Mathf.Lerp(0.6f, 1.3f, r)),
            (r, c) => Mathf.Lerp(0.55f, 1.15f, 0.5f + 0.5f * Mathf.Sin(c * folds * 2f * Mathf.PI)) * Mathf.Lerp(0.9f, 1.05f, r));
        // Bald where hands have pulled it, and dark at the hem.
        s.Shade(0, (at, way, color) =>
        {
            float high = at.y + CurtainHigh, pulled = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(high - 1.35f) / 0.6f) * Mathf.SmoothStep(0f, 1f, (at.x - CurtainWide + 0.7f) / 0.6f);
            return Color.Lerp(Color.Lerp(color, Worn.Color * 0.6f, 0.7f * pulled + 0.45f * Mathf.Clamp01(Field(at, 0.7f, 722) * 2f - 1.2f)), color * 0.3f, Mathf.SmoothStep(0f, 1f, (0.5f - high) / 0.5f));
        });
        model.Part("Cloth", null, Vector3.zero, s);
        return model.Save();
    }

    // Swags with a fringe, along the top of the frame.
    public static void Valance(Sculpt s, Vector3 middle, float half)
    {
        const int swags = 5, across = 6;
        float wide = 2f * half / swags;
        float Drop(float c) => 0.28f + 0.42f * Mathf.Sin(c * Mathf.PI);
        for (int i = 0; i < swags; i++)
        {
            float from = -half + i * wide;
            TwoSided(s, Velvet.Times(0.9f), 4, across, (r, c) => middle + V(from + c * wide, -r * Drop(c), -0.05f - 0.07f * Mathf.Sin(r * 3f * Mathf.PI) * Mathf.Sin(c * Mathf.PI)), (r, c) => 0.7f + 0.4f * Mathf.Sin(r * 3f * Mathf.PI));
            for (int k = 0; k < across; k++)
            {
                float a = k / (float)across, b = (k + 1f) / across;
                Vector3 On(float c, float less) => middle + V(from + c * wide, -Drop(c) - less, -0.055f);
                Flat(s, Fringe.Times(Mathf.Lerp(0.6f, 1f, Own(V(i, k, 0f), 723))), Vector3.back, On(a, 0f), On(b, 0f), On(b, 0.07f), On(a, 0.07f));
            }
        }
    }

    // Night over a castle, painted by somebody who knew this one. Origin on the stage, in the middle.
    public static Sculpt BackCloth()
    {
        var s = new Sculpt();
        const float half = JesterTheatre.ClothHalf, high = 4.2f, low = 0.08f;
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.back);
        Faced(s, Night, f, -half, half, low, high, 0.9f);
        Flat(s, Night.Times(0.4f), new WallFace(V(0f, 0f, 0.012f), Vector3.right, Vector3.forward), -half, half, low, high);
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(1.9f, 0.7f, Mathf.Clamp01(at.y / high)) * Mathf.Lerp(0.7f, 1.15f, Field(at, 0.9f, 724)));
        void Shape(Paint paint, float over, params Vector2[] corners) => Flat(s, paint, Vector3.back, corners.Select(p => f.At(p.x, p.y, over)).ToArray());
        Shape(Moon, 0.004f, Enumerable.Range(0, 16).Select(i => H(1.7f + 0.55f * Mathf.Cos(i * Mathf.PI / 8f), 3.2f + 0.55f * Mathf.Sin(i * Mathf.PI / 8f))).ToArray());
        foreach ((float x, float wide, float top) in new[] { (-2.4f, 1.6f, 1f), (0.2f, 2.2f, 1.35f), (2.5f, 1.5f, 0.9f) })
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Max(-half, x + wide * (i / 3f - 1f)), b = Mathf.Min(half, x + wide * ((i + 1f) / 3f - 1f));
                float Up(float u) => 0.1f + top * Mathf.Cos(Mathf.Clamp((u - x) / wide, -1f, 1f) * Mathf.PI / 2f);
                if (b > a) Shape(Hill, 0.006f, H(a, low), H(b, low), H(b, Up(b)), H(a, Up(a)));
            }
        foreach ((float x, float wide, float top) in new[] { (-0.75f, 0.2f, 2.3f), (-0.3f, 0.32f, 1.95f), (0.25f, 0.16f, 2.75f), (0.65f, 0.26f, 2.1f) })
        {
            Shape(Castle, 0.009f, H(x - wide, 1f), H(x + wide, 1f), H(x + wide, top), H(x - wide, top));
            Shape(Castle, 0.009f, H(x - wide * 1.25f, top), H(x + wide * 1.25f, top), H(x, top + 0.55f));
            Shape(Window, 0.012f, H(x - 0.035f, top - 0.35f), H(x + 0.035f, top - 0.35f), H(x + 0.035f, top - 0.2f), H(x - 0.035f, top - 0.2f));
        }
        // A tear, sewn shut again.
        for (int i = 0; i < 7; i++) Lean.Stroke(s, Worn, f.At(-2.3f + 0.05f * i, 2.9f - 0.13f * i, 0.013f), f.At(-2.17f + 0.05f * i, 2.86f - 0.13f * i, 0.013f), Vector3.back, 0.008f);
        s.Beam(Oak, V(-half - 0.08f, high, 0f), V(half + 0.08f, high, 0f), 0.03f, 0.03f);
        s.Beam(Oak, V(-half - 0.08f, low, 0f), V(half + 0.08f, low, 0f), 0.025f, 0.025f);
        return s;
    }

    // A polished bowl behind a candle, on three legs. The head turns and looks along +z.
    static GameObject MirrorModel()
    {
        var model = new Model(MirrorName);
        var s = new Sculpt();
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward;
            s.Prism(Oak, way * 0.36f, H(0.02f, 0.02f), way * 0.05f + Vector3.up * (MirrorHigh - 0.47f), H(0.022f, 0.022f));
        }
        s.Lathe(Oak, Vector3.up * (MirrorHigh - 0.56f), Vector3.up, 6, H(0f, 0f), H(0.055f, 0.02f), H(0.05f, 0.12f), H(0.026f, 0.15f), H(0.022f, 0.27f));
        // A fork that holds it on both sides.
        Lean.Cord(s, Ironwork.Iron, Enumerable.Range(0, 9).Select(i => (180f + i * 22.5f) * Mathf.Deg2Rad).Select(a => V(0.32f * Mathf.Cos(a), MirrorHigh + 0.29f * Mathf.Sin(a), 0f)).ToArray(), _ => 0.012f, 4);
        model.Part("Stand", null, Vector3.zero, s);
        Transform head = model.Joint(HeadPart, null, V(0f, MirrorHigh, 0f));
        s = new Sculpt();
        const float size = 0.27f;
        // Its back from the middle to the rim, and its hollow front from the rim to the middle.
        s.Lathe(Tin.Times(0.7f), V(0f, 0f, -0.135f), Vector3.forward, 14, H(0f, 0f), H(size * 0.5f, 0.01f), H(size * 0.86f, 0.06f), H(size + 0.012f, 0.135f), H(size, 0.14f));
        s.Lathe(Silver, V(0f, 0f, -0.12f), Vector3.forward, 14, H(size, 0.12f), H(size * 0.8f, 0.055f), H(size * 0.45f, 0.012f), H(0f, 0f));
        Lean.Cord(s, Ironwork.Iron, 0.009f, 4, V(0f, -size, 0f), V(0f, -0.13f, 0.07f), V(0f, -0.1f, 0.07f));
        s.Lathe(Wax, V(0f, -0.1f, 0.07f), Vector3.up, 6, H(0.02f, 0f), H(0.018f, 0.075f), H(0f, 0.078f));
        // Two pegs to take hold of.
        foreach (float side in Sides) s.Lathe(Oak, V(side * size, 0f, 0f), V(side, 0f, 0f), 6, H(0.014f, 0f), H(0.016f, 0.05f), H(0.022f, 0.09f), H(0.02f, 0.14f), H(0f, 0.145f));
        model.Part("Bowl", head, Vector3.zero, s);
        s = new Sculpt();
        s.Lathe(Flame, V(0f, -0.02f, 0.07f), Vector3.up, 5, H(0f, 0f), H(0.011f, 0.018f), H(0f, 0.06f));
        s.Lathe(Shine, V(0f, 0f, -0.1f), Vector3.forward, 14, H(size * 0.74f, 0.045f), H(size * 0.4f, 0.01f), H(0f, 0.001f));
        model.Part(ShinePart, head, Vector3.zero, s);
        return model.Save();
    }
}
