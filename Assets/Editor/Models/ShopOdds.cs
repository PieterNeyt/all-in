using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootGore;
using static LootModels;

// What Gerald sells that is used up: only the points it needs. In decimetres. And what it becomes when it is used.
public static class ShopOdds
{
    static readonly Paint
        Oak = Paint.Of("#5a3d24", 0.2f).With(Pattern.Wood, "#24150b", 5f), Hemp = Paint.Of("#8a744c", 0.05f), Nailed = Paint.Of("#2a2522", 0.3f, 0.4f), Pale = Paint.Of("#a58a63", 0.08f), Leather = Paint.Of("#3a2317", 0.2f),
        Tin = Paint.Of("#6f7174", 0.5f, 0.55f).With(Pattern.Metal, "#33291f", 6f), Ear = Paint.Of("#7d3a34", 0.35f, 0.2f), Meat = Paint.Of("#6e1512", 0.75f, 0f, 0.25f), Vein = Paint.Of("#2c1220", 0.7f, 0f, 0.1f), Husk = Paint.Of("#1b120e", 0.12f), Thick = Paint.Of("#39443a", 0.85f), White = Paint.Of("#c9c5b6", 0.02f), Wool = Paint.Of("#8a1016", 0.05f), Brown = Paint.Of("#2a1206", 0.85f), Cork = Paint.Of("#6d5030", 0.08f), Label = Paint.Of("#a8946a", 0.08f);

    [MenuItem("Hotel/Parts/Things of Gerald used up")]
    static void MakeAll() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 1500))));

    public static GameObject[] All() => new[] { Wedge(), Tied(), Mouse(), Yarn(), Tonic(), Chalk(), Jar() };

    static Transform Part(Model model, string name, Vector3 place, Sculpt s, float dirt, float worth = 1f)
    {
        s.Move(0, Vector3.zero, Quaternion.identity, Small);
        Soil(s, 0, dirt);
        s.WithoutUnseen();
        return LootStrange.Part(model, name, place * Small, s, worth);
    }

    // Thin at +z, for under the door. Hammered in often, and scratched from the other side.
    static GameObject Wedge()
    {
        var s = new Sculpt();
        s.Prism(Oak, V(0f, 0.24f, -0.75f), P(0.3f, 0.24f), V(0f, 1.71f, -0.55f), P(0.27f, 0.03f), Quaternion.Euler(90f, 0f, 0f));
        Vector3 On(float x, float z) => V(x, Mathf.Lerp(0.48f, 0.06f, (z + 0.75f) / 1.46f) + 0.006f, z);
        for (int i = 0; i < 4; i++) Stroke(s, Pale, On(-0.15f + i * 0.09f, 0.45f - 0.07f * i), On(-0.11f + i * 0.09f, -0.2f - 0.12f * Own(i, 3)), V(0f, 1f, 0.28f), 0.018f);
        Rod(s, Leather, 0.035f, 4, Circle(V(0f, 0.27f, -0.75f), V(0f, 0.13f, 0f), V(0f, 0f, -0.22f), 6, -90f, 90f));
        return LootDead.Finish(Goods.Of(Good.Wedge).Name, s, 0.35f, 1f);
    }

    // As high as a shin, from jamb to jamb of the widest door; in a narrower one its ends are in the stone.
    static GameObject Tied()
    {
        var s = new Sculpt();
        const float half = 12.3f, high = 2.4f;
        Rod(s, Hemp, Enumerable.Range(0, 13).Select(i => { float x = i / 6f - 1f; return V(x * half, high - 0.35f * (1f - x * x) + 0.03f * Mathf.Sin(i * 2.1f), 0.02f * Mathf.Cos(i * 1.7f)); }).ToArray(), _ => 0.11f, 5);
        foreach (float side in Sides)
        {
            Rod(s, Nailed, 0.07f, 5, V(side * (half - 0.4f), high, 0f), V(side * (half + 0.6f), high, 0f));
            Egg(s, Hemp, V(side * (half - 0.15f), high, 0f), V(0.24f, 0.2f, 0.2f), null, 4, 6);
            Rod(s, Hemp, new[] { V(side * (half - 0.2f), high, 0.1f), V(side * (half - 0.5f), high - 0.7f, 0.2f), V(side * (half - 0.45f), high - 1.3f, 0.15f) }, t => 0.09f * (1f - 0.4f * t), 4);
        }
        return LootDead.Finish("Rope tied", s, 0.3f, 1f);
    }

    // Of tin, for a child that is old now. The paint of its eyes is gone. The key turns on its own.
    static GameObject Mouse()
    {
        var s = new Sculpt();
        s.Sheet(Tin, (r, c) =>
        {
            float along = Mathf.Lerp(-0.55f, 0.62f, r), a = c * 2f * Mathf.PI, wide = Shape(r);
            return (V(Mathf.Cos(a) * 0.29f * wide, Mathf.Max(0.1f, 0.2f + Mathf.Sin(a) * 0.32f * wide), along), V(Mathf.Cos(a), Mathf.Sin(a), r > 0.6f ? 0.5f : r < 0.15f ? -0.8f : 0f).normalized);
        }, 8, 11);
        Flake(s, 0, "#4a2a1a", 0.3f, 24f);
        Egg(s, Nailed, V(0f, 0.2f, 0.63f), Vector3.one * 0.05f, null, 4, 5);
        foreach (float side in Sides)
        {
            Egg(s, Ear, V(side * 0.17f, 0.52f, 0.2f), V(0.13f, 0.14f, 0.025f), Quaternion.Euler(-15f, side * 25f, 0f), 4, 7);
            Turned(s, Nailed, V(side * 0.2f, 0.11f, -0.25f), Quaternion.Euler(0f, 0f, 90f), 4, 8, P(0f, -0.04f), P(0.11f, -0.04f), P(0.11f, 0.04f), P(0f, 0.04f));
        }
        Rod(s, Leather, Bend(6, V(0f, 0.2f, -0.5f), V(0.05f, 0.12f, -0.8f), V(-0.12f, 0.1f, -1.05f), V(0.02f, 0.14f, -1.3f)), t => 0.03f * (1f - 0.6f * t), 4);
        var key = new Sculpt();
        Rod(key, Brass, 0.03f, 5, V(-0.05f, 0f, 0f), V(0.2f, 0f, 0f));
        foreach (float side in Sides) Egg(key, Brass, V(0.24f, side * 0.09f, 0f), V(0.022f, 0.1f, 0.075f), null, 4, 7);
        var model = new Model(Goods.Of(Good.Mouse).Name);
        Part(model, "Body", Vector3.zero, s, 0.3f);
        Part(model, "Key", V(0.29f, 0.3f, -0.05f), key, 0.1f);
        return model.Save();
    }

    // How wide the mouse is, from its tail to its nose.
    static float Shape(float r) => Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(r - 0.38f) / (r < 0.38f ? 0.385f : 0.63f), 2.2f)));

    static GameObject Yarn()
    {
        var s = new Sculpt();
        const float size = 0.42f;
        Egg(s, Wool, Vector3.zero, Vector3.one * size, null, 8, 10);
        s.Shade(0, (p, n, now) => now * (0.55f + 0.7f * Flesh.Noise(V(p.x * 3f, p.y, p.z), 9f)));
        for (int i = 0; i < 5; i++)
        {
            Quaternion turn = Quaternion.Euler(i * 41f, i * 77f, i * 23f);
            Vector3 off = turn * Vector3.up * (size * (0.35f * Own(i, 5) - 0.1f));
            Rod(s, Wool, 0.032f, 3, Circle(off, turn * Vector3.right * size, turn * Vector3.forward * size, 10));
        }
        Rod(s, Wool, Bend(5, V(0f, -0.3f, 0.3f), V(0.1f, -0.42f, 0.5f), V(-0.05f, -0.42f, 0.7f), V(0.1f, -0.42f, 0.85f)), t => 0.03f, 3);
        var model = new Model(Goods.Of(Good.Yarn).Name);
        Part(model, "Ball", V(0f, 0.45f, 0f), s, 0.1f);
        return model.Save();
    }

    // Along z, with the worn end ahead: ChalkLines makes it shorter that way.
    static GameObject Chalk()
    {
        var s = new Sculpt();
        Turned(s, White, V(0f, 0.065f, -0.4f), Quaternion.Euler(90f, 0f, 0f), 6, 8, P(0f, 0f), P(0.065f, 0f), P(0.065f, 0.02f), P(0.06f, 0.74f), P(0.035f, 0.8f), P(0f, 0.79f));
        return LootDead.Finish(Goods.Of(Good.Chalk).Name, s, 0.1f, 1f);
    }

    // A small heart in a jar with an iron lid. Beside it what is left of it later: JarLook shows one of the two.
    static GameObject Jar()
    {
        var s = new Sculpt();
        Turned(s, Nailed, V(0f, 1.05f, 0f), Quaternion.identity, 5, 12, P(0.33f, 0f), P(0.37f, 0.01f), P(0.37f, 0.13f), P(0.33f, 0.16f), P(0f, 0.16f));
        Rod(s, Nailed, 0.018f, 4, V(0f, 1.1f, 0f), V(0f, 0.92f, 0f));
        Turned(s, Nailed, Vector3.zero, Quaternion.identity, 4, 12, P(0f, 0f), P(0.4f, 0f), P(0.42f, 0.05f), P(0.38f, 0.07f));
        var glass = new Sculpt();
        Turned(glass, Thick, Vector3.zero, Quaternion.identity, 7, 14, P(0.38f, 0.05f), P(0.41f, 0.12f), P(0.41f, 0.82f), P(0.36f, 0.95f), P(0.32f, 1f), P(0.32f, 1.06f));
        var model = new Model(Goods.Of(Good.LonelyHeart).Name);
        Part(model, "Iron", Vector3.zero, s, 0.4f);
        Transform clear = Part(model, "Glass", Vector3.zero, glass, 0f);
        MeshRenderer pane = clear.GetComponent<MeshRenderer>();
        (pane.sharedMaterial, pane.shadowCastingMode) = (LootRare.Clear("Jar glass", new Color(0.62f, 0.7f, 0.58f, 0.09f), 0.95f, 0), UnityEngine.Rendering.ShadowCastingMode.Off);
        var look = model.Root.AddComponent<JarLook>();
        (look.Heart, look.Dried) = (Part(model, "Heart", V(0f, 0.55f, 0f), HeartOf(Meat, Vein, 1f), 0.1f), Part(model, "Dried heart", V(0f, 0.2f, 0f), HeartOf(Husk, Husk, 0.5f), 0.3f));
        look.Dried.localScale = Vector3.zero;
        return model.Save();
    }

    static Sculpt HeartOf(Paint flesh, Paint vein, float size)
    {
        var s = new Sculpt();
        Egg(s, flesh, V(-0.02f, -0.03f, 0f), V(0.2f, 0.28f, 0.18f), Quaternion.Euler(0f, 0f, -22f), 7, 9);
        s.Shade(0, (p, n, now) => now * (0.6f + 0.7f * Flesh.Noise(p, 9f)));
        foreach (float side in Sides) Egg(s, flesh, V(side * 0.12f, 0.15f, 0.02f), V(0.11f, 0.1f, 0.12f), null, 5, 7);
        Rod(s, vein, Bend(4, V(0.02f, 0.15f, 0f), V(0.03f, 0.32f, 0f), V(-0.1f, 0.38f, -0.02f), V(-0.16f, 0.28f, -0.05f)), _ => 0.045f, 5);
        Rod(s, vein, 0.035f, 5, V(0.12f, 0.2f, -0.03f), V(0.15f, 0.35f, -0.03f));
        Rod(s, vein, Bend(4, V(0.04f, 0.14f, 0.17f), V(-0.03f, 0f, 0.19f), V(-0.06f, -0.14f, 0.15f), V(-0.12f, -0.24f, 0.07f)), t => 0.017f * (1f - 0.7f * t), 3);
        s.Move(0, Vector3.zero, Quaternion.identity, size);
        return s;
    }

    static GameObject Tonic()
    {
        var s = new Sculpt();
        Turned(s, Brown, Vector3.zero, Quaternion.Euler(0f, 22.5f, 0f), 8, 8, P(0f, 0.01f), P(0.27f, 0f), P(0.29f, 0.04f), P(0.29f, 0.62f), P(0.13f, 0.78f), P(0.12f, 0.92f), P(0.16f, 0.94f), P(0.15f, 1f));
        Turned(s, Cork, V(0f, 0.97f, 0f), Quaternion.identity, 4, 7, P(0.11f, 0f), P(0.115f, 0.1f), P(0.09f, 0.13f), P(0f, 0.13f));
        // Flat before one of its eight sides, with one drop on it. It has been opened, and it ran over.
        s.Sheet(Label, (r, c) => (V(Mathf.Lerp(-0.105f, 0.105f, c), Mathf.Lerp(0.55f, 0.13f, r), 0.274f), V(0f, 0f, 1f)), 2, 2);
        Vector3 drop = V(0f, 0.32f, 0.279f);
        int top = s.Add(drop + V(0f, 0.14f, 0f), Vector3.forward, Blood), low = s.Add(drop - V(0f, 0.08f, 0f), Vector3.forward, Blood);
        foreach (float side in Sides) s.Triangle(top, low, s.Add(drop + V(side * 0.062f, -0.02f, 0f), Vector3.forward, Blood));
        Rod(s, Blood, new[] { V(0.12f, 0.99f, 0.1f), V(0.12f, 0.8f, 0.1f), V(0.22f, 0.64f, 0.18f), V(0.225f, 0.4f, 0.19f) }, t => 0.028f * (1f - 0.4f * t), 4);
        return LootDead.Finish(Goods.Of(Good.Tonic).Name, s, 0.2f, 1f);
    }
}
