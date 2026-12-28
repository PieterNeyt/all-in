using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands in the crypt, with its solids, places for loot and places to hide. Origin on the floor in the middle of the back, the front looks along +z.
public static class CryptThings
{
    public const string Bells = "Crypt bells", NightLight = "Crypt night light", BedModel = "Crypt bed", TrayBed = "Crypt bed tray", MadeBed = "Crypt bed made", ShutModel = "Crypt shut bed", TeethTable = "Crypt night table teeth",
        StandingModel = "Crypt standing coffin", EmptyModel = "Crypt empty coffin", DoubleModel = "Crypt double room", DeskModel = "Crypt desk", SlabModel = "Crypt slab";
    public static string SleeperName(int which) => $"Crypt sleeper {which}";

    static readonly Paint Wood = Paint.Of("#33241b", 0.1f).With(Pattern.Wood, "#130c09", 1f), Pale = Paint.Of("#46352a", 0.08f).With(Pattern.Wood, "#1d130e", 1f), Dark = Paint.Of("#070505", 0.02f), Lining = Paint.Of("#4b2526", 0.03f).With(Pattern.Cloth, "#241011", 0.8f), Iron = Paint.Of("#1c191a", 0.22f, 0.5f), Brass = Paint.Of("#6e5628", 0.3f, 0.4f),
        Stone = Weathered("#514b47", "#2a2624", 0.08f), Sheet = Paint.Of("#6b6458", 0.03f).With(Pattern.Cloth, "#3b362e", 1f), Skin = Paint.Of("#6a5a45", 0.12f), Hollow = Paint.Of("#060403", 0.03f), Tooth = Paint.Of("#978a68", 0.2f), Mask = Paint.Of("#1c1a2a", 0.08f).With(Pattern.Cloth, "#0c0b14", 2f),
        Cap = Paint.Of("#5e5648", 0.03f).With(Pattern.Cloth, "#35302a", 2f), Paper = Paint.Of("#7e7460", 0.05f), Glass = Paint.Of("#39423f", 0.6f), Leather = Paint.Of("#3c2a1c", 0.15f).With(Pattern.Leather, "#1c120b", 4f), Moss = Paint.Of("#1f2618", 0.03f), Cord = Paint.Of("#7a2420", 0.05f);
    static readonly Paint[] Blankets = { Paint.Of("#46302f", 0.03f).With(Pattern.Cloth, "#241615", 1f), Paint.Of("#2f3a38", 0.03f).With(Pattern.Cloth, "#161d1c", 1f), Paint.Of("#4a4231", 0.03f).With(Pattern.Cloth, "#262117", 1f) };

    // A bed: a coffin of 2 m on two trestles.
    const float Long = 2f, Under = 0.4f, Rim = 0.8f, Thick = 0.03f;
    static readonly Vector2[] BedShape = { H(-0.24f, 0f), H(0.24f, 0f), H(0.37f, 0.55f), H(0.29f, Long), H(-0.29f, Long), H(-0.37f, 0.55f) };
    // Seen from above: u to the side, v from head to foot, d up from the trestles.
    static readonly WallFace Lying = new WallFace(V(0f, Under, 0f), Vector3.right, Vector3.forward, Vector3.up);

    // A standing coffin. The window lies between Low and High, before the eyes of whoever stands in it. Split: where the double one is cut in two.
    const float Stands = 0.06f, Tall = 2.1f, Low = 1.38f, High = 1.66f, WindowHalf = 0.14f, SingleDeep = 0.62f, DoubleDeep = 0.74f, Split = 0.19f, HostAt = 0.4f, GuestAt = 0.02f;
    static Vector2[] Upright(float foot, float shoulder, float head) => new[] { H(-foot, 0f), H(foot, 0f), H(shoulder, Low), H(head, Tall), H(-head, Tall), H(-shoulder, Low) };
    static readonly Vector2[] Single = Upright(0.35f, 0.45f, 0.28f), Double = Upright(0.68f, 0.8f, 0.6f);
    static readonly WallFace Upwards = new WallFace(V(0f, Stands, 0f), Vector3.right, Vector3.forward), Flat0 = new WallFace(Vector3.zero, Vector3.right, Vector3.forward);

    static RoomPlan.Piece Piece(string model, Vector3 at, float turn, IEnumerable<RoomPlan.Box> solid, IEnumerable<RoomPlan.Loot> loots, params RoomPlan.Hide[] hides)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = solid.Select(b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, V(b.Turn.x, b.Turn.y + turn, b.Turn.z))).ToArray(),
            Loots = loots.Where(l => l.Number > 0).Select(l => l.Moved(at + way * l.At, turn + l.Turn)).ToArray(),
            Hides = hides.Select(h => new RoomPlan.Hide(h.Kind, at + way * h.At, turn + h.Turn, h.Leaf)).ToArray(),
        };
    }

    static RoomPlan.Box Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0));

    // ---- What the room asks for. Loot number 0: nothing lies there.

    static IEnumerable<RoomPlan.Box> Trestles() => new[] { Solid("Bed", -0.3f, 0.3f, 0f, Under, 0.28f, 0.38f), Solid("Bed", -0.3f, 0.3f, 0f, Under, 1.62f, 1.72f) };
    static IEnumerable<RoomPlan.Box> HollowBed() => Trestles().Concat(new[] { Solid("Bed", -0.33f, 0.33f, Under, Under + 0.04f, 0f, Long), Solid("Bed", -0.37f, -0.32f, Under, Rim, 0f, Long), Solid("Bed", 0.32f, 0.37f, Under, Rim, 0f, Long), Solid("Bed", -0.3f, 0.3f, Under, Rim, 0f, 0.04f), Solid("Bed", -0.3f, 0.3f, Under, Rim, Long - 0.04f, Long) });
    static RoomPlan.Loot Beneath(int number) => new RoomPlan.Loot(number, StashKind.Below, Size.Medium, V(0f, 0.005f, 1f), 90f);

    // Somebody sleeps in it. M below it, M on the tray over his legs.
    public static RoomPlan.Piece Bed(int below, int tray, Vector3 at, float turn) => Piece(tray > 0 ? TrayBed : BedModel, at, turn, Trestles().Append(Solid("Bed", -0.35f, 0.35f, Under, Rim + 0.03f, 0f, Long)).Append(Solid("Sleeper", -0.2f, 0.2f, Rim, 0.97f, 0.05f, 1.12f)),
        new[] { Beneath(below), new RoomPlan.Loot(tray, StashKind.Open, Size.Medium, V(0f, 0.853f, 1.6f)) });

    // Nobody yet. G in it.
    public static RoomPlan.Piece EmptyBed(int below, int inside, Vector3 at, float turn) => Piece(MadeBed, at, turn, HollowBed(), new[] { Beneath(below), new RoomPlan.Loot(inside, StashKind.Open, Size.Large, V(0f, Under + 0.06f, 0.85f)) });

    // M below the lid, which slides to the foot.
    public static RoomPlan.Piece ShutBed(int below, int inside, Vector3 at, float turn) => Piece(ShutModel, at, turn, HollowBed(), new[] { Beneath(below), new RoomPlan.Loot(inside, StashKind.Inside, Size.Medium, V(0f, Under + 0.045f, 0.6f)).Below("Lid", V(8f, 0f, 0f), V(0f, 0.02f, 0.85f), 6f) });

    // K in the drawer, or K on top. 0.47 wide, 0.4 deep, 0.62 high.
    public static RoomPlan.Piece NightTable(int drawer, int top, Vector3 at, float turn) => Piece(TeethTable, at, turn, new[] { Solid("Night table", -0.22f, 0.22f, 0f, 0.62f, 0f, 0.36f) },
        new[] { new RoomPlan.Loot(drawer, StashKind.Inside, Size.Small, V(0f, 0.445f, 0.25f)).InDrawer("Drawer", 0.26f, 2f), new RoomPlan.Loot(top, StashKind.Open, Size.Small, V(0.02f, 0.623f, 0.2f)) });

    // G inside. 0.9 wide, 0.65 deep, 2.16 high; the lid needs 0.75 before it.
    public static RoomPlan.Piece Standing(int inside, Vector3 at, float turn) => Piece(StandingModel, at, turn, HollowStanding(0.45f, SingleDeep, false), new[] { new RoomPlan.Loot(inside, StashKind.Inside, Size.Large, V(0f, Stands + 0.035f, 0.31f)).Below("Lid", V(0f, -108f, 0f), default, 5f) });

    // For everybody, with a window before the eyes.
    public static RoomPlan.Piece StandingEmpty(Vector3 at, float turn) => Piece(EmptyModel, at, turn, HollowStanding(0.45f, SingleDeep, true), new RoomPlan.Loot[0], new RoomPlan.Hide(HideKind.Cupboard, V(0f, Stands, 0.23f), 0f, "Leaf"));

    // For everybody, but the left half is taken. 1.6 wide, 0.77 deep.
    public static RoomPlan.Piece DoubleRoom(Vector3 at, float turn) => Piece(DoubleModel, at, turn, HollowStanding(0.8f, DoubleDeep, true), new RoomPlan.Loot[0], new RoomPlan.Hide(HideKind.Cupboard, V(HostAt, Stands, 0.32f), 0f, "Leaf"));

    static IEnumerable<RoomPlan.Box> HollowStanding(float half, float deep, bool hasFront)
    {
        const string name = "Standing coffin";
        yield return Solid(name, -half, half, 0f, Stands, 0f, deep);
        yield return Solid(name, -half, half, Stands, Tall + Stands, 0f, 0.03f);
        yield return Solid(name, -half, -half + 0.07f, Stands, Tall + Stands, 0f, deep);
        yield return Solid(name, half - 0.07f, half, Stands, Tall + Stands, 0f, deep);
        yield return Solid(name, -half, half, Tall + Stands - 0.03f, Tall + Stands, 0f, deep);
        if (hasFront) yield return Solid(name, -half, half, Stands, Tall + Stands, deep - 0.03f, deep);
    }

    // The reception: a tomb like a table. The origin is the middle. G and M on it; below it the Driver, right under the bells. 2.2 wide, 1 deep, 0.74 high.
    public static RoomPlan.Piece Desk(int large, int medium, Vector3 at, float turn) => Piece(DeskModel, at, turn, new[] { Solid("Desk", -1.1f, 1.1f, 0.61f, 0.74f, -0.5f, 0.5f), Solid("Desk", -1.02f, -0.82f, 0f, 0.61f, -0.42f, 0.42f), Solid("Desk", 0.82f, 1.02f, 0f, 0.61f, -0.42f, 0.42f) },
        new[] { new RoomPlan.Loot(large, StashKind.Open, Size.Large, V(-0.7f, 0.743f, 0f)), new RoomPlan.Loot(medium, StashKind.Open, Size.Medium, V(0.74f, 0.743f, 0.08f), 180f) }, new RoomPlan.Hide(HideKind.Low, V(0f, 0.012f, 0f), 0f));

    // G behind a gravestone that waits for a name. 1 wide; the stone stands 0.8 from the wall.
    public static RoomPlan.Piece Slab(int behind, Vector3 at, float turn) => Piece(SlabModel, at, turn, new[] { Solid("Gravestone", -0.45f, 0.45f, 0f, 1.35f, 0.8f, 0.92f), Solid("Gravestone", -0.52f, 0.52f, 0f, 0.14f, 0.74f, 0.98f) }, new[] { new RoomPlan.Loot(behind, StashKind.Behind, Size.Large, V(0f, 0.012f, 0.4f)) });

    // ---- The models

    public static GameObject[] All() => new[] { BedOf(BedModel, false, true), BedOf(TrayBed, true, true), BedOf(MadeBed, false, false), ShutBedModel(), Asleep(1), Asleep(2), Asleep(3), Table(), StandingCoffin(StandingModel, false), StandingCoffin(EmptyModel, true), DoubleCoffin(), DeskTomb(), SlabStone(), BellRing(), Bracket() };

    static void Board(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    static void Egg(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion? turn = null, int rows = 6, int sides = 9)
    {
        Quaternion way = turn ?? Quaternion.identity;
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around));
            return (middle + way * Vector3.Scale(n, half), way * V(n.x / half.x, n.y / half.y, n.z / half.z).normalized);
        }, rows, sides + 1);
    }

    static Vector2 Heart(Vector2[] shape) => shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / shape.Length));

    // The sides and the back of a coffin, open at the front: outside, inside and the edge.
    public static void Shell(Sculpt s, WallFace f, Vector2[] shape, float deep, Paint outside, Paint inside)
    {
        int count = shape.Length;
        Vector2 heart = Heart(shape);
        Vector2[] inner = shape.Select(p => H(p.x - Mathf.Sign(p.x - heart.x) * Thick, p.y - (Mathf.Abs(p.y - heart.y) > 0.6f ? Mathf.Sign(p.y - heart.y) * Thick : 0f))).ToArray();
        for (int i = 0; i < count; i++)
        {
            Vector2 a = shape[i], b = shape[(i + 1) % count], c = inner[i], d = inner[(i + 1) % count], away = (a + b) * 0.5f - heart;
            Vector3 outward = f.Right * away.x + f.Up * away.y;
            Paint own = outside.Times(Mathf.Lerp(0.8f, 1.15f, Own(f.At(a.x, a.y), 1)));
            // Two planks high.
            for (int k = 0; k < 2; k++) Flat(s, own.Times(k == 0 ? 0.8f : 1f), outward, f.At(a.x, a.y, deep * k / 2f + 0.002f), f.At(b.x, b.y, deep * k / 2f + 0.002f), f.At(b.x, b.y, deep * (k + 1) / 2f - 0.002f), f.At(a.x, a.y, deep * (k + 1) / 2f - 0.002f));
            Flat(s, inside, outward * -1f, f.At(c.x, c.y, Thick), f.At(d.x, d.y, Thick), f.At(d.x, d.y, deep), f.At(c.x, c.y, deep));
            Flat(s, outside.Times(1.25f), f.Out, f.At(a.x, a.y, deep), f.At(b.x, b.y, deep), f.At(d.x, d.y, deep), f.At(c.x, c.y, deep));
        }
        Flat(s, outside.Times(0.6f), f.Out * -1f, shape.Select(p => f.At(p.x, p.y)).ToArray());
        Flat(s, inside.Times(0.75f), f.Out, inner.Select(p => f.At(p.x, p.y, Thick)).ToArray());
    }

    // One flat piece of a lid, seen from both sides and along its edge.
    public static void Plate(Sculpt s, Paint outside, Paint inside, WallFace f, float d0, float d1, params Vector2[] shape)
    {
        Vector2 heart = Heart(shape);
        for (int i = 0; i < shape.Length; i++)
        {
            Vector2 a = shape[i], b = shape[(i + 1) % shape.Length], away = (a + b) * 0.5f - heart;
            Flat(s, outside.Times(0.8f), f.Right * away.x + f.Up * away.y, f.At(a.x, a.y, d0), f.At(b.x, b.y, d0), f.At(b.x, b.y, d1), f.At(a.x, a.y, d1));
        }
        Flat(s, outside, f.Out, shape.Select(p => f.At(p.x, p.y, d1)).ToArray());
        Flat(s, inside, f.Out * -1f, shape.Select(p => f.At(p.x, p.y, d0)).ToArray());
    }

    // A plate with a number that nobody can read any more, and nails around the edge.
    static void Fittings(Sculpt s, WallFace f, float d, Vector2[] shape, float plate)
    {
        Block(s, Brass, f, -0.11f, 0.11f, plate, plate + 0.09f, d, d + 0.008f, 0.004f);
        Flat(s, Dark, f, -0.07f, 0.06f, plate + 0.03f, plate + 0.055f, d + 0.0085f);
        Vector2 heart = Heart(shape);
        foreach (Vector2 p in shape)
        {
            Vector2 at = p + (heart - p).normalized * 0.06f;
            Lean.Head(s, Iron, f.At(at.x, at.y, d), f.Out, 0.013f, 0.01f);
        }
    }

    static void Bier(Sculpt s)
    {
        foreach (float z in new[] { 0.33f, 1.67f })
        {
            Board(s, Wood, -0.33f, 0.33f, Under - 0.06f, Under, z - 0.05f, z + 0.05f);
            Board(s, Wood, -0.27f, 0.27f, 0.1f, 0.15f, z - 0.02f, z + 0.02f);
            foreach (float side in Sides) s.Prism(Wood, V(side * 0.29f, 0f, z), H(0.035f, 0.05f), V(side * 0.24f, Under - 0.06f, z), H(0.03f, 0.045f));
        }
    }

    static GameObject BedOf(string name, bool hasTray, bool isSlept)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Bier(s);
        Shell(s, Lying, BedShape, Rim - Under, Wood, Lining);
        foreach (float side in Sides)
            foreach (float z in new[] { 0.7f, 1.4f })
            {
                float x = side * (0.37f - 0.055f * (z - 0.55f));
                Lean.Cord(s, Iron, 0.009f, 5, V(x, 0.64f, z - 0.08f), V(x + side * 0.035f, 0.61f, z - 0.05f), V(x + side * 0.035f, 0.61f, z + 0.05f), V(x, 0.64f, z + 0.08f));
            }
        if (isSlept)
            // The cord goes through an iron hoop, so that it stays where it is when he gets up.
            Lean.Cord(s, Iron, 0.011f, 6, V(-0.33f, Rim - 0.03f, 1.15f), V(-0.31f, 0.93f, 1.15f), V(-0.2f, 1.0f, 1.15f), V(-0.12f, 1.01f, 1.15f), V(0.12f, 1.01f, 1.15f), V(0.2f, 1.0f, 1.15f), V(0.31f, 0.93f, 1.15f), V(0.33f, Rim - 0.03f, 1.15f));
        // The number of the room at the foot.
        var foot = new WallFace(V(0f, 0f, Long), Vector3.right, Vector3.forward);
        Block(s, Brass, foot, -0.06f, 0.06f, 0.62f, 0.7f, 0.002f, 0.01f, 0.004f);
        Filth.Nails(s, foot, -0.12f, 0.55f, 0.003f, 0.2f);
        if (hasTray)
        {
            Board(s, Pale, -0.36f, 0.36f, Rim + 0.012f, Rim + 0.05f, 1.4f, 1.8f);
            foreach (float side in Sides) Board(s, Wood, side * 0.345f - 0.015f, side * 0.345f + 0.015f, Rim + 0.05f, Rim + 0.075f, 1.4f, 1.8f);
        }
        if (!isSlept)
        {
            // Turned down for the next guest.
            Egg(s, Sheet, V(0f, 0.5f, 0.24f), V(0.22f, 0.07f, 0.13f), null, 5, 10);
            HallFurniture.Soft(s, Sheet.Times(0.8f), 4, 9, (r, c) => V(Mathf.Lerp(-0.26f, 0.26f, c), Under + 0.045f + 0.012f * Mathf.Sin(c * 11f + r * 4f), Mathf.Lerp(1.9f, 1.15f, r)), (r, c) => Mathf.Lerp(0.6f, 1f, Mathf.Sin(c * Mathf.PI)));
        }
        model.Part("Coffin", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.8f, 0.5f + 0.75f * Field(at, 0.3f, 162)));
        return model.Save();
    }

    static GameObject ShutBedModel()
    {
        var model = new Model(ShutModel);
        var s = new Sculpt();
        Bier(s);
        Shell(s, Lying, BedShape, Rim - Under, Wood, Lining);
        model.Part("Coffin", null, Vector3.zero, s);
        var lid = new Sculpt();
        var top = new WallFace(Vector3.zero, Vector3.right, Vector3.forward, Vector3.up);
        Vector2[] raised = BedShape.Select(p => H(p.x * 0.72f, 0.16f + p.y * 0.84f)).ToArray();
        Plate(lid, Pale, Lining, top, 0f, 0.035f, BedShape.Select(p => H(p.x * 1.05f, p.y * 1.02f - 0.02f)).ToArray());
        Plate(lid, Pale.Times(1.1f), Dark, top, 0.035f, 0.06f, raised);
        Fittings(lid, top, 0.06f, raised, 0.62f);
        // From the inside.
        Filth.Nails(lid, new WallFace(V(0f, -0.001f, 0f), Vector3.right, Vector3.forward, Vector3.down), 0f, 0.6f, 0f, 0.4f);
        model.Part("Lid", null, V(0f, Rim + 0.004f, 0f), lid);
        return model.Save();
    }

    // ---- The guests

    // A head from its neck: up through the crown, the face along +z. Dried, with a mask over the eyes and a night cap.
    static Sculpt HeadOf(int which, bool isSnoring)
    {
        var s = new Sculpt();
        Vector3 skull = V(0f, 0.15f, 0f);
        Egg(s, Skin, skull, V(0.077f, 0.1f, 0.093f), null, 9, 14);
        // Cheeks fallen in: the nose is all that is left standing.
        for (int i = 0; i < s.Count; i++)
        {
            Vector3 p = s.Points[i] - skull;
            float cheek = Mathf.Exp(-H(Mathf.Abs(p.x) - 0.06f, p.y + 0.045f).sqrMagnitude / 0.0009f) * Mathf.Clamp01(p.z * 20f);
            s.Points[i] += V(-Mathf.Sign(p.x) * 0.02f, 0f, -0.012f) * cheek;
        }
        s.Prism(Skin.Times(1.1f), V(0f, 0.122f, 0.088f), H(0.015f, 0.018f), V(0f, 0.172f, 0.084f), H(0.007f, 0.007f));
        foreach (float side in Sides)
        {
            Egg(s, Skin.Times(0.9f), V(side * 0.077f, 0.145f, -0.005f), V(0.01f, 0.028f, 0.017f), Quaternion.Euler(0f, side * 20f, 0f), 4, 6);
            Egg(s, Skin.Times(1.1f), V(side * 0.043f, 0.142f, 0.068f), V(0.022f, 0.011f, 0.014f), Quaternion.Euler(0f, side * 28f, side * -14f), 4, 7);
        }
        // The mouth: wide open when it snores.
        float open = isSnoring ? 0.036f : 0.014f, lips = 0.088f - open * 0.35f;
        Egg(s, Hollow, V(0f, lips, 0.071f), V(0.03f, open, 0.02f), null, 5, 10);
        Lean.Cord(s, Skin.Times(0.8f), Enumerable.Range(0, 9).Select(i => { float a = i * Mathf.PI / 4f; return V(Mathf.Sin(a) * 0.033f, lips + Mathf.Cos(a) * (open + 0.004f), 0.083f - Mathf.Abs(Mathf.Sin(a)) * 0.012f); }).ToArray(), _ => 0.0065f, 5);
        for (int i = 0; i < 5; i++)
            if (i != 1 + which % 3) s.Prism(Tooth, V((i - 2) * 0.0105f, lips + open, 0.083f - Mathf.Abs(i - 2) * 0.003f), H(0.0045f, 0.003f), V((i - 2) * 0.0105f, lips + open - 0.015f, 0.085f - Mathf.Abs(i - 2) * 0.003f), H(0.0035f, 0.002f));
        Egg(s, Skin.Times(0.95f), V(0f, 0.05f - open * 0.7f, 0.05f), V(0.043f, 0.02f, 0.034f), null, 5, 9);
        Lean.Cord(s, Skin.Times(0.7f), 0.036f, 7, V(0f, -0.05f, -0.02f), V(0f, 0.08f, -0.012f));
        // The mask of the house, with two sleeping eyes stitched on it.
        s.Sheet(Mask, (r, c) =>
        {
            float a = Mathf.Lerp(-1.75f, 1.75f, c);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float high = Mathf.Lerp(-0.027f, 0.026f, r) * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(1.5f - Mathf.Abs(a))) + (r < 0.5f ? 0.012f * Mathf.Exp(-a * a * 40f) : 0f);
            return (skull + V(way.x * 0.081f, 0.022f + high, way.z * 0.099f), way);
        }, 4, 15);
        foreach (float side in Sides)
            for (int i = 0; i < 4; i++)
            {
                float a = side * (0.27f + 0.13f * i), b = side * (0.27f + 0.13f * (i + 1));
                Vector3 On(float t) => skull + V(Mathf.Sin(t) * 0.083f, 0.018f - 0.009f * Mathf.Sin((Mathf.Abs(t) - 0.27f) / 0.52f * Mathf.PI), Mathf.Cos(t) * 0.101f);
                Lean.Stroke(s, Paper, On(a), On(b), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), 0.0022f);
            }
        // The cap falls to one side.
        float aside = which == 2 ? -1f : 1f;
        Vector3[] line = { skull + V(0f, 0.035f, -0.012f), skull + V(0f, 0.08f, -0.018f), skull + V(aside * 0.025f, 0.125f, -0.03f), skull + V(aside * 0.075f, 0.135f, -0.03f), skull + V(aside * 0.12f, 0.09f, -0.015f), skull + V(aside * 0.135f, 0.03f, 0f) };
        Lean.Cord(s, Cap, line, t => t < 0.1f ? 0.093f : t < 0.3f ? 0.084f : Mathf.Lerp(0.075f, 0.012f, (t - 0.3f) / 0.7f), 10);
        Lean.Cord(s, Cap.Times(1.25f), Enumerable.Range(0, 13).Select(i => { float a = i * Mathf.PI / 6f; return skull + V(Mathf.Sin(a) * 0.09f, 0.052f, Mathf.Cos(a) * 0.103f - 0.004f); }).ToArray(), _ => 0.014f, 5);
        Egg(s, Cap.Times(1.3f), line[5] + Vector3.down * 0.015f, V(0.022f, 0.026f, 0.022f), null, 4, 7);
        return s;
    }

    static void HandAt(Sculpt s, Vector3 wrist, Vector3 along, Vector3 palm, float curl)
    {
        along = along.normalized;
        Vector3 across = Vector3.Cross(along, palm).normalized;
        palm = Vector3.Cross(across, along);
        Egg(s, Skin, wrist + along * 0.04f, V(0.036f, 0.012f, 0.046f), Quaternion.LookRotation(along, palm), 4, 8);
        for (int f = 0; f < 5; f++)
        {
            float spread = (f - 2f) * 0.017f, length = new[] { 0.045f, 0.075f, 0.085f, 0.078f, 0.055f }[f];
            Vector3 root = wrist + along * (f == 0 ? 0.03f : 0.075f) + across * (spread * 1.2f), middle = root + (along + palm * (curl * 0.6f)).normalized * (length * 0.55f) + across * (spread * 0.3f), tip = middle + (along * (1f - curl) + palm * curl).normalized * (length * 0.6f);
            Lean.Cord(s, Skin, new[] { root, middle, tip }, t => 0.0085f - 0.003f * t, 5);
            Lean.Cord(s, Tooth.Times(0.6f), new[] { tip, tip + (tip - middle).normalized * 0.018f }, t => 0.0045f * (1f - t) + 0.0004f, 4);
        }
    }

    // On which side of the sleeper the lid hangs; he gets out on the other one. Away from the cords, and from the night tables that open.
    public static float LidSide(int which) => which == 3 ? -1f : 1f;

    // Half a lid like a roof, as deep as a shoulder. Its own origin is the hinge; it is made shut and CoffinLid turns it.
    const float LidLong = 0.98f, LidHigh = 0.27f;
    static Sculpt HalfLid(float side)
    {
        var s = new Sculpt();
        Vector3 hinge = V(side * 0.375f, 0f, 0f);
        float[] cuts = { -0.015f, 0.55f, LidLong };
        float Half(float z) => z < 0.55f ? Mathf.Lerp(0.245f, 0.38f, z / 0.55f) : Mathf.Lerp(0.38f, 0.297f, (z - 0.55f) / 1.45f);
        // Up along one side, over the top and down the other one.
        Vector3 At(int k, float z, float thin)
        {
            Vector2 p = new[] { H(-1f, 0f), H(-1f, 0.1f), H(-0.55f, LidHigh), H(0.55f, LidHigh), H(1f, 0.1f), H(1f, 0f) }[k];
            return V(p.x * (Half(z) - thin), Mathf.Max(0f, p.y - (k is 0 or 5 ? 0f : thin)), z) - hinge;
        }
        for (int i = 0; i < cuts.Length - 1; i++)
            for (int k = 0; k < 5; k++)
            {
                Vector3 a = At(k, cuts[i], 0f), b = At(k + 1, cuts[i], 0f), c = At(k + 1, cuts[i + 1], 0f), d = At(k, cuts[i + 1], 0f), outward = k == 0 ? Vector3.left : k == 1 ? V(-1f, 1f, 0f) : k == 2 ? Vector3.up : k == 3 ? V(1f, 1f, 0f) : Vector3.right;
                Flat(s, Pale.Times(0.82f + 0.09f * ((k * 2 + i) % 4)), outward, a, b, c, d);
                Flat(s, Lining.Times(0.75f + 0.1f * ((k + i) % 3)), -outward, At(k, cuts[i], Thick), At(k + 1, cuts[i], Thick), At(k + 1, cuts[i + 1], Thick), At(k, cuts[i + 1], Thick));
            }
        foreach ((float z, Vector3 way) in new[] { (cuts[0], Vector3.back), (LidLong, Vector3.forward) })
            for (int k = 0; k < 5; k++) Flat(s, Pale.Times(1.15f), way, At(k, z, 0f), At(k + 1, z, 0f), At(k + 1, z, Thick), At(k, z, Thick));
        // The end at his head is closed.
        Flat(s, Lining, Vector3.forward, Enumerable.Range(0, 6).Select(k => At(k, 0.005f, Thick)).ToArray());
        Flat(s, Pale.Times(0.8f), Vector3.back, Enumerable.Range(0, 6).Select(k => At(k, cuts[0], 0f)).ToArray());
        // A ledge around the foot of it, and buttons in the lining.
        foreach (float x in Sides) Lean.Cord(s, Wood, 0.012f, 5, V(x * Half(0f), 0.012f, 0f) - hinge, V(x * Half(0.55f), 0.012f, 0.55f) - hinge, V(x * Half(LidLong), 0.012f, LidLong) - hinge);
        foreach (float z in new[] { 0.16f, 0.36f, 0.62f, 0.82f })
            foreach (float x in Sides) Lean.Head(s, Lining.Times(1.7f), V(x * 0.1f, LidHigh - Thick, z) - hinge, Vector3.down, 0.014f, 0.007f, 7);
        // Somebody tried it from the inside before.
        var top = new WallFace(V(0f, LidHigh - Thick - 0.001f, 0f) - hinge, Vector3.right, Vector3.forward, Vector3.down);
        Filth.Nails(s, top, 0.02f, 0.5f, 0f, 0.26f);
        Filth.Nails(s, top, -0.07f, 0.72f, 0f, 0.2f, 0.1f);
        var outside = new WallFace(V(0f, LidHigh, 0f) - hinge, Vector3.right, Vector3.forward, Vector3.up);
        Block(s, Brass, outside, -0.08f, 0.08f, 0.3f, 0.4f, 0f, 0.008f, 0.004f);
        foreach (float z in new[] { 0.3f, 0.75f }) Lean.Cord(s, Iron, 0.01f, 6, V(side * Half(z), 0.004f, z - 0.05f) - hinge, V(side * Half(z), 0.004f, z + 0.05f) - hinge);
        return s;
    }

    // Lies in a bed: the head on a pillow, a blanket of the house, and one hand out with the cord. Blanket and Head move, see CryptSleepers.
    // Arm, Blanket and Head are only there while he sleeps, and Cast only when he does not, see VampireLook.
    static GameObject Asleep(int which)
    {
        var model = new Model(SleeperName(which));
        var bed = new Sculpt();
        Egg(bed, Sheet.Times(0.85f), V(0f, 0.74f, 0.23f), V(0.21f, 0.08f, 0.15f), null, 6, 12);
        // The straw below him, with the hollow that he made in it.
        HallFurniture.Soft(bed, Sheet.Times(0.7f), 15, 9, (r, c) =>
        {
            float z = Mathf.Lerp(1.95f, 0.05f, r), half = (z < 0.55f ? Mathf.Lerp(0.24f, 0.37f, z / 0.55f) : Mathf.Lerp(0.37f, 0.29f, (z - 0.55f) / 1.45f)) - 0.028f, x = Mathf.Lerp(-half, half, c);
            return V(x, 0.755f - 0.045f * Mathf.Exp(-x * x / 0.02f) * Mathf.Clamp01((z - 0.3f) * 4f) + 0.007f * Mathf.Sin(z * 19f + x * 23f), z);
        }, (r, c) => Mathf.Lerp(1f, 0.5f, Mathf.Exp(-Mathf.Pow((c - 0.5f) * 3.4f, 2f)) * Mathf.Clamp01(1.6f - r * 1.4f)));
        Lean.Cord(bed, Cord, 0.008f, 4, V(-0.12f, 0.99f, 1.15f), V(-0.115f, 0.955f, 1.12f), V(-0.06f, 0.94f, 1.13f), V(-0.09f, 0.9f, 1.22f));
        model.Part("Body", null, Vector3.zero, bed);

        var s = new Sculpt();
        // One hand on the blanket, around the cord.
        Lean.Cord(s, Sheet.Times(0.7f), new[] { V(-0.2f, 0.9f, 0.72f), V(-0.19f, 0.965f, 0.9f), V(-0.14f, 0.975f, 1.02f) }, t => Mathf.Lerp(0.05f, 0.034f, t), 8);
        Lean.Cord(s, Skin, 0.017f, 6, V(-0.145f, 0.975f, 1f), V(-0.125f, 0.98f, 1.06f));
        HandAt(s, V(-0.125f, 0.98f, 1.05f), V(0.05f, 0.05f, 1f), Vector3.down, 0.55f);
        model.Part("Arm", null, Vector3.zero, s);
        model.Part("Lid", null, V(LidSide(which) * 0.375f, Rim + 0.006f, 0f), HalfLid(LidSide(which)));

        // Pushed down to his knees. It shrinks towards the foot when he throws it off.
        var cast = new Sculpt();
        HallFurniture.Soft(cast, Blankets[which - 1].Times(0.95f), 16, 15, (r, c) =>
        {
            float z = Mathf.Lerp(-0.02f, -0.93f, r), x = Mathf.Lerp(-1f, 1f, c), half = Mathf.Lerp(0.25f, 0.31f, r), heap = Mathf.Exp(-(r - 0.88f) * (r - 0.88f) / 0.006f), legs = Mathf.Exp(-(Mathf.Abs(x) - 0.33f) * (Mathf.Abs(x) - 0.33f) / 0.05f);
            return V(x * half, 0.012f + (0.03f + 0.07f * legs * (1f - 0.5f * heap) + heap * (0.075f + 0.02f * Mathf.Sin(x * 9f + which))) * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.5f) + 0.011f * Mathf.Sin(z * 24f + x * 7f) * (1f - Mathf.Abs(x)), z);
        }, (r, c) => Mathf.Lerp(0.5f, 1.05f, Mathf.Sin(c * Mathf.PI)) * (r > 0.72f && r < 0.8f ? 0.55f : 1f));
        model.Part("Cast", null, V(0f, 0.76f, 1.95f), cast);

        var blanket = new Sculpt();
        // From the foot to the chest, so that the good side is up.
        Vector3 At(float r, float c)
        {
            float z = Mathf.Lerp(1.93f, 0.5f, r), x = Mathf.Lerp(-1f, 1f, c), half = Mathf.Lerp(0.25f, 0.33f, r);
            float chest = Mathf.Exp(-(z - 0.8f) * (z - 0.8f) / 0.12f), feet = Mathf.Exp(-(z - 1.86f) * (z - 1.86f) / 0.004f), body = 0.045f + 0.13f * chest + 0.05f * feet;
            float fold = 0.008f * Mathf.Sin(z * 21f + x * 5f + which) * (1f - Mathf.Abs(x)) + 0.006f * Mathf.Sin(x * 17f + z * 6f);
            return V(x * half, 0.01f + body * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.6f) + fold, z);
        }
        HallFurniture.Soft(blanket, Blankets[which - 1], 17, 13, At, (r, c) => Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(c * Mathf.PI)) * (r > 0.42f && r < 0.47f || r > 0.5f && r < 0.53f ? 1.6f : 1f));
        // The sheet folded over it.
        HallFurniture.Soft(blanket, Sheet, 4, 13, (r, c) => At(0.92f + r * 0.08f, c) + V(0f, 0.012f + 0.008f * Mathf.Sin(r * Mathf.PI), -0.006f), (r, c) => Mathf.Lerp(0.6f, 1.05f, Mathf.Sin(c * Mathf.PI)));
        model.Part("Blanket", null, V(0f, 0.76f, 0f), blanket);
        // On its back, the face up and a little to one side.
        model.Part("Head", null, V(0f, 0.86f, 0.44f), HeadOf(which, true), Quaternion.Euler(-78f, 0f, 0f) * Quaternion.Euler(0f, (which - 2) * 24f, 0f));
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.85f, 0.55f + 0.7f * Field(at, 0.22f, 163)));
        return model.Save();
    }

    // ---- What stands between them

    static GameObject Table()
    {
        var model = new Model(TeethTable);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Board(s, Wood, side * 0.2f - 0.015f, side * 0.2f + 0.015f, 0f, 0.59f, 0.01f, 0.36f);
            Board(s, Wood, side * 0.2f - 0.02f, side * 0.2f + 0.02f, 0f, 0.04f, 0f, 0.38f);
        }
        Board(s, Wood, -0.19f, 0.19f, 0.02f, 0.59f, 0f, 0.02f);
        Board(s, Pale, -0.235f, 0.235f, 0.59f, 0.62f, 0f, 0.4f);
        Board(s, Wood, -0.19f, 0.19f, 0.4f, 0.42f, 0.02f, 0.35f);
        Board(s, Wood, -0.19f, 0.19f, 0.1f, 0.12f, 0.02f, 0.34f);
        // Slippers that wait.
        foreach (float side in Sides) Egg(s, Lining.Times(0.8f), V(side * 0.06f, 0.15f, 0.22f), V(0.042f, 0.032f, 0.115f), Quaternion.Euler(0f, side * 7f, 0f), 4, 7);
        // A glass with what he takes out at night, and a bit of candle.
        Vector3 glass = V(0.1f, 0.62f, 0.16f);
        s.Lathe(Glass, glass, Vector3.up, 9, H(0.03f, 0f), H(0.037f, 0.085f), H(0.034f, 0.085f), H(0.031f, 0.055f), H(0f, 0.055f));
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Lerp(-1.2f, 1.2f, i / 5f);
            Vector3 at = glass + V(Mathf.Sin(a) * 0.022f, 0.052f, Mathf.Cos(a) * 0.02f - 0.01f);
            s.Prism(Tooth, at, H(0.0045f, 0.004f), at + Vector3.up * 0.018f, H(0.004f, 0.003f));
        }
        HallFurniture.Candle(s, V(-0.12f, 0.62f, 0.12f), 0.05f, 0.026f, 3);
        model.Part("Table", null, Vector3.zero, s);
        var drawer = new Sculpt();
        Board(drawer, Pale, -0.175f, 0.175f, 0f, 0.145f, 0f, 0.02f);
        Board(drawer, Wood, -0.165f, 0.165f, 0f, 0.012f, -0.3f, 0f);
        foreach (float side in Sides) Board(drawer, Wood, side * 0.16f - 0.007f, side * 0.16f + 0.007f, 0f, 0.1f, -0.3f, 0f);
        Board(drawer, Wood, -0.16f, 0.16f, 0f, 0.1f, -0.3f, -0.285f);
        drawer.Lathe(Brass, V(0f, 0.075f, 0.02f), Vector3.forward, 7, H(0.008f, 0f), H(0.008f, 0.012f), H(0.017f, 0.02f), H(0f, 0.032f));
        model.Part("Drawer", null, V(0f, 0.43f, 0.355f), drawer);
        return model.Save();
    }

    static GameObject SlabStone()
    {
        var model = new Model(SlabModel);
        var s = new Sculpt();
        s.Prism(Stone.Times(0.8f), V(0f, 0f, 0.86f), H(0.52f, 0.12f), V(0f, 0.14f, 0.86f), H(0.49f, 0.1f));
        Vector2[] shape = new[] { H(-0.44f, 0.13f), H(0.44f, 0.13f) }.Concat(Enumerable.Range(0, 9).Select(i => { float a = i * Mathf.PI / 8f; return H(Mathf.Cos(a) * 0.44f, 1f + Mathf.Sin(a) * 0.34f); })).ToArray();
        var f = new WallFace(V(0f, 0f, 0.86f), Vector3.right, Vector3.forward);
        Stonework.Stone(s, Stone, f, 0f, 0.055f, 0.018f, shape);
        Stonework.Stone(s, Stone.Times(0.8f), new WallFace(V(0f, 0f, 0.86f), Vector3.right, Vector3.back), 0f, 0.055f, 0.018f, shape);
        // A line under which a name has to come.
        Flat(s, Dark, f, -0.28f, 0.28f, 0.72f, 0.728f, 0.0562f);
        Flat(s, Dark, f, -0.2f, 0.2f, 0.6f, 0.607f, 0.0562f);
        foreach (float side in Sides) Egg(s, Dark, f.At(side * 0.055f, 1.08f, 0.05f), V(0.03f, 0.036f, 0.012f), null, 4, 8);
        // It smiles.
        Lean.Cord(s, Dark, Enumerable.Range(0, 7).Select(i => { float a = Mathf.Lerp(-1.1f, 1.1f, i / 6f); return f.At(Mathf.Sin(a) * 0.13f, 1.05f - Mathf.Cos(a) * 0.1f, 0.055f); }).ToArray(), _ => 0.007f, 4);
        Filth.Stain(s, Moss, f, -0.2f, 0.2f, 0.057f, 0.25f, 0.12f);
        model.Part("Stone", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The standing ones

    static float WidthAt(Vector2[] shape, float v) => v < Low ? Mathf.Lerp(shape[1].x, shape[2].x, v / Low) : Mathf.Lerp(shape[2].x, shape[3].x, (v - Low) / (Tall - Low));

    // A part of a lid from left to right, with a window around u = window. Shift: where the part itself begins.
    static void Windowed(Sculpt s, Vector2[] shape, float left, float right, float window, float shift, bool hasGlass)
    {
        const float bar = 0.012f;
        Paint inside = Lining.Times(0.6f);
        Vector2 L(float v) => H(Mathf.Max(left, -WidthAt(shape, v)) - shift, v);
        Vector2 E(float v) => H(Mathf.Min(right, WidthAt(shape, v)) - shift, v);
        window -= shift;
        Plate(s, Wood, inside, Flat0, 0f, 0.03f, L(0f), E(0f), E(Low), L(Low));
        Plate(s, Wood, inside, Flat0, 0f, 0.03f, L(High), E(High), E(Tall), L(Tall));
        Plate(s, Wood, inside, Flat0, 0f, 0.03f, L(Low), H(window - WindowHalf, Low), H(window - WindowHalf, High), L(High));
        Plate(s, Wood, inside, Flat0, 0f, 0.03f, H(window + WindowHalf, Low), E(Low), E(High), H(window + WindowHalf, High));
        foreach (float side in Sides) Board(s, Brass, window + side * WindowHalf - bar, window + side * WindowHalf + bar, Low - bar, High + bar, 0.03f, 0.04f);
        foreach (float v in new[] { Low, High }) Board(s, Brass, window - WindowHalf, window + WindowHalf, v - bar, v + bar, 0.03f, 0.04f);
        // Most of the glass is gone.
        if (hasGlass) Flat(s, Glass, Vector3.forward, V(window - WindowHalf, Low, 0.015f), V(window - WindowHalf + 0.07f, Low, 0.015f), V(window - WindowHalf, Low + 0.1f, 0.015f));
    }

    static void Rail(Sculpt s, float x, float high, float side) => Lean.Cord(s, Iron, 0.011f, 6, V(x, high - 0.09f, 0.03f), V(x + side * 0.01f, high - 0.07f, 0.065f), V(x + side * 0.01f, high + 0.07f, 0.065f), V(x, high + 0.09f, 0.03f));

    static GameObject StandingCoffin(string name, bool isToHide)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Board(s, Wood, -0.42f, 0.42f, 0f, Stands, 0f, SingleDeep);
        Shell(s, Upwards, Single, SingleDeep - 0.035f, Wood, Lining);
        // Buttoned like a good chair.
        var inside = new WallFace(V(0f, Stands, Thick), Vector3.right, Vector3.forward);
        for (int i = 0; i < 10; i++) Lean.Head(s, Lining.Times(1.4f), inside.At((i % 3 - 1) * 0.17f + i / 3 % 2 * 0.04f, 0.45f + 0.15f * i, 0f), Vector3.forward, 0.014f, 0.012f);
        if (isToHide) for (int i = 0; i < 4; i++) Filth.Nails(s, inside, -0.2f + 0.13f * i, 1.2f + 0.08f * (i % 2), 0.002f, 0.36f, i % 2 == 0 ? 0.2f : -0.2f);
        model.Part("Coffin", null, Vector3.zero, s);
        var lid = new Sculpt();
        const float hinge = -0.42f;
        if (isToHide) Windowed(lid, Single, -1f, 1f, 0f, hinge, true);
        else
        {
            Vector2[] raised = Single.Select(p => H(p.x * 0.7f - hinge, 0.16f + p.y * 0.85f)).ToArray();
            Plate(lid, Wood, Lining, Flat0, 0f, 0.03f, Single.Select(p => H(p.x - hinge, p.y)).ToArray());
            Plate(lid, Pale, Dark, Flat0, 0.03f, 0.05f, raised);
            Fittings(lid, new WallFace(V(-hinge, 0f, 0f), Vector3.right, Vector3.forward), 0.05f, raised.Select(p => H(p.x + hinge, p.y)).ToArray(), 1.5f);
            Filth.Nails(lid, Flat0, -hinge + 0.05f, 0.95f, 0.051f, 0.3f);
        }
        Rail(lid, 0.76f, 1.05f, 1f);
        Filth.Hand(lid, Flat0, 0.62f, 0.8f, isToHide ? 0.031f : 0.051f, -20f, 0.18f, !isToHide);
        model.Part(isToHide ? "Leaf" : "Lid", null, V(hinge, Stands, SingleDeep - 0.03f), lid);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.8f, 0.5f + 0.75f * Field(at, 0.35f, 165)));
        return model.Save();
    }

    // Two windows. Behind the left one somebody waits already; he turns to whoever comes in, see CryptSleepers.
    static GameObject DoubleCoffin()
    {
        var model = new Model(DoubleModel);
        var s = new Sculpt();
        Board(s, Wood, -0.72f, 0.72f, 0f, Stands, 0f, DoubleDeep);
        Shell(s, Upwards, Double, DoubleDeep - 0.035f, Wood, Lining);
        int first = s.Count;
        Windowed(s, Double, -1f, Split, GuestAt, 0f, false);
        for (int i = first; i < s.Count; i++) s.Points[i] += V(0f, Stands, DoubleDeep - 0.03f);
        // The guest: in his night shirt, leaning on whoever stands next to him.
        Lean.Cord(s, Sheet, new[] { V(-0.27f, 0.1f, 0.4f), V(-0.27f, 0.7f, 0.42f), V(-0.24f, 1.15f, 0.45f), V(-0.17f, 1.36f, 0.48f), V(-0.09f, 1.42f, 0.52f) }, t => new[] { 0.2f, 0.17f, 0.155f, 0.12f, 0.04f }[Mathf.RoundToInt(t * 4f)], 12);
        foreach (float x in new[] { -0.35f, -0.2f }) Egg(s, Skin, V(x, 0.09f, 0.55f), V(0.04f, 0.025f, 0.1f), null, 4, 8);
        // One hand on the edge of the window of his neighbour.
        Lean.Cord(s, Sheet.Times(0.85f), new[] { V(-0.08f, 1.32f, 0.5f), V(0.03f, 1.17f, 0.58f), V(0.12f, 1.24f, 0.62f) }, t => 0.055f - 0.02f * t, 8);
        Lean.Cord(s, Skin, 0.016f, 6, V(0.1f, 1.22f, 0.615f), V(0.18f, 1.36f, 0.645f));
        HandAt(s, V(0.175f, 1.35f, 0.645f), V(0.5f, 1f, 0.1f), Vector3.forward, 0.35f);
        model.Part("Coffin", null, Vector3.zero, s);
        model.Part("Guest head", null, V(GuestAt - 0.03f, 1.41f, 0.575f), HeadOf(1, false), Quaternion.Euler(6f, 0f, -10f));
        var leaf = new Sculpt();
        // It hangs on the right.
        const float hinge = 0.72f;
        Windowed(leaf, Double, Split + 0.006f, 1f, HostAt, hinge, true);
        Rail(leaf, Split + 0.05f - hinge, 1.05f, -1f);
        model.Part("Leaf", null, V(hinge, Stands, DoubleDeep - 0.03f), leaf);
        Filth.Over(model, (at, way, color) => Filth.Dull(color, 0.8f, 0.5f + 0.75f * Field(at, 0.35f, 166)));
        return model.Save();
    }

    // ---- The middle

    static GameObject DeskTomb()
    {
        var model = new Model(DeskModel);
        var s = new Sculpt();
        s.Box(Stone, V(0f, 0.675f, 0f), V(1.1f, 0.065f, 0.5f), 0.02f, null, 1);
        s.Prism(Stone.Times(0.85f), V(0f, 0.57f, 0f), H(1f, 0.41f), V(0f, 0.62f, 0f), H(1.05f, 0.46f));
        foreach (float side in Sides)
        {
            s.Prism(Stone.Times(0.8f), V(side * 0.92f, 0f, 0f), H(0.12f, 0.44f), V(side * 0.92f, 0.1f, 0f), H(0.1f, 0.42f));
            s.Prism(Stone.Times(0.9f), V(side * 0.92f, 0.1f, 0f), H(0.085f, 0.4f), V(side * 0.92f, 0.58f, 0f), H(0.085f, 0.4f));
        }
        // The book of the guests: many came in, the other page is empty.
        Quaternion open = Quaternion.Euler(0f, 6f, 0f);
        Vector3 book = V(0.05f, 0.74f, 0.12f);
        foreach (float side in Sides)
        {
            s.Prism(Paper, book + open * V(side * 0.115f, 0f, 0f), H(0.112f, 0.15f), book + open * V(side * 0.112f, 0.022f, 0f), H(0.106f, 0.145f), open);
            var page = new WallFace(book + open * V(side * 0.11f, 0.0225f, 0f), open * Vector3.right, open * Vector3.forward, Vector3.up);
            for (int i = 0; i < (side < 0f ? 9 : 0); i++) Flat(s, Dark, page, -0.08f, 0.02f + 0.05f * Own(V(i, 0f, 0f), 3), -0.12f + i * 0.027f, -0.115f + i * 0.027f, 0.0005f);
        }
        // The bell for service.
        Vector3 bell = V(0.34f, 0.74f, -0.2f);
        s.Lathe(Wood, bell, Vector3.up, 12, H(0.06f, 0f), H(0.058f, 0.014f), H(0f, 0.014f));
        s.Lathe(Brass, bell, Vector3.up, 12, H(0.05f, 0.016f), H(0.048f, 0.032f), H(0.03f, 0.052f), H(0.009f, 0.058f), H(0.008f, 0.07f), H(0f, 0.072f));
        // For the words of RoomScenery.
        foreach (float side in Sides) Block(s, Brass, new WallFace(V(0f, 0f, side * 0.5f), Vector3.right, V(0f, 0f, side)), -0.34f, 0.34f, 0.635f, 0.715f, 0f, 0.01f, 0.004f);
        Filth.Hand(s, new WallFace(V(0f, 0.741f, 0f), Vector3.right, Vector3.forward, Vector3.up), -0.2f, -0.28f, 0f, 200f, 0.25f, true);
        Filth.Drips(s, new WallFace(V(0f, 0f, 0.501f), Vector3.right, Vector3.forward), -0.75f, -0.4f, 0.735f, 0.001f, 0.09f, 5);
        model.Part("Desk", null, Vector3.zero, s);
        Filth.Over(model, (at, way, color) => color * (0.6f + 0.6f * Field(at, 0.4f, 167)));
        return model.Save();
    }

    // The origin is the middle of the iron ring. The lamp hangs above it. Bell 0 to 5 swing around where they hang.
    static GameObject BellRing()
    {
        var model = new Model(Bells);
        var s = new Sculpt();
        const float wide = Crypt.RingWide;
        float lamp = Crypt.LampAt.y - Crypt.RingHigh;
        Vector3 Around(float a, float r, float y) => V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        s.Lathe(Iron, Vector3.zero, Vector3.up, 24, H(wide - 0.012f, -0.022f), H(wide + 0.012f, -0.022f), H(wide + 0.012f, 0.022f), H(wide - 0.012f, 0.022f), H(wide - 0.012f, -0.022f));
        for (int i = 0; i < 4; i++) Lean.Cord(s, Iron, 0.011f, 5, Around(i * Mathf.PI / 2f + 0.4f, wide, 0f), Around(i * Mathf.PI / 2f + 0.4f, 0.05f, lamp + 0.26f));
        Lean.Cord(s, Iron, 0.018f, 6, V(0f, lamp + 0.19f, 0f), V(0f, lamp + 0.64f, 0f));
        // A tin shade that keeps the vault dark.
        s.Lathe(Iron.Times(1.4f), V(0f, lamp, 0f), Vector3.up, 16, H(0.2f, 0f), H(0.12f, 0.1f), H(0.045f, 0.15f), H(0.03f, 0.24f));
        s.Lathe(Paint.Of("#5a4a34", 0.05f), V(0f, lamp, 0f), Vector3.up, 16, H(0.045f, 0.148f), H(0.118f, 0.098f), H(0.198f, 0f));
        Egg(s, Paint.Of("#ffc680", 0.3f, 0f, 3f), V(0f, lamp + 0.04f, 0f), V(0.035f, 0.05f, 0.035f), null, 6, 9);
        model.Part("Ring", null, Vector3.zero, s);
        for (int i = 0; i < Crypt.Sleepers.Length; i++)
        {
            Vector3 at = Crypt.Sleepers[i].To;
            float size = 1.1f + 0.12f * i;
            var bell = new Sculpt();
            // Hangs from the ring by a little spring.
            Lean.Cord(bell, Iron, 0.006f, 4, V(0f, 0.02f, 0f), V(0.02f, -0.02f, 0f), V(-0.015f, -0.045f, 0f), V(0f, -0.07f, 0f));
            bell.Lathe(Brass.Times(Mathf.Lerp(0.8f, 1.2f, i / 5f)), V(0f, -0.07f, 0f), Vector3.up, 12, H(0.063f * size, -0.115f * size), H(0.06f * size, -0.1f * size), H(0.042f * size, -0.06f * size), H(0.032f * size, -0.02f * size), H(0f, 0f));
            bell.Lathe(Dark, V(0f, -0.07f, 0f), Vector3.up, 10, H(0f, -0.03f * size), H(0.06f * size, -0.113f * size));
            Egg(bell, Iron, V(0f, -0.07f - 0.115f * size, 0f), V(0.013f, 0.016f, 0.013f), null, 4, 6);
            model.Part($"Bell {i}", null, V(at.x, 0f, at.z), bell);
        }
        return model.Save();
    }

    // Three candles on a bracket. The origin is on the wall.
    static GameObject Bracket()
    {
        var model = new Model(NightLight);
        var s = new Sculpt();
        s.Prism(Iron, V(0f, -0.2f, 0.01f), H(0.03f, 0.01f), V(0f, 0.06f, 0.01f), H(0.03f, 0.01f));
        Lean.Cord(s, Iron, 0.011f, 5, V(0f, -0.16f, 0.01f), V(0f, -0.13f, 0.1f), V(0f, -0.02f, 0.14f));
        s.Lathe(Iron, V(0f, 0f, 0.14f), Vector3.up, 12, H(0f, -0.02f), H(0.1f, -0.016f), H(0.13f, 0.01f), H(0.122f, 0.012f), H(0f, -0.004f));
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        Transform flame = null;
        foreach ((float x, float z, float high, int seed) in new[] { (-0.05f, 0.12f, 0.15f, 2), (0.055f, 0.13f, 0.09f, 5), (0.005f, 0.2f, 0.05f, 7) })
        {
            HallFurniture.Candle(s, V(x, 0f, z), high, 0.032f, seed);
            if (flame == null) flame = model.Part("Candle", null, V(x, high, z), fire);
            else model.Copy(flame, V(x, high, z));
        }
        model.Part("Bracket", null, Vector3.zero, s);
        return model.Save();
    }
}
