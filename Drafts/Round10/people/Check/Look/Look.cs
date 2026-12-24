// Draws the five and measures them, on the processor. The patterns are the ones of Clay.shader. look <folder> <what ...>
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

static class Look
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    class Corner { public Vector3 At, Normal, Rest, RestNormal; public Color Tint; public Vector4 Surface, Second; }

    struct Lamp { public Vector3 At, Light; public float[] Depth; public Vector3 X, Y, Z; public float Zoom; }

    class Mood { public Vector3 Sky, Ground, Back; public (Vector3 at, Vector3 light)[] Lamps; public float Exposure = 1f; }

    // Warm: a wall lamp close by and what the room throws back. Dark: a lamp far down the corridor and some night from behind.
    static readonly Dictionary<string, Mood> Moods = new Dictionary<string, Mood>
    {
        ["warm"] = new Mood { Sky = V(0.075f, 0.055f, 0.045f), Ground = V(0.05f, 0.03f, 0.018f), Back = V(0.03f, 0.019f, 0.013f), Lamps = new[] { (V(-1.6f, 2.5f, 2.2f), V(1f, 0.62f, 0.32f) * 14f), (V(2.2f, 2.2f, -1.6f), V(0.45f, 0.55f, 0.8f) * 4f) } },
        ["dark"] = new Mood { Sky = V(0.014f, 0.016f, 0.024f), Ground = V(0.007f, 0.006f, 0.006f), Back = V(0.004f, 0.0035f, 0.004f), Lamps = new[] { (V(2.4f, 1.9f, 2.6f), V(1f, 0.55f, 0.25f) * 2.6f), (V(-2f, 2.6f, -2f), V(0.35f, 0.5f, 0.85f) * 4.5f) } },
        ["even"] = new Mood { Sky = V(0.5f, 0.5f, 0.5f), Ground = V(0.25f, 0.25f, 0.25f), Back = V(0.12f, 0.12f, 0.12f), Lamps = new[] { (V(-1.5f, 3f, 3f), V(1f, 1f, 1f) * 16f) } },
    };

    static List<Corner> corners;

    static void Gather(Transform node, bool isAll)
    {
        if (node.gameObject.isOff) return;
        MeshFilter f = node.GetComponent<MeshFilter>();
        if (f != null)
        {
            Mesh m = f.sharedMesh;
            Quaternion turn = node.rotation;
            Vector3 scale = node.localScale; // only the parents of small things are stretched
            for (Transform up = node.parent; up != null; up = up.parent) scale = Vector3.Scale(scale, up.localScale);
            var own = new Corner[m.points.Length];
            for (int i = 0; i < own.Length; i++)
            {
                Vector3 n = m.normals[i];
                own[i] = new Corner { At = Point(node, m.points[i]), Normal = (turn * V(n.x / scale.x, n.y / scale.y, n.z / scale.z)).normalized, Rest = m.points[i], RestNormal = n, Tint = m.colors[i], Surface = m.surfaces[i], Second = m.seconds[i] };
            }
            foreach (int i in m.triangles) corners.Add(own[i]);
        }
        foreach (Transform child in node.children) Gather(child, isAll);
    }

    static Vector3 Point(Transform node, Vector3 p)
    {
        for (; node != null; node = node.parent) p = node.localPosition + node.localRotation * Vector3.Scale(p, node.localScale);
        return p;
    }

    static float Hash(Vector3 p)
    {
        float F(float v) => v - MathF.Floor(v);
        p = V(F(p.x * 0.3183099f + 0.1f), F(p.y * 0.3183099f + 0.1f), F(p.z * 0.3183099f + 0.1f)) * 17f;
        return F(p.x * p.y * p.z * (p.x + p.y + p.z));
    }

    static float Noise(Vector3 p)
    {
        Vector3 i = V(MathF.Floor(p.x), MathF.Floor(p.y), MathF.Floor(p.z)), f = p - i;
        f = V(f.x * f.x * (3f - 2f * f.x), f.y * f.y * (3f - 2f * f.y), f.z * f.z * (3f - 2f * f.z));
        float L(float a, float b, float t) => a + (b - a) * t;
        return L(L(L(Hash(i), Hash(i + V(1, 0, 0)), f.x), L(Hash(i + V(0, 1, 0)), Hash(i + V(1, 1, 0)), f.x), f.y), L(L(Hash(i + V(0, 0, 1)), Hash(i + V(1, 0, 1)), f.x), L(Hash(i + V(0, 1, 1)), Hash(i + V(1, 1, 1)), f.x), f.y), f.z);
    }

    static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

    static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }

    // Pixel: how many metres in one.
    static void Pattern(int kind, Vector3 p, Vector3 n, float facing, float pixel, Vector4 second, ref Color albedo, ref float gloss, ref float metal, out float height, float scale)
    {
        float Near(float v) => Mathf.Clamp01(2f - 4f * v);
        var dark = new Color(second.x, second.y, second.z);
        height = 0f;
        if (kind == 1)
        {
            Vector3 q = p * scale;
            var cell = new Vector2(q.x + q.z * 0.6f, q.y);
            cell.x += 0.5f * (MathF.Abs(MathF.Floor(cell.y)) % 2f);
            var id = new Vector2(MathF.Floor(cell.x), MathF.Floor(cell.y));
            Vector2 f = cell - id - new Vector2(0.5f, 0.5f);
            float angle = MathF.Atan2(f.y, f.x) + Hash(V(id.x, id.y, 3f)) * 6f;
            albedo = Mix(albedo, dark, Smooth(0f, MathF.Max(pixel * scale, 1e-4f) * 1.5f, 0.27f + 0.11f * MathF.Cos(angle * 5f) - f.magnitude));
        }
        else if (kind == 6)
        {
            Vector3 a = V(MathF.Abs(n.x), MathF.Abs(n.y), MathF.Abs(n.z));
            bool isTop = a.y > MathF.Max(a.x, a.z), isSide = a.x > a.z;
            Vector2 q = (isTop ? new Vector2(p.x, p.z) : isSide ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * (scale * 110f);
            float close = Near(pixel * scale * 110f);
            float tx = MathF.Abs(MathF.Sin(q.x * MathF.PI)), ty = MathF.Abs(MathF.Sin(q.y * MathF.PI));
            float ox = 0.7f + 0.3f * MathF.Cos((q.y + MathF.Floor(q.x)) * MathF.PI), oy = 0.7f + 0.3f * MathF.Cos((q.x + MathF.Floor(q.y)) * MathF.PI + MathF.PI);
            float weave = Mathf.Lerp(0.6f, MathF.Max(tx * ox, ty * oy), close), worn = Noise(p * scale * 2.3f), nap = Noise(p * scale * 9f + V(3, 3, 3));
            albedo = Mix(dark, albedo, Mathf.Clamp01(0.45f + 0.35f * worn + 0.25f * nap + 0.15f * (weave - 0.6f)));
            float rim = MathF.Pow(1f - facing, 2.5f);
            albedo = new Color(albedo.r + rim * (albedo.r * 1.2f + 0.015f), albedo.g + rim * (albedo.g * 1.2f + 0.015f), albedo.b + rim * (albedo.b * 1.2f + 0.015f));
            gloss *= 0.55f;
            height = weave * 0.0005f * close / scale + nap * 0.002f / scale;
        }
        else if (kind == 7)
        {
            float close = Near(pixel * scale * 55f), fold = 0.4f;
            if (close > 0f)
            {
                Vector3 q = p * scale * 34f - V(0.5f, 0.5f, 0.5f), i = V(MathF.Floor(q.x), MathF.Floor(q.y), MathF.Floor(q.z)), f = q - i;
                float nearest = 9f, next = 9f;
                float F(float v) => v - MathF.Floor(v);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = V(k & 1, (k >> 1) & 1, k >> 2);
                    float own = Hash(i + corner);
                    Vector3 away = corner + V(F(own) - 0.5f, F(own * 7.13f) - 0.5f, F(own * 43.7f) - 0.5f) * 0.7f - f;
                    float far = away.sqrMagnitude;
                    next = MathF.Min(next, MathF.Max(far, nearest));
                    nearest = MathF.Min(nearest, far);
                }
                fold = Mathf.Lerp(fold, 1f - Smooth(0f, 0.42f, MathF.Sqrt(next) - MathF.Sqrt(nearest)), close);
            }
            float worn = Noise(p * scale * 2.6f);
            albedo = Mix(albedo * Mathf.LerpUnclamped(0.85f, 1.2f, worn), dark, Mathf.Clamp01(fold * 0.32f + 0.3f * (1f - worn)));
            gloss = Mathf.Clamp01(gloss * (Mathf.Lerp(0.75f, 1.25f, worn) - 0.5f * fold));
            height = -0.0013f * fold * close / scale;
        }
        else if (kind == 8)
        {
            Vector3 q = p * scale;
            float large = Noise(q * 3.5f), small = Mathf.Lerp(0.5f, Noise(q * 14f), Near(pixel * scale * 14f)), dull = Smooth(0.42f, 0.72f, large * 0.68f + small * 0.32f);
            albedo = Mix(albedo, dark, dull * 0.75f);
            metal *= 1f - 0.45f * dull;
            gloss = Mathf.Clamp01(gloss * (1.08f - 0.45f * dull - 0.16f * small));
            height = large * 0.0015f / scale;
        }
    }

    const int ShadowSize = 1400;

    static Lamp Ready(Vector3 at, Vector3 light, Vector3 middle, float radius)
    {
        var lamp = new Lamp { At = at, Light = light, Depth = Enumerable.Repeat(1e9f, ShadowSize * ShadowSize).ToArray() };
        (lamp.X, lamp.Y, lamp.Z) = Frame(middle - at);
        lamp.Zoom = ShadowSize / 2f / (radius / (middle - at).magnitude);
        for (int i = 0; i < corners.Count; i += 3) Fill(ShadowSize, ShadowSize, 0, ShadowSize, On(lamp, corners[i].At), On(lamp, corners[i + 1].At), On(lamp, corners[i + 2].At), (x, y, z, a, b) => { int k = y * ShadowSize + x; if (z < lamp.Depth[k]) lamp.Depth[k] = z; });
        return lamp;
    }

    static Vector3 On(in Lamp lamp, Vector3 p) { Vector3 q = p - lamp.At; float z = Vector3.Dot(q, lamp.Z); return V(ShadowSize / 2f + Vector3.Dot(q, lamp.X) / z * lamp.Zoom, ShadowSize / 2f - Vector3.Dot(q, lamp.Y) / z * lamp.Zoom, z); }

    static (Vector3, Vector3, Vector3) Frame(Vector3 forward) { Vector3 z = forward.normalized, x = Vector3.Cross(Vector3.up, z).normalized; return (x, Vector3.Cross(z, x), z); }

    static void Fill(int w, int h, int from, int to, Vector3 a, Vector3 b, Vector3 c, Action<int, int, float, float, float> put)
    {
        if (a.z < 0.05f || b.z < 0.05f || c.z < 0.05f) return;
        float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        if (MathF.Abs(area) < 1e-9f) return;
        int x0 = Math.Max(0, (int)MathF.Ceiling(MathF.Min(a.x, MathF.Min(b.x, c.x)) - 0.5f)), x1 = Math.Min(w - 1, (int)MathF.Floor(MathF.Max(a.x, MathF.Max(b.x, c.x)) - 0.5f));
        int y0 = Math.Max(from, (int)MathF.Ceiling(MathF.Min(a.y, MathF.Min(b.y, c.y)) - 0.5f)), y1 = Math.Min(to - 1, (int)MathF.Floor(MathF.Max(a.y, MathF.Max(b.y, c.y)) - 0.5f));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float wb = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / area, wc = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / area, wa = 1f - wb - wc;
                if (wa < 0f || wb < 0f || wc < 0f) continue;
                // Straight on the screen, so weighed by depth.
                float z = 1f / (wa / a.z + wb / b.z + wc / c.z);
                put(x, y, z, wb * z / b.z, wc * z / c.z);
            }
    }

    const int Fineness = 2;

    static byte[] Draw(Vector3 from, Vector3 to, float view, int w, int h, Mood mood)
    {
        int W = w * Fineness, H = h * Fineness;
        (Vector3 X, Vector3 Y, Vector3 Z) = Frame(to - from);
        float zoom = H / 2f / MathF.Tan(view * Mathf.Deg2Rad / 2f);
        var seen = new Vector3[corners.Count];
        Parallel.For(0, seen.Length, i => { Vector3 q = corners[i].At - from; float z = Vector3.Dot(q, Z); seen[i] = V(W / 2f + Vector3.Dot(q, X) / z * zoom, H / 2f - Vector3.Dot(q, Y) / z * zoom, z); });
        var depth = Enumerable.Repeat(1e9f, W * H).ToArray();
        var which = Enumerable.Repeat(-1, W * H).ToArray();
        var place = new Vector2[W * H];
        const int strips = 24;
        Parallel.For(0, strips, s =>
        {
            for (int i = 0; i < seen.Length; i += 3)
            {
                Vector3 normal = Vector3.Cross(corners[i + 1].At - corners[i].At, corners[i + 2].At - corners[i].At);
                if (Vector3.Dot(normal, corners[i].At - from) > 0f) continue; // the back of a triangle is not drawn
                int k = i;
                Fill(W, H, H * s / strips, H * (s + 1) / strips, seen[i], seen[i + 1], seen[i + 2], (x, y, z, b, c) => { int at = y * W + x; if (z < depth[at]) { depth[at] = z; which[at] = k; place[at] = new Vector2(b, c); } });
            }
        });
        Vector3 lo = V(9, 9, 9), hi = -lo;
        foreach (Corner c in corners) { lo = Vector3.Min(lo, c.At); hi = Vector3.Max(hi, c.At); }
        Lamp[] lamps = mood.Lamps.Select(l => Ready(l.at + V((lo.x + hi.x) / 2f, 0f, 0f), l.light, (lo + hi) / 2f, (hi - lo).magnitude / 2f + 0.05f)).ToArray();
        var picture = new Vector3[W * H];
        Parallel.For(0, W * H, at =>
        {
            if (which[at] < 0) { picture[at] = mood.Back * (1.3f - 0.8f * (at / W) / H); return; }
            Corner a = corners[which[at]], b = corners[which[at] + 1], c = corners[which[at] + 2];
            float wb = place[at].x, wc = place[at].y, wa = 1f - wb - wc;
            Vector3 p = a.At * wa + b.At * wb + c.At * wc, n = (a.Normal * wa + b.Normal * wb + c.Normal * wc).normalized, rest = a.Rest * wa + b.Rest * wb + c.Rest * wc, restNormal = (a.RestNormal * wa + b.RestNormal * wb + c.RestNormal * wc).normalized;
            var tint = new Color(a.Tint.r * wa + b.Tint.r * wb + c.Tint.r * wc, a.Tint.g * wa + b.Tint.g * wb + c.Tint.g * wc, a.Tint.b * wa + b.Tint.b * wb + c.Tint.b * wc);
            Vector3 view = (from - p).normalized;
            float gloss = a.Surface.x * wa + b.Surface.x * wb + c.Surface.x * wc, metal = a.Surface.y * wa + b.Surface.y * wb + c.Surface.y * wc, scale = a.Surface.w, glow = a.Surface.z, pixel = depth[at] / zoom * 1.6f;
            int kind = (int)a.Second.w;
            Color albedo = tint;
            float facing = Mathf.Clamp01(Vector3.Dot(n, view));
            Pattern(kind, rest, restNormal, facing, pixel, a.Second, ref albedo, ref gloss, ref metal, out float height, scale);
            if (kind >= 6)
            {
                Vector3 side = Vector3.Cross(restNormal, MathF.Abs(restNormal.y) > 0.9f ? Vector3.right : Vector3.up).normalized, up = Vector3.Cross(side, restNormal);
                float step = MathF.Max(pixel, 0.0004f);
                float High(Vector3 q) { Color _ = tint; float g = 0f, m = 0f; Pattern(kind, q, restNormal, 1f, pixel, a.Second, ref _, ref g, ref m, out float v, scale); return v; }
                Vector3 slope = side * ((High(rest + side * step) - height) / step) + up * ((High(rest + up * step) - height) / step);
                // From the part to the world: the same turn as the normal had.
                n = (n - Quaternion.FromToRotation(restNormal, n) * Vector3.Project(slope, slope.sqrMagnitude > 1e-12f ? slope : Vector3.right) * 1f).normalized;
            }
            float rough = MathF.Max(1f - gloss, 0.045f), r2 = rough * rough;
            Vector3 body = V(albedo.r, albedo.g, albedo.b), f0 = Vector3.Lerp(V(0.04f, 0.04f, 0.04f), body, metal), diffuse = body * ((1f - metal) * 0.96f);
            Vector3 around = Vector3.Lerp(mood.Ground, mood.Sky, n.y * 0.5f + 0.5f), away = view * -1f + n * (2f * Vector3.Dot(n, view));
            Vector3 mirror = Vector3.Lerp(mood.Ground, mood.Sky, away.y * 0.5f + 0.5f) * 1.4f;
            float grazing = MathF.Pow(1f - facing, 4f);
            Vector3 sum = Vector3.Scale(diffuse, around) + Vector3.Scale(mirror, Vector3.Lerp(f0, Vector3.one * MathF.Max(gloss, f0.x), grazing)) * (1f / (r2 * r2 + 1f)) + body * glow;
            foreach (Lamp lamp in lamps)
            {
                Vector3 way = lamp.At - p;
                float far = way.magnitude;
                way = way / far;
                float lit = Mathf.Clamp01(Vector3.Dot(n, way));
                if (lit <= 0f) continue;
                Vector3 s = On(lamp, p + n * 0.006f);
                float open = 0f;
                for (int k = 0; k < 9; k++)
                {
                    int x = (int)(s.x + (k % 3 - 1) * 2.2f), y = (int)(s.y + (k / 3 - 1) * 2.2f);
                    open += x < 0 || y < 0 || x >= ShadowSize || y >= ShadowSize || s.z < lamp.Depth[y * ShadowSize + x] + 0.006f ? 1f / 9f : 0f;
                }
                if (open <= 0f) continue;
                // As URP does it.
                Vector3 half = (way + view).normalized;
                float nh = Mathf.Clamp01(Vector3.Dot(n, half)), lh = Mathf.Clamp01(Vector3.Dot(way, half)), d = nh * nh * (r2 * r2 - 1f) + 1.00001f;
                float shine = r2 * r2 / (d * d * MathF.Max(0.1f, lh * lh) * (r2 * 4f + 2f));
                sum += Vector3.Scale(diffuse + f0 * MathF.Min(shine, 100f), lamp.Light) * (lit * open / (far * far));
            }
            picture[at] = sum * mood.Exposure;
        });
        var bytes = new byte[w * h * 3];
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
                for (int c = 0; c < 3; c++)
                {
                    float sum = 0f;
                    for (int k = 0; k < Fineness * Fineness; k++)
                    {
                        float v = picture[(y * Fineness + k / Fineness) * W + x * Fineness + k % Fineness][c];
                        v = Mathf.Clamp01(v * (2.51f * v + 0.03f) / (v * (2.43f * v + 0.59f) + 0.14f));
                        sum += v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;
                    }
                    bytes[(y * w + x) * 3 + c] = (byte)(sum / (Fineness * Fineness) * 255f + 0.5f);
                }
        });
        return bytes;
    }

    // ---- Sheets
    static void Sheet(string file, int columns, int w, int h, IEnumerable<byte[]> pictures)
    {
        byte[][] all = pictures.ToArray();
        int rows = (all.Length + columns - 1) / columns;
        var whole = new byte[columns * w * rows * h * 3];
        for (int i = 0; i < all.Length; i++)
            for (int y = 0; y < h; y++) Buffer.BlockCopy(all[i], y * w * 3, whole, ((i / columns * h + y) * columns * w + i % columns * w) * 3, w * 3);
        Save(file, whole, columns * w, rows * h);
    }

    static void Save(string file, byte[] rgb, int w, int h)
    {
        using var raw = new MemoryStream();
        using (var zip = new ZLibStream(raw, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { zip.WriteByte(0); zip.Write(rgb, y * w * 3, w * 3); }
        using var o = File.Create(file);
        void Big(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        void Chunk(string kind, byte[] data)
        {
            Big(o, (uint)data.Length);
            byte[] all = System.Text.Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();
            o.Write(all);
            uint crc = 0xffffffff;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ crc >> 1 : crc >> 1; }
            Big(o, ~crc);
        }
        o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var head = new MemoryStream();
        Big(head, (uint)w); Big(head, (uint)h); head.Write(new byte[] { 8, 2, 0, 0, 0 });
        Chunk("IHDR", head.ToArray()); Chunk("IDAT", raw.ToArray()); Chunk("IEND", new byte[0]);
        Console.WriteLine("drawn " + Path.GetFileName(file));
    }

    // ---- Who, and in which shape
    static Transform Named(GameObject who, string name) => who.GetComponentsInChildren<Transform>().First(t => t.name == name);

    static void Show(GameObject who, float open, float round, float brows, float blink)
    {
        foreach (MeshFilter f in who.GetComponentsInChildren<MeshFilter>())
            if (Model.Shapes.TryGetValue(f.sharedMesh, out Vector3[][] shape))
                f.sharedMesh.points = shape[0].Select((p, i) => p + (shape[1][i] - p) * open + (shape[2][i] - p) * (f.gameObject.name == "Mouth" ? round : brows)).ToArray();
        foreach (string side in new[] { "L", "R" })
        {
            Transform lid = Named(who, "Lid " + side);
            if (!lids.TryGetValue(lid, out Quaternion rest)) lids[lid] = rest = lid.localRotation;
            // Close enough to a slerp for one axis.
            lid.localRotation = Quaternion.AngleAxis(Mathf.Lerp(0f, 1f, blink) * 78f, Vector3.right) * (blink > 0f ? Quaternion.identity : rest);
        }
    }
    static readonly Dictionary<Transform, Quaternion> lids = new Dictionary<Transform, Quaternion>();

    static void Only(params (GameObject who, float x, float turn)[] all)
    {
        corners = new List<Corner>();
        foreach ((GameObject who, float x, float turn) in all)
        {
            (who.transform.localPosition, who.transform.localRotation) = (V(x, 0f, 0f), Quaternion.Euler(0f, turn, 0f));
            Gather(who.transform, false);
        }
    }

    static void Main(string[] args)
    {
        string folder = args[0];
        Func<GameObject>[] makers = People.Friends.Select(f => (Func<GameObject>)(() => People.Build(f))).Append(Host.Build).ToArray();
        string[] names = { "nerd", "belly", "tourist", "bro", "host" };
        string[] what = args.Skip(1).ToArray();
        var made = new Dictionary<string, GameObject>();
        GameObject Of(string name) => made.TryGetValue(name, out GameObject g) ? g : made[name] = makers[Array.IndexOf(names, name)]();
        if (what.Contains("count"))
            foreach (string name in names)
            {
                var all = Of(name).GetComponentsInChildren<MeshFilter>().Select(f => (f.gameObject.name, f.sharedMesh.triangles.Length / 3)).ToArray();
                Console.WriteLine($"{name}: {all.Sum(a => a.Item2)} triangles, {all.Length} parts; " + string.Join(", ", all.Where(a => !a.name.EndsWith(" R")).Select(a => $"{a.name} {a.Item2}")));
            }
        if (what.Contains("joints"))
            foreach (string name in names)
                foreach (Transform t in Of(name).GetComponentsInChildren<Transform>()) Console.WriteLine($"{name}/{t.parent?.name}/{t.name} {t.localPosition.x:0.0000} {t.localPosition.y:0.0000} {t.localPosition.z:0.0000} {t.localRotation.x:0.000} {t.localRotation.y:0.000} {t.localRotation.z:0.000} {t.localScale.x:0.000} {(t.gameObject.isOff ? "off" : "")}");
        // The dead friends and the guests of the ending are the same people with other numbers. Once more as the film makes them.
        if (what.Contains("others"))
            foreach (bool film in new[] { false, true })
            {
                Model.ForFilm = film;
                foreach (Person friend in People.Friends)
                    foreach ((float smile, float lids, float tall) in new[] { (friend.Smile, friend.LidsOpen, friend.Tall), (-0.5f, -58f, friend.Tall), (-0.6f, -58f, friend.Tall), (1f, 58f, friend.Tall), (0.9f, friend.LidsOpen, friend.Tall * 0.85f), (0.9f, friend.LidsOpen, friend.Tall * 1.29f) })
                    {
                        GameObject other = People.Build(new Person { Role = friend.Role, Name = friend.Name, Tall = tall, Wide = tall == friend.Tall ? friend.Wide : 1.15f, Arms = friend.Arms, Legs = friend.Legs, Head = friend.Head, Smile = smile, EyeSize = friend.EyeSize, LidsOpen = lids, Nose = friend.Nose, Skin = friend.Skin, Shirt = friend.Shirt, Pants = friend.Pants, Shoes = friend.Shoes, Hair = friend.Hair });
                        Console.WriteLine($"{friend.Name} film {film} smile {smile} lids {lids} tall {tall:0.00}: {other.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3)} triangles, points lost or far away: {other.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.points.Count(v => !(v.magnitude < 1.5f)))}");
                    }
                Console.WriteLine($"host film {film}: {Host.Build().GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3)} triangles");
                Model.ForFilm = false;
            }
        bool isQuick = what.Contains("quick");
        foreach (string name in names.Where(what.Contains))
        {
            GameObject who = Of(name);
            foreach (string mood in isQuick ? new[] { "warm" } : new[] { "warm", "dark" })
            {
                Mood m = Moods[mood];
                Show(who, 0f, 0f, 0f, 0f);
                float tall = name switch { "nerd" => 1.9f, "belly" => 1.52f, "tourist" => 1.32f, "bro" => 1.75f, _ => 2.0f }, face = Named(who, "Head").position.y + 0.14f * Named(who, "Head").localScale.x;
                byte[] Whole(float turn) { Only((who, 0f, turn)); return Draw(V(0f, tall * 0.55f, 4.2f), V(0f, tall * 0.5f, 0f), 29f * tall / 1.85f, 480, 800, m); }
                byte[] Close(float turn, float up = 0.02f) { Only((who, 0f, turn)); return Draw(V(0f, face + up, 1.15f), V(0f, face, 0f), 27f * Named(who, "Head").localScale.x, 640, 640, m); }
                Sheet($"{folder}/{name} {mood} body.png", 3, 480, 800, new[] { Whole(0f), Whole(-90f), Whole(-145f) });
                byte[] front = Close(0f), quarter = Close(-38f), side = Close(-90f);
                Show(who, 1f, 0f, 0.8f, 0f);
                byte[] shout = Close(12f);
                Show(who, 0.1f, 1f, 0f, 1f);
                byte[] shut = Close(0f);
                Show(who, 0f, 0f, 0f, 0f);
                Sheet($"{folder}/{name} {mood} face.png", 3, 640, 640, new[] { front, quarter, side, shout, shut, Close(-160f, 0.1f) });
            }
        }
        if (what.Contains("hands"))
            Sheet($"{folder}/hands and shoes.png", 5, 420, 420, new[] { ("Hand R", V(0.3f, 0.1f, 0.65f)), ("Foot R", V(0.35f, 0.35f, 0.75f)) }.SelectMany(p => names.Select(name =>
            {
                Only((Of(name), 0f, 0f));
                Vector3 at = Named(Of(name), p.Item1).position + (p.Item1[0] == 'H' ? V(0f, -0.05f, 0f) : V(0f, 0f, 0.04f));
                return Draw(at + p.Item2, at, 28f, 420, 420, Moods["warm"]);
            })));
        // What a player sees of himself when he looks down: the head is hidden then.
        if (what.Contains("down"))
            Sheet($"{folder}/looking down.png", 4, 520, 520, names.Take(4).Select(name =>
            {
                Transform head = Named(Of(name), "Head");
                Vector3 size = head.localScale, eye = head.position + V(0f, 0.2f, 0.06f) * size.x;
                head.localScale = Vector3.one * 1e-4f;
                Only((Of(name), 0f, 0f));
                byte[] seen = Draw(eye, eye + V(0f, -1f, 0.42f), 70f, 520, 520, Moods["warm"]);
                head.localScale = size;
                return seen;
            }));
        if (what.Contains("all"))
        {
            foreach (string name in names) Show(Of(name), 0f, 0f, 0f, 0f);
            Only(names.Select((n, i) => (Of(n), new[] { -0.45f, 0.42f, -1.2f, 1.45f, 2.35f }[i], new[] { 6f, -4f, 10f, -8f, -12f }[i])).ToArray());
            foreach (string mood in new[] { "warm", "dark" }) Sheet($"{folder}/all {mood}.png", 1, 1600, 800, new[] { Draw(V(0.55f, 1.25f, 5.6f), V(0.55f, 0.98f, 0f), 23f, 1600, 800, Moods[mood]) });
            // What is left of them at ten metres, on a screen of 1080 lines, cut out and twice as large.
            Sheet($"{folder}/all from ten metres.png", 1, 900, 330, new[] { "warm", "dark" }.Select(mood => Draw(V(0.55f, 1.6f, 10f), V(0.55f, 1f, 0f), 2f * MathF.Atan(MathF.Tan(30f * Mathf.Deg2Rad) * 165f / 540f) * Mathf.Rad2Deg, 900, 330, Moods[mood])));
        }
    }
}
