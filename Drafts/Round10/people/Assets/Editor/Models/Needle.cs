using System;
using System.Collections.Generic;
using UnityEngine;

// The people of this game are sewn puppets: folds, creases, seams, stitches, and the dirt that stays in them.
public static class Needle
{
    static float Bell(float far, float wide) => far > wide * 3f ? 0f : Mathf.Exp(-far * far / (wide * wide));

    static float Away(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 along = b - a;
        return (p - a - along * Mathf.Clamp01(Vector3.Dot(p - a, along) / Mathf.Max(along.sqrMagnitude, 1e-9f))).magnitude;
    }

    // Humps with narrow valleys between them.
    public static float Round(float wave) { float sine = Mathf.Sin(wave); return Mathf.Sqrt(sine * sine + 0.045f) - 0.2f; }

    // A round, rolled edge of cloth.
    public static void Hoop(this Sculpt sculpt, Paint paint, Vector3 middle, float radius, float thick)
    {
        var path = new Vector3[21];
        for (int i = 0; i < path.Length; i++) path[i] = middle + new Vector3(Mathf.Sin(i * Mathf.PI / 10f), 0f, Mathf.Cos(i * Mathf.PI / 10f)) * radius;
        sculpt.Tube(paint, path, _ => thick, 7);
    }

    // A bent hair, in six points.
    public static Vector3[] Bow(Vector3 from, Vector3 by, Vector3 to)
    {
        var path = new Vector3[6];
        for (int i = 0; i < path.Length; i++) path[i] = Vector3.Lerp(Vector3.Lerp(from, by, i / 5f), Vector3.Lerp(by, to, i / 5f), i / 5f);
        return path;
    }

    // A groove along a line, or below zero a ridge.
    public static Volume Crease(this Volume volume, float wide, float deep, params Vector3[] path) => volume.Fold(p =>
    {
        float far = Away(p, path[0], path[1]);
        for (int i = 2; i < path.Length; i++) far = Mathf.Min(far, Away(p, path[i - 1], path[i]));
        return deep * Bell(far, wide);
    });

    // Cloth that is pushed together along a limb, around the height y.
    public static Volume Rumple(this Volume volume, float y, float tall, float deep, float apart, float seed) => volume.Fold(p =>
    {
        float much = Bell(Mathf.Abs(p.y - y), tall);
        if (much == 0f) return 0f;
        float around = Mathf.Atan2(p.x, p.z), wave = p.y / apart * Mathf.PI + 1.1f * Mathf.Sin(around + seed) + 0.6f * Mathf.Sin(around * 2f + seed * 2.7f);
        return deep * much * (0.62f - Round(wave)) * (0.75f + 0.25f * Mathf.Sin(around * 3f + seed * 5f));
    });

    // Cloth that hangs: folds from top to bottom, deepest at the height y.
    public static Volume Drape(this Volume volume, float y, float tall, float deep, int folds, float seed) => volume.Fold(p =>
    {
        float much = Bell(Mathf.Abs(p.y - y), tall);
        if (much == 0f) return 0f;
        float around = Mathf.Atan2(p.x, p.z);
        return deep * much * (0.58f - Round(around * folds * 0.5f + 0.7f * Mathf.Sin(around * 2f + seed) + p.y * 5f + seed));
    });

    // Uneven everywhere, from 0 to 1.
    public static float Blotch(Vector3 p, float often) =>
        0.5f + 0.25f * (Mathf.Sin(p.x * often + 1.7f * Mathf.Sin(p.y * often * 0.7f)) * Mathf.Sin(p.z * often * 1.1f + p.y * often * 0.6f) + Mathf.Sin(p.y * often * 1.9f + 2f * Mathf.Sin(p.x * often * 1.3f)) * Mathf.Cos(p.z * often * 1.7f));

    // Dirt stays in what is deep, what sticks out is rubbed pale.
    public static void Wear(this Sculpt sculpt, int from, Volume volume, float much = 1f) => sculpt.Shade(from, (p, normal, color) =>
    {
        float dark = 0f;
        foreach (float far in new[] { 0.006f, 0.016f, 0.04f }) dark += Mathf.Clamp01(1f - volume.At(p + normal * far) / far) / 3f;
        float rubbed = Mathf.Clamp01(1f + volume.At(p - normal * 0.012f) / 0.012f);
        return color * Mathf.Max(0.12f, 1f - much * (1.15f * dark + 0.26f * Blotch(p, 23f)) + 0.3f * rubbed);
    });

    // Something spilled, or worn off: the colour changes around one place.
    public static void Stain(this Sculpt sculpt, int from, string hex, float part, Vector3 middle, Vector3 half)
    {
        Color stain = Paint.Of(hex).Color;
        sculpt.Shade(from, (p, _, color) =>
        {
            Vector3 q = p - middle;
            float far = new Vector3(q.x / half.x, q.y / half.y, q.z / half.z).magnitude + 0.5f * (Blotch(p, 60f) - 0.5f);
            return Color.Lerp(color, stain, part * Mathf.SmoothStep(1f, 0f, (far - 0.55f) / 0.6f));
        });
    }

    // The skin and its wear in one go.
    public static void Dress(this Volume volume, Sculpt sculpt, Paint paint, float cell, float much = 1f)
    {
        int from = sculpt.Count;
        volume.Skin(sculpt, paint, cell);
        sculpt.Wear(from, volume, much);
    }

    static Vector3 Down(Volume volume, Vector3 p) => p - volume.Normal(p) * volume.At(p);

    // A flat line on the surface: a seam, a crack, ink.
    public static void Line(this Sculpt sculpt, Volume volume, Paint paint, float wide, params Vector3[] path)
    {
        int first = sculpt.Count;
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 at = Down(volume, path[i]), normal = volume.Normal(at), along = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)], side = Vector3.Cross(along, normal).normalized * wide / 2f;
            sculpt.Add(at + side + normal * 0.0009f, normal, paint);
            sculpt.Add(at - side + normal * 0.0009f, normal, paint);
            if (i == 0) continue;
            int k = first + i * 2;
            sculpt.Triangle(k - 2, k - 1, k);
            sculpt.Triangle(k - 1, k, k + 1);
        }
    }

    // Thread across a line, from one side to the other. No two stitches are the same.
    public static void Stitch(this Sculpt sculpt, Volume volume, Paint thread, float apart, float wide, int seed, params Vector3[] path)
    {
        var random = new System.Random(seed);
        float Odd(float size) => ((float)random.NextDouble() * 2f - 1f) * size;
        float next = apart * 0.5f;
        for (int i = 1; i < path.Length; i++)
        {
            Vector3 along = path[i] - path[i - 1];
            float length = along.magnitude;
            for (; next < length; next += apart * (1f + Odd(0.25f)))
            {
                Vector3 middle = Down(volume, path[i - 1] + along * (next / length)), up = volume.Normal(middle), side = Vector3.Cross(up, along / length).normalized, half = (side + along / length * Odd(0.45f)) * (wide * (0.5f + Odd(0.1f)));
                Vector3 a = Down(volume, middle + half), b = Down(volume, middle - half), across = Vector3.Cross(half.normalized, up) * 0.0012f, top = (a + b) / 2f;
                top += up * (Mathf.Max(0f, -volume.At(top)) + 0.0022f);
                int k = sculpt.Add(a, up, thread);
                sculpt.Add(b, up, thread);
                sculpt.Add(top, up, thread);
                sculpt.Add(top + across - up * 0.001f, (across.normalized + up).normalized, thread);
                sculpt.Add(top - across - up * 0.001f, (up - across.normalized).normalized, thread);
                foreach (int end in new[] { k, k + 1 })
                    foreach (int edge in new[] { k + 3, k + 4 }) sculpt.Triangle(end, edge, k + 2);
            }
            next -= length;
        }
    }

    // Points on the surface all the way around a height, seen from a middle. From and to in degrees, 0 is the front.
    public static Vector3[] Around(this Volume volume, Vector3 middle, int steps, float from = -180f, float to = 180f, float far = 0.5f)
    {
        var path = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, Mathf.Lerp(from, to, i / (float)steps), 0f) * Vector3.forward;
            path[i] = volume.Touch(middle + outward * far, -outward);
        }
        return path;
    }

    // The same from the front over the top to the back, in the plane at x. 0 is the front, 90 the top.
    public static Vector3[] Over(this Volume volume, Vector3 middle, int steps, float from, float to)
    {
        var path = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            Vector3 outward = Quaternion.Euler(-Mathf.Lerp(from, to, i / (float)steps), 0f, 0f) * Vector3.forward;
            path[i] = volume.Touch(middle + outward * 0.5f, -outward);
        }
        return path;
    }

    // Points on the front of something, given as x and y.
    public static Vector3[] Front(this Volume volume, params float[] xy)
    {
        var path = new Vector3[xy.Length / 2];
        for (int i = 0; i < path.Length; i++) path[i] = volume.Touch(new Vector3(xy[i * 2], xy[i * 2 + 1], 0.6f), Vector3.back);
        return path;
    }

    // A piece of other cloth on top, held by loose stitches.
    public static void Patch(this Sculpt sculpt, Volume volume, Paint cloth, Paint thread, Vector3 middle, Vector3 right, Vector3 up, float half, int seed)
    {
        const int Cells = 4;
        Vector3 normal = volume.Normal(Down(volume, middle));
        Vector3 At(float x, float y) => Down(volume, middle + (right * (x * (1f + 0.12f * y)) + up * (y * (1f - 0.1f * x))) * half);
        sculpt.Sheet(cloth, (r, c) => { Vector3 p = At(c * 2f - 1f, r * 2f - 1f), n = volume.Normal(p); return (p + n * 0.0022f, n); }, Cells + 1, Cells + 1);
        sculpt.Stitch(volume, thread, 0.013f, 0.011f, seed, At(-1f, -1f), At(1f, -1f), At(1f, 1f), At(-1f, 1f), At(-1f, -1f));
    }

    // A button with a cross of thread.
    public static void Button(this Sculpt sculpt, Paint paint, Paint thread, Vector3 at, Vector3 normal, float size)
    {
        sculpt.Lathe(paint, at - normal * 0.002f, normal, 10, new Vector2(size, 0f), new Vector2(size, 0.0035f), new Vector2(size * 0.7f, 0.0045f), new Vector2(0f, 0.0032f));
        Vector3 side = Vector3.Cross(normal, new Vector3(0.6f, 0.8f, 0f)).normalized * size * 0.45f, other = Vector3.Cross(side, normal);
        foreach (Vector3 half in new[] { side, other }) sculpt.Prism(thread, at + normal * 0.0015f, new Vector2(0.0009f, half.magnitude), at + normal * 0.0015f + Vector3.up * 0.0025f, new Vector2(0.0006f, half.magnitude * 0.8f), Quaternion.LookRotation(half, normal));
    }
}
