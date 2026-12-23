using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Makes rooms without the editor, counts triangles, looks for faces that lie in each other and draws pictures with the stones that Clay.shader draws.
// Look.dll [flat] folder/ [room ...]
static class Look
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);


    static readonly Dictionary<string, GameObject> Made = new Dictionary<string, GameObject>();
    static Quaternion Yaw(float a) => Quaternion.Euler(0f, a, 0f);
    static Transform Put(Transform root, string name, Vector3 at, Quaternion turn)
    {
        Transform t = UnityEngine.Object.Instantiate(Made[name]).transform;
        t.SetParent(root, false);
        (t.localPosition, t.localRotation) = (at, turn);
        return t;
    }

    static MeshFilter[] Fill(GameObject shell, GameObject[] things, RoomPlan plan)
    {
        foreach (GameObject thing in things) Made[thing.name] = thing;
        foreach (RoomPlan.Spot spot in plan.Things) if (Made.ContainsKey(spot.Name)) Put(shell.transform, spot.Name, spot.At, Yaw(spot.Turn)); else Console.WriteLine("without " + spot.Name);
        return null;
    }

    static int Count(string name) => Made[name].GetComponentsInChildren<MeshFilter>().Sum(p => p.sharedMesh.triangles.Length / 3);

    static void Main(string[] args)
    {
        string to = args[0];
        Directory.CreateDirectory(to);
        RoomProps.Build();
        RoomThings.Build();
        foreach (string n in new[] { RoomThings.RedBook, RoomThings.Needle, RoomThings.Guest, RoomThings.Shadow, RoomProps.Paper })
        {
            Made[n] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{n}.prefab");
            Console.WriteLine($"{n}: {Count(n)}");
        }
        void Paper(Transform root, Vector3 at, Quaternion turn, float w, float h) => Put(root, RoomProps.Paper, at, turn).localScale = V(w, h, 1f);
        void Shoot(Transform root, string name, params (Vector3 a, Vector3 b)[] shots)
        {
            MeshFilter[] parts = root.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < shots.Length; i++) Draw(parts, shots[i].a, shots[i].b, $"{to}/{name}{i}.png");
        }

        Transform lib = Library.Build().transform;
        Fill(lib.gameObject, Library.Things(), Library.Plan);
        for (int i = 0; i < 18; i++)
        {
            int wall = 2 + i / 3, shelf = i % 3;
            Quaternion way = Yaw(wall * 45f);
            Put(lib, RoomThings.RedBook, way * V(((shelf + wall + 2) % 3 - 1) * 1.2f, 4.7f + 0.16f + (1 + shelf * 2) * 0.44f, 8.01f), way * Yaw(180f));
        }
        Put(lib, RoomThings.Needle, V(0f, 2.6f, 0f), Yaw(135f));
        Paper(lib, Yaw(180f) * V(-0.6f, 6.32f, 8.02f), Yaw(180f), 0.34f, 0.42f);
        Paper(lib, Yaw(90f) * V(1.8f, 6.2f, 8.02f), Yaw(90f), 0.34f, 0.36f);
        Shoot(lib, "library", (Yaw(135f) * V(0f, 6.1f, 6.7f), Yaw(135f) * V(0f, 2.6f, 0f)), (Yaw(135f) * V(0.3f, 6.3f, 6.5f), Yaw(135f) * V(0f, 6.1f, 8f)), (Yaw(180f) * V(0f, 6.3f, 6.5f), Yaw(180f) * V(-0.3f, 6.2f, 8f)), (Yaw(315f) * V(0f, 6.3f, 6.5f), Yaw(315f) * V(0f, 5.8f, 8f)), (Yaw(270f) * V(0f, 6.46f, 6.7f), V(0f, 2.6f, 0f)));

        Transform clock = ClockRoom.Build().transform;
        ClockRoom.SmallClock[] all = ClockRoom.SmallClocks;
        var low = Enumerable.Range(1, all.Length - 1).Where(i => all[i].At.y > 1.2f && all[i].At.y < 2.15f).ToArray();
        Console.WriteLine($"small clocks {low.Length} of {all.Length}: " + string.Join(" ", low.Select(i => $"{all[i].Turn - 180f:0}/{all[i].At.y:0.0}")));
        Put(clock, RoomThings.Shadow, V(0.35f, 5.3f, 7.15f), Quaternion.identity);
        Paper(clock, Yaw(-9f) * V(0f, 1.45f, 6.85f), Yaw(-9f), 0.34f, 0.34f);
        Paper(clock, Yaw(9f) * V(0f, 4.8f, 6.85f), Yaw(9f), 0.3f, 0.36f);
        Shoot(clock, "clock", (V(0f, 1.65f, -4f), V(0f, 7f, 7f)), (Yaw(-15f) * V(0.3f, 1.65f, 5f), Yaw(-15f) * V(0.3f, 1.4f, 7f)), (Yaw(4f) * V(0f, 4.7f, 6.1f), Yaw(9f) * V(0f, 4.5f, 6.9f)), (V(0f, 1.65f, 0f), V(5f, 1.6f, -4f)));

        Transform hall = PortraitGallery.Build().transform;
        Fill(hall.gameObject, PortraitGallery.Things(), PortraitGallery.Plan);
        Paper(hall, V(3.42f, 1.3f, -3.2f), Yaw(90f), 0.3f, 0.36f);
        foreach (Transform s in hall.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Portrait gallery supper")).ToArray()) Put(s, RoomThings.Guest, V(0.48f, 0f, 0.052f), Quaternion.identity);
        Console.WriteLine("portraits within reach: " + PortraitGallery.Plan.Things.Count(t => t.Name.StartsWith("Portrait gallery sitter") && t.At.y < 2.3f && t.Name != "Portrait gallery sitter 3"));
        Shoot(hall, "gallery", (V(0.5f, 1.65f, -1.9f), V(3.5f, 1.5f, -3f)), (V(0f, 3.5f, -8f), V(0f, 5.05f, -11.5f)), (V(0.4f, 1.65f, -8.7f), V(0.9f, 0f, -10f)));
    }

    static float Frac(float v) => v - MathF.Floor(v);
    static float Step(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Mix(float a, float b, float t) => a + (b - a) * t;
    static Vector3 Mix(Vector3 a, Vector3 b, float t) => a + (b - a) * t;

    static float Hash(float x, float y, float z)
    {
        (x, y, z) = (Frac(x * 0.3183099f + 0.1f) * 17f, Frac(y * 0.3183099f + 0.1f) * 17f, Frac(z * 0.3183099f + 0.1f) * 17f);
        return Frac(x * y * z * (x + y + z));
    }

    static float Noise(Vector3 p)
    {
        float x = MathF.Floor(p.x), y = MathF.Floor(p.y), z = MathF.Floor(p.z), a = p.x - x, b = p.y - y, c = p.z - z;
        (a, b, c) = (a * a * (3f - 2f * a), b * b * (3f - 2f * b), c * c * (3f - 2f * c));
        return Mix(Mix(Mix(Hash(x, y, z), Hash(x + 1, y, z), a), Mix(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), a), b), Mix(Mix(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), a), Mix(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), a), b), c);
    }

    static float Course(float row) => row + 0.28f * (Hash(row, 3f, 1f) - 0.5f);
    static float Start(float column, float row) => column + 0.34f * (Hash(column, row, 9f) - 0.5f);

    static (Vector3 albedo, float height) Wall(Vector3 albedo, Vector3 p, Vector3 normal, Vector3 mortar, float scale)
    {
        bool isTop = MathF.Abs(normal.y) > 0.85f;
        float turn = MathF.Round(MathF.Atan2(normal.x, normal.z) * 1.2732395f) * 0.7853982f;
        float qx = (isTop ? p.x : p.x * MathF.Cos(turn) - p.z * MathF.Sin(turn)) * scale, qy = (isTop ? p.z : p.y) * scale * 2f;
        float rain = Noise(V(p.x * 0.5f, p.y * 0.16f, p.z * 0.5f)), row = MathF.Floor(qy);
        row += qy < Course(row) ? -1f : qy >= Course(row + 1f) ? 1f : 0f;
        qx += 0.5f * (MathF.Abs(row) % 2f) + 0.3f * Hash(row, 2f, 7f);
        float column = MathF.Floor(qx);
        column += qx < Start(column, row) ? -1f : qx >= Start(column + 1f, row) ? 1f : 0f;
        float x0 = Start(column, row), x1 = Start(column + 1f, row), y0 = Course(row), y1 = Course(row + 1f), fx = (qx - x0) / (x1 - x0), fy = (qy - y0) / (y1 - y0);
        float ax = qx - x0, bx = x1 - qx, ay = (qy - y0) * 0.5f, by = (y1 - qy) * 0.5f, own = Hash(column, row, 5f), rough = Noise(p * 11f), old = 1f - Step(0.36f, 0.64f, rain);
        float Bitten(float sum, float k) => sum - 0.015f - 0.1f * MathF.Pow(Frac(own * k), 4f);
        float edge = MathF.Min(MathF.Min(MathF.Min(ax, bx), MathF.Min(ay, by)), 0.7f * MathF.Min(MathF.Min(Bitten(ax + ay, 11.3f), Bitten(bx + ay, 17.9f)), MathF.Min(Bitten(ax + by, 23.1f), Bitten(bx + by, 41.7f))));
        if (Frac(own * 91.7f) < 0.03f + 0.07f * old) edge = MathF.Min(edge, 0.006f + 0.8f * MathF.Abs(fx - 0.35f - 0.3f * Frac(own * 13.1f) + (fy - 0.5f) * 0.35f - (rough - 0.5f) * 0.07f));
        if (Hash(MathF.Floor(column * 0.5f), MathF.Floor(row / 3f), 4f) > 0.98f)
        {
            float gx = fx * 3f, gy = fy * 3f;
            gx += 0.5f * (MathF.Floor(gy) % 2f);
            own = Frac(own * 7f + Hash(MathF.Floor(gx), MathF.Floor(gy), column));
            (gx, gy) = (Frac(gx), Frac(gy));
            edge = MathF.Min(edge, 0.34f * MathF.Min(MathF.Min(gx, 1f - gx), 0.6f * MathF.Min(gy, 1f - gy)) + 0.004f);
            albedo = Mix(albedo, V(1.75f, 0.8f, 0.52f) * ((albedo.x + albedo.y + albedo.z) / 3f), 0.62f);
        }
        edge += (rough - 0.5f) * Mix(0.012f, 0.034f, old);
        float open = Mix(0.002f, 0.016f, old) * (0.5f + Frac(own * 3.7f)), inside = Step(open, open + Mix(0.022f, 0.05f, old), edge);
        float lean = ((fx - 0.5f) * (own - 0.5f) + (fy - 0.5f) * (Frac(own * 7.3f) - 0.5f)) * 0.5f;
        float relief = Mix(Mix(0.55f, 0f, old), 0.74f + 0.26f * own + lean, inside) + rough * 0.13f;
        mortar = Mix(Mix(mortar, albedo, 0.6f), mortar * 0.55f, old);
        albedo = Mix(mortar, albedo * Mix(0.7f, 1.25f, own), inside) * Mix(0.68f, 1.12f, rain);
        if (p.y < 3.2f) albedo = Mix(albedo, V(0.045f, 0.06f, 0.018f), 0.65f * Mathf.Clamp01((3.2f - p.y) * 0.3f) * Step(0.42f, 0.7f, Noise(p * 0.8f)));
        return (albedo, relief * 0.045f);
    }

    static (Vector3 albedo, float height) Surface(Vector3 albedo, Vector4 second, float scale, Vector3 p, Vector3 normal)
    {
        var other = V(second.x, second.y, second.z);
        if ((int)MathF.Round(second.w) == (int)Pattern.Masonry) return Wall(albedo, p, normal, other, scale);
        if ((int)MathF.Round(second.w) == (int)Pattern.Metal)
        {
            float large = Noise(p * (scale * 3.5f)), small = Noise(p * (scale * 14f));
            return (Mix(albedo, other, 0.75f * Step(0.42f, 0.72f, large * 0.68f + small * 0.32f)), large * 0.0015f / scale);
        }
        return (albedo, 0f);
    }

    // ---- Pictures

    static void Draw(MeshFilter[] parts, Vector3 from, Vector3 to, string file)
    {
        const int wide = 1280, high = 720;
        const float near = 0.05f;
        var depth = new float[wide * high];
        var hit = new (Mesh mesh, int triangle, float u, float v)[wide * high];
        Array.Fill(depth, float.PositiveInfinity);
        Vector3 ahead = (to - from).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
        float scale = high / 2f / MathF.Tan(68f * Mathf.Deg2Rad / 2f);
        var into = new Dictionary<Mesh, Transform>();
        foreach (MeshFilter part in parts)
        {
            Mesh m = part.sharedMesh;
            into[m] = part.transform;
            var seen = new Vector3[m.points.Length];
            Parallel.For(0, seen.Length, i => { Vector3 d = part.transform.TransformPoint(m.points[i]) - from; seen[i] = V(Vector3.Dot(d, right), Vector3.Dot(d, up), Vector3.Dot(d, ahead)); });
            for (int i = 0; i < m.triangles.Length; i += 3)
            {
                Vector3 a = seen[m.triangles[i]], b = seen[m.triangles[i + 1]], c = seen[m.triangles[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) >= 0f) continue;
                Vector3[] corner = { a, b, c }, share = { V(1, 0, 0), V(0, 1, 0), V(0, 0, 1) };
                var poly = new List<(Vector3 p, Vector3 w)>();
                for (int k = 0; k < 3; k++)
                {
                    Vector3 q = corner[k], r = corner[(k + 1) % 3];
                    if (q.z >= near) poly.Add((q, share[k]));
                    if (q.z >= near != r.z >= near) { float t = (near - q.z) / (r.z - q.z); poly.Add((Vector3.Lerp(q, r, t), Vector3.Lerp(share[k], share[(k + 1) % 3], t))); }
                }
                for (int k = 1; k + 1 < poly.Count; k++) Fill(m, i, poly[0], poly[k], poly[k + 1]);
            }
        }
        void Fill(Mesh m, int triangle, (Vector3 p, Vector3 w) a, (Vector3 p, Vector3 w) b, (Vector3 p, Vector3 w) c)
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
                    float z = 1f / (w / a.p.z + u / b.p.z + v / c.p.z);
                    int i = y * wide + x;
                    if (z >= depth[i]) continue;
                    depth[i] = z;
                    Vector3 share = (a.w * (w / a.p.z) + b.w * (u / b.p.z) + c.w * (v / c.p.z)) * z;
                    hit[i] = (m, triangle, share.y, share.z);
                }
        }
        var picture = new Vector3[wide * high];
        // A warm lamp ahead to the left, a cold one behind to the right, and a little from everywhere.
        Vector3 warm = from + ahead * 2.6f - right * 1.6f + Vector3.up * 0.9f, cold = from + right * 1.4f - ahead * 0.5f + Vector3.up * 1.1f;
        Parallel.For(0, high, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x;
                (Mesh m, int t, float u, float v) = hit[i];
                if (m == null) continue;
                int a = m.triangles[t], b = m.triangles[t + 1], c = m.triangles[t + 2];
                float w = 1f - u - v;
                Vector3 p = m.points[a] * w + m.points[b] * u + m.points[c] * v, n = (m.normals[a] * w + m.normals[b] * u + m.normals[c] * v).normalized;
                Color k = new Color(m.colors[a].r * w + m.colors[b].r * u + m.colors[c].r * v, m.colors[a].g * w + m.colors[b].g * u + m.colors[c].g * v, m.colors[a].b * w + m.colors[b].b * u + m.colors[c].b * v);
                Vector4 surface = m.surfaces[a], second = m.seconds[a];
                (Vector3 albedo, float height) = Surface(V(k.r, k.g, k.b), second, surface.w, p, n);
                // The slope of the height, over one pixel as the graphics card does it.
                float step = MathF.Max(depth[i] / scale, 0.0008f);
                Vector3 side = Vector3.Cross(n, MathF.Abs(n.y) > 0.9f ? V(1, 0, 0) : V(0, 1, 0)).normalized, rise = Vector3.Cross(side, n);
                float dx = (Surface(V(0, 0, 0), second, surface.w, p + side * step, n).height - height) / step, dy = (Surface(V(0, 0, 0), second, surface.w, p + rise * step, n).height - height) / step;
                Vector3 bent = (n - side * Mathf.Clamp(dx, -1f, 1f) - rise * Mathf.Clamp(dy, -1f, 1f)).normalized;
                Transform joint = into[m];
                Vector3 at = joint.TransformPoint(p), facing = joint.rotation * bent;
                // What lies in front all around takes light away.
                float open = 0f;
                float reach = 0.16f / depth[i] * scale;
                for (int q = 0; q < 16; q++)
                {
                    float angle = q * 2.4f + Hash(x, y, 1f) * 6f, far = reach * MathF.Sqrt((q + 0.5f) / 16f);
                    int sx = (int)(x + MathF.Cos(angle) * far), sy = (int)(y + MathF.Sin(angle) * far);
                    if (sx < 0 || sy < 0 || sx >= wide || sy >= high) { open += 1f; continue; }
                    float z = depth[sy * wide + sx];
                    Vector3 other = from + (ahead + right * ((sx + 0.5f - wide / 2f) / scale) + up * ((high / 2f - sy - 0.5f) / scale)) * z - at;
                    open += 1f - MathF.Max(0f, Vector3.Dot(other.normalized, joint.rotation * n) - 0.12f) * (other.magnitude < 0.35f ? 1.6f : 0f);
                }
                open = Mathf.Clamp01(open / 16f);
                Vector3 light = V(0.34f, 0.34f, 0.4f) * ((0.8f + 0.3f * facing.y) * open * open);
                foreach ((Vector3 lamp, Vector3 color) in new[] { (warm, V(3.2f, 2f, 1.05f)), (cold, V(0.75f, 0.85f, 1.1f)) })
                {
                    Vector3 way = lamp - at;
                    light += color * (MathF.Max(0f, Vector3.Dot(facing, way.normalized)) / (way.sqrMagnitude * 0.6f + 0.7f) * (0.4f + 0.6f * open));
                }
                light += Vector3.one * surface.z;
                picture[i] = V(albedo.x * light.x, albedo.y * light.y, albedo.z * light.z) * 3f;
            }
        });
        Save(picture, wide, high, file);
    }

    static void Save(Vector3[] picture, int wide, int high, string file)
    {
        using var raw = new MemoryStream();
        using (var zip = new ZLibStream(raw, CompressionLevel.Fastest, true))
            for (int y = 0; y < high; y++)
            {
                zip.WriteByte(0);
                for (int x = 0; x < wide; x++)
                {
                    Vector3 c = picture[y * wide + x];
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
