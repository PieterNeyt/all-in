using System.Linq;
using UnityEngine;
using static Stonework;

// The boot corridor: three rooms that nobody leaves, and before every door the boots of a knight. WalkingBoots moves a pair behind your back.
public static class BootCorridor
{
    public const string Name = "Boot corridor", BootsName = "Boot corridor boots";
    const string CurtainName = "Boot corridor curtain";
    const float Half = 1.5f, End = 6f, Spring = 2.95f, Top = 4.1f, Dado = 1.05f, DoorHalf = 0.48f, DoorHigh = 2.1f, NicheDeep = 0.28f, HeapAt = -1.9f, PolishAt = -4.85f;

    static readonly Paint Wall = Paint.Of("#5a3a2e", 0.12f).With(Pattern.Flowers, "#3b231b", 4f), Low = Paint.Of("#33231a", 0.4f).With(Pattern.Wood, "#1a100a", 1.4f), Flag = Paint.Of("#3a2a1e", 0.35f).With(Pattern.Wood, "#1a100a", 1.6f), Vault = Paint.Of("#6a6052", 0.1f).With(Pattern.Plaster, "#423a2f", 1f),
        Line = Paint.Of("#24170f", 0.4f).With(Pattern.Wood, "#110a06", 1.4f), Door = Paint.Of("#40291a", 0.35f).With(Pattern.Wood, "#1c100a", 1.2f), Worn = Paint.Of("#4e1a1c", 0.05f).With(Pattern.Cloth, "#241012", 1f), Hem = Paint.Of("#7a6231", 0.2f), Brass = Paint.Of("#a5833f", 0.6f, 0.8f),
        Dark = Paint.Of("#0a0706", 0.05f), Cloth = Paint.Of("#2c3a2c", 0.04f).With(Pattern.Cloth, "#141c14", 0.8f), Dead = Paint.Of("#8f8570", 0.18f).With(Pattern.Skin, "#5a4f42", 1f), Meat = Paint.Of("#5a0f10", 0.7f).With(Pattern.Meat, "#22050a", 4f), Blood = Paint.Of("#2a0807", 0.55f), Oxide = Paint.Of("#3a0c0a", 0.6f), Chalk = Paint.Of("#8e887b", 0.02f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);
    static readonly (bool isLeft, float at)[] Doors = { (true, -3.7f), (true, 3f), (false, 3.4f) }, Niches = { (true, -1.9f), (false, 0.5f) };
    static readonly StraightWay.Arm Out = new StraightWay.Arm(1f, -1.5f, 1.2f);
    static WallFace Of(bool isLeft) => isLeft ? Left : Right;
    static Arch NicheAt(float u) => new Arch(u, 0.28f, 1.2f, 1.7f, 2.05f);

    public static readonly RoomPlan Plan = StraightWay.Plan(Name, Half, End, Top, Out, Niches.Select((n, i) => new RoomPlan.Lamp("Candle light " + (i + 1), "#ffa552", Of(n.isLeft).At(n.at, 1.8f, 0.25f), 7.5f, 9f, i == 0)).Concat(Sides.Select(side => new RoomPlan.Lamp("Door light", "#ff9c50", V(-side * 0.9f, 2.3f, side * 5.2f), 4.5f, 4f))).Append(new RoomPlan.Lamp("Light of the arm", "#ff9c50", Out.Wall(1f).At(2.6f, 2.3f, 0.45f), 5.5f, 9f)).ToArray(),
            Niches.Select(n => Of(n.isLeft).Spot("Corridor candles", n.at, 1.202f, -0.13f)).Concat(Doors.Select(d => Of(d.isLeft).Spot(BootsName, d.at + 0.1f, 0f, 0.24f))).Concat(Sides.Select(side => StraightWay.Side(-side, Half).Spot("Wall lamp", side * 5.2f, 2.45f, 0.06f))).Append(Out.Wall(1f).Spot("Wall lamp", 2.6f, 2.45f, 0.06f)).ToArray())
        .With(new RoomPlan.Piece { Solid = new[] { new RoomPlan.Box("Heap of shoes", Left.At(HeapAt, 0.15f, 0.28f), V(0.56f, 0.3f, 1.8f)), new RoomPlan.Box("Heap of shoes", Left.At(HeapAt, 0.4f, 0.18f), V(0.36f, 0.25f, 1f)), new RoomPlan.Box("Shoe box", Left.At(PolishAt, 0.15f, 0.2f), V(0.24f, 0.3f, 0.4f)) } })
        .With(Hideouts.Curtain(Left.At(0.4f, 0f), Left.Turn, CurtainName), Hideouts.Console(1, 2, Right.At(-4.6f, 0f), Right.Turn), Hideouts.SideTable(3, 6, Left.At(4.9f, 0f), Left.Turn), Hideouts.Shelf(4, Right.At(1.9f, 1.25f), Right.Turn), Hideouts.WoodenBench(5, Right.At(5f, 0f), Right.Turn));

    public static GameObject Build()
    {
        Seed(52);
        var model = new Model(Name);
        var s = new Sculpt();
        StraightWay.Shell(s, Half, End, Spring, Top, Flag, Low, Vault);
        foreach (bool isLeft in new[] { true, false })
        {
            WallFace f = Of(isLeft);
            Arch[] niches = Niches.Where(n => n.isLeft == isLeft).Select(n => NicheAt(n.at)).ToArray();
            StraightWay.Wall(s, f, End, Dado, Spring, Low, Wall, Line, niches.Select(n => n.Around).Concat(isLeft ? new Rect[0] : new[] { Out.Mouth.Around }).ToArray());
            foreach (Arch niche in niches) Recess(s, f, niche, Wall, Low.Times(0.8f), NicheDeep);
            foreach ((bool _, float at) in Doors.Where(d => d.isLeft == isLeft)) Shut(s, f, at);
            // Crossed off, but not the last one.
            if (isLeft) foreach ((bool _, float at) in Doors.Where(d => d.isLeft)) foreach (float side in Sides) for (int i = 0; i < 3; i++) Flat(s, Chalk.Times(0.7f + 0.15f * i), f.Out, f.At(at - 0.13f + 0.006f * i, 1.5f - side * 0.15f + 0.004f * i, 0.021f), f.At(at + 0.12f, 1.5f + side * (0.14f + 0.01f * i), 0.021f), f.At(at + 0.125f, 1.507f + side * (0.14f + 0.01f * i), 0.021f), f.At(at - 0.13f, 1.507f - side * 0.15f + 0.006f * i, 0.021f));
        }
        StraightWay.Branch(s, Out, Half, Dado, Spring, Top, Flag, Low, Wall, Line, Vault, Line);
        // Behind the curtain somebody took a saint away.
        Flat(s, Dark, Left, 0.05f, 0.75f, 0.12f, 2f, 0.006f);
        // Walked to threads in the middle.
        foreach (float side in Sides)
        {
            Flat(s, Worn, Vector3.up, V(side * 0.2f, 0.012f, -End), V(side * 0.72f, 0.012f, -End), V(side * 0.72f, 0.012f, End), V(side * 0.2f, 0.012f, End));
            Flat(s, Hem, Vector3.up, V(side * 0.72f, 0.012f, -End), V(side * 0.79f, 0.012f, -End), V(side * 0.79f, 0.012f, End), V(side * 0.72f, 0.012f, End));
        }
        Flat(s, Worn.Times(0.6f), Vector3.up, V(-0.2f, 0.012f, -End), V(0.2f, 0.012f, -End), V(0.2f, 0.012f, End), V(-0.2f, 0.012f, End));
        model.Part("Corridor", null, Vector3.zero, s);
        Heap(model);
        model.Part("At the first door", null, Left.At(-3.7f, 0f), Doorstep(p => { Shoes.Pair(p, Shoes.Pump, V(-0.32f, 0f, 0.24f), 4f, 0.92f); Shoes.Pair(p, Shoes.Buckled, V(0.42f, 0f, 0.2f), -8f, 0.62f); Shoes.Put(p, Shoes.Buckled, 1f, V(0.66f, 0.024f, 0.32f), Quaternion.Euler(0f, 70f, 82f), 0.5f); }), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("At the second door", null, Left.At(3f, 0f), Doorstep(p => { Shoes.Pair(p, Shoes.Jester, V(-0.3f, 0f, 0.22f), -6f); Shoes.Pair(p, Shoes.Clog, V(0.44f, 0f, 0.22f), 10f); }), Quaternion.Euler(0f, Left.Turn, 0f));
        model.Part("At the third door", null, Right.At(3.4f, 0f), Doorstep(p => { StillIn(p, V(-0.26f, 0f, 0.26f)); Shoes.Put(p, Shoes.Slipper, -1f, V(0.42f, 0f, 0.2f), Quaternion.Euler(0f, 12f, 0f)); Shoes.Put(p, Shoes.Slipper, 1f, V(0.52f, 0f, 0.42f), Quaternion.Euler(0f, 55f, 0f)); }), Quaternion.Euler(0f, Right.Turn, 0f));
        model.Part("Shoe polish", null, Left.At(PolishAt, 0f), Doorstep(Polish), Quaternion.Euler(0f, Left.Turn, 0f));
        return model.Save();
    }

    static Sculpt Doorstep(System.Action<Sculpt> what)
    {
        var s = new Sculpt();
        what(s);
        Sculpt.Lighten(0.4f, s);
        return s;
    }

    // Below the candles: of everybody who does not need them any more. No two of them belong together.
    static void Heap(Model model)
    {
        const int pieces = 7, each = 10;
        const float half = 0.92f, deep = 0.58f, high = 0.56f;
        // Boots are rare, or one sees nothing else.
        int[] often = { 0, 3, 7, 2, 4, 5, 1, 6, 3, 0, 5, 2, 7, 4 };
        float Mound(float u, float d) => high * Mathf.Pow(Mathf.Clamp01(1f - u * u / (half * half)), 0.8f) * Mathf.Clamp01(1.05f - d / deep);
        for (int i = 0; i < pieces; i++)
        {
            var s = new Sculpt();
            if (i == 0) s.Sheet(Door.Times(0.35f), (r, c) => { float u = Mathf.Lerp(-half, half, c) * 0.94f, d = r * deep * 0.94f; return (V(-u, Mathf.Max(0f, Mound(u, d) - 0.07f), d), V(0f, 1f, 0.6f).normalized); }, 8, 15);
            for (int k = 0; k < each; k++)
            {
                int kind = often[(i * 5 + k * 3) % often.Length];
                float u = Mathf.Lerp(-half, half, (i + R(-0.1f, 1.1f)) / pieces), d = Mathf.Lerp(0.05f, deep, (k + R(0.1f, 0.9f)) / each), up = Mound(u, d) - 0.03f;
                bool isLoose = up < 0.05f;
                // They slid down as they were thrown, on their sides and on their heads.
                Quaternion lies = Quaternion.Euler(R(20f, 44f), 0f, 0f) * Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(kind == 1 ? R(62f, 96f) : R(-25f, 25f), 0f, R(-1f, 1f) * (k % 3 == 0 ? 170f : 75f));
                Shoes.Put(s, Shoes.Kinds[kind], i % 2 == 0 ? 1f : -1f, V(-u, isLoose ? 0.014f : up, d), isLoose && kind != 1 ? Quaternion.Euler(0f, R(0f, 360f), 0f) : lies, k % 5 == 3 ? 0.68f : R(0.92f, 1.05f));
            }
            // Years of dust.
            s.Shade(0, (p, n, now) => Filth.Dull(now, 0.6f, 0.62f));
            Sculpt.Lighten(0.11f, s);
            model.Part("Heap of shoes", null, Left.At(HeapAt, 0f), s, Quaternion.Euler(0f, Left.Turn, 0f));
        }
    }

    // His shoes stand where he left them, and so do his feet.
    static void StillIn(Sculpt s, Vector3 at)
    {
        int first = s.Count;
        StraightWay.Blot(s, Blood, new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up), 0.02f, 0.09f, 0.0145f, 0.16f, 0.26f, 1.3f);
        foreach (float side in Sides)
        {
            int one = s.Count;
            Shoes.Court(s, side);
            int skin = s.Count;
            new Volume().Limb(V(0f, 0.05f, -0.055f), V(0f, 0.24f, -0.05f), 0.034f, 0.043f).Limb(V(0f, 0.09f, -0.03f), V(0f, 0.05f, 0.03f), 0.03f, 0.026f, 0.03f).Cut(V(0f, 0.2f + 0.012f * side, 0f), V(side * 0.25f, 1f, 0.2f)).Skin(s, Dead, 0.011f);
            // The sock slid down, and what was above ran into it.
            s.Shade(skin, (p, n, now) => Color.Lerp(p.y < 0.135f + 0.012f * Mathf.Sin(p.x * 160f) ? now * new Color(0.24f, 0.2f, 0.2f) : now, Blood.Color * 0.7f, Mathf.Max(Flesh.Step(0.175f, 0.2f, p.y), 0.9f * Flesh.Step(0.62f, 0.7f, Flesh.Noise(V(p.x, p.y * 0.12f, p.z), 70f)) * Flesh.Step(0.05f, 0.18f, p.y))));
            Vector3 cut = V(0f, 0.2f + 0.012f * side, -0.05f), up = V(side * 0.25f, 1f, 0.2f).normalized;
            s.Lathe(Meat, cut, up, 12, H(0.04f, -0.004f), H(0.037f, 0.004f), H(0.026f, 0.001f), H(0.014f, 0.004f), H(0f, 0.002f));
            s.Lathe(Ironwork.Bone, cut + V(0.006f, 0f, 0.008f), up, 8, H(0.014f, 0f), H(0.014f, 0.014f), H(0.0075f, 0.015f), H(0.006f, 0.004f), H(0f, 0.004f));
            s.Lathe(Ironwork.Bone, cut + V(-0.018f, 0f, -0.01f), up, 6, H(0.006f, 0f), H(0.005f, 0.011f), H(0f, 0.012f));
            s.Move(one, V(side * 0.075f, 0.017f, side * 0.012f), Quaternion.Euler(0f, side * 9f, 0f), 1f);
        }
        s.Move(first, at, Quaternion.identity, 1f);
    }

    // Somebody still polishes them. The box, a brush, tins, and one of a pair that shines.
    static void Polish(Sculpt s)
    {
        const float half = 0.2f, deep = 0.12f, z = 0.2f;
        foreach (float side in Sides)
        {
            s.Box(Door, V(side * half, 0.12f, z), V(0.012f, 0.12f, deep), 0.004f, null, 1);
            s.Box(Door, V(0f, 0.085f, z + side * deep), V(half, 0.085f, 0.01f), 0.004f, null, 1);
        }
        s.Box(Dark, V(0f, 0.1f, z), V(half, 0.004f, deep), 0.001f, null, 1);
        s.Box(Door.Times(1.3f), V(0f, 0.25f, z), V(half + 0.012f, 0.012f, 0.03f), 0.006f, null, 1);
        // The foot on which a shoe rests.
        s.Prism(Door.Times(1.2f), V(0f, 0.26f, z), H(0.03f, 0.04f), V(0f, 0.3f, z + 0.02f), H(0.035f, 0.1f));
        void Brush(Vector3 at, Quaternion turn)
        {
            int first = s.Count;
            s.Box(Door.Times(1.5f), V(0f, 0.032f, 0f), V(0.085f, 0.012f, 0.028f), 0.01f, null, 2);
            s.Prism(Dark.Times(2.5f), Vector3.zero, H(0.082f, 0.027f), V(0f, 0.022f, 0f), H(0.076f, 0.022f));
            s.Move(first, at, turn, 1f);
        }
        Brush(V(0.1f, 0.11f, z), Quaternion.Euler(0f, 12f, 40f));
        Brush(V(0.32f, 0f, 0.42f), Quaternion.Euler(0f, 35f, 0f));
        foreach ((float x, float d, float turn) in new[] { (-0.3f, 0.3f, 0f), (-0.39f, 0.4f, 0f), (-0.12f, 0.2f, 1f) })
        {
            Vector3 at = V(x, turn > 0f ? 0.11f : 0f, d);
            s.Lathe(Brass.Times(0.6f), at, Vector3.up, 14, H(0.036f, 0f), H(0.036f, 0.02f), H(0.033f, 0.022f));
            s.Lathe(Oxide, at, Vector3.up, 14, H(0.034f, 0.016f), H(0.012f, 0.012f), H(0f, 0.013f));
        }
        s.Lathe(Brass.Times(0.6f), V(-0.27f, 0f, 0.41f), Vector3.up, 14, H(0.038f, 0f), H(0.038f, 0.01f), H(0f, 0.012f));
        // A rag with the same colour as the tins.
        HallFurniture.Soft(s, Worn, 6, 9, (r, c) => V(0.08f + (c - 0.5f) * 0.26f, 0.01f + 0.018f * Mathf.Abs(Mathf.Sin(c * 11f + 4f * r)) + 0.012f * Mathf.Sin(r * 9f), 0.44f + (r - 0.5f) * -0.16f + 0.02f * Mathf.Sin(c * 7f)), (r, c) => 0.8f + 0.5f * Mathf.Sin(c * 11f + 4f * r));
        Shoes.Put(s, Shoes.Riding, 1f, V(-0.06f, 0.3f, z), Quaternion.Euler(0f, 20f, 0f), 0.95f);
    }

    // The door of a room that has no room behind it.
    static void Shut(Sculpt s, WallFace f, float u)
    {
        Flat(s, Door, f, u - DoorHalf, u + DoorHalf, 0f, DoorHigh, 0.012f);
        foreach (float side in Sides)
        {
            s.Beam(Line, f.At(u + side * (DoorHalf + 0.05f), 0f, 0.03f), f.At(u + side * (DoorHalf + 0.05f), DoorHigh + 0.06f, 0.03f), 0.11f, 0.08f);
            Flat(s, Door.Times(0.7f), f, u + side * DoorHalf * 0.5f - 0.15f, u + side * DoorHalf * 0.5f + 0.15f, 0.2f, 0.9f, 0.018f);
            Flat(s, Door.Times(0.7f), f, u + side * DoorHalf * 0.5f - 0.15f, u + side * DoorHalf * 0.5f + 0.15f, 1.08f, 1.9f, 0.018f);
        }
        s.Beam(Line, f.At(u - DoorHalf - 0.12f, DoorHigh + 0.05f, 0.04f), f.At(u + DoorHalf + 0.12f, DoorHigh + 0.05f, 0.04f), 0.12f, 0.1f);
        s.Lathe(Brass, f.At(u + DoorHalf - 0.09f, 1f, 0.012f), f.Out, 6, H(0.014f, 0f), H(0.014f, 0.03f), H(0.034f, 0.045f), H(0f, 0.07f));
    }

    // Iron, a pair, toes to the front. The origin is between the heels.
    static GameObject Boots()
    {
        var model = new Model(BootsName);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            int first = s.Count;
            Paint steel = Ironwork.Steel.Times(0.42f), rim = Ironwork.Brass.Times(0.6f);
            s.Lathe(steel, V(0f, 0.09f, -0.05f), Vector3.up, 14, H(0.047f, 0f), H(0.044f, 0.05f), H(0.058f, 0.14f), H(0.066f, 0.21f), H(0.06f, 0.29f), H(0.068f, 0.32f), H(0.064f, 0.322f), H(0.054f, 0.28f), H(0.05f, 0.1f));
            foreach (float y in new[] { 0.41f, 0.135f }) Ironwork.Hoop(s, rim, V(0f, y, -0.05f), Vector3.up, y > 0.3f ? 0.068f : 0.0465f, 0.0045f, 14, 5);
            // Plates over the foot, each a little below the one behind it.
            const int plates = 6;
            for (int i = 0; i < plates; i++)
            {
                float from = Mathf.Lerp(-0.105f, 0.16f, i / (float)plates), to = Mathf.Lerp(-0.105f, 0.16f, (i + 1.25f) / plates);
                HallFurniture.Soft(s, steel.Times(i % 2 == 0 ? 1f : 0.85f), 3, 11, (r, c) =>
                {
                    float z = Mathf.Lerp(from, to, r), t = Mathf.InverseLerp(-0.105f, 0.215f, z), a = (c - 0.5f) * Mathf.PI, wide = 0.052f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow(Mathf.Abs(t - 0.45f) / 0.62f, 2.6f))) + 0.002f * (1f - r), high = Mathf.Lerp(0.115f, 0.034f, Mathf.Pow(t, 0.8f)) + 0.004f * (1f - r);
                    return V(Mathf.Sin(a) * wide, Mathf.Cos(a) * high + 0.004f, z);
                }, (r, c) => Mathf.Lerp(1.15f, 0.7f, r));
            }
            s.Lathe(rim, V(side * 0.05f, 0.115f, -0.05f), V(side, 0f, 0f), 10, H(0.017f, 0f), H(0.014f, 0.008f), H(0f, 0.01f));
            // A spur, and the strap that nobody undid.
            s.Tube(rim, 0.004f, 5, V(0f, 0.1f, -0.095f), V(0f, 0.105f, -0.13f));
            for (int i = 0; i < 6; i++) s.Prism(rim, V(0f, 0.105f, -0.137f), H(0.002f, 0.003f), V(0f, 0.105f, -0.137f) + Quaternion.Euler(i * 60f, 0f, 0f) * V(0f, 0.017f, 0f), H(0.0005f, 0.0005f));
            s.Move(first, V(side * 0.085f, 0f, 0f), Quaternion.Euler(0f, side * 6f, 0f), 0.95f);
        }
        model.Part("Boots", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject[] Things() => new[] { Boots(), Hideouts.CurtainModel(CurtainName, Cloth) };
}
