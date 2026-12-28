using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// What the Guest Comfort Room offers besides its rack: a place to wait, a chair, a bath and a sauna. Neat, folded and numbered, because the host thinks this is a spa.
public static partial class ComfortRoom
{
    public const string Waiting = "TortureRoom waiting row", Chair = "TortureRoom treatment chair", Trolley = "TortureRoom trolley", Bath = "TortureRoom bath", Sauna = "TortureRoom sauna things", Prices = "TortureRoom price list";

    public const float SeatHigh = 0.46f, BathHigh = 0.72f;
    // Of the robe that is not empty.
    const int Worn = 3;

    static readonly Paint Hide = Paint.Of("#40211a", 0.42f).With(Pattern.Leather, "#1c0c09", 3f), Split = Paint.Of("#6d6350", 0.03f).With(Pattern.Cloth, "#3a3327", 1f), Robe = Paint.Of("#6b6455", 0.03f).With(Pattern.Cloth, "#403a2f", 1f), Terry = Paint.Of("#756d5d", 0.03f).With(Pattern.Cloth, "#474133", 1.4f), Cast = Paint.Of("#2b2a2c", 0.4f, 0.45f).With(Pattern.Metal, "#151315", 2f), Dull = Paint.Of("#6a6c70", 0.55f, 0.65f).With(Pattern.Metal, "#33343a", 2f), Bright = Paint.Of("#9a7c44", 0.55f, 0.7f).With(Pattern.Metal, "#4d3b1c", 2.4f),
        Plate = Paint.Of("#8a8271", 0.6f), Ink = Paint.Of("#1a1416", 0.3f), Rose = Paint.Of("#7a3540", 0.5f), Velvet = Paint.Of("#3d0f18", 0.05f).With(Pattern.Cloth, "#1c060a", 2f), Pressed = Paint.Of("#1d070b", 0.03f), Dead = Paint.Of("#6e6a58", 0.2f).With(Pattern.Skin, "#38372a", 1f), Hair = Paint.Of("#0a0807", 0.35f), Slipper = Paint.Of("#5d4a45", 0.04f).With(Pattern.Cloth, "#2f2422", 1.4f), Hollow = Paint.Of("#060405", 0.02f),
        Stave = Paint.Of("#4a3426", 0.22f).With(Pattern.Wood, "#1c120c", 1f), Wet = Paint.Of("#1d1512", 0.95f), Rope = Paint.Of("#4a3c28", 0.03f), Green = Paint.Of("#5c7040", 0.5f), Rind = Paint.Of("#26361d", 0.5f), Foam = Paint.Of("#8a7f66", 0.35f), Paper = Paint.Of("#8c836d", 0.03f), Glass = Paint.Of("#3c4643", 0.92f), Tooth = Paint.Of("#a89a78", 0.45f), Brown = Paint.Of("#1c0807", 0.25f);

    public static GameObject[] All() => new[] { WaitingModel(), ChairModel(), TrolleyModel(), BathModel(), SaunaModel(), PricesModel() };

    // ---- What the room asks for

    // Four seats of 0.62 that look along +z, the rail with the robes behind them.
    public static RoomPlan.Piece WaitingRow(int seat, int below, Vector3 at, float turn) => DrugParts.Piece(Waiting, at, turn, new[] { DrugParts.Solid("Waiting row", -1.3f, 1.3f, 0f, SeatHigh, 0f, 0.5f), DrugParts.Solid("Waiting row", -1.3f, 1.3f, SeatHigh, 0.95f, -0.08f, 0.04f), DrugParts.Solid("Robes", -1.4f, 1.4f, 0f, 2.4f, -0.48f, -0.14f), DrugParts.Solid("Ticket stand", 1.42f, 1.74f, 0f, 1.25f, 0.04f, 0.36f) },
        new RoomPlan.Loot(seat, StashKind.Open, Size.Small, V(0.31f, SeatHigh + 0.012f, 0.24f), 15f), new RoomPlan.Loot(below, StashKind.Open, Size.Small, V(1.58f, 1.247f, 0.2f), 40f));

    public static RoomPlan.Piece TreatmentChair(Vector3 at, float turn) => DrugParts.Piece(Chair, at, turn, new[] { DrugParts.Solid("Treatment chair", -0.4f, 0.4f, 0f, 0.95f, -0.45f, 0.45f), DrugParts.Solid("Treatment chair", -0.3f, 0.3f, 0.5f, 1.55f, -0.85f, -0.3f), DrugParts.Solid("Treatment chair", -0.28f, 0.28f, 0f, 0.55f, 0.45f, 0.8f) });

    public static RoomPlan.Piece InstrumentTrolley(int below, Vector3 at, float turn) => DrugParts.Piece(Trolley, at, turn, new[] { DrugParts.Solid("Trolley", -0.38f, 0.38f, 0.78f, 0.88f, -0.24f, 0.24f), DrugParts.Solid("Trolley", -0.38f, 0.38f, 0f, 0.225f, -0.24f, 0.24f) },
        new RoomPlan.Loot(below, StashKind.Below, Size.Medium, V(0.12f, 0.228f, 0f), 20f));

    public static RoomPlan.Piece BathTub(Vector3 at, float turn) => DrugParts.Piece(Bath, at, turn, new[] { DrugParts.Solid("Bath", -0.83f, 0.83f, 0f, BathHigh, -0.48f, 0.48f), DrugParts.Solid("Bath steps", -0.28f, 0.28f, 0f, 0.31f, 0.48f, 0.72f), DrugParts.Solid("Bath steps", -0.28f, 0.28f, 0f, 0.16f, 0.72f, 0.95f) });

    public static RoomPlan.Piece SaunaThings(Vector3 at, float turn) => DrugParts.Piece(Sauna, at, turn, new[] { DrugParts.Solid("Sauna stool", -0.2f, 0.2f, 0f, 0.8f, 0.06f, 0.46f), DrugParts.Solid("Sauna bucket", -0.57f, -0.27f, 0f, 0.3f, 0.09f, 0.39f) });

    // ---- Shapes

    // The points between the given ones on a line that bends through all of them.
    static (Vector3 at, float wide, float front, float back)[] Bent(int count, params (Vector3 at, float wide, float front, float back)[] rings)
    {
        Vector3[] middles = rings.Select(p => p.at).ToArray(), sizes = rings.Select(p => V(p.wide, p.front, p.back)).ToArray();
        return Enumerable.Range(0, count).Select(i => i / (count - 1f)).Select(t => (at: Flesh.Bent(middles, t), size: Vector3.Max(Flesh.Bent(sizes, t), Vector3.one * 0.002f))).Select(p => (p.at, p.size.x, p.size.y, p.size.z)).ToArray();
    }

    static Vector3[] Line(int count, params Vector3[] path) => Curve(count, t => Flesh.Bent(path, t));

    static Color Dirty(Vector3 at, Color color, Vector3 middle, float size, float part) => Color.Lerp(color, Brown.Color, part * Mathf.SmoothStep(0f, 1f, 1.3f - ((at - middle).magnitude + 0.5f * size * (Field(at, size * 0.6f, 311) - 0.5f)) / size));

    // Dark below a robe, for who looks up from the floor.
    static void Below(Sculpt s, Vector3 middle, float wide, float deep) => s.Sheet(Hollow, (r, c) => (middle + V(Mathf.Cos(c * 2f * Mathf.PI) * wide * r, 0f, Mathf.Sin(c * 2f * Mathf.PI) * deep * r), Vector3.down), 2, 19);

    // On a hook, the hood fallen back or, when somebody is in it, over what looks at the floor.
    static void HangRobe(Sculpt s, Vector3 hook, float turn, bool isWorn)
    {
        int first = s.Count;
        float full = isWorn ? 1.35f : 1f, hem = isWorn ? 1.62f : 1.45f, seed = hook.x * 7f + 2f;
        Shrouded.Cover(s, Robe.Times(R(0.9f, 1.05f)), Bent(26, (V(0f, -0.02f, 0f), 0.02f, 0.02f, 0.02f), (V(0f, -0.09f, 0f), 0.06f, 0.05f, 0.04f), (V(0f, -0.16f, 0f), 0.17f, 0.075f * full, 0.06f), (V(0f, -0.3f, 0f), 0.205f, 0.09f * full, 0.07f), (V(0f, -0.62f, 0f), 0.165f, 0.075f * full, 0.06f), (V(0f, -0.72f, 0f), 0.15f, 0.07f * full, 0.06f), (V(0f, -0.95f, 0f), 0.2f, 0.09f * full, 0.075f), (V(0f, -hem, 0.01f), 0.225f, 0.1f * full, 0.085f)), 34, seed, 0.13f);
        Below(s, V(0f, 0.02f - hem, 0.01f), 0.22f, 0.095f);
        foreach (float side in Sides)
        {
            Vector3[] arm = { V(side * 0.15f, -0.19f, 0f), V(side * 0.22f, -0.34f, 0.01f), V(side * 0.25f, -0.58f, 0.03f), V(side * 0.245f, -0.8f, 0.05f) };
            Flesh.Cord(s, Robe, 12, 12, t => Flesh.Bent(arm, t), (t, c) => Mathf.Lerp(0.055f, 0.078f, t) * (1f + 0.07f * Mathf.Sin(c * 25f + 9f * t)), Vector3.forward, (at, n, t, c) => Robe.Color * (0.85f + 0.2f * Mathf.Sin(c * 25f + 9f * t)));
            s.Lathe(Hollow, V(side * 0.245f, -0.785f, 0.049f), V(0f, -1f, 0.09f), 12, H(0.074f, 0f), H(0f, 0f));
            Hoop(s, Robe.Times(1.1f), V(side * 0.245f, -0.79f, 0.05f), V(0f, 1f, -0.09f), 0.076f, 0.011f, 14, 5);
            // The shawl collar, and what hangs of the belt.
            s.Tube(Robe.Times(1.12f), Line(10, V(side * 0.055f, -0.1f, 0.03f), V(side * 0.075f, -0.22f, 0.088f * full), V(side * 0.045f, -0.44f, 0.096f * full), V(side * 0.004f, -0.7f, 0.082f * full)), t => 0.021f, 7);
            s.Tube(Robe.Times(0.85f), Line(8, V(side * 0.012f, -0.7f, 0.095f * full), V(side * 0.035f, -0.8f, 0.11f * full), V(side * 0.03f, -1f - 0.08f * side, 0.115f * full)), t => 0.012f, 6);
        }
        Ring(s, Robe.Times(0.85f), V(0f, -0.7f, 0.004f), Vector3.up, Vector3.right, 0.158f, 0.074f * full, 0.013f, 24, 6);
        if (isWorn)
        {
            // Hanging forward: the hood, and hair out of the dark in it.
            Shrouded.Cover(s, Robe, Bent(12, (V(0f, 0.07f, -0.02f), 0.02f, 0.02f, 0.02f), (V(0f, 0.045f, 0.02f), 0.085f, 0.1f, 0.08f), (V(0f, -0.05f, 0.045f), 0.108f, 0.12f, 0.1f), (V(0f, -0.15f, 0.04f), 0.1f, 0.1f, 0.09f), (V(0f, -0.2f, 0.02f), 0.09f, 0.06f, 0.07f)), 22, 2f, 0.06f);
            DrugParts.Egg(s, Hollow, V(0f, -0.09f, 0.125f), V(0.075f, 0.1f, 0.045f), Quaternion.Euler(24f, 0f, 0f), 8, 16);
            for (int i = 0; i < 22; i++)
            {
                float x = (i - 10.5f) * 0.0056f;
                Lean.Cord(s, Hair, Line(6, V(x, -0.05f, 0.15f), V(x * 1.15f, -0.15f, 0.166f), V(x * 1.05f + R(-0.012f, 0.012f), -0.2f - R(0f, 0.13f), 0.155f)), t => 0.0072f * (1f - 0.85f * t), 4);
            }
            foreach (float side in Sides) DrugParts.Hand(s, Dead, V(side * 0.246f, -0.81f, 0.055f), Vector3.down, V(-side, 0f, 0.2f), 0.35f, side);
        }
        else Shrouded.Cover(s, Robe.Times(0.92f), Bent(9, (V(0f, 0f, -0.03f), 0.03f, 0.02f, 0.02f), (V(0f, -0.08f, -0.035f), 0.085f, 0.045f, 0.05f), (V(0f, -0.2f, -0.05f), 0.1f, 0.05f, 0.06f), (V(0f, -0.29f, -0.05f), 0.04f, 0.03f, 0.05f)), 18, seed, 0.1f);
        (Vector3 worst, float size) = isWorn ? (V(0f, -hem, 0.05f), 0.3f) : (V(0.05f, -0.35f, 0.08f), 0.12f);
        s.Shade(first, (at, n, color) => Color.Lerp(Dirty(at, color, worst, size, 0.75f), Brown.Color, 0.25f * Mathf.Clamp01((-1.1f - at.y) / 0.4f)));
        s.Move(first, hook, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    // The toes along +z.
    public static void PutSlipper(Sculpt s, Vector3 at, float turn, bool isFull)
    {
        int first = s.Count;
        s.Box(Slipper.Times(0.6f), V(0f, 0.008f, 0f), V(0.043f, 0.008f, 0.125f), 0.03f, null, 3);
        s.Sheet(Slipper, (r, c) =>
        {
            float a = c * Mathf.PI, z = Mathf.Lerp(-0.005f, 0.122f, r), wide = 0.047f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(Mathf.Clamp01((z - 0.05f) / 0.076f), 2f))), high = 0.058f * (1f - 0.55f * r * r);
            return (V(Mathf.Cos(a) * wide, 0.012f + Mathf.Sin(a) * high, z), V(Mathf.Cos(a), Mathf.Sin(a), 0.5f * r).normalized);
        }, 7, 13);
        Lean.Cord(s, Slipper.Times(1.2f), Curve(10, t => V(Mathf.Cos(t * Mathf.PI) * 0.047f, 0.012f + Mathf.Sin(t * Mathf.PI) * 0.058f, -0.005f)), _ => 0.006f, 5);
        if (isFull)
        {
            DrugParts.Egg(s, Dead, V(0f, 0.045f, -0.055f), V(0.034f, 0.036f, 0.062f), null, 7, 12);
            Lean.Cord(s, Dead, Line(6, V(0f, 0.05f, -0.055f), V(0f, 0.12f, -0.06f), V(0f, 0.36f, -0.05f)), t => Mathf.Lerp(0.031f, 0.04f, t), 10);
            foreach (float side in Sides) DrugParts.Egg(s, Dead, V(side * 0.026f, 0.085f, -0.055f), V(0.013f, 0.015f, 0.015f), null, 5, 8);
        }
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static void Cuff(Sculpt s, Vector3 middle, Vector3 along, float size, bool isOpen)
    {
        Vector3 aside = Vector3.Cross(along, Vector3.up).normalized;
        float to = isOpen ? 0.44f : 0.75f;
        Vector3 Way(float t) => aside * Mathf.Cos(t * 2f * Mathf.PI) + Vector3.up * Mathf.Sin(t * 2f * Mathf.PI);
        foreach (float side in Sides)
            s.Sheet(side > 0f ? Hide.Times(1.3f) : Split, (r, c) => { Vector3 way = Way(Mathf.Lerp(-0.25f, to, r)); return (middle + way * (size + 0.004f * side) + along * ((c - 0.5f) * (0.053f - 0.003f * side)), way * side); }, 19, 3);
        s.Box(Bright, middle + Way(0.12f) * (size + 0.009f), V(0.016f, 0.006f, 0.02f), 0.004f, Quaternion.LookRotation(along, Way(0.12f)), 1);
    }

    static void Board(Sculpt s, WallFace f, float halfWide, float low, float high, Paint ground, Paint rim)
    {
        Block(s, ground, f, -halfWide, halfWide, low, high, 0f, 0.022f, 0.006f);
        foreach (float side in Sides)
        {
            float v = side < 0f ? low : high;
            Block(s, rim, f, side * halfWide - 0.022f, side * halfWide + 0.022f, low - 0.022f, high + 0.022f, -0.012f, 0.034f, 0.01f);
            Block(s, rim, f, -halfWide, halfWide, v - 0.022f, v + 0.022f, -0.012f, 0.034f, 0.01f);
        }
    }

    // ---- The row

    static GameObject WaitingModel()
    {
        Seed(2101);
        var model = new Model(Waiting);
        var s = new Sculpt();
        const float step = 0.62f;
        // Seen from the front, number 10 is on the left.
        float SeatAt(int i) => (1.5f - i) * step;
        Quaternion tilt = Quaternion.Euler(-9f, 0f, 0f);
        foreach (float z in new[] { 0.1f, 0.4f }) s.Tube(Cast, 0.018f, 10, V(-1.25f, SeatHigh - 0.05f, z), V(1.25f, SeatHigh - 0.05f, z));
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2f) * step;
            // Of cast iron: two feet, a rib and an arm that curls back.
            foreach (float side in Sides) s.Tube(Cast, Line(10, V(x, SeatHigh - 0.06f, 0.25f + side * 0.05f), V(x, 0.26f, 0.25f + side * 0.075f), V(x, 0.09f, 0.25f + side * 0.17f), V(x, 0.012f, 0.25f + side * 0.24f)), t => Mathf.Lerp(0.021f, 0.013f, t), 8);
            s.Tube(Cast, 0.013f, 8, V(x, 0.2f, 0.15f), V(x, 0.2f, 0.35f));
            s.Tube(Cast, Line(18, V(x, SeatHigh - 0.05f, 0.03f), V(x, 0.62f, 0f), V(x, 0.69f, 0.1f), V(x, 0.69f, 0.34f), V(x, 0.645f, 0.42f), V(x, 0.605f, 0.37f)), t => 0.013f, 8);
            s.Box(Oak, V(x, 0.708f, 0.23f), V(0.026f, 0.011f, 0.13f), 0.009f, null, 2);
        }
        for (int i = 0; i < 4; i++)
        {
            float x = SeatAt(i);
            Paint wood = Oak.Times(R(0.95f, 1.2f));
            float Seat(float t) => SeatHigh - 0.02f + 0.03f * Mathf.Pow(1f - t, 3f) - 0.012f * Mathf.Sin(t * Mathf.PI) - 0.03f * Mathf.Pow(t, 6f);
            for (int k = 0; k < 7; k++)
            {
                float t = k / 6f, slope = (Seat(Mathf.Min(1f, t + 0.05f)) - Seat(Mathf.Max(0f, t - 0.05f))) / 0.041f;
                s.Box(wood.Times(R(0.85f, 1.1f)), V(x, Seat(t), 0.035f + k * 0.068f), V(0.27f, 0.011f, 0.03f), 0.008f, Quaternion.Euler(-57f * slope, 0f, 0f), 1);
            }
            foreach (float side in Sides) s.Box(Cast, V(x + side * 0.2f, 0.68f, -0.018f), V(0.014f, 0.25f, 0.008f), 0.005f, tilt, 1);
            for (int k = 0; k < 3; k++) s.Box(wood.Times(R(0.85f, 1.1f)), V(x, 0.62f + k * 0.12f, -0.002f - k * 0.02f), V(0.265f, 0.043f, 0.01f), 0.009f, tilt, 2);
            var back = new WallFace(V(x, 0.86f, -0.032f), Vector3.left, tilt * Vector3.up, tilt * Vector3.forward);
            Stone(s, Plate, back, 0f, 0.012f, 0.005f, Enumerable.Range(0, 20).Select(k => k * Mathf.PI / 10f).Select(a => H(Mathf.Cos(a) * 0.075f, Mathf.Sin(a) * 0.05f)).ToArray());
            Write(s, Ink, (10 + i).ToString(), back.At(0f, 0f, 0.013f), back.Out, back.Up, 0.055f, 0.0045f);
        }
        // Number 10 left his hat, number 12 took off her shoes, and number 13 had to be held.
        Vector3 hat = V(SeatAt(0) - 0.02f, SeatHigh - 0.014f, 0.23f), tipped = V(0.05f, 1f, 0.03f);
        s.Lathe(Cast.Times(0.7f), hat, tipped, 28, H(0.15f, 0.006f), H(0.155f, 0.014f), H(0.1f, 0.018f), H(0.098f, 0.09f), H(0.086f, 0.115f), H(0.05f, 0.106f), H(0f, 0.1f));
        s.Lathe(Velvet, hat, tipped, 28, H(0.1035f, 0.02f), H(0.102f, 0.045f));
        foreach (float side in Sides)
        {
            int first = s.Count;
            s.Box(Hollow.Times(2f), V(0f, 0.007f, 0.02f), V(0.032f, 0.007f, 0.1f), 0.02f, null, 2);
            DrugParts.Egg(s, Hide.Times(0.7f), V(0f, 0.03f, 0.06f), V(0.034f, 0.03f, 0.065f), null, 7, 12);
            DrugParts.Egg(s, Hide.Times(0.7f), V(0f, 0.04f, -0.05f), V(0.031f, 0.045f, 0.045f), null, 7, 12);
            DrugParts.Egg(s, Hollow, V(0f, 0.062f, -0.03f), V(0.022f, 0.024f, 0.04f), null, 5, 10);
            s.Move(first, V(SeatAt(2) + side * 0.055f, 0f, 0.28f), Quaternion.Euler(0f, side * 6f, 0f), 1f);
        }
        float last = SeatAt(3);
        foreach (float side in Sides) Cuff(s, V(last + side * 0.31f, 0.7f, 0.3f), Vector3.forward, 0.05f, side < 0f);
        for (int i = 0; i < 4; i++) Lean.Stroke(s, Split, V(last + 0.302f + i * 0.0055f, 0.7196f, 0.25f), V(last + 0.3f + i * 0.0045f, 0.7196f, 0.13f + 0.02f * i), Vector3.up, 0.0013f);
        Smear(s, Dried, Line(14, V(last, 0.006f, 0.35f), V(last + 0.1f, 0.006f, 0.8f), V(last + 0.05f, 0.006f, 1.25f)), 0.09f);
        model.Part("Seats", null, Vector3.zero, s);

        var rail = new Sculpt();
        const float bar = 1.96f, behind = -0.32f;
        foreach (float side in Sides)
        {
            rail.Tube(Cast, 0.021f, 12, V(side * 1.36f, 0.02f, behind), V(side * 1.36f, 2.5f, behind));
            rail.Lathe(Cast, V(side * 1.36f, 0f, behind), Vector3.up, 24, H(0f, 0f), H(0.17f, 0f), H(0.17f, 0.02f), H(0.06f, 0.045f), H(0.03f, 0.1f), H(0f, 0.1f));
            DrugParts.Egg(rail, Bright, V(side * 1.36f, 2.53f, behind), V(0.034f, 0.04f, 0.034f), null, 8, 14);
        }
        rail.Tube(Cast, 0.017f, 12, V(-1.36f, bar, behind), V(1.36f, bar, behind));
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2f) * 0.55f;
            bool isWorn = i == Worn;
            rail.Tube(Bright, Line(12, V(x, bar - 0.01f, behind), V(x, bar - 0.07f, behind + 0.01f), V(x, bar - 0.115f, behind + 0.03f), V(x, bar - 0.09f, behind + 0.055f)), _ => 0.007f, 7);
            // The one that is worn hangs on nothing.
            HangRobe(rail, V(x, bar - (isWorn ? 0.17f : 0.1f), behind + (isWorn ? 0.02f : 0.03f)), isWorn ? 3f : R(-9f, 9f), isWorn);
            foreach (float side in Sides) PutSlipper(rail, V(x + side * 0.062f, 0f, behind + 0.03f), isWorn ? side * 7f : side * 2f + R(-3f, 3f), isWorn);
        }
        // Over their heads: who is next.
        var sign = new WallFace(V(0f, 2.3f, behind + 0.012f), Vector3.left, Vector3.forward);
        Board(rail, sign, 0.86f, -0.17f, 0.17f, Ink.Times(0.8f), Bright);
        Flat(rail, Ink.Times(0.8f), Vector3.back, sign.At(-0.86f, -0.17f), sign.At(0.86f, -0.17f), sign.At(0.86f, 0.17f), sign.At(-0.86f, 0.17f));
        Write(rail, Bright, "PLEASE WAIT", V(0f, 2.3f, behind + 0.009f), Vector3.back, Vector3.up, 0.115f, 0.0075f);
        foreach (float side in Sides) foreach (float y in new[] { 2.2f, 2.4f }) rail.Tube(Cast, 0.009f, 6, V(side * 0.88f, y, behind), V(side * 1.36f, y, behind));
        Write(rail, Bright, "NOW SERVING", sign.At(-0.22f, 0f, 0.026f), Vector3.forward, Vector3.up, 0.115f, 0.0075f);
        foreach (float side in Sides)
        {
            float u = 0.57f + side * 0.095f;
            Block(rail, Plate, sign, u - 0.085f, u + 0.085f, -0.125f, 0.125f, 0.02f, 0.036f, 0.008f);
            Write(rail, Ink, side < 0f ? "1" : "3", sign.At(u, 0f, 0.037f), Vector3.forward, Vector3.up, 0.17f, 0.013f);
        }
        model.Part("Robes", null, Vector3.zero, rail);

        // A drum on a stand that hands out numbers. The next one is out already.
        var stand = new Sculpt();
        Vector3 foot = V(1.58f, 0f, 0.2f);
        stand.Lathe(Cast, foot, Vector3.up, 24, H(0f, 0f), H(0.16f, 0f), H(0.16f, 0.02f), H(0.07f, 0.05f), H(0.026f, 0.12f), H(0.022f, 0.5f), H(0.034f, 0.53f), H(0.022f, 0.56f), H(0.022f, 1f), H(0.05f, 1.02f), H(0f, 1.02f));
        stand.Lathe(Rose, foot + V(0f, 1.13f, -0.055f), Vector3.forward, 32, H(0f, 0f), H(0.105f, 0f), H(0.115f, 0.01f), H(0.115f, 0.1f), H(0.105f, 0.11f), H(0f, 0.112f));
        stand.Lathe(Bright, foot + V(0f, 1.13f, 0.055f), Vector3.forward, 24, H(0.1f, 0f), H(0.1f, 0.008f), H(0.09f, 0.008f));
        stand.Box(Cast, foot + V(-0.09f, 1.07f, 0f), V(0.05f, 0.02f, 0.05f), 0.01f, Quaternion.Euler(0f, 0f, 24f), 2);
        foreach (float side in Sides) stand.Sheet(Paper.Times(side > 0f ? 1f : 0.7f), (r, c) => (foot + V(-0.13f - 0.075f * r, 1.055f - 0.075f * r * r + 0.0005f * side, (c - 0.5f) * 0.06f), V(-0.7f * r, 1f, 0f).normalized * side), 7, 2);
        Write(stand, Plate, "TAKE A", foot + V(0f, 1.155f, 0.066f), Vector3.forward, Vector3.up, 0.032f, 0.0026f);
        Write(stand, Plate, "NUMBER", foot + V(0f, 1.105f, 0.066f), Vector3.forward, Vector3.up, 0.032f, 0.0026f);
        Write(stand, Ink, "14", foot + V(-0.178f, 1.024f, 0f), V(-0.6f, 0.8f, 0f), V(0.8f, 0.6f, 0f), 0.03f, 0.0026f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 at = foot + V(R(-0.35f, -0.12f), 0.004f + i * 0.0006f, R(0.1f, 0.4f)), way = Quaternion.Euler(0f, R(0f, 180f), 0f) * Vector3.right;
            Lean.Stroke(stand, Paper.Times(R(0.6f, 0.95f)), at - way * 0.035f, at + way * 0.035f, Vector3.up, 0.02f);
        }
        model.Part("Tickets", null, Vector3.zero, stand);
        return model.Save();
    }

    // ---- The chair

    // Of a dentist or a barber. Origin on the floor below the seat, which looks along +z.
    static GameObject ChairModel()
    {
        Seed(2102);
        var model = new Model(Chair);
        var s = new Sculpt();
        s.Lathe(Cast, Vector3.zero, Vector3.up, 40, H(0f, 0f), H(0.36f, 0f), H(0.37f, 0.02f), H(0.34f, 0.045f), H(0.2f, 0.075f), H(0.13f, 0.12f), H(0.1f, 0.2f), H(0.1f, 0.26f), H(0.13f, 0.27f), H(0.13f, 0.3f), H(0.075f, 0.31f), H(0.075f, 0.42f), H(0f, 0.42f));
        Hoop(s, Bright, V(0f, 0.285f, 0f), Vector3.up, 0.132f, 0.009f, 32, 6);
        for (int i = 0; i < 8; i++) Rivet(s, Bright, Quaternion.Euler(0f, i * 45f, 0f) * V(0f, 0.043f, 0.3f), Vector3.up, 0.016f);
        // The pump that lifts it.
        s.Tube(Dull, Line(10, V(0.1f, 0.16f, 0f), V(0.24f, 0.15f, 0.05f), V(0.42f, 0.09f, 0.12f), V(0.5f, 0.085f, 0.14f)), _ => 0.013f, 8);
        s.Box(Hide.Times(0.6f), V(0.5f, 0.09f, 0.14f), V(0.05f, 0.014f, 0.035f), 0.012f, Quaternion.Euler(0f, 15f, 0f), 2);
        s.Box(Cast, V(0f, 0.44f, 0f), V(0.25f, 0.022f, 0.25f), 0.015f, null, 2);

        Quaternion flat = Quaternion.Euler(-90f, 0f, 0f), lean = Quaternion.Euler(-28f, 0f, 0f), shin = Quaternion.Euler(-38f, 0f, 0f);
        Vector3 hip = V(0f, 0.55f, -0.26f);
        Cushion(s, V(0f, 0.5f, 0.02f), flat, V(0.27f, 0.27f, 0.075f), 3, 3);
        Cushion(s, hip + lean * V(0f, 0.36f, 0f), lean, V(0.255f, 0.34f, 0.07f), 3, 4);
        Cushion(s, hip + lean * V(0f, 0.86f, 0.03f), lean, V(0.125f, 0.075f, 0.055f), 2, 1);
        Cushion(s, V(0f, 0.33f, 0.52f), shin, V(0.235f, 0.22f, 0.05f), 3, 2);
        foreach (float side in Sides)
        {
            s.Tube(Dull, 0.012f, 8, hip + lean * V(side * 0.07f, 0.66f, -0.03f), hip + lean * V(side * 0.07f, 0.86f, -0.02f));
            s.Tube(Cast, Line(14, V(side * 0.29f, 0.45f, -0.1f), V(side * 0.33f, 0.55f, -0.14f), V(side * 0.34f, 0.71f, -0.1f), V(side * 0.34f, 0.73f, 0.12f), V(side * 0.33f, 0.69f, 0.26f), V(side * 0.31f, 0.52f, 0.22f)), _ => 0.016f, 9);
            s.Box(Hide.Times(0.9f), V(side * 0.34f, 0.755f, 0.06f), V(0.044f, 0.02f, 0.19f), 0.018f, null, 3);
            Cuff(s, V(side * 0.34f, 0.8f, 0.17f), Vector3.forward, 0.058f, true);
            Cuff(s, V(side * 0.12f, 0.29f, 0.67f), shin * Vector3.up, 0.062f, side > 0f);
            s.Tube(Cast, 0.014f, 8, V(side * 0.2f, 0.44f, 0.22f), V(side * 0.2f, 0.2f, 0.62f));
        }
        // Iron around the forehead, with a screw at each side to keep one from nodding.
        Vector3 brow = hip + lean * V(0f, 0.88f, 0.15f);
        s.Tube(Dull, Curve(28, t => brow + lean * V(Mathf.Cos(t * Mathf.PI) * 0.115f, 0f, Mathf.Sin(t * Mathf.PI) * 0.12f - 0.09f)), _ => 0.0095f, 8);
        foreach (float side in Sides)
        {
            Vector3 at = brow + lean * V(side * 0.075f, 0f, -0.01f), way = lean * V(side, 0f, 0f);
            s.Tube(Dull, 0.0065f, 8, at, at + way * 0.13f);
            s.Lathe(Hide, at - way * 0.008f, way, 14, H(0f, 0f), H(0.018f, 0f), H(0.018f, 0.012f), H(0f, 0.012f));
            s.Box(Bright, at + way * 0.135f, V(0.006f, 0.026f, 0.008f), 0.004f, lean, 1);
        }
        // Where the leather gave way.
        void Torn(Vector3 at, Quaternion lie, float turn, float size)
        {
            Vector3 way = lie * Quaternion.Euler(0f, 0f, turn) * Vector3.right;
            Lean.Cord(s, Split, Curve(6, t => at + way * ((t - 0.5f) * 2f * size)), t => 0.012f * Mathf.Sin(t * Mathf.PI) + 0.001f, 7);
        }
        Torn(V(0.17f, 0.572f, 0.16f), flat, 30f, 0.06f);
        Torn(hip + lean * V(-0.16f, 0.5f, 0.069f), lean, 80f, 0.05f);
        // It drips here, from above.
        foreach ((float x, float z, float size) in new[] { (0.33f, 0.62f, 0.1f), (0.46f, 0.5f, 0.05f), (0.24f, 0.86f, 0.04f), (0.4f, 0.8f, 0.03f) }) Puddle(s, Dried, V(x, 0.007f, z), size, 0.9f);
        model.Part("Chair", null, Vector3.zero, s);
        var towels = new Sculpt();
        // For the next guest: a towel with a ribbon, and on it, where other hotels put a mint, a tooth.
        Towels(towels, V(0f, 0.565f, 0.03f), 8f, 2, Terry, 0.13f, 0.1f);
        towels.Box(Rose, V(0f, 0.637f, 0.03f), V(0.014f, 0.0715f, 0.1015f), 0.002f, Quaternion.Euler(0f, 8f, 0f), 1);
        towels.Lathe(Tooth, V(0f, 0.716f, 0.03f), V(0.8f, 0.35f, 0.2f), 10, H(0f, -0.016f), H(0.0045f, -0.01f), H(0.0075f, 0.002f), H(0.0085f, 0.012f), H(0.005f, 0.018f), H(0f, 0.015f));
        model.Part("Towels", null, Vector3.zero, towels);
        return model.Save();
    }

    // Buttoned leather. The front looks along +z of the turn.
    static void Cushion(Sculpt s, Vector3 middle, Quaternion turn, Vector3 half, int across, int up)
    {
        Vector2 Button(int i, int k) => H(((i + 0.5f) / across * 2f - 1f) * half.x, ((k + 0.5f) / up * 2f - 1f) * half.y);
        Vector2[] buttons = Enumerable.Range(0, across * up).Select(i => Button(i % across, i / across)).ToArray();
        Vector2 Rim(float t)
        {
            float cos = Mathf.Cos(t * 2f * Mathf.PI), sin = Mathf.Sin(t * 2f * Mathf.PI), square = Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 5f) + Mathf.Pow(Mathf.Abs(sin), 5f), -0.2f);
            return H(cos * square * half.x, sin * square * half.y);
        }
        Vector3 On(float r, float c)
        {
            // From its middle to the edge, and on to the middle of the back.
            float far = r < 0.72f ? r / 0.72f : (1f - r) / 0.28f;
            Vector2 at = Rim(c) * far;
            float high = half.z * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(far, 7f)), 0.45f);
            if (r < 0.72f) foreach (Vector2 button in buttons) high -= 0.03f * Flesh.Bell((at - button).magnitude, 0.036f);
            return middle + turn * V(at.x, at.y, r < 0.72f ? high : -0.4f * high);
        }
        Flesh.Hide(s, Hide, 24, 37, On, (at, n, r, c) => Hide.Color * Mathf.Lerp(0.55f, 1.35f, Field(at, 0.13f, 321)) * (r > 0.7f ? 0.7f : 1f));
        foreach (Vector2 button in buttons) Rivet(s, Bright, middle + turn * V(button.x, button.y, half.z - 0.03f), turn * Vector3.forward, 0.011f);
        s.Tube(Hide.Times(0.6f), Curve(36, t => middle + turn * (Vector3)Rim(t)), _ => 0.008f, 6);
    }

    // ---- The trolley

    // On four wheels, its front along +z. Everything has its own place in the velvet, and one place is empty.
    static GameObject TrolleyModel()
    {
        Seed(2103);
        var model = new Model(Trolley);
        var s = new Sculpt();
        const float top = 0.8f, lie = top + 0.018f;
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                s.Tube(Dull, 0.012f, 9, V(x * 0.35f, 0.1f, z * 0.21f), V(x * 0.35f, 0.88f, z * 0.21f));
                DrugParts.Egg(s, Bright, V(x * 0.35f, 0.892f, z * 0.21f), V(0.017f, 0.019f, 0.017f), null, 6, 10);
                Vector3 hub = V(x * 0.35f, 0.045f, z * 0.21f + 0.015f);
                s.Lathe(Cast.Times(0.6f), hub - Vector3.right * 0.011f, Vector3.right, 22, H(0f, 0f), H(0.03f, 0f), H(0.044f, 0.004f), H(0.044f, 0.018f), H(0.03f, 0.022f), H(0f, 0.022f));
                s.Tube(Dull, 0.007f, 6, V(x * 0.35f, 0.1f, z * 0.21f), hub + V(0.017f, 0.03f, 0f), hub + V(0.017f, 0f, 0f));
            }
        foreach (float y in new[] { 0.225f, top })
        {
            s.Box(Dull, V(0f, y - 0.008f, 0f), V(0.35f, 0.008f, 0.21f), 0.007f, null, 1);
            foreach (float z in Sides) s.Tube(Dull, 0.007f, 7, V(-0.35f, y + 0.045f, z * 0.21f), V(0.35f, y + 0.045f, z * 0.21f));
            foreach (float x in Sides) s.Tube(Dull, 0.007f, 7, V(x * 0.35f, y + 0.045f, -0.21f), V(x * 0.35f, y + 0.045f, 0.21f));
        }
        // Two sheets: the top, and what hangs over the front in soft folds.
        Flat(s, Velvet, Vector3.up, V(-0.335f, top + 0.011f, -0.195f), V(0.335f, top + 0.011f, -0.195f), V(0.335f, top + 0.011f, 0.2f), V(-0.335f, top + 0.011f, 0.2f));
        float Wave(float c) => Mathf.Sin(c * 31f) * 0.009f;
        s.Sheet(Velvet, (r, c) =>
        {
            float a = Mathf.Min(1f, r * 2.5f) * Mathf.PI / 2f, down = Mathf.Max(0f, r - 0.4f) / 0.6f;
            return (V((c * 2f - 1f) * 0.335f, top - 0.013f + 0.024f * Mathf.Cos(a) - 0.15f * down, 0.2f + 0.026f * Mathf.Sin(a) + Wave(c) * down), V(-Mathf.Cos(c * 31f) * 0.4f * down, Mathf.Cos(a), Mathf.Sin(a)).normalized);
        }, 9, 41);
        s.Tube(Bright, Curve(40, t => V((t * 2f - 1f) * 0.335f, top - 0.163f, 0.226f + Wave(t))), _ => 0.0045f, 5);

        void Handle(float x, Paint paint, float thick, float from, float to) => s.Lathe(paint, V(x, lie + 0.004f, from), Vector3.forward, 12, H(0f, 0f), H(thick, 0.004f), H(thick * 1.15f, 0.02f), H(thick * 0.8f, (to - from) * 0.5f), H(thick * 1.1f, to - from - 0.012f), H(0.004f, to - from), H(0f, to - from));
        void Pressing(float x, float half, float from, float to) => Flat(s, Pressed, Vector3.up, V(x - half, top + 0.0125f, from), V(x + half, top + 0.0125f, from), V(x + half, top + 0.0125f, to), V(x - half, top + 0.0125f, to));
        // Knives from small to large.
        for (int i = 0; i < 4; i++)
        {
            float x = -0.29f + i * 0.052f, length = 0.09f + i * 0.022f;
            Pressing(x, 0.015f, -0.11f - 0.01f * i, 0.16f);
            Handle(x, Bone.Times(0.5f), 0.0085f, 0.03f, 0.15f);
            Lean.Slab(s, Steel, V(x, lie + 0.004f, 0.03f - length / 2f), V(0.0075f + 0.0015f * i, length / 2f, 0.0018f), 0.0012f, Quaternion.Euler(-90f, 0f, 0f));
        }
        // Of the saw for small bones only the print is there.
        Pressing(-0.055f, 0.021f, -0.16f, 0.17f);
        Pressing(-0.024f, 0.012f, 0.09f, 0.165f);
        // Pliers.
        foreach (float side in Sides) s.Tube(Steel, Line(12, V(0.035f + side * 0.006f, lie, -0.13f), V(0.035f + side * 0.017f, lie, -0.09f), V(0.035f, lie + 0.002f, -0.045f), V(0.035f - side * 0.026f, lie, 0.04f), V(0.035f - side * 0.02f, lie, 0.14f)), t => Mathf.Lerp(0.006f, 0.0075f, t), 8);
        Rivet(s, Bright, V(0.035f, lie + 0.008f, -0.045f), Vector3.up, 0.009f);
        // Hooks, and a mirror on a stem as at the dentist.
        for (int i = 0; i < 3; i++)
        {
            float x = 0.1f + i * 0.036f, tip = i == 2 ? 0.0034f : 0.0012f;
            Handle(x, Dull, 0.0058f, 0.02f, 0.16f);
            s.Tube(Steel, Line(10, V(x, lie + 0.004f, 0.02f), V(x, lie + 0.004f, -0.09f), V(x + 0.004f, lie + 0.006f, -0.115f), V(x + 0.018f, lie + 0.012f, -0.12f)), t => Mathf.Lerp(0.0036f, tip, t), 7);
        }
        s.Lathe(Glass, V(0.194f, lie + 0.008f, -0.128f), V(0.1f, 1f, 0.1f), 18, H(0f, -0.003f), H(0.017f, -0.002f), H(0.017f, 0.002f), H(0f, 0.002f));
        // One dish with what came out today, and one with cotton wool for afterwards.
        foreach ((float z, bool isTeeth) in new[] { (-0.11f, true), (0.045f, false) })
        {
            Vector3 dish = V(0.275f, top + 0.011f, z);
            s.Lathe(Glass, dish, Vector3.up, 24, H(0f, 0f), H(0.03f, 0f), H(0.046f, 0.012f), H(0.05f, 0.03f), H(0.046f, 0.03f), H(0.04f, 0.014f), H(0f, 0.01f));
            for (int i = 0; i < (isTeeth ? 26 : 12); i++)
            {
                Vector3 at = dish + Vector3.up * R(0.014f, 0.034f) + Quaternion.Euler(0f, R(0f, 360f), 0f) * V(R(0f, 0.034f), 0f, 0f);
                if (isTeeth) s.Lathe(Tooth.Times(R(0.7f, 1f)), at, V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized, 7, H(0f, -0.011f), H(0.0035f, -0.006f), H(0.006f, 0.002f), H(0.0065f, 0.008f), H(0f, 0.01f));
                else DrugParts.Egg(s, i == 0 ? Dried : Terry.Times(1.1f), at, V(0.018f, 0.015f, 0.018f), null, 5, 8);
            }
        }
        Towels(s, V(-0.2f, 0.225f, 0f), 90f, 3, Terry.Times(0.9f), 0.17f, 0.1f);
        model.Part("Trolley", null, Vector3.zero, s);
        return model.Save();
    }
}
