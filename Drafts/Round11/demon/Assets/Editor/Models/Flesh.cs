using System;
using System.Threading.Tasks;
using UnityEngine;

// Sheets of skin of which every point is told by a rule. The same rule with other numbers gives the same points in another shape, so one can change into the other.
public static class Flesh
{
    public static Color Of(string hex) => Paint.Of(hex).Color;

    static float Part(float v) => v - Mathf.Floor(v);

    static float Hash(float x, float y, float z)
    {
        (x, y, z) = (Part(x * 0.3183099f + 0.1f) * 17f, Part(y * 0.3183099f + 0.1f) * 17f, Part(z * 0.3183099f + 0.1f) * 17f);
        return Part(x * y * z * (x + y + z));
    }

    // Lumps without a pattern, from 0 to 1.
    public static float Noise(Vector3 p, float often)
    {
        p = p * often + Vector3.one * 40f;
        float x = Mathf.Floor(p.x), y = Mathf.Floor(p.y), z = Mathf.Floor(p.z), a = Mathf.SmoothStep(0f, 1f, p.x - x), b = Mathf.SmoothStep(0f, 1f, p.y - y), c = Mathf.SmoothStep(0f, 1f, p.z - z);
        float Row(float v, float w) => Mathf.Lerp(Hash(x, y + v, z + w), Hash(x + 1f, y + v, z + w), a);
        return Mathf.Lerp(Mathf.Lerp(Row(0f, 0f), Row(1f, 0f), b), Mathf.Lerp(Row(0f, 1f), Row(1f, 1f), b), c);
    }

    public static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));

    // 0 below from, 1 above to.
    public static float Step(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, (v - from) / (to - from));

    // At gives the place for r and c from 0 to 1. The skin looks along the way r turns to c, or the other way when it is turned over.
    public static void Hide(this Sculpt sculpt, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<Vector3, Vector3, float, float, Color> tint, bool isOver = false)
    {
        const float e = 0.0025f;
        var points = new Vector3[rows * columns];
        var normals = new Vector3[rows * columns];
        Parallel.For(0, points.Length, i =>
        {
            float r = i / columns / (rows - 1f), c = i % columns / (columns - 1f);
            points[i] = at(r, c);
            Vector3 down = at(Mathf.Min(1f, r + e), c) - at(Mathf.Max(0f, r - e), c), across = at(r, Mathf.Min(1f, c + e)) - at(r, Mathf.Max(0f, c - e));
            normals[i] = (Vector3.Cross(down * 1000f, across * 1000f) * (isOver ? -1f : 1f)).normalized;
        });
        int first = sculpt.Count;
        for (int i = 0; i < points.Length; i++) sculpt.Add(points[i], normals[i], paint);
        int k = 0;
        sculpt.Shade(first, (p, n, now) => { int i = k++; return tint(p, n, i / columns / (rows - 1f), i % columns / (columns - 1f)); });
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < columns - 1; c++)
            {
                int a = first + r * columns + c, b = a + columns;
                if (isOver) (a, b) = (b, a);
                sculpt.Exactly(a, b, b + 1);
                sculpt.Exactly(a, b + 1, a + 1);
            }
    }

    // A round thing along a path; radius for the way along it and around it.
    public static void Cord(this Sculpt sculpt, Paint paint, int rows, int sides, Func<float, Vector3> path, Func<float, float, float> radius, Vector3 flat, Func<Vector3, Vector3, float, float, Color> tint)
    {
        sculpt.Hide(paint, rows, sides + 1, (r, c) =>
        {
            Vector3 along = path(Mathf.Min(1f, r + 0.01f)) - path(Mathf.Max(0f, r - 0.01f)), x = Vector3.Cross(flat, along).normalized, y = Vector3.Cross(along, x).normalized;
            float angle = c * 2f * Mathf.PI;
            return path(r) + (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * radius(r, c);
        }, tint, true);
    }

    // Along a path in straight pieces, or bent through all its points; t from 0 to 1.
    public static Vector3 On(Vector3[] path, float t)
    {
        float v = Mathf.Clamp01(t) * (path.Length - 1);
        int i = Mathf.Min(path.Length - 2, (int)v);
        return Vector3.Lerp(path[i], path[i + 1], v - i);
    }

    public static Vector3 Bent(Vector3[] path, float t)
    {
        float v = Mathf.Clamp01(t) * (path.Length - 1);
        int i = Mathf.Min(path.Length - 2, (int)v);
        float f = v - i;
        Vector3 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)];
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * (f * f) + (3f * b - a - 3f * c + d) * (f * f * f));
    }
}
