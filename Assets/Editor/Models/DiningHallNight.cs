using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What the nights ask of the dining hall: where loot lies, where one hides, and what was never cleared away.
public static partial class DiningHall
{
    // Behind this seat there is only a plate, and this knight left his niche.
    const int EmptyPlate = 7;
    const float WalkedOff = -8.85f, CoverRadius = 0.34f, ShieldZ = 7.95f, ShieldHigh = 1.6f, SideTop = 1.082f;
    const float BuffetZ = 0.4f, BuffetHalf = 0.95f, BuffetDeep = 0.6f, BuffetHigh = 0.9f;

    static float[] Covers => new[] { -3.3f, -0.5f, 2.5f, 5.3f };
    static float ChairZ(int i) => TableZ + (i / 2 - 3.5f) * ChairStep;
    // Two were pushed back in a hurry.
    static RoomPlan.Spot ChairAt(int i)
    {
        float side = i % 2 == 0 ? -1f : 1f;
        (float back, float turn) = i == 4 ? (0.3f, 21f) : i == 11 ? (0.16f, -13f) : (0f, 0f);
        return new RoomPlan.Spot("Dining hall chair", V(side * (ChairX + back), 0f, ChairZ(i)), side * -90f + turn);
    }

    static RoomPlan.Spot Walker(string name) => new RoomPlan.Spot(name, V(7f, 0f, -11.9f), -113f);

    // ---- Where loot lies

    static IEnumerable<RoomPlan.Loot> Stashes()
    {
        const global::Size small = global::Size.Small, medium = global::Size.Medium, large = global::Size.Large;
        RoomPlan.Loot At(int number, StashKind kind, global::Size most, float x, float y, float z, float turn = 0f) => new RoomPlan.Loot(number, kind, most, V(x, y, z), turn);
        const float cloth = TableHigh + 0.003f;
        // Below the edge of the table one reaches between two chairs.
        yield return At(1, StashKind.Below, small, -ChairX, 0.004f, ChairZ(6), 90f);
        yield return At(2, StashKind.Open, small, TableWide - 0.27f, TableHigh + 0.012f, ChairZ(EmptyPlate), 90f);
        for (int i = 0; i < Covers.Length; i++) yield return At(3 + i, StashKind.Inside, medium, 0f, TableHigh + 0.016f, Covers[i]).Below("Dining hall cover lid", V(-86f, 0f, 0f), default, 4f);
        yield return At(7, StashKind.Open, medium, 0f, cloth, 8.55f, 10f);
        yield return At(8, StashKind.Open, medium, 0.1f, cloth, -7.55f, -12f);
        yield return At(9, StashKind.Open, medium, 0f, cloth, -6.35f);
        yield return At(10, StashKind.Open, medium, -0.55f, cloth, 7.45f, 90f);
        yield return At(11, StashKind.Open, medium, 0f, 0.668f, HostZ - 0.05f, 180f);
        yield return At(12, StashKind.Below, medium, 0f, 0.004f, HostZ, 180f);
        yield return At(13, StashKind.Below, medium, -0.95f, 0.004f, 3.15f, 90f);
        yield return At(14, StashKind.Below, medium, 0.95f, 0.004f, 7.45f, 90f);
        yield return At(15, StashKind.Below, medium, 0.95f, 0.004f, -1.15f, 90f);
        yield return At(16, StashKind.Below, small, -0.95f, 0.004f, 7.45f, 90f);

        var side = new RoomPlan.Spot("", V(-8.05f, 0f, SideboardZ), 90f);
        RoomPlan.Loot On(RoomPlan.Spot thing, int number, StashKind kind, global::Size most, float x, float y, float z) => new RoomPlan.Loot(number, kind, most, thing.At + Quaternion.Euler(0f, thing.Turn, 0f) * V(x, y, z), thing.Turn);
        yield return On(side, 17, StashKind.Open, medium, 0.55f, SideTop, 0.08f);
        yield return On(side, 18, StashKind.Inside, medium, 0.71f, 0.203f, -0.02f).Below("Sideboard door", V(0f, -92f, 0f), default, 2f);
        yield return On(side, 19, StashKind.Inside, small, 0f, 0.755f, 0.16f).InDrawer("Sideboard drawer", 0.32f, 2f);
        yield return At(20, StashKind.Behind, medium, -8.18f, 0.004f, -0.5f, 90f);
        yield return At(21, StashKind.Open, medium, -7.7f, 0.004f, -4.45f, 90f);
        yield return At(22, StashKind.Behind, medium, 7.6f, 0.004f, -12.5f, -45f);
        var shield = SideWall(-1f).Spot("", U(ShieldZ), ShieldHigh);
        yield return On(shield, 23, StashKind.Behind, small, 0f, 0.003f, 0.08f).Below("Hung shield", V(0f, -115f, 0f), default, 2f);
        yield return At(24, StashKind.Open, medium, 4.25f, 0.004f, 6.8f);
        yield return On(BuffetSpot, 25, StashKind.Open, medium, 0.45f, BuffetHigh + 0.003f, 0.3f);
        yield return On(BuffetSpot, 26, StashKind.Below, medium, -0.3f, 0.004f, 0.32f);
        yield return At(27, StashKind.Open, large, -2.2f, 0.004f, 13.5f, 140f);
        yield return At(28, StashKind.Open, large, 2.4f, 0.004f, 12.95f, -120f);
        yield return At(30, StashKind.Open, large, 3f, 0.004f, -14.9f, -20f);
    }

    static RoomPlan.Spot BuffetSpot => new RoomPlan.Spot("Dining hall buffet", V(SideX - 0.09f, 0f, BuffetZ), -90f);

    // ---- Where one hides. Behind his chair one only stands.

    static IEnumerable<RoomPlan.Hide> HidingPlaces()
    {
        yield return new RoomPlan.Hide(HideKind.Low, V(0.88f, 0f, -5.45f), 90f);
        yield return new RoomPlan.Hide(HideKind.Low, V(0.88f, 0f, 3.15f), 90f);
        // Between the sideboard and the show case.
        yield return new RoomPlan.Hide(HideKind.Gap, V(-8.2f, 0f, 2.35f), 90f);
    }

    static RoomPlan.Piece[] Furniture()
    {
        const float wall = SideX - 0.09f;
        RoomPlan.Spot chest = BackCorner(-1f).Spot("", 1.6f, 0f, 0.1f);
        return new[]
        {
            Hideouts.Cupboard(V(-wall, 0f, -5.68f), 90f), Hideouts.Cupboard(V(wall, 0f, 7.8f), -90f), Hideouts.Curtain(V(wall, 0f, -10.4f), -90f),
            Hideouts.ShowCase(0, V(-wall, 0f, 2.97f), 90f), Hideouts.Chest(29, chest.At, chest.Turn),
            new RoomPlan.Piece { Things = new[] { BuffetSpot, SideWall(-1f).Spot("Dining hall hung shield", U(ShieldZ), ShieldHigh) } },
        };
    }

    // ---- What is solid of it

    static IEnumerable<RoomPlan.Box> FurnitureSolids()
    {
        RoomPlan.Box Of(string name, Vector3 at, float turn, float x0, float x1, float y0, float y1, float z0, float z1, float lean = 0f) =>
            new RoomPlan.Box(name, at + Quaternion.Euler(0f, turn, 0f) * V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0), V(lean, turn, 0f));
        // Two for every chair, in this order: DiningNight turns them along.
        for (int i = 0; i < Chairs; i++)
        {
            RoomPlan.Spot chair = ChairAt(i);
            yield return Of($"Chair {i + 1:00} seat", chair.At, chair.Turn, -0.39f, 0.39f, 0.42f, 0.58f, -0.36f, 0.36f);
            yield return Of($"Chair {i + 1:00} back", chair.At, chair.Turn, -0.36f, 0.36f, 0.58f, 1.95f, -0.45f, -0.33f, -6f);
        }
        Vector3 host = V(0f, 0f, HostZ);
        yield return Of("Host chair", host, 180f, -0.62f, 0.62f, 0.5f, 0.66f, -0.46f, 0.46f);
        yield return Of("Host chair", host, 180f, -0.6f, 0.6f, 0.66f, 3f, -0.62f, -0.36f);
        foreach (float side in Sides) yield return Of("Host chair", host, 180f, side * 0.575f - 0.05f, side * 0.575f + 0.05f, 0.66f, 0.95f, -0.36f, 0.46f);

        Vector3 board = V(-8.05f, 0f, SideboardZ);
        foreach ((float x0, float x1, float y0, float y1, float z0, float z1) in new[]
        {
            (-1.13f, -0.33f, 0f, 1.08f, -0.29f, 0.32f), (-0.33f, 0.33f, 0f, 0.72f, -0.29f, 0.32f), (-0.33f, 1.13f, 0.95f, 1.08f, -0.29f, 0.32f), (-0.33f, 1.13f, 0.72f, 0.95f, -0.29f, -0.24f),
            (0.33f, 1.13f, 0f, 0.2f, -0.29f, 0.32f), (0.33f, 0.37f, 0.2f, 0.95f, -0.24f, 0.29f), (1.05f, 1.13f, 0.2f, 0.95f, -0.24f, 0.29f), (-1.1f, 1.1f, 1.08f, 2.3f, -0.29f, -0.2f),
        }) yield return Of("Sideboard", board, 90f, x0, x1, y0, y1, z0, z1);

        RoomPlan.Spot walker = Walker("");
        yield return Of("Armour", walker.At, walker.Turn, -0.45f, 0.45f, 0f, 0.3f, -0.45f, 0.45f);
        yield return Of("Armour", walker.At, walker.Turn, -0.32f, 0.32f, 0.3f, 2.2f, -0.3f, 0.3f);
        yield return Of("Buffet", BuffetSpot.At, BuffetSpot.Turn, -BuffetHalf, BuffetHalf, BuffetHigh - 0.07f, BuffetHigh, 0f, BuffetDeep);
    }

    // ---- New things

    static readonly Paint Black = Paint.Of("#070505", 0.03f), Grease = Paint.Of("#14100a", 0.22f), Silver = Paint.Of("#3b3833", 0.2f, 0.55f).With(Pattern.Metal, "#141210", 1.8f), Clay = Paint.Of("#6b6250", 0.12f).With(Pattern.Stone, "#2a241a", 0.8f), Mould = Paint.Of("#2f3322", 0.03f), OldBone = Paint.Of("#7a6d50", 0.08f);

    static WallFace TopAt(float y) => new WallFace(V(0f, y, 0f), Vector3.right, Vector3.forward, Vector3.up);

    static void Plank(Sculpt s, Paint paint, float x0, float x1, float y0, float y1, float z0, float z1) =>
        s.Prism(paint.Times(Mathf.Lerp(0.75f, 1.2f, Own(V(x0, y0, z0 + x1), 1))), V((x0 + x1) / 2f, y0, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f), V((x0 + x1) / 2f, y1, (z0 + z1) / 2f), H((x1 - x0) / 2f, (z1 - z0) / 2f));

    // Large enough for a head. The hinge lies on the rim at the back.
    static GameObject Cover()
    {
        const float r = CoverRadius;
        var model = new Model("Dining hall cover");
        var plate = new Sculpt();
        plate.Lathe(Silver, Vector3.zero, Vector3.up, 24, H(0.24f, 0f), H(0.38f, 0.006f), H(0.42f, 0.02f), H(0.415f, 0.026f), H(0.375f, 0.013f), H(0f, 0.013f));
        Filth.Stain(plate, Grease, TopAt(0.0145f), 0.02f, -0.02f, 0f, 0.27f, 0.24f);
        model.Part("Plate", null, Vector3.zero, plate);
        var lid = new Sculpt();
        Vector3 middle = V(0f, 0f, r);
        lid.Lathe(Silver, middle, Vector3.up, 24, H(r, 0f), H(r * 1.05f, 0.002f), H(r * 1.05f, 0.014f), H(r, 0.02f), H(r * 0.99f, 0.3f), H(r * 0.96f, 0.38f), H(r * 0.84f, 0.45f), H(r * 0.6f, 0.505f), H(r * 0.3f, 0.535f), H(0.03f, 0.54f), H(0.018f, 0.56f), H(0.036f, 0.585f), H(0.03f, 0.61f), H(0f, 0.618f));
        // The inside, seen when it is open.
        Vector2[] inner = { H(r * 0.97f, 0.002f), H(r * 0.96f, 0.3f), H(r * 0.93f, 0.375f), H(r * 0.8f, 0.44f), H(r * 0.55f, 0.495f), H(0f, 0.52f) };
        for (int i = 0; i < inner.Length - 1; i++)
            for (int k = 0; k < 16; k++)
            {
                Vector3 On(Vector2 p, int step) => middle + Quaternion.Euler(0f, step * 22.5f, 0f) * V(0f, p.y, p.x);
                Vector3 a = On(inner[i], k), b = On(inner[i], k + 1), c = On(inner[i + 1], k + 1), d = On(inner[i + 1], k), inward = middle + Vector3.up * 0.2f - (a + c) / 2f;
                if (inner[i + 1].x > 0f) Flat(lid, Black, inward, a, b, c, d);
                else Flat(lid, Black, inward, a, b, c);
            }
        // Fingers on the inside of the rim: it was pushed from below.
        Filth.Hand(lid, new WallFace(middle + Vector3.forward * (r * 1.003f), Vector3.right, Vector3.forward), 0.06f, 0.18f, 0.004f, 12f, 0.08f);
        model.Part("Dining hall cover lid", null, V(0f, 0.022f, -r), lid);
        return model.Save();
    }

    static GameObject DirtyPlate()
    {
        var model = new Model("Dining hall dirty plate");
        var s = new Sculpt();
        s.Lathe(Clay, Vector3.zero, Vector3.up, 20, H(0.08f, 0f), H(0.14f, 0.008f), H(0.165f, 0.018f), H(0.16f, 0.022f), H(0.12f, 0.0105f), H(0f, 0.0105f));
        Filth.Stain(s, Grease, TopAt(0.0118f), 0f, 0f, 0f, 0.1f, 0.09f);
        model.Part("Plate", null, Vector3.zero, s);
        return model.Save();
    }

    // Seen from the plate, the seat is at +z. Everybody stood up at once.
    static GameObject OldPlace()
    {
        var model = new Model("Dining hall old place");
        var s = new Sculpt();
        s.Lathe(Clay, Vector3.zero, Vector3.up, 16, H(0.07f, 0f), H(0.12f, 0.008f), H(0.135f, 0.018f), H(0.13f, 0.021f), H(0.1f, 0.0105f), H(0f, 0.0105f));
        Filth.Stain(s, Grease, TopAt(0.0118f), 0.01f, 0f, 0f, 0.085f, 0.07f);
        Filth.Stain(s, Mould, TopAt(0.0126f), -0.02f, 0.02f, 0f, 0.035f, 0.03f);
        // A fork, a knife, a glass that fell and what ran out of it, a cloth pressed into a ball.
        s.Prism(Silver, V(0.18f, 0f, 0.05f), H(0.006f, 0.1f), V(0.18f, 0.004f, 0.05f), H(0.005f, 0.1f));
        for (int i = 0; i < 3; i++) s.Prism(Silver, V(0.17f + i * 0.01f, 0.001f, -0.085f), H(0.0016f, 0.036f), V(0.17f + i * 0.01f, 0.004f, -0.085f), H(0.001f, 0.036f));
        s.Prism(Silver, V(-0.2f, 0f, 0.02f), H(0.009f, 0.13f), V(-0.2f, 0.003f, 0.02f), H(0.004f, 0.13f), Quaternion.Euler(0f, 17f, 0f));
        Vector3 along = V(0.85f, 0.12f, 0.5f).normalized, foot = V(-0.24f, 0.034f, -0.24f);
        s.Lathe(Silver, foot, along, 10, H(0f, 0f), H(0.034f, 0.002f), H(0.008f, 0.012f), H(0.007f, 0.07f), H(0.03f, 0.09f), H(0.038f, 0.13f), H(0.033f, 0.17f), H(0.028f, 0.168f), H(0.03f, 0.13f), H(0f, 0.1f));
        Filth.Stain(s, Grease, TopAt(0.0022f), -0.02f, -0.2f, 0f, 0.09f, 0.06f);
        s.Lathe(Linen, V(0.06f, 0f, 0.19f), V(0.2f, 1f, -0.1f), 9, H(0.05f, 0f), H(0.062f, 0.015f), H(0.04f, 0.032f), H(0.045f, 0.04f), H(0.02f, 0.05f), H(0f, 0.046f));
        model.Part("Place", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- Years without anybody who cleans

    // On the cloth: grease, wine, and what was no wine.
    static Sculpt Spilt()
    {
        var s = new Sculpt();
        WallFace top = TopAt(TableHigh + 0.0016f);
        for (int i = 0; i < 15; i++)
        {
            float z = Mathf.Lerp(-7.4f, 9.2f, i / 14f), x = 1.5f * (Own(V(i, 3f, 1f), 9) - 0.5f), size = 0.16f + 0.4f * Own(V(i, 3f, 2f), 9);
            Filth.Stain(s, i % 5 == 3 ? DryBlood : Linen.Times(0.35f + 0.4f * Own(V(i, 3f, 3f), 9)), top, x, z, 0.0004f * (i % 3), size * 0.7f, size);
        }
        for (int i = 0; i < 5; i++) Filth.Nails(s, top, (i % 2 == 0 ? 0.62f : -0.62f), -5.2f + i * 2.9f, 0.0015f, 0.5f, i % 2 == 0 ? 0.9f : -0.9f, false);
        PulledOff(s, top);
        return s;
    }

    static Color Soaked(Vector3 at, Vector3 way, Color color)
    {
        // Wood below the cloth stays as it is.
        if (at.y < 0.98f && Mathf.Abs(at.x) < TableWide && Mathf.Abs(at.z) < TableHalf) return color;
        float hem = Mathf.Clamp01((0.66f - at.y) / 0.3f), blot = Mathf.SmoothStep(0f, 1f, (Field(at, 0.55f, 141) - 0.5f) / 0.25f);
        return Color.Lerp(color, new Color(0.02f, 0.015f, 0.009f), Mathf.Clamp01(0.75f * hem + 0.6f * blot));
    }

    static readonly Paint DryBlood = Paint.Of("#1f0605", 0.12f);

    // On walls and floor: hands beside the way out, what ran from the windows, and somebody who was pulled away from the table.
    static Sculpt Dirt()
    {
        var s = new Sculpt();
        const float d = 0.012f;
        foreach (float side in Sides)
        {
            WallFace wall = SideWall(side);
            foreach (float z in WindowPlaces(side)) Filth.Drips(s, wall, U(z) - 0.6f, U(z) + 0.6f, 3.98f, d, 1.5f, 5);
            Filth.Hand(s, Front, FrontX + side * 2.25f, 1.32f, d, side * 14f, 0.3f, true);
            Filth.Hand(s, Front, FrontX + side * 2.42f, 1.08f, d, side * 30f, 0.2f, side > 0f);
            Filth.Nails(s, Front, FrontX + side * 2.75f, 1.5f, d, 0.6f, side * 0.4f);
            Filth.Nails(s, Front, FrontX + side * 2.6f, 1.75f, d, 0.45f, side * -0.2f);
        }
        WallFace floor = TopAt(0.008f);
        Vector3 from = V(-2.3f, 0f, -2.6f), to = V(-6.6f, 0f, -7.4f);
        for (int i = 0; i < 9; i += 2)
        {
            Vector3 at = Vector3.Lerp(from, to, i / 8f) + V(0.25f * Mathf.Sin(i * 1.7f), 0f, 0f);
            Filth.Stain(s, DryBlood, floor, at.x, at.z, 0f, 0.34f - 0.025f * i, 0.42f - 0.03f * i);
        }
        Filth.Stain(s, Grease, floor, 0f, HostZ + 0.1f, 0f, 1.1f, 0.9f);
        foreach (float z in new[] { Frames[1], Frames[5] }) foreach (float side in Sides) Filth.Stain(s, Black, floor, side * 4.25f, z, 0.001f, 0.75f, 0.7f);
        return s;
    }

    static Color Neglected(Vector3 at, Vector3 way, Color color)
    {
        Color dull = Filth.Dull(color, 0.45f, way.y > 0.7f && at.y < 0.01f ? 0.8f * Trodden(at) : 0.8f);
        if (way.y > 0.7f && at.y < 0.1f) return Color.Lerp(dull, new Color(0.008f, 0.007f, 0.006f), 0.75f * Mathf.SmoothStep(0f, 1f, (Field(at, 1.3f, 142) - 0.45f) / 0.3f));
        return Filth.Sooty(at, Filth.Mouldy(at, dull, Eaves), new[] { V(-4.25f, 1.2f, Frames[1]), V(4.25f, 1.2f, Frames[1]), V(-4.25f, 1.2f, Frames[5]), V(4.25f, 1.2f, Frames[5]) });
    }

    // The food of a feast that nobody ate. The origin is on the wall.
    static GameObject Buffet()
    {
        var model = new Model("Dining hall buffet");
        var s = new Sculpt();
        const float h = BuffetHalf, top = BuffetHigh;
        for (int i = 0; i < 3; i++) Plank(s, Oak.Lying, -h, h, top - 0.035f, top - 0.001f * i, i * 0.2f + 0.002f, i * 0.2f + 0.198f);
        Plank(s, Oak.Lying, -h + 0.05f, h - 0.05f, top - 0.12f, top - 0.035f, BuffetDeep - 0.07f, BuffetDeep - 0.045f);
        foreach (float side in Sides)
        {
            Plank(s, Oak.Lying, side * (h - 0.08f) - 0.02f, side * (h - 0.08f) + 0.02f, top - 0.12f, top - 0.035f, 0.05f, BuffetDeep - 0.07f);
            foreach (float z in new[] { 0.06f, BuffetDeep - 0.08f }) s.Lathe(Oak.Standing, V(side * (h - 0.08f), 0f, z), Vector3.up, 8, H(0.05f, 0f), H(0.055f, 0.06f), H(0.03f, 0.12f), H(0.05f, 0.42f), H(0.03f, 0.7f), H(0.05f, 0.76f), H(0.05f, 0.87f));
        }
        // A cloth that slid half off.
        Paint linen = Linen;
        for (int i = 0; i < 9; i++)
        {
            float x0 = -h + 0.02f + i * 0.1f, x1 = x0 + 0.1f, low0 = top - 0.18f - 0.34f * Own(V(i, 1f, 2f), 7), low1 = top - 0.18f - 0.34f * Own(V(i + 1f, 1f, 2f), 7), z0 = BuffetDeep + 0.008f + 0.02f * (i % 2), z1 = BuffetDeep + 0.008f + 0.02f * ((i + 1) % 2);
            Flat(s, linen.Times(0.9f + 0.1f * (i % 2)), Vector3.up, V(x0, top + 0.002f, 0.08f), V(x1, top + 0.002f, 0.08f), V(x1, top + 0.002f, z1), V(x0, top + 0.002f, z0));
            Flat(s, linen.Times(0.7f + 0.25f * (i % 2)), Vector3.forward, V(x0, top + 0.002f, z0), V(x1, top + 0.002f, z1), V(x1, low1, z1 + 0.01f), V(x0, low0, z0 + 0.01f));
            Flat(s, linen.Times(0.4f), Vector3.back, V(x0, top + 0.002f, z0 - 0.003f), V(x1, top + 0.002f, z1 - 0.003f), V(x1, low1, z1 + 0.007f), V(x0, low0, z0 + 0.007f));
        }
        WallFace over = TopAt(top + 0.004f);
        Filth.Stain(s, Grease, over, -0.5f, 0.3f, 0f, 0.36f, 0.22f);
        Filth.Stain(s, Mould, over, -0.62f, 0.26f, 0.001f, 0.15f, 0.12f);
        // What is left of the roast: ribs.
        s.Lathe(Silver, V(-0.52f, top + 0.004f, 0.3f), Vector3.up, 16, H(0.15f, 0f), H(0.23f, 0.012f), H(0.25f, 0.028f), H(0.24f, 0.03f), H(0.2f, 0.014f), H(0f, 0.014f));
        s.Tube(OldBone, new[] { V(-0.7f, top + 0.05f, 0.29f), V(-0.55f, top + 0.075f, 0.31f), V(-0.36f, top + 0.045f, 0.3f) }, t => 0.012f, 5);
        for (int i = 0; i < 6; i++)
            foreach (float side in Sides)
            {
                float x = -0.67f + i * 0.055f, wide = 0.09f - 0.008f * Mathf.Abs(i - 2);
                s.Tube(OldBone, new[] { V(x, top + 0.065f, 0.3f), V(x + 0.01f, top + 0.085f + wide * 0.4f, 0.3f + side * wide), V(x + 0.02f, top + 0.03f, 0.3f + side * wide * 1.25f) }, t => 0.0065f * (1f - 0.5f * t), 4);
            }
        Filth.Nails(s, over, 0.75f, 0.5f, 0f, 0.3f);
        Filth.Cobweb(s, V(h - 0.25f, 0.6f, 0.35f), V(h - 0.08f, 0.86f, 0.3f), V(h - 0.4f, 0.85f, 0.4f), V(h - 0.09f, 0.4f, 0.5f), V(h - 0.09f, 0.42f, 0.1f));
        model.Part("Buffet", null, Vector3.zero, s);
        return model.Save();
    }

    // Hangs on a hinge before a small board. The origin is on the wall, on top of the board.
    static GameObject HungShield()
    {
        var model = new Model("Dining hall hung shield");
        var s = new Sculpt();
        Plank(s, Oak.Lying, -0.2f, 0.2f, -0.025f, 0f, 0f, 0.15f);
        foreach (float x in new[] { -0.15f, 0.15f }) s.Prism(Iron, V(x, -0.14f, 0.01f), H(0.01f, 0.01f), V(x, -0.025f, 0.06f), H(0.01f, 0.06f));
        s.Tube(Iron, 0.012f, 5, V(-0.42f, -0.06f, 0f), V(-0.42f, -0.02f, 0.18f), V(-0.42f, 0.16f, 0.18f), V(-0.42f, 0.2f, 0f));
        model.Part("Bracket", null, Vector3.zero, s);
        var shield = new Sculpt();
        RoundShield(shield, V(0.42f, 0f, 0f), 0.4f, ShieldRed, ShieldPale);
        Filth.Nails(shield, new WallFace(V(0.42f, 0f, 0f), Vector3.right, Vector3.forward), 0.2f, 0.2f, 0.046f, 0.35f);
        model.Part("Hung shield", null, V(-0.42f, 0.06f, 0.18f), shield);
        return model.Save();
    }

    static Paint Linen => Paint.Of("#4f4738", 0.05f).With(Pattern.Cloth, "#1c170f", 0.9f);

    // Full on the left, hollow behind the door on the right and around the drawer in the middle.
    static void SideboardBody(Sculpt s)
    {
        Paint wood = Fine.Lying.Times(0.8f), inside = Fine.Lying.Times(0.5f);
        Plank(s, wood, -1.07f, -0.34f, 0.12f, 1f, -0.27f, 0.25f);
        Plank(s, wood, -0.34f, 0.34f, 0.12f, 0.715f, -0.27f, 0.285f);
        Plank(s, wood, -0.34f, 1.07f, 0.955f, 1f, -0.27f, 0.25f);
        Plank(s, inside, -0.34f, 1.07f, 0.12f, 0.955f, -0.27f, -0.25f);
        Plank(s, wood, 0.34f, 1.07f, 0.12f, 0.2f, -0.25f, 0.25f);
        Plank(s, inside, 0.33f, 0.365f, 0.2f, 0.955f, -0.25f, 0.26f);
        Plank(s, wood, 1.045f, 1.07f, 0.2f, 0.955f, -0.25f, 0.26f);
        Filth.Nails(s, new WallFace(V(0f, 0f, 0.286f), Vector3.right, Vector3.forward), 0.05f, 0.62f, 0f, 0.4f);
    }

    static Sculpt SideboardDrawer()
    {
        var s = new Sculpt();
        Paint wood = Fine.Lying, inside = Raw.Lying.Times(0.5f);
        Plank(s, inside, -0.28f, 0.28f, 0f, 0.012f, 0f, 0.46f);
        Plank(s, inside, -0.28f, 0.28f, 0.012f, 0.1f, 0f, 0.014f);
        foreach (float side in Sides) Plank(s, inside, side < 0f ? -0.28f : 0.266f, side < 0f ? -0.266f : 0.28f, 0.012f, 0.1f, 0.014f, 0.46f);
        Plank(s, wood, -0.31f, 0.31f, -0.015f, 0.2f, 0.46f, 0.495f);
        s.Lathe(Iron, V(0f, 0.09f, 0.495f), Vector3.forward, 8, H(0.02f, 0f), H(0.012f, 0.012f), H(0.024f, 0.03f), H(0f, 0.036f));
        return s;
    }
}
