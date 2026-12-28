using System.Linq;
using UnityEngine;
using static Stonework;

// Robes, candles, the basin and what hangs from the vault in the witch room, with their solids. Origin on the floor in the middle of the back, the front looks along +z.
public static class RitualThings
{
    public const string CenserName = "Ritual censer", ChimesName = "Ritual chimes", LoneName = "Ritual lone robe", TorchName = "Stair torch";
    const string ClusterName = "Ritual candles", BasinName = "Ritual basin", HookName = "Ritual empty hook";
    static string RobeName(int which) => $"Ritual robe {which}";

    static readonly Paint Slab = Weathered("#2b292d", "#111014", 0.4f), Iron = Paint.Of("#1b191a", 0.3f, 0.5f).With(Pattern.Metal, "#26140d", 4f), Bone = Paint.Of("#8b8067", 0.25f).With(Pattern.Stone, "#4a3f2c", 3f),
        Blood = Paint.Of("#1f0304", 0.95f), Dried = Paint.Of("#2a0a08", 0.25f), Hemp = Paint.Of("#4b3f2b", 0.04f), Dark = Paint.Of("#040303", 0f), Ember = Paint.Of("#ff5a1c", 0.2f, 0f, 1.6f);
    // Tall and colour; the hooks hang as high as the robes are.
    static readonly (float tall, Paint cloth)[] Robes =
    {
        (1f, Paint.Of("#1a171c", 0.03f).With(Pattern.Cloth, "#09080a", 1.2f)), (0.93f, Paint.Of("#261012", 0.03f).With(Pattern.Cloth, "#0e0506", 1.2f)), (1.06f, Paint.Of("#1f1c17", 0.03f).With(Pattern.Cloth, "#0b0a08", 1.2f)),
    };
    // How far below the vault the lowest ones hang.
    const float HookHigh = 1.9f, ChimesDrop = 1.9f, CenserDrop = 1.35f;

    static RoomPlan.Piece Piece(string model, Vector3 at, float turn, RoomPlan.Box[] solid)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = solid.Select(b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, V(0f, turn, 0f))).ToArray(),
        };
    }

    static RoomPlan.Box Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0));
    static readonly RoomPlan.Box[] Nothing = new RoomPlan.Box[0];

    // ---- What the room asks for

    // The origin is the middle.
    public static RoomPlan.Piece Cluster(Vector3 at, float turn) => Piece(ClusterName, at, turn, new[] { Solid("Candles", -0.2f, 0.2f, 0f, 0.3f, -0.2f, 0.2f) });

    // The origin is the middle.
    public static RoomPlan.Piece Basin(Vector3 at, float turn) => Piece(BasinName, at, turn, new[] { Solid("Basin", -0.4f, 0.4f, 0f, 0.93f, -0.4f, 0.4f) });

    // Hangs on its hook with the face to the wall: 0.6 wide, 0.5 deep.
    public static RoomPlan.Piece Robe(int which, Vector3 at, float turn) => Piece(RobeName(which), at, turn, new[] { Solid("Robe", -0.2f, 0.2f, 0f, 1.7f, 0.06f, 0.42f) });
    // No hook holds it and nothing stops it. The origin is below the middle of it.
    public static RoomPlan.Piece LoneRobe(Vector3 at, float turn) => Piece(LoneName, at, turn, Nothing);
    public static RoomPlan.Piece EmptyHook(Vector3 at, float turn) => Piece(HookName, at, turn, Nothing);

    // The origin of both is where they hang.
    public static RoomPlan.Piece Chimes(Vector3 at, float turn) => Piece(ChimesName, at, turn, Nothing);
    public static RoomPlan.Piece Censer(Vector3 at, float turn) => Piece(CenserName, at, turn, Nothing);

    public static GameObject[] All() => new[] { ClusterModel(), BasinModel(), RobeModel(0), RobeModel(1), RobeModel(2), LoneModel(), HookModel(), ChimesModel(), CenserModel(), TorchModel() };

    // Flat against the wall, 0.17 deep: who walks along the wall of the stair never has it in the eyes. The origin is on the wall, the flame ends 0.55 above it.
    static GameObject TorchModel()
    {
        Seed(431);
        var model = new Model(TorchName);
        var s = new Sculpt();
        Vector3 foot = V(0f, -0.3f, 0.07f), top = V(0f, 0.2f, 0.1f), along = (top - foot).normalized;
        s.Tube(Hemp.Times(0.55f), new[] { foot, Vector3.Lerp(foot, top, 0.5f), top }, t => 0.017f + 0.008f * t, 9);
        foreach (float t in new[] { 0.25f, 0.72f })
        {
            Vector3 ring = Vector3.Lerp(foot, top, t);
            s.Tube(Iron, new[] { V(-0.05f, ring.y, 0f), V(-0.042f, ring.y, ring.z), V(0f, ring.y, ring.z + 0.036f), V(0.042f, ring.y, ring.z), V(0.05f, ring.y, 0f) }, _ => 0.008f, 7);
        }
        s.Lathe(Iron, top, along, 12, H(0.026f, -0.05f), H(0.042f, -0.02f), H(0.05f, 0.03f), H(0.044f, 0.032f), H(0f, 0.02f));
        s.Lathe(Dark, top, along, 10, H(0.04f, 0.02f), H(0.046f, 0.05f), H(0.036f, 0.085f), H(0f, 0.1f));
        model.Part("Holder", null, Vector3.zero, s);
        model.Part("Candle", null, top + along * 0.06f, Shared.Flame((0f, 0f, 0.27f, 0.045f, 0.01f), (0.022f, 0.008f, 0.17f, 0.028f, 0.012f), (-0.02f, 0f, 0.19f, 0.03f, -0.01f)));
        return model.Save();
    }

    // ---- Candles

    static GameObject ClusterModel()
    {
        Seed(43);
        var model = new Model(ClusterName);
        var s = new Sculpt();
        var fire = new Sculpt();
        s.Lathe(WitchParts.Tallow.Times(0.7f), Vector3.zero, Vector3.up, 14, H(0.29f, 0f), H(0.25f, 0.012f), H(0.12f, 0.024f), H(0f, 0.026f));
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, r = 0.055f * Mathf.Sqrt(i + 1.4f);
            WitchParts.Stick(s, fire, V(Mathf.Cos(a) * r, 0.008f, Mathf.Sin(a) * r), Mathf.Lerp(0.26f, 0.05f, r / 0.24f) * R(0.6f, 1.2f), R(0.015f, 0.032f));
        }
        Vector3 wick = WitchParts.Stub(s, V(-0.03f, 0.01f, -0.02f), 0.32f, 0.032f);
        model.Part("Wax", null, Vector3.zero, s);
        WitchParts.Flames(model, fire);
        WitchParts.Lick(model, wick);
        return model.Save();
    }

    // ---- The basin

    static GameObject BasinModel()
    {
        Seed(59);
        var model = new Model(BasinName);
        var s = new Sculpt();
        var fire = new Sculpt();
        s.Lathe(Slab.Times(0.8f), Vector3.zero, Vector3.up, 8, H(0.36f, 0f), H(0.36f, 0.09f), H(0.28f, 0.14f), H(0.17f, 0.2f), H(0.15f, 0.56f), H(0.2f, 0.64f));
        s.Lathe(Slab, Vector3.zero, Vector3.up, 20, H(0.18f, 0.62f), H(0.34f, 0.7f), H(0.44f, 0.8f), H(0.46f, 0.9f), H(0.45f, 0.93f), H(0.4f, 0.935f), H(0.38f, 0.92f), H(0.36f, 0.84f));
        // Full to where the stone is worn by hands.
        s.Lathe(Blood, Vector3.zero, Vector3.up, 24, H(0.385f, 0.878f), H(0.36f, 0.881f), H(0f, 0.881f));
        for (int i = 0; i < 13; i++)
        {
            float a = i * 2.399f, along = R(0.12f, 0.5f);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Lean.Cord(s, i % 3 == 0 ? Blood : Dried, new[] { way * 0.42f + Vector3.up * 0.937f, way * 0.462f + Vector3.up * 0.915f, way * 0.448f + Vector3.up * 0.8f, way * Mathf.Lerp(0.42f, 0.2f, along * 1.6f) + Vector3.up * (0.8f - along * 0.3f) }, t => Mathf.Lerp(0.011f, 0.005f, t), 5);
        }
        // A ladle, and something with a chain that hangs over the edge into it.
        Lean.Cord(s, Iron, 0.007f, 6, V(-0.1f, 0.87f, 0.05f), V(-0.3f, 0.96f, 0.16f), V(-0.55f, 1.05f, 0.3f));
        Ironwork.Chain(s, Iron, V(0.3f, 0.945f, 0.27f), V(0.33f, 0.62f, 0.31f), 0.016f, 0.003f);
        Ironwork.Chain(s, Iron, V(0.3f, 0.945f, 0.27f), V(0.2f, 0.875f, 0.17f), 0.016f, 0.003f);
        s.Lathe(Bone, V(0.33f, 0.6f, 0.31f), Vector3.down, 7, H(0.004f, -0.01f), H(0.011f, 0f), H(0.009f, 0.03f), H(0f, 0.055f));
        for (int i = 0; i < 5; i++) { Vector3 way = Quaternion.Euler(0f, 150f + i * 17f, 0f) * Vector3.forward; WitchParts.Stick(s, fire, way * 0.425f + Vector3.up * 0.93f, R(0.05f, 0.17f), R(0.014f, 0.024f)); }
        Vector3 wick = WitchParts.Stub(s, V(-0.42f, 0.93f, -0.06f), 0.17f, 0.026f);
        model.Part("Basin", null, Vector3.zero, s);
        WitchParts.Flames(model, fire);
        WitchParts.Lick(model, wick);
        return model.Save();
    }

    // ---- The robes

    // From the hem to the top of the hood: high, half as wide, half as deep, and how far it bows to the wall.
    static readonly (float high, float wide, float deep, float bows)[] Shape =
    {
        (0.24f, 0.285f, 0.2f, 0f), (0.6f, 0.255f, 0.18f, 0f), (1f, 0.222f, 0.155f, 0f), (1.22f, 0.232f, 0.155f, 0.005f), (1.4f, 0.236f, 0.135f, 0.015f), (1.49f, 0.18f, 0.12f, 0.03f), (1.54f, 0.112f, 0.112f, 0.045f), (1.62f, 0.12f, 0.13f, 0.07f), (1.71f, 0.118f, 0.133f, 0.08f), (1.79f, 0.082f, 0.105f, 0.07f), (1.85f, 0.012f, 0.03f, 0.05f),
    };

    static (float high, float wide, float deep, float bows) ShapeAt(float r)
    {
        float x = Mathf.Clamp01(r) * (Shape.Length - 1);
        int i = Mathf.Min((int)x, Shape.Length - 2);
        (float high, float wide, float deep, float bows) a = Shape[i], b = Shape[i + 1];
        float t = x - i;
        return (Mathf.Lerp(a.high, b.high, t), Mathf.Lerp(a.wide, b.wide, t), Mathf.Lerp(a.deep, b.deep, t), Mathf.Lerp(a.bows, b.bows, t));
    }

    // Around the origin, face to -z. It hangs as if somebody is in it, and nobody is.
    static void Cloth(Sculpt s, Paint paint, float seed)
    {
        float Fold(float r, float a) => (Mathf.Sin(a * 9f + seed) * 0.6f + Mathf.Sin(a * 5f + seed * 2.3f + r * 2f) * 0.4f) * Mathf.Clamp01(1.05f - r * 1.7f);
        Vector3 At(float r, float c)
        {
            float a = c * 2f * Mathf.PI, fold = 0.024f * Fold(r, a);
            (float high, float wide, float deep, float bows) = ShapeAt(r);
            // The hem is torn.
            float torn = 0.05f * Mathf.Abs(Mathf.Sin(a * 7f + seed * 3f)) * Mathf.Clamp01(1f - r * 9f);
            return V(Mathf.Cos(a) * (wide + fold), high + torn, Mathf.Sin(a) * (deep + fold) - bows);
        }
        HallFurniture.Soft(s, paint, 23, 61, At, (r, c) => (0.75f + 0.5f * Fold(r, c * 2f * Mathf.PI)) * Mathf.Lerp(0.7f, 1f, r));
        // Dark inside, for whoever lies on the floor.
        s.Lathe(Dark, V(0f, 0.33f, 0f), Vector3.down, 12, H(0.17f, 0f), H(0f, 0.002f));
        foreach (float side in Sides)
        {
            Vector3 end = V(side * 0.275f, 0.84f, -0.055f);
            Lean.Cord(s, paint.Times(0.85f), Ironwork.Curve(7, t => Vector3.Lerp(Vector3.Lerp(V(side * 0.18f, 1.41f, -0.015f), V(side * 0.31f, 1.16f, -0.01f), t), Vector3.Lerp(V(side * 0.31f, 1.16f, -0.01f), end, t), t)), t => Mathf.Lerp(0.062f, 0.082f, t) + 0.006f * Mathf.Sin(t * 19f + seed), 10);
            s.Lathe(Dark, end + V(0f, 0.008f, 0f), Vector3.down, 10, H(0.079f, 0f), H(0f, 0.002f));
        }
        // The hood is open at the wall, and there is nothing in it.
        float turn = 12f;
        Quaternion bowed = Quaternion.Euler(-turn, 0f, 0f);
        Vector3 heart = V(0f, 1.635f, -0.212f);
        Flat(s, Dark, Vector3.back, Enumerable.Range(0, 14).Select(i => heart + bowed * V(Mathf.Cos(i * Mathf.PI / 7f) * 0.082f, Mathf.Sin(i * Mathf.PI / 7f) * 0.108f, 0f)).ToArray());
        Ironwork.Ring(s, paint.Times(1.15f), heart + V(0f, 0f, 0.012f), bowed * Vector3.back, Vector3.up, 0.112f, 0.088f, 0.017f, 18, 6);
        // A rope around the waist, with knots that say how long somebody is here.
        Ironwork.Ring(s, Hemp, V(0f, 1.03f, 0f), Vector3.up, Vector3.right, 0.232f, 0.166f, 0.012f, 26, 6);
        Vector3 knot = V(0.09f, 1.02f, 0.168f);
        s.Lathe(Hemp, knot, Vector3.forward, 7, H(0.024f, -0.01f), H(0.026f, 0.012f), H(0f, 0.026f));
        foreach (float side in Sides)
        {
            Vector3 down = V(side * 0.02f, -0.36f - side * 0.06f, 0.035f);
            Lean.Cord(s, Hemp, 0.009f, 5, knot, knot + down * 0.5f + V(0f, 0f, 0.01f), knot + down);
            for (int k = 1; k <= 3; k++) s.Lathe(Hemp, knot + down * (k * 0.27f) + V(0f, 0.015f, 0.008f), Vector3.down, 6, H(0f, 0f), H(0.016f, 0.012f), H(0f, 0.028f));
        }
    }

    static void Bent(Sculpt s, float high)
    {
        s.Box(Iron, V(0f, high, 0.012f), V(0.03f, 0.07f, 0.01f), 0.004f, null, 1);
        foreach (float y in Sides) Ironwork.Rivet(s, Iron, V(0f, high + y * 0.045f, 0.02f), Vector3.forward, 0.009f);
        Lean.Cord(s, Iron, 0.009f, 6, V(0f, high, 0.018f), V(0f, high - 0.035f, 0.09f), V(0f, high - 0.04f, 0.17f), V(0f, high, 0.215f), V(0f, high + 0.04f, 0.205f));
    }

    static GameObject RobeModel(int which)
    {
        var model = new Model(RobeName(which));
        (float tall, Paint cloth) = Robes[which];
        var s = new Sculpt();
        Cloth(s, cloth, which * 1.7f + 0.4f);
        s.Move(0, V(0f, 0f, RitualRoom.RobeAt), Quaternion.Euler(0f, which * 3f - 2f, 0f), tall);
        Bent(s, HookHigh * tall);
        Lean.Cord(s, Hemp, 0.006f, 4, V(-0.02f, 1.83f * tall, RitualRoom.RobeAt - 0.055f), V(0f, HookHigh * tall - 0.028f, 0.17f), V(0.02f, 1.83f * tall, RitualRoom.RobeAt - 0.055f));
        model.Part("Robe", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject LoneModel()
    {
        var model = new Model(LoneName);
        var s = new Sculpt();
        Cloth(s, Robes[0].cloth, 5.1f);
        model.Part("Robe", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject HookModel()
    {
        var model = new Model(HookName);
        var s = new Sculpt();
        Bent(s, HookHigh);
        model.Part("Hook", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- What hangs

    public static void Knuckle(Sculpt s, Paint paint, Vector3 from, Vector3 to, float thick)
    {
        float along = (to - from).magnitude;
        s.Lathe(paint, from, to - from, 8, H(0f, 0f), H(thick * 1.5f, along * 0.03f), H(thick * 1.7f, along * 0.09f), H(thick * 0.95f, along * 0.2f), H(thick * 0.8f, along * 0.5f), H(thick, along * 0.8f), H(thick * 1.8f, along * 0.91f), H(thick * 1.4f, along * 0.97f), H(0f, along));
    }

    // Finger bones and longer ones on cords, below a ring.
    static GameObject ChimesModel()
    {
        Seed(67);
        var model = new Model(ChimesName);
        var s = new Sculpt();
        Vector3 ring = V(0f, -0.22f - ChimesDrop, 0f), knotted = V(0f, 0.03f - ChimesDrop, 0f);
        Lean.Cord(s, Hemp, 0.006f, 4, V(0f, 0.05f, 0f), knotted);
        Ironwork.Hoop(s, Iron, ring, Vector3.up, 0.15f, 0.008f, 20, 5);
        for (int i = 0; i < 3; i++) Lean.Cord(s, Hemp, 0.004f, 3, knotted, ring + Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 0f, 0.15f));
        for (int i = 0; i < 9; i++)
        {
            Vector3 at = ring + (i == 8 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * V(0f, 0f, 0.15f));
            float high = R(-0.28f, -0.1f), along = i == 8 ? 0.34f : R(0.09f, 0.26f);
            Vector3 knot = at + V(R(-0.01f, 0.01f), high, R(-0.01f, 0.01f));
            Lean.Cord(s, Hemp, 0.0028f, 3, at, knot);
            Knuckle(s, Bone.Times(R(0.7f, 1.1f)), knot, knot + V(R(-0.015f, 0.015f), -along, R(-0.015f, 0.015f)), along * 0.055f + 0.002f);
        }
        model.Part("Chimes", null, Vector3.zero, s);
        return model.Save();
    }

    // An iron pot with holes, and coal in it that never went out. High enough to walk below.
    static GameObject CenserModel()
    {
        var model = new Model(CenserName);
        var s = new Sculpt();
        Vector3 pot = V(0f, -1.62f - CenserDrop, 0f), eye = V(0f, -1.2f - CenserDrop, 0f);
        Ironwork.Chain(s, Iron, V(0f, 0.05f, 0f), eye + V(0f, 0.02f, 0f), 0.045f, 0.006f);
        Ironwork.Hoop(s, Iron, eye, Vector3.up, 0.03f, 0.006f, 12, 5);
        s.Lathe(Iron, pot, Vector3.up, 12, H(0f, -0.13f), H(0.05f, -0.12f), H(0.12f, -0.06f), H(0.14f, 0.02f), H(0.135f, 0.05f), H(0.12f, 0.05f), H(0.1f, -0.03f), H(0f, -0.05f));
        s.Lathe(Iron, pot, Vector3.up, 12, H(0.13f, 0.12f), H(0.12f, 0.16f), H(0.06f, 0.21f), H(0.02f, 0.23f), H(0.028f, 0.26f), H(0f, 0.28f));
        s.Lathe(Ember, pot, Vector3.up, 9, H(0.1f, -0.03f), H(0.07f, 0.01f), H(0f, 0.02f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
            Ironwork.Chain(s, Iron, eye + way * 0.03f, pot + way * 0.137f + Vector3.up * 0.05f, 0.016f, 0.003f);
            s.Beam(Iron, pot + way * 0.132f + Vector3.up * 0.04f, pot + way * 0.128f + Vector3.up * 0.13f, 0.01f, 0.006f);
        }
        model.Part("Censer", null, Vector3.zero, s);
        return model.Save();
    }
}
