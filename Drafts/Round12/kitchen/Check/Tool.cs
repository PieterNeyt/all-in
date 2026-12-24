// Makes a room outside Unity with its own makers, and draws it with its own lamps and bounced light, ray by ray.
// Tool <room class.plan> <out folder> draw <name:x,y,z:x,y,z[:fov]> ... | above <z cut> ...
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static partial class Tool
{
    public static RoomPlan Plan;
    public static Transform Root;
    public static RoomRays Rays;
    static RoomBounce bounce;
    static (Vector3 at, Vector3 color, float range, float wide, Vector3 to)[] lamps;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static Vector3 P(string s) { float[] f = s.Split(',').Select(N).ToArray(); return V(f[0], f[1], f[2]); }

    public static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string room = args[0], folder = args[1];
        Directory.CreateDirectory(folder);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Make(room);
        Console.WriteLine($"{Plan.Name}: {Rays.A.Length:N0} triangles in all, made in {watch.Elapsed.TotalSeconds:0} s");
        var settings = new List<string>();
        for (int i = 2; i < args.Length; i++)
        {
            string[] p = args[i].Split(':');
            if (p[0] == "count") Count(); else if (p[0] == "check") Checked(folder);
            else if (p[1].Contains(',')) Look(Path.Combine(folder, p[0] + ".png"), P(p[1]), P(p[2]), p.Length > 3 ? N(p[3]) : 72f, p.Length > 4 ? N(p[4]) : 1f);
            else settings.Add(args[i]);
        }
        if (settings.Count > 0) Views(folder, settings.ToArray());
    }

    static partial void Extra();
    static partial void Checked(string folder);

    static void Shared_()
    {
        var made = AssetDatabase.Made;
        Shared.Doorway();
        foreach (GameObject g in Shared.TornDoorways()) { }
        HallFurniture.WallLamp(); foreach (MethodInfo m in typeof(Furniture).GetMethods()) if (m.IsStatic && m.ReturnType == typeof(GameObject) && m.GetParameters().Length == 0) m.Invoke(null, null); HallFurniture.GrandfatherClock();

        Shared.ArmourSword(); Shared.ArmourAxe(); Shared.Vent(); Shared.FireBasket(); Tableware.All();
        foreach (GameObject g in HallDecay.All()) { }
    }

    static void Make(string name)
    {
        if (name == "Thing") return;
        Shared_();
        if (name == "Arched") { Plan = Corridors.ArchedPlan; Corridors.ArchedThings(); Corridors.BuildArched(); }
        else if (name == "Gallery") { Plan = PortraitGallery.Plan; PortraitGallery.Things(); PortraitGallery.Build(); }
        else if (name == "Chairs") { Plan = ChairRoom.Plan; ChairRoom.Things(); ChairRoom.Build(); }
        else
        {
            Type t = typeof(RoomPlan).Assembly.GetType(name);
            Plan = (RoomPlan)t.GetField("Plan").GetValue(null);
            t.GetMethod("Things", Type.EmptyTypes).Invoke(null, null);
            t.GetMethod("Build", Type.EmptyTypes).Invoke(null, null);
        }
        Extra();
        Root = new GameObject(Plan.Name).transform;
        Transform Group(string n) { Transform g = new GameObject(n).transform; g.SetParent(Root, false); return g; }
        Transform Put(string n, Transform parent, Vector3 at, float turn)
        {
            if (!AssetDatabase.Made.TryGetValue(n, out GameObject prefab)) { Console.WriteLine("No model " + n); return new GameObject(n).transform; }
            Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            item.name = n;
            item.SetParent(parent, false);
            item.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            return item;
        }
        Put(Plan.Name, Root, Vector3.zero, 0f).name = "Shell";
        Transform things = Group("Things"), ports = Group("Ports");
        Group("Spots");
        foreach (RoomPlan.Spot thing in Plan.Things) Put(thing.Name, things, thing.At, thing.Turn);
        for (int i = 0; i < Plan.Ports.Length; i++) Put(Shared.DoorwayOf(Plan.Name, i), ports, Plan.Ports[i].At, Plan.Ports[i].Turn);
        Dress();
        Rays = RoomRays.Of(Root);
        Vector3 Shade(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); c = c.linear; return V(c.r, c.g, c.b); }
        RoomPlan.Lamp[] real = Plan.Lamps.Where(l => !l.Name.StartsWith("Fill") && !l.Name.ToLower().Contains("bounce")).ToArray();
        lamps = real.Select(l => (l.At, Shade(l.Color) * l.Power, l.Range, l.Wide, l.To)).ToArray();
        float low = Rays.A.Min(a => a.y) - 0.5f, high = Rays.A.Max(a => a.y) + 0.5f;
        bounce = new RoomBounce(Rays, V(0f, (low + high) / 2f, 0f), V(Plan.Size.x, high - low, Plan.Size.z), lamps.Select(l => (l.at, l.color, l.range)).ToArray());
        bounce.Solve();
    }

    static partial void Dress();


    static void Count()
    {
        var all = Root.children.Concat(Root.Find("Things").children).Where(t => t.name != "Things").GroupBy(t => t.name);
        foreach (var g in all.Select(g => (g.Key, n: g.Count(), each: g.First().GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3))).OrderByDescending(g => g.n * g.each)) Console.WriteLine($"{g.each,8} x {g.n,3} = {g.each * g.n,8}  {g.Key}");
    }

    public static Vector3 Lit(Vector3 at, Vector3 normal)
    {
        Vector3 sum = bounce.Arriving(at, normal) * 1.3f;
        foreach (var lamp in lamps)
        {
            Vector3 way = lamp.at - at;
            float square = way.sqrMagnitude, far = MathF.Sqrt(square);
            if (far >= lamp.range || far < 1e-3f) continue;
            way /= far;
            float facing = Vector3.Dot(way, normal);
            if (facing <= 0f) continue;
            if (lamp.wide > 0f)
            {
                float angle = Vector3.Angle(-way, lamp.to - lamp.at), edge = Mathf.InverseLerp(lamp.wide / 2f, lamp.wide * 0.35f, angle);
                if (edge <= 0f) continue;
                facing *= edge * edge;
            }
            float share = square / (lamp.range * lamp.range), window = 1f - share * share;
            float own = lamp.wide > 0f ? 1.5f : 0.35f;
            if (far > own && Rays.IsBlocked(at, lamp.at - way * own)) continue;
            sum += lamp.color * (facing * window * window / MathF.Max(square, 0.05f));
        }
        return sum;
    }

    static float Tone(float v) { v = MathF.Max(0f, v); v = v * (2.51f * v + 0.03f) / (v * (2.43f * v + 0.59f) + 0.14f); v = Mathf.Clamp01(v); return v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f; }

    static void Look(string file, Vector3 from, Vector3 to, float fov, float bright)
    {
        const int w = 1000, h = 600;
        Vector3 f = (to - from).normalized, r = Vector3.Cross(MathF.Abs(f.y) > 0.99f ? Vector3.forward : Vector3.up, f).normalized, u = Vector3.Cross(f, r);
        float k = MathF.Tan(fov * Mathf.Deg2Rad / 2f) / (h / 2f);
        var pixels = new byte[w * h * 3];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                Vector3 sum = Vector3.zero;
                foreach ((float a, float b) in new[] { (0.25f, 0.25f), (0.75f, 0.75f) })
                {
                    Vector3 d = (f + r * ((x + a - w / 2f) * k) + u * ((h / 2f - y - b) * k)).normalized;
                    if (!Rays.Shoot(from, d, 200f, out RoomRays.Hit hit)) continue;
                    Color c = Rays.Color[hit.Side];
                    Vector3 n = Rays.Normal[hit.Side], at = from + d * hit.Far;
                    if (hit.IsBack) n = -n;
                    Vector3 one = Vector3.Scale(V(c.r, c.g, c.b), Lit(at + n * 0.004f, n) + Vector3.one * Rays.Glow[hit.Side]) * bright;
                    sum += V(Tone(one.x), Tone(one.y), Tone(one.z)) / 2f;
                }
                int i = (y * w + x) * 3;
                (pixels[i], pixels[i + 1], pixels[i + 2]) = ((byte)(sum.x * 255f), (byte)(sum.y * 255f), (byte)(sum.z * 255f));
            }
        });
        Save(file, w, h, pixels);
    }

    public static void Save(string file, int w, int h, byte[] rgb)
    {
        var raw = new MemoryStream();
        using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true))
            for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); }
        using var png = new FileStream(file, FileMode.Create);
        png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var table = Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? 0xEDB88320u ^ c >> 1 : c >> 1; return c; }).ToArray();
        void Chunk(string kind, byte[] data)
        {
            byte[] Big(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            byte[] body = System.Text.Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();
            uint crc = 0xffffffff;
            foreach (byte b in body) crc = table[(crc ^ b) & 255] ^ crc >> 8;
            png.Write(Big((uint)data.Length)); png.Write(body); png.Write(Big(crc ^ 0xffffffff));
        }
        byte[] I(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
        Chunk("IHDR", I(w).Concat(I(h)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray());
        Chunk("IDAT", raw.ToArray());
        Chunk("IEND", new byte[0]);
    }
}
