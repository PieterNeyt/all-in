using System;
using System.Linq;
using UnityEngine;

// The pen drawing of the guide: the plan of the castle. The rooms lie in a ring around the hall; only the dining hall stands still, on its right.
public static class GuideInk
{
    public const float Around = 122f, Spot = 17f;
    const int Frames = 3;
    public static readonly int[] Rooms = Ring.Order.Append(Ring.Dining).ToArray();
    const float Hall = 40f, Beside = 80f, Line = 2f, LeftDoor = 9f;

    static readonly Pen Dark = new Pen { Color = Paper.Ink }, Red = new Pen { Color = Paper.Red }, Pale = new Pen { Color = Paper.Edge };

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static Ink[] Make(Action<Ink> draw)
    {
        var frames = new Ink[Frames];
        for (int f = 0; f < Frames; f++) draw(frames[f] = new Ink(70 + f));
        return frames;
    }

    static void Path(Ink ink, Pen pen, float wide, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++) ink.Curve(pen, new[] { points[i - 1], points[i] }, wide, 0.3f);
    }

    static void Round(Ink ink, Pen pen, float wide, Vector2 middle, float size)
    {
        var points = new Vector2[13];
        for (int i = 0; i < points.Length; i++) points[i] = middle + Way(i) * size;
        ink.Curve(pen, points, wide, 0.3f);
    }

    // As on a clock.
    static Vector2 Way(float hour) => V(Mathf.Sin(hour * Mathf.PI / 6f), Mathf.Cos(hour * Mathf.PI / 6f));

    // Where a room lies when the castle stands at this hour, from the middle of the plan.
    public static Vector2 PlaceOf(int room, int hour) => room == Ring.Hall ? Vector2.zero : room == Ring.Dining ? V(Beside, 0f) : Way(LeftDoor + (Ring.PlaceOf(room, hour) - Ring.PlaceOf(Ring.HallDoor.Left)) * 12f / Ring.Order.Length) * Around;

    public static Ink[] Plan(CastleState state) => Make(ink =>
    {
        Round(ink, Dark, Line, Vector2.zero, Hall);
        for (int i = 0; i < 12; i++) Path(ink, Pale, Line, Way(i) * (Hall - 6f), Way(i) * (Hall - 2f));
        Path(ink, Red, 3f, Vector2.zero, Way(state.Hour) * (Hall - 9f));
        foreach (int room in Rooms)
        {
            if (room != Ring.Friends && room != Ring.Dining) Way(ink, state.Hour, room);
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, room), room);
        }
        for (int port = 0; port < CastleRules.Ports(Ring.Hall); port++)
        {
            int behind = CastleRules.Behind(Ring.Hall, port, state.Hour, out _);
            if (behind == Ring.Stone) continue;
            Vector2 to = PlaceOf(behind, state.Hour), way = to.normalized;
            Path(ink, behind == Ring.Dining ? Red : Dark, Line, way * (Hall + 2f), to - way * (Spot + 2f));
        }
        Round(ink, Red, 3f, PlaceOf(state.Room, state.Hour), state.Room == Ring.Hall ? Hall + 5f : Spot + 5f);
    });

    // To the room behind its next door, with a bend around the room of the friends.
    static void Way(Ink ink, int hour, int room)
    {
        int behind = CastleRules.Behind(room, CastleRules.Next, hour, out _);
        Vector2 from = PlaceOf(room, hour), to = PlaceOf(behind, hour);
        Vector2 bend = Ring.Next(room) != Ring.Friends ? (from + to) / 2f : PlaceOf(Ring.Friends, hour) * 0.72f;
        ink.Curve(Dark, new[] { from + (bend - from).normalized * (Spot + 2f), bend, to + (bend - to).normalized * (Spot + 2f) }, Line, 0.3f);
    }

    static void Mark(Ink ink, Vector2 at, RoomLook look, int room)
    {
        Round(ink, look == RoomLook.Dining ? Red : look == RoomLook.Unseen ? Pale : Dark, Line, at, Spot);
        switch (look)
        {
            case RoomLook.Seen:
                Picture(ink, at, room);
                break;
            case RoomLook.Friends:
                foreach (float x in new[] { -7f, 0f, 7f }) Path(ink, Dark, Line, at + V(x, -14f), at + V(x, 14f));
                break;
            case RoomLook.Dining:
                Round(ink, Red, Line, at, 7f);
                foreach (float x in new[] { -12f, 12f }) Path(ink, Red, Line, at + V(x, -7f), at + V(x, 7f));
                break;
        }
    }

    // What somebody remembers of a room, instead of its name.
    static void Picture(Ink ink, Vector2 at, int room)
    {
        void Draw(params Vector2[] points) => Path(ink, Dark, Line, Array.ConvertAll(points, p => at + p));
        switch (room)
        {
            // A bed.
            case 1: Draw(V(-10f, 8f), V(-10f, -7f)); Draw(V(-10f, -3f), V(10f, -3f), V(10f, -7f)); Draw(V(-10f, 2f), V(-3f, 2f), V(-3f, -3f)); break;
            // An arch.
            case 2: Draw(V(-8f, -9f), V(-8f, 2f), V(0f, 10f), V(8f, 2f), V(8f, -9f)); Draw(V(-3f, -9f), V(-3f, 0f), V(0f, 3f), V(3f, 0f), V(3f, -9f)); break;
            // An open book.
            case 3: Draw(V(0f, 5f), V(0f, -7f), V(-11f, -4f), V(-11f, 8f), V(0f, 5f), V(11f, 8f), V(11f, -4f), V(0f, -7f)); break;
            // One in the other, always smaller.
            case 4: Draw(V(-10f, -9f), V(-10f, 9f), V(10f, 9f), V(10f, -9f), V(-10f, -9f)); Draw(V(-4f, -9f), V(-4f, 0f), V(4f, 0f), V(4f, -9f)); break;
            // A bath.
            case 5: Draw(V(-12f, 2f), V(12f, 2f)); Draw(V(-10f, 2f), V(-7f, -7f), V(7f, -7f), V(10f, 2f)); Draw(V(-8f, 2f), V(-8f, 9f), V(-3f, 9f), V(-3f, 6f)); break;
            // A pendulum.
            case 8: Draw(V(-6f, 10f), V(6f, 10f)); Draw(V(0f, 10f), V(5f, -4f)); Round(ink, Dark, Line, at + V(6f, -7f), 3.5f); break;
            // A face in a frame.
            case 9: Draw(V(-8f, -10f), V(-8f, 10f), V(8f, 10f), V(8f, -10f), V(-8f, -10f)); Round(ink, Dark, Line, at + V(0f, 2f), 3.5f); Draw(V(-5f, -6f), V(0f, -3f), V(5f, -6f)); break;
            // Coats on a rail.
            case 11: Draw(V(-11f, 8f), V(11f, 8f)); Draw(V(-5f, 8f), V(-9f, -7f), V(-1f, -7f), V(-5f, 8f)); Draw(V(6f, 8f), V(2f, -7f), V(10f, -7f), V(6f, 8f)); break;
            default: throw new ArgumentOutOfRangeException(nameof(room));
        }
    }
}
