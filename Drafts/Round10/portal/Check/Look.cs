using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Draws the rooms as the game does: the lamps of URP, the bounced light of RoomBounce, gloss, exposure and ACES. One ray for every point of the picture.
static class Look
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    class Scene
    {
        public readonly Transform Root = new GameObject("Scene").transform;
        public readonly List<(Vector3 at, Vector3 color, float range, bool hasShadow)> Lamps = new List<(Vector3, Vector3, float, bool)>();
        public RoomPlan Plan;
        public RoomBounce Bounce;
        public RoomRays Rays;
        public readonly List<(Mesh mesh, Transform at)> Parts = new List<(Mesh, Transform)>();

        public void Put(GameObject made, Vector3 at, float turn = 0f)
        {
            GameObject item = UnityEngine.Object.Instantiate(made);
            item.transform.SetParent(Root, false);
            item.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        }

        public void Lamp(string hex, Vector3 at, float range, float power, bool hasShadow = false)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c = c.linear;
            Lamps.Add((at, V(c.r, c.g, c.b) * power, range, hasShadow));
        }

        RoomRays Trace(bool keep)
        {
            var corners = new List<Vector3>(); var colors = new List<Color>(); var glows = new List<float>(); var parts = new List<string>();
            foreach (MeshFilter f in Root.GetComponentsInChildren<MeshFilter>())
            {
                Mesh m = f.sharedMesh;
                Vector3[] p = m.points.Select(f.transform.TransformPoint).ToArray();
                for (int i = 0; i < m.triangles.Length; i += 3)
                {
                    int a = m.triangles[i];
                    foreach (int k in new[] { 0, 1, 2 }) corners.Add(p[m.triangles[i + k]]);
                    colors.Add(m.colors[a] * (1f - 0.5f * m.surfaces[a].y));
                    glows.Add(m.surfaces[a].z);
                    parts.Add(keep ? $"{Parts.Count} {i}" : f.name);
                }
                if (keep) Parts.Add((m, f.transform));
            }
            return new RoomRays(corners, colors, glows, parts);
        }

        // The game bounces only the lamps of the plan, over the room without what is put in later.
        public void Solve()
        {
            Bounds all = Root.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            float low = all.min.y - 0.5f, high = all.max.y + 0.5f;
            Bounce = new RoomBounce(Trace(false), V(0f, (low + high) / 2f, Plan.Size.z / 2f), V(Plan.Size.x, high - low, Plan.Size.z), Lamps.Select(l => (l.at, l.color, l.range)).ToArray());
            Bounce.Solve();
        }

        public void Ready() => Rays = Trace(true);
    }

    static string To;
    static string[] Only;
    static RoomBounce shared;
    static readonly string[] Shut = { "Light served", "Seam", "Light" }, Midnight = { "Light waiting" }, Open = { "Light waiting", "Gap", "Seam", "Under the door", "Feet" };

    static Scene Make(string[] without, float swing, float level)
    {
        var s = new Scene { Plan = Hall.Plan };
        s.Put(hall, Vector3.zero);
        s.Put(UnityEditor.AssetDatabase.Made["Dining doors"], V(13f, 0f, 8f), 90f);
        foreach (string name in new[] { "Armchair", "Sofa", "Cabinet", "Side table", "Portrait 3" })
            if (UnityEditor.AssetDatabase.Made.TryGetValue(name, out GameObject thing)) s.Put(thing, name == "Sofa" ? V(9.3f, 0f, 5.6f) : name == "Cabinet" ? V(12.65f, 0f, 3.6f) : name == "Portrait 3" ? V(12.93f, 2.6f, 3.6f) : name == "Armchair" ? V(7.6f, 0f, 2.7f) : V(9.4f, 0f, 3.3f), name == "Armchair" ? -20f : -90f);
        s.Put(UnityEditor.AssetDatabase.Made["Castle candle shelf"], V(13f - DiningPortal.ShelfOut, DiningPortal.ShelfHigh, 8f), -90f);
        foreach (Transform t in s.Root.GetComponentsInChildren<Transform>())
        {
            if (Array.IndexOf(without, t.name) >= 0 || level < 0.5f && t.name.StartsWith("Flame ")) if (t.GetComponent<MeshFilter>() != null) { UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshFilter>()); UnityEngine.Object.DestroyImmediate(t.GetComponent<MeshRenderer>()); }
            if (t.name == "Leaf L") t.localRotation = Quaternion.Euler(0f, swing, 0f);
            if (t.name == "Leaf R") t.localRotation = Quaternion.Euler(0f, -swing, 0f);
        }
        void L(string hex, float x, float y, float z, float range, float power) => s.Lamp(hex, V(x, y, z), range, power);
        L("#ffc280", 0f, 8.3f, 9f, 24f, 150f);
        L("#ffc280", 9.8f, 1.75f, 2.3f, 9f, 16f); L("#ffc280", -9.6f, 1.75f, 2.1f, 9f, 16f); L("#ff8033", -11.7f, 0.9f, 15f, 9f, 22f);
        L("#ffc280", 11.6f, 2.6f, 14.6f, 5f, 5f);
        foreach (float z in new[] { 6.2f, 9.8f, 12.8f }) L("#ffc280", -12.4f, 2.2f, z, 6f, 5f);
        L("#ffc280", 12.4f, 2.2f, 12.8f, 6f, 5f);
#if OLD
        foreach (float z in new[] { 5.8f, 10.2f }) L("#ffa857", 12.3f, 2.5f, z, 8f, 13f * Mathf.Lerp(0.55f, 1f, level));
#else
        string fire = level < 0.5f ? "#ff7333" : "#ff9e4d";
        L(fire, 12f, 3.9f, 8f, 5f, 1.4f * Mathf.Lerp(1f, 4f, level)); L(fire, 12.3f, 0.25f, 8f, 5f, 1f * Mathf.Lerp(1f, 4f, level));
#endif
        if (swing > 0f) L("#ff9a50", 15.5f, 2.5f, 8f, 9f, 14f);
        if (shared == null) { s.Solve(); shared = s.Bounce; }
        s.Bounce = shared;
        s.Ready();
        return s;
    }

    static GameObject hall;

    static void Main(string[] args)
    {
        (To, Only) = (args[0], args.Skip(1).ToArray());
        Directory.CreateDirectory(To);
        hall = Hall.Build();
        foreach (var f in new Action[] { CastleThings.MakeAll, () => HallFurniture.All() }) f();
        GameObject doors = UnityEditor.AssetDatabase.Made["Dining doors"];
        Console.WriteLine($"doors: {doors.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3):N0} triangles, top {doors.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y):0.00}, sign {UnityEditor.AssetDatabase.Made["Dining doors sign"].GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3):N0}");
        Swing(doors);
        foreach ((string when, string[] without, float swing, float level) in new[] { ("1 before", Shut, 0f, 0f), ("2 midnight", Midnight, 0f, 1f), ("3 open", Open, 84f, 1f) })
        {
            if (Only.Length > 0 && !Only.Any(o => when.StartsWith(o[0]))) continue;
            Scene s = Make(without, swing, level);
            Shot(s, when + " a across from the left", V(-11.5f, 1.6f, 8f), V(13f, 2f, 8f));
            Shot(s, when + " b from the front door", V(0f, 1.6f, 1.2f), V(8f, 1.8f, 9f));
            Shot(s, when + " c close", V(8.2f, 1.6f, 8.3f), V(13f, 2.5f, 8f));
            Shot(s, when + " d the table", V(10.6f, 1.6f, 8.2f), V(13f, 3.9f, 8f), 50f);
            Shot(s, when + " f the guests", V(9f, 3.2f, 8f), V(13f, 4f, 8f), 30f);
            if (swing == 0f) Shot(s, when + " e the leaves", V(10.4f, 1.6f, 7.2f), V(12.9f, 1.2f, 8.2f), 60f);
        }
    }

    // The leaves turn as in Door.Pose. Do they touch the portal, or each other, on their way, and how much is left to walk through?
    static void Swing(GameObject doors)
    {
        MeshFilter[] all = doors.GetComponentsInChildren<MeshFilter>();
        RoomRays Rays(IEnumerable<(MeshFilter f, Quaternion turn)> parts)
        {
            var corners = new List<Vector3>(); var colors = new List<Color>(); var glows = new List<float>(); var names = new List<string>();
            foreach ((MeshFilter f, Quaternion turn) in parts)
            {
                Mesh m = f.sharedMesh;
                for (int i = 0; i < m.triangles.Length; i++) corners.Add(f.transform.position + turn * m.points[m.triangles[i]]);
                for (int i = 0; i < m.triangles.Length; i += 3) { colors.Add(Color.white); glows.Add(0f); names.Add(f.name); }
            }
            return new RoomRays(corners, colors, glows, names);
        }
        RoomRays portal = Rays(all.Where(f => f.name == "Portal" || f.name == "Guests").Select(f => (f, Quaternion.identity)));
        MeshFilter[] leaves = all.Where(f => f.name.StartsWith("Leaf")).ToArray();
        int touched = 0, each = 0;
        float inner = 9f;
        for (int step = 0; step < 84; step++)
        {
            Quaternion[] now = leaves.Select(l => Quaternion.Euler(0f, (l.name == "Leaf L" ? 1f : -1f) * step, 0f)).ToArray(), next = leaves.Select(l => Quaternion.Euler(0f, (l.name == "Leaf L" ? 1f : -1f) * (step + 1), 0f)).ToArray();
            RoomRays other = Rays(new[] { (leaves[1], now[1]) });
            for (int k = 0; k < 2; k++)
                foreach (Vector3 p in leaves[k].sharedMesh.points)
                {
                    Vector3 a = leaves[k].transform.position + now[k] * p, b = leaves[k].transform.position + next[k] * p, d = b - a;
                    if (d.magnitude < 1e-5f) continue;
                    if (portal.Shoot(a, d.normalized, d.magnitude, out RoomRays.Hit hit)) { if (touched++ < 5) Console.WriteLine($"  {leaves[k].name} touches {portal.Part[hit.Side]} at {step} degrees, {a.x:0.00} {a.y:0.00} {a.z:0.00}"); }
                    if (k == 0 && other.Shoot(a, d.normalized, d.magnitude, out _)) each++;
                    if (step == 83 && b.y < 2.1f) inner = MathF.Min(inner, MathF.Abs(b.x));
                }
        }
        Console.WriteLine($"swing: {touched} points touch the portal, {each} the other leaf; {2f * inner:0.00} m free between the open leaves");
    }

    // Nothing between the floor and the top of a head within half a metre of where players walk.
    static void Free(GameObject made, params Vector3[] way)
    {
        Vector3[] points = made.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.points.Select(f.transform.TransformPoint)).ToArray();
        if (points.Any(p => float.IsNaN(p.x + p.y + p.z))) throw new Exception(made.name + " has a point that is no number");
        float near = 99f;
        for (int i = 0; i < way.Length - 1; i++)
            foreach (Vector3 p in points)
            {
                if (p.y < 0.05f || p.y > 2.05f) continue;
                Vector3 flat = V(p.x, 0f, p.z), d = way[i + 1] - way[i];
                near = MathF.Min(near, (flat - way[i] - d * Mathf.Clamp01(Vector3.Dot(flat - way[i], d) / d.sqrMagnitude)).magnitude);
            }
        Console.WriteLine($"{made.name}: {made.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3):N0} triangles, nearest to the way {near:0.00} m");
    }

    // Stephen Hill's fit of ACES, close to what URP does.
    static Vector3 Aces(Vector3 c)
    {
        Vector3 v = V(0.59719f * c.x + 0.35458f * c.y + 0.04823f * c.z, 0.076f * c.x + 0.90834f * c.y + 0.01566f * c.z, 0.0284f * c.x + 0.13383f * c.y + 0.83777f * c.z);
        float F(float x) => (x * (x + 0.0245786f) - 0.000090537f) / (x * (0.983729f * x + 0.432951f) + 0.238081f);
        v = V(F(v.x), F(v.y), F(v.z));
        return V(1.60475f * v.x - 0.53108f * v.y - 0.07367f * v.z, -0.10208f * v.x + 1.10813f * v.y - 0.00605f * v.z, -0.00327f * v.x - 0.07276f * v.y + 1.07602f * v.z);
    }

    static void Shot(Scene s, string name, Vector3 from, Vector3 to, float view = 66f)
    {
        if (Only.Length > 0 && !Only.Any(o => name.StartsWith(o[0]) && (o.Length == 1 || name.Split(' ')[2] == o.Substring(1)))) return;
        const int wide = 1280, high = 720;
        Vector3 ahead = (to - from).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
        float scale = high / 2f / MathF.Tan(view * Mathf.Deg2Rad / 2f);
        var picture = new Vector3[wide * high];
        Parallel.For(0, high, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                Vector3 ray = (ahead + right * ((x + 0.5f - wide / 2f) / scale) + up * ((high / 2f - y - 0.5f) / scale)).normalized, start = from;
                RoomRays.Hit hit = default;
                float gone = 0f;
                bool isHit = false;
                for (int k = 0; k < 12; k++)
                {
                    isHit = s.Rays.Shoot(start, ray, 60f, out hit);
                    if (!isHit) break;
                    gone += hit.Far;
                    if (!hit.IsBack) break;
                    start = from + ray * (gone += 0.0005f);
                    isHit = false;
                }
                if (isHit) picture[y * wide + x] = Shade(s, from + ray * gone, ray, hit.Side);
            }
        });
        Bloom(picture, wide, high);
        float dark = picture.Count(p => (p.x + p.y + p.z) / 3f < 0.012f) / (float)picture.Length;
        var bytes = new byte[high * (wide * 3 + 1)];
        double sum = 0;
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                Vector3 c = Aces(picture[y * wide + x] * 1.62f);
                float edge = new Vector2((x - wide / 2f) / wide, (y - high / 2f) / high).magnitude;
                c *= 1f - 0.75f * edge * edge;
                for (int k = 0; k < 3; k++)
                {
                    byte b = (byte)(255f * MathF.Pow(Mathf.Clamp01(c[k]), 1f / 2.2f));
                    bytes[y * (wide * 3 + 1) + 1 + x * 3 + k] = b;
                    sum += b;
                }
            }
        Save(bytes, wide, high, $"{To}/{name[0]}{name.Split(' ')[2]}.png");
        Console.WriteLine($"{name,-26} mean {sum / (wide * high * 3):0} of 255, nearly black {dark:P0}");
    }

    // About as much as the game has: what is brighter than one spreads.
    static void Bloom(Vector3[] picture, int wide, int high)
    {
        Vector3[] glow = picture.Select(p => p * (MathF.Max(0f, MathF.Max(p.x, MathF.Max(p.y, p.z)) * 1.62f - 0.95f) / MathF.Max(1e-4f, MathF.Max(p.x, MathF.Max(p.y, p.z)) * 1.62f))).ToArray();
        foreach (int radius in new[] { 4, 14, 36 })
        {
            Vector3[] from = glow;
            for (int pass = 0; pass < 4; pass++)
            {
                var to = new Vector3[from.Length];
                Vector3[] source = from;
                bool across = pass % 2 == 0;
                Parallel.For(0, across ? high : wide, line =>
                {
                    int count = across ? wide : high;
                    int At(int i) => across ? line * wide + i : i * wide + line;
                    Vector3 sum = Vector3.zero;
                    for (int i = -radius; i <= radius; i++) if (i >= 0 && i < count) sum += source[At(i)];
                    for (int i = 0; i < count; i++)
                    {
                        to[At(i)] = sum / (2 * radius + 1);
                        if (i + radius + 1 < count) sum += source[At(i + radius + 1)];
                        if (i - radius >= 0) sum -= source[At(i - radius)];
                    }
                });
                from = to;
            }
            for (int i = 0; i < picture.Length; i++) picture[i] += from[i] * 0.1f;
        }
    }

    static float Hash(Vector3 p)
    {
        float F(float x) => 17f * Mathf.Repeat(x * 0.3183099f + 0.1f, 1f);
        p = V(F(p.x), F(p.y), F(p.z));
        return Mathf.Repeat(p.x * p.y * p.z * (p.x + p.y + p.z), 1f);
    }

    static float Noise(Vector3 p)
    {
        Vector3 i = V(MathF.Floor(p.x), MathF.Floor(p.y), MathF.Floor(p.z)), f = p - i;
        float S(float x) => x * x * (3f - 2f * x);
        float L(float y, float z) => Mathf.Lerp(Hash(i + V(0f, y, z)), Hash(i + V(1f, y, z)), S(f.x));
        return Mathf.Lerp(Mathf.Lerp(L(0f, 0f), L(1f, 0f), S(f.y)), Mathf.Lerp(L(0f, 1f), L(1f, 1f), S(f.y)), S(f.z));
    }

    // Metal and wood as in Clay.shader.
    static void Patterned(ref Vector3 albedo, ref float gloss, ref float metal, Vector4 second, Vector3 p, float scale)
    {
        var dark = V(second.x, second.y, second.z);
        if (second.w == (float)Pattern.Metal)
        {
            p *= scale;
            float large = Noise(p * 3.5f), small = Noise(p * 14f), t = Mathf.Clamp01((large * 0.68f + small * 0.32f - 0.42f) / 0.3f), dull = t * t * (3f - 2f * t);
            albedo = Vector3.Lerp(albedo, dark, dull * 0.75f);
            metal *= 1f - 0.45f * dull;
            gloss = Mathf.Clamp01(gloss * (1.08f - 0.45f * dull - 0.16f * small));
        }
        else if (second.w == (float)Pattern.Wood)
        {
            p = V(p.z, p.x, p.y) * scale;
            float slow = Noise(Vector3.Scale(p, V(1.7f, 1.7f, 0.3f))), streak = Noise(Vector3.Scale(p, V(13f, 13f, 0.7f)) + Vector3.one * 5f);
            float f = Mathf.Repeat(new Vector2(p.x + 0.31f, p.y + 0.47f).magnitude * 9f + slow * 5f + streak * 0.4f, 1f), late = Mathf.Clamp01((f - 0.15f) / 0.65f) * Mathf.Clamp01((1f - f) / 0.2f);
            float shade = Mathf.Clamp01(late * (0.12f + 0.36f * slow) + 0.25f * streak * slow);
            albedo = Vector3.Lerp(albedo * Mathf.Lerp(0.88f, 1.14f, slow), dark, shade);
            gloss = Mathf.Clamp01(gloss * (1.25f - 0.7f * shade - 0.25f * streak));
        }
    }

    static Vector3 Shade(Scene s, Vector3 at, Vector3 ray, int side)
    {
        string[] own = s.Rays.Part[side].Split(' ');
        (Mesh m, Transform joint) = s.Parts[int.Parse(own[0])];
        int t = int.Parse(own[1]), a = m.triangles[t], b = m.triangles[t + 1], c = m.triangles[t + 2];
        Vector3 e = s.Rays.Ab[side], f = s.Rays.Ac[side], d = at - s.Rays.A[side];
        float ee = Vector3.Dot(e, e), ef = Vector3.Dot(e, f), ff = Vector3.Dot(f, f), de = Vector3.Dot(d, e), df = Vector3.Dot(d, f), over = 1f / (ee * ff - ef * ef), u = (ff * de - ef * df) * over, v = (ee * df - ef * de) * over, w = 1f - u - v;
        Vector3 n = (joint.rotation * (m.normals[a] * w + m.normals[b] * u + m.normals[c] * v)).normalized;
        Color ca = m.colors[a], cb = m.colors[b], cc = m.colors[c];
        Vector3 albedo = V(ca.r * w + cb.r * u + cc.r * v, ca.g * w + cb.g * u + cc.g * v, ca.b * w + cb.b * u + cc.b * v);
        Vector4 surface = m.surfaces[a];
        float metal = surface.y, gloss = surface.x;
        Patterned(ref albedo, ref gloss, ref metal, m.seconds[a], m.points[a] * w + m.points[b] * u + m.points[c] * v, surface.w);
        float rough = (1f - gloss) * (1f - gloss), r2 = MathF.Max(rough * rough, 0.002f);
        Vector3 diffuse = albedo * (0.96f * (1f - metal)), shine = Vector3.one * (0.04f * (1f - metal)) + albedo * metal, sum = Vector3.Scale(diffuse, s.Bounce.Arriving(at, n)) * 1.3f + albedo * surface.z;
        sum += Vector3.Scale(shine, s.Bounce.Arriving(at, ray - n * (2f * Vector3.Dot(ray, n)))) * 1.3f;
        foreach ((Vector3 lamp, Vector3 color, float range, bool hasShadow) in s.Lamps)
        {
            Vector3 way = lamp - at;
            float square = way.sqrMagnitude;
            if (square > range * range) continue;
            way = way.normalized;
            float facing = Vector3.Dot(n, way);
            if (facing <= 0f) continue;
            if (hasShadow && square > 0.16f && s.Rays.IsBlocked(at + n * 0.02f, lamp - way * 0.4f)) continue;
            float share = square / (range * range), window = 1f - share * share, power = facing * window * window / MathF.Max(square, 0.01f);
            Vector3 half = (way - ray).normalized;
            float nh = MathF.Max(0f, Vector3.Dot(n, half)), lh = MathF.Max(0.1f, Vector3.Dot(way, half)), q = nh * nh * (r2 - 1f) + 1.00001f, spec = r2 / (q * q * lh * lh * (rough * 4f + 2f));
            sum += Vector3.Scale(color, diffuse + shine * MathF.Min(spec, 100f)) * power;
        }
        return sum;
    }

    static void Save(byte[] bytes, int wide, int high, string file)
    {
        using var raw = new MemoryStream();
        using (var zip = new ZLibStream(raw, CompressionLevel.Fastest, true)) zip.Write(bytes);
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

static class DiningDoors { public const string Name = "Side door R"; }
class TornSeam : UnityEngine.MonoBehaviour { public UnityEngine.Transform Loose, Dust; }
