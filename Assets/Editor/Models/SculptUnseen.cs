using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public partial class Sculpt
{
    const int Sides = 120, Wide = 420;

    // Looks at the shape from all around and takes out every triangle that is behind something from everywhere.
    public void WithoutUnseen() => WithoutUnseen(Vector3.zero, points.ToArray());

    // For what has its back to a wall or lies on the floor: nobody looks from behind the front.
    public void WithoutUnseen(Vector3 front) => WithoutUnseen(front, points.ToArray());

    // For what moves: gone is only what cannot be seen in any of its shapes.
    public void WithoutUnseen(Vector3 front, params Vector3[][] shapes)
    {
        int[] corners = triangles.ToArray();
        var isSeen = new bool[corners.Length / 3];
        foreach (Vector3[] at in shapes)
        {
            Vector3 low = at.Aggregate(Vector3.Min), high = at.Aggregate(Vector3.Max), middle = (low + high) * 0.5f;
            float pixel = (high - low).magnitude / (Wide - 4);
            Parallel.For(0, Sides, side =>
            {
                float up = 1f - 2f * (side + 0.5f) / Sides, around = side * 2.399963f, flat = Mathf.Sqrt(1f - up * up);
                Vector3 eye = new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat);
                if (Vector3.Dot(eye, front) >= 0f) LookFrom(eye, at, corners, middle, pixel, isSeen);
            });
        }
        // One ring more, so that no edge shows from a side in between.
        var isKept = new bool[points.Count];
        for (int i = 0; i < corners.Length; i++) if (isSeen[i / 3]) isKept[corners[i]] = true;
        triangles = new List<int>();
        for (int i = 0; i < corners.Length; i += 3)
            if (isKept[corners[i]] || isKept[corners[i + 1]] || isKept[corners[i + 2]]) triangles.AddRange(new[] { corners[i], corners[i + 1], corners[i + 2] });
    }

    static void LookFrom(Vector3 eye, Vector3[] at, int[] corners, Vector3 middle, float pixel, bool[] isSeen)
    {
        Vector3 right = Vector3.Cross(eye, Mathf.Abs(eye.y) > 0.9f ? Vector3.right : Vector3.up).normalized, top = Vector3.Cross(right, eye);
        // On the picture, with how near it is as z.
        Vector3[] flat = Array.ConvertAll(at, p => new Vector3(Vector3.Dot(p - middle, right) / pixel + Wide * 0.5f, Vector3.Dot(p - middle, top) / pixel + Wide * 0.5f, Vector3.Dot(p - middle, eye) / pixel));
        var near = new float[Wide * Wide];
        Array.Fill(near, float.MinValue);
        for (int i = 0; i < corners.Length; i += 3)
        {
            Vector3 a = flat[corners[i]], b = flat[corners[i + 1]], c = flat[corners[i + 2]];
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f) continue;
            int left = Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), last = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int down = Mathf.CeilToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), high = Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
            for (int y = down; y <= high; y++)
                for (int x = left; x <= last; x++)
                {
                    float v = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) / area, w = ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) / area;
                    if (v < 0f || w < 0f || v + w > 1f) continue;
                    float z = a.z + (b.z - a.z) * v + (c.z - a.z) * w;
                    if (z > near[y * Wide + x]) near[y * Wide + x] = z;
                }
        }
        bool IsFree(Vector3 p) => p.z + 1.5f > near[Mathf.RoundToInt(p.y) * Wide + Mathf.RoundToInt(p.x)];
        for (int i = 0; i < corners.Length; i += 3)
        {
            if (isSeen[i / 3]) continue;
            int ia = corners[i], ib = corners[i + 1], ic = corners[i + 2];
            // Its back is never drawn.
            if (Vector3.Dot(Vector3.Cross(at[ib] - at[ia], at[ic] - at[ia]), eye) <= 0f) continue;
            Vector3 a = flat[ia], b = flat[ib], c = flat[ic];
            if (IsFree((a + b + c) / 3f) || IsFree(a) || IsFree(b) || IsFree(c)) isSeen[i / 3] = true;
        }
    }
}
