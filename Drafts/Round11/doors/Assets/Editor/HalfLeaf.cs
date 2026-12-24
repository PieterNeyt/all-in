using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The half of a leaf at its hinge, cut through the middle; the right one is its mirror, so that the bands of iron sit on both hinges.
public class HalfLeaf
{
    public struct Corner
    {
        public Vector3 At, Normal;
        public Vector4 Color, Surface, Second;
    }

    // The ring to pull with its plate and keyhole, and how far it goes to sit beside the middle, below the band.
    static readonly Vector3 RingLow = new Vector3(2.18f, 0.87f, -1f), RingHigh = new Vector3(2.36f, 1.29f, 1f), RingGoes = new Vector3(-1.15f, -0.1f, 0f);

    public readonly List<Corner> Corners = new List<Corner>();
    public readonly List<int> Triangles = new List<int>();

    public static HalfLeaf Of(Corner[] corners, int[] triangles, float middle, bool isRight)
    {
        var half = new HalfLeaf();
        var open = new List<(Corner a, Corner b)>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Corner[] three = { corners[triangles[i]], corners[triangles[i + 1]], corners[triangles[i + 2]] };
            if (three.All(IsRing)) half.Add(three.Select(c => { c.At += RingGoes; return c; }).ToArray());
            else half.Cut(three, middle, open);
        }
        half.Close(open);
        if (isRight) half.Mirror();
        return half;
    }

    static bool IsRing(Corner c) => c.At.x > RingLow.x && c.At.x < RingHigh.x && c.At.y > RingLow.y && c.At.y < RingHigh.y;

    void Add(IList<Corner> face)
    {
        for (int i = 2; i < face.Count; i++)
        {
            Triangles.AddRange(new[] { Corners.Count, Corners.Count + i - 1, Corners.Count + i });
        }
        Corners.AddRange(face);
    }

    void Cut(Corner[] three, float middle, List<(Corner a, Corner b)> open)
    {
        var kept = new List<Corner>();
        var edge = new List<Corner>();
        for (int i = 0; i < 3; i++)
        {
            Corner a = three[i], b = three[(i + 1) % 3];
            if (a.At.x <= middle) kept.Add(a);
            if (a.At.x <= middle == b.At.x <= middle) continue;
            Corner between = Mix(a, b, (middle - a.At.x) / (b.At.x - a.At.x));
            kept.Add(between);
            edge.Add(between);
        }
        if (kept.Count > 2) Add(kept);
        if (edge.Count == 2) open.Add((edge[0], edge[1]));
    }

    static Corner Mix(Corner a, Corner b, float t) => new Corner
    {
        At = Vector3.Lerp(a.At, b.At, t), Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
        Color = Vector4.Lerp(a.Color, b.Color, t), Surface = Vector4.Lerp(a.Surface, b.Surface, t), Second = Vector4.Lerp(a.Second, b.Second, t)
    };

    // Whatever was cut through gets an end. All of it lies on one face of the leaf, each piece at its own height.
    void Close(List<(Corner a, Corner b)> open)
    {
        foreach (var face in open.GroupBy(e => e.a.At.z > 0.04f))
        {
            var piece = new List<(Corner a, Corner b)>();
            float top = float.NegativeInfinity;
            foreach (var edge in face.OrderBy(e => Mathf.Min(e.a.At.y, e.b.At.y)))
            {
                if (Mathf.Min(edge.a.At.y, edge.b.At.y) > top + 0.002f) End(piece);
                piece.Add(edge);
                top = Mathf.Max(top, Mathf.Max(edge.a.At.y, edge.b.At.y));
            }
            End(piece);
        }
    }

    void End(List<(Corner a, Corner b)> piece)
    {
        if (piece.Count > 1)
        {
            Corner heart = piece[0].a;
            heart.At = piece.Aggregate(Vector3.zero, (sum, e) => sum + e.a.At + e.b.At) / (2f * piece.Count);
            foreach (var edge in piece)
            {
                bool isTurned = Vector3.Cross(edge.a.At - heart.At, edge.b.At - heart.At).x < 0f;
                Add(new[] { heart, isTurned ? edge.b : edge.a, isTurned ? edge.a : edge.b }.Select(c => { c.Normal = Vector3.right; return c; }).ToArray());
            }
        }
        piece.Clear();
    }

    void Mirror()
    {
        for (int i = 0; i < Corners.Count; i++)
        {
            Corner c = Corners[i];
            (c.At.x, c.Normal.x) = (-c.At.x, -c.Normal.x);
            Corners[i] = c;
        }
        for (int i = 0; i < Triangles.Count; i += 3) (Triangles[i + 1], Triangles[i + 2]) = (Triangles[i + 2], Triangles[i + 1]);
    }
}
