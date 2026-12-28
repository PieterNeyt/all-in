using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The two corridors that turn and bend: straight, and cut into short pieces along their length. See ScrewHall and CliffHall. Everything is measured from the first door, as there; Corkscrew and Cliff at the end of this file put it in the middle of a room.
public static class ScrewCorridor
{
    public const string GuestName = "Screw guest", HangingName = "Cliff hanging one";
    public const float Long = 26f;
    const float Half = ScrewHall.Half, Top = ScrewHall.Top, Piece = 0.5f, Dado = 1.05f, Spring = 3f;

    static readonly Paint Boards = Paint.Of("#2c1c12", 0.4f).With(Pattern.Wood, "#140b06", 1.6f), Carpet = Paint.Of("#6d1019", 0.1f).With(Pattern.Cloth, "#33060b", 1f), Hem = Paint.Of("#8a6a2c", 0.3f),
        Panel = Paint.Of("#33231a", 0.4f).With(Pattern.Wood, "#1a100a", 1.4f), Paper = Paint.Of("#2f4a41", 0.12f).With(Pattern.Flowers, "#4d6a55", 4f), Beam = Paint.Of("#24170f", 0.4f).With(Pattern.Wood, "#110a06", 1.4f), Plaster = Paint.Of("#6e6658", 0.1f).With(Pattern.Plaster, "#443e34", 1f),
        Gown = Paint.Of("#a8a392", 0.1f).With(Pattern.Cloth, "#5f5a4c", 1f), Skin = Paint.Of("#8c8a7c", 0.35f), Hair = Paint.Of("#080606", 0.55f), Eye = Paint.Of("#d8d4c4", 0.8f), Black = Paint.Of("#020202", 0.3f);


    // The part of the model that ScrewHall and CliffHall sit on.
    public const string HallName = "From the door";

    // Nothing of this may be made simpler: a long flat piece cannot turn.
    public static void Whole(Model model, string name, Transform parent, Sculpt s)
    {
        Model.ForFilm = true;
        try { model.Part(name, parent, Vector3.zero, s); _ = model.Root; }
        finally { Model.ForFilm = false; }
    }

    public static GameObject Build()
    {
        Seed(13);
        var model = new Model(Corkscrew.Name);
        Transform hall = model.Joint(HallName, null, Corkscrew.Shift);
        Pieces(model, hall, "Piece", Long, (p, along) => V(p.x, p.y, along), Half, Carpet, Paper, (Corkscrew.Out.At + Long / 2f - Corkscrew.Out.Half, Corkscrew.Out.At + Long / 2f + Corkscrew.Out.Half), true);
        Pieces(model, hall, "Side", ScrewHall.SideEnd - Half, (p, along) => V(Half + along, p.y, ScrewHall.SideZ - p.x), Corkscrew.Out.Half, Carpet, Paper, null, false);
        Whole(model, "Arch", hall, Archway(ScrewHall.SideZ, Corkscrew.Out.Half, Carpet, Paper));
        var pictures = new Sculpt();
        foreach (float side in Sides) foreach (float z in new[] { 5f, 8.5f, 12f, 15.5f }) Picture(pictures, new WallFace(V(side * Half, 0f, 0f), Vector3.forward, Vector3.right * -side), z + side, 1.95f, 0.3f + 0.08f * Mathf.Repeat(z, 3f));
        Whole(model, "Pictures", hall, pictures);
        return model.Save();
    }

    // With a way out to the right, behind an arch.
    public static GameObject Cliff()
    {
        Seed(13);
        var model = new Model(global::Cliff.Name);
        Transform hall = model.Joint(HallName, null, global::Cliff.Shift);
        Paint carpet = Paint.Of("#1d3a52", 0.1f).With(Pattern.Cloth, "#0c1a28", 1f), paper = Paint.Of("#5a2320", 0.12f).With(Pattern.Flowers, "#7d3a2a", 4f);
        const float mid = CliffHall.SideZ, half = CliffHall.SideHalf;
        Pieces(model, hall, "Piece", Long, (p, along) => V(p.x, p.y, along), Half, carpet, paper, (mid - half, mid + half), true);
        Pieces(model, hall, "Side", CliffHall.SideEnd - Half, (p, along) => V(Half + along, p.y, mid - p.x), half, carpet, paper, null, false);
        Whole(model, "Arch", hall, Archway(mid, half, carpet, paper));
        return model.Save();
    }

    // The arch before a side way, seen from both sides, and what stays of the wall above it.
    static Sculpt Archway(float mid, float half, Paint carpet, Paint paper)
    {
        var s = new Sculpt();
        const float mouth = 2.2f;
        Vector2[] arch = new Arch(0f, half, 0f, mouth, Spring - 0.12f).Curve(10);
        foreach (float way in Sides)
            for (int i = 0; i < 10; i++)
            {
                Vector2 a = arch[i], b = arch[i + 1];
                Flat(s, paper, Vector3.right * way, V(Half, a.y, mid + a.x), V(Half, b.y, mid + b.x), V(Half, Spring, mid + b.x), V(Half, Spring, mid + a.x));
                if (way > 0f) Flat(s, Plaster, Vector3.right, V(Half, Spring, mid + a.x), V(Half, Spring, mid + b.x), V(Half, Top, mid + b.x), V(Half, Top, mid + a.x));
            }
        for (int i = 0; i < 10; i++) s.Beam(Beam, V(Half, arch[i].y, mid + arch[i].x * 0.97f), V(Half, arch[i + 1].y, mid + arch[i + 1].x * 0.97f), 0.12f, 0.07f);
        foreach (float side in Sides) s.Prism(Beam, V(Half, 0f, mid + side * (half - 0.05f)), H(0.12f, 0.07f), V(Half, mouth, mid + side * (half - 0.05f)), H(0.12f, 0.07f));
        for (int i = 0; i < 2; i++) Flat(s, carpet, Vector3.up, V(0.72f + 0.44f * i, 0.014f, mid - 0.72f), V(1.16f + 0.44f * i, 0.014f, mid - 0.72f), V(1.16f + 0.44f * i, 0.014f, mid + 0.72f), V(0.72f + 0.44f * i, 0.014f, mid + 0.72f));
        return s;
    }

    // Somebody was painted here, but not who.
    static void Picture(Sculpt s, WallFace f, float u, float v, float half)
    {
        float high = half * 1.3f;
        Flat(s, Black, f, u - half, u + half, v - high, v + high, 0.02f);
        Flat(s, Gown.Times(0.35f), f.Out, f.At(u - half * 0.65f, v - high, 0.024f), f.At(u - half * 0.5f, v - high * 0.35f, 0.024f), f.At(u, v - high * 0.12f, 0.024f), f.At(u + half * 0.5f, v - high * 0.35f, 0.024f), f.At(u + half * 0.65f, v - high, 0.024f));
        Flat(s, Skin.Times(0.6f), f.Out, Enumerable.Range(0, 8).Select(i => i * Mathf.PI / 4f).Select(a => f.At(u + Mathf.Cos(a) * half * 0.27f, v + high * 0.22f + Mathf.Sin(a) * half * 0.38f, 0.028f)).ToArray());
        foreach (float side in Sides)
        {
            s.Beam(Hem, f.At(u + side * half, v - high - 0.04f, 0.025f), f.At(u + side * half, v + high + 0.04f, 0.025f), 0.08f, 0.05f);
            s.Beam(Hem, f.At(u - half, v + side * high, 0.025f), f.At(u + half, v + side * high, 0.025f), 0.08f, 0.05f);
        }
    }

    // At: from the section and how far along to the room. Gap: where the right wall is open up to where the vault begins.
    static void Pieces(Model model, Transform hall, string name, float length, Func<Vector2, float, Vector3> at, float half, Paint carpet, Paint paper, (float from, float to)? gap, bool isShutAtStart)
    {
        int parts = Mathf.CeilToInt(length / 6.5f), all = Mathf.RoundToInt(length / Piece);
        Vector2[] vault = { H(-half, Spring), H(-half * 0.78f, 3.55f), H(-half * 0.425f, 3.88f), H(0f, Top), H(half * 0.425f, 3.88f), H(half * 0.78f, 3.55f), H(half, Spring) };
        for (int part = 0; part < parts; part++)
        {
            var s = new Sculpt();
            for (int i = all * part / parts; i < all * (part + 1) / parts; i++)
            {
                float z0 = i * Piece, z1 = z0 + Piece, tint = 0.9f + 0.2f * Own(V(i, 0f, 0f), 3);
                void Strip(Paint paint, Vector2 a, Vector2 b) => Flat(s, paint, at(H(0f, ScrewHall.AxisHigh), z0) - at((a + b) / 2f, z0), at(a, z0), at(b, z0), at(b, z1), at(a, z1));
                bool IsOpen(float side, float z) => gap is var (from, to) && side > 0f && z > from - 0.01f && z < to + 0.01f;
                foreach (float side in Sides)
                {
                    Strip(Boards.Times(tint), H(side * half, 0f), H(side * 0.8f, 0f));
                    Strip(Hem, H(side * 0.8f, 0.012f), H(side * 0.72f, 0.012f));
                    if (IsOpen(side, z0) && IsOpen(side, z1)) continue;
                    Strip(Panel.Times(tint), H(side * half, 0f), H(side * half, Dado));
                    Strip(Beam, H(side * (half - 0.06f), Dado - 0.05f), H(side * (half - 0.06f), Dado + 0.05f));
                    Strip(Beam, H(side * half, Dado + 0.05f), H(side * (half - 0.06f), Dado + 0.05f));
                    Strip(paper, H(side * half, Dado), H(side * half, Spring));
                }
                Strip(carpet, H(-0.72f, 0.012f), H(0.72f, 0.012f));
                for (int k = 1; k < vault.Length; k++) Strip(Plaster, vault[k - 1], vault[k]);
                // A ring of wood every two metres: these show how far it has turned.
                if (i % 4 != 2) continue;
                Vector3 along = at(H(0f, 0f), 1f) - at(H(0f, 0f), 0f);
                Quaternion turn = Quaternion.LookRotation(along);
                foreach (float side in Sides) if (!IsOpen(side, z0)) s.Prism(Beam, at(H(side * (half - 0.06f), 0f), z0), H(0.06f, 0.09f), at(H(side * (half - 0.06f), Spring), z0), H(0.06f, 0.09f), turn);
                for (int k = 1; k < vault.Length; k++) s.Beam(Beam, at(H(vault[k - 1].x * 0.96f, vault[k - 1].y - 0.06f), z0), at(H(vault[k].x * 0.96f, vault[k].y - 0.06f), z0), 0.09f, 0.06f);
            }
            if (part == 0 && isShutAtStart) End(0f, 1f);
            if (part == parts - 1) End(length, -1f);
            void End(float z, float way)
            {
                Vector3 inward = at(H(0f, 0f), way) - at(H(0f, 0f), 0f);
                StraightWay.Doorway(s, new WallFace(at(H(0f, 0f), z), Vector3.Cross(Vector3.up, inward), inward), half, Top, Panel, Boards);
            }
            Whole(model, name + " " + part, hall, s);
        }
    }

    // Somebody who holds on to the floor with both hands. The corridor itself lets the rest hang over the edge.
    public static GameObject Hanging()
    {
        var model = new Model(HangingName);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            float x = side * 0.24f;
            s.Tube(Skin, new[] { V(x, 0.045f, -0.12f), V(x, 0.05f, -0.42f), V(side * 0.22f, 0.09f, -0.72f), V(side * 0.17f, 0.13f, -0.98f) }, t => 0.027f + 0.016f * t, 7);
            s.Box(Skin, V(x, 0.05f, -0.1f), V(0.042f, 0.017f, 0.05f), 0.012f, null, 1);
            for (int i = 0; i < 4; i++)
            {
                float f = x - 0.036f + 0.024f * i, reach = i == 0 || i == 3 ? 0.02f : 0f;
                s.Tube(Skin, new[] { V(f, 0.052f, -0.06f), V(f + side * 0.004f, 0.066f, -0.02f - reach), V(f + side * 0.008f, 0.006f, 0.02f - reach) }, t => 0.0115f - 0.004f * t, 5);
                // Four lines in the floor, from nails that did not want to go.
                Flat(s, Black, Vector3.up, V(f - 0.004f, -0.001f, 0.02f), V(f + 0.004f, -0.001f, 0.02f), V(f + 0.003f, -0.001f, 0.3f - 2f * reach), V(f - 0.003f, -0.001f, 0.3f - 2f * reach));
            }
            s.Tube(Skin, new[] { V(x - side * 0.04f, 0.05f, -0.11f), V(x - side * 0.075f, 0.04f, -0.06f), V(x - side * 0.08f, 0.01f, -0.03f) }, t => 0.013f - 0.004f * t, 5);
        }
        // The head comes up last, and looks.
        int first = s.Count;
        Head(s);
        s.Move(first, V(0f, -1.18f, -0.92f), Quaternion.identity, 1f);
        first = s.Count;
        s.Sheet(Gown, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.19f, 0.27f, r) * Mathf.Sqrt(Mathf.Clamp01(r * 9f + 0.05f));
            Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a) * 0.55f, 0f);
            return (V(0f, 0.14f, -0.93f - 1.1f * r) + way * wide, (way + V(0f, 0f, r < 0.1f ? 1f : 0f)).normalized);
        }, 7, 19);
        for (int i = 0; i < 22; i++)
        {
            // Wet hair, over its shoulders and down.
            float a = Mathf.Lerp(70f, 290f, i / 21f) * Mathf.Deg2Rad, more = Own(V(i, 2f, 0f), 5);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), crown = V(0f, 0.46f, -0.93f);
            s.Tube(Hair, new[] { crown + way * 0.07f, V(0f, 0.38f, -0.93f) + way * 0.118f, V(0f, 0.24f, -0.95f) + way * (0.13f + 0.04f * more), V(0f, 0.1f + 0.06f * more, -1f) + way * (0.2f + 0.1f * more) }, t => 0.024f * (1f - 0.7f * t), 4);
        }
        s.Lathe(Hair, V(0f, 0.42f, -0.945f), Vector3.up, 10, H(0.112f, -0.06f), H(0.118f, 0.02f), H(0.1f, 0.08f), H(0f, 0.12f));
        model.Part("Body", null, Vector3.zero, s);
        return model.Save();
    }

    // Around (0, 1.57, 0), looking along +z.
    static void Head(Sculpt s)
    {
        s.Tube(Skin, 0.05f, 7, V(0f, 1.32f, 0f), V(0f, 1.48f, 0.01f));
        new Volume().Ball(V(0f, 1.57f, 0.02f), V(0.095f, 0.13f, 0.11f)).Ball(V(0f, 1.49f, 0.06f), V(0.055f, 0.05f, 0.055f), 0.04f).CarveBall(V(-0.04f, 1.575f, 0.13f), V(0.032f, 0.03f, 0.03f), 0.012f).CarveBall(V(0.04f, 1.575f, 0.13f), V(0.032f, 0.03f, 0.03f), 0.012f)
            .CarveBall(V(0f, 1.485f, 0.125f), V(0.026f, 0.05f, 0.035f), 0.01f).Skin(s, Skin, 0.03f);
        foreach (float side in Sides) s.Lathe(Black, V(side * 0.04f, 1.575f, 0.104f), Vector3.forward, 8, H(0.026f, 0f), H(0f, 0.002f));
        foreach (float side in Sides) s.Lathe(Eye, V(side * 0.04f, 1.575f, 0.106f), Vector3.forward, 6, H(0.006f, 0f), H(0f, 0.004f));
        s.Lathe(Black, V(0f, 1.485f, 0.098f), Vector3.forward, 8, H(0.024f, 0f), H(0f, 0.002f));
    }

    // She stands on the ceiling. Her hair does fall down.
    public static GameObject Guest()
    {
        var model = new Model(GuestName);
        var s = new Sculpt();
        s.Sheet(Gown, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.27f, 0.15f, Mathf.SmoothStep(0f, 1f, r * 1.5f)) + 0.05f * Flesh.Bell(r - 0.9f, 0.12f), close = Mathf.Sqrt(Mathf.Max(0.03f, 1f - Mathf.Pow(Mathf.InverseLerp(0.88f, 1.02f, r), 2f)));
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a) * 0.65f);
            return (V(0f, 0.12f + 1.26f * r, 0f) + way * ((wide + 0.022f * Mathf.Sin(a * 7f) * (1f - r)) * close), (way + V(0f, r > 0.9f ? 1f : 0.1f, 0f)).normalized);
        }, 9, 29);
        foreach (float side in Sides)
        {
            s.Tube(Skin, new[] { V(side * 0.08f, 0.2f, 0f), V(side * 0.08f, 0.05f, 0f), V(side * 0.09f, 0.03f, 0.14f) }, t => 0.042f - 0.012f * t, 6);
            // Her arms fall down too, past her head.
            s.Tube(Gown, new[] { V(side * 0.15f, 1.27f, 0f), V(side * 0.23f, 1.36f, 0.03f), V(side * 0.22f, 1.62f, 0.05f) }, t => 0.05f + 0.012f * t, 7);
            s.Tube(Skin, new[] { V(side * 0.22f, 1.58f, 0.05f), V(side * 0.21f, 1.84f, 0.07f) }, _ => 0.026f, 6);
            for (int i = 0; i < 4; i++) s.Tube(Skin, new[] { V(side * (0.19f + 0.014f * i), 1.83f, 0.06f + 0.008f * i), V(side * (0.185f + 0.018f * i), 1.93f, 0.08f), V(side * (0.18f + 0.02f * i), 2.02f - 0.012f * Mathf.Abs(i - 1), 0.07f) }, t => 0.011f - 0.006f * t, 4);
        }
        Head(s);
        for (int i = 0; i < 26; i++)
        {
            // From the crown down to the floor of whoever looks, open before her face.
            float a = Mathf.Lerp(50f, 310f, i / 25f) * Mathf.Deg2Rad, more = Own(V(i, 1f, 0f), 5);
            Vector3 way = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
            s.Tube(Hair, new[] { V(0f, 1.6f, 0f) + way * 0.1f, V(0f, 1.69f, 0f) + way * 0.105f, V(0f, 1.95f, 0f) + way * (0.09f + 0.03f * more), V(0f, 2.2f + 0.25f * more, 0f) + way * (0.07f + 0.05f * more) }, t => 0.024f * (1f - 0.8f * t), 4);
        }
        s.Lathe(Hair, V(0f, 1.6f, -0.012f), Vector3.up, 10, H(0.112f, -0.06f), H(0.118f, 0.02f), H(0.1f, 0.08f), H(0f, 0.12f));
        model.Part("Body", null, Vector3.zero, s);
        return model.Save();
    }
}

// The maker of rooms looks for one class for each room.
public static class Corkscrew
{
    public const string Name = "Corkscrew";
    public static readonly Vector3 Shift = V(0f, 0f, -Middle);
    const float Middle = ScrewCorridor.Long / 2f, Half = ScrewHall.Half, Top = ScrewHall.Top;

    static WallFace Left => new WallFace(V(-Half, 0f, -Middle), Vector3.forward, Vector3.right);
    static WallFace Right => new WallFace(V(Half, 0f, -Middle), Vector3.forward, Vector3.left);

    // Behind the last turn, where the floor lies still. As wide as its door, and high to the ceiling.
    public static readonly StraightWay.Arm Out = new StraightWay.Arm(1f, ScrewHall.SideZ - Middle, ScrewHall.SideEnd - Half - RoomPlan.WallThick, RoomPlan.HoleWide / 2f, Top);

    // Metres from the first door. They turn along, and so does what stands here; everything to take or to hide in is near the doors, where it hardly turns.
    static readonly (bool isLeft, float at)[] Lights = { (true, 1.8f), (false, 7f), (true, 12f), (false, 16.8f), (true, 20f), (false, 24.6f) };

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = StraightWay.SizeOf(Half, Middle, Top, Out),
        Middle = StraightWay.MiddleOf(Out),
        Ports = StraightWay.Ports(Half, Middle, Out),
        Solid = StraightWay.Solid(Half, Middle, Top, Out).ToArray(),
        Lamps = Lights.Select(l => new RoomPlan.Lamp("Wall light", "#ff9c50", (l.isLeft ? Left : Right).At(l.at, 2.35f, 0.5f), 6.5f, 7f)).ToArray(),
        Things = Lights.Select(l => (l.isLeft ? Left : Right).Spot("Wall lamp", l.at, 2.45f, 0.06f)).ToArray(),
    }.With(Hideouts.Cupboard(Left.At(3.4f, 0f), Left.Turn), Hideouts.WoodenBench(1, Right.At(2f, 0f), Right.Turn), Hideouts.Ledge(2, Left.At(18.4f, 0.95f), Left.Turn), Hideouts.SideTable(3, 0, Left.At(23.6f, 0f), Left.Turn),
        Hideouts.Shelf(4, Left.At(21.7f, 1.2f), Left.Turn), Hideouts.Console(5, 6, Right.At(23.4f, 0f), Right.Turn));

    public static GameObject Build() => ScrewCorridor.Build();
    public static GameObject[] Things() => new[] { ScrewCorridor.Guest() };
}

public static class Cliff
{
    public const string Name = "Cliff";
    const float Long = CliffHall.Long, Half = ScrewHall.Half, Top = ScrewHall.Top, Side = CliffHall.SideZ, SideHalf = CliffHall.SideHalf, End = CliffHall.SideEnd, Thick = RoomPlan.WallThick;
    // From the first door to the middle of the room.
    public static readonly Vector3 Shift = V(-(End - Half) / 2f, 0f, -Long / 2f);

    static WallFace Left => new WallFace(V(-Half, 0f, 0f) + Shift, Vector3.forward, Vector3.right);
    static WallFace Right => new WallFace(V(Half, 0f, 0f) + Shift, Vector3.forward, Vector3.left);
    // Of the way to the side, along +x.
    static WallFace Near => new WallFace(V(0f, 0f, Side - SideHalf) + Shift, Vector3.right, Vector3.forward);
    static WallFace Far => new WallFace(V(0f, 0f, Side + SideHalf) + Shift, Vector3.right, Vector3.back);

    static readonly (WallFace wall, float at)[] Lights = { (Left, 3f), (Right, 7f), (Left, 11f), (Right, 16.4f), (Left, 19f), (Right, 23f), (Far, 4f), (Near, 8.4f), (Far, 12.6f) };

    static IEnumerable<RoomPlan.Box> Solid()
    {
        foreach (float y in new[] { -0.1f, Top + 0.1f })
        {
            yield return new RoomPlan.Box(y < 0f ? "Floor" : "Ceiling", V(0f, y, Long / 2f), V(2f * (Half + Thick), 0.2f, Long + 2f * Thick));
            yield return new RoomPlan.Box(y < 0f ? "Floor of the side" : "Ceiling of the side", V((Half + End + Thick) / 2f, y, Side), V(End + Thick - Half, 0.2f, 2f * (SideHalf + Thick)));
        }
        foreach (RoomPlan.Box box in SolidWall("Wall left", V(-Half, 0f, Long + Thick), V(-Half, 0f, -Thick), Top).Concat(SolidWall("Wall right", V(Half, 0f, -Thick), V(Half, 0f, Side - SideHalf), Top)).Concat(SolidWall("Wall right on", V(Half, 0f, Side + SideHalf), V(Half, 0f, Long + Thick), Top))
            .Concat(SolidWall("Side near", V(Half, 0f, Side - SideHalf), V(End + Thick, 0f, Side - SideHalf), Top)).Concat(SolidWall("Side far", V(End + Thick, 0f, Side + SideHalf), V(Half, 0f, Side + SideHalf), Top))
            .Concat(SolidWall("End next", V(Half, 0f, Long), V(-Half, 0f, Long), Top, Half)).Concat(SolidWall("End previous", V(-Half, 0f, 0f), V(Half, 0f, 0f), Top, Half)).Concat(SolidWall("End side", V(End, 0f, Side - SideHalf), V(End, 0f, Side + SideHalf), Top, SideHalf))) yield return box;
    }

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(End + Half + 2f * Thick, Top + 0.2f, Long + 2f * Thick),
        Ports = new[] { new RoomPlan.Port("Previous", V(0f, 0f, -Thick) + Shift, 180f), new RoomPlan.Port("Next", V(0f, 0f, Long + Thick) + Shift, 0f), new RoomPlan.Port("Hall", V(End + Thick, 0f, Side) + Shift, 90f) },
        Solid = Solid().Select(b => new RoomPlan.Box(b.Name, b.Middle + Shift, b.Size, b.Turn)).ToArray(),
        Lamps = Lights.Select(l => new RoomPlan.Lamp("Wall light", "#ff9c50", l.wall.At(l.at, 2.35f, 0.5f), 6.5f, 7f)).ToArray(),
        Things = Lights.Select(l => l.wall.Spot("Wall lamp", l.at, 2.45f, 0.06f)).ToArray(),
    }.With(Hideouts.Cupboard(Left.At(5.4f, 0f), Left.Turn), Hideouts.WoodenBench(1, Right.At(4f, 0f), Right.Turn), Hideouts.SideTable(2, 6, Left.At(21.4f, 0f), Left.Turn), Hideouts.Ledge(3, Right.At(20.4f, 0.95f), Right.Turn),
        Hideouts.Shelf(4, Near.At(5.6f, 1.2f), Near.Turn), Hideouts.LeaningPainting(5, Far.At(9.4f, 0f), Far.Turn));

    public static GameObject Build() => ScrewCorridor.Cliff();
    public static GameObject[] Things() => new[] { ScrewCorridor.Hanging() };
}
