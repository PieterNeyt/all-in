using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// All triangles of a room in a tree, to shoot rays at on the processor. Safe to use from many threads at once.
public class RoomRays
{
    public struct Hit
    {
        public int Side;
        public float Far;
        public bool IsBack;
    }

    struct Node
    {
        public Vector3 Low, High;
        // Count 0: children at First and First + 1. Otherwise the triangles from First on.
        public int First, Count;
    }

    const int Bins = 12, Leaf = 4, Deepest = 64;

    public readonly Vector3[] A, Ab, Ac, Normal;
    public readonly Color[] Color;
    public readonly float[] Glow;
    // Which renderer a triangle belongs to.
    public readonly string[] Part;
    readonly Node[] nodes;
    int used = 1;

    // In the space of the root, so the room may stand anywhere.
    public static RoomRays Of(Transform root)
    {
        var corners = new List<Vector3>();
        var colors = new List<Color>();
        var glows = new List<float>();
        var parts = new List<string>();
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            // A shape that only throws a shadow is not there to be seen.
            if (filter.TryGetComponent(out MeshRenderer look) && look.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
            Mesh mesh = filter.sharedMesh;
            // Filled in by the game itself: the ropes of who is tied.
            if (mesh == null) continue;
            Matrix4x4 into = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            bool isMirrored = into.determinant < 0f;
            Vector3[] points = mesh.vertices.Select(into.MultiplyPoint3x4).ToArray();
            Color[] color = mesh.colors;
            var surface = new List<Vector4>();
            mesh.GetUVs(0, surface);
            int[] order = mesh.GetTriangles(0, 0, true);
            for (int i = 0; i < order.Length; i += 3)
            {
                int a = order[i], b = order[i + (isMirrored ? 2 : 1)], c = order[i + (isMirrored ? 1 : 2)];
                if (Vector3.Cross(points[b] - points[a], points[c] - points[a]).sqrMagnitude < 1e-14f) continue;
                corners.Add(points[a]);
                corners.Add(points[b]);
                corners.Add(points[c]);
                // A metal throws back less light in all directions.
                colors.Add(color[a] * (1f - 0.5f * surface[a].y));
                glows.Add(surface[a].z);
                parts.Add(filter.name);
            }
        }
        return new RoomRays(corners, colors, glows, parts);
    }

    public RoomRays(List<Vector3> corners, List<Color> colors, List<float> glows, List<string> parts)
    {
        int count = colors.Count;
        if (count == 0) throw new InvalidOperationException("A room without triangles.");
        var low = new Vector3[count];
        var high = new Vector3[count];
        var order = new int[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 a = corners[i * 3], b = corners[i * 3 + 1], c = corners[i * 3 + 2];
            (low[i], high[i], order[i]) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)), i);
        }
        nodes = new Node[count * 2];
        Split(0, 0, count, 0, order, low, high);

        (A, Ab, Ac, Normal) = (new Vector3[count], new Vector3[count], new Vector3[count], new Vector3[count]);
        (Color, Glow, Part) = (new Color[count], new float[count], new string[count]);
        for (int i = 0; i < count; i++)
        {
            int from = order[i];
            A[i] = corners[from * 3];
            Ab[i] = corners[from * 3 + 1] - A[i];
            Ac[i] = corners[from * 3 + 2] - A[i];
            Vector3 cross = Vector3.Cross(Ab[i], Ac[i]);
            Normal[i] = cross / cross.magnitude;
            (Color[i], Glow[i], Part[i]) = (colors[from], glows[from], parts[from]);
        }
    }

    static float Area(Vector3 size) => size.x * size.y + size.y * size.z + size.z * size.x;

    void Split(int at, int first, int count, int depth, int[] order, Vector3[] low, Vector3[] high)
    {
        Vector3 min = low[order[first]], max = high[order[first]], midMin = min + max, midMax = midMin;
        for (int i = first; i < first + count; i++)
        {
            int k = order[i];
            (min, max) = (Vector3.Min(min, low[k]), Vector3.Max(max, high[k]));
            (midMin, midMax) = (Vector3.Min(midMin, low[k] + high[k]), Vector3.Max(midMax, low[k] + high[k]));
        }
        nodes[at] = new Node { Low = min, High = max, First = first, Count = count };
        Vector3 wide = midMax - midMin;
        int axis = wide.x > wide.y && wide.x > wide.z ? 0 : wide.y > wide.z ? 1 : 2;
        if (count <= Leaf || wide[axis] < 1e-5f || depth >= Deepest - 2) return;

        // The cheapest of a few places to cut: small boxes with much in them.
        float scale = Bins * 0.9999f / wide[axis];
        // Mono keeps more digits halfway, so the outermost can fall just outside.
        int Bin(int k) => Mathf.Clamp((int)((low[k][axis] + high[k][axis] - midMin[axis]) * scale), 0, Bins - 1);
        var counts = new int[Bins];
        var lows = new Vector3[Bins];
        var highs = new Vector3[Bins];
        for (int i = first; i < first + count; i++)
        {
            int k = order[i], bin = Bin(k);
            (lows[bin], highs[bin]) = counts[bin]++ == 0 ? (low[k], high[k]) : (Vector3.Min(lows[bin], low[k]), Vector3.Max(highs[bin], high[k]));
        }
        float Cost(int from, int to)
        {
            int inside = 0;
            Vector3 a = Vector3.positiveInfinity, b = Vector3.negativeInfinity;
            for (int bin = from; bin < to; bin++)
                if (counts[bin] > 0) (inside, a, b) = (inside + counts[bin], Vector3.Min(a, lows[bin]), Vector3.Max(b, highs[bin]));
            return inside == 0 ? float.PositiveInfinity : inside * Area(b - a);
        }
        int cut = Enumerable.Range(1, Bins - 1).OrderBy(c => Cost(0, c) + Cost(c, Bins)).First();

        int middle = first;
        for (int i = first; i < first + count; i++)
            if (Bin(order[i]) < cut) (order[i], order[middle], middle) = (order[middle], order[i], middle + 1);
        int child = used;
        used += 2;
        (nodes[at].First, nodes[at].Count) = (child, 0);
        Split(child, first, middle - first, depth + 1, order, low, high);
        Split(child + 1, middle, first + count - middle, depth + 1, order, low, high);
    }

    // The nearest triangle on the way, seen from the front or the back.
    public bool Shoot(Vector3 from, Vector3 direction, float far, out Hit hit) => Shoot(from, direction, far, false, out hit);

    public bool IsBlocked(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        float far = way.magnitude;
        return far > 1e-5f && Shoot(from, way / far, far, true, out _);
    }

    bool Shoot(Vector3 from, Vector3 d, float far, bool isAnyEnough, out Hit hit)
    {
        hit = new Hit { Side = -1, Far = far };
        float ix = 1f / (d.x == 0f ? 1e-20f : d.x), iy = 1f / (d.y == 0f ? 1e-20f : d.y), iz = 1f / (d.z == 0f ? 1e-20f : d.z);
        Span<int> waiting = stackalloc int[Deepest * 2];
        int count = 1;
        waiting[0] = 0;
        while (count > 0)
        {
            ref Node node = ref nodes[waiting[--count]];
            float ax = (node.Low.x - from.x) * ix, bx = (node.High.x - from.x) * ix, ay = (node.Low.y - from.y) * iy, by = (node.High.y - from.y) * iy, az = (node.Low.z - from.z) * iz, bz = (node.High.z - from.z) * iz;
            float enter = Math.Max(Math.Max(Math.Min(ax, bx), Math.Min(ay, by)), Math.Max(Math.Min(az, bz), 0f)), leave = Math.Min(Math.Min(Math.Max(ax, bx), Math.Max(ay, by)), Math.Min(Math.Max(az, bz), hit.Far));
            if (enter > leave * 1.000001f) continue;
            if (node.Count == 0)
            {
                // The child that lies nearest is looked at first.
                ref Node one = ref nodes[node.First];
                ref Node two = ref nodes[node.First + 1];
                bool isTwoNearer = Along(one, d) > Along(two, d);
                waiting[count++] = isTwoNearer ? node.First : node.First + 1;
                waiting[count++] = isTwoNearer ? node.First + 1 : node.First;
                continue;
            }
            for (int i = node.First; i < node.First + node.Count; i++)
            {
                Vector3 e = Ab[i], f = Ac[i], a = A[i];
                float px = d.y * f.z - d.z * f.y, py = d.z * f.x - d.x * f.z, pz = d.x * f.y - d.y * f.x;
                float area = e.x * px + e.y * py + e.z * pz;
                if (area > -1e-12f && area < 1e-12f) continue;
                float over = 1f / area, tx = from.x - a.x, ty = from.y - a.y, tz = from.z - a.z;
                float u = (tx * px + ty * py + tz * pz) * over;
                if (u < 0f || u > 1f) continue;
                float qx = ty * e.z - tz * e.y, qy = tz * e.x - tx * e.z, qz = tx * e.y - ty * e.x;
                float v = (d.x * qx + d.y * qy + d.z * qz) * over;
                if (v < 0f || u + v > 1f) continue;
                float t = (f.x * qx + f.y * qy + f.z * qz) * over;
                if (t <= 1e-4f || t >= hit.Far) continue;
                (hit.Side, hit.Far, hit.IsBack) = (i, t, area < 0f);
                if (isAnyEnough) return true;
            }
        }
        return hit.Side >= 0;
    }

    static float Along(in Node node, Vector3 d) => (node.Low.x + node.High.x) * d.x + (node.Low.y + node.High.y) * d.y + (node.Low.z + node.High.z) * d.z;
}
