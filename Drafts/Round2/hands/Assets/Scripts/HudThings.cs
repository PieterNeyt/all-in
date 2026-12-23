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
    };

    public static bool Knows(string name) => All.ContainsKey(name);

    public static Ink[] Draw(string name) => Make(All[name]);

    public static Ink[] Suitcase() => Make(Case);

    public static Ink[] Watch(int minutes) => Make(ink => Watch(ink, minutes));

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

    static void Case(Ink ink)
    {
        Path(ink, Pale, V(-17f, -14f), V(-17f, 9f), V(17f, 9f), V(17f, -14f), V(-17f, -14f));
        Round(ink, Pale, V(0f, 9f), 7f, 6f, 0f, 180f);
        foreach (float strap in new[] { -10f, 10f }) Path(ink, Pale, V(strap, -14f), V(strap, 9f));
    }

    static void Watch(Ink ink, int minutes)
    {
        const float Size = 17f;
        Vector2 middle = V(0f, -3f);
        Round(ink, Dark, middle, Size, Size);
        Round(ink, Dark, V(0f, 17f), 3f, 3f);
        for (int i = 0; i < 12; i += 3) Path(ink, Dark, middle + Way(i / 12f) * (Size - 4.5f), middle + Way(i / 12f) * (Size - 2f));
        Path(ink, Dark, middle, middle + Way(minutes / 720f) * 7f);
        Path(ink, Red, middle, middle + Way(minutes / 60f) * 11f);
    }

    // Round the clock, from 0 to 1.
    static Vector2 Way(float gone) => V(Mathf.Sin(gone * 2f * Mathf.PI), Mathf.Cos(gone * 2f * Mathf.PI));
}
