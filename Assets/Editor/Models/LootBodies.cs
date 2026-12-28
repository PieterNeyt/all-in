using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// A real skeleton that hung in a cabinet, and the host in stone.
public static class LootBodies
{
    static readonly Paint Old = Paint.Of("#a3905f", 0.24f).With(Pattern.Stone, "#6b5129", 19f), Gristle = Paint.Of("#5d3a1a", 0.34f), Disc = Paint.Of("#3f2b19", 0.2f), Enamel = Paint.Of("#ab996c", 0.42f),
        Wire = Paint.Of("#4d4038", 0.35f, 0.55f).With(Pattern.Metal, "#3a1d10", 30f), Pin = Paint.Of("#7a5f2c", 0.42f, 0.7f).With(Pattern.Metal, "#2a2a18", 40f), Dark = Paint.Of("#070504", 0.05f), Suture = Paint.Of("#2c1e10", 0.05f);

    public static string All() => string.Join("\n", new[] { Skeleton(), Bust() }.Select(m => Model.Report(m, 60000) + " " + m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.ToString("F3")));

    // The usual Save takes out what is smaller than two millimetres: teeth, sutures, eyelids. Here every part gets its own number of triangles.
    static GameObject Fine(Good what, params (Sculpt sculpt, int most)[] parts)
    {
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        var triangles = new List<int>();
        foreach ((Sculpt sculpt, int most) in parts)
        {
            Mesh raw = sculpt.ToMesh("Raw");
            Vector3[] at = raw.vertices;
            Color[] color = raw.colors;
            List<Vector4> surface = new List<Vector4>(), second = new List<Vector4>();
            raw.GetUVs(0, surface);
            raw.GetUVs(2, second);
            int[] all = raw.triangles;
            Vector3[] soft = Slim.Soften(at, raw.normals, all);
            var slim = new Slim(new[] { at }, soft, new[] { Array.ConvertAll(color, c => (Vector4)c), surface.ToArray(), second.ToArray() }, all);
            slim.To(0.004f, most);
            var place = new Dictionary<int, int>();
            foreach (int i in slim.Triangles())
            {
                if (!place.TryGetValue(i, out int k))
                {
                    place[i] = k = points.Count;
                    points.Add(at[i]);
                    normals.Add(soft[i]);
                    colors.Add(color[i]);
                    surfaces.Add(surface[i]);
                    seconds.Add(second[i]);
                }
                triangles.Add(k);
            }
            UnityEngine.Object.DestroyImmediate(raw);
        }
        var model = new Model(Goods.Of(what).Name);
        Mesh mesh = model.Living("Body", null, parts[0].sculpt, parts[0].sculpt).GetComponent<MeshFilter>().sharedMesh;
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh);
        EditorUtility.SetDirty(mesh);
        return model.Save();
    }

    // ---- The skeleton

    static Vector3[] Bow(params Vector3[] knots)
    {
        const int Steps = 5;
        Vector3 K(int i) => knots[Mathf.Clamp(i, 0, knots.Length - 1)];
        return Enumerable.Range(0, (knots.Length - 1) * Steps + 1).Select(k =>
        {
            int i = Mathf.Min(k / Steps, knots.Length - 2);
            float t = k / (float)Steps - i;
            return 0.5f * (2f * K(i) + (K(i + 1) - K(i - 1)) * t + (2f * K(i - 1) - 5f * K(i) + 4f * K(i + 1) - K(i + 2)) * t * t + (3f * K(i) - K(i - 1) - 3f * K(i + 1) + K(i + 2)) * t * t * t);
        }).ToArray();
    }

    // A flat strip of bone: broad along `up`, thin across.
    static void Strip(Sculpt s, Paint paint, Vector3[] path, Vector3 up, Func<float, float> high, Func<float, float> thick, int sides)
    {
        int last = path.Length - 1;
        s.Sheet(paint, (r, c) =>
        {
            int row = Mathf.RoundToInt(r * (last + 2)), i = Mathf.Clamp(row - 1, 0, last);
            Vector3 way = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized, out_ = Vector3.Cross(way, up).normalized, tall = Vector3.Cross(out_, way);
            float a = c * 2f * Mathf.PI, u = i / (float)last, h = high(u), t = thick(u);
            if (row == 0 || row == last + 2) return (path[i] + way * ((row == 0 ? -1f : 1f) * t * 0.6f), way * (row == 0 ? -1f : 1f));
            return (path[i] + tall * (Mathf.Sin(a) * h) + out_ * (Mathf.Cos(a) * t), (tall * (Mathf.Sin(a) * t) + out_ * (Mathf.Cos(a) * h)).normalized);
        }, path.Length + 2, sides + 1);
    }

    // Finger and toe bones: a waist, a broad foot and a double head.
    static void Small(Sculpt s, Vector3 a, Vector3 b, float thick, int sides = 7)
    {
        float[] at = { 0.02f, 0.1f, 0.24f, 0.5f, 0.76f, 0.9f, 0.98f }, round = { 1.15f, 1.4f, 0.95f, 0.72f, 0.85f, 1.2f, 0.95f };
        Rod(s, Old, at.Select(t => Vector3.Lerp(a, b, t)).ToArray(), t => thick * round[Mathf.RoundToInt(t * 6f)], sides);
    }

    // A tooth stands on its root and gets a flat crown. Half sizes at the crown.
    static void Fang(Sculpt s, Paint paint, Vector3 root, Quaternion turn, float wide, float high, float deep, float down)
    {
        s.Sheet(paint, (r, c) =>
        {
            float a = c * 2f * Mathf.PI, x = Mathf.Cos(a), z = Mathf.Sin(a), full = new[] { 0.62f, 0.74f, 0.95f, 1.02f, 0.9f, 0f }[Mathf.RoundToInt(r * 5f)], y = new[] { -0.2f, 0.1f, 0.5f, 0.82f, 0.99f, 1f }[Mathf.RoundToInt(r * 5f)];
            x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.6f);
            z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.7f) * (r > 0.7f ? 0.75f : 1f);
            return (root + turn * V(x * wide * full, y * high * down, z * deep * full), turn * V(x, r > 0.75f ? down * (r > 0.95f ? 5f : 1f) : 0f, z * 1.4f).normalized);
        }, 6, 11);
    }

    static readonly float[] Widths = { 0.0041f, 0.0033f, 0.0038f, 0.0034f, 0.0034f, 0.0049f, 0.0048f };

    static void Teeth(Sculpt s, Vector3 middle, float wide, float deep, Quaternion turn, float down, float part, params int[] gone)
    {
        foreach (float side in Sides)
        {
            float a = 0f;
            for (int i = 0; i < Widths.Length; i++)
            {
                float half = Widths[i] * part;
                float Step() => half / new Vector2(Mathf.Cos(a) * wide, Mathf.Sin(a) * deep).magnitude;
                a += Step() * 1.04f;
                if (!gone.Contains((i + 1) * (int)side))
                {
                    float crooked = Mathf.Sin(i * 5.3f + side * 2f + down) * 5f;
                    Vector3 at = middle + turn * V(side * Mathf.Sin(a) * wide, 0f, Mathf.Cos(a) * deep);
                    float yaw = Mathf.Atan2(Mathf.Sin(a) / wide, Mathf.Cos(a) / deep) * Mathf.Rad2Deg * side;
                    Fang(s, Enamel, at, turn * Quaternion.Euler(crooked * 0.5f, yaw + crooked, crooked * 0.6f), half, (i == 2 ? 0.0108f : i < 2 ? 0.0098f : 0.0072f) * (1f + crooked * 0.012f), i > 2 ? 0.0044f : 0.003f, down);
                }
                a += Step() * 1.04f;
            }
        }
    }

    // Everything around its own zero, the hinge of the jaw at (0, -0.024, 0.004).
    static void Skull(Sculpt s, Vector3 place, Quaternion look)
    {
        int from = s.Count;
        var v = new Volume()
            .Ball(V(0f, 0.04f, -0.024f), V(0.07f, 0.068f, 0.086f))
            .Ball(V(0f, 0.044f, 0.022f), V(0.056f, 0.05f, 0.048f), 0.03f)
            .Ball(V(0f, 0.012f, -0.064f), V(0.05f, 0.045f, 0.042f), 0.03f)
            .Ball(V(0f, -0.012f, -0.018f), V(0.046f, 0.026f, 0.052f), 0.02f)
            .Ball(V(0f, -0.034f, 0.046f), V(0.026f, 0.028f, 0.026f), 0.014f);
        foreach (float side in Sides) v.Ball(V(side * 0.036f, 0.052f, -0.04f), V(0.036f, 0.042f, 0.05f), 0.03f);
        // The hollow of the temples, before the cheekbones go over it.
        foreach (float side in Sides) v.CarveBall(V(side * 0.081f, 0.004f, 0.024f), V(0.0225f, 0.036f, 0.027f), 0.014f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.006f, 0.0225f, 0.074f), V(side * 0.03f, 0.0285f, 0.069f), 0.0065f, 0.0068f, 0.012f).Limb(V(side * 0.03f, 0.0285f, 0.069f), V(side * 0.053f, 0.015f, 0.05f), 0.0066f, 0.0062f, 0.008f)
                .Limb(V(side * 0.053f, 0.015f, 0.05f), V(side * 0.0515f, -0.014f, 0.05f), 0.0052f, 0.0068f, 0.006f)
                .Ball(V(side * 0.044f, -0.0235f, 0.052f), V(0.0165f, 0.0125f, 0.0125f), 0.009f, Quaternion.Euler(0f, side * 35f, side * 18f))
                .Limb(V(side * 0.012f, -0.0165f, 0.068f), V(side * 0.042f, -0.0195f, 0.059f), 0.0052f, 0.006f, 0.008f)
                .Limb(V(side * 0.053f, -0.021f, 0.044f), V(side * 0.0675f, -0.019f, 0.02f), 0.0062f, 0.0042f, 0.006f).Limb(V(side * 0.0675f, -0.019f, 0.02f), V(side * 0.0655f, -0.0135f, -0.006f), 0.0042f, 0.0055f, 0.006f)
                .Limb(V(side * 0.057f, -0.008f, -0.022f), V(side * 0.051f, -0.042f, -0.014f), 0.014f, 0.0068f, 0.01f)
                .Limb(V(side * 0.0065f, 0.018f, 0.074f), V(side * 0.0115f, -0.02f, 0.072f), 0.0052f, 0.0058f, 0.006f);
        }
        v.Limb(V(0f, 0.018f, 0.077f), V(0f, -0.007f, 0.087f), 0.006f, 0.0052f, 0.006f);
        for (int i = 0; i < 10; i++)
        {
            Vector3 Arch(float a) => V(Mathf.Sin(a) * 0.0265f, -0.056f, 0.031f + Mathf.Cos(a) * 0.039f);
            v.Limb(Arch((i - 5) * 0.31f), Arch((i - 4) * 0.31f), 0.0072f, 0.0072f, 0.006f);
        }
        foreach (float side in Sides)
        {
            v.CarveBall(V(side * 0.0315f, 0.0045f, 0.07f), V(0.0188f, 0.0172f, 0.03f), 0.004f, Quaternion.Euler(0f, side * 14f, side * -12f))
                .CarveBall(V(side * 0.0062f, -0.03f, 0.078f), V(0.0068f, 0.0098f, 0.024f), 0.002f, Quaternion.Euler(0f, 0f, side * 14f))
                .CarveBall(V(side * 0.034f, -0.0335f, 0.066f), V(0.009f, 0.008f, 0.006f), 0.008f)
                .CarveBall(V(side * 0.066f, -0.012f, -0.014f), V(0.008f, 0.0042f, 0.0042f), 0.003f);
        }
        v.CarveBall(V(0f, -0.0165f, 0.084f), V(0.0055f, 0.011f, 0.02f), 0.003f).CarveBall(V(0f, -0.066f, 0.03f), V(0.021f, 0.014f, 0.03f), 0.004f);
        v.Limb(V(0f, -0.012f, 0.066f), V(0f, -0.041f, 0.069f), 0.0014f, 0.0022f, 0.002f);
        foreach (float side in Sides) v.Limb(V(side * 0.0475f, 0.014f, 0.04f), V(side * 0.0455f, -0.014f, 0.038f), 0.006f, 0.006f, 0.004f).Limb(V(side * 0.02f, -0.0175f, 0.046f), V(side * 0.0445f, -0.0185f, 0.04f), 0.005f, 0.005f, 0.004f);
        // Somebody hit him here.
        v.CarveBall(V(-0.045f, 0.09f, 0.013f), V(0.013f, 0.012f, 0.009f), 0.002f, Quaternion.Euler(0f, 0f, 38f)).CarveBall(V(-0.053f, 0.077f, 0.02f), V(0.007f, 0.01f, 0.007f), 0.002f);
        v.Fold(p => 0.0011f * (Patches(p, 60f) - 0.5f));
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3) * 0.27f;
            Vector3 root = V(Mathf.Sin(a) * 0.036f, -0.049f, 0.031f + Mathf.Cos(a) * 0.047f);
            v.Crease(0.002f, 0.0013f, root, root + V(0f, -0.014f, 0f));
        }
        Bone(s, v, 0.0044f);
        foreach (float side in Sides)
        {
            s.Stain(from, "#050302", 1f, V(side * 0.03f, 0.003f, 0.046f), V(0.02f, 0.0175f, 0.021f));
            s.Stain(from, "#050302", 1f, V(side * 0.005f, -0.027f, 0.06f), V(0.008f, 0.015f, 0.014f));
        }
        s.Stain(from, "#060302", 1f, V(-0.043f, 0.083f, 0.012f), V(0.012f, 0.013f, 0.01f));
        s.Stain(from, "#2c0f08", 0.6f, V(-0.05f, 0.065f, 0.026f), V(0.022f, 0.035f, 0.02f));
        Vector3 On(float x, float y, float z) => v.Touch(V(0f, 0.035f, -0.02f) + V(x, y, z).normalized * 0.2f, -V(x, y, z));
        Vector3[] Seam(int points, float wild, Func<float, Vector3> way) => Enumerable.Range(0, points).Select(i => way(i / (points - 1f)) + V(1f, 0.4f, 1f) * (wild * (i % 2 == 0 ? 1f : -1f) * (0.6f + 0.4f * Mathf.Sin(i * 2.3f)))).Select(d => On(d.x, d.y, d.z)).ToArray();
        s.Line(v, Suture, 0.0013f, Seam(44, 0.022f, t => { float a = (t - 0.5f) * 2.5f; return V(Mathf.Sin(a), Mathf.Cos(a), 0.32f - 0.12f * Mathf.Abs(a)); }));
        s.Line(v, Suture, 0.0013f, Seam(34, 0.025f, t => V(0f, Mathf.Cos(t * 1.5f - 0.3f), -Mathf.Sin(t * 1.5f - 0.3f))));
        s.Line(v, Suture, 0.0013f, Seam(40, 0.028f, t => { float a = (t - 0.5f) * 2.4f; return V(Mathf.Sin(a) * 0.9f, 0.42f - 0.55f * Mathf.Abs(a) + 0.1f * a * a, -1f + 0.25f * Mathf.Abs(a)); }));
        s.Line(v, Dark, 0.0012f, On(-0.5f, 0.9f, 0.6f), On(-0.42f, 0.78f, 0.82f), On(-0.46f, 0.6f, 0.95f), On(-0.36f, 0.44f, 1f), On(-0.38f, 0.3f, 1f));
        s.Line(v, Dark, 0.0011f, On(-0.6f, 0.9f, 0.3f), On(-0.75f, 0.76f, 0.1f), On(-0.78f, 0.7f, -0.1f), On(-0.9f, 0.55f, -0.2f));
        Teeth(s, V(0f, -0.061f, 0.031f), 0.0275f, 0.0415f, Quaternion.identity, -1f, 1f, 5, -7);

        // The jaw hangs open, a little askew.
        Quaternion jaw = Quaternion.Euler(19f, 0f, 4f);
        Vector3 hinge = V(0f, -0.024f, 0.004f);
        var j = new Volume();
        j.Ball(V(0f, -0.071f, 0.071f), V(0.015f, 0.01f, 0.007f), 0.01f);
        foreach (float side in Sides)
        {
            j.Ball(V(side * 0.053f, 0.001f, 0f), V(0.0085f, 0.0045f, 0.0045f), 0.004f)
                .Limb(V(side * 0.052f, 0f, 0f), V(side * 0.05f, -0.018f, 0.005f), 0.004f, 0.0045f, 0.006f)
                .Ball(V(side * 0.0495f, -0.031f, 0.011f), V(0.0042f, 0.026f, 0.0165f), 0.008f, Quaternion.Euler(-12f, 0f, 0f))
                .Limb(V(side * 0.049f, -0.014f, 0.02f), V(side * 0.049f, 0.008f, 0.027f), 0.0048f, 0.002f, 0.007f)
                .Limb(V(side * 0.048f, -0.054f, 0.01f), V(side * 0.036f, -0.066f, 0.046f), 0.0062f, 0.007f, 0.008f).Limb(V(side * 0.036f, -0.066f, 0.046f), V(side * 0.013f, -0.073f, 0.069f), 0.007f, 0.0075f, 0.008f).Limb(V(side * 0.013f, -0.073f, 0.069f), V(0f, -0.073f, 0.071f), 0.0075f, 0.0075f, 0.008f)
                .Limb(V(side * 0.041f, -0.05f, 0.022f), V(side * 0.03f, -0.056f, 0.047f), 0.006f, 0.0058f, 0.012f).Limb(V(side * 0.03f, -0.056f, 0.047f), V(side * 0.012f, -0.058f, 0.063f), 0.0058f, 0.0055f, 0.012f).Limb(V(side * 0.012f, -0.058f, 0.063f), V(0f, -0.058f, 0.066f), 0.0055f, 0.0055f, 0.012f)
                .CarveBall(V(side * 0.031f, -0.066f, 0.062f), V(0.002f, 0.002f, 0.004f), 0.0015f);
        }
        j.Fold(p => 0.001f * (Patches(p, 60f) - 0.5f));
        int below = s.Count;
        Bone(s, j, 0.0046f);
        Teeth(s, V(0f, -0.0535f, 0.026f), 0.0255f, 0.0395f, Quaternion.identity, 1f, 0.94f, -2, 4, 6, -6);
        s.Move(below, hinge, jaw, 1f);
        s.Shade(from, (p, n, c) => Color.Lerp(c, Suture.Color, 0.55f * Mathf.Clamp01(-n.y - 0.2f) + 0.35f * Mathf.SmoothStep(0f, 1f, (Patches(p, 34f) - 0.52f) * 5f)));
        // A spring and a pin on each side hold it.
        foreach (float side in Sides)
        {
            Vector3 a = V(side * 0.0705f, -0.001f, 0.014f), b = hinge + jaw * V(side * 0.0545f, -0.034f, 0.012f);
            s.Lathe(Pin, a - V(side * 0.006f, 0f, 0f), V(side, 0f, 0f), 10, P(0.0038f, 0f), P(0.0038f, 0.006f), P(0.0028f, 0.0075f), P(0f, 0.008f));
            s.Lathe(Pin, b - V(side * 0.003f, 0f, 0f), V(side, 0f, 0f), 10, P(0.0034f, 0f), P(0.0034f, 0.004f), P(0.0024f, 0.0055f), P(0f, 0.006f));
            Coil(s, a + V(side * 0.0015f, 0f, 0f), b + V(side * 0.003f, 0f, 0f), 0.0026f, 11);
        }
        s.Move(from, place, look, 1f);
    }

    static void Coil(Sculpt s, Vector3 a, Vector3 b, float wide, int turns)
    {
        Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Vector3.forward).normalized, y = Vector3.Cross(way, x);
        Lean.Cord(s, Wire, Enumerable.Range(0, turns * 8 + 1).Select(i => Vector3.Lerp(a, b, i / (turns * 8f)) + (x * Mathf.Cos(i * Mathf.PI / 4f) + y * Mathf.Sin(i * Mathf.PI / 4f)) * wide).ToArray(), _ => 0.0007f, 4);
    }

    static void Bone(Sculpt s, Volume v, float cell, Vector3 place = default, Quaternion? turn = null)
    {
        int from = s.Count;
        v.Skin(s, Old, cell);
        s.Wear(from, v, 0.75f);
        s.Move(from, place, turn ?? Quaternion.identity, 1f);
    }

    // x across, y along the spine, z to the belly. The body of the bone is around zero.
    static void Vertebra(Sculpt s, Vector3 at, Quaternion turn, float wide, float high, float wing, float spike, float droop)
    {
        var v = new Volume().Block(Vector3.zero, V(wide, high * 0.5f, wide * 0.76f), Mathf.Min(wide * 0.6f, high * 0.24f), 0.004f)
            .Ball(V(0f, 0f, wide * 0.2f), V(wide * 0.98f, high * 0.5f, wide * 0.66f), 0.004f);
        v.Fold(p => 0.0021f * Mathf.Max(0f, 1f - Mathf.Pow(p.y / (high * 0.4f), 2f)) * (p.z > -wide * 0.8f ? 1f : 0f));
        foreach (float side in Sides)
        {
            v.Limb(V(side * wide * 0.62f, high * 0.12f, -wide * 0.5f), V(side * wide * 0.66f, high * 0.1f, -wide * 1.3f), 0.0045f, 0.0052f, 0.004f)
                .Limb(V(side * wide * 0.66f, high * 0.1f, -wide * 1.3f), V(0f, -high * 0.1f, -wide * 1.75f), 0.005f, 0.0048f, 0.005f)
                .Limb(V(side * wide * 0.66f, high * 0.12f, -wide * 1.2f), V(side * (wide + wing), high * 0.22f, -wide * 1.45f), 0.0048f, 0.0042f, 0.005f)
                .Limb(V(side * wide * 0.6f, -high * 0.45f, -wide * 1.35f), V(side * wide * 0.6f, high * 0.5f, -wide * 1.3f), 0.0042f, 0.0042f, 0.004f);
        }
        v.Limb(V(0f, -high * 0.1f, -wide * 1.7f), V(0f, -high * 0.1f - droop, -wide * 1.7f - spike), 0.0044f, 0.0042f, 0.005f);
        v.Limb(V(0f, -high * 0.3f, -wide * 1.7f), V(0f, -high * 0.3f - droop, -wide * 1.7f - spike), 0.0036f, 0.004f, 0.005f);
        Bone(s, v, 0.0058f, at, turn);
    }

    // Around the joint: a loop of wire with the ends twisted.
    static void Tie(Sculpt s, Vector3 at, Vector3 way, float size)
    {
        way.Normalize();
        Vector3 x = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(way, x);
        for (int k = 0; k < 2; k++) Lean.Cord(s, Wire, Circle(at + way * (k * 0.0024f), x * size, y * size, 12, k * 40f, 360f + k * 40f), _ => 0.0009f, 4);
        Vector3 end = at + x * size;
        Lean.Cord(s, Wire, Enumerable.Range(0, 13).Select(i => end + x * (i * 0.0012f) + (way * Mathf.Cos(i * 1.6f) + y * Mathf.Sin(i * 1.6f)) * 0.0013f).ToArray(), _ => 0.0011f, 4);
    }

    // Sits with its knees drawn up, as it was found. Wire holds it together, with a loop to hang it on. 50 x 120 x 40 cm.
    public static GameObject Skeleton()
    {
        var s = new Sculpt();
        Vector3 hips = V(0f, 0.1f, -0.085f), head = V(0.035f, 0.925f, -0.03f);
        Quaternion look = Quaternion.Euler(8f, -8f, -13f);

        // The pelvis, tipped back because he sits.
        var pelvis = new Volume();
        pelvis.Block(V(0f, 0.045f, -0.035f), V(0.036f, 0.038f, 0.012f), 0.01f, 0.012f, Quaternion.Euler(-14f, 0f, 0f)).Limb(V(0f, 0.012f, -0.036f), V(0f, -0.045f, -0.018f), 0.017f, 0.006f, 0.014f);
        foreach (float side in Sides)
        {
            pelvis.Ball(V(side * 0.088f, 0.062f, -0.002f), V(0.0075f, 0.07f, 0.06f), 0.012f, Quaternion.Euler(8f, side * 28f, side * -24f));
            Vector3[] crest = Bow(V(side * 0.044f, 0.075f, -0.046f), V(side * 0.085f, 0.125f, -0.032f), V(side * 0.122f, 0.122f, 0.012f), V(side * 0.118f, 0.082f, 0.05f), V(side * 0.1f, 0.045f, 0.05f));
            for (int i = 2; i < crest.Length; i += 2) pelvis.Limb(crest[i - 2], crest[i], 0.0072f, 0.0072f, 0.01f);
            pelvis.Ball(V(side * 0.09f, 0.006f, 0.016f), V(0.026f, 0.028f, 0.028f), 0.016f)
                .Limb(V(side * 0.082f, 0.004f, 0.03f), V(side * 0.014f, -0.022f, 0.066f), 0.011f, 0.0085f, 0.01f).Limb(V(side * 0.014f, -0.014f, 0.066f), V(side * 0.012f, -0.044f, 0.058f), 0.0105f, 0.0075f, 0.008f)
                .Limb(V(side * 0.014f, -0.044f, 0.056f), V(side * 0.055f, -0.074f, 0.016f), 0.0068f, 0.011f, 0.008f).Limb(V(side * 0.057f, -0.077f, 0.004f), V(side * 0.082f, -0.012f, -0.002f), 0.0165f, 0.015f, 0.012f)
                .CarveBall(V(side * 0.118f, 0.004f, 0.026f), V(0.023f, 0.023f, 0.023f), 0.003f);
            for (int i = 0; i < 4; i++) pelvis.CarveBall(V(side * (0.019f - i * 0.0022f), 0.068f - i * 0.0165f, -0.022f + i * 0.001f), V(0.0036f, 0.003f, 0.008f), 0.003f);
        }
        pelvis.Cut(V(0f, -0.1f, 0f), Vector3.down);
        pelvis.Fold(p => 0.0014f * (Patches(p, 45f) - 0.5f));
        Bone(s, pelvis, 0.0068f, hips);

        // Twenty-four vertebrae, thick below and thin above, with what is left of the discs.
        Vector3[] line = Bow(hips + V(0f, 0.098f, -0.022f), V(0f, 0.27f, -0.092f), V(0f, 0.42f, -0.122f), V(0.002f, 0.58f, -0.13f), V(0.01f, 0.72f, -0.098f), V(0.018f, 0.8f, -0.062f), head + look * V(0f, -0.036f, -0.02f));
        float[] tall = Enumerable.Range(0, 24).Select(i => i < 5 ? 1.35f - i * 0.03f : i < 17 ? 1.08f - (i - 5) * 0.026f : 0.62f).ToArray();
        float whole = 0f, all = tall.Sum();
        for (int i = 1; i < line.Length; i++) whole += (line[i] - line[i - 1]).magnitude;
        (Vector3 at, Vector3 way) Along(float part)
        {
            float left = part * whole;
            for (int i = 1; i < line.Length; i++)
            {
                float step = (line[i] - line[i - 1]).magnitude;
                if (left <= step || i == line.Length - 1) return (Vector3.LerpUnclamped(line[i - 1], line[i], left / step), (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 2, 0)]).normalized);
                left -= step;
            }
            throw new InvalidOperationException("No spine.");
        }
        var chest = new List<Vector3>();
        float gone = 0f;
        for (int i = 0; i < 24; i++)
        {
            (Vector3 at, Vector3 way) = Along((gone + tall[i] / 2f) / all);
            float high = tall[i] / all * whole, wide = i < 5 ? 0.0225f - i * 0.0006f : i < 17 ? 0.019f - (i - 5) * 0.0006f : 0.0108f;
            Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, way), way) * Quaternion.Euler(0f, 0f, Mathf.Sin(i * 3.1f) * 2.5f);
            Vertebra(s, at, turn, wide, high * 0.8f, i < 5 ? 0.019f : i < 17 ? 0.0135f : 0.006f, i < 5 ? 0.017f : i < 17 ? 0.013f : i == 17 ? 0.019f : 0.01f, i < 5 ? 0.002f : i < 17 ? 0.013f : 0.005f);
            Vector3 between = Along(gone / all).at;
            s.Lathe(Disc, between - way * high * 0.13f, way, 12, P(wide * 0.82f, 0f), P(wide * 0.93f, high * 0.13f), P(wide * 0.82f, high * 0.26f));
            if (i >= 5 && i < 17) chest.Insert(0, at + turn * V(0f, high * 0.2f, -wide * 0.7f));
            gone += tall[i];
        }

        // The breastbone leans forward below.
        Vector3 top = V(0.01f, 0.688f, 0.045f), end = V(0.004f, 0.5f, 0.082f);
        Vector3 Breast(float t) => Vector3.LerpUnclamped(top, end, t);
        Quaternion lean = Quaternion.LookRotation(Vector3.Cross(Vector3.right, (top - end).normalized), top - end);
        var plate = new Volume().Block(V(0f, -0.018f, 0f), V(0.024f, 0.021f, 0.0058f), 0.0056f, 0.006f).Block(V(0f, -0.085f, 0f), V(0.0155f, 0.052f, 0.005f), 0.0048f, 0.008f).Limb(V(0f, -0.13f, 0f), V(0.002f, -0.172f, 0.002f), 0.0065f, 0.0028f, 0.008f).CarveBall(V(0f, 0.008f, 0f), V(0.012f, 0.008f, 0.02f), 0.004f);
        foreach (float side in Sides) for (int i = 0; i < 6; i++) plate.CarveBall(V(side * (i == 0 ? 0.026f : 0.0185f), -0.028f - i * 0.0195f, 0f), V(0.005f, 0.0055f, 0.012f), 0.003f);
        Bone(s, plate, 0.005f, top, lean);

        float[] broad = { 0.058f, 0.083f, 0.1f, 0.113f, 0.122f, 0.129f, 0.133f, 0.133f, 0.129f, 0.121f, 0.108f, 0.092f }, stop = { 0.8f, 0.8f, 0.79f, 0.78f, 0.77f, 0.75f, 0.72f, 0.67f, 0.62f, 0.57f, 0.43f, 0.3f }, sinks = { 0.052f, 0.066f, 0.078f, 0.088f, 0.096f, 0.102f, 0.108f, 0.11f, 0.11f, 0.106f, 0.12f, 0.12f };
        foreach (float side in Sides)
        {
            Vector3 arch = Vector3.zero;
            for (int i = 0; i < 12; i++)
            {
                int which = i;
                Vector3 root = chest[i] + V(side * 0.012f, 0f, 0f);
                float front = Mathf.Min(0.108f, 0.03f + i * 0.019f) - 0.012f, deep = front - root.z;
                Vector3 Rib(float a) => root + V(side * Mathf.Pow(Mathf.Sin(a), 0.86f) * broad[which], -sinks[which] * (1f - Mathf.Cos(a)) / 2f, deep * (1f - Mathf.Cos(a)) / 2f - 0.024f * Mathf.Max(0f, Mathf.Sin(2f * a)));
                // One is broken off short.
                bool isBroken = i == 5 && side > 0f;
                float far = (isBroken ? 0.5f : stop[i]) * Mathf.PI;
                Vector3[] path = Enumerable.Range(0, 19).Select(k => Rib(Mathf.Max(0.001f, k / 18f * far))).ToArray();
                float shift = i * 1.7f + side;
                int from = s.Count;
                Strip(s, Old, path, Vector3.up, u => (which == 0 ? 0.0074f : 0.0062f) * (u < 0.06f ? 0.95f : u < 0.12f ? 0.72f : 0.85f + 0.22f * u + 0.05f * Mathf.Sin(u * 21f + shift)) * (which > 9 ? 1.12f - 0.5f * u : 1f), u => 0.0034f * (u < 0.06f ? 1.5f : 1.1f - 0.15f * u), 9);
                Vector3 tip = path[18];
                s.Shade(from, (p, n, c) => Color.Lerp(c, Gristle.Color, 0.65f * Mathf.SmoothStep(0f, 1f, 1f - (p - tip).magnitude / 0.025f) + 0.3f * Mathf.Clamp01(-n.y) + 0.35f * Mathf.SmoothStep(0f, 1f, (Patches(p, 48f) - 0.5f) * 5f)));
                if (isBroken)
                {
                    for (int k = 0; k < 4; k++) Lean.Cord(s, Old, new[] { tip + V(-0.002f, -0.0045f + k * 0.003f, -0.002f), tip + V(0.0005f * k, -0.005f + k * 0.0032f, 0.007f + 0.004f * Mathf.Sin(k * 2.7f)) }, u => u > 0.5f ? 0f : 0.0022f, 5);
                    continue;
                }
                if (i > 9) continue;
                // Dried gristle runs on to the breastbone, below that to the rib above.
                Vector3 goal = i < 7 ? Breast(0.14f + i * 0.105f) + lean * V(side * (i == 0 ? 0.021f : 0.0135f), 0f, 0f) : arch;
                Vector3 ahead = (path[18] - path[16]).normalized;
                Vector3[] gristle = Bow(tip - ahead * 0.004f, Vector3.Lerp(tip, goal, 0.42f) + ahead * 0.012f + V(0f, i < 3 ? 0f : -0.006f, 0f), goal);
                Strip(s, Gristle, gristle, Vector3.up, u => 0.0062f - 0.0016f * u, _ => 0.0032f, 7);
                arch = gristle[5];
            }
        }

        foreach (float side in Sides)
        {
            bool isLeft = side < 0f;
            Vector3 A(float x, float y, float z) => V(side * x, y, z);
            Vector3 shoulder = V(0.01f + side * 0.17f, isLeft ? 0.735f : 0.705f, -0.055f), elbow = isLeft ? V(-0.226f, 0.468f, -0.075f) : V(0.222f, 0.43f, 0.01f), wrist = isLeft ? V(-0.128f, 0.508f, 0.125f) : V(0.215f, 0.19f, 0.09f);
            // Collarbone: bends forward first, then back.
            Vector3 inner = Breast(0f) + V(side * 0.021f, 0.006f, -0.002f), outer = shoulder + V(side * 0.004f, 0.036f, -0.004f);
            Rod(s, Old, Bow(inner, Vector3.Lerp(inner, outer, 0.3f) + V(0f, 0.004f, 0.018f), Vector3.Lerp(inner, outer, 0.72f) + V(0f, 0.004f, -0.012f), outer), t => 0.0058f + 0.0042f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 4f), 9);

            // The shoulder blade: a thin triangle with a ridge that ends above the joint.
            Vector3 mid = shoulder + V(-side * 0.055f, -0.06f, -0.062f);
            Quaternion lies = Quaternion.Euler(6f, side * -32f, side * 7f);
            var blade = new Volume();
            Vector3[] rim = { A(0.046f, 0.05f, 0.008f), A(0.012f, 0.072f, 0.004f), A(-0.042f, 0.062f, 0f), A(-0.044f, 0.01f, 0f), A(-0.02f, -0.078f, 0f), A(0.004f, -0.042f, 0f), A(0.044f, 0.03f, 0.006f) };
            for (int i = 1; i < rim.Length; i++) blade.Limb(rim[i - 1], rim[i], 0.0042f, 0.0042f, 0.004f);
            foreach (Vector3 r in new[] { rim[1], rim[2], rim[3], rim[4], rim[5] }) blade.Limb(A(-0.008f, 0.022f, 0.001f), Vector3.Lerp(A(-0.008f, 0.022f, 0.001f), r, 0.85f), 0.0034f, 0.0034f, 0.024f);
            blade.Ball(A(0.05f, 0.044f, 0.01f), V(0.0095f, 0.018f, 0.0125f), 0.008f)
                .Limb(A(-0.04f, 0.036f, -0.003f), A(0.022f, 0.056f, -0.014f), 0.0036f, 0.005f, 0.006f).Limb(A(0.022f, 0.056f, -0.014f), A(0.062f, 0.082f, -0.004f), 0.005f, 0.0072f, 0.005f)
                .Limb(A(0.034f, 0.064f, 0.008f), A(0.046f, 0.07f, 0.032f), 0.0055f, 0.0048f, 0.005f);
            Bone(s, blade, 0.0058f, mid, lies);

            // The upper arm, from the top down along -y, x away from the body.
            float reach = (elbow - shoulder).magnitude;
            var humerus = new Volume().Ball(V(-side * 0.008f, 0.002f, 0f), V(0.021f, 0.021f, 0.021f)).Ball(A(0.011f, -0.006f, 0.003f), V(0.0125f, 0.017f, 0.015f), 0.008f)
                .Limb(A(0.004f, -0.01f, 0f), V(0f, -0.07f, 0f), 0.0155f, 0.0108f, 0.02f).Limb(V(0f, -0.07f, 0f), V(0f, -reach * 0.72f, 0.003f), 0.0108f, 0.0096f, 0.014f).Ball(A(0.005f, -reach * 0.42f, 0.002f), V(0.009f, 0.035f, 0.009f), 0.012f)
                .Limb(V(0f, -reach * 0.72f, 0.003f), V(0f, -reach * 0.93f, 0f), 0.0096f, 0.0105f, 0.014f).Limb(V(-0.022f, -reach * 0.94f, 0f), V(0.022f, -reach * 0.94f, 0f), 0.0082f, 0.0082f, 0.016f)
                .Limb(V(-0.015f, -reach + 0.003f, 0.003f), V(0.015f, -reach + 0.003f, 0.003f), 0.0098f, 0.0098f, 0.005f).CarveBall(V(0f, -reach * 0.93f, -0.0125f), V(0.0095f, 0.012f, 0.007f), 0.004f).CarveBall(V(0f, -reach * 0.93f, 0.0135f), V(0.0085f, 0.009f, 0.0055f), 0.004f).Crease(0.003f, 0.002f, A(0.004f, 0f, 0.021f), A(0.002f, -0.055f, 0.013f));
            Vector3 bone = (elbow - shoulder).normalized, fore = (wrist - elbow).normalized;
            Bone(s, humerus.Fold(p => 0.0012f * (Patches(p, 40f) - 0.5f)), 0.0062f, shoulder, Quaternion.LookRotation(Vector3.ProjectOnPlane(fore, bone), -bone));

            // The two of the forearm: the ulna hooks around the elbow, the radius is thick at the wrist.
            Vector3 thumb = isLeft ? Vector3.right : V(-0.1f, 0.3f, 1f), palm = isLeft ? Vector3.down : V(-1f, 0f, 0.15f);
            float length = (wrist - elbow).magnitude;
            var ulna = new Volume().Limb(V(0f, 0.012f, -0.012f), V(0f, -0.02f, -0.006f), 0.0098f, 0.0098f, 0.008f).Limb(V(0f, -0.018f, -0.004f), V(0f, -0.022f, 0.01f), 0.0085f, 0.005f, 0.006f).Limb(V(0f, -0.02f, -0.006f), V(0f, -0.1f, -0.002f), 0.0098f, 0.0068f, 0.01f).Limb(V(0f, -0.1f, -0.002f), V(0.002f, -length + 0.012f, 0f), 0.0068f, 0.0055f, 0.01f).Ball(V(0.002f, -length + 0.009f, 0f), V(0.0082f, 0.008f, 0.0078f), 0.006f).Limb(V(0.004f, -length + 0.008f, -0.005f), V(0.004f, -length - 0.002f, -0.006f), 0.003f, 0.002f, 0.004f);
            var radius = new Volume().Limb(V(0f, -0.012f, 0f), V(0f, -0.019f, 0f), 0.0108f, 0.0102f).Limb(V(0f, -0.018f, 0f), V(0f, -0.04f, 0f), 0.0068f, 0.0068f, 0.006f).Ball(V(-0.003f, -0.045f, 0f), V(0.0085f, 0.01f, 0.0085f), 0.006f).Limb(V(0f, -0.04f, 0f), V(0.005f, -length * 0.55f, 0f), 0.0068f, 0.0072f, 0.008f).Limb(V(0.005f, -length * 0.55f, 0f), V(0f, -length + 0.018f, 0f), 0.0072f, 0.0095f, 0.008f).Ball(V(0f, -length + 0.009f, 0f), V(0.0148f, 0.0115f, 0.0105f), 0.01f);
            Vector3 aside = Vector3.ProjectOnPlane(Vector3.Cross(bone, fore), fore).normalized;
            if (Vector3.Dot(aside, thumb) < 0f) aside = -aside;
            Quaternion Lower(Vector3 a, Vector3 b) => Quaternion.LookRotation(Vector3.ProjectOnPlane(-bone, b - a), a - b);
            Bone(s, ulna, 0.0055f, elbow - aside * 0.006f, Lower(elbow - aside * 0.006f, wrist - aside * 0.012f));
            Bone(s, radius, 0.0055f, elbow + aside * 0.0135f, Lower(elbow + aside * 0.0135f, wrist + aside * 0.009f));
            Hand(s, wrist, isLeft ? V(0.12f, -0.12f, 1f) : V(-0.12f, -1f, 0.45f), thumb, palm, isLeft ? new[] { 6f, 34f, 66f, 92f } : new[] { 3f, 14f, 32f, 52f }, !isLeft);

            Vector3 hip = hips + V(side * 0.112f, 0.004f, 0.024f), knee = V(side * 0.135f, 0.46f, isLeft ? 0.142f : 0.125f), ankle = V(side * (isLeft ? 0.115f : 0.15f), 0.062f, 0.09f);
            Vector3 thigh = (knee - hip).normalized, shin = (ankle - knee).normalized;
            float upper = (knee - hip).magnitude, lower = (ankle - knee).magnitude;
            var femur = new Volume().Ball(Vector3.zero, Vector3.one * 0.0215f).Limb(Vector3.zero, A(0.034f, -0.024f, 0f), 0.0125f, 0.0145f, 0.008f).Ball(A(0.044f, -0.018f, -0.004f), V(0.0145f, 0.023f, 0.018f), 0.012f).Ball(A(0.022f, -0.052f, -0.01f), V(0.0085f, 0.012f, 0.009f), 0.01f)
                .Limb(A(0.034f, -0.032f, 0f), A(0.029f, -upper * 0.42f, 0.01f), 0.0162f, 0.0122f, 0.018f).Limb(A(0.029f, -upper * 0.42f, 0.01f), A(0.01f, -upper * 0.82f, 0.003f), 0.0122f, 0.0145f, 0.02f).Limb(A(0.01f, -upper * 0.82f, 0.003f), A(0.003f, -upper + 0.022f, 0f), 0.0145f, 0.0225f, 0.02f)
                .Ball(V(-0.0195f, -upper + 0.014f, -0.007f), V(0.0155f, 0.02f, 0.0255f), 0.01f).Ball(V(0.0195f, -upper + 0.014f, -0.007f), V(0.0155f, 0.02f, 0.0255f), 0.01f).CarveBall(V(0f, -upper + 0.002f, -0.022f), V(0.0065f, 0.02f, 0.017f), 0.005f).Crease(0.006f, 0.0025f, V(0f, -upper + 0.03f, 0.024f), V(0f, -upper, 0.02f)).Fold(p => 0.0015f * (Patches(p, 38f) - 0.5f));
            // His knees are bent sharply, so the front of the thigh looks up.
            Bone(s, femur, 0.0072f, hip, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up + Vector3.forward * 0.4f, thigh), -thigh));
            var tibia = new Volume().Ball(V(-0.018f, -0.018f, -0.002f), V(0.0215f, 0.0105f, 0.0215f), 0.01f).Ball(V(0.018f, -0.018f, -0.002f), V(0.0215f, 0.0105f, 0.0215f), 0.01f).Limb(V(0f, -0.022f, 0f), V(0f, -0.075f, 0.004f), 0.023f, 0.0145f, 0.016f).Ball(V(0f, -0.052f, 0.019f), V(0.0085f, 0.015f, 0.0075f), 0.01f)
                .Limb(V(0f, -0.075f, 0.002f), V(0f, -lower * 0.68f, 0f), 0.0135f, 0.0105f, 0.014f).Limb(V(0f, -0.06f, 0.016f), V(0f, -lower * 0.62f, 0.0075f), 0.0045f, 0.0038f, 0.009f).Limb(V(0f, -lower * 0.68f, 0f), V(0f, -lower + 0.022f, 0f), 0.0105f, 0.017f, 0.014f).Limb(A(-0.014f, -lower + 0.024f, 0f), A(-0.0185f, -lower - 0.002f, 0.001f), 0.0095f, 0.006f, 0.01f).Fold(p => 0.0014f * (Patches(p, 38f) - 0.5f));
            Quaternion stands = Quaternion.LookRotation(Vector3.ProjectOnPlane(V(side * 0.12f, 0f, 1f), shin), -shin);
            Bone(s, tibia, 0.0068f, knee, stands);
            var fibula = new Volume().Ball(A(0.032f, -0.036f, -0.013f), V(0.0088f, 0.012f, 0.0095f)).Limb(A(0.032f, -0.036f, -0.013f), A(0.03f, -lower * 0.5f, -0.013f), 0.0058f, 0.0056f, 0.008f).Limb(A(0.03f, -lower * 0.5f, -0.013f), A(0.0245f, -lower + 0.02f, -0.004f), 0.0056f, 0.0062f, 0.008f).Limb(A(0.0245f, -lower + 0.024f, -0.004f), A(0.0245f, -lower - 0.012f, -0.003f), 0.0085f, 0.005f, 0.008f);
            Bone(s, fibula, 0.0058f, knee, stands);
            Bone(s, new Volume().Ball(Vector3.zero, V(0.021f, 0.0225f, 0.0092f)).Limb(Vector3.zero, V(0f, -0.022f, -0.001f), 0.008f, 0.004f, 0.01f), 0.0062f, knee + V(0f, 0.018f, 0.029f), Quaternion.Euler(-34f, side * 8f, 0f));
            Foot(s, ankle, side, side * (isLeft ? 7f : 12f));

            Tie(s, elbow + aside * 0.004f, Vector3.Cross(bone, fore), 0.0195f);
            Tie(s, knee + shin * 0.006f, Vector3.Cross(thigh, shin) + V(0f, 0.2f, 0f), 0.029f);
            Tie(s, wrist, fore, 0.0165f);
            Tie(s, ankle, V(1f, 0.1f, 0f), 0.025f);
            // A long pin through the shoulder.
            s.Lathe(Pin, shoulder + V(side * 0.0165f, 0.003f, 0.002f), V(side, 0.1f, 0.1f), 12, P(0.0065f, 0f), P(0.0065f, 0.0022f), P(0.005f, 0.0036f), P(0f, 0.004f));
            Tie(s, shoulder + V(-side * 0.012f, 0.004f, 0f), V(side, 0f, 0.2f), 0.0235f);
        }

        var skull = new Sculpt();
        Skull(skull, head, look);
        // The rod out of the top of the skull, a nut, and the hook it hung on.
        Vector3 crown = head + look * V(0f, 0.105f, -0.02f), up = look * Vector3.up;
        s.Lathe(Pin, crown - up * 0.001f, up, 18, P(0.0125f, 0f), P(0.0125f, 0.0016f), P(0.0115f, 0.0026f), P(0f, 0.0028f));
        s.Lathe(Pin, crown + up * 0.0016f, up, 6, P(0.0066f, 0f), P(0.0066f, 0.0052f), P(0.0058f, 0.006f), P(0f, 0.0062f));
        Vector3 hook = V(0.056f, 1.115f, -0.036f);
        Rod(s, Wire, Bow(crown, crown + up * 0.03f, hook + V(0.004f, -0.032f, 0f), hook + V(0.021f, 0f, 0f), hook + V(0.017f, 0.035f, 0f), hook + V(-0.004f, 0.05f, 0f), hook + V(-0.022f, 0.036f, 0f), hook + V(-0.021f, 0.013f, 0.002f), hook + V(-0.01f, 0.003f, 0.004f)), _ => 0.0026f, 7);

        // Dust on top, damp below.
        Color dust = Paint.Of("#7f7763").Color, damp = Paint.Of("#251a0d").Color;
        foreach (Sculpt part in new[] { s, skull }) part.Shade(0, (p, n, c) =>
        {
            Color old = Color.Lerp(c, damp, Mathf.Clamp01(0.62f * Mathf.SmoothStep(0f, 1f, (0.17f - p.y) / 0.17f) + 0.6f * Mathf.SmoothStep(0f, 1f, (Patches(p, 19f) - 0.5f) * 4f)) * 0.8f);
            return Color.Lerp(old, dust, 0.3f * Mathf.Clamp01(n.y * 1.6f - 0.7f) * Patches(p + V(2f, 0f, 1f), 40f));
        });
        return Fine(Good.Skeleton, (s, 16500), (skull, 8000));
    }

    static void Hand(Sculpt s, Vector3 wrist, Vector3 along, Vector3 thumb, Vector3 palm, float[] bends, bool isMissing)
    {
        along.Normalize();
        thumb = Vector3.ProjectOnPlane(thumb, along).normalized;
        palm = Vector3.ProjectOnPlane(Vector3.ProjectOnPlane(palm, along), thumb).normalized;
        Vector3 At(float a, float t, float p) => wrist + along * a + thumb * t + palm * p;
        // Two rows of four small stones.
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 4; i++) Egg(s, Old.Times(0.9f + 0.05f * ((i + row) % 3)), At(0.0085f + row * 0.0125f - 0.0015f * Mathf.Abs(i - 1.5f), (1.5f - i) * (0.0092f + row * 0.0012f), -0.002f * Mathf.Cos(i - 1.5f)), V(0.0064f, 0.0076f + (i + row) % 2 * 0.0008f, 0.0066f), Quaternion.LookRotation(palm, along) * Quaternion.Euler(0f, 0f, i * 37f), 6, 8);
        float[] first = { 0.036f, 0.058f, 0.055f, 0.05f, 0.046f }, second = { 0.028f, 0.036f, 0.04f, 0.037f, 0.029f }, third = { 0f, 0.022f, 0.026f, 0.024f, 0.018f }, last = { 0.02f, 0.016f, 0.017f, 0.017f, 0.015f };
        for (int f = 0; f < 5; f++)
        {
            float out_ = f == 0 ? 0.72f : (2.3f - f) * 0.085f, thick = f == 0 ? 0.0056f : 0.0046f - 0.0003f * Mathf.Abs(f - 2f);
            Vector3 way = (along + thumb * out_).normalized, from = At(0.0265f - (f == 0 ? 0.008f : 0f), f == 0 ? 0.0165f : (2.5f - f) * 0.0098f, f == 0 ? 0.004f : -0.002f);
            Vector3 Bend(float degrees) => (way * Mathf.Cos(degrees * Mathf.Deg2Rad) + palm * Mathf.Sin(degrees * Mathf.Deg2Rad)).normalized;
            float more = f * 3f;
            Vector3 knuckle = from + Bend(bends[0]) * first[f], two = knuckle + Bend(bends[1] * (f == 0 ? 0.5f : 1f) + more) * second[f], three = two + Bend(bends[2] + more) * third[f], tip = three + Bend((f == 0 ? bends[1] : bends[3]) + more) * last[f];
            Small(s, from, knuckle, thick);
            Small(s, knuckle, two, thick * 0.88f);
            if (f > 0) Small(s, two, three, thick * 0.76f);
            // The little finger lost its end long ago.
            if (isMissing && f == 4) continue;
            Rod(s, Old, new[] { 0.02f, 0.2f, 0.6f, 0.9f, 1f }.Select(t => Vector3.Lerp(three, tip, t)).ToArray(), t => thick * new[] { 0.95f, 0.72f, 0.42f, 0.6f, 0.4f }[Mathf.RoundToInt(t * 4f)], 7);
        }
    }

    static void Foot(Sculpt s, Vector3 ankle, float side, float yaw)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        float floor = -ankle.y;
        Vector3 A(float x, float y, float z) => V(side * x, y, z);
        var heel = new Volume().Limb(A(0.003f, floor + 0.022f, -0.04f), A(0.006f, floor + 0.025f, 0.012f), 0.0175f, 0.013f, 0.01f).Limb(A(-0.004f, floor + 0.034f, -0.006f), A(-0.006f, floor + 0.034f, 0.006f), 0.0095f, 0.0095f, 0.01f).Ball(A(0.002f, floor + 0.024f, -0.052f), V(0.0155f, 0.019f, 0.0135f), 0.01f)
            .Ball(V(0f, -0.007f, 0.002f), V(0.0165f, 0.0145f, 0.0215f), 0.004f).Limb(A(-0.004f, -0.013f, 0.018f), A(-0.009f, -0.016f, 0.033f), 0.0105f, 0.0115f, 0.008f).Cut(V(0f, floor + 0.002f, 0f), Vector3.down).Fold(p => 0.0014f * (Patches(p, 60f) - 0.5f));
        Bone(s, heel, 0.006f, ankle, turn);
        Vector3 At(float x, float y, float z) => ankle + turn * A(x, y, z);
        Egg(s, Old, At(-0.011f, -0.019f, 0.0475f), V(0.0145f, 0.0125f, 0.0072f), turn, 7, 10);
        Egg(s, Old, At(0.0145f, floor + 0.0245f, 0.036f), V(0.0115f, 0.0115f, 0.015f), turn, 7, 10);
        for (int i = 0; i < 3; i++) Egg(s, Old, At(-0.0205f + i * 0.0118f, -0.0215f - i * 0.001f, 0.0605f), V(0.0068f, 0.0112f, 0.0092f), turn, 6, 9);
        for (int f = 0; f < 5; f++)
        {
            float thick = f == 0 ? 0.0078f : 0.0046f, reach = new[] { 0.108f, 0.114f, 0.11f, 0.103f, 0.095f }[f];
            Vector3 from = At(-0.021f + f * 0.0108f, floor + 0.036f - f * 0.0042f, f < 3 ? 0.067f : 0.052f), ball = At(-0.03f + f * 0.0142f, floor + 0.0105f - f * 0.0005f, reach), toe = At(-0.031f + f * 0.0155f, floor + (f == 0 ? 0.0095f : 0.0125f), reach + (f == 0 ? 0.027f : 0.02f)), end = At(-0.03f + f * 0.016f, floor + 0.005f, reach + (f == 0 ? 0.045f : 0.034f));
            Small(s, from, ball, thick);
            Small(s, ball, toe, thick * 0.85f);
            Rod(s, Old, new[] { 0.02f, 0.2f, 0.6f, 0.9f, 1f }.Select(t => Vector3.Lerp(toe, end, t)).ToArray(), t => thick * new[] { 0.95f, 0.75f, 0.55f, 0.7f, 0.4f }[Mathf.RoundToInt(t * 4f)], 7);
        }
    }

    // ---- The host

    static readonly Paint Stone = Paint.Of("#2c2d2f", 0.42f).With(Pattern.Stone, "#222224", 6f), Raw = Paint.Of("#67615a", 0.06f), Plaque = Paint.Of("#6b5228", 0.45f, 0.75f).With(Pattern.Metal, "#1d2a20", 22f);

    // He had it made himself, and paid for a likeness. 35 x 60 x 30 cm.
    public static GameObject Bust()
    {
        var s = new Sculpt();
        var chips = new List<(Vector3 at, float size)>();
        Vector3 head = V(0f, 0.459f, 0.01f);
        Quaternion look = Quaternion.Euler(5f, 0f, 6f);

        var body = new Volume().Ball(V(0f, 0.205f, -0.002f), V(0.122f, 0.078f, 0.083f)).Limb(V(0f, 0.19f, 0f), V(0f, 0.11f, 0f), 0.082f, 0.046f, 0.03f);
        foreach (float side in Sides) body.Limb(V(side * 0.05f, 0.268f, -0.012f), V(side * 0.128f, 0.232f, -0.012f), 0.034f, 0.04f, 0.03f).Ball(V(side * 0.05f, 0.205f, 0.045f), V(0.055f, 0.045f, 0.04f), 0.03f);
        // Cut off as the Romans did it: a round line below and flat where the arms begin.
        foreach (float side in Sides) body.CarveBall(V(side * 0.18f, 0.07f, 0f), V(0.108f, 0.112f, 0.3f), 0.006f).Cut(V(side * 0.166f, 0.2f, 0f), V(side, -0.16f, 0f), 0.006f);
        // The coat closes over his heart, and pulls at the buttons.
        body.Crease(0.0035f, 0.0035f, V(0.012f, 0.3f, 0.075f), V(0.016f, 0.23f, 0.09f), V(0.014f, 0.16f, 0.088f), V(0.008f, 0.1f, 0.06f));
        foreach (float side in Sides)
        {
            body.Crease(0.006f, 0.003f, V(side * 0.03f, 0.232f, 0.09f), V(side * 0.075f, 0.244f, 0.066f), V(side * 0.11f, 0.262f, 0.03f)).Crease(0.007f, 0.003f, V(side * 0.03f, 0.182f, 0.092f), V(side * 0.08f, 0.176f, 0.075f), V(side * 0.12f, 0.2f, 0.045f)).Crease(0.004f, 0.0035f, V(side * 0.108f, 0.285f, 0.02f), V(side * 0.116f, 0.24f, 0.045f), V(side * 0.124f, 0.18f, 0.04f));
        }
        // A hard, upright collar, open in front by a finger.
        body.Limb(V(0f, 0.262f, -0.012f), V(0f, 0.3f, -0.01f), 0.056f, 0.05f, 0.014f);
        for (int i = 0; i < 16; i++)
        {
            Vector3 Rim(int k) { float a = Mathf.Lerp(13f, 347f, k / 16f) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.054f, 0f, Mathf.Cos(a) * 0.055f - 0.006f); }
            body.Limb(Rim(i) + V(0f, 0.292f, 0f), Rim(i + 1) + V(0f, 0.292f, 0f), 0.0052f, 0.0052f, 0.004f).Limb(Rim(i) + V(0f, 0.302f, 0f), Rim(i + 1) + V(0f, 0.302f, 0f), 0.005f, 0.005f, 0.004f).Limb(Rim(i) + V(0f, 0.313f, 0f), Rim(i + 1) + V(0f, 0.313f, 0f), 0.0062f, 0.0062f, 0.002f);
        }
        // Epaulettes with a rolled edge.
        foreach (float side in Sides)
        {
            Quaternion slope = Quaternion.Euler(0f, 0f, side * -20f);
            Vector3 at = V(side * 0.127f, 0.269f, -0.012f);
            body.Block(at - slope * V(side * 0.03f, 0f, 0f), V(0.034f, 0.0052f, 0.021f), 0.004f, 0.003f, slope).Ball(at, V(0.036f, 0.0085f, 0.04f), 0.003f, slope);
            for (int i = 0; i < 12; i++)
            {
                Vector3 Edge(int k) => at + slope * V(Mathf.Cos(k * Mathf.PI / 6f) * 0.0345f, 0f, Mathf.Sin(k * Mathf.PI / 6f) * 0.0385f);
                body.Limb(Edge(i), Edge(i + 1), 0.0052f, 0.0052f, 0.002f);
            }
        }
        Chip(body, chips, V(0.158f, 0.262f, 0.022f), 0.017f);
        Chip(body, chips, V(-0.156f, 0.185f, 0.05f), 0.015f);
        Chip(body, chips, V(-0.03f, 0.316f, 0.05f), 0.008f);
        Chip(body, chips, V(0.075f, 0.122f, 0.05f), 0.012f);
        body.Fold(p => 0.0009f * (Patches(p, 50f) - 0.5f));
        int from = s.Count;
        body.Skin(s, Stone, 0.0052f);
        s.Wear(from, body, 0.85f);
        // Braid and buttons, as on his own coat.
        Vector3 On(float x, float up) => body.Touch(V(x, up, 0.3f), Vector3.back);
        foreach (float y in new[] { 0.245f, 0.212f, 0.179f })
        {
            float wide = 0.032f + (y - 0.179f) * 0.32f;
            foreach (float side in Sides)
            {
                foreach (float up in new[] { 0.0032f, -0.0032f }) s.Tube(Stone, Enumerable.Range(0, 11).Select(i => On(0.012f + side * Mathf.Lerp(0.004f, wide, i / 10f), y + up * (1f + 0.5f * Mathf.Sin(i * 0.3f)))).ToArray(), _ => 0.0023f, 7);
                Vector3 button = On(0.012f + side * (wide + 0.006f), y);
                s.Lathe(Stone, button - Vector3.forward * 0.003f, body.Normal(button), 18, P(0.0085f, 0f), P(0.0085f, 0.004f), P(0.0072f, 0.006f), P(0.0058f, 0.0062f), P(0.0045f, 0.0078f), P(0.002f, 0.0086f), P(0f, 0.0088f));
            }
        }

        Socle(s);
        var face = new Sculpt();
        const float Large = 1.05f;
        List<(Vector3 at, float size)> own = Face(face);
        face.Move(0, head, look, Large);
        chips.AddRange(own.Select(c => (head + look * c.at * Large, c.size * Large)));

        // Fresh stone where it broke; dust lies on it, and hands have polished what they could reach.
        Color raw = Raw.Color, dust = Paint.Of("#5d5f61").Color;
        foreach (Sculpt part in new[] { s, face }) part.Shade(0, (p, n, c) =>
        {
            float open = 0f;
            foreach ((Vector3 at, float size) in chips) open = Mathf.Max(open, Mathf.SmoothStep(0f, 1f, (1.05f - (p - at).magnitude / size) / 0.12f));
            Color stone = Color.Lerp(c, raw, open * (0.55f + 0.45f * Patches(p, 160f)));
            stone = Color.Lerp(stone, dust, 0.5f * Mathf.Clamp01(n.y * 1.7f - 0.75f) * (0.45f + Patches(p, 55f)));
            return Color.Lerp(stone, dust, 0.35f * Mathf.SmoothStep(0f, 1f, (Patches(p + V(5f, 2f, 1f), 24f) - 0.56f) * 6f));
        });
        // What ran out of the corner of the mouth is not in the stone.
        face.Stain(0, "#1c0503", 0.75f, head + look * V(0.035f, -0.079f, 0.068f), V(0.0055f, 0.018f, 0.02f));

        s.Box(Plaque, V(0f, 0.0125f, 0.1055f), V(0.036f, 0.0078f, 0.0022f), 0.0012f);
        foreach (float side in Sides) s.Lathe(Plaque, V(side * 0.032f, 0.0125f, 0.1072f), Vector3.forward, 10, P(0.002f, 0f), P(0.002f, 0.0008f), P(0f, 0.0014f));
        for (int i = 0; i < 9; i++) if (i != 4) Stroke(s, Dark, V(-0.022f + i * 0.0055f, 0.0155f, 0.1079f), V(-0.022f + i * 0.0055f + 0.0018f * Mathf.Sin(i * 2f), 0.0095f, 0.1079f), Vector3.forward, 0.0006f);
        return Fine(Good.Bust, (s, 7500), (face, 17500));
    }

    // Flat planes that meet, as stone breaks.
    static void Chip(Volume v, List<(Vector3, float)> chips, Vector3 at, float size)
    {
        v.CarveBall(at, V(size, size * 0.8f, size * 0.9f), 0.0012f, Quaternion.Euler(at.x * 900f, at.y * 700f, 30f)).CarveBall(at + V(-Mathf.Sign(at.x) * size * 0.3f, -size * 0.45f, 0f), V(size * 0.6f, size * 0.7f, size * 0.62f), 0.0012f);
        chips.Add((at, size * 1.12f));
    }

    static void Socle(Sculpt s)
    {
        int from = s.Count;
        s.Lathe(Stone, Vector3.zero, Vector3.up, 44, P(0f, 0f), P(0.103f, 0f), P(0.105f, 0.002f), P(0.105f, 0.023f), P(0.1035f, 0.0255f), P(0.098f, 0.0262f), P(0.0975f, 0.0285f), P(0.0985f, 0.032f), P(0.0965f, 0.036f), P(0.091f, 0.0378f), P(0.085f, 0.0385f), P(0.0745f, 0.044f), P(0.065f, 0.053f), P(0.0585f, 0.064f), P(0.0555f, 0.076f), P(0.056f, 0.084f), P(0.061f, 0.0855f), P(0.0655f, 0.0885f), P(0.0665f, 0.092f), P(0.0655f, 0.0955f), P(0.061f, 0.0985f), P(0.056f, 0.1f), P(0.05f, 0.112f), P(0f, 0.114f));
        s.Shade(from, (p, n, c) =>
        {
            float in_ = Mathf.Max(Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(p.y - 0.027f) / 0.004f), Mathf.Max(Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(p.y - 0.084f) / 0.004f), Mathf.SmoothStep(0f, 1f, (p.y - 0.098f) / 0.006f)));
            return c * (1f - 0.6f * in_ - 0.35f * Mathf.Clamp01(-n.y) + 0.25f * Patches(p, 40f));
        });
    }

    // Around its own middle, the chin at -0.115 and the crown at 0.11.
    static List<(Vector3, float)> Face(Sculpt s)
    {
        var chips = new List<(Vector3, float)>();
        var v = new Volume()
            .Ball(V(0f, 0.034f, -0.012f), V(0.07f, 0.082f, 0.088f))
            .Ball(V(0f, -0.03f, 0.018f), V(0.053f, 0.078f, 0.064f), 0.03f)
            .Ball(V(0f, 0.04f, 0.034f), V(0.052f, 0.044f, 0.042f), 0.02f)
            .Ball(V(0f, -0.103f, 0.0655f), V(0.0165f, 0.0125f, 0.0135f), 0.018f)
            .Ball(V(0f, -0.069f, 0.057f), V(0.034f, 0.026f, 0.0195f), 0.024f)
            .Limb(V(0f, -0.06f, -0.02f), V(-0.017f, -0.16f, 0.008f), 0.044f, 0.041f, 0.02f)
            .Ball(V(0f, -0.128f, 0.03f), V(0.009f, 0.013f, 0.009f), 0.012f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.049f, -0.054f, 0f), V(side * 0.014f, -0.1f, 0.056f), 0.0135f, 0.0115f, 0.022f)
                .Ball(V(side * 0.044f, -0.0195f, 0.052f), V(0.0165f, 0.0095f, 0.0145f), 0.024f, Quaternion.Euler(0f, side * 30f, side * 14f))
                .CarveBall(V(side * 0.068f, -0.056f, 0.052f), V(0.016f, 0.026f, 0.024f), 0.03f)
                .CarveBall(V(side * 0.079f, 0.024f, 0.045f), V(0.018f, 0.028f, 0.026f), 0.02f)
                .Limb(V(side * 0.012f, 0.0185f, 0.0785f), V(side * 0.031f, 0.0275f, 0.0725f), 0.006f, 0.0068f, 0.01f).Limb(V(side * 0.031f, 0.0275f, 0.0725f), V(side * 0.051f, 0.018f, 0.054f), 0.0068f, 0.006f, 0.01f)
                .CarveBall(V(side * 0.0305f, 0.0025f, 0.09f), V(0.0205f, 0.0118f, 0.019f), 0.01f, Quaternion.Euler(0f, side * 18f, 0f))
                .Limb(V(side * 0.03f, -0.11f, 0.008f), V(side * 0.014f, -0.175f, 0.028f), 0.0075f, 0.0075f, 0.012f);
        }
        v.Limb(V(0f, 0.015f, 0.0765f), V(0f, -0.029f, 0.0955f), 0.0074f, 0.0088f, 0.011f).Ball(V(0f, -0.0325f, 0.0965f), V(0.01f, 0.0082f, 0.0092f), 0.008f);
        foreach (float side in Sides) v.Ball(V(side * 0.0098f, -0.0355f, 0.0875f), V(0.0062f, 0.0062f, 0.0095f), 0.0085f);
        foreach (float side in Sides) v.CarveBall(V(side * 0.0058f, -0.0425f, 0.0905f), V(0.003f, 0.0034f, 0.0048f), 0.0015f, Quaternion.Euler(0f, side * 18f, 0f));
        v.CarveLimb(V(0f, -0.0455f, 0.0885f), V(0f, -0.0555f, 0.0845f), 0.0018f, 0.0024f, 0.006f);

        // Eyes with a drilled pupil, under lids that are a little too wide open.
        foreach (float side in Sides)
        {
            Vector3 eye = V(side * 0.0305f, 0.0015f, 0.0608f);
            Vector3 Lid(float x, float y) => eye + V(side * x, y, Mathf.Sqrt(Mathf.Max(0.00001f, 0.015f * 0.015f - x * x * 0.62f - y * y)));
            Vector3[] high = Bow(Lid(-0.0148f, -0.003f), Lid(-0.0085f, 0.0043f), Lid(0f, 0.0068f), Lid(0.0085f, 0.0052f), Lid(0.0152f, -0.0008f)), low = Bow(Lid(-0.0148f, -0.003f), Lid(-0.007f, -0.0058f), Lid(0.001f, -0.0066f), Lid(0.0088f, -0.0049f), Lid(0.0152f, -0.0008f));
            for (int i = 2; i < high.Length; i += 2) v.Limb(high[i - 2], high[i], 0.0024f, 0.0024f, 0.0034f).Limb(low[i - 2], low[i], 0.0019f, 0.0019f, 0.004f);
            v.Crease(0.003f, 0.0012f, v.Front(side * 0.019f, -0.0105f, side * 0.03f, -0.0145f, side * 0.042f, -0.0105f));
            v.Crease(0.0016f, 0.0011f, v.Front(side * 0.018f, 0.0085f, side * 0.029f, 0.0128f, side * 0.041f, 0.0095f));
            for (int i = 0; i < 3; i++) v.Crease(0.0015f, 0.001f, v.Front(side * 0.0505f, 0.003f - i * 0.003f, side * 0.057f, 0.0085f - i * 0.0075f));
            // Brows of hair: a raised arch with strokes in it.
            Vector2 Arch(float u) => new Vector2(0.0125f + u * 0.0405f, 0.0225f + 0.0105f * Mathf.Sin(0.35f + u * 2.1f));
            float[] arch = Enumerable.Range(0, 8).SelectMany(i => new[] { side * Arch(i / 7f).x, Arch(i / 7f).y }).ToArray();
            Vector3[] brow = v.Front(arch);
            v.Crease(0.0042f, -0.0019f, brow);
        }
        for (int i = 0; i < 3; i++) v.Crease(0.0026f, 0.0009f, v.Front(-0.034f, 0.047f + i * 0.0095f, -0.012f, 0.0505f + i * 0.0095f, 0.012f, 0.0495f + i * 0.0095f, 0.034f, 0.0475f + i * 0.0095f));

        // The smile: friendly, if it were one finger narrower.
        Vector3 Mouth(float u, float up, float in_) => v.Touch(V(u * 0.0375f, -0.0715f + 0.0125f * u * u + up, 0.2f), Vector3.back) + Vector3.back * in_;
        const int Steps = 12;
        float U(int i) => i / (float)Steps * 2f - 1f;
        float Open(float u) => 0.0043f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.6f) + 0.0008f;
        Vector3[] slit = Enumerable.Range(0, Steps + 1).Select(i => Mouth(U(i), 0f, 0.001f)).ToArray(),
            upper = Enumerable.Range(0, Steps + 1).Select(i => Mouth(U(i), Open(U(i)) + 0.0024f + 0.0012f * Mathf.Exp(-Mathf.Pow((Mathf.Abs(U(i)) - 0.16f) * 7f, 2f)), 0.0032f)).ToArray(),
            lower = Enumerable.Range(0, Steps + 1).Select(i => Mouth(U(i), -Open(U(i)) - 0.0028f, 0.0036f)).ToArray();
        (Vector3 at, float turn)[] teeth = Enumerable.Range(0, 12).Select(i => { float u = (i + 0.5f) / 6f - 1f; return (Mouth(u * 0.94f, 0.0052f, 0.005f), u * 42f); }).ToArray();
        float Lip(int i, float full) => Mathf.Lerp(0.0014f, full, Mathf.Sqrt(Mathf.Max(0f, 1f - U(i) * U(i))));
        for (int i = 1; i <= Steps; i++) v.Limb(upper[i - 1], upper[i], Lip(i - 1, 0.0036f), Lip(i, 0.0036f), 0.007f).Limb(lower[i - 1], lower[i], Lip(i - 1, 0.0044f), Lip(i, 0.0044f), 0.007f);
        for (int i = 1; i <= Steps; i++) foreach (float deep in new[] { 0.001f, -0.003f, -0.006f }) v.CarveLimb(slit[i - 1] + V(0f, 0f, deep), slit[i] + V(0f, 0f, deep), Open(U(i - 1)), Open(U(i)), 0.0008f);
        foreach (float side in Sides)
        {
            v.Crease(0.0032f, 0.0034f, v.Front(side * 0.0172f, -0.0335f, side * 0.029f, -0.043f, side * 0.0405f, -0.056f, side * 0.0425f, -0.07f)).Crease(0.0024f, 0.002f, v.Front(side * 0.0455f, -0.05f, side * 0.049f, -0.064f, side * 0.046f, -0.078f)).CarveBall(V(side * 0.0385f, -0.0585f, 0.075f), V(0.0032f, 0.0036f, 0.006f), 0.005f);
            // Ears: a bowl, a rolled edge and a lobe.
            Quaternion lies = Quaternion.Euler(0f, side * 15f, side * -6f);
            Vector3 ear = V(side * 0.0705f, -0.007f, -0.012f);
            v.Ball(ear, V(0.0065f, 0.026f, 0.0155f), 0.006f, lies).CarveBall(ear + lies * V(side * 0.0072f, 0.001f, 0.003f), V(0.0062f, 0.0175f, 0.0095f), 0.002f, lies);
            Vector3[] rim = Bow(ear + lies * V(side * 0.003f, -0.002f, 0.011f), ear + lies * V(side * 0.004f, 0.022f, 0.012f), ear + lies * V(side * 0.0055f, 0.029f, -0.002f), ear + lies * V(side * 0.0065f, 0.012f, -0.0155f), ear + lies * V(side * 0.005f, -0.014f, -0.0095f), ear + lies * V(side * 0.002f, -0.0265f, 0.003f));
            for (int i = 1; i < rim.Length; i++) v.Limb(rim[i - 1], rim[i], 0.0026f, 0.0026f, 0.002f);
        }
        Chip(v, chips, V(0.0795f, 0.0225f, -0.02f), 0.0105f);
        Chip(v, chips, V(-0.021f, -0.1115f, 0.0725f), 0.0105f);
        v.Fold(p => 0.0003f * (Patches(p, 90f) - 0.5f));
        int from = s.Count;
        v.Skin(s, Stone, 0.0029f);
        s.Wear(from, v, 0.95f);
        foreach ((Vector3 at, float turn) in teeth) Fang(s, Stone.Times(1.25f), at, Quaternion.Euler(0f, turn, 0f), 0.00285f, 0.0088f, 0.0022f, -1f);
        // Smooth eyes; the iris is a groove, and a hole in the middle looks at you.
        foreach (float side in Sides)
        {
            Vector3 eye = V(side * 0.0305f, 0.0015f, 0.0608f);
            Quaternion gaze = Quaternion.Euler(1f, side * -3f, 0f);
            Egg(s, Stone.Times(1.15f), eye, Vector3.one * 0.0145f, null, 14, 22);
            Lean.Cord(s, Dark, Circle(eye + gaze * V(0f, 0f, 0.0134f), gaze * V(0.0056f, 0f, 0f), gaze * V(0f, 0.0056f, 0f), 22), _ => 0.00045f, 5);
            s.Lathe(Dark, eye + gaze * V(0f, 0f, 0.0141f), gaze * Vector3.forward, 18, P(0.003f, 0f), P(0.0026f, 0.0005f), P(0f, 0.0006f));
        }
        foreach (Vector3 p in slit) s.Stain(from, "#060404", 0.35f, p + V(0f, 0f, -0.006f), V(0.005f, 0.006f, 0.005f));
        // A crack from the hair to the eye.
        s.Line(v, Dark, 0.0015f, v.Front(-0.03f, 0.082f, -0.026f, 0.072f, -0.031f, 0.063f, -0.024f, 0.053f, -0.027f, 0.044f, -0.02f, 0.036f, -0.022f, 0.024f, -0.017f, 0.014f, -0.0185f, 0.006f));
        s.Line(v, Dark, 0.001f, v.Front(-0.024f, 0.053f, -0.014f, 0.049f, -0.009f, 0.042f, -0.002f, 0.04f));

        // Hair with oil in it, combed back in straight lines from a parting.
        var hair = new Volume().Ball(V(0f, 0.037f, -0.016f), V(0.0745f, 0.0815f, 0.0905f)).Ball(V(0.012f, 0.088f, 0.034f), V(0.05f, 0.022f, 0.032f), 0.02f)
            .CarveBall(V(0f, 0.018f, 0.105f), V(0.068f, 0.058f, 0.072f), 0.006f).CarveBall(V(0f, -0.075f, 0.03f), V(0.12f, 0.075f, 0.075f), 0.008f).Cut(V(0f, -0.05f, 0f), Vector3.down, 0.006f);
        foreach (float side in Sides) hair.CarveBall(V(side * 0.082f, -0.012f, 0.004f), V(0.024f, 0.032f, 0.026f), 0.005f).Limb(V(side * 0.0665f, 0.02f, 0.024f), V(side * 0.066f, -0.014f, 0.02f), 0.007f, 0.004f, 0.006f);
        hair.Crease(0.0032f, 0.005f, V(-0.032f, 0.092f, 0.056f), V(-0.034f, 0.114f, 0.012f), V(-0.03f, 0.114f, -0.035f));
        hair.Fold(p =>
        {
            float over = p.x + 0.033f, sweep = Mathf.Atan2(p.x, p.y - 0.02f) * 15f + p.z * (over > 0f ? 26f : -26f) + 1.2f * Mathf.Sin(p.z * 45f + p.y * 20f);
            return (0.0027f * (0.55f - Needle.Round(sweep * 1.5f)) + 0.0006f * Mathf.Sin(sweep * 0.9f + 1f)) * Mathf.SmoothStep(0.15f, 1f, (p.y + 0.005f) / 0.03f) * Mathf.SmoothStep(0f, 1f, (new Vector2(p.x, p.y - 0.02f).magnitude - 0.006f) / 0.028f);
        });
        from = s.Count;
        hair.Skin(s, Stone.Times(0.8f), 0.0038f);
        s.Wear(from, hair, 1f);
        return chips;
    }
}
