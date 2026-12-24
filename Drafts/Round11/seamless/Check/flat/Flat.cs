// Runs the real meshes of Lids and Keyhole and fills them over two pictures of 1280 x 720 (raw rgb): flat <last> <next> <out>
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y); }
    public struct Vector3 { public float x, y; public Vector3(float x, float y) { this.x = x; this.y = y; } }
    public struct Vector4 { public float x, y; public static Vector4 zero => default; public static implicit operator Vector4(Vector2 v) => new Vector4 { x = v.x, y = v.y }; }
    public struct Color { public float r, g, b, a; public static Color white => new Color { r = 1, g = 1, b = 1, a = 1 }; public static implicit operator Color32(Color c) => new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255)); }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Rect { public float width, height; }
    public class RectTransform { public Rect rect = new Rect { width = 1280, height = 720 }; }
    public class Texture { }
    public static class SystemInfo { public static bool graphicsUVStartsAtTop = false; }
    public static class Mathf { public const float PI = MathF.PI; public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Abs(float a) => MathF.Abs(a); public static float Max(float a, float b) => MathF.Max(a, b); public static float Min(float a, float b) => MathF.Min(a, b); public static float SmoothStep(float a, float b, float t) { t = Math.Clamp(t, 0f, 1f); return a + (b - a) * t * t * (3 - 2 * t); } }
    namespace UI
    {
        public class VertexHelper { public List<(Vector3 p, Color32 c, Vector4 uv)> V = new List<(Vector3, Color32, Vector4)>(); public List<int> T = new List<int>(); public int currentVertCount => V.Count; public void Clear() { V.Clear(); T.Clear(); } public void AddVert(Vector3 p, Color32 c, Vector4 uv) => V.Add((p, c, uv)); public void AddTriangle(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); } }
        public class MaskableGraphic { protected static Texture s_WhiteTexture = new Texture(); public RectTransform rectTransform = new RectTransform(); public virtual Texture mainTexture => null; protected void SetVerticesDirty() { } protected virtual void OnPopulateMesh(VertexHelper m) { } public VertexHelper Mesh() { var m = new VertexHelper(); OnPopulateMesh(m); return m; } }
    }
}
public static class Settings { public class On { public bool IsOn; } public static On CalmCamera = new On(); }

static class Flat
{
    const int W = 1280, H = 720;
    static void Fill(byte[] on, VertexHelper m, byte[] picture)
    {
        for (int t = 0; t < m.T.Count; t += 3)
        {
            var (a, ca, ua) = m.V[m.T[t]]; var (b, cb, ub) = m.V[m.T[t + 1]]; var (c, cc, uc) = m.V[m.T[t + 2]];
            float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            if (MathF.Abs(area) < 1e-6f) continue;
            int x0 = Math.Max(0, (int)(MathF.Min(a.x, MathF.Min(b.x, c.x)) + W / 2) - 1), x1 = Math.Min(W - 1, (int)Math.Min(1e6f, MathF.Max(a.x, MathF.Max(b.x, c.x)) + W / 2) + 1), y0 = Math.Max(0, (int)(MathF.Min(a.y, MathF.Min(b.y, c.y)) + H / 2) - 1), y1 = Math.Min(H - 1, (int)Math.Min(1e6f, MathF.Max(a.y, MathF.Max(b.y, c.y)) + H / 2) + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f - W / 2, py = y + 0.5f - H / 2;
                float v = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / area, w = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / area, u = 1 - v - w;
                if (u < 0 || v < 0 || w < 0) continue;
                float alpha = (ca.a * u + cb.a * v + cc.a * w) / 255f;
                int to = ((H - 1 - y) * W + x) * 3, from = -1;
                if (picture != null) { int sx = Math.Clamp((int)((ua.x * u + ub.x * v + uc.x * w) * W), 0, W - 1), sy = Math.Clamp((int)((ua.y * u + ub.y * v + uc.y * w) * H), 0, H - 1); from = ((H - 1 - sy) * W + sx) * 3; }
                for (int k = 0; k < 3; k++)
                {
                    float shade = k == 0 ? ca.r * u + cb.r * v + cc.r * w : k == 1 ? ca.g * u + cb.g * v + cc.g * w : ca.b * u + cb.b * v + cc.b * w;
                    if (from >= 0) shade = shade / 255f * picture[from + k];
                    on[to + k] = (byte)(on[to + k] * (1 - alpha) + shade * alpha);
                }
            }
        }
    }
    static void Main(string[] args)
    {
        byte[] last = File.ReadAllBytes(args[0]), next = File.ReadAllBytes(args[1]);
        using var o = File.Create(args[2]);
        foreach (float t in new[] { -1f, 0.35f, 0.55f, 0.75f })
        {
            byte[] on = (byte[])next.Clone();
            float near = 1.06f;
            if (t < 0) for (int i = 0; i < on.Length; i++) on[i] = (byte)(i % 3 == 0 ? 255 : i % 3 == 1 ? 153 : 69);
            else near *= MathF.Exp(MathF.Log(1700f / (13f * 1.06f)) * t * t * (1.6f - 0.6f * t));
            var hole = new Keyhole { Picture = new Texture() };
            hole.Show(13f * near, near);
            Fill(on, hole.Mesh(), last);
            o.Write(on);
        }
        foreach (float shut in new[] { 0.05f, 0.35f, 0.6f, 1f })
        {
            byte[] on = (byte[])next.Clone();
            var lids = new Lids();
            lids.Show(shut);
            Fill(on, lids.Mesh(), null);
            o.Write(on);
        }
    }
}
