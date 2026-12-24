// Runs the makers of the game with the real Model, Sculpt and Slim, puts what comes out in the place of what the scenes have now, and counts or draws.
// Make count <folder of export.mjs> | draw <folder> <makers> <model> ...
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

static class Make
{
    class Item { public long At; public int Count, Index, Id; public string File, Part; public float Slope, Bias; public int[] Was, Uses; public Mesh Now; public float Size; }
    class Stand { public string Scene, Room; public Item What; public Vector3 At; public float Scale; public bool IsOn; }

    static byte[] bytes;
    static Item[] items;
    static readonly string[] Scenes = { "Hall", "Castle", "Dinner" };

    static Mesh Real(Item i)
    {
        var v = MemoryMarshal.Cast<byte, float>(bytes.AsSpan((int)i.At, i.Count * 72)).ToArray();
        int[] tri = MemoryMarshal.Cast<byte, int>(bytes.AsSpan((int)i.At + i.Count * 72, i.Was[0] * 12)).ToArray();
        Vector3 P(int k, int o) => new Vector3(v[k * 18 + o], v[k * 18 + o + 1], v[k * 18 + o + 2]);
        Vector4 Q(int k, int o) => new Vector4(v[k * 18 + o], v[k * 18 + o + 1], v[k * 18 + o + 2], v[k * 18 + o + 3]);
        int[] n = Enumerable.Range(0, i.Count).ToArray();
        var mesh = new Mesh { name = i.Part, file = i.File + "/" + i.Part, points = n.Select(k => P(k, 0)).ToArray(), normals = n.Select(k => P(k, 3)).ToArray(), colors = n.Select(k => { Vector4 c = Q(k, 6); return new Color(c.x, c.y, c.z, c.w); }).ToArray(), surfaces = n.Select(k => Q(k, 10)).ToArray(), seconds = n.Select(k => Q(k, 14)).ToArray(), triangles = tri };
        mesh.RecalculateBounds();
        return mesh;
    }

#if !OLD
    // As Model.Part would do it, for what no maker here makes.
    static Mesh Slimmed(Mesh real)
    {
        var s = new Sculpt();
        List<T> L<T>(string field) => (List<T>)typeof(Sculpt).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(s);
        L<Vector3>("points").AddRange(real.points); L<Vector3>("normals").AddRange(real.normals); L<Color>("colors").AddRange(real.colors); L<Vector4>("surfaces").AddRange(real.surfaces); L<Vector4>("seconds").AddRange(real.seconds); L<int>("triangles").AddRange(real.triangles);
        Sculpt.Lighten(1f, s);
        Mesh mesh = s.ToMesh(real.name);
        Slim.Levels(mesh);
        return mesh;
    }

#endif
    static readonly (string match, Func<IEnumerable<GameObject>> make)[] Makers = AllMakers().ToArray();

    static IEnumerable<(string, Func<IEnumerable<GameObject>>)> AllMakers()
    {
        foreach (Type t in typeof(Model).Assembly.GetTypes().OrderBy(t => t.Name))
            foreach (string name in new[] { "All", "Things", "Build" })
            {
                MethodInfo m = t.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (m == null || t.Name == "Corridors" || t.Name == "RoomMaker") continue;
                if (m.ReturnType == typeof(GameObject)) yield return (t.Name, () => new[] { (GameObject)m.Invoke(null, null) });
                if (m.ReturnType == typeof(GameObject[])) yield return (t.Name, () => (GameObject[])m.Invoke(null, null));
            }
        yield return ("People", () => People.Friends.Select(People.Build));
    }

    static Dictionary<string, Mesh> MakeAll(Func<string, bool> wanted)
    {
        var made = new Dictionary<string, Mesh>();
        foreach ((string match, Func<IEnumerable<GameObject>> make) in Makers)
        {
            if (!wanted(match)) continue;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try { make().ToArray(); }
            catch (Exception e) { Console.WriteLine($"-- {match} not made: {(e.InnerException ?? e).Message.Split('\n')[0]} {(e.InnerException ?? e).StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
            if (watch.Elapsed.TotalSeconds > 8) Console.WriteLine($"   {match} {watch.Elapsed.TotalSeconds:0} s");
        }
        foreach (GameObject g in AssetDatabase.Made.Values)
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh?.file != null) made[f.sharedMesh.file] = f.sharedMesh;
        return made;
    }

    static void Load(string folder)
    {
        bytes = File.ReadAllBytes(folder + "/meshes.bin");
        items = File.ReadAllLines(folder + "/meshes.txt").Select((l, k) => (f: l.Split('\t'), k)).Select(x => new Item { Id = x.k, At = long.Parse(x.f[0]), Count = int.Parse(x.f[1]), Index = int.Parse(x.f[2]), File = x.f[5], Part = x.f[6], Slope = float.Parse(x.f[7], System.Globalization.CultureInfo.InvariantCulture), Bias = float.Parse(x.f[8], System.Globalization.CultureInfo.InvariantCulture), Was = x.f[9].Split(',').Select(int.Parse).ToArray(), Uses = x.f.Skip(10).Select(int.Parse).ToArray() }).ToArray();
    }

    static int Now(Item i, int level) => i.Now == null ? 0 : i.Now.GetIndexCount(0, Math.Min(level, i.Now.lodCount - 1)) / 3;

    // What Unity picks from this far away, on 1080 lines and 60 degrees.
    static int Level(float slope, float bias, int count, float size, float far) => (int)Mathf.Clamp(Mathf.Log(1.1547f * far / 1080f / size, 2f) * slope + bias, 0f, count - 1);

#if !OLD
    static void Count(string folder)
    {
        Dictionary<string, Mesh> made = MakeAll(_ => true);
        int fresh = 0;
        Parallel.ForEach(items.Where(i => i.Count > 0), i =>
        {
            Mesh real = Real(i);
            i.Size = real.bounds.size.magnitude;
            if (made.TryGetValue(i.File + "/" + (i.Part.EndsWith(" meshes") ? i.File + " meshes" : i.Part), out i.Now)) System.Threading.Interlocked.Increment(ref fresh);
            else i.Now = Slimmed(real);
        });
        Console.WriteLine($"{fresh} of {items.Length} meshes come from their maker, the others are the present ones made lighter");
        for (int s = 0; s < Scenes.Length; s++)
        {
            Console.WriteLine($"{Scenes[s]}: full {items.Sum(i => (long)i.Was[0] * i.Uses[s]) / 1000}k, lowest {items.Sum(i => (long)i.Was[^1] * i.Uses[s]) / 1000}k -> " + string.Join(" ", Enumerable.Range(0, 8).Select(l => items.Sum(i => (long)Now(i, l) * i.Uses[s]) / 1000 + "k")));
            foreach (Item i in items.OrderByDescending(i => (long)Now(i, 0) * i.Uses[s]).Take(35)) Console.WriteLine($"   {i.File}/{i.Part} x{i.Uses[s]} {i.Size:0.00} m: {i.Was[0]}>{i.Was[^1]} -> {string.Join(" ", Enumerable.Range(0, i.Now.lodCount).Select(l => Now(i, l)))}   ({(long)Now(i, 0) * i.Uses[s] / 1000}k of {(long)i.Was[0] * i.Uses[s] / 1000}k)");
        }
        Console.WriteLine("largest wins over the three scenes:");
        foreach (var g in items.GroupBy(i => i.File).OrderByDescending(g => g.Sum(i => (long)(i.Was[0] - Now(i, 0)) * i.Uses.Sum())).Take(25)) Console.WriteLine($"   {g.Key}: {g.Sum(i => (long)i.Was[0] * i.Uses.Sum()) / 1000}k -> {g.Sum(i => (long)Now(i, 0) * i.Uses.Sum()) / 1000}k");
        Console.WriteLine("over the budget: " + string.Join(", ", items.Where(i => Now(i, 0) > Slim.Budget(i.Size) * 1.02f).OrderByDescending(i => Now(i, 0)).Take(40).Select(i => $"{i.File}/{i.Part} {Now(i, 0)} of {Slim.Budget(i.Size)}")));

        if (!File.Exists(folder + "/stand.txt")) return;
        Stand[] stands = File.ReadAllLines(folder + "/stand.txt").Select(l => l.Split('\t')).Select(f =>
        {
            float[] m = f.Skip(2).Take(12).Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Item what = items[int.Parse(f[1])]; if (what.Count == 0) return null;
            Vector3 c = Real2(what).center;
            return new Stand { Scene = f[0], What = what, Room = f[14], IsOn = f[15] == "1", Scale = new Vector3(m[0], m[1], m[2]).magnitude, At = new Vector3(m[0] * c.x + m[3] * c.y + m[6] * c.z + m[9], m[1] * c.x + m[4] * c.y + m[7] * c.z + m[10], m[2] * c.x + m[5] * c.y + m[8] * c.z + m[11]) };
        }).Where(s => s != null).ToArray();
        Console.WriteLine("drawn from the middle of a room, everything of that room in all directions, no walls in the way (before with the curve of Unity, after with ours):");
        foreach (var room in stands.GroupBy(s => (s.Scene, s.Room)).Where(g => g.Count() > 15))
        {
            Vector3 eye = room.Aggregate(Vector3.zero, (a, s) => a + s.At) / room.Count();
            eye.y = room.Min(s => s.At.y) + 1.6f;
            long before = 0, after = 0, full = 0;
            var most = new Dictionary<string, long>();
            foreach (Stand s in room)
            {
                float far = (s.At - eye).magnitude, size = s.What.Size * s.Scale;
                full += s.What.Was[0];
                before += s.What.Was[Level(s.What.Slope, s.What.Bias, s.What.Was.Length, size, far)];
                int own = Now(s.What, Level(1f, s.What.Now.lodSelectionCurve.lodBias, s.What.Now.lodCount, size, far));
                after += own;
                most[s.What.File + "/" + s.What.Part] = most.GetValueOrDefault(s.What.File + "/" + s.What.Part) + own;
            }
            long shadowBefore = room.Where(s => s.What.Size * s.Scale >= 0.3f).Sum(s => (long)s.What.Was[^1]), shadowAfter = room.Where(s => s.What.Size * s.Scale >= 0.3f).Sum(s => (long)Now(s.What, 4));
            Console.WriteLine($"   {room.Key.Scene}/{room.Key.Room}: full {full / 1000}k -> {room.Sum(s => (long)Now(s.What, 0)) / 1000}k, one side of shadow at most {shadowBefore / 1000}k -> {shadowAfter / 1000}k, drawn {before / 1000}k -> {after / 1000}k: " + string.Join(", ", most.OrderByDescending(m => m.Value).Take(7).Select(m => $"{m.Key} {m.Value / 1000}k")));
        }
    }

    static readonly Dictionary<Item, Bounds> bounds = new Dictionary<Item, Bounds>();
    static Bounds Real2(Item i) => bounds.TryGetValue(i, out Bounds b) ? b : bounds[i] = Real(i).bounds;

#endif
    // The same model with the makers as they are now (built with OLD) and with ours: the pictures of each go to a folder, and then to one sheet.
    // Name[:turn[:up[:height[:size]]]], the last two for a look from close by. Columns: even, warm, warm from another side. Rows: now, ours; then both from further and further away, with the levels Unity takes there, blown up.
    static void Draw(string folder, string[] names)
    {
        string[] makers = names[0].Split(',');
        MakeAll(m => makers.Contains(m));
        Directory.CreateDirectory(folder + "/raw");
        const int Wide = 560;
        // SHADOW=1 shows the level that throws the shadow in the place of full detail.
        bool isShadow = Environment.GetEnvironmentVariable("SHADOW") == "1";
        List<byte[]> before = new List<byte[]>(), after = new List<byte[]>();
#if OLD
        int shown = isShadow ? 99 : 0;
#else
        int shown = isShadow ? 4 : 0;
#endif
        foreach (string name in names.Skip(1))
        {
            string[] parts = name.Split(':');
            float P(int i, float or) => parts.Length > i ? float.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture) : or;
            float turn = P(1, 0.6f), up = P(2, 0.25f);
            string raw = folder + "/raw/" + name.Replace(':', '_');
            GameObject g = AssetDatabase.Made[parts[0]];
            Vector3? at = parts.Length > 3 ? new Vector3(0f, P(3, 0f), 0f) : (Vector3?)null;
            float? near = parts.Length > 4 ? P(4, 1f) : (float?)null;
            byte[] Shot(int level, float more, string mood) { Look.Level = level; return Look.Of(new[] { g }, turn + more, up, Wide, Wide, 1f, mood, at, near); }
            byte[] Far(int wide)
            {
                Look.Level = 0; Look.Pixel = 0f;
                Look.Pixel = 2f * 1.75f * Mathf.Tan(18f * Mathf.Deg2Rad) * (near ?? Look.SizeOf(g)) / wide;
                byte[] small = Look.Of(new[] { g }, turn, up, wide, wide, 1f, "even", at, near), large = new byte[Wide * Wide * 3];
                Look.Pixel = 0f;
                for (int y = 0; y < Wide; y++) for (int x = 0; x < Wide; x++) for (int c = 0; c < 3; c++) large[(y * Wide + x) * 3 + c] = small[(y * wide / Wide * wide + x * wide / Wide) * 3 + c];
                return large;
            }
            var own = new List<byte[]> { Shot(shown, 0f, "even"), Shot(shown, 0f, "warm"), Shot(shown, 0.9f, "warm"), Far(280), Far(112), Far(56) };
#if OLD
            for (int k = 0; k < own.Count; k++) File.WriteAllBytes($"{raw} {k}.raw", own[k]);
            File.WriteAllText(raw + ".txt", Sum(g, 0).ToString());
#else
            byte[][] old = Enumerable.Range(0, 6).Select(k => File.ReadAllBytes($"{raw} {k}.raw")).ToArray();
            before.Add(old[0]);
            after.Add(own[0]);
            own = old.Take(3).Concat(own.Take(3)).Concat(old.Skip(3)).Concat(own.Skip(3)).ToList();
            Look.Sheet($"{folder}/{name.Replace(':', '_')}.png", 3, Wide, Wide, own);
            Console.WriteLine($"{parts[0]}: {File.ReadAllText(raw + ".txt")} -> {string.Join(" ", Enumerable.Range(0, 8).Select(l => Sum(g, l)))}");
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>().OrderByDescending(f => f.sharedMesh.GetIndexCount(0)).Take(6)) Console.WriteLine($"      {f.gameObject.name} {f.sharedMesh.GetIndexCount(0) / 3} ({f.sharedMesh.bounds.size.magnitude:0.00} m)");
#endif
        }
#if !OLD
        // Four next to each other, the present ones above ours.
        const int Row = 4;
        var sheet = new List<byte[]>();
        for (int i = 0; i + Row <= before.Count; i += Row) sheet.AddRange(before.Skip(i).Take(Row).Concat(after.Skip(i).Take(Row)));
        if (sheet.Count > 0) Look.Sheet(folder + "/compare.png", Row, Wide, Wide, sheet);
#endif
    }

    static int Sum(GameObject g, int level) => g.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.GetIndexCount(0, Math.Min(level, f.sharedMesh.lodCount - 1)) / 3);

    static void Main(string[] a)
    {
#if !OLD
        if (a[0] == "count") { Load(a[1]); Count(a[1]); return; }
#endif
        Draw(a[1], a.Skip(2).ToArray());
    }
}
