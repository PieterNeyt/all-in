using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What they draw of him. Every one is by somebody who saw a little more than the last.
public static partial class Bedroom
{
    static Vector2 Ring(float angle, float wide, float high) => H(Mathf.Cos(angle * Mathf.Deg2Rad) * wide, Mathf.Sin(angle * Mathf.Deg2Rad) * high);

    // A sheet of paper that somebody draws on.
    class Drawn
    {
        readonly Sculpt s;
        readonly Vector3 at;
        readonly Quaternion turn;

        public Drawn(Sculpt s, Paint paper, Vector3 at, Quaternion turn, Vector2 half)
        {
            (this.s, this.at, this.turn) = (s, at, turn);
            Pinned(s, paper, at, turn, half.x, half.y);
        }

        Vector3 On(Vector2 p, float up) => at + turn * V(p.x, p.y, -up);
        public void Draw(Paint paint, float up, Action<Ink> how) => Inked(s, paint, On(Vector2.zero, up), turn, how);
        public void Patch(Paint paint, float up, params Vector2[] rim) => Flat(s, paint, turn * Vector3.back, rim.Select(p => On(p, up)).ToArray());
        public void Words(Paint paint, float y, string words, float size, float wide) => Says(s, paint, Blunt, On(H(0f, y), 0.0125f), turn, words, size, wide);

        public void Eyes(float x, float y, float size, float up)
        {
            foreach (float side in Sides)
            {
                Patch(Mustard.Times(1.5f), up, Enumerable.Range(0, 12).Select(i => H(side * x, y) + Ring(i * 30f, size, size)).ToArray());
                Patch(Pencil, up + 0.0008f, Enumerable.Range(0, 8).Select(i => H(side * x, y) + Ring(i * 45f, size * 0.35f, size * 0.35f)).ToArray());
            }
        }
    }

    static void Sketched(Sculpt s, int number)
    {
        (float x, float y, float roll, Vector2 half) = number switch
        {
            1 => (1.8f, 1.3f, -5f, H(0.1f, 0.13f)), 2 => (2.1f, 1.42f, 4f, H(0.11f, 0.15f)), 3 => (1.82f, 1.64f, 2f, H(0.12f, 0.17f)), 4 => (2.13f, 1.8f, -3f, H(0.13f, 0.18f)), _ => (1.86f, 2.1f, 1f, H(0.17f, 0.23f)),
        };
        var sheet = new Drawn(s, number % 2 == 0 ? Aged : Page, V(x, y, HalfZ - 0.05f - number * 0.003f), Facing(Back, roll), half);
        if (number == 1) TallThing(sheet);
        else if (number == 2) StickMan(sheet);
        else if (number == 3) HalfFace(sheet);
        else Himself(sheet, number == 5);
    }

    // Something tall in the dark.
    static void TallThing(Drawn sheet)
    {
        sheet.Draw(Pencil, 0.012f, ink =>
        {
            ink.Curve(Blunt, Enumerable.Range(0, 40).Select(i => H(0.035f * Mathf.Sin(i * 2.4f), 0.075f - i * 0.0036f) + Ring(i * 83f, 0.012f, 0.004f)).ToArray(), 0.0048f, 0.004f);
            foreach (float side in Sides) ink.Curve(Blunt, new[] { H(side * 0.02f, 0.03f), H(side * 0.06f, -0.01f), H(side * 0.065f, -0.07f) }, 0.005f, 0.003f);
        });
        sheet.Eyes(0.013f, 0.058f, 0.006f, 0.014f);
        sheet.Words(Pencil, -0.1f, "TALL", 0.0036f, 0.18f);
    }

    // A stick man with a hat, and a mouth from ear to ear.
    static void StickMan(Drawn sheet)
    {
        sheet.Draw(Pencil, 0.012f, ink =>
        {
            ink.Curve(Sharp, Enumerable.Range(0, 13).Select(i => H(0f, 0.06f) + Ring(i * 30f, 0.032f, 0.042f)).ToArray(), 0.004f, 0.002f);
            ink.Line(Sharp, H(0f, 0.018f), H(0.004f, -0.06f), 0.005f, 0.002f);
            foreach (float side in Sides)
            {
                ink.Curve(Sharp, new[] { H(0f, 0f), H(side * 0.05f, -0.005f), H(side * 0.055f, -0.075f), H(side * 0.06f, -0.09f) }, 0.004f, 0.002f);
                ink.Line(Sharp, H(0.004f, -0.06f), H(side * 0.028f, -0.125f), 0.0045f, 0.002f);
            }
            ink.Curve(Sharp, new[] { H(-0.024f, 0.055f), H(-0.012f, 0.038f), H(0.012f, 0.037f), H(0.024f, 0.056f) }, 0.0035f, 0.001f);
            for (int i = -2; i <= 2; i++) ink.Line(Sharp, H(i * 0.0075f, 0.048f), H(i * 0.0075f, 0.037f), 0.002f, 0.0005f);
        });
        sheet.Patch(Crayon, 0.0125f, H(-0.024f, 0.098f), H(0.026f, 0.1f), H(0.024f, 0.128f), H(-0.021f, 0.126f));
        sheet.Eyes(0.012f, 0.072f, 0.0055f, 0.014f);
    }

    // From close by: half of a face came off.
    static void HalfFace(Drawn sheet)
    {
        sheet.Patch(Page.Times(1.25f), 0.0115f, Enumerable.Range(0, 16).Select(i => H(0f, 0.01f) + Ring(i * 22.5f, i > 8 ? 0.058f : 0.07f, 0.1f)).ToArray());
        sheet.Patch(Crayon.Times(0.75f), 0.012f, H(0.034f, 0.01f), H(0.006f, 0.104f), H(-0.008f, 0.07f), H(0.01f, 0.04f), H(-0.004f, 0f), H(0.012f, -0.04f), H(0f, -0.086f), H(0.036f, -0.068f), H(0.058f, 0f), H(0.056f, 0.06f), H(0.034f, 0.092f), H(0.006f, 0.104f));
        sheet.Patch(Crayon, 0.0125f, H(-0.052f, 0.105f), H(0.045f, 0.112f), H(0.04f, 0.155f), H(-0.046f, 0.148f));
        sheet.Draw(Pencil, 0.0135f, ink =>
        {
            ink.Curve(Sharp, Enumerable.Range(0, 17).Select(i => H(0f, 0.01f) + Ring(i * 22.5f, i > 8 && i < 16 ? 0.059f : 0.071f, 0.101f)).ToArray(), 0.0035f, 0.0015f);
            ink.Curve(Sharp, new[] { H(-0.05f, -0.03f), H(-0.025f, -0.056f), H(0.025f, -0.057f), H(0.055f, -0.022f) }, 0.0035f, 0.001f);
            ink.Curve(Sharp, new[] { H(-0.05f, -0.03f), H(-0.02f, -0.033f), H(0.025f, -0.034f), H(0.055f, -0.022f) }, 0.003f, 0.001f);
            for (int i = -4; i <= 4; i++) ink.Line(Sharp, H(i * 0.0105f, -0.032f), H(i * 0.0105f + 0.001f, -0.054f), 0.0024f, 0.0006f);
            foreach (float side in Sides) ink.Curve(Sharp, new[] { H(side * 0.012f, 0.062f), H(side * 0.03f, 0.074f), H(side * 0.05f, 0.06f) }, 0.004f, 0.001f);
        });
        sheet.Eyes(0.03f, 0.03f, 0.015f, 0.0145f);
    }

    // Without his face. The last one is by somebody who took his time.
    static void Himself(Drawn sheet, bool isLast)
    {
        float big = isLast ? 1.3f : 1f;
        Vector2 P(float x, float y) => H(x, y) * big;
        Vector2[] rim = { P(-0.055f, 0.06f), P(-0.02f, 0.078f), P(0.03f, 0.076f), P(0.058f, 0.055f), P(0.056f, 0f), P(0.064f, -0.05f), P(0.045f, -0.105f), P(0f, -0.122f), P(-0.045f, -0.1f), P(-0.062f, -0.045f), P(-0.052f, 0f) };
        sheet.Patch(Crayon.Times(isLast ? 0.62f : 0.8f), 0.0115f, rim);
        foreach (float side in Sides)
        {
            sheet.Patch(Aged.Times(0.75f), 0.012f, P(side * 0.028f, 0.088f), P(side * 0.034f, 0.068f), P(side * 0.055f, 0.078f), P(side * 0.055f, 0.108f));
            sheet.Patch(Aged.Times(0.6f), 0.012f, P(side * 0.055f, 0.108f), P(side * 0.055f, 0.078f), P(side * 0.075f, 0.1f), P(side * 0.078f, 0.14f));
        }
        sheet.Patch(Dead, 0.012f, P(-0.044f, -0.035f), P(-0.02f, -0.028f), P(0.022f, -0.027f), P(0.047f, -0.036f), P(0.04f, -0.08f), P(0f, -0.1f), P(-0.038f, -0.078f));
        sheet.Draw(Pencil, 0.0135f, ink =>
        {
            ink.Curve(Sharp, rim.Append(rim[0]).ToArray(), 0.0035f, 0.0015f);
            int strokes = isLast ? 13 : 5;
            for (int i = 0; i < strokes; i++)
            {
                float y = 0.05f - i * 0.15f / strokes;
                foreach (float side in Sides) ink.Line(Sharp, P(side * 0.056f, y), P(side * (0.03f + 0.01f * (i % 3)), y - 0.018f), 0.0022f, 0.0012f);
            }
            ink.Curve(Sharp, new[] { P(-0.01f, 0.012f), P(-0.002f, -0.012f), P(0.009f, 0.01f) }, 0.004f, 0.001f);
        });
        for (int i = 0; i < 7; i++)
        {
            float x = -0.036f + i * 0.012f, longer = 0.018f + 0.007f * (i * 5 % 3);
            sheet.Patch(Mustard.Times(1.35f), 0.0135f, P(x - 0.0045f, -0.031f), P(x + 0.0045f, -0.031f), P(x, -0.031f - longer));
            if (i > 0 && i < 6) sheet.Patch(Mustard.Times(1.2f), 0.0135f, P(x - 0.004f, -0.088f), P(x + 0.004f, -0.089f), P(x, -0.088f + longer * 0.8f));
        }
        sheet.Eyes(0.026f * big, 0.03f * big, 0.0165f * big, 0.0145f);
        if (!isLast) return;
        sheet.Patch(Crayon.Times(1.3f), 0.0142f, P(-0.011f, -0.075f), P(0.011f, -0.075f), P(0.014f, -0.115f), P(0.024f, -0.145f), P(0.012f, -0.152f), P(-0.004f, -0.12f));
        sheet.Words(Pencil, -0.212f, "DO NOT LOOK BACK", 0.0036f, 0.33f);
    }

    // In the hall, in their own hand. Better every time, over the old one.
    static void Wanted(Sculpt s, int number)
    {
        for (int old = 1; old <= number; old++)
        {
            (float x, float y, float roll) = old == 1 ? (0.05f, 1.57f, 5f) : old == 2 ? (-0.06f, 1.65f, -4f) : (0f, 1.62f, 1.5f);
            var sheet = new Drawn(s, old == 2 ? Aged : Page, V(x, y, 0.05f + old * 0.005f), AtWall * Quaternion.Euler(0f, 0f, roll), H(0.21f, 0.3f));
            if (old < number) continue;
            sheet.Words(Crayon, 0.225f, old == 1 ? "WHO IS THIS" : "WANTED", old == 1 ? 0.0068f : 0.0098f, 0.42f);
            float wide = old == 1 ? 0.06f : 0.075f;
            Vector2[] head = Enumerable.Range(0, 18).Select(i => Ring(i * 20f, wide * (i > 9 ? 0.85f : 1f), 0.105f)).ToArray();
            sheet.Patch(old == 1 ? Page.Times(1.2f) : Crayon.Times(old == 2 ? 0.9f : 0.65f), 0.0115f, head);
            sheet.Draw(Pencil, 0.0135f, ink =>
            {
                ink.Curve(Blunt, head.Append(head[0]).ToArray(), 0.0045f, 0.002f);
                ink.Curve(Blunt, new[] { H(-0.045f, -0.025f), H(-0.02f, -0.055f), H(0.02f, -0.056f), H(0.048f, -0.022f) }, 0.005f, 0.0015f);
                ink.Curve(Blunt, new[] { H(-0.045f, -0.025f), H(0f, -0.028f), H(0.048f, -0.022f) }, 0.004f, 0.0015f);
                for (int i = -3; i <= 3; i++) ink.Line(Blunt, H(i * 0.012f, -0.028f), H(i * 0.012f, -0.052f), 0.003f, 0.001f);
            });
            sheet.Eyes(0.03f, 0.03f, 0.016f, 0.0145f);
            if (old < 3) sheet.Patch(Crayon, 0.0142f, H(-0.045f, 0.09f), H(0.048f, 0.095f), H(0.042f, 0.145f), H(-0.04f, 0.138f));
            else foreach (float side in Sides) sheet.Patch(Aged.Times(0.6f), 0.0125f, H(side * 0.03f, 0.09f), H(side * 0.06f, 0.075f), H(side * 0.1f, 0.115f), H(side * 0.1f, 0.165f), H(side * 0.07f, 0.12f));
            sheet.Words(Pencil, -0.15f, old == 1 ? "HE SMILES TOO LONG" : old == 2 ? "SEEN: TOO OFTEN" : "SEEN: EVERY NIGHT", 0.0044f, 0.4f);
            if (old > 1) sheet.Words(Pencil, -0.225f, old == 2 ? "REWARD: 12 COINS" : "REWARD: WE LEAVE", 0.0044f, 0.4f);
        }
    }
}
