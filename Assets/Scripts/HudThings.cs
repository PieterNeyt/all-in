using System;
using System.Collections.Generic;
using UnityEngine;

// The ink drawings in the slots, by the name of the thing. All fit in a square of 36 around the middle.
public static class HudThings
{
    const int Frames = 3;
    const float Line = 2f;

    static readonly Pen Dark = new Pen { Color = Paper.Ink }, Red = new Pen { Color = Paper.Red }, Pale = new Pen { Color = Paper.Edge };

    static readonly Dictionary<string, Action<Ink>> All = new Dictionary<string, Action<Ink>>
    {
        { "the library book", Book }, { "the candle", Candle }, { "the other shoe", Shoe }, { "a hat", Hat }, { "the bucket", Bucket }, { "the last jam", Jam },
        { "camera", Camera }, { "car key", CarKey }, { "gym bag", Sack },
        { "0 lives", ink => Lives(ink, 0) }, { "1 lives", ink => Lives(ink, 1) }, { "2 lives", ink => Lives(ink, 2) }, { "3 lives", ink => Lives(ink, 3) }, { "4 lives", ink => Lives(ink, 4) },
    };

    public static bool Knows(string name) => All.ContainsKey(name);

    public static Ink[] Draw(string name) => Make(All[name]);


    static Ink[] Make(Action<Ink> draw)
    {
        var frames = new Ink[Frames];
        for (int f = 0; f < Frames; f++) draw(frames[f] = new Ink(50 + f));
        return frames;
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static void Stroke(Ink ink, Pen pen, params Vector2[] points) => ink.Curve(pen, points, Line, 0.3f);

    // Straight from corner to corner.
    static void Path(Ink ink, Pen pen, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++) ink.Curve(pen, new[] { points[i - 1], points[i] }, Line, 0.3f);
    }

    static void Round(Ink ink, Pen pen, Vector2 middle, float x, float y, float from = 0f, float to = 360f)
    {
        var points = new Vector2[Mathf.CeilToInt((to - from) / 30f) + 1];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.Lerp(from, to, i / (points.Length - 1f)) * Mathf.Deg2Rad;
            points[i] = middle + V(Mathf.Cos(a) * x, Mathf.Sin(a) * y);
        }
        ink.Curve(pen, points, Line, 0.25f);
    }

    static void Camera(Ink ink)
    {
        Path(ink, Dark, V(-15f, -10f), V(-15f, 8f), V(-6f, 8f), V(-3f, 13f), V(5f, 13f), V(8f, 8f), V(15f, 8f), V(15f, -10f), V(-15f, -10f));
        Round(ink, Red, V(0f, -1f), 6f, 6f);
    }

    static void CarKey(Ink ink)
    {
        Round(ink, Dark, V(-8f, 6f), 7f, 7f);
        Path(ink, Dark, V(-3f, 1f), V(12f, -13f), V(15f, -10f));
        Path(ink, Dark, V(7f, -8f), V(10f, -5f));
        Stroke(ink, Red, V(5f, 6f), V(8f, 9f), V(7f, 14f));
        Stroke(ink, Red, V(10f, 3f), V(15f, 9f), V(13f, 16f));
    }

    static void Sack(Ink ink)
    {
        Path(ink, Dark, V(-15f, -10f), V(-15f, 4f), V(15f, 4f), V(15f, -10f), V(-15f, -10f));
        Stroke(ink, Dark, V(-7f, 4f), V(-6f, 14f), V(6f, 14f), V(7f, 4f));
        Path(ink, Red, V(-9f, -3f), V(9f, -3f));
    }

    // Three candles, one for each time that he can still take you tonight. The one that went out smokes.
    static void Lives(Ink ink, int left)
    {
        // One more than three comes from a card of the fortune teller.
        int all = Mathf.Max(NightRules.Lives, left);
        for (int i = 0; i < all; i++)
        {
            float x = (i - (all - 1) / 2f) * (39f / all), top = left > i ? 5f : -1f;
            Pen wax = left > i ? Dark : Pale;
            Path(ink, wax, V(x - 4f, -14f), V(x - 4f, top), V(x + 4f, top), V(x + 4f, -14f), V(x - 4f, -14f));
            Path(ink, wax, V(x, top), V(x, top + 3f));
            if (left > i) Stroke(ink, Red, V(x, top + 3f), V(x - 3f, top + 6f), V(x, top + 12f), V(x + 3f, top + 6f), V(x, top + 3f));
            else Stroke(ink, Pale, V(x, top + 4f), V(x + 2f, top + 8f), V(x - 2f, top + 12f), V(x + 1f, top + 16f));
        }
    }

    static void Book(Ink ink)
    {
        Path(ink, Dark, V(-12f, -11f), V(-12f, 16f), V(10f, 16f), V(10f, -11f), V(-12f, -11f), V(-9f, -16f), V(13f, -16f), V(13f, 11f), V(10f, 16f));
        Path(ink, Pale, V(-8f, -13.5f), V(10f, -13.5f));
        Path(ink, Red, V(-7f, 9f), V(5f, 9f));
        Path(ink, Red, V(-5f, 5f), V(3f, 5f));
    }

    static void Candle(Ink ink)
    {
        Path(ink, Dark, V(-4f, -10f), V(-4f, 6f), V(4f, 6f), V(4f, -10f));
        Path(ink, Dark, V(0f, 6f), V(0f, 9f));
        Stroke(ink, Red, V(0f, 9f), V(-4f, 12f), V(0f, 18f), V(4f, 12f), V(0f, 9f));
        Round(ink, Dark, V(0f, -12f), 13f, 4f);
        Round(ink, Dark, V(15f, -11f), 3f, 3f);
    }

    static void Shoe(Ink ink)
    {
        Stroke(ink, Dark, V(-14f, 9f), V(-15f, 0f), V(-16f, -7f));
        Stroke(ink, Dark, V(-14f, 9f), V(-8f, 7f), V(-3f, 9f), V(3f, 1f), V(12f, -2f), V(16f, -7f));
        Path(ink, Dark, V(-16f, -7f), V(16f, -7f), V(16f, -11f), V(-16f, -11f), V(-16f, -7f));
        for (int i = 0; i < 3; i++) Path(ink, Red, V(-4f + i * 3.5f, 4f - i * 3f), V(0f + i * 3.5f, 7f - i * 3f));
    }

    static void Hat(Ink ink)
    {
        Round(ink, Dark, V(0f, -7f), 17f, 5f);
        Stroke(ink, Dark, V(-10f, -5f), V(-10f, 6f), V(-6f, 13f), V(0f, 10f), V(6f, 13f), V(10f, 6f), V(10f, -5f));
        Stroke(ink, Red, V(-10f, -1f), V(0f, -4f), V(10f, -1f));
    }

    static void Bucket(Ink ink)
    {
        Round(ink, Dark, V(0f, 6f), 13f, 4f);
        Path(ink, Dark, V(-13f, 6f), V(-9f, -15f), V(9f, -15f), V(13f, 6f));
        Round(ink, Dark, V(0f, 6f), 13f, 12f, 0f, 180f);
        Path(ink, Pale, V(-11f, -4f), V(11f, -4f));
    }

    static void Jam(Ink ink)
    {
        Path(ink, Dark, V(-10f, 7f), V(-10f, -15f), V(10f, -15f), V(10f, 7f));
        Stroke(ink, Dark, V(-14f, 6f), V(-9f, 15f), V(0f, 17f), V(9f, 15f), V(14f, 6f));
        Path(ink, Dark, V(-14f, 6f), V(-7f, 8f), V(0f, 6f), V(7f, 8f), V(14f, 6f));
        // A strawberry on the label.
        Stroke(ink, Red, V(0f, -11f), V(-5f, -4f), V(0f, -2f), V(5f, -4f), V(0f, -11f));
    }

}
