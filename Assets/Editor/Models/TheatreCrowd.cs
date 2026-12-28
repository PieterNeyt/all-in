using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// The public of the theatre: wooden people on strings, and one that has none. They have heads, but nobody gave them a face.
public static class TheatreCrowd
{
    public const string Gentleman = "Theatre gentleman", Lady = "Theatre lady", Child = "Theatre child", Loose = "Theatre loose guest", Rig = "Theatre great cross", Loge = "Theatre loge";
    // Of a seat above the floor, and how far the middle of a guest is from the back of a pew.
    public const float SeatHigh = 0.56f, SeatDeep = 0.22f, RigHigh = 5.05f, LogeHigh = 2.86f, LogeSeat = 0.5f;

    public static readonly Paint Lime = Paint.Of("#8d7350", 0.3f).With(Pattern.Wood, "#4e3a22", 1f), Joint = Paint.Of("#57402a", 0.3f).With(Pattern.Wood, "#2c1e12", 1f);
    static readonly Paint Oak = Paint.Of("#4a3020", 0.22f).With(Pattern.Wood, "#1f120a", 1f), Dark = Paint.Of("#2a1a12", 0.18f).With(Pattern.Wood, "#120a06", 1f), Crack = Paint.Of("#1d130b", 0.05f), Hemp = Paint.Of("#7a6846", 0.05f), Linen = Paint.Of("#968b74", 0.05f).With(Pattern.Cloth, "#5b513f", 1f),
        Black = Paint.Of("#1c1a1d", 0.12f).With(Pattern.Cloth, "#0b0a0c", 1f), Bottle = Paint.Of("#26382c", 0.1f).With(Pattern.Cloth, "#111a14", 1f), Slate = Paint.Of("#3f4c4c", 0.1f).With(Pattern.Cloth, "#1c2526", 1f), Mauve = Paint.Of("#584058", 0.1f).With(Pattern.Cloth, "#2b1e2c", 1f), Grey = Paint.Of("#57544c", 0.06f).With(Pattern.Cloth, "#2c2a25", 1f),
        Velvet = Paint.Of("#6b1218", 0.12f).With(Pattern.Cloth, "#2e0609", 1f), Leather = Paint.Of("#1b1310", 0.35f).With(Pattern.Leather, "#0b0706", 1f), Brass = Paint.Of("#8a6a34", 0.55f, 0.7f).With(Pattern.Metal, "#3f2d12", 2f), Glass = Paint.Of("#1a2024", 0.95f);

    // On the pews, with their strings. The turn is that of the head of the room.
    static readonly (string model, float x, float z)[] Seated = { (Gentleman, -2.15f, -2.9f), (Lady, -1.5f, -2.9f), (Child, -1.5f, -0.5f), (Lady, 2.1f, -0.5f), (Gentleman, 3.5f, -1.7f), (Child, 3.5f, -2.9f) };

    // Where the loose one sits, one after the other.
    public static readonly (Vector3 at, float turn)[] LooseSeats =
    {
        (V(-3.4f, 0f, -1.7f + SeatDeep), 0f), (V(2.75f, 0f, -2.9f + SeatDeep), 14f), (V(-2.2f, 0f, -0.5f + SeatDeep), 180f), (V(-JesterTheatre.HalfX + 0.52f, LogeHigh - SeatHigh + LogeSeat, -1.75f), 68f),
    };

    public static GameObject[] All() => new[] { GentlemanModel(), LadyModel(), ChildModel(), LooseModel(), RigModel(), LogeModel() };

    public static RoomPlan.Piece[] Pieces() => Seated.Select(g => DrugParts.Piece(g.model, V(g.x, 0f, g.z + SeatDeep), 0f, new[] { DrugParts.Solid("Guest of wood", -0.2f, 0.2f, SeatHigh, 1.4f, -0.14f, 0.16f), DrugParts.Solid("Guest of wood", -0.17f, 0.17f, 0f, 0.72f, 0.3f, 0.5f) }))
        .Append(ThroneThings.Lone(Rig, V(0f, RigHigh, 0f)))
        .Append(DrugParts.Piece(Loge, V(-JesterTheatre.HalfX, 0f, -1.2f), 90f, new[] { DrugParts.Solid("Loge", -1.35f, 1.35f, LogeHigh - 0.2f, LogeHigh + 0.86f, 0f, 1.2f) })).ToArray();

    // ---- The guests. Origin on the floor below the hips; they look along +z.

    static void Head(Sculpt s, Vector3 neck, Quaternion turn, float size)
    {
        int first = s.Count;
        s.Lathe(Joint, V(0f, -0.05f, 0f), Vector3.up, 12, H(0.043f, 0f), H(0.036f, 0.03f), H(0.04f, 0.07f));
        // Narrow at the chin, and a ridge where a nose would begin.
        s.Hide(Lime, 15, 21, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, around = -c * 2f * Mathf.PI, high = Mathf.Sin(up), wide = Mathf.Cos(up) * (1f + 0.14f * high);
            float ridge = 0.012f * Flesh.Bell(Mathf.Cos(around), 0.22f) * (Mathf.Sin(around) > 0f ? 1f : 0f) * Flesh.Bell(high + 0.1f, 0.4f);
            return V(Mathf.Cos(around) * wide * 0.082f, 0.135f + high * 0.122f, Mathf.Sin(around) * (wide * 0.1f + ridge) + 0.012f);
        }, (at, way, r, c) => Lime.Color * Mathf.Lerp(0.55f, 1.1f, Field(at, 0.06f, 731)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((at.y - 0.02f) / 0.12f)), true);
        // It dried too fast.
        Vector3 before = V(0.034f, 0.235f, 0.083f);
        foreach (Vector3 to in new[] { V(0.027f, 0.2f, 0.104f), V(0.035f, 0.165f, 0.105f), V(0.026f, 0.13f, 0.112f), V(0.03f, 0.1f, 0.1f) })
        {
            Lean.Stroke(s, Crack, before, to, V(0.25f, 0.1f, 1f).normalized, 0.0016f);
            before = to;
        }
        s.Move(first, neck, turn, size);
    }

    static void Arm(Sculpt s, Paint cloth, Paint cuff, float side, Vector3 shoulder, Vector3 elbow, Vector3 wrist, Vector3 along, Vector3 palm)
    {
        Vector3 fore = (wrist - elbow).normalized;
        HallFurniture.Cord(s, cloth, new[] { shoulder, Vector3.Lerp(shoulder, elbow, 0.5f) + V(side * 0.012f, 0f, 0f), elbow, Vector3.Lerp(elbow, wrist, 0.5f), wrist - fore * 0.05f }, t => (t < 0.05f ? 0.066f : 0.056f - 0.008f * t) + 0.005f * Mathf.Sin(t * 41f) + 0.004f * Mathf.Sin(t * 23f), 12);
        s.Lathe(cuff, wrist - fore * 0.075f, fore, 14, H(0.05f, 0f), H(0.058f, 0.012f), H(0.056f, 0.055f), H(0.03f, 0.05f));
        DrugParts.Egg(s, Joint, wrist, Vector3.one * 0.023f, null, 6, 10);
        DrugParts.Hand(s, Lime, wrist + along.normalized * 0.012f, along, palm, 0.12f, side);
    }

    static void Leg(Sculpt s, Paint cloth, float side, float size)
    {
        float x = side * 0.1f;
        HallFurniture.Cord(s, cloth, new[] { V(x * 0.9f, SeatHigh + 0.08f, 0.02f), V(x, SeatHigh + 0.085f, 0.2f * size), V(x * 1.1f, SeatHigh + 0.065f, 0.37f * size), V(x * 1.1f, SeatHigh - 0.05f, 0.42f * size), V(x * 1.1f, SeatHigh - 0.27f * size, 0.4f * size), V(x * 1.1f, SeatHigh - 0.44f * size, 0.4f * size) }, t => Mathf.Lerp(0.085f, 0.052f, t) + 0.004f * Mathf.Sin(t * 37f), 12);
        float floor = SeatHigh - 0.53f * size;
        DrugParts.Egg(s, Leather, V(x * 1.15f, floor + 0.045f, 0.46f * size), V(0.044f, 0.045f, 0.12f * size), null, 8, 12);
        Joinery.Board(s, Leather, x * 1.15f - 0.03f, x * 1.15f + 0.03f, floor, floor + 0.03f, 0.4f * size - 0.06f, 0.4f * size);
    }

    static void Body(Sculpt s, Paint cloth, float seed, float size = 1f) => Shrouded.Cover(s, cloth, new[]
    {
        (V(0f, 0.63f, 0f), 0.045f, 0.045f, 0.045f), (V(0f, 0.605f, 0f), 0.1f, 0.055f, 0.06f), (V(0f, 0.57f, 0f), 0.17f, 0.075f, 0.08f), (V(0f, 0.5f, 0f), 0.192f, 0.1f, 0.1f), (V(0f, 0.41f, 0f), 0.182f, 0.122f, 0.105f), (V(0f, 0.31f, 0f), 0.165f, 0.118f, 0.1f),
        (V(0f, 0.22f, 0f), 0.158f, 0.112f, 0.1f), (V(0f, 0.12f, 0.01f), 0.178f, 0.135f, 0.12f), (V(0f, 0.03f, 0.01f), 0.19f, 0.15f, 0.125f), (V(0f, 0.002f, 0.01f), 0.185f, 0.145f, 0.12f),
    }.Select(r => (r.Item1 * size + Vector3.up * SeatHigh, r.Item2 * size, r.Item3 * size, r.Item4 * size)).ToArray(), 27, seed, 0.03f);

    // From the hands, the temples and the knees up to a small cross, and from there to the great one.
    static void Strings(Model model, Vector3[] ends, float cross)
    {
        var s = new Sculpt();
        foreach (Vector3 end in ends)
        {
            Vector3 top = V(Mathf.Clamp(end.x * 2.2f, -0.27f, 0.27f), cross, Mathf.Clamp(end.z * 0.6f, 0f, 0.24f));
            Lean.Cord(s, Hemp, 0.0032f, 3, end, top);
            s.Lathe(Hemp, end, Vector3.up, 6, H(0f, -0.007f), H(0.008f, 0f), H(0f, 0.01f));
            Lean.Cord(s, Hemp, 0.006f, 4, top + V(0f, -0.022f, 0f), top + V(0f, 0.024f, 0f));
        }
        Joinery.Board(s, Oak, -0.3f, 0.3f, cross - 0.012f, cross + 0.012f, -0.02f, 0.02f);
        Joinery.Board(s, Oak, -0.022f, 0.022f, cross + 0.012f, cross + 0.036f, -0.12f, 0.28f);
        Joinery.Board(s, Oak, -0.17f, 0.17f, cross - 0.012f, cross + 0.012f, 0.2f, 0.235f);
        Lean.Cord(s, Hemp, 0.011f, 5, V(0f, cross + 0.02f, 0f), V(0.012f, (cross + RigHigh) / 2f, 0.01f), V(0f, RigHigh - 0.08f, 0f));
        for (int i = 0; i < 4; i++) s.Lathe(Hemp, V(0f, cross + 0.05f + i * 0.02f, 0f), V(0.1f, 1f, 0.05f), 8, H(0.012f, 0f), H(0.021f, 0.01f), H(0.012f, 0.02f));
        model.Part("Strings", null, Vector3.zero, s);
    }

    static Vector3[] Ends(Vector3 wrist, float temple, float knee) => Sides.SelectMany(side => new[] { V(side * wrist.x, wrist.y + 0.022f, wrist.z), V(side * 0.075f, temple, 0f), V(side * 0.11f, SeatHigh + 0.14f, knee) }).ToArray();

    static void Aged(Sculpt s, int id) => s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.09f, 0.08f, 0.066f), 0.55f * Mathf.Clamp01(way.y) * Mathf.Clamp01(Field(at, 0.16f, id) * 1.6f - 0.3f)) * Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(at.y / 0.6f)));

    static GameObject GentlemanModel()
    {
        var model = new Model(Gentleman);
        var s = new Sculpt();
        Body(s, Black, 2f);
        foreach (float side in Sides)
        {
            Leg(s, Grey, side, 1f);
            // Lapels over the shirt, and the tails of the coat over the edge of the seat.
            Vector3 On(float x, float y) => V(side * x, SeatHigh + y, 0.128f - 1.5f * x * x - 0.55f * Mathf.Max(0f, y - 0.42f));
            Flat(s, Black.Times(1.5f), Vector3.forward, On(0.012f, 0.24f), On(0.075f, 0.44f), On(0.1f, 0.5f), On(0.06f, 0.57f), On(0.03f, 0.5f));
            Arm(s, Black, Linen, side, V(side * 0.18f, SeatHigh + 0.53f, 0f), V(side * 0.27f, SeatHigh + 0.29f, 0.09f), V(side * 0.115f, SeatHigh + 0.45f, 0.33f), V(-side * 0.12f, 0.75f, 0.6f), V(-side, 0f, 0.1f));
        }
        Vector3 Chest(float x, float y) => V(x, SeatHigh + y, 0.124f - 1.5f * x * x - 0.55f * Mathf.Max(0f, y - 0.42f));
        Flat(s, Linen, Vector3.forward, Chest(0f, 0.26f), Chest(0.05f, 0.44f), Chest(0.045f, 0.58f), Chest(-0.045f, 0.58f), Chest(-0.05f, 0.44f));
        for (int i = 0; i < 4; i++) Lean.Head(s, Brass, Chest(0f, 0.08f + i * 0.055f) + V(0f, 0f, 0.014f), Vector3.forward, 0.011f, 0.006f, 8);
        foreach (float side in Sides) DrugParts.Egg(s, Velvet, V(side * 0.035f, SeatHigh + 0.6f, 0.066f), V(0.034f, 0.022f, 0.014f), Quaternion.Euler(0f, 0f, side * 14f), 6, 9);
        Vector3 neck = V(0f, SeatHigh + 0.65f, 0.01f);
        Quaternion tilt = Quaternion.Euler(-3f, 6f, 5f);
        Head(s, neck, tilt, 1f);
        // A hat that was sat on once.
        s.Lathe(Black.Times(1.2f), neck + tilt * V(0f, 0.2f, 0.004f), tilt * V(0.05f, 1f, -0.09f), 22, H(0.094f, 0.004f), H(0.142f, -0.006f), H(0.146f, 0.002f), H(0.092f, 0.012f), H(0.086f, 0.05f), H(0.089f, 0.1f), H(0.096f, 0.155f), H(0.091f, 0.162f), H(0f, 0.158f));
        s.Lathe(Velvet.Times(0.7f), neck + tilt * V(0f, 0.2f, 0.004f), tilt * V(0.05f, 1f, -0.09f), 22, H(0.0935f, 0.012f), H(0.0885f, 0.045f));
        Aged(s, 732);
        model.Part("Guest", null, Vector3.zero, s);
        Strings(model, Ends(V(0.115f, SeatHigh + 0.45f, 0.33f), neck.y + 0.17f, 0.36f), 2.16f);
        return model.Save();
    }

    static GameObject LadyModel()
    {
        var model = new Model(Lady);
        var s = new Sculpt();
        Body(s, Slate, 5f, 0.96f);
        Shrouded.Cover(s, Slate, new[]
        {
            (V(0f, SeatHigh + 0.24f, 0f), 0.156f, 0.112f, 0.1f), (V(0f, SeatHigh + 0.21f, 0.02f), 0.2f, 0.17f, 0.13f), (V(0f, SeatHigh + 0.18f, 0.05f), 0.245f, 0.29f, 0.17f), (V(0f, SeatHigh + 0.14f, 0.09f), 0.27f, 0.36f, 0.2f), (V(0f, SeatHigh + 0.05f, 0.16f), 0.28f, 0.34f, 0.2f), (V(0f, SeatHigh + 0.01f, 0.34f), 0.28f, 0.18f, 0.05f),
            (V(0f, SeatHigh - 0.12f, 0.4f), 0.275f, 0.14f, 0.09f), (V(0f, SeatHigh - 0.3f, 0.42f), 0.29f, 0.15f, 0.1f), (V(0f, 0.09f, 0.44f), 0.31f, 0.17f, 0.12f), (V(0f, 0.015f, 0.45f), 0.325f, 0.185f, 0.13f),
        }, 49, 1f, 0.075f);
        foreach (float side in Sides)
        {
            Arm(s, Slate, Linen, side, V(side * 0.17f, SeatHigh + 0.51f, 0f), V(side * 0.26f, SeatHigh + 0.3f, 0.07f), V(side * 0.09f, SeatHigh + 0.41f, 0.33f), V(-side * 0.1f, 0.6f, 0.75f), V(-side, 0f, 0.1f));
            DrugParts.Egg(s, Leather, V(side * 0.09f, 0.04f, 0.61f), V(0.038f, 0.035f, 0.07f), null, 6, 10);
        }
        // A shawl, crossed in front.
        TwoSided(s, Mauve, 7, 27, (r, c) =>
        {
            float a = Mathf.Lerp(-0.62f, 0.62f, c) * Mathf.PI * 1.5f, down = 0.1f + r * (0.25f + 0.1f * Mathf.Cos(a));
            float wide = Mathf.Lerp(0.085f, 0.222f, Mathf.Sqrt(r)) + 0.006f * Mathf.Sin(c * 60f) * r;
            return V(-Mathf.Sin(a) * wide, SeatHigh + 0.7f - down + 0.02f * Mathf.Sin(c * 30f) * r, -Mathf.Cos(a) * wide * 0.72f - 0.004f + 0.02f * c);
        }, (r, c) => 0.8f + 0.25f * Mathf.Sin(c * 60f) * r);
        Vector3 neck = V(0f, SeatHigh + 0.63f, 0.01f);
        Quaternion tilt = Quaternion.Euler(4f, -13f, -4f);
        Head(s, neck, tilt, 0.95f);
        int hat = s.Count;
        // The bonnet: a shell that stands open to the front, with a ribbon under the chin.
        TwoSided(s, Linen, 8, 19, (r, c) =>
        {
            float a = Mathf.Lerp(-0.72f, 0.72f, c) * Mathf.PI, open = Mathf.Sqrt(1f - Mathf.Pow(1f - Mathf.Clamp(r, 0f, 1f), 2f) * 0.999f), wide = 0.122f * open + 0.036f * r * r * r;
            return V(Mathf.Sin(a) * wide, 0.158f + Mathf.Cos(a) * wide * 1.06f, -0.118f + r * 0.235f + 0.006f * Mathf.Sin(c * 40f) * r);
        }, (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 40f));
        foreach (float side in Sides)
        {
            HallFurniture.Cord(s, Mauve, new[] { V(side * 0.12f, 0.12f, 0.1f), V(side * 0.09f, 0.03f, 0.08f), V(side * 0.02f, -0.012f, 0.085f) }, _ => 0.006f, 5);
            DrugParts.Egg(s, Mauve, V(side * 0.032f, -0.014f, 0.09f), V(0.032f, 0.018f, 0.011f), Quaternion.Euler(0f, 0f, side * 18f), 6, 9);
            HallFurniture.Cord(s, Mauve, new[] { V(0f, -0.014f, 0.09f), V(side * 0.018f, -0.07f, 0.115f), V(side * 0.03f, -0.14f, 0.12f) }, _ => 0.006f, 5);
        }
        s.Move(hat, neck, tilt, 0.95f);
        Aged(s, 733);
        model.Part("Guest", null, Vector3.zero, s);
        Strings(model, Ends(V(0.09f, SeatHigh + 0.41f, 0.33f), neck.y + 0.25f, 0.4f), 2.12f);
        return model.Save();
    }

    static GameObject ChildModel()
    {
        var model = new Model(Child);
        var s = new Sculpt();
        const float size = 0.72f;
        Body(s, Bottle, 3f, size);
        foreach (float side in Sides)
        {
            Leg(s, Grey.Times(0.8f), side, size);
            // One hand is held up, higher than a child can.
            Vector3 wrist = side > 0f ? V(0.16f, SeatHigh + 0.72f, 0.12f) : V(-0.12f, SeatHigh + 0.2f, 0.25f);
            Arm(s, Bottle, Linen, side, V(side * 0.13f, SeatHigh + 0.385f, 0f), side > 0f ? V(0.22f, SeatHigh + 0.5f, 0.05f) : V(-0.2f, SeatHigh + 0.2f, 0.05f), wrist, side > 0f ? V(-0.1f, 1f, 0.05f) : V(0.1f, -0.1f, 1f), side > 0f ? Vector3.forward : Vector3.down);
        }
        // A starched collar in pleats.
        TwoSided(s, Linen, 3, 65, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.045f, 0.128f, r);
            return V(Mathf.Cos(a) * wide, SeatHigh + 0.462f - 0.018f * r + 0.016f * r * Mathf.Sin(a * 16f), Mathf.Sin(a) * wide);
        }, (r, c) => 0.85f + 0.2f * Mathf.Sin(c * 32f * Mathf.PI));
        Vector3 neck = V(0f, SeatHigh + 0.485f, 0.005f);
        Quaternion tilt = Quaternion.Euler(-8f, 0f, -9f);
        Head(s, neck, tilt, 0.9f);
        s.Lathe(Velvet, neck + tilt * V(0f, 0.2f, 0f), tilt * V(0.08f, 1f, -0.05f), 18, H(0.076f, 0f), H(0.04f, 0.1f), H(0.0015f, 0.2f));
        DrugParts.Egg(s, Linen, neck + tilt * V(0.016f, 0.4f, -0.01f), Vector3.one * 0.022f, null, 6, 10);
        for (int i = 0; i < 5; i++) DrugParts.Egg(s, Brass, neck + tilt * (V(0f, 0.225f, 0f) + Quaternion.Euler(0f, i * 72f, 0f) * V(0f, 0f, 0.07f)), Vector3.one * 0.01f, null, 5, 8);
        Aged(s, 734);
        model.Part("Guest", null, Vector3.zero, s);
        Strings(model, new[] { V(0.16f, SeatHigh + 0.745f, 0.12f), V(-0.12f, SeatHigh + 0.222f, 0.25f), V(0.07f, neck.y + 0.15f, 0f), V(-0.07f, neck.y + 0.15f, 0f) }, 1.98f);
        return model.Save();
    }

    // The same wood, but its strings are cut. Its hands lie in its lap and it listens.
    static GameObject LooseModel()
    {
        var model = new Model(Loose);
        var s = new Sculpt();
        Body(s, Linen.Times(0.75f), 7f);
        Vector3 neck = V(0f, SeatHigh + 0.64f, 0.03f);
        Quaternion tilt = Quaternion.Euler(9f, 24f, 11f);
        foreach (float side in Sides)
        {
            Leg(s, Linen.Times(0.6f), side, 1f);
            Vector3 wrist = V(side * 0.085f, SeatHigh + 0.19f, 0.25f), temple = neck + tilt * V(side * 0.078f, 0.17f, 0f);
            Arm(s, Linen.Times(0.75f), Linen.Times(0.6f), side, V(side * 0.18f, SeatHigh + 0.52f, 0f), V(side * 0.27f, SeatHigh + 0.25f, 0.03f), wrist, V(-side * 0.35f, -0.12f, 0.8f), V(0f, -1f, 0f));
            HallFurniture.Cord(s, Hemp, new[] { wrist + Vector3.up * 0.02f, wrist + V(side * 0.03f, 0.05f, 0.01f), wrist + V(side * 0.06f, 0.01f, 0.03f), wrist + V(side * 0.075f, -0.05f, 0.04f) }, _ => 0.0035f, 4);
            HallFurniture.Cord(s, Hemp, new[] { temple, temple + V(side * 0.03f, 0.02f, 0f), temple + V(side * 0.045f, -0.06f, 0.01f), temple + V(side * 0.04f, -0.17f, 0.015f) }, _ => 0.0035f, 4);
        }
        Head(s, neck, tilt, 1f);
        Aged(s, 735);
        model.Part("Guest", null, Vector3.zero, s);
        return model.Save();
    }

    static void TwoSided(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<float, float, float> light)
    {
        HallFurniture.Soft(s, paint, rows, columns, at, light);
        HallFurniture.Soft(s, paint, rows, columns, (r, c) => at(r, 1f - c), (r, c) => light(r, 1f - c) * 0.8f);
    }

    // ---- What holds them

    // One beam with a bar above every pair of guests, on chains. Origin in the middle of the room, as high as it hangs.
    static GameObject RigModel()
    {
        var model = new Model(Rig);
        var s = new Sculpt();
        const float z = -1.7f;
        s.Beam(Oak, V(-3.9f, 0.06f, z), V(4.1f, 0.06f, z), 0.1f, 0.11f);
        foreach (float x in Seated.Select(g => g.x).Distinct())
        {
            s.Beam(Dark.Times(1.3f), V(x, -0.09f, z - 1.35f), V(x, -0.09f, z + 1.75f), 0.06f, 0.045f);
            // Bound to the beam with rope.
            foreach (float side in Sides)
                for (int i = 0; i < 3; i++) Lean.Cord(s, Hemp, 0.012f, 5, V(x + side * (0.075f + 0.02f * i), -0.14f, z), V(x + side * (0.08f + 0.02f * i), -0.02f, z - 0.125f), V(x + side * (0.075f + 0.02f * i), 0.18f, z - 0.1f), V(x + side * (0.075f + 0.02f * i), 0.18f, z + 0.1f), V(x + side * (0.08f + 0.02f * i), -0.02f, z + 0.125f), V(x + side * (0.075f + 0.02f * i), -0.14f, z));
        }
        foreach ((string _, float x, float z) g in Seated)
            for (int i = 0; i < 3; i++) Ironwork.Hoop(s, Hemp, V(g.x, -0.09f, g.z + SeatDeep - 0.02f + 0.02f * i), Vector3.forward, 0.068f, 0.011f, 12, 4);
        // Five strings that hold nobody any more, with their ends cut.
        for (int i = 0; i < 5; i++)
        {
            float x = -2.15f, at = -1.05f + 0.09f * i, low = -2.35f - 0.35f * Own(V(i, 0f, 0f), 736);
            Lean.Cord(s, Hemp, 0.0045f, 3, V(x, -0.13f, at), V(x + 0.01f * i, low / 2f, at + 0.015f), V(x + 0.05f * (i - 2), low, at));
        }
        foreach (float x in new[] { -2.8f, 2.8f }) Ironwork.Chain(s, Ironwork.Iron, V(x, 0.16f, z), V(x, 0.95f, z), 0.09f, 0.013f);
        model.Part("Cross", null, Vector3.zero, s);
        return model.Save();
    }

    // A box for one important guest, high on the wall. Origin on the wall, on the floor below its middle.
    static GameObject LogeModel()
    {
        var model = new Model(Loge);
        var s = new Sculpt();
        Paint gold = ThroneRoom.Gold.Times(0.6f);
        const float half = 1.3f, deep = 1.1f, rail = LogeHigh + 0.82f, top = 5.45f;
        // Seen from above it bows into the room.
        Vector3 Rim(float c, float y, float over = 0f)
        {
            float x = Mathf.Lerp(-1f, 1f, c), bow = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(x), 3.4f)), 0.42f);
            return V(x * (half + over), y, 0.02f + (deep + over) * bow);
        }
        const int around = 33;
        void Band(Paint paint, float y0, float over0, float y1, float over1) => HallFurniture.Soft(s, paint, 2, around, (r, c) => Rim(c, Mathf.Lerp(y1, y0, r), Mathf.Lerp(over1, over0, r)), (r, c) => 1f);
        Band(Oak, LogeHigh - 0.2f, 0f, LogeHigh - 0.13f, 0.05f);
        Band(gold, LogeHigh - 0.13f, 0.05f, LogeHigh - 0.08f, 0.05f);
        Band(Oak, LogeHigh - 0.08f, 0.05f, LogeHigh, 0f);
        HallFurniture.Soft(s, Paint.Of("#6a1f1f", 0.12f).With(Pattern.Painted, "#3a1011", 0.9f), 6, 49, (r, c) => Rim(c, Mathf.Lerp(rail - 0.06f, LogeHigh, r), 0.035f * Mathf.Sin(r * Mathf.PI)), (r, c) => 0.8f + 0.2f * Mathf.Sin(r * 3f));
        Band(gold, rail - 0.07f, 0f, rail - 0.05f, 0.05f);
        Band(Velvet, rail - 0.05f, 0.05f, rail, 0.045f);
        HallFurniture.Soft(s, Velvet.Times(1.15f), 3, around, (r, c) => Rim(1f - c, rail + 0.02f * Mathf.Sin(r * Mathf.PI), Mathf.Lerp(0.045f, -0.1f, r)), (r, c) => 1f);
        HallFurniture.Soft(s, Dark, 2, around, (r, c) => Rim(1f - c, Mathf.Lerp(rail, LogeHigh, r), -0.1f), (r, c) => 0.8f);
        // Floor and bottom.
        for (int i = 0; i < around - 1; i++)
        {
            float a = i / (around - 1f), b = (i + 1f) / (around - 1f);
            Vector3 Wall(float c, float y) => V(Mathf.Lerp(-half, half, c), y, 0f);
            Flat(s, Dark, Vector3.up, Rim(a, LogeHigh), Rim(b, LogeHigh), Wall(b, LogeHigh), Wall(a, LogeHigh));
            Flat(s, Oak, Vector3.down, Rim(a, LogeHigh - 0.2f), Rim(b, LogeHigh - 0.2f), Wall(b, LogeHigh - 0.2f), Wall(a, LogeHigh - 0.2f));
        }
        // Balusters of gilt over the front, some of them gone.
        for (int i = 1; i < 12; i++)
        {
            if (i == 4 || i == 9) continue;
            s.Lathe(gold, Rim(i / 12f, LogeHigh + 0.03f, 0.035f), Vector3.up, 9, H(0.03f, 0f), H(0.032f, 0.03f), H(0.016f, 0.06f), H(0.034f, 0.2f), H(0.024f, 0.36f), H(0.013f, 0.55f), H(0.026f, 0.66f), H(0.026f, 0.7f));
        }
        foreach (float side in Sides)
        {
            // Scrolls that carry it.
            float x = side * 0.85f;
            Vector3[] scroll = { V(x, LogeHigh - 0.2f, 0.95f), V(x, LogeHigh - 0.3f, 0.72f), V(x, LogeHigh - 0.34f, 0.42f), V(x, LogeHigh - 0.42f, 0.2f), V(x, LogeHigh - 0.6f, 0.1f), V(x, LogeHigh - 0.66f, 0.16f), V(x, LogeHigh - 0.58f, 0.21f) };
            HallFurniture.Cord(s, Oak, scroll, t => Mathf.Lerp(0.085f, 0.04f, t), 10);
            // Posts and curtains.
            float post = side * (half - 0.14f);
            s.Lathe(gold, V(post, rail, 0.72f), Vector3.up, 12, H(0.06f, 0f), H(0.05f, 0.05f), H(0.03f, 0.08f), H(0.035f, 0.5f), H(0.026f, top - rail - 0.3f), H(0.045f, top - rail - 0.26f), H(0.055f, top - rail - 0.2f));
            TwoSided(s, Velvet, 9, 33, (r, c) =>
            {
                float tied = 1f - 0.62f * Flesh.Bell(r - 0.68f, 0.24f), high = Mathf.Lerp(top - 0.28f, LogeHigh + 0.1f, r);
                return V(side * (half - 0.05f - c * 0.56f * tied), high, 0.6f + 0.05f * Mathf.Sin(c * 34f) * (0.5f + 0.5f * r) - 0.3f * (1f - c));
            }, (r, c) => Mathf.Lerp(0.5f, 1.15f, 0.5f + 0.5f * Mathf.Sin(c * 34f)));
            HallFurniture.Cord(s, gold, new[] { V(side * (half - 0.02f), LogeHigh + 0.95f, 0.36f), V(side * (half - 0.14f), LogeHigh + 0.9f, 0.68f), V(side * (half - 0.33f), LogeHigh + 0.94f, 0.6f) }, _ => 0.014f, 6);
        }
        // The roof with its swags; the dark behind it.
        Joinery.Board(s, Oak, -half - 0.06f, half + 0.06f, top - 0.2f, top - 0.06f, 0f, 0.86f);
        Joinery.Board(s, gold, -half - 0.1f, half + 0.1f, top - 0.06f, top, 0f, 0.92f);
        for (int i = 0; i < 4; i++)
        {
            float from = -half + i * half / 2f;
            TwoSided(s, Velvet, 5, 11, (r, c) => V(from + c * half / 2f, top - 0.2f - r * (0.1f + 0.2f * Mathf.Sin(c * Mathf.PI)), 0.84f + 0.04f * Mathf.Sin(r * 8f) * Mathf.Sin(c * Mathf.PI)), (r, c) => 0.75f + 0.35f * Mathf.Sin(r * 8f));
        }
        Flat(s, Crack, new WallFace(V(0f, 0f, 0.012f), Vector3.right, Vector3.forward), -half + 0.02f, half - 0.02f, LogeHigh, top - 0.2f);
        // A chair, seen above the rail; and glasses that somebody left on the velvet, aimed at the seats and not at the stage.
        foreach (float side in Sides)
        {
            Joinery.Board(s, Dark, -0.55f + side * 0.21f - 0.025f, -0.55f + side * 0.21f + 0.025f, LogeHigh, LogeHigh + 1.15f, 0.2f, 0.25f);
            Vector3 lens = Rim(0.62f, rail + 0.05f, -0.02f) + V(side * 0.026f, 0f, 0f);
            s.Lathe(Brass, lens - V(0f, 0f, 0.05f), V(0f, -0.3f, 1f), 12, H(0f, 0f), H(0.016f, 0.001f), H(0.015f, 0.05f), H(0.024f, 0.06f), H(0.026f, 0.1f), H(0.021f, 0.1f));
            s.Lathe(Glass, lens - V(0f, 0f, 0.05f), V(0f, -0.3f, 1f), 10, H(0.021f, 0.096f), H(0f, 0.098f));
        }
        Joinery.Board(s, Velvet, -0.75f, -0.35f, LogeHigh + 0.62f, LogeHigh + 1.1f, 0.22f, 0.27f);
        Joinery.Board(s, Velvet, -0.78f, -0.32f, LogeHigh + LogeSeat - 0.08f, LogeHigh + LogeSeat, 0.22f, 0.66f);
        s.Shade(0, (at, way, color) => color * Mathf.Lerp(0.55f, 1.05f, Field(at, 0.5f, 737)) * (way.y > 0.9f ? 0.7f : 1f));
        model.Part("Loge", null, Vector3.zero, s);
        return model.Save();
    }
}
