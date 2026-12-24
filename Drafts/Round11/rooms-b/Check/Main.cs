using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static class Program
{
    static Vector3 Round(float radius, float degrees, float y) => Quaternion.Euler(0f, degrees, 0f) * new Vector3(0f, y, radius);

    static void Main(string[] args)
    {
        if (args[0] == "stairs") Stairs();
        if (args[0] == "draw") Draw(args[1], args[2], args.Skip(3).ToArray());
    }

    public static readonly Dictionary<string, RoomPlan> Plans = new Dictionary<string, RoomPlan> { ["Library"] = Library.Plan, ["Bath"] = BathHouse.Plan, ["Dining"] = DiningHall.Plan };

    // Shell and things as RoomMaker puts them, without the doorways.
    public static Transform Stand(RoomPlan plan)
    {
        var root = new GameObject(plan.Name).transform;
        GameObject shell = plan == Library.Plan ? Library.Build() : plan == BathHouse.Plan ? BathHouse.Build() : DiningHall.Build();
        GameObject[] things = plan == Library.Plan ? Library.Things() : plan == BathHouse.Plan ? BathHouse.Things() : DiningHall.Things();
        foreach (Type t in typeof(Model).Assembly.GetTypes().OrderBy(t => t.Name))
        {
            if (plan.Things.All(p => UnityEditor.AssetDatabase.Made.ContainsKey(p.Name))) break;
            if (t.Name == "Library" || t.Name == "BathHouse" || t.Name == "DiningHall") continue;
            foreach (string name in new[] { "All", "Things" })
            {
                var m = t.GetMethod(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, Type.EmptyTypes, null);
                if (m == null || m.ReturnType != typeof(GameObject[])) continue;
                try { m.Invoke(null, null); } catch (Exception) { }
            }
        }
        Transform Put(string name, Vector3 at, float turn)
        {
            if (!UnityEditor.AssetDatabase.Made.TryGetValue(name, out GameObject made)) { Console.WriteLine("no model " + name); return null; }
            var one = UnityEngine.Object.Instantiate(made).transform; one.SetParent(root, false); one.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f)); return one;
        }
        Put(plan.Name, Vector3.zero, 0f);
        foreach (RoomPlan.Spot p in plan.Things) Put(p.Name, p.At, p.Turn);
        return root;
    }

    public static Scene3 See(RoomPlan plan, Transform root)
    {
        var scene = new Scene3(root.children);
        scene.Lamps = plan.Lamps.Where(l => !l.Name.StartsWith("Fill") && !l.Name.ToLower().Contains("bounce")).Select(l =>
        {
            ColorUtility.TryParseHtmlString(l.Color, out Color c); c = c.linear;
            return new Scene3.Lamp { At = l.At, Light = new Vector3(c.r, c.g, c.b) * l.Power, Range = l.Range, HasShadow = l.HasShadow, To = (l.To - l.At).normalized, CosOut = l.Wide == 0f ? -2f : Mathf.Cos(l.Wide / 2f * Mathf.Deg2Rad), CosIn = l.Wide == 0f ? -1f : Mathf.Cos(l.Wide * 0.35f * Mathf.Deg2Rad) };
        }).ToArray();
        return scene;
    }

    static readonly Dictionary<string, (Vector3 from, Vector3 to)[]> Views = new Dictionary<string, (Vector3, Vector3)[]>
    {
        ["Library"] = new[] { (new Vector3(0f, 1.6f, -8.2f), new Vector3(0f, 1.9f, 0f)), (new Vector3(-6.2f, 1.6f, 1f), new Vector3(3f, 1.2f, -2.5f)), (new Vector3(1.5f, 1.6f, 0.5f), new Vector3(-7f, 1.4f, -6.5f)), (new Vector3(5.5f, 6.3f, 4.5f), new Vector3(-3f, 3.6f, -3f)), (new Vector3(-3f, 1.5f, 1.5f), new Vector3(-1.5f, 1.4f, 7.5f)), (new Vector3(-5.5f, 6.2f, 5f), new Vector3(5f, 5.4f, 7f)) },
        ["Bath"] = new[] { (new Vector3(-1.9f, 1.6f, -5f), new Vector3(0f, 0.8f, 3f)), (new Vector3(5.8f, 1.6f, 2.5f), new Vector3(-6f, 0.6f, -1f)), (new Vector3(-5.5f, 1.6f, 0.2f), new Vector3(3.5f, 0.9f, 4.5f)), (new Vector3(0f, 0.1f, 0f), new Vector3(5f, 0.9f, -5f)), (new Vector3(-0.5f, 1.5f, -2.9f), new Vector3(-7f, 0.7f, -3.8f)), (new Vector3(3f, 1.5f, 2.8f), new Vector3(7f, 0.6f, 4.5f)) },
        ["Dining"] = new[] { (new Vector3(0f, 1.6f, -15.4f), new Vector3(0f, 1.6f, 0f)), (new Vector3(-2.8f, 1.6f, -9f), new Vector3(0.5f, 1.1f, 3f)), (new Vector3(-3.5f, 1.6f, 6f), new Vector3(-8.5f, 1.1f, -1f)), (new Vector3(3f, 1.6f, 8f), new Vector3(0f, 1.6f, 14f)), (new Vector3(2.8f, 1.6f, -7f), new Vector3(8.5f, 1f, -2f)), (new Vector3(1.9f, 1.5f, 1f), new Vector3(-0.3f, 1f, 3.5f)) },
    };

    // draw <file.png> <room> [view ...]
    static void Draw(string file, string room, string[] which)
    {
        RoomPlan plan = Plans[room]; Transform root = Stand(plan); Scene3 scene = See(plan, root);
        Console.WriteLine($"{room}: {scene.Tris.Length:N0} triangles");
        foreach (var g in scene.Tris.GroupBy(t => t.Of.Split('/')[0]).OrderByDescending(g => g.Count()).Take(14)) Console.WriteLine($"   {g.Count(),8:N0} {g.Key}");
        int w = 760, h = 480;
        var views = which.Length == 0 ? Views[room] : which.Select(i => i.Contains(",") ? Own(i) : Views[room][int.Parse(i)]).ToArray();
        if (which.Length > 0) (w, h) = (1200, 760);
        Png.Sheet(file, which.Length == 0 ? 2 : 1, w, h, views.Select(v => scene.Draw(v.from, v.to, 60f, w, h, 1.62f)).ToList());
    }

    static (Vector3 from, Vector3 to) Own(string s) { float[] f = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return (new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5])); }

    // Up from the floor, over the landing, all around the gallery to the other side, and down again. Everybody, in three lines and at two paces.
    static void Stairs()
    {
        List<Solid> solids = Library.Plan.Solid.Select(b => new Solid(b)).ToList();
        System.Threading.Tasks.Parallel.ForEach(from b in Body.All from radius in new[] { 5.35f, 5.6f, 5.85f } from pace in new[] { 1.1f, 2.3f, 4.3f } select (b, radius, pace), one =>
                {
                    (Body like, float radius, float pace) = one;
                    var b = new Body(like.Name, like.Eye, like.Tall, like.Low, like.Round);
                    float r = Mathf.Clamp(radius, 5.11f + b.Round + 0.04f, 6.09f - b.Round - 0.04f);
                    var up = new List<Vector3> { Round(r, -42f, 0f) };
                    for (int i = 0; i <= 24; i++) up.Add(Round(r, -36f + i * 3f, i * 4.7f / 25f));
                    up.Add(Round(5.65f, 40f, 4.7f)); up.Add(Round(6.9f, 40.5f, 4.7f)); up.Add(Round(7.2f, 20f, 4.7f)); up.Add(Round(7.1f, 0f, 4.7f));
                    b.Solids = solids; b.Feet = Round(5.6f, -50f, 0.02f);
                    bool ok = b.Follow(up, pace, out string told);
                    Console.WriteLine($"{b.Name} r {r:0.00} {pace} m/s up:   {(ok ? "ok" : "FAILS")} {told}");
                    if (!ok) return;
                    up.Reverse(); up.Add(Round(5.6f, -52f, 0f));
                    ok = b.Follow(up, pace, out told);
                    Console.WriteLine($"{b.Name} r {r:0.00} {pace} m/s down: {(ok ? "ok" : "FAILS")} {told}");
                });
    }
}
