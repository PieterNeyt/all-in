using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// Everybody who ever stayed the night, up to the ceiling. One frame is still empty, and it fits.
// Long along z, the ends a little pinched. The hall is at -x, the empty frame hangs right across from it.
public static class PortraitGallery
{
    // Inner faces: the size of a room is measured outside its walls.
    const float Half = 3.5f, Waist = 9f, End = 11.5f, EndHalf = 2.35f, SpringHigh = 6.1f, TopHigh = 8.6f, Dado = 1.12f, ClothTop = 5.85f;

    static readonly Paint Grey = Weathered("#7d7580", "#56505c"), Pale = Weathered("#968d92", "#6c646a"), Dim = Weathered("#544e5a", "#393440"), Joint = Paint.Of("#2a262e", 0.05f), Flag = Weathered("#625b5c", "#453f42", 0.3f),
        Ceiling = Paint.Of("#544e5a", 0.14f).With(Pattern.Masonry, "#35303b", 0.85f), Moon = Paint.Of("#6f8fc4", 0.3f, 0f, 0.8f),
        Damask = Paint.Of("#1f4638", 0.12f).With(Pattern.Paper, "#0d211b", -1f), DamaskLight = Paint.Of("#2f5a48", 0.16f).With(Pattern.Paper, "#173127", -1f),
        Gold = Paint.Of("#8c723b", 0.45f, 0.75f).With(Pattern.Metal, "#4a3c22", 5f), GoldDark = Paint.Of("#4f4229", 0.38f, 0.7f), Clean = Paint.Of("#d0a546", 0.75f, 0.9f),
        Ink = Paint.Of("#120d0c", 0.35f), White = Paint.Of("#e9dcae", 0.8f, 0f, 0.35f), Ivory = Paint.Of("#c9bfa3", 0.2f), Chalk = Paint.Of("#8f8a7c", 0.05f), Lips = Paint.Of("#5c1a1a", 0.4f),
        Oak = Paint.Of("#3b2a20", 0.3f).With(Pattern.Wood, "#1c130e", 2f), Velvet = Paint.Of("#5a1822", 0.06f).With(Pattern.Cloth, "#2a0a10", 1f), Linen = Paint.Of("#a39c8a", 0.05f).With(Pattern.Cloth, "#6f6a5c", 1f);

    static readonly float[] Ribs = { -End, -Waist, -5.55f, -2.1f, 2.1f, 5.55f, Waist, End };
    static readonly float SlantLong = H(Half - EndHalf, End - Waist).magnitude;

    static float HalfAt(float z) => Mathf.Lerp(Half, EndHalf, (Mathf.Abs(z) - Waist) / (End - Waist));
    static WallFace SideWall(float side) => new WallFace(V(side * Half, 0f, 0f), Vector3.forward, Vector3.right * -side);
    static WallFace EndWall(float end) => new WallFace(V(0f, 0f, end * End), Vector3.right, Vector3.back * end);

    // From the waist to the end.
    static WallFace Slant(float side, float end) => new WallFace(V(side * Half, 0f, end * Waist), V(side * (EndHalf - Half), 0f, end * (End - Waist)), V(-side * (End - Waist), 0f, -end * (Half - EndHalf)));

    const string Sitter = "Portrait gallery sitter ", Painting = "Portrait gallery painting ";

    // ---- The plan

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Portrait gallery",
        Size = V(2f * (Half + RoomPlan.WallThick), 9f, 2f * (End + RoomPlan.WallThick)),
        Ports = new[]
        {
            new RoomPlan.Port("Previous", V(0f, 0f, -End - RoomPlan.WallThick), 180f),
            new RoomPlan.Port("Next", V(0f, 0f, End + RoomPlan.WallThick), 0f),
            new RoomPlan.Port("Hall", V(-Half - RoomPlan.WallThick, 0f, 0f), -90f),
        },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            new RoomPlan.Lamp("Moon 1", "#8fb0ff", V(1.2f, 7.7f, -5.5f), 16f, 60f, true, 140f, V(0f, 0f, -5.5f)),
            new RoomPlan.Lamp("Moon 2", "#8fb0ff", V(-1.2f, 7.7f, 5.5f), 16f, 60f, true, 140f, V(0f, 0f, 5.5f)),
            new RoomPlan.Lamp("Fill moon", "#7d94d6", V(0f, 6.4f, 0f), 15f, 22f),
            new RoomPlan.Lamp("Frame light", "#ffc887", V(2.45f, 3.05f, 0f), 5.5f, 11f),
            new RoomPlan.Lamp("Wall light 1", "#ff9c4a", V(2.8f, 2.35f, -5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 2", "#ff9c4a", V(2.8f, 2.35f, 5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 3", "#ff9c4a", V(-2.8f, 2.35f, -5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Wall light 4", "#ff9c4a", V(-2.8f, 2.35f, 5.55f), 5.5f, 9f),
            new RoomPlan.Lamp("Candle light", "#ff9c4a", V(2f, 0.8f, 9.75f), 4.5f, 4f),
        },
        Spots = new[]
        {
            new RoomPlan.Spot("Empty frame", V(Half - 1.1f, 0f, 0f), 90f),
            new RoomPlan.Spot("Name plate text", V(Half - 0.175f, 0.265f, 0f), -90f),
            new RoomPlan.Spot("Lift the carpet", V(0.75f, 0f, -9.95f), 45f),
            new RoomPlan.Spot("Covered easel", V(-1.5f, 0f, 8.8f), -35f),
            new RoomPlan.Spot("Bench 1", V(0f, 0f, -3.8f), 90f),
            new RoomPlan.Spot("Bench 2", V(0f, 0f, 3.8f), 90f),
            new RoomPlan.Spot("Host stands", V(0f, 0f, 10.2f), 180f),
        },
        Things = Hang().ToArray(),
    };

    static IEnumerable<RoomPlan.Box> Solids()
    {
        yield return new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(2f * Half + 1f, 0.2f, 2f * End + 1f));
        // Round the room with the walls on the right hand.
        foreach (RoomPlan.Box box in SolidWall("Wall right", V(Half, 0f, -Waist), V(Half, 0f, Waist), 9f)
            .Concat(SolidWall("Slant 1", V(Half, 0f, Waist), V(EndHalf, 0f, End), 9f)).Concat(SolidWall("End next", V(EndHalf, 0f, End), V(-EndHalf, 0f, End), 9f, EndHalf))
            .Concat(SolidWall("Slant 2", V(-EndHalf, 0f, End), V(-Half, 0f, Waist), 9f)).Concat(SolidWall("Wall left", V(-Half, 0f, Waist), V(-Half, 0f, -Waist), 9f, Waist))
            .Concat(SolidWall("Slant 3", V(-Half, 0f, -Waist), V(-EndHalf, 0f, -End), 9f)).Concat(SolidWall("End previous", V(-EndHalf, 0f, -End), V(EndHalf, 0f, -End), 9f, EndHalf))
            .Concat(SolidWall("Slant 4", V(EndHalf, 0f, -End), V(Half, 0f, -Waist), 9f))) yield return box;
        foreach (float z in new[] { -3.8f, 3.8f }) yield return new RoomPlan.Box("Bench", V(0f, 0.24f, z), V(0.56f, 0.48f, 1.9f));
        yield return new RoomPlan.Box("Easel", V(-2.05f, 0.9f, 9.55f), V(0.95f, 1.8f, 0.7f), V(0f, 145f, 0f));
    }

    // Every bay is hung by hand: big ones at eye level, more and more of them towards the ceiling.
    static IEnumerable<RoomPlan.Spot> Hang()
    {
        var spots = new List<RoomPlan.Spot>();
        void Bay(WallFace f, float middle, params (string name, float u, float v)[] frames)
        {
            foreach ((string name, float u, float v) in frames) spots.Add(f.Spot(name, middle + u, v, 0.045f));
        }
        WallFace right = SideWall(1f), left = SideWall(-1f);
        Bay(right, 0f, ("Portrait gallery empty frame", 0f, 0f), (Sitter + 6, -1.32f, 2.45f), (Sitter + 10, 1.36f, 2.6f), (Painting + 3, -1.32f, 1.53f), (Painting + 4, 1.32f, 1.53f), (Painting + 2, -1.4f, 4.1f), (Sitter + 4, 1.3f, 4.35f), (Painting + 1, 0f, 4.75f));
        Bay(right, 3.82f, (Sitter + 9, -0.68f, 2.2f), (Sitter + 7, 0.72f, 2.05f), (Painting + 1, 0.65f, 3.35f), (Sitter + 8, -0.85f, 3.85f), (Sitter + 3, 0.6f, 4.75f), (Painting + 4, -0.6f, 5.05f));
        Bay(right, -3.82f, (Sitter + 5, 0.6f, 2.35f), (Sitter + 2, -0.8f, 2.05f), (Painting + 2, -0.95f, 3.65f), (Sitter + 1, 0.66f, 4.55f), (Painting + 1, -0.7f, 4.95f));
        Bay(right, 7.27f, (Sitter + 1, 0.65f, 2.15f), (Sitter + 6, -0.75f, 2.1f), (Painting + 5, 0f, 3.6f), (Sitter + 4, -0.85f, 4.85f), (Painting + 3, 0f, 4.75f), (Sitter + 10, 0.86f, 4.85f));
        Bay(right, -7.27f, (Sitter + 3, -0.7f, 2.1f), (Sitter + 8, 0.72f, 1.95f), (Painting + 3, 0.72f, 3.1f), (Sitter + 7, 0.6f, 4.4f), (Painting + 4, -0.75f, 3.5f), (Painting + 1, -0.7f, 4.7f));

        Bay(left, 3.82f, (Sitter + 4, 0.75f, 2.05f), (Painting + 1, -0.55f, 1.8f), (Sitter + 2, -0.75f, 3.1f), (Sitter + 5, 0.6f, 4f), (Painting + 4, -0.8f, 4.5f), (Painting + 3, -0.7f, 5.4f));
        Bay(left, -3.82f, (Sitter + 10, 0.75f, 2.05f), (Painting + 2, -0.9f, 2.1f), (Painting + 1, 0.68f, 3.4f), (Sitter + 9, -0.71f, 4f), (Sitter + 8, 0.75f, 4.7f), (Painting + 3, -0.1f, 2.2f));
        Bay(left, -7.27f, (Sitter + 7, 0.72f, 2.1f), (Sitter + 6, -0.75f, 2.1f), (Painting + 5, 0f, 3.65f), (Sitter + 2, 0.88f, 4.9f), (Painting + 3, 0f, 4.85f), (Sitter + 4, -0.84f, 4.9f));
        Bay(left, 7.27f, (Sitter + 8, -0.8f, 2.05f), (Sitter + 3, 0.6f, 2.15f), (Painting + 3, -0.8f, 3.25f), (Painting + 2, 0.98f, 4f), (Sitter + 1, -0.65f, 4.75f), (Painting + 4, 0.25f, 3.56f));

        foreach (float side in Sides)
            foreach (float end in Sides)
                Bay(Slant(side, end), SlantLong / 2f, side * end > 0f
                    ? new[] { (Sitter + 5, 0f, 2.35f), (Sitter + 9, -0.4f, 4.5f), (Painting + 4, 0.72f, 4.1f), (Painting + 3, 0.72f, 5.05f) }
                    : new[] { (Painting + 1, 0f, 1.8f), (Sitter + 7, -0.62f, 3.2f), (Sitter + 10, 0.64f, 3.2f), (Painting + 5, 0f, 4.65f) });
        foreach (float end in Sides) spots.Add(EndWall(end).Spot("Portrait gallery supper", 0f, 5.05f, 0.03f));

        foreach (float side in Sides)
            foreach (float z in new[] { -5.55f, 5.55f }) spots.Add(SideWall(side).Spot("Wall lamp", z, 2.45f, 0.21f));
        foreach (float z in new[] { -3.8f, 3.8f }) spots.Add(new RoomPlan.Spot("Portrait gallery bench", V(0f, 0.02f, z), 90f));
        spots.Add(new RoomPlan.Spot("Portrait gallery runner", V(0f, 0f, -10.3f)));
        spots.Add(new RoomPlan.Spot("Portrait gallery easel", V(-2.05f, 0f, 9.55f), 145f));
        spots.Add(new RoomPlan.Spot("Candle cluster", V(2.3f, 0f, 9.9f), 20f));
        spots.Add(new RoomPlan.Spot("Cobweb corner", V(-Half + 0.05f, 5.95f, -Waist + 0.3f)));
        spots.Add(new RoomPlan.Spot("Cobweb corner", V(Half - 0.05f, 5.95f, Waist - 0.3f), 180f));
        spots.Add(new RoomPlan.Spot("Cobweb strands", V(0.3f, 8.05f, 2.1f)));
        spots.Add(new RoomPlan.Spot("Cobweb strands", V(-0.7f, 7.8f, -5.55f), 60f));
        return spots;
    }

    // ---- The room

    public static GameObject Build()
    {
        Seed(9);
        var model = new Model("Portrait gallery");
        var floor = new Sculpt();
        Floor(floor, Flag, -End, End, 0.62f, z => (-HalfAt(z) - 0.12f, HalfAt(z) + 0.12f));
        // Below the corner of the runner that can be lifted: something was spilled, and scrubbed, and spilled again.
        Puddle(floor, Paint.Of("#33120f", 0.55f), V(0.92f, 0.006f, -10.05f), 0.2f, 0.8f);
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Wall cloth", null, Vector3.zero, Cloth());
        model.Part("Pillars", null, Vector3.zero, Pillars());
        model.Part("Vault", null, Vector3.zero, Vault());
        model.Part("Skylights", null, Vector3.zero, Skylights());
        return model.Save();
    }

    static IEnumerable<(WallFace f, float u0, float u1, bool hasDoor)> AllWalls()
    {
        yield return (SideWall(1f), -Waist, Waist, false);
        yield return (SideWall(-1f), -Waist, Waist, true);
        foreach (float end in Sides)
        {
            foreach (float side in Sides) yield return (Slant(side, end), 0f, SlantLong, false);
            yield return (EndWall(end), -EndHalf, EndHalf, true);
        }
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        void Band(Paint paint, WallFace f, float u0, float u1, float length, float v0, float v1, float d, float bevel)
        {
            int stones = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / length));
            for (int i = 0; i < stones; i++) Block(s, paint.Times(R(0.82f, 1.05f)), f, Mathf.Lerp(u0, u1, i / (float)stones) + 0.004f, Mathf.Lerp(u0, u1, (i + 1f) / stones) - 0.004f, v0, v1, 0f, d, bevel);
        }
        foreach ((WallFace f, float u0, float u1, bool hasDoor) in AllWalls())
        {
            Rect[] holes = hasDoor ? new[] { Hole(0f) } : new Rect[0];
            Wall(s, f, u0, u1, 0f, Dado - 0.1f, Grey, Joint, 0.36f, holes);
            Wall(s, f, u0, u1, Dado - 0.1f, SpringHigh + 0.25f, Grey, Joint, 0.5f, holes);
            if (hasDoor) Passage(s, f, 0f, Grey, Flag);
            // The foot of the wall and the moulding below the cloth, both open at the doors.
            foreach ((float a, float b) in hasDoor ? new[] { (u0, -1.62f), (1.62f, u1) } : new[] { (u0, u1) })
            {
                Band(Dim, f, a, b, 0.95f, 0f, 0.3f, 0.12f, 0.035f);
                Band(Pale, f, a, b, 0.95f, Dado - 0.1f, Dado, 0.1f, 0.03f);
                Band(Dim, f, a, b, 0.6f, Dado - 0.16f, Dado - 0.104f, 0.06f, 0.02f);
            }
            Band(Dim, f, u0, u1, 0.7f, SpringHigh - 0.12f, SpringHigh - 0.004f, 0.1f, 0.03f);
            Band(Pale, f, u0, u1, 1.1f, SpringHigh, SpringHigh + 0.13f, 0.2f, 0.04f);
        }
        foreach (float side in Sides)
            foreach (float end in Sides) Seam(s, Joint, V(side * EndHalf, 0f, end * End), V(side, 0f, end), SpringHigh + 0.4f);
        // Up into the vault.
        foreach (float end in Sides) Wall(s, EndWall(end), -EndHalf, EndHalf, SpringHigh + 0.25f, TopHigh + 0.1f, Grey, Joint, 0.5f);
        return s;
    }

    // Green damask between the pillars, once very dear. Here and there a strip has let go.
    static Sculpt Cloth()
    {
        var s = new Sculpt();
        void Panel(WallFace f, float u0, float u1, int torn)
        {
            const float lift = 0.028f, leaf = lift + 0.011f;
            bool isTurned = Vector3.Dot(Vector3.Cross(f.Right, f.Up), f.Out) < 0f;
            int strips = Mathf.Max(2, Mathf.RoundToInt((u1 - u0) / 0.72f));
            float wide = (u1 - u0) / strips;
            for (int i = 0; i < strips; i++)
            {
                float a = u0 + i * wide, b = a + wide, low = Dado, fade = R(0.85f, 1.12f);
                if (i == torn)
                {
                    // The lower end has come off and rolls away from the wall.
                    float slip = low = Dado + R(0.5f, 0.8f);
                    foreach (bool isBack in new[] { false, true })
                        HallFurniture.Soft(s, isBack ? Linen.Times(0.5f) : Damask, 10, 3, (r, c) =>
                        {
                            float turn = r * 4.2f, roll = isBack ? 0.09f : 0.086f;
                            return f.At(Mathf.Lerp(a + 0.012f, b - 0.012f, isBack == isTurned ? c : 1f - c), slip - roll * Mathf.Sin(turn), lift + 0.093f - roll * Mathf.Cos(turn));
                        }, (r, c) => 0.75f + 0.3f * r);
                }
                Flat(s, Damask.Times(fade), f, a + 0.003f, b - 0.003f, low, ClothTop, lift);
                // One pointed leaf above the other: the pattern of the house.
                float u = (a + b) / 2f;
                for (float v = Dado + 0.45f + i % 2 * 0.42f; v < ClothTop - 0.3f; v += 0.84f)
                {
                    if (v - 0.32f < low) continue;
                    foreach (float side in Sides)
                    {
                        Flat(s, DamaskLight.Times(fade), f.Out, f.At(u, v - 0.3f, leaf), f.At(u + side * 0.17f, v - 0.04f, leaf), f.At(u + side * 0.13f, v + 0.1f, leaf), f.At(u + side * 0.05f, v - 0.02f, leaf));
                        Flat(s, DamaskLight.Times(fade * 0.9f), f.Out, f.At(u + side * 0.02f, v + 0.02f, leaf), f.At(u + side * 0.075f, v + 0.14f, leaf), f.At(u, v + 0.32f, leaf));
                    }
                }
            }
            foreach (float v in new[] { Dado + 0.03f, ClothTop }) Block(s, GoldDark, f, u0, u1, v - 0.018f, v + 0.018f, lift, lift + 0.03f, 0.01f);
        }
        const float beside = 0.3f;
        for (int i = 1; i < Ribs.Length - 2; i++)
        {
            Panel(SideWall(1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 2 ? 0 : -1);
            if (i != 3) Panel(SideWall(-1f), Ribs[i] + beside, Ribs[i + 1] - beside, i == 4 ? 3 : -1);
        }
        foreach (float side in Sides)
            foreach (float end in Sides) Panel(Slant(side, end), beside, SlantLong - 0.22f, side < 0f && end < 0f ? 1 : -1);
        return s;
    }

    // Half round shafts of loose drums. On their heads the ribs of the vault begin.
    static Sculpt Pillars()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
            for (int i = 1; i < Ribs.Length - 1; i++)
            {
                Vector3 foot = V(side * (Half - 0.05f), 0f, Ribs[i]);
                Quaternion turn = Quaternion.Euler(0f, i == 1 || i == Ribs.Length - 2 ? side * Mathf.Sign(Ribs[i]) * -11f : 0f, 0f);
                s.Box(Dim, foot + V(0f, 0.17f, 0f), V(0.25f, 0.17f, 0.27f), 0.03f, turn, 1);
                s.Lathe(Pale.Times(0.85f), foot + Vector3.up * 0.34f, Vector3.up, 18, H(0.24f, 0f), H(0.25f, 0.05f), H(0.2f, 0.1f), H(0.2f, 0.13f), H(0.165f, 0.19f));
                const int drums = 8;
                for (int k = 0; k < drums; k++)
                {
                    float low = Mathf.Lerp(0.52f, 5.5f, k / (float)drums), high = Mathf.Lerp(0.52f, 5.5f, (k + 1f) / drums), r = Mathf.Lerp(0.17f, 0.15f, k / (float)drums);
                    s.Lathe(Pale.Times(R(0.82f, 1.05f)), foot + V(R(-0.006f, 0.006f), low, R(-0.006f, 0.006f)), Vector3.up, 18, H(r - 0.015f, 0f), H(r, 0.018f), H(r, high - low - 0.018f), H(r - 0.015f, high - low));
                }
                s.Lathe(Pale, foot + Vector3.up * 5.5f, Vector3.up, 18, H(0.14f, 0f), H(0.19f, 0.03f), H(0.19f, 0.07f), H(0.16f, 0.1f), H(0.2f, 0.26f), H(0.31f, 0.44f));
                s.Box(Dim, foot + V(0f, 6.02f, 0f), V(0.33f, 0.08f, 0.33f), 0.02f, turn, 1);
            }
        return s;
    }

    // From the spring to the top. The third piece is flat enough for a window.
    static readonly float[] Heights = { 0f, 0.12f, 0.28f, 0.58f, 0.74f, 0.88f, 1f }, Windows = { -7.27f, -3.82f, 3.82f, 7.27f };
    const int WindowPiece = 2;
    const float WindowHalf = 0.95f;

    static Vector3 OnVault(float side, int i, float z) => V(side * HalfAt(z) * (1f - Mathf.Pow(Heights[i], 1.9f)), Mathf.Lerp(SpringHigh, TopHigh, Heights[i]), z);

    static Sculpt Vault()
    {
        var s = new Sculpt();
        var cuts = new List<float> { -End - 0.02f, -10.2f, -Waist, 0f, Waist, 10.2f, End + 0.02f };
        foreach (float z in Windows) cuts.AddRange(new[] { z - WindowHalf, z + WindowHalf });
        cuts.Sort();
        for (int c = 0; c < cuts.Count - 1; c++)
            foreach (float side in Sides)
                for (int i = 0; i < Heights.Length - 1; i++)
                {
                    float middle = (cuts[c] + cuts[c + 1]) / 2f;
                    if (i == WindowPiece && Windows.Any(z => Mathf.Abs(z - middle) < 0.1f)) continue;
                    Flat(s, Ceiling, V(-side, -1f, 0f), OnVault(side, i, cuts[c]), OnVault(side, i, cuts[c + 1]), OnVault(side, i + 1, cuts[c + 1]), OnVault(side, i + 1, cuts[c]));
                }
        foreach (float rib in Ribs)
        {
            float z = Mathf.Clamp(rib, -End + 0.17f, End - 0.17f);
            var arch = new Arch(0f, HalfAt(z) - 0.08f, 0f, SpringHigh - 0.1f, TopHigh - 0.1f);
            Vector3[] path = arch.Curve(22).Select(p => V(p.x, p.y, z)).ToArray();
            Rib(s, Pale, path, i => (V(0f, SpringHigh - 1f, z) - path[i]).normalized, 0.17f, 0.15f);
            s.Lathe(Pale.Times(0.9f), V(0f, TopHigh - 0.42f, z), Vector3.up, 16, H(0f, 0f), H(0.07f, 0.02f), H(0.1f, 0.07f), H(0.16f, 0.1f), H(0.22f, 0.13f), H(0.22f, 0.3f));
        }
        // Along the top.
        Rib(s, Pale.Times(0.85f), Enumerable.Range(0, 41).Select(i => V(0f, TopHigh - 0.05f, Mathf.Lerp(-End, End, i / 40f))).ToArray(), i => Vector3.down, 0.1f, 0.09f);
        return s;
    }

    static Sculpt Skylights()
    {
        var s = new Sculpt();
        foreach (float middle in Windows)
            foreach (float side in Sides)
            {
                Vector3 low = OnVault(side, WindowPiece, middle), high = OnVault(side, WindowPiece + 1, middle), up = (high - low).normalized, inward = V(-side * up.y, -Mathf.Abs(up.x), 0f);
                var f = new WallFace(low, Vector3.forward, up, inward);
                float tall = (high - low).magnitude;
                const float deep = 0.3f;
                const int across = 5, rows = 4;
                float U(int c) => Mathf.Lerp(-WindowHalf, WindowHalf, c / (float)across);
                Flat(s, Dim, f.Up, f.At(-WindowHalf, 0f), f.At(WindowHalf, 0f), f.At(WindowHalf, 0f, -deep), f.At(-WindowHalf, 0f, -deep));
                Flat(s, Dim, -f.Up, f.At(-WindowHalf, tall), f.At(WindowHalf, tall), f.At(WindowHalf, tall, -deep), f.At(-WindowHalf, tall, -deep));
                foreach (float end in Sides) Flat(s, Dim, f.Right * -end, f.At(end * WindowHalf, 0f), f.At(end * WindowHalf, tall), f.At(end * WindowHalf, tall, -deep), f.At(end * WindowHalf, 0f, -deep));
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < across; c++) Flat(s, R(0f, 1f) < 0.16f ? Castle.Unlit : Moon.Times(R(0.5f, 1f)), f, U(c), U(c + 1), tall * r / rows, tall * (r + 1f) / rows, -deep + 0.02f);
                for (int c = 1; c < across; c++) s.Tube(Castle.Iron, 0.016f, 6, f.At(U(c), 0f, -deep + 0.03f), f.At(U(c), tall, -deep + 0.03f));
                for (int r = 1; r < rows; r++) s.Tube(Castle.Iron, 0.013f, 6, f.At(-WindowHalf, tall * r / rows, -deep + 0.05f), f.At(WindowHalf, tall * r / rows, -deep + 0.05f));
                // A stone edge around it.
                Quaternion turn = Quaternion.LookRotation(f.Out, f.Up);
                foreach (float v in new[] { -0.085f, tall + 0.085f }) s.Box(Pale.Times(R(0.85f, 1f)), f.At(0f, v, 0.01f), V(WindowHalf + 0.14f, 0.07f, 0.06f), 0.025f, turn, 1);
                foreach (float end in Sides) s.Box(Pale.Times(R(0.85f, 1f)), f.At(end * (WindowHalf + 0.085f), tall / 2f, 0.01f), V(0.07f, tall / 2f, 0.06f), 0.025f, turn, 1);
            }
        return s;
    }

    // ---- Things

    public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet() }).ToArray();

    static GameObject Carpet()
    {
        Seed(4);
        var model = new Model("Portrait gallery runner");
        Runner(model, null, Vector3.zero, 20.6f, 1.1f, 0f);
        return model.Save();
    }

    // ---- Frames

    enum Shape { Square, Oval, Pointed }

    // The inner edge of a frame, going round. Corners stay sharp, round parts get many points.
    static Vector2[] Outline(Shape shape, Vector2 half)
    {
        if (shape == Shape.Oval) return Enumerable.Range(0, 40).Select(i => H(Mathf.Cos(i * Mathf.PI / 20f) * half.x, Mathf.Sin(i * Mathf.PI / 20f) * half.y)).ToArray();
        if (shape == Shape.Square) return new[] { H(half.x, -half.y), H(half.x, half.y), H(-half.x, half.y), H(-half.x, -half.y) };
        Vector2[] top = new Arch(0f, half.x, -half.y, half.y * 0.25f, half.y).Curve(20);
        return new[] { H(half.x, -half.y) }.Concat(top.Reverse()).Concat(new[] { H(-half.x, -half.y) }).ToArray();
    }

    static Vector2 Side(Vector2[] loop, int i)
    {
        Vector2 along = loop[(i + 1) % loop.Length] - loop[i % loop.Length];
        return H(along.y, -along.x).normalized;
    }

    // Profile: x = outwards from the outline, y = forward, walked from the outer back to the inner back.
    static void Moulding(Sculpt s, Paint paint, Vector2[] loop, params Vector2[] profile)
    {
        int count = loop.Length;
        Vector2 Miter(int i)
        {
            Vector2 b = Side(loop, i), way = (Side(loop, i + count - 1) + b).normalized;
            return way * (1f / Mathf.Max(0.4f, Vector2.Dot(way, b)));
        }
        for (int k = 0; k < count; k++)
        {
            int next = (k + 1) % count;
            // Round where the outline is round.
            Vector2 flat = Side(loop, k), before = Side(loop, k + count - 1), after = Side(loop, k + 1);
            Vector2 a = Vector2.Dot(before, flat) > 0.8f ? (before + flat).normalized : flat, b = Vector2.Dot(after, flat) > 0.8f ? (after + flat).normalized : flat;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 step = profile[i + 1] - profile[i], slope = H(step.y, -step.x).normalized;
                int Corner(int at, Vector2 p, Vector2 way)
                {
                    Vector2 place = loop[at] + Miter(at) * p.x;
                    return s.Add(V(place.x, place.y, p.y), V(way.x * slope.x, way.y * slope.x, slope.y), paint);
                }
                int c0 = Corner(k, profile[i], a), c1 = Corner(next, profile[i], b), c2 = Corner(next, profile[i + 1], b), c3 = Corner(k, profile[i + 1], a);
                s.Triangle(c0, c1, c2);
                s.Triangle(c0, c2, c3);
            }
        }
    }

    static List<(Vector2 place, Vector2 way)> Around(Vector2[] loop, float away, float distance)
    {
        var places = new List<(Vector2, Vector2)>();
        for (int k = 0; k < loop.Length; k++)
        {
            Vector2 from = loop[k], to = loop[(k + 1) % loop.Length], way = Side(loop, k);
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / distance));
            for (int i = 0; i < count; i++) places.Add((Vector2.Lerp(from, to, (i + 0.5f) / count) + way * away, way));
        }
        return places;
    }

    static void Curl(Sculpt s, Paint paint, Vector3 center, float size, float turns, float side, float thick, float start)
    {
        var path = new Vector3[Mathf.RoundToInt(turns * 9f) + 1];
        for (int i = 0; i < path.Length; i++)
        {
            float t = i / (path.Length - 1f), angle = start * Mathf.Deg2Rad + t * turns * 2f * Mathf.PI, radius = size * (1f - 0.85f * t);
            path[i] = center + V(side * Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }
        s.Tube(paint, path, t => thick * (1f - 0.45f * t), 5);
    }

    // The painted ground: light behind the head, dark at the edges.
    static void Canvas(Sculpt s, Paint paint, Vector2[] loop, Vector2 bright)
    {
        const int rings = 4;
        const float z = 0.02f;
        // The corners themselves belong to the rim.
        var rim = new List<Vector2>();
        for (int k = 0; k < loop.Length; k++)
        {
            Vector2 from = loop[k], to = loop[(k + 1) % loop.Length];
            int count = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 0.12f));
            for (int i = 0; i < count; i++) rim.Add(Vector2.Lerp(from, to, i / (float)count) * 1.015f);
        }
        int first = s.Count;
        for (int r = 0; r <= rings; r++)
            foreach (Vector2 edge in rim)
            {
                Vector2 p = edge * (r / (float)rings);
                s.Add(V(p.x, p.y, z), Vector3.forward, paint.Times(Mathf.Lerp(1.3f, 0.2f, (p - bright).magnitude * 1.75f)));
            }
        for (int r = 0; r < rings; r++)
            for (int k = 0; k < rim.Count; k++)
            {
                int a = first + r * rim.Count + k, b = first + r * rim.Count + (k + 1) % rim.Count;
                s.Triangle(a, b, b + rim.Count);
                s.Triangle(a, b + rim.Count, a + rim.Count);
            }
    }

    // Carved in the style of the house: beads, curls, and on top a little tower with a hat.
    static void Frame(Sculpt s, Shape shape, Vector2 half, Paint paint, float wide, bool hasCrest)
    {
        Vector2[] loop = Outline(shape, half);
        Moulding(s, paint, loop, H(wide, 0f), H(wide, wide * 0.25f), H(wide * 0.9f, wide * 0.42f), H(wide * 0.72f, wide * 0.34f), H(wide * 0.62f, wide * 0.36f), H(wide * 0.4f, wide * 0.56f), H(wide * 0.27f, wide * 0.6f), H(wide * 0.2f, wide * 0.52f));
        Moulding(s, GoldDark, loop, H(wide * 0.2f, wide * 0.52f), H(wide * 0.1f, wide * 0.36f), H(0f, wide * 0.33f), H(-0.004f, 0.01f));
        foreach ((Vector2 place, Vector2 way) in Around(loop, wide * 0.8f, wide * 0.42f)) s.Lathe(paint.Times(1.1f), V(place.x, place.y, wide * 0.3f), Vector3.forward, 6, H(wide * 0.12f, 0f), H(wide * 0.09f, wide * 0.1f), H(0f, wide * 0.13f));

        void Leaf(Vector2 at, float degrees, float size)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, degrees);
            for (int i = -1; i <= 1; i++) s.Lathe(paint, V(at.x, at.y, wide * 0.36f), turn * V(i * 0.75f, 1f, 0.12f), 6, H(0.004f, 0f), H(size * 0.24f, size * 0.42f), H(size * 0.18f, size * 0.68f), H(0f, size * (i == 0 ? 1.15f : 0.95f)));
            s.Lathe(paint, V(at.x, at.y, wide * 0.36f), Vector3.forward, 8, H(size * 0.3f, 0f), H(size * 0.24f, size * 0.2f), H(0f, size * 0.28f));
        }
        float side = half.x + wide * 0.55f, up = half.y + wide * 0.55f;
        foreach (float x in Sides)
        {
            if (shape == Shape.Square)
                foreach (float y in Sides)
                {
                    Leaf(H(x * side, y * up), x * (y > 0f ? -45f : -135f), wide * 0.75f);
                    Curl(s, paint, V(x * (side - wide * 1.25f), y * up, wide * 0.42f), wide * 0.34f, 1.2f, x, wide * 0.1f, 0f);
                    Curl(s, paint, V(x * side, y * (up - wide * 1.25f), wide * 0.42f), wide * 0.34f, 1.2f, x, wide * 0.1f, y * 90f);
                }
            else
            {
                Leaf(H(x * side, shape == Shape.Oval ? 0f : -up), x * (shape == Shape.Oval ? -90f : -135f), wide * 0.7f);
                Curl(s, paint, V(x * wide * 0.8f, -up, wide * 0.45f), wide * 0.4f, 1.3f, x, wide * 0.12f, 180f);
            }
        }
        if (!hasCrest) return;
        Vector3 top = V(0f, half.y + wide * 0.8f, wide * 0.3f);
        foreach (float x in Sides) Curl(s, paint, top + V(x * wide * 0.72f, wide * 0.1f, 0.01f), wide * 0.42f, 1.4f, x, wide * 0.13f, 180f);
        s.Lathe(paint, top - Vector3.up * wide * 0.2f, Vector3.up, 12, H(wide * 0.26f, 0f), H(wide * 0.22f, wide * 0.08f), H(wide * 0.19f, wide * 0.5f), H(wide * 0.27f, wide * 0.62f));
        s.Lathe(GoldDark, top + Vector3.up * wide * 0.4f, Vector3.up, 12, H(wide * 0.38f, 0f), H(wide * 0.2f, wide * 0.24f), H(wide * 0.1f, wide * 0.52f), H(0f, wide * 0.95f));
        s.Prism(Ink, top + V(0f, -wide * 0.04f, wide * 0.17f), H(wide * 0.05f, wide * 0.05f), top + V(0f, wide * 0.26f, wide * 0.18f), H(wide * 0.02f, wide * 0.05f));
    }

    // Made in hand size and then blown up as a whole.
    static void Grow(Sculpt s, float size)
    {
        for (int i = 0; i < s.Points.Count; i++) s.Points[i] *= size;
    }

    // ---- The guests, from the first one to last summer

    struct Guest
    {
        public Volume Face;
        public Paint Skin;
        public Vector2[] Eyes;
        public float EyeSize, Pupil;
    }

    const float Cell = 0.0215f;

    // Flat behind, so that nothing comes out on the other side of the wall.
    static void Apply(Sculpt s, Volume shape, Paint paint, float cell = Cell) => shape.Cut(V(0f, 0f, 0.008f), Vector3.back).Skin(s, paint, cell);

    static Vector3[] On(Volume face, float lift, params Vector2[] spots) => spots.Select(p => face.Touch(V(p.x, p.y, 0.5f), Vector3.back) + Vector3.forward * lift).ToArray();

    // Eyebrows that go up in the middle: everybody saw something behind the painter.
    static void Brows(Sculpt s, Volume face, Paint hair, float middle, float inner, float outer, float height, float worry, float thick)
    {
        foreach (float side in Sides) s.Tube(hair, On(face, 0.002f, H(middle + side * inner, height + worry), H(middle + side * (inner + outer) / 2f, height + worry * 0.75f), H(middle + side * outer, height)), t => thick * (1f - 0.4f * t), 6);
    }

    static void Mouth(Sculpt s, Volume face, float x, float y, float half, float bend, float thick) =>
        s.Tube(Lips, On(face, 0f, H(x - half, y - bend), H(x - half * 0.4f, y + bend * 0.4f), H(x + half * 0.3f, y), H(x + half, y - bend * 0.7f)), t => thick, 6);

    // Oval in depth, or a hat would stick through the wall.
    static void Hat(Sculpt s, Paint paint, Vector3 foot, float tilt, params Vector2[] profile)
    {
        Quaternion turn = Quaternion.Euler(0f, 0f, tilt);
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 low = profile[i], high = profile[i + 1];
            HallFurniture.Soft(s, paint, 2, 25, (r, c) =>
            {
                Vector2 p = low + (high - low) * r;
                float angle = c * 2f * Mathf.PI, radius = Mathf.Max(p.x, 0.0002f);
                return foot + turn * V(Mathf.Cos(angle) * radius, p.y, Mathf.Sin(angle) * radius * 0.38f);
            }, (r, c) => 1f);
        }
    }

    static void Shoulders(Sculpt s, Paint coat, float half, float high) =>
        Apply(s, new Volume().Ball(V(0f, -0.43f, 0.02f), V(half, high, 0.055f)).Cut(V(0f, -0.425f, 0f), Vector3.down), coat, 0.034f);

    static void Pearls(Sculpt s, int count, float wide, float reach, Vector2 middle, Vector2 size)
    {
        for (int i = 0; i < count; i++)
        {
            float t = (i / (count - 1f) - 0.5f) * wide;
            s.Lathe(Ivory, V(middle.x + Mathf.Sin(t) * size.x, middle.y - Mathf.Cos(t) * size.y, 0.08f), Vector3.forward, 7, H(reach, -0.004f), H(reach * 0.9f, 0.005f), H(0f, 0.01f));
        }
    }

    static GameObject Portrait(int number, float size, Shape shape, string backdrop, Paint frame, float tilt, Func<Sculpt, Guest> sit)
    {
        var model = new Model(Sitter + number);
        var s = new Sculpt();
        Vector2 half = H(0.34f, 0.43f);
        Canvas(s, Paint.Of(backdrop, 0.3f), Outline(shape, half), H(0f, 0.08f));
        Frame(s, shape, half, frame, 0.13f, true);
        s.Box(GoldDark, V(0f, -half.y - 0.08f, 0.07f), V(0.1f, 0.026f, 0.02f), 0.008f, null, 1);

        Guest guest = sit(s);
        Vector3[] fronts = On(guest.Face, 0.004f, guest.Eyes);
        foreach (Vector3 front in fronts) guest.Face.CarveBall(front, V(guest.EyeSize * 1.25f, guest.EyeSize * 1.15f, 0.034f), 0.01f);
        Apply(s, guest.Face, guest.Skin);
        var pupils = new Sculpt();
        float wide = guest.EyeSize, black = wide * guest.Pupil;
        foreach (Vector3 floor in On(guest.Face, 0f, guest.Eyes))
        {
            s.Lathe(White, floor, Vector3.forward, 18, H(wide * 1.2f, 0.001f), H(wide * 0.95f, 0.009f), H(wide * 0.5f, 0.014f), H(0f, 0.015f));
            pupils.Lathe(Paint.Of("#4a5a3a", 0.8f), floor + V(0f, 0f, 0.0145f), Vector3.forward, 14, H(black * 1.7f, 0f), H(black * 1.5f, 0.004f), H(0f, 0.005f));
            pupils.Lathe(Ink, floor + V(0f, 0f, 0.019f), Vector3.forward, 12, H(black, 0f), H(black * 0.8f, 0.003f), H(0f, 0.004f));
        }
        Grow(s, size);
        Grow(pupils, size);
        Quaternion hang = Quaternion.Euler(0f, 0f, tilt);
        model.Part("Painting", null, Vector3.zero, s, hang);
        // Its local x and y are where it looks: up to 0.012 each way.
        model.Part("Eyes", null, Vector3.zero, pupils, hang);
        return model.Save();
    }

    static IEnumerable<GameObject> Sitters()
    {
        // A knight who kept his helmet on, just in case.
        yield return Portrait(1, 1.35f, Shape.Pointed, "#4a3a28", Gold, 0f, s =>
        {
            Paint steel = Paint.Of("#6d7078", 0.55f, 0.6f).With(Pattern.Metal, "#33343a", 6f);
            Shoulders(s, steel.Times(0.8f), 0.29f, 0.2f);
            foreach (float side in Sides)
            {
                s.Lathe(steel, V(side * 0.21f, -0.34f, 0.05f), Vector3.forward, 18, H(0.09f, 0f), H(0.085f, 0.025f), H(0.05f, 0.04f), H(0f, 0.045f));
                s.Lathe(Gold, V(side * 0.158f, 0.02f, 0.075f), Vector3.forward, 12, H(0.026f, 0f), H(0.022f, 0.018f), H(0f, 0.026f));
            }
            var face = new Volume().Ball(V(0f, 0f, 0.035f), V(0.12f, 0.15f, 0.05f)).Limb(V(0f, 0.01f, 0.08f), V(0f, -0.055f, 0.1f), 0.012f, 0.02f, 0.015f);
            Apply(s, new Volume().Ball(V(0f, 0.04f, 0.03f), V(0.17f, 0.21f, 0.075f)).Limb(V(0f, -0.26f, 0.03f), V(0f, -0.12f, 0.03f), 0.11f, 0.13f, 0.03f).CarveBall(V(0f, -0.005f, 0.11f), V(0.108f, 0.1f, 0.09f), 0.006f), steel);
            // The visor is up and does not dare to come down.
            for (int i = 0; i < 3; i++) s.Tube(steel.Times(1.15f - 0.15f * i), Enumerable.Range(0, 9).Select(k => V(Mathf.Cos(k * Mathf.PI / 8f) * 0.15f, 0.115f + 0.03f * i + Mathf.Sin(k * Mathf.PI / 8f) * 0.045f, 0.075f + 0.05f * Mathf.Sin(k * Mathf.PI / 8f))).ToArray(), t => 0.017f, 6);
            s.Tube(Velvet, new[] { V(0f, 0.24f, 0.06f), V(0.03f, 0.31f, 0.07f), V(0.1f, 0.33f, 0.07f), V(0.17f, 0.27f, 0.06f), V(0.19f, 0.2f, 0.05f) }, t => 0.034f * (1f - 0.75f * t), 8);
            Brows(s, face, Ink, 0f, 0.02f, 0.075f, 0.062f, 0.016f, 0.007f);
            Mouth(s, face, 0f, -0.092f, 0.022f, 0.006f, 0.006f);
            return new Guest { Face = face, Skin = Paint.Of("#b08d70", 0.25f), Eyes = new[] { H(-0.046f, 0.02f), H(0.046f, 0.02f) }, EyeSize = 0.03f, Pupil = 0.24f };
        });

        // A lady with the tallest hat of her century.
        yield return Portrait(2, 1.12f, Shape.Pointed, "#27403f", Gold, 2f, s =>
        {
            Paint gown = Paint.Of("#4d2140", 0.15f).With(Pattern.Cloth, "#250e1f", 3f);
            Shoulders(s, gown, 0.22f, 0.17f);
            var face = new Volume().Limb(V(0f, -0.33f, 0.03f), V(0f, -0.2f, 0.03f), 0.03f, 0.028f).Ball(V(0f, -0.06f, 0.035f), V(0.085f, 0.13f, 0.06f), 0.02f).Limb(V(0f, -0.03f, 0.09f), V(0.003f, -0.1f, 0.102f), 0.006f, 0.011f, 0.016f);
            Hat(s, gown.Times(1.25f), V(0f, 0.02f, 0.045f), 7f, H(0.108f, 0f), H(0.1f, 0.05f), H(0.012f, 0.33f), H(0f, 0.335f));
            Hat(s, Gold, V(0f, 0.015f, 0.047f), 7f, H(0.113f, 0f), H(0.115f, 0.03f), H(0.106f, 0.034f));
            // The veil has seen moths.
            HallFurniture.Soft(s, Linen, 14, 7, (r, c) => V(-0.045f - 0.16f * Mathf.Sin(r * 1.9f) - (1f - c) * 0.05f * r, 0.345f - 0.55f * r, 0.055f + 0.012f * Mathf.Sin(c * 9f + r * 4f)), (r, c) => 0.75f + 0.2f * Mathf.Sin(c * 9f + r * 4f));
            Mouth(s, face, 0f, -0.142f, 0.014f, 0.003f, 0.0055f);
            Pearls(s, 9, 2.2f, 0.009f, H(0f, -0.27f), H(0.06f, 0.035f));
            return new Guest { Face = face, Skin = Paint.Of("#cdbba2", 0.3f), Eyes = new[] { H(-0.035f, -0.032f), H(0.035f, -0.032f) }, EyeSize = 0.024f, Pupil = 0.26f };
        });

        // His collar arrived first.
        yield return Portrait(3, 1.22f, Shape.Square, "#3a2f1c", Gold, 0f, s =>
        {
            Paint hair = Paint.Of("#3b2015", 0.25f);
            Shoulders(s, Paint.Of("#17181f", 0.2f), 0.27f, 0.17f);
            foreach (float z in new[] { 0.06f, 0.085f })
                HallFurniture.Soft(s, Ivory, 4, 91, (r, c) =>
                {
                    float angle = c * 2f * Mathf.PI, radius = Mathf.Lerp(0.06f, 0.27f, r);
                    return V(Mathf.Cos(angle) * radius, -0.19f + Mathf.Sin(angle) * radius * 0.42f, z + r * 0.016f * Mathf.Cos(angle * 18f));
                }, (r, c) => 0.85f + 0.3f * r * Mathf.Cos(c * 36f * Mathf.PI));
            var face = new Volume().Limb(V(0f, -0.2f, 0.06f), V(0f, -0.1f, 0.06f), 0.05f, 0.06f).Ball(V(0f, 0.03f, 0.05f), V(0.095f, 0.15f, 0.065f), 0.03f).Limb(V(0f, 0.05f, 0.105f), V(0f, -0.045f, 0.13f), 0.008f, 0.015f, 0.016f);
            foreach (float side in Sides)
            {
                face.Ball(V(side * 0.1f, 0.01f, 0.045f), V(0.016f, 0.032f, 0.016f), 0.01f);
                s.Tube(hair, new[] { V(side * 0.003f, -0.062f, 0.13f), V(side * 0.035f, -0.075f, 0.13f), V(side * 0.075f, -0.05f, 0.115f) }, t => Mathf.Lerp(0.011f, 0.002f, t), 7);
            }
            Apply(s, new Volume().Limb(V(0f, -0.115f, 0.115f), V(0f, -0.2f, 0.12f), 0.026f, 0.006f), hair);
            Apply(s, new Volume().Ball(V(0f, 0.13f, 0.04f), V(0.11f, 0.085f, 0.065f)).CarveBall(V(0f, 0.04f, 0.12f), V(0.09f, 0.115f, 0.06f), 0.01f), hair);
            Brows(s, face, hair, 0f, 0.02f, 0.07f, 0.085f, 0.02f, 0.006f);
            Mouth(s, face, 0f, -0.088f, 0.018f, 0.004f, 0.006f);
            s.Lathe(Clean, V(-0.103f, -0.05f, 0.06f), Vector3.forward, 10, H(0.012f, 0f), H(0.01f, 0.01f), H(0f, 0.014f));
            return new Guest { Face = face, Skin = Paint.Of("#b8957a", 0.3f), Eyes = new[] { H(-0.042f, 0.048f), H(0.042f, 0.048f) }, EyeSize = 0.027f, Pupil = 0.24f };
        });

        // More wig than gentleman.
        yield return Portrait(4, 1.05f, Shape.Oval, "#40283a", Gold, -2f, s =>
        {
            Paint wig = Paint.Of("#b3aa98", 0.12f);
            Shoulders(s, Paint.Of("#7a4a1c", 0.2f).With(Pattern.Cloth, "#40260e", 3f), 0.22f, 0.17f);
            var hair = new Volume().Ball(V(0f, 0.17f, 0.02f), V(0.13f, 0.11f, 0.05f)).CarveBall(V(0f, 0f, 0.1f), V(0.075f, 0.12f, 0.07f), 0.01f);
            foreach (float side in Sides)
                for (int i = 0; i < 6; i++) hair.Ball(V(side * (0.125f + 0.022f * Mathf.Sin(i * 1.4f)), 0.18f - i * 0.082f, 0.045f), V(0.055f, 0.043f, 0.045f), 0.008f);
            Apply(s, hair, wig, 0.026f);
            for (int i = 0; i < 3; i++) s.Lathe(Ivory, V(0.01f * Mathf.Sin(i * 3f), -0.2f - i * 0.05f, 0.075f), V(0f, 0.25f, 1f), 14, H(0.055f - i * 0.006f, 0f), H(0.05f - i * 0.006f, 0.012f), H(0f, 0.016f));
            var face = new Volume().Limb(V(0f, -0.17f, 0.04f), V(0f, -0.07f, 0.04f), 0.035f, 0.035f).Ball(V(0f, 0.01f, 0.05f), V(0.07f, 0.095f, 0.05f), 0.02f).Ball(V(0f, -0.018f, 0.1f), V(0.014f, 0.013f, 0.018f), 0.012f);
            Brows(s, face, wig.Times(0.6f), 0f, 0.012f, 0.045f, 0.058f, 0.012f, 0.005f);
            Mouth(s, face, 0f, -0.052f, 0.012f, 0.003f, 0.006f);
            s.Lathe(Ink, On(face, 0f, H(0.034f, -0.035f))[0], Vector3.forward, 8, H(0.005f, 0f), H(0f, 0.004f));
            return new Guest { Face = face, Skin = Paint.Of("#c9a48c", 0.3f), Eyes = new[] { H(-0.027f, 0.022f), H(0.027f, 0.022f) }, EyeSize = 0.02f, Pupil = 0.27f };
        });

        // The admiral won every battle except this weekend.
        yield return Portrait(5, 1.5f, Shape.Square, "#23364a", Gold, 0f, s =>
        {
            Paint coat = Paint.Of("#18243f", 0.2f).With(Pattern.Cloth, "#0b1120", 3f), hair = Paint.Of("#8d8a86", 0.2f);
            Shoulders(s, coat, 0.3f, 0.18f);
            var face = new Volume().Limb(V(0f, -0.3f, 0.03f), V(0f, -0.14f, 0.04f), 0.06f, 0.065f).Ball(V(0f, 0f, 0.04f), V(0.11f, 0.135f, 0.065f), 0.03f).Ball(V(0f, -0.09f, 0.05f), V(0.09f, 0.06f, 0.055f), 0.04f).Limb(V(0f, 0.02f, 0.1f), V(0.004f, -0.045f, 0.125f), 0.011f, 0.022f, 0.015f);
            foreach (float side in Sides)
            {
                Apply(s, new Volume().Ball(V(side * 0.108f, 0f, 0.035f), V(0.028f, 0.075f, 0.04f)), hair);
                s.Lathe(Gold, V(side * 0.225f, -0.29f, 0.055f), V(0f, 1f, 0.3f), 16, H(0.06f, 0f), H(0.055f, 0.016f), H(0f, 0.022f));
                for (int i = 0; i < 7; i++) s.Tube(Gold, 0.0055f, 5, V(side * 0.225f + (i - 3) * 0.018f, -0.292f, 0.075f), V(side * 0.225f + (i - 3) * 0.02f, -0.345f, 0.08f));
                for (int i = 0; i < 3; i++) s.Lathe(Clean.Times(0.7f), V(side * 0.055f, -0.27f - i * 0.05f, 0.08f), Vector3.forward, 10, H(0.012f, -0.01f), H(0.01f, 0.008f), H(0f, 0.012f));
                // Both points of the hat hang a little.
                s.Tube(Gold, new[] { V(0f, 0.17f, 0.105f), V(side * 0.12f, 0.145f, 0.1f), V(side * 0.235f, 0.1f, 0.08f) }, t => 0.009f, 6);
            }
            Apply(s, new Volume().Ball(V(0f, 0.17f, 0.045f), V(0.15f, 0.1f, 0.055f)).Limb(V(-0.23f, 0.11f, 0.045f), V(0f, 0.16f, 0.05f), 0.022f, 0.06f, 0.03f).Limb(V(0.23f, 0.11f, 0.045f), V(0f, 0.16f, 0.05f), 0.022f, 0.06f, 0.03f).Cut(V(0f, 0.095f, 0f), Vector3.down), Ink.Times(1.5f), 0.026f);
            foreach ((float x, string color) in new[] { (0.12f, "#7a1720"), (0.16f, "#1d6a68"), (0.2f, "#a08030") })
            {
                s.Box(Paint.Of(color, 0.2f), V(x, -0.36f, 0.075f), V(0.011f, 0.018f, 0.01f), 0.003f, null, 1);
                s.Lathe(Clean, V(x, -0.392f, 0.066f), Vector3.forward, 10, H(0.015f, 0f), H(0.013f, 0.016f), H(0f, 0.02f));
            }
            Brows(s, face, hair, 0f, 0.022f, 0.08f, 0.06f, 0.018f, 0.009f);
            Mouth(s, face, 0f, -0.088f, 0.03f, 0.008f, 0.007f);
            // Sweat, or sea.
            foreach (Vector3 drop in On(face, 0f, H(0.082f, 0.035f), H(-0.088f, -0.02f))) s.Lathe(Paint.Of("#a9c4cf", 0.95f), drop, Vector3.up, 8, H(0f, -0.012f), H(0.007f, -0.004f), H(0.005f, 0.004f), H(0f, 0.016f));
            return new Guest { Face = face, Skin = Paint.Of("#9da583", 0.3f), Eyes = new[] { H(-0.05f, 0.022f), H(0.05f, 0.018f) }, EyeSize = 0.03f, Pupil = 0.22f };
        });

        // The widow and her dog. The dog saw it first.
        yield return Portrait(6, 1f, Shape.Oval, "#33333f", GoldDark, 3f, s =>
        {
            const float x = -0.03f;
            Paint black = Paint.Of("#15131a", 0.25f), fur = Paint.Of("#8a6a45", 0.15f);
            Shoulders(s, black, 0.21f, 0.2f);
            var face = new Volume().Limb(V(x, -0.25f, 0.03f), V(x, -0.1f, 0.03f), 0.035f, 0.035f).Ball(V(x, 0.05f, 0.04f), V(0.085f, 0.12f, 0.055f), 0.02f).Limb(V(x, 0.06f, 0.09f), V(x, 0.01f, 0.105f), 0.006f, 0.011f, 0.014f);
            Apply(s, new Volume().Ball(V(x, 0.1f, 0.03f), V(0.135f, 0.17f, 0.055f)).CarveBall(V(x, 0.03f, 0.1f), V(0.088f, 0.125f, 0.075f), 0.008f), black, 0.026f);
            s.Tube(Ivory, Enumerable.Range(0, 13).Select(k => V(x - Mathf.Cos(k * Mathf.PI / 12f) * 0.1f, 0.05f + Mathf.Sin(k * Mathf.PI / 12f) * 0.13f, 0.08f + 0.006f * (k % 2))).ToArray(), t => 0.011f, 6);
            Brows(s, face, Ink, x, 0.012f, 0.055f, 0.1f, 0.012f, 0.0035f);
            Mouth(s, face, x, -0.03f, 0.013f, 0.003f, 0.0055f);
            var dog = new Volume().Ball(V(0.11f, -0.2f, 0.07f), V(0.065f, 0.06f, 0.045f)).Ball(V(0.11f, -0.225f, 0.11f), V(0.03f, 0.024f, 0.022f), 0.015f).Ball(V(0.1f, -0.33f, 0.05f), V(0.075f, 0.09f, 0.045f), 0.03f);
            foreach (float side in Sides) dog.Limb(V(0.11f + side * 0.045f, -0.16f, 0.06f), V(0.11f + side * 0.085f, -0.09f, 0.05f), 0.02f, 0.007f, 0.01f);
            Apply(s, dog.Cut(V(0f, -0.385f, 0f), Vector3.down), fur);
            s.Lathe(Ink, V(0.11f, -0.216f, 0.128f), Vector3.forward, 10, H(0.011f, 0f), H(0.009f, 0.007f), H(0f, 0.01f));
            foreach (Vector3 eye in On(dog, -0.004f, H(0.084f, -0.185f), H(0.136f, -0.185f)))
            {
                s.Lathe(White, eye, Vector3.forward, 14, H(0.019f, 0f), H(0.015f, 0.008f), H(0f, 0.012f));
                s.Lathe(Ink, eye + Vector3.forward * 0.0115f, Vector3.forward, 10, H(0.0055f, 0f), H(0.004f, 0.003f), H(0f, 0.004f));
            }
            return new Guest { Face = face, Skin = Paint.Of("#c4b6a8", 0.3f), Eyes = new[] { H(x - 0.034f, 0.062f), H(x + 0.034f, 0.062f) }, EyeSize = 0.024f, Pupil = 0.24f };
        });

        // The strong man, who asked for a night light.
        yield return Portrait(7, 1.15f, Shape.Square, "#5a3a1e", Gold, 1.5f, s =>
        {
            Paint skin = Paint.Of("#c08a68", 0.3f), hair = Paint.Of("#1d1512", 0.45f), stripe = Paint.Of("#8a2a26", 0.15f);
            Shoulders(s, skin.Times(0.8f), 0.31f, 0.2f);
            // The stripes of his bathing suit.
            for (int i = 0; i < 4; i++) s.Box(i % 2 == 0 ? stripe : Ivory, V(0f, -0.395f + i * 0.026f, 0.066f), V(0.15f - i * 0.02f, 0.013f, 0.02f), 0.006f, null, 1);
            var face = new Volume().Limb(V(0f, -0.28f, 0.03f), V(0f, -0.13f, 0.04f), 0.085f, 0.075f).Ball(V(0f, 0.01f, 0.04f), V(0.105f, 0.135f, 0.065f), 0.03f).Ball(V(0f, -0.075f, 0.05f), V(0.09f, 0.055f, 0.055f), 0.03f).Ball(V(0f, 0f, 0.112f), V(0.021f, 0.02f, 0.022f), 0.014f);
            foreach (float side in Sides)
            {
                s.Tube(stripe, new[] { V(side * 0.1f, -0.33f, 0.083f), V(side * 0.12f, -0.27f, 0.07f), V(side * 0.125f, -0.23f, 0.045f) }, t => 0.017f, 7);
                face.Ball(V(side * 0.112f, 0f, 0.035f), V(0.02f, 0.032f, 0.016f), 0.01f);
                s.Tube(hair, new[] { V(side * 0.004f, -0.032f, 0.118f), V(side * 0.05f, -0.047f, 0.118f), V(side * 0.1f, -0.03f, 0.1f), V(side * 0.135f, 0.015f, 0.09f), V(side * 0.115f, 0.045f, 0.09f), V(side * 0.095f, 0.03f, 0.095f) }, t => Mathf.Lerp(0.017f, 0.004f, t), 8);
                Apply(s, new Volume().Ball(V(side * 0.05f, 0.135f, 0.05f), V(0.062f, 0.035f, 0.055f)), hair);
            }
            Brows(s, face, hair, 0f, 0.02f, 0.075f, 0.075f, 0.02f, 0.009f);
            Mouth(s, face, 0f, -0.078f, 0.016f, 0.004f, 0.006f);
            return new Guest { Face = face, Skin = skin, Eyes = new[] { H(-0.044f, 0.035f), H(0.044f, 0.035f) }, EyeSize = 0.028f, Pupil = 0.22f };
        });

        // She danced until four, and then somebody else danced.
        yield return Portrait(8, 1.02f, Shape.Pointed, "#1f3a44", Clean.Times(0.55f), -1.5f, s =>
        {
            Paint skin = Paint.Of("#d2b69e", 0.3f), hair = Paint.Of("#1a1110", 0.6f), dress = Paint.Of("#2d6a62", 0.35f, 0.3f), felt = Paint.Of("#7d2b35", 0.12f).With(Pattern.Cloth, "#3d1219", 3f);
            Shoulders(s, skin.Times(0.8f), 0.2f, 0.14f);
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 13; i++) s.Lathe(dress.Times(row % 2 == 0 ? 1f : 0.7f), V((i - 6 + row % 2 * 0.5f) * 0.026f, -0.345f - row * 0.022f, 0.066f), V(0f, -0.4f, 1f), 6, H(0.014f, 0f), H(0.011f, 0.008f), H(0f, 0.01f));
            var face = new Volume().Limb(V(0f, -0.3f, 0.03f), V(0f, -0.13f, 0.035f), 0.028f, 0.028f).Ball(V(0f, -0.01f, 0.04f), V(0.082f, 0.12f, 0.058f), 0.02f).Limb(V(0f, 0f, 0.09f), V(0f, -0.045f, 0.103f), 0.005f, 0.01f, 0.014f);
            foreach (float side in Sides) Apply(s, new Volume().Ball(V(side * 0.082f, 0f, 0.045f), V(0.026f, 0.085f, 0.045f)).Ball(V(side * 0.062f, -0.055f, 0.08f), V(0.026f, 0.016f, 0.018f), 0.012f), hair);
            Hat(s, felt, V(0f, 0.055f, 0.045f), -5f, H(0.15f, -0.012f), H(0.115f, 0.012f), H(0.108f, 0.07f), H(0.085f, 0.125f), H(0.045f, 0.155f), H(0f, 0.162f));
            Hat(s, Ivory, V(0f, 0.068f, 0.047f), -5f, H(0.118f, 0f), H(0.115f, 0.026f), H(0.108f, 0.028f));
            for (int i = 0; i < 8; i++) s.Tube(Ivory, new[] { V(0.1f, 0.09f, 0.08f), V(0.14f + 0.01f * i, 0.14f + 0.012f * i, 0.075f), V(0.13f + 0.022f * i, 0.23f - 0.012f * i, 0.07f) }, t => 0.005f * (1f - t) + 0.001f, 4);
            s.Tube(Lips.Times(1.6f), On(face, 0.001f, H(-0.015f, -0.082f), H(0f, -0.077f), H(0.015f, -0.082f)), t => 0.004f + 0.005f * Mathf.Sin(t * Mathf.PI), 6);
            Pearls(s, 19, 2.7f, 0.008f, H(0f, -0.2f), H(0.072f, 0.12f));
            Brows(s, face, Ink, 0f, 0.016f, 0.06f, 0.038f, 0.014f, 0.003f);
            return new Guest { Face = face, Skin = skin, Eyes = new[] { H(-0.036f, 0.004f), H(0.036f, 0.004f) }, EyeSize = 0.026f, Pupil = 0.24f };
        });

        // Came for the photographs. The last ones are not his.
        yield return Portrait(9, 1.3f, Shape.Square, "#5a4a26", Gold, -1f, s =>
        {
            Paint hair = Paint.Of("#4a2a15", 0.15f), shirt = Paint.Of("#b0561f", 0.12f).With(Pattern.Flowers, "#e0c070", 26f), steel = Paint.Of("#8a8a8e", 0.6f, 0.6f);
            Shoulders(s, shirt, 0.27f, 0.18f);
            var curls = new Volume().Ball(V(0f, 0.13f, 0.03f), V(0.17f, 0.15f, 0.06f));
            for (int i = 0; i < 9; i++) curls.Ball(V(Mathf.Cos(i * Mathf.PI / 8f) * 0.165f, 0.09f + Mathf.Sin(i * Mathf.PI / 8f) * 0.16f, 0.045f), V(0.05f, 0.05f, 0.045f), 0.012f);
            Apply(s, curls.CarveBall(V(0f, 0f, 0.1f), V(0.1f, 0.135f, 0.075f), 0.01f), hair, 0.028f);
            var face = new Volume().Limb(V(0f, -0.28f, 0.03f), V(0f, -0.13f, 0.035f), 0.045f, 0.045f).Ball(V(0f, 0f, 0.045f), V(0.095f, 0.135f, 0.06f), 0.03f).Limb(V(0f, 0.01f, 0.098f), V(0f, -0.035f, 0.118f), 0.009f, 0.018f, 0.014f);
            foreach (float side in Sides)
            {
                Apply(s, new Volume().Limb(V(side * 0.088f, 0.02f, 0.055f), V(side * 0.075f, -0.075f, 0.065f), 0.016f, 0.024f), hair);
                s.Prism(shirt.Times(1.2f), V(side * 0.05f, -0.31f, 0.075f), H(0.012f, 0.012f), V(side * 0.075f, -0.235f, 0.06f), H(0.05f, 0.014f), Quaternion.identity);
                // Large glasses, so that he could see it coming.
                s.Tube(Paint.Of("#6b4a1c", 0.7f), Enumerable.Range(0, 17).Select(k => V(side * 0.047f + Mathf.Cos(k * Mathf.PI / 8f) * 0.042f, 0.012f + Mathf.Sin(k * Mathf.PI / 8f) * 0.038f, 0.118f)).ToArray(), t => 0.0055f, 6);
                s.Tube(Ink, new[] { V(side * 0.075f, -0.24f, 0.075f), V(side * 0.07f, -0.3f, 0.09f), V(side * 0.055f, -0.335f, 0.1f) }, t => 0.006f, 6);
            }
            s.Tube(hair, On(face, 0.003f, H(-0.045f, -0.075f), H(-0.02f, -0.06f), H(0.02f, -0.06f), H(0.045f, -0.075f)), t => 0.011f, 7);
            Mouth(s, face, 0f, -0.086f, 0.02f, 0.004f, 0.006f);
            Brows(s, face, hair, 0f, 0.02f, 0.078f, 0.066f, 0.016f, 0.006f);
            // The camera.
            s.Box(Ink, V(0f, -0.36f, 0.1f), V(0.07f, 0.042f, 0.025f), 0.008f, null, 2);
            s.Box(steel, V(0f, -0.312f, 0.1f), V(0.03f, 0.012f, 0.02f), 0.005f, null, 1);
            s.Lathe(steel, V(0f, -0.362f, 0.12f), Vector3.forward, 20, H(0.032f, 0f), H(0.032f, 0.025f), H(0.026f, 0.03f), H(0.024f, 0.02f), H(0f, 0.021f));
            return new Guest { Face = face, Skin = Paint.Of("#c48d66", 0.3f), Eyes = new[] { H(-0.045f, 0.012f), H(0.045f, 0.012f) }, EyeSize = 0.027f, Pupil = 0.23f };
        });

        // Last summer. Three stars: "a bit much portraits".
        yield return Portrait(10, 1.08f, Shape.Square, "#39404a", Clean.Times(0.7f), 0f, s =>
        {
            Paint hood = Paint.Of("#5c6673", 0.1f).With(Pattern.Cloth, "#363d47", 3f), cap = Paint.Of("#9a2f2a", 0.2f), beard = Paint.Of("#5a3820", 0.15f), plastic = Paint.Of("#c8c8c8", 0.6f);
            Shoulders(s, hood, 0.27f, 0.18f);
            Apply(s, new Volume().Limb(V(-0.1f, -0.23f, 0.045f), V(0f, -0.27f, 0.07f), 0.036f, 0.032f).Limb(V(0.1f, -0.23f, 0.045f), V(0f, -0.27f, 0.07f), 0.036f, 0.032f), hood.Times(0.8f));
            var face = new Volume().Limb(V(0f, -0.25f, 0.03f), V(0f, -0.12f, 0.035f), 0.05f, 0.05f).Ball(V(0f, 0f, 0.045f), V(0.1f, 0.13f, 0.062f), 0.03f).Limb(V(0f, 0.015f, 0.1f), V(0f, -0.03f, 0.12f), 0.008f, 0.016f, 0.014f);
            Apply(s, new Volume().Ball(V(0f, -0.085f, 0.055f), V(0.096f, 0.075f, 0.062f)).CarveBall(V(0f, 0f, 0.13f), V(0.075f, 0.065f, 0.06f), 0.012f), beard);
            // The cap is on back to front, with its strap over the forehead.
            Hat(s, cap, V(0f, 0.065f, 0.045f), 4f, H(0.112f, 0f), H(0.114f, 0.045f), H(0.095f, 0.095f), H(0.055f, 0.125f), H(0f, 0.133f));
            s.Tube(cap.Times(0.6f), Enumerable.Range(0, 9).Select(k => V(-0.045f + k * 0.01125f, 0.075f + 0.024f * Mathf.Sin(k * Mathf.PI / 8f), 0.093f + 0.004f * Mathf.Sin(k * Mathf.PI / 8f))).ToArray(), t => 0.006f, 6);
            s.Lathe(cap.Times(0.7f), V(-0.01f, 0.195f, 0.045f), Vector3.up, 10, H(0.012f, 0f), H(0.01f, 0.007f), H(0f, 0.01f));
            foreach (float side in Sides)
            {
                s.Tube(plastic, new[] { V(side * 0.035f, -0.27f, 0.1f), V(side * 0.042f, -0.33f, 0.1f), V(side * 0.038f, -0.37f, 0.1f) }, t => 0.0055f, 6);
                s.Lathe(plastic, V(side * 0.105f, 0f, 0.065f), V(side, 0f, 0.25f), 16, H(0.04f, -0.02f), H(0.042f, 0.008f), H(0.034f, 0.018f), H(0f, 0.02f));
                s.Tube(plastic, new[] { V(side * 0.112f, 0.035f, 0.06f), V(side * 0.128f, 0.12f, 0.05f), V(side * 0.09f, 0.2f, 0.045f), V(0f, 0.225f, 0.045f) }, t => 0.0085f, 7);
            }
            // His mouth is open. It is the only one that is.
            s.Lathe(Ink, On(face, 0.004f, H(0f, -0.078f))[0], Vector3.forward, 14, H(0.017f, 0f), H(0.013f, 0.004f), H(0f, 0.005f));
            Brows(s, face, beard, 0f, 0.02f, 0.072f, 0.05f, 0.014f, 0.007f);
            return new Guest { Face = face, Skin = Paint.Of("#c99b80", 0.3f), Eyes = new[] { H(-0.043f, 0.018f), H(0.043f, 0.018f) }, EyeSize = 0.029f, Pupil = 0.2f };
        });
    }

    // ---- Paintings without a face, cut out of flat paint in layers

    static void Cut(Sculpt s, string color, int layer, params Vector2[] shape) => Flat(s, Paint.Of(color, 0.3f), Vector3.forward, shape.Select(p => V(p.x, p.y, 0.02f + layer * 0.0105f)).ToArray());
    static void Disc(Sculpt s, string color, int layer, Vector2 at, float size, float flat = 1f) => Cut(s, color, layer, Enumerable.Range(0, 24).Select(i => at + H(Mathf.Cos(i * Mathf.PI / 12f) * size, Mathf.Sin(i * Mathf.PI / 12f) * size * flat)).ToArray());
    static void Bar(Sculpt s, string color, int layer, float x0, float x1, float y0, float y1, float narrow = 0f) => Cut(s, color, layer, H(x0, y0), H(x1, y0), H(x1 - narrow, y1), H(x0 + narrow, y1));

    static GameObject Scene(string name, Shape shape, Vector2 half, float wide, float tilt, string ground, Paint frame, Action<Sculpt> paint)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Canvas(s, Paint.Of(ground, 0.3f), Outline(shape, half), H(0f, 0f));
        Frame(s, shape, half, frame, wide, false);
        paint(s);
        model.Part("Painting", null, Vector3.zero, s, Quaternion.Euler(0f, 0f, tilt));
        return model.Save();
    }

    static IEnumerable<GameObject> Paintings()
    {
        // The house itself, on a better evening.
        yield return Scene(Painting + 1, Shape.Square, H(0.52f, 0.3f), 0.1f, 1f, "#2b3a5e", Gold, s =>
        {
            Disc(s, "#c9c08a", 1, H(0.32f, 0.16f), 0.07f);
            Cut(s, "#1c2438", 2, H(-0.515f, -0.295f), H(0.515f, -0.295f), H(0.515f, -0.12f), H(0.2f, -0.05f), H(-0.3f, -0.08f), H(-0.515f, -0.16f));
            Bar(s, "#3f394a", 3, -0.32f, 0.2f, -0.17f, -0.03f);
            foreach ((float x, float w, float h) in new[] { (-0.28f, 0.05f, 0.08f), (-0.1f, 0.07f, 0.13f), (0.05f, 0.05f, 0.05f), (0.16f, 0.035f, 0.1f) })
            {
                Bar(s, "#5a5366", 4, x - w, x + w, -0.16f, h, 0.012f);
                Cut(s, "#234040", 5, H(x - w * 1.5f, h - 0.01f), H(x + w * 1.5f, h - 0.01f), H(x + 0.012f, h + w * 2f));
                Bar(s, "#e08a2c", 5, x - 0.01f, x + 0.01f, h - 0.07f, h - 0.035f);
            }
            for (int i = 0; i < 5; i++) Bar(s, "#e08a2c", 5, -0.25f + i * 0.095f, -0.232f + i * 0.095f, -0.11f, -0.07f);
            Cut(s, "#77705c", 3, H(0.02f, -0.295f), H(0.14f, -0.295f), H(-0.03f, -0.18f), H(-0.06f, -0.18f));
        });
        // A corridor of this house, and who waits at the end.
        yield return Scene(Painting + 2, Shape.Pointed, H(0.25f, 0.46f), 0.09f, -1.5f, "#5b5160", GoldDark, s =>
        {
            string[] deeper = { "#4c4452", "#3b3542", "#2b2631", "#1b1820", "#0d0b10" };
            for (int i = 0; i < deeper.Length; i++)
            {
                float k = 0.84f - i * 0.15f;
                Cut(s, deeper[i], i + 1, Outline(Shape.Pointed, H(0.25f * k, 0.46f * k)).Select(p => p + H(0f, -0.0165f * i)).ToArray());
            }
            Cut(s, "#6b1822", 6, H(-0.13f, -0.3f), H(0.13f, -0.3f), H(0.02f, -0.12f), H(-0.02f, -0.12f));
            Bar(s, "#26222c", 6, -0.018f, 0.018f, -0.115f, -0.03f, 0.006f);
            Disc(s, "#c9a92e", 6, H(0f, -0.012f), 0.016f);
        });
        // One candle.
        yield return Scene(Painting + 3, Shape.Oval, H(0.19f, 0.25f), 0.075f, 4f, "#4a3420", Gold, s =>
        {
            Disc(s, "#6d4a24", 1, H(0f, 0.07f), 0.13f);
            Disc(s, "#8a6f38", 2, H(0f, -0.16f), 0.1f, 0.3f);
            Bar(s, "#c9bfa3", 3, -0.024f, 0.024f, -0.16f, 0.03f, 0.003f);
            Cut(s, "#ff9a2e", 3, H(-0.017f, 0.06f), H(0f, 0.035f), H(0.017f, 0.06f), H(0f, 0.125f));
        });
        // An empty chair, still warm.
        yield return Scene(Painting + 4, Shape.Square, H(0.22f, 0.28f), 0.08f, -2.5f, "#5a4038", GoldDark, s =>
        {
            Bar(s, "#33241f", 1, -0.218f, 0.218f, -0.278f, -0.13f);
            Disc(s, "#1d1412", 2, H(0.02f, -0.225f), 0.05f, 0.3f);
            Cut(s, "#7d2530", 2, H(-0.085f, -0.07f), H(0.085f, -0.07f), H(0.075f, 0.13f), H(0f, 0.2f), H(-0.075f, 0.13f));
            foreach (float side in Sides) Bar(s, "#1a120e", 2, side * 0.085f - 0.011f, side * 0.085f + 0.011f, -0.225f, -0.1f);
            Cut(s, "#92303a", 3, H(-0.1f, -0.11f), H(0.1f, -0.11f), H(0.085f, -0.05f), H(-0.085f, -0.05f));
        });
        // A sea, a boat, and something larger below it.
        yield return Scene(Painting + 5, Shape.Square, H(0.7f, 0.28f), 0.1f, 0.8f, "#4f6470", Gold, s =>
        {
            Bar(s, "#1f3a44", 1, -0.695f, 0.695f, -0.275f, 0f);
            foreach (float x in new[] { -0.55f, -0.2f, 0.32f }) Cut(s, "#1f3a44", 1, H(x - 0.14f, 0f), H(x + 0.14f, 0f), H(x + 0.03f, 0.03f));
            Cut(s, "#0f2028", 2, H(-0.38f, -0.24f), H(0.33f, -0.24f), H(0.44f, -0.17f), H(0.2f, -0.09f), H(-0.15f, -0.085f), H(-0.42f, -0.15f));
            Disc(s, "#c9b25a", 3, H(0.25f, -0.155f), 0.018f);
            Cut(s, "#3a2417", 2, H(-0.02f, -0.02f), H(0.09f, -0.02f), H(0.12f, 0.03f), H(-0.05f, 0.03f));
            Bar(s, "#3a2417", 3, 0.03f, 0.037f, 0.03f, 0.17f);
            Cut(s, "#c9bfa3", 2, H(0.042f, 0.045f), H(0.115f, 0.045f), H(0.042f, 0.165f));
        });
    }

    // Above both doors: everybody at one long table. One place is free.
    static GameObject Supper() => Scene("Portrait gallery supper", Shape.Square, H(1.45f, 0.5f), 0.17f, 0f, "#3a2f33", Gold, s =>
    {
        Bar(s, "#241d22", 1, -1.44f, 1.44f, -0.49f, 0.02f);
        for (int i = 0; i < 11; i++)
        {
            float x = (i - 5) * 0.24f, high = 0.12f + 0.05f * Mathf.Sin(i * 2.3f);
            // Tall backs of chairs behind everybody.
            Cut(s, "#5a2028", 2, H(x - 0.075f, -0.15f), H(x + 0.075f, -0.15f), H(x + 0.068f, 0.24f), H(x, 0.33f), H(x - 0.068f, 0.24f));
            if (i == 7) continue;
            bool isHost = i == 5;
            Bar(s, "#17151b", 3, x - 0.07f, x + 0.07f, -0.15f, high - 0.03f, 0.03f);
            Disc(s, isHost ? "#c9a92e" : "#8c7a6c", 4, H(x, high + 0.02f), isHost ? 0.055f : 0.045f, 1.2f);
            foreach (float side in Sides) Disc(s, "#efe6c4", 5, H(x + side * 0.017f, high + 0.032f), 0.0095f);
            if (isHost) Bar(s, "#efe6c4", 5, x - 0.03f, x + 0.03f, high - 0.012f, high + 0.002f);
        }
        Bar(s, "#6e1420", 5, -1.36f, 1.36f, -0.4f, -0.14f, 0.05f);
        Bar(s, "#8f2430", 6, -1.32f, 1.32f, -0.19f, -0.135f, 0.012f);
        for (int i = 0; i < 11; i++) Disc(s, "#cfc6b0", 7, H((i - 5) * 0.24f, -0.165f), 0.05f, 0.3f);
        foreach (float x in new[] { -0.84f, -0.36f, 0.36f, 0.84f })
        {
            Bar(s, "#cfc6b0", 7, x - 0.01f, x + 0.01f, -0.16f, -0.03f);
            Cut(s, "#ff9a2e", 7, H(x - 0.012f, -0.012f), H(x, -0.026f), H(x + 0.012f, -0.012f), H(x, 0.035f));
        }
    });

    // ---- The one that is still free

    // Stands almost on the floor, so that who stands before it fills it.
    static GameObject EmptyFrame()
    {
        const float low = 0.42f, high = 2.62f, middle = (low + high) / 2f;
        var model = new Model("Portrait gallery empty frame");
        var s = new Sculpt();
        Vector2 half = H(0.56f, (high - low) / 2f);
        Vector2[] loop = Outline(Shape.Pointed, half);
        Canvas(s, Paint.Of("#241d1a", 0.12f), loop, H(0f, 0.1f));
        Frame(s, Shape.Pointed, half, Gold, 0.2f, true);
        // Where the last canvas was cut out, a few threads are left.
        List<(Vector2 place, Vector2 way)> edge = Around(loop, -0.004f, 0.13f);
        for (int i = 0; i < edge.Count; i++)
        {
            Vector3 from = V(edge[i].place.x, edge[i].place.y, 0.034f);
            s.Tube(Linen, 0.0022f, 4, from, from - V(edge[i].way.x, edge[i].way.y, 0f) * (0.03f + 0.025f * Mathf.Abs(Mathf.Sin(i * 2.3f))) + V(0f, -0.012f, 0.004f));
        }
        // Somebody already took the measures of the two of you, in chalk.
        foreach ((float height, int strokes) in new[] { (1.9f, 1), (1.55f, 2) })
        {
            float y = height - middle;
            s.Beam(Chalk, V(0.2f, y, 0.0335f), V(0.44f, y + 0.004f, 0.0335f), 0.004f, 0.002f);
            for (int i = 0; i < strokes; i++) s.Beam(Chalk, V(0.24f + i * 0.03f, y + 0.02f, 0.0335f), V(0.245f + i * 0.03f, y + 0.075f, 0.0335f), 0.004f, 0.002f);
        }
        model.Part("Frame", null, V(0f, middle, 0f), s);

        // The only thing in the room without dust. The game writes the name on it.
        var plate = new Sculpt();
        plate.Box(Clean, Vector3.zero, V(0.19f, 0.052f, 0.012f), 0.008f, null, 2);
        foreach (float side in Sides) plate.Lathe(Castle.Iron, V(side * 0.165f, 0f, 0.011f), Vector3.forward, 8, H(0.011f, 0f), H(0.009f, 0.006f), H(0f, 0.009f));
        model.Part("Name plate", null, V(0f, 0.265f, 0.13f), plate, Quaternion.Euler(-14f, 0f, 0f));

        var lamp = new Sculpt();
        lamp.Tube(GoldDark, new[] { V(0f, 0f, 0f), V(0f, 0.12f, 0.08f), V(0f, 0.16f, 0.22f), V(0f, 0.11f, 0.34f) }, t => 0.013f, 8);
        lamp.Lathe(GoldDark, V(0f, 0f, -0.01f), Vector3.forward, 14, H(0.045f, 0f), H(0.04f, 0.02f), H(0f, 0.03f));
        lamp.Lathe(GoldDark, V(-0.24f, 0.09f, 0.35f), Vector3.right, 14, H(0f, 0f), H(0.045f, 0.004f), H(0.05f, 0.02f), H(0.05f, 0.46f), H(0.045f, 0.476f), H(0f, 0.48f));
        lamp.Box(Paint.Of("#ffb35c", 0.3f, 0f, 2.6f), V(0f, 0.052f, 0.335f), V(0.21f, 0.014f, 0.022f), 0.01f, null, 1);
        model.Part("Lamp", null, V(0f, high + 0.56f, 0.02f), lamp);
        return model.Save();
    }

    // Stone feet, and a cushion that has known better guests. The long side looks along +z.
    static GameObject Bench()
    {
        var model = new Model("Portrait gallery bench");
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Box(Dim, V(side * 0.68f, 0.04f, 0f), V(0.13f, 0.04f, 0.25f), 0.018f, null, 2);
            s.Prism(Pale.Times(0.9f), V(side * 0.68f, 0.07f, 0f), H(0.08f, 0.2f), V(side * 0.68f, 0.33f, 0f), H(0.1f, 0.24f));
            foreach (float z in Sides) Curl(s, Pale.Times(0.8f), V(side * 0.68f, 0.24f, z * 0.235f), 0.06f, 1.3f, side, 0.02f, 90f);
        }
        s.Box(Pale, V(0f, 0.355f, 0f), V(0.92f, 0.035f, 0.27f), 0.022f, null, 2);
        s.Box(GoldDark, V(0f, 0.395f, 0f), V(0.87f, 0.01f, 0.24f), 0.005f, null, 1);
        // Somebody large used to sit right of the middle.
        float Sat(float x) => Mathf.Exp(-Mathf.Pow((x - 0.35f) / 0.2f, 2f));
        float Puff(float r) => Mathf.Pow(Mathf.Abs(Mathf.Sin(r * 6f * Mathf.PI)), 0.4f);
        HallFurniture.Soft(s, Velvet, 41, 13, (r, c) =>
        {
            float x = Mathf.Clamp(r, 0f, 1f) * 2f - 1f, z = 1f - Mathf.Clamp(c, 0f, 1f) * 2f, flat = (1f - Mathf.Pow(x, 8f)) * (1f - Mathf.Pow(z, 6f));
            return V(x * 0.86f, 0.402f + flat * (0.045f + 0.03f * Puff(r) - 0.03f * Sat(x)), z * 0.235f);
        }, (r, c) => 0.6f + 0.5f * Puff(r) + 0.35f * Sat(r * 2f - 1f));
        for (int i = 0; i <= 24; i++)
            foreach (float z in Sides) s.Lathe(Gold, V(Mathf.Lerp(-0.85f, 0.85f, i / 24f), 0.397f, z * 0.238f), V(0f, 0f, z), 6, H(0.012f, 0f), H(0.009f, 0.007f), H(0f, 0.01f));
        model.Part("Bench", null, Vector3.zero, s);
        return model.Save();
    }

    // The next one, not finished yet: one tall, one wide, and a line between them. The sheet can be pulled off.
    static GameObject Easel()
    {
        var model = new Model("Portrait gallery easel");
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(-9f, 0f, 0f);
        Vector3 At(float x, float y, float z) => V(0f, 0.62f, 0.12f) + lean * V(x, y, z);
        foreach (float side in Sides) s.Beam(Oak, V(side * 0.42f, 0f, 0.2f), At(side * 0.07f, 1.35f, -0.03f), 0.026f, 0.018f);
        s.Beam(Oak, V(0f, 0f, -0.5f), At(0f, 1.3f, -0.05f), 0.024f, 0.018f);
        s.Box(Oak, At(0f, -0.03f, 0.02f), V(0.44f, 0.022f, 0.06f), 0.008f, lean, 1);
        s.Box(Oak, At(0f, 0.55f, -0.035f), V(0.24f, 0.022f, 0.014f), 0.006f, lean, 1);
        s.Box(Linen.Times(1.1f), At(0f, 0.42f, 0.015f), V(0.4f, 0.42f, 0.018f), 0.006f, lean, 1);
        // In charcoal, still without faces.
        void Line(float thick, params Vector2[] path) => s.Tube(Ink, path.Select(p => At(p.x, p.y, 0.035f)).ToArray(), t => thick * (0.7f + 0.3f * Mathf.Sin(t * 9f)), 5);
        Vector2[] Loop(float x, float y, float w, float h) => Enumerable.Range(0, 17).Select(i => H(x + Mathf.Cos(i * Mathf.PI / 8f) * w, y + Mathf.Sin(i * Mathf.PI / 8f) * h)).ToArray();
        Line(0.004f, Loop(-0.17f, 0.67f, 0.055f, 0.075f));
        Line(0.004f, H(-0.19f, 0.6f), H(-0.25f, 0.55f), H(-0.24f, 0.3f), H(-0.22f, 0.07f));
        Line(0.004f, H(-0.15f, 0.6f), H(-0.09f, 0.55f), H(-0.1f, 0.3f), H(-0.12f, 0.07f));
        Line(0.004f, Loop(0.17f, 0.52f, 0.07f, 0.075f));
        Line(0.004f, H(0.12f, 0.46f), H(0.04f, 0.38f), H(0.03f, 0.2f), H(0.09f, 0.07f));
        Line(0.004f, H(0.22f, 0.46f), H(0.3f, 0.38f), H(0.31f, 0.2f), H(0.25f, 0.07f));
        for (int i = 0; i < 6; i++) Line(0.0028f, Loop(-0.085f + i * 0.021f, 0.27f - 0.02f * Mathf.Sin(i / 5f * Mathf.PI), 0.014f, 0.008f));
        model.Part("Easel", null, Vector3.zero, s);

        // Over the top, down the front and halfway down the back.
        var sheet = new Sculpt();
        void Drape(float way, float fall, float light)
        {
            HallFurniture.Soft(sheet, Linen, 20, 33, (r, c) =>
            {
                float x = c * 2f - 1f, down = Mathf.Clamp01(r), folds = 0.02f * Mathf.Sin(c * 27f) * down + 0.03f * Mathf.Sin(c * 11f + 1f) * down * down, hem = fall * (1f - 0.12f * Mathf.Sin(c * 7f) * down);
                return V(way * x * (0.45f + 0.05f * down), -down * hem, way * (0.05f * Mathf.Sqrt(down + 0.0001f) + 0.012f + folds) + 0.25f * down * (way > 0f ? 1f : 0.3f));
            }, (r, c) => light + 0.16f * Mathf.Sin(c * 27f) * r);
        }
        Drape(1f, 1.05f, 0.95f);
        Drape(-1f, 0.6f, 0.8f);
        model.Part("Sheet", null, At(0f, 0.89f, 0.02f), sheet);
        return model.Save();
    }
}
