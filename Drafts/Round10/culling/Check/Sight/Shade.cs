// Triangles that go into the shadow maps: now, with large parts in pieces, and without casters whose shadow nobody can see.
using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks;
public static class Shade
{
    // Outside when both ends of the shadow are outside the same side: the thing itself, and as large as it is where the light ends.
    public static bool IsSeen(Vector4[] planes, Vector3 lamp, float range, Vector3 middle, float round)
    {
        Vector3 way = middle - lamp; float far = way.Length();
        if (far <= round) return true;
        float grown = MathF.Max(1f, (range + round) / (far - round)); Vector3 end = lamp + way * grown; float wide = round * grown;
        foreach (var p in planes) { var n = new Vector3(p.X, p.Y, p.Z); if (Vector3.Dot(n, middle) + p.W < -round && Vector3.Dot(n, end) + p.W < -wide) return false; }
        return true;
    }
    public static void Main(string[] args)
    {
        var w = new World(args[0] + "/Castle"); Rays.Front = false;
        for (int r = 0; r < w.Rooms.Length; r++)
        {
            var room = w.Rooms[r]; if (room.Name is "Chair room" or "Bent corridor") continue;
            var own = w.Parts.Where(p => p.Room == r && p.IsCaster).ToArray(); var lamps = w.Lamps.Where(l => l.Room == r && l.HasShadow && l.IsOn).ToArray();
            var see = new List<(Vector3, Vector3, Vector3, int)>(); foreach (var p in w.Parts.Where(p => p.Room == r && p.IsDrawn)) foreach (var t in w.Triangles(p, M.One)) see.Add((t.a, t.b, t.c, 0));
            var eyes = Hidden.Eyes(new Rays(see), room, 1.1f, 1.4f).OrderBy(e => MathF.Sin(e.X * 91f + e.Z * 57f)).Take(100).ToList();
            var whole = own.Select(p => (p.Middle, p.Half, Tris: p.Triangles(p.Cast == 3 ? p.Lod : 0))).ToArray();
            (Vector3 Middle, Vector3 Half, int Tris)[] cut = own.SelectMany(p =>
            {
                int lod = p.Cast == 3 ? p.Lod : 0; if (p.Half.Length() * 2f < 8f || p.Triangles(0) < 1500) return new[] { (p.Middle, p.Half, Tris: p.Triangles(lod)) };
                // Pieces from the finest shape; the share of the simplest one is about the same everywhere.
                var t = w.Triangles(p, M.One).ToList(); var (of, n, m, h) = Pieces.Of(t, 8f); var c = new int[n]; foreach (int i in of) c[i]++; return Enumerable.Range(0, n).Select(i => (m[i], h[i], (int)(c[i] * (long)p.Triangles(lod) / t.Count))).ToArray();
            }).ToArray();
            double[] sum = new double[6]; int views = 0;
            foreach (Vector3 eye in eyes)
            {
                var chosen = lamps.Where(l => l.Type != 0).OrderByDescending(l => l.Power / (1 + (l.At - eye).LengthSquared())).Take(1).Concat(lamps.Where(l => l.Type == 0).OrderByDescending(l => l.Power / (1 + (l.At - eye).LengthSquared())).Take(2)).ToArray();
                for (int k = 0; k < 6; k++)
                {
                    float yaw = k * MathF.PI / 3; Vector3 f = new(MathF.Sin(yaw), 0, MathF.Cos(yaw)), right = new(f.Z, 0, -f.X); float ty = MathF.Tan(34f * MathF.PI / 180f), tx = ty * 16f / 9f;
                    Vector4 P(Vector3 n) { n = Vector3.Normalize(n); return new(n, -Vector3.Dot(n, eye)); }
                    var planes = new[] { P(f * tx + right), P(f * tx - right), P(f * ty + Vector3.UnitY), P(f * ty - Vector3.UnitY), P(f) };
                    views++;
                    foreach (var l in chosen)
                    {
                        if (planes.Any(p => Vector3.Dot(new(p.X, p.Y, p.Z), l.At) + p.W < -l.Range)) continue;
                        for (int side = 0; side < (l.Type == 0 ? 1 : 6); side++)
                        {
                            Vector3 z = l.Type == 0 ? l.Way : side switch { 0 => Vector3.UnitX, 1 => -Vector3.UnitX, 2 => Vector3.UnitY, 3 => -Vector3.UnitY, 4 => Vector3.UnitZ, _ => -Vector3.UnitZ };
                            Vector3 x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, z)), y = Vector3.Cross(z, x); float wide = MathF.Tan((l.Type == 0 ? l.Angle / 2 : 45f) * MathF.PI / 180f);
                            Vector4 Q(Vector3 n) { n = Vector3.Normalize(n); return new(n, -Vector3.Dot(n, l.At)); }
                            var cone = new[] { Q(z * wide + x), Q(z * wide - x), Q(z * wide + y), Q(z * wide - y), new Vector4(-z, Vector3.Dot(z, l.At) + l.Range) };
                            bool In(Vector3 m, Vector3 h) => cone.All(p => p.X * m.X + p.Y * m.Y + p.Z * m.Z + p.W + MathF.Abs(p.X) * h.X + MathF.Abs(p.Y) * h.Y + MathF.Abs(p.Z) * h.Z > 0);
                            foreach (var c in whole) if (In(c.Middle, c.Half)) { sum[0]++; sum[1] += c.Tris; }
                            foreach (var c in cut) if (In(c.Middle, c.Half)) { sum[2]++; sum[3] += c.Tris; if (IsSeen(planes, l.At, l.Range, c.Middle, c.Half.Length())) { sum[4]++; sum[5] += c.Tris; } }
                        }
                    }
                }
            }
            for (int i = 0; i < 6; i++) sum[i] /= Math.Max(1, views);
            Console.WriteLine($"{room.Name,-20} {lamps.Length} lamps   now {sum[0],4:0} draws {sum[1] / 1000,5:0}k   in pieces {sum[2],4:0} {sum[3] / 1000,5:0}k   only what throws a shadow in view {sum[4],4:0} {sum[5] / 1000,5:0}k");
        }
    }
}
