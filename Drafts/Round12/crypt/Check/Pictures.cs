using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Pictures from any place, graded as the game does it (the numbers of Round11/bright/Check/Views.cs), and the room from above without its vault.
public static partial class Tool
{
    const float Exposure = 1.6245f, Mist = 0.012f, Gain = 8f, Least = 0.9f;

    static float Aces(float x) => Mathf.Clamp01(x * (278.5085f * x + 10.7772f) / (x * (293.6045f * x + 88.7122f) + 80.6889f));
    static float Screen(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;

    static Vector3 Shown(Vector3 c)
    {
        c *= Exposure;
        float grey = 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;
        c = Vector3.one * grey + (c - Vector3.one * grey) * 0.82f;
        Vector3 a = V(0.6131f * c.x + 0.3395f * c.y + 0.0474f * c.z, 0.0702f * c.x + 0.9164f * c.y + 0.0134f * c.z, 0.0206f * c.x + 0.1096f * c.y + 0.8698f * c.z);
        a = V(Aces(a.x), Aces(a.y), Aces(a.z));
        float y = 0.2722f * a.x + 0.6741f * a.y + 0.0537f * a.z;
        a = Vector3.one * y + (a - Vector3.one * y) * 0.93f;
        Vector3 r = V(1.7051f * a.x - 0.6218f * a.y - 0.0833f * a.z, -0.1303f * a.x + 1.1408f * a.y - 0.0105f * a.z, -0.024f * a.x - 0.129f * a.y + 1.153f * a.z);
        return V(Screen(Mathf.Clamp01(r.x)), Screen(Mathf.Clamp01(r.y)), Screen(Mathf.Clamp01(r.z)));
    }

    static void Views(string folder, string[] orders)
    {
        foreach (string order in orders)
        {
            string[] p = order.Split(':');
            if (p[0] == "check") Places();
            else if (p[0] == "above") Draw(folder, "above", 1100, 900, (x, y) => (V((x - 550) / 68f, 2.38f, (450 - y) / 68f), Vector3.down), false, 1.6f);
            else
            {
                Vector3 from = P(p[1]), f = (P(p[2]) - from).normalized, r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r);
                const int wide = 960, high = 540;
                float k = MathF.Tan((p.Length > 3 ? N(p[3]) : 68f) / 2f * Mathf.Deg2Rad) / (high / 2f);
                Draw(folder, p[0], wide, high, (x, y) => (from, (f + r * ((x - wide / 2f) * k) + u * ((high / 2f - y) * k)).normalized), p.Length > 4, 1f);
                InView(p[0], from, f, r, u, k * high / 2f, k * wide / 2f);
            }
        }
    }

    static void Draw(string folder, string name, int wide, int high, Func<float, float, (Vector3 from, Vector3 way)> ray, bool isLast, float brighter)
    {
        var pixels = new byte[wide * high * 3];
        var light = new float[wide * high];
        Parallel.For(0, high, y =>
        {
            for (int x = 0; x < wide; x++)
            {
                int i = y * wide + x;
                Vector3 c = Vector3.zero;
                foreach ((float dx, float dy) in new[] { (0.25f, 0.3f), (0.75f, 0.7f) }) c += See(ray(x + dx, y + dy), isLast) * (0.5f * brighter);
                float vx = ((x + 0.5f) / wide - 0.5f) * 1.2f, vy = ((y + 0.5f) / high - 0.5f) * 1.2f;
                c = Shown(c) * MathF.Pow(Mathf.Clamp01(1f - vx * vx - vy * vy), 0.18f);
                (pixels[i * 3], pixels[i * 3 + 1], pixels[i * 3 + 2]) = ((byte)(c.x * 255f), (byte)(c.y * 255f), (byte)(c.z * 255f));
                light[i] = (0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z) * 100f;
            }
        });
        Save(Path.Combine(folder, name + ".png"), wide, high, pixels);
        Array.Sort(light);
        Console.WriteLine($"{name,-10} mean {light.Average():0.0} median {light[light.Length / 2]:0.0} light {light[light.Length * 9 / 10]:0.0} black {100f * light.Count(l => l < 2f) / light.Length:0}%");
    }

    // Last: 20 s before the hour, as bright measured it: the lamps nearly out, little thrown back.
    static Vector3 See((Vector3 from, Vector3 way) ray, bool isLast)
    {
        if (!Rays.Shoot(ray.from, ray.way, 200f, out RoomRays.Hit hit)) return Vector3.zero;
        Color c = Rays.Color[hit.Side];
        Vector3 n = Rays.Normal[hit.Side], at = ray.from + ray.way * hit.Far;
        if (hit.IsBack) n = -n;
        at += n * 0.004f;
        Vector3 bounced = bounce.Arriving(at, n) * 1.3f, direct = Lit(at, n) - bounced;
        Vector3 around = (bounced * Gain + V(1f, 1.1f, 1.3f) * Least * (0.75f + 0.25f * n.y)) * (isLast ? 0.5f : 1f);
        float even = 0.2126f * around.x + 0.7152f * around.y + 0.0722f * around.z;
        around = Vector3.Lerp(around, V(0.89f, 1f, 1.26f) * even, Mathf.Lerp(0.65f, 0.3f, Mathf.Clamp01(even * 5f)));
        Vector3 seen = Vector3.Scale(V(c.r, c.g, c.b) * 0.83f, around * 0.75f + direct * (isLast ? 0.1f : 1f) + Vector3.one * Rays.Glow[hit.Side] * (isLast ? 0.1f : 1f));
        return Vector3.Lerp(Vector3.one * 0.011f, seen, MathF.Exp(-Mist * hit.Far));
    }

    // Every part of which the box is in view counts whole, as the graphics card gets it.
    static void InView(string name, Vector3 from, Vector3 f, Vector3 r, Vector3 u, float tall, float wide)
    {
        int seen = 0, all = 0, drawn = 0;
        foreach (MeshFilter part in Root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = part.sharedMesh;
            int count = mesh.GetIndexCount(0, 0) / 3;
            all += count;
            Bounds own = part.sharedMesh.bounds;
            Vector3[] corners = Enumerable.Range(0, 8).Select(i => part.transform.TransformPoint(own.center + Vector3.Scale(own.extents, V(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))) - from).ToArray();
            bool IsOut(Func<Vector3, float> side) => corners.All(c => side(c) < 0f);
            if (IsOut(c => Vector3.Dot(c, f)) || IsOut(c => Vector3.Dot(c, f) * wide - Vector3.Dot(c, r)) || IsOut(c => Vector3.Dot(c, f) * wide + Vector3.Dot(c, r)) || IsOut(c => Vector3.Dot(c, f) * tall - Vector3.Dot(c, u)) || IsOut(c => Vector3.Dot(c, f) * tall + Vector3.Dot(c, u))) continue;
            seen += count;
            // Every level of Slim is twice as rough as the one before, and comes where that is one pixel.
            Vector3 eye = part.transform.InverseTransformPoint(from), near = Vector3.Max(own.center - own.extents, Vector3.Min(own.center + own.extents, eye));
            float far = Mathf.Max(0.1f, (eye - near).magnitude), error = Slim.Fine(own.size.magnitude) * 2f;
            int level = 0;
            while (mesh.lods != null && level < mesh.lods.Length - 1 && error < far * 0.00107f) (level, error) = (level + 1, error * 2f);
            drawn += mesh.lods == null ? count : (int)mesh.lods[level].indexCount / 3;
        }
        Console.WriteLine($"{name,-10} {seen:N0} triangles in view at their finest, of {all:N0}; about {drawn:N0} with the levels for far away");
    }
}
