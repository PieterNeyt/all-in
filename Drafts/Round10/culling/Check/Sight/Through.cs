// Whatever a ray reaches in another room, through any open door and from any place, must be on by the sums of the game itself; and so must whatever throws a shadow on a place in view.
using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading; using System.Threading.Tasks;
using U = UnityEngine.Vector3;
public static class Through
{
    static U To(Vector3 v) => new U(v.X, v.Y, v.Z);
    static World w; static Rays[] rays, leaves; static (Part p, int i)[][] own; static List<Vector3>[] eyes;
    static bool IsManaged(Part p) => !p.IsPort && (p.Scripts == "" || p.Scripts == "Flicker") && !p.IsLeaf;
    static UnityEngine.Bounds Box(Part p, M place) { Vector3 h = p.Half; return new UnityEngine.Bounds(To(place.P(p.Middle)), To(new Vector3(MathF.Abs(place.X.X) * h.X + MathF.Abs(place.Z.X) * h.Z, h.Y, MathF.Abs(place.X.Z) * h.X + MathF.Abs(place.Z.Z) * h.Z)) * 2f); }
    static M Join(M port, M other) => port * M.Turn(180) * other.Back();
    static long shot, reached, missing; static readonly Dictionary<string, int> gone = new();
    static double all, view, on, tAll, tView, tOn; static int looks, told;

    // One eye in room a, and a list of rooms with their open ports, all in the measures of a.
    static void Look(Vector3 eye, int a, List<(int room, M place, string[] open)> others, Vector3[] ways, Vector3 face, List<M> holes)
    {
        foreach (var (b, place, open) in others)
        {
            var sums = new Doorways(); M back = place.Back(); Vector3 q = back.P(eye) - w.Rooms[b].Middle, h = w.Rooms[b].Half;
            sums.Begin(open.Length == 0 || MathF.Abs(q.X) <= h.X && MathF.Abs(q.Y) <= h.Y && MathF.Abs(q.Z) <= h.Z);
            foreach (string port in open) { M m = place * w.Rooms[b].Ports[port]; sums.Through(To(eye), To(m.T), To(m.X), To(m.Z)); }
            var isOn = new Dictionary<int, bool>(); var planes = Planes(eye, face);
            double c0 = 0, c1 = 0, c2 = 0, t0 = 0, t1 = 0, t2 = 0;
            foreach (var (p, i) in own[b])
            {
                var box = Box(p, place); bool s = !IsManaged(p) || sums.Shows(box), v = planes.All(n => n.GetDistanceToPoint(box.center) >= -(MathF.Abs(n.normal.x) * box.extents.x + MathF.Abs(n.normal.y) * box.extents.y + MathF.Abs(n.normal.z) * box.extents.z));
                isOn[i] = s; c0++; t0 += p.Triangles(0); if (v) { c1++; t1 += p.Triangles(0); if (s) { c2++; t2 += p.Triangles(0); } }
            }
            lock (gone) { looks++; all += c0; view += c1; on += c2; tAll += t0; tView += t1; tOn += t2; }
            foreach (Vector3 way in ways)
            {
                Interlocked.Increment(ref shot);
                float far = 200f; rays[a].Shoot(eye, way, out far, 200f);
                // The leaves of every other door are shut.
                int leaf = leaves[a].Shoot(eye, way, out float shut, far); if (leaf >= 0 && !holes.Any(h => { Vector3 g = w.Parts[leaf].Middle - h.T; return g.X * g.X + g.Z * g.Z < 5f; })) far = shut;
                int hit = rays[b].Shoot(back.P(eye), back.D(way), out _, far);
                foreach (var (c, at, _) in others) if (c != b) { M there = at.Back(); rays[c].Shoot(there.P(eye), there.D(way), out far, far); }
                hit = hit >= 0 ? rays[b].Shoot(back.P(eye), back.D(way), out _, far) : hit;
                if (hit < 0) continue;
                Interlocked.Increment(ref reached);
                if (!isOn[hit]) { Interlocked.Increment(ref missing); lock (gone) { string k = $"{w.Rooms[a].Name} -> {w.Rooms[b].Name}: {w.Parts[hit].Way}"; gone[k] = gone.GetValueOrDefault(k) + 1; if (told < 40) { M m = place * w.Rooms[b].Ports[open[0]]; M pb = m.Back(); Vector3 e = pb.P(eye), d = pb.D(way); Vector3 x = e - d * (e.Z / d.Z); Console.WriteLine($"      eye {eye:0.00} from the port {e:0.00}, crosses at {x:0.00} {k}"); told++; } } }
            }
        }
    }
    static UnityEngine.Plane[] Planes(Vector3 eye, Vector3 f)
    {
        f = Vector3.Normalize(f); Vector3 r = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, f)), u = Vector3.Cross(f, r); float ty = MathF.Tan(34f * MathF.PI / 180f), tx = ty * 16f / 9f;
        return new[] { f * tx + r, f * tx - r, f * ty + u, f * ty - u, f }.Select(n => new UnityEngine.Plane(To(Vector3.Normalize(n)), To(eye))).ToArray();
    }
    static Vector3[] Ways(Vector3 eye, List<M> holes, Random rnd, int aimed, int round)
    {
        var ways = new List<Vector3>();
        foreach (M m in holes) for (int i = 0; i < aimed; i++) ways.Add(Vector3.Normalize(m.P(new((float)rnd.NextDouble() * 3.4f - 1.7f, (float)rnd.NextDouble() * 4.6f - .6f, 0)) - eye));
        for (int i = 0; i < round; i++) { float y = (float)rnd.NextDouble() * 2 - 1, q = MathF.Sqrt(1 - y * y), a = (float)rnd.NextDouble() * MathF.Tau; ways.Add(new(q * MathF.Cos(a), y, q * MathF.Sin(a))); }
        return ways.ToArray();
    }
    static void Read(string folder)
    {
        w = new World(folder); Rays.Front = false; int n = w.Rooms.Length;
        own = Enumerable.Range(0, n).Select(r => w.Parts.Select((p, i) => (p, i)).Where(x => x.p.Room == r && x.p.IsDrawn).ToArray()).ToArray();
        // An open leaf hides something, so it is left out.
        rays = own.Select(o => new Rays(o.Where(x => !x.p.IsLeaf).SelectMany(x => w.Triangles(x.p, M.One).Select(t => (t.a, t.b, t.c, x.i))).ToList())).ToArray();
        leaves = own.Select(o => new Rays(o.Where(x => x.p.IsLeaf).SelectMany(x => w.Triangles(x.p, M.One).Select(t => (t.a, t.b, t.c, x.i))).ToList())).ToArray();
        eyes = Enumerable.Range(0, n).Select(r => new[] { 0.55f, 1.6f }.SelectMany(tall => Hidden.Eyes(rays[r], w.Rooms[r], 0.7f, tall)).AsParallel().Where(e => IsInside(r, e)).ToList()).ToArray(); Console.WriteLine("places to stand: " + string.Join(", ", eyes.Select((e, i) => $"{w.Rooms[i].Name} {e.Count}")));
    }
    // A place behind a wall, where nobody comes, looks out through the backs of the walls.
    static bool IsInside(int r, Vector3 eye)
    {
        int lost = 0; const int N = 4000;
        for (int i = 0; i < N; i++)
        {
            float y = 1f - 2f * (i + .5f) / N, q = MathF.Sqrt(1 - y * y), a = i * 2.39996323f; Vector3 way = new(q * MathF.Cos(a), y, q * MathF.Sin(a));
            if (rays[r].Shoot(eye, way, out _) >= 0) continue;
            bool isThrough = w.Rooms[r].Ports.Values.Any(m => { M b = m.Back(); Vector3 e = b.P(eye), d = b.D(way), x = e - d * (e.Z / d.Z); return MathF.Abs(x.X) < 1.6f && x.Y > -.5f && x.Y < 4f; });
            if (!isThrough) lost++;
        }
        return lost < N / 200;
    }
    static void Tell(string what)
    {
        Console.WriteLine($"{what}: {shot / 1e6:0.0} M rays, {reached / 1e6:0.00} M reach the other room, {missing} on something that is off; per look {all / looks:0} parts {tAll / looks / 1000:0}k in the room behind, {view / looks:0} {tView / looks / 1000:0}k beside the view left out, {on / looks:0} {tOn / looks / 1000:0}k with the doorway");
        foreach (var g in gone.OrderByDescending(g => g.Value).Take(12)) Console.WriteLine($"   {g.Value} {g.Key}");
        (shot, reached, missing, all, view, on, tAll, tView, tOn, looks) = (0, 0, 0, 0, 0, 0, 0, 0, 0, 0); gone.Clear(); told = 0;
    }
    public static void Main(string[] args)
    {
        Read(args[0] + "/Castle");
        for (int a = 0; a < w.Rooms.Length; a++)
        {
            foreach (var (port, m) in w.Rooms[a].Ports.Where(p => p.Key != w.Rooms[a].Name))
                Parallel.For(0, 60, k =>
                {
                    var rnd = new Random(k * 7919 + 1); int room = a;
                    // Half of the places close to the door, where the doorway shows the most.
                    var near = eyes[room].OrderBy(e => (e - m.T).Length()).Take(40).ToList(); Vector3 eye = k % 2 == 0 && near.Count > 0 ? near[rnd.Next(near.Count)] : eyes[room][rnd.Next(eyes[room].Count)];
                    eye += new Vector3((float)rnd.NextDouble() - .5f, 0, (float)rnd.NextDouble() - .5f) * .3f;
                    var ways = Ways(eye, new() { m }, rnd, 1500, 500);
                    for (int b = 0; b < w.Rooms.Length; b++) if (b != room) foreach (var (other, at) in w.Rooms[b].Ports.Where(p => p.Key != w.Rooms[b].Name)) Look(eye, room, new() { (b, Join(m, at), new[] { other }) }, ways, m.P(new(0, 1.6f, 0)) - eye, new() { m });
                });
            Tell($"Castle, from {w.Rooms[a].Name}");
        }
        foreach (string scene in new[] { "Hall", "Dinner" })
        {
            Read(args[0] + "/" + scene);
            var links = new List<(int a, string pa, int b, string pb)>();
            for (int a = 0; a < w.Rooms.Length; a++) for (int b = a + 1; b < w.Rooms.Length; b++) foreach (var p in w.Rooms[a].Ports) foreach (var q in w.Rooms[b].Ports) if ((w.Rooms[a].Place.P(p.Value.T) - w.Rooms[b].Place.P(q.Value.T)).Length() < .05f) links.Add((a, p.Key, b, q.Key));
            Console.WriteLine(scene + " links: " + string.Join(", ", links.Select(l => $"{w.Rooms[l.a].Name}.{l.pa}-{w.Rooms[l.b].Name}.{l.pb}")));
            for (int a = 0; a < w.Rooms.Length; a++)
            {
                M back = w.Rooms[a].Place.Back(); int room = a;
                var others = Enumerable.Range(0, w.Rooms.Length).Where(b => b != a).Select(b => (b, back * w.Rooms[b].Place, links.Where(l => l.a == b).Select(l => l.pa).Concat(links.Where(l => l.b == b).Select(l => l.pb)).ToArray())).ToList();
                var holes = links.SelectMany(l => new[] { back * w.Rooms[l.a].Place * w.Rooms[l.a].Ports[l.pa] }).ToList();
                Parallel.For(0, 400, k => { var rnd = new Random(k * 31 + 5); if (eyes[room].Count == 0) return; Vector3 eye = eyes[room][rnd.Next(eyes[room].Count)]; Look(eye, room, others, Ways(eye, holes, rnd, 3000, 3000), holes.OrderBy(h => (h.T - eye).Length()).First().P(new(0, 1.6f, 0)) - eye, links.Where(l => l.a == room).Select(l => w.Rooms[room].Ports[l.pa]).Concat(links.Where(l => l.b == room).Select(l => w.Rooms[room].Ports[l.pb])).ToList()); });
                Tell($"{scene}, from {w.Rooms[a].Name}");
            }
        }
    }
}
