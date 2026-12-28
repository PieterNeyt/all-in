using System;
using UnityEngine;
using static OrangeryGrowth;
using static Stonework;

// Two beds with an edge of stone, as long and as wide as a grave. Whoever looks at the soil sees why.
public static class OrangeryBeds
{
    public const string FernName = "Orangery bed of ferns", MouthName = "Orangery bed of mouths", TrapName = "Orangery trap", LeftLobe = "Left lobe", RightLobe = "Right lobe";
    public const float HalfWide = 0.7f, HalfLong = 1.6f, High = 0.42f;
    // In the bed of mouths, beside the path.
    public static readonly Vector3 TrapAt = V(-0.36f, High - 0.08f, -0.45f);

    static readonly Paint Edge = Weathered("#5c5648", "#2a2920", 0.08f), Soil = Paint.Of("#1f1811", 0.06f).With(Pattern.Stone, "#0c0906", 2.4f), Plate = Paint.Of("#a79f88", 0.4f), Letters = Paint.Of("#1a1512", 0.2f), Drop = Paint.Of("#8c1420", 0.95f), Throat = Paint.Of("#6b5a34", 0.45f).With(Pattern.Leaf, "#4a1418", 1.6f);

    public static GameObject[] All() => new[] { FernBed(), MouthBed(), Trap() };

    public static RoomPlan.Piece Bed(string name, Vector3 at) => new RoomPlan.Piece
    {
        Things = new[] { new RoomPlan.Spot(name, at) },
        Solid = new[] { new RoomPlan.Box("Bed", at + V(0f, High / 2f, 0f), V(2f * HalfWide, High, 2f * HalfLong)) },
    };

    // Somebody on his back, his head to the north, with a thin layer over him.
    static float Body(float x, float z)
    {
        float high = 0f;
        void Limb(Vector2 a, Vector2 b, float thick, float up)
        {
            Vector2 on = H(x, z), along = b - a;
            float far = (on - a - along * Mathf.Clamp01(Vector2.Dot(on - a, along) / along.sqrMagnitude)).magnitude;
            high = Mathf.Max(high, up * Mathf.SmoothStep(0f, 1f, (1.35f - far / thick) / 0.9f));
        }
        Limb(H(0f, 0.86f), H(0f, 0.9f), 0.11f, 0.15f);
        Limb(H(0f, 0.6f), H(0f, 0.12f), 0.19f, 0.15f);
        foreach (float side in Sides)
        {
            Limb(H(side * 0.22f, 0.56f), H(side * 0.31f, 0.22f), 0.065f, 0.1f);
            Limb(H(side * 0.31f, 0.22f), H(side * 0.12f, 0.12f), 0.055f, 0.17f);
            Limb(H(side * 0.1f, 0f), H(side * 0.13f, -0.46f), 0.09f, 0.12f);
            Limb(H(side * 0.13f, -0.46f), H(side * 0.15f, -0.88f), 0.07f, 0.1f);
            Limb(H(side * 0.16f, -0.93f), H(side * 0.19f, -0.95f), 0.06f, 0.17f);
        }
        return high;
    }

    static float Ground(float x, float z) => High - 0.09f + Body(x, z) + 0.025f * (Field(V(x, 0f, z), 0.13f, 650) - 0.5f);
    static Vector3 On(float x, float z) => V(x, Ground(x, z) - 0.01f, z);

    static Sculpt Border()
    {
        var s = new Sculpt();
        const float deep = 0.12f;
        foreach ((Vector3 at, Vector3 right, Vector3 outward, float half) in new[] { (V(0f, 0f, -HalfLong), Vector3.right, Vector3.back, HalfWide), (V(0f, 0f, HalfLong), Vector3.right, Vector3.forward, HalfWide), (V(-HalfWide, 0f, 0f), Vector3.forward, Vector3.left, HalfLong), (V(HalfWide, 0f, 0f), Vector3.forward, Vector3.right, HalfLong) })
        {
            var f = new WallFace(at, right, outward);
            int stones = Mathf.RoundToInt(half * 2f / 0.4f);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i <= stones; i++)
                {
                    float shift = row * 0.5f, a = Mathf.Max(-half, half * 2f * (i - shift) / stones - half), b = Mathf.Min(half, half * 2f * (i + 1f - shift) / stones - half);
                    if (b - a > 0.02f) Laid(s, Edge.Times(R(0.7f, 1f)), f, a, b, row * 0.19f - 0.01f, row * 0.19f + 0.18f, -0.05f, R(-0.02f, 0f), -0.02f, 0.012f, 0.5f);
                }
            // The stones on top lie loose.
            for (int i = 0; i < stones; i++)
            {
                Vector3 middle = f.At(half * 2f * (i + 0.5f) / stones - half, High - 0.045f, -deep / 2f + R(-0.012f, 0.012f));
                s.Box(Edge.Times(R(0.75f, 1.15f)), middle, V(half / stones - 0.006f, 0.045f, deep / 2f + 0.02f), 0.022f, Quaternion.LookRotation(outward) * Quaternion.Euler(R(-3f, 3f), R(-4f, 4f), R(-1.5f, 1.5f)), 2);
            }
        }
        HallFurniture.Soft(s, Soil, 66, 30, (r, c) => { float x = Mathf.Lerp(-HalfWide + 0.09f, HalfWide - 0.09f, c), z = Mathf.Lerp(-HalfLong + 0.09f, HalfLong - 0.09f, r); return V(x, Ground(x, z), z); }, (r, c) => 0.7f + 0.6f * Field(V(c * 1.4f, 0f, r * 3.2f), 0.09f, 651));
        return s;
    }

    // On a pin in the soil, to be read by whoever comes from the south.
    static void Label(Sculpt s, string text)
    {
        Quaternion turn = Quaternion.Euler(24f, 6f, 4f);
        Vector3 at = V(0.12f, High + 0.13f, -HalfLong + 0.25f);
        Lean.Cord(s, Ironwork.Iron, 0.006f, 5, V(at.x, High - 0.12f, at.z + 0.02f), at);
        s.Box(Plate, at, V(0.135f, 0.05f, 0.004f), 0.004f, turn, 1);
        Ironwork.Write(s, Letters, text, at + turn * V(0f, 0f, -0.0055f), turn * Vector3.back, turn * Vector3.up, 0.052f, 0.003f, 0.15f);
    }

    static void Umbel(Sculpt s, Vector3 at, float high)
    {
        Vector3 top = at + V(R(-0.12f, 0.12f), high, R(-0.12f, 0.12f));
        Lean.Cord(s, Dead, Smooth(8, at, Vector3.Lerp(at, top, 0.5f) + V(R(-0.05f, 0.05f), 0f, R(-0.05f, 0.05f)), top), t => Mathf.Lerp(0.014f, 0.006f, t), 6);
        for (int i = 0; i < 15; i++)
        {
            float a = i * 2.4f, far = 0.19f * Mathf.Sqrt(i / 14f);
            Vector3 end = top + V(Mathf.Cos(a) * far, 0.13f - far * 0.35f, Mathf.Sin(a) * far);
            Lean.Cord(s, Dead, new[] { top, Vector3.Lerp(top, end, 0.6f) - Vector3.up * 0.02f, end }, t => 0.003f, 3);
            for (int k = 0; k < 4; k++) Kite(s, Dead.Times(R(0.8f, 1.4f)), end, end + V(Mathf.Cos(a + k * 1.57f), 0.35f, Mathf.Sin(a + k * 1.57f)) * 0.032f, Vector3.up, 0.007f);
        }
    }

    static GameObject FernBed()
    {
        Seed(1621);
        var model = new Model(FernName);
        model.Part("Bed", null, Vector3.zero, Border());
        var s = new Sculpt();
        Label(s, "ROOM 4");
        // Out of his chest and beside his head; his legs stay bare.
        Broadleaf(s, On(-0.02f, 0.45f), 8, 0.95f, 0.5f);
        Broadleaf(s, On(0.45f, 1.2f), 6, 0.7f, 0.38f);
        Ferns(s, Fern, On(-0.4f, 1.25f), 13, 0.8f);
        Ferns(s, Fern, On(0.47f, -0.35f), 12, 0.68f);
        Ferns(s, Fern.Times(0.8f), On(-0.46f, -0.85f), 12, 0.7f);
        Ferns(s, Dead, On(0.42f, -1.25f), 9, 0.5f, 0.8f);
        Broadleaf(s, On(-0.5f, 0.1f), 5, 0.5f, 0.32f);
        foreach ((float x, float z, float high) in new[] { (-0.1f, 1.38f, 1.45f), (0.15f, 1.32f, 1.2f), (0.5f, 0.75f, 1.05f), (-0.52f, 0.35f, 0.95f) }) Umbel(s, On(x, z), high);
        for (int i = 0; i < 14; i++)
        {
            Vector3 at = On(R(-0.3f, 0.3f), R(-0.95f, 0.95f));
            for (int k = 0; k < 3; k++) Kite(s, Fern, at, at + V(Mathf.Cos(k * 2.1f + i), 1.1f, Mathf.Sin(k * 2.1f + i)) * 0.05f, Vector3.up, 0.011f);
        }
        model.Part("Plants", null, Vector3.zero, s);
        return model.Save();
    }

    // Deep, with a slippery rim and a lid that never shuts.
    static void Pitcher(Sculpt s, Vector3 at, float high, float turn)
    {
        int first = s.Count;
        Vector3[] line = Smooth(14, V(0f, 0f, 0f), V(0f, high * 0.3f, -0.05f), V(0f, high * 0.7f, -0.045f), V(0f, high, 0.02f));
        float Wide(float t) => high * (0.035f + 0.13f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t), 1.3f) * 0.72f));
        Vector3 Side(float r, float c, float less) { float a = c * 2f * Mathf.PI, far = Wide(r) * less * (1f + 0.05f * Mathf.Sin(a * 5f)); return Through(line, r) + V(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far); }
        HallFurniture.Soft(s, Throat, 14, 15, (r, c) => Side(r, c, 1f), (r, c) => 0.6f + 0.6f * Mathf.Abs(Mathf.Sin(c * 5f * Mathf.PI)));
        HallFurniture.Soft(s, Dark, 5, 13, (r, c) => Side(1f - r * 0.35f, c, 0.93f), (r, c) => 1f);
        Lean.Cord(s, Raw, Ironwork.Curve(14, t => Side(1f, t, 1f)), _ => 0.009f, 6);
        Leaf(s, Throat, Raw.Times(0.8f), line[14] + V(0f, 0f, -Wide(1f)), V(0f, 1f, 0.35f), Vector3.back, high * 0.4f, high * 0.17f, -0.1f, Heart);
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    // A stalk that rolls up around what it caught, with drops that look sweet.
    static void Sundew(Sculpt s, Vector3 at, float high, float turn)
    {
        int first = s.Count;
        Vector3 Stalk(float t)
        {
            if (t < 0.55f) return V(0f, high * t / 0.55f, 0.06f * t);
            float a = (t - 0.55f) / 0.45f * 8.5f, far = Mathf.Lerp(0.085f, 0.018f, (t - 0.55f) / 0.45f);
            return V(0f, high + Mathf.Sin(a) * far, 0.118f - Mathf.Cos(a) * far);
        }
        Lean.Cord(s, Fern, Ironwork.Curve(34, Stalk), t => Mathf.Lerp(0.011f, 0.005f, t), 6);
        for (int i = 0; i < 38; i++)
        {
            float a = i * 2.4f;
            Vector3 foot = Stalk(Mathf.Lerp(0.3f, 0.98f, i / 37f)), end = foot + V(Mathf.Cos(a) * 0.034f, Mathf.Sin(a) * 0.022f, Mathf.Sin(a) * 0.018f);
            Lean.Cord(s, Raw, new[] { foot, end }, _ => 0.0013f, 3);
            s.Lathe(Drop, end, (end - foot).normalized, 5, H(0.0005f, -0.004f), H(0.0045f, 0f), H(0.0005f, 0.005f));
        }
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static GameObject MouthBed()
    {
        Seed(1622);
        var model = new Model(MouthName);
        model.Part("Bed", null, Vector3.zero, Border());
        var s = new Sculpt();
        Label(s, "ROOM 9");
        foreach ((float x, float z, float high, float turn) in new[] { (0.05f, 0.62f, 0.52f, 200f), (0.2f, 0.4f, 0.42f, 130f), (-0.14f, 0.36f, 0.38f, 250f), (0.42f, 1.15f, 0.6f, 215f), (0.2f, 1.36f, 0.45f, 160f), (-0.42f, 1.2f, 0.4f, 240f) }) Pitcher(s, On(x, z), high, turn);
        foreach ((float x, float z, float high, float turn) in new[] { (0.45f, -0.15f, 0.42f, 250f), (0.34f, -0.35f, 0.3f, 200f), (0.5f, -0.6f, 0.36f, 280f), (-0.36f, 0.72f, 0.34f, 90f), (0.44f, -1.2f, 0.28f, 230f) }) Sundew(s, On(x, z), high, turn);
        Ferns(s, Dead, On(0.5f, 0.75f), 8, 0.45f, 0.8f);
        Ferns(s, Fern.Times(0.7f), On(-0.42f, -1.28f), 11, 0.55f, 0.9f);
        Broadleaf(s, On(0.46f, 0.12f), 5, 0.5f, 0.3f);
        Umbel(s, On(0.5f, 1.38f), 1.3f);
        model.Part("Plants", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The one that shuts, see SlowTrap. The hinge is along z, as long as a forearm.

    static GameObject Trap()
    {
        Seed(1623);
        const float hinge = 0.3f, half = 0.22f, deep = 0.25f;
        var model = new Model(TrapName);
        var s = new Sculpt();
        Lean.Cord(s, Stem, Smooth(8, V(0.03f, 0f, -0.03f), V(-0.04f, hinge * 0.5f, 0.02f), V(0f, hinge - 0.01f, 0f)), t => Mathf.Lerp(0.035f, 0.026f, t), 9);
        Lean.Cord(s, Stem, Ironwork.Curve(8, t => V(0f, hinge - 0.012f * Mathf.Sin(Mathf.PI * t), Mathf.Lerp(-half, half, t))), t => 0.006f + 0.016f * Mathf.Sin(Mathf.PI * t), 8);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f + 0.4f;
            Leaf(s, Fern, Belly, V(0f, 0.02f, 0f), V(Mathf.Cos(a), 0.4f, Mathf.Sin(a)), Vector3.up, 0.3f, 0.06f, 0.6f, Lance);
        }
        model.Part("Stalk", null, Vector3.zero, s);
        foreach (float side in Sides)
        {
            s = new Sculpt();
            // From the hinge up to the edge, hollow towards the other one. Less: how far inside its skin.
            Vector3 Skinned(float r, float c, float less)
            {
                float z = c * 2f - 1f, up = deep * Mathf.Sqrt(1f - 0.75f * Mathf.Min(1f, z * z));
                return V(side * (0.09f * Mathf.Sin(Mathf.PI * r * 0.8f) - less), up * r, half * z * Mathf.Lerp(0.8f, 1f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(r) * 0.7f)));
            }
            void Shell(Paint paint, float less, float way, Func<float, float, float> light) => HallFurniture.Soft(s, paint, 11, 19, (r, c) => Skinned(r, side * way > 0f ? c : 1f - c, less), light);
            Shell(Throat, 0f, 1f, (r, c) => 0.8f + 0.3f * Mathf.Abs(Mathf.Sin(c * 25f)));
            Shell(Raw, 0.007f, -1f, (r, c) => 0.7f + 0.6f * r);
            Lean.Cord(s, Raw.Times(1.2f), Ironwork.Curve(18, t => Skinned(1f, t, 0.0035f)), _ => 0.0065f, 6);
            for (int i = 0; i < 15; i++)
            {
                Vector3 foot = Skinned(1f, (i + (side < 0f ? 0.25f : 0.75f)) / 15f, 0.0035f);
                Lean.Cord(s, Throat.Times(1.3f), Smooth(4, foot, foot + V(-side * 0.012f, 0.04f, 0f), foot + V(-side * 0.045f, 0.075f, 0f)), t => 0.005f * (1f - t), 5);
            }
            // The hairs that feel.
            for (int i = 0; i < 3; i++)
            {
                Vector3 foot = Skinned(0.5f, 0.3f + 0.2f * i, 0.008f);
                Lean.Cord(s, Dark, new[] { foot, foot + V(-side * 0.03f, 0.012f, 0f) }, t => 0.002f * (1f - t), 3);
            }
            model.Part(side < 0f ? LeftLobe : RightLobe, null, V(0f, hinge, 0f), s);
        }
        return model.Save();
    }
}
