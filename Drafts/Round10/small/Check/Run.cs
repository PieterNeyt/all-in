// Reads the real rooms, runs the real setup on them, and asks what cannot be seen: does everything fit, can both walk in and out, do the rules hold.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEditor;
using UnityEngine;

static class Run
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Mesh[] meshes;
    static int bad;

    static void Say(bool isGood, string what) { if (!isGood) bad++; Console.WriteLine((isGood ? "  ok    " : "  WRONG ") + what); }

    static float[] Floats(JsonElement e) => e.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray();

    static Transform Node(JsonElement n, Transform parent)
    {
        var made = new GameObject(n.GetProperty("name").GetString());
        float[] t = Floats(n.GetProperty("t")), r = Floats(n.GetProperty("r")), s = Floats(n.GetProperty("s"));
        made.transform.SetParent(parent, false);
        (made.transform.localPosition, made.transform.localRotation, made.transform.localScale) = (V(t[0], t[1], t[2]), new Quaternion(r[0], r[1], r[2], r[3]), V(s[0], s[1], s[2]));
        made.activeSelf = n.GetProperty("on").GetBoolean();
        int mesh = n.GetProperty("mesh").GetInt32();
        if (mesh >= 0) { made.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; made.AddComponent<MeshRenderer>().shadowCastingMode = n.GetProperty("shown").GetInt32() == 1 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; }
        foreach (JsonElement k in n.GetProperty("kids").EnumerateArray()) Node(k, made.transform);
        return made.transform;
    }

    static void Boxes(Transform root, JsonElement boxes)
    {
        foreach (JsonElement b in boxes.EnumerateArray())
        {
            float[] m = Floats(b.GetProperty("m")), size = Floats(b.GetProperty("size")), center = Floats(b.GetProperty("center"));
            string trail = b.GetProperty("name").GetString();
            // The puzzles go out of the castle, and what was solid of them.
            if (trail.Contains("Touch") || trail.StartsWith("Game/")) continue;
            IEnumerable<Transform> at = new[] { root };
            foreach (string step in trail.Split('/')) at = at.SelectMany(t => t.children.Where(c => c.name == step)).ToArray();
            Transform best = at.OrderBy(t => (t.localToWorldMatrix.T - V(m[9], m[10], m[11])).magnitude + (t.localToWorldMatrix.X - V(m[0], m[1], m[2])).magnitude).FirstOrDefault() ?? throw new Exception("no " + trail);
            if ((best.localToWorldMatrix.T - V(m[9], m[10], m[11])).magnitude > 0.01f) throw new Exception("not in its place: " + trail);
            var box = best.gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (V(center[0], center[1], center[2]), V(size[0], size[1], size[2]));
        }
    }

    static void Main(string[] args)
    {
        string folder = args[0];
        using JsonDocument world = JsonDocument.Parse(File.ReadAllText(folder + "/world.json"));
        using JsonDocument plans = JsonDocument.Parse(File.ReadAllText(folder + "/all.json"));
        byte[] blob = File.ReadAllBytes(folder + "/meshes.bin");
        meshes = world.RootElement.GetProperty("meshes").EnumerateArray().Select(m =>
        {
            int at = m.GetProperty("at").GetInt32(), count = m.GetProperty("count").GetInt32(), index = m.GetProperty("index").GetInt32();
            var v = new float[count * 18];
            Buffer.BlockCopy(blob, at, v, 0, v.Length * 4);
            var all = new int[index];
            Buffer.BlockCopy(blob, at + v.Length * 4, all, 0, index * 4);
            var mesh = new Mesh { points = new Vector3[count], normals = new Vector3[count], colors = new Color[count], surfaces = new Vector4[count], seconds = new Vector4[count] };
            for (int i = 0; i < count; i++)
            {
                int k = i * 18;
                (mesh.points[i], mesh.normals[i], mesh.colors[i]) = (V(v[k], v[k + 1], v[k + 2]), V(v[k + 3], v[k + 4], v[k + 5]), new Color(v[k + 6], v[k + 7], v[k + 8], v[k + 9]));
                (mesh.surfaces[i], mesh.seconds[i]) = (new Vector4(v[k + 10], v[k + 11], v[k + 12], v[k + 13]), new Vector4(v[k + 14], v[k + 15], v[k + 16], v[k + 17]));
            }
            foreach (JsonElement lod in m.GetProperty("lods").EnumerateArray()) mesh.lods.Add(all.Skip(lod[0].GetInt32()).Take(lod[1].GetInt32()).ToArray());
            mesh.triangles = mesh.lods[0];
            if (count > 0) mesh.RecalculateBounds();
            return mesh;
        }).ToArray();
        foreach (JsonElement m in world.RootElement.GetProperty("models").EnumerateArray()) { Transform made = Node(m, null); AssetDatabase.Made[made.name] = made.gameObject; }
        var rooms = new List<Room>();
        foreach (JsonElement r in world.RootElement.GetProperty("rooms").EnumerateArray())
        {
            Transform root = Node(r, null);
            (root.localPosition, root.localRotation) = (Vector3.zero, Quaternion.identity);
            Boxes(root, r.GetProperty("boxes"));
            var room = root.gameObject.AddComponent<Room>();
            (room.Name, room.Bounds) = (root.name, new Bounds(V(0f, 4f, 0f), V(1f, 8f, 1f)));
            // Not where it was drawn: the setup has to work anywhere.
            root.position = V(rooms.Count * 100f - 300f, -40f * rooms.Count, 17f);
            rooms.Add(room);
            roots.Add(root);
        }

        Console.WriteLine("THE SETUP");
        string report = SmallRoomsSetup.Add(rooms.ToArray(), new GameObject("Viewer").transform);
        Console.WriteLine(report);
        Say(!report.Contains("askew"), "no wall at an angle in a doorway");
        SmallRooms small = SmallRooms;
        foreach (Room room in rooms) room.transform.position = Vector3.zero;

        if (args.Contains("draw")) Export(folder, rooms, small);
        // The hanging is pulled aside before somebody walks in there.
        Discovery hanging = small.Discoveries.First(d => d.Name == "Tapestry");
        Transform rail = hanging.What;
        (Vector3 place, Vector3 size) = (rail.localPosition, rail.localScale);
        (rail.localPosition, rail.localScale) = (hanging.Place, hanging.Size);
        Fit.Check(rooms, small, plans.RootElement, Say);
        (rail.localPosition, rail.localScale) = (place, size);
        Rules.Check(small, Say);
        Cost(rooms, small);
        Console.WriteLine(bad == 0 ? "ALL GOOD" : bad + " WRONG");
    }

    // The setup makes it without a parent, so its handles lead there.
    static SmallRooms SmallRooms => (SmallRooms)Handles().First().Owner;
    static IEnumerable<Handle> Handles() => found ??= roots.SelectMany(r => r.GetComponentsInChildren<Handle>(true)).ToArray();
    static Handle[] found;
    public static readonly List<Transform> roots = new List<Transform>();

    static void Cost(List<Room> rooms, SmallRooms small)
    {
        Console.WriteLine("WHAT IT COSTS (triangles: finest shape)");
        foreach (SmallDoor door in small.Doors)
        {
            var inside = door.Contents.SelectMany(c => c.GetComponentsInChildren<MeshFilter>(true)).ToArray();
            Transform own = door.Way.parent;
            var always = own.name == "Small room" ? own.children.Where(c => c.name == "Small frame" || c.name == "Small leaf").SelectMany(c => c.GetComponentsInChildren<MeshFilter>(true)).ToArray() : new MeshFilter[0];
            Console.WriteLine($"  {door.Name}: always {always.Length} renderers, {always.Sum(f => f.sharedMesh.triangles.Length / 3)} triangles; open {inside.Length} renderers + {door.Contents.Sum(c => c.GetComponentsInChildren<Written>(true).Length)} notes, {inside.Sum(f => f.sharedMesh.triangles.Length / 3)} triangles, {door.Contents.Sum(c => c.GetComponentsInChildren<Light>(true).Length)} lamp");
        }
    }

    static void Export(string folder, List<Room> rooms, SmallRooms small)
    {
        using var file = new BinaryWriter(File.Create(folder + "/made.bin"));
        var head = new List<object>();
        foreach (Room room in rooms)
        {
            var parts = new List<object>();
            foreach (MeshFilter f in room.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null || f.name == "Shadow" || f.GetComponent<MeshRenderer>() == null) continue;
                string trail = f.name;
                for (Transform t = f.transform.parent; t != null && t != room.transform; t = t.parent) trail = t.name + "/" + trail;
                bool isOn = true;
                for (Transform t = f.transform; t != null; t = t.parent) isOn &= t.gameObject.activeSelf;
                Matrix4x4 to = f.transform.localToWorldMatrix;
                int[] tri = f.sharedMesh.triangles;
                parts.Add(new { trail, isOn, at = file.BaseStream.Position, count = tri.Length / 3 });
                foreach (int i in tri) { Vector3 p = to.MultiplyPoint3x4(f.sharedMesh.points[i]); file.Write(p.x); file.Write(p.y); file.Write(p.z); }
                for (int t = 0; t < tri.Length; t += 3)
                {
                    Color c = f.sharedMesh.colors[tri[t]]; Vector4 g = f.sharedMesh.surfaces[tri[t]];
                    float k = 1f + g.z; file.Write(c.r * k); file.Write(c.g * k); file.Write(c.b * k);
                }
            }
            var lamps = room.GetComponentsInChildren<Light>(true).Select(l => { Vector3 p = l.transform.position; return new[] { p.x, p.y, p.z, l.range, l.intensity, l.color.r, l.color.g, l.color.b }; }).ToArray();
            head.Add(new { name = room.name, parts, lamps });
        }
        File.WriteAllText(folder + "/made.json", JsonSerializer.Serialize(head));
    }
}
