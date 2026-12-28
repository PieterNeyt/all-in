using System.Linq;
using UnityEngine;
using static Stonework;

// The breathing corridor: dim red light, and tapestries with something behind them. BreathingWalls lets them swell.
public static class BreathingCorridor
{
    public const string Name = "Breathing corridor", TapestryName = "Tapestry";
    const string LanternName = "Breathing lantern", HideName = "Breathing curtain";
    const float Half = 1.5f, End = 6f, Spring = 2.95f, Top = 4.1f, Dado = 0.5f, Wide = 1.7f, High = 2.45f, HungAt = 2.75f, Swells = 0.2f;

    static readonly Paint Wall = Paint.Of("#3b2526", 0.12f).With(Pattern.Plaster, "#1f1213", 1f), Low = Paint.Of("#2a1a1a", 0.3f).With(Pattern.Masonry, "#140b0b", 1f), Flag = Paint.Of("#3a2a2a", 0.35f).With(Pattern.Masonry, "#1a1111", 1.3f), Vault = Paint.Of("#2f2020", 0.06f).With(Pattern.Masonry, "#170e0e", 0.95f),
        Cloth = Paint.Of("#6a1f22", 0.06f).With(Pattern.Weave, "#2c0c10", 2f), Gold = Paint.Of("#8c6a32", 0.25f), Rod = Paint.Of("#24170f", 0.4f), Glass = Paint.Of("#8f1512", 0.6f, 0f, 0.6f),
        Lip = Paint.Of("#6a3a36", 0.35f).With(Pattern.Skin, "#331615", 1f), Raw = Paint.Of("#5a0c0e", 0.8f).With(Pattern.Meat, "#1c0304", 3f), Vein = Paint.Of("#43202b", 0.45f), Thread = Paint.Of("#0e0a09", 0.25f), Blood = Paint.Of("#2a0506", 0.85f), Dead = Paint.Of("#4d4f45", 0.08f).With(Pattern.Skin, "#23251f", 1f), Wood = Paint.Of("#3a271a", 0.2f).With(Pattern.Wood, "#180e08", 1.4f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);
    static readonly (bool isLeft, float at)[] Tapestries = { (true, -3.6f), (true, 3.6f), (false, -3.6f), (false, 3.6f) };
    static readonly StraightWay.Arm Out = new StraightWay.Arm(1f, 0f, 1.5f);
    static readonly float[] Lanterns = { -2.6f, 2.6f };
    const float ArmAt = -5.25f, KitAt = -1.95f, GapAt = 0.35f, Between = 0.36f;

    public static readonly RoomPlan Plan = StraightWay.Plan(Name, Half, End, Top, Out, Lanterns.Select((z, i) => new RoomPlan.Lamp("Red light " + (i + 1), "#ff4a32", V(0f, Top - 0.02f - StraightWay.Drop, z), 7f, 9f, i == 0)).Append(new RoomPlan.Lamp("Red light of the arm", "#ff4a32", Out.In(Half, Top - 0.02f - StraightWay.Drop), 5.5f, 9f)).ToArray(),
            Lanterns.Select(z => new RoomPlan.Spot(LanternName, V(0f, Top - 0.02f, z))).Append(new RoomPlan.Spot(LanternName, Out.In(Half, Top - 0.02f))).ToArray())
        .With(new RoomPlan.Piece { Solid = new[] { new RoomPlan.Box("Footstool", Right.At(KitAt, 0.12f, 0.24f), V(0.3f, 0.24f, 0.42f)), new RoomPlan.Box("Arm", Left.At(ArmAt, 1.4f, 0.2f), V(0.4f, 0.2f, 0.16f)) } })
        .With(Hideouts.Curtain(Left.At(0f, 0f), Left.Turn, HideName), Hideouts.Shelf(1, Right.At(-1.8f, 1.2f), Right.Turn), Hideouts.Ledge(2, Right.At(1.8f, 0.95f), Right.Turn), Hideouts.WoodenBench(3, Left.At(-1.9f, 0f), Left.Turn), Hideouts.RolledCarpet(4, Left.At(1.9f, 0f), Left.Turn),
            Hideouts.SideTable(5, 6, Left.At(5.1f, 0f), Left.Turn));

    public static GameObject Build()
    {
        Seed(54);
        var model = new Model(Name);
        var s = new Sculpt();
        StraightWay.Shell(s, Half, End, Spring, Top, Flag, Low, Vault);
        StraightWay.Wall(s, Left, End, Dado, Spring, Low, Wall, Low.Times(1.2f));
        StraightWay.Wall(s, Right, End, Dado, Spring, Low, Wall, Low.Times(1.2f), Out.Mouth.Around);
        StraightWay.Branch(s, Out, Half, Dado, Spring, Top, Flag, Low, Wall, Low.Times(1.2f), Vault, Low.Times(1.6f));
        foreach ((bool isLeft, float at) in Tapestries)
        {
            WallFace f = isLeft ? Left : Right;
            s.Beam(Rod, f.At(at - Wide / 2f - 0.1f, HungAt, 0.05f), f.At(at + Wide / 2f + 0.1f, HungAt, 0.05f), 0.035f, 0.035f);
        }
        model.Part("Corridor", null, Vector3.zero, s);
        for (int i = 0; i < Tapestries.Length; i++)
        {
            WallFace f = Tapestries[i].isLeft ? Left : Right;
            model.Part($"{TapestryName} {i + 1}", null, f.At(Tapestries[i].at, HungAt, 0.02f), Tapestry(i), Quaternion.Euler(0f, f.Turn, 0f));
        }
        void Group(string name, Vector3 at, float turn, System.Action<Sculpt> what)
        {
            var part = new Sculpt();
            what(part);
            model.Part(name, null, at, part, Quaternion.Euler(0f, turn, 0f));
        }
        // Named as one of the tapestries, so that it breathes with them.
        model.Part($"{TapestryName} above", null, V(0f, Top, 0f), Seam(), Quaternion.Euler(90f, 0f, 0f));
        foreach (float side in Sides) Group("Veins", Vector3.zero, 0f, p => { foreach ((float z, float low) in side < 0f ? new[] { (-2.35f, 0.7f), (-1.2f, 0.65f), (1.35f, 0.5f), (4.95f, 0.9f) } : new[] { (-5.3f, 0.6f), (-1.75f, 1.35f), (1.7f, 1.1f), (5.0f, 0.4f) }) Veins(p, side, z, z * 3.1f, low); });
        Group("Arm", Left.At(ArmAt, 0f), Left.Turn, Stuck);
        Group("Sewing things", Right.At(KitAt, 0f), Right.Turn, Kit);
        Group("Last thread", Vector3.zero, 0f, Hanging);
        return model.Save();
    }

    // How far below the top the vault lies there; and any place on the skin of the corridor, up along the wall and on over the vault.
    static readonly Vector2[] Bow = new Arch(0f, Half, 0f, Spring, Top).Curve(8);
    static float Drop(float x)
    {
        x = Mathf.Min(Mathf.Abs(x), Half - 0.001f);
        int i = 4;
        while (Bow[i + 1].x < x) i++;
        return Top - Mathf.Lerp(Bow[i].y, Bow[i + 1].y, Mathf.InverseLerp(Bow[i].x, Bow[i + 1].x, x));
    }

    static (Vector3 at, Vector3 out_) Skin(float side, float z, float up)
    {
        if (up <= Spring) return (V(side * Half, up, z), V(-side, 0f, 0f));
        int i = 4;
        while (i < 7 && Bow[i + 1].y > up) i++;
        Vector2 a = Bow[i], b = Bow[i + 1];
        return (V(side * Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.y, b.y, up)), up, z), V(-side * (a.y - b.y), a.x - b.x, 0f).normalized);
    }

    // Somebody sewed the vault up, and it came open again. Its origin is on the ridge: x aside, y along the corridor, z down; made deeper it swells, as the tapestries do.
    static Sculpt Seam()
    {
        var s = new Sculpt();
        const float end = 5.75f, half = 0.42f;
        float Open(float y) => 0.012f + 0.15f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow((y - GapAt) / 1.25f, 2f)), 1.4f);
        float Wander(float y) => 0.035f * Mathf.Sin(y * 1.7f) + 0.014f * Mathf.Sin(y * 5.3f);
        float Pinch(float y) => Open(y) > 0.07f ? 0f : Flesh.Bell(Mathf.Repeat(y / Between + 0.5f, 1f) - 0.5f, 0.17f);
        (int rows, int columns) = (260, 33);
        HallFurniture.Soft(s, Lip, rows, columns, (r, c) =>
        {
            float y = Mathf.Lerp(end, -end, r), open = Open(y), side = Mathf.Sign(c - 0.5f), t = Mathf.Abs(c - 0.5f) * 2f;
            // Half of the points on the lips.
            float x = t < 0.3f ? open * t / 0.3f : t < 0.75f ? open + 0.12f * (t - 0.3f) / 0.45f : Mathf.Lerp(open + 0.12f, half, (t - 0.75f) / 0.25f);
            float lip = (0.1f + 0.45f * open) * Flesh.Bell(x - open - 0.035f, 0.05f) * (1f - 0.35f * Pinch(y)) * (0.9f + 0.2f * Flesh.Noise(V(x, y, 0f), 7f));
            float deep = 0.72f * Drop(x) + lip + (t < 0.3f ? 0.09f * Mathf.Clamp01(open / 0.05f) * (1f - t / 0.3f) + 0.02f * Mathf.Sin(y * 21f + 6f * x) * Mathf.Clamp01(open / 0.1f) : 0f) + 0.045f * Mathf.Clamp01(1f - x / 0.32f);
            return V(side * x + Wander(y), y, deep);
        }, (r, c) => 1f);
        s.Shade(0, (p, n, now) =>
        {
            float open = Open(p.y), x = Mathf.Abs(p.x - Wander(p.y)), raw = Flesh.Step(open + 0.045f, open + 0.005f, x), wide = Mathf.Clamp01(open / 0.09f);
            Color skin = Color.Lerp(now, Vault.Color * 1.3f, Flesh.Step(open + 0.07f, open + 0.17f, x)) * (0.7f + 0.5f * Flesh.Noise(p, 9f));
            return Color.Lerp(skin, Raw.Color * Mathf.Lerp(0.8f + 0.7f * Flesh.Noise(p, 24f), 0.12f, wide * Flesh.Step(open * 0.75f, open * 0.2f, x)), raw * (0.55f + 0.45f * wide));
        });
        for (float y = -Mathf.Floor(end / Between) * Between; y < end; y += Between)
        {
            float open = Open(y), lean = 0.03f * Mathf.Sin(y * 11f);
            Vector3 On(float x, float up) => V(x + Wander(y), y + lean * Mathf.Sign(x) * Mathf.Clamp01(Mathf.Abs(x) * 20f), 0.72f * Drop(Mathf.Abs(x)) + up);
            float far = open + 0.115f;
            foreach (float side in Sides)
            {
                Vector3 hole = On(side * far, 0.035f);
                s.Lathe(Raw.Times(0.5f), hole + V(0f, 0f, 0.012f), Vector3.forward, 8, H(0.02f, -0.02f), H(0.014f, 0.006f), H(0f, 0.004f));
                // Across the gap they tore, and what is left hangs down.
                if (open > 0.07f) s.Tube(Thread, new[] { hole, On(side * (open + 0.03f), 0.13f + 0.4f * open), hole + V(-side * 0.09f, 0.01f, 0.24f), hole + V(-side * 0.075f, 0.03f, 0.34f + 0.05f * Mathf.Sin(y * 9f + side)) }, t => Mathf.Lerp(0.0085f, 0.004f, t), 5);
            }
            if (open <= 0.07f) s.Tube(Thread, 0.0085f, 6, On(-far, 0.02f), On(-far * 0.72f, 0.085f), On(-far * 0.3f, 0.13f), On(far * 0.3f, 0.13f), On(far * 0.72f, 0.085f), On(far, 0.02f));
        }
        return s;
    }

    // From the seam down over both walls, thinner and thinner.
    static void Veins(Sculpt s, float side, float z, float seed, float low)
    {
        void Grow(float from, float up, float down, float size, float slant, int depth, float own)
        {
            const int points = 15;
            float At(float t) => from + slant * t + 0.07f * Mathf.Sin(t * 9f + own) * (0.3f + t) + 0.03f * Mathf.Sin(t * 23f + 2f * own);
            var path = Enumerable.Range(0, points).Select(i => { float t = i / (points - 1f); (Vector3 at, Vector3 out_) = Skin(side, At(t), Mathf.Lerp(up, down, t)); return at + out_ * size * 0.25f; }).ToArray();
            s.Tube(Vein.Times(1f + 0.25f * Mathf.Sin(own)), path, t => size * Mathf.Lerp(1f, 0.3f, t) * (1f + 0.16f * Mathf.Sin(t * 31f + own)), 7);
            if (depth == 0) return;
            for (int i = 0; i < 3; i++)
            {
                float t = 0.25f + 0.2f * i, way = i % 2 == 0 ? 1f : -1f, start = Mathf.Lerp(up, down, t);
                Grow(At(t), start, Mathf.Max(0.3f, start - Mathf.Lerp(0.6f, 1.1f, Own(V(own, i, 0f), 221))), size * 0.55f, way * Mathf.Lerp(0.18f, 0.42f, Own(V(own, i, 1f), 222)), depth - 1, own * 1.7f + i);
            }
        }
        Grow(z, 3.95f, low, 0.034f, 0.25f * Mathf.Sin(seed), 1, seed);
    }

    // It came through the plaster up to the elbow, and then the plaster closed. Origin on the wall, on the floor, it looks along +z.
    static void Stuck(Sculpt s)
    {
        const float high = 1.42f;
        // Skin of the wall that went along.
        HallFurniture.Soft(s, Wall, 12, 25, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, far = Mathf.Lerp(0.25f, 0.043f, Mathf.Sqrt(r)), ply = 1f + 0.05f * Mathf.Sin(a * 6f + 1f) * Mathf.Sin(r * Mathf.PI);
            return V(-Mathf.Cos(a) * far * ply, high + Mathf.Sin(a) * far * ply, 0.002f + 0.14f * r * r);
        }, (r, c) => Mathf.Lerp(1f, 0.55f, r) * (1f + 0.2f * Mathf.Sin(c * 12f * Mathf.PI + 1f) * r));
        Vector3 wrist = V(0.05f, high - 0.015f, 0.37f);
        new Volume().Limb(V(0f, high, 0.06f), V(0.02f, high + 0.012f, 0.2f), 0.04f, 0.042f).Limb(V(0.02f, high + 0.012f, 0.2f), wrist, 0.042f, 0.025f).Skin(s, Dead, 0.014f);
        int hand = s.Count;
        Shrouded.Hand(s, Vector3.zero, Quaternion.identity);
        Ironwork.Hoop(s, Gold, V(0.0125f, -0.118f, 0.009f), V(0f, 1f, -0.25f), 0.0115f, 0.0025f, 12, 4);
        s.Move(hand, wrist, Quaternion.Euler(-32f, 18f, 8f), 1f);
        for (int i = 0; i < 5; i++)
        {
            float x = -0.03f + 0.02f * i, low = high - 0.25f - 0.5f * Own(V(i, 0f, 0f), 231);
            Flat(s, Blood, Vector3.forward, V(x - 0.006f, high - 0.12f, 0.004f), V(x + 0.006f, high - 0.12f, 0.004f), V(x + 0.004f, low + 0.03f, 0.004f), V(x + 0.006f, low + 0.01f, 0.004f), V(x, low, 0.004f), V(x - 0.006f, low + 0.01f, 0.004f), V(x - 0.004f, low + 0.03f, 0.004f));
        }
    }

    // What it was sewn with. The one who did it is not here any more.
    static void Kit(Sculpt s)
    {
        const float high = 0.23f, z = 0.24f;
        s.Box(Wood, V(0f, high - 0.012f, z), V(0.21f, 0.014f, 0.15f), 0.008f, null, 2);
        foreach (float x in Sides) foreach (float d in Sides) s.Tube(Wood.Times(0.8f), 0.014f, 6, V(x * 0.15f, high - 0.02f, z + d * 0.1f), V(x * 0.185f, 0f, z + d * 0.13f));
        // A spool as for a sail.
        Vector3 spool = V(-0.1f, high + 0.002f, z - 0.02f);
        s.Lathe(Wood.Times(1.7f), spool, Vector3.up, 16, H(0.05f, 0f), H(0.05f, 0.012f), H(0.02f, 0.016f), H(0.02f, 0.114f), H(0.05f, 0.118f), H(0.05f, 0.13f), H(0.008f, 0.13f), H(0.008f, 0.1f));
        s.Lathe(Thread, spool, Vector3.up, 16, H(0.03f, 0.016f), H(0.042f, 0.022f), H(0.044f, 0.06f), H(0.04f, 0.108f), H(0.03f, 0.114f));
        for (int i = 0; i < 7; i++) Ironwork.Hoop(s, Thread.Times(2.2f), spool + V(0f, 0.025f + i * 0.0135f, 0f), V(0.03f * Mathf.Sin(i * 2f), 1f, 0.03f), 0.0435f, 0.003f, 16, 4);
        // A cushion with needles as long as a hand.
        s.Sheet(Cloth, (r, c) => { float a = c * 2f * Mathf.PI, b = r * Mathf.PI / 2f; Vector3 n = V(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); return (V(0.06f, high, z + 0.05f) + V(n.x * 0.05f, n.y * 0.035f, n.z * 0.045f), n); }, 6, 17);
        for (int i = 0; i < 5; i++) Needle(s, V(0.06f, high + 0.025f, z + 0.05f) + Quaternion.Euler(0f, i * 72f, 0f) * V(0.018f, 0f, 0f), Quaternion.Euler(0f, i * 72f, 0f) * V(0.35f, 1f, 0.1f), 0.1f + 0.012f * i);
        // Scissors, open, and wet to the handles.
        foreach (float side in Sides)
        {
            Quaternion turn = Quaternion.Euler(0f, 40f + side * 14f, 0f);
            Vector3 joint = V(0.14f, high + 0.007f + 0.002f * side, z - 0.06f);
            s.Prism(Ironwork.Steel.Times(0.5f), joint, H(0.0015f, 0.009f), joint + V(0f, 0.12f, 0f), H(0.0012f, 0.001f), turn * Quaternion.Euler(0f, 0f, 90f));
            s.Tube(Ironwork.Iron, 0.004f, 5, joint, joint + turn * V(0.06f, 0f, side * 0.01f));
            Ironwork.Ring(s, Ironwork.Iron, joint + turn * V(0.085f, 0f, side * 0.016f), Vector3.up, turn * Vector3.right, 0.026f, 0.017f, 0.004f, 12, 5);
        }
        // Rags on the floor.
        HallFurniture.Soft(s, Paint.Of("#6b6250", 0.05f).With(Pattern.Cloth, "#2f2a20", 1f), 12, 17, (r, c) => { float x = (c - 0.5f) * 0.34f, d = (0.5f - r) * 0.24f; return V(0.37f + x, 0.006f + 0.05f * Mathf.Max(0f, 1f - x * x / 0.03f - d * d / 0.016f) * (0.8f + 0.5f * Mathf.Sin(x * 40f + d * 25f)), 0.3f + d); }, (r, c) => 0.8f + 0.3f * Mathf.Sin(c * 13f + r * 6f));
        StraightWay.Blot(s, Blood, new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up), 0.36f, -0.34f, 0.011f, 0.15f, 0.1f, 2f);
    }

    static void Needle(Sculpt s, Vector3 at, Vector3 way, float length) => s.Lathe(Ironwork.Steel, at, way, 6, H(0f, 0f), H(0.0024f, length * 0.35f), H(0.0026f, length * 0.9f), H(0.0034f, length * 0.95f), H(0f, length));

    // The last thread still hangs from it, with the needle at the height of a face.
    static void Hanging(Sculpt s)
    {
        const float x = 0.12f, z = GapAt + 0.75f;
        s.Tube(Thread, Enumerable.Range(0, 9).Select(i => V(x + 0.012f * Mathf.Sin(i * 1.3f), Mathf.Lerp(3.98f, 1.98f, i / 8f), z + 0.01f * Mathf.Sin(i * 2.1f))).ToArray(), _ => 0.0045f, 5);
        s.Tube(Ironwork.Steel, new[] { V(x + 0.01f, 1.99f, z), V(x + 0.018f, 1.94f, z), V(x + 0.012f, 1.88f, z), V(x - 0.012f, 1.835f, z) }, t => Mathf.Lerp(0.0045f, 0.0007f, t * t), 6);
        StraightWay.Blot(s, Blood, new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), 0.05f, GapAt, 0.007f, 0.24f, 0.42f, 0.6f);
        foreach ((float u, float v, float size) in new[] { (0.34f, GapAt + 0.4f, 0.05f), (-0.28f, GapAt - 0.35f, 0.035f), (0.2f, GapAt - 0.62f, 0.045f), (-0.12f, GapAt + 0.72f, 0.03f) }) StraightWay.Blot(s, Blood, new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up), u, v, 0.007f, size, size, u * 9f);
    }

    // The origin is in the middle of its rod, on the wall: made deeper it swells.
    static Sculpt Tapestry(int which)
    {
        var s = new Sculpt();
        Vector3 At(float r, float c, float edge) => V((c - 0.5f) * (Wide - edge), -High * r - 0.02f * Mathf.Abs(Mathf.Sin(c * 14f)) * r, 0.03f + Swells * Mathf.Sin(c * Mathf.PI) * Mathf.Sin(Mathf.Pow(r, 0.8f) * Mathf.PI) + 0.012f * Mathf.Sin(c * 16f + which) * r + (edge > 0f ? 0.014f : 0f));
        HallFurniture.Soft(s, Cloth, 18, 29, (r, c) => At(r, c, 0f), (r, c) => 0.75f + 0.35f * Mathf.Sin(c * Mathf.PI) + 0.12f * Mathf.Sin(c * 16f + which));
        foreach (float side in Sides) HallFurniture.Soft(s, Gold, 18, 3, (r, c) => At(r, 0.5f + side * 0.44f + (c - 0.5f) * 0.05f, 0.01f), (r, c) => 0.8f);
        return s;
    }

    public static GameObject[] Things() => new[] { StraightWay.Lantern(LanternName, Glass), Hideouts.CurtainModel(HideName, Cloth) };
}
