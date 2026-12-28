using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Stonework;

// What stands in the throne room: the throne, trumpets, banners and a chandelier that nearly did. The false jewels are in ThroneCases.
public static class ThroneThings
{
    public const string ThroneName = "Throne of the castle", WalnutsName = "Throne case walnuts", BaublesName = "Throne case baubles", BallsName = "Throne case cannonballs", TrumpetName = "Throne trumpet", ChandelierName = "Throne chandelier", BannerName = "Throne banner", HornPart = "Horn";
    // Above the floor of the throne: where one sits on the cushion.
    public const float CushionTop = 0.81f;

    public static readonly Paint Gold = Paint.Of("#c8943a", 0.62f, 0.85f).With(Pattern.Metal, "#5a3a16", 2.5f);
    public static readonly Paint Velvet = Paint.Of("#7c101c", 0.1f).With(Pattern.Cloth, "#33060c", 1.2f), Silk = Paint.Of("#8e1420", 0.16f).With(Pattern.Cloth, "#3c080e", 0.9f), Wood = Paint.Of("#3c1f12", 0.45f).With(Pattern.Wood, "#1a0b06", 1.4f), Iron = Paint.Of("#2a2a30", 0.45f, 0.6f).With(Pattern.Metal, "#5a2e1a", 4f);
    static readonly Paint Cream = Paint.Of("#a89a82", 0.5f).With(Pattern.Stone, "#6a5e4a", 1.4f), Fringe = Paint.Of("#b88a38", 0.3f, 0.3f), Flower = Paint.Of("#d0a04a", 0.35f, 0.4f), Drop = Paint.Of("#b8bcc8", 0.94f, 0.8f), Ruby = Paint.Of("#c01424", 0.92f, 0.5f);

    // ---- What the room asks for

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

    public static RoomPlan.Piece Lone(string model, Vector3 at, float turn = 0f) => Piece(model, at, turn, new RoomPlan.Box[0]);

    // Something lies behind it.
    public static RoomPlan.Piece Throne(int behind, Vector3 at, float turn) => Piece(ThroneName, at, turn, new[]
    {
        new RoomPlan.Box("Throne seat", V(0f, 0.33f, 0f), V(1.2f, 0.66f, 0.9f)), new RoomPlan.Box("Throne back", V(0f, 1.2f, -0.44f), V(1.2f, 2.4f, 0.16f)),
        new RoomPlan.Box("Throne arm", V(-0.54f, 0.8f, 0f), V(0.14f, 0.4f, 0.8f)), new RoomPlan.Box("Throne arm", V(0.54f, 0.8f, 0f), V(0.14f, 0.4f, 0.8f)),
    }, new RoomPlan.Loot(behind, StashKind.Behind, global::Size.Medium, V(1.0f, 0.005f, -1.0f)));

    // K in the drawer and M on the board below. 1.14 wide, 0.62 deep, 1.3 high.
    public static RoomPlan.Piece Case(string name, int drawer, int below, Vector3 at, float turn) => Piece(name, at, turn, new[] { new RoomPlan.Box("Case", V(0f, 0.93f, 0.31f), V(1.12f, 0.76f, 0.6f)) },
        new RoomPlan.Loot(drawer, StashKind.Inside, global::Size.Small, V(0f, 0.625f, 0.4f)).InDrawer("Drawer", 0.32f, 2f), new RoomPlan.Loot(below, StashKind.Below, global::Size.Medium, V(0f, 0.125f, 0.33f)));

    // Against a wall, its bell towards +z.
    public static RoomPlan.Piece Trumpet(Vector3 at, float turn) => Lone(TrumpetName, at, turn);
    public static RoomPlan.Piece Banner(Vector3 at, float turn) => Lone(BannerName, at, turn);
    public static RoomPlan.Piece Chandelier(Vector3 at) => Lone(ChandelierName, at + Vector3.up * 9.3f);

    // ---- Models

    public static GameObject[] All()
    {
        Seed(142);
        return new[] { ThroneModel(), TrumpetModel(), ChandelierModel(), BannerModel() }.Concat(ThroneCases.All()).ToArray();
    }

    public static void Orb(Sculpt s, Paint paint, Vector3 at, float r, int sides = 16) => s.Lathe(paint, at - Vector3.up * r, Vector3.up, sides, Enumerable.Range(0, 9).Select(i => H(Mathf.Sin(i * Mathf.PI / 8f) * r, r - Mathf.Cos(i * Mathf.PI / 8f) * r)).ToArray());

    // A row of leaves along a line, as gilders like it.
    public static void Leaves(Sculpt s, Vector3 from, Vector3 to, Vector3 outward, float size)
    {
        Vector3 along = to - from;
        int count = Mathf.Max(1, Mathf.RoundToInt(along.magnitude / (size * 1.25f)));
        Vector3 step = along / count, up = Vector3.Cross(outward, along).normalized;
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + step * (i + 0.5f);
            Orb(s, Gold, at + outward * size * 0.1f, size * 0.36f, 8);
            foreach (float side in Sides) Flat(s, Gold.Times(1.1f), outward + up * side * 0.6f, at + step * 0.45f, at - step * 0.45f, at - step * 0.2f + up * (side * size * 0.6f) - outward * 0.004f, at + step * 0.2f + up * (side * size * 0.6f) - outward * 0.004f);
        }
    }

    static GameObject ThroneModel()
    {
        var model = new Model(ThroneName);
        var s = new Sculpt();
        const float half = 0.6f, seat = 0.62f, back = -0.42f, front = 0.44f;
        s.Box(Gold, V(0f, seat - 0.09f, 0f), V(half, 0.09f, 0.44f), 0.03f);
        Leaves(s, V(-half + 0.05f, seat - 0.09f, front + 0.005f), V(half - 0.05f, seat - 0.09f, front + 0.005f), Vector3.forward, 0.085f);
        foreach (float side in Sides)
        {
            Leaves(s, V(side * (half + 0.005f), seat - 0.09f, -0.38f), V(side * (half + 0.005f), seat - 0.09f, 0.4f), Vector3.right * side, 0.085f);
            // Lion's legs in front, and one of them stands on books.
            float lift = side > 0f ? 0.16f : 0f;
            HallFurniture.Cord(s, Gold, new[] { V(side * 0.5f, 0.46f, 0.34f), V(side * 0.55f, 0.36f, 0.41f), V(side * 0.52f, 0.2f + lift * 0.5f, 0.36f), V(side * 0.54f, 0.06f + lift, 0.4f) }, t => Mathf.Lerp(0.085f, 0.04f, Mathf.Sin(t * 2.2f)), 10);
            Orb(s, Gold, V(side * 0.54f, 0.05f + lift, 0.41f), 0.058f, 12);
            s.Prism(Gold.Times(0.8f), V(side * 0.52f, 0f, -0.36f), H(0.045f, 0.045f), V(side * 0.52f, 0.46f, -0.36f), H(0.06f, 0.06f));
            // Arms that curl over.
            HallFurniture.Cord(s, Gold, new[] { V(side * 0.53f, 0.6f, 0.3f), V(side * 0.55f, 0.76f, 0.34f), V(side * 0.54f, 0.9f, 0.28f) }, _ => 0.038f, 10);
            HallFurniture.Cord(s, Gold, new[] { V(side * 0.54f, 1.02f, -0.36f), V(side * 0.54f, 0.98f, -0.1f), V(side * 0.54f, 0.95f, 0.2f), V(side * 0.55f, 0.93f, 0.4f), V(side * 0.55f, 0.85f, 0.44f), V(side * 0.55f, 0.83f, 0.38f) }, t => 0.05f - 0.018f * t, 10);
            s.Box(Velvet, V(side * 0.54f, 1.015f, -0.06f), V(0.05f, 0.03f, 0.22f), 0.028f);
            // Posts of the back, each with an orb.
            s.Lathe(Gold, V(side * 0.54f, seat - 0.05f, back), Vector3.up, 14, H(0.06f, 0f), H(0.06f, 0.35f), H(0.075f, 0.4f), H(0.05f, 0.45f), H(0.045f, 1.3f), H(0.075f, 1.36f), H(0.05f, 1.42f), H(0.03f, 1.46f));
            Orb(s, Gold, V(side * 0.54f, seat + 1.48f, back), 0.075f);
        }
        foreach ((string hex, float y, float turn) in new[] { ("#2c4a3a", 0.026f, 12f), ("#5a1c1c", 0.078f, -8f), ("#26304e", 0.13f, 20f) })
        {
            s.Box(Paint.Of(hex, 0.3f).With(Pattern.Leather, "#120c0a", 1f), V(0.53f, y, 0.4f), V(0.11f, 0.026f, 0.085f), 0.006f, Quaternion.Euler(0f, turn, 0f));
            s.Box(Paint.Of("#a89a78", 0.05f), V(0.532f, y, 0.4f), V(0.112f, 0.019f, 0.08f), 0.003f, Quaternion.Euler(0f, turn, 0f));
        }
        // The back: velvet with buttons in a golden frame, pointed, and far too much on top.
        Vector2[] Outline(float less) => new[] { H(-0.46f + less, 0f), H(0.46f - less, 0f), H(0.46f - less, 1.32f - less * 0.4f), H(0.3f - less * 0.5f, 1.62f - less), H(0f, 1.8f - less), H(-0.3f + less * 0.5f, 1.62f - less), H(-0.46f + less, 1.32f - less * 0.4f) };
        var face = new WallFace(V(0f, seat, back), Vector3.right, Vector3.forward);
        Stone(s, Gold, face, -0.05f, 0.05f, 0.03f, Outline(0f));
        Flat(s, Wood, Vector3.back, Outline(0.01f).Select(p => face.At(p.x, p.y, -0.05f)).ToArray());
        const int rows = 25, columns = 19;
        HallFurniture.Soft(s, Velvet, rows, columns, (r, c) =>
        {
            float v = Mathf.Lerp(0.1f, 1.66f, r), wide = v < 1.28f ? 0.4f : Mathf.Lerp(0.4f, 0.05f, (v - 1.28f) / 0.38f), u = (c * 2f - 1f) * wide, puff = Mathf.Abs(Mathf.Sin((u * 3.6f + v * 3.1f) * Mathf.PI / 1.3f) * Mathf.Sin((u * 3.6f - v * 3.1f) * Mathf.PI / 1.3f));
            float rim = Mathf.Clamp01(4f * Mathf.Min(Mathf.Min(c, 1f - c), Mathf.Min(r, 1f - r)));
            return face.At(u, v, 0.045f + 0.065f * rim * (0.35f + 0.65f * Mathf.Sqrt(puff)));
        }, (r, c) => 0.75f + 0.35f * r);
        for (int i = 0; i < 3; i++) foreach (float side in Sides) Leaves(s, face.At(side * 0.43f, 0.05f + i * 0.42f, 0.055f), face.At(side * 0.43f, 0.47f + i * 0.42f, 0.055f), Vector3.forward, 0.07f);
        foreach (float side in Sides)
        {
            Leaves(s, face.At(side * 0.43f, 1.31f, 0.055f), face.At(side * 0.29f, 1.58f, 0.055f), Vector3.forward, 0.065f);
            Leaves(s, face.At(side * 0.28f, 1.6f, 0.055f), face.At(side * 0.03f, 1.75f, 0.055f), Vector3.forward, 0.065f);
        }
        // A crown on it, askew, with one stone left.
        int crown = s.Count;
        s.Lathe(Gold, Vector3.zero, Vector3.up, 20, H(0.17f, 0f), H(0.185f, 0.015f), H(0.18f, 0.03f), H(0.18f, 0.07f), H(0.19f, 0.085f), H(0.185f, 0.1f));
        for (int i = 0; i < 8; i++)
        {
            float turn = i * Mathf.PI / 4f;
            Vector3 way = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), wide = V(-way.z, 0f, way.x);
            if (i == 5) continue;
            Vector3 foot = way * 0.18f + Vector3.up * 0.09f, tip = way * 0.215f + Vector3.up * 0.23f;
            foreach (float d in Sides) Flat(s, Gold, way * d, foot - wide * 0.06f, foot + wide * 0.06f, tip);
            Orb(s, Gold, tip, 0.022f, 8);
            if (i == 2) Orb(s, Ruby, way * 0.185f + Vector3.up * 0.05f, 0.026f, 8);
        }
        s.Move(crown, face.At(0.02f, 1.76f, 0f), Quaternion.Euler(6f, 0f, -11f), 1f);
        // The seat, and the cushion on it.
        s.Box(Velvet.Times(0.8f), V(0f, seat + 0.02f, 0.02f), V(0.49f, 0.045f, 0.4f), 0.04f);
        HallFurniture.Soft(s, Silk, 15, 17, (r, c) => Pillow(r, c, 1f), (r, c) => 0.9f + 0.1f * Mathf.Sin(c * 9f + r * 5f));
        HallFurniture.Soft(s, Silk, 9, 17, (r, c) => Pillow(r, 1f - c, -0.35f), (r, c) => 0.7f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 corner = V(i % 2 == 0 ? -0.36f : 0.36f, seat + 0.1f, i < 2 ? -0.24f : 0.36f), way = V(Mathf.Sign(corner.x), 0f, corner.z < 0f ? -1f : 1f).normalized, aside = V(way.z, 0f, -way.x);
            Orb(s, Gold, corner + way * 0.015f, 0.022f, 8);
            for (int k = 0; k < 7; k++) Lean.Cord(s, Fringe, 0.0035f, 4, corner + way * 0.02f, corner + way * (0.05f + 0.01f * (k % 3)) + aside * ((k - 3) * 0.008f) + Vector3.down * 0.02f, corner + way * (0.07f + 0.012f * (k % 2)) + aside * ((k - 3) * 0.012f) + Vector3.down * 0.075f);
        }
        Filth.Cobweb(s, V(0.3f, 0.3f, 0.36f), V(0.48f, 0.44f, 0.4f), V(0.05f, 0.44f, 0.42f), V(0.5f, 0.2f, 0.36f), V(0.44f, 0.44f, 0.1f));
        model.Part("Throne", null, Vector3.zero, s);
        return model.Save();
    }

    // The upper side goes up in the middle, with a dent where somebody sat for years.
    static Vector3 Pillow(float r, float c, float way)
    {
        float x = c * 2f - 1f, z = r * 2f - 1f, edge = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(x), 3.4f)) * Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(z), 3.4f)), 0.45f), pinch = 1f - 0.07f * (1f - x * x) * z * z - 0.07f * (1f - z * z) * x * x;
        float dent = 0.028f * Mathf.Exp(-(x * x + z * z) * 3.2f);
        return V(x * 0.37f * pinch, 0.72f + way * (0.115f * edge - dent), 0.06f + z * 0.31f * pinch);
    }

    static GameObject TrumpetModel()
    {
        var model = new Model(TrumpetName);
        var bracket = new Sculpt();
        bracket.Lathe(Iron, Vector3.zero, Vector3.forward, 14, H(0.07f, 0f), H(0.065f, 0.02f), H(0.02f, 0.03f));
        Lean.Cord(bracket, Iron, 0.012f, 6, V(0f, 0f, 0.02f), V(0f, -0.03f, 0.12f), V(0f, 0.02f, 0.2f));
        model.Part("Bracket", null, Vector3.zero, bracket);
        // Turns around the hook it lies in, the bell up and into the room.
        Transform horn = model.Joint(HornPart, null, V(0f, 0.04f, 0.2f), Quaternion.Euler(-24f, 0f, 0f));
        var s = new Sculpt();
        Vector3 P(float y, float z) => V(0f, y, z);
        s.Lathe(Gold, V(0f, 0f, -0.16f), Vector3.back, 12, H(0.012f, 0f), H(0.026f, 0.02f), H(0.028f, 0.035f), H(0.008f, 0.03f));
        // Out, back and out again, as long trumpets are folded.
        Lean.Cord(s, Gold, 0.012f, 8, P(0f, -0.16f), P(0f, 0.6f), P(0.012f, 0.66f), P(0.05f, 0.69f), P(0.088f, 0.66f), P(0.1f, 0.6f), P(0.1f, 0.02f), P(0.088f, -0.04f), P(0.05f, -0.07f), P(0.012f, -0.06f));
        s.Lathe(Gold, V(0f, 0.05f, -0.02f), Vector3.forward, 20, H(0.012f, 0f), H(0.014f, 0.5f), H(0.018f, 0.75f), H(0.03f, 0.92f), H(0.055f, 1.03f), H(0.1f, 1.09f), H(0.135f, 1.105f), H(0.13f, 1.108f), H(0.095f, 1.092f), H(0.05f, 1.03f), H(0.024f, 0.92f), H(0f, 0.8f));
        foreach (float z in new[] { 0.1f, 0.45f }) s.Box(Gold, P(0.05f, z), V(0.008f, 0.06f, 0.01f), 0.003f);
        // A little flag hangs from it, straight down.
        Quaternion level = Quaternion.Euler(24f, 0f, 0f);
        foreach (float side in Sides)
            HallFurniture.Soft(s, Silk, 13, 9, (r, c) =>
            {
                float along = side > 0f ? c : 1f - c, z = Mathf.Lerp(0.12f, 0.56f, along), torn = 0.05f * Mathf.Abs(Mathf.Sin(along * 11f)) + (along > 0.6f ? 0.1f : 0f);
                return P(-0.012f, z) + level * V(side * -0.003f + 0.018f * Mathf.Sin(along * 9f) * r, -r * (0.46f - torn), 0f);
            }, (r, c) => 0.75f + 0.35f * Mathf.Abs(Mathf.Sin(c * 9f)));
        model.Part("Trumpet", horn, Vector3.zero, s);
        return model.Save();
    }

    // Origin where its chain leaves the vault.
    static GameObject ChandelierModel()
    {
        var model = new Model(ChandelierName);
        const float drop = 3.75f, size = 1.15f;
        var chain = new Sculpt();
        chain.Lathe(Gold, Vector3.up * 0.05f, Vector3.down, 16, H(0.16f, 0f), H(0.15f, 0.05f), H(0.05f, 0.09f), H(0.03f, 0.12f));
        Vector3 knot = Vector3.down * (drop - 1.25f);
        Ironwork.Chain(chain, Iron, V(0f, -0.05f, 0f), knot, 0.11f, 0.013f);
        model.Part("Chain", null, Vector3.zero, chain);
        // It hangs from three chains, and from the fourth no more.
        Quaternion lean = Quaternion.Euler(9f, 0f, 13f);
        Vector3 middle = Vector3.down * drop, axis = lean * Vector3.up;
        var s = new Sculpt();
        Vector3 On(float turn, float r, float up) => middle + lean * V(Mathf.Cos(turn) * r, up, Mathf.Sin(turn) * r);
        for (int i = 0; i < 4; i++)
        {
            float turn = Mathf.PI / 4f + i * Mathf.PI / 2f;
            if (i == 3) Ironwork.Chain(s, Iron, On(turn, size, 0.02f), On(turn, size, 0.02f) + Vector3.down * 0.75f, 0.09f, 0.01f);
            else Ironwork.Chain(s, Iron, On(turn, size, 0.05f), knot, 0.09f, 0.01f);
        }
        Ironwork.Hoop(s, Gold, middle, axis, size, 0.035f, 48, 8);
        Ironwork.Hoop(s, Gold.Times(0.85f), middle + axis * 0.09f, axis, size * 0.985f, 0.014f, 48, 6);
        Ironwork.Hoop(s, Gold, middle - axis * 0.28f, axis, 0.45f, 0.022f, 28, 7);
        for (int i = 0; i < 4; i++) Lean.Cord(s, Gold, 0.016f, 6, On(i * Mathf.PI / 2f, size, 0f), On(i * Mathf.PI / 2f, 0.85f, -0.22f), On(i * Mathf.PI / 2f, 0.45f, -0.28f), On(i * Mathf.PI / 2f, 0.12f, -0.12f), On(0f, 0f, -0.16f));
        s.Lathe(Gold, middle - axis * 0.55f, axis, 16, H(0f, 0f), H(0.04f, 0.03f), H(0.02f, 0.08f), H(0.09f, 0.18f), H(0.12f, 0.27f), H(0.06f, 0.36f), H(0.03f, 0.5f));
        var fire = new Sculpt();
        HallFurniture.Flame(fire, Vector3.zero);
        var wicks = new List<Vector3>();
        for (int i = 0; i < 12; i++)
        {
            float turn = i * Mathf.PI / 6f;
            Vector3 foot = On(turn, size, 0.03f);
            s.Lathe(Gold, foot, axis, 14, H(0.03f, 0f), H(0.03f, 0.03f), H(0.075f, 0.05f), H(0.08f, 0.065f), H(0.03f, 0.06f));
            // Drops of glass hang straight down whatever the ring does.
            for (int k = 0; k < 2; k++) s.Lathe(Drop, On(turn + k * 0.26f, size, -0.03f) + Vector3.down * 0.13f, Vector3.up, 6, H(0f, 0f), H(0.018f, 0.03f), H(0.004f, 0.09f), H(0.002f, 0.13f));
            if (i == 4 || i == 9) continue;
            float high = 0.1f + 0.1f * Own(V(i, 0f, 0f), 455);
            HallFurniture.Candle(s, foot + axis * 0.055f, high, 0.026f, i);
            if (i % 3 != 2) wicks.Add(foot + axis * 0.055f + Vector3.up * high);
        }
        // Wax that ran to the low side.
        for (int i = 0; i < 9; i++) Lean.Cord(s, Castle.Wax, 0.008f, 5, On(2.6f + i * 0.17f, size, -0.02f), On(2.6f + i * 0.17f, size, -0.03f) + Vector3.down * (0.07f + 0.14f * Own(V(i, 1f, 0f), 456)));
        model.Part("Ring", null, Vector3.zero, s);
        HallFurniture.Burn(model, fire, wicks);
        return model.Save();
    }

    // Origin where it hangs from, front along +z. 1.3 wide and 3 long.
    static GameObject BannerModel()
    {
        var model = new Model(BannerName);
        var s = new Sculpt();
        const float half = 0.62f, length = 3f;
        s.Tube(Gold, 0.022f, 8, V(-half - 0.1f, 0f, 0.05f), V(half + 0.1f, 0f, 0.05f));
        foreach (float side in Sides) Orb(s, Gold, V(side * (half + 0.12f), 0f, 0.05f), 0.045f, 12);
        // The bottom ends in two points, and one was torn off.
        float End(float x) => length - Mathf.Abs(Mathf.Abs(x) - 0.5f) - (x > 0.15f ? 0.45f + 0.14f * Mathf.Abs(Mathf.Sin(x * 23f)) : 0f);
        Vector3 Cloth(float r, float x, float off) => V(x * half * (1f - 0.05f * r), -r * End(x), 0.05f + off + (0.022f + 0.03f * r) * Mathf.Sin(x * 7.5f + 0.8f * r));
        foreach (float way in Sides) HallFurniture.Soft(s, Silk.Times(way > 0f ? 1f : 0.6f), 25, 21, (r, c) => Cloth(r, (c * 2f - 1f) * way, 0.004f * way), (r, c) => (0.72f + 0.4f * (0.5f + 0.5f * Mathf.Cos((c * 2f - 1f) * way * 7.5f + 0.8f * r))) * (1f - 0.35f * r));
        // Gold along the sides, and a crown over three walnuts.
        void Patch(Vector2[] shape)
        {
            Vector2 heart = shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / shape.Length));
            Vector3 On(Vector2 p) => Cloth(p.y / End(p.x), p.x, 0.012f);
            for (int i = 0; i < shape.Length; i++) Flat(s, Flower, Vector3.forward, On(heart), On(shape[i]), On(shape[(i + 1) % shape.Length]));
        }
        foreach (float side in Sides) for (int i = 0; i < 20; i++) Patch(new[] { H(side * 0.9f, i * 0.1f), H(side * 0.97f, i * 0.1f), H(side * 0.97f, i * 0.1f + 0.1f), H(side * 0.9f, i * 0.1f + 0.1f) });
        for (int i = -5; i < 5; i++) Patch(new[] { H(i * 0.1f, 1.12f), H(i * 0.1f + 0.1f, 1.12f), H(i * 0.1f + 0.1f, 1.02f), H(i * 0.1f, 1.02f) });
        for (int i = -2; i <= 2; i++) Patch(new[] { H(i * 0.2f - 0.1f, 0.99f), H(i * 0.2f + 0.1f, 0.99f), H(i * 0.25f, i % 2 == 0 ? 0.68f : 0.76f) });
        foreach ((float x, float y) in new[] { (-0.28f, 1.42f), (0.28f, 1.42f), (0f, 1.72f) }) Patch(Enumerable.Range(0, 12).Select(i => H(x + 0.17f * Mathf.Cos(i * Mathf.PI / 6f), y + 0.13f * Mathf.Sin(i * Mathf.PI / 6f))).ToArray());
        for (int i = 0; i <= 26; i++)
        {
            float x = i / 13f - 1f;
            if (Own(V(i, 0f, 0f), 457) < 0.2f) continue;
            Vector3 at = Cloth(1f, x, 0.004f);
            Lean.Cord(s, Fringe, 0.005f, 4, at + Vector3.up * 0.01f, at + V(0.006f * Mathf.Sin(i * 2f), -0.05f, 0f), at + V(0.012f * Mathf.Sin(i * 3f), -0.1f - 0.03f * Own(V(i, 1f, 0f), 457), 0f));
        }
        model.Part("Banner", null, Vector3.zero, s);
        return model.Save();
    }
}
