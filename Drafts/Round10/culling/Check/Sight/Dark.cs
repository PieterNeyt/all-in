// Whatever stands between a lamp and a place in view must be on by the sums of the game itself.
using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks;
using U = UnityEngine.Vector3;
public static class Dark
{
    static U To(Vector3 v) => new U(v.X, v.Y, v.Z);
    public static void Main(string[] args)
    {
        foreach (string scene in new[] { "Castle", "Hall", "Dinner" })
        {
            var w = new World(args[0] + "/" + scene); Rays.Front = false;
            for (int r = 0; r < w.Rooms.Length; r++)
            {
                var room = w.Rooms[r]; var casters = w.Parts.Select((p, i) => (p, i)).Where(x => x.p.Room == r && x.p.IsCaster).ToArray(); var lamps = w.Lamps.Where(l => l.Room == r && l.HasShadow && l.IsOn).ToArray();
                if (lamps.Length == 0) { Console.WriteLine($"{scene} {room.Name}: no lamp with a shadow"); continue; }
                var see = new Rays(w.Parts.Where(p => p.Room == r && p.IsDrawn).SelectMany(p => w.Triangles(p, M.One).Select(t => (t.a, t.b, t.c, 0))).ToList());
                var dark = new Rays(casters.SelectMany(x => w.Triangles(x.p, M.One, Math.Max(0, x.p.Lod)).Select(t => (t.a, t.b, t.c, x.i))).ToList());
                var box = casters.ToDictionary(x => x.i, x => new UnityEngine.Bounds(To(x.p.Middle), To(x.p.Half * 2f)));
                var eyes = Hidden.Eyes(see, room, 1.1f, 1.6f); long points = 0, shadows = 0, missing = 0; double all = 0, on = 0; int views = 0; object gate = new();
                Parallel.For(0, 300, k =>
                {
                    var rnd = new Random(k); if (eyes.Count == 0) return; Vector3 eye = eyes[rnd.Next(eyes.Count)]; float yaw = (float)rnd.NextDouble() * MathF.Tau, up = (float)rnd.NextDouble() * 1.2f - .6f;
                    Vector3 f = new(MathF.Sin(yaw) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(yaw) * MathF.Cos(up)), x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, f)), y = Vector3.Cross(f, x); float ty = MathF.Tan(34f * MathF.PI / 180f), tx = ty * 16f / 9f;
                    var planes = new[] { f * tx + x, f * tx - x, f * ty + y, f * ty - y, f }.Select(n => new UnityEngine.Plane(To(Vector3.Normalize(n)), To(eye))).ToArray();
                    foreach (var lamp in lamps.OrderByDescending(l => l.Power / (1 + (l.At - eye).LengthSquared())).Take(3))
                    {
                        var isOn = box.ToDictionary(b => b.Key, b => Doorways.Throws(planes, To(lamp.At), lamp.Range, b.Value)); long p = 0, s = 0, m = 0;
                        for (int i = 0; i < 4000; i++)
                        {
                            Vector3 way = Vector3.Normalize(f + x * (tx * ((float)rnd.NextDouble() * 2 - 1)) + y * (ty * ((float)rnd.NextDouble() * 2 - 1)));
                            if (see.Shoot(eye, way, out float far) < 0) continue;
                            Vector3 at = eye + way * (far - .002f), to = at - lamp.At; float long_ = to.Length(); if (long_ > lamp.Range) continue;
                            p++; int hit = dark.Shoot(lamp.At, to / long_, out _, long_ - .01f, true); if (hit < 0) continue; s++; if (!isOn[hit]) m++;
                        }
                        lock (gate) { points += p; shadows += s; missing += m; views++; all += casters.Count(c => (To(c.p.Middle) - To(lamp.At)).magnitude < lamp.Range + c.p.Half.Length()); on += isOn.Count(o => o.Value); }
                    }
                });
                Console.WriteLine($"{scene} {room.Name}: {points / 1000}k lit places looked at, {shadows / 1000}k in shadow, {missing} of a thing that is off; per lamp {all / Math.Max(1, views):0} things in reach, {on / Math.Max(1, views):0} on");
            }
        }
    }
}
