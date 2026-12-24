using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Takes corners out of a shape one by one, always the one that is missed the least, and knows how far the surface has moved since.
// Only existing corners stay, so colours, patterns and normals remain exactly what the maker gave them.
public partial class Slim
{
    // How many metres a wrong normal or colour counts for, per metre of surface that shows it.
    const float NormalWeight = 0.02f, PaintWeight = 0.04f;
    const float Same = 1e-5f;

    readonly Vector3[][] poses;       // the same points in every shape the part can take; most parts have one
    readonly float[] looks;           // fifteen for each point: normal, colour, surface (its last is the scale of the pattern), second colour (its last is the pattern)
    const int Looks = 15, Scale = 10, Pattern = 14;
    readonly int[] corner;            // three wedges for each triangle; a wedge is a point with one normal and one paint
    readonly int[] spot;              // the same corners as places: wedges on the same spot are one place
    int[] around;                     // the triangles of all places in one row, in the order in which they came
    int used;
    readonly int[] start, room, many; // place to its piece of that row; with no triangles left the place is gone
    readonly bool[] isGone, isAsked;
    readonly int[] group;             // place to the loose piece it belongs to
    readonly float[] groupSize, moved;
    readonly int[] stamp;
    readonly int[] version;           // goes up with every change of the triangles around a place
    readonly Answer[] answers;        // the last answer for each place, true for as long as no version around it changes
    readonly Heap heap = new Heap();
    readonly Ring ring;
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
    public static void Levels(Mesh mesh, float worth = 1f, params Vector3[][] others) => Begin(mesh, worth, others)();

    // The same, but the calculating is done on another core; what comes back waits for it and puts the levels in the mesh.
    public static Action Begin(Mesh mesh, float worth = 1f, params Vector3[][] others)
    {
        int[] full = mesh.triangles;
        float size = mesh.bounds.size.magnitude, fine = Fine(size) / worth;
        if (full.Length / 3 < Fewest * 2) return () => { };
        Vector3[][] poses = others.Prepend(mesh.vertices).ToArray();
        Vector3[] normals = mesh.normals;
        Vector4[][] paints = PaintsOf(mesh);
        var made = Task.Run(() => LevelsOf(new Slim(poses, normals, paints, full), full, fine));
        return () =>
        {
            (List<int> all, List<MeshLodRange> levels) = made.GetAwaiter().GetResult();
            if (levels.Count == 1) return;
            mesh.SetTriangles(all, 0, false);
            mesh.lodCount = levels.Count;
            mesh.SetLods(levels.ToArray(), 0);
            // Unity measures to the middle, but somebody can stand half its size closer by.
            float pixels = size / (size * 0.5f * Pixel + fine * 2f);
            mesh.lodSelectionCurve = new Mesh.LodSelectionCurve { lodSlope = 1f, lodBias = 1f + Mathf.Log(pixels, 2f) };
        };
    }

    static (List<int> all, List<MeshLodRange> levels) LevelsOf(Slim slim, int[] full, float error)
    {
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
        return (all, levels);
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
        this.poses = poses;
        int count = poses[0].Length;
        looks = new float[count * Looks];
        for (int i = 0, k = 0; i < count; i++)
        {
            Vector3 normal = normals[i];
            (looks[k], looks[k + 1], looks[k + 2]) = (normal.x, normal.y, normal.z);
            k += 3;
            foreach (Vector4[] paint in paints)
            {
                Vector4 p = paint[i];
                (looks[k], looks[k + 1], looks[k + 2], looks[k + 3]) = (p.x, p.y, p.z, p.w);
                k += 4;
            }
        }
        int[] first = FirstOnSpot(poses[0]), wedge = new int[count], next = new int[count];
        for (int i = 0; i < count; i++)
        {
            wedge[i] = i;
            next[i] = -1;
            if (first[i] == i) continue;
            for (int other = first[i]; ; other = next[other])
            {
                if (Differ(i, other) < 1e-3f) { wedge[i] = other; break; }
                if (next[other] < 0) { next[other] = i; break; }
            }
        }
        int kept = 0;
        corner = new int[triangles.Count];
        spot = new int[triangles.Count];
        for (int t = 0; t < triangles.Count; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            if (first[a] == first[b] || first[b] == first[c] || first[a] == first[c]) continue;
            (corner[kept], corner[kept + 1], corner[kept + 2]) = (wedge[a], wedge[b], wedge[c]);
            (spot[kept], spot[kept + 1], spot[kept + 2]) = (first[a], first[b], first[c]);
            kept += 3;
        }
        Array.Resize(ref corner, kept);
        Array.Resize(ref spot, kept);
        Count = kept / 3;
        isGone = new bool[Count];
        start = new int[count];
        room = new int[count];
        many = new int[count];
        foreach (int p in spot) room[p]++;
        for (int p = 0; p < count; p++) { start[p] = used; used += room[p]; }
        around = new int[used * 2];
        for (int i = 0; i < kept; i++) around[start[spot[i]] + many[spot[i]]++] = i / 3;

        moved = new float[count];
        stamp = new int[count];
        version = new int[count];
        isAsked = new bool[count];
        answers = new Answer[count];
        group = new int[count];
        groupSize = Groups();
        ring = new Ring(this);
        AskAll();
    }

    // The first questions change nothing, so all cores can answer them. The answers go into the row one by one, always in the same order.
    void AskAll()
    {
        const int Piece = 64;
        int[] places = Enumerable.Range(0, many.Length).Where(p => many[p] > 0).ToArray();
        if (places.Length < Piece * 4) foreach (int p in places) answers[p] = ring.Best(p);
        else Parallel.For(0, (places.Length + Piece - 1) / Piece, () => new Ring(this), (k, _, own) =>
        {
            for (int i = k * Piece; i < Math.Min(places.Length, (k + 1) * Piece); i++) answers[places[i]] = own.Best(places[i]);
            return own;
        }, _ => { });
        foreach (int p in places) Push(p);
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
        // The points of every spot, from the last to the first.
        int[] last = new int[points.Length], before = new int[points.Length];
        Array.Fill(last, -1);
        for (int i = 0; i < points.Length; i++)
        {
            if (weight[i] <= 0f) continue;
            before[i] = last[first[i]];
            last[first[i]] = i;
        }
        var left = new List<int>();
        for (int place = 0; place < points.Length; place++)
        {
            if (last[place] < 0 || before[last[place]] < 0) continue;
            left.Clear();
            // Large ones first, and of the same size the one with the lowest number.
            for (int i = last[place]; i >= 0; i = before[i])
            {
                int at = 0;
                while (at < left.Count && weight[left[at]] > weight[i]) at++;
                left.Insert(at, i);
            }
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
        // Small cells in a hash table, each with its points in the order in which they came.
        int size = 16, cells = 0, count = points.Length;
        while (size < count * 2) size *= 2;
        int[] table = new int[size], first = new int[count], next = new int[count], head = new int[count], tail = new int[count], beside = new int[count], cx = new int[count], cy = new int[count], cz = new int[count];
        int Slot(int x, int y, int z) => (int)(((uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u) * 2654435769u >> 7) & (size - 1);
        int Cell(int x, int y, int z)
        {
            int c = table[Slot(x, y, z)] - 1;
            while (c >= 0 && (cx[c] != x || cy[c] != y || cz[c] != z)) c = beside[c];
            return c;
        }
        for (int i = 0; i < count; i++)
        {
            Vector3 p = points[i] / (Same * 4f);
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            int Side(float v, int cell) => v - cell > 0.5f ? 1 : -1;
            int sx = Side(p.x, x), sy = Side(p.y, y), sz = Side(p.z, z);
            first[i] = next[i] = -1;
            for (int k = 0; k < 8 && first[i] < 0; k++)
            {
                int near = Cell(x + (k & 1) * sx, y + (k >> 1 & 1) * sy, z + (k >> 2) * sz);
                for (int other = near < 0 ? -1 : head[near]; other >= 0 && first[i] < 0; other = next[other]) if ((points[other] - points[i]).sqrMagnitude < Same * Same) first[i] = other;
            }
            if (first[i] >= 0) continue;
            first[i] = i;
            int own = Cell(x, y, z);
            if (own >= 0) { next[tail[own]] = i; tail[own] = i; continue; }
            own = cells++;
            (cx[own], cy[own], cz[own]) = (x, y, z);
            head[own] = tail[own] = i;
            beside[own] = table[Slot(x, y, z)] - 1;
            table[Slot(x, y, z)] = own + 1;
        }
        return first;
    }

    // Loose pieces, and how large each one is.
    float[] Groups()
    {
        for (int p = 0; p < group.Length; p++) group[p] = p;
        int Root(int p) { while (group[p] != p) p = group[p] = group[group[p]]; return p; }
        for (int i = 0; i < spot.Length; i += 3)
        {
            int a = Root(spot[i]);
            group[Root(spot[i + 1])] = a;
            group[Root(spot[i + 2])] = a;
        }
        Vector3[] points = poses[0], low = new Vector3[group.Length], high = new Vector3[group.Length];
        var isMet = new bool[group.Length];
        var size = new float[group.Length];
        for (int p = 0; p < group.Length; p++)
        {
            if (many[p] == 0) continue;
            int g = group[p] = Root(p);
            (low[g], high[g]) = isMet[g] ? (Vector3.Min(low[g], points[p]), Vector3.Max(high[g], points[p])) : (points[p], points[p]);
            isMet[g] = true;
        }
        for (int g = 0; g < group.Length; g++) size[g] = (high[g] - low[g]).magnitude;
        return size;
    }

    float Differ(int a, int b)
    {
        a *= Looks;
        b *= Looks;
        float x = looks[a] - looks[b], y = looks[a + 1] - looks[b + 1], z = looks[a + 2] - looks[b + 2], most = x * x + y * y + z * z;
        for (int k = 3; k < Looks; k += 4)
        {
            x = looks[a + k] - looks[b + k];
            y = looks[a + k + 1] - looks[b + k + 1];
            z = looks[a + k + 2] - looks[b + k + 2];
            float w = looks[a + k + 3] - looks[b + k + 3];
            most = Mathf.Max(most, x * x + y * y + z * z + w * w);
        }
        return Mathf.Sqrt(most);
    }

    bool IsOther(int a, int b, int what) => Mathf.Abs(looks[a * Looks + what] - looks[b * Looks + what]) > 1e-3f;

    // Which wedge at the other place takes over from this one: the one it already shares a triangle with, or the one most like it.
    int Heir(int wedge, int to)
    {
        int best = -1, known = -1;
        float least = float.MaxValue, differ = 0f;
        for (int i = start[to], end = i + many[to]; i < end; i++)
        {
            int t = around[i] * 3, other = corner[spot[t] == to ? t : spot[t + 1] == to ? t + 1 : t + 2];
            if (other != known) (known, differ) = (other, IsOther(wedge, other, Scale) || IsOther(wedge, other, Pattern) ? float.PositiveInfinity : Differ(wedge, other));
            bool isBeside = corner[t] == wedge || corner[t + 1] == wedge || corner[t + 2] == wedge;
            float cost = differ - (isBeside ? 10f : 0f);
            if (cost < least) (least, best) = (cost, other);
        }
        return best;
    }

    // Puts a place in the row with the best thing that can be done with it.
    void Ask(int from)
    {
        answers[from] = ring.Again(from, answers[from]);
        Push(from);
    }

    void Push(int from)
    {
        Answer best = answers[from];
        isAsked[from] = best.To >= 0;
        if (best.To >= 0) heap.Push(best.Cost, from, best.To, stamp[from]);
    }

    // Takes corners away for as long as the surface moves less than this many metres and there are more triangles than this.
    public void To(float error, int fewest = 0)
    {
        while (Count > fewest && heap.Any && heap.Least <= error)
        {
            Entry next = heap.Pop();
            int from = next.From;
            if (many[from] == 0) continue;
            // Something close by went first.
            if (next.Asked != stamp[from] || IsWorse(from, next.To, next.Cost, out float far)) { Ask(from); continue; }
            Go(from, next.To, far);
        }
    }

    // Loose pieces that are smaller than this go altogether.
    public void Sweep(float size)
    {
        for (int t = 0; t < isGone.Length; t++) if (!isGone[t] && groupSize[group[spot[t * 3]]] < size) Drop(t);
    }

    // Far: metres, without what is added for small pieces.
    bool IsWorse(int from, int to, float cost, out float far)
    {
        Answer known = answers[from];
        far = known.Far;
        if (known.To == to && known.Cost == cost && known.Own == version[from] && known.Other == version[to]) return false;
        return ring.Cost(from, to, out far) > cost * 1.001f + 1e-7f;
    }

    void Drop(int t)
    {
        isGone[t] = true;
        Count--;
        for (int k = 0; k < 3; k++)
        {
            int p = spot[t * 3 + k], at = start[p], end = at + --many[p];
            while (around[at] != t) at++;
            for (; at < end; at++) around[at] = around[at + 1];
            version[p]++;
        }
    }

    void Add(int p, int t)
    {
        if (many[p] == room[p])
        {
            int wide = room[p] * 2;
            if (used + wide > around.Length) Array.Resize(ref around, Math.Max(around.Length * 2, used + wide));
            Array.Copy(around, start[p], around, used, many[p]);
            (start[p], room[p]) = (used, wide);
            used += wide;
        }
        around[start[p] + many[p]++] = t;
    }

    void Go(int from, int to, float far)
    {
        int[] all = new int[many[from]], own = new int[all.Length], heirs = new int[all.Length];
        Array.Copy(around, start[from], all, 0, all.Length);
        for (int i = 0; i < all.Length; i++)
        {
            int t = all[i] * 3, same = 0;
            own[i] = spot[t] == from ? t : spot[t + 1] == from ? t + 1 : t + 2;
            while (corner[own[same]] != corner[own[i]]) same++;
            heirs[i] = same < i ? heirs[same] : Heir(corner[own[i]], to);
        }
        for (int i = 0; i < all.Length; i++)
        {
            int t = all[i] * 3;
            if (spot[t] == to || spot[t + 1] == to || spot[t + 2] == to) { Drop(all[i]); continue; }
            corner[own[i]] = heirs[i];
            spot[own[i]] = to;
            Add(to, all[i]);
            for (int k = 0; k < 3; k++) version[spot[t + k]]++;
        }
        many[from] = 0;
        version[to]++;
        moved[to] = Mathf.Max(moved[to], far);
        stamp[to]++;
        int[] changed = ring.Neighbours(to);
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

    struct Entry { public float Cost; public int From, To, Asked; }

    class Heap
    {
        Entry[] all = new Entry[256];
        int count;
        public bool Any => count > 0;
        public float Least => all[0].Cost;

        public void Push(float cost, int from, int to, int asked)
        {
            if (count == all.Length) Array.Resize(ref all, count * 2);
            int i = count++;
            for (; i > 0 && all[(i - 1) / 2].Cost > cost; i = (i - 1) / 2) all[i] = all[(i - 1) / 2];
            all[i] = new Entry { Cost = cost, From = from, To = to, Asked = asked };
        }

        public Entry Pop()
        {
            Entry top = all[0], last = all[--count];
            int i = 0;
            for (int low; (low = i * 2 + 1) < count; i = low)
            {
                if (low + 1 < count && all[low + 1].Cost < all[low].Cost) low++;
                if (all[low].Cost >= last.Cost) break;
                all[i] = all[low];
            }
            all[i] = last;
            return top;
        }
    }
}
