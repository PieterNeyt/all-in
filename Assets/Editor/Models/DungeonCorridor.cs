using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The dark corridor of the dungeon: one torch, and TorchOut blows it out. The room is wider than it looks, because the cells lie behind its walls.
public static class DungeonCorridor
{
    public const string Name = "Dungeon corridor", TorchLight = "Torch light";
    const string CellDoorName = "Dungeon corridor cell door";
    const float Half = 1.25f, End = 5f, Spring = 2.75f, Top = 4f, CellHalf = 0.6f, CellHigh = 2.1f, CellDeep = 0.85f, CellAt = 0.2f, Around = 0.2f, TorchAt = 0.2f, HatchDeep = 0.4f, LockedAt = 2.05f, ManAt = 1.15f, TallyFrom = -4.85f, TallyTo = -3.1f;

    static readonly Paint Rock = Paint.Of("#4c4b4a", 0.45f).With(Pattern.Masonry, "#232424", 0.9f), Damp = Paint.Of("#363a37", 0.6f).With(Pattern.Masonry, "#181b19", 0.9f), Flag = Paint.Of("#3d3c3b", 0.55f).With(Pattern.Masonry, "#1b1b1b", 1.2f), Black = Paint.Of("#070707", 0.2f), Water = Paint.Of("#0e1719", 0.92f),
        Rust = Paint.Of("#3a241a", 0.2f, 0.4f).With(Pattern.Metal, "#1c100b", 3f), Straw = Paint.Of("#5e5030", 0.05f).With(Pattern.Strands, "#332a16", 1f),
        Dead = Paint.Of("#6b6552", 0.16f).With(Pattern.Skin, "#332f26", 1f), Hair = Paint.Of("#14100d", 0.25f), Rag = Paint.Of("#3e382c", 0.03f).With(Pattern.Cloth, "#1b1813", 1f), Scratch = Paint.Of("#8d897f", 0.05f), Dried = Paint.Of("#210706", 0.25f), Clay = Paint.Of("#5a4030", 0.2f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);
    static readonly Rect Cell = Rect.MinMaxRect(CellAt - CellHalf, 0f, CellAt + CellHalf, CellHigh);
    // Nobody opened this one again.
    static readonly Rect Locked = Rect.MinMaxRect(LockedAt - CellHalf, 0f, LockedAt + CellHalf, CellHigh);
    static readonly Rect[] Hatches = { Rect.MinMaxRect(2.4f, 1.55f, 3f, 1.95f) };

    // For the task: the levers between the bin and the cell, and the middle of the grate.
    public static Vector3 LeverAt(int i) => Right.At(-1.52f + 0.29f * i, 1.2f);
    public static float LeverTurn => Right.Turn;
    public static Vector3 GrateMiddle => Left.At(Hatches[0].center.x, Hatches[0].center.y, -0.16f);
    public static float GrateTurn => Left.Turn;

    static readonly StraightWay.Arm Out = new StraightWay.Arm(-1f, -1.6f, 1.1f, high: 2.65f);
    // To the left the arm, to the right the cell.
    static float ToLeft => Out.EndOf(Half) + RoomPlan.WallThick;
    const float ToRight = Half + CellDeep + Around;

    static IEnumerable<RoomPlan.Box> Solid()
    {
        const float past = End + RoomPlan.WallThick, wide = 2f * (Half + CellDeep + Around);
        yield return new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(wide, 0.2f, 2f * past));
        yield return new RoomPlan.Box("Ceiling", V(0f, Top + 0.1f, 0f), V(wide, 0.2f, 2f * past));
        foreach (RoomPlan.Box box in StraightWay.SolidArm(Half, End, Top, Out).Concat(Hideouts.HollowWall("Wall right", Right, -past, past, Top, (Cell, RoomPlan.WallThick), (Locked, RoomPlan.WallThick))).Concat(StraightWay.Ends(Half, End, Top))) yield return box;
        // Around whoever hides in there, and the bars before him.
        foreach (float at in new[] { CellAt, LockedAt })
        {
            yield return new RoomPlan.Box("Cell back", Right.At(at, CellHigh / 2f, -CellDeep - Around / 2f), V(Around, CellHigh, 2f * CellHalf));
            foreach (float side in Sides) yield return new RoomPlan.Box("Cell side", Right.At(at + side * (CellHalf + 0.1f), CellHigh / 2f, -CellDeep / 2f - 0.1f), V(CellDeep + Around, CellHigh, 0.2f));
            yield return new RoomPlan.Box("Cell bars", Right.At(at, CellHigh / 2f, -0.02f), V(0.04f, CellHigh, 2f * CellHalf));
        }
    }

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(ToLeft + ToRight, Top + 0.2f, 2f * (End + RoomPlan.WallThick)),
        Middle = V((ToRight - ToLeft) / 2f, 0f, 0f),
        Ports = StraightWay.Ports(Half, End, Out),
        Solid = Solid().ToArray(),
        Lamps = new[] { new RoomPlan.Lamp(TorchLight, "#ff8f3c", Left.At(TorchAt, 2.4f, 0.32f), 8.5f, 13f, true), new RoomPlan.Lamp("Slit light", "#7f9aa8", Out.Wall(1f).At(Out.SlitAt(Half), 2.4f, 0.15f), 5.5f, 9f) },
        Things = new[] { Left.Spot(RitualThings.TorchName, TorchAt, 1.95f), Right.Spot(CellDoorName, CellAt - CellHalf + 0.03f, 0.03f, 0f) },
        Hides = new[] { new RoomPlan.Hide(HideKind.Cupboard, Right.At(CellAt, 0f, -CellDeep / 2f), Right.Turn, "Leaf") },
    }.With(Hideouts.Ledge(1, Left.At(-4.45f, 0.95f), Left.Turn), Hideouts.Shelf(2, Left.At(1.9f, 1.2f), Left.Turn), Hideouts.SideTable(3, 6, Right.At(3.7f, 0f), Right.Turn), Hideouts.Bin(4, Right.At(-2.6f, 0f), Right.Turn), Hideouts.Hatch(5, V(-0.7f, 0f, 3.6f), 0f));

    public static GameObject Build()
    {
        Seed(53);
        var model = new Model(Name);
        var s = new Sculpt();
        StraightWay.Shell(s, Half, End, Spring, Top, Flag, Rock, Rock.Times(0.7f));
        StraightWay.Wall(s, Left, End, 0.7f, Spring, Damp, Rock, Damp.Times(0.8f), Hatches.Append(Out.Mouth.Around).ToArray());
        StraightWay.Branch(s, Out, Half, 0.7f, Spring, Top, Flag, Damp, Rock, Damp.Times(0.8f), Rock.Times(0.7f), Damp.Times(1.2f));
        // The torch goes out, this does not.
        StraightWay.Slit(s, Out, Half, Paint.Of("#7f9aa8", 0.3f, 0f, 0.7f), Damp);
        Corridors.Cover(s, Damp, Right, -End, End, 0f, 0.7f, 0f, Cell, Locked);
        Corridors.Cover(s, Rock, Right, -End, End, 0.7f, Spring, 0f, Cell, Locked);
        Hollow(s, Right, Cell, CellDeep);
        Hollow(s, Right, Locked, CellDeep);
        foreach (Rect hatch in Hatches)
        {
            Hollow(s, Left, hatch, HatchDeep);
            for (int i = 0; i < 4; i++) Bar(s, Left, Mathf.Lerp(hatch.xMin, hatch.xMax, (i + 0.5f) / 4f), hatch.yMin, hatch.yMax, -0.05f);
        }
        Puddle(s, Water, V(0.35f, 0.008f, -1.7f), 0.55f, 1.3f);
        Puddle(s, Water, V(-0.3f, 0.008f, 2.3f), 0.4f, 0.8f);
        Puddle(s, Straw, Right.At(CellAt, 0.01f, -CellDeep / 2f), 0.34f, 1.4f);
        model.Part("Corridor", null, Vector3.zero, s);
        void Group(string name, WallFace f, float at, System.Action<Sculpt> what)
        {
            var part = new Sculpt();
            what(part);
            model.Part(name, null, f.At(at, 0f), part, Quaternion.Euler(0f, f.Turn, 0f));
        }
        Group("Locked bars", Right, LockedAt, LockedBars);
        Group("Prisoner", Right, LockedAt, Prisoner);
        Group("Key", Right, LockedAt, Key);
        Group("Tally", Right, (TallyFrom + TallyTo) / 2f, Tally);
        Group("Bed", Right, -3.75f, Bed);
        Group("Chains", Left, ManAt, Chains);
        return model.Save();
    }

    // ---- Everything below stands with its origin on the wall, on the floor; +z goes into the corridor.

    static void LockedBars(Sculpt s)
    {
        for (int i = 0; i <= 7; i++) s.Lathe(Rust, V(CellHalf * (i / 3.5f - 1f) * 0.98f, 0f, -0.05f), Vector3.up, 8, H(0.013f, 0f), H(0.0115f, 0.9f), H(0.0115f, 1.1f), H(0.013f, CellHigh));
        foreach (float y in new[] { 0.06f, 0.95f, CellHigh - 0.06f })
        {
            s.Box(Rust, V(0f, y, -0.05f), V(CellHalf, 0.024f, 0.008f), 0.003f, null, 1);
            for (int i = 0; i <= 7; i++) Ironwork.Rivet(s, Rust, V(CellHalf * (i / 3.5f - 1f) * 0.96f, y, -0.042f), Vector3.forward, 0.012f);
        }
        // A chain around the bars, and a lock as large as a hand.
        foreach (float y in new[] { 1.0f, 1.05f }) Ironwork.Ring(s, Rust, V(0.43f, y, -0.05f), V(0.1f, 1f, 0.15f), Vector3.right, 0.1f, 0.034f, 0.011f, 14, 5);
        s.Box(Rust.Times(1.4f), V(0.4f, 0.87f, 0.0f), V(0.052f, 0.06f, 0.02f), 0.012f, Quaternion.Euler(0f, 0f, 7f), 2);
        Ironwork.Ring(s, Rust, V(0.405f, 0.94f, 0f), Vector3.forward, Vector3.up, 0.05f, 0.033f, 0.0085f, 14, 6);
        s.Lathe(Black, V(0.4f, 0.865f, 0.0205f), Vector3.forward, 8, H(0.011f, 0f), H(0f, 0.001f));
    }

    // He lies with his forehead against the bars, and his arm is as long as it gets.
    static void Prisoner(Sculpt s)
    {
        Vector3 hips = V(-0.26f, 0.13f, -0.62f), chest = V(-0.02f, 0.27f, -0.38f), neck = V(0.07f, 0.3f, -0.24f), head = V(0.075f, 0.24f, -0.145f), right = V(0.17f, 0.25f, -0.31f), left = V(-0.06f, 0.37f, -0.24f);
        var body = new Volume().Ball(hips, V(0.13f, 0.095f, 0.1f)).Limb(hips, chest, 0.07f, 0.095f, 0.04f).Ball(chest, V(0.12f, 0.1f, 0.12f), 0.04f).Limb(chest, neck, 0.075f, 0.038f, 0.03f).Limb(neck, head, 0.034f, 0.04f)
            .Limb(chest, right, 0.05f, 0.045f, 0.03f).Limb(chest, left, 0.05f, 0.045f, 0.03f).Ball(head, V(0.07f, 0.1f, 0.078f), 0.02f, Quaternion.Euler(55f, 0f, 0f));
        // One counts his ribs, and every bone of his back.
        Vector3 along = (chest - hips).normalized;
        body.Fold(p => { float t = Vector3.Dot(p - chest, along); return 0.0065f * (0.5f + 0.5f * Mathf.Sin(t * 175f)) * Flesh.Bell(t + 0.02f, 0.11f); });
        int skin = s.Count;
        body.Skin(s, Dead, 0.017f);
        for (int i = 0; i < 11; i++) s.Lathe(Dead, Vector3.Lerp(hips, neck, i / 10f) + V(-0.02f, 0.082f + 0.035f * Mathf.Sin(i / 10f * Mathf.PI) - 0.04f * (i / 10f), 0f), Vector3.up, 6, H(0.017f, -0.012f), H(0.011f, 0.004f), H(0f, 0.007f));
        void Arm(Vector3 from, Vector3 elbow, Vector3 wrist) => new Volume().Limb(from, elbow, 0.036f, 0.029f).Ball(elbow, V(0.031f, 0.031f, 0.031f)).Limb(elbow, Vector3.Lerp(elbow, wrist, 0.4f), 0.028f, 0.029f).Limb(Vector3.Lerp(elbow, wrist, 0.4f), wrist, 0.029f, 0.019f).Skin(s, Dead, 0.015f);
        Vector3 reach = V(0.18f, 0.055f, 0.2f), grip = V(-0.255f, 0.6f, -0.03f);
        Arm(right, V(0.19f, 0.12f, -0.08f), reach);
        Arm(left, V(-0.2f, 0.42f, -0.12f), grip);
        // The hand on the floor: spread, with nails that broke long ago.
        s.Box(Dead, reach + V(0f, -0.018f, 0.055f), V(0.036f, 0.012f, 0.045f), 0.012f, Quaternion.Euler(14f, 0f, 0f), 2);
        for (int i = 0; i < 5; i++)
        {
            float lean = i == 4 ? -0.95f : (i - 1.4f) * 0.2f, far = i == 4 ? 0.06f : i == 0 || i == 3 ? 0.082f : 0.1f;
            Vector3 root = reach + V(i == 4 ? -0.03f : (i - 1.5f) * 0.019f, -0.028f, i == 4 ? 0.035f : 0.09f), way = V(Mathf.Sin(lean), 0f, Mathf.Cos(lean));
            s.Tube(Dead, new[] { root, root + way * far * 0.45f + Vector3.up * 0.018f, V(root.x, 0.01f, root.z) + way * far }, t => Mathf.Lerp(0.0095f, 0.006f, t), 6);
            // What it did to the floor.
            Vector3 end = V(root.x, 0.012f, root.z) + way * (far + 0.004f), aside = Vector3.right * 0.0024f;
            if (i < 4) Flat(s, Scratch.Times(0.7f), Vector3.up, end - aside, end + aside, end - way * (0.12f + 0.02f * i) + aside * 0.3f + V(0.01f, 0f, 0f), end - way * (0.12f + 0.02f * i) - aside * 0.3f + V(0.01f, 0f, 0f));
        }
        // The other one holds a bar.
        for (int i = 0; i < 4; i++)
        {
            float y = grip.y + 0.052f - i * 0.021f;
            s.Tube(Dead, 0.0085f, 5, V(-0.225f, y, -0.035f), V(-0.232f, y + 0.004f, -0.018f), V(-0.262f, y + 0.002f, -0.012f), V(-0.286f, y - 0.002f, -0.03f), V(-0.283f, y - 0.004f, -0.05f));
        }
        s.Box(Dead, grip + V(0.03f, 0.022f, -0.012f), V(0.012f, 0.044f, 0.026f), 0.011f, null, 2);
        // Legs drawn in; one ankle is still on its chain.
        foreach ((Vector3 hip, Vector3 knee, Vector3 foot) in new[] { (V(-0.3f, 0.15f, -0.57f), V(-0.48f, 0.36f, -0.36f), V(-0.42f, 0.05f, -0.24f)), (V(-0.2f, 0.1f, -0.7f), V(0.22f, 0.13f, -0.74f), V(0.44f, 0.05f, -0.52f)) })
        {
            new Volume().Limb(hip, knee, 0.058f, 0.04f).Ball(knee, V(0.042f, 0.042f, 0.042f)).Limb(knee, Vector3.Lerp(knee, foot, 0.35f), 0.036f, 0.036f).Limb(Vector3.Lerp(knee, foot, 0.35f), foot, 0.036f, 0.022f).Limb(foot + V(0f, -0.015f, -0.02f), foot + V(0.02f, -0.025f, 0.12f), 0.026f, 0.02f).Cut(V(0f, 0.008f, 0f), Vector3.down).Skin(s, Dead, 0.017f);
        }
        s.Shade(skin, (p, n, now) => (p - head).magnitude < 0.125f && p.y > head.y - 0.07f ? Hair.Color : now * (0.62f + 0.6f * Flesh.Noise(p, 26f)) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(p.y * 7f)));
        Ironwork.Hoop(s, Rust, V(0.4f, 0.085f, -0.555f), V(0.6f, -0.25f, 0.6f), 0.034f, 0.009f, 14, 5);
        Ironwork.Chain(s, Rust, V(0.42f, 0.03f, -0.6f), V(0.5f, 0.02f, -0.8f), 0.05f, 0.008f);
        Ironwork.Chain(s, Rust, V(0.5f, 0.03f, -0.82f), V(0.5f, 0.55f, -0.83f), 0.05f, 0.008f);
        // A rag around the hips, and hair that kept growing for a while.
        HallFurniture.Soft(s, Rag, 9, 25, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = 0.115f + 0.012f * Mathf.Sin(a * 7f + 2f * r) + 0.035f * r;
            Vector3 up = along, x = Vector3.Cross(Vector3.up, up).normalized, y = Vector3.Cross(up, x);
            Vector3 p = hips + up * (0.1f - 0.24f * r) + (x * Mathf.Cos(a) * 1.15f + y * Mathf.Sin(a)) * wide;
            return V(p.x, Mathf.Max(0.012f, p.y), Mathf.Max(-CellDeep + 0.02f, p.z));
        }, (r, c) => 0.8f + 0.3f * Mathf.Sin(c * 14f * Mathf.PI));
        for (int i = 0; i < 30; i++)
        {
            float own = Own(V(i, 0f, 0f), 181), other = Own(V(i, 1f, 0f), 182), a = Mathf.Lerp(-2.4f, 2.4f, i / 29f);
            Vector3 root = head + V(Mathf.Sin(a) * 0.066f, 0.07f - 0.03f * Mathf.Abs(a), -0.03f - 0.03f * Mathf.Cos(a)), low = V(root.x * 1.3f - 0.02f + 0.06f * (own - 0.5f), 0.02f, head.z + 0.03f + 0.13f * other * Mathf.Cos(a * 0.5f));
            s.Tube(Hair, new[] { head + V(0f, 0.075f, -0.05f), root + V(Mathf.Sin(a) * 0.012f, 0.012f, 0.03f), Vector3.Lerp(root, low, 0.6f) + V(Mathf.Sin(a) * 0.03f, 0f, 0.03f), low }, t => Mathf.Lerp(0.011f, 0.002f, t), 4);
        }
    }

    // A hand's breadth further than he could reach.
    static void Key(Sculpt s)
    {
        int first = s.Count;
        Ironwork.Ring(s, Ironwork.Brass, V(0f, 0f, 0.06f), Vector3.up, Vector3.right, 0.026f, 0.02f, 0.0048f, 16, 6);
        s.Tube(Ironwork.Brass, 0.0055f, 7, V(0f, 0f, 0.036f), V(0f, 0f, -0.075f));
        foreach ((float z, float wide) in new[] { (-0.05f, 0.016f), (-0.062f, 0.01f), (-0.071f, 0.018f) }) s.Box(Ironwork.Brass, V(wide, 0f, z), V(wide, 0.003f, 0.004f), 0.001f, null, 1);
        s.Lathe(Ironwork.Brass, V(0f, 0f, 0.028f), Vector3.forward, 8, H(0.006f, -0.004f), H(0.009f, 0f), H(0.006f, 0.004f));
        s.Move(first, V(0.2f, 0.018f, 0.53f), Quaternion.Euler(0f, 62f, 0f), 1.15f);
    }

    // Every day a stroke, five to a bundle. They begin where one kneels, and go on to where nobody can reach.
    static void Tally(Sculpt s)
    {
        const float half = (TallyTo - TallyFrom) / 2f, wide = 0.185f, high = 0.15f;
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        int columns = Mathf.FloorToInt(2f * half / wide);
        void Stroke(Vector2 a, Vector2 b, float size, float light)
        {
            Vector2 middle = Vector2.Lerp(a, b, 0.45f), aside = H(b.y - a.y, a.x - b.x).normalized * size;
            Flat(s, Scratch.Times(light), f.Out, f.At(a.x, a.y, 0.004f), f.At(middle.x + aside.x, middle.y + aside.y, 0.004f), f.At(b.x, b.y, 0.004f), f.At(middle.x - aside.x, middle.y - aside.y, 0.004f));
        }
        for (int row = 0; row < 17; row++)
            for (int column = 0; column < columns; column++)
            {
                Vector3 seed = V(row, column, 0f);
                float v = 0.42f + row * high, u = -half + (column + 0.5f) * wide + 0.02f * (Own(seed, 190) - 0.5f);
                // Rows are not straight, some bundles are gone, and higher up there are fewer.
                if (Own(seed, 191) < 0.06f + 0.5f * Mathf.Clamp01((v - 1.7f) / 1.4f)) continue;
                v += 0.03f * Mathf.Sin(column * 0.9f + row) + 0.02f * Own(seed, 192);
                bool isLast = row == 8 && column == columns - 1;
                float light = 0.4f + 0.45f * Own(seed, 193);
                for (int i = 0; i < (isLast ? 2 : 4); i++)
                {
                    float x = u + (i - 1.5f) * 0.03f;
                    Stroke(H(x + 0.008f * (Own(seed, 194 + i) - 0.5f), v + 0.052f), H(x + 0.02f * (Own(seed, 198 + i) - 0.5f), v - 0.05f + 0.015f * Own(seed, 202 + i)), 0.0032f, isLast ? 1.1f : light);
                }
                if (!isLast) Stroke(H(u - 0.068f, v - 0.03f), H(u + 0.068f, v + 0.032f), 0.0035f, light);
                // What he did it with still sticks in the joint.
                else s.Tube(Rust, 0.004f, 5, f.At(u + 0.02f, v - 0.075f, -0.01f), f.At(u + 0.026f, v - 0.082f, 0.06f));
            }
    }

    // Straw, a blanket that somebody still shook out, a bowl licked clean.
    static void Bed(Sculpt s)
    {
        for (int i = 0; i < 90; i++)
        {
            float own = Own(V(i, 0f, 1f), 210), other = Own(V(i, 1f, 1f), 211), turn = Own(V(i, 2f, 1f), 212) * Mathf.PI, x = (own - 0.5f) * 1.5f, z = 0.05f + 0.34f * other * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 0.6f)), length = 0.06f + 0.09f * Own(V(i, 3f, 1f), 213), up = 0.012f + 0.03f * Own(V(i, 4f, 1f), 214);
            Vector3 at = V(x, up, z), way = V(Mathf.Cos(turn), 0.12f * (own - 0.5f), Mathf.Sin(turn) * 0.7f) * length;
            s.Prism(Straw.Times(0.7f + 0.7f * other), at - way, H(0.0025f, 0.0025f), at + Vector3.up * 2f * way.magnitude - way, H(0.0015f, 0.0015f), Quaternion.FromToRotation(Vector3.up, way));
        }
        StraightWay.Blot(s, Straw.Times(0.55f), new WallFace(Vector3.zero, Vector3.right, Vector3.back, Vector3.up), 0f, -0.2f, 0.01f, 0.66f, 0.17f, 1f);
        HallFurniture.Soft(s, Rag, 16, 27, (r, c) =>
        {
            float x = Mathf.Lerp(-0.62f, 0.12f, c), t = r;
            return V(x + 0.05f * Mathf.Sin(t * 5f), 0.045f + 0.05f * Mathf.Abs(Mathf.Sin(x * 9f + 3f * t)) * Mathf.Sin(t * Mathf.PI) + 0.018f * Mathf.Sin(x * 31f + 9f * t), Mathf.Lerp(0.36f, 0.05f, t) + 0.03f * Mathf.Sin(x * 13f));
        }, (r, c) => 0.75f + 0.4f * Mathf.Abs(Mathf.Sin(Mathf.Lerp(-0.62f, 0.12f, c) * 9f + 3f * r)));
        Vector3 bowl = V(0.44f, 0.014f, 0.27f);
        s.Lathe(Clay, bowl, Vector3.up, 18, H(0.04f, 0f), H(0.045f, 0.008f), H(0.085f, 0.045f), H(0.089f, 0.052f), H(0.083f, 0.052f), H(0.05f, 0.02f), H(0f, 0.014f));
        s.Tube(Clay.Times(0.8f), new[] { bowl + V(-0.02f, 0.03f, 0.02f), bowl + V(0.06f, 0.057f, 0.05f), bowl + V(0.14f, 0.075f, 0.09f) }, t => Mathf.Lerp(0.011f, 0.0055f, t), 6);
    }

    // He hung here so long that he is still on the wall.
    static void Chains(Sculpt s)
    {
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        float Man(Vector2 p)
        {
            float Line(Vector2 a, Vector2 b, float ra, float rb) { float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return Mathf.Lerp(ra, rb, t) - (p - Vector2.Lerp(a, b, t)).magnitude; }
            float most = Mathf.Max(Line(H(0.06f, 1.5f), H(0.05f, 1.56f), 0.075f, 0.085f), Line(H(0f, 1.32f), H(0f, 0.86f), 0.15f, 0.11f));
            foreach (float side in Sides) most = Mathf.Max(most, Mathf.Max(Mathf.Max(Line(H(side * 0.13f, 1.34f), H(side * 0.3f, 1.5f), 0.05f, 0.04f), Line(H(side * 0.3f, 1.5f), H(side * 0.33f, 1.76f), 0.04f, 0.03f)), Line(H(side * 0.07f, 0.86f), H(side * 0.1f, 0.12f), 0.075f, 0.035f)));
            return most;
        }
        // Greasy at the edge, and nearly black where he leaned.
        foreach ((float less, float light, float d) in new[] { (0f, 0.66f, 0.004f), (0.035f, 0.42f, 0.006f) })
        {
            const int columns = 45, rows = 81;
            float Deep(Vector2 p) => Man(p) - less + 0.035f * (Flesh.Noise(V(p.x, p.y, less), 16f) - 0.5f);
            int first = s.Count;
            var deep = new float[columns * rows];
            for (int i = 0; i < rows; i++) for (int k = 0; k < columns; k++)
            {
                Vector2 p = H(Mathf.Lerp(-0.5f, 0.5f, k / (columns - 1f)), Mathf.Lerp(0.03f, 1.85f, i / (rows - 1f)));
                float at = deep[i * columns + k] = Deep(p);
                // The points next to the edge go onto it.
                Vector2 way = H(Deep(p + H(0.004f, 0f)) - Deep(p - H(0.004f, 0f)), Deep(p + H(0f, 0.004f)) - Deep(p - H(0f, 0.004f))) / 0.008f;
                if (Mathf.Abs(at) < 0.022f) p -= way * (at / Mathf.Max(0.3f, way.sqrMagnitude));
                s.Add(f.At(p.x, p.y, d), f.Out, (p.y < 0.7f ? Damp : Rock).Times(light));
            }
            for (int i = 0; i < rows - 1; i++) for (int k = 0; k < columns - 1; k++)
            {
                int a = i * columns + k, b = a + columns;
                if (Mathf.Min(Mathf.Min(deep[a], deep[a + 1]), Mathf.Min(deep[b], deep[b + 1])) < -0.022f) continue;
                s.Triangle(first + a, first + b, first + b + 1);
                s.Triangle(first + a, first + b + 1, first + a + 1);
            }
        }
        foreach (float side in Sides)
        {
            Vector3 ring = f.At(side * 0.33f, 2.05f, 0.03f), low = f.At(side * 0.335f, side < 0f ? 1.72f : 1.5f, 0.045f);
            s.Lathe(Rust, f.At(side * 0.33f, 2.06f), f.Out, 8, H(0.045f, 0f), H(0.04f, 0.01f), H(0.014f, 0.012f), H(0.012f, 0.03f), H(0f, 0.034f));
            Ironwork.Chain(s, Rust, ring, low, 0.05f, 0.0085f);
            Ironwork.Ring(s, Rust, low + V(0f, -0.045f, 0f), V(0.2f, 0f, 1f), Vector3.up, 0.045f, 0.04f, 0.0105f, 16, 6);
        }
        // One of the two was not opened.
        int hand = s.Count;
        Shrouded.Hand(s, Vector3.zero, Quaternion.identity);
        s.Tube(Dead, new[] { V(0f, -0.01f, 0f), V(0.003f, 0.09f, 0f), V(0f, 0.15f, 0.003f) }, t => Mathf.Lerp(0.022f, 0.028f, t), 8);
        s.Lathe(Dried, V(0f, 0.152f, 0.003f), Vector3.up, 8, H(0.029f, -0.004f), H(0.02f, 0.008f), H(0f, 0.002f));
        s.Lathe(Ironwork.Bone, V(0.006f, 0.15f, 0.003f), Vector3.up, 6, H(0.009f, 0f), H(0.008f, 0.03f), H(0f, 0.026f));
        s.Shade(hand, (p, n, now) => Color.Lerp(now, Dried.Color, 0.8f * Flesh.Step(0.03f, 0.13f, p.y)));
        s.Move(hand, f.At(-0.335f, 1.64f, 0.05f), Quaternion.Euler(6f, 25f, -12f), 1f);
    }

    // What one sees through a square hole.
    static void Hollow(Sculpt s, WallFace f, Rect hole, float deep)
    {
        Flat(s, Black.Times(2f), f, hole.xMin, hole.xMax, hole.yMin, hole.yMax, -deep);
        foreach (float u in new[] { hole.xMin, hole.xMax }) Flat(s, Rock.Times(0.6f), f.Right * (hole.center.x - u), f.At(u, hole.yMin), f.At(u, hole.yMax), f.At(u, hole.yMax, -deep), f.At(u, hole.yMin, -deep));
        foreach (float v in new[] { hole.yMin, hole.yMax }) Flat(s, Rock.Times(0.5f), f.Up * (hole.center.y - v), f.At(hole.xMin, v), f.At(hole.xMax, v), f.At(hole.xMax, v, -deep), f.At(hole.xMin, v, -deep));
    }

    static void Bar(Sculpt s, WallFace f, float u, float v0, float v1, float d) => s.Lathe(Rust, f.At(u, v0, d), Vector3.up, 8, H(0.0125f, 0f), H(0.0125f, v1 - v0));

    // It hangs open a little. The origin is on the wall, at the foot of its hinge, and it goes on along +x.
    static GameObject CellDoor()
    {
        const float wide = 2f * CellHalf - 0.06f, high = CellHigh - 0.06f;
        var model = new Model(CellDoorName);
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);
        for (int i = 0; i <= 7; i++) Bar(s, f, wide * i / 7f, 0f, high, 0f);
        foreach (float v in new[] { 0.04f, 0.85f, high - 0.04f }) s.Box(Rust, f.At(wide / 2f, v), V(wide / 2f, 0.025f, 0.01f), 0.003f, null, 1);
        s.Box(Rust, f.At(wide - 0.08f, 1.02f), V(0.06f, 0.08f, 0.025f), 0.005f, null, 1);
        Transform hinge = model.Joint("Hung", null, Vector3.zero, Quaternion.Euler(0f, -12f, 0f));
        model.Part("Leaf", hinge, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject[] Things() => new[] { CellDoor() };
}
