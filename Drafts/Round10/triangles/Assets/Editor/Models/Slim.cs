using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Takes corners out of a shape one by one, always the one that is missed the least, and knows how far the surface has moved since.
// Only existing corners stay, so colours, patterns and normals remain exactly what the maker gave them.
public class Slim
{
    // How many metres a wrong normal or colour counts for, per metre of surface that shows it.
    const float NormalWeight = 0.02f, PaintWeight = 0.04f;
    const float Same = 1e-5f;

    readonly Vector3[][] poses;       // the same points in every shape the part can take; most parts have one
    readonly Vector3[] normals;
    Vector3[] points;
    readonly Vector4[][] paints;
    readonly int[] corner;            // three wedges for each triangle; a wedge is a point with one normal and one paint
    readonly int[] place;             // wedge to place: wedges on the same spot are one place
    readonly List<int>[] around;      // place to its triangles
    readonly bool[] isGone, isAsked;
    readonly int[] group;             // place to the loose piece it belongs to
    readonly float[] groupSize, moved;
    float far;                        // of the last question to Cost: metres, without what is added for small pieces
    readonly int[] stamp;
    readonly Heap heap = new Heap();
    readonly List<int> nearA = new List<int>(), nearB = new List<int>(), thirds = new List<int>();
    public int Count { get; private set; }

    // ---- How fine a part has to be

    // Metres on the diagonal of a part: how far its surface may move without anybody seeing it from as close as people come.
    public static float Fine(float size) => Mathf.Clamp(0.0015f * Mathf.Pow(size, 0.6f), 0.0003f, 0.003f);

    // The most triangles a part of this size gets. A cup 400, a chair 2,500, a wall of ten metres 6,700.
    public static int Budget(float size) => Mathf.RoundToInt(Mathf.Clamp(1500f * Mathf.Pow(size, 0.65f), 250f, 10000f));

    const int MostLevels = 8, Fewest = 24;
    // One pixel on a screen of 1080 lines that shows 60 degrees, in metres for every metre away.
    const float Pixel = 0.00107f;

    // Simpler shapes of a finished mesh, each twice as rough as the one before, and the curve that makes Unity change them
    // where the difference is one pixel. The curve Unity makes itself waits until a chair is thirteen pixels high.
    // Others are the same points in the other shapes the mesh can take.
    public static void Levels(Mesh mesh, float worth = 1f, params Vector3[][] others)
    {
        int[] full = mesh.triangles;
        float size = mesh.bounds.size.magnitude, fine = Fine(size) / worth, error = fine;
        if (full.Length / 3 < Fewest * 2) return;
        var slim = new Slim(others.Prepend(mesh.vertices).ToArray(), mesh.normals, PaintsOf(mesh), full);
        var all = new List<int>(full);
        var levels = new List<MeshLodRange> { new MeshLodRange(0, (uint)full.Length) };
        while (levels.Count < MostLevels)
        {
            error *= 2f;
            // Less than one pixel.
            slim.Sweep(error);
            slim.To(error, Fewest);
            if (slim.Count < Fewest / 2) break;
            // A level that saves nothing holds the place of its distance.
            int[] left = slim.Triangles();
            levels.Add(new MeshLodRange((uint)all.Count, (uint)left.Length));
            all.AddRange(left);
        }
        while (levels.Count > 1 && levels[levels.Count - 1].indexCount > levels[levels.Count - 2].indexCount * 0.9f)
        {
            all.RemoveRange((int)levels[levels.Count - 1].indexStart, (int)levels[levels.Count - 1].indexCount);
            levels.RemoveAt(levels.Count - 1);
        }
        if (levels.Count == 1) return;
        mesh.SetTriangles(all, 0, false);
        mesh.lodCount = levels.Count;
        mesh.SetLods(levels.ToArray(), 0);
        // Unity measures to the middle, but somebody can stand half its size closer by.
        float pixels = size / (size * 0.5f * Pixel + fine * 2f);
        mesh.lodSelectionCurve = new Mesh.LodSelectionCurve { lodSlope = 1f, lodBias = 1f + Mathf.Log(pixels, 2f) };
    }

    // The roughest shape that still throws the same shadow: at most 5 cm off. The last ones would stick out of what they belong to.
    public static int ShadowLevel(Mesh mesh) => Mathf.Min(4, mesh.lodCount - 1);

    static Vector4[][] PaintsOf(Mesh mesh)
    {
        List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        mesh.GetUVs(0, surfaces);
        mesh.GetUVs(2, seconds);
        return new[] { Array.ConvertAll(mesh.colors, c => (Vector4)c), surfaces.ToArray(), seconds.ToArray() };
    }

    // ---- The work

    public Slim(Vector3[][] poses, Vector3[] normals, Vector4[][] paints, IReadOnlyList<int> triangles)
    {
        (this.poses, points, this.normals, this.paints) = (poses, poses[0], normals, paints);
        int[] first = FirstOnSpot(points), wedge = new int[points.Length];
        var others = new Dictionary<int, List<int>>();
        for (int i = 0; i < points.Length; i++)
        {
            if (!others.TryGetValue(first[i], out List<int> here)) others[first[i]] = here = new List<int>();
            wedge[i] = i;
            foreach (int other in here) if (Differ(i, other) < 1e-3f) { wedge[i] = other; break; }
            if (wedge[i] == i) here.Add(i);
        }
        place = first;
        around = new List<int>[points.Length];
        var kept = new List<int>(triangles.Count);
        for (int t = 0; t < triangles.Count; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            if (first[a] == first[b] || first[b] == first[c] || first[a] == first[c]) continue;
            kept.Add(wedge[a]);
            kept.Add(wedge[b]);
            kept.Add(wedge[c]);
        }
        corner = kept.ToArray();
        Count = corner.Length / 3;
        isGone = new bool[Count];
        for (int i = 0; i < corner.Length; i++) (around[place[corner[i]]] ??= new List<int>(6)).Add(i / 3);

        moved = new float[points.Length];
        stamp = new int[points.Length];
        isAsked = new bool[points.Length];
        group = new int[points.Length];
        groupSize = Groups();
        for (int p = 0; p < points.Length; p++) if (around[p] != null) Ask(p);
    }

    // Rounds an edge with light instead of with triangles: a small face takes over the normal of the large one beside it, unless it bends more than this.
    const float Bend = 0.62f, Small = 0.3f;

    public static Vector3[] Soften(Vector3[] points, Vector3[] normals, IReadOnlyList<int> triangles)
    {
        int[] first = FirstOnSpot(points);
        var weight = new float[points.Length];
        for (int t = 0; t < triangles.Count; t += 3)
        {
            float area = Vector3.Cross((points[triangles[t + 1]] - points[triangles[t]]) * 100f, (points[triangles[t + 2]] - points[triangles[t]]) * 100f).magnitude;
            for (int k = 0; k < 3; k++) weight[triangles[t + k]] += area;
        }
        var soft = (Vector3[])normals.Clone();
        foreach (var spot in Enumerable.Range(0, points.Length).Where(i => weight[i] > 0f).GroupBy(i => first[i]))
        {
            var left = spot.OrderByDescending(i => weight[i]).ToList();
            while (left.Count > 1)
            {
                int large = left[0];
                left.RemoveAt(0);
                foreach (int i in left)
                    if (weight[i] < weight[large] * Small && Vector3.Dot(normals[large], normals[i]) > Bend) soft[i] = normals[large];
                left.RemoveAll(i => soft[i] == normals[large]);
            }
        }
        return soft;
    }

    static int[] FirstOnSpot(Vector3[] points)
    {
        var cells = new Dictionary<(int, int, int), List<int>>();
        var first = new int[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 p = points[i] / (Same * 4f);
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            int Side(float v, int cell) => v - cell > 0.5f ? 1 : -1;
            int sx = Side(p.x, x), sy = Side(p.y, y), sz = Side(p.z, z);
            first[i] = -1;
            for (int k = 0; k < 8 && first[i] < 0; k++)
                if (cells.TryGetValue((x + (k & 1) * sx, y + (k >> 1 & 1) * sy, z + (k >> 2) * sz), out List<int> near))
                    foreach (int other in near) if ((points[other] - points[i]).sqrMagnitude < Same * Same) { first[i] = other; break; }
            if (first[i] >= 0) continue;
            first[i] = i;
            if (!cells.TryGetValue((x, y, z), out List<int> own)) cells[(x, y, z)] = own = new List<int>();
            own.Add(i);
        }
        return first;
    }

    // Loose pieces, and how large each one is.
    float[] Groups()
    {
        for (int p = 0; p < group.Length; p++) group[p] = p;
        int Root(int p) { while (group[p] != p) p = group[p] = group[group[p]]; return p; }
        for (int i = 0; i < corner.Length; i += 3)
        {
            int a = Root(place[corner[i]]);
            group[Root(place[corner[i + 1]])] = a;
            group[Root(place[corner[i + 2]])] = a;
        }
        var low = new Dictionary<int, (Vector3 min, Vector3 max)>();
        var size = new float[group.Length];
        for (int p = 0; p < group.Length; p++)
        {
            if (around[p] == null) continue;
            group[p] = Root(p);
            low[group[p]] = low.TryGetValue(group[p], out var box) ? (Vector3.Min(box.min, points[p]), Vector3.Max(box.max, points[p])) : (points[p], points[p]);
        }
        foreach (var box in low) size[box.Key] = (box.Value.max - box.Value.min).magnitude;
        return size;
    }

    static bool IsOtherPattern(Vector4 a, Vector4 b) => Mathf.Abs(a.w - b.w) > 1e-3f;

    // Paints: colour, surface (its w is the scale of the pattern), second colour (its w is the pattern).
    float Differ(int a, int b)
    {
        float most = (normals[a] - normals[b]).sqrMagnitude;
        foreach (Vector4[] paint in paints) most = Mathf.Max(most, (paint[a] - paint[b]).sqrMagnitude);
        return Mathf.Sqrt(most);
    }

    bool CanBecome(int a, int b) => !IsOtherPattern(paints[1][a], paints[1][b]) && !IsOtherPattern(paints[2][a], paints[2][b]);

    // Which wedge at the other place takes over from this one: the one it already shares a triangle with, or the one most like it.
    int Heir(int wedge, int to)
    {
        int best = -1;
        float least = float.MaxValue;
        foreach (int t in around[to])
            for (int k = 0; k < 3; k++)
            {
                int other = corner[t * 3 + k];
                if (place[other] != to || !CanBecome(wedge, other)) continue;
                bool isBeside = corner[t * 3] == wedge || corner[t * 3 + 1] == wedge || corner[t * 3 + 2] == wedge;
                float cost = Differ(wedge, other) - (isBeside ? 10f : 0f);
                if (cost < least) (least, best) = (cost, other);
            }
        return best;
    }

    bool Has(int t, int p) => place[corner[t * 3]] == p || place[corner[t * 3 + 1]] == p || place[corner[t * 3 + 2]] == p;

    void Neighbours(int p, List<int> found)
    {
        found.Clear();
        foreach (int t in around[p])
            for (int k = 0; k < 3; k++)
            {
                int other = place[corner[t * 3 + k]];
                if (other != p && !found.Contains(other)) found.Add(other);
            }
    }

    // How far the surface moves when this place goes over into that one; infinite when it cannot.
    float Cost(int from, int to)
    {
        if (around[to] == null) return float.PositiveInfinity;
        int shared = 0, both = 0;
        thirds.Clear();
        foreach (int t in around[from])
        {
            if (!Has(t, to)) continue;
            shared++;
            for (int k = 0; k < 3; k++)
            {
                int third = place[corner[t * 3 + k]];
                if (third != from && third != to && !thirds.Contains(third)) thirds.Add(third);
            }
        }
        Neighbours(to, nearB);
        foreach (int p in nearA) if (nearB.Contains(p)) both++;
        // Otherwise a tube would fold shut or two sheets would grow together.
        if (both != thirds.Count || around[from].Count <= shared) return float.PositiveInfinity;

        float worst = Border(from, to);
        if (float.IsPositiveInfinity(worst)) return worst;
        for (int i = 0; i < around[from].Count; i++)
        {
            int own = Wedge(around[from][i], from);
            bool isDone = false;
            for (int j = 0; j < i && !isDone; j++) isDone = Wedge(around[from][j], from) == own;
            if (isDone) continue;
            int heir = Heir(own, to);
            if (heir < 0) return float.PositiveInfinity;
            foreach (Vector3[] pose in poses)
            {
                points = pose;
                worst = Mathf.Max(worst, Missed(own, heir, from, to));
            }
            points = poses[0];
            if (float.IsPositiveInfinity(worst)) return worst;
        }
        worst = far = worst + moved[from];
        // A tile or a brick that sinks into its wall is a hole in the pattern, however little it moves: only when it is a few pixels itself. Nails may.
        float whole = groupSize[group[from]];
        return whole > 0.06f && worst > whole * 0.05f ? Mathf.Max(worst, whole * 0.25f) : worst;
    }

    // A loose edge stays where it is: a hole would close over and a wall would grow over what stands before it.
    float Border(int from, int to)
    {
        int one = -1, two = -1;
        foreach (int p in nearA)
        {
            int third = -1;
            bool isInside = false;
            foreach (int t in around[from])
            {
                if (!Has(t, p)) continue;
                int other = place[corner[t * 3]];
                for (int k = 1; other == from || other == p; k++) other = place[corner[t * 3 + k]];
                isInside |= third >= 0 && other != third;
                third = other;
            }
            if (isInside) continue;
            if (two >= 0) return float.PositiveInfinity;
            (one, two) = (p, one);
        }
        if (one < 0) return 0f;
        if (two < 0 || to != one && to != two) return float.PositiveInfinity;
        float worst = 0f;
        foreach (Vector3[] pose in poses)
        {
            Vector3 along = pose[two] - pose[one], off = pose[from] - pose[one];
            worst = Mathf.Max(worst, (off - along * Mathf.Clamp01(Vector3.Dot(off, along) / Mathf.Max(along.sqrMagnitude, 1e-12f))).magnitude);
        }
        return worst;
    }

    int Wedge(int t, int p) => place[corner[t * 3]] == p ? corner[t * 3] : place[corner[t * 3 + 1]] == p ? corner[t * 3 + 1] : corner[t * 3 + 2];

    // The place of the wedge against the triangles that stay behind on its side of the seam.
    float Missed(int own, int heir, int from, int to)
    {
        Vector3 p = points[own];
        float nearest = float.MaxValue;
        int a = 0, b = 0, c = 0;
        Vector3 weights = default;
        bool isAny = false;
        float worst = 0f;
        foreach (int t in around[from])
        {
            if (Wedge(t, from) != own) continue;
            isAny = true;
            int x = corner[t * 3], y = corner[t * 3 + 1], z = corner[t * 3 + 2];
            Vector3 before = Vector3.Cross(points[y] - points[x], points[z] - points[x]);
            if (Has(t, to)) continue;
            if (x == own) x = heir; else if (y == own) y = heir; else z = heir;
            Vector3 after = Vector3.Cross(points[y] - points[x], points[z] - points[x]);
            // No triangle turns over or becomes a line. In a mouth that is shut they all are lines.
            if (points == poses[0] && (Vector3.Dot(before, after) < 0.35f * before.magnitude * after.magnitude || after.sqrMagnitude < 1e-16f)) return float.PositiveInfinity;
            worst = Mathf.Max(worst, Astray(from, points[heir], points[x], points[y], points[z]));
            float far = Nearest(p, points[x], points[y], points[z], out Vector3 on);
            if (far < nearest) (nearest, a, b, c, weights) = (far, x, y, z, on);
        }
        if (nearest == float.MaxValue)
        {
            // Everything this wedge had was between the two places: a strip along a seam or an edge goes.
            return isAny ? Slot(own, from, to) : 0f;
        }
        float wide = Mathf.Sqrt(Mathf.Max((points[a] - points[b]).sqrMagnitude, Mathf.Max((points[b] - points[c]).sqrMagnitude, (points[c] - points[a]).sqrMagnitude)));
        Vector3 normal = (normals[a] * weights.x + normals[b] * weights.y + normals[c] * weights.z).normalized;
        float cost = Mathf.Max(nearest, worst) + (normal - normals[own]).magnitude * wide * NormalWeight;
        foreach (Vector4[] paint in paints)
        {
            Vector4 off = paint[a] * weights.x + paint[b] * weights.y + paint[c] * weights.z - paint[own];
            cost += off.magnitude * wide * PaintWeight;
        }
        return cost;
    }

    // How far a new triangle lies from what was there: otherwise it covers the hole of a ring.
    float Astray(int from, Vector3 heir, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 middle = (a + b + c) / 3f, across = (middle * 3f - heir) / 2f;
        float one = float.MaxValue, two = float.MaxValue;
        foreach (int t in around[from])
        {
            Vector3 x = points[corner[t * 3]], y = points[corner[t * 3 + 1]], z = points[corner[t * 3 + 2]];
            one = Mathf.Min(one, Nearest(middle, x, y, z, out _));
            two = Mathf.Min(two, Nearest((heir + across) / 2f, x, y, z, out _));
        }
        return Mathf.Max(one, two);
    }

    // How wide the strip was that vanishes.
    float Slot(int own, int from, int to)
    {
        float wide = 0f;
        foreach (int t in around[from])
        {
            if (Wedge(t, from) != own) continue;
            Vector3 a = points[corner[t * 3]], b = points[corner[t * 3 + 1]], c = points[corner[t * 3 + 2]];
            float longest = Mathf.Sqrt(Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)));
            wide += Vector3.Cross(b - a, c - a).magnitude / longest;
        }
        return wide;
    }

    static float Nearest(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out Vector3 weights)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        Vector3 bp = p - b, cp = p - c;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp), d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        float va = d3 * d6 - d5 * d4, vb = d5 * d2 - d1 * d6, vc = d1 * d4 - d3 * d2;
        if (d1 <= 0f && d2 <= 0f) weights = new Vector3(1f, 0f, 0f);
        else if (d3 >= 0f && d4 <= d3) weights = new Vector3(0f, 1f, 0f);
        else if (d6 >= 0f && d5 <= d6) weights = new Vector3(0f, 0f, 1f);
        else if (vc <= 0f && d1 >= 0f && d3 <= 0f) weights = new Vector3(1f - d1 / (d1 - d3), d1 / (d1 - d3), 0f);
        else if (vb <= 0f && d2 >= 0f && d6 <= 0f) weights = new Vector3(1f - d2 / (d2 - d6), 0f, d2 / (d2 - d6));
        else if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) { float w = (d4 - d3) / (d4 - d3 + d5 - d6); weights = new Vector3(0f, 1f - w, w); }
        else { float sum = 1f / (va + vb + vc); weights = new Vector3(va * sum, vb * sum, vc * sum); }
        return (p - a * weights.x - b * weights.y - c * weights.z).magnitude;
    }

    // Puts a place in the row with the best thing that can be done with it.
    void Ask(int from)
    {
        Neighbours(from, nearA);
        float least = float.PositiveInfinity;
        int best = -1;
        foreach (int to in nearA)
        {
            float cost = Cost(from, to);
            if (cost < least) (least, best) = (cost, to);
        }
        isAsked[from] = best >= 0;
        if (best >= 0) heap.Push(least, from, best, stamp[from]);
    }

    // Takes corners away for as long as the surface moves less than this many metres and there are more triangles than this.
    public void To(float error, int fewest = 0)
    {
        while (Count > fewest && heap.Any && heap.Least <= error)
        {
            (int from, int to, int asked) = heap.Pop(out float cost);
            if (around[from] == null || around[from].Count == 0) continue;
            // Something close by went first.
            if (asked != stamp[from] || IsWorse(from, to, cost)) { Ask(from); continue; }
            Go(from, to);
        }
    }

    // Loose pieces that are smaller than this go altogether.
    public void Sweep(float size)
    {
        for (int t = 0; t < isGone.Length; t++) if (!isGone[t] && groupSize[group[place[corner[t * 3]]]] < size) Drop(t);
    }

    bool IsWorse(int from, int to, float cost)
    {
        Neighbours(from, nearA);
        return Cost(from, to) > cost * 1.001f + 1e-7f;
    }

    void Drop(int t)
    {
        isGone[t] = true;
        Count--;
        for (int k = 0; k < 3; k++) around[place[corner[t * 3 + k]]].Remove(t);
    }

    void Go(int from, int to)
    {
        List<int> all = around[from];
        var heirs = new Dictionary<int, int>();
        foreach (int t in all) { int own = Wedge(t, from); if (!heirs.ContainsKey(own)) heirs[own] = Heir(own, to); }
        foreach (int t in all.ToArray())
        {
            if (Has(t, to)) { Drop(t); continue; }
            for (int k = 0; k < 3; k++) if (place[corner[t * 3 + k]] == from) corner[t * 3 + k] = heirs[corner[t * 3 + k]];
            around[to].Add(t);
        }
        around[from] = null;
        moved[to] = Mathf.Max(moved[to], far);
        Neighbours(to, nearB);
        stamp[to]++;
        int[] changed = nearB.ToArray();
        foreach (int p in changed) stamp[p]++;
        foreach (int p in changed) if (!isAsked[p]) Ask(p);
        Ask(to);
    }

    public int[] Triangles()
    {
        var left = new List<int>(Count * 3);
        for (int t = 0; t < isGone.Length; t++) if (!isGone[t]) { left.Add(corner[t * 3]); left.Add(corner[t * 3 + 1]); left.Add(corner[t * 3 + 2]); }
        return left.ToArray();
    }

    class Heap
    {
        readonly List<(float cost, int from, int to, int asked)> all = new List<(float, int, int, int)>();
        public bool Any => all.Count > 0;
        public float Least => all[0].cost;

        public void Push(float cost, int from, int to, int asked)
        {
            all.Add((cost, from, to, asked));
            int i = all.Count - 1;
            while (i > 0 && all[(i - 1) / 2].cost > all[i].cost) { (all[i], all[(i - 1) / 2]) = (all[(i - 1) / 2], all[i]); i = (i - 1) / 2; }
        }

        public (int from, int to, int asked) Pop(out float cost)
        {
            (float cost, int from, int to, int asked) top = all[0];
            all[0] = all[all.Count - 1];
            all.RemoveAt(all.Count - 1);
            for (int i = 0; ;)
            {
                int low = i * 2 + 1;
                if (low >= all.Count) break;
                if (low + 1 < all.Count && all[low + 1].cost < all[low].cost) low++;
                if (all[low].cost >= all[i].cost) break;
                (all[i], all[low]) = (all[low], all[i]);
                i = low;
            }
            cost = top.cost;
            return (top.from, top.to, top.asked);
        }
    }
}
