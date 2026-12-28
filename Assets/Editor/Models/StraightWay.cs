using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What the narrow corridors of the nights share: straight along z, a door in each end, a third door at the end of a short arm, and skins of a few large pieces, because the shader draws the stones. Every corridor has a file of its own.
public static class StraightWay
{
    const float Thick = RoomPlan.WallThick;
    const float ArmHalf = RoomPlan.HoleWide / 2f;

    // A short way out to one side (1 is the right), Long metres from behind the wall to its door. Its mouth is an arch in the wall, twice Half wide and High high.
    public readonly struct Arm
    {
        public readonly float Side, At, Long, Half, High;
        public Arm(float side, float at, float along, float half = 1.15f, float high = 2.8f) => (Side, At, Long, Half, High) = (side, at, along, half, high);
        public Arch Mouth => new Arch(At, Half, 0f, High - 0.75f, High);
        // From the middle of the corridor to the wall with the door.
        public float EndOf(float half) => half + Thick + Long;
        public float SlitAt(float half) => Side * (half + Thick + Long / 2f);
        public Vector3 In(float half, float high) => V(Side * (half + Thick + Long / 2f), high, At);
        // Seen from inside the arm, both count along x.
        public WallFace Wall(float side) => new WallFace(V(0f, 0f, At + side * ArmHalf), Vector3.right, Vector3.back * side);
    }

    // Seen from inside; both sides count along +z.
    public static WallFace Side(float side, float half) => new WallFace(V(side * half, 0f, 0f), Vector3.forward, Vector3.right * -side);
    public static WallFace End(float end, float z) => new WallFace(V(0f, 0f, end * z), Vector3.right, Vector3.back * end);

    public static RoomPlan.Port[] Ports(float half, float end, Arm arm) => new[] { new RoomPlan.Port("Previous", V(0f, 0f, -end - Thick), 180f), new RoomPlan.Port("Next", V(0f, 0f, end + Thick), 0f), new RoomPlan.Port("Hall", V(arm.Side * (arm.EndOf(half) + Thick), 0f, arm.At), arm.Side * 90f) };

    // Origin in the middle. The side walls go on past the doorways.
    public static IEnumerable<RoomPlan.Box> Solid(float half, float end, float high, Arm arm)
    {
        float past = end + Thick;
        return new[] { new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(2f * (half + Thick), 0.2f, 2f * past)), new RoomPlan.Box("Ceiling", V(0f, high + 0.1f, 0f), V(2f * (half + Thick), 0.2f, 2f * past)) }
            .Concat(Hideouts.HollowWall("Wall", Side(-arm.Side, half), -past, past, high)).Concat(SolidArm(half, end, high, arm)).Concat(Ends(half, end, high));
    }

    // The wall with the mouth in it, and what is behind.
    public static IEnumerable<RoomPlan.Box> SolidArm(float half, float end, float high, Arm arm)
    {
        float past = end + Thick, far = arm.EndOf(half) + Thick, middle = arm.Side * (half + far) / 2f;
        foreach (RoomPlan.Box box in Hideouts.HollowWall("Wall with the arm", Side(arm.Side, half), -past, past, high, (Rect.MinMaxRect(arm.At - arm.Half, 0f, arm.At + arm.Half, arm.High), Thick))) yield return box;
        foreach (float y in new[] { -0.1f, high + 0.1f }) yield return new RoomPlan.Box(y < 0f ? "Floor of the arm" : "Ceiling of the arm", V(middle, y, arm.At), V(far - half, 0.2f, 2f * (ArmHalf + Thick)));
        foreach (float side in Sides) yield return new RoomPlan.Box("Wall of the arm", V(middle, high / 2f, arm.At + side * (ArmHalf + Thick / 2f)), V(far - half, high, Thick));
        yield return new RoomPlan.Box("Above the door", V(arm.Side * (far - Thick / 2f), (RoomPlan.HoleHigh + high) / 2f, arm.At), V(Thick, high - RoomPlan.HoleHigh, 2f * ArmHalf));
    }

    public static IEnumerable<RoomPlan.Box> Ends(float half, float end, float high) =>
        SolidWall("End next", V(half, 0f, end), V(-half, 0f, end), high, half).Concat(SolidWall("End previous", V(-half, 0f, -end), V(half, 0f, -end), high, half));

    // A wall with a base, a line of moulding and what is above it.
    public static void Wall(Sculpt s, WallFace f, float end, float dado, float high, Paint low, Paint paper, Paint line, params Rect[] holes)
    {
        Corridors.Cover(s, low, f, -end, end, 0f, dado, 0f, holes);
        Corridors.Cover(s, paper, f, -end, end, dado, high, 0f, holes);
        float from = -end;
        foreach (Rect hole in holes.Where(h => h.yMin < dado && h.yMax > dado).OrderBy(h => h.xMin).Append(Rect.MinMaxRect(end, 0f, end, high)))
        {
            s.Beam(line, f.At(from, dado, 0.02f), f.At(hole.xMin, dado, 0.02f), 0.08f, 0.06f);
            from = hole.xMax;
        }
    }

    // The arm: its arch in the wall, a floor, walls and a vault as those of the corridor, and what is around its door. The wall itself gets the hole Mouth.Around.
    public static void Branch(Sculpt s, Arm arm, float half, float dado, float spring, float top, Paint flag, Paint low, Paint paper, Paint line, Paint vault, Paint stones, int pieces = 8)
    {
        WallFace f = Side(arm.Side, half), back = new WallFace(V(arm.Side * (half + Thick), 0f, 0f), Vector3.forward, Vector3.right * arm.Side);
        Recess(s, f, arm.Mouth, paper, low, Thick, false);
        ArchStones(s, f, arm.Mouth, stones, 0.18f, -0.02f, 0.06f, 9);
        Corridors.Cover(s, paper, back, arm.At - ArmHalf, arm.At + ArmHalf, 0f, top, 0f, arm.Mouth.Around);
        float near = arm.Side * (half + Thick), far = arm.Side * arm.EndOf(half), x0 = Mathf.Min(near, far), x1 = Mathf.Max(near, far);
        Flat(s, flag, Vector3.up, V(x0, 0f, arm.At - ArmHalf), V(x1, 0f, arm.At - ArmHalf), V(x1, 0f, arm.At + ArmHalf), V(x0, 0f, arm.At + ArmHalf));
        foreach (float side in Sides)
        {
            WallFace wall = arm.Wall(side);
            Flat(s, low, wall, x0, x1, 0f, dado);
            Flat(s, paper, wall, x0, x1, dado, spring);
            s.Beam(line, wall.At(x0, dado, 0.02f), wall.At(x1, dado, 0.02f), 0.08f, 0.06f);
        }
        Vector2[] curve = new Arch(0f, ArmHalf, 0f, spring, top).Curve(pieces);
        for (int i = 0; i < pieces; i++) Flat(s, vault, V(0f, -1f, -(curve[i].x + curve[i + 1].x)), V(x0, curve[i].y, arm.At + curve[i].x), V(x1, curve[i].y, arm.At + curve[i].x), V(x1, curve[i + 1].y, arm.At + curve[i + 1].x), V(x0, curve[i + 1].y, arm.At + curve[i + 1].x));
        Doorway(s, new WallFace(V(far, 0f, arm.At), Vector3.forward, Vector3.right * -arm.Side), ArmHalf, top, low, flag);
    }

    // Floor, vault and what is around both doorways.
    public static void Shell(Sculpt s, float half, float end, float spring, float top, Paint flag, Paint stone, Paint vault, int pieces = 8)
    {
        Flat(s, flag, Vector3.up, V(-half, 0f, -end), V(half, 0f, -end), V(half, 0f, end), V(-half, 0f, end));
        Vector2[] curve = new Arch(0f, half, 0f, spring, top).Curve(pieces);
        for (int i = 0; i < pieces; i++) Flat(s, vault, V(-(curve[i].x + curve[i + 1].x), -1f, 0f), V(curve[i].x, curve[i].y, -end), V(curve[i].x, curve[i].y, end), V(curve[i + 1].x, curve[i + 1].y, end), V(curve[i + 1].x, curve[i + 1].y, -end));
        foreach (float way in Sides) Doorway(s, End(way, end), half, top, stone, flag);
    }

    // Where nothing stands yet; With puts the furniture in.
    public static RoomPlan Plan(string name, float half, float end, float top, Arm arm, RoomPlan.Lamp[] lamps, params RoomPlan.Spot[] things) => new RoomPlan
    {
        Name = name,
        Size = SizeOf(half, end, top, arm),
        Middle = MiddleOf(arm),
        Ports = Ports(half, end, arm),
        Solid = Solid(half, end, top, arm).ToArray(),
        Lamps = lamps,
        Things = things,
    };

    // Something that was spilled and dried up, with a round ragged edge.
    public static void Blot(Sculpt s, Paint paint, WallFace f, float u, float v, float d, float wide, float high, float seed)
    {
        const int points = 34;
        Vector3 Rim(int i, float far)
        {
            float a = i * 2f * Mathf.PI / points, r = far * (1f + 0.17f * Mathf.Sin(a * 2f + seed) + 0.11f * Mathf.Sin(a * 3f + seed * 2.1f) + 0.06f * Mathf.Sin(a * 7f + seed * 3.7f));
            return f.At(u + Mathf.Cos(a) * wide * r, v + Mathf.Sin(a) * high * r, d);
        }
        int middle = s.Add(f.At(u, v, d), f.Out, paint);
        for (int i = 0; i < points; i++) s.Add(Rim(i, 0.8f), f.Out, paint);
        for (int i = 0; i < points; i++) s.Add(Rim(i, 1f), f.Out, paint.Times(0.55f));
        for (int i = 0; i < points; i++)
        {
            int a = middle + 1 + i, b = middle + 1 + (i + 1) % points;
            s.Triangle(middle, a, b);
            s.Triangle(a, a + points, b + points);
            s.Triangle(a, b + points, b);
        }
    }

    // A slit for daylight or the moon in the side of the arm.
    public static void Slit(Sculpt s, Arm arm, float half, Paint glow, Paint stone)
    {
        float u = arm.SlitAt(half);
        Rect hole = Rect.MinMaxRect(u - 0.12f, 2.15f, u + 0.12f, 2.8f);
        Flat(s, glow, arm.Wall(1f), hole.xMin, hole.xMax, hole.yMin, hole.yMax, 0.01f);
        Frame(s, arm.Wall(1f), hole, 0.07f, stone);
    }

    public static void Frame(Sculpt s, WallFace f, Rect hole, float wide, Paint paint)
    {
        foreach (float u in new[] { hole.xMin, hole.xMax }) s.Beam(paint, f.At(u, hole.yMin - wide / 2f, 0.02f), f.At(u, hole.yMax + wide / 2f, 0.02f), wide, 0.06f);
        foreach (float v in new[] { hole.yMin, hole.yMax }) s.Beam(paint, f.At(hole.xMin, v, 0.02f), f.At(hole.xMax, v, 0.02f), wide, 0.06f);
    }

    public static Vector3 SizeOf(float half, float end, float top, Arm arm) => V(half + Thick + arm.EndOf(half) + Thick, top + 0.2f, 2f * (end + Thick));
    public static Vector3 MiddleOf(Arm arm) => V(arm.Side * (arm.Long + Thick) / 2f, 0f, 0f);

    // An iron lantern on a rod. The origin is where it hangs from; its lamp shines from Drop lower, just below it, or its own bars would stripe the walls.
    public const float Drop = 1.1f;
    public static GameObject Lantern(string name, Paint glass)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Paint iron = Ironwork.Iron;
        s.Beam(iron, Vector3.zero, V(0f, -0.42f, 0f), 0.016f, 0.016f);
        s.Lathe(iron, V(0f, -0.55f, 0f), Vector3.up, 6, H(0.15f, 0f), H(0.03f, 0.12f), H(0f, 0.13f));
        s.Lathe(iron, V(0f, -0.9f, 0f), Vector3.up, 6, H(0f, -0.03f), H(0.12f, 0f), H(0.12f, 0.03f), H(0f, 0.03f));
        for (int i = 0; i < 6; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
            s.Beam(iron, V(0f, -0.88f, 0f) + way * 0.11f, V(0f, -0.54f, 0f) + way * 0.13f, 0.012f, 0.012f);
        }
        s.Prism(glass, V(0f, -0.87f, 0f), H(0.025f, 0.025f), V(0f, -0.76f, 0f), H(0.022f, 0.022f));
        model.Part("Lantern", null, Vector3.zero, s);
        model.Part("Candle", null, V(0f, -0.76f, 0f), Shared.Flame((0f, 0f, 0.11f, 0.022f, 0f)));
        return model.Save();
    }

    // The hole of the contract, as deep as the wall. The frame in it comes from the castle.
    public static void Doorway(Sculpt s, WallFace f, float half, float top, Paint stone, Paint flag)
    {
        const float hole = RoomPlan.HoleWide / 2f, high = RoomPlan.HoleHigh;
        Flat(s, stone, f, -half, half, high, top);
        if (half > hole) foreach (float side in Sides) Flat(s, stone, f, side * hole, side * half, 0f, high);
        Flat(s, stone.Times(0.6f), Vector3.down, f.At(-hole, high), f.At(hole, high), f.At(hole, high, -Thick), f.At(-hole, high, -Thick));
        Flat(s, flag.Times(0.8f), Vector3.up, f.At(-hole, 0f), f.At(hole, 0f), f.At(hole, 0f, -Thick), f.At(-hole, 0f, -Thick));
        foreach (float side in Sides) Flat(s, stone.Times(0.7f), f.Right * -side, f.At(side * hole, 0f), f.At(side * hole, high), f.At(side * hole, high, -Thick), f.At(side * hole, 0f, -Thick));
    }
}
