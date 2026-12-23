using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One junction under the castle, to lay three of in a row. You come in at Previous, walking towards +z. Left is a long warm corridor with a table for two
// that ends there; right goes around a corner to Next. The left one is the same piece of 2.5 m over and over, so that nobody sees that it was made shorter.
public static class CellarTunnel
{
    // From the mouth of the left corridor to its end, in pieces.
    public const float Piece = 2.5f, MouthX = InX - 1.6f;
    public const int Pieces = 5;

    const float InX = 3.9f, OutX = 8.5f, JunctionZ = 0.2f, Half = 0.95f, Thick = 0.4f, Foot = -0.06f;
    const float LowSpring = 1.6f, LowCrown = 2.7f, HighSpring = 2.65f, HighCrown = 3.3f, PortSpring = 4.05f, PortCrown = 4.35f;
    const float ArchHalf = 0.8f, ArchSpring = 1.5f, ArchTop = 2.35f;

    enum Side { West, East, South, North }

    // An arch has two sides. The one of the high room also has the stones of the passage in between.
    enum Kind { High, Low, Port }

    readonly struct Hole
    {
        public readonly Side Side;
        public readonly float U;
        public readonly Kind Kind;

        public Hole(Side side, float u, Kind kind) => (Side, U, Kind) = (side, u, kind);

        public float HalfWide => Kind == Kind.Port ? RoomPlan.HoleWide / 2f : ArchHalf;
        public Cellar.Opening Opening => Kind == Kind.Port ? new Cellar.Opening(U, HalfWide, Foot, RoomPlan.HoleHigh, RoomPlan.HoleHigh, true) : new Cellar.Opening(U, ArchHalf, Foot, ArchSpring, ArchTop);
    }

    // A room or a corridor under one barrel of stone.
    class Space
    {
        public string Name;
        public float West, East, South, North, Spring, Crown;
        public bool IsAlongX;
        public Hole[] Holes;

        public float HalfWide => (IsAlongX ? North - South : East - West) / 2f;
        public float Middle => IsAlongX ? (South + North) / 2f : (West + East) / 2f;

        public float High(float across) => Spring + (Crown - Spring) * (1f - Mathf.Pow(Mathf.Min(1f, Mathf.Abs(across - Middle) / HalfWide), 2.2f));

        public Vector3 OnVault(float along, float around)
        {
            float across = Middle + Mathf.Sin(around * Mathf.PI / 2f) * HalfWide;
            return IsAlongX ? V(along, High(across), across) : V(across, High(across), along);
        }

        // Along a wall u is x or z in the room itself.
        public Cellar.Face Face(Side side) => side switch
        {
            Side.West => new Cellar.Face(V(West, 0f, 0f), Vector3.forward, Vector3.right),
            Side.East => new Cellar.Face(V(East, 0f, 0f), Vector3.forward, Vector3.left),
            Side.South => new Cellar.Face(V(0f, 0f, South), Vector3.right, Vector3.forward),
            _ => new Cellar.Face(V(0f, 0f, North), Vector3.right, Vector3.back),
        };

        public (float, float) Ends(Side side) => side == Side.West || side == Side.East ? (South, North) : (West, East);
        public bool IsEnd(Side side) => IsAlongX == (side == Side.West || side == Side.East);
    }

    static readonly Side[] AllSides = { Side.West, Side.East, Side.South, Side.North };

    static readonly Space Left = Low("Left", MouthX - Pieces * Piece, MouthX, JunctionZ - Half, JunctionZ + Half, true, new Hole(Side.East, JunctionZ, Kind.Low));
    static readonly Space[] Spaces =
    {
        High("Way in", InX - 1.7f, InX + 1.7f, -5.5f, -4.2f, true, PortSpring, PortCrown, new Hole(Side.South, InX, Kind.Port), new Hole(Side.North, InX, Kind.High)),
        Low("Entry", InX - Half, InX + Half, -3.8f, -1.4f, false, new Hole(Side.South, InX, Kind.Low), new Hole(Side.North, InX, Kind.Low)),
        High("Junction", InX - 1.2f, InX + 1.2f, JunctionZ - 1.2f, JunctionZ + 1.2f, false, HighSpring, HighCrown, new Hole(Side.South, InX, Kind.High), new Hole(Side.West, JunctionZ, Kind.High), new Hole(Side.East, JunctionZ, Kind.High)),
        Low("Right", InX + 1.6f, OutX - 1.6f, JunctionZ - Half, JunctionZ + Half, true, new Hole(Side.West, JunctionZ, Kind.Low), new Hole(Side.East, JunctionZ, Kind.Low)),
        High("Corner", OutX - 1.2f, OutX + 1.2f, JunctionZ - 1.2f, JunctionZ + 1.2f, false, HighSpring, HighCrown, new Hole(Side.West, JunctionZ, Kind.High), new Hole(Side.North, OutX, Kind.High)),
        Low("Cold", OutX - Half, OutX + Half, 1.8f, 3.8f, false, new Hole(Side.South, OutX, Kind.Low), new Hole(Side.North, OutX, Kind.Low)),
        High("Way out", OutX - 1.7f, OutX + 1.7f, 4.2f, 5.5f, true, PortSpring, PortCrown, new Hole(Side.South, OutX, Kind.High), new Hole(Side.North, OutX, Kind.Port)),
        Left,
    };

    static readonly Paint Runner = Paint.Of("#5e1a20", 0.1f).With(Pattern.Cloth, "#3a0d12", 9f), Border = Paint.Of("#a5803a", 0.3f, 0.3f), Chalk = Paint.Of("#c9c3b0", 0.1f), Rust = Paint.Of("#3f2b23", 0.3f, 0.35f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float R(float a, float b) => Cellar.R(a, b);

    static Space High(string name, float west, float east, float south, float north, bool isAlongX, float spring, float crown, params Hole[] holes) =>
        new Space { Name = name, West = west, East = east, South = south, North = north, IsAlongX = isAlongX, Spring = spring, Crown = crown, Holes = holes };

    static Space Low(string name, float west, float east, float south, float north, bool isAlongX, params Hole[] holes) => High(name, west, east, south, north, isAlongX, LowSpring, LowCrown, holes);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Cellar tunnel",
        Size = V(21.4f, 4.4f, 12f),
        Ports = new[] { new RoomPlan.Port("Previous", V(InX, 0f, -6f), 180f), new RoomPlan.Port("Next", V(OutX, 0f, 6f), 0f) },
        Solid = Boxes(),
        Lamps = new[]
        {
            // Warm is the bait on the left, cool is the fresh air on the right. The corner stays the darkest, for the tug.
            new RoomPlan.Lamp("Way in", "#b4bdc9", V(InX, 2.9f, -4.7f), 6f, 1.4f),
            new RoomPlan.Lamp("Entry", "#b4bdc9", V(InX, 2.1f, -2.6f), 5f, 1.6f),
            new RoomPlan.Lamp("Sign", "#f0d8b0", V(InX + 0.2f, 2.3f, JunctionZ + 0.1f), 5f, 2.2f),
            new RoomPlan.Lamp("Right", "#8fd0cf", V(6.2f, 2.2f, JunctionZ), 5.5f, 2.2f),
            new RoomPlan.Lamp("Corner", "#7fb0b4", V(OutX, 2.3f, JunctionZ), 4f, 0.8f),
            new RoomPlan.Lamp("Cold", "#8fd8d4", V(OutX, 2.2f, 2.8f), 5.5f, 2.2f),
            new RoomPlan.Lamp("Way out", "#c4dfdc", V(OutX, 2.9f, 4.85f), 5.5f, 2.2f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Junction", V(InX, 0f, JunctionZ), -90f), new RoomPlan.Spot("Mouth", V(MouthX, 0f, JunctionZ), 90f), new RoomPlan.Spot("Barrier", V(MouthX - 0.75f, 0f, JunctionZ), 90f),
            new RoomPlan.Spot("Corner", V(OutX, 0f, JunctionZ), 0f), new RoomPlan.Spot("Cold", V(OutX, 0f, 2.8f), 0f), new RoomPlan.Spot("Way in", V(InX, 0f, -4.6f), 0f), new RoomPlan.Spot("Way out", V(OutX, 0f, 4.9f), 0f),
        },
        Things = new[] { new RoomPlan.Spot("Cellar table", V(MouthX - Pieces * Piece + 0.72f, 0f, JunctionZ), -90f) },
    };

    static RoomPlan.Box[] Boxes()
    {
        var solid = new List<RoomPlan.Box>();
        void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1) => solid.Add(new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0)));
        Box("Floor", -10.7f, 10.7f, -0.3f, 0f, -6f, 6f);
        foreach (Space space in Spaces)
        {
            Box("Ceiling", space.West - Thick, space.East + Thick, space.Crown, space.Crown + 0.3f, space.South - Thick, space.North + Thick);
            foreach (Side side in AllSides)
            {
                // To the outer face where the next room begins, otherwise to the wall of the space behind it.
                float thick = space.Holes.Any(h => h.Side == side && h.Kind == Kind.Port) ? RoomPlan.WallThick : Thick / 2f;
                (float from, float to) = space.Ends(side);
                void Wall(string name, float a, float b, float low, float high)
                {
                    if (side == Side.West) Box(name, space.West - thick, space.West, low, high, a, b);
                    else if (side == Side.East) Box(name, space.East, space.East + thick, low, high, a, b);
                    else if (side == Side.South) Box(name, a, b, low, high, space.South - thick, space.South);
                    else Box(name, a, b, low, high, space.North, space.North + thick);
                }
                float last = from - Thick / 2f, end = to + Thick / 2f;
                foreach (Hole hole in space.Holes.Where(h => h.Side == side))
                {
                    Wall("Wall", last, hole.U - hole.HalfWide, 0f, space.Crown);
                    Wall("Above", hole.U - hole.HalfWide, hole.U + hole.HalfWide, hole.Kind == Kind.Port ? RoomPlan.HoleHigh : ArchTop - 0.1f, space.Crown);
                    last = hole.U + hole.HalfWide;
                }
                Wall("Wall", last, end, 0f, space.Crown);
            }
        }
        float table = MouthX - Pieces * Piece + 0.72f;
        Box("Table", table - 0.34f, table + 0.34f, 0f, 0.76f, JunctionZ - 0.8f, JunctionZ + 0.8f);
        return solid.ToArray();
    }

    // ---- The shell

    public static GameObject Build()
    {
        Cellar.random = new System.Random(22);
        var model = new Model("Cellar tunnel");
        var stone = new Sculpt();
        var roof = new Sculpt();
        foreach (Space space in Spaces.Where(s => s != Left))
        {
            (float from, float to) = space.IsAlongX ? (space.West, space.East) : (space.South, space.North);
            Cellar.Vault(roof, space.OnVault, from - 0.05f, to + 0.05f, space.HalfWide < 1f ? 9 : 11);
            Cellar.Behind(roof, space.OnVault, from - 0.05f, to + 0.05f, 8);
            foreach (Side side in AllSides) Walls(stone, space, side, IsBreathing(space, side));
        }
        Walls(stone, Left, Side.West, false);
        Walls(stone, Left, Side.East, false);
        model.Part("Stone", null, Vector3.zero, stone);
        model.Part("Roof", null, Vector3.zero, roof);
        model.Part("Floor", null, Vector3.zero, Floor());

        foreach (Space space in Spaces.Where(s => s != Left))
            foreach (Side side in AllSides.Where(side => IsBreathing(space, side)))
            {
                (float from, float to) = space.Ends(side);
                Breath(model, space, side, from - 0.03f, to + 0.03f);
            }
        // Every piece of the left corridor is the same one, down to the last stone.
        Transform[] piece = { Breath(model, Left, Side.South, MouthX - Piece, MouthX), Breath(model, Left, Side.North, MouthX - Piece, MouthX), model.Part("Left piece", null, Vector3.zero, LeftPiece()) };
        foreach (Transform part in piece)
            for (int i = 1; i < Pieces; i++) model.Copy(part, part.localPosition + Vector3.left * (i * Piece));

        Sign(model);
        return model.Save();
    }

    static bool IsBreathing(Space space, Side side) => !space.IsEnd(side) && space.Crown == LowCrown && space.Name != "Right";

    static void Walls(Sculpt s, Space space, Side side, bool isBreathing)
    {
        Cellar.Face face = space.Face(side);
        (float from, float to) = space.Ends(side);
        (from, to) = (from - 0.05f, to + 0.05f);
        Hole[] holes = space.Holes.Where(h => h.Side == side).ToArray();
        if (!space.IsEnd(side))
        {
            if (space.Spring == LowSpring) Trim(s, face, from, to);
            if (isBreathing) return;
        }
        Cellar.Opening[] openings = holes.Select(h => h.Opening.Wider(0.1f)).ToArray();
        if (space.IsEnd(side)) Cellar.Wall(s, face, from, to, Foot, space.Crown + 0.1f, space.High, openings);
        else Cellar.Wall(s, face, from, to, Foot, space.Spring + 0.03f, openings);
        foreach (Hole hole in holes)
        {
            // A hair wider than the passage, so that nobody looks behind its last stones.
            Cellar.Ring(s, face, hole.Kind == Kind.Low ? hole.Opening.Wider(0.005f) : hole.Opening, hole.Kind == Kind.Port ? 0.03f : 0.07f);
            if (hole.Kind != Kind.Low) Cellar.Tunnel(s, face, hole.Opening, hole.Kind == Kind.Port ? RoomPlan.WallThick : Thick);
        }
    }

    // What hides the edges of a wall that moves.
    static void Trim(Sculpt s, Cellar.Face face, float from, float to)
    {
        Cellar.Moulding(s, face, from, to, LowSpring - 0.06f, LowSpring + 0.05f, 0.1f);
        Cellar.Plinth(s, face, from, to, 0.2f);
    }

    // May go out along its own forward, at most 4 cm, like those of the cellar.
    static Transform Breath(Model model, Space space, Side side, float from, float to)
    {
        Cellar.Face face = space.Face(side);
        Vector3 at = face.At((from + to) / 2f, 0f);
        Quaternion turn = Quaternion.LookRotation(face.Out, Vector3.up);
        (Cellar.joint, Cellar.intoJoint) = (at, Quaternion.Inverse(turn));
        var s = new Sculpt();
        Cellar.Wall(s, face, from, to, 0.1f, LowSpring);
        (Cellar.joint, Cellar.intoJoint) = (Vector3.zero, Quaternion.identity);
        return model.Part($"Breath {space.Name} {side}", null, at, s, turn);
    }

    static Sculpt LeftPiece()
    {
        var s = new Sculpt();
        float from = MouthX - Piece;
        Cellar.Vault(s, Left.OnVault, from, MouthX, 9);
        Cellar.Behind(s, Left.OnVault, from, MouthX, 4);
        foreach (Side side in new[] { Side.South, Side.North })
        {
            Cellar.Face face = Left.Face(side);
            Trim(s, face, from, MouthX);
            Cellar.Stone(s, Cellar.Wet.Times(1.15f), face, MouthX - 0.27f, MouthX - 0.01f, Foot, 0.8f, -0.05f, 0.13f);
            Cellar.Stone(s, Cellar.Wet.Times(1.05f), face, MouthX - 0.27f, MouthX - 0.01f, 0.8f, LowSpring + 0.02f, -0.05f, 0.13f);
        }
        const int count = 9;
        for (int k = 0; k < count; k++)
        {
            float a = k * 2f / count - 1f, b = (k + 1f) * 2f / count - 1f;
            Vector3 p = Left.OnVault(MouthX - 0.27f, a), q = Left.OnVault(MouthX - 0.01f, a), r = Left.OnVault(MouthX - 0.01f, b), t = Left.OnVault(MouthX - 0.27f, b);
            Cellar.Stone(s, Cellar.Wet.Times(R(0.95f, 1.2f)), p, q, r, t, Cellar.Down(q - t, r - p), -0.05f, 0.12f, 0.025f, 0.006f);
        }
        Flags(s, from, MouthX, Left.South, Left.North);
        // The same pipe in every piece, or you see that you go around.
        s.Lathe(Cellar.Rust, V(from, 1.3f, Left.North - 0.07f), Vector3.right, 14, new Vector2(0.032f, 0f), new Vector2(0.032f, Piece));
        foreach (float at in new[] { 0.4f, 1.65f }) s.Lathe(Cellar.Rust.Times(0.8f), V(from + at, 1.3f, Left.North - 0.07f), Vector3.right, 14, new Vector2(0.032f, -0.04f), new Vector2(0.045f, -0.035f), new Vector2(0.045f, 0.035f), new Vector2(0.032f, 0.04f));
        // Somebody expects you.
        const float wide = 0.42f;
        s.Box(Runner, V(MouthX - Piece / 2f, 0.004f, JunctionZ), V(Piece / 2f + 0.001f, 0.006f, wide), 0.002f, null, 1);
        foreach (float side in new[] { -1f, 1f }) s.Box(Border, V(MouthX - Piece / 2f, 0.0055f, JunctionZ + side * (wide - 0.05f)), V(Piece / 2f + 0.001f, 0.006f, 0.012f), 0.002f, null, 1);
        return s;
    }

    static void Flags(Sculpt s, float x0, float x1, float z0, float z1)
    {
        int rows = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 0.62f));
        for (int row = 0; row < rows; row++)
        {
            float low = Mathf.Lerp(z0, z1, row / (float)rows), top = Mathf.Lerp(z0, z1, (row + 1f) / rows);
            for (float x = x0, next; x < x1 - 0.01f; x = next)
            {
                next = x + R(0.55f, 1.1f);
                if (next > x1 - 0.35f) next = x1;
                Cellar.Stone(s, Cellar.Flag.Times(R(0.95f, 1.5f)), V(x, 0f, low), V(next, 0f, low), V(next, 0f, top), V(x, 0f, top), Vector3.up, -0.05f, -R(0.003f, 0.013f), 0.022f, 0.002f);
            }
        }
    }

    static Sculpt Floor()
    {
        var s = new Sculpt();
        foreach (Space space in Spaces.Where(p => p != Left))
        {
            Flags(s, space.West, space.East, space.South, space.North);
            foreach (Hole hole in space.Holes.Where(h => h.Kind != Kind.Low))
            {
                float thick = hole.Kind == Kind.Port ? RoomPlan.WallThick : Thick, a = hole.U - hole.HalfWide - 0.03f, b = hole.U + hole.HalfWide + 0.03f;
                if (hole.Side == Side.West) Flags(s, space.West - thick, space.West, a, b);
                else if (hole.Side == Side.East) Flags(s, space.East, space.East + thick, a, b);
                else if (hole.Side == Side.South) Flags(s, a, b, space.South - thick, space.South);
                else Flags(s, a, b, space.North, space.North + thick);
            }
        }
        // Only where it is cold.
        foreach ((float x, float z, float size) in new[] { (OutX - 0.2f, 0.1f, 0.7f), (OutX + 0.1f, 2.7f, 0.55f), (6f, 0.4f, 0.4f), (InX - 0.2f, -2.9f, 0.45f) }) Cellar.Puddle(s, V(x, 0f, z), size);
        return s;
    }

    // Two arms on the wall you walk towards. The words come later, on "Left words" and "Right words".
    static void Sign(Model model)
    {
        float wall = JunctionZ + 1.2f - 0.06f;
        var s = new Sculpt();
        s.Tube(Rust, 0.014f, 8, V(0f, 0.32f, 0f), V(0f, -0.34f, 0f));
        foreach ((float side, float y) in new[] { (-1f, 0.13f), (1f, -0.15f) })
        {
            // A board that ends in a point.
            Paint wood = Cellar.Oak.Times(side < 0f ? 1.5f : 0.9f);
            s.Box(wood, V(side * 0.12f, y, -0.03f), V(0.42f, 0.1f, 0.014f), 0.006f);
            s.Prism(wood, V(side * 0.54f, y, -0.03f), new Vector2(0.1f, 0.014f), V(side * 0.54f, y + 0.14f, -0.03f), new Vector2(0.004f, 0.014f), Quaternion.Euler(0f, 0f, side * -90f));
            foreach (float x in new[] { -0.03f, 0.03f }) s.Lathe(Rust, V(x, y, -0.044f), Vector3.back, 10, new Vector2(0.01f, 0f), new Vector2(0.007f, 0.006f), new Vector2(0f, 0.008f));
        }
        // On the right one somebody scratched the word away.
        for (int i = 0; i < 7; i++) s.Beam(Chalk.Times(0.5f), V(0.12f + i * 0.055f, -0.2f, -0.0445f), V(0.16f + i * 0.05f, -0.1f, -0.0445f), 0.0025f, 0.0008f);
        Transform sign = model.Part("Sign", null, V(InX, 1.75f, wall), s);
        model.Joint("Left words", sign, V(-0.14f, 0.13f, -0.0455f));
    }

    public static GameObject[] Things() => new[] { CellarThings.Table() };
}
