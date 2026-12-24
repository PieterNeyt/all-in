using System;
using System.Collections.Generic;
using UnityEngine;
using static Stonework;

// Shapes with as few triangles as they can have: the normals make them round, and what nobody sees is not there.
public static class Lean
{
    // A block of 12 triangles that looks along +z. Its front is a little smaller, and that slope catches the light like a worn edge.
    public static void Slab(Sculpt s, Paint paint, Vector3 middle, Vector3 half, float slope, Quaternion? turn = null)
    {
        Quaternion way = turn ?? Quaternion.identity;
        Vector3 back = middle - way * V(0f, 0f, half.z);
        s.Prism(paint, back, H(half.x, half.y), back + V(0f, half.z * 2f, 0f), H(half.x - slope, half.y - slope), way * Quaternion.Euler(90f, 0f, 0f));
    }

    // A cord without ends. Where the radius is 0 it comes to a point.
    public static void Cord(Sculpt s, Paint paint, IReadOnlyList<Vector3> path, Func<float, float> radius, int sides)
    {
        int last = path.Count - 1;
        var ways = new Vector3[path.Count];
        var asides = new Vector3[path.Count];
        for (int i = 0; i <= last; i++)
        {
            ways[i] = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 before = i > 0 ? asides[i - 1] : Vector3.Cross(ways[0], Mathf.Abs(ways[0].y) > 0.9f ? Vector3.right : Vector3.up);
            asides[i] = Vector3.ProjectOnPlane(before, ways[i]).normalized;
        }
        s.Sheet(paint, (r, c) =>
        {
            int i = Mathf.RoundToInt(r * last);
            float a = c * 2f * Mathf.PI;
            Vector3 outward = asides[i] * Mathf.Cos(a) + Vector3.Cross(ways[i], asides[i]) * Mathf.Sin(a);
            return (path[i] + outward * radius(r), outward);
        }, path.Count, sides + 1);
    }

    public static void Cord(Sculpt s, Paint paint, float radius, int sides, params Vector3[] path) => Cord(s, paint, path, _ => radius, sides);

    // Two triangles that lie on something: a stroke of paint, a stitch.
    public static void Stroke(Sculpt s, Paint paint, Vector3 from, Vector3 to, Vector3 outward, float wide)
    {
        Vector3 aside = Vector3.Cross(to - from, outward).normalized * wide;
        Flat(s, paint, outward, from - aside, from + aside, to + aside, to - aside);
    }

    // The head of a nail or a rivet.
    public static void Head(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size, float high, int sides = 5) => s.Lathe(paint, at, outward, sides, H(size, 0f), H(0f, high));

    // One link of a chain, seen from the front: every other one stands on its side.
    public static void Link(Sculpt s, Paint paint, Vector3 middle, Vector3 along, float half, float thick, bool isUpright)
    {
        along = along.normalized;
        Vector3 across = Vector3.Cross(Vector3.forward, along).normalized;
        if (isUpright)
        {
            Cord(s, paint, thick * 1.5f, 3, middle - along * half, middle + along * half);
            return;
        }
        // Round by its normals only.
        int first = s.Count;
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            Vector3 way = along * Mathf.Cos(a) + across * Mathf.Sin(a);
            Vector3 On(float less) => middle + along * (Mathf.Cos(a) * (half - less)) + across * (Mathf.Sin(a) * (half * 0.6f - less)) + Vector3.forward * thick;
            s.Add(On(0f), (way + Vector3.forward * 0.5f).normalized, paint);
            s.Add(On(thick * 2f), (Vector3.forward * 0.5f - way).normalized, paint);
        }
        for (int i = 0; i < 6; i++)
        {
            int a = first + i * 2, b = first + (i + 1) % 6 * 2;
            s.Triangle(a, b, b + 1);
            s.Triangle(a, b + 1, a + 1);
        }
    }
}
