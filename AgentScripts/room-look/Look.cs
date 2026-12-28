using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Makes rooms with their own makers, counts them, walks through them and draws them from every door and from above. Light of the lamps without shadows: for places and shapes, not for the mood.
// Look <folder> <class of the room> ... ; behind a room more views may follow, like TortureRoom:4,1.6,-2:4.6,1,0.3 for from where to where; a class without a Plan is only a maker of models, which come on one sheet.
public static class Look
{
    const int Wide = 960, High = 600;

    static readonly string[] Makers = { "Hideouts", "TheatreThings" };

    public static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (string maker in Makers) Call(Type.GetType(maker), "All");
        Shared.WallTorch();
        Shared.FireBasket();
        foreach (string name in args.Skip(1))
        {
            string[] parts = name.Split(':');
            Type room = Type.GetType(parts[0]) ?? throw new ArgumentException("No class " + name);
            if (room.GetField("Plan") is FieldInfo plan) Room(args[0], room, (RoomPlan)plan.GetValue(null), parts.Skip(1).Select(Point).ToArray());
            else Sheet(args[0], name, room);
        }
    }

    static Vector3 Point(string text) { float[] p = text.Split(',').Select(float.Parse).ToArray(); return new Vector3(p[0], p[1], p[2]); }

    static object Call(Type type, string what) => type.GetMethod(what, Type.EmptyTypes).Invoke(null, null);

    static int Count(GameObject thing) => thing.All().Where(g => g.Mesh != null).Sum(g => g.Mesh.triangles.Length / 3);

    // ---- A room

    static void Room(string folder, Type type, RoomPlan plan, Vector3[] views)
    {
        Call(type, "Things");
        var shell = (GameObject)Call(type, "Build");
        Console.WriteLine($"== {plan.Name}: shell {Count(shell):N0} ({string.Join(", ", shell.All().Where(g => g.Mesh != null).GroupBy(g => g.name).OrderByDescending(g => g.Sum(Count1)).Select(g => $"{g.Key} {g.Sum(Count1):N0}"))})");
        foreach (var kind in plan.Things.GroupBy(t => t.Name).OrderByDescending(k => k.Count() * Count(Find(k.Key)))) Console.WriteLine($"   {kind.Count()} x {kind.Key} {Count(Find(kind.Key)):N0}");
        Console.WriteLine($"   ALL {Count(shell) + plan.Things.Sum(t => Count(Find(t.Name))):N0} triangles in {shell.All().Count(g => g.Mesh != null) + plan.Things.Sum(t => Find(t.Name).All().Count(g => g.Mesh != null))} parts; loot {plan.Loots.Length} ({plan.Loots.Count(l => l.Most == global::Size.Large)} large, {plan.Loots.Count(l => l.Most == global::Size.Medium)} medium), hides {plan.Hides.Length}");
        if (plan.Loots.GroupBy(l => l.Number).FirstOrDefault(g => g.Count() > 1) is { } twice) Console.WriteLine($"   WRONG: loot {twice.Key} twice");
        Walk(plan);
        var all = new List<(GameObject thing, Vector3 at, Quaternion turn)> { (shell, Vector3.zero, Quaternion.identity) };
        all.AddRange(plan.Things.Select(t => (Find(t.Name), t.At, Quaternion.Euler(0f, t.Turn, 0f))));
        Soup soup = SoupOf(all);
        foreach (RoomPlan.Port port in plan.Ports)
        {
            Vector3 into = Quaternion.Euler(0f, port.Turn, 0f) * Vector3.back, eye = port.At + into * 0.7f + Vector3.up * 1.65f;
            Write($"{folder}/oldrooms-{plan.Name}-{port.Name}.png", Draw(soup, plan.Lamps, eye, Vector3.Lerp(eye + into * 5f, Vector3.up * 1.2f, 0.45f), 78f, 0f));
        }
        for (int i = 0; i + 1 < views.Length; i += 2) Write($"{folder}/oldrooms-{plan.Name}-view{i / 2}.png", Draw(soup, plan.Lamps, views[i], views[i + 1], 60f, 0f));
        Write($"{folder}/oldrooms-{plan.Name}-top.png", Draw(soup, plan.Lamps, new Vector3(0f, 30f, 0f), new Vector3(0f, 0f, 0.001f), 0f, Mathf.Max(plan.Size.z * 1.04f, plan.Size.x * 1.04f * High / Wide)));
    }

    static int Count1(GameObject part) => part.Mesh.triangles.Length / 3;

    static GameObject Find(string name) => Model.Saved.TryGetValue(name, out GameObject thing) ? thing : throw new ArgumentException("There is no model " + name);

    // Whether a player of 0.3 m can come from the first door to every other door and near every place, and how wide the way is.
    static void Walk(RoomPlan plan)
    {
        const float cell = 0.1f;
        int wide = (int)(plan.Size.x / cell), deep = (int)(plan.Size.z / cell);
        Vector3 At(int i, int k) => new Vector3((i + 0.5f) * cell - plan.Size.x / 2f, 0f, (k + 0.5f) * cell - plan.Size.z / 2f);
        (int i, int k) Of(Vector3 p) => ((int)((p.x + plan.Size.x / 2f) / cell), (int)((p.z + plan.Size.z / 2f) / cell));
        RoomPlan.Box[] solid = plan.Solid.Where(b => b.Middle.y + b.Size.y / 2f > 0.35f && b.Middle.y - b.Size.y / 2f < 1.7f).ToArray();
        var gap = new float[wide, deep];
        for (int i = 0; i < wide; i++) for (int k = 0; k < deep; k++) gap[i, k] = solid.Length == 0 ? 9f : solid.Min(b => Gap(b, At(i, k)));
        bool[,] Reach(float radius)
        {
            var seen = new bool[wide, deep];
            Vector3 into = Quaternion.Euler(0f, plan.Ports[0].Turn, 0f) * Vector3.back;
            var todo = new Queue<(int i, int k)>();
            todo.Enqueue(Of(plan.Ports[0].At + into * 1.2f));
            while (todo.Count > 0)
            {
                (int i, int k) = todo.Dequeue();
                if (i < 0 || k < 0 || i >= wide || k >= deep || seen[i, k] || gap[i, k] < radius) continue;
                seen[i, k] = true;
                foreach ((int x, int z) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) todo.Enqueue((i + x, k + z));
            }
            return seen;
        }
        bool Near(bool[,] seen, Vector3 p, float far)
        {
            (int i, int k) = Of(p);
            int r = (int)(far / cell);
            for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z++)
                    if (x * x + z * z <= r * r && i + x >= 0 && k + z >= 0 && i + x < wide && k + z < deep && seen[i + x, k + z]) return true;
            return false;
        }
        bool[,] on = Reach(0.3f);
        foreach (RoomPlan.Port port in plan.Ports)
        {
            Vector3 inside = port.At + Quaternion.Euler(0f, port.Turn, 0f) * Vector3.back * 1.2f;
            float most = new[] { 0.3f, 0.5f, 0.7f, 0.85f, 1f }.Where(r => Near(Reach(r), inside, 0.3f)).DefaultIfEmpty(0f).Max();
            Console.WriteLine($"   to {port.Name}: a way of {2f * most:0.0} m");
        }
        foreach (RoomPlan.Loot loot in plan.Loots) if (!Near(on, loot.At, 1.1f)) Console.WriteLine($"   WRONG: nobody reaches loot {loot.Number} at {loot.At}");
        foreach (RoomPlan.Hide hide in plan.Hides) if (!Near(on, hide.At, 1f)) Console.WriteLine($"   WRONG: nobody reaches the {hide.Kind} at {hide.At}");
        int free = 0;
        foreach (bool one in on) if (one) free++;
        Console.WriteLine($"   free floor {free * cell * cell:0} of {plan.Size.x * plan.Size.z:0} m2");
    }

    static float Gap(RoomPlan.Box box, Vector3 p)
    {
        Vector3 own = Quaternion.Inverse(Quaternion.Euler(0f, box.Turn.y, 0f)) * (p - new Vector3(box.Middle.x, 0f, box.Middle.z));
        float x = Mathf.Max(0f, Mathf.Abs(own.x) - box.Size.x / 2f), z = Mathf.Max(0f, Mathf.Abs(own.z) - box.Size.z / 2f);
        return Mathf.Sqrt(x * x + z * z);
    }

    // ---- A sheet of models

    static int look;

    static void Sheet(string folder, string name, Type maker)
    {
        var before = new HashSet<string>(Model.Saved.Keys);
        Call(maker, "All");
        GameObject[] made = Model.Saved.Where(m => !before.Contains(m.Key)).Select(m => m.Value).ToArray();
        const int across = 4, size = 420;
        int rows = (made.Length + across - 1) / across;
        var sheet = new Color[across * size, rows * size];
        for (int n = 0; n < made.Length; n++)
        {
            // Of a face with more than one look every next body shows the next one.
            look = n % 4;
            Soup soup = SoupOf(new List<(GameObject, Vector3, Quaternion)> { (made[n], Vector3.zero, Quaternion.identity) });
            Vector3 low = soup.Points.Aggregate(Vector3.Min), high = soup.Points.Aggregate(Vector3.Max), middle = (low + high) / 2f;
            float far = Mathf.Max((high - low).magnitude * 1.15f, 0.05f);
            Console.WriteLine($"{made[n].name}: {Count(made[n]):N0} triangles, from {low} to {high}");
            var lamps = new[] { new RoomPlan.Lamp("Key", "#fff0dc", middle + new Vector3(0.7f, 1f, 1f) * far, far * 6f, 9f * far * far), new RoomPlan.Lamp("Rim", "#c0d0ff", middle + new Vector3(-1f, 0.6f, -0.4f) * far, far * 6f, 4f * far * far) };
            Color[,] picture = Draw(soup, lamps, middle + new Vector3(0.45f, 0.42f, 0.85f).normalized * far * 1.25f, middle, 45f, 0f, size, size);
            for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) sheet[n % across * size + x, n / across * size + y] = picture[x, y];
        }
        Write($"{folder}/oldrooms-{name}.png", sheet);
    }

    // ---- Drawing

    internal class Soup
    {
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Vector4> Colors = new List<Vector4>(), Surfaces = new List<Vector4>(), Seconds = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();
    }

    internal static Soup SoupOf(List<(GameObject thing, Vector3 at, Quaternion turn)> all)
    {
        var soup = new Soup();
        foreach ((GameObject thing, Vector3 at, Quaternion turn) in all)
            foreach (GameObject part in thing.All().Where(g => g.Mesh != null && (!g.name.StartsWith("Look ") || g.name.EndsWith(look.ToString()))))
            {
                int first = soup.Points.Count;
                Quaternion own = turn * part.transform.rotation;
                soup.Points.AddRange(part.Mesh.vertices.Select(v => at + turn * part.transform.TransformPoint(v)));
                soup.Normals.AddRange(part.Mesh.normals.Select(n => own * n));
                soup.Colors.AddRange(part.Mesh.colors.Select(c => (Vector4)c));
                soup.Surfaces.AddRange(part.Mesh.surfaces);
                soup.Seconds.AddRange(part.Mesh.seconds);
                soup.Triangles.AddRange(part.Mesh.triangles.Select(t => t + first));
            }
        return soup;
    }

    // Tall above 0: from straight above, so many metres high.
    internal static Color[,] Draw(Soup soup, RoomPlan.Lamp[] lamps, Vector3 eye, Vector3 to, float view, float tall, int wide = Wide, int high = High)
    {
        const float near = 0.05f;
        Quaternion turn = tall > 0f ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.LookRotation(to - eye), back = Quaternion.Inverse(turn);
        float zoom = tall > 0f ? high / tall : high / 2f / Mathf.Tan(view * Mathf.Deg2Rad / 2f);
        var deep = new float[wide, high];
        var picture = new Color[wide, high];
        for (int x = 0; x < wide; x++) for (int y = 0; y < high; y++) (deep[x, y], picture[x, y]) = (float.MaxValue, new Color(0.004f, 0.004f, 0.006f));
        var lights = lamps.Select(l => { ColorUtility.TryParseHtmlString(l.Color, out Color c); return (l, c.linear, (l.To - l.At).normalized); }).ToArray();

        Color Lit(Vector3 p, Vector3 n, Vector4 color, Vector4 surface, Vector4 second)
        {
            Color look = color, light = new Color(0.05f, 0.05f, 0.06f) * (1f + 0.5f * n.y);
            Vector3 aside = Mathf.Abs(n.y) > 0.7f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized, up = Mathf.Abs(n.y) > 0.7f ? Vector3.forward : Vector3.up;
            if (second.w == (float)Pattern.Masonry || second.w == (float)Pattern.Tiles)
            {
                float u = Vector3.Dot(p, aside) * surface.w * (second.w == (float)Pattern.Tiles ? 1.3f : 1f), v = Vector3.Dot(p, up) * surface.w * (second.w == (float)Pattern.Tiles ? 1f : 2f), row = Mathf.Floor(v);
                u += 0.5f * Mathf.Repeat(row, 2f);
                if (Mathf.Repeat(u, 1f) < 0.04f || v - row < 0.06f) look = second;
            }
            foreach ((RoomPlan.Lamp lamp, Color shade, Vector3 way) in lights)
            {
                Vector3 ray = lamp.At - p;
                float far = ray.magnitude;
                if (far > lamp.Range) continue;
                float edge = 1f - Mathf.Pow(far / lamp.Range, 4f), fall = edge * edge / Mathf.Max(far * far, 0.04f), face = Mathf.Max(0f, Vector3.Dot(n, ray / far));
                if (lamp.Wide > 0f) fall *= Mathf.SmoothStep(0f, 1f, (Mathf.Acos(Mathf.Clamp(Vector3.Dot(-ray / far, way), -1f, 1f)) * Mathf.Rad2Deg - lamp.Wide / 2f) / (-lamp.Wide * 0.15f));
                light += shade * (lamp.Power * fall * (0.85f * face + 0.15f) * 0.32f);
            }
            Color all = look * light + look * surface.z;
            all.a = 1f;
            return all;
        }

        void Fill(Vector3[] own, int[] corner, Vector3 flat)
        {
            var at = new Vector3[3];
            for (int i = 0; i < 3; i++) at[i] = tall > 0f ? new Vector3(own[i].x * zoom + wide / 2f, high / 2f - own[i].y * zoom, own[i].z) : new Vector3(own[i].x / own[i].z * zoom + wide / 2f, high / 2f - own[i].y / own[i].z * zoom, 1f / own[i].z);
            float area = (at[1].x - at[0].x) * (at[2].y - at[0].y) - (at[2].x - at[0].x) * (at[1].y - at[0].y);
            if (Mathf.Abs(area) < 1e-6f) return;
            int x0 = Math.Max(0, (int)Mathf.Min(at[0].x, Mathf.Min(at[1].x, at[2].x))), x1 = Math.Min(wide - 1, (int)Mathf.Max(at[0].x, Mathf.Max(at[1].x, at[2].x)) + 1);
            int y0 = Math.Max(0, (int)Mathf.Min(at[0].y, Mathf.Min(at[1].y, at[2].y))), y1 = Math.Min(high - 1, (int)Mathf.Max(at[0].y, Mathf.Max(at[1].y, at[2].y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float a = ((at[1].x - px) * (at[2].y - py) - (at[2].x - px) * (at[1].y - py)) / area, b = ((at[2].x - px) * (at[0].y - py) - (at[0].x - px) * (at[2].y - py)) / area, c = 1f - a - b;
                    if (a < 0f || b < 0f || c < 0f) continue;
                    float z = a * at[0].z + b * at[1].z + c * at[2].z, far = tall > 0f ? z : 1f / z;
                    if (far >= deep[x, y]) continue;
                    deep[x, y] = far;
                    if (tall <= 0f) (a, b, c) = (a * at[0].z * far, b * at[1].z * far, c * at[2].z * far);
                    T Mix<T>(List<T> of, Func<T, T, T, T> how) => how(of[corner[0]], of[corner[1]], of[corner[2]]);
                    Vector4 Mix4(List<Vector4> of) => Mix(of, (i, j, k) => i * a + j * b + k * c);
                    Vector3 Mix3(List<Vector3> of) => Mix(of, (i, j, k) => i * a + j * b + k * c);
                    Vector3 normal = Mix3(soup.Normals).normalized;
                    picture[x, y] = Lit(Mix3(soup.Points), normal == Vector3.zero ? flat : normal, Mix4(soup.Colors), Mix4(soup.Surfaces), soup.Seconds[corner[0]]);
                }
        }

        for (int t = 0; t < soup.Triangles.Count; t += 3)
        {
            int[] corner = { soup.Triangles[t], soup.Triangles[t + 1], soup.Triangles[t + 2] };
            Vector3[] world = Array.ConvertAll(corner, i => soup.Points[i]);
            Vector3 flat = Vector3.Cross(world[1] - world[0], world[2] - world[0]).normalized;
            if (Vector3.Dot(flat, tall > 0f ? Vector3.up : eye - world[0]) <= 0f) continue;
            Vector3[] own = Array.ConvertAll(world, w => back * (w - eye));
            if (own.All(o => o.z < near)) continue;
            if (own.Any(o => o.z < near))
            {
                // Cut off at the eye: in small pieces, as nothing else needs a real clipper here.
                Split(own, corner, flat, 0);
                continue;
            }
            Fill(own, corner, flat);
        }

        void Split(Vector3[] own, int[] corner, Vector3 flat, int depth)
        {
            if (own.All(o => o.z < near)) return;
            if (own.All(o => o.z >= near)) { Fill(own, corner, flat); return; }
            if (depth == 9) return;
            int longest = Enumerable.Range(0, 3).OrderByDescending(i => (own[i] - own[(i + 1) % 3]).sqrMagnitude).First(), next = (longest + 1) % 3, other = (longest + 2) % 3;
            int made = soup.Points.Count, p = corner[longest], q = corner[next];
            soup.Points.Add((soup.Points[p] + soup.Points[q]) / 2f);
            soup.Normals.Add((soup.Normals[p] + soup.Normals[q]) / 2f);
            soup.Colors.Add((soup.Colors[p] + soup.Colors[q]) / 2f);
            soup.Surfaces.Add((soup.Surfaces[p] + soup.Surfaces[q]) / 2f);
            soup.Seconds.Add(soup.Seconds[p]);
            Vector3 middle = (own[longest] + own[next]) / 2f;
            Split(new[] { own[longest], middle, own[other] }, new[] { p, made, corner[other] }, flat, depth + 1);
            Split(new[] { middle, own[next], own[other] }, new[] { made, q, corner[other] }, flat, depth + 1);
        }
        return picture;
    }

    internal static void Write(string path, Color[,] picture)
    {
        int wide = picture.GetLength(0), high = picture.GetLength(1);
        var raw = new byte[high * (wide * 3 + 1)];
        static byte Shown(float c) => (byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Exp(-c * 3.2f)), 1f / 2.2f));
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int at = y * (wide * 3 + 1) + 1 + x * 3;
                (raw[at], raw[at + 1], raw[at + 2]) = (Shown(picture[x, y].r), Shown(picture[x, y].g), Shown(picture[x, y].b));
            }
        using var file = new BinaryWriter(File.Create(path));
        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string name, byte[] data)
        {
            byte[] all = name.Select(c => (byte)c).Concat(data).ToArray();
            uint sum = 0xffffffff;
            foreach (byte b in all) { sum ^= b; for (int i = 0; i < 8; i++) sum = (sum & 1) != 0 ? sum >> 1 ^ 0xedb88320 : sum >> 1; }
            file.Write(Big(data.Length));
            file.Write(all);
            file.Write(Big((int)~sum));
        }
        static byte[] Big(int n) => new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n };
        Chunk("IHDR", Big(wide).Concat(Big(high)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray());
        var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Optimal, true)) zip.Write(raw);
        Chunk("IDAT", packed.ToArray());
        Chunk("IEND", Array.Empty<byte>());
        Console.WriteLine("   " + path);
    }
}
