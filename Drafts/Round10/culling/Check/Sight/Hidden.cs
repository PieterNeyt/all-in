// How much of what is drawn in a room is hidden behind something else, from places where people can stand.
using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks;
public static class Hidden
{
    const float Tall = 1.4f;
    public static List<Vector3> Eyes(Rays rays, Shell room, float step, float tall)
    {
        var eyes = new List<Vector3>();
        for (float x = room.Middle.X - room.Half.X + .3f; x < room.Middle.X + room.Half.X; x += step)
            for (float z = room.Middle.Z - room.Half.Z + .3f; z < room.Middle.Z + room.Half.Z; z += step)
                for (float y = room.Middle.Y + room.Half.Y - .1f; y > -.5f;)
                {
                    if (rays.Shoot(new(x, y, z), -Vector3.UnitY, out float far) < 0) break;
                    float floor = y - far; Vector3 eye = new(x, floor + tall, z);
                    y = floor - .3f;
                    if (rays.Shoot(eye, Vector3.UnitY, out float up, 20f, true) < 0) continue;
                    // Not inside something, and room for shoulders.
                    bool free = up > .25f && rays.Shoot(new(x, floor + .05f, z), Vector3.UnitY, out _, tall, true) < 0;
                    for (int i = 0; i < 8 && free; i++) free = rays.Shoot(eye - Vector3.UnitY * .4f, new(MathF.Cos(i * .785f), 0, MathF.Sin(i * .785f)), out _, .25f, true) < 0;
                    if (free) eyes.Add(eye);
                }
        return eyes;
    }
    public static void Main(string[] args) => Run(args);
    static void Run(string[] args)
    {
        foreach (string scene in new[] { "Castle" })
        {
            var w = new World(args[0] + "/" + scene);
            for (int r = 0; r < w.Rooms.Length; r++)
            {
                var room = w.Rooms[r];
                var own = w.Parts.Select((p, i) => (p, i)).Where(p => p.p.Room == r && p.p.IsDrawn).ToArray();
                var all = new List<(Vector3, Vector3, Vector3, int)>();
                foreach (var (p, i) in own) foreach (var t in w.Triangles(p, M.One)) all.Add((t.a, t.b, t.c, i));
                var rays = new Rays(all);
                if (r == 0) { rays.Shoot(room.Middle + new Vector3(1.3f, -room.Middle.Y + 2f, 1.1f), -Vector3.UnitY, out float d1); Rays.Front = true; rays.Shoot(room.Middle + new Vector3(1.3f, -room.Middle.Y + 2f, 1.1f), -Vector3.UnitY, out float d2); Console.WriteLine($"front test {d1} {d2}"); if (d1 > 0 && d1 < 3f) Rays.Front = false; }
                var eyes = Eyes(rays, room, 1.1f, Tall);
                if (eyes.Count > 160) eyes = eyes.OrderBy(e => MathF.Sin(e.X * 91f + e.Z * 57f)).Take(160).ToList();
                double seen = 0, drawn = 0, seenTri = 0, drawnTri = 0, small = 0, smallTri = 0; int views = 0;
                object gate = new();
                Parallel.ForEach(eyes, eye =>
                {
                    const int N = 1200000;
                    var hits = new int[w.Parts.Length];
                    for (int i = 0; i < N; i++) { float y = 1f - 2f * (i + .5f) / N, q = MathF.Sqrt(1 - y * y), a = i * 2.39996323f; int h = rays.Shoot(eye, new(q * MathF.Cos(a), y, q * MathF.Sin(a)), out _); if (h >= 0) hits[h]++; }
                    for (int k = 0; k < 8; k++)
                    {
                        // The view: 68 degrees high, 16 to 9.
                        float yaw = k * MathF.PI / 4; Vector3 f = new(MathF.Sin(yaw), 0, MathF.Cos(yaw)), right = new(f.Z, 0, -f.X); float ty = MathF.Tan(34f * MathF.PI / 180f), tx = ty * 16f / 9f;
                        Vector3[] planes = { Vector3.Normalize(f * tx + right), Vector3.Normalize(f * tx - right), Vector3.Normalize(f * ty + Vector3.UnitY), Vector3.Normalize(f * ty - Vector3.UnitY) };
                        int s = 0, d = 0, m = 0; long st = 0, dt = 0, mt = 0;
                        foreach (var (p, i) in own)
                        {
                            if (planes.Any(n => Vector3.Dot(n, p.Middle - eye) + MathF.Abs(n.X) * p.Half.X + MathF.Abs(n.Y) * p.Half.Y + MathF.Abs(n.Z) * p.Half.Z < 0)) continue;
                            float size = p.Half.Length() * 2f, far = MathF.Max(.3f, (p.Middle - eye).Length());
                            // About what Unity picks: each level when it is half as large on the screen.
                            float high = size / (far * 2f * ty) * 2f; int lod = high > .5f ? 0 : high > .25f ? 1 : high > .1f ? 2 : 3;
                            int t = p.Triangles(lod); d++; dt += t;
                            if (hits[i] > 0) { s++; st += t; } else { }
                            if (size < .6f && size / far * 540f / ty < 4f) { m++; mt += t; }
                        }
                        lock (gate) { seen += s; drawn += d; seenTri += st; drawnTri += dt; small += m; smallTri += mt; views++; }
                    }
                });
                Console.WriteLine($"{room.Name,-20} eyes {eyes.Count,4} parts {own.Length,4}  in view {drawn / views,6:0} hidden {(drawn - seen) / views,5:0} ({(drawn - seen) / drawn:P0})   triangles {drawnTri / views / 1000,6:0}k hidden {(drawnTri - seenTri) / views / 1000,5:0}k ({(drawnTri - seenTri) / drawnTri:P0})   smaller than 4 px {small / views:0} {smallTri / views / 1000:0.0}k");
            }
        }
    }
}
