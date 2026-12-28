using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// The gullet: an ordinary stone corridor that is flesh as soon as you stand in it. GulletHall and TripWorld.hlsl bend it, so it is cut into small pieces, and only near the doors it stays stone.
public static class Gullet
{
    public const string Name = "Gullet";
    public const float Half = 1.5f, End = 7f, Spring = 3.05f, Top = 4.2f;
    const float Piece = 0.5f;

    static readonly Paint Wall = Paint.Of("#5a4d4a", 0.12f).With(Pattern.Masonry, "#2b2322", 1f), Flag = Paint.Of("#4a4040", 0.3f).With(Pattern.Masonry, "#231c1c", 1.3f), Vault = Paint.Of("#443a3a", 0.08f).With(Pattern.Masonry, "#1f1919", 0.95f);

    static WallFace Left => StraightWay.Side(-1f, Half);
    static WallFace Right => StraightWay.Side(1f, Half);

    // The second throat.
    public static readonly StraightWay.Arm Out = new StraightWay.Arm(-1f, 1.75f, 1.5f, 1.25f);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = StraightWay.SizeOf(Half, End, Top, Out),
        Middle = StraightWay.MiddleOf(Out),
        Ports = StraightWay.Ports(Half, End, Out),
        Solid = StraightWay.Solid(Half, End, Top, Out).ToArray(),
        Lamps = Sides.Select(side => new RoomPlan.Lamp("Wall light", "#ff9c4a", (side < 0f ? Left : Right).At(side * 5.9f, 2.35f, 0.5f), 5.5f, 7f)).Concat(new[] { new RoomPlan.Lamp("Throat light", "#ff5a46", V(0f, 2.3f, 0f), 7f, 9f), new RoomPlan.Lamp("Second throat light", "#ff5a46", Out.In(Half, 2.3f), 4.5f, 5f) }).ToArray(),
        Things = Sides.Select(side => (side < 0f ? Left : Right).Spot("Wall lamp", side * 5.9f, 2.45f, 0.06f)).ToArray(),
    }.With(Hideouts.Cupboard(Left.At(4.8f, 0f), Left.Turn), Hideouts.WoodenBench(1, Right.At(-5f, 0f), Right.Turn), Hideouts.Ledge(2, Right.At(4.6f, 0.95f), Right.Turn), Hideouts.SideTable(3, 6, Left.At(-4.7f, 0f), Left.Turn),
        Hideouts.Shelf(4, Left.At(-1.9f, 1.25f), Left.Turn), Hideouts.RolledCarpet(5, Right.At(0.6f, 0f), Right.Turn));

    public static GameObject Build()
    {
        Seed(41);
        var model = new Model(Name);
        var s = new Sculpt();
        Vector2[] vault = new Arch(0f, Half, 0f, Spring, Top).Curve(8);
        Rect mouth = Out.Mouth.Around;
        int rings = Mathf.RoundToInt(2f * End / Piece);
        for (int i = 0; i < rings; i++)
        {
            float z0 = -End + i * Piece, z1 = z0 + Piece;
            void Strip(Paint paint, Vector3 inward, Vector2 a, Vector2 b) => Flat(s, paint, inward, V(a.x, a.y, z0), V(b.x, b.y, z0), V(b.x, b.y, z1), V(a.x, a.y, z1));
            for (int k = 0; k < 6; k++)
            {
                Strip(Flag, Vector3.up, H(-Half + k * 2f * Half / 6f, 0f), H(-Half + (k + 1f) * 2f * Half / 6f, 0f));
                foreach (float side in Sides) if (side != Out.Side || z1 < mouth.xMin + 0.01f || z0 > mouth.xMax - 0.01f || k == 5) Strip(Wall, Vector3.right * -side, H(side * Half, k == 5 ? mouth.yMax : mouth.yMax * k / 5f), H(side * Half, k == 5 ? Spring : mouth.yMax * (k + 1f) / 5f));
            }
            for (int k = 0; k < 8; k++) Strip(Vault, V(-(vault[k].x + vault[k + 1].x), -1f, 0f), vault[k], vault[k + 1]);
        }
        StraightWay.Branch(s, Out, Half, 0.05f, Spring, Top, Flag, Wall, Wall, Flag, Vault, Wall.Times(1.3f));
        foreach (float way in Sides) StraightWay.Doorway(s, StraightWay.End(way, End), Half, Top, Wall, Flag);
        ScrewCorridor.Whole(model, "Throat", null, s);
        return model.Save();
    }

    public static GameObject[] Things() => Array.Empty<GameObject>();
}
