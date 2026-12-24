// The real LampShadows, with just enough of Unity around it, on a walk through the great hall. Never more than one lamp all around and two spots, and no jump in strength.
using System;
using System.Linq;
using UnityEngine;
namespace UnityEngine
{
    public struct Vector3 { public float x, y, z; public Vector3(float a, float b, float c) => (x, y, z) = (a, b, c); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public float sqrMagnitude => x * x + y * y + z * z; }
    public class Transform { public Vector3 position; public Vector3 InverseTransformPoint(Vector3 p) => p; }
    public class MonoBehaviour { }
    public enum LightShadows { None, Hard, Soft }
    public enum LightType { Spot, Directional, Point }
    public class Light { public string name; public LightShadows shadows; public LightType type; public bool enabled = true; public float intensity, shadowStrength = 1f; public Transform transform = new Transform(); }
    public struct Bounds { public Vector3 min, max; public bool Contains(Vector3 p) => p.x >= min.x && p.x <= max.x && p.y >= min.y && p.y <= max.y && p.z >= min.z && p.z <= max.z; }
    public static class Time { public static float deltaTime = 1f / 120f; }
    public static class Mathf { public static float Max(float a, float b) => Math.Max(a, b); public static float Min(float a, float b) => Math.Min(a, b); }
}
public class Room { public Light[] Lamps; public bool IsShown = true; public Bounds Bounds; public Transform transform = new Transform(); }
static class Sim
{
    static Light L(string n, LightType t, float x, float y, float z, float p) => new Light { name = n, type = t, shadows = LightShadows.Soft, intensity = p, transform = new Transform { position = new Vector3(x, y, z) } };
    static void Main()
    {
        var hall = new Room { Bounds = new Bounds { min = new Vector3(-13, 0, 0), max = new Vector3(13, 14, 27) }, Lamps = new[] { L("Moon L", LightType.Spot, -7.7f, 10.2f, .7f, 190), L("Moon R", LightType.Spot, 7.7f, 10.2f, .7f, 190), L("Chandelier", LightType.Point, 0, 8.3f, 9, 150), L("Cloak", LightType.Point, 0, 2.75f, 24.6f, 24), L("Clock", LightType.Point, 0, 7.2f, 23.6f, 12) } };
        var corridor = new Room { Bounds = new Bounds { min = new Vector3(3, 5, 27), max = new Vector3(8, 11, 39) }, Lamps = new[] { L("Lantern", LightType.Point, 5.5f, 9.1f, 33, 15) } };
        var eye = new Transform(); var it = new LampShadows { Rooms = new[] { hall, null, corridor }, Viewer = eye };
        object Call(string m) => typeof(LampShadows).GetMethod(m, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(it, null);
        Call("Awake"); Light[] all = hall.Lamps.Concat(corridor.Lamps).ToArray();
        Vector3[] way = { new(0, 1.7f, 1), new(0, 1.7f, 11), new(6, 1.7f, 18), new(1, 1.7f, 24), new(6, 1.7f, 18), new(0, 1.7f, 11), new(0, 7.1f, 23), new(5.5f, 7.1f, 26), new(5.5f, 7.1f, 34), new(5.5f, 7.1f, 26) };
        string was = ""; float t = 0, jump = 0; int around = 0, spots = 0, swaps = 0;
        for (int i = 0; i + 1 < way.Length; i++) for (int k = 0; k < 480; k++)
        {
            float f = k / 480f; eye.position = new Vector3(way[i].x + (way[i + 1].x - way[i].x) * f, way[i].y + (way[i + 1].y - way[i].y) * f, way[i].z + (way[i + 1].z - way[i].z) * f);
            float[] before = all.Select(l => l.shadows == LightShadows.None ? 0 : l.shadowStrength).ToArray();
            Call("Update"); t += Time.deltaTime;
            for (int j = 0; j < all.Length; j++) jump = Math.Max(jump, Math.Abs(before[j] - (all[j].shadows == LightShadows.None ? 0 : all[j].shadowStrength)));
            around = Math.Max(around, all.Count(l => l.type == LightType.Point && l.shadows != LightShadows.None)); spots = Math.Max(spots, all.Count(l => l.type == LightType.Spot && l.shadows != LightShadows.None));
            string now = string.Join(", ", all.Where(l => l.shadows != LightShadows.None).Select(l => l.name));
            if (now != was) { Console.WriteLine($"{t,5:0.0} s at {eye.position.x:0.0} {eye.position.y:0.0} {eye.position.z:0.0}: {now}"); swaps++; } was = now;
        }
        long memory = GC.GetAllocatedBytesForCurrentThread(); var update = (Action)Delegate.CreateDelegate(typeof(Action), it, typeof(LampShadows).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)); long b0 = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) update(); long b1 = GC.GetAllocatedBytesForCurrentThread();
        Console.WriteLine($"most at once: all around {around}, spots {spots}; largest step in strength in one frame {jump:0.000}; {b1 - b0} bytes in 1000 frames");
    }
}
