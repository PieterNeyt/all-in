using System;
using System.Collections.Generic;
using UnityEngine;

// The ink drawings of what goes into a slot. All fit in a square of 36 around the middle, as in HudThings.
public static class LootInk
{
    const int Frames = 3;

    static readonly Pen Dark = new Pen { Color = Paper.Ink }, Red = new Pen { Color = Paper.Red }, Pale = new Pen { Color = Paper.Edge };

    static readonly Dictionary<Good, Action<Ink>> All = new Dictionary<Good, Action<Ink>>
    {
        { Good.Cutlery, ink =>
        {
            Path(ink, Dark, V(-8f, -16f), V(-8f, 4f));
            Bow(ink, Dark, V(-12f, 16f), V(-12f, 6f), V(-8f, 4f), V(-4f, 6f), V(-4f, 16f));
            Path(ink, Dark, V(-8f, 5f), V(-8f, 16f));
            Path(ink, Dark, V(5f, -16f), V(5f, 0f), V(9f, 1f), V(10f, 10f), V(5f, 16f), V(5f, 0f));
            Path(ink, Red, V(-11f, -4f), V(8f, -6f));
            Path(ink, Red, V(-11f, -7f), V(8f, -9f));
        } },
        { Good.Dentures, ink =>
        {
            Bow(ink, Red, V(-15f, 1f), V(-14f, 11f), V(0f, 15f), V(14f, 11f), V(15f, 1f));
            Path(ink, Dark, V(-15f, 1f), V(-12f, -4f), V(12f, -4f), V(15f, 1f));
            for (int i = 0; i < 5; i++) Path(ink, Dark, V(-10f + i * 5f, 5f), V(-10f + i * 5f, -4f));
            Path(ink, Dark, V(-12f, -7f), V(-9f, -13f), V(9f, -13f), V(12f, -7f), V(-12f, -7f));
        } },
        { Good.Receiver, ink =>
        {
            Bow(ink, Dark, V(-13f, 0f), V(-8f, 9f), V(8f, 9f), V(13f, 0f));
            Bow(ink, Dark, V(-8f, 0f), V(-5f, 4f), V(5f, 4f), V(8f, 0f));
            Path(ink, Dark, V(-15f, 0f), V(-6f, 0f), V(-6f, -5f), V(-15f, -5f), V(-15f, 0f));
            Path(ink, Dark, V(15f, 0f), V(6f, 0f), V(6f, -5f), V(15f, -5f), V(15f, 0f));
            Bow(ink, Red, V(-10f, -5f), V(-8f, -12f), V(-3f, -9f), V(1f, -14f));
        } },
        { Good.PocketWatch, ink =>
        {
            Round(ink, Dark, V(0f, -4f), 12f, 12f);
            Round(ink, Dark, V(0f, 12f), 3f, 3f);
            Path(ink, Red, V(-1f, -4f), V(-1f, 6f));
            Path(ink, Red, V(1f, -4f), V(1f, 3f));
            Bow(ink, Pale, V(3f, 13f), V(9f, 17f), V(15f, 11f));
        } },
        { Good.RoomKeys, ink =>
        {
            Round(ink, Dark, V(-3f, 10f), 7f, 7f);
            Path(ink, Dark, V(-6f, 4f), V(-11f, -14f), V(-6f, -13f));
            Path(ink, Dark, V(0f, 4f), V(1f, -15f), V(6f, -15f));
            Path(ink, Red, V(4f, 7f), V(14f, 2f), V(10f, -7f), V(1f, -2f), V(4f, 7f));
        } },
        { Good.Doll, ink =>
        {
            Round(ink, Dark, V(0f, 9f), 6f, 7f);
            Path(ink, Dark, V(-3f, 2f), V(-10f, -10f), V(10f, -10f), V(3f, 2f));
            Path(ink, Dark, V(-4f, -10f), V(-4f, -16f));
            Path(ink, Dark, V(4f, -10f), V(4f, -16f));
            Round(ink, Red, V(2.5f, 10f), 1.5f, 1.5f);
            Path(ink, Red, V(-5f, 13f), V(-2f, 9f), V(-4f, 5f));
        } },
        { Good.Teapot, ink =>
        {
            Round(ink, Dark, V(0f, -4f), 11f, 9f);
            Path(ink, Dark, V(-6f, 4f), V(6f, 4f));
            Round(ink, Dark, V(0f, 7f), 2f, 2f);
            Bow(ink, Dark, V(-10f, -5f), V(-14f, 0f), V(-13f, 5f), V(-17f, 8f));
            Bow(ink, Dark, V(10f, 1f), V(17f, 1f), V(16f, -7f), V(10f, -8f));
        } },
        { Good.Crow, ink =>
        {
            Bow(ink, Dark, V(-8f, 10f), V(-2f, 15f), V(3f, 9f), V(8f, 0f), V(14f, -9f));
            Bow(ink, Dark, V(-8f, 10f), V(-8f, 0f), V(-2f, -6f), V(14f, -9f));
            Path(ink, Dark, V(-8f, 11f), V(-16f, 8f), V(-8f, 7f));
            Path(ink, Dark, V(0f, -6f), V(0f, -13f));
            Path(ink, Dark, V(-9f, -14f), V(9f, -14f));
            Round(ink, Red, V(-4f, 10f), 1.5f, 1.5f);
        } },
        { Good.MusicBox, ink =>
        {
            Path(ink, Dark, V(-13f, 0f), V(13f, 0f), V(13f, -13f), V(-13f, -13f), V(-13f, 0f), V(-10f, 10f), V(14f, 10f), V(13f, 0f));
            Path(ink, Dark, V(13f, -7f), V(17f, -7f), V(17f, -3f));
            Round(ink, Red, V(-4f, -8f), 2f, 2f);
            Path(ink, Red, V(-2f, -8f), V(-2f, -2f), V(3f, -3f));
        } },
        { Good.Suitcase, ink =>
        {
            Path(ink, Dark, V(-16f, 6f), V(16f, 6f), V(16f, -13f), V(-16f, -13f), V(-16f, 6f));
            Bow(ink, Dark, V(-5f, 6f), V(-4f, 12f), V(4f, 12f), V(5f, 6f));
            Path(ink, Pale, V(-10f, 6f), V(-10f, -13f));
            Path(ink, Pale, V(10f, 6f), V(10f, -13f));
            Path(ink, Red, V(-5f, -1f), V(5f, -6f));
            Path(ink, Red, V(-5f, -6f), V(5f, -1f));
        } },
        { Good.Candlestick, ink =>
        {
            Path(ink, Dark, V(0f, 8f), V(0f, -13f));
            Path(ink, Dark, V(-8f, -15f), V(8f, -15f));
            Bow(ink, Dark, V(-13f, 6f), V(-12f, -3f), V(0f, -5f), V(12f, -3f), V(13f, 6f));
            foreach (float x in new[] { -13f, 0f, 13f }) Path(ink, Red, V(x, x == 0f ? 9f : 7f), V(x, x == 0f ? 16f : 13f));
        } },
        { Good.Helmet, ink =>
        {
            Bow(ink, Dark, V(-12f, -12f), V(-14f, 4f), V(0f, 16f), V(14f, 4f), V(12f, -12f));
            Path(ink, Dark, V(-12f, -12f), V(12f, -12f));
            Path(ink, Red, V(-14f, 5f), V(12f, 1f));
            Path(ink, Red, V(-14f, 1f), V(12f, -3f));
            Path(ink, Dark, V(0f, -4f), V(0f, -12f));
        } },
        { Good.Basin, ink =>
        {
            Round(ink, Dark, V(0f, 5f), 17f, 5f);
            Bow(ink, Dark, V(-17f, 5f), V(-11f, -9f), V(11f, -9f), V(17f, 5f));
            Bow(ink, Red, V(-8f, -2f), V(-6f, -7f), V(-7f, -12f));
        } },
        { Good.EyeJar, ink =>
        {
            Path(ink, Dark, V(-10f, 8f), V(-10f, -15f), V(10f, -15f), V(10f, 8f));
            Path(ink, Dark, V(-11f, 8f), V(11f, 8f), V(9f, 14f), V(-9f, 14f), V(-11f, 8f));
            Round(ink, Dark, V(0f, -4f), 6f, 6f);
            Round(ink, Red, V(1f, -4f), 2.5f, 2.5f);
        } },
        { Good.GoldFrame, ink =>
        {
            Path(ink, Dark, V(-13f, 16f), V(13f, 16f), V(13f, -16f), V(-13f, -16f), V(-13f, 16f));
            Path(ink, Dark, V(-9f, 12f), V(9f, 12f), V(9f, -12f), V(-9f, -12f), V(-9f, 12f));
            Round(ink, Dark, V(0f, 1f), 5f, 7f);
            Path(ink, Red, V(-6f, 5f), V(6f, 2f));
            Path(ink, Red, V(-6f, 2f), V(6f, 5f));
        } },
        { Good.Egg, ink =>
        {
            Bow(ink, Dark, V(0f, 16f), V(-9f, 6f), V(-11f, -6f), V(0f, -15f), V(11f, -6f), V(9f, 6f), V(0f, 16f));
            Path(ink, Red, V(-4f, 7f), V(0f, 2f), V(-3f, -2f), V(3f, -7f));
        } },
        { Good.Mask, ink =>
        {
            Bow(ink, Dark, V(-9f, 14f), V(-10f, 4f), V(0f, -6f), V(10f, 4f), V(9f, 14f));
            Path(ink, Dark, V(-9f, 14f), V(9f, 14f));
            Path(ink, Dark, V(0f, -6f), V(0f, -16f));
            foreach (float side in new[] { -1f, 1f }) Round(ink, Dark, V(side * 4.5f, 8f), 2f, 2f);
            Bow(ink, Red, V(-6f, 2f), V(0f, -3f), V(6f, 2f));
        } },
        { Good.Heart, ink =>
        {
            Bow(ink, Red, V(0f, 7f), V(-7f, 13f), V(-13f, 5f), V(-6f, -7f), V(1f, -15f));
            Bow(ink, Red, V(0f, 7f), V(7f, 12f), V(12f, 4f), V(8f, -7f), V(1f, -15f));
            Path(ink, Dark, V(-2f, 9f), V(-4f, 17f));
            Path(ink, Dark, V(3f, 9f), V(7f, 16f));
            Path(ink, Dark, V(-12f, 2f), V(11f, -3f));
        } },
        { Good.Coffin, ink =>
        {
            Path(ink, Dark, V(-5f, 16f), V(5f, 16f), V(10f, 7f), V(5f, -16f), V(-5f, -16f), V(-10f, 7f), V(-5f, 16f));
            Path(ink, Red, V(0f, 11f), V(0f, -4f));
            Path(ink, Red, V(-4f, 6f), V(4f, 6f));
        } },
        { Good.Rope, ink =>
        {
            Round(ink, Dark, V(0f, 1f), 13f, 11f);
            Round(ink, Dark, V(1f, 0f), 9f, 7f);
            Bow(ink, Red, V(11f, -6f), V(12f, -13f), V(17f, -15f));
        } },
        { Good.Bell, ink =>
        {
            Bow(ink, Dark, V(-12f, -10f), V(-7f, -4f), V(-6f, 5f), V(6f, 5f), V(7f, -4f), V(12f, -10f));
            Path(ink, Dark, V(-12f, -10f), V(12f, -10f));
            Path(ink, Dark, V(0f, 6f), V(0f, 16f));
            Path(ink, Red, V(14f, 2f), V(17f, 5f));
            Path(ink, Red, V(-14f, 2f), V(-17f, 5f));
        } },
        { Good.SoulWick, ink =>
        {
            Bow(ink, Dark, V(-9f, -15f), V(-13f, -4f), V(-6f, 5f), V(-10f, 16f));
            Path(ink, Dark, V(-3f, -14f), V(-3f, 8f), V(3f, 8f), V(3f, -14f), V(-3f, -14f));
            Path(ink, Red, V(-3f, -2f), V(3f, -2f));
            Bow(ink, Dark, V(8f, 15f), V(12f, 4f), V(7f, -5f), V(13f, -15f));
            Path(ink, Dark, V(10f, 0f), V(16f, -7f));
            Path(ink, Red, V(-14f, 1f), V(15f, 3f));
        } },
        { Good.Brew, ink =>
        {
            Bow(ink, Dark, V(-14f, 2f), V(-10f, -11f), V(10f, -11f), V(14f, 2f));
            Path(ink, Dark, V(-14f, 2f), V(14f, 2f));
            foreach (float x in new[] { -6f, 1f, 8f }) Bow(ink, Red, V(x, 5f), V(x - 3f, 9f), V(x + 2f, 12f), V(x - 1f, 17f));
        } },
        { Good.Torch, ink =>
        {
            Path(ink, Dark, V(-16f, -3f), V(3f, -3f), V(8f, -7f), V(8f, 7f), V(3f, 3f), V(-16f, 3f), V(-16f, -3f));
            foreach (float y in new[] { -8f, 0f, 8f }) Path(ink, Red, V(11f, y * 0.7f), V(17f, y));
        } },
        { Good.Dynamite, ink =>
        {
            for (int i = 0; i < 3; i++) Path(ink, Red, V(-10f + i * 7f, 6f), V(-10f + i * 7f, -15f), V(-4f + i * 7f, -15f), V(-4f + i * 7f, 6f), V(-10f + i * 7f, 6f));
            Path(ink, Dark, V(-12f, -4f), V(12f, -4f));
            Bow(ink, Dark, V(0f, 6f), V(1f, 13f), V(8f, 12f), V(11f, 17f));
        } },
        { Good.Goggles, ink =>
        {
            Round(ink, Dark, V(-8f, 0f), 7f, 7f);
            Round(ink, Dark, V(8f, 0f), 7f, 7f);
            Path(ink, Red, V(-10f, -2f), V(-6f, 2f));
            Path(ink, Red, V(6f, -2f), V(10f, 2f));
            Path(ink, Dark, V(-15f, 1f), V(-17f, 6f));
            Path(ink, Dark, V(15f, 1f), V(17f, 6f));
        } },
        { Good.Horn, ink =>
        {
            Path(ink, Dark, V(-4f, 2f), V(14f, 11f), V(14f, -11f), V(-4f, -2f));
            Round(ink, Red, V(-10f, 0f), 6f, 6f);
        } },
        { Good.Broom, ink =>
        {
            Path(ink, Dark, V(14f, 16f), V(-4f, -3f));
            Path(ink, Dark, V(-7f, 0f), V(-1f, -6f), V(-7f, -16f), V(-16f, -7f), V(-7f, 0f));
            Path(ink, Red, V(-5f, -4f), V(-11f, -11f));
        } },
        { Good.Spell, ink =>
        {
            Path(ink, Dark, V(-11f, 15f), V(8f, 16f), V(11f, -14f), V(-9f, -16f), V(-11f, 15f));
            Round(ink, Red, V(0f, 3f), 6f, 6f);
            Path(ink, Red, V(-5f, 0f), V(5f, 0f), V(0f, 9f), V(-5f, 0f));
            Path(ink, Dark, V(-5f, -9f), V(5f, -8f));
        } },
        { Good.Welder, ink =>
        {
            Path(ink, Dark, V(-14f, 5f), V(-14f, -15f), V(-4f, -15f), V(-4f, 5f), V(-14f, 5f));
            Path(ink, Dark, V(-9f, 5f), V(-9f, 9f), V(4f, 9f), V(10f, 2f));
            Bow(ink, Red, V(10f, 2f), V(9f, -5f), V(15f, -11f), V(15f, -3f), V(10f, 2f));
        } },
        { Good.Crowbar, ink =>
        {
            Bow(ink, Dark, V(-12f, 8f), V(-9f, 16f), V(-3f, 12f), V(3f, 0f), V(12f, -15f));
            Path(ink, Red, V(-14f, 9f), V(-10f, 7f));
        } },
        // What each is known by: his belly, his glasses, the flowers on his shirt and his arms.
        { Good.DriverBody, ink =>
        {
            Dead(ink, 4f);
            Bow(ink, Red, V(-10f, 3f), V(-2f, 13f), V(7f, 5f));
        } },
        { Good.NerdBody, ink =>
        {
            Dead(ink, 0f);
            Round(ink, Red, V(6f, -8f), 2.5f, 2.5f);
            Round(ink, Red, V(12f, -8f), 2.5f, 2.5f);
        } },
        { Good.TouristBody, ink =>
        {
            Dead(ink, 1f);
            foreach (float x in new[] { -9f, -2f, 5f }) Round(ink, Red, V(x, x < -5f ? 0f : 5f), 1.6f, 1.6f);
        } },
        { Good.BroBody, ink =>
        {
            Dead(ink, 1f);
            Bow(ink, Red, V(4f, 3f), V(14f, 5f), V(16f, -2f), V(13f, -9f));
            Bow(ink, Red, V(13f, 4f), V(17f, 1f), V(16f, -3f));
        } },
    };

    public static Ink[] Draw(Good what)
    {
        var frames = new Ink[Frames];
        for (int f = 0; f < Frames; f++) All[what](frames[f] = new Ink(50 + f));
        return frames;
    }

    // Limp over a shoulder: legs on one side, head and arms on the other. What is his own goes on top.
    static void Dead(Ink ink, float wide)
    {
        Bow(ink, Dark, V(-13f, -15f), V(-11f, 2f), V(-2f, 9f + wide), V(8f, 3f), V(9f, -4f));
        Bow(ink, Dark, V(-8f, -15f), V(-6f, -2f), V(0f, 2f - wide), V(4f, -4f));
        Path(ink, Dark, V(-13f, -15f), V(-17f, -14f));
        Round(ink, Dark, V(8f, -9f), 5f, 5.5f);
        Path(ink, Dark, V(3f, -3f), V(1f, -16f));
        Bow(ink, Red, V(-3f, 5f), V(-1f, 0f), V(-3f, -8f));
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static void Bow(Ink ink, Pen pen, params Vector2[] points) => ink.Curve(pen, points, 2f, 0.3f);

    // Straight from corner to corner.
    static void Path(Ink ink, Pen pen, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++) Bow(ink, pen, points[i - 1], points[i]);
    }

    static void Round(Ink ink, Pen pen, Vector2 middle, float x, float y)
    {
        var points = new Vector2[13];
        for (int i = 0; i < points.Length; i++) points[i] = middle + V(Mathf.Cos(i * Mathf.PI / 6f) * x, Mathf.Sin(i * Mathf.PI / 6f) * y);
        Bow(ink, pen, points);
    }
}
