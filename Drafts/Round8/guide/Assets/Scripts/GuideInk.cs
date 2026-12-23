using System;
using UnityEngine;

// The pen drawings of the guide: candles, and the plan of the castle. The rooms lie around the hall like the hours of a clock; only the dining hall stands still, on its right.
public static class GuideInk
{
    public const float Around = 122f, Spot = 17f;
    const int Frames = 3;
    const float Hall = 40f, Beside = 80f, Line = 2f;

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
    public static Vector2 PlaceOf(int room, int hour) => room == Ring.Hall ? Vector2.zero : room == Ring.Dining ? V(Beside, 0f) : Way(room + hour) * Around;

    static void Candle(Ink ink, Vector2 at, bool isLit)
    {
        Pen pen = isLit ? Dark : Pale;
        Path(ink, pen, Line, at + V(-3.5f, -13f), at + V(-3.5f, 1f), at + V(3.5f, 1f), at + V(3.5f, -13f), at + V(-3.5f, -13f));
        Path(ink, pen, Line, at + V(0f, 1f), at + V(0f, 4f));
        if (isLit) ink.Curve(Red, new[] { at + V(0f, 4f), at + V(-4f, 8f), at + V(0f, 15f), at + V(4f, 8f), at + V(0f, 4f) }, Line, 0.4f);
    }

    // Next to each other around the middle.
    public static Ink[] Candles(int lit, int needed) => Make(ink =>
    {
        for (int i = 0; i < needed; i++) Candle(ink, V((i - (needed - 1) / 2f) * 20f, 0f), i < lit);
    });

    public static Ink[] Plan(CastleState state, int games) => Make(ink =>
    {
        Round(ink, Dark, Line, Vector2.zero, Hall);
        for (int i = 0; i < 12; i++) Path(ink, Pale, Line, Way(i) * (Hall - 6f), Way(i) * (Hall - 2f));
        Path(ink, Red, 3f, Vector2.zero, Way(state.Hour) * (Hall - 9f));
        for (int room = 1; room <= Ring.Rooms; room++)
        {
            if (room != CastleRules.Friends && room != Ring.Dining) Way(ink, state.Hour, room);
            Mark(ink, PlaceOf(room, state.Hour), GuideRules.LookOf(state, games, room));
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
        Vector2 bend = Ring.Next(room) != CastleRules.Friends ? (from + to) / 2f : PlaceOf(CastleRules.Friends, hour) * 0.72f;
        ink.Curve(Dark, new[] { from + (bend - from).normalized * (Spot + 2f), bend, to + (bend - to).normalized * (Spot + 2f) }, Line, 0.3f);
    }

    static void Mark(Ink ink, Vector2 at, RoomLook look)
    {
        Round(ink, look == RoomLook.Dining ? Red : look == RoomLook.Unseen ? Pale : Dark, Line, at, Spot);
        switch (look)
        {
            case RoomLook.Done:
            case RoomLook.Open:
                Candle(ink, at, look == RoomLook.Done);
                break;
            case RoomLook.Unseen:
                ink.Curve(Pale, new[] { at + V(-5f, 5f), at + V(0f, 10f), at + V(5f, 5f), at + V(0f, -1f), at + V(0f, -4f) }, Line, 0.3f);
                Path(ink, Pale, 3f, at + V(-1f, -9f), at + V(1f, -9f));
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
}
