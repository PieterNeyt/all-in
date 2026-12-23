using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
// How far the walls and things of every room stand out beside every port: the free places for what belongs to the seam.
static class Clear
{
    public static void Run()
    {
        foreach (Type t in new[] { typeof(Kitchen), typeof(TortureRoom), typeof(PortraitGallery), typeof(ChairRoom), typeof(ClockRoom), typeof(Bedroom), typeof(Library), typeof(BathHouse) }) One(t.Name, (RoomPlan)t.GetField("Plan").GetValue(null), () => (GameObject)t.GetMethod("Build", Type.EmptyTypes).Invoke(null, null), () => (GameObject[])t.GetMethod("Things", Type.EmptyTypes).Invoke(null, null));
        foreach (Type t in typeof(Shared).Assembly.GetTypes().Where(t => t.GetField("Plan")?.FieldType == typeof(RoomPlan) && (t.Name.Contains("orridor")))) One(t.Name, (RoomPlan)t.GetField("Plan").GetValue(null), () => (GameObject)t.GetMethod("Build", Type.EmptyTypes).Invoke(null, null), () => (GameObject[])t.GetMethod("Things", Type.EmptyTypes).Invoke(null, null));
    }
    static void One(string name, RoomPlan plan, Func<GameObject> build, Func<GameObject[]> things)
    {
        var tris = new List<(Vector3 a, Vector3 b, Vector3 c)>();
        void Take(GameObject g, Vector3 at, float turn)
        {
            Quaternion q = Quaternion.Euler(0, turn, 0);
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>()) { var p = f.sharedMesh.points.Select(v => at + q * f.transform.TransformPoint(v)).ToArray(); var i = f.sharedMesh.triangles; for (int k = 0; k < i.Length; k += 3) tris.Add((p[i[k]], p[i[k + 1]], p[i[k + 2]])); }
        }
        try { Take(build(), default, 0); foreach (var g in things()) { } foreach (var s in plan.Things) if (UnityEditor.AssetDatabase.Made.TryGetValue(s.Name, out var g)) Take(g, s.At, s.Turn); else Console.WriteLine("  no " + s.Name); }
        catch (Exception e) { Console.WriteLine(name + " " + (e.InnerException ?? e).Message); }
        foreach (var port in plan.Ports)
        {
            Quaternion back = Quaternion.Inverse(Quaternion.Euler(0, port.Turn, 0));
            var near = tris.Select(t => (a: back * (t.a - port.At), b: back * (t.b - port.At), c: back * (t.c - port.At))).Where(t => Mathf.Min(t.a.z, Mathf.Min(t.b.z, t.c.z)) < -0.4f && Mathf.Max(t.a.z, Mathf.Max(t.b.z, t.c.z)) > -1.1f).ToArray();
            Console.WriteLine($"{name} {port.Name}   (cm in front of the wall; x -2.0 -1.8 -1.6 | -1.2 -0.6 0 0.6 1.2 | 1.6 1.8 2.0)");
            foreach (float y in new[] { 4.2f, 4f, 3.85f, 3.5f, 3f, 2.5f, 2f, 1.5f, 1f, 0.5f, 0.1f })
                Console.WriteLine($"  {y:0.00} " + string.Join(" ", new[] { -2f, -1.8f, -1.6f, 99f, -1.2f, -0.6f, 0f, 0.6f, 1.2f, 99f, 1.6f, 1.8f, 2f }.Select(x => { if (x > 50f) return " |"; float d = Depth(near, x, y); return d > 9f ? "   ." : $"{(-0.5f - d) * 100f,4:0}"; })));
        }
    }
    static float Depth((Vector3 a, Vector3 b, Vector3 c)[] near, float x, float y)
    {
        float best = 99f;
        foreach (var (a, b, c) in near)
        {
            float w = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (MathF.Abs(w) < 1e-9f) continue;
            float u = ((x - a.x) * (c.y - a.y) - (y - a.y) * (c.x - a.x)) / w, v = ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x)) / w;
            if (u < 0f || v < 0f || u + v > 1f) continue;
            float z = a.z + (b.z - a.z) * u + (c.z - a.z) * v;
            if (z > -1.1f && z < best) best = z;
        }
        return best;
    }
}
