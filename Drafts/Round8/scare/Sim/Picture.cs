using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;

// Draws meshes without the editor. What Unity leaves out because it looks away is left out here too; magenta shines through where a back is open.
public class Picture
{
    // The lamps: place, colour, and how far they come. And what is there without them.
    public static (Vector3 at, Vector3 color, float range)[] Lamps = new (Vector3, Vector3, float)[0];
    public static Vector3 Dark = new Vector3(0.02f, 0.022f, 0.03f);
    readonly int wide, high;
    readonly float[] depth;
    readonly Vector3[] light;

    public Picture(int wide, int high)
    {
        (this.wide, this.high) = (wide, high);
        (depth, light) = (new float[wide * high], new Vector3[wide * high]);
        Array.Fill(depth, float.MaxValue);
        Array.Fill(light, new Vector3(0.004f, 0.004f, 0.006f));
    }

    public void Draw(Transform root, Vector3 eye, Vector3 at, float lens, bool hidesHead = false)
    {
        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>())
        {
            if (!part.GetComponent<MeshRenderer>().enabled) continue;
            if (hidesHead && IsBelow(part.transform, "Head")) continue;
            Transform t = part.transform;
            Draw(part.sharedMesh, Matrix4x4.TRS(t.position, t.rotation, t.lossyScale), eye, at, lens);
        }
    }

    static bool IsBelow(Transform t, string name) => t != null && (t.name == name || IsBelow(t.parent, name));

    public void Draw(Mesh mesh, Matrix4x4 place, Vector3 eye, Vector3 at, float lens)
    {
        Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(at - eye));
        float scale = high / 2f / Mathf.Tan(lens / 2f * Mathf.Deg2Rad);
        int count = mesh.vertices.Length;
        var world = new Vector3[count]; var normals = new Vector3[count]; var seen = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            world[i] = place.MultiplyPoint3x4(mesh.vertices[i]);
            normals[i] = place.Normal(mesh.normals[i]);
            seen[i] = back * (world[i] - eye);
        }
        for (int k = 0; k < mesh.triangles.Length; k += 3)
        {
            int a = mesh.triangles[k], b = mesh.triangles[k + 1], c = mesh.triangles[k + 2];
            if (seen[a].z < 0.03f || seen[b].z < 0.03f || seen[c].z < 0.03f) continue;
            bool isBack = Vector3.Dot(Vector3.Cross(world[b] - world[a], world[c] - world[a]), world[a] - eye) >= 0f;
            Vector2 P(int i) => new Vector2(wide / 2f + seen[i].x / seen[i].z * scale, high / 2f - seen[i].y / seen[i].z * scale);
            Vector2 p = P(a), q = P(b), r = P(c);
            float area = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            if (MathF.Abs(area) < 1e-6f) continue;
            int left = Mathf.Max(0, (int)Mathf.Min(p.x, Mathf.Min(q.x, r.x))), right = Mathf.Min(wide - 1, (int)Mathf.Max(p.x, Mathf.Max(q.x, r.x)) + 1);
            int top = Mathf.Max(0, (int)Mathf.Min(p.y, Mathf.Min(q.y, r.y))), low = Mathf.Min(high - 1, (int)Mathf.Max(p.y, Mathf.Max(q.y, r.y)) + 1);
            for (int y = top; y <= low; y++)
                for (int x = left; x <= right; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float u = ((q.x - px) * (r.y - py) - (q.y - py) * (r.x - px)) / area, v = ((r.x - px) * (p.y - py) - (r.y - py) * (p.x - px)) / area, w = 1f - u - v;
                    if (u < 0f || v < 0f || w < 0f) continue;
                    float z = 1f / (u / seen[a].z + v / seen[b].z + w / seen[c].z);
                    int cell = y * wide + x;
                    if (z >= depth[cell]) continue;
                    depth[cell] = z;
                    if (isBack) { light[cell] = new Vector3(0.01f, 0.01f, 0.01f); continue; }
                    Vector3 n = (normals[a] * u + normals[b] * v + normals[c] * w).normalized, look = (world[a] - eye).normalized;
                    Color d = mesh.colors[a];
                    Vector3 on = world[a] * u + world[b] * v + world[c] * w, sum = Dark;
                    float gloss = mesh.surfaces[a].x, shine = 0f;
                    foreach ((Vector3 at0, Vector3 color, float range) in Lamps)
                    {
                        Vector3 to = at0 - on; float far = to.magnitude; to = to / far;
                        float fade = 1f / (0.05f + far * far) * MathF.Pow(Mathf.Clamp01(1f - MathF.Pow(far / range, 4f)), 2f);
                        sum += color * (fade * Mathf.Max(0f, Vector3.Dot(n, to)));
                        shine += fade * MathF.Pow(Mathf.Max(0f, Vector3.Dot(n, (to - look).normalized)), 8f + gloss * 160f) * gloss * 1.2f;
                    }
                    light[cell] = new Vector3(d.r * sum.x + shine, d.g * sum.y + shine * 0.85f, d.b * sum.z + shine * 0.65f);
                }
        }
    }

    public static Picture Join(Picture[] parts, int columns)
    {
        int w = parts[0].wide, h = parts[0].high;
        var all = new Picture(w * columns, h * ((parts.Length + columns - 1) / columns));
        for (int i = 0; i < parts.Length; i++)
            for (int y = 0; y < h; y++) Array.Copy(parts[i].light, y * w, all.light, (i / columns * h + y) * all.wide + i % columns * w, w);
        return all;
    }

    static float Tone(float x) => x <= 0f ? 0f : x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f);

    public void Save(string path)
    {
        var raw = new byte[(wide * 3 + 1) * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
                for (int k = 0; k < 3; k++) raw[y * (wide * 3 + 1) + 1 + x * 3 + k] = (byte)(Mathf.Clamp01(MathF.Pow(Tone(light[y * wide + x][k]), 1f / 2.2f)) * 255f);
        using var file = File.Create(path);
        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string name, byte[] data)
        {
            var all = new byte[data.Length + 4];
            for (int i = 0; i < 4; i++) all[i] = (byte)name[i];
            data.CopyTo(all, 4);
            uint crc = 0xffffffff;
            foreach (byte one in all) { crc ^= one; for (int i = 0; i < 8; i++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1; }
            file.Write(Big(data.Length)); file.Write(all); file.Write(Big((int)~crc));
        }
        static byte[] Big(int n) => new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n };
        var head = new List<byte>(); head.AddRange(Big(wide)); head.AddRange(Big(high)); head.AddRange(new byte[] { 8, 2, 0, 0, 0 });
        Chunk("IHDR", head.ToArray());
        var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) z.Write(raw);
        Chunk("IDAT", packed.ToArray());
        Chunk("IEND", Array.Empty<byte>());
    }
}
