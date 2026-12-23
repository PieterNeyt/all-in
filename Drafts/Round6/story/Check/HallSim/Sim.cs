using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static partial class HallScene
{
    static void Shut(BoxCollider door, string answer) { }
    public static Transform Whole()
    {
        var root = new GameObject("Hall").transform;
        Collide(root, Furnish(root, false));
        return root;
    }
}

static class Sim
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static int wrong;
    static bool args1;
    static void Wrong(string what) { wrong++; Console.WriteLine("WRONG  " + what); }

    static void Main(string[] args)
    {
        Hall.Build(); HallFurniture.All(); HallDecay.All(); Cloakroom.All(); GreatClock.Build();
        // In the film only these exist.
        foreach (string name in AssetDatabase.Made.Keys.ToArray()) AssetDatabase.Made[name + " film"] = AssetDatabase.Made[name];
        HallScene.Furnish(new GameObject("Film").transform, true);
        PortraitGallery.Things(); Shared.ArmourAxe(); Shared.ArmourHalberd(); Shared.ArmourSword();
        Transform root = HallScene.Whole();
        args1 = args.Contains("all");
        Things(root);
        Carpets(root);
        Walk(root);
        if (args.Contains("flat")) Flat(root);
        string to = args.FirstOrDefault(a => a.Contains('/'));
        if (to != null) Pictures(root, to);
        Console.WriteLine(wrong == 0 ? "All ways are free." : wrong + " things wrong.");
    }

    static Bounds Around(Transform item) => item.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });

    static void Things(Transform root)
    {
        int triangles = root.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3);
        Console.WriteLine($"{triangles} triangles, {root.GetComponentsInChildren<MeshFilter>().Length} parts, {root.GetComponentsInChildren<Light>().Length} lights");
        foreach (var g in root.children.Where(t => t.GetComponentsInChildren<MeshFilter>().Length > 0).GroupBy(t => t.name).OrderByDescending(g => g.Sum(t => t.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3))).Take(40)) Console.WriteLine($"  {g.Count()} {g.Key} {g.Sum(t => t.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3))}");
        // Two things in each other, by their boxes, as far as they stand on a floor.
        var solid = root.children.Where(t => t.GetComponent<BoxCollider>() != null).ToArray();
        for (int i = 0; i < solid.Length; i++)
            for (int k = i + 1; k < solid.Length; k++)
                if (InEachOther(solid[i].GetComponent<BoxCollider>(), solid[k].GetComponent<BoxCollider>())) Wrong($"{solid[i].name} {solid[i].position} stands in {solid[k].name} {solid[k].position}");
        foreach (Transform t in solid) if (new[] { "Tired plant", "Armour axe", "Armour sword", "Armour halberd", "Portrait gallery bench", "Lamp table", "Fireplace", "Luggage trolley", "Cloak stand", "Low table", "Reception desk", "Armchair" }.Contains(t.name)) { Bounds b = Around(t); Console.WriteLine($"{t.name} {b.min} .. {b.max}"); }
    }

    // Nothing of the floor may come through what lies on it, and no carpet lies on another.
    static void Carpets(Transform root)
    {
        Transform hall = root.children.First(t => t.name == "Hall");
        var lying = root.children.Where(t => t.name == "Hall rug").Select(t => (t.name, Around(t), 0.03f)).ToList();
        lying.Add(("Hall carpet", new Bounds(V(0f, 0f, 6.7f), V(3.2f, 0.06f, 11.4f)), 0.0295f));
        for (int i = 0; i < lying.Count; i++)
        {
            (string name, Bounds b, float high) = lying[i];
            for (int k = i + 1; k < lying.Count; k++) { Bounds c = lying[k].Item2; if (b.min.x < c.max.x && b.max.x > c.min.x && b.min.z < c.max.z && b.max.z > c.min.z) Wrong(name + " lies on " + lying[k].Item1); }
            foreach (Transform part in hall.children.Where(t => t.name == "Floor"))
            {
                // Higher than that are the leaves that blew in: they lie on top.
                Vector3[] under = part.GetComponent<MeshFilter>().sharedMesh.points.Where(p => p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y < 0.036f).ToArray();
                float top = under.Max(p => p.y);
                Console.WriteLine($"{name}: floor below it comes to {top:0.0000}, it lies at {high}");
                if (top > high - 0.004f) Wrong("The floor comes through " + name);
            }
        }
        Console.WriteLine("Parts of the hall: " + string.Join(", ", hall.children.Select(t => t.name).Distinct()));
    }

    static IEnumerable<Vector3> In(BoxCollider box)
    {
        for (int x = 0; x <= 8; x++) for (int y = 0; y <= 4; y++) for (int z = 0; z <= 8; z++)
                    yield return box.transform.TransformPoint(box.center + Vector3.Scale(box.size, V(x / 8f - .5f, y / 4f - .5f, z / 8f - .5f) * 0.96f));
    }
    static float Outside(BoxCollider box, Vector3 p)
    {
        Vector3 q = box.transform.InverseTransformPoint(p) - box.center, h = box.size / 2f;
        return V(MathF.Max(0f, MathF.Abs(q.x) - h.x), MathF.Max(0f, MathF.Abs(q.y) - h.y), MathF.Max(0f, MathF.Abs(q.z) - h.z)).magnitude;
    }
    static bool InEachOther(BoxCollider a, BoxCollider b) => In(a).Any(p => Outside(b, p) == 0f) || In(b).Any(p => Outside(a, p) == 0f);

    static float Ground(Vector3 p) => MathF.Abs(p.x) < 4.2f && p.z > 12.5f && p.y > 0.01f ? 5.4f * Mathf.Clamp01((p.z - 12.5f) / 9.5f) : p.y;

    static void Walk(Transform root)
    {
        const float up = 5.4f;
        var ways = new List<(string, float, Vector3[])>
        {
            ("Way in", 0.28f, new[] { V(0f, 0f, 1.1f), V(0f, 0f, 6f), V(0f, 0f, 8f), V(0f, 0f, 11.4f) }),
            ("To dinner", 0.28f, new[] { V(0f, 0f, 11.4f), V(0f, 0.001f, 12.5f), V(0f, up, 22f), V(0f, up, 22.4f), V(-3.2f, up, 24.6f), V(-5.5f, up, 26.4f) }),
            ("To the friends", 0.28f, new[] { V(0f, up, 22.4f), V(5.5f, up, 25f), V(5.5f, up, 28f) }),
            ("Host comes", 0.28f, new[] { V(-1f, up, 23.6f), V(0f, up, 22.4f) }),
            ("Reception", 0.28f, new[] { V(0f, 0f, 1.6f), V(-6.9f, 0f, 5.4f) }),
            ("Behind the desk", 0.24f, new[] { V(-6.9f, 0f, 8f), V(-9.3f, 0f, 7.6f), V(-9.3f, 0f, 5.4f) }),
            ("To the fire", 0.28f, new[] { V(-6.9f, 0f, 11f), V(-7.7f, 0f, 15f), V(-8.9f, 0f, 15f) }),
            ("Sofa", 0.28f, new[] { V(0f, 0f, 1.6f), V(7.2f, 0f, 5.6f), V(8.2f, 0f, 5.6f) }),
            ("Left side door", 0.28f, new[] { V(-6.9f, 0f, 8f), V(-12.4f, 0f, 8f) }),
            ("Right side door", 0.28f, new[] { V(6.9f, 0f, 8f), V(12.4f, 0f, 8f) }),
            ("Spots sofa", 0.28f, new[] { V(-1f, 0f, 5.6f), V(7f, 0f, 6.9f) }),
            ("Spots sofa bro", 0.28f, new[] { V(2.2f, 0f, 4.7f), V(7.9f, 0f, 5.6f) }),
            ("Spots cases", 0.28f, new[] { V(7f, 0f, 6.9f), V(-6.9f, 0f, 2.9f) }),
            ("Spots cases bro", 0.28f, new[] { V(7.9f, 0f, 5.6f), V(-6.6f, 0f, 4.5f) }),
            ("Spots audience", 0.28f, new[] { V(-6.9f, 0f, 2.9f), V(-2f, 0f, 8.8f) }),
            ("Spots audience bro", 0.28f, new[] { V(-6.6f, 0f, 4.5f), V(2.1f, 0f, 8.8f) }),
            ("Hook", 0.28f, new[] { V(6.3f, 0f, 21f), V(1.9f, 0f, 24.2f) }),
        };
        foreach (float x in new[] { -0.6f, 0.6f }) ways.Add(("Hunt", 0.28f, new[] { V(x, 0f, 1.6f), V(0f, 0f, 9f) }));
        foreach (float s in new[] { -1f, 1f }) ways.Add(("Behind you", 0.28f, new[] { V(s, 0f, 1.6f), V(s, 0f, 8f) }));
        Vector3[] points = { V(0f, 0f, 12.2f), V(0f, up, 22.5f), V(-6.9f, 0f, 11f), V(6.9f, 0f, 11f), V(-6.3f, 0f, 21f), V(6.3f, 0f, 21f), V(0f, 0f, 22.5f), V(-6f, up, 24.6f), V(6f, up, 24.6f), V(-9.6f, up, 22.5f), V(9.6f, up, 22.5f), V(-11.7f, up, 18.2f), V(11.7f, up, 18.2f), V(-11.7f, up, 2f), V(11.7f, up, 2f) };
        foreach ((int a, int b) in new[] { (0, 2), (0, 3), (2, 4), (3, 5), (4, 6), (5, 6), (1, 7), (1, 8), (7, 9), (8, 10), (9, 11), (10, 12), (11, 13), (12, 14) }) ways.Add(($"Friends {a}-{b}", 0.24f, new[] { points[a], points[b] }));
        foreach (float s in new[] { -1f, 1f })
        {
            ways.Add(("Run along the gallery", 0.28f, new[] { V(s * 11.7f, up, 18.6f), V(s * 11.7f, up, 1.5f) }));
            ways.Add(("Figure", 0.28f, new[] { V(s * 7.5f, up, 25.3f), V(s * 6f, up, 24.6f) }));
        }
        BoxCollider[] boxes = root.GetComponentsInChildren<BoxCollider>().Where(b => !new[] { "Floor", "Slope", "Below the stairs", "Landing", "Gallery", "Gallery corner", "Sill" }.Contains(b.name)).ToArray();
        // What has no box but does stand there. The carpets, rugs, webs and the house itself may be walked over or under.
        Transform[] loose = root.children.Where(t => t.GetComponent<BoxCollider>() == null && t.GetComponentsInChildren<Renderer>().Length > 0 && t.name != "Hall" && t.name != "Hall rug" && !t.name.StartsWith("Cobweb")).ToArray();
        Bounds[] rooms = loose.Select(Around).ToArray();
        var told = new HashSet<string>();
        // These stood there before, and the friends walk around them.
        void Say(string what) { if (what.StartsWith("Friends") && (what.Contains("Pillar") || what.Contains("Shoe row") || what.Contains("Dust sheet"))) Console.WriteLine("as before  " + what); else Wrong(what); }
        foreach ((string name, float half, Vector3[] way) in ways)
            for (int i = 0; i < way.Length - 1; i++)
            {
                int steps = (int)(Vector3.Distance(way[i], way[i + 1]) / 0.05f) + 1;
                for (int k = 0; k <= steps; k++)
                {
                    Vector3 p = Vector3.Lerp(way[i], way[i + 1], k / (float)steps);
                    foreach (float high in new[] { 0.35f, 0.65f, 1f, 1.4f, 1.6f })
                    {
                        Vector3 at = p + Vector3.up * high;
                        foreach (BoxCollider box in boxes) if (Outside(box, at) < half && told.Add(name + box.name)) Say($"{name}: {box.name} at {p}");
                        for (int n = 0; n < loose.Length; n++)
                        {
                            Vector3 q = at - rooms[n].center, h = rooms[n].extents;
                            if (MathF.Abs(q.x) < h.x + half && MathF.Abs(q.y) < h.y && MathF.Abs(q.z) < h.z + half && told.Add(name + loose[n].name)) Say($"{name}: {loose[n].name} at {p}");
                        }
                    }
                }
            }
        Console.WriteLine($"{ways.Count} ways walked against {boxes.Length} boxes and {loose.Length} loose things");
    }

    // Two large faces that look the same way and lie less than two millimetres apart flicker through each other.
    static void Flat(Transform root)
    {
        var faces = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float d, string of, Color paint)>();
        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>())
        {
            Mesh m = part.sharedMesh;
            Vector3[] p = m.points.Select(part.transform.TransformPoint).ToArray();
            for (int i = 0; i < m.triangles.Length; i += 3)
            {
                Vector3 a = p[m.triangles[i]], b = p[m.triangles[i + 1]], c = p[m.triangles[i + 2]], n = Vector3.Cross(b - a, c - a);
                if (n.magnitude / 2f < 0.0004f) continue;
                n = n.normalized;
                faces.Add((a, b, c, n, Vector3.Dot(n, a), part.transform.parent.name + "/" + part.name, m.colors[m.triangles[i]]));
            }
        }
        const float cell = 0.4f;
        var cells = new Dictionary<(int, int, int), List<int>>();
        for (int i = 0; i < faces.Count; i++)
        {
            var f = faces[i];
            Vector3 lo = Vector3.Min(f.a, Vector3.Min(f.b, f.c)), hi = Vector3.Max(f.a, Vector3.Max(f.b, f.c));
            for (int x = (int)MathF.Floor(lo.x / cell); x <= (int)MathF.Floor(hi.x / cell); x++) for (int y = (int)MathF.Floor(lo.y / cell); y <= (int)MathF.Floor(hi.y / cell); y++) for (int z = (int)MathF.Floor(lo.z / cell); z <= (int)MathF.Floor(hi.z / cell); z++)
                    { if (!cells.TryGetValue((x, y, z), out var l)) cells[(x, y, z)] = l = new List<int>(); l.Add(i); }
        }
        var found = new Dictionary<string, (int n, float area, Vector3 at)>();
        var done = new HashSet<(int, int)>();
        foreach (var list in cells.Values)
            for (int i = 0; i < list.Count; i++)
                for (int k = i + 1; k < list.Count; k++)
                {
                    var f = faces[list[i]]; var g = faces[list[k]];
                    if (Vector3.Dot(f.n, g.n) < 0.9995f || f.paint == g.paint) continue;
                    // Nobody sees the underside of what stands on the floor.
                    if (f.n.y < -0.99f) continue;
                    Vector3 mid = (g.a + g.b + g.c) / 3f;
                    if (MathF.Abs(Vector3.Dot(f.n, mid) - f.d) > 0.0015f || MathF.Abs(Vector3.Dot(f.n, g.a) - f.d) > 0.002f || MathF.Abs(Vector3.Dot(f.n, g.b) - f.d) > 0.002f) continue;
                    float area = Shared2(f.a, f.b, f.c, g.a, g.b, g.c, f.n);
                    if (area < 0.0004f || !done.Add((list[i], list[k]))) continue;
                    if (args1) Console.WriteLine($"  {f.of} {f.n} {f.a} {f.b} {f.c} / {g.of} {g.a} {g.b} {g.c} d {Vector3.Dot(f.n, g.a) - f.d:0.00000}");
                    string key = f.of + " | " + g.of + $" | {MathF.Round(mid.x / 2f) * 2f},{MathF.Round(mid.y / 2f) * 2f},{MathF.Round(mid.z / 2f) * 2f}";
                    found.TryGetValue(key, out var old);
                    found[key] = (old.n + 1, old.area + area, mid);
                }
        foreach (var f in found.OrderByDescending(f => f.Value.area).Take(45)) Console.WriteLine($"flat {f.Value.area:0.0000} m2 {f.Value.n}x {f.Key} e.g. {f.Value.at}");
    }

    // The area that two triangles in one plane have in common.
    static float Shared2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f, Vector3 n)
    {
        var poly = new List<Vector3> { a, b, c };
        Vector3[] by = { d, e, f };
        for (int i = 0; i < 3 && poly.Count > 0; i++)
        {
            Vector3 p = by[i], inward = Vector3.Cross(n, by[(i + 1) % 3] - p);
            var next = new List<Vector3>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector3 q = poly[k], r = poly[(k + 1) % poly.Count];
                float x = Vector3.Dot(q - p, inward), y = Vector3.Dot(r - p, inward);
                if (x >= 0f) next.Add(q);
                if (x * y < 0f) next.Add(Vector3.Lerp(q, r, x / (x - y)));
            }
            poly = next;
        }
        Vector3 sum = Vector3.zero;
        for (int i = 1; i + 1 < poly.Count; i++) sum += Vector3.Cross(poly[i] - poly[0], poly[i + 1] - poly[0]);
        return sum.magnitude / 2f;
    }

    static void Pictures(Transform root, string folder)
    {
        Directory.CreateDirectory(folder);
        void Shot(string name, Vector3 from, Vector3 to, float view = 62f) { Draw(root, from, to, view, 1280, 720, $"{folder}/{name}.png"); Console.WriteLine(name); }
        Shot("door", V(0f, 1.65f, 1.1f), V(0f, 2.6f, 12f), 70f);
        Shot("west", V(-2f, 1.65f, 2f), V(-10f, 1.2f, 7f), 70f);
        Shot("fire", V(-5.5f, 1.65f, 12f), V(-11f, 0.8f, 15.2f));
        Shot("east", V(2f, 1.65f, 1.6f), V(9.5f, 1f, 4.6f), 70f);
        Shot("post", V(3f, 1.6f, 9.4f), V(5.1f, 1f, 12.2f), 50f);
        Shot("gallery", V(11.7f, 7f, 18.4f), V(12.1f, 6.6f, 5f), 70f);
        Shot("landing", V(0.5f, 7f, 21f), V(-2f, 6.6f, 27f), 75f);
        Shot("window", V(10.9f, 7f, 10f), V(13f, 7.2f, 7.75f), 70f);
        Shot("up", V(-1f, 1.65f, 3f), V(11f, 7f, 12f), 70f);
    }

    static void Draw(Transform root, Vector3 from, Vector3 to, float view, int wide, int high, string file)
    {
        const float near = 0.05f;
        var depth = new float[wide * high];
        var picture = new Vector3[wide * high];
        Array.Fill(depth, float.PositiveInfinity);
        Vector3 ahead = (to - from).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
        float scale = high / 2f / MathF.Tan(view * Mathf.Deg2Rad / 2f);
        var lamps = root.GetComponentsInChildren<Light>().Where(l => l.type == LightType.Point).ToArray();
        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>())
        {
            Mesh m = part.sharedMesh;
            Quaternion turn = part.transform.rotation;
            var at = new Vector3[m.points.Length]; var seen = new Vector3[m.points.Length]; var lit = new Vector3[m.points.Length];
            System.Threading.Tasks.Parallel.For(0, at.Length, i =>
            {
                Vector3 p = at[i] = part.transform.TransformPoint(m.points[i]), n = turn * m.normals[i], light = V(0.09f, 0.09f, 0.11f) * (1.2f + 0.4f * n.y), d = p - from;
                foreach (Light l in lamps)
                {
                    Vector3 w = l.transform.position - p;
                    float r2 = w.sqrMagnitude;
                    if (r2 > l.range * l.range) continue;
                    float fall = 1f - r2 * r2 / MathF.Pow(l.range, 4f), k = l.intensity * fall * fall * MathF.Max(0f, Vector3.Dot(n, w.normalized) * 0.85f + 0.15f) / (r2 + 0.3f) * 0.32f;
                    light += V(l.color.r, l.color.g * l.color.g, l.color.b * l.color.b) * k;
                }
                Color c = m.colors[i];
                float glow = m.surfaces[i].z;
                lit[i] = V(c.r * (light.x + glow), c.g * (light.y + glow), c.b * (light.z + glow));
                seen[i] = V(Vector3.Dot(d, right), Vector3.Dot(d, up), Vector3.Dot(d, ahead));
            });
            for (int i = 0; i < m.triangles.Length; i += 3)
            {
                int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
                if (Vector3.Dot(Vector3.Cross(at[b] - at[a], at[c] - at[a]), at[a] - from) >= 0f) continue;
                var poly = new List<(Vector3 p, Vector3 c)>();
                int[] corner = { a, b, c };
                for (int k = 0; k < 3; k++)
                {
                    int q = corner[k], r = corner[(k + 1) % 3];
                    if (seen[q].z >= near) poly.Add((seen[q], lit[q]));
                    if (seen[q].z >= near != seen[r].z >= near) { float t = (near - seen[q].z) / (seen[r].z - seen[q].z); poly.Add((Vector3.Lerp(seen[q], seen[r], t), Vector3.Lerp(lit[q], lit[r], t))); }
                }
                for (int k = 1; k + 1 < poly.Count; k++) Fill(poly[0], poly[k], poly[k + 1]);
            }
        }
        void Fill((Vector3 p, Vector3 c) a, (Vector3 p, Vector3 c) b, (Vector3 p, Vector3 c) c)
        {
            (float x, float y) S(Vector3 p) => (wide / 2f + p.x / p.z * scale, high / 2f - p.y / p.z * scale);
            var (ax, ay) = S(a.p); var (bx, by) = S(b.p); var (cx, cy) = S(c.p);
            float whole = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
            if (MathF.Abs(whole) < 1e-9f) return;
            int x0 = (int)Mathf.Clamp(MathF.Min(ax, MathF.Min(bx, cx)), 0f, wide - 1f), x1 = (int)Mathf.Clamp(MathF.Max(ax, MathF.Max(bx, cx)) + 1f, 0f, wide - 1f), y0 = (int)Mathf.Clamp(MathF.Min(ay, MathF.Min(by, cy)), 0f, high - 1f), y1 = (int)Mathf.Clamp(MathF.Max(ay, MathF.Max(by, cy)) + 1f, 0f, high - 1f);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, u = ((px - ax) * (cy - ay) - (py - ay) * (cx - ax)) / whole, v = ((bx - ax) * (py - ay) - (by - ay) * (px - ax)) / whole, w = 1f - u - v;
                    if (u < 0f || v < 0f || w < 0f) continue;
                    float iz = w / a.p.z + u / b.p.z + v / c.p.z, z = 1f / iz;
                    int i = y * wide + x;
                    if (z >= depth[i]) continue;
                    depth[i] = z;
                    picture[i] = (a.c * (w / a.p.z) + b.c * (u / b.p.z) + c.c * (v / c.p.z)) * z;
                }
        }
        using var raw = new MemoryStream();
        using (var zip = new ZLibStream(raw, CompressionLevel.Fastest, true))
            for (int y = 0; y < high; y++)
            {
                zip.WriteByte(0);
                for (int x = 0; x < wide; x++)
                {
                    Vector3 c = picture[y * wide + x] * 1.6f;
                    foreach (float k in new[] { c.x, c.y, c.z }) zip.WriteByte((byte)(255f * MathF.Pow(Mathf.Clamp01(k / (0.6f + k) * 1.25f), 1f / 2.2f)));
                }
            }
        using var png = new FileStream(file, FileMode.Create);
        png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string kind, byte[] data)
        {
            byte[] all = System.Text.Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();
            uint crc = 0xffffffff;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1; }
            crc ^= 0xffffffff;
            byte[] Big(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            png.Write(Big((uint)data.Length)); png.Write(all); png.Write(Big(crc));
        }
        Chunk("IHDR", new byte[] { 0, 0, (byte)(wide >> 8), (byte)wide, 0, 0, (byte)(high >> 8), (byte)high, 8, 2, 0, 0, 0 });
        Chunk("IDAT", raw.ToArray());
        Chunk("IEND", new byte[0]);
    }
}
