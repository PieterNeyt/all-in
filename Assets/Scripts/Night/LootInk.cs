using System;
using System.Collections.Generic;
using UnityEngine;

// The ink drawings of what goes into a slot. All fit in a square of 36 around the middle, as in HudThings.
public static class LootInk
{
    const int Frames = 3;

    static readonly Pen Dark = new Pen { Color = Paper.Ink }, Red = new Pen { Color = Paper.Red }, Pale = new Pen { Color = Paper.Edge }, Moss = new Pen { Color = new Color32(74, 104, 38, 255) }, Blue = new Pen { Color = new Color32(44, 72, 146, 255) };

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
        // The heart again, with twigs where the veins were.
        { Good.WoodHeart, ink =>
        {
            Bow(ink, Red, V(0f, 6f), V(-7f, 11f), V(-12f, 4f), V(-6f, -7f), V(1f, -15f));
            Bow(ink, Red, V(0f, 6f), V(7f, 10f), V(11f, 3f), V(8f, -7f), V(1f, -15f));
            Path(ink, Dark, V(-3f, 8f), V(-6f, 17f), V(-11f, 15f));
            Path(ink, Dark, V(-5f, 13f), V(-1f, 17f));
            Path(ink, Dark, V(3f, 8f), V(6f, 14f), V(12f, 17f));
            Bow(ink, Dark, V(-7f, 2f), V(-3f, -2f), V(-2f, -8f));
            Bow(ink, Dark, V(6f, 3f), V(4f, -3f), V(3f, -10f));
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
        { Good.Wedge, ink =>
        {
            Path(ink, Dark, V(-15f, -8f), V(15f, -8f), V(15f, 6f), V(-15f, -8f));
            Path(ink, Dark, V(-4f, -4f), V(12f, 3f));
            Bow(ink, Red, V(15f, 0f), V(18f, 7f), V(13f, 11f), V(11f, 4f));
        } },
        { Good.Mouse, ink =>
        {
            Path(ink, Dark, V(-14f, -8f), V(16f, -8f), V(12f, 0f), V(3f, 6f), V(-8f, 5f), V(-14f, -8f));
            Bow(ink, Dark, V(5f, 5f), V(3f, 12f), V(9f, 11f), V(9f, 3f));
            Bow(ink, Dark, V(-14f, -7f), V(-22f, -4f), V(-20f, 4f), V(-25f, 6f));
            Path(ink, Red, V(-4f, 6f), V(-4f, 12f), V(-8f, 15f), V(0f, 15f), V(-4f, 12f));
        } },
        { Good.Yarn, ink =>
        {
            Bow(ink, Red, V(-11f, 0f), V(-11f, 15f), V(11f, 15f), V(11f, 0f));
            Bow(ink, Red, V(11f, 0f), V(11f, -15f), V(-11f, -15f), V(-11f, 0f));
            Bow(ink, Red, V(-10f, 4f), V(-3f, -2f), V(3f, 8f), V(10f, 4f));
            Bow(ink, Red, V(-9f, -5f), V(-2f, -10f), V(3f, 1f), V(10f, -4f));
            Bow(ink, Red, V(4f, -11f), V(12f, -15f), V(18f, -8f), V(24f, -12f));
        } },
        { Good.Chalk, ink =>
        {
            Path(ink, Dark, V(-10f, 4f), V(8f, 13f), V(11f, 8f), V(-7f, -1f), V(-10f, 4f));
            Bow(ink, Red, V(-10f, 1f), V(-18f, -4f), V(-2f, -8f), V(-9f, -13f));
            Bow(ink, Red, V(-9f, -13f), V(0f, -17f), V(6f, -5f), V(14f, -11f));
        } },
        { Good.LonelyHeart, ink =>
        {
            Path(ink, Dark, V(-13f, -14f), V(13f, -14f), V(13f, 10f), V(9f, 13f), V(-9f, 13f), V(-13f, 10f), V(-13f, -14f));
            Path(ink, Dark, V(-10f, 13f), V(-10f, 17f), V(10f, 17f), V(10f, 13f));
            Bow(ink, Red, V(0f, 3f), V(-3f, 10f), V(-12f, 6f), V(0f, -9f));
            Bow(ink, Red, V(0f, 3f), V(3f, 10f), V(12f, 6f), V(0f, -9f));
        } },
        { Good.Tonic, ink =>
        {
            Path(ink, Dark, V(-8f, -13f), V(8f, -13f), V(8f, 4f), V(3f, 8f), V(3f, 13f), V(-3f, 13f), V(-3f, 8f), V(-8f, 4f), V(-8f, -13f));
            Bow(ink, Red, V(0f, 3f), V(5f, -5f), V(3f, -8f), V(0f, -8f));
            Bow(ink, Red, V(0f, 3f), V(-5f, -5f), V(-3f, -8f), V(0f, -8f));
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
        { Good.GoldTooth, ink =>
        {
            Bow(ink, Dark, V(-9f, 13f), V(-12f, 4f), V(-8f, -4f), V(-6f, -16f), V(-1f, -6f), V(4f, -6f), V(8f, -16f), V(10f, -4f), V(13f, 4f), V(9f, 13f), V(1f, 10f), V(-9f, 13f));
            Path(ink, Red, V(-6f, 6f), V(-4f, 0f));
            foreach (float x in new[] { -12f, 0f, 12f }) Path(ink, Red, V(x, 16f), V(x * 1.2f, 19f));
        } },
        { Good.Brew, ink =>
        {
            Bow(ink, Dark, V(-14f, 2f), V(-10f, -11f), V(10f, -11f), V(14f, 2f));
            Path(ink, Dark, V(-14f, 2f), V(14f, 2f));
            foreach (float x in new[] { -6f, 1f, 8f }) Bow(ink, Red, V(x, 5f), V(x - 3f, 9f), V(x + 2f, 12f), V(x - 1f, 17f));
        } },
        { Good.GreenShroom, ink => Shroom(ink, Moss, 12f, 13f) },
        { Good.BlueShroom, ink => Shroom(ink, Blue, 8f, 19f) },
        { Good.RedShroom, ink => Shroom(ink, Red, 16f, 9f) },
        // Their shapes are all that the witch book has to tell them apart.
        { Good.Salt, ink =>
        {
            Bow(ink, Dark, V(-15f, 0f), V(-11f, -14f), V(11f, -14f), V(15f, 0f));
            Path(ink, Dark, V(-17f, 0f), V(17f, 0f));
            Path(ink, Dark, V(-13f, 1f), V(-3f, 12f), V(3f, 11f), V(13f, 1f));
            foreach (Vector2 grain in new[] { V(-6f, 4f), V(0f, 7f), V(5f, 3f) }) Path(ink, Red, grain, grain + V(1.5f, 1.5f));
        } },
        { Good.ToadSweat, ink =>
        {
            Round(ink, Dark, V(0f, -5f), 12f, 11f);
            Path(ink, Dark, V(-4f, 6f), V(-4f, 13f), V(4f, 13f), V(4f, 6f));
            Path(ink, Dark, V(-3f, 13f), V(-3f, 17f), V(3f, 17f), V(3f, 13f));
            Bow(ink, Red, V(-11f, -4f), V(-4f, -2f), V(4f, -6f), V(11f, -4f));
        } },
        { Good.ColdMoon, ink =>
        {
            Path(ink, Dark, V(-6f, -17f), V(-6f, 6f), V(-3f, 10f), V(-3f, 14f), V(3f, 14f), V(3f, 10f), V(6f, 6f), V(6f, -17f), V(-6f, -17f));
            Round(ink, Dark, V(0f, 16f), 2.5f, 2f);
            Bow(ink, Red, V(2f, 1f), V(-3f, -3f), V(-3f, -7f), V(2f, -11f), V(-0.5f, -5f), V(2f, 1f));
        } },
        { Good.WidowsBlush, ink =>
        {
            Path(ink, Dark, V(-3f, 13f), V(-3f, 5f), V(-15f, -14f), V(15f, -14f), V(3f, 5f), V(3f, 13f), V(-3f, 13f));
            Path(ink, Dark, V(-2f, 13f), V(-2f, 17f), V(2f, 17f), V(2f, 13f));
            Path(ink, Red, V(-10f, -6f), V(10f, -6f));
        } },
        { Good.Nightshade, ink =>
        {
            Bow(ink, Dark, V(0f, -17f), V(-1f, 0f), V(-7f, 12f));
            Bow(ink, Dark, V(0f, -6f), V(6f, 2f), V(8f, 10f));
            foreach (Vector2 berry in new[] { V(-12f, 5f), V(-4f, 5f), V(5f, 3f), V(12f, 4f), V(8f, -4f) }) Round(ink, Red, berry, 3.2f, 3.2f);
            Bow(ink, Dark, V(-7f, 12f), V(-14f, 17f), V(-1f, 17f), V(-7f, 12f));
            Bow(ink, Dark, V(-1f, -8f), V(-13f, -6f), V(-11f, -13f), V(-1f, -8f));
        } },
        { Good.Thistle, ink =>
        {
            Path(ink, Dark, V(0f, -17f), V(0f, -4f));
            Round(ink, Dark, V(0f, 3f), 6f, 6f);
            for (int i = 0; i < 9; i++)
            {
                float a = (-20f + i * 27.5f) * Mathf.Deg2Rad;
                Path(ink, i > 1 && i < 7 ? Red : Dark, V(Mathf.Cos(a) * 7f, 3f + Mathf.Sin(a) * 7f), V(Mathf.Cos(a) * 14f, 3f + Mathf.Sin(a) * 14f));
            }
            Path(ink, Dark, V(0f, -11f), V(-9f, -7f), V(-6f, -11f), V(-11f, -14f), V(0f, -14f));
        } },
        { Good.Knuckles, ink =>
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Path(ink, Dark, V(side * -10f, -13f), V(side * 8f, 11f));
                Path(ink, Dark, V(side * -7f, -15f), V(side * 11f, 9f));
                foreach (float end in new[] { -1f, 1f }) foreach (float off in new[] { -2.5f, 2.5f }) Round(ink, Dark, V(side * end * 10.5f + side * off, end * 13f - off * 0.8f - 1f), 2.8f, 2.8f);
            }
            Path(ink, Red, V(-6f, 0f), V(6f, -3f));
            Path(ink, Red, V(-6f, -3f), V(6f, 0f));
        } },
        { Good.Tail, ink =>
        {
            Bow(ink, Dark, V(-14f, -9f), V(-6f, -15f), V(5f, -10f), V(4f, 0f), V(-3f, 6f), V(1f, 14f), V(12f, 14f));
            Bow(ink, Dark, V(-10f, -2f), V(-5f, -7f), V(-1f, -6f), V(-3f, 0f), V(-9f, 6f), V(-3f, 17f), V(12f, 14f));
            Round(ink, Red, V(-12f, -5.5f), 2.5f, 4f);
            foreach (Vector2 at in new[] { V(1f, -10f), V(-1f, 1f), V(-6f, 8f) }) Path(ink, Dark, at, at + V(3f, 3f));
        } },
        { Good.Torch, ink =>
        {
            Path(ink, Dark, V(-16f, -3f), V(3f, -3f), V(8f, -7f), V(8f, 7f), V(3f, 3f), V(-16f, 3f), V(-16f, -3f));
            foreach (float y in new[] { -8f, 0f, 8f }) Path(ink, Red, V(11f, y * 0.7f), V(17f, y));
        } },
        { Good.Compass, ink =>
        {
            Round(ink, Dark, V(0f, -3f), 13f, 13f);
            Round(ink, Dark, V(0f, 14f), 2.5f, 2.5f);
            Path(ink, Red, V(-3f, -4f), V(7f, 7f), V(1f, -5f), V(-3f, -4f));
            Path(ink, Dark, V(-1f, -5f), V(-7f, -11f));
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
        { Good.EyePen, ink =>
        {
            Path(ink, Dark, V(-16f, -13f), V(-5f, -4f));
            Path(ink, Dark, V(5f, 4f), V(15f, 12f), V(17f, 9f), V(7f, 1f));
            Round(ink, Dark, V(0f, 0f), 7f, 7f);
            Round(ink, Red, V(0f, 1f), 2.5f, 2.5f);
            Path(ink, Dark, V(-16f, -13f), V(-9f, -10f), V(-11f, -7f), V(-16f, -13f));
        } },
        { Good.EyeBook, ink =>
        {
            Path(ink, Dark, V(-12f, 16f), V(12f, 16f), V(12f, -16f), V(-12f, -16f), V(-12f, 16f));
            Path(ink, Dark, V(-8f, 16f), V(-8f, -16f));
            Bow(ink, Dark, V(-5f, 1f), V(2f, 7f), V(10f, 1f));
            Bow(ink, Dark, V(-5f, 1f), V(2f, -5f), V(10f, 1f));
            Round(ink, Red, V(2.5f, 1f), 2.5f, 2.5f);
            Path(ink, Red, V(1f, -6f), V(1f, -12f));
        } },
        { Good.Goblet, ink =>
        {
            Bow(ink, Dark, V(-10f, 16f), V(-11f, 6f), V(-5f, 0f), V(5f, 0f), V(11f, 6f), V(10f, 16f));
            Path(ink, Dark, V(-10f, 16f), V(10f, 16f));
            Path(ink, Dark, V(0f, -1f), V(0f, -12f));
            Path(ink, Dark, V(-8f, -15f), V(8f, -15f), V(0f, -11f), V(-8f, -15f));
            Round(ink, Red, V(-4f, 8f), 2.5f, 2.5f);
            Round(ink, Red, V(4f, 8f), 2.5f, 2.5f);
            Path(ink, Dark, V(-3f, 2f), V(3f, 2f));
        } },
        { Good.ServedHand, ink =>
        {
            Round(ink, Dark, V(0f, -10f), 17f, 5f);
            Bow(ink, Dark, V(-9f, -9f), V(-9f, 0f), V(-6f, 4f), V(6f, 4f), V(8f, -9f));
            Path(ink, Dark, V(-5f, 4f), V(-6f, 14f));
            Path(ink, Dark, V(-1.5f, 4f), V(-1.5f, 17f));
            Path(ink, Dark, V(2.5f, 4f), V(3f, 15f));
            Path(ink, Dark, V(6f, 3f), V(8f, 10f));
            Path(ink, Dark, V(-9f, -1f), V(-14f, 5f));
            Bow(ink, Red, V(-8f, -8f), V(0f, -11f), V(7f, -8f));
        } },
        { Good.IronMask, ink =>
        {
            Bow(ink, Dark, V(-11f, 8f), V(-8f, 15f), V(0f, 17f), V(8f, 15f), V(11f, 8f), V(9f, -8f), V(4f, -16f), V(-4f, -16f), V(-9f, -8f), V(-11f, 8f));
            Path(ink, Red, V(-7f, 5f), V(-2f, 4f));
            Path(ink, Red, V(2f, 4f), V(7f, 5f));
            Path(ink, Dark, V(-4f, -6f), V(4f, -6f));
            Path(ink, Dark, V(-4f, -10f), V(4f, -10f));
            Path(ink, Dark, V(-2f, -4f), V(-2f, -12f));
            Path(ink, Dark, V(2f, -4f), V(2f, -12f));
            Path(ink, Dark, V(-11f, 8f), V(-16f, 8f));
            Path(ink, Dark, V(11f, 8f), V(16f, 8f));
        } },
        { Good.RingFinger, ink =>
        {
            Bow(ink, Dark, V(-16f, -9f), V(-4f, -2f), V(6f, 3f), V(14f, 10f), V(17f, 6f), V(9f, -3f), V(-3f, -8f), V(-13f, -14f));
            Path(ink, Dark, V(10f, 7f), V(14f, 10f), V(17f, 6f));
            Round(ink, Dark, V(-5f, -5f), 4f, 6f);
            Round(ink, Red, V(-8f, 3f), 2.5f, 2.5f);
            Path(ink, Red, V(-16f, -9f), V(-13f, -14f));
        } },
        { Good.Proof, ink =>
        {
            Bow(ink, Dark, V(-16f, -9f), V(-6f, -2f), V(2f, 3f), V(8f, 9f), V(11f, 5f), V(5f, -3f), V(-5f, -8f), V(-13f, -14f));
            Path(ink, Red, V(-16f, -9f), V(-13f, -14f));
            Path(ink, Dark, V(-4f, -5f), V(2f, -11f));
            Path(ink, Dark, V(2f, -9f), V(6f, -7f), V(16f, -11f), V(13f, -18f), V(3f, -14f), V(2f, -9f));
        } },
        { Good.Toad, ink =>
        {
            Bow(ink, Dark, V(-13f, -8f), V(-13f, 3f), V(-8f, 8f), V(8f, 8f), V(13f, 3f), V(13f, -8f), V(0f, -11f), V(-13f, -8f));
            Round(ink, Dark, V(-7f, 10f), 4f, 4f);
            Round(ink, Dark, V(7f, 10f), 4f, 4f);
            Round(ink, Red, V(-7f, 10f), 1.2f, 1.2f);
            Round(ink, Red, V(7f, 10f), 1.2f, 1.2f);
            Bow(ink, Dark, V(-9f, 1f), V(0f, -3f), V(9f, 1f));
            Path(ink, Dark, V(-12f, -7f), V(-17f, -13f), V(-10f, -12f));
            Path(ink, Dark, V(12f, -7f), V(17f, -13f), V(10f, -12f));
        } },
        { Good.Hourglass, ink =>
        {
            Path(ink, Dark, V(-10f, 16f), V(10f, 16f));
            Path(ink, Dark, V(-10f, -16f), V(10f, -16f));
            Bow(ink, Dark, V(-8f, 16f), V(-7f, 6f), V(0f, 0f), V(-7f, -6f), V(-8f, -16f));
            Bow(ink, Dark, V(8f, 16f), V(7f, 6f), V(0f, 0f), V(7f, -6f), V(8f, -16f));
            Path(ink, Red, V(0f, 2f), V(0f, -9f));
            Bow(ink, Red, V(-6f, -14f), V(0f, -9f), V(6f, -14f));
        } },
        { Good.HairySoap, ink =>
        {
            Round(ink, Dark, V(0f, -6f), 17f, 8f);
            Bow(ink, Dark, V(-10f, -6f), V(-10f, 2f), V(-5f, 4f), V(6f, 4f), V(11f, 1f), V(10f, -6f), V(0f, -9f), V(-10f, -6f));
            Bow(ink, Red, V(-6f, 3f), V(-12f, 10f), V(-4f, 13f), V(0f, 5f), V(6f, 9f), V(4f, 16f));
            Bow(ink, Red, V(2f, 3f), V(9f, 8f), V(14f, 4f), V(15f, -3f));
        } },
        { Good.Thumbscrew, ink =>
        {
            Path(ink, Dark, V(-15f, 3f), V(15f, 3f));
            Path(ink, Dark, V(-15f, -9f), V(15f, -9f));
            Path(ink, Dark, V(-12f, 7f), V(-12f, -13f));
            Path(ink, Dark, V(12f, 7f), V(12f, -13f));
            Path(ink, Dark, V(0f, 3f), V(0f, 12f));
            Round(ink, Dark, V(-4f, 14f), 4f, 2.5f);
            Round(ink, Dark, V(4f, 14f), 4f, 2.5f);
            Path(ink, Red, V(-7f, -9f), V(-5f, -4f), V(-3f, -9f));
            Path(ink, Red, V(3f, -9f), V(5f, -4f), V(7f, -9f));
            Path(ink, Red, V(0f, 2f), V(0f, -4f));
        } },
        { Good.HandMirror, ink =>
        {
            Round(ink, Dark, V(0f, 6f), 10f, 11f);
            Round(ink, Dark, V(0f, 6f), 7f, 8f);
            Path(ink, Dark, V(-2f, -5f), V(-2f, -17f), V(2f, -17f), V(2f, -5f));
            Path(ink, Red, V(-4f, 10f), V(1f, 5f), V(-1f, 3f), V(4f, -1f));
        } },
        { Good.RestlessBottle, ink =>
        {
            Path(ink, Dark, V(-4f, 11f), V(-9f, 5f), V(-9f, -16f), V(9f, -16f), V(9f, 5f), V(4f, 11f));
            Path(ink, Dark, V(-4f, 16f), V(-4f, 11f), V(4f, 11f), V(4f, 16f), V(-4f, 16f));
            Bow(ink, Red, V(-3f, -12f), V(5f, -9f), V(3f, -4f), V(-5f, -2f), V(-3f, 3f), V(3f, 4f));
            Round(ink, Red, V(3f, 4f), 1.5f, 1.5f);
        } },
        { Good.Wine, ink =>
        {
            Path(ink, Dark, V(-3f, 16f), V(-3f, 7f), V(-7f, 2f), V(-7f, -16f), V(7f, -16f), V(7f, 2f), V(3f, 7f), V(3f, 16f), V(-3f, 16f));
            Path(ink, Red, V(-7f, -2f), V(7f, -2f));
            Path(ink, Red, V(-7f, -11f), V(7f, -11f));
            Path(ink, Red, V(-3f, -4f), V(-3f, -9f));
            Path(ink, Red, V(0f, -4f), V(0f, -9f));
            Path(ink, Red, V(3f, -4f), V(3f, -9f));
        } },
        { Good.Rat, ink =>
        {
            Bow(ink, Dark, V(-4f, -9f), V(-10f, -4f), V(-9f, 4f), V(0f, 5f), V(7f, 1f), V(8f, -9f), V(-4f, -9f));
            Path(ink, Dark, V(-8f, 3f), V(-17f, 9f), V(-6f, 5f));
            Path(ink, Dark, V(-9f, -2f), V(-17f, -5f), V(-8f, -7f));
            Bow(ink, Red, V(8f, -7f), V(15f, -9f), V(16f, -1f), V(12f, 6f));
            Round(ink, Dark, V(-7f, 7f), 2f, 2.5f);
            Path(ink, Dark, V(-13f, 7.5f), V(-12f, 7f));
            Path(ink, Dark, V(-13f, -4f), V(-12f, -4f));
            Path(ink, Dark, V(-4f, -9f), V(-6f, -13f));
            Path(ink, Dark, V(5f, -9f), V(6f, -13f));
        } },
        { Good.GraveCrown, ink =>
        {
            Path(ink, Dark, V(-13f, -10f), V(-15f, 8f), V(-8f, 0f), V(0f, 13f), V(8f, 0f), V(15f, 8f), V(13f, -10f), V(-13f, -10f));
            Path(ink, Dark, V(-13f, -5f), V(13f, -5f));
            Bow(ink, Red, V(-15f, -7f), V(-5f, -9f), V(3f, -3f), V(14f, -8f));
            Round(ink, Red, V(0f, 15f), 1.8f, 1.8f);
        } },
        { Good.FingerInkpot, ink =>
        {
            Path(ink, Dark, V(-11f, -4f), V(-13f, -15f), V(13f, -15f), V(11f, -4f), V(-11f, -4f));
            Path(ink, Dark, V(-6f, -4f), V(-6f, 0f), V(6f, 0f), V(6f, -4f));
            Bow(ink, Dark, V(-3f, 0f), V(-3f, 9f), V(0f, 15f), V(5f, 17f), V(4f, 9f), V(3f, 0f));
            Path(ink, Dark, V(-3f, 7f), V(3f, 6f));
            Bow(ink, Red, V(-8f, -4f), V(-8f, -8f), V(-7f, -11f));
            Path(ink, Red, V(2f, 14f), V(6f, 18f));
        } },
        { Good.Razor, ink =>
        {
            Path(ink, Dark, V(0f, -6f), V(-16f, -11f), V(-15f, -15f), V(1f, -10f), V(0f, -6f));
            Path(ink, Dark, V(-1f, -7f), V(3f, 14f), V(12f, 12f), V(6f, -9f), V(-1f, -7f));
            Path(ink, Red, V(12f, 12f), V(6f, -9f));
            Path(ink, Red, V(13f, 2f), V(15f, -3f));
        } },
        { Good.Axe, ink =>
        {
            Path(ink, Dark, V(-5f, 17f), V(5f, -17f));
            Path(ink, Dark, V(-2f, 17f), V(8f, -16f));
            Path(ink, Dark, V(-3f, 13f), V(-15f, 16f), V(-13f, -3f), V(-1f, 4f));
            Bow(ink, Dark, V(1f, 13f), V(7f, 14f), V(6f, 8f), V(3f, 6f));
            Bow(ink, Red, V(-15f, 16f), V(-17f, 7f), V(-13f, -3f));
        } },
        { Good.Urn, ink =>
        {
            Bow(ink, Dark, V(-6f, 9f), V(-12f, 3f), V(-8f, -8f), V(-5f, -15f));
            Bow(ink, Dark, V(6f, 9f), V(12f, 3f), V(8f, -8f), V(5f, -15f));
            Path(ink, Dark, V(-7f, -16f), V(7f, -16f));
            Path(ink, Dark, V(-8f, 10f), V(8f, 10f));
            Bow(ink, Dark, V(-7f, 10f), V(-4f, 15f), V(4f, 15f), V(7f, 10f));
            Bow(ink, Dark, V(-11f, 5f), V(-17f, 4f), V(-15f, -3f), V(-10f, -3f));
            Bow(ink, Dark, V(11f, 5f), V(17f, 4f), V(15f, -3f), V(10f, -3f));
            Path(ink, Red, V(0f, 4f), V(0f, -7f));
            Path(ink, Red, V(-4f, 0f), V(4f, 0f));
        } },
        { Good.Sceptre, ink =>
        {
            Path(ink, Dark, V(-13f, -16f), V(3f, 4f));
            Path(ink, Dark, V(-10f, -17f), V(6f, 2f));
            Path(ink, Dark, V(0f, 6f), V(8f, 0f));
            Round(ink, Red, V(9f, 8f), 6f, 6f);
            Path(ink, Dark, V(4f, 8f), V(5f, 15f));
            Path(ink, Dark, V(8f, 8f), V(10f, 17f));
            Path(ink, Dark, V(12f, 6f), V(16f, 13f));
        } },
        { Good.Cane, ink =>
        {
            Path(ink, Dark, V(-1f, 8f), V(-1f, -17f));
            Path(ink, Dark, V(2f, 8f), V(2f, -17f));
            Bow(ink, Dark, V(3f, 8f), V(7f, 11f), V(5f, 16f), V(-2f, 17f), V(-8f, 13f), V(-17f, 8f), V(-7f, 8f), V(-1f, 7f));
            Round(ink, Red, V(0f, 12f), 1.8f, 1.8f);
            Path(ink, Dark, V(-2f, 3f), V(4f, 3f));
        } },
        { Good.Portrait, ink =>
        {
            Round(ink, Dark, V(0f, 0f), 13f, 17f);
            Round(ink, Dark, V(0f, 0f), 10f, 13f);
            Round(ink, Dark, V(0f, 3f), 4f, 5f);
            Bow(ink, Dark, V(-7f, -9f), V(-4f, -4f), V(4f, -4f), V(7f, -9f));
            Path(ink, Red, V(-2f, 3f), V(-2f, -2f));
            Path(ink, Red, V(2f, 3f), V(2f, -2f));
        } },
        { Good.Wig, ink =>
        {
            Bow(ink, Dark, V(-9f, 2f), V(-9f, 13f), V(0f, 17f), V(9f, 13f), V(9f, 2f));
            Round(ink, Dark, V(-11f, 0f), 3.5f, 3f);
            Round(ink, Dark, V(-11f, -6f), 3.5f, 3f);
            Round(ink, Dark, V(-11f, -12f), 3.5f, 3f);
            Round(ink, Dark, V(11f, 0f), 3.5f, 3f);
            Round(ink, Dark, V(11f, -6f), 3.5f, 3f);
            Round(ink, Dark, V(11f, -12f), 3.5f, 3f);
            Path(ink, Dark, V(0f, 17f), V(0f, 9f));
            Bow(ink, Red, V(-4f, 11f), V(-3f, 5f), V(-4f, 1f));
        } },
        { Good.Lantern, ink =>
        {
            Path(ink, Dark, V(-9f, 5f), V(-9f, -15f), V(9f, -15f), V(9f, 5f), V(-9f, 5f));
            Path(ink, Dark, V(-11f, 5f), V(0f, 12f), V(11f, 5f));
            Round(ink, Dark, V(0f, 15f), 3f, 3f);
            Path(ink, Dark, V(-4f, 5f), V(-4f, -15f));
            Path(ink, Dark, V(4f, 5f), V(4f, -15f));
            Path(ink, Dark, V(-2f, -13f), V(-2f, -6f), V(2f, -6f), V(2f, -13f));
            Path(ink, Red, V(0f, -5f), V(0f, 1f));
        } },
        { Good.Spectacles, ink =>
        {
            Round(ink, Dark, V(-8f, -2f), 7f, 7f);
            Round(ink, Dark, V(8f, -2f), 7f, 7f);
            Bow(ink, Dark, V(-2f, 0f), V(0f, 2f), V(2f, 0f));
            Bow(ink, Dark, V(-15f, 0f), V(-16f, 9f), V(-10f, 14f));
            Bow(ink, Dark, V(15f, 0f), V(16f, 9f), V(10f, 14f));
            Bow(ink, Red, V(4f, -2f), V(8f, -5f), V(12f, -2f));
            Path(ink, Red, V(6f, -4f), V(5f, -7f));
            Path(ink, Red, V(10f, -4f), V(11f, -7f));
        } },
        { Good.Paintbox, ink =>
        {
            Path(ink, Dark, V(-15f, 0f), V(15f, 0f), V(15f, -13f), V(-15f, -13f), V(-15f, 0f), V(-12f, 15f), V(12f, 15f), V(15f, 0f));
            Round(ink, Red, V(-9f, -6.5f), 3f, 3f);
            Round(ink, Red, V(0f, -6.5f), 3f, 3f);
            Round(ink, Red, V(9f, -6.5f), 3f, 3f);
            Path(ink, Red, V(-2f, 5f), V(-4f, 10f));
            Path(ink, Red, V(0f, 5f), V(0f, 12f));
            Path(ink, Red, V(2f, 5f), V(4f, 10f));
        } },
        { Good.Gavel, ink =>
        {
            Path(ink, Dark, V(-14f, 8f), V(-4f, 17f), V(5f, 7f), V(-5f, -2f), V(-14f, 8f));
            Path(ink, Dark, V(-1f, 3f), V(14f, -12f));
            Path(ink, Dark, V(1f, 5f), V(16f, -10f), V(14f, -12f));
            Path(ink, Dark, V(-15f, -13f), V(3f, -13f), V(3f, -16f), V(-15f, -16f), V(-15f, -13f));
            Bow(ink, Red, V(-13f, 5f), V(-14f, 0f), V(-12f, -4f));
        } },
        { Good.Perfume, ink =>
        {
            Path(ink, Dark, V(-7f, 1f), V(-13f, -8f), V(-8f, -16f), V(4f, -16f), V(9f, -8f), V(3f, 1f), V(-7f, 1f));
            Path(ink, Dark, V(-5f, 1f), V(-5f, 7f), V(1f, 7f), V(1f, 1f));
            Bow(ink, Dark, V(1f, 5f), V(9f, 10f), V(14f, 4f));
            Round(ink, Red, V(14f, -1f), 3.5f, 5f);
            Path(ink, Red, V(-11f, -7f), V(7f, -7f));
        } },
        { Good.Cogwheel, ink =>
        {
            Round(ink, Dark, V(0f, 0f), 11f, 11f);
            Round(ink, Dark, V(0f, 0f), 3f, 3f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                Path(ink, i == 3 ? Red : Dark, V(Mathf.Cos(a - 0.15f) * 11f, Mathf.Sin(a - 0.15f) * 11f), V(Mathf.Cos(a) * 17f, Mathf.Sin(a) * 17f), V(Mathf.Cos(a + 0.15f) * 11f, Mathf.Sin(a + 0.15f) * 11f));
                if (i % 2 == 0) Path(ink, Dark, V(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f), V(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f));
            }
        } },
        { Good.Mortar, ink =>
        {
            Bow(ink, Dark, V(-12f, 3f), V(-10f, -9f), V(-5f, -12f), V(5f, -12f), V(10f, -9f), V(12f, 3f));
            Path(ink, Dark, V(-14f, 3f), V(14f, 3f));
            Path(ink, Dark, V(-7f, -15f), V(7f, -15f));
            Path(ink, Dark, V(0f, 4f), V(7f, 14f));
            Path(ink, Dark, V(4f, 4f), V(10f, 12f));
            Round(ink, Dark, V(7f, 16f), 2.5f, 2.5f);
            Round(ink, Dark, V(11f, 13.5f), 2.5f, 2.5f);
            Bow(ink, Red, V(-9f, 3f), V(-8f, -2f), V(-9f, -6f));
        } },
        { Good.Signet, ink =>
        {
            Round(ink, Dark, V(0f, -5f), 10f, 10f);
            Round(ink, Dark, V(0f, -5f), 7f, 7f);
            Path(ink, Dark, V(-8f, 5f), V(-6f, 14f), V(6f, 14f), V(8f, 5f), V(-8f, 5f));
            Path(ink, Red, V(-4f, 11f), V(-3f, 7f), V(3f, 7f), V(4f, 11f), V(0f, 8f), V(-4f, 11f));
        } },
        { Good.Medal, ink =>
        {
            Path(ink, Dark, V(-7f, 17f), V(-5f, 4f), V(5f, 4f), V(7f, 17f), V(-7f, 17f));
            Path(ink, Red, V(-2f, 17f), V(-1.5f, 4f));
            Path(ink, Red, V(2f, 17f), V(1.5f, 4f));
            Path(ink, Dark, V(0f, 4f), V(3f, -3f), V(11f, -5f), V(5f, -9f), V(7f, -17f), V(0f, -12f), V(-7f, -17f), V(-5f, -9f), V(-11f, -5f), V(-3f, -3f), V(0f, 4f));
            Round(ink, Red, V(0f, -7f), 2.5f, 2.5f);
        } },
        { Good.BabyShoe, ink =>
        {
            Bow(ink, Dark, V(-10f, 13f), V(-9f, 3f), V(-12f, -5f), V(-12f, -12f));
            Path(ink, Dark, V(-10f, 13f), V(2f, 13f));
            Bow(ink, Dark, V(2f, 13f), V(3f, 3f), V(11f, 0f), V(16f, -5f), V(15f, -12f));
            Path(ink, Dark, V(-13f, -12f), V(16f, -12f));
            Path(ink, Dark, V(-13f, -15f), V(16f, -15f));
            Path(ink, Dark, V(1f, 7f), V(6f, 4f));
            Path(ink, Dark, V(1f, 3f), V(8f, 0f));
            Path(ink, Red, V(-6f, 15f), V(-5f, 18f));
            Path(ink, Red, V(-1f, 15f), V(-1f, 18f));
        } },
        { Good.GoldOrange, ink =>
        {
            Bow(ink, Dark, V(-11f, -1f), V(-10f, -11f), V(0f, -14f), V(10f, -11f), V(11f, -1f));
            Path(ink, Dark, V(-11f, -1f), V(-19f, 5f), V(-15f, -4f), V(-11f, -1f));
            Path(ink, Dark, V(11f, -1f), V(19f, 5f), V(15f, -4f), V(11f, -1f));
            Bow(ink, Red, V(-9f, -1f), V(-8f, 8f), V(0f, 12f), V(8f, 8f), V(9f, -1f));
            Bow(ink, Red, V(-3f, -1f), V(-3f, 6f), V(0f, 12f));
            Bow(ink, Red, V(3f, -1f), V(3f, 6f), V(0f, 12f));
            Path(ink, Dark, V(-6f, -16f), V(6f, -16f));
        } },
        { Good.Collar, ink =>
        {
            Round(ink, Dark, V(0f, 6f), 8f, 3f);
            Path(ink, Dark, V(-8f, 6f), V(-19f, -5f), V(-9f, -1f), V(-6f, -13f), V(0f, -2f), V(6f, -13f), V(9f, -1f), V(19f, -5f), V(8f, 6f));
            foreach (Vector2 bell in new[] { V(-19f, -8f), V(-6f, -16f), V(6f, -16f), V(19f, -8f) }) Round(ink, Dark, bell, 2.5f, 2.5f);
            Round(ink, Red, V(0f, 9f), 5f, 2f);
            Path(ink, Red, V(-2f, 3f), V(-2f, -1f));
            Path(ink, Red, V(3f, 3f), V(3f, 0f));
        } },
        { Good.Violin, ink =>
        {
            Bow(ink, Dark, V(-3f, 2f), V(-9f, 3f), V(-8f, -4f), V(-5f, -6f), V(-12f, -9f), V(-10f, -18f), V(0f, -18f));
            Bow(ink, Dark, V(3f, 2f), V(9f, 3f), V(8f, -4f), V(5f, -6f), V(12f, -9f), V(10f, -18f), V(0f, -18f));
            Path(ink, Dark, V(-1.5f, 2f), V(-1.5f, 17f), V(1.5f, 17f), V(1.5f, 2f));
            Path(ink, Dark, V(-3f, -9f), V(3f, -9f));
            Path(ink, Dark, V(0f, 17f), V(0f, -14f));
            for (int i = 0; i < 4; i++) Path(ink, Red, V(12f, 6f + i * 2.5f), V(3f, 7f + i * 2f), V(-3f, 6f + i * 2f));
            Path(ink, Red, V(12f, 6f), V(19f, 9f), V(12f, 13.5f));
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

    // Among what is written: the middle of the drawing, and how large one unit is.
    public static void Add(Ink to, Good what, Vector2 middle, float size)
    {
        var drawn = new Ink(50);
        All[what](drawn);
        int first = to.Points.Count;
        foreach (Vector3 point in drawn.Points) to.Points.Add(middle + (Vector2)point * size);
        foreach (int corner in drawn.Triangles) to.Triangles.Add(first + corner);
        // The colours of the paper on the screen, for ink that lies in the light of a room.
        foreach (Color color in drawn.Colors) to.Colors.Add(color.linear);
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

    // Wide is half the cap, high the whole of it.
    static void Shroom(Ink ink, Pen cap, float wide, float high)
    {
        Bow(ink, cap, V(-wide, -2f), V(-wide * 0.8f, high * 0.6f), V(0f, high), V(wide * 0.8f, high * 0.6f), V(wide, -2f));
        Path(ink, cap, V(-wide, -2f), V(wide, -2f));
        foreach (float x in new[] { -0.45f, 0.05f, 0.5f }) Round(ink, cap, V(wide * x, high * (0.55f - 0.4f * Mathf.Abs(x))), 1.3f, 1f);
        Bow(ink, Dark, V(-3f, -2f), V(-2f, -9f), V(-4f, -16f), V(4f, -16f), V(2f, -9f), V(3f, -2f));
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
