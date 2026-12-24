// What is won when large parts are cut into pieces: triangles that are drawn beside, behind or hidden from the eye.
using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks;
public static class Split
{
    public static void Main(string[] args)
    {
        var w = new World(args[0] + "/Castle"); Rays.Front = false;
        foreach (string name in args[1].Split(','))
        {
            int r = Array.FindIndex(w.Rooms, x => x.Name == name); var room = w.Rooms[r];
            var own = w.Parts.Where(p => p.Room == r && p.IsDrawn).ToArray();
            var tris = own.Select(p => w.Triangles(p, M.One).ToList()).ToArray();
            var all = new List<(Vector3, Vector3, Vector3, int)>(); int id = 0;
            foreach (var t in tris) foreach (var x in t) all.Add((x.a, x.b, x.c, id++));
            var rays = new Rays(all);
            var eyes = Hidden.Eyes(rays, room, 1.1f, 1.4f).OrderBy(e => MathF.Sin(e.X * 91f + e.Z * 57f)).Take(48).ToList();
            var cuts = new[] { 1000f, 8f, 5f, 3f }.Select(cell => own.Select((p, i) => p.Half.Length() * 2f > cell && tris[i].Count > 1500 ? Pieces.Of(tris[i], cell) : (new int[tris[i].Count], 1, new[] { p.Middle }, new[] { p.Half })).ToArray()).ToArray();
            var sum = new double[cuts.Length, 5]; object gate = new(); int views = 0; double inside = 0, facing = 0, looked = 0;
            Parallel.ForEach(eyes, eye =>
            {
                const int N = 1000000; var hit = new bool[id];
                for (int i = 0; i < N; i++) { float y = 1f - 2f * (i + .5f) / N, q = MathF.Sqrt(1 - y * y), a = i * 2.39996323f; int h = rays.Shoot(eye, new(q * MathF.Cos(a), y, q * MathF.Sin(a)), out _); if (h >= 0) hit[h] = true; }
                for (int k = 0; k < 6; k++)
                {
                    float yaw = k * MathF.PI / 3; Vector3 f = new(MathF.Sin(yaw), 0, MathF.Cos(yaw)), right = new(f.Z, 0, -f.X); float ty = MathF.Tan(34f * MathF.PI / 180f), tx = ty * 16f / 9f;
                    Vector3[] planes = { Vector3.Normalize(f * tx + right), Vector3.Normalize(f * tx - right), Vector3.Normalize(f * ty + Vector3.UnitY), Vector3.Normalize(f * ty - Vector3.UnitY) };
                    bool In(Vector3 m, Vector3 h) { foreach (var n in planes) if (Vector3.Dot(n, m - eye) + MathF.Abs(n.X) * h.X + MathF.Abs(n.Y) * h.Y + MathF.Abs(n.Z) * h.Z < 0) return false; return true; }
                    var add = new double[cuts.Length, 5]; double ins = 0;
                    int at = 0;
                    for (int p = 0; p < own.Length; p++)
                    {
                        float size = own[p].Half.Length() * 2f, far = MathF.Max(.3f, (own[p].Middle - eye).Length()), high = size / (far * 2f * ty) * 2f; int lod = high > .5f ? 0 : high > .25f ? 1 : high > .1f ? 2 : 3;
                        float share = own[p].Triangles(lod) / (float)Math.Max(1, own[p].Triangles(0));
                        if (In(own[p].Middle, own[p].Half)) foreach (var t in tris[p]) { Vector3 m = (t.a + t.b + t.c) / 3f; if (In(m, new(.05f))) ins += share; }
                        for (int c = 0; c < cuts.Length; c++)
                        {
                            var (of, n, middle, half) = cuts[c][p]; var count = new int[n]; var seen = new bool[n];
                            for (int t = 0; t < of.Length; t++) { count[of[t]]++; seen[of[t]] |= hit[at + t]; }
                            for (int q = 0; q < n; q++) if (In(middle[q], half[q])) { add[c, 0]++; add[c, 1] += count[q] * share; if (seen[q]) { add[c, 2]++; add[c, 3] += count[q] * share; } }
                        }
                        at += tris[p].Count;
                    }
                    lock (gate) { views++; inside += ins; for (int c = 0; c < cuts.Length; c++) for (int j = 0; j < 4; j++) sum[c, j] += add[c, j]; }
                }
            });
            Console.WriteLine($"{name}: triangles really inside the view {inside / views / 1000:0}k");
            string[] names = { "as it is", "pieces 8 m", "pieces 5 m", "pieces 3 m" };
            for (int c = 0; c < cuts.Length; c++) Console.WriteLine($"   {names[c],-11} parts in room {cuts[c].Sum(x => x.Item2),5}   in view {sum[c, 0] / views,4:0} parts {sum[c, 1] / views / 1000,5:0}k triangles   not hidden {sum[c, 2] / views,4:0} parts {sum[c, 3] / views / 1000,5:0}k");
            if (name == "Hall") foreach (var (p, i) in own.Select((p, i) => (p, i)).OrderByDescending(x => tris[x.i].Count).Take(16)) Console.WriteLine($"      {p.Name,-20} {tris[i].Count / 1000,4}k  size {p.Half * 2:0.0}  pieces of 5 m {cuts[2][i].Item2}  levels {string.Join("/", Enumerable.Range(0, p.Levels).Select(l => p.Triangles(l) / 1000))}k");
        }
    }
}
