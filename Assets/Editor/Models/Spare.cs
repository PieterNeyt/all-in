using System;
using System.Linq;
using UnityEngine;

// What rooms have hundreds of, with as few triangles as it can have: the normals make it round.
public static class Spare
{
    // For what is high up, or made of many small pieces: its surface may move twice as far as usual.
    public static Sculpt Rough(Sculpt s)
    {
        if (!Model.ForFilm) Sculpt.Lighten(0.5f, s);
        return s;
    }

    // A stone with worn edges, 44 triangles. The slanted edge touches the round one it stands for at its middle.
    public static void Block(Sculpt s, Paint paint, Vector3 middle, Vector3 half, float round, Quaternion? turn = null)
    {
        Quaternion rotation = turn ?? Quaternion.identity;
        round = 0.6f * Mathf.Min(round, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.9f);
        int first = s.Count;
        // Every corner has three points, one on each of its faces.
        for (int corner = 0; corner < 8; corner++)
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 at = Vector3.zero, normal = Vector3.zero;
                for (int k = 0; k < 3; k++) at[k] = ((corner >> k & 1) * 2 - 1) * (half[k] - (k == axis ? 0f : round));
                normal[axis] = Mathf.Sign(at[axis]);
                s.Add(middle + rotation * at, rotation * normal, paint);
            }
        void Four(int a, int b, int c, int d)
        {
            s.Triangle(first + a, first + b, first + c);
            s.Triangle(first + a, first + c, first + d);
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int along = 1 << axis, b = (axis + 1) % 3, c = (axis + 2) % 3;
            for (int side = 0; side < 2; side++) { int f = side * along; Four(f * 3 + axis, (f + (1 << b)) * 3 + axis, (f + (1 << b) + (1 << c)) * 3 + axis, (f + (1 << c)) * 3 + axis); }
            for (int edge = 0; edge < 4; edge++) { int e = (edge & 1) * (1 << b) + (edge >> 1) * (1 << c); Four(e * 3 + b, (e + along) * 3 + b, (e + along) * 3 + c, e * 3 + c); }
        }
        for (int corner = 0; corner < 8; corner++) s.Triangle(first + corner * 3, first + corner * 3 + 1, first + corner * 3 + 2);
    }

    // A tile or a brick, two triangles: its light turns away at the edges. Lean: how much.
    public static void Tile(Sculpt s, Paint paint, Vector3 outward, float lean, params Vector3[] corners)
    {
        Vector3 heart = corners.Aggregate(Vector3.zero, (sum, p) => sum + p / corners.Length);
        int first = s.Count;
        foreach (Vector3 p in corners) s.Add(p, (outward + (p - heart).normalized * lean).normalized, paint);
        for (int i = 2; i < corners.Length; i++) s.Triangle(first, first + i - 1, first + i);
    }

    // A tile on a wall, four triangles: only its upper edge is slanted, the one that catches the light.
    public static void Glazed(Sculpt s, Paint paint, Vector3 outward, float edge, float deep, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 up = (d - a).normalized, along = (b - a).normalized;
        const float joint = 0.005f;
        (a, b, c, d) = (a + (along + up) * joint, b + (up - along) * joint, c - along * joint, d + along * joint);
        Tile(s, paint, outward, 0.08f, a, b, c - up * edge, d - up * edge);
        Tile(s, paint, (outward + up).normalized, 0f, d - up * edge, c - up * edge, c - outward * deep, d - outward * deep);
    }

    // A raised line on something, without the back that lies against it.
    public static void Welt(Sculpt s, Paint paint, Vector3[] path, Func<int, Vector3> outward, Func<float, float> thick)
    {
        int first = s.Count, last = path.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            Vector3 along = path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)], up = Vector3.ProjectOnPlane(outward(i), along).normalized, aside = Vector3.Cross(along, up).normalized;
            float wide = thick(i / (float)last);
            s.Add(path[i] - aside * wide, (up * 0.35f - aside).normalized, paint);
            s.Add(path[i] + up * wide, up, paint);
            s.Add(path[i] + aside * wide, (up * 0.35f + aside).normalized, paint);
        }
        for (int i = 0; i < last; i++)
            for (int k = 0; k < 2; k++)
            {
                int a = first + i * 3 + k;
                // Along the shorter diagonal, or a line that winds gets lumps.
                bool isShort = (s.Points[a + 4] - s.Points[a]).sqrMagnitude <= (s.Points[a + 3] - s.Points[a + 1]).sqrMagnitude;
                s.Triangle(a, a + 1, isShort ? a + 4 : a + 3);
                s.Triangle(isShort ? a : a + 1, a + 4, a + 3);
            }
    }
}
