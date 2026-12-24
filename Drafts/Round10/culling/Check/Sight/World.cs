using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Threading.Tasks;

// A scene as read.mjs wrote it, and rays through it.
public class Part
{
    public string Name, Way, Scripts, Mat;
    public int Room, Mesh, Cast, Lod;
    public bool IsOn, IsLeaf, IsPort;
    public M Place;
    // In the measures of its room.
    public Vector3 Middle, Half;
    public int Triangles(int lod) => World.Lods(Mesh, lod);
    public int Levels;
    public bool IsDrawn => IsOn && Cast != 3;
    public bool IsCaster => IsOn && Cast != 0;
}

public class Lamp { public string Name; public int Room, Type; public Vector3 At, Way; public float Range, Angle, Power; public bool HasShadow, IsOn; }

public struct M
{
    public Vector3 X, Y, Z, T;
    public Vector3 P(Vector3 p) => X * p.X + Y * p.Y + Z * p.Z + T;
    public Vector3 D(Vector3 p) => X * p.X + Y * p.Y + Z * p.Z;
    public static M operator *(M a, M b) => new M { X = a.D(b.X), Y = a.D(b.Y), Z = a.D(b.Z), T = a.P(b.T) };
    // For something without a size of its own.
    public M Back() => new M { X = new(X.X, Y.X, Z.X), Y = new(X.Y, Y.Y, Z.Y), Z = new(X.Z, Y.Z, Z.Z), T = new(-Vector3.Dot(X, T), -Vector3.Dot(Y, T), -Vector3.Dot(Z, T)) };
    public static M One => new M { X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ };
    public static M Turn(float degrees) { float a = degrees * MathF.PI / 180f; return new M { X = new(MathF.Cos(a), 0, -MathF.Sin(a)), Y = Vector3.UnitY, Z = new(MathF.Sin(a), 0, MathF.Cos(a)) }; }
}

public class Shell { public string Name; public M Place; public Vector3 Middle, Half; public Dictionary<string, M> Ports = new(); }

public class World
{
    public Shell[] Rooms;
    public Part[] Parts;
    public Lamp[] Lamps;
    static (Vector3[] at, int[] tri, int[] lods)[] meshes;

    public static int Lods(int mesh, int lod) { int[] l = meshes[mesh].lods; lod = Math.Min(lod, l.Length / 2 - 1); return l[lod * 2 + 1] / 3; }

    public World(string folder)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "scene.json")));
        byte[] blob = File.ReadAllBytes(Path.Combine(folder, "meshes.bin"));
        var r = json.RootElement;
        Vector3 V(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
        M Mat(JsonElement e) { float F(int i) => e[i].GetSingle(); return new M { X = new(F(0), F(1), F(2)), Y = new(F(3), F(4), F(5)), Z = new(F(6), F(7), F(8)), T = new(F(9), F(10), F(11)) }; }
        meshes = r.GetProperty("meshes").EnumerateArray().Select(m =>
        {
            int at = m.GetProperty("at").GetInt32(), count = m.GetProperty("count").GetInt32(), index = m.GetProperty("index").GetInt32();
            var places = new Vector3[count];
            for (int i = 0; i < count; i++) places[i] = new(BitConverter.ToSingle(blob, at + i * 12), BitConverter.ToSingle(blob, at + i * 12 + 4), BitConverter.ToSingle(blob, at + i * 12 + 8));
            var tri = new int[index];
            Buffer.BlockCopy(blob, at + count * 12, tri, 0, index * 4);
            return (places, tri, m.GetProperty("lods").EnumerateArray().Select(l => l.GetInt32()).ToArray());
        }).ToArray();
        Rooms = r.GetProperty("rooms").EnumerateArray().Select(e => new Shell { Name = e.GetProperty("name").GetString(), Place = Mat(e.GetProperty("m")), Middle = V(e.GetProperty("middle")), Half = V(e.GetProperty("half")) }).ToArray();
        foreach (var p in r.GetProperty("ports").EnumerateArray())
        {
            Shell room = Rooms[p.GetProperty("room").GetInt32()];
            string name = p.GetProperty("name").GetString();
            M at = room.Place.Back() * Mat(p.GetProperty("m"));
            // The hall has a node of its own with the name of a port.
            if (!room.Ports.ContainsKey(name) || at.T.Length() > 0.01f) room.Ports[name] = at;
        }
        Parts = r.GetProperty("looks").EnumerateArray().Select(e =>
        {
            var p = new Part { Name = e.GetProperty("name").GetString(), Way = e.GetProperty("way").GetString(), Scripts = e.GetProperty("scripts").GetString(), Mat = e.GetProperty("mat").GetString(), Room = e.GetProperty("room").GetInt32(), Mesh = e.GetProperty("mesh").GetInt32(), Cast = e.GetProperty("cast").GetInt32(), Lod = e.GetProperty("lod").GetInt32(), IsOn = e.GetProperty("on").GetInt32() == 1 };
            p.IsLeaf = p.Way.Contains("/Leaf") || p.Way.Contains("/Door ") && p.Way.Contains("Leaf");
            p.IsPort = p.Way.Contains("/Ports/");
            p.Place = p.Room < 0 ? Mat(e.GetProperty("m")) : Rooms[p.Room].Place.Back() * Mat(e.GetProperty("m"));
            p.Levels = meshes[p.Mesh].lods.Length / 2;
            Vector3 min = new(1e9f), max = new(-1e9f);
            foreach (Vector3 v in meshes[p.Mesh].at) { Vector3 q = p.Place.P(v); min = Vector3.Min(min, q); max = Vector3.Max(max, q); }
            (p.Middle, p.Half) = ((min + max) / 2f, (max - min) / 2f);
            return p;
        }).ToArray();
        Lamps = r.GetProperty("lamps").EnumerateArray().Select(e =>
        {
            int room = e.GetProperty("room").GetInt32();
            M m = room < 0 ? Mat(e.GetProperty("m")) : Rooms[room].Place.Back() * Mat(e.GetProperty("m"));
            return new Lamp { Name = e.GetProperty("name").GetString(), Room = room, Type = e.GetProperty("type").GetInt32(), At = m.T, Way = m.Z, Range = e.GetProperty("range").GetSingle(), Angle = e.GetProperty("angle").GetSingle(), Power = e.GetProperty("power").GetSingle(), HasShadow = e.GetProperty("shadow").GetInt32() > 0, IsOn = e.GetProperty("isOn").GetInt32() == 1 };
        }).ToArray();
    }

    public IEnumerable<(Vector3 a, Vector3 b, Vector3 c)> Triangles(Part part, M room, int lod = 0)
    {
        var (at, tri, lods) = meshes[part.Mesh];
        lod = Math.Min(lod, lods.Length / 2 - 1);
        M m = room * part.Place;
        for (int i = lods[lod * 2]; i + 2 < lods[lod * 2] + lods[lod * 2 + 1]; i += 3) yield return (m.P(at[tri[i]]), m.P(at[tri[i + 1]]), m.P(at[tri[i + 2]]));
    }
}

public class Rays
{
    struct Node { public Vector3 Min, Max; public int First, Count; }
    readonly Vector3[] a, e1, e2;
    readonly int[] of;
    readonly Node[] nodes;
    int used = 1;

    public Rays(List<(Vector3 a, Vector3 b, Vector3 c, int of)> all)
    {
        int n = all.Count;
        var order = Enumerable.Range(0, n).ToArray();
        var min = new Vector3[n]; var max = new Vector3[n]; var mid = new Vector3[n];
        for (int i = 0; i < n; i++) { var t = all[i]; min[i] = Vector3.Min(t.a, Vector3.Min(t.b, t.c)); max[i] = Vector3.Max(t.a, Vector3.Max(t.b, t.c)); mid[i] = (min[i] + max[i]) / 2f; }
        nodes = new Node[Math.Max(2, n * 2)];
        void Split(int at, int first, int count, int deep)
        {
            Vector3 lo = new(1e9f), hi = new(-1e9f), cl = new(1e9f), ch = new(-1e9f);
            for (int i = first; i < first + count; i++) { int k = order[i]; lo = Vector3.Min(lo, min[k]); hi = Vector3.Max(hi, max[k]); cl = Vector3.Min(cl, mid[k]); ch = Vector3.Max(ch, mid[k]); }
            nodes[at] = new Node { Min = lo, Max = hi, First = first, Count = count };
            if (count <= 4 || deep > 60) return;
            Vector3 size = ch - cl;
            int axis = size.X > size.Y && size.X > size.Z ? 0 : size.Y > size.Z ? 1 : 2;
            float from = cl[axis], wide = size[axis];
            if (wide < 1e-6f) return;
            const int Bins = 16;
            var bl = new Vector3[Bins]; var bh = new Vector3[Bins]; var bc = new int[Bins];
            Array.Fill(bl, new(1e9f)); Array.Fill(bh, new(-1e9f));
            int Bin(int k) => Math.Min(Bins - 1, (int)((mid[k][axis] - from) / wide * Bins));
            for (int i = first; i < first + count; i++) { int k = order[i], b = Bin(k); bl[b] = Vector3.Min(bl[b], min[k]); bh[b] = Vector3.Max(bh[b], max[k]); bc[b]++; }
            static float Area(Vector3 l, Vector3 h) { Vector3 s = h - l; return s.X < 0 ? 0 : s.X * s.Y + s.Y * s.Z + s.Z * s.X; }
            float best = float.MaxValue; int cut = -1;
            for (int c = 1; c < Bins; c++)
            {
                Vector3 l1 = new(1e9f), h1 = new(-1e9f), l2 = new(1e9f), h2 = new(-1e9f); int n1 = 0, n2 = 0;
                for (int b = 0; b < Bins; b++) if (b < c) { l1 = Vector3.Min(l1, bl[b]); h1 = Vector3.Max(h1, bh[b]); n1 += bc[b]; } else { l2 = Vector3.Min(l2, bl[b]); h2 = Vector3.Max(h2, bh[b]); n2 += bc[b]; }
                if (n1 == 0 || n2 == 0) continue;
                float cost = Area(l1, h1) * n1 + Area(l2, h2) * n2;
                if (cost < best) (best, cut) = (cost, c);
            }
            if (cut < 0) return;
            int m = first;
            for (int i = first; i < first + count; i++) if (Bin(order[i]) < cut) { (order[i], order[m]) = (order[m], order[i]); m++; }
            int left = System.Threading.Interlocked.Add(ref used, 2) - 2;
            nodes[at].First = left; nodes[at].Count = 0;
            if (count > 20000) Parallel.Invoke(() => Split(left, first, m - first, deep + 1), () => Split(left + 1, m, first + count - m, deep + 1));
            else { Split(left, first, m - first, deep + 1); Split(left + 1, m, first + count - m, deep + 1); }
        }
        Split(0, 0, n, 0);
        (a, e1, e2, of) = (new Vector3[n], new Vector3[n], new Vector3[n], new int[n]);
        for (int i = 0; i < n; i++) { var t = all[order[i]]; (a[i], e1[i], e2[i], of[i]) = (t.a, t.b - t.a, t.c - t.a, t.of); }
    }

    // The part that is hit first, or -1. The back of a triangle is not drawn, but it does not hide either: the ray goes on.
    public int Shoot(Vector3 from, Vector3 way, out float far, float most = 1e6f, bool backs = false)
    {
        Vector3 over = new(1f / way.X, 1f / way.Y, 1f / way.Z);
        Span<int> todo = stackalloc int[128];
        int n = 0, hit = -1;
        far = most;
        todo[n++] = 0;
        while (n > 0)
        {
            ref Node node = ref nodes[todo[--n]];
            if (!In(node, from, over, far, out _)) continue;
            if (node.Count == 0)
            {
                bool l = In(nodes[node.First], from, over, far, out float dl), r = In(nodes[node.First + 1], from, over, far, out float dr);
                if (l && r) { if (dl < dr) { todo[n++] = node.First + 1; todo[n++] = node.First; } else { todo[n++] = node.First; todo[n++] = node.First + 1; } }
                else if (l) todo[n++] = node.First;
                else if (r) todo[n++] = node.First + 1;
                continue;
            }
            for (int i = node.First; i < node.First + node.Count; i++)
            {
                Vector3 p = Vector3.Cross(way, e2[i]);
                float d = Vector3.Dot(e1[i], p);
                if (backs ? MathF.Abs(d) < 1e-12f : d > -1e-12f && d < 1e-12f) continue;
                // Unity turns its triangles the other way around: clockwise is the front.
                if (!backs && d < 0f != Front) continue;
                float k = 1f / d; Vector3 s = from - a[i]; float u = Vector3.Dot(s, p) * k;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1[i]); float v = Vector3.Dot(way, q) * k;
                if (v < 0f || u + v > 1f) continue;
                float t = Vector3.Dot(e2[i], q) * k;
                if (t > 1e-4f && t < far) (far, hit) = (t, of[i]);
            }
        }
        return hit;
    }
    public static bool Front;

    static bool In(in Node b, Vector3 from, Vector3 over, float far, out float near)
    {
        Vector3 t1 = (b.Min - from) * over, t2 = (b.Max - from) * over, lo = Vector3.Min(t1, t2), hi = Vector3.Max(t1, t2);
        near = MathF.Max(MathF.Max(lo.X, lo.Y), MathF.Max(lo.Z, 0f));
        return near <= MathF.Min(MathF.Min(hi.X, hi.Y), MathF.Min(hi.Z, far));
    }
}

public static class Pieces
{
    // Which piece every triangle of the finest level belongs to: what hangs together stays together, and pieces that lie in the same cell become one.
    public static (int[] of, int count, Vector3[] middle, Vector3[] half) Of(List<(Vector3 a, Vector3 b, Vector3 c)> tris, float cell)
    {
        var id = new Dictionary<(int, int, int), int>();
        var up = new List<int>();
        int Find(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        int At(Vector3 v) { var k = ((int)MathF.Round(v.X * 2000), (int)MathF.Round(v.Y * 2000), (int)MathF.Round(v.Z * 2000)); if (!id.TryGetValue(k, out int i)) { i = up.Count; up.Add(i); id[k] = i; } return i; }
        var first = new int[tris.Count];
        for (int i = 0; i < tris.Count; i++) { int a = At(tris[i].a), b = At(tris[i].b), c = At(tris[i].c); up[Find(a)] = Find(b); up[Find(b)] = Find(c); first[i] = a; }
        var lo = new Dictionary<int, Vector3>(); var hi = new Dictionary<int, Vector3>();
        for (int i = 0; i < tris.Count; i++) { int r = Find(first[i]); Vector3 l = Vector3.Min(tris[i].a, Vector3.Min(tris[i].b, tris[i].c)), h = Vector3.Max(tris[i].a, Vector3.Max(tris[i].b, tris[i].c)); lo[r] = lo.TryGetValue(r, out var x) ? Vector3.Min(x, l) : l; hi[r] = hi.TryGetValue(r, out var y) ? Vector3.Max(y, h) : h; }
        var piece = new Dictionary<int, int>(); var cells = new Dictionary<(int, int, int), int>(); int n = 0;
        foreach (int r in lo.Keys)
        {
            Vector3 m = (lo[r] + hi[r]) / 2f, s = hi[r] - lo[r];
            if (MathF.Max(s.X, MathF.Max(s.Y, s.Z)) > cell) { piece[r] = n++; continue; }
            var k = ((int)MathF.Floor(m.X / cell), (int)MathF.Floor(m.Y / cell), (int)MathF.Floor(m.Z / cell));
            if (!cells.TryGetValue(k, out int p)) cells[k] = p = n++;
            piece[r] = p;
        }
        var min = new Vector3[n]; var max = new Vector3[n]; Array.Fill(min, new(1e9f)); Array.Fill(max, new(-1e9f));
        foreach (int r in lo.Keys) { int p = piece[r]; min[p] = Vector3.Min(min[p], lo[r]); max[p] = Vector3.Max(max[p], hi[r]); }
        return (first.Select(i => piece[Find(i)]).ToArray(), n, min.Select((m, i) => (m + max[i]) / 2f).ToArray(), min.Select((m, i) => (max[i] - m) / 2f).ToArray());
    }
}
