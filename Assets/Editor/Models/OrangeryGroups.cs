using System;
using System.Linq;
using UnityEngine;
using static OrangeryGrowth;
using static Stonework;

// Who was here: a tea table where one guest never got up, a bench where somebody potted what is no plant, and baskets from the roof.
public static class OrangeryGroups
{
    public const string TeaName = "Orangery tea table", BenchName = "Orangery potting bench", BasketName = "Orangery hanging basket";
    const float TableHigh = 0.73f, BenchHigh = 0.86f;

    static readonly Paint Iron = Paint.Of("#23302a", 0.3f, 0.5f).With(Pattern.Metal, "#3d2013", 2f), Marble = Paint.Of("#8f8a7a", 0.55f).With(Pattern.Stone, "#565548", 0.9f), China = Paint.Of("#b9b29b", 0.75f), Band = Paint.Of("#39483a", 0.7f), Tea = Paint.Of("#1b0f08", 0.95f), Moss = Paint.Of("#303a18", 0.03f), Straw = Paint.Of("#77643c", 0.08f).With(Pattern.Weave, "#443619", 5f), Ribbon = Paint.Of("#4a1a20", 0.2f), Leather = Paint.Of("#1f150f", 0.35f).With(Pattern.Leather, "#0d0805", 3f),
        Oak = Paint.Of("#4a3a28", 0.1f).With(Pattern.Wood, "#1d150d", 1f), Clay = Paint.Of("#6e4330", 0.1f).With(Pattern.Stone, "#38211a", 1.2f), Soil = Paint.Of("#1d1710", 0.02f), Steel = Paint.Of("#6d6a63", 0.5f, 0.7f).With(Pattern.Metal, "#3a2114", 3f), Zinc = Paint.Of("#565c5a", 0.35f, 0.6f).With(Pattern.Metal, "#2c302e", 2f), Nail = Paint.Of("#b3a583", 0.5f), Tooth = Paint.Of("#bcae88", 0.6f), Pages = Paint.Of("#8a8068", 0.05f);

    public static GameObject[] All() => new[] { TeaModel(), BenchModel(), BasketModel() };

    static RoomPlan.Piece Piece(string model, Vector3 at, float turn, RoomPlan.Box[] solid, params RoomPlan.Loot[] loots)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = Array.ConvertAll(solid, b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, b.Turn + Vector3.up * turn)),
            Loots = Array.ConvertAll(loots, l => l.Moved(at + way * l.At, turn + l.Turn)),
        };
    }

    static readonly Vector3 GuestAt = V(0f, 0f, -0.72f), EmptyAt = V(0.62f, 0f, 0.62f);

    // Its origin is the middle of the table; the guest sits at -z and looks along +z.
    public static RoomPlan.Piece TeaTable(int top, Vector3 at, float turn) => Piece(TeaName, at, turn, new[]
    {
        new RoomPlan.Box("Tea table", V(0f, TableHigh / 2f, 0f), V(0.72f, TableHigh, 0.72f)), new RoomPlan.Box("Guest of ivy", GuestAt + V(0f, 0.68f, 0f), V(0.52f, 1.36f, 0.5f)), new RoomPlan.Box("Garden chair", EmptyAt + V(0f, 0.45f, 0f), V(0.42f, 0.9f, 0.42f), V(0f, 200f, 0f)),
    }, new RoomPlan.Loot(top, StashKind.Open, Size.Small, V(-0.24f, TableHigh + 0.003f, 0.14f), 30f));

    // Against a wall, its front along +z.
    public static RoomPlan.Piece Bench(int top, Vector3 at, float turn) => Piece(BenchName, at, turn, new[] { new RoomPlan.Box("Potting bench", V(0f, BenchHigh / 2f, 0.31f), V(1.9f, BenchHigh, 0.6f)) }, new RoomPlan.Loot(top, StashKind.Open, Size.Small, V(-0.12f, BenchHigh + 0.003f, 0.42f), 10f));

    // Above this place, from the glass down to well above every head.
    public static RoomPlan.Piece Basket(Vector3 floor) => Piece(BasketName, V(floor.x, 3.05f, floor.z), floor.x * 40f, new RoomPlan.Box[0]);

    // ---- Tea for two

    static void Chair(Sculpt s, Vector3 at, float turn)
    {
        int first = s.Count;
        s.Lathe(Iron, V(0f, 0.44f, 0f), Vector3.up, 24, H(0.15f, 0f), H(0.2f, 0f), H(0.21f, 0.01f), H(0.2f, 0.02f), H(0.05f, 0.012f), H(0f, 0.012f));
        foreach (float x in Sides)
            foreach (float z in Sides) Lean.Cord(s, Iron, Smooth(9, V(x * 0.13f, 0.44f, z * 0.13f), V(x * 0.19f, 0.32f, z * 0.19f), V(x * 0.14f, 0.12f, z * 0.14f), V(x * 0.2f, 0.01f, z * 0.2f)), _ => 0.011f, 7);
        Lean.Cord(s, Iron, Smooth(22, V(-0.17f, 0.44f, -0.11f), V(-0.2f, 0.66f, -0.18f), V(-0.17f, 0.86f, -0.23f), V(0f, 0.95f, -0.25f), V(0.17f, 0.86f, -0.23f), V(0.2f, 0.66f, -0.18f), V(0.17f, 0.44f, -0.11f)), _ => 0.012f, 8);
        foreach (float x in Sides) Lean.Cord(s, Iron, Ironwork.Curve(20, t => { float a = t * 7.5f, far = Mathf.Lerp(0.085f, 0.015f, t); return V(x * (0.088f - far * Mathf.Cos(a)), 0.72f + far * Mathf.Sin(a) * 1.3f, -0.2f); }), _ => 0.007f, 6);
        Lean.Cord(s, Iron, 0.007f, 6, V(0f, 0.44f, -0.17f), V(0f, 0.7f, -0.2f), V(0f, 0.95f, -0.25f));
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static readonly (Vector3 a, Vector3 b, float from, float to)[] Limbs =
    {
        (V(0f, 0.5f, -0.02f), V(0f, 0.8f, -0.05f), 0.16f, 0.15f), (V(0f, 0.78f, -0.05f), V(0f, 1.06f, 0f), 0.15f, 0.14f), (V(0f, 1.08f, 0f), V(0.02f, 1.2f, 0.05f), 0.06f, 0.06f), (V(0.02f, 1.2f, 0.04f), V(0.03f, 1.31f, 0.07f), 0.095f, 0.09f),
        (V(-0.17f, 1.04f, 0f), V(-0.25f, 0.8f, 0.12f), 0.06f, 0.05f), (V(-0.25f, 0.8f, 0.12f), V(-0.13f, 0.78f, 0.4f), 0.05f, 0.036f), (V(0.17f, 1.04f, 0f), V(0.25f, 0.8f, 0.1f), 0.06f, 0.05f), (V(0.25f, 0.8f, 0.1f), V(0.16f, 0.79f, 0.38f), 0.05f, 0.036f),
        (V(-0.09f, 0.5f, 0f), V(-0.12f, 0.5f, 0.38f), 0.08f, 0.065f), (V(-0.12f, 0.5f, 0.38f), V(-0.12f, 0.09f, 0.42f), 0.06f, 0.04f), (V(0.09f, 0.5f, 0f), V(0.12f, 0.5f, 0.38f), 0.08f, 0.065f), (V(0.12f, 0.5f, 0.38f), V(0.13f, 0.09f, 0.36f), 0.06f, 0.04f),
    };

    // It grew around him. He is no longer there, and still sits up.
    static void Guest(Sculpt s, Vector3 at)
    {
        float all = Limbs.Sum(l => (l.b - l.a).magnitude * (l.from + l.to));
        foreach ((Vector3 a, Vector3 b, float from, float to) in Limbs)
        {
            Vector3 along = b - a, x = Vector3.Cross(along, Mathf.Abs(along.normalized.y) > 0.8f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(along, x).normalized;
            Lean.Cord(s, Wood.Times(0.6f), new[] { at + a - along * 0.08f, at + a, at + (a + b) / 2f, at + b, at + b + along * 0.08f }, t => t is 0f or 1f ? 0f : Mathf.Lerp(from, to, t) * 0.82f, 9);
            // Stems that wind around it.
            for (int k = 0; k < 2; k++) Lean.Cord(s, Wood, Ironwork.Curve(10, t => { float w = t * 7f + k * 3f, far = Mathf.Lerp(from, to, t) * 0.92f; return at + a + along * t + (x * Mathf.Cos(w) + y * Mathf.Sin(w)) * far; }), _ => 0.007f, 4);
            int leaves = Mathf.RoundToInt(620f * along.magnitude * (from + to) / all);
            for (int i = 0; i < leaves; i++)
            {
                float t = (i + R(0f, 1f)) / leaves, w = R(0f, 2f * Mathf.PI), far = Mathf.Lerp(from, to, t);
                Vector3 way = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                IvyLeaf(s, (R(0f, 1f) < 0.12f ? Dead : Ivy).Times(R(0.6f, 1.3f)), at + a + along * t + way * (far * R(0.92f, 1.12f)), way + V(R(-0.4f, 0.4f), R(-0.1f, 0.4f), R(-0.4f, 0.4f)), Vector3.down + V(R(-0.6f, 0.6f), 0f, R(-0.6f, 0.6f)), Mathf.Lerp(0.034f, 0.056f, far / 0.16f) * R(0.8f, 1.15f));
            }
        }
        // What does not rot: his hat and his shoes.
        Vector3 head = at + V(0.03f, 1.355f, 0.075f), tilt = V(0.1f, 1f, 0.24f);
        s.Lathe(Straw, head, tilt, 28, H(0.1f, -0.004f), H(0.185f, -0.012f), H(0.19f, -0.006f), H(0.185f, 0f), H(0.105f, 0.008f), H(0.1f, 0.06f), H(0.088f, 0.085f), H(0f, 0.09f));
        s.Lathe(Ribbon, head, tilt, 28, H(0.107f, 0.008f), H(0.106f, 0.034f));
        foreach ((Vector3 foot, float turn) in new[] { (V(-0.12f, 0f, 0.47f), -8f), (V(0.13f, 0f, 0.41f), 14f) })
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            s.Box(Leather.Times(0.6f), at + foot + V(0f, 0.012f, 0f), V(0.044f, 0.012f, 0.13f), 0.01f, way, 2);
            HallFurniture.Soft(s, Leather, 9, 13, (r, c) =>
            {
                float a = c * Mathf.PI, round = Mathf.Sqrt(Mathf.Max(0.0001f, 1f - Mathf.Pow(r * 2f - 1f, 6f))), high = Mathf.Lerp(0.095f, 0.045f, Mathf.SmoothStep(0f, 1f, r * 1.5f));
                return at + foot + way * V(-Mathf.Cos(a) * 0.041f * round, 0.022f + Mathf.Sin(a) * high * round, Mathf.Lerp(-0.125f, 0.128f, r));
            }, (r, c) => 1f);
        }
    }

    static void Cup(Sculpt s, Vector3 at, float turn)
    {
        s.Lathe(China, at, Vector3.up, 20, H(0.03f, 0f), H(0.05f, 0.003f), H(0.074f, 0.012f), H(0.073f, 0.015f), H(0.04f, 0.008f), H(0f, 0.007f));
        s.Lathe(China, at, Vector3.up, 20, H(0.02f, 0.008f), H(0.022f, 0.016f), H(0.034f, 0.033f), H(0.041f, 0.063f), H(0.038f, 0.064f), H(0.036f, 0.054f));
        s.Lathe(Band, at, Vector3.up, 20, H(0.0405f, 0.052f), H(0.0418f, 0.059f));
        s.Lathe(Tea, at, Vector3.up, 20, H(0.0365f, 0.052f), H(0f, 0.0525f));
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Lean.Cord(s, China, Smooth(8, at + way * V(0f, 0.052f, 0.038f), at + way * V(0f, 0.055f, 0.06f), at + way * V(0f, 0.036f, 0.062f), at + way * V(0f, 0.026f, 0.034f)), _ => 0.0035f, 6);
    }

    static GameObject TeaModel()
    {
        Seed(1631);
        var model = new Model(TeaName);
        var s = new Sculpt();
        s.Lathe(Iron, V(0f, TableHigh - 0.045f, 0f), Vector3.up, 32, H(0.37f, 0f), H(0.405f, 0.004f), H(0.405f, 0.036f), H(0.39f, 0.04f));
        s.Lathe(Marble, V(0f, TableHigh - 0.02f, 0f), Vector3.up, 32, H(0.38f, 0f), H(0.385f, 0.014f), H(0.375f, 0.02f), H(0f, 0.02f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 30f + i * 120f, 0f);
            Lean.Cord(s, Iron, Smooth(16, turn * V(0f, TableHigh - 0.05f, 0.34f), turn * V(0f, 0.56f, 0.24f), turn * V(0f, 0.36f, 0.05f), turn * V(0f, 0.16f, 0.2f), turn * V(0f, 0.012f, 0.33f)), _ => 0.015f, 8);
        }
        Ironwork.Hoop(s, Iron, V(0f, 0.36f, 0f), Vector3.up, 0.06f, 0.012f, 18, 6);
        Chair(s, GuestAt, 0f);
        Chair(s, EmptyAt, 200f);
        model.Part("Iron", null, Vector3.zero, s);

        s = new Sculpt();
        Cup(s, V(0.13f, TableHigh, -0.22f), 150f);
        Cup(s, V(0.2f, TableHigh, 0.2f), 20f);
        // The pot, and the moss that came out of it.
        Vector3 pot = V(-0.02f, TableHigh, 0f), plate = V(-0.16f, TableHigh, -0.24f);
        s.Lathe(China, pot, Vector3.up, 26, H(0.045f, 0f), H(0.05f, 0.008f), H(0.082f, 0.045f), H(0.088f, 0.075f), H(0.07f, 0.115f), H(0.045f, 0.13f), H(0.043f, 0.136f), H(0.036f, 0.134f));
        s.Lathe(Band, pot, Vector3.up, 26, H(0.0885f, 0.07f), H(0.0885f, 0.08f));
        Lean.Cord(s, China, Smooth(10, pot + V(0.075f, 0.055f, 0f), pot + V(0.12f, 0.075f, 0f), pot + V(0.135f, 0.115f, 0f), pot + V(0.155f, 0.13f, 0f)), t => Mathf.Lerp(0.02f, 0.009f, t), 9);
        Lean.Cord(s, China, Smooth(12, pot + V(-0.055f, 0.118f, 0f), pot + V(-0.115f, 0.115f, 0f), pot + V(-0.122f, 0.07f, 0f), pot + V(-0.08f, 0.045f, 0f)), _ => 0.0075f, 7);
        s.Lathe(China, V(-0.14f, TableHigh, -0.09f), V(0.1f, 1f, 0.05f), 20, H(0.044f, 0f), H(0.046f, 0.006f), H(0.02f, 0.02f), H(0.008f, 0.024f), H(0.013f, 0.034f), H(0f, 0.042f));
        for (int i = 0; i < 46; i++)
        {
            float a = R(0f, 6.3f), far = R(0f, 0.05f);
            Vector3 at = pot + V(Mathf.Cos(a) * far, 0.128f - far * far * 9f, Mathf.Sin(a) * far);
            Kite(s, Moss.Times(R(0.7f, 1.4f)), at, at + V(Mathf.Cos(a) * 0.6f, 1f, Mathf.Sin(a) * 0.6f) * R(0.015f, 0.035f), Vector3.right, 0.005f);
        }
        // Cake, once.
        s.Lathe(China, plate, Vector3.up, 22, H(0.04f, 0f), H(0.085f, 0.012f), H(0.083f, 0.016f), H(0f, 0.006f));
        HallFurniture.Soft(s, Moss.Times(0.8f), 8, 15, (r, c) => { float a = c * 2f * Mathf.PI, far = 0.055f * Mathf.Cos(r * Mathf.PI / 2f) * (0.8f + 0.3f * Mathf.Sin(a * 3f)); return plate + V(Mathf.Cos(a) * far, 0.008f + 0.05f * Mathf.Sin(r * Mathf.PI / 2f), Mathf.Sin(a) * far); }, (r, c) => 1.3f - 0.6f * r);
        model.Part("Tea", null, Vector3.zero, s);

        s = new Sculpt();
        Guest(s, GuestAt);
        // From his feet it goes on over the floor and up the table.
        for (int i = 0; i < 4; i++)
        {
            float a = 0.5f + i * 1.9f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), from = GuestAt + V(0f, 0.02f, 0.4f);
            Vector3[] path = i == 0 ? Smooth(12, from, V(0.08f, 0.02f, -0.1f), V(0.05f, 0.35f, 0.02f), V(0.3f, 0.66f, -0.1f), V(0.33f, TableHigh + 0.02f, -0.12f)) : Smooth(10, from, from + way * 0.3f + V(0.05f, 0f, 0.05f), from + way * 0.7f);
            Lean.Cord(s, Wood, path, t => 0.009f * (1f - 0.7f * t), 5);
            foreach (Vector3 at in path) for (int k = 0; k < 2; k++) IvyLeaf(s, Ivy.Times(R(0.6f, 1.2f)), at + V(R(-0.05f, 0.05f), R(0.01f, 0.03f), R(-0.05f, 0.05f)), V(R(-0.4f, 0.4f), 1f, R(-0.4f, 0.4f)), V(R(-1f, 1f), 0f, R(-1f, 1f)), R(0.03f, 0.05f), true);
        }
        model.Part("Guest of ivy", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The bench

    static void Pot(Sculpt s, Vector3 at, float size, Vector3 up, bool isFull = true)
    {
        s.Lathe(Clay.Times(R(0.75f, 1.15f)), at, up, 20, H(size * 0.62f, 0f), H(size * 0.86f, size * 1.25f), H(size * 0.98f, size * 1.26f), H(size, size * 1.6f), H(size * 0.88f, size * 1.6f), H(size * 0.84f, size * 1.4f));
        s.Lathe(isFull ? Soil : Dark, at, up, 20, H(size * 0.85f, size * (isFull ? 1.42f : 0.9f)), H(0f, size * (isFull ? 1.48f : 0.9f)));
    }

    // A bell from which the glass is gone: only the lead between the panes is left.
    static void Bell(Sculpt s, Vector3 at, float size, float high)
    {
        float Wide(float t) => size * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 2.6f)));
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Lean.Cord(s, Zinc, Ironwork.Curve(8, t => at + V(Mathf.Cos(a) * Wide(t), high * t, Mathf.Sin(a) * Wide(t))), _ => 0.0032f, 5);
        }
        foreach (float t in new[] { 0f, 0.45f, 0.8f }) Ironwork.Hoop(s, Zinc, at + V(0f, high * t + 0.004f, 0f), Vector3.up, Wide(t), 0.004f, 24, 5);
        Ironwork.Hoop(s, Zinc, at + V(0f, high + 0.018f, 0f), Vector3.forward, 0.016f, 0.0035f, 14, 5);
    }

    static readonly float[] Knuckles = { 0.095f, 0.09f, 0.088f, 0.108f, 0.09f, 0.082f, 0.098f, 0.082f, 0.072f, 0.01f };

    static void Finger(Sculpt s, Vector3 at, float high, float lean, float turn)
    {
        int first = s.Count;
        Lean.Cord(s, Skin, Ironwork.Curve(9, t => V(0f, high * t, lean * t * t)), t => Knuckles[Mathf.RoundToInt(t * 9f)] * high, 9);
        s.Prism(Nail, V(0f, high * 0.8f, lean * 0.64f + 0.066f * high), H(0.0055f, 0.001f), V(0f, high * 1.14f, lean * 1.1f + 0.004f), H(0.004f, 0.0006f));
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static GameObject BenchModel()
    {
        Seed(1632);
        var model = new Model(BenchName);
        model.Part("Bench", null, Vector3.zero, Bench());
        model.Part("On the bench", null, Vector3.zero, OnBench());
        return model.Save();
    }

    static Sculpt Bench()
    {
        var s = new Sculpt();
        const float half = 0.95f, deep = 0.6f, leg = (BenchHigh - 0.04f) / 2f;
        // Thick boards that dried apart.
        for (int i = 0; i < 4; i++) s.Box(Oak.Times(R(0.75f, 1.1f)), V(R(-0.01f, 0.01f), BenchHigh - 0.02f, 0.08f + i * 0.147f), V(half + R(-0.02f, 0.01f), 0.02f, 0.071f), 0.006f, null, 1);
        for (int i = 0; i < 3; i++) s.Box(Oak.Times(R(0.6f, 0.9f)), V(0f, 0.2f, 0.12f + i * 0.18f), V(half - 0.06f, 0.013f, 0.08f), 0.005f, null, 1);
        foreach (float z in new[] { 0.06f, deep - 0.06f })
        {
            foreach (float x in Sides) s.Box(Oak.Times(0.85f), V(x * (half - 0.08f), leg, z), V(0.035f, leg, 0.035f), 0.006f, null, 1);
            s.Box(Oak.Times(0.8f), V(0f, BenchHigh - 0.085f, z), V(half - 0.1f, 0.04f, 0.014f), 0.004f, null, 1);
        }
        s.Box(Oak.Times(0.9f), V(0f, BenchHigh + 0.13f, 0.02f), V(half, 0.13f, 0.012f), 0.005f, null, 1);
        // Below: pots in each other, one that fell, and the can.
        for (int i = 0; i < 4; i++) Pot(s, V(-0.62f, 0.213f + i * 0.05f, 0.28f), 0.09f, V(R(-0.04f, 0.04f), 1f, R(-0.04f, 0.04f)), false);
        for (int i = 0; i < 3; i++) Pot(s, V(-0.38f, 0.213f + i * 0.042f, 0.36f), 0.07f, V(R(-0.04f, 0.04f), 1f, 0f), false);
        Pot(s, V(-0.17f, 0.29f, 0.42f), 0.075f, V(1f, 0.02f, 0.5f), false);
        Vector3 can = V(0.45f, 0.213f, 0.3f);
        s.Lathe(Zinc, can, Vector3.up, 24, H(0.115f, 0f), H(0.12f, 0.01f), H(0.115f, 0.24f), H(0.12f, 0.25f), H(0.1f, 0.26f), H(0.095f, 0.2f));
        s.Lathe(Dark, can, Vector3.up, 24, H(0.096f, 0.2f), H(0f, 0.2f));
        Lean.Cord(s, Zinc, Smooth(8, can + V(-0.1f, 0.05f, 0f), can + V(-0.2f, 0.13f, 0f), can + V(-0.31f, 0.27f, 0f)), t => Mathf.Lerp(0.022f, 0.013f, t), 9);
        s.Lathe(Zinc, can + V(-0.31f, 0.27f, 0f), V(-0.8f, 0.7f, 0f), 16, H(0.014f, 0f), H(0.045f, 0.035f), H(0.046f, 0.042f), H(0f, 0.05f));
        Lean.Cord(s, Zinc, Smooth(12, can + V(0.11f, 0.06f, 0f), can + V(0.2f, 0.16f, 0f), can + V(0.12f, 0.33f, 0f), can + V(-0.06f, 0.26f, 0f)), _ => 0.009f, 7);
        return s;
    }

    static Vector3 On(float x, float z) => V(x, BenchHigh, z);

    static Sculpt OnBench()
    {
        var s = new Sculpt();
        // Fingers that took root, under their bell.
        Pot(s, On(-0.68f, 0.3f), 0.085f, Vector3.up);
        foreach ((float x, float z, float high, float lean, float turn) in new[] { (0f, 0.01f, 0.115f, 0.02f, 20f), (-0.035f, -0.02f, 0.085f, 0.03f, 250f), (0.035f, -0.015f, 0.1f, 0.025f, 100f), (0.01f, 0.045f, 0.07f, 0.03f, 10f) }) Finger(s, On(-0.68f + x, 0.3f + z) + Vector3.up * 0.115f, high, lean, turn);
        Bell(s, On(-0.68f, 0.3f), 0.15f, 0.34f);
        // An ear, still small.
        Pot(s, On(-0.36f, 0.22f), 0.06f, Vector3.up);
        Vector3 ear = On(-0.36f, 0.22f) + Vector3.up * 0.085f;
        Lean.Cord(s, Skin, Smooth(16, ear, ear + V(0.028f, 0.03f, 0f), ear + V(0.034f, 0.07f, 0.004f), ear + V(0.004f, 0.092f, 0.004f), ear + V(-0.024f, 0.066f, 0f), ear + V(-0.012f, 0.03f, 0f)), t => 0.0072f * (1f - 0.35f * t), 8);
        Lean.Cord(s, Skin.Times(0.85f), Smooth(10, ear + V(0.02f, 0.07f, 0f), ear + V(0f, 0.076f, 0.003f), ear + V(-0.008f, 0.052f, 0.002f), ear + V(0.012f, 0.034f, 0.003f)), _ => 0.006f, 7);
        s.Lathe(Skin.Times(0.6f), ear + V(0.006f, 0.055f, -0.004f), Vector3.forward, 12, H(0.027f, 0f), H(0f, 0.002f));
        Sown(s);
        // What he worked with.
        Vector3 trowel = On(0.1f, 0.16f);
        Lean.Cord(s, Oak, Smooth(6, trowel + V(0f, 0.016f, 0f), trowel + V(0.03f, 0.019f, 0.02f), trowel + V(0.06f, 0.016f, 0.09f)), t => t is 0f or 1f ? 0.006f : 0.014f, 9);
        Lean.Cord(s, Steel, 0.005f, 6, trowel + V(0f, 0.016f, 0f), trowel + V(-0.05f, 0.012f, -0.005f), trowel + V(-0.08f, 0.008f, -0.01f));
        Leaf(s, Steel, Steel.Times(0.6f), trowel + V(-0.075f, 0.006f, -0.01f), V(-1f, 0f, -0.1f), Vector3.up, 0.14f, 0.035f, 0f, t => Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)), 8, 0f, 0.3f);
        for (int i = 0; i < 26; i++) s.Lathe(Soil, On(R(-0.5f, 0.15f), R(0.1f, 0.5f)), Vector3.up, 6, H(R(0.006f, 0.018f), 0f), H(0.005f, 0.006f), H(0f, 0.007f));
        Quaternion lies = Quaternion.Euler(0f, 14f, 0f);
        s.Box(Pages, On(0.8f, 0.32f) + V(0f, 0.014f, 0f), V(0.075f, 0.012f, 0.105f), 0.003f, lies, 1);
        s.Box(Ribbon, On(0.8f, 0.32f) + V(0f, 0.028f, 0f), V(0.08f, 0.003f, 0.11f), 0.002f, lies, 1);
        return s;
    }

    // A tray, sown in rows. Teeth.
    static void Sown(Sculpt s)
    {
        const float x = 0.42f, z = 0.27f;
        foreach (float side in Sides)
        {
            s.Box(Oak, On(x + side * 0.23f, z) + V(0f, 0.032f, 0f), V(0.008f, 0.032f, 0.14f), 0.003f, null, 1);
            s.Box(Oak, On(x, z + side * 0.14f) + V(0f, 0.032f, 0f), V(0.23f, 0.032f, 0.008f), 0.003f, null, 1);
        }
        HallFurniture.Soft(s, Soil, 19, 14, (r, c) => On(x + Mathf.Lerp(-0.223f, 0.223f, c), z + Mathf.Lerp(-0.133f, 0.133f, r)) + V(0f, 0.045f + 0.008f * Mathf.Sin(r * 6f * Mathf.PI), 0f), (r, c) => 0.8f + 0.5f * Own(V(r, c, 0f), 660));
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 8; i++)
            {
                if (Own(V(row, i, 0f), 661) < 0.18f) continue;
                Vector3 at = On(x - 0.19f + i * 0.054f, z - 0.085f + row * 0.088f) + V(R(-0.006f, 0.006f), 0.045f, R(-0.006f, 0.006f));
                s.Lathe(Tooth.Times(R(0.75f, 1.1f)), at, V(R(-0.25f, 0.25f), 1f, R(-0.25f, 0.25f)), 8, H(0.006f, 0f), H(0.0085f, 0.012f), H(0.008f, 0.02f), H(0.004f, 0.019f), H(0f, 0.017f));
                if (i % 3 == 0) Kite(s, Fern, at + Vector3.up * 0.015f, at + V(0.012f, 0.045f, 0.004f), Vector3.right, 0.006f);
            }
    }

    // ---- The basket. Origin at its rim.

    static GameObject BasketModel()
    {
        Seed(1633);
        var model = new Model(BasketName);
        var s = new Sculpt();
        const float size = 0.24f, deep = 0.2f;
        foreach ((float t, float y) in new[] { (1f, 0f), (0.86f, -deep * 0.5f), (0.5f, -deep * 0.87f) }) Ironwork.Hoop(s, Iron, V(0f, y, 0f), Vector3.up, size * t, 0.005f, 26, 6);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2f * Mathf.PI / 9f;
            Lean.Cord(s, Iron, Ironwork.Curve(7, t => V(Mathf.Cos(a) * size * Mathf.Cos(t * 1.5f), -deep * Mathf.Sin(t * 1.5f), Mathf.Sin(a) * size * Mathf.Cos(t * 1.5f))), _ => 0.0035f, 5);
            if (i % 3 == 0) Lean.Cord(s, Iron, 0.004f, 5, V(Mathf.Cos(a) * size, 0f, Mathf.Sin(a) * size), V(0f, 0.7f, 0f));
        }
        Lean.Cord(s, Iron, 0.005f, 5, V(0f, 0.69f, 0f), V(0f, 3.28f, 0f));
        // A clod of moss, from below to its top.
        HallFurniture.Soft(s, Moss.Times(0.65f), 14, 21, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, w = (Mathf.Clamp01(r) - 0.65f) / (r < 0.65f ? 0.65f : 0.35f) * Mathf.PI / 2f, far = size * 0.95f * Mathf.Cos(w) * (1f + 0.05f * Mathf.Sin(a * 7f));
            return V(Mathf.Cos(a) * far, Mathf.Sin(w) * (w < 0f ? deep * 0.96f : 0.06f), Mathf.Sin(a) * far);
        }, (r, c) => 0.7f + 0.5f * Own(V(r, c, 0f), 662));
        Ferns(s, Dead, V(0f, 0.02f, 0f), 13, 0.6f, 0.45f);
        // Roots that found the way out.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f, far = size * R(0.3f, 0.85f);
            Vector3 at = V(Mathf.Cos(a) * far, -deep * 0.6f, Mathf.Sin(a) * far);
            Lean.Cord(s, Wood, Smooth(5, at, at + V(R(-0.03f, 0.03f), -0.18f, R(-0.03f, 0.03f)), at + V(R(-0.06f, 0.06f), -R(0.25f, 0.42f), R(-0.06f, 0.06f))), t => 0.004f * (1f - 0.8f * t), 4);
        }
        model.Part("Basket", null, Vector3.zero, s);
        return model.Save();
    }
}
