using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// Old metal: cast silver, rusted iron, hammered copper.
public static class LootMetals
{
    public static string All() => string.Join("\n", new[] { Candlestick(), Helmet(), Basin() }.Select(m => Model.Report(m, 60000) + " " + m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.ToString("F3")));

    // Where it is, how it faces, and how far it sticks out of what is around it (-1 to 1).
    delegate Paint Look(Vector3 p, Vector3 n, float edge);

    // One state of a surface, on the way to another.
    struct Tone { public Color Color; public float Gloss, Metal; }

    static Tone Of(string hex, float gloss, float metal)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return new Tone { Color = color, Gloss = gloss, Metal = metal };
    }

    static Tone Blend(Tone a, Tone b, float t)
    {
        t = Mathf.Clamp01(t);
        return new Tone { Color = Color.Lerp(a.Color, b.Color, t), Gloss = Mathf.Lerp(a.Gloss, b.Gloss, t), Metal = Mathf.Lerp(a.Metal, b.Metal, t) };
    }

    static (Tone, Tone) Ramp(string from, float gloss, float metal, string to, float gloss2, float metal2) => (Of(from, gloss, metal), Of(to, gloss2, metal2));

    static Tone At((Tone from, Tone to) ramp, float t) => Blend(ramp.from, ramp.to, t);

    static Paint Plain(Tone t) => Paint.Of("#" + ColorUtility.ToHtmlStringRGB(t.Color), t.Gloss, t.Metal);

    // One scale for a whole model, or the pattern tears between two points.
    static Paint Metal(Tone t, string deep, float scale) => Plain(t).With(Pattern.Metal, deep, scale);

    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

    static float Bell(float x, float wide) => Mathf.Exp(-x * x / (wide * wide));

    static float Rough(Vector3 p, float size) => Patches(p, size) * 0.6f + Patches(p + V(5f, 2f, 7f), size * 2.7f) * 0.4f;

    static float Turn(float a, float b) => Mathf.Abs(Mathf.DeltaAngle(a, b));

    // ---- Shapes

    static (Vector3[,] normals, float[,] edges) Facing(Vector3[,] g, bool isRound, float sign)
    {
        int rows = g.GetLength(0), cols = g.GetLength(1);
        var normals = new Vector3[rows, cols];
        var edges = new float[rows, cols];
        Vector3 Way(Vector3 a, Vector3 b, Vector3 c) => (b - a).normalized + (c - b).normalized;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int left = c > 0 ? c - 1 : isRound ? cols - 2 : 0, right = c < cols - 1 ? c + 1 : isRound ? 1 : c;
                Vector3 p = g[r, c], down = g[Mathf.Max(r - 1, 0), c], up = g[Mathf.Min(r + 1, rows - 1), c], l = g[r, left], q = g[r, right];
                Vector3 n = Vector3.Cross(Way(down, p, up), Way(l, p, q)).normalized * sign;
                normals[r, c] = n;
                float Out(Vector3 other) => other == p ? 0f : Vector3.Dot((p - other).normalized, n);
                edges[r, c] = Mathf.Clamp(Out(down) + Out(up) + (Out(l) + Out(q)) * 0.6f, -1f, 1f);
            }
        // Where a row comes together in one point.
        for (int r = 0; r < rows; r += rows - 1)
        {
            if ((g[r, 0] - g[r, cols / 2]).sqrMagnitude > 1e-9f) continue;
            Vector3 sum = Vector3.zero;
            for (int c = 1; c < cols; c++) sum += normals[r == 0 ? 1 : r - 1, c];
            for (int c = 0; c < cols; c++) (normals[r, c], edges[r, c]) = (sum.normalized, 0f);
        }
        return (normals, edges);
    }

    static void Lay(Sculpt s, Look look, Vector3[,] g, bool isRound, float sign = 1f, Func<int, int, bool> isOpen = null)
    {
        int rows = g.GetLength(0), cols = g.GetLength(1), first = s.Count;
        (Vector3[,] n, float[,] edge) = Facing(g, isRound, sign);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++) s.Add(g[r, c], n[r, c], look(g[r, c], n[r, c], edge[r, c]));
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < cols - 1; c++)
            {
                if (isOpen != null && isOpen(r, c)) continue;
                int a = first + r * cols + c, b = a + cols;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    // A plate with real thickness, also around the holes in it.
    static void Plate(Sculpt s, Look look, Look within, Vector3[,] g, float sign, float thick, Func<int, int, bool> isOpen = null)
    {
        int rows = g.GetLength(0), cols = g.GetLength(1);
        Vector3[,] n = Facing(g, false, sign).normals, back = new Vector3[rows, cols];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) back[r, c] = g[r, c] - n[r, c] * thick;
        Lay(s, look, g, false, sign, isOpen);
        Lay(s, within, back, false, -sign, isOpen);
        bool Is(int r, int c) => r >= 0 && c >= 0 && r < rows - 1 && c < cols - 1 && (isOpen == null || !isOpen(r, c));
        void Wall(int r, int c, int r2, int c2, Vector3 away)
        {
            Vector3 a = g[r, c], b = g[r2, c2];
            away = Vector3.ProjectOnPlane(away, b - a).normalized;
            int first = s.Add(a, away, look(a, away, 0.6f));
            s.Add(b, away, look(b, away, 0.6f));
            s.Add(back[r2, c2], away, within(b, away, 0f));
            s.Add(back[r, c], away, within(a, away, 0f));
            s.Triangle(first, first + 1, first + 2);
            s.Triangle(first, first + 2, first + 3);
        }
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < cols - 1; c++)
            {
                if (!Is(r, c)) continue;
                Vector3 up = g[r + 1, c] - g[r, c], right = g[r, c + 1] - g[r, c];
                if (!Is(r - 1, c)) Wall(r, c, r, c + 1, -up);
                if (!Is(r + 1, c)) Wall(r + 1, c, r + 1, c + 1, up);
                if (!Is(r, c - 1)) Wall(r, c, r + 1, c, -right);
                if (!Is(r, c + 1)) Wall(r, c + 1, r + 1, c + 1, right);
            }
    }

    // A bending line through all points that never shoots past them.
    static Vector3[] Flow(int steps, params Vector3[] p)
    {
        Vector3 Way(int i) => i == 0 ? (p[1] - p[0]).normalized : i == p.Length - 1 ? (p[i] - p[i - 1]).normalized : ((p[i] - p[i - 1]).normalized + (p[i + 1] - p[i]).normalized) * 0.5f;
        var all = new List<Vector3> { p[0] };
        for (int i = 0; i < p.Length - 1; i++)
        {
            float far = (p[i + 1] - p[i]).magnitude;
            for (int k = 1; k <= steps; k++)
            {
                float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                all.Add(p[i] * (2f * t3 - 3f * t2 + 1f) + Way(i) * far * (t3 - 2f * t2 + t) + p[i + 1] * (3f * t2 - 2f * t3) + Way(i + 1) * far * (t3 - t2));
            }
        }
        return all.ToArray();
    }

    static Vector3[] Profile(int steps, params Vector2[] p) => Flow(steps, p.Select(q => V(q.x, q.y, 0f)).ToArray());

    // Turned, and then bent by hand: more(degrees, height) is added to the radius.
    static void Turned(Sculpt s, Look look, Vector3 at, Vector3 up, int sides, Vector3[] profile, Func<float, float, float> more = null)
    {
        Quaternion way = Quaternion.FromToRotation(Vector3.up, up);
        var g = new Vector3[profile.Length, sides + 1];
        for (int r = 0; r < profile.Length; r++)
            for (int c = 0; c <= sides; c++)
            {
                float a = c % sides * 360f / sides, wide = profile[r].x + (more == null || profile[r].x < 1e-4f ? 0f : more(a, profile[r].y));
                g[r, c] = at + way * V(Mathf.Cos(a * Mathf.Deg2Rad) * wide, profile[r].y, Mathf.Sin(a * Mathf.Deg2Rad) * wide);
            }
        Lay(s, look, g, true);
    }

    static void Pipe(Sculpt s, Look look, Vector3[] path, Func<float, float> radius, int sides)
    {
        int last = path.Length - 1;
        var g = new Vector3[path.Length, sides + 1];
        Vector3 aside = Vector3.zero;
        for (int i = 0; i <= last; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]).normalized;
            aside = Vector3.ProjectOnPlane(i == 0 ? Vector3.Cross(along, Mathf.Abs(along.z) > 0.9f ? Vector3.up : Vector3.forward) : aside, along).normalized;
            Vector3 other = Vector3.Cross(along, aside);
            for (int c = 0; c <= sides; c++)
            {
                float a = c % sides * 2f * Mathf.PI / sides, size = radius(i / (float)last);
                g[i, c] = path[i] + (aside * Mathf.Cos(a) + other * Mathf.Sin(a)) * size;
            }
        }
        Lay(s, look, g, true, -1f);
    }

    static void Rivet(Sculpt s, Look look, Vector3 at, Vector3 out_, float size, float high, int sides = 10) =>
        Turned(s, look, at - out_ * high * 0.3f, out_, sides, Profile(1, P(size, 0f), P(size * 0.97f, high * 0.55f), P(size * 0.7f, high * 1f), P(size * 0.35f, high * 1.25f), P(0f, high * 1.3f)));

    // Every triangle stays from close by. Farther away it gets as simple as all other models.
    static GameObject Keep(Good what, Sculpt s, float worth)
    {
        Sculpt.Lighten(worth, s);
        var model = new Model(Goods.Of(what).Name);
        Transform body = model.Living("Body", null, s, s);
        Mesh mesh = body.GetComponent<MeshFilter>().sharedMesh;
        MeshUtility.Optimize(mesh);
        Slim.Begin(mesh)();
        EditorUtility.SetDirty(mesh);
        return model.Save();
    }

    // ---- Silver

    // Three arms, and one of them has let go. 30 x 45 x 12 cm.
    public static GameObject Candlestick()
    {
        var s = new Sculpt();
        (Tone, Tone) silver = Ramp("#c9c3b4", 0.6f, 0.72f, "#1b1815", 0.3f, 0.35f);
        // Rubbed bright where a hand comes, black in every groove.
        Paint Plated(Vector3 p, Vector3 n, float edge) => Metal(At(silver, 0.44f + (Rough(p, 34f) - 0.5f) * 2.6f - edge * 1.7f + Mathf.Clamp01(-n.y) * 0.28f + 0.2f * (1f - Soft(0f, 0.03f, p.y))), "#2a241d", 11f);

        Turned(s, Plated, Vector3.zero, Vector3.up, 48, Profile(2, P(0f, 0.003f), P(0.05f, 0.002f), P(0.055f, 0f), P(0.0592f, 0.0008f), P(0.0602f, 0.0035f), P(0.0592f, 0.0062f), P(0.0555f, 0.0074f), P(0.0545f, 0.0088f),
            P(0.0528f, 0.0125f), P(0.047f, 0.0175f), P(0.037f, 0.0205f), P(0.0345f, 0.0212f), P(0.0335f, 0.0235f), P(0.0312f, 0.0245f), P(0.023f, 0.0275f), P(0.0165f, 0.034f), P(0.0135f, 0.0405f)),
            (a, y) => y > 0.0087f && y < 0.0208f ? 0.0016f * Mathf.Abs(Mathf.Cos(a * 8f * Mathf.Deg2Rad)) * Soft(0.0087f, 0.011f, y) * (1f - Soft(0.016f, 0.0208f, y)) - 0.0008f : 0f);
        Turned(s, Plated, Vector3.zero, Vector3.up, 32, Profile(2, P(0.0135f, 0.0405f), P(0.0158f, 0.042f), P(0.0162f, 0.044f), P(0.014f, 0.0458f), P(0.0098f, 0.048f), P(0.0085f, 0.057f), P(0.0105f, 0.063f), P(0.0165f, 0.0685f), P(0.0202f, 0.0755f), P(0.0208f, 0.0815f), P(0.0186f, 0.0885f), P(0.0128f, 0.0945f),
            P(0.0104f, 0.0965f), P(0.0128f, 0.0985f), P(0.013f, 0.1005f), P(0.0104f, 0.1025f), P(0.0076f, 0.107f), P(0.0074f, 0.125f), P(0.0088f, 0.152f), P(0.0112f, 0.178f), P(0.0128f, 0.19f), P(0.0118f, 0.1945f), P(0.0098f, 0.197f), P(0.0142f, 0.1995f), P(0.0146f, 0.2025f), P(0.0105f, 0.2055f), P(0.0098f, 0.2095f),
            P(0.0135f, 0.2145f), P(0.0168f, 0.222f), P(0.0166f, 0.2305f), P(0.0128f, 0.2385f), P(0.0085f, 0.2425f), P(0.0105f, 0.2445f), P(0.0105f, 0.2465f), P(0.0066f, 0.25f), P(0.0062f, 0.262f), P(0.0084f, 0.279f), P(0.0098f, 0.286f), P(0.0068f, 0.291f), P(0.0062f, 0.298f), P(0.0095f, 0.3015f)),
            (a, y) => (y > 0.066f && y < 0.0935f ? 0.0011f * Mathf.Abs(Mathf.Cos(a * 6f * Mathf.Deg2Rad)) * Mathf.Sin((y - 0.066f) / 0.0275f * Mathf.PI) : 0f) + (y > 0.108f && y < 0.19f ? 0.0011f * (Mathf.Abs(Mathf.Cos(a * 4f * Mathf.Deg2Rad)) - 0.7f) * Mathf.Sin((y - 0.108f) / 0.082f * Mathf.PI) : 0f));

        void Arm(float side, params Vector3[] main)
        {
            Vector3[] path = Flow(5, main);
            Pipe(s, Plated, path, t => 0.0062f - 0.0018f * t + 0.0016f * Bell(t - 0.3f, 0.02f) + 0.0016f * Bell(t - 0.335f, 0.012f) + 0.0014f * Bell(t - 0.95f, 0.02f), 12);
            Vector3 On(float t) => path[Mathf.RoundToInt(t * (path.Length - 1))];
            // Two curls grow out of it, as in every cast arm.
            void Curl(Vector3 from, Vector3 way, float size, float turns, float hand)
            {
                Vector3 inward = Quaternion.Euler(0f, 0f, 90f * hand) * way, middle = from + inward * size;
                var points = new Vector3[24];
                for (int i = 0; i < points.Length; i++)
                {
                    float t = i / 23f;
                    points[i] = middle + Quaternion.Euler(0f, 0f, hand * 360f * turns * t) * -inward * (size * (1f - 0.78f * Mathf.Pow(t, 0.8f)));
                }
                Pipe(s, Plated, points, t => 0.0042f - 0.0016f * t + 0.0024f * Bell(t - 0.97f, 0.05f), 9);
                Rivet(s, Plated, points[23] + V(0f, 0f, 0.0015f), Vector3.forward, 0.0038f, 0.003f);
                Rivet(s, Plated, points[23] - V(0f, 0f, 0.0015f), Vector3.back, 0.0038f, 0.003f);
            }
            Vector3 Along(float t) => (On(Mathf.Min(1f, t + 0.05f)) - On(t - 0.05f)).normalized;
            Curl(On(0.36f), -Along(0.36f), 0.0145f, 1.35f, side);
            Curl(On(0.72f), Along(0.72f), 0.0125f, 1.3f, side);
        }
        Arm(-1f, V(-0.013f, 0.226f, 0f), V(-0.03f, 0.222f, 0f), V(-0.047f, 0.205f, 0f), V(-0.07f, 0.196f, 0f), V(-0.094f, 0.203f, 0f), V(-0.112f, 0.226f, 0f), V(-0.116f, 0.264f, 0f));
        Arm(1f, V(0.013f, 0.226f, 0f), V(0.03f, 0.218f, 0.002f), V(0.047f, 0.198f, 0.006f), V(0.068f, 0.182f, 0.011f), V(0.09f, 0.181f, 0.016f), V(0.106f, 0.194f, 0.02f), V(0.113f, 0.217f, 0.022f));

        (Tone, Tone) wax = Ramp("#cdbd90", 0.42f, 0f, "#5f4c2f", 0.28f, 0f);
        void Cup(Vector3 at, float candle, Vector3 up, int seed, (float turn, float down, float thick)[] runs, (float turn, float hang)[] drops)
        {
            up = up.normalized;
            Quaternion way = Quaternion.FromToRotation(Vector3.up, up);
            // The pan with its cut edge, and the socket on it.
            Turned(s, Plated, at, up, 40, Profile(2, P(0.0055f, -0.002f), P(0.01f, 0.0005f), P(0.022f, 0.004f), P(0.0298f, 0.0098f), P(0.0318f, 0.0128f), P(0.0317f, 0.0142f), P(0.0303f, 0.0142f), P(0.0275f, 0.0112f), P(0.02f, 0.0062f), P(0.0125f, 0.0045f), P(0.0092f, 0.0055f)),
                (a, y) => 0.0012f * (Mathf.Abs(Mathf.Cos(a * 5f * Mathf.Deg2Rad)) - 0.6f) * Soft(0.0085f, 0.0125f, y));
            Turned(s, Plated, at, up, 28, Profile(2, P(0.0092f, 0.005f), P(0.0072f, 0.0075f), P(0.0085f, 0.0095f), P(0.0118f, 0.0125f), P(0.0136f, 0.018f), P(0.013f, 0.0245f), P(0.0116f, 0.0285f), P(0.0128f, 0.0305f), P(0.0162f, 0.0318f), P(0.0166f, 0.0332f), P(0.0155f, 0.0342f), P(0.0118f, 0.0338f), P(0.0106f, 0.0325f)));

            Vector3 foot = at + up * 0.03f;
            float high = candle, lean = seed * 77f;
            Paint Tallow(Vector3 p, Vector3 n, float edge)
            {
                float y = Vector3.Dot(p - foot, up) / Mathf.Max(high, 0.05f);
                return Plain(At(wax, 0.5f - 0.38f * Soft(0.35f, 1f, y) + (Rough(p, 48f) - 0.5f) * 0.9f - edge * 0.45f + Mathf.Clamp01(-n.y) * 0.25f + 0.25f * (1f - Soft(-0.15f, 0.2f, y))));
            }
            const int Around = 36;
            Vector3[] line = Profile(1, Enumerable.Range(0, 15).Select(i => P(0.0104f, high * i / 14f * 0.97f)).Concat(new[] { P(0.0101f, high * 0.99f), P(0.0092f, high), P(0.0078f, high - 0.0006f), P(0.0064f, high - 0.0028f), P(0.004f, high - 0.0042f), P(0f, high - 0.0045f) }).ToArray());
            var g = new Vector3[line.Length, Around + 1];
            for (int r = 0; r < line.Length; r++)
                for (int c = 0; c <= Around; c++)
                {
                    float a = c % Around * 360f / Around, y = line[r].y, wide = line[r].x;
                    // One side burned lower: there it ran over.
                    float low = Soft(0.72f, 1f, y / high) * (0.0035f * Mathf.Cos((a - lean) * Mathf.Deg2Rad) + 0.0014f * Mathf.Sin(a * 3f * Mathf.Deg2Rad + seed));
                    if (r < 17)
                    {
                        wide += 0.0007f * (Mathf.PerlinNoise(a * 0.03f + seed * 9f, y * 60f) - 0.5f) + 0.0009f * Bell(y - high, 0.006f);
                        foreach ((float turn, float down, float thick) in runs)
                        {
                            float end = high - down, sway = turn + 7f * Mathf.Sin(y * 90f + turn);
                            float there = y > end ? 1f : Bell(end - y, 0.0025f);
                            wide += thick * (1f - 0.65f * Bell(y - high, 0.007f)) * (there * Bell(Turn(a, sway), 13f) + 0.7f * Bell(y - end - 0.003f, 0.005f) * Bell(Turn(a, sway), 17f));
                        }
                    }
                    else low *= Mathf.Clamp01(wide / 0.0092f);
                    g[r, c] = foot + way * V(Mathf.Cos(a * Mathf.Deg2Rad) * wide, y - low, Mathf.Sin(a * Mathf.Deg2Rad) * wide);
                }
            Lay(s, Tallow, g, true);
            // The wick, burned to a crust.
            Vector3 wick = foot + up * (high - 0.005f);
            Pipe(s, (p, n, e) => Hollow, Flow(3, wick, wick + up * 0.005f, wick + up * 0.009f + V(0.0012f, 0f, 0.0005f), wick + up * 0.0115f + V(0.0032f, 0f, 0.0008f)), t => t > 0.99f ? 0.0002f : 0.00085f + 0.0006f * t, 6);
            // What came over the edge of the socket stands on the pan and hangs from it.
            foreach ((float turn, float hang) in drops)
            {
                Vector3 side = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, across = Vector3.Cross(Vector3.up, side);
                var points = new List<Vector3> { foot + way * (side * 0.0094f + V(0f, 0.017f, 0f)), foot + way * (side * 0.0108f + V(0f, 0.0085f, 0f)), foot + way * (side * 0.0145f + V(0f, 0.0042f, 0f)), foot + way * (side * 0.0164f + V(0f, 0.0005f, 0f)), foot + way * (side * 0.0142f - V(0f, 0.006f, 0f)) + across * 0.0006f, foot + way * (side * 0.0142f - V(0f, 0.0165f, 0f)) - across * 0.0008f, foot + way * (side * 0.0195f - V(0f, 0.0232f, 0f)) };
                if (hang > 0f)
                {
                    Vector3 edge = foot + way * (side * 0.0318f - V(0f, 0.0145f, 0f));
                    points.Add(edge);
                    points.Add(edge + side * 0.0018f - V(0f, 0.005f, 0f));
                    points.Add(edge + side * 0.0014f + across * 0.0006f - V(0f, hang * 0.6f, 0f));
                    points.Add(edge + side * 0.0012f - V(0f, hang * 0.88f, 0f));
                    points.Add(edge + side * 0.0012f - V(0f, hang, 0f));
                }
                float own = turn * 0.13f;
                Pipe(s, Tallow, Flow(4, points.ToArray()), t => Mathf.Sqrt(Mathf.Max(0.004f, 1f - Mathf.Pow(Mathf.Clamp01((t - 0.955f) / 0.045f), 2f))) * (0.0024f + 0.0007f * Mathf.Sin(t * 19f + own) + (hang > 0f ? -0.0009f * Bell(t - 0.86f, 0.09f) + 0.0011f * Bell(t - 0.965f, 0.025f) : 0.0022f * Soft(0.7f, 1f, t))) * (0.35f + 0.65f * Soft(0f, 0.15f, t)), 9);
            }
            // A cold puddle around the socket.
            var pool = new Vector3[6, 33];
            for (int r = 0; r < 6; r++)
                for (int c = 0; c <= 32; c++)
                {
                    float a = c % 32 * 11.25f, t = r / 5f, wide = Mathf.Lerp(0.009f, 0.0205f + 0.0045f * Mathf.Sin(a * 3f * Mathf.Deg2Rad + seed) + 0.002f * Mathf.Sin(a * 5f * Mathf.Deg2Rad), t);
                    pool[r, c] = at + way * V(Mathf.Cos(a * Mathf.Deg2Rad) * wide, 0.0046f + Mathf.Max(0f, wide - 0.0125f) * 0.33f + 0.0022f * Mathf.Sqrt(1f - t * t), Mathf.Sin(a * Mathf.Deg2Rad) * wide);
                }
            Lay(s, Tallow, pool, true, -1f);
        }
        Cup(V(0f, 0.3f, 0f), 0.106f, Vector3.up, 1, new[] { (60f, 0.07f, 0.0022f), (95f, 0.045f, 0.0017f), (150f, 0.022f, 0.0016f), (215f, 0.085f, 0.0024f), (275f, 0.05f, 0.002f), (310f, 0.03f, 0.0015f) }, new[] { (20f, 0.03f), (95f, 0f), (165f, 0.016f), (240f, 0f), (300f, 0.022f) });
        Cup(V(-0.116f, 0.264f, 0f), 0.062f, Vector3.up, 2, new[] { (30f, 0.05f, 0.0023f), (75f, 0.03f, 0.0018f), (130f, 0.02f, 0.0015f), (200f, 0.045f, 0.0022f), (290f, 0.034f, 0.002f) }, new[] { (0f, 0.018f), (70f, 0f), (200f, 0.034f), (285f, 0.02f) });
        Cup(V(0.113f, 0.216f, 0.022f), 0.034f, V(0.2f, 1f, 0.12f), 3, new[] { (10f, 0.022f, 0.0024f), (60f, 0.03f, 0.0026f), (120f, 0.015f, 0.002f), (250f, 0.02f, 0.002f) }, new[] { (20f, 0.045f), (62f, 0.03f), (120f, 0.018f), (215f, 0f) });
        Soil(s, 0, 0.22f);
        return Keep(Good.Candlestick, s, 5f);
    }

    // ---- Iron

    // The visor stands half open, and it is dark in there. 28 x 32 x 32 cm.
    public static GameObject Helmet()
    {
        var s = new Sculpt();
        Color blood = Paint.Of("#1d0503").Color;
        Vector3 middle = V(0f, 0.178f, -0.022f), half = V(0.108f, 0.134f, 0.132f);
        (Tone, Tone) iron = Ramp("#85817c", 0.5f, 0.75f, "#241e1c", 0.3f, 0.45f), rust = Ramp("#2e1810", 0.16f, 0.12f, "#6e3718", 0.06f, 0f);
        // Bare on the edges, brown skin in between, orange where the damp sat.
        Paint Rusty(Vector3 p, Vector3 n, float edge)
        {
            float damp = Rough(p + V(1f, 0f, 3f), 15f) + 0.22f * (1f - Soft(0f, 0.09f, p.y)) - edge * 0.5f, spot = Patches(p, 95f);
            float pits = Soft(0.6f, 0.72f, Patches(p + V(8f, 3f, 1f), 160f) + 0.25f * (damp - 0.45f));
            Tone bare = At(iron, 0.5f - edge * 1.2f + (Rough(p, 30f) - 0.5f) * 1.7f + pits * 0.7f);
            return Metal(Blend(bare, At(rust, (Rough(p, 46f) - 0.5f) * 3f + 0.4f - pits), Soft(0.43f, 0.57f, damp + (spot - 0.5f) * 0.55f)), "#2b150b", 11f);
        }
        (Tone, Tone) shade = Ramp("#1a100b", 0.08f, 0f, "#080504", 0.04f, 0f);
        Paint Inside(Vector3 p, Vector3 n, float edge) => Metal(At(shade, Rough(p, 30f) * 1.4f - 0.2f), "#050302", 11f);

        // Someone hit it, once, and hard.
        Vector3 blow = V(-0.066f, 0.268f, 0.032f);
        Vector3 Dented(Vector3 p, Vector3 out_) => p - out_ * (0.011f * Bell((p - blow).magnitude, 0.024f) + 0.004f * Bell((p - V(0.085f, 0.225f, -0.07f)).magnitude, 0.022f) + 0.0016f * (Patches(p, 22f) - 0.5f));

        // r: 0 at the neck, 1 on top. around: 0 in front.
        Vector3 Bowl(float r, float around)
        {
            Vector3 p, n;
            if (r < 0.4f)
            {
                float t = 1f - r / 0.4f, wide = 1f - 0.17f * Soft(0f, 0.85f, t) + 0.05f * Soft(0.75f, 1f, t);
                n = V(Mathf.Sin(around), 0f, Mathf.Cos(around));
                p = middle + V(n.x * half.x * wide, -0.128f * t, n.z * half.z * wide);
            }
            else
            {
                float up = (r - 0.4f) / 0.6f * Mathf.PI / 2f;
                n = V(Mathf.Cos(up) * Mathf.Sin(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(around));
                p = middle + V(n.x * half.x, n.y * half.y, n.z * half.z);
            }
            return Dented(p, n);
        }
        const int Up = 40, Round = 88;
        var skull = new Vector3[Up, Round + 1];
        float Open(float r) => Mathf.Lerp(1.12f, 0f, Soft(0.44f, 0.66f, r));
        for (int r = 0; r < Up; r++) for (int c = 0; c <= Round; c++) skull[r, c] = Bowl(r / (Up - 1f), Mathf.Lerp(Open(r / (Up - 1f)), 2f * Mathf.PI - Open(r / (Up - 1f)), c / (float)Round));
        Plate(s, Rusty, Inside, skull, -1f, 0.0032f);
        // The rolled edge of the opening.
        var rim = Enumerable.Range(0, 26).Select(i => skull[i, 0]).Concat(Enumerable.Range(1, 25).Select(i => skull[25 - i, Round])).ToArray();
        Pipe(s, Rusty, rim, _ => 0.0036f, 8);

        // The comb, beaten out of the same plate.
        const int Along = 34;
        var comb = new Vector3[Along, 9];
        for (int i = 0; i < Along; i++)
        {
            float a = Mathf.Lerp(0.42f, 3.25f, i / (Along - 1f)), tall = 0.012f * Mathf.Sin(Mathf.Clamp01(i / (Along - 1f)) * Mathf.PI) + 0.0012f;
            for (int k = 0; k < 9; k++)
            {
                float x = k / 4f - 1f, up = tall * Bell(x, 0.42f) - 0.0012f, across = x * 0.017f;
                Vector3 n = V(0f, Mathf.Sin(a), Mathf.Cos(a));
                float drop = 1f - across * across / (half.x * half.x) * 0.5f;
                comb[i, k] = Dented(middle + V(across, n.y * (half.y * drop + up), n.z * (half.z * drop + up)), n);
            }
        }
        Lay(s, Rusty, comb, false, -1f);

        // The chin with its keel.
        var chin = new Vector3[14, 37];
        for (int r = 0; r < 14; r++)
            for (int c = 0; c < 37; c++)
            {
                float t = r / 13f, a = Mathf.Lerp(-1.42f, 1.42f, c / 36f), keel = 0.013f * Bell(a, 0.17f) * Mathf.Sin(t * 2.6f), belly = Mathf.Sin(Mathf.Min(t * 2.1f, 2.2f));
                Vector3 n = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                chin[r, c] = V(n.x * Mathf.Lerp(0.099f, 0.1135f, Soft(0f, 0.8f, t)), Mathf.Lerp(0.046f, 0.146f - 0.012f * Mathf.Pow(Mathf.Abs(a) / 1.42f, 2f), t) + 0.004f * Bell(a, 0.3f) * t, -0.022f + n.z * (Mathf.Lerp(0.112f, 0.149f, belly) + keel));
                chin[r, c] -= n * 0.0016f * Patches(chin[r, c], 24f);
            }
        Plate(s, Rusty, Inside, chin, -1f, 0.003f);
        Pipe(s, Rusty, Enumerable.Range(0, 37).Select(c => chin[13, c]).ToArray(), _ => 0.0034f, 8);

        // Two lames over the shoulders, each with a rolled edge.
        for (int k = 0; k < 2; k++)
        {
            float low = k * 0.024f, less = k * 0.0155f;
            int from = s.Count;
            Turned(s, Rusty, V(0f, low, 0f), Vector3.up, 48, Profile(2, P(0.1235f - less, 0.004f), P(0.126f - less, 0.0008f), P(0.1295f - less, 0.0004f), P(0.1312f - less, 0.003f), P(0.1295f - less, 0.0058f), P(0.1262f - less, 0.0066f), P(0.118f - less, 0.013f), P(0.1085f - less * 0.8f, 0.0255f), P(0.103f - less * 0.45f, 0.038f), P(0.1f - less * 0.2f, 0.045f), P(0.0965f - less * 0.2f, 0.045f), P(0.0985f - less * 0.4f, 0.036f), P(0.114f - less, 0.0125f), P(0.1235f - less, 0.004f)),
                (a, y) => 0.0018f * Mathf.Sin(a * 2f * Mathf.Deg2Rad + 1f) + 0.0022f * (Mathf.PerlinNoise(a * 0.05f + 3f * k, y * 40f) - 0.5f) * Mathf.Sin(a * 0.5f * Mathf.Deg2Rad));
            for (int i = from; i < s.Count; i++) s.Points[i] = V(s.Points[i].x * 0.99f, s.Points[i].y, s.Points[i].z * 1.03f - 0.012f);
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) * 36f * Mathf.Deg2Rad;
                Vector3 n = V(Mathf.Cos(a), 0.75f, Mathf.Sin(a)).normalized;
                Rivet(s, Rusty, V(Mathf.Cos(a) * (0.115f - less) * 0.99f, low + 0.0165f, Mathf.Sin(a) * (0.115f - less) * 1.03f - 0.012f), n, 0.0042f, 0.0026f);
            }
        }

        // The visor turns on two bolts. The slits and the breaths are cut right through.
        Quaternion open = Quaternion.Euler(-25f, 0f, 0f);
        Vector3 bolt = middle + V(0f, 0.012f, 0.004f);
        float[] breaths = { 0.2f, 0.33f, 0.46f, 0.59f, 0.72f };
        const float Slot = 0.019f;
        var half_ = new List<float> { 0f, 0.05f, 0.1f, 0.145f };
        foreach (float b in breaths) half_.AddRange(new[] { b - Slot, b + Slot });
        half_.AddRange(new[] { 0.8f, 0.88f, 0.96f, 1.04f, 1.12f, 1.2f, 1.28f, 1.36f, 1.44f, 1.52f, 1.6f, 1.68f });
        float[] at = half_.Skip(1).Reverse().Select(a => -a).Concat(half_).ToArray();
        float[] rows = { 0f, 0.03f, 0.08f, 0.14f, 0.2f, 0.26f, 0.32f, 0.36f, 0.42f, 0.48f, 0.52f, 0.58f, 0.64f, 0.69f, 0.73f, 0.765f, 0.815f, 0.85f, 0.9f, 0.96f, 1f };
        Vector3 Visor(float around, float r)
        {
            float a = Mathf.Abs(around), front = Mathf.Max(0f, Mathf.Cos(around)), beak = Mathf.Pow(front, 2.6f) * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(r / 1.1f) * Mathf.PI), 1.2f);
            // Below the slit it steps out, above it the brow lies closer.
            float ledge = 0.0055f * Soft(0.7f, 0.765f, r) * (1f - Soft(0.765f, 0.83f, r)) * front;
            float keel = 0.007f * Bell(around, 0.13f) * Mathf.Sin(Mathf.Clamp01(r) * Mathf.PI);
            float narrow = Mathf.Lerp(1f, 0.3f, Soft(1.05f, 1.62f, a)), y = Mathf.Lerp(-0.084f, 0.05f, r) * narrow + 0.001f;
            Vector3 p = V(Mathf.Sin(around) * (0.1145f + 0.003f * front), y, Mathf.Cos(around) * (0.126f + 0.034f * beak + keel + ledge));
            return bolt + open * (p - V(Mathf.Sin(around), 0f, Mathf.Cos(around)) * 0.002f * (Patches(p, 26f) - 0.4f));
        }
        var visor = new Vector3[rows.Length, at.Length];
        for (int r = 0; r < rows.Length; r++) for (int c = 0; c < at.Length; c++) visor[r, c] = Visor(at[c], rows[r]);
        bool Hole(int r, int c)
        {
            float a = Mathf.Abs((at[c] + at[c + 1]) / 2f), v = (rows[r] + rows[r + 1]) / 2f;
            if (v > 0.765f && v < 0.815f) return a > 0.05f && a < 0.96f;
            return (v > 0.14f && v < 0.32f || v > 0.36f && v < 0.52f) && breaths.Any(b => Mathf.Abs(a - b) < 0.005f) && !(a > 0.7f && v < 0.33f);
        }
        Plate(s, Rusty, Inside, visor, -1f, 0.0028f, Hole);
        foreach (int r in new[] { 0, rows.Length - 1 }) Pipe(s, Rusty, Enumerable.Range(0, at.Length).Select(c => visor[r, c]).ToArray(), _ => 0.003f, 8);

        foreach (float side in Sides)
        {
            Vector3 way = V(side, 0f, 0f), here = bolt + V(side * 0.1125f, 0f, 0f);
            Turned(s, Rusty, here, way, 24, Profile(2, P(0.0205f, 0f), P(0.0205f, 0.0028f), P(0.0192f, 0.004f), P(0.0125f, 0.0046f), P(0.011f, 0.0056f), P(0.0105f, 0.0085f), P(0.008f, 0.0108f), P(0.004f, 0.0118f), P(0f, 0.012f)), (a, y) => y < 0.0042f ? 0.0018f * Mathf.Abs(Mathf.Cos(a * 4f * Mathf.Deg2Rad)) : 0f);
            // Rivets that held the lining.
            for (int i = 0; i < 8; i++)
            {
                float a = side * (1.35f + i * 0.235f);
                Rivet(s, Rusty, Bowl(0.17f, a), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), 0.0042f, 0.0028f);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = chin[2, 18 + (int)side * (4 + i * 4)];
                Rivet(s, Rusty, p, V(p.x, 0f, p.z + 0.022f).normalized, 0.004f, 0.0026f);
            }
        }
        // It ran out below the visor and over the chin, long ago.
        s.Shade(0, (p, n, c) =>
        {
            float x = p.x + 0.006f * Mathf.Sin(p.y * 70f), ran = Mathf.Max(Bell(x + 0.028f, 0.007f) * Soft(0.05f, 0.12f, p.y), Mathf.Max(Bell(x + 0.045f, 0.005f) * Soft(0.09f, 0.13f, p.y), Bell(x + 0.012f, 0.004f) * Soft(0.075f, 0.12f, p.y)));
            return p.z > 0.05f && n.z > 0.1f && p.y < 0.152f ? Color.Lerp(c, blood, ran * 0.9f) : c;
        });
        Soil(s, 0, 0.3f);
        return Keep(Good.Helmet, s, 6f);
    }

    // ---- Copper

    // Green where the water stood, brown where it was not water. 40 x 14 x 40 cm.
    public static GameObject Basin()
    {
        var s = new Sculpt();
        (Tone, Tone) copper = Ramp("#9c5a38", 0.52f, 0.7f, "#22120d", 0.28f, 0.4f), green = Ramp("#274a3d", 0.12f, 0.1f, "#5a8672", 0.05f, 0f), crust = Ramp("#280805", 0.34f, 0f, "#0f0403", 0.2f, 0f);
        const float Rim = 0.128f;
        bool isWithin = false;
        Paint Old(Vector3 p, Vector3 n, float edge)
        {
            float far = V(p.x, 0f, p.z).magnitude, around = Mathf.Atan2(p.z, p.x), tide = 0.055f + 0.004f * Mathf.Sin(around * 3f) + 0.003f * Mathf.Sin(around * 7f), blood = 0f;
            float damp = Rough(p + V(2f, 1f, 0f), 17f) - edge * 0.35f + (Patches(p, 110f) - 0.5f) * 0.4f;
            if (isWithin)
            {
                float stain = 0.088f + 0.011f * Mathf.Sin(around * 3f + 1f) + 0.007f * Mathf.Sin(around * 5f) + (Patches(p, 60f) - 0.5f) * 0.03f;
                blood = 1f - Soft(stain - 0.003f, stain + 0.003f, far);
                damp += 0.17f * Bell(p.y - tide, 0.007f) + 0.06f * (1f - Soft(0f, 0.06f, p.y));
            }
            else damp += 0.15f * Bell(p.y - 0.004f, 0.012f) + 0.14f * Bell(p.y - Rim + 0.014f, 0.009f);
            Tone skin = At(copper, 0.5f - edge * 0.6f + (Rough(p, 24f) - 0.5f) * 1.9f + 0.25f * Bell(damp - 0.55f, 0.07f));
            skin = Blend(skin, At(green, (Rough(p, 50f) - 0.45f) * 2.6f + (damp - 0.6f) * 2f), Soft(0.54f, 0.66f, damp) * 0.9f);
            return Metal(Blend(skin, At(crust, (Rough(p, 40f) - 0.4f) * 2.5f), blood * 0.95f), "#2a160f", 12f);
        }
        // Blows of the hammer in rings, none of them quite where it should be.
        float Hammer(float degrees, float walk)
        {
            float v = walk * 9f, best = 9f;
            int ring = Mathf.FloorToInt(v);
            for (int dv = -1; dv <= 1; dv++)
            {
                int row = ring + dv, many = 22 + Mathf.Max(0, row) * 2;
                float u = degrees / 360f * many + (row & 1) * 0.5f;
                for (int du = -1; du <= 1; du++)
                {
                    int cell = Mathf.FloorToInt(u) + du, own = (cell % many + many) % many;
                    float x = u - cell - 0.5f + 0.34f * (Mathf.PerlinNoise(own * 3.7f, row * 5.3f + 9f) - 0.5f), y = v - row - 0.5f + 0.34f * (Mathf.PerlinNoise(own * 2.9f + 50f, row * 4.1f) - 0.5f);
                    best = Mathf.Min(best, x * x + y * y);
                }
            }
            return 0.0034f * Mathf.Min(best, 0.45f);
        }
        const int Around = 176;
        void Wall(Vector3[] profile, float sign)
        {
            var g = new Vector3[profile.Length, Around + 1];
            for (int r = 0; r < profile.Length; r++)
                for (int c = 0; c <= Around; c++)
                {
                    float a = c % Around * 360f / Around, rad = a * Mathf.Deg2Rad, wide = profile[r].x, y = profile[r].y, high = Mathf.Clamp01(y / Rim) * Soft(0f, 0.05f, wide);
                    if (wide > 0.02f && y < 0.119f) wide += sign * Hammer(a, y / Rim * 0.85f + wide * 0.8f) * Soft(0.02f, 0.05f, wide) * (1f - Soft(0.108f, 0.119f, y));
                    // It has been dropped on its edge.
                    float knock = 0.011f * Bell(Turn(a, 62f), 13f) * high * high * high, bend = high * (0.0024f * Mathf.Sin(rad * 3f + 0.6f) + 0.001f * Mathf.Sin(rad * 5f));
                    wide += high * 0.002f * Mathf.Sin(rad * 2f) - knock;
                    g[r, c] = V(Mathf.Cos(rad) * wide, y + (y > 0.01f ? bend - knock * 0.35f : 0f), Mathf.Sin(rad) * wide);
                }
            Lay(s, Old, g, true);
        }
        Wall(Profile(2, P(0f, 0.0035f), P(0.04f, 0.0032f), P(0.075f, 0.003f), P(0.081f, 0.0002f), P(0.088f, 0.0002f), P(0.092f, 0.004f)), 1f);
        Wall(Profile(3, P(0.092f, 0.004f), P(0.1f, 0.0115f), P(0.119f, 0.031f), P(0.137f, 0.0555f), P(0.1525f, 0.081f), P(0.1645f, 0.104f), P(0.17f, 0.1155f), P(0.1755f, 0.1212f)), 1f);
        // Rolled over a wire.
        Wall(Profile(2, P(0.1755f, 0.1212f), P(0.182f, 0.1222f), P(0.187f, 0.1225f), P(0.1905f, 0.1262f), P(0.1895f, 0.1312f), P(0.185f, 0.1335f), P(0.1805f, 0.1315f), P(0.1765f, 0.1262f), P(0.172f, 0.121f)), 1f);
        isWithin = true;
        Wall(Profile(3, P(0.172f, 0.121f), P(0.1675f, 0.1155f), P(0.162f, 0.104f), P(0.15f, 0.081f), P(0.1345f, 0.0555f), P(0.1165f, 0.031f), P(0.098f, 0.013f), P(0.086f, 0.0072f), P(0.066f, 0.0062f), P(0.035f, 0.0064f), P(0f, 0.0066f)), 1f);
        isWithin = false;

        (Tone, Tone) iron = Ramp("#5d5651", 0.45f, 0.65f, "#331a10", 0.12f, 0.1f);
        Paint Black(Vector3 p, Vector3 n, float edge) => Metal(At(iron, 0.6f - edge * 0.9f + (Rough(p, 60f) - 0.5f) * 2f), "#2a160f", 12f);
        foreach (float side in Sides)
        {
            // A plate on three rivets, an eye on the plate, a ring in the eye.
            Vector3 out_ = V(side * 0.9f, -0.42f, 0f).normalized, up = V(side * 0.42f, 0.9f, 0f).normalized, on = V(side * 0.1615f, 0.0965f, 0f);
            var plate = new Vector3[7, 13];
            for (int r = 0; r < 7; r++)
                for (int c = 0; c < 13; c++)
                {
                    float y = r / 3f - 1f, x = c / 6f - 1f, z = x * 0.028f * (1f - 0.42f * y * y), edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                    // Follows the round wall.
                    plate[r, c] = on + up * (y * 0.0145f) + V(-side * (0.1615f - Mathf.Sqrt(0.1615f * 0.1615f - z * z)), 0f, z) + out_ * (edge > 0.99f ? -0.0012f : edge > 0.8f ? 0.0022f : 0.0032f);
                }
            Lay(s, Black, plate, false, side);
            foreach ((float z, float y) in new[] { (-0.0195f, 0f), (0.0195f, 0f), (0f, -0.0095f) }) Rivet(s, Old, on + up * y + V(-side * z * z * 3f, 0f, z) + out_ * 0.0032f, out_, 0.0041f, 0.003f, 12);
            Vector3 eye = on + up * 0.004f + out_ * 0.0085f;
            Pipe(s, Black, Enumerable.Range(0, 15).Select(i => Mathf.Lerp(-150f, 150f, i / 14f) * Mathf.Deg2Rad).Select(a => eye + (out_ * Mathf.Cos(a) + up * Mathf.Sin(a)) * 0.0068f).ToArray(), _ => 0.0028f, 9);
            // The ring hangs from the eye, worn thin where it turned.
            Vector3 top = eye + out_ * 0.0012f, hang = V(side * 0.13f, -1f, 0f).normalized;
            var ring = Enumerable.Range(0, 33).Select(i => i % 32 * 11.25f * Mathf.Deg2Rad).Select(a => top + hang * (0.024f * (1f - Mathf.Cos(a))) + V(0f, 0f, 0.0285f * Mathf.Sin(a) * (1f - 0.12f * Mathf.Cos(a)))).ToArray();
            Pipe(s, Black, ring, t => 0.0037f - 0.0008f * Bell(Mathf.Min(t, 1f - t), 0.05f), 10);
        }
        Soil(s, 0, 0.25f);
        return Keep(Good.Basin, s, 8f);
    }
}
