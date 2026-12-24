using System;
using System.Collections.Generic;
using UnityEngine;
using static Stonework;

// Where loot lies, who hides where, and what stands in the great kitchen. The models are in GreatKitchenThings.
public static class GreatKitchenPlaces
{
    public const float OvenX = -4.05f, HamX = 3.78f, TableHigh = 0.9f, TableHalf = 2f, TableDeep = 0.6f, DrawerX = 1.02f, PlatterX = 1.32f, BarrelHigh = 0.86f, FlourHigh = 0.58f;
    const float SideX = GreatKitchen.SideX, SideZ = GreatKitchen.SideZ, TableZ = GreatKitchen.TableZ, DomeX = 0.42f, SinkX = -3.55f, ScaleX = -0.32f;

    // The bottoms hang below the head of everybody but the smallest.
    public static readonly string[] PanNames = { "Great kitchen pan wide", "Great kitchen pan small", "Great kitchen pan pot", "Great kitchen pan sieve" };
    public static readonly float[] PanLow = { 1.5f, 1.55f, 1.52f, 1.58f }, PanSize = { 0.175f, 0.13f, 0.155f, 0.115f };

    public static string PanAt(int i, float side) => PanNames[(i * 3 + (side > 0f ? 1 : 0)) % PanNames.Length];
    public static float LowOf(string pan) => PanLow[Array.IndexOf(PanNames, pan)];
    public static float HalfOf(string pan) => PanSize[Array.IndexOf(PanNames, pan)];

    public static RoomPlan.Loot[] Loots()
    {
        const global::Size small = global::Size.Small, medium = global::Size.Medium, large = global::Size.Large;
        RoomPlan.Loot Open(int number, global::Size most, Vector3 at, float turn = 0f) => new RoomPlan.Loot(number, StashKind.Open, most, at, turn);
        const float front = TableZ - TableDeep;
        Rect fire = GreatKitchen.FireHole, salt = GreatKitchen.SaltHole;
        Vector3 man = GreatKitchen.ManAt;
        return new[]
        {
            Open(1, large, V(PlatterX, TableHigh + 0.017f, TableZ), 180f),
            Open(2, small, V(-0.72f, TableHigh + 0.022f, TableZ + 0.02f), 70f),
            new RoomPlan.Loot(3, StashKind.Below, small, V(DomeX, TableHigh + 0.012f, TableZ), 180f).Below("Cover", V(-68f, 0f, 0f), default, 3f),
            new RoomPlan.Loot(4, StashKind.Inside, small, V(-DrawerX, 0.713f, front + 0.13f), 180f).InDrawer("Table drawer", 0.28f, 2f),
            new RoomPlan.Loot(5, StashKind.Inside, small, V(DrawerX, 0.713f, front + 0.13f), 180f).InDrawer("Table drawer", 0.28f, 2f),
            new RoomPlan.Loot(6, StashKind.Below, medium, V(1.15f, 0.012f, TableZ), 90f),
            Open(7, medium, V(1.02f, 0.487f, 3.3f), 180f),
            new RoomPlan.Loot(8, StashKind.Inside, medium, V(fire.center.x, fire.yMin + 0.006f, GreatKitchen.HearthFront + 0.23f), 180f).Below("Fire door", V(0f, -105f, 0f), default, 4f),
            Open(9, small, V(salt.center.x, salt.yMin + 0.006f, GreatKitchen.HearthFront + 0.13f), 180f),
            new RoomPlan.Loot(10, StashKind.Inside, small, V(-5.49f, FlourHigh + 0.012f, 4.49f), 135f).Below("Barrel lid", V(-78f, 0f, 0f), default, 2f),
            new RoomPlan.Loot(21, StashKind.Behind, medium, man + Quaternion.Euler(0f, GreatKitchen.ManTurn, 0f) * V(0.02f, 0.012f, -0.22f), GreatKitchen.ManTurn).Below("Man", V(0f, -72f, 0f), default, 3f),
            Open(22, small, V(SinkX + 0.62f, 0.915f, -SideZ + 0.3f)),
            Open(26, large, V(ScaleX, 0.178f, -SideZ + 0.6f)),
        };
    }

    // Everybody fits in the oven and between the hams, the big one below the table and the sink, the nerd in the wall behind his own shape.
    public static RoomPlan.Hide[] Hides() => new[]
    {
        new RoomPlan.Hide(HideKind.Cupboard, V(OvenX, 0.06f, SideZ - 0.38f), 180f, "Leaf"),
        new RoomPlan.Hide(HideKind.Cupboard, V(HamX, 0.06f, SideZ - 0.38f), 180f, "Leaf"),
        new RoomPlan.Hide(HideKind.Low, V(-0.75f, 0f, TableZ), 180f),
        new RoomPlan.Hide(HideKind.Low, V(SinkX, 0f, -SideZ + 0.3f), 0f),
        new RoomPlan.Hide(HideKind.Gap, V(-SideX - 0.18f, 0f, GreatKitchen.Slot.center.x), 90f),
    };

    static RoomPlan.Box Part(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V(x0 + x1, y0 + y1, z0 + z1) / 2f, V(x1 - x0, y1 - y0, z1 - z0));
    static RoomPlan.Piece Of(string model, Vector3 at, float turn, params RoomPlan.Box[] solid) => new RoomPlan.Piece { Things = new[] { new RoomPlan.Spot(model, at, turn) }, Solid = solid };

    // Hollow: somebody stands in it. It stands against the wall of the hearth.
    static RoomPlan.Box[] Closet(string name, float x)
    {
        const float half = 0.49f, front = SideZ - 0.76f, high = 2.2f;
        return new[] { Part(name, x - half, x + half, 0f, 0.06f, front, SideZ), Part(name, x - half, x + half, 0f, high, SideZ - 0.04f, SideZ), Part(name, x - half, x - half + 0.04f, 0f, high, front, SideZ), Part(name, x + half - 0.04f, x + half, 0f, high, front, SideZ), Part(name, x - half, x + half, high - 0.06f, high, front, SideZ), Part(name, x - half, x + half, 0f, high, front, front + 0.04f) };
    }

    public static RoomPlan.Piece[] Pieces()
    {
        const float south = -SideZ, north = SideZ, bx = -5.5f, bz = 4.5f, br = 0.33f, hearth = GreatKitchen.HearthFront + 0.06f;
        var table = new List<RoomPlan.Box> { Part("Table", -TableHalf, TableHalf, 0.7f, TableHigh, TableZ - TableDeep, TableZ + TableDeep) };
        foreach (float x in Sides) foreach (float z in Sides) table.Add(new RoomPlan.Box("Table", V(x * (TableHalf - 0.12f), 0.35f, TableZ + z * (TableDeep - 0.12f)), V(0.16f, 0.7f, 0.16f)));
        return new[]
        {
            Of("Great kitchen table", V(0f, 0f, TableZ), 0f, table.ToArray()),
            Of("Great kitchen dome", V(DomeX, TableHigh, TableZ), 180f),
            Of("Great kitchen fire door", V(GreatKitchen.FireHole.center.x, GreatKitchen.FireHole.yMin, GreatKitchen.HearthFront), 180f),
            Of("Great kitchen stool", V(1.02f, 0f, 3.3f), 180f, Part("Stool", 0.82f, 1.22f, 0f, 0.46f, 3.1f, 3.5f)),
            new RoomPlan.Piece { Solid = new[] { Part("Bath steps", -1.32f, -0.78f, 0f, 0.24f, 3.1f, hearth), Part("Bath steps", -1.32f, -0.78f, 0.24f, 0.45f, 3.26f, hearth) } },
            Hideouts.Mat(27, V(0f, 0.004f, 3.52f), 180f, "Great kitchen bath mat"),
            Of("Great kitchen oven", V(OvenX, 0f, north), 180f, Closet("Oven", OvenX)),
            Of("Great kitchen ham cupboard", V(HamX, 0f, north), 180f, Closet("Ham cupboard", HamX)),
            Of("Great kitchen barrel", V(bx, 0f, bz), 135f, Part("Barrel", bx - br, bx + br, 0f, FlourHigh, bz - br, bz + br), Part("Barrel", bx - br, bx + br, 0f, BarrelHigh, bz - br, bz - br + 0.04f), Part("Barrel", bx - br, bx + br, 0f, BarrelHigh, bz + br - 0.04f, bz + br), Part("Barrel", bx - br, bx - br + 0.04f, 0f, BarrelHigh, bz - br, bz + br), Part("Barrel", bx + br - 0.04f, bx + br, 0f, BarrelHigh, bz - br, bz + br)),
            Hideouts.SideTable(11, 12, V(-2.92f, 0f, north), 180f), Hideouts.LowCabinet(13, V(2.78f, 0f, north), 180f), Hideouts.ShowCase(14, V(4.8f, 0f, north), 180f), Hideouts.Bin(15, V(5.6f, 0f, north), 180f),
            Hideouts.Shelf(16, V(SideX, 1.42f, 4.35f), 270f), Hideouts.Console(17, 18, V(SideX, 0f, 3.4f), 270f), Hideouts.Chest(19, V(SideX, 0f, -1.45f), 270f), Hideouts.WoodenBench(20, V(SideX - 0.035f, 0f, -2.65f), 270f),
            Of("Great kitchen man", GreatKitchen.ManAt, GreatKitchen.ManTurn),
            Of("Great kitchen sink", V(SinkX, 0f, south), 0f, Part("Sink", SinkX - 0.95f, SinkX + 0.95f, 0.56f, 0.9f, south, south + 0.62f), Part("Sink", SinkX - 0.95f, SinkX - 0.75f, 0f, 0.56f, south, south + 0.58f), Part("Sink", SinkX + 0.75f, SinkX + 0.95f, 0f, 0.56f, south, south + 0.58f)),
            Hideouts.Console(24, 25, V(-1.72f, 0f, south), 0f), Hideouts.Shelf(23, V(-2.93f, 1.42f, south), 0f), Hideouts.Coat(28, V(-SideX, 0f, -4.58f), 90f),
            Of("Great kitchen scales", V(ScaleX, 0f, south), 0f, Part("Scales", ScaleX - 0.38f, ScaleX + 0.38f, 0f, 0.175f, south + 0.2f, south + 0.98f), Part("Scales", ScaleX - 0.12f, ScaleX + 0.12f, 0f, 1.75f, south, south + 0.2f)),
        };
    }
}
