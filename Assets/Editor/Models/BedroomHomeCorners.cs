using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Everybody has a corner of his own, that fills up with the nights he played.
public static partial class Bedroom
{
    static readonly Paint Plastic = Paint.Of("#23262b", 0.35f), Dead = Paint.Of("#08090c", 0.8f), Cable = Paint.Of("#15161a", 0.3f), Thread = Paint.Of("#7c2320", 0.3f), Slipper = Paint.Of("#8a5a34", 0.05f).With(Pattern.Cloth, "#5f3c22", 1f), Sausage = Paint.Of("#7a3323", 0.45f),
        Straw = Paint.Of("#b08d4e", 0.08f).With(Pattern.Cloth, "#7d6233", 1f), Sky = Paint.Of("#6f8fa6", 0.1f), Late = Paint.Of("#1d2230", 0.1f), Powder = Paint.Of("#1f4f8c", 0.4f), Snow = Paint.Of("#dfe6ea", 0.7f), Pinkish = Paint.Of("#c98f72", 0.1f);

    // ---- The driver: whoever eats does not think. Next to the fire.

    static void BigOnes(Sculpt s, int level)
    {
        foreach (float side in Sides)
        {
            Quaternion way = Quaternion.Euler(0f, 78f + side * 9f, 0f);
            Vector3 at = V(4.08f, 0f, 1.62f + side * 0.09f);
            s.Box(Slipper.Times(0.5f), at + Vector3.up * 0.012f, V(0.052f, 0.011f, 0.145f), 0.01f, way, 2);
            HallFurniture.Soft(s, Slipper, 9, 13, (r, c) => { float a = (c - 0.5f) * Mathf.PI, wide = 0.055f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(r, 4f) * 0.9f)); return at + way * V(Mathf.Sin(a) * wide, 0.02f + Mathf.Cos(a) * (0.062f - 0.03f * r), 0.13f * r + 0.005f); }, (r, c) => 1f - 0.2f * r);
        }
        Tin(s, V(5.12f, 0f, 1.32f), Vector3.up, Beans);
        Tin(s, V(5.24f, 0f, 1.24f), Vector3.up, Fish);
        if (level >= 2)
        {
            // The pot of the kitchen. It was never on a list.
            Vector3 pot = V(4.62f, 0.053f, 3.33f);
            s.Lathe(Castle.Iron, pot, Vector3.up, 20, H(0f, 0f), H(0.1f, 0f), H(0.135f, 0.03f), H(0.14f, 0.15f), H(0.15f, 0.156f), H(0.13f, 0.156f), H(0.125f, 0.09f));
            s.Lathe(Beans.Times(0.7f), pot, Vector3.up, 20, H(0.128f, 0.105f), H(0f, 0.112f));
            s.Tube(Castle.Iron, Enumerable.Range(0, 11).Select(i => pot + V(0.14f * Mathf.Cos(i * Mathf.PI / 10f), 0.15f + 0.03f * Mathf.Sin(i * Mathf.PI / 10f), 0.13f * Mathf.Sin(i * Mathf.PI / 10f) + 0.01f)).ToArray(), _ => 0.005f, 6);
            s.Tube(Wood, 0.009f, 7, pot + V(-0.03f, 0.1f, 0.02f), pot + V(0.07f, 0.24f, -0.05f), pot + V(0.13f, 0.32f, -0.09f));
            for (int i = 0; i < 2; i++) Tin(s, V(5.16f + i * 0.09f, 0f, 1.42f - i * 0.02f), Vector3.up, i == 0 ? Peas : Beans);
            Tin(s, V(4.98f, 0.038f, 1.2f), V(-1f, 0f, -0.35f), Beans);
        }
        if (level >= 3)
        {
            // To dry, he says.
            Vector3 from = V(4.73f, 1.6f, 1.7f), to = V(4.73f, 1.6f, 3.36f);
            Line(s, from, to, 0.13f, 0.004f, 25);
            for (int i = 1; i < 9; i++)
            {
                Vector3 at = Hanging(from, to, 0.13f, i / 9f);
                s.Tube(Sausage.Times(R(0.85f, 1.15f)), new[] { at, at + V(-0.014f, -0.045f, 0.012f), at + V(-0.018f, -0.1f, 0.01f), at + V(-0.008f, -0.15f, -0.004f) }, t => 0.017f + 0.004f * Mathf.Sin(t * Mathf.PI), 9);
            }
            s.Lathe(Enamel, V(4.42f, 0f, 1.3f), Vector3.up, 18, H(0f, 0.004f), H(0.06f, 0.004f), H(0.11f, 0.024f), H(0.105f, 0.026f), H(0.058f, 0.009f), H(0f, 0.009f));
            s.Tube(Sausage, new[] { V(4.38f, 0.026f, 1.27f), V(4.42f, 0.027f, 1.3f), V(4.45f, 0.03f, 1.35f) }, _ => 0.016f, 8);
        }
        if (level < 4) return;
        for (int row = 0; row < 3; row++) for (int i = 0; i < 4 - row; i++) Tin(s, V(5.28f, 0.1f * row, 1.02f + i * 0.082f + row * 0.041f), Vector3.up, new[] { Beans, Fish, Peas }[(row * 2 + i) % 3], 0.1f, false);
        Puff(s, Mustard.Times(0.4f), V(4.12f, 0.1f, 3.62f), Quaternion.Euler(0f, 30f, 0f), V(0.32f, 0.1f, 0.3f), 0.06f);
        Says(s, Chalk, Blunt, V(4.94f, 1.98f, 2.55f), Quaternion.LookRotation(V(1f, -0.05f, 0f)), "KITCHEN", 0.0125f, 1f);
    }

    // ---- The nerd: there must be a signal somewhere. At the desk.

    static void Laptop(Sculpt s, Vector3 at, float turn)
    {
        int first = s.Count;
        s.Box(Plastic, V(0f, 0.01f, 0f), V(0.17f, 0.009f, 0.115f), 0.005f, null, 1);
        for (int row = 0; row < 4; row++) for (int i = 0; i < 11; i++) if (row != 2 || i != 7) s.Box(Dead, V(-0.14f + i * 0.028f, 0.02f, 0.06f - row * 0.03f), V(0.0115f, 0.002f, 0.0115f), 0.001f, null, 1);
        // Never again: a crack from corner to corner.
        Quaternion lid = Quaternion.Euler(17f, 0f, 0f);
        Vector3 hinge = V(0f, 0.018f, 0.115f);
        s.Box(Plastic, hinge + lid * V(0f, 0.112f, 0.004f), V(0.17f, 0.112f, 0.005f), 0.004f, lid, 1);
        s.Box(Dead, hinge + lid * V(0f, 0.115f, -0.0022f), V(0.157f, 0.097f, 0.001f), 0.0008f, lid, 1);
        Inked(s, Snow.Times(0.55f), hinge + lid * V(0f, 0.115f, -0.004f), lid, ink =>
        {
            ink.Curve(Sharp, new[] { H(-0.13f, 0.08f), H(-0.05f, 0.03f), H(-0.035f, 0.035f), H(0.06f, -0.04f), H(0.14f, -0.075f) }, 0.0028f, 0.002f);
            ink.Curve(Sharp, new[] { H(-0.035f, 0.035f), H(-0.02f, -0.02f), H(-0.045f, -0.09f) }, 0.002f, 0.002f);
            ink.Curve(Sharp, new[] { H(-0.035f, 0.035f), H(0.05f, 0.05f), H(0.09f, 0.09f) }, 0.002f, 0.002f);
        });
        s.Move(first, at, Quaternion.Euler(0f, turn, 0f), 1f);
    }

    static void Nerds(Sculpt s, int level)
    {
        const float top = 0.782f;
        Quaternion wall = Facing(Back);
        Laptop(s, V(3.08f, top + 0.026f, 3.99f), 6f);
        s.Tube(Cable, 0.0055f, 6, V(2.91f, top + 0.035f, 4.03f), V(2.72f, top + 0.006f, 4.0f), V(2.5f, top + 0.004f, 3.93f), V(2.4f, top + 0.006f, 3.86f), V(2.355f, top - 0.05f, 3.85f), V(2.34f, 0.3f, 3.88f), V(2.3f, 0.01f, 3.92f), V(2.12f, 0.006f, 3.8f), V(2.02f, 0.006f, 3.6f));
        // A plug, and in the whole castle nothing to put it in.
        s.Box(Cable, V(2.01f, 0.014f, 3.57f), V(0.014f, 0.012f, 0.022f), 0.005f, Quaternion.Euler(0f, 25f, 0f), 1);
        foreach (float side in Sides) s.Tube(Brass, 0.0024f, 5, V(2.003f + side * 0.007f, 0.014f, 3.55f), V(1.992f + side * 0.007f, 0.014f, 3.525f));
        Mug(s, V(2.48f, top - 0.008f, 4.03f), 150f, Teal, true);
        if (level < 2) return;

        void Note(float x, float y, float roll, float halfX, float halfY, Paint paper, string words, float size, bool isRed = false)
        {
            Vector3 at = V(x, y, HalfZ - 0.05f);
            Quaternion turn = wall * Quaternion.Euler(0f, 0f, roll);
            Pinned(s, paper, at, turn, halfX, halfY);
            Says(s, isRed ? Crayon : Pencil, Sharp, at + turn * V(0f, -0.005f, -0.011f), turn, words, size, halfX * 1.75f);
        }
        Note(2.66f, 1.5f, 4f, 0.1f, 0.075f, Page, "NO SIGNAL", 0.0056f);
        Note(2.98f, 1.62f, -3f, 0.1f, 0.115f, Aged, "5 MIN THEN HIM", 0.006f);
        Note(3.3f, 1.47f, 6f, 0.095f, 0.085f, Page, "WHY 13 HOURS?", 0.0053f);
        // A clock with a hand too many.
        Vector3 clock = V(3.58f, 1.6f, HalfZ - 0.05f);
        Pinned(s, Page, clock, wall, 0.095f, 0.105f);
        Inked(s, Pencil, clock + wall * V(0f, -0.01f, -0.012f), wall, ink =>
        {
            ink.Curve(Sharp, Enumerable.Range(0, 17).Select(i => Ring(i * 22.5f, 0.066f, 0.066f)).ToArray(), 0.0035f, 0.0015f);
            foreach (float angle in new[] { 90f, 60f, 215f }) ink.Line(Sharp, Vector2.zero, Ring(angle, 0.05f, 0.05f), 0.0035f, 0.001f);
        });
        if (level < 3) return;

        // Red thread between what he thinks belongs together.
        Vector3[] pins = { V(2.66f, 1.57f, 0f), V(2.98f, 1.72f, 0f), V(3.3f, 1.55f, 0f), V(3.58f, 1.69f, 0f), V(3.82f, 1.4f, 0f) };
        for (int i = 0; i < pins.Length - 1; i++) s.Tube(Thread, Enumerable.Range(0, 7).Select(k => Hanging(pins[i], pins[i + 1], 0.012f, k / 6f) + Vector3.forward * (HalfZ - 0.072f)).ToArray(), _ => 0.0022f, 5);
        Note(3.82f, 1.36f, -7f, 0.095f, 0.1f, Aged, "WHO PAYS GERALD", 0.0048f, true);
        // Power out of tins and what was in the kitchen. It did not work.
        for (int i = 0; i < 3; i++)
        {
            Vector3 foot = V(2.16f + 0.1f * i, 0f, 4.2f + 0.03f * (i % 2));
            Tin(s, foot, Vector3.up, new[] { Fish, Peas, Beans }[i], 0.1f, false);
            s.Tube(i % 2 == 0 ? Thread : Cable, 0.004f, 5, foot + V(0f, 0.1f, 0f), foot + V(0.03f, 0.17f, -0.01f), foot + V(0.09f, 0.16f, 0.01f), foot + V(0.1f, 0.1f, 0.02f));
        }
        for (int i = 0; i < 5; i++) Letter(s, V(2.75f + R(-0.12f, 0.25f), 0.006f + i * 0.0025f, 3.62f + R(-0.1f, 0.1f)), R(0f, 180f));
        if (level < 4) return;

        // An aerial of a coat hanger, up the wall.
        Vector3 mast = V(2.5f, 1.13f, 4.33f);
        s.Tube(Tinned, 0.0065f, 6, mast, mast + V(0f, 0.5f, 0.02f), mast + V(-0.02f, 0.86f, 0f));
        for (int i = 0; i < 4; i++) s.Tube(Tinned, 0.0045f, 5, mast + V(-0.09f - 0.02f * i, 0.42f + 0.12f * i, 0.012f), mast + V(0.09f + 0.02f * i, 0.44f + 0.12f * i, 0.012f));
        Note(3.1f, 1.32f, 2f, 0.1f, 0.07f, Page, "STILL HERE", 0.0056f);
        Note(2.68f, 1.29f, -5f, 0.09f, 0.08f, Aged, "IT HEARS US", 0.0056f, true);
        Mug(s, V(2.41f, top - 0.008f, 4.15f), 20f, Enamel, true);
        Mug(s, V(3.42f, top - 0.008f, 3.88f), 260f, Enamel, false);
    }

    // ---- The tiny tourist: five stars for the sights. On the half wall of the bath.

    static void Tourists(Sculpt s, int level)
    {
        const float cap = HalfWall + 0.08f, face = BathRight + 0.115f, hangs = BathRight + 0.16f;
        // The guide, open where the castle is praised.
        Vector3 guide = V(BathRight + 0.01f, cap, -3.02f);
        Quaternion open = Quaternion.Euler(0f, 84f, 0f);
        foreach (float side in Sides)
            HallFurniture.Soft(s, Page, 2, 7, (r, c) => { float x = side > 0f ? c * 0.085f : (c - 1f) * 0.085f; return guide + open * V(x, 0.006f + 0.014f * Mathf.Sin(Mathf.Clamp01(Mathf.Abs(x) / 0.085f) * 2.7f), (r - 0.5f) * 0.12f); }, (r, c) => 1f);
        s.Box(Powder, guide + Vector3.up * 0.003f, V(0.089f, 0.003f, 0.064f), 0.002f, open, 1);
        // The camera that saw all of it.
        Vector3 camera = V(BathRight, cap, -2.72f);
        Quaternion looks = Quaternion.Euler(0f, 74f, 0f);
        s.Box(Dead, camera + V(0f, 0.036f, 0f), V(0.055f, 0.034f, 0.022f), 0.006f, looks, 2);
        s.Box(Tinned, camera + V(0f, 0.076f, 0f), V(0.018f, 0.009f, 0.016f), 0.004f, looks, 1);
        s.Lathe(Tinned, camera + V(0f, 0.034f, 0f) + looks * V(0f, 0f, 0.02f), looks * Vector3.forward, 14, H(0.025f, 0f), H(0.025f, 0.022f), H(0.02f, 0.024f), H(0.018f, 0.012f), H(0f, 0.012f));
        s.Tube(Red, 0.004f, 5, camera + V(0.01f, 0.05f, -0.055f), camera + V(0.09f, 0.03f, -0.09f), camera + V(0.13f, -0.06f, -0.06f), camera + V(0.13f, -0.13f, 0f), camera + V(0.125f, -0.06f, 0.05f), camera + V(0.08f, 0.03f, 0.07f), camera + V(0.01f, 0.05f, 0.055f));
        if (level >= 2)
        {
            Vector3 from = V(hangs, 1.13f, -4.36f), to = V(hangs, 1.13f, -2.56f);
            Line(s, from, to, 0.05f, 0.005f);
            int count = level == 2 ? 3 : level == 3 ? 5 : 7;
            for (int i = 0; i < count; i++) Photograph(s, Hanging(from, to, 0.05f, 0.93f - i * 0.137f), 5f * Mathf.Sin(i * 2.3f), i);
        }
        if (level >= 3)
        {
            // A ball with the castle in it.
            Vector3 ball = V(BathRight, cap, -3.3f);
            s.Lathe(Wood, ball, Vector3.up, 16, H(0f, 0f), H(0.05f, 0f), H(0.052f, 0.012f), H(0.04f, 0.028f), H(0f, 0.028f));
            s.Lathe(Snow, ball + Vector3.up * 0.026f, Vector3.up, 16, H(0.036f, 0f), H(0.05f, 0.022f), H(0.053f, 0.042f), H(0.045f, 0.068f), H(0.026f, 0.086f), H(0f, 0.093f));
            foreach ((float x, float high) in new[] { (-0.014f, 0.062f), (0.004f, 0.078f), (0.02f, 0.056f) }) s.Box(Late, ball + V(0.044f, 0.028f + high / 2f, x), V(0.006f, high / 2f - 0.01f, 0.008f), 0.001f, Quaternion.Euler(0f, 0f, 8f), 1);
            // A tower from another holiday.
            Vector3 tower = V(BathRight, cap, -3.86f);
            foreach (float x in Sides) foreach (float z in Sides) s.Beam(Brass, tower + V(x * 0.032f, 0f, z * 0.032f), tower + V(x * 0.006f, 0.12f, z * 0.006f), 0.009f, 0.009f);
            foreach (float y in new[] { 0.035f, 0.075f }) s.Box(Brass, tower + Vector3.up * y, V(0.028f - y * 0.2f, 0.004f, 0.028f - y * 0.2f), 0.001f, null, 1);
            s.Beam(Brass, tower + Vector3.up * 0.115f, tower + Vector3.up * 0.2f, 0.008f, 0.008f);
            string[] cards = { "#a33b2c", "#c9a35a", "#4f7f8c" };
            for (int i = 0; i < 3; i++) s.Box(Paint.Of(cards[i], 0.3f), V(BathRight + 0.02f, cap + 0.003f + i * 0.003f, -4.1f), V(0.052f, 0.0014f, 0.074f), 0.001f, Quaternion.Euler(0f, 80f + i * 17f, 0f), 1);
        }
        if (level < 4) return;

        // The hat for the sun that never comes up here.
        Vector3 hat = V(BathRight + 0.02f, cap + 0.005f, -4.32f);
        s.Lathe(Straw, hat, Vector3.up, 22, H(0f, 0f), H(0.13f, 0f), H(0.135f, 0.006f), H(0.08f, 0.016f), H(0.074f, 0.05f), H(0.062f, 0.082f), H(0.03f, 0.092f), H(0f, 0.093f));
        s.Lathe(Red, hat, Vector3.up, 22, H(0.079f, 0.02f), H(0.0775f, 0.038f));
        // Her drawing of the castle: no use to anybody.
        Quaternion outside = Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(0f, 0f, 3f);
        Vector3 at = V(face + 0.035f, 0.62f, -2.98f), ground = at + outside * V(0f, 0f, -0.012f);
        Pinned(s, Page, at, outside, 0.19f, 0.14f);
        Inked(s, Pencil, ground, outside, ink =>
        {
            foreach ((float x, float high) in new[] { (-0.09f, 0.04f), (-0.02f, 0.07f), (0.05f, 0.03f) })
            {
                ink.Curve(Blunt, new[] { H(x - 0.03f, -0.06f), H(x - 0.03f, high), H(x - 0.03f, high), H(x, high + 0.045f), H(x, high + 0.045f), H(x + 0.03f, high), H(x + 0.03f, high), H(x + 0.03f, -0.06f) }, 0.004f, 0.002f);
                ink.Line(Blunt, H(x, high - 0.025f), H(x, high - 0.045f), 0.008f, 0.001f);
            }
            ink.Line(Blunt, H(-0.16f, -0.062f), H(0.16f, -0.058f), 0.004f, 0.003f);
        });
        Inked(s, Crayon, ground, outside, ink =>
        {
            ink.Curve(Blunt, new[] { H(0.1f, 0.05f), H(0.13f, 0.07f), H(0.15f, 0.045f), H(0.125f, 0.02f), H(0.1f, 0.05f) }, 0.004f, 0.002f);
            ink.Line(Blunt, H(0.11f, -0.045f), H(0.11f, -0.005f), 0.009f, 0.002f);
            ink.Line(Blunt, H(0.095f, 0f), H(0.125f, 0f), 0.006f, 0.001f);
        });
        Says(s, Crayon, Blunt, ground + outside * V(0f, -0.1f, 0f), outside, "5 STARS", 0.0042f, 0.3f);
    }

    // Shiny and small, on the line. In every next one somebody stands a little closer behind her.
    static void Photograph(Sculpt s, Vector3 at, float roll, int number)
    {
        Quaternion turn = Quaternion.LookRotation(Vector3.left) * Quaternion.Euler(0f, 0f, roll);
        const float big = 1.3f;
        Vector3 On(float x, float y, float up) => at + turn * V(x * big, (y - 0.095f) * big, -0.004f - up);
        void Block(Paint paint, float x0, float x1, float y0, float y1, float up) => Flat(s, paint, Vector3.right, On(x0, y0, up), On(x1, y0, up), On(x1, y1, up), On(x0, y1, up));
        s.Box(Page.Times(1.15f), On(0f, 0f, 0f), V(0.078f * big, 0.088f * big, 0.0015f), 0.001f, turn, 1);
        s.Box(Raw, at + turn * V(0f, -0.004f, -0.006f), V(0.005f, 0.02f, 0.006f), 0.002f, turn, 1);
        Block(number < 2 ? Sky.Times(1.3f) : Late.Times(4f - number * 0.3f), -0.068f, 0.068f, -0.052f, 0.078f, 0.003f);
        Block(number < 2 ? Peas.Times(0.7f) : Dark.Times(0.8f), -0.068f, 0.068f, -0.052f, -0.02f, 0.0036f);
        // Behind her.
        float near = 0.35f + number * 0.13f, x = 0.045f - number * 0.004f;
        Block(Dead, x - 0.012f * near, x + 0.012f * near, -0.045f, -0.045f + 0.1f * near, 0.0042f);
        Block(Crayon, x - 0.011f * near, x + 0.011f * near, -0.045f + 0.1f * near, -0.045f + 0.115f * near, 0.0042f);
        if (number > 1) foreach (float side in Sides) Block(Mustard.Times(1.6f), x + side * 0.006f * near - 0.0022f, x + side * 0.006f * near + 0.0022f, -0.05f + 0.088f * near, -0.045f + 0.088f * near, 0.0048f);
        // She, with a thumb up.
        Block(Crayon.Times(1.2f), -0.045f, -0.008f, -0.052f, -0.012f, 0.0054f);
        Flat(s, Pinkish, Vector3.right, Enumerable.Range(0, 10).Select(i => H(-0.026f, 0.004f) + Ring(i * 36f, 0.016f, 0.018f)).Select(p => On(p.x, p.y, 0.006f)).ToArray());
        Block(Straw, -0.05f, -0.002f, 0.014f, 0.019f, 0.0066f);
        Block(Straw, -0.038f, -0.014f, 0.019f, 0.03f, 0.0066f);
        Block(Pinkish, -0.007f, 0.001f, -0.028f, -0.004f, 0.006f);
    }

    // ---- The gym bro: no days off. In the corner to the right of the door.

    static void Bros(Sculpt s, int level)
    {
        Quaternion wall = Facing(Right);
        void Tub(Vector3 foot, float size)
        {
            s.Lathe(Powder, foot, Vector3.up, 18, H(0f, 0f), H(0.075f * size, 0f), H(0.078f * size, 0.01f), H(0.078f * size, 0.17f * size), H(0.07f * size, 0.18f * size));
            s.Lathe(Dead, foot + Vector3.up * 0.178f * size, Vector3.up, 18, H(0.081f * size, 0f), H(0.081f * size, 0.028f * size), H(0f, 0.03f * size));
            s.Lathe(Enamel, foot, Vector3.up, 18, H(0.0792f * size, 0.05f * size), H(0.0792f * size, 0.13f * size));
        }
        Tub(V(5.3f, 0f, -3.7f), 1f);
        // Two candlesticks that weigh as much as what he had at home. Nearly.
        for (int k = 0; k < 2; k++)
        {
            Vector3 middle = V(4.92f + 0.05f * k, 0.065f, -3.32f + 0.24f * k), way = Quaternion.Euler(0f, 18f + 12f * k, 0f) * Vector3.right;
            s.Tube(Brass, 0.016f, 9, middle - way * 0.14f, middle + way * 0.14f);
            foreach (float side in Sides) s.Lathe(k == 0 ? Rusty : Castle.Iron, middle + way * side * 0.085f, way * side, 16, H(0f, 0f), H(0.062f, 0f), H(0.065f, 0.008f), H(0.065f, 0.045f), H(0.055f, 0.055f), H(0f, 0.055f));
        }
        if (level >= 2)
        {
            // A broom, two buckets, and the castle in them.
            Vector3 a = V(5.2f, 0.62f, -3.62f), b = V(5.24f, 0.62f, -2.78f);
            foreach (Vector3 end in new[] { a, b })
            {
                float inside = end == a ? 0.17f : -0.17f;
                foreach (float side in Sides) s.Beam(Plank, V(end.x + side * 0.15f, 0f, end.z + inside), V(end.x - side * 0.03f, 0.66f, end.z + inside), 0.05f, 0.022f);
                Vector3 bucket = V(end.x, 0.16f, end.z);
                s.Lathe(Tinned, bucket, Vector3.up, 18, H(0f, 0f), H(0.09f, 0f), H(0.125f, 0.22f), H(0.131f, 0.228f), H(0.118f, 0.228f), H(0.108f, 0.15f));
                for (int i = 0; i < 6; i++) s.Box(Stone.Times(R(0.8f, 1.1f)), bucket + V(R(-0.05f, 0.05f), 0.19f + R(0f, 0.04f), R(-0.05f, 0.05f)), V(0.045f, 0.035f, 0.04f), 0.018f, Quaternion.Euler(i * 40f, i * 70f, 0f), 2);
                s.Tube(Castle.Iron, Enumerable.Range(0, 11).Select(i => bucket + V(0f, 0.225f + 0.265f * Mathf.Sin(i * Mathf.PI / 10f), 0.125f * Mathf.Cos(i * Mathf.PI / 10f))).ToArray(), _ => 0.005f, 6);
            }
            s.Tube(Raw, 0.016f, 9, a + V(0f, 0.015f, -0.12f), (a + b) / 2f + V(0f, 0.035f, 0f), b + V(0f, 0.015f, 0.12f));
            // His towel hangs where he can see it.
            Vector3 bar = (a + b) / 2f + V(0f, 0.052f, 0.05f);
            foreach (float side in Sides) Draped(s, Sky, bar, side * 90f, 0.24f, 0.001f, side > 0f ? 0.3f : 0.4f, 1.7f);
            Tub(V(5.13f, 0f, -3.8f), 0.8f);
        }
        if (level < 3) return;
        Vector3 board = V(HalfX - 0.085f, 2.0f, -3.2f);
        Says(s, Chalk, Blunt, board, wall * Quaternion.Euler(0f, 0f, 2f), "LEG DAY: RUN", 0.0095f, 0.9f);
        Says(s, Chalk, Blunt, board + V(0f, 0.13f, 0f), wall * Quaternion.Euler(0f, 0f, -1f), "NO DAYS OFF", 0.0085f, 0.9f);
        if (level < 4) return;
        Tub(V(5.32f, 0.211f, -3.7f), 0.85f);
        // A stone with a handle of rope.
        s.Box(Pale, V(4.72f, 0.12f, -3.42f), V(0.13f, 0.12f, 0.11f), 0.04f, Quaternion.Euler(0f, 24f, 0f), 3);
        s.Tube(Rope, Smooth(V(4.63f, 0.22f, -3.46f), V(4.65f, 0.32f, -3.45f), V(4.72f, 0.35f, -3.42f), V(4.79f, 0.32f, -3.39f), V(4.81f, 0.22f, -3.38f)), _ => 0.013f, 8);
    }
}
