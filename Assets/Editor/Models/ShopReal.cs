using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// What Gerald sells, as the real old things. Everything lies as it lies on his plank: origin below the middle, the end that does the work points to +z.
public static class ShopReal
{
    static readonly Paint
        Nickel = Paint.Of("#8b8a84", 0.42f, 0.4f).With(Pattern.Metal, "#3a2c20", 14f), Steel = Paint.Of("#6f6d69", 0.36f, 0.4f).With(Pattern.Metal, "#33241a", 12f), Rust = Paint.Of("#5a3a26", 0.12f, 0.15f).With(Pattern.Metal, "#2a170d", 14f),
        Mirror = Paint.Of("#c9c7bd", 0.6f, 0.25f), Bulb = Paint.Of("#e6d9b0", 0.7f), Black = Paint.Of("#1b1917", 0.3f), Rubber = Paint.Of("#2a2622", 0.22f).Worn(Pattern.Leather, 0.5f, 9f), Crack = Paint.Of("#dfe6e4", 0.6f),
        Brass = Paint.Of("#a07c3a", 0.42f, 0.4f).With(Pattern.Metal, "#3c3118", 10f), Copper = Paint.Of("#8f5334", 0.4f, 0.4f).With(Pattern.Metal, "#33302a", 12f),
        Tape = Paint.Of("#8c8064", 0.08f).Worn(Pattern.Cloth, 0.5f, 6f), Cord = Paint.Of("#83704c", 0.05f), Leather = Paint.Of("#4a3121", 0.2f).Worn(Pattern.Leather, 0.4f, 7f),
        Oxide = Paint.Of("#6b2119", 0.3f, 0.05f), Oxygen = Paint.Of("#2c3a35", 0.3f, 0.05f), Acetylene = Paint.Of("#5c241c", 0.3f, 0.05f), Dial = Paint.Of("#c2b48f", 0.45f), Ink = Paint.Of("#1c1512", 0.1f),
        Wrap = Paint.Of("#75392a", 0.2f).Worn(Pattern.Paper, 0.6f, 9f), Salt = Paint.Of("#c9c0a4", 0.55f), Fuse = Paint.Of("#4d4537", 0.08f),
        Stick = Paint.Of("#7a5a3b", 0.22f).Worn(Pattern.Wood, 0.45f, 9f), Birch = Paint.Of("#4b3220", 0.1f), Birch2 = Paint.Of("#6a4c30", 0.1f), Birch3 = Paint.Of("#2c1c13", 0.1f), Withy = Paint.Of("#8a6b43", 0.15f),
        Glass = Paint.Of("#2f5a38", 0.85f), Parchment = Paint.Of("#a08c62", 0.06f).With(Pattern.Paper, "#6b5533", 3f), Written = Paint.Of("#2a0c08", 0.25f), Seal = Paint.Of("#6a1512", 0.5f), Ribbon = Paint.Of("#4a1512", 0.25f), Hemp = Paint.Of("#8a744c", 0.05f), Rag = Paint.Of("#7a1f18", 0.05f).Worn(Pattern.Cloth, 0.5f, 5f), Ebony = Paint.Of("#4a2f1d", 0.4f).Worn(Pattern.Wood, 0.45f, 12f);

    static readonly Color Bare = Paint.Of("#8d8a84").Color, Rusty = Paint.Of("#5b2f18").Color, RustDark = Paint.Of("#2c170d").Color, Blood = Paint.Of("#2a0705").Color, Dirt = Paint.Of("#15100b").Color, Green = Paint.Of("#4d6a55").Color, Dust = Paint.Of("#8f8370").Color, Greasy = Paint.Of("#3a2415").Color;

    public static GameObject[] Tools() => new[] { One("Torch", Torch(), 7f), One("Crowbar", Crowbar()), One("Welder", Welder()), One("Dynamite", Dynamite()), One("Horn", Horn()), One("Broom", Broom(), 5f), One("Night goggles", Goggles()), One("Spell", Spell()), One("Rope", Coil()), One("Rope strung", Strung()), One("Bell", Bell(), 6f) };
    public static string All() => string.Join("\n", Tools().Select(m => Model.Report(m, 60000) + " " + m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.ToString("F3")));

    // Held right before the eyes, so finer than Model.Part makes it.
    public static GameObject One(string name, Sculpt s, float worth = 4f)
    {
        var model = new Model(name);
        Transform joint = model.Joint(name, null, Vector3.zero);
        Sculpt.Lighten(worth, s);
        Mesh mesh = s.ToMesh(name);
        MeshUtility.Optimize(mesh);
        Slim.Levels(mesh, 2f);
        AssetDatabase.CreateAsset(mesh, $"{Model.Folder}/{name} meshes.asset");
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return model.Save();
    }

    // ---- Shapes

    public static Vector3[] Along(int pieces, Func<float, Vector3> at) => Enumerable.Range(0, pieces + 1).Select(i => at(i / (float)pieces)).ToArray();

    // Smooth through all points.
    public static Vector3[] Curve(int pieces, params Vector3[] p) => Along(pieces, t =>
    {
        float x = t * (p.Length - 1);
        int i = Mathf.Min((int)x, p.Length - 2);
        float f = x - i;
        Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
        return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
    });

    // Any section along a path. At gives a point of the section for row and angle; x along side.
    static void Swept(Sculpt s, Paint paint, Vector3[] path, Vector3 side, int columns, Func<int, float, Vector2> at)
    {
        int rows = path.Length;
        var all = new Vector3[rows, columns];
        Vector3 up = Vector3.zero;
        int widest = 0;
        float most = 0f;
        for (int r = 0; r < rows; r++)
        {
            Vector3 way = (path[Mathf.Min(r + 1, rows - 1)] - path[Mathf.Max(r - 1, 0)]).normalized;
            side = Vector3.ProjectOnPlane(side, way).normalized;
            Vector3 next = Vector3.Cross(way, side);
            up = Vector3.Dot(next, up) < 0f ? -next : next;
            for (int c = 0; c < columns; c++)
            {
                Vector2 p = at(r, c * 2f * Mathf.PI / columns);
                all[r, c] = path[r] + side * p.x + up * p.y;
                if (p.magnitude > most) (most, widest) = (p.magnitude, r);
            }
        }
        // Scaled up, because Unity makes a very short vector zero.
        Vector3 Normal(int r, int c) => Vector3.Cross((all[r, (c + 1) % columns] - all[r, (c + columns - 1) % columns]) * 1e4f, (all[Mathf.Min(r + 1, rows - 1), c] - all[Mathf.Max(r - 1, 0), c]) * 1e4f).normalized;
        float turn = Mathf.Sign(Enumerable.Range(0, columns).Sum(c => Vector3.Dot(Normal(widest, c), (all[widest, c] - path[widest]).normalized)));
        s.Sheet(paint, (r, c) =>
        {
            int row = Mathf.RoundToInt(r * (rows - 1)), column = Mathf.RoundToInt(c * columns) % columns;
            return (all[row, column], Normal(row, column) * turn);
        }, rows, columns + 1);
    }

    static Vector2 Round(float a, float r) => P(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
    // A flat strip with round edges.
    static Vector2 Strip(float a, float wide, float thick) => P(Mathf.Clamp(Mathf.Cos(a) * 1.35f, -1f, 1f) * wide, Mathf.Clamp(Mathf.Sin(a) * 1.35f, -1f, 1f) * thick);

    // Turned on a lathe: every corner of the profile (radius, along) is rounded, worn bright where it sticks out and dirty where it goes in. Cut changes the radius around it.
    public static void Turn(Sculpt s, Paint paint, Vector3 origin, Vector3 axis, int columns, Vector2[] profile, float edge = 0.0009f, float step = 0.008f, Func<float, float, float> cut = null, bool isInside = false)
    {
        var line = new List<Vector2>();
        var wear = new List<float>();
        void To(Vector2 p, float worn)
        {
            if (line.Count > 0)
            {
                Vector2 from = line[line.Count - 1];
                int pieces = Mathf.CeilToInt((p - from).magnitude / step);
                for (int k = 1; k < pieces; k++) { line.Add(Vector2.Lerp(from, p, k / (float)pieces)); wear.Add(0f); }
            }
            line.Add(p);
            wear.Add(worn);
        }
        for (int i = 0; i < profile.Length; i++)
        {
            if (i == 0 || i == profile.Length - 1) { To(profile[i], 0f); continue; }
            Vector2 back = profile[i - 1] - profile[i], on = profile[i + 1] - profile[i];
            float turn = (back.x * on.y - back.y * on.x) / (back.magnitude * on.magnitude);
            if (Vector2.Dot(back.normalized, on.normalized) < -0.9f) { To(profile[i], 0f); continue; }
            float round = Mathf.Min(edge, Mathf.Min(back.magnitude, on.magnitude) * 0.35f), worn = -Mathf.Sign(turn);
            Vector2 a = profile[i] + back.normalized * round, b = profile[i] + on.normalized * round;
            To(a, worn * 0.6f);
            line.Add((a + b) / 4f + profile[i] / 2f);
            wear.Add(worn);
            line.Add(b);
            wear.Add(worn * 0.6f);
        }
        axis.Normalize();
        int first = s.Count, at = 0;
        // A straight path that starts the other way round would turn its sections over, so the direction is given.
        Lathe(s, paint, origin, axis, columns, line, cut, isInside);
        s.Shade(first, (p, n, c) =>
        {
            float w = wear[at++ / (columns + 1)];
            return w > 0f ? c * (1f + w * 0.9f * Patches(p, 95f)) : c * (1f + w * 0.72f);
        });
    }

    static void Lathe(Sculpt s, Paint paint, Vector3 origin, Vector3 axis, int columns, List<Vector2> line, Func<float, float, float> cut, bool isInside)
    {
        Vector3 x = Vector3.ProjectOnPlane(Mathf.Abs(axis.x) > 0.9f ? Vector3.up : Vector3.right, axis).normalized, y = Vector3.Cross(axis, x);
        int rows = line.Count;
        Vector3 At(int r, int c)
        {
            float a = c * 2f * Mathf.PI / columns, far = Mathf.Max(1e-5f, line[r].x + (cut == null ? 0f : cut(line[r].y, a)));
            return origin + axis * line[r].y + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * far;
        }
        s.Sheet(paint, (r, c) =>
        {
            int row = Mathf.RoundToInt(r * (rows - 1)), column = Mathf.RoundToInt(c * columns) % columns;
            Vector3 normal = Vector3.Cross((At(row, column + 1) - At(row, column - 1)) * 1e4f, (At(Mathf.Min(row + 1, rows - 1), column) - At(Mathf.Max(row - 1, 0), column)) * 1e4f).normalized;
            return (At(row, column), isInside ? -normal : normal);
        }, rows, columns + 1);
    }

    // Three strands turned around each other.
    public static void Rope(Sculpt s, Paint paint, Vector3[] path, float thick, float turns, int columns = 12)
    {
        int first = s.Count, at = 0, last = path.Length - 1;
        float Groove(int r, float a) => Mathf.Abs(Mathf.Cos(1.5f * (a - r / (float)last * turns * 2f * Mathf.PI)));
        Swept(s, paint, path, Mathf.Abs((path[1] - path[0]).normalized.x) > 0.9f ? Vector3.up : Vector3.right, columns, (r, a) => Round(a, thick * (r == 0 || r == last ? 0.05f : 0.74f + 0.26f * Groove(r, a))));
        s.Shade(first, (p, n, c) =>
        {
            int row = at / (columns + 1), column = at++ % (columns + 1);
            return c * (0.3f + 0.85f * Groove(row, column * 2f * Mathf.PI / columns)) * (0.8f + 0.4f * Patches(p, 60f));
        });
    }

    static void Plate(Sculpt s, Paint paint, Vector3 middle, Vector3 half, float round, Quaternion? turn = null)
    {
        int first = s.Count;
        Quaternion back = Quaternion.Inverse(turn ?? Quaternion.identity);
        s.Box(paint, middle, half, round, turn, 2);
        s.Shade(first, (p, n, c) =>
        {
            Vector3 l = back * n;
            float flat = Mathf.Max(Mathf.Abs(l.x), Mathf.Max(Mathf.Abs(l.y), Mathf.Abs(l.z)));
            return c * (flat < 0.97f ? 1f + 0.8f * Patches(p, 95f) : 1f);
        });
    }

    static void Screw(Sculpt s, Vector3 at, Vector3 outward, float size)
    {
        Turn(s, Steel, at, outward, 14, new[] { P(size, -0.001f), P(size, size * 0.35f), P(size * 0.6f, size * 0.55f), P(0f, size * 0.6f) }, 0.0003f);
        Vector3 across = Vector3.Cross(outward, V(0.3f, 0.5f, 0.8f)).normalized * size * 0.75f, top = at + outward.normalized * size * 0.62f;
        Lean.Stroke(s, Black, top - across, top + across, outward, size * 0.14f);
    }

    public static float Step(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
    public static Color Mix(Color a, Color b, float t) { Color m = Color.Lerp(a, b, t); m.a = a.a; return m; }
    static Color RustAt(Vector3 p) => Color.Lerp(RustDark, Rusty, Patches(p, 220f) * 1.3f);

    // Dirt from the hands, dust on top, darker below.
    static void Age(Sculpt s, int from, float dirt, float dust) => s.Shade(from, (p, n, c) =>
    {
        float spots = Patches(p, 38f) * 0.6f + Patches(p + V(2f, 5f, 1f), 130f) * 0.4f;
        c = Mix(c, Dirt, Mathf.Clamp01(dirt * (Step(0.42f, 0.72f, spots) + 0.45f * Mathf.Clamp01(-n.y))));
        return Mix(c, Dust, dust * Step(0.55f, 1f, n.y) * Patches(p + V(7f, 1f, 3f), 55f));
    });

    static void Spots(Sculpt s, int from, Color color, float part, float size, float most = 0.9f) => s.Shade(from, (p, n, c) => Mix(c, color, most * Step(1f - part, 1.12f - part, Patches(p + V(size * 0.01f, 4f, 2f), size))));

    // ---- The things

    // An army torch: fluted steel, a slide on top, a flared head. The glass has a crack.
    static Sculpt Torch()
    {
        var s = new Sculpt();
        const float r = 0.0205f, high = 0.034f;
        Vector3 On(float z) => V(0f, high, z);
        // The cap at the end, for a coin to open it.
        Turn(s, Nickel, On(0f), Vector3.forward, 60, new[] { P(0f, -0.1125f), P(0.008f, -0.1125f), P(0.009f, -0.1145f), P(0.0165f, -0.1145f), P(0.0215f, -0.111f), P(0.0215f, -0.094f), P(0.0195f, -0.0925f) }, 0.0008f, 0.004f, (z, a) => z > -0.1105f && z < -0.0945f ? -0.0006f * Mathf.Max(0f, Mathf.Cos(a * 30f)) : 0f);
        // The barrel with its flutes.
        float Flute(float a) => Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 12f)), 3f);
        Turn(s, Nickel, On(0f), Vector3.forward, 96, new[] { P(0.0195f, -0.093f), P(r, -0.092f), P(r, -0.087f), P(0.0215f, -0.086f), P(0.0215f, -0.083f), P(r, -0.082f), P(r, -0.016f), P(0.0215f, -0.015f), P(0.0215f, -0.012f), P(r, -0.011f), P(r, 0.036f), P(0.022f, 0.037f), P(0.022f, 0.041f), P(r, 0.042f) }, 0.0006f, 0.006f, (z, a) => -0.0012f * Step(-0.081f, -0.077f, z) * Step(-0.017f, -0.021f, z) * Flute(a));
        s.Shade(0, (p, n, c) => p.z > -0.079f && p.z < -0.019f ? c * Mathf.Lerp(1.12f, 0.42f, Flute(Mathf.Atan2(p.y - high, p.x))) : c);
        // The head: a cone, a band and a ring with grip that holds the glass.
        Turn(s, Nickel, On(0f), Vector3.forward, 80, new[] { P(r, 0.041f), P(0.0212f, 0.046f), P(0.0235f, 0.055f), P(0.0275f, 0.066f), P(0.0302f, 0.075f), P(0.0302f, 0.083f), P(0.0325f, 0.0845f), P(0.034f, 0.087f), P(0.034f, 0.105f), P(0.0325f, 0.109f), P(0.0295f, 0.109f) }, 0.0008f, 0.004f, (z, a) => z > 0.0885f && z < 0.1035f ? -0.0014f * Mathf.Max(0f, Mathf.Cos(a * 16f)) : 0f);
        Turn(s, Black, On(0f), Vector3.forward, 48, new[] { P(0.0288f, 0.099f), P(0.0288f, 0.106f), P(0.0297f, 0.109f) }, 0.0004f, 0.004f, null, true);
        // Rust where the nickel has gone, most of it at the seams.
        s.Shade(0, (p, n, c) =>
        {
            float seam = Mathf.Min(Mathf.Abs(p.z + 0.09f), Mathf.Min(Mathf.Abs(p.z - 0.04f), Mathf.Abs(p.z - 0.084f)));
            return Mix(c, RustAt(p), 0.85f * Step(0.56f, 0.68f, Patches(p, 48f) * 0.65f + Patches(p, 170f) * 0.35f + 0.1f * Step(0.012f, 0f, seam)));
        });
        int mirror = s.Count;
        Turn(s, Mirror, On(0f), Vector3.forward, 48, new[] { P(0f, 0.069f), P(0.0062f, 0.069f), P(0.0062f, 0.0705f), P(0.015f, 0.074f), P(0.022f, 0.082f), P(0.0265f, 0.092f), P(0.0288f, 0.1005f) }, 0.0004f, 0.003f, null, true);
        s.Shade(mirror, (p, n, c) => c * Mathf.Lerp(0.35f, 1f, Step(0.069f, 0.1f, p.z)) * (0.75f + 0.35f * Patches(p, 90f)));
        Turn(s, Brass, On(0f), Vector3.forward, 20, new[] { P(0.0048f, 0.068f), P(0.0048f, 0.077f), P(0.0036f, 0.078f) }, 0.0004f);
        Egg(s, Bulb, On(0.0835f), V(0.0046f, 0.0046f, 0.0068f), null, 10, 16);
        // The crack in the glass, from the rim where it fell.
        Vector3[] star = { V(0.024f, 0.0155f, 0f), V(0.012f, 0.011f, 0f), V(0.003f, 0.0125f, 0f), V(-0.009f, 0.004f, 0f), V(-0.0285f, 0.0005f, 0f) }, branch = { V(0.012f, 0.011f, 0f), V(0.011f, -0.002f, 0f), V(0.0155f, -0.0125f, 0f), V(0.012f, -0.0258f, 0f) }, small = { V(0.003f, 0.0125f, 0f), V(-0.004f, 0.02f, 0f), V(-0.003f, 0.0282f, 0f) };
        foreach (Vector3[] line in new[] { star, branch, small }) for (int k = 1; k < line.Length; k++) Lean.Stroke(s, Crack, On(0.1015f) + line[k - 1], On(0.1015f) + line[k], Vector3.forward, 0.00022f);
        // The slide.
        Plate(s, Nickel, V(0f, high + r - 0.0002f, 0.0125f), V(0.0075f, 0.0022f, 0.0185f), 0.0014f);
        Plate(s, Black, V(0f, high + r + 0.0022f, 0.0125f), V(0.0032f, 0.0004f, 0.0125f), 0.0003f);
        Plate(s, Black, V(0f, high + r + 0.0042f, 0.007f), V(0.0044f, 0.0026f, 0.0062f), 0.0012f);
        for (int k = 0; k < 4; k++) Plate(s, Black, V(0f, high + r + 0.0069f, 0.0028f + k * 0.0028f), V(0.0038f, 0.0006f, 0.0006f), 0.0004f);
        foreach (float z in new[] { -0.0035f, 0.0285f }) Screw(s, V(0f, high + r + 0.002f, z), Vector3.up, 0.0016f);
        // Cloth tape over a dent, long ago.
        int tape = s.Count;
        Turn(s, Tape, On(0f), V(0.05f, 0.03f, 1f), 40, new[] { P(r, -0.0445f), P(r + 0.0009f, -0.0443f), P(r + 0.0011f, -0.034f), P(r + 0.0018f, -0.0335f), P(r + 0.0018f, -0.0255f), P(r, -0.025f) }, 0.0003f, 0.003f, (z, a) => 0.0004f * Mathf.Sin(a * 5f + z * 300f));
        s.Shade(tape, (p, n, c) => Mix(c, Dirt, 0.75f * Step(0.35f, 0.7f, Patches(p, 70f))));
        // The ring and a cord for the wrist.
        Swept(s, Steel, Circle(V(0f, high, -0.1185f), V(0f, 0.0065f, 0f), V(0f, 0f, 0.0065f), 20), Vector3.right, 8, (_, a) => Round(a, 0.0011f));
        Rope(s, Cord, Curve(60, V(0f, high - 0.004f, -0.1235f), V(0.008f, 0.021f, -0.133f), V(0.017f, 0.006f, -0.148f), V(0.006f, 0.0028f, -0.1605f), V(-0.011f, 0.003f, -0.155f), V(-0.015f, 0.012f, -0.14f), V(-0.006f, 0.025f, -0.128f), V(0f, high - 0.005f, -0.1225f)), 0.0021f, 24f, 9);
        Age(s, 0, 0.45f, 0.25f);
        return s;
    }

    // 62 cm of forged six sided bar, the paint gone wherever it has worked.
    static Sculpt Crowbar()
    {
        var s = new Sculpt();
        Vector3[] spine = Curve(150, V(0f, 0.0285f, -0.354f), V(0f, 0.0205f, -0.316f), V(0f, 0.0125f, -0.27f), V(0f, 0.0118f, -0.2f), V(0f, 0.0118f, -0.1f), V(0f, 0.0118f, 0f), V(0f, 0.0118f, 0.1f), V(0f, 0.0122f, 0.19f), V(0f, 0.022f, 0.246f), V(0f, 0.05f, 0.28f), V(0f, 0.084f, 0.28f), V(0f, 0.107f, 0.2555f), V(0f, 0.1105f, 0.243f));
        int last = spine.Length - 1;
        Swept(s, Oxide, spine, Vector3.right, 36, (r, a) =>
        {
            float t = r / (float)last, thin = Step(0f, 0.13f, t);
            Vector2 six = Round(a, 0.0112f * Mathf.Lerp(1f, 0.866f / Mathf.Cos(Mathf.Repeat(a, Mathf.PI / 3f) - Mathf.PI / 6f), 0.92f));
            return Vector2.Lerp(Vector2.Lerp(Strip(a, 0.0165f, Mathf.Lerp(0.0013f, 0.011f, thin)), six, thin), Strip(a, 0.0152f, 0.0076f), Step(0.86f, 1f, t)) * (r == 0 || r == last ? 0.5f : 1f);
        });
        int bar = s.Count, at = 0;
        // The claw, with the slot for the nail.
        foreach (float side in Sides)
            Swept(s, Oxide, Curve(22, V(side * 0.0086f, 0.1095f, 0.2465f), V(side * 0.0092f, 0.113f, 0.236f), V(side * 0.0105f, 0.1165f, 0.224f), V(side * 0.0118f, 0.1185f, 0.2135f)), Vector3.right, 20, (r, a) => Strip(a, Mathf.Lerp(0.0067f, 0.0042f, r / 22f), Mathf.Lerp(0.0074f, 0.0011f, r / 22f)) * (r == 0 || r == 22 ? 0.5f : 1f));
        s.Shade(0, (p, n, c) =>
        {
            int i = at++;
            bool isEdge = i < bar && i % 37 % 6 == 0;
            float ends = Mathf.Max(Step(-0.27f, -0.335f, p.z), i < bar ? Step(0.055f, 0.1f, p.y) : 1f), chips = Patches(p, 62f) * 0.55f + Patches(p + V(1f, 8f, 4f), 190f) * 0.45f;
            float gone = Step(0.56f, 0.61f, chips + ends * 0.5f + (isEdge ? 0.11f : 0f));
            Color below = Color.Lerp(RustAt(p), Bare * 0.85f, Mathf.Clamp01((isEdge ? 0.65f : 0.1f) + ends * 0.5f - 0.5f * Patches(p, 80f)));
            return Mix(c * (0.65f + 0.6f * Patches(p, 33f)), below, gone);
        });
        // A strip of leather around where one holds it.
        int grip = s.Count;
        float Wind(float z, float a) => Mathf.Repeat(z / 0.0155f + a / (2f * Mathf.PI), 1f);
        Turn(s, Leather, V(0f, 0.0118f, 0f), Vector3.forward, 36, new[] { P(0.0105f, -0.236f), P(0.0122f, -0.2355f), P(0.0122f, -0.0955f), P(0.0105f, -0.095f) }, 0.0004f, 0.0022f, (z, a) => 0.0016f * Wind(z, a));
        s.Shade(grip, (p, n, c) => c * Mathf.Lerp(0.3f, 1.25f, Step(0f, 0.35f, Wind(p.z, Mathf.Atan2(p.y - 0.0118f, p.x)))) * (0.7f + 0.5f * Patches(p, 50f)));
        foreach (float z in new[] { -0.2335f, -0.0975f }) Rope(s, Cord, Along(60, t => V(Mathf.Cos(t * 18.85f) * 0.0133f, 0.0118f + Mathf.Sin(t * 18.85f) * 0.0133f, z + (t - 0.5f) * 0.006f)), 0.0012f, 30f, 6);
        Age(s, 0, 0.4f, 0.2f);
        // The last one who used it.
        s.Shade(0, (p, n, c) => Mix(c, Blood, 0.9f * Step(0.045f, 0.085f, p.y) * Step(0.4f, 0.5f, Patches(p + V(3f, 3f, 3f), 75f))));
        return s;
    }

    // Two small bottles with their regulators in a steel carrier, two hoses and the burner in its clip.
    static Sculpt Welder()
    {
        var s = new Sculpt();
        const float z0 = -0.02f;
        foreach (float side in Sides)
        {
            Vector3 foot = V(side * 0.0515f, 0.008f, z0);
            int bottle = s.Count;
            var shape = new List<Vector2> { P(0f, 0.003f), P(0.036f, 0.003f), P(0.04f, 0f), P(0.0445f, 0.004f), P(0.0445f, 0.192f) };
            for (int k = 1; k <= 9; k++) { float a = k * 9f * Mathf.Deg2Rad; shape.Add(P(0.0125f + 0.032f * Mathf.Cos(a), 0.192f + 0.042f * Mathf.Sin(a))); }
            shape.AddRange(new[] { P(0.0135f, 0.2365f), P(0.0135f, 0.25f), P(0.01f, 0.252f) });
            Turn(s, side < 0f ? Oxygen : Acetylene, foot, Vector3.up, 44, shape.ToArray(), 0.0012f, 0.0065f);
            // Paint that has come off down to the rust, worst at the bottom and in the scrapes around it.
            s.Shade(bottle, (p, n, c) =>
            {
                float chips = Patches(p, 34f) * 0.5f + Patches(p + V(5f, 2f, 8f), 120f) * 0.5f + 0.14f * Step(0.05f, 0.008f, p.y) + 0.1f * Step(0.012f, 0.003f, Mathf.Abs(p.y - 0.2f)), scrape = Step(0.62f, 0.7f, Mathf.PerlinNoise(p.x * 25f + p.z * 25f + 9f, p.y * 420f));
                c = Mix(c * (0.7f + 0.55f * Patches(p, 22f)), Bare * 0.7f, 0.5f * scrape * Step(0.4f, 0.6f, Patches(p, 28f)));
                return Mix(c, RustAt(p), Step(0.55f, 0.6f, chips));
            });
            // A band of another colour.
            int band = s.Count;
            Turn(s, Dial, foot, Vector3.up, 44, new[] { P(0.0443f, 0.128f), P(0.0448f, 0.1282f), P(0.0448f, 0.1438f), P(0.0443f, 0.144f) }, 0.0002f, 0.0015f);
            s.Shade(band, (p, n, c) => Mix(c * 0.6f, RustDark, 0.7f * Step(0.42f, 0.55f, Patches(p, 90f) * 0.6f + Patches(p, 220f) * 0.4f)));
            // Valve, wheel, regulator and gauge.
            int valve = s.Count;
            Paint wheel = side < 0f ? Steel : Rust;
            Vector3 neck = foot + V(0f, 0.25f, 0f), middle = neck + V(0f, 0.0145f, 0f);
            Turn(s, Brass, neck, Vector3.up, 24, new[] { P(0.0105f, -0.001f), P(0.0105f, 0.006f), P(0.0085f, 0.007f), P(0.0085f, 0.022f), P(0.0062f, 0.024f), P(0.0062f, 0.034f), P(0.003f, 0.035f), P(0.003f, 0.042f) }, 0.0006f, 0.005f, (h, a) => h < 0.0065f ? -0.0012f * Mathf.Abs(Mathf.Sin(a * 3f)) : 0f);
            Turn(s, wheel, neck + V(0f, 0.0425f, 0f), Vector3.up, 48, new[] { P(0f, -0.003f), P(0.013f, -0.003f), P(0.0165f, -0.0022f), P(0.0165f, 0.0018f), P(0.013f, 0f), P(0.0075f, 0.0005f), P(0.006f, 0.0025f), P(0f, 0.0025f) }, 0.0006f, 0.004f);
            for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Egg(s, wheel, neck + V(Mathf.Cos(a) * 0.0158f, 0.0422f, Mathf.Sin(a) * 0.0158f), V(0.0036f, 0.0031f, 0.0036f), null, 6, 10); }
            Turn(s, Brass, middle, Vector3.forward, 30, new[] { P(0.0045f, 0f), P(0.0045f, 0.011f), P(0.0072f, 0.0115f), P(0.0072f, 0.017f), P(0.005f, 0.018f), P(0.005f, 0.021f), P(0.0125f, 0.022f), P(0.0135f, 0.025f), P(0.0135f, 0.032f), P(0.0115f, 0.0345f), P(0.0045f, 0.036f), P(0.0045f, 0.046f), P(0.0062f, 0.047f), P(0.0062f, 0.051f), P(0f, 0.052f) }, 0.0006f, 0.004f, (h, a) => h > 0.0118f && h < 0.0168f ? -0.0009f * Mathf.Abs(Mathf.Sin(a * 3f)) : 0f);
            Vector3 look = V(side * 0.35f, 0.42f, 1f).normalized, gauge = middle + V(side * 0.0185f, 0.0135f, 0.027f);
            Swept(s, Brass, Curve(6, middle + V(side * 0.009f, 0.004f, 0.027f), gauge - look * 0.006f), Vector3.forward, 10, (_, a) => Round(a, 0.003f));
            Turn(s, Brass, gauge, look, 36, new[] { P(0f, -0.007f), P(0.012f, -0.007f), P(0.0152f, -0.005f), P(0.0155f, 0.0035f), P(0.0148f, 0.005f), P(0.0132f, 0.005f), P(0.0128f, 0.003f) }, 0.0006f, 0.004f);
            Age(s, valve, 0.55f, 0.2f);
            Spots(s, valve, Green, 0.42f, 110f, 0.6f);
            Turn(s, Dial, gauge, look, 30, new[] { P(0.013f, 0.0031f), P(0f, 0.0033f) }, 0.0001f, 0.0035f);
            Vector3 right = Vector3.Cross(Vector3.up, look).normalized, up = Vector3.Cross(look, right), face = gauge + look * 0.0037f;
            Vector3 On(float degrees, float far) => face + (right * Mathf.Cos(degrees * Mathf.Deg2Rad) + up * Mathf.Sin(degrees * Mathf.Deg2Rad)) * far;
            for (int k = 0; k <= 10; k++) Lean.Stroke(s, Ink, On(-45f + k * 27f, k % 5 == 0 ? 0.0082f : 0.0095f), On(-45f + k * 27f, 0.0115f), look, k % 5 == 0 ? 0.0005f : 0.00028f);
            // The one still has something in it.
            float shows = side < 0f ? 190f : 20f;
            Lean.Stroke(s, side < 0f ? Ink : Oxide, On(shows + 180f, 0.003f), On(shows, 0.0095f), look, 0.0005f);
            Turn(s, Brass, face, look, 10, new[] { P(0.0015f, -0.0004f), P(0.0013f, 0.0006f), P(0f, 0.0008f) }, 0.0002f);
            // The hose sags and comes up to the burner.
            int hose = s.Count;
            Vector3 from = middle + V(0f, 0f, 0.05f), to = V(side * 0.0068f, 0.166f, 0.0835f);
            Swept(s, side < 0f ? Rubber : Rubber.Stained("#5a1d14", 0.6f), Curve(56, from, from + V(side * 0.003f, -0.002f, 0.016f), V(side * 0.062f, 0.215f, 0.083f), V(side * 0.058f, 0.135f, 0.09f), V(side * 0.032f, 0.092f, 0.086f), V(side * 0.01f, 0.112f, 0.079f), V(side * 0.0068f, 0.145f, 0.0805f), to), Vector3.right, 16, (r, a) => Round(a, 0.0052f + 0.0002f * Mathf.Sin(a * 8f)));
            s.Shade(hose, (p, n, c) => Mix(c * (0.7f + 0.6f * Patches(p, 45f)), Dust * 0.7f, 0.45f * Step(0.3f, 1f, n.y) * Patches(p, 80f)));
            foreach ((Vector3 end, Vector3 way) in new[] { (from, Vector3.forward), (to, V(0f, 0.66f, 0.55f)) }) Turn(s, Brass, end, way, 20, new[] { P(0.005f, -0.004f), P(0.0066f, -0.0038f), P(0.0066f, 0.0002f), P(0.0058f, 0.0008f), P(0.0066f, 0.0014f), P(0.0066f, 0.0055f), P(0.005f, 0.006f) }, 0.0004f);
        }
        // The carrier: tray, two straps with a bolt, a bent tube as a handle.
        int frame = s.Count;
        Plate(s, Steel, V(0f, 0.005f, z0), V(0.104f, 0.003f, 0.05f), 0.002f);
        foreach (float side in Sides)
        {
            Plate(s, Steel, V(0f, 0.012f, z0 + side * 0.0495f), V(0.104f, 0.01f, 0.0015f), 0.0012f);
            foreach (float x in new[] { -0.08f, 0.08f }) Plate(s, Rubber, V(x, 0.0025f, z0 + side * 0.036f), V(0.008f, 0.0025f, 0.008f), 0.0015f);
        }
        foreach (float y in new[] { 0.055f, 0.185f })
        {
            Swept(s, Steel, Circle(V(0.0515f, y, z0), V(0.0458f, 0f, 0f), V(0f, 0f, 0.0458f), 28, -90f, 90f).Concat(Circle(V(-0.0515f, y, z0), V(0.0458f, 0f, 0f), V(0f, 0f, 0.0458f), 28, 90f, 270f)).Append(V(0.0515f, y, z0 - 0.0458f)).ToArray(), Vector3.up, 12, (_, a) => Strip(a, 0.0075f, 0.0013f));
            foreach (float side in Sides) Screw(s, V(0f, y, z0 + side * 0.0475f), V(0f, 0f, side), 0.0045f);
        }
        Swept(s, Steel, Curve(70, V(-0.1015f, 0.004f, z0), V(-0.1015f, 0.1f, z0), V(-0.1015f, 0.2f, z0), V(-0.101f, 0.285f, z0), V(-0.092f, 0.319f, z0), V(-0.062f, 0.33f, z0), V(0f, 0.3305f, z0), V(0.062f, 0.33f, z0), V(0.092f, 0.319f, z0), V(0.101f, 0.285f, z0), V(0.1015f, 0.2f, z0), V(0.1015f, 0.1f, z0), V(0.1015f, 0.004f, z0)), Vector3.forward, 18, (_, a) => Round(a, 0.0052f));
        // The arm with the clip that has the burner.
        Swept(s, Steel, Curve(16, V(0f, 0.196f, 0.0265f), V(0f, 0.197f, 0.06f), V(0f, 0.199f, 0.099f)), Vector3.right, 12, (_, a) => Strip(a, 0.006f, 0.0012f));
        s.Shade(frame, (p, n, c) => Mix(c, RustAt(p), 0.9f * Step(0.47f, 0.57f, Patches(p, 40f) * 0.55f + Patches(p, 150f) * 0.45f)));
        int wrap = s.Count;
        Turn(s, Leather, V(0f, 0.3303f, z0), Vector3.right, 30, new[] { P(0.0052f, -0.0475f), P(0.0072f, -0.047f), P(0.0072f, 0.047f), P(0.0052f, 0.0475f) }, 0.0004f, 0.0022f, (x, a) => 0.0014f * Mathf.Repeat(x / 0.0135f + a / (2f * Mathf.PI), 1f));
        s.Shade(wrap, (p, n, c) => c * (0.6f + 0.6f * Patches(p, 60f)));
        // The burner.
        int burner = s.Count;
        Vector3 low = V(0f, 0.172f, 0.0885f), rises = V(0f, 0.075f, 0.0615f).normalized;
        Turn(s, Brass, low, rises, 48, new[] { P(0f, -0.001f), P(0.0085f, 0f), P(0.0105f, 0.002f), P(0.0105f, 0.013f), P(0.008f, 0.015f), P(0.0085f, 0.019f), P(0.0085f, 0.076f), P(0.0098f, 0.0775f), P(0.0098f, 0.083f), P(0.0072f, 0.085f), P(0.0062f, 0.0945f), P(0.0045f, 0.097f) }, 0.0006f, 0.005f, (h, a) => h > 0.021f && h < 0.0745f ? -0.0011f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6f)), 2f) : h > 0.0775f && h < 0.083f ? -0.0009f * Mathf.Abs(Mathf.Sin(a * 3f)) : 0f);
        foreach (float side in Sides)
            Turn(s, Brass, low + rises * 0.0075f + V(side * 0.0095f, 0f, 0f), V(side, 0f, 0f), 30, new[] { P(0.003f, 0f), P(0.003f, 0.004f), P(0.0066f, 0.0045f), P(0.0066f, 0.0105f), P(0f, 0.011f) }, 0.0005f, 0.004f, (h, a) => h > 0.005f && h < 0.0102f ? -0.0008f * Mathf.Max(0f, Mathf.Cos(a * 10f)) : 0f);
        Turn(s, Steel, low, rises, 30, new[] { P(0.0088f, 0.03f), P(0.0104f, 0.0302f), P(0.0104f, 0.0398f), P(0.0088f, 0.04f) }, 0.0004f);
        Swept(s, Copper, Curve(34, low + rises * 0.094f, V(0f, 0.2655f, 0.1665f), V(0f, 0.282f, 0.184f), V(0f, 0.2855f, 0.2015f), V(0f, 0.2755f, 0.2155f), V(0f, 0.264f, 0.2255f)), Vector3.right, 18, (r, a) => Round(a, r < 26 ? 0.0044f : r == 26 ? 0.0058f : r < 30 ? 0.0056f : Mathf.Lerp(0.0048f, 0.003f, (r - 30f) / 4f)));
        Egg(s, Black, V(0f, 0.264f, 0.2255f), V(0.0024f, 0.0018f, 0.0018f), null, 6, 10);
        Age(s, burner, 0.55f, 0.15f);
        // Black from the flame.
        s.Shade(burner, (p, n, c) => Mix(c, new Color(0.012f, 0.012f, 0.02f), 0.9f * Step(0.196f, 0.222f, p.z)));
        Age(s, 0, 0.35f, 0.3f);
        return s;
    }

    // Seven sticks in waxed paper that have been sweating for years.
    public static Sculpt Dynamite()
    {
        Stonework.Seed(12);
        var s = new Sculpt();
        const float r = 0.0162f, half = 0.095f;
        for (int i = 0; i < 7; i++)
        {
            float around = i * Mathf.PI / 3f, own = Stonework.R(0f, 6f), light = Stonework.R(0.75f, 1.15f);
            Vector3 at = (i == 6 ? Vector3.zero : V(Mathf.Cos(around), Mathf.Sin(around), 0f) * r * 2.03f) + V(0f, 0.0475f, Stonework.R(-0.003f, 0.003f));
            int first = s.Count;
            // The paper is folded in at both ends: pleats that run to the middle.
            var line = new List<Vector2>();
            foreach (float side in Sides)
            {
                var end = new[] { P(0.0008f, half - 0.0035f), P(0.004f, half - 0.003f), P(0.008f, half - 0.0015f), P(0.012f, half - 0.0002f), P(0.0148f, half), P(r - 0.0002f, half - 0.0012f), P(r, half - 0.003f), P(r, half - 0.0055f) }.Select(p => P(p.x, p.y * side));
                line.AddRange(side < 0f ? end : end.Reverse());
                if (side < 0f) for (int k = 1; k < 20; k++) line.Add(P(r, Mathf.Lerp(-half + 0.0055f, half - 0.0055f, k / 20f)));
            }
            // Where the sheet ends there is one step along the whole stick.
            Lathe(s, Wrap.Times(light), at, Vector3.forward, 40, line, (z, a) => Mathf.Abs(z) > half - 0.004f ? 0f : 0.0005f * Mathf.Repeat((a + own) / (2f * Mathf.PI), 1f) + 0.00025f * Mathf.Sin(a * 3f + z * 110f + own), false);
            s.Shade(first, (p, n, c) =>
            {
                Vector3 q = p - at;
                float a = Mathf.Atan2(q.y, q.x), end = half - Mathf.Abs(q.z), far = P(q.x, q.y).magnitude;
                if (end < 0.0056f && far < r * 0.97f) c *= Mathf.Lerp(0.3f, 1.05f, Mathf.Abs(Mathf.Cos(a * 5f + far * 60f))) * Mathf.Lerp(0.35f, 1f, far / r);
                // Oil has come through, most of it near the ends.
                float oil = Step(0.45f, 0.62f, Patches(p + V(own, 0f, 0f), 42f) + 0.16f * Step(0.035f, 0f, end));
                return Mix(c, Dirt, 0.72f * oil);
            });
            // What was printed on it.
            float seen = i == 1 ? 1.35f : i == 2 ? 1.75f : i == 0 ? 0.35f : 2.8f;
            for (int k = 0; i < 4 && k < 15; k++)
            {
                int row = k / 9, x0 = k % 9;
                Vector3 Print(float x, float y) { float a = seen + (y - 0.5f + (0.5f - row) * 1.5f) * 0.3f; return at + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * (r + 0.0011f) + V(0f, 0f, -0.026f + x0 * 0.0062f + x * 0.0042f); }
                Vector3 outward = V(Mathf.Cos(seen), Mathf.Sin(seen), 0f);
                Lean.Stroke(s, Ink, Print(0.1f, 0f), Print(0.1f, 1f), outward, 0.0005f);
                if (k * 5 % 3 != 0) Lean.Stroke(s, Ink, Print(0f, 0.95f), Print(1f, 0.95f), outward, 0.0005f);
                if (k * 7 % 4 != 1) Lean.Stroke(s, Ink, Print(0f, 0.5f), Print(0.8f, 0.5f), outward, 0.0004f);
                if (k % 2 == 0) Lean.Stroke(s, Ink, Print(0.9f, 0f), Print(0.9f, 1f), outward, 0.0005f);
            }
            // Tears of nitroglycerine, dried white.
            for (int k = 0; k < 5; k++)
            {
                float a = Stonework.R(0f, 6.28f), size = Stonework.R(0.0007f, 0.0018f);
                Egg(s, Salt, at + V(Mathf.Cos(a) * r * 0.98f, Mathf.Sin(a) * r * 0.98f, (k % 2 == 0 ? 1f : -1f) * (half - Stonework.R(0.001f, 0.012f))), V(size, size * 0.8f, size * 1.3f), null, 5, 7);
            }
            if (i % 2 == 0 && i < 6) Rope(s, Fuse, Curve(26, at + V(0f, 0f, half - 0.006f), at + V(0f, 0.002f, half + 0.013f), Vector3.Lerp(at, V(0f, 0.058f, 0f), 0.7f) + V(0f, 0.004f, half + 0.032f), V(0f, 0.06f, half + 0.052f)), 0.0019f, 14f, 8);
        }
        // Tied with cord around the outside, three times at both ends, and a knot on top.
        Vector3 Around(float t, float z, float further)
        {
            float a = t * 2f * Mathf.PI, wave = Mathf.Repeat(a, Mathf.PI / 3f) - Mathf.PI / 6f;
            float far = Mathf.Max(r * 2.03f * 0.866f + r, r * 2.03f * Mathf.Cos(Mathf.PI / 6f - Mathf.Abs(wave)) + Mathf.Sqrt(Mathf.Max(0f, r * r - Mathf.Pow(r * 2.03f * Mathf.Sin(Mathf.PI / 6f - Mathf.Abs(wave)), 2f))));
            return V(Mathf.Cos(a) * (far + further), 0.0475f + Mathf.Sin(a) * (far + further * 0.4f), z);
        }
        foreach (float z in new[] { -0.053f, 0.048f })
        {
            Rope(s, Cord, Along(170, t => Around(t * 3f + 0.25f, z + (t - 0.5f) * 0.0125f, 0.0012f)), 0.0021f, 130f, 9);
            Egg(s, Cord.Times(0.7f), V(0.002f, 0.0945f, z), V(0.0045f, 0.0028f, 0.004f), null, 7, 10);
            foreach (float side in Sides) Rope(s, Cord, Curve(24, V(0.002f, 0.0948f, z), V(side * 0.011f, 0.0965f, z + 0.006f), V(side * 0.021f, 0.0955f, z + side * 0.006f + 0.009f)), 0.0019f, 10f, 8);
        }
        // A cap of brass on the joint and the long fuse.
        Turn(s, Brass, V(0f, 0.0595f, half + 0.047f), V(0f, 0.25f, 1f), 16, new[] { P(0.0028f, 0f), P(0.0042f, 0.0004f), P(0.0042f, 0.0035f), P(0.0036f, 0.004f), P(0.0042f, 0.0045f), P(0.0042f, 0.0115f), P(0.0025f, 0.0125f) }, 0.0004f);
        Rope(s, Fuse, Curve(80, V(0f, 0.062f, half + 0.058f), V(0.012f, 0.078f, 0.176f), V(0.029f, 0.09f, 0.199f), V(0.022f, 0.086f, 0.2135f), V(0f, 0.071f, 0.213f), V(-0.021f, 0.05f, 0.204f), V(-0.0295f, 0.02f, 0.186f), V(-0.022f, 0.006f, 0.172f), V(-0.006f, 0.003f, 0.166f)), 0.0024f, 42f, 9);
        Age(s, 0, 0.25f, 0.35f);
        return s;
    }

    // From an old car: the brass has gone brown and green, the rubber has cracked.
    static Sculpt Horn()
    {
        var s = new Sculpt();
        const float high = 0.056f;
        Vector3 back = V(0f, high, -0.06f);
        Vector2[] Smooth(params Vector2[] p) => Curve(34, p.Select(q => (Vector3)q).ToArray()).Select(q => (Vector2)q).ToArray();
        Turn(s, Brass, back, Vector3.forward, 56, Smooth(P(0.0085f, 0.008f), P(0.0092f, 0.05f), P(0.0115f, 0.09f), P(0.0155f, 0.125f), P(0.022f, 0.155f), P(0.032f, 0.18f), P(0.0445f, 0.198f), P(0.0545f, 0.2065f)), 0.0004f, 0.006f);
        int deep = s.Count;
        Turn(s, Brass, back, Vector3.forward, 56, Smooth(P(0f, 0.085f), P(0.0102f, 0.092f), P(0.0142f, 0.127f), P(0.0208f, 0.157f), P(0.031f, 0.1825f), P(0.0435f, 0.2f), P(0.054f, 0.2085f)), 0.0004f, 0.006f, null, true);
        s.Shade(deep, (p, n, c) => c * Mathf.Lerp(0.04f, 0.85f, Step(0.045f, 0.145f, p.z)));
        // The rim is rolled around a wire.
        int rim = s.Count;
        Swept(s, Brass, Circle(back + V(0f, 0f, 0.2075f), V(0.0545f, 0f, 0f), V(0f, 0.0545f, 0f), 64), Vector3.forward, 12, (_, a) => Round(a, 0.0019f));
        s.Shade(rim, (p, n, c) => c * (1f + 0.6f * Patches(p, 60f)));
        foreach ((float z, float r) in new[] { (0.052f, 0.009f), (0.118f, 0.0142f) }) Turn(s, Brass, back, Vector3.forward, 40, new[] { P(r, z - 0.004f), P(r + 0.0025f, z - 0.003f), P(r + 0.0035f, z), P(r + 0.0025f, z + 0.003f), P(r, z + 0.004f) }, 0.0005f, 0.004f);
        // The house of the reed, screwed on, and the collar of the ball.
        Turn(s, Brass, back, Vector3.forward, 60, new[] { P(0.0095f, -0.0075f), P(0.0172f, -0.007f), P(0.0172f, -0.002f), P(0.0155f, -0.0012f), P(0.0155f, 0.0085f), P(0.0165f, 0.0095f), P(0.0165f, 0.0145f), P(0.012f, 0.0185f), P(0.0085f, 0.021f) }, 0.0006f, 0.004f, (z, a) => z > -0.0065f && z < -0.0025f || z > 0.01f && z < 0.0142f ? -0.0008f * Mathf.Max(0f, Mathf.Cos(a * 20f)) : 0f);
        Age(s, 0, 0.55f, 0.15f);
        s.Shade(0, (p, n, c) =>
        {
            float seam = Mathf.Min(Mathf.Abs(p.z + 0.044f), Mathf.Min(Mathf.Abs(p.z - 0.062f), Mathf.Abs(p.z + 0.004f))), green = Patches(p, 45f) * 0.55f + Patches(p + V(4f, 1f, 7f), 160f) * 0.45f + 0.09f * Step(0.006f, 0f, seam) + 0.05f * Step(0f, -1f, n.y);
            return Mix(c, Green * (0.6f + 0.6f * Patches(p, 210f)), 0.75f * Step(0.55f, 0.66f, green));
        });
        // The ball: a seam from the mould, folds at the neck, a dent, cracks.
        int ball = s.Count;
        Turn(s, Rubber, V(0f, high - 0.012f, -0.0615f), Vector3.back, 72, Smooth(P(0.0125f, 0f), P(0.0148f, 0.005f), P(0.0185f, 0.013f), P(0.0285f, 0.0275f), P(0.0385f, 0.047f), P(0.0418f, 0.066f), P(0.0375f, 0.086f), P(0.0262f, 0.103f), P(0.0115f, 0.1118f), P(0f, 0.1132f)), 0.0003f, 0.0035f,
            (z, a) => 0.0007f * Step(0.045f, 0f, Mathf.Abs(Mathf.Sin(a))) * Step(0f, 0.02f, z) - 0.0011f * Step(0.034f, 0.008f, z) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6f)), 4f) - 0.0022f * Step(0.02f, 0f, Mathf.Abs(z - 0.064f)) * Step(28f, 0f, Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 60f))));
        s.Shade(ball, (p, n, c) =>
        {
            float line = Mathf.Abs(Mathf.PerlinNoise(p.x * 85f + 20f, p.z * 70f + p.y * 60f + 30f) - 0.5f), z = -0.0615f - p.z;
            c = Mix(c * (0.75f + 0.5f * Patches(p, 40f)), Dust * 0.55f, 0.5f * Step(0.5f, 0.75f, Patches(p, 70f)));
            return c * Mathf.Lerp(0.18f, 1f, Step(0f, 0.045f, line)) * Mathf.Lerp(0.45f, 1f, z / 0.012f);
        });
        Turn(s, Rubber, V(0f, high - 0.011f, -0.063f), V(0f, 0.75f, 1f), 30, new[] { P(0.0128f, -0.003f), P(0.0128f, 0.0035f), P(0.0105f, 0.0045f) }, 0.0008f, 0.003f);
        // The foot with which it stood on the car.
        int foot = s.Count;
        Swept(s, Steel, Curve(40, V(0f, high - 0.0095f, -0.0105f), V(0f, 0.036f, -0.008f), V(0f, 0.014f, 0.003f), V(0f, 0.0036f, 0.022f), V(0f, 0.003f, 0.046f), V(0f, 0.0045f, 0.066f), V(0f, 0.017f, 0.0775f), V(0f, high - 0.0165f, 0.0785f)), Vector3.right, 14, (_, a) => Strip(a, 0.0065f, 0.0017f));
        Turn(s, Steel, back, Vector3.forward, 40, new[] { P(0.0088f, 0.0445f), P(0.0108f, 0.0448f), P(0.0108f, 0.0555f), P(0.0088f, 0.0558f) }, 0.0005f);
        foreach (float z in new[] { 0.028f, 0.056f }) Screw(s, V(0f, 0.0048f, z), Vector3.up, 0.0036f);
        s.Shade(foot, (p, n, c) => Mix(c, RustAt(p), 0.95f * Step(0.38f, 0.52f, Patches(p, 60f) * 0.6f + Patches(p, 170f) * 0.4f)));
        return s;
    }

    // Birch twigs on a stick that many hands have made smooth. 1.35 m.
    static Sculpt Broom()
    {
        Stonework.Seed(71);
        float R(float a, float b) => Stonework.R(a, b);
        var s = new Sculpt();
        Vector3 On(float z) => V(0.008f * Mathf.Sin(z * 5f), 0.034f + 0.006f * Mathf.Sin(z * 7f + 1f), z);
        // Knots: where, at which side, how large.
        (float z, float a, float big)[] knots = { (-0.58f, 1.2f, 1f), (-0.31f, 2.4f, 0.7f), (-0.12f, 0.7f, 1.2f), (0.06f, 1.9f, 0.8f), (-0.47f, 4f, 0.8f), (0.13f, 4.6f, 1f) };
        float Knot(float z, float a, float wide) => knots.Max(k => k.big * Mathf.Exp(-(Mathf.Pow((z - k.z) / wide, 2f) + Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, k.a * Mathf.Rad2Deg) / 57.3f * 0.0135f / wide * 1.3f, 2f))));
        float[] close = { 0.02f, 0.5f, 0.75f, 0.9f, 0.98f };
        Vector3[] shaft = new[] { -0.7288f, -0.728f, -0.7265f, -0.724f, -0.72f }.Select(On).Concat(Along(150, t => On(Mathf.Lerp(-0.715f, 0.3f, t)))).ToArray();
        Swept(s, Stick, shaft, Vector3.right, 22, (r, a) =>
        {
            float z = shaft[r].z;
            return Round(a, (r < 5 ? close[r] : 1f) * (0.0128f + 0.0011f * Mathf.Sin(z * 19f) + 0.0005f * Mathf.Sin(a * 3f + z * 9f) + 0.0024f * Knot(z, a, 0.011f)));
        });
        int at = 0;
        s.Shade(0, (p, n, c) =>
        {
            int column = at++ % 23;
            float grain = Mathf.PerlinNoise(column % 22 * 1.7f + 5f, p.z * 9f + 20f), knot = Knot(p.z, column * 2f * Mathf.PI / 22f, 0.009f), held = Step(0.17f, 0.05f, Mathf.Abs(p.z + 0.37f));
            c *= Mathf.Lerp(0.62f, 1.25f, grain) * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(knot * 1.4f));
            c = Mix(c, Dirt, 0.6f * Step(0.42f, 0.7f, Patches(p, 14f) * 0.6f + Patches(p, 60f) * 0.4f) * (1f - held));
            // Dark and greasy where the hands go.
            return Mix(c, Greasy, 0.6f * held);
        });
        // A split from the drying.
        Vector3[] split = Along(9, t => { float z = Mathf.Lerp(-0.26f, -0.03f, t), a = 1.35f + 0.1f * Mathf.Sin(t * 9f); return On(z) + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.0133f + 0.0011f * Mathf.Sin(z * 19f)); });
        for (int k = 1; k < split.Length; k++) Lean.Stroke(s, Ink, split[k - 1], split[k], Vector3.up, 0.0006f * Mathf.Sin(k / 9f * 3f));
        // Twigs, each with a few of its own.
        int twigs = s.Count;
        for (int i = 0; i < 170; i++)
        {
            float a = R(0f, 6.28f), wide = Mathf.Sqrt(R(0.02f, 1f)), length = R(0.27f, 0.365f) * (i % 11 == 0 ? 0.6f : 1f);
            Vector3 round = V(Mathf.Cos(a), Mathf.Sin(a), 0f), root = On(0.205f + R(-0.012f, 0.014f)) + Vector3.Scale(round, V(1f, 0.86f, 0f)) * Mathf.Lerp(0.0135f, 0.0215f, wide), tip = V(round.x * 0.125f * wide + R(-0.017f, 0.017f), 0.034f + round.y * 0.027f * wide, 0.24f + length);
            Vector3 waist = V(round.x * 0.036f * wide, 0.034f + round.y * 0.022f * wide, 0.33f);
            Vector3[] line = Curve(8, root, waist, Vector3.Lerp(waist, tip, 0.5f) + V(R(-0.012f, 0.012f), R(-0.004f, 0.004f), 0f), tip);
            Paint paint = i % 4 == 0 ? Birch2 : i % 4 == 1 ? Birch3 : Birch;
            float thick = R(0.0016f, 0.003f);
            Lean.Cord(s, paint, line, t => thick * Mathf.Lerp(1f, 0.25f, t), 5);
            for (int from = 4; from < 7; from++)
            {
                Vector3 end = line[from] + ((line[from + 1] - line[from]).normalized + V(R(-0.4f, 0.4f), R(-0.13f, 0.13f), 0f)) * R(0.035f, 0.075f);
                end = V(Mathf.Clamp(end.x, -0.145f, 0.145f), Mathf.Clamp(end.y, 0.004f, 0.064f), Mathf.Min(end.z, 0.606f));
                Lean.Cord(s, paint, Curve(3, line[from], Vector3.Lerp(line[from], end, 0.5f) + V(R(-0.004f, 0.004f), 0f, 0.003f), end), t => thick * Mathf.Lerp(0.5f, 0.14f, t), 3);
            }
        }
        s.Shade(twigs, (p, n, c) => Mix(c * (0.45f + 0.75f * Step(-0.6f, 1f, n.y)) * (0.75f + 0.5f * Patches(p, 45f)), Dust * 0.8f, 0.4f * Step(0.5f, 0.61f, p.z) * Patches(p, 80f)));
        // What it was stuck to when it was last used.
        s.Shade(twigs, (p, n, c) => Mix(c, Blood, 0.85f * Step(0.47f, 0.54f, p.z) * Step(0.05f, 0.09f, p.x) * Step(0.35f, 0.5f, Patches(p, 50f))));
        // Bound three times with split withy, pulled in hard.
        foreach (float z in new[] { 0.236f, 0.278f, 0.322f })
        {
            float half = 0.0225f + (z - 0.236f) * 0.16f, flat = 0.0205f + (z - 0.236f) * 0.03f;
            Vector3 Band(float t, float further, float on) { float a = t * 2f * Mathf.PI; return V(On(z).x * 0.5f + Mathf.Cos(a) * (half + further), 0.034f + Mathf.Sin(a) * (flat + further), z + on); }
            int band = s.Count;
            Swept(s, Withy, Along(120, t => Band(t * 4f + 0.2f, 0.0008f * Mathf.Sin(t * 22f), (t - 0.5f) * 0.017f)), Vector3.forward, 8, (_, a) => Strip(a, 0.0024f, 0.0013f));
            Swept(s, Withy, Curve(16, Band(0.2f, 0.0015f, -0.011f), Band(0.235f, 0.004f, 0f), Band(0.27f, 0.0025f, 0.012f), Band(0.29f, 0.006f, 0.021f)), Vector3.up, 8, (row, a) => Round(a, 0.0019f * (1f - row / 22f)));
            s.Shade(band, (p, n, c) => Mix(c * (0.6f + 0.7f * Patches(p, 70f)), Dirt, 0.55f * Step(0.45f, 0.65f, Patches(p, 95f))));
        }
        return s;
    }

    // Two tubes with green glass on a leather mask, the battery on the strap. Somebody made it himself.
    static Sculpt Goggles()
    {
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Vector3 at = V(side * 0.036f, 0.042f, 0f);
            // The cup that goes against the face, soft and creased.
            int cup = s.Count;
            Turn(s, Leather, at, Vector3.forward, 44, new[] { P(0.031f, -0.0115f), P(0.0345f, -0.0125f), P(0.0368f, -0.009f), P(0.0365f, -0.002f), P(0.0372f, 0.003f), P(0.035f, 0.0085f), P(0.0315f, 0.012f), P(0.028f, 0.0125f) }, 0.0012f, 0.003f, (z, a) => 0.0007f * Mathf.Sin(a * 9f + z * 160f) * Step(0.01f, 0f, z));
            s.Shade(cup, (p, n, c) => c * (0.55f + 0.75f * Patches(p, 70f)));
            for (int k = 0; k < 26; k++)
            {
                float a = k * Mathf.PI / 13f, b = a + 0.13f;
                Lean.Stroke(s, Cord, at + V(Mathf.Cos(a) * 0.0338f, Mathf.Sin(a) * 0.0338f, 0.0104f), at + V(Mathf.Cos(b) * 0.0338f, Mathf.Sin(b) * 0.0338f, 0.0104f), V(Mathf.Cos(a), Mathf.Sin(a), 1.6f).normalized, 0.0004f);
            }
            int tube = s.Count;
            Turn(s, Brass, at, Vector3.forward, 80, new[] { P(0.0305f, 0.01f), P(0.0305f, 0.0145f), P(0.0282f, 0.0155f), P(0.0282f, 0.0205f), P(0.0302f, 0.0212f), P(0.0302f, 0.0315f), P(0.0288f, 0.0325f), P(0.0288f, 0.0355f), P(0.0325f, 0.0365f), P(0.033f, 0.038f), P(0.033f, 0.0455f), P(0.032f, 0.047f), P(0.027f, 0.047f), P(0.0258f, 0.0445f), P(0.0252f, 0.0395f) }, 0.0007f, 0.004f, (z, a) => z > 0.0222f && z < 0.0305f ? -0.0009f * Mathf.Max(0f, Mathf.Cos(a * 20f)) : 0f);
            Turn(s, Steel, at + V(side * 0.0285f, 0.011f, 0.0262f), V(side, 0.35f, 0f), 24, new[] { P(0.0026f, 0f), P(0.0026f, 0.004f), P(0.006f, 0.0045f), P(0.006f, 0.0095f), P(0f, 0.01f) }, 0.0005f, 0.003f, (z, a) => z > 0.005f ? -0.0006f * Mathf.Max(0f, Mathf.Cos(a * 8f)) : 0f);
            for (int k = 0; k < 3; k++) { float a = 0.5f + k * 2.094f; Screw(s, at + V(Mathf.Cos(a) * 0.0297f, Mathf.Sin(a) * 0.0297f, 0.0468f), Vector3.forward, 0.0016f); }
            Age(s, tube, 0.6f, 0.15f);
            Spots(s, tube, Green, 0.44f, 85f, 0.7f);
            int lens = s.Count;
            Turn(s, Glass, at, Vector3.forward, 40, new[] { P(0.0262f, 0.0405f), P(0.021f, 0.0428f), P(0.014f, 0.0444f), P(0.007f, 0.0452f), P(0f, 0.0454f) }, 0.0002f, 0.003f);
            // Deep in the middle, with dust along the edge.
            s.Shade(lens, (p, n, c) => { float far = P(p.x - at.x, p.y - at.y).magnitude / 0.026f; return Mix(c * Mathf.Lerp(0.25f, 1.3f, far * far), Dust * 0.5f, 0.55f * Step(0.72f, 1f, far) * Patches(p, 90f)); });
        }
        // The bridge with its hinge.
        Turn(s, Brass, V(0f, 0.034f, 0.0175f), Vector3.up, 18, new[] { P(0f, 0f), P(0.0038f, 0f), P(0.0038f, 0.0065f), P(0.0032f, 0.007f), P(0.0038f, 0.0075f), P(0.0038f, 0.014f), P(0.0032f, 0.0145f), P(0.0038f, 0.015f), P(0.0038f, 0.0215f), P(0f, 0.0215f) }, 0.0004f);
        foreach (float side in Sides) Plate(s, Brass, V(side * 0.0055f, 0.0447f, 0.0175f), V(0.005f, 0.0075f, 0.0012f), 0.0008f);
        // The strap lies behind it in a loop that has slipped.
        Vector3 Loop(float t) { float a = Mathf.Lerp(0.05f, 0.95f, t) * Mathf.PI; return V(Mathf.Cos(a) * 0.076f, Mathf.Lerp(0.042f, 0.017f, Mathf.Sin(a)), -0.004f - Mathf.Sin(a) * 0.115f); }
        int strap = s.Count;
        Swept(s, Leather, Along(70, Loop), Vector3.up, 16, (r, a) => Strip(a, 0.0118f + 0.0005f * Mathf.Sin(r * 0.9f), 0.0014f));
        s.Shade(strap, (p, n, c) => c * (0.5f + 0.85f * Patches(p, 55f)));
        for (int k = 0; k < 62; k++)
            foreach (float up in new[] { -0.0095f, 0.0095f })
            {
                float t = (k + 0.5f) / 63f;
                Vector3 a = Loop(t), b = Loop(t + 0.0085f), out_ = V(a.x, 0f, a.z + 0.03f).normalized;
                Lean.Stroke(s, Cord, a + V(0f, up, 0f) + out_ * 0.0017f, b + V(0f, up, 0f) + out_ * 0.0017f, out_, 0.00035f);
            }
        // Buckle.
        Vector3 buckle = Loop(0.7f), along = (Loop(0.72f) - Loop(0.68f)).normalized;
        Swept(s, Brass, Curve(40, new[] { P(-1f, -1f), P(0f, -1.04f), P(1f, -1f), P(1.03f, 0f), P(1f, 1f), P(0f, 1.04f), P(-1f, 1f), P(-1.03f, 0f), P(-1f, -1f) }.Select(q => buckle + along * q.x * 0.0085f + V(0f, q.y * 0.0142f, 0f)).ToArray()), Vector3.Cross(along, Vector3.up), 10, (_, a) => Round(a, 0.0019f));
        // The battery: a tin with a lid and a clip, its wire to the left tube.
        Quaternion turn = Quaternion.Euler(0f, 25f, 0f);
        Vector3 tin = V(0.062f, 0.018f, -0.085f);
        int box = s.Count;
        Plate(s, Oxygen, tin, V(0.0195f, 0.0175f, 0.0295f), 0.003f, turn);
        Plate(s, Oxygen, tin + V(0f, 0.0115f, 0f), V(0.0205f, 0.0055f, 0.0305f), 0.0022f, turn);
        Plate(s, Steel, tin + turn * V(0.0208f, 0.008f, 0f), V(0.0008f, 0.0075f, 0.004f), 0.0006f, turn);
        s.Shade(box, (p, n, c) => Mix(c, RustAt(p), Step(0.5f, 0.57f, Patches(p, 60f) * 0.5f + Patches(p, 170f) * 0.5f)));
        foreach (float side in Sides) Turn(s, Brass, tin + turn * V(0f, 0.0165f, side * 0.012f), Vector3.up, 14, new[] { P(0.0035f, 0f), P(0.0035f, 0.003f), P(0.002f, 0.0035f), P(0.002f, 0.006f), P(0f, 0.0062f) }, 0.0004f);
        Swept(s, Black, Curve(50, tin + turn * V(0f, 0.021f, 0.012f), V(0.071f, 0.049f, -0.068f), V(0.094f, 0.047f, -0.042f), V(0.088f, 0.057f, -0.015f), V(0.07f, 0.066f, 0.008f), V(0.052f, 0.0735f, 0.0185f), V(0.044f, 0.071f, 0.0185f)), Vector3.up, 10, (_, a) => Round(a, 0.0021f));
        Age(s, 0, 0.55f, 0.3f);
        return s;
    }

    // Off a corpse of a book: torn, brown at the edges, curled. It lies flat; the wax hangs at the bottom.
    static Sculpt Spell()
    {
        var s = new Sculpt();
        float High(float x, float z) => 0.004f + 0.03f * Mathf.Pow(Mathf.Abs(z) / 0.12f, 6f) + 0.006f * Mathf.Pow(Mathf.Abs(x) / 0.08f, 4f) * (1f + Mathf.Sin(z * 40f)) + 0.0014f * (Mathf.PerlinNoise(x * 60f + 9f, z * 50f + 9f) + Mathf.PerlinNoise(x * 140f + 9f, z * 120f + 9f) * 0.5f - 0.7f) + 0.0012f * Mathf.Exp(-Mathf.Abs(z - 0.012f) * 500f);
        // How far the edge has been eaten.
        float Torn(float along, float own) => 0.006f * Mathf.PerlinNoise(along * 45f + own, own) + 0.004f * Mathf.PerlinNoise(along * 190f + own, own + 3f) + 0.016f * Step(0.72f, 0.85f, Mathf.PerlinNoise(along * 16f + own, own + 8f));
        foreach (float side in Sides)
            s.Sheet(Parchment, (r, c) =>
            {
                float z = (r * 2f - 1f) * 0.123f, x = (c * 2f - 1f) * 0.0835f;
                x = Mathf.Sign(x) * Mathf.Abs(c * 2f - 1f) * (0.0835f - Torn(z, x < 0f ? 11f : 31f));
                z = Mathf.Sign(z) * Mathf.Abs(r * 2f - 1f) * (0.123f - Torn(x, z < 0f ? 51f : 71f));
                Vector3 slope = V(High(x - 0.001f, z) - High(x + 0.001f, z), 0.002f, High(x, z - 0.001f) - High(x, z + 0.001f)).normalized;
                return (V(x, High(x, z) + side * 0.0004f, z), slope * side);
            }, 90, 64);
        s.Shade(0, (p, n, c) =>
        {
            float edge = Mathf.Min(0.0835f - Mathf.Abs(p.x) - Torn(p.z, p.x < 0f ? 11f : 31f), 0.123f - Mathf.Abs(p.z) - Torn(p.x, p.z < 0f ? 51f : 71f)), brown = Step(0.022f, 0f, edge + 0.018f * (Patches(p, 70f) - 0.5f));
            c *= 0.72f + 0.5f * Patches(p, 34f);
            c = Mix(c, Paint.Of("#4a2f17").Color, 0.6f * brown);
            c = Mix(c, Dirt, 0.85f * Step(0.0035f, 0f, edge) + 0.25f * Step(0.5f, 0.62f, Patches(p, 150f)));
            // A ring of something that stood on it, and the fold.
            float ring = Mathf.Abs(P(p.x + 0.03f, p.z - 0.05f).magnitude - 0.027f);
            c = Mix(c, Paint.Of("#3a2010").Color, 0.4f * Step(0.0022f, 0f, ring) * Patches(p, 60f) * 1.5f);
            return c * Mathf.Lerp(0.6f, 1f, Mathf.Abs(p.z - 0.012f) / 0.0018f);
        });
        // Written with something that dried brown. A brush: thick where it begins, thin where it leaves.
        for (int i = 0; i < 20; i++)
            foreach (Vector2[] line in ShopTools.Signs[(i * 5 + i / 4) % ShopTools.Signs.Length])
                for (int k = 1; k < line.Length; k++)
                    for (int part = 0; part < 5; part++)
                    {
                        Vector3 On(float t)
                        {
                            Vector2 p = Vector2.Lerp(line[k - 1], line[k], t);
                            float x = -0.048f + i % 5 * 0.024f + p.x * 0.015f + 0.0005f * Mathf.Sin(t * 5f + i + k), z = 0.07f - i / 5 * 0.034f + p.y * 0.019f + 0.0005f * Mathf.Sin(t * 4f + i * 2f);
                            return V(x, High(x, z) + 0.0008f, z);
                        }
                        Lean.Stroke(s, Written, On(part / 5f), On((part + 1.3f) / 5f), Vector3.up, Mathf.Lerp(0.0013f, 0.0005f, (part + 0.5f) / 5f) * (0.8f + 0.4f * Mathf.Sin(i * 3f + k * 5f)));
                    }
        // Seal and ribbon.
        foreach (float side in Sides) Swept(s, Ribbon, Along(20, t => { float x = 0.02f + side * 0.013f * t, z = Mathf.Lerp(-0.082f, -0.121f, t); return V(x, High(x, z) + 0.0016f, z); }), Vector3.right, 10, (r, a) => Strip(a, 0.0042f, 0.0004f));
        int wax = s.Count;
        Turn(s, Seal, V(0.02f, 0.0045f, -0.082f), Vector3.up, 48, new[] { P(0.0165f, -0.001f), P(0.0182f, 0.0008f), P(0.0182f, 0.0026f), P(0.0165f, 0.0042f), P(0.0138f, 0.0043f), P(0.0128f, 0.0028f), P(0.0085f, 0.0027f), P(0.0078f, 0.0034f), P(0.0068f, 0.0034f), P(0.006f, 0.0027f), P(0f, 0.0027f) }, 0.0005f, 0.002f, (z, a) => (0.0013f * Mathf.Sin(a * 3f + 1f) + 0.0009f * Mathf.Sin(a * 7f)) * Step(0.0044f, 0.002f, z));
        foreach ((float a, float far) in new[] { (0.6f, 0.021f), (3.9f, 0.0215f) }) Egg(s, Seal, V(0.02f + Mathf.Cos(a) * far, 0.0052f, -0.082f + Mathf.Sin(a) * far), V(0.0026f, 0.0012f, 0.0021f), null, 6, 10);
        foreach (Vector2[] line in ShopTools.Signs[3]) for (int k = 1; k < line.Length; k++) Lean.Stroke(s, Black, V(0.02f + line[k - 1].x * 0.009f, 0.0074f, -0.082f + line[k - 1].y * 0.009f), V(0.02f + line[k].x * 0.009f, 0.0074f, -0.082f + line[k].y * 0.009f), Vector3.up, 0.0005f);
        // The paper curls up here, and the wax lies on it.
        Quaternion lean = Quaternion.Euler(12f, 0f, 0f);
        s.Move(wax, V(0.02f, High(0.02f, -0.082f) + 0.0008f, -0.082f) - lean * V(0.02f, 0.0045f, -0.082f), lean, 1f);
        s.Shade(wax, (p, n, c) => Mix(c * (0.6f + 0.7f * Patches(p, 90f)), Dust * 0.5f, 0.3f * Step(0.55f, 0.7f, Patches(p, 130f))));
        return s;
    }

    // Off the scaffold in the yard. Five times round, tied in two places; the hand takes it at +z.
    static Sculpt Coil()
    {
        var s = new Sculpt();
        Rope(s, Hemp, Along(520, t =>
        {
            float turn = t * 5f, a = turn * 2f * Mathf.PI, far = 0.122f + 0.009f * Mathf.Sin(turn * 2.4f) + 0.004f * Mathf.Sin(a * 3f);
            return V(Mathf.Sin(a) * far, 0.012f + 0.0095f * turn + 0.004f * Mathf.Sin(a * 2f + turn), Mathf.Cos(a) * far);
        }), 0.0112f, 62f, 12);
        // The end, with a red rag for whoever has to find it in the dark.
        Rope(s, Hemp, Curve(40, V(0.02f, 0.05f, -0.12f), V(0.05f, 0.03f, -0.15f), V(0.03f, 0.012f, -0.185f), V(-0.02f, 0.0115f, -0.19f), V(-0.036f, 0.0115f, -0.191f)), 0.0112f, 3f, 12);
        for (int k = 0; k < 9; k++) { float a = k * 0.7f; Lean.Cord(s, Hemp, Curve(4, V(-0.034f, 0.0115f, -0.191f), V(-0.042f, 0.0115f + Mathf.Sin(a) * 0.005f, -0.191f + Mathf.Cos(a) * 0.006f), V(-0.05f + 0.002f * (k % 3), 0.008f + Mathf.Sin(a) * 0.006f, -0.193f + Mathf.Cos(a) * 0.01f)), t => Mathf.Lerp(0.0028f, 0.0005f, t), 4); }
        foreach (float side in Sides)
            Rope(s, Hemp.Times(0.6f), Along(110, t => { float a = t * 3f * 2f * Mathf.PI; return V(side * (0.122f + Mathf.Cos(a) * 0.0262f), 0.0365f + Mathf.Sin(a) * 0.0345f, (t - 0.5f) * 0.031f); }), 0.0046f, 34f, 9);
        // Loose hairs.
        Stonework.Seed(5);
        for (int k = 0; k < 90; k++)
        {
            float turn = Stonework.R(0f, 5f), a = turn * 2f * Mathf.PI, far = 0.122f + 0.009f * Mathf.Sin(turn * 2.4f) + 0.004f * Mathf.Sin(a * 3f), around = Stonework.R(0f, 6.28f);
            Vector3 out_ = V(Mathf.Sin(a) * Mathf.Cos(around), Mathf.Sin(around), Mathf.Cos(a) * Mathf.Cos(around)), root = V(Mathf.Sin(a) * far, 0.012f + 0.0095f * turn + 0.004f * Mathf.Sin(a * 2f + turn), Mathf.Cos(a) * far) + out_ * 0.0095f;
            Vector3 tip = root + out_ * Stonework.R(0.003f, 0.007f) + V(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * Stonework.R(-0.012f, 0.012f);
            if (tip.y > 0.001f) Lean.Cord(s, Hemp, new[] { root, (root + tip) / 2f + out_ * 0.001f, tip }, t => 0.0004f * (1f - t * 0.8f), 3);
        }
        s.Shade(0, (p, n, c) => Mix(c, Dirt, 0.7f * Step(0.48f, 0.68f, Patches(p, 24f) * 0.7f + Patches(p, 90f) * 0.3f)));
        int rag = s.Count;
        Swept(s, Rag, Curve(12, V(-0.017f, 0.0115f, -0.19f), V(-0.023f, 0.0115f, -0.19f), V(-0.03f, 0.0115f, -0.191f)), Vector3.up, 24, (r, a) => Round(a, (r == 0 || r == 12 ? 0.0115f : 0.0142f) + 0.0011f * Mathf.Sin(a * 5f + r * 0.9f)));
        Swept(s, Rag, Curve(18, V(-0.024f, 0.022f, -0.196f), V(-0.034f, 0.0185f, -0.206f), V(-0.046f, 0.006f, -0.2125f), V(-0.062f, 0.0032f, -0.212f)), V(0.5f, 0f, 1f), 20, (r, a) => { Vector2 p = Strip(a, Mathf.Lerp(0.006f, 0.0115f, r / 18f), 0.0009f); return p + P(0f, 0.0016f * Mathf.Sin(p.x * 700f + r * 0.4f)); });
        s.Shade(rag, (p, n, c) => Mix(c * (0.6f + 0.7f * Patches(p, 70f)), Dirt, 0.6f * Step(0.5f, 0.65f, Patches(p, 90f))));
        return s;
    }

    // One metre, for Tools to make as long as it has to be.
    static Sculpt Strung()
    {
        var s = new Sculpt();
        Rope(s, Hemp, Along(260, t => V(0f, t, 0f)), 0.0115f, 36f, 10);
        s.Shade(0, (p, n, c) => Mix(c, Dirt, 0.6f * Step(0.5f, 0.7f, Patches(p, 20f))));
        return s;
    }

    // To call servants with. Somebody took the tongue out of it, and it still answers the other one.
    static Sculpt Bell()
    {
        var s = new Sculpt();
        Vector2[] Smooth(params Vector2[] p) => Curve(30, p.Select(q => (Vector3)q).ToArray()).Select(q => (Vector2)q).ToArray();
        Turn(s, Brass, Vector3.zero, Vector3.up, 60, new[] { P(0.0452f, 0f), P(0.0482f, 0.0004f), P(0.0485f, 0.003f) }.Concat(Smooth(P(0.0478f, 0.0045f), P(0.0425f, 0.0125f), P(0.0375f, 0.0235f), P(0.0335f, 0.037f), P(0.031f, 0.05f), P(0.0285f, 0.06f), P(0.023f, 0.068f), P(0.014f, 0.0735f), P(0.0085f, 0.0755f))).ToArray(), 0.0006f, 0.004f, (y, a) => 0.0006f * (Step(0.0018f, 0.0008f, Mathf.Abs(y - 0.0185f)) + Step(0.0014f, 0.0006f, Mathf.Abs(y - 0.0225f)) + Step(0.0018f, 0.0008f, Mathf.Abs(y - 0.0525f))));
        int inside = s.Count;
        Turn(s, Brass, Vector3.zero, Vector3.up, 48, Smooth(P(0.0452f, 0f), P(0.04f, 0.0115f), P(0.035f, 0.023f), P(0.031f, 0.037f), P(0.0282f, 0.05f), P(0.024f, 0.061f), P(0.014f, 0.068f), P(0f, 0.0695f)), 0.0004f, 0.005f, null, true);
        s.Shade(inside, (p, n, c) => c * Mathf.Lerp(0.55f, 0.12f, p.y / 0.05f));
        // What is left of the hook.
        Swept(s, Steel, Curve(16, V(-0.004f, 0.069f, 0f), V(-0.004f, 0.058f, 0f), V(0f, 0.053f, 0f), V(0.004f, 0.058f, 0f), V(0.0035f, 0.062f, 0f)), Vector3.forward, 8, (_, a) => Round(a, 0.0013f));
        s.Shade(0, (p, n, c) =>
        {
            float groove = Mathf.Min(Mathf.Abs(p.y - 0.0205f), Mathf.Abs(p.y - 0.0525f) + 0.0015f);
            c *= Mathf.Lerp(0.45f, 1f, groove / 0.0035f) * (0.75f + 0.5f * Patches(p, 40f));
            // Bright where it was held against the skirt, green where nobody comes.
            c = Mix(c, Green * (0.6f + 0.6f * Patches(p, 210f)), 0.75f * Step(0.54f, 0.65f, Patches(p, 48f) * 0.55f + Patches(p, 150f) * 0.45f + 0.1f * Step(0.004f, 0f, groove) + 0.1f * Step(0.064f, 0.074f, p.y)));
            return c * (1f + 0.7f * Step(0.004f, 0.0015f, p.y) * Patches(p, 80f));
        });
        // It has been dropped once.
        Vector3[] split = { V(0.022f, 0.0005f, 0.0436f), V(0.0212f, 0.0062f, 0.0418f), V(0.0222f, 0.011f, 0.0378f), V(0.0196f, 0.017f, 0.0355f), V(0.0201f, 0.0225f, 0.0333f) };
        for (int k = 1; k < split.Length; k++) Lean.Stroke(s, Black, split[k - 1] * 1.004f, split[k] * 1.004f, V(0.4f, 0.2f, 0.9f).normalized, Mathf.Lerp(0.0007f, 0.0002f, k / 4f));
        Turn(s, Brass, V(0f, 0.0745f, 0f), Vector3.up, 30, new[] { P(0.0085f, 0f), P(0.0125f, 0.0008f), P(0.0125f, 0.0035f), P(0.0098f, 0.0045f), P(0.0098f, 0.0085f), P(0.0085f, 0.009f) }, 0.0006f, 0.003f);
        int handle = s.Count;
        Turn(s, Ebony, V(0f, 0.081f, 0f), Vector3.up, 36, Smooth(P(0.0085f, 0f), P(0.0098f, 0.0035f), P(0.0085f, 0.008f), P(0.0092f, 0.018f), P(0.0125f, 0.036f), P(0.0132f, 0.052f), P(0.0098f, 0.068f), P(0.0082f, 0.0745f), P(0.0125f, 0.081f), P(0.0136f, 0.0885f), P(0.009f, 0.096f), P(0f, 0.0985f)), 0.0004f, 0.004f);
        s.Shade(handle, (p, n, c) => c * (0.6f + 0.8f * Mathf.PerlinNoise(Mathf.Atan2(p.z, p.x) * 5f + 20f, p.y * 25f)) * Mathf.Lerp(0.4f, 1f, Mathf.Min(Mathf.Abs(p.y - 0.089f), Mathf.Abs(p.y - 0.1545f)) / 0.003f));
        // A strap for around a wrist.
        int strap = s.Count;
        Swept(s, Leather, Along(48, t => { float a = t * 2f * Mathf.PI; return V(Mathf.Sin(a) * 0.026f, 0.158f - (1f - Mathf.Cos(a)) * 0.034f, 0.0125f + (1f - Mathf.Cos(a)) * 0.0065f); }), Vector3.forward, 12, (_, a) => Strip(a, 0.0036f, 0.0011f));
        s.Shade(strap, (p, n, c) => c * (0.55f + 0.8f * Patches(p, 80f)));
        Age(s, 0, 0.55f, 0.2f);
        return s;
    }
}
