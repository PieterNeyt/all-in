// A room as a player sees it, with the levels that Unity takes: Rooms <out folder> <plan name> count | list | view:x,y,z:x,y,z[:fov] ...
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class Time { public static float deltaTime; }
public enum StashKind : byte { Open, Inside, Below, Behind }
public enum HideKind : byte { Cupboard, Low, Gap }
public static class LooseChairs { public const float Edge = 0.21f; }

static class Rooms
{
    static readonly string[] FlatOnes = { "Painting", "Banner", "Rug", "Floor", "Ceiling", "Threshold", "Place" }, ThinOnes = { "Cobweb", "Dinner dust" };
    public class Item { public string File; public Mesh Mesh; public Transform At; public Vector3 Middle; public float Size; public bool IsShadow; }

    static Vector3 P(string s) { float[] f = s.Split(',').Select(float.Parse).ToArray(); return new Vector3(f[0], f[1], f[2]); }

    static IEnumerable<Transform> Under(Transform t) => t.children.SelectMany(Under).Prepend(t);

    static void Try(string what, Action act) { try { act(); } catch (Exception e) { e = e.InnerException ?? e; Console.WriteLine($"-- {what}: {e.Message.Split('\n')[0]} {e.StackTrace?.Split('\n')[0].Trim()}"); } }

    static void Main(string[] a)
    {
        (Type type, FieldInfo field) = typeof(Model).Assembly.GetTypes().SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(RoomPlan)).Select(f => (t, f))).First(x => ((RoomPlan)x.f.GetValue(null)).Name == a[1]);
        var plan = (RoomPlan)field.GetValue(null);
        Shared.Doorway();
        foreach (Type t in new[] { typeof(Shared), typeof(HallFurniture), typeof(HallDecay), typeof(Hideouts), typeof(Cloakroom), typeof(Tableware) }) Try(t.Name, () => t.GetMethod("All", Type.EmptyTypes).Invoke(null, null));
        Try("torn", () => { foreach (GameObject g in Shared.TornDoorways()) { } });
        if (type == typeof(PortraitGallery) || type.Name == "ChairRoom" || a[1].Contains("room") || true) Try("Things", () => type.GetMethod("Things", Type.EmptyTypes)?.Invoke(null, null));
        if (a[1] == "Arched corridor") { Try("arched things", () => type.GetMethod("ArchedThings").Invoke(null, null)); type.GetMethod("BuildArched").Invoke(null, null); }
        else type.GetMethod("Build", Type.EmptyTypes).Invoke(null, null);

        var root = new GameObject(plan.Name).transform;
        var items = new List<Item>();
        void Put(string name, Vector3 at, float turn)
        {
            if (!AssetDatabase.Made.TryGetValue(name, out GameObject prefab)) { Console.WriteLine("-- no model " + name); return; }
            Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            item.SetParent(root, false);
            item.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            foreach (Transform t in Under(item))
            {
                MeshFilter f = t.GetComponent<MeshFilter>();
                if (f == null || t.gameObject.isOff) continue;
                Mesh m = f.sharedMesh;
                bool isThin = false;
                for (Transform up = t; up != null; up = up.parent) isThin |= ThinOnes.Any(up.name.StartsWith);
                Vector3 s = Vector3.Scale(m.bounds.size, t.localScale);
                items.Add(new Item { File = name, Mesh = m, At = t, Middle = t.TransformPoint(m.bounds.center), Size = s.magnitude, IsShadow = !isThin && !FlatOnes.Contains(t.name) && Mathf.Max(s.x, Mathf.Max(s.y, s.z)) >= 0.3f });
            }
        }
        Put(plan.Name, Vector3.zero, 0f);
        foreach (RoomPlan.Spot thing in plan.Things) Put(thing.Name, thing.At, thing.Turn);
        for (int i = 0; i < plan.Ports.Length; i++) Put(Shared.DoorwayOf(plan.Name, i), plan.Ports[i].At, plan.Ports[i].Turn);

        for (int i = 2; i < a.Length; i++)
        {
            string[] p = a[i].Split(':');
            if (p[0] == "count") Count(plan, items);
            else if (p[0] == "list") List(items);
            else if (p[0] == "pieces") Pieces(items.First(x => x.File == p[1] && x.At.name == p[2]).Mesh);
            else Look.Room($"{a[0]}/{plan.Name} {p[0]}", items, P(p[1]), P(p[2]), p.Length > 3 ? float.Parse(p[3]) : 60f);
        }
    }

    static int At(Mesh m, int level) => m.GetIndexCount(0, Math.Min(level, m.lodCount - 1)) / 3;

    public static int Level(Item i, Vector3 eye) => i.Mesh.lodCount == 1 ? 0 : (int)Mathf.Clamp(Mathf.Log(1.1547f * (i.Middle - eye).magnitude / 1080f / i.Size, 2f) + i.Mesh.lodSelectionCurve.lodBias, 0f, i.Mesh.lodCount - 1);


    // What a mesh is made of: its loose pieces by their number of triangles.
    static void Pieces(Mesh m)
    {
        var spot = new Dictionary<(int, int, int), int>();
        int[] root = Enumerable.Range(0, m.points.Length).ToArray();
        int Root(int p) { while (root[p] != p) p = root[p] = root[root[p]]; return p; }
        for (int i = 0; i < root.Length; i++) { Vector3 q = m.points[i] * 20000f; var key = ((int)MathF.Round(q.x), (int)MathF.Round(q.y), (int)MathF.Round(q.z)); if (spot.TryGetValue(key, out int other)) root[Root(i)] = Root(other); else spot[key] = i; }
        int full = m.GetIndexCount(0, 0);
        for (int i = 0; i < full; i += 3) { root[Root(m.triangles[i])] = Root(m.triangles[i + 1]); root[Root(m.triangles[i + 2])] = Root(m.triangles[i + 1]); }
        var sizes = Enumerable.Range(0, full / 3).GroupBy(t => Root(m.triangles[t * 3])).Select(g => { var p = g.SelectMany(t => new[] { m.points[m.triangles[t * 3]], m.points[m.triangles[t * 3 + 1]], m.points[m.triangles[t * 3 + 2]] }).ToArray(); Vector3 a = p.Aggregate(Vector3.Min), b = p.Aggregate(Vector3.Max); return (n: g.Count(), size: (b - a).magnitude, at: (a + b) / 2f); }).ToArray();
        Console.WriteLine($"{m.file}: {full / 3} triangles in {sizes.Length} pieces");
        foreach (var g in sizes.GroupBy(s => (s.n, MathF.Round(s.size, s.size < 0.1f ? 2 : 1))).OrderByDescending(g => g.Sum(s => s.n)).Take(45)) Console.WriteLine($"   {g.Sum(s => s.n),6} = {g.Count(),4} x {g.Key.n,4} of {g.First().size:0.000} m, first at {g.First().at.x:0.00} {g.First().at.y:0.00} {g.First().at.z:0.00}");
    }
    static void List(List<Item> items)
    {
        foreach (var g in items.GroupBy(i => i.Mesh).OrderByDescending(g => (long)At(g.Key, 0) * g.Count()).Take(40)) Console.WriteLine($"   {At(g.Key, 0) * g.Count(),7} = {g.Count(),3} x {g.First().File}/{g.First().At.name} {g.First().Size:0.0} m: {string.Join(" ", Enumerable.Range(0, g.Key.lodCount).Select(l => At(g.Key, l)))}{(g.First().IsShadow ? "" : " no shadow")}");
    }

    static bool Seen(Item i, Vector3 eye, Quaternion back, float up, float side)
    {
        var c = Enumerable.Range(0, 8).Select(n => back * (i.At.TransformPoint(i.Mesh.bounds.center + Vector3.Scale(i.Mesh.bounds.extents, new Vector3(n % 2 * 2 - 1, n / 2 % 2 * 2 - 1, n / 4 * 2 - 1))) - eye)).ToArray();
        return c.Any(p => p.z > 0f) && c.Any(p => p.x < side * p.z) && c.Any(p => -p.x < side * p.z) && c.Any(p => p.y < up * p.z) && c.Any(p => -p.y < up * p.z);
    }

    // A lamp that shines all around draws its shadows in six pictures.
    static IEnumerable<(Quaternion back, float half)> Sides(RoomPlan.Lamp l) => l.Wide > 0f
        ? new[] { (Quaternion.Inverse(Quaternion.LookRotation(l.To - l.At)), Mathf.Tan(l.Wide / 2f * Mathf.Deg2Rad)) }
        : new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down }.Select(w => (Quaternion.Inverse(Quaternion.LookRotation(w, Mathf.Abs(w.y) > 0.5f ? Vector3.forward : Vector3.up)), 1f));

    // From the middle and from every door, eight ways round: what lies within the picture, nothing hidden by what stands before it.
    static void Count(RoomPlan plan, List<Item> items)
    {
        var eyes = plan.Ports.Select(p => { Vector3 at = Vector3.Lerp(p.At, Vector3.zero, 1.6f / p.At.magnitude); at.y = p.At.y + 1.6f; return at; }).Append(new Vector3(0f, 1.6f, 0f));
        long most = 0, sum = 0; int views = 0;
        string who = "";
        foreach (Vector3 eye in eyes)
            for (int k = 0; k < 8; k++)
            {
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, k * 45f, 0f));
                const float up = 0.5774f, side = up * 16f / 9f;
                var seen = items.Where(i => Seen(i, eye, back, up, side)).ToArray();
                long all = seen.Sum(i => (long)At(i.Mesh, Level(i, eye)));
                views++; sum += all;
                if (all <= most) continue;
                most = all;
                who = string.Join(", ", seen.GroupBy(i => i.File + "/" + i.At.name).Select(g => (g.Key, n: g.Count(), t: g.Sum(i => At(i.Mesh, Level(i, eye))))).OrderByDescending(g => g.t).Take(14).Select(g => $"{g.Key} x{g.n} {g.t / 1000f:0.0}k"));
            }
        long shadow = plan.Lamps.Where(l => l.HasShadow).Sum(l => Sides(l).Sum(side => items.Where(i => i.IsShadow && (i.Middle - l.At).magnitude < l.Range + i.Size / 2f && Seen(i, l.At, side.back, side.half, side.half)).Sum(i => (long)At(i.Mesh, 4))));
        Console.WriteLine($"{plan.Name}: shell {items.Where(i => i.File == plan.Name).Sum(i => At(i.Mesh, 0)) / 1000f:0.0}k, all {items.Sum(i => (long)At(i.Mesh, 0)) / 1000f:0.0}k, view average {sum / views / 1000f:0.0}k, worst {most / 1000f:0.0}k, shadows {shadow / 1000f:0.0}k ({plan.Lamps.Count(l => l.HasShadow)} lamps), {items.Count} parts\n   worst view: {who}");
    }
}

static partial class Look
{
    const int Wide = 1100, High = 620;

    public static void Room(string file, List<Rooms.Item> items, Vector3 eye, Vector3 to, float view)
    {
        corners = new List<Corner>();
        foreach (Rooms.Item item in items)
        {
            Mesh m = item.Mesh;
            Quaternion turn = item.At.rotation;
            var own = new Corner[m.points.Length];
            for (int i = 0; i < own.Length; i++) own[i] = new Corner { At = Point(item.At, m.points[i]), Normal = turn * m.normals[i], Rest = m.points[i], RestNormal = m.normals[i], Tint = m.colors[i], Surface = m.surfaces[i], Second = m.seconds[i] };
            IEnumerable<int> shown = m.triangles;
            if (m.lods != null) { MeshLodRange one = m.lods[Rooms.Level(item, eye)]; shown = shown.Skip((int)one.indexStart).Take((int)one.indexCount); }
            foreach (int i in shown) corners.Add(own[i]);
        }
        float middle = (corners.Min(c => c.At.x) + corners.Max(c => c.At.x)) / 2f;
        (Vector3 x, Vector3 y, Vector3 z) = Frame(to - eye);
        var mood = new Mood { Sky = V(0.3f, 0.3f, 0.3f), Ground = V(0.15f, 0.15f, 0.15f), Back = V(1f, 0f, 1f), Lamps = new[] { (eye + x * 0.9f + y * 0.6f - V(middle, 0f, 0f), V(1f, 0.95f, 0.85f) * (3f + 2f * (to - eye).sqrMagnitude)) } };
        byte[] now = Draw(eye, to, view, Wide, High, mood);
        string before = file + ".raw";
        if (Environment.GetEnvironmentVariable("BEFORE") == "1") { File.WriteAllBytes(before, now); Sheet(file + " before.png", 1, Wide, High, new[] { now }); return; }
        if (!File.Exists(before)) { Sheet(file + ".png", 1, Wide, High, new[] { now }); return; }
        byte[] was = File.ReadAllBytes(before), off = new byte[now.Length];
        for (int i = 0; i < off.Length; i++) off[i] = (byte)Math.Min(255, 3 * Math.Abs(now[i] - was[i]));
        Console.WriteLine($"{Path.GetFileName(file)}: {off.Count(o => o > 60) * 100f / off.Length:0.0}% of the picture differs");
        Sheet(file + ".png", 1, Wide, High, new[] { was, now, off });
    }
}
namespace UnityEditor { public class MenuItem : Attribute { public MenuItem(string s) { } } }
