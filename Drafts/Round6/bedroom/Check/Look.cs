using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEngine;

static class Look
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static void Main(string[] args)
    {
        var root = new GameObject("Room").transform;
        void Put(GameObject made, Vector3 at, float turn)
        {
            made.transform.SetParent(root, false);
            made.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            Console.WriteLine($"{made.name}: {string.Join(", ", made.GetComponentsInChildren<MeshFilter>().Select(f => f.name + " " + f.sharedMesh.triangles.Length / 3))} = {made.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)}");
        }
        Put(Bedroom.Build(), Vector3.zero, 0f);
        var things = Bedroom.Things().ToDictionary(t => t.name);
        foreach (RoomPlan.Spot spot in Bedroom.Plan.Things) if (things.TryGetValue(spot.Name, out GameObject thing)) Put(thing, spot.At, spot.Turn);
        foreach (RoomPlan.Lamp lamp in Bedroom.Plan.Lamps)
        {
            // Without shadows the moon would come through the wall.
            if (lamp.Name == "Moon") continue;
            var light = new GameObject(lamp.Name).AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = lamp.At;
            ColorUtility.TryParseHtmlString(lamp.Color, out light.color);
            (light.range, light.intensity) = (lamp.Range, lamp.Name == "Fill" ? 5f : lamp.Power);
        }
        Walk();
        // Only what faces the lamp stops it, as in the game. A dot is dark, a number is lit: 0 the floor, 9 as high as the pillows.
        {
            Vector3 moon = Bedroom.Plan.Lamps.First(l => l.Name == "Moon").At;
            var walls = root.GetComponentsInChildren<MeshFilter>().Where(f => f.name != "Night" && !f.name.StartsWith("Cobweb")).Select(f =>
            {
                Mesh m = f.sharedMesh;
                return new MeshCollider { sharedMesh = new Mesh { points = m.points.Select(f.transform.TransformPoint).ToArray(), triangles = m.triangles } };
            }).ToArray();
            bool Lit(Vector3 p) => !walls.Any(w => w.Raycast(new Ray(moon, p - moon), out _, (p - moon).magnitude - 0.06f));
            for (float z = 4.4f; z > -4.5f; z -= 0.4f) Console.WriteLine(string.Concat(Enumerable.Range(0, 44).Select(i => V(-5.4f + i * 0.25f, 0f, z)).Select(p => Lit(p + Vector3.up * 1f) ? "9" : Lit(p + Vector3.up * 0.05f) ? "0" : ".")) + $"  z {z:0.0}");
            for (float y = 0.3f; y < 4.2f; y += 0.4f) Console.WriteLine($"left wall y {y:0.0} right wall: " + string.Concat(Enumerable.Range(0, 30).Select(i => Lit(V(5.3f, y, -4.4f + i * 0.3f)) ? "#" : ".")) + "  front: " + string.Concat(Enumerable.Range(0, 34).Select(i => Lit(V(-5.2f + i * 0.31f, y, -4.3f)) ? "#" : ".")));
        }
        if (args.Length == 0) return;
        Directory.CreateDirectory(args[0]);
        void Shot(string name, Vector3 from, Vector3 to, float view = 62f) { if (args.Length < 2 || args.Skip(1).Any(name.Contains)) Draw(root, from, to, view, 1280, 720, $"{args[0]}/{name}.png"); }
        Shot("1 door", V(0.5f, 1.65f, -4.2f), V(-0.6f, 1.4f, 4f), 75f);
        Shot("2 bay", V(-1.3f, 1.65f, 0.2f), V(-4.2f, 1.5f, 3.6f), 70f);
        Shot("3 chair", V(-2f, 1.4f, 2.1f), V(-3.6f, 0.8f, 3f), 55f);
        Shot("4 desk", V(1.9f, 1.7f, 2f), V(3.2f, 1.1f, 4.4f), 65f);
        Shot("5 desk close", V(3f, 1.55f, 3.4f), V(3.1f, 0.85f, 4.3f), 60f);
        Shot("6 tapestry", V(-1.6f, 1.6f, 1.4f), V(-2.5f, 1.9f, 4.5f), 65f);
        Shot("7 caps", V(3f, 1.6f, -2f), V(5.4f, 1.5f, -3.3f), 60f);
        Shot("8 pillow", V(-0.7f, 1.2f, 3.6f), V(-3.6f, 0.9f, 3f), 65f);
        Shot("9 above", V(0f, 5.6f, 0.2f), V(0f, 0f, 1f), 95f);
        Shot("10 up", V(-3.2f, 1.4f, 1.6f), V(-4.6f, 3.9f, 3.7f), 75f);
        Shot("11 table", V(-3.1f, 1.2f, 1.7f), V(-3.5f, 0.55f, 2.2f), 50f);
        Shot("12 stool", V(2.4f, 1.1f, 3.3f), V(1.9f, 0.5f, 4.1f), 45f);
        Shot("13 bound", V(0.5f, 1.3f, 0.3f), V(-3.5f, 1f, 3f), 75f);
    }

    // Everybody of the story against every box, as thick as a player.
    static void Walk()
    {
        float Away(RoomPlan.Box b, Vector3 p)
        {
            Vector3 q = Quaternion.Inverse(Quaternion.Euler(b.Turn.x, b.Turn.y, b.Turn.z)) * (p - b.Middle), h = b.Size / 2f;
            return V(MathF.Max(0f, MathF.Abs(q.x) - h.x), MathF.Max(0f, MathF.Abs(q.y) - h.y), MathF.Max(0f, MathF.Abs(q.z) - h.z)).magnitude;
        }
        var ways = new (string, Vector3[])[]
        {
            ("Host in and out", new[] { V(0.5f, 0f, -4.9f), V(0.5f, 0f, -1f) }), ("Bound", new[] { V(0f, 0f, 0.3f), V(1f, 0f, 0.3f) }), ("Start tied", new[] { V(-1.8f, 0f, 0.4f), V(0.5f, 0f, -1.6f) }), ("Friends", new[] { V(-1.7f, 0f, 0f), V(0.5f, 0f, -2.4f) }), ("Tourist inside", new[] { V(-1.9f, 0f, 0f), V(0.5f, 0f, -2f) }),
            ("Suitcase", new[] { V(-1.85f, 0f, 1.1f), V(0.3f, 0f, 0.9f) }), ("Wardrobe", new[] { V(3.1f, 0f, -2.8f), V(3.2f, 0f, -1.4f), V(0.3f, 0f, 0.36f) }), ("Side doors", new[] { V(-5.4f, 0f, -0.55f), V(5.4f, 0f, -0.55f) }),
            ("Left of the bed", new[] { V(-1.9f, 0f, 1.1f), V(-2.05f, 0f, 2.2f), V(-2.05f, 0f, 3.4f) }), ("Right of the bed", new[] { V(1.9f, 0f, 1f), V(1.95f, 0f, 3.5f) }), ("To the desk", new[] { V(1.9f, 0f, 1f), V(3f, 0f, 2.7f) }), ("Into the bay", new[] { V(-3.2f, 0f, 1f), V(-4.3f, 0f, 1.9f), V(-4.45f, 0f, 3.2f) }), ("Washing", new[] { V(-3.1f, 0f, -1.9f), V(-3.1f, 0f, -3.3f) }),
        };
        foreach ((string name, Vector3[] way) in ways)
        {
            var hit = new HashSet<string>();
            float room = 9f;
            string near = "";
            for (int i = 0; i < way.Length - 1; i++)
                for (int k = 0; k <= 60; k++)
                    foreach (RoomPlan.Box b in Bedroom.Plan.Solid.Where(b => b.Name != "Floor"))
                        foreach (float high in new[] { 0.35f, 0.7f, 1.1f, 1.5f })
                        {
                            float away = Away(b, Vector3.Lerp(way[i], way[i + 1], k / 60f) + Vector3.up * high);
                            if (away < room) (room, near) = (away, b.Name);
                            if (away < 0.28f) hit.Add(b.Name);
                        }
            Console.WriteLine($"{(hit.Count > 0 ? "WRONG " + string.Join(", ", hit) : "free")}  {name}: {room:0.00} m from {near}");
        }
        var all = Bedroom.Plan.Solid;
        foreach (string mine in new[] { "Night chair", "Night table", "Desk", "Stool" })
            foreach (RoomPlan.Box b in all.Where(b => !b.Name.StartsWith(mine) && b.Name != "Floor"))
            {
                RoomPlan.Box a = all.First(x => x.Name == mine);
                for (int i = 0; i < 1331; i++)
                    if (Away(b, a.Middle + Quaternion.Euler(a.Turn.x, a.Turn.y, a.Turn.z) * Vector3.Scale(a.Size, V(i % 11 / 10f - 0.5f, i / 11 % 11 / 10f - 0.5f, i / 121 / 10f - 0.5f) * 0.98f)) == 0f) { Console.WriteLine($"WRONG {mine} stands in {b.Name}"); break; }
            }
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
