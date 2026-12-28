using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// The cage of the soul: a birdcage of a man's height out of wrought iron, on a chain. Origin on the floor below it, z to whoever stands before it. Its measures are in SoulPlace, and SoulCage moves the parts.
public static class SoulCageModel
{
    static readonly Paint Iron = Paint.Of("#35323a", 0.45f, 0.6f).With(Pattern.Metal, "#1c1210", 4f), Worn = Paint.Of("#5a5356", 0.55f, 0.7f).With(Pattern.Metal, "#38221a", 5f), Brass = Paint.Of("#8f6c33", 0.5f, 0.75f).With(Pattern.Metal, "#3f2b14", 4f),
        Rust = Paint.Of("#5a3220", 0.15f, 0.25f).With(Pattern.Metal, "#2a150d", 7f), Wax = Paint.Of("#a89a78", 0.35f), Hole = Paint.Of("#050404", 0f);

    [MenuItem("Hotel/Night/Soul cage")]
    static void Again() => Debug.Log(Model.Report(Make(), 60000));

    // In the space of the cage itself, whose origin is the middle of its floor.
    static Vector3 On(float degrees, float high, float over = 0f) => SoulPlace.On(degrees, high, over) - Vector3.up * SoulPlace.Base;

    public static GameObject Make()
    {
        Seed(4417);
        var model = new Model("Soul cage");
        Transform swing = model.Joint("Swing", null, Vector3.up * SoulPlace.Hook), cage = model.Joint("Cage", swing, Vector3.up * (SoulPlace.Base - SoulPlace.Hook));
        model.Part("Chain", cage, Vector3.zero, Chain());
        model.Part("Base", cage, Vector3.zero, Floor());
        model.Part("Crown", cage, Vector3.zero, Crown());
        for (int i = 0; i < SoulPlace.Bars; i++) model.Part($"Bar {i}", cage, Vector3.zero, Bar(i));
        for (int i = 0; i < SoulPlace.Hoops * 2; i++) model.Part($"Hoop {i}", cage, Vector3.zero, HalfHoop(SoulPlace.HoopHigh[i / 2], i % 2 == 0 ? -1f : 1f));
        for (int i = 0; i < SoulPlace.Hoops; i++)
        {
            model.Part($"Padlock {i}", cage, On(0f, SoulPlace.HoopHigh[i] - 0.03f, 0.045f), Padlock(), Quaternion.Euler(0f, 0f, R(-7f, 7f)));
            model.Part($"Wrap {i}", cage, Vector3.up * WrapHigh(i), Wrap(i));
        }
        return model.Save();
    }

    static Sculpt Chain()
    {
        var s = new Sculpt();
        float top = SoulPlace.Hook - SoulPlace.Base;
        Ironwork.Chain(s, Iron, V(0f, SoulPlace.High + 0.24f, 0f), V(0f, top, 0f), 0.085f, 0.015f);
        s.Lathe(Iron, V(0f, top, 0f), Vector3.down, 14, H(0.16f, 0f), H(0.15f, 0.03f), H(0.05f, 0.07f), H(0f, 0.08f));
        return s;
    }

    // A tray with a high rim, a floor of flat bars, a point below it, and wax of candles that somebody burned here.
    static Sculpt Floor()
    {
        var s = new Sculpt();
        float wide = SoulPlace.Wide(0f);
        s.Lathe(Iron, V(0f, -0.075f, 0f), Vector3.up, 48, H(wide - 0.03f, 0.02f), H(wide + 0.02f, 0f), H(wide + 0.045f, 0.022f), H(wide + 0.028f, 0.05f), H(wide + 0.028f, 0.085f), H(wide + 0.045f, 0.105f), H(wide + 0.022f, 0.125f), H(wide - 0.02f, 0.12f), H(wide - 0.03f, 0.075f));
        for (int i = -5; i <= 5; i++)
        {
            float x = i * 0.069f, half = Mathf.Sqrt(Mathf.Max(0f, wide * wide - x * x)) - 0.02f;
            s.Box(i % 3 == 0 ? Worn : Iron, V(x, -0.03f, 0f), V(0.022f, 0.008f, half), 0.005f, Quaternion.Euler(0f, 0f, R(-3f, 3f)));
        }
        foreach (float z in new[] { -0.2f, 0.2f }) s.Box(Iron, V(0f, -0.05f, z), V(Mathf.Sqrt(wide * wide - z * z) - 0.02f, 0.012f, 0.02f), 0.005f);
        // Four bent straps come together in a point.
        for (int k = 0; k < 4; k++)
        {
            Quaternion turn = Quaternion.Euler(0f, k * 90f + 45f, 0f);
            s.Tube(Iron, Enumerable.Range(0, 11).Select(i => i / 10f).Select(t => turn * V(0f, -0.07f - 0.17f * Mathf.Sin(t * Mathf.PI / 2f), wide * (1f - t) + 0.02f)).ToArray(), t => Mathf.Lerp(0.012f, 0.009f, t), 7);
            for (int i = 0; i < 3; i++) Ironwork.Rivet(s, Worn, turn * Quaternion.Euler(0f, i * 30f - 30f, 0f) * V(0f, -0.01f, wide + 0.026f), turn * Quaternion.Euler(0f, i * 30f - 30f, 0f) * Vector3.forward, 0.012f);
        }
        s.Lathe(Worn, V(0f, -0.225f, 0f), Vector3.down, 14, H(0.02f, 0f), H(0.034f, 0.02f), H(0.024f, 0.045f), H(0.014f, 0.055f), H(0.022f, 0.075f), H(0.012f, 0.11f), H(0f, 0.17f));
        for (int i = 0; i < 9; i++)
        {
            float at = i * 40f + R(-14f, 14f);
            Vector3 rim = On(at, 0f, 0.03f) + V(0f, 0.045f, 0f);
            s.Lathe(Wax, rim, Vector3.up, 9, H(0.024f, -0.005f), H(0.021f, 0.01f), H(0.017f, 0.02f + 0.03f * R(0f, 1f)), H(0f, 0.018f));
            if (i % 2 == 0) s.Tube(Wax, new[] { rim, rim + On(at, 0f).normalized * 0.022f + V(0f, -0.03f, 0f), rim + On(at, 0f).normalized * 0.02f + V(0f, -0.07f - R(0f, 0.09f), 0f) }, t => Mathf.Lerp(0.009f, 0.005f, t), 6);
        }
        return s;
    }

    static Sculpt Crown()
    {
        var s = new Sculpt();
        const float high = SoulPlace.High;
        s.Lathe(Iron, V(0f, high - 0.05f, 0f), Vector3.up, 24, H(0f, 0f), H(0.07f, 0f), H(0.092f, 0.018f), H(0.092f, 0.045f), H(0.065f, 0.06f), H(0.04f, 0.09f), H(0.05f, 0.115f), H(0.035f, 0.14f), H(0.018f, 0.16f), H(0f, 0.165f));
        Ironwork.Hoop(s, Worn, V(0f, high + 0.17f, 0f), Vector3.forward, 0.055f, 0.013f, 20, 7);
        // A wreath of leaves that turned to thorns.
        for (int i = 0; i < 12; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 30f, 0f);
            float far = i % 2 == 0 ? 1f : 0.7f;
            s.Tube(i % 2 == 0 ? Iron : Worn, new[] { V(0f, 0f, 0.08f), V(0f, 0.035f, 0.125f), V(0f, 0.085f, 0.14f), V(0f, 0.14f, 0.12f) }.Select(p => turn * V(p.x, p.y * far, p.z) + V(0f, high, 0f)).ToArray(), t => Mathf.Lerp(0.01f, 0.0015f, t), 6);
        }
        return s;
    }

    // Square iron that was turned while it was hot between the first hoops, and a collar at every hoop.
    static Sculpt Bar(int bar)
    {
        var s = new Sculpt();
        const int pieces = 34, sides = 8;
        float degrees = SoulPlace.BarAt(bar), bent = R(-1.6f, 1.6f), wound = R(0f, 90f);
        Vector3 At(float t) => On(degrees + bent * Mathf.Sin(t * Mathf.PI * 2f), t * SoulPlace.High);
        s.Sheet(bar % 5 == 2 ? Worn : Iron, (r, c) =>
        {
            Vector3 along = (At(Mathf.Min(1f, r + 0.02f)) - At(Mathf.Max(0f, r - 0.02f))).normalized, side = Vector3.Cross(along, Quaternion.Euler(0f, degrees, 0f) * Vector3.right).normalized, other = Vector3.Cross(along, side);
            float twists = 720f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.6f, r)), around = c * 360f, flat = Mathf.Repeat(around, 90f) - 45f;
            float wide = 0.0125f / Mathf.Max(0.78f, Mathf.Cos(flat * Mathf.Deg2Rad)), turn = (around + twists + wound) * Mathf.Deg2Rad;
            Vector3 outward = side * Mathf.Cos(turn) + other * Mathf.Sin(turn);
            return (At(r) + outward * wide, outward);
        }, pieces + 1, sides + 1);
        foreach (float high in SoulPlace.HoopHigh)
        {
            Vector3 at = On(degrees, high), along = (On(degrees, high + 0.02f) - On(degrees, high - 0.02f)).normalized;
            s.Lathe(Worn, at - along * 0.024f, along, 10, H(0.013f, 0f), H(0.02f, 0.006f), H(0.021f, 0.024f), H(0.02f, 0.042f), H(0.013f, 0.048f));
        }
        return s;
    }

    // A flat band, from the front around one side to the back, with an eye for the lock.
    static Sculpt HalfHoop(float high, float side)
    {
        var s = new Sculpt();
        Vector2[] around = { new Vector2(0.004f, -0.016f), new Vector2(0.004f, 0.016f), new Vector2(-0.004f, 0.016f), new Vector2(-0.004f, -0.016f), new Vector2(0.004f, -0.016f) };
        for (int f = 0; f < 4; f++)
        {
            Vector2 a = around[f], b = around[f + 1], way = b - a;
            s.Sheet(f == 0 ? Worn : Iron, (r, c) =>
            {
                float degrees = side * Mathf.Lerp(3f, 180f, r);
                Vector2 at = Vector2.Lerp(a, b, c);
                Vector3 outward = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;
                // Outside the bars.
                return (On(degrees, high, 0.018f + at.x) + Vector3.up * at.y, outward * way.y + Vector3.down * way.x);
            }, 29, 2);
        }
        Vector3 eye = On(side * 3.2f, high, 0.03f);
        Ironwork.Hoop(s, Worn, eye, Vector3.right, 0.019f, 0.006f, 14, 6);
        for (int bar = 0; bar < SoulPlace.Bars; bar++)
        {
            float at = Mathf.DeltaAngle(0f, SoulPlace.BarAt(bar));
            if (at * side > 0f) Ironwork.Rivet(s, Brass, On(at, high, 0.022f), Quaternion.Euler(0f, at, 0f) * Vector3.forward, 0.0085f);
        }
        return s;
    }

    // Origin in the top of its shackle; it hangs in the eyes of both halves of a hoop.
    static Sculpt Padlock()
    {
        var s = new Sculpt();
        s.Tube(Worn, new[] { V(-0.031f, -0.06f, 0f), V(-0.031f, -0.02f, 0f), V(-0.022f, 0.008f, 0f), V(0f, 0.02f, 0f), V(0.022f, 0.008f, 0f), V(0.031f, -0.02f, 0f), V(0.031f, -0.06f, 0f) }, _ => 0.0085f, 8);
        // As a shield: wide above, round below.
        foreach ((float z, Paint paint, float size) in new[] { (0f, Iron, 1f), (0.017f, Rust, 0.86f) })
            s.Lathe(paint, V(0f, -0.095f, z - 0.019f), Vector3.forward, 26, H(0f, 0f), H(0.052f * size, 0f), H(0.059f * size, 0.006f), H(0.059f * size, 0.032f), H(0.05f * size, 0.038f), H(0f, 0.038f));
        s.Box(Iron, V(0f, -0.066f, 0f), V(0.05f, 0.022f, 0.019f), 0.006f);
        s.Lathe(Brass, V(0f, -0.095f, 0.036f), Vector3.forward, 18, H(0f, 0f), H(0.024f, 0f), H(0.022f, 0.005f), H(0f, 0.005f));
        s.Lathe(Hole, V(0f, -0.09f, 0.0415f), Vector3.forward, 12, H(0f, 0f), H(0.0075f, 0f), H(0.0075f, 0.0006f), H(0f, 0.0006f));
        s.Box(Hole, V(0f, -0.103f, 0.0415f), V(0.0032f, 0.011f, 0.0007f), 0.0004f);
        foreach (float a in new[] { 40f, 140f, 220f, 320f }) Ironwork.Rivet(s, Brass, V(Mathf.Cos(a * Mathf.Deg2Rad) * 0.045f, -0.095f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.045f, 0.018f), Vector3.forward, 0.006f);
        return s;
    }

    static float WrapHigh(int i) => new[] { 0.5f, 0.62f, 0.92f, 1.2f }[i];

    // A chain once around it, askew. Origin in the middle of that circle.
    static Sculpt Wrap(int i)
    {
        var s = new Sculpt();
        const float link = 0.05f, thick = 0.0085f;
        float slant = new[] { 0.2f, -0.24f, 0.2f, -0.13f }[i], turned = new[] { 40f, 10f, -50f, 80f }[i];
        Vector3 At(float t)
        {
            float degrees = t * 360f, high = WrapHigh(i) + slant * Mathf.Sin((degrees + turned) * Mathf.Deg2Rad) - 0.035f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * SoulPlace.Bars));
            return On(degrees, high, 0.035f) - Vector3.up * WrapHigh(i);
        }
        int count = Mathf.RoundToInt(2f * Mathf.PI * 0.5f / (link * 1.4f));
        for (int k = 0; k < count; k++)
        {
            float t = (k + 0.5f) / count;
            Vector3 along = (At(t + 0.01f) - At(t - 0.01f)).normalized, outward = Quaternion.Euler(0f, t * 360f, 0f) * Vector3.forward, up = Vector3.Cross(along, outward).normalized;
            Vector3 side = Vector3.Slerp(outward, up, k % 2 == 0 ? 0.25f : 0.8f);
            Ironwork.Ring(s, k % 7 == 3 ? Rust : Iron, At(t), side, along, link, link * 0.58f, thick, 10, 5);
        }
        return s;
    }

    // ---- What it is made of, the soul

    public static Material Look(string name, string shader, bool isDepth)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find(shader)), path);
        material.renderQueue = isDepth ? 2990 : -1;
        if (shader == "All In/Soul")
        {
            material.SetFloat("_Mask", isDepth ? 0f : 15f);
            material.SetFloat("_Write", isDepth ? 1f : 0f);
            material.SetFloat("_Hem", name.EndsWith("hem") ? 1f : 0f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }
}
