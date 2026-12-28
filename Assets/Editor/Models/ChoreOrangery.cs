using System.Linq;
using UnityEngine;
using static Stonework;

// For the two tasks of the orangery: a bough with twigs and the shears for it, and a bucket for the well with what it wakes up.
public static class ChoreOrangery
{
    public const string Bough = "Chore bough", Dry = "Chore dead twig", Living = "Chore living twig", Finger = "Chore finger twig", Blood = "Chore twig blood", Shears = "Chore shears", LeftBlade = "Left blade", RightBlade = "Right blade";
    public const string Pail = "Chore pail", PailWater = "Water", Stream = "Chore stream", Lash = "Chore root", Flowers = "Chore root flowers";

    static readonly Paint Bark = Paint.Of("#342b22", 0.04f).With(Pattern.Wood, "#120e0a", 0.7f), Grey = Paint.Of("#8b8272", 0.03f).With(Pattern.Wood, "#4b453a", 0.5f), Sap = Paint.Of("#2c3320", 0.15f).With(Pattern.Wood, "#141a0e", 0.5f), Bud = Paint.Of("#9c1722", 0.45f), Nail = Paint.Of("#b3a583", 0.5f), Red = Paint.Of("#5c0808", 0.8f), Raw = Paint.Of("#7a1a16", 0.6f), Bone = Paint.Of("#cfc4a8", 0.3f),
        Oak = Paint.Of("#4a3524", 0.15f).With(Pattern.Wood, "#1e130b", 1f), Steel = Paint.Of("#8f8c85", 0.7f, 0.8f), Rust = Paint.Of("#4a2f22", 0.3f, 0.5f).With(Pattern.Metal, "#22130d", 2f), Water = Paint.Of("#1c2a2e", 0.95f), Wet = Paint.Of("#5f7a80", 0.95f), Petal = Paint.Of("#a3121c", 0.2f), Heart = Paint.Of("#2a0a0a", 0.2f);

    public static GameObject[] All() => new[] { BoughModel(), DryModel(), LivingModel(), FingerModel(), BloodModel(), ShearsModel(), PailModel(), StreamModel(), LashModel(), FlowersModel() };

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Shape", null, Vector3.zero, s);
        return model.Save();
    }

    // Its middle is the origin, seen from whoever prunes; it comes from the trunk behind it.
    static GameObject BoughModel()
    {
        var s = new Sculpt();
        Vector3[] line = { V(-0.12f, 0.3f, 1.05f), V(-0.4f, 0.3f, 0.75f), V(-0.62f, 0.2f, 0.42f), V(-0.72f, 0.08f, 0.14f), V(-0.58f, 0.012f, 0.005f), V(-0.3f, -0.006f, 0f), V(0f, 0.006f, 0f), V(0.3f, -0.004f, 0f), V(0.58f, 0.004f, 0f), V(0.74f, 0.07f, 0.04f) };
        // Crooked and knotted on its way, and still where the twigs sit.
        Lean.Cord(s, Bark, Ironwork.Curve(52, t => OrangeryGrowth.Through(line, t) + V(Mathf.Sin(t * 47f), Mathf.Sin(t * 33f + 1f), 0f) * (0.02f * Mathf.Clamp01((0.42f - t) * 8f))), t => Mathf.Lerp(0.075f, 0.007f, Mathf.Pow(t, 0.75f)) * (1f + 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 23f)), 6f) + 0.1f * Mathf.Sin(t * 61f)), 11);
        Lean.Cord(s, Bark, OrangeryGrowth.Smooth(6, line[1], V(-0.55f, 0.46f, 0.7f), V(-0.6f, 0.68f, 0.78f)), t => 0.034f * (1f - 0.75f * t), 7);
        // A dead side branch, away from whoever cuts.
        Lean.Cord(s, Bark, OrangeryGrowth.Smooth(9, line[2], V(-0.86f, 0.34f, 0.5f), V(-0.98f, 0.62f, 0.42f), V(-1.16f, 0.74f, 0.5f)), t => 0.03f * (1f - 0.9f * t), 7);
        // Where every twig comes out.
        for (int i = 0; i < PruneTree.Count; i++)
        {
            Vector3 at = PruneTree.Base(i), way = PruneTree.IsUp(i) ? Vector3.up : Vector3.down;
            s.Lathe(Bark.Times(0.8f), at - way * 0.016f, way, 5, H(0.022f, 0f), H(0.013f, 0.014f), H(0f, 0.014f));
        }
        return One(Bough, s);
    }

    // All of them go up from where they are cut.
    static GameObject DryModel()
    {
        var s = new Sculpt();
        Vector3[] stem = { Vector3.zero, V(0.012f, 0.06f, 0.004f), V(-0.01f, 0.12f, -0.004f), V(0.014f, 0.21f, 0f) };
        Lean.Cord(s, Grey, stem, t => Mathf.Lerp(0.0085f, 0.002f, t), 4);
        Lean.Cord(s, Grey, new[] { stem[1], V(0.045f, 0.1f, 0.012f), V(0.05f, 0.14f, 0.01f) }, t => 0.004f * (1f - 0.8f * t), 3);
        Lean.Cord(s, Grey, new[] { stem[2], V(-0.045f, 0.15f, -0.01f), V(-0.066f, 0.175f, -0.014f) }, t => 0.004f * (1f - 0.8f * t), 3);
        return One(Dry, s);
    }

    static GameObject LivingModel()
    {
        var s = new Sculpt();
        Vector3[] stem = { Vector3.zero, V(-0.008f, 0.07f, 0f), V(0.006f, 0.14f, 0.004f), V(0f, 0.2f, 0f) };
        Lean.Cord(s, Sap, stem, t => Mathf.Lerp(0.0095f, 0.004f, t), 5);
        foreach ((Vector3 at, Vector3 way, float size) in new[] { (stem[3], V(0f, 1f, 0f), 1.25f), (V(0f, 0.09f, 0f), V(0.8f, 0.6f, -0.3f), 1f), (V(0.003f, 0.12f, 0f), V(-0.8f, 0.6f, -0.2f), 1f), (V(0.005f, 0.155f, 0f), V(0.6f, 0.8f, -0.4f), 0.85f) })
            s.Lathe(Bud, at, way.normalized, 5, H(0.003f, 0f), H(0.011f * size, 0.012f), H(0.008f * size, 0.022f), H(0f, 0.034f * size));
        return One(Living, s);
    }

    // As grey as the others, until one looks at its nail.
    static GameObject FingerModel()
    {
        var s = new Sculpt();
        Paint skin = Grey.Times(0.95f);
        // Thick at the knuckles; it bends away from whoever looks.
        Vector3[] joints = { Vector3.zero, V(0f, 0.028f, 0f), V(0f, 0.048f, -0.003f), V(0f, 0.062f, -0.001f), V(0f, 0.082f, 0.003f), V(0f, 0.096f, 0.003f), V(0f, 0.11f, 0.007f), V(0f, 0.132f, 0.015f), V(0f, 0.142f, 0.021f), V(0f, 0.146f, 0.025f) };
        float[] thick = { 0.0105f, 0.0098f, 0.0128f, 0.0102f, 0.0092f, 0.0116f, 0.0094f, 0.009f, 0.0062f, 0.001f };
        s.Lathe(Raw, Vector3.zero, Vector3.down, 7, H(0.0105f, 0f), H(0f, 0.001f));
        s.Lathe(Bone, Vector3.zero, Vector3.down, 5, H(0.0045f, 0f), H(0f, 0.005f));
        Lean.Cord(s, skin, joints, t => thick[Mathf.RoundToInt(t * (joints.Length - 1))], 7);
        // The nail grew on for a long time.
        s.Prism(Nail, V(0f, 0.119f, 0.001f), H(0.0062f, 0.0014f), V(0f, 0.158f, 0.0185f), H(0.0045f, 0.0007f));
        return One(Finger, s);
    }

    // It runs along the bough and hangs from it.
    static GameObject BloodModel()
    {
        var s = new Sculpt();
        s.Lathe(Red, V(0f, -0.012f, -0.012f), V(0f, 0.3f, -1f), 7, H(0.019f, 0f), H(0.015f, 0.006f), H(0f, 0.008f));
        foreach ((float x, float length) in new[] { (-0.012f, 0.06f), (0.003f, 0.12f), (0.015f, 0.04f) }) Lean.Cord(s, Red, new[] { V(x, -0.01f, -0.02f), V(x, -0.03f, -0.022f), V(x, -0.03f - length, -0.02f) }, t => Mathf.Lerp(0.0028f, 0.0042f, t), 4);
        return One(Blood, s);
    }

    // Around the pin. The blades go along +z, the handles to whoever holds them; the left blade has the right handle.
    static GameObject ShearsModel()
    {
        var model = new Model(Shears);
        foreach (float side in Sides)
        {
            var s = new Sculpt();
            float y = side * 0.004f;
            // Its cutting edge is on the inside.
            s.Prism(Steel, V(side * 0.012f, y, -0.02f), H(0.015f, 0.0032f), V(side * 0.006f, y, 0.17f), H(0.0045f, 0.002f));
            s.Beam(Rust, V(0f, y, -0.005f), V(-side * 0.05f, y, -0.1f), 0.011f, 0.006f);
            Lean.Cord(s, Oak, new[] { V(-side * 0.048f, y, -0.095f), V(-side * 0.066f, 0f, -0.2f), V(-side * 0.07f, 0f, -0.41f), V(-side * 0.07f, 0f, -0.42f) }, t => t == 1f ? 0.003f : Mathf.Lerp(0.012f, 0.019f, t), 6);
            if (side < 0f) s.Lathe(Rust, V(0f, 0.007f, 0f), Vector3.up, 7, H(0.012f, 0f), H(0.009f, 0.005f), H(0f, 0.006f));
            model.Part(side < 0f ? LeftBlade : RightBlade, null, Vector3.zero, s);
        }
        return model.Save();
    }

    // ---- The well

    // The middle of it is the origin.
    static GameObject PailModel()
    {
        var model = new Model(Pail);
        var s = new Sculpt();
        const int staves = 12;
        const float low = 0.128f, wide = WellWater.LipFar, high = WellWater.LipHigh;
        s.Lathe(Oak, V(0f, -high, 0f), Vector3.up, staves, H(0f, 0f), H(low, 0f), H(wide, 2f * high), H(wide - 0.018f, 2f * high), H(low - 0.016f, 0.02f), H(0f, 0.02f));
        foreach (float y in new[] { -0.09f, 0.085f }) s.Lathe(Rust, V(0f, y - 0.012f, 0f), Vector3.up, staves, H(Mathf.Lerp(low, wide, (y + high) / (2f * high)) + 0.001f, 0f), H(Mathf.Lerp(low, wide, (y + high) / (2f * high)) + 0.006f, 0.002f), H(Mathf.Lerp(low, wide, (y + high) / (2f * high)) + 0.008f, 0.024f), H(Mathf.Lerp(low, wide, (y + high) / (2f * high)) + 0.002f, 0.026f));
        Lean.Cord(s, Ironwork.Iron, Enumerable.Range(0, 9).Select(i => i * Mathf.PI / 8f).Select(a => V(0.168f * Mathf.Cos(a), 0.105f + (WellWater.TiedAt - 0.105f) * Mathf.Sin(a), 0f)).ToArray(), _ => 0.006f, 4);
        model.Part("Pail", null, Vector3.zero, s);
        s = new Sculpt();
        s.Lathe(Water, Vector3.zero, Vector3.up, staves, H(0.134f, 0f), H(0f, 0.001f));
        model.Part(PailWater, null, Vector3.zero, s);
        return model.Save();
    }

    // One metre along z, made as long as it has to be.
    static GameObject StreamModel()
    {
        var s = new Sculpt();
        Lean.Cord(s, Wet, new[] { Vector3.zero, V(0.004f, 0.05f, 0.3f), V(-0.003f, 0.045f, 0.65f), V(0f, 0f, 1f) }, t => Mathf.Lerp(0.02f, 0.012f, t), 5);
        return One(Stream, s);
    }

    // Lies along z, from the bed over the floor.
    static GameObject LashModel()
    {
        var s = new Sculpt();
        Vector3[] path = { V(0f, 0.06f, -0.12f), V(0.03f, 0.035f, 0.12f), V(-0.05f, 0.03f, 0.36f), V(0.04f, 0.028f, 0.62f), V(-0.03f, 0.02f, 0.84f), V(0.02f, 0.012f, 1.02f) };
        Lean.Cord(s, Bark.Times(0.8f), path, t => 0.06f * Mathf.Pow(1f - t, 0.65f), 5);
        Lean.Cord(s, Bark.Times(0.8f), new[] { path[2], V(-0.17f, 0.02f, 0.5f), V(-0.24f, 0.01f, 0.68f) }, t => 0.022f * (1f - t), 3);
        Lean.Cord(s, Bark.Times(0.8f), new[] { path[3], V(0.15f, 0.018f, 0.72f), V(0.2f, 0.01f, 0.86f) }, t => 0.018f * (1f - t), 3);
        return One(Lash, s);
    }

    // For the end: it did not get water for a long time, and says so. Around the same root.
    static GameObject FlowersModel()
    {
        var s = new Sculpt();
        foreach ((float x, float z, float high) in new[] { (-0.12f, 0.1f, 0.16f), (0.14f, 0.25f, 0.21f), (-0.16f, 0.42f, 0.12f), (0.1f, 0.55f, 0.15f), (0.02f, -0.1f, 0.24f) })
        {
            Vector3 top = V(x * 1.25f, high, z);
            Lean.Cord(s, Sap, new[] { V(x * 0.5f, 0.02f, z), V(x, high * 0.5f, z + 0.01f), top }, t => 0.005f, 3);
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 72f + x * 300f, 0f);
                foreach (float face in Sides) Flat(s, Petal.Times(face > 0f ? 1f : 0.6f), Vector3.up * face, top, top + turn * V(0.02f, 0.012f, 0.026f), top + turn * V(0f, 0.022f, 0.052f), top + turn * V(-0.02f, 0.012f, 0.026f));
            }
            s.Lathe(Heart, top, Vector3.up, 5, H(0.009f, 0f), H(0f, 0.012f));
        }
        return One(Flowers, s);
    }
}
