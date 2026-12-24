// Draws a whole room from inside, on the processor: the lamps of the plan, shadows of the lamps that throw them, one bounce.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class Scene3
{
    public struct Tri { public Vector3 A, E1, E2, Na, Nb, Nc; public Color Ca, Cb, Cc; public Vector4 Second, Surface; public Vector3 Ra, Rb, Rc, Rn; public string Of; }
    struct Node { public Vector3 Low, High; public int From, Count, Right; }
    public Tri[] Tris; Node[] nodes; int used;
    public Lamp[] Lamps = new Lamp[0];
    public struct Lamp { public Vector3 At, Light, To; public float Range, CosOut, CosIn; public bool HasShadow; }

    public Scene3(IEnumerable<Transform> roots)
    {
        var all = new List<Tri>();
        foreach (Transform root in roots) Gather(root, all, root.name);
        Tris = all.ToArray();
        nodes = new Node[Math.Max(2, Tris.Length * 2)];
        var middles = Tris.Select(t => t.A + (t.E1 + t.E2) / 3f).ToArray();
        var order = Enumerable.Range(0, Tris.Length).ToArray();
        used = 1; Split(0, order, middles, 0, order.Length);
        Tris = order.Select(i => Tris[i]).ToArray();
    }

    static void Gather(Transform node, List<Tri> all, string of)
    {
        if (node.gameObject.isOff) return;
        MeshFilter f = node.GetComponent<MeshFilter>();
        if (f != null)
        {
            Mesh m = f.sharedMesh; Quaternion turn = node.rotation;
            Vector3[] at = m.points.Select(p => node.TransformPoint(p)).ToArray(), way = m.normals.Select(n => turn * n).ToArray();
            for (int i = 0; i < m.triangles.Length; i += 3)
            {
                int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
                all.Add(new Tri { A = at[a], E1 = at[b] - at[a], E2 = at[c] - at[a], Na = way[a], Nb = way[b], Nc = way[c], Ca = m.colors[a], Cb = m.colors[b], Cc = m.colors[c], Second = m.seconds[a], Surface = m.surfaces[a], Ra = m.points[a], Rb = m.points[b], Rc = m.points[c], Rn = m.normals[a], Of = of + "/" + node.name });
            }
        }
        foreach (Transform child in node.children) Gather(child, all, of);
    }

    void Split(int at, int[] order, Vector3[] middles, int from, int count)
    {
        Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity, ml = low, mh = high;
        for (int i = from; i < from + count; i++)
        {
            Tri t = Tris[order[i]]; Vector3 b = t.A + t.E1, c = t.A + t.E2;
            low = Vector3.Min(low, Vector3.Min(t.A, Vector3.Min(b, c))); high = Vector3.Max(high, Vector3.Max(t.A, Vector3.Max(b, c)));
            ml = Vector3.Min(ml, middles[order[i]]); mh = Vector3.Max(mh, middles[order[i]]);
        }
        nodes[at] = new Node { Low = low, High = high, From = from, Count = count };
        if (count <= 4) return;
        Vector3 size = mh - ml; int axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
        Array.Sort(order, from, count, Comparer<int>.Create((x, y) => middles[x][axis].CompareTo(middles[y][axis])));
        int half = count / 2, left = used; used += 2;
        nodes[at].Count = 0; nodes[at].Right = left;
        Split(left, order, middles, from, half); Split(left + 1, order, middles, from + half, count - half);
    }

    static bool Hits(ref Node n, Vector3 from, Vector3 inv, float far)
    {
        float t0 = 0f, t1 = far;
        for (int i = 0; i < 3; i++) { float a = (n.Low[i] - from[i]) * inv[i], b = (n.High[i] - from[i]) * inv[i]; if (a > b) (a, b) = (b, a); if (a > t0) t0 = a; if (b < t1) t1 = b; if (t0 > t1) return false; }
        return true;
    }

    // Sided: triangles only count from the front.
    public int Ray(Vector3 from, Vector3 way, ref float far, out float u, out float v, bool isAny = false, bool isSided = true)
    {
        (u, v) = (0f, 0f); int best = -1; Span<int> stack = stackalloc int[64]; int top = 0; stack[top++] = 0;
        var inv = new Vector3(1f / (way.x == 0f ? 1e-9f : way.x), 1f / (way.y == 0f ? 1e-9f : way.y), 1f / (way.z == 0f ? 1e-9f : way.z));
        while (top > 0)
        {
            ref Node n = ref nodes[stack[--top]];
            if (!Hits(ref n, from, inv, far)) continue;
            if (n.Count == 0) { stack[top++] = n.Right; stack[top++] = n.Right + 1; continue; }
            for (int i = n.From; i < n.From + n.Count; i++)
            {
                ref Tri t = ref Tris[i];
                Vector3 p = Vector3.Cross(way, t.E2); float det = Vector3.Dot(t.E1, p);
                if (isSided ? det < 1e-12f : MathF.Abs(det) < 1e-12f) continue;
                Vector3 s = from - t.A; float a = Vector3.Dot(s, p) / det; if (a < 0f || a > 1f) continue;
                Vector3 q = Vector3.Cross(s, t.E1); float b = Vector3.Dot(way, q) / det; if (b < 0f || a + b > 1f) continue;
                float d = Vector3.Dot(t.E2, q) / det; if (d <= 1e-4f || d >= far) continue;
                (far, u, v, best) = (d, a, b, i); if (isAny) return best;
            }
        }
        return best;
    }

    // Triangles that come within a ball around a place.
    public IEnumerable<int> Near(Vector3 low, Vector3 high)
    {
        var stack = new Stack<int>(); stack.Push(0);
        while (stack.Count > 0)
        {
            Node n = nodes[stack.Pop()];
            if (n.Low.x > high.x || n.High.x < low.x || n.Low.y > high.y || n.High.y < low.y || n.Low.z > high.z || n.High.z < low.z) continue;
            if (n.Count == 0) { stack.Push(n.Right); stack.Push(n.Right + 1); continue; }
            for (int i = n.From; i < n.From + n.Count; i++) yield return i;
        }
    }

    static float Hash(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }
    static float Noise(Vector3 p)
    {
        int i = (int)MathF.Floor(p.x), j = (int)MathF.Floor(p.y), k = (int)MathF.Floor(p.z); float a = p.x - i, b = p.y - j, c = p.z - k; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c);
        float L(float s, float t, float w) => s + (t - s) * w;
        return L(L(L(Hash(i, j, k), Hash(i + 1, j, k), a), L(Hash(i, j + 1, k), Hash(i + 1, j + 1, k), a), b), L(L(Hash(i, j, k + 1), Hash(i + 1, j, k + 1), a), L(Hash(i, j + 1, k + 1), Hash(i + 1, j + 1, k + 1), a), b), c);
    }

    void Look(int hit, float u, float v, bool isFine, out Vector3 albedo, out Vector3 normal, out float gloss, out float glow)
    {
        ref Tri t = ref Tris[hit]; float w = 1f - u - v;
        normal = (t.Na * w + t.Nb * u + t.Nc * v).normalized;
        albedo = new Vector3(t.Ca.r * w + t.Cb.r * u + t.Cc.r * v, t.Ca.g * w + t.Cb.g * u + t.Cc.g * v, t.Ca.b * w + t.Cb.b * u + t.Cc.b * v);
        gloss = t.Surface.x; glow = t.Surface.z;
        int kind = (int)MathF.Round(t.Second.w); if (kind == 0) return;
        var second = new Vector3(t.Second.x, t.Second.y, t.Second.z); float mix = 0.4f;
        if (isFine)
        {
            Vector3 p = t.Ra * w + t.Rb * u + t.Rc * v; float scale = MathF.Abs(t.Surface.w);
            if (kind == 5) { Vector3 q = p * scale; mix = t.Surface.w > 0f ? Noise(new Vector3(q.x * 22f, q.y * 1.4f, q.z * 22f)) : Noise(new Vector3(q.x * (MathF.Abs(t.Rn.x) > 0.6f ? 20f : 1.6f), q.y * 22f, q.z * 20f)); }
            else if (kind == 3 || kind == 4)
            {
                Vector3 n = t.Rn; bool side = MathF.Abs(n.x) > MathF.Abs(n.z); float x = (MathF.Abs(n.y) > 0.7f ? p.x : side ? p.z : p.x) / scale, y = (MathF.Abs(n.y) > 0.7f ? p.z : p.y) / scale * 2f;
                int row = (int)MathF.Floor(y); x += (row & 1) * 0.5f; float fx = x - MathF.Floor(x), fy = y - row; mix = fx < 0.025f || fy < 0.05f ? 1f : 0.2f + 0.5f * Hash((int)MathF.Floor(x), row, 3);
            }
            else mix = Mathf.Clamp01(0.15f + 0.9f * (0.6f * Noise(p * scale * 3f) + 0.4f * Noise(p * scale * 13f)) - 0.1f);
        }
        albedo = Vector3.Lerp(albedo, second, mix * 0.8f);
    }

    Vector3 Lit(Vector3 p, Vector3 n, bool withShadow)
    {
        Vector3 sum = Vector3.zero;
        foreach (Lamp l in Lamps)
        {
            Vector3 way = l.At - p; float far = way.magnitude; if (far > l.Range) continue; way = way / far;
            float lit = Vector3.Dot(n, way); if (lit <= 0f) continue;
            if (l.CosOut > -1f) { float c = Vector3.Dot(way * -1f, l.To); float s = Mathf.Clamp01((c - l.CosOut) / (l.CosIn - l.CosOut)); lit *= s * s; if (lit <= 0f) continue; }
            float edge = far / l.Range; edge = Mathf.Clamp01(1f - edge * edge * edge * edge);
            if (l.HasShadow && withShadow) { float t = far - 0.02f; if (Ray(p + n * 0.01f, way, ref t, out _, out _, true, false) >= 0) continue; }
            sum += l.Light * (lit * edge * edge / (far * far));
        }
        return sum;
    }

    public byte[] Draw(Vector3 from, Vector3 to, float fov, int w, int h, float exposure, int rays = 20)
    {
        Vector3 z = (to - from).normalized, x = Vector3.Cross(Vector3.up, z).normalized, y = Vector3.Cross(z, x); float zoom = h / 2f / MathF.Tan(fov * Mathf.Deg2Rad / 2f);
        var raw = new Vector3[w * h]; var soft = new Vector3[w * h]; var norm = new Vector3[w * h]; var dep = new float[w * h]; var alb = new Vector3[w * h];
        Parallel.For(0, h, j =>
        {
            var random = new System.Random(j * 7919 + 1);
            for (int i = 0; i < w; i++)
            {
                Vector3 way = (z * zoom + x * (i - w / 2f + 0.5f) + y * (h / 2f - j - 0.5f)).normalized; float far = 100f; int at = j * w + i;
                int hit = Ray(from, way, ref far, out float u, out float v); if (hit < 0) { dep[at] = -1f; continue; }
                Look(hit, u, v, true, out Vector3 a, out Vector3 n, out float gloss, out float glow); Vector3 p = from + way * far;
                (norm[at], dep[at], alb[at]) = (n, far, a);
                Vector3 light = Lit(p, n, true), side = Vector3.Cross(MathF.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up, n).normalized, up = Vector3.Cross(n, side), around = Vector3.zero;
                for (int k = 0; k < rays; k++)
                {
                    float r = MathF.Sqrt((float)random.NextDouble()), turn = (float)random.NextDouble() * 6.28318f; Vector3 d = side * (r * MathF.Cos(turn)) + up * (r * MathF.Sin(turn)) + n * MathF.Sqrt(1f - r * r);
                    float f = 40f; int other = Ray(p + n * 0.004f, d, ref f, out float uu, out float vv, false, false); if (other < 0) continue;
                    Look(other, uu, vv, false, out Vector3 b, out Vector3 m, out _, out float shine); if (Vector3.Dot(m, d) > 0f) m = -m;
                    around += Vector3.Scale(b, Lit(p + d * f, m, true) * 1.35f + Vector3.one * MathF.Min(shine, 2f));
                }
                raw[at] = Vector3.Scale(a, light) + a * glow; soft[at] = around / rays;
            }
        });
        // The noise of the bounce goes out over places that lie alike.
        var done = new Vector3[w * h];
        Parallel.For(0, h, j =>
        {
            for (int i = 0; i < w; i++)
            {
                int at = j * w + i; if (dep[at] < 0f) continue; Vector3 sum = Vector3.zero; float all = 0f;
                for (int b = -4; b <= 4; b++) for (int a = -4; a <= 4; a++)
                    { int q = i + a, r = j + b; if (q < 0 || r < 0 || q >= w || r >= h) continue; int o = r * w + q; if (dep[o] < 0f) continue; float s = MathF.Max(0f, Vector3.Dot(norm[at], norm[o])); s = s * s * s * s / (1f + 400f * MathF.Abs(dep[at] - dep[o]) / dep[at] * 0.2f); sum += soft[o] * s; all += s; }
                done[at] = raw[at] + Vector3.Scale(alb[at], sum / MathF.Max(all, 1e-5f));
            }
        });
        var bytes = new byte[w * h * 3];
        for (int i = 0; i < w * h; i++) for (int c = 0; c < 3; c++) { float v = done[i][c] * exposure; v = Mathf.Clamp01(v * (2.51f * v + 0.03f) / (v * (2.43f * v + 0.59f) + 0.14f)); v = v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f; bytes[i * 3 + c] = (byte)(v * 255f + 0.5f); }
        return bytes;
    }
}

public static class Png
{
    public static void Sheet(string file, int columns, int w, int h, IList<byte[]> all)
    {
        int rows = (all.Count + columns - 1) / columns; var whole = new byte[columns * w * rows * h * 3];
        for (int i = 0; i < all.Count; i++) for (int y = 0; y < h; y++) Buffer.BlockCopy(all[i], y * w * 3, whole, ((i / columns * h + y) * columns * w + i % columns * w) * 3, w * 3);
        Save(file, whole, columns * w, rows * h);
    }
    public static void Save(string file, byte[] rgb, int w, int h)
    {
        var raw = new MemoryStream();
        using (var zip = new ZLibStream(raw, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { zip.WriteByte(0); zip.Write(rgb, y * w * 3, w * 3); }
        using var o = File.Create(file);
        void Big(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        void Chunk(string kind, byte[] data)
        {
            Big(o, (uint)data.Length); byte[] all = System.Text.Encoding.ASCII.GetBytes(kind).Concat(data).ToArray(); o.Write(all); uint crc = 0xffffffff;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ crc >> 1 : crc >> 1; } Big(o, ~crc);
        }
        o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var head = new MemoryStream(); Big(head, (uint)w); Big(head, (uint)h); head.Write(new byte[] { 8, 2, 0, 0, 0 });
        Chunk("IHDR", head.ToArray()); Chunk("IDAT", raw.ToArray()); Chunk("IEND", new byte[0]);
    }
}
