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
            Bounce = new RoomBounce(Trace(false), V(0f, (low + high) / 2f, 0f), V(Plan.Size.x, high - low, Plan.Size.z), Lamps.Select(l => (l.at, l.color, l.range)).ToArray());
            Bounce.Solve();
        }

        public void Ready() => Rays = Trace(true);
    }

    static readonly Dictionary<string, GameObject> stand = new Dictionary<string, GameObject>();

    static Scene Of(RoomPlan plan, Func<GameObject> build, params Func<GameObject[]>[] things)
    {
        var scene = new Scene { Plan = plan };
        GameObject shell = build();
        scene.Put(shell, Vector3.zero);
        Console.WriteLine($"{plan.Name}: {shell.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3):N0} triangles in the shell");
        foreach (var f in things) f();
        foreach (RoomPlan.Spot spot in plan.Things)
            if (UnityEditor.AssetDatabase.Made.TryGetValue(spot.Name, out GameObject thing)) scene.Put(thing, spot.At, spot.Turn);
            else Console.WriteLine("  not drawn: " + spot.Name);
        foreach (RoomPlan.Lamp l in plan.Lamps) if (!l.Name.StartsWith("Fill") && !l.Name.ToLower().Contains("bounce")) scene.Lamp(l.Color, l.At, l.Range, l.Power, l.HasShadow);
        // The doorways and their leaves.
        GameObject door = Shared.Doorway();
        foreach (RoomPlan.Port port in plan.Ports) scene.Put(door, port.At, port.Turn);
        scene.Solve();
        return scene;
    }

    static string To;
    static string[] Only;

    static void Main(string[] args)
    {
        (To, Only) = (args[0], args.Skip(1).ToArray());
        Directory.CreateDirectory(To);
        HallDecay.All();
#if !OLD
        Free(CellarDress.Vault(), V(-9f, 0f, 0.65f), V(-1.3f, 0f, 0.65f));
        for (int i = 0; i < 3; i++) Free(CellarDress.Tunnel(i), V(3.9f, 0f, -6f), V(3.9f, 0f, 0.2f), V(8.5f, 0f, 0.2f), V(8.5f, 0f, 6f));
        foreach (GameObject made in CellarDress.OfBelow()) Free(made);
#endif
        bool Wants(string name) => Only.Length == 0 || Only.Any(o => name.StartsWith(o) || o.StartsWith(name));
        if (Wants("cellar"))
        {
            Scene s = Of(Cellar.Plan, Cellar.Build, Cellar.Things);
#if OLD
            s.Lamp("#c4d5f3", V(-7.1f, 2.2f, -4.4f), 6f, 5f);
            s.Lamp("#e7cdb4", V(-2.2f, 2.1f, -4.2f), 5f, 3.5f);
#else
            s.Put(CellarDress.Vault(), Vector3.zero);
#endif
            s.Ready();
            Shot(s, "cellar1 awake", V(-8.05f, 1.6f, -4.4f), V(-5f, 1.2f, -1.5f));
            Shot(s, "cellar2 crate", V(-6.4f, 1.6f, -3.9f), V(-6.9f, 1.5f, -6.4f));
            Shot(s, "cellar3 nave east", V(-8.4f, 1.6f, 0.4f), V(4f, 1.4f, 0.4f));
            Shot(s, "cellar4 to the tunnels", V(-3.2f, 1.6f, 0.2f), V(-9.5f, 1.6f, 0.65f));
            Shot(s, "cellar5 second cell", V(-1.35f, 1.6f, -3.4f), V(-3.6f, 0.9f, -6f));
            Shot(s, "cellar6 barrels", V(1.5f, 1.6f, 1.6f), V(3.2f, 1.2f, 5.6f));
            Shot(s, "cellar7 luggage", V(-0.8f, 1.6f, 0.6f), V(3.2f, 0.8f, -2.8f));
        }
        for (int i = 0; i < 3; i++)
        {
            string name = $"tunnel{i + 1}";
            if (!Wants(name)) continue;
            Scene s = Of(CellarTunnel.Plan, CellarTunnel.Build, CellarTunnel.Things);
#if OLD
            s.Lamp("#bccbec", V(3.9f, 2.2f, -2.6f), 5.5f, 2.6f);
            s.Lamp("#b3cee1", V(6.2f, 2.2f, 0.2f), 5f, 2.2f);
            s.Lamp("#adcedd", V(8.5f, 2.5f, 0.2f), 4.5f, 1.4f);
#else
            s.Put(CellarDress.Tunnel(i), Vector3.zero);
            foreach ((string hex, Vector3 at, float range, float power) in CellarDress.Lamps[i]) s.Lamp(hex, at, range, power);
#endif
            s.Lamp("#ffcd95", V(-9f, 1.45f, 0.2f), 6f, 2.6f);
            s.Ready();
            Shot(s, name + " a in", V(3.9f, 1.6f, -5.3f), V(3.9f, 1.45f, 0f));
            Shot(s, name + " b left", V(4.3f, 1.6f, 0.2f), V(-4f, 1.4f, 0.2f));
            Shot(s, name + " c right", V(3.7f, 1.6f, 0.2f), V(9f, 1.45f, 0.2f));
            Shot(s, name + " d corner", V(8f, 1.6f, -0.2f), V(8.6f, 1.45f, 5f));
            Shot(s, name + " e out", V(8.5f, 1.6f, 3.4f), V(8.8f, 1.6f, 6f));
        }
        if (Wants("kitchen"))
        {
            Scene s = Of(Kitchen.Plan, Kitchen.Build, Kitchen.Things);
#if !OLD
            s.Put(CellarDress.KitchenPipes(), Vector3.zero);
#endif
            s.Ready();
            Shot(s, "kitchen1 in", V(-6.9f, 1.6f, 1.4f), V(3f, 1.4f, -0.6f));
            Shot(s, "kitchen2 south", V(1f, 1.6f, 1f), V(4.6f, 1.6f, -4.5f));
            Shot(s, "kitchen3 west", V(0f, 1.6f, -1.8f), V(-6f, 1.8f, -4.4f));
        }
        if (Wants("comfort"))
        {
            Scene s = Of(TortureRoom.Plan, TortureRoom.Build, TortureRoom.Things, () => new[] { Shared.WallTorch() });
#if !OLD
            s.Put(CellarDress.ComfortPipes(), Vector3.zero);
#endif
            s.Ready();
            Shot(s, "comfort1 in", V(-6.6f, 1.6f, -3.4f), V(2f, 1.6f, 1f));
            Shot(s, "comfort2 south", V(-1f, 1.6f, 0.9f), V(2f, 1.8f, -6.5f));
            Shot(s, "comfort3 out", V(1f, 1.6f, -2f), V(7.5f, 1.8f, -3.4f));
        }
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

    static void Shot(Scene s, string name, Vector3 from, Vector3 to)
    {
        if (Only.Length > 0 && !Only.Any(name.StartsWith)) return;
        const int wide = 960, high = 540;
        Vector3 ahead = (to - from).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized, up = Vector3.Cross(ahead, right);
        float scale = high / 2f / MathF.Tan(66f * Mathf.Deg2Rad / 2f);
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
        Save(bytes, wide, high, $"{To}/{name}.png");
        Console.WriteLine($"{name,-26} mean {sum / (wide * high * 3):0} of 255, nearly black {dark:P0}");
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
        float metal = surface.y, rough = (1f - surface.x) * (1f - surface.x), r2 = MathF.Max(rough * rough, 0.002f);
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
