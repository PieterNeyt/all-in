using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Loose triangles that can be cut along a plane, with everything Clay wants to know in every corner.
public class Snips
{
    public struct Corner : IEquatable<Corner>
    {
        public Vector3 Point, Normal;
        public Color Color;
        public Vector4 Surface, Second;

        public static Corner Mix(Corner a, Corner b, float t) => new Corner
        {
            Point = Vector3.Lerp(a.Point, b.Point, t), Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized, Color = Color.Lerp(a.Color, b.Color, t), Surface = Vector4.Lerp(a.Surface, b.Surface, t),
            // The kind of pattern has nothing in between.
            Second = new Vector4(Mathf.Lerp(a.Second.x, b.Second.x, t), Mathf.Lerp(a.Second.y, b.Second.y, t), Mathf.Lerp(a.Second.z, b.Second.z, t), a.Second.w),
        };

        public static Corner Of(Paint paint, Vector3 point, Vector3 normal) => new Corner
        {
            Point = point, Normal = normal, Color = paint.Color, Surface = new Vector4(paint.Gloss, paint.Metal, paint.Glow, paint.Scale), Second = new Vector4(paint.Second.r, paint.Second.g, paint.Second.b, (float)paint.Pattern),
        };

        public bool Equals(Corner o) => Point == o.Point && Normal == o.Normal && Color == o.Color && Surface == o.Surface && Second.w == o.Second.w;
        public override int GetHashCode() => (Mathf.RoundToInt(Point.x * 4096f), Mathf.RoundToInt(Point.y * 4096f), Mathf.RoundToInt(Point.z * 4096f)).GetHashCode();
    }

    // Three for each triangle, clockwise from outside.
    public readonly List<Corner> Corners = new List<Corner>();
    public int Triangles => Corners.Count / 3;

    public void Add(Corner a, Corner b, Corner c)
    {
        if (Vector3.Cross(b.Point - a.Point, c.Point - a.Point).sqrMagnitude < 1e-16f) return;
        Corners.Add(a);
        Corners.Add(b);
        Corners.Add(c);
    }

    public Snips Add(Snips other)
    {
        Corners.AddRange(other.Corners);
        return this;
    }

    public Snips Add(Mesh mesh, int level, Matrix4x4 to)
    {
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        Color[] colors = mesh.colors;
        List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        mesh.GetUVs(0, surfaces);
        mesh.GetUVs(2, seconds);
        Corner At(int i) => new Corner { Point = to.MultiplyPoint3x4(points[i]), Normal = to.MultiplyVector(normals[i]).normalized, Color = colors[i], Surface = surfaces[i], Second = seconds[i] };
        int[] corners = mesh.GetTriangles(0, Mathf.Min(level, mesh.lodCount - 1), true);
        for (int i = 0; i < corners.Length; i++) Corners.Add(At(corners[i]));
        return this;
    }

    public Snips Where(Func<Vector3, Vector3, bool> isKept)
    {
        var kept = new Snips();
        for (int i = 0; i < Corners.Count; i += 3)
        {
            Vector3 a = Corners[i].Point, b = Corners[i + 1].Point, c = Corners[i + 2].Point;
            if (isKept((a + b + c) / 3f, Vector3.Cross(b - a, c - a).normalized)) kept.Add(Corners[i], Corners[i + 1], Corners[i + 2]);
        }
        return kept;
    }

    public Snips Each(Func<Corner, Corner> how)
    {
        var made = new Snips();
        foreach (Corner corner in Corners) made.Corners.Add(how(corner));
        return made;
    }

    // What lies on the side the normal points to.
    public Snips Cut(Vector3 point, Vector3 normal)
    {
        var kept = new Snips();
        var piece = new List<Corner>(4);
        for (int i = 0; i < Corners.Count; i += 3)
        {
            piece.Clear();
            for (int k = 0; k < 3; k++)
            {
                Corner a = Corners[i + k], b = Corners[i + (k + 1) % 3];
                float da = Vector3.Dot(a.Point - point, normal), db = Vector3.Dot(b.Point - point, normal);
                if (da >= 0f) piece.Add(a);
                if (da >= 0f != db >= 0f) piece.Add(Corner.Mix(a, b, da / (da - db)));
            }
            for (int k = 2; k < piece.Count; k++) kept.Add(piece[0], piece[k - 1], piece[k]);
        }
        return kept;
    }

    public Snips Turned() 
    {
        var made = new Snips();
        for (int i = 0; i < Corners.Count; i += 3) foreach (int k in new[] { 0, 2, 1 }) made.Corners.Add(Corners[i + k]);
        return made;
    }

    // Corners that are the same become one. Gives the corners in the order of the mesh.
    public List<Corner> Into(Mesh mesh)
    {
        var known = new Dictionary<Corner, int>();
        var all = new List<Corner>();
        var triangles = new int[Corners.Count];
        for (int i = 0; i < Corners.Count; i++)
        {
            if (!known.TryGetValue(Corners[i], out int at))
            {
                known[Corners[i]] = at = all.Count;
                all.Add(Corners[i]);
            }
            triangles[i] = at;
        }
        mesh.indexFormat = all.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(all.ConvertAll(c => c.Point));
        mesh.SetNormals(all.ConvertAll(c => c.Normal));
        mesh.SetColors(all.ConvertAll(c => c.Color));
        mesh.SetUVs(0, all.ConvertAll(c => c.Surface));
        mesh.SetUVs(2, all.ConvertAll(c => c.Second));
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return all;
    }
}
