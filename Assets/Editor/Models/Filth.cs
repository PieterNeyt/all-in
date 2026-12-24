using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What makes a room feel wrong: nails, hands, soot, mould, damp and webs. Few triangles, all of it matte.
// Same place, same dirt: it takes no chance numbers of the room, so nothing else moves.
public static class Filth
{
    static readonly Paint Grime = Paint.Of("#0b0908", 0.04f), Raw = Paint.Of("#6b5c4c", 0.05f), Blood = Paint.Of("#2a0807", 0.12f), Damp = Paint.Of("#0d0f0d", 0.3f), Web = Paint.Of("#5c594f", 0.02f);

    // ---- On top of a wall, a floor or a board

    // Four nails that went down. Long: in metres; pale on wood, where it is raw below the dirt.
    public static void Nails(Sculpt s, WallFace f, float u, float v, float d, float along, float lean = 0.25f, bool isPale = true)
    {
        Vector3 at = f.At(u, v, d);
        for (int i = 0; i < 4; i++)
        {
            float x = u + (i - 1.5f) * 0.024f, low = along * Mathf.Lerp(0.65f, 1f, Own(at, 50 + i)), high = v - 0.03f * Own(at, 54 + i), half = Mathf.Lerp(0.0022f, 0.0045f, Own(at, 58 + i)), bend = (Own(at, 62 + i) - 0.5f) * 0.05f;
            Paint paint = isPale ? Raw.Times(Mathf.Lerp(0.6f, 1f, Own(at, 66 + i))) : Grime;
            Vector2 a = H(x, high), b = H(x - lean * low * 0.5f + bend, high - low * 0.5f), c = H(x - lean * low, high - low);
            Flat(s, paint, f.Out, f.At(a.x, a.y, d), f.At(b.x + half, b.y, d), f.At(c.x, c.y, d), f.At(b.x - half, b.y, d));
        }
    }

    // A whole hand, fingers up; turn in degrees, slide: how far it was dragged down.
    public static void Hand(Sculpt s, WallFace f, float u, float v, float d, float turn = 0f, float slide = 0f, bool isBlood = false)
    {
        Paint paint = isBlood ? Blood : Grime;
        float sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);
        Vector3 At(float x, float y) => f.At(u + x * cos + y * sin, v - x * sin + y * cos, d);
        void Blot(float x, float y, float wide, float high, float lean)
        {
            const int points = 7;
            var rim = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                float a = i * 2f * Mathf.PI / points, px = Mathf.Cos(a) * wide, py = Mathf.Sin(a) * high;
                rim[i] = At(x + px * Mathf.Cos(lean) + py * Mathf.Sin(lean), y - px * Mathf.Sin(lean) + py * Mathf.Cos(lean));
            }
            Flat(s, paint, f.Out, rim);
        }
        Blot(0.004f, -0.004f, 0.034f, 0.03f, 0.2f);
        Blot(-0.006f, -0.034f, 0.026f, 0.016f, 0f);
        for (int i = 0; i < 4; i++)
        {
            float lean = (i - 1.5f) * 0.16f, far = i == 0 || i == 3 ? 0.062f : 0.074f;
            Blot(Mathf.Sin(lean) * far + (i - 1.5f) * 0.008f, Mathf.Cos(lean) * far, 0.0078f, 0.024f, lean);
            if (slide <= 0f) continue;
            float x = Mathf.Sin(lean) * far + (i - 1.5f) * 0.008f, y = Mathf.Cos(lean) * far - 0.01f;
            Flat(s, paint, f.Out, At(x - 0.006f, y), At(x + 0.006f, y), At(x + 0.001f, y - slide * (0.8f + 0.1f * i)));
        }
        Blot(-0.05f, 0.012f, 0.009f, 0.022f, -0.9f);
    }

    // Something ran down from a sill or a joint and dried up.
    public static void Drips(Sculpt s, WallFace f, float u0, float u1, float v, float d, float longest, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 seed = f.At(u0, v + i, d);
            float u = Mathf.Lerp(u0, u1, (i + Own(seed, 70)) / count), half = Mathf.Lerp(0.004f, 0.016f, Own(seed, 71)), low = v - longest * Mathf.Lerp(0.25f, 1f, Own(seed, 72)), slip = (Own(seed, 73) - 0.5f) * 0.03f;
            Flat(s, Damp, f.Out, f.At(u - half * 1.6f, v, d), f.At(u + half * 1.6f, v, d), f.At(u + half + slip * 0.5f, Mathf.Lerp(v, low, 0.55f), d), f.At(u + slip, low, d), f.At(u - half + slip * 0.5f, Mathf.Lerp(v, low, 0.55f), d));
        }
    }

    // A flat stain with a ragged edge, on whatever the face lies on.
    public static void Stain(Sculpt s, Paint paint, WallFace f, float u, float v, float d, float wide, float high)
    {
        const int points = 13;
        Vector3 at = f.At(u, v, d);
        var rim = new Vector3[points];
        for (int i = 0; i < points; i++)
        {
            float a = i * 2f * Mathf.PI / points, far = Mathf.Lerp(0.55f, 1.1f, Own(at, 80 + i));
            rim[i] = f.At(u + Mathf.Cos(a) * wide * far, v + Mathf.Sin(a) * high * far, d);
        }
        for (int i = 0; i < points; i++) Flat(s, paint.Times(Mathf.Lerp(0.8f, 1.15f, Own(at, 95 + i))), f.Out, at, rim[i], rim[(i + 1) % points]);
    }

    // Threads in a corner between three points; 60 to 150 triangles, where the webs of the hall take thousands.
    public static void Cobweb(Sculpt s, Vector3 heart, params Vector3[] ends)
    {
        void Thread(Vector3 a, Vector3 b, float sag, float half)
        {
            Vector3 middle = (a + b) / 2f + Vector3.down * sag, across = Vector3.Cross(b - a, V(0.31f, 0.2f, 0.93f)).normalized * half;
            foreach ((Vector3 from, Vector3 to) in new[] { (a, middle), (middle, b) })
            {
                Vector3 normal = Vector3.Cross(to - from, across).normalized;
                int first = s.Add(from - across, normal, Web);
                s.Add(from + across, normal, Web);
                s.Add(to + across, normal, Web);
                s.Add(to - across, normal, Web);
                s.BothSides(first, first + 1, first + 2);
                s.BothSides(first, first + 2, first + 3);
            }
        }
        foreach (Vector3 end in ends) Thread(heart, end, 0.02f, 0.0016f);
        for (int ring = 1; ring <= 4; ring++)
            for (int i = 0; i < ends.Length; i++)
            {
                if (Own(ends[i], 110 + ring) < 0.2f) continue;
                float t = ring / 4.6f, next = (ring + 0.25f) / 4.6f;
                Thread(Vector3.Lerp(heart, ends[i], t), Vector3.Lerp(heart, ends[(i + 1) % ends.Length], next), 0.03f * ring, 0.0011f);
            }
    }

    // ---- What is there already

    // Paints over every corner of a model that was just made. How gets its place in the model, its normal and its colour.
    public static void Over(Model model, Func<Vector3, Vector3, Color, Color> how)
    {
        Transform root = model.Root.transform;
        var done = new HashSet<Mesh>();
        foreach (MeshFilter part in model.Root.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = part.sharedMesh;
            if (!done.Add(mesh)) continue;
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Color[] colors = mesh.colors;
            var seconds = new List<Vector4>();
            mesh.GetUVs(2, seconds);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 at = root.InverseTransformPoint(part.transform.TransformPoint(points[i])), way = part.transform.rotation * normals[i];
                colors[i] = how(at, way, colors[i]);
                Vector4 two = seconds[i];
                Color second = how(at, way, new Color(two.x, two.y, two.z));
                seconds[i] = new Vector4(second.r, second.g, second.b, two.w);
            }
            mesh.SetColors(colors.ToList());
            mesh.SetUVs(2, seconds);
        }
    }

    // Less colour and less light. Left: how much of its own colour stays, from 0 to 1.
    public static Color Dull(Color color, float left, float light)
    {
        float grey = color.r * 0.3f + color.g * 0.55f + color.b * 0.15f;
        return new Color(Mathf.Lerp(grey, color.r, left) * light, Mathf.Lerp(grey, color.g, left) * light * 0.97f, Mathf.Lerp(grey, color.b, left) * light * 0.9f, color.a);
    }

    static readonly Color Mould = new Color(0.012f, 0.018f, 0.01f), Soot = new Color(0.004f, 0.0035f, 0.003f);

    // Old walls: black where the damp comes up and hangs, in clouds everywhere else. High: where the ceiling begins.
    public static Color Mouldy(Vector3 at, Color color, float high)
    {
        float foot = Mathf.Clamp01(1f - at.y / (0.35f + 1.3f * Field(at, 1.6f, 121))), top = Mathf.Clamp01((at.y - high + 0.6f + 1.6f * Field(at, 1.9f, 122)) / 1.4f), cloud = Mathf.SmoothStep(0f, 1f, (Field(at, 1.15f, 123) - 0.52f) / 0.25f);
        return Color.Lerp(color, Mould, Mathf.Clamp01(0.8f * foot * foot + 0.7f * top + 0.6f * cloud));
    }

    // Above every flame that burned here for years.
    public static Color Sooty(Vector3 at, Color color, Vector3[] flames)
    {
        float most = 0f;
        foreach (Vector3 flame in flames)
        {
            float up = at.y - flame.y, wide = 0.16f + 0.3f * Mathf.Max(0f, up);
            if (up < -0.1f || up > 2.6f) continue;
            float aside = H(at.x - flame.x, at.z - flame.z).magnitude / wide;
            most = Mathf.Max(most, Mathf.Clamp01(1.25f - aside) * Mathf.Clamp01(1.1f - up / 2.6f));
        }
        return Color.Lerp(color, Soot, most * 0.92f);
    }
}
