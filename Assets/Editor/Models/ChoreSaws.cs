using System.Linq;
using UnityEngine;
using static Joinery;
using static Stonework;

// What is before the front door in the great hall: a chain in a knot, and a beam with a saw for two. Places are those of the door: the floor in its middle, z into the hall.
public static class ChoreSaws
{
    public const string Link = "Chore chain link", Ring = "Chore chain ring", Upper = "Chore beam upper", Lower = "Chore beam lower", BeamKerf = "Chore beam kerf", BeamFeet = "Chore beam feet", LongSaw = "Chore two man saw", Chip = "Chore sawdust", CoatStand = "Chore coat stand";

    // Of the chain: the two rings, the knot, and where the doors meet.
    public static readonly Vector3 ChainA = V(-1.95f, 1.62f, 0.5f), ChainB = V(0.32f, 1.55f, 0.5f), Knot = V(-0.82f, 1.4f, 0.53f), Crack = V(0f, 1.35f, 0.08f);
    public const float LinkHalf = 0.082f, LinkThick = 0.0125f;

    // The beam: on the floor before the door, against the door, half as thick, and how far from the floor it is sawn.
    public static readonly Vector3 BeamFoot = V(1.25f, 0f, 2.05f), BeamHead = V(1.25f, 1.85f, 0.52f);
    public const float BeamHalf = 0.085f, SawnAt = 0.47f;
    public static Vector3 BeamWay => (BeamHead - BeamFoot).normalized;
    public static Vector3 BeamCut => Vector3.Lerp(BeamFoot, BeamHead, SawnAt);
    public static Quaternion BeamTurn => Quaternion.LookRotation(BeamWay, Vector3.up);
    static float Below => (BeamHead - BeamFoot).magnitude * SawnAt;
    static float Above => (BeamHead - BeamFoot).magnitude * (1f - SawnAt);
    public const float SawHalf = 0.72f;

    static readonly Paint Iron = Paint.Of("#2a2624", 0.3f, 0.5f).With(Pattern.Metal, "#3a1f12", 4f), Shiny = Paint.Of("#8b8a86", 0.55f, 0.65f), Blade = Paint.Of("#6a6863", 0.45f, 0.6f).With(Pattern.Metal, "#3b2417", 5f), Oak = Paint.Of("#4d3826", 0.1f).With(Pattern.Wood, "#1d120a", 1.2f), Fresh = Paint.Of("#a07c4e", 0.08f).With(Pattern.Wood, "#6e4e2c", 3f), Grip = Paint.Of("#6b4a2e", 0.35f).With(Pattern.Wood, "#2f1c0e", 2f), Dark = Paint.Of("#060505", 0.02f), Dust = Paint.Of("#b08d5c", 0.03f), Coat = Paint.Of("#24211f", 0.05f).With(Pattern.Cloth, "#0e0c0b", 1.5f), Felt = Paint.Of("#161413", 0.16f);

    public static GameObject[] All() => new[] { LinkModel(), RingModel(), Half(Upper, 0f, Above, 1401), Half(Lower, -Below, 0f, 1402), BeamKerfModel(), FeetModel(), LongSawModel(), ChipModel(), CoatModel() };

    // Along z, flat in xz.
    static GameObject LinkModel()
    {
        var model = new Model(Link);
        var s = new Sculpt();
        Ironwork.Ring(s, Iron, Vector3.zero, Vector3.up, Vector3.forward, LinkHalf, LinkHalf * 0.56f, LinkThick, 8, 4);
        model.Part("Link", null, Vector3.zero, s);
        return model.Save();
    }

    // Plate, eye and four bolts. Origin where the chain hangs.
    static GameObject RingModel()
    {
        Seed(1403);
        var model = new Model(Ring);
        var s = new Sculpt();
        var f = new WallFace(V(0f, 0f, -0.075f), Vector3.right, Vector3.forward);
        Block(s, Iron, f, -0.085f, 0.085f, -0.085f, 0.085f, -0.05f, 0.014f, 0.006f);
        foreach (float x in Sides) foreach (float y in Sides) Ironwork.Rivet(s, Iron.Times(1.5f), f.At(x * 0.06f, y * 0.06f, 0.014f), Vector3.forward, 0.014f);
        Ironwork.Ring(s, Iron.Times(1.2f), V(0f, 0f, -0.02f), Vector3.right, Vector3.forward, 0.05f, 0.036f, 0.013f, 16, 7);
        model.Part("Ring", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.7f + 0.5f * Field(at, 0.07f, 1404)));
        return model.Save();
    }

    // Half of the beam, along z, sawn at the origin. Its y is up from the wood.
    static GameObject Half(string name, float from, float to, int seed)
    {
        Seed(seed);
        var model = new Model(name);
        var s = new Sculpt();
        const float b = BeamHalf;
        float middle = (from + to) / 2f;
        s.Box(Oak, V(0f, 0f, middle), V(b, b, (to - from) / 2f), 0.012f, null, 2);
        // Fresh wood where it is sawn, with its rings.
        float side = from == 0f ? -1f : 1f;
        var end = new WallFace(V(0f, 0f, side * 0.0012f), Vector3.right, V(0f, 0f, side));
        Flat(s, Fresh, end, -b + 0.006f, b - 0.006f, -b + 0.006f, b - 0.006f);
        for (int i = 1; i < 5; i++) for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f, c = (k + 1) * Mathf.PI / 6f, far = i * 0.0165f; Lean.Stroke(s, Fresh.Times(0.6f), end.At(0.01f + Mathf.Cos(a) * far, Mathf.Sin(a) * far, 0.0006f), end.At(0.01f + Mathf.Cos(c) * far, Mathf.Sin(c) * far, 0.0006f), V(0f, 0f, side), 0.0012f); }
        // Splits along the grain and adze marks.
        for (int i = 0; i < 14; i++)
        {
            float z = R(from + 0.1f, to - 0.35f), x = R(-b * 0.8f, b * 0.8f);
            Lean.Stroke(s, Dark, V(x, b + 0.0008f, z), V(x + R(-0.01f, 0.01f), b + 0.0008f, z + R(0.1f, 0.3f)), Vector3.up, 0.0016f);
            foreach (float w in Sides) if (i % 2 == 0) Lean.Stroke(s, Dark, V(w * (b + 0.0008f), x, z), V(w * (b + 0.0008f), x + R(-0.01f, 0.01f), z + R(0.1f, 0.25f)), V(w, 0f, 0f), 0.0014f);
        }
        float band = from == 0f ? to - 0.2f : from + 0.25f;
        foreach (float z in new[] { band - 0.04f, band + 0.04f }) s.Box(Iron, V(0f, 0f, z), V(b + 0.006f, b + 0.006f, 0.02f), 0.004f, null, 1);
        foreach (float x in Sides) Ironwork.Rivet(s, Iron.Times(1.4f), V(x * 0.045f, b + 0.006f, band), Vector3.up, 0.014f);
        model.Part("Half", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Mathf.Abs(at.z) < 0.002f ? color : Filth.Dull(color, 0.95f, 0.6f + 0.6f * Field(at, 0.22f, 1406)));
        return model.Save();
    }

    static GameObject BeamKerfModel()
    {
        var model = new Model(BeamKerf);
        var s = new Sculpt();
        s.Box(Dark, V(0f, -BeamHalf, 0f), V(BeamHalf + 0.0015f, BeamHalf + 0.001f, 0.0035f), 0.0004f, null, 1);
        foreach (float side in Sides) s.Box(Fresh, V(0f, -BeamHalf, side * 0.006f), V(BeamHalf + 0.001f, BeamHalf + 0.0006f, 0.003f), 0.0004f, null, 1);
        model.Part("Kerf", null, Vector3.zero, s);
        return model.Save();
    }

    // What it stands against: a block spiked to the floor and a plank on the door. In the places of the door.
    static GameObject FeetModel()
    {
        Seed(1407);
        var model = new Model(BeamFeet);
        var s = new Sculpt();
        Vector3 foot = BeamFoot, head = BeamHead;
        s.Box(Oak.Times(0.8f), foot + V(0f, 0.07f, 0.17f), V(0.2f, 0.07f, 0.075f), 0.012f);
        foreach (float x in Sides) Ironwork.Rivet(s, Iron.Times(1.4f), foot + V(x * 0.14f, 0.14f, 0.17f), Vector3.up, 0.02f);
        s.Box(Oak.Times(0.85f), head + V(0f, 0.02f, -0.085f), V(0.34f, 0.12f, 0.035f), 0.01f);
        s.Box(Oak.Times(0.7f), head + V(0f, 0.115f, -0.01f), V(0.15f, 0.03f, 0.06f), 0.01f);
        foreach (float x in Sides) foreach (float y in Sides) Ironwork.Rivet(s, Iron.Times(1.4f), head + V(x * 0.28f, 0.02f + y * 0.07f, -0.05f), Vector3.forward, 0.016f);
        model.Part("Feet", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.6f + 0.6f * Field(at, 0.2f, 1408)));
        return model.Save();
    }

    // Along x, its teeth down on y 0 and a grip at both ends.
    static GameObject LongSawModel()
    {
        Seed(1409);
        var model = new Model(LongSaw);
        var s = new Sculpt();
        const int pieces = 30;
        float Back(float x) => 0.085f + 0.055f * (1f - x * x / (SawHalf * SawHalf));
        for (int i = 0; i < pieces; i++)
        {
            float a = Mathf.Lerp(-SawHalf, SawHalf, i / (float)pieces), b = Mathf.Lerp(-SawHalf, SawHalf, (i + 1f) / pieces);
            foreach (float z in Sides) Flat(s, Blade.Times(0.8f + 0.35f * Field(V(a, 0f, 0f), 0.12f, 1410)), V(0f, 0f, z), V(a, 0f, z * 0.0014f), V(b, 0f, z * 0.0014f), V(b, Back(b), z * 0.0014f), V(a, Back(a), z * 0.0014f));
            Flat(s, Blade, Vector3.up, V(a, Back(a), -0.0014f), V(b, Back(b), -0.0014f), V(b, Back(b), 0.0014f), V(a, Back(a), 0.0014f));
            // Two teeth and a gap, as on every saw of this kind.
            for (int k = 0; k < 2; k++) { float x = Mathf.Lerp(a, b, 0.2f + 0.35f * k); s.Prism(Shiny, V(x, 0.001f, 0f), H(0.0085f, 0.0014f), V(x, -0.017f, 0f), H(0.0006f, 0.001f)); }
        }
        foreach (float x in Sides)
        {
            s.Box(Iron.Times(1.3f), V(x * (SawHalf + 0.012f), 0.06f, 0f), V(0.022f, 0.02f, 0.006f), 0.003f);
            Lean.Cord(s, Grip, new[] { V(x * 0.76f, -0.02f, 0f), V(x * 0.76f, -0.012f, 0f), V(x * 0.76f, 0.05f, 0f), V(x * 0.76f, 0.13f, 0f), V(x * 0.76f, 0.2f, 0f), V(x * 0.76f, 0.212f, 0f) }, t => new[] { 0f, 0.017f, 0.0165f, 0.0175f, 0.017f, 0f }[Mathf.RoundToInt(t * 5f)], 10);
        }
        model.Part("Saw", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject ChipModel()
    {
        var model = new Model(Chip);
        var s = new Sculpt();
        s.Prism(Dust, V(0f, 0f, -0.006f), H(0.003f, 0.0012f), V(0f, 0f, 0.006f), H(0.002f, 0.001f), Quaternion.identity);
        model.Part("Chip", null, Vector3.zero, s);
        return model.Save();
    }

    // A long coat and a tall hat, on a stand. It is not always where it was.
    static GameObject CoatModel()
    {
        Seed(1411);
        var model = new Model(CoatStand);
        var s = new Sculpt();
        foreach (float a in new[] { 0.4f, 2.5f, 4.6f }) Lean.Cord(s, Grip.Times(0.6f), new[] { V(0f, 0.16f, 0f), V(Mathf.Sin(a) * 0.12f, 0.1f, Mathf.Cos(a) * 0.12f), V(Mathf.Sin(a) * 0.26f, 0.012f, Mathf.Cos(a) * 0.26f) }, t => 0.017f, 7);
        s.Lathe(Grip.Times(0.6f), Vector3.zero, Vector3.up, 10, H(0f, 0.1f), H(0.024f, 0.1f), H(0.02f, 0.9f), H(0.022f, 1.78f), H(0f, 1.8f));
        Lean.Cord(s, Grip.Times(0.6f), 0.013f, 7, V(-0.2f, 1.45f, 0f), V(-0.08f, 1.52f, 0f), V(0.08f, 1.52f, 0f), V(0.2f, 1.45f, 0f));
        (float wide, float deep, float high)[] rows = { (0.055f, 0.055f, 1.62f), (0.085f, 0.075f, 1.56f), (0.17f, 0.09f, 1.5f), (0.23f, 0.115f, 1.42f), (0.235f, 0.13f, 1.25f), (0.215f, 0.125f, 1.05f), (0.24f, 0.15f, 0.8f), (0.275f, 0.18f, 0.5f), (0.3f, 0.2f, 0.27f) };
        HallFurniture.Soft(s, Coat, 34, 49, (t, c) =>
        {
            float row = Mathf.Clamp01(t) * (rows.Length - 1), a = -c * 2f * Mathf.PI, fold = 1f + 0.09f * t * Mathf.Sin(a * 8f + 1f);
            int i = Mathf.Min((int)row, rows.Length - 2);
            (float w0, float d0, float y0) = rows[i];
            (float w1, float d1, float y1) = rows[i + 1];
            float k = Mathf.SmoothStep(0f, 1f, row - i);
            return V(Mathf.Cos(a) * Mathf.Lerp(w0, w1, k) * fold, Mathf.Lerp(y0, y1, row - i), Mathf.Sin(a) * Mathf.Lerp(d0, d1, k) * fold);
        }, (t, c) => 0.85f + 0.2f * Mathf.Sin(-c * 2f * Mathf.PI * 8f + 1f) * t);
        foreach (float side in Sides)
        {
            Lean.Cord(s, Coat.Times(0.9f), new[] { V(side * 0.17f, 1.47f, 0f), V(side * 0.245f, 1.36f, 0.01f), V(side * 0.275f, 1.1f, 0.03f), V(side * 0.285f, 0.82f, 0.05f), V(side * 0.285f, 0.8f, 0.05f) }, t => new[] { 0.05f, 0.062f, 0.055f, 0.05f, 0f }[Mathf.RoundToInt(t * 4f)], 10);
            // Lapels and a line of buttons.
            Flat(s, Coat.Times(1.5f), V(side * 0.3f, 0.2f, 1f), V(side * 0.01f, 1.2f, 0.145f), V(side * 0.1f, 1.38f, 0.128f), V(side * 0.06f, 1.55f, 0.085f), V(side * 0.03f, 1.5f, 0.098f));
        }
        for (int i = 0; i < 4; i++) Lean.Head(s, Ironwork.Brass, V(0.02f, 1.14f - i * 0.12f, 0.136f + 0.006f * i), Vector3.forward, 0.013f, 0.008f, 8);
        s.Lathe(Felt, V(0f, 1.74f, 0f), V(0.05f, 1f, 0.03f), 22, H(0f, 0f), H(0.155f, 0.004f), H(0.16f, 0.012f), H(0.095f, 0.014f), H(0.09f, 0.05f), H(0.1f, 0.2f), H(0.094f, 0.208f), H(0f, 0.206f));
        s.Lathe(Paint.Of("#3a1414", 0.1f), V(0f, 1.74f, 0f), V(0.05f, 1f, 0.03f), 22, H(0.0965f, 0.015f), H(0.0945f, 0.045f));
        model.Part("Stand", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.9f, 0.7f + 0.5f * Field(at, 0.2f, 1412)));
        return model.Save();
    }
}

