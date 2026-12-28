using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Whoever was eaten before you: a real face that melts into the wall of the throat. From ICT-FaceKit (MIT, see Face/ICT-FaceKit LICENSE.txt), life-size, looks along +z out of a wall at z = 0.
public class WoodsThroatGuest
{
    const string Source = "Assets/Editor/Models/Face/ICT face.bytes";
    const float Size = 0.0122f, Deep = 4.2f;
    // Where the parts begin in the file, and the shapes of it that are used.
    const int Socket = 6706, Gums = 8752, Teeth = 11729;
    const int Jaw = 0, Stretch = 2, Sneer = 5;
    // An eye of the file, in its own measure.
    static readonly Vector3 Eye = V(3.22f, 3.5f, 8.02f);
    const float Ball = 1.27f;

    static readonly Paint
        Skin = Paint.Of("#b89a86", 0.62f, 0.25f).With(Pattern.Skin, "#7d4a44", 1f), Raw = Paint.Of("#8a1e1c", 0.86f, 0.3f).With(Pattern.Meat, "#3a070a", 1f), Inside = Paint.Of("#6e1f28", 0.9f, 0.35f).With(Pattern.Meat, "#22050a", 1f),
        Gum = Paint.Of("#93403f", 0.9f, 0.3f).With(Pattern.Meat, "#451016", 1f), Tooth = Paint.Of("#c2a468", 0.82f).With(Pattern.Enamel, "#5a3410", 1f), White = Paint.Of("#b9ad92", 0.93f).With(Pattern.Eyeball, "#6d1512", 1f);

    public class Look
    {
        public int Seed;
        public float Open, Snarl, Pull;
        // How much of the skin is gone, 0 to 1, and which cheek is eaten through: -1, 1, or 0 for none.
        public float Eaten, Cheek;
        public bool HasEyes = true;
        // How fine: 1 for whoever is looked at from close by.
        public float Fine = 0.6f;
    }

    static Vector3[] points;
    static Vector3[][] moves;
    static int[] triangles;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static void Load()
    {
        if (points != null) return;
        using var file = new BinaryReader(File.OpenRead(Source));
        int count = file.ReadInt32(), corners = file.ReadInt32(), shapes = file.ReadInt32();
        Vector3[] Read() => Enumerable.Range(0, count).Select(_ => V(file.ReadSingle(), file.ReadSingle(), file.ReadSingle())).ToArray();
        points = Read();
        moves = Enumerable.Range(0, shapes).Select(_ => Read()).ToArray();
        triangles = Enumerable.Range(0, corners).Select(_ => file.ReadInt32()).ToArray();
    }

    static Vector3[] NormalsOf(IReadOnlyList<Vector3> at, List<int> corners)
    {
        var sum = new Vector3[at.Count];
        for (int i = 0; i < corners.Count; i += 3)
        {
            Vector3 n = Vector3.Cross(at[corners[i + 1]] - at[corners[i]], at[corners[i + 2]] - at[corners[i]]);
            for (int k = 0; k < 3; k++) sum[corners[i + k]] += n;
        }
        return Array.ConvertAll(sum, n => (n * 1000f).normalized);
    }

    // 1 where the acid got through.
    static float EatenAt(Vector3 p, Look look)
    {
        float patch = 0.65f * Flesh.Noise(p + Vector3.one * look.Seed * 3.1f, 0.33f) + 0.35f * Flesh.Noise(p, 1.1f);
        return Flesh.Step(1.02f - 0.62f * look.Eaten, 1.1f - 0.62f * look.Eaten, patch + 0.25f * Flesh.Step(4.5f, 7.5f, Mathf.Abs(p.x)));
    }

    static float Hole(Vector3 p, Look look) => look.Cheek == 0f ? 9f : new Vector2((p.x - look.Cheek * 4.3f) / 1.5f, (p.y + 3.1f) / 1.25f).magnitude + 0.5f * (Flesh.Noise(p, 0.9f) - 0.5f);

    public static Sculpt Head(Look look)
    {
        Load();
        var at = points.Select((p, i) => p + moves[Jaw][i] * (1.1f * look.Open) + moves[Sneer][i] * look.Snarl + moves[Stretch][i] * look.Pull).ToList();
        var corners = new List<int>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int[] t = { triangles[i], triangles[i + 1], triangles[i + 2] };
            if (t[0] < Socket && t.All(k => points[k].z > 3f && Hole(at[k], look) < 1f)) continue;
            corners.AddRange(t);
        }
        Vector3[] smooth = NormalsOf(at, corners);
        for (int i = 0; i < Socket; i++) at[i] = Melted(at[i], smooth[i], look);
        int[] of = Enumerable.Range(0, at.Count).ToArray();
        Grow(at, corners, look);
        Vector3[] normals = NormalsOf(at, corners);

        var s = new Sculpt();
        for (int i = 0; i < at.Count; i++)
        {
            bool isFace = i < Socket || i >= of.Length;
            float eaten = isFace ? Mathf.Max(EatenAt(at[i], look), Flesh.Step(1.45f, 1.1f, Hole(at[i], look))) : 0f;
            s.Add(at[i], normals[i], isFace ? eaten > 0.5f ? Raw : Skin : i < Gums ? Inside : i < Teeth ? Gum : Tooth);
        }
        for (int i = 0; i < corners.Count; i += 3) s.Exactly(corners[i], corners[i + 1], corners[i + 2]);
        int k0 = 0;
        s.Shade(0, (p, n, c) => Tint(k0++, p, n, c, look, of.Length));
        if (look.HasEyes) foreach (float side in Sides)
        {
            Eyeball(s, side, look);
            Lid(s, side, true, look);
            Lid(s, side, false, look);
        }
        s.Move(0, V(0f, 0f, -Deep * Size), Quaternion.identity, Size);
        s.WithoutUnseen(Vector3.forward);
        Sculpt.Lighten(look.Fine, s);
        return s;
    }

    static readonly float[] Sides = { -1f, 1f };

    // Sunken between the bones, hanging loose where it lets go, and folded.
    static Vector3 Melted(Vector3 p, Vector3 n, Look look)
    {
        float cheek = Flesh.Bell(Mathf.Abs(p.x) - 4.7f, 1.6f) * Flesh.Bell(p.y + 1.6f, 2.4f), temple = Flesh.Bell(Mathf.Abs(p.x) - 5.9f, 1.3f) * Flesh.Bell(p.y - 5.4f, 2f);
        float eye = Flesh.Bell(new Vector2(Mathf.Abs(p.x) - Eye.x, 1.3f * (p.y - Eye.y)).magnitude - 2.2f, 0.9f), eaten = EatenAt(p, look);
        float streak = Flesh.Noise(V(p.x * 2.6f, p.y * 0.35f, look.Seed), 1f) - 0.5f, wrinkle = Mathf.Abs(Flesh.Noise(V(p.x * 0.5f, p.y * 1.9f, p.z * 0.6f + look.Seed), 1f) - 0.5f);
        float calm = Flesh.Step(0.9f, 1.9f, new Vector2(p.x / 2.6f, (p.y + 3.4f) / 1.1f).magnitude) * Flesh.Step(1f, 1.5f, new Vector2((Mathf.Abs(p.x) - Eye.x) / 1.3f, (p.y - Eye.y) / 0.8f).magnitude);
        p += n * (calm * (0.4f * streak - 0.28f * Flesh.Bell(wrinkle, 0.06f) + 0.16f * (Flesh.Noise(p, 2.7f) - 0.5f)) - 0.75f * cheek - 0.45f * temple - 0.35f * eye - 0.26f * eaten * calm);
        // Wax: the lower and the further aside, the further it ran.
        float run = Flesh.Step(1f, -9f, p.y) * Flesh.Step(2f, 7f, Mathf.Abs(p.x));
        return p + V(0f, -1.6f * run * (0.6f + streak), 0f);
    }

    // The skin goes on from its edge into the wall.
    static void Grow(List<Vector3> at, List<int> corners, Look look)
    {
        const int Rings = 7;
        var edges = new HashSet<(int, int)>();
        for (int i = 0; i < corners.Count; i += 3) if (corners[i] < Socket) for (int k = 0; k < 3; k++) edges.Add((corners[i + k], corners[i + (k + 1) % 3]));
        ILookup<int, int> next = edges.Where(e => !edges.Contains((e.Item2, e.Item1))).ToLookup(e => e.Item1, e => e.Item2);
        var outer = new HashSet<int>();
        var walk = new Stack<int>(new[] { next.Select(g => g.Key).OrderByDescending(i => points[i].y).First() });
        while (walk.Count > 0)
        {
            int i = walk.Pop();
            if (outer.Add(i)) foreach (int n in next[i]) walk.Push(n);
        }
        var rows = new Dictionary<int, int[]>();
        foreach (int i in outer)
        {
            Vector3 p = at[i], way = V(p.x, p.y, 0f).normalized;
            float angle = Mathf.Atan2(p.y, p.x), wide = 5.5f + 3.5f * Flesh.Noise(V(Mathf.Cos(angle) * 2.4f, Mathf.Sin(angle) * 2.4f, look.Seed), 1f);
            var row = rows[i] = new int[Rings + 1];
            row[0] = i;
            for (int r = 1; r <= Rings; r++)
            {
                float t = r / (float)Rings, cord = Mathf.Pow(Flesh.Noise(V(Mathf.Cos(angle) * 9f, Mathf.Sin(angle) * 9f, look.Seed + 0.4f * t), 1f), 2f);
                Vector3 q = V(p.x, p.y, 0f) + way * (wide * t);
                q.z = Mathf.Lerp(p.z, Deep - 3.4f, Mathf.Pow(t, 0.55f)) + 1.5f * (cord - 0.3f) * Mathf.Sin(t * Mathf.PI);
                row[r] = at.Count;
                at.Add(q);
            }
        }
        foreach (int from in outer) foreach (int to in next[from]) if (outer.Contains(to))
            for (int r = 0; r < Rings; r++) corners.AddRange(new[] { rows[to][r], rows[from][r], rows[from][r + 1], rows[to][r], rows[from][r + 1], rows[to][r + 1] });
    }

    static Color Tint(int i, Vector3 p, Vector3 n, Color c, Look look, int grown)
    {
        float rough = Flesh.Noise(p, 1.5f), fine = Flesh.Noise(p, 4.7f);
        if (i >= Socket && i < Gums) return Color.Lerp(c, Color.black, 0.92f * Flesh.Step(9f, 5f, p.z)) * (0.7f + 0.6f * rough);
        if (i >= Gums && i < Teeth) return Color.Lerp(c, Flesh.Of("#3a0c12"), 0.6f * Flesh.Step(0.5f, 0.7f, rough)) * (0.7f + 0.6f * fine) * Mathf.Lerp(0.25f, 1f, Flesh.Step(4f, 9f, p.z));
        if (i >= Teeth && i < grown) return Color.Lerp(c, Flesh.Of("#4a2508"), 0.75f * Flesh.Step(0.45f, 0.75f, rough)) * Mathf.Lerp(0.2f, 1f, Flesh.Step(4f, 9f, p.z));
        float hole = Hole(p, look), eaten = Mathf.Max(EatenAt(p, look), Flesh.Step(1.45f, 1.1f, hole)), eye = new Vector2((Mathf.Abs(p.x) - Eye.x) / 2.3f, (p.y - Eye.y) / 1.7f).magnitude;
        float lips = Flesh.Step(1.35f, 0.95f, new Vector2(p.x / 2.6f, (p.y + 3.4f + 2f * look.Open * Flesh.Step(-3f, -5f, p.y)) / (1.05f + 1.6f * look.Open)).magnitude) * Flesh.Step(8f, 10f, p.z);
        c = Color.Lerp(c, Flesh.Of("#5b6a4a"), 0.55f * Flesh.Step(0.45f, 0.75f, Flesh.Noise(p + V(9f, 2f, 4f), 0.42f)) * (1f - eaten));
        c = Color.Lerp(c, Flesh.Of("#5c3350"), 0.65f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p + V(1f, 8f, 3f), 0.6f)) * (1f - eaten));
        c = Color.Lerp(c, Flesh.Of("#4a1626"), 0.75f * Flesh.Step(1.35f, 0.6f, eye));
        c = Color.Lerp(c, Flesh.Of("#5e2a30"), 0.7f * lips);
        // A yellow edge where it dissolves, and what runs out of it.
        float run = 0f;
        for (int k = 1; k < 5; k++) run = Mathf.Max(run, EatenAt(p + V(0f, 0.7f * k, 0f), look) * (1f - 0.2f * k));
        c = Color.Lerp(c, Flesh.Of("#b39a54"), 0.6f * eaten * (1f - eaten) * 4f * Flesh.Step(0.3f, 0.6f, rough));
        c = Color.Lerp(c, Flesh.Of("#5a0d0c"), 0.8f * run * (1f - eaten) * Flesh.Step(0.4f, 0.6f, Flesh.Noise(V(p.x * 2.2f, p.y * 0.2f, 3f), 1f)));
        // At the wall he already is the wall.
        c = Color.Lerp(c, Flesh.Of("#7d232a"), 0.85f * Flesh.Step(7.5f, 1.5f, p.z));
        return c * (0.62f + 0.45f * rough + 0.3f * fine);
    }

    static void Eyeball(Sculpt s, float side, Look look)
    {
        int from = s.Count;
        AddBall(s, 22, 26);
        s.Move(from, V(side * Eye.x, Eye.y, Eye.z), Quaternion.Euler(-8f + 5f * look.Seed % 7f, side * 5f, 0f), 1f);
    }

    // The middle looks along +z.
    static void AddBall(Sculpt s, int rows, int columns)
    {
        int from = s.Count;
        s.Sheet(White, (r, c) =>
        {
            float down = r * r * 0.4f * Mathf.PI + r * 0.2f * Mathf.PI, around = c * 2f * Mathf.PI, bulge = Ball * (1f + 0.055f * Flesh.Step(0.5f, 0.3f, down));
            Vector3 n = V(Mathf.Sin(down) * Mathf.Cos(around), Mathf.Sin(down) * Mathf.Sin(around), Mathf.Cos(down));
            return (n * bulge, n);
        }, rows, columns);
        s.Shade(from, (p, n, c) =>
        {
            float away = Mathf.Acos(Mathf.Clamp(p.normalized.z, -1f, 1f)), around = Mathf.Atan2(p.y, p.x);
            if (away < 0.15f) return new Color(0.002f, 0.002f, 0.002f);
            Color iris = Color.Lerp(Flesh.Of("#6f7f78"), Flesh.Of("#2c3a38"), Flesh.Noise(V(Mathf.Cos(around) * 7f, Mathf.Sin(around) * 7f, away * 2f), 1.3f));
            c = Color.Lerp(c, Flesh.Of("#7e1a14"), 0.8f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(V(Mathf.Cos(around) * 6f, Mathf.Sin(around) * 6f, away * 1.2f), 1f)) * Flesh.Step(0.5f, 1.1f, away));
            return Color.Lerp(iris * Mathf.Lerp(1f, 0.25f, Flesh.Step(0.34f, 0.44f, away)), c, Flesh.Step(0.42f, 0.47f, away));
        });
    }

    // Shut they meet a little below the middle. Around the middle of the eye.
    static void AddLid(Sculpt s, bool isUpper)
    {
        int from = s.Count;
        s.Sheet(Skin, (r, c) =>
        {
            float edge = -13f - 7f * Mathf.Cos((c - 0.5f) * Mathf.PI), up = Mathf.Lerp(edge, isUpper ? 78f : -72f, r) * Mathf.Deg2Rad, aside = Mathf.Lerp(-88f, 88f, c) * Mathf.Deg2Rad;
            Vector3 n = V(Mathf.Sin(aside) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(aside) * Mathf.Cos(up));
            float crease = isUpper ? 0.05f * Flesh.Bell(r - 0.42f, 0.06f) + 0.03f * Flesh.Bell(r - 0.6f, 0.05f) : 0.03f * Flesh.Bell(r - 0.35f, 0.06f), rim = 0.05f * Flesh.Bell(r, 0.05f);
            return (n * (Ball * 1.075f + 0.05f + rim - crease), n);
        }, 12, 16);
        s.Shade(from, (p, n, c) => Color.Lerp(Color.Lerp(c, Flesh.Of("#6b2f3c"), 0.65f), Flesh.Of("#2a0a0c"), 0.8f * Flesh.Bell(Mathf.Atan2(p.y, p.z) * Mathf.Rad2Deg + 18f, 5f)) * (0.7f + 0.5f * Flesh.Noise(p, 3f)));
    }

    static void Lid(Sculpt s, float side, bool isUpper, Look look)
    {
        int from = s.Count;
        AddLid(s, isUpper);
        s.Move(from, V(side * Eye.x, Eye.y, Eye.z), LidTurn(side), 1f);
    }

    public static Quaternion LidTurn(float side) => Quaternion.Euler(0f, side * 7f, side * -4f);

    // For the one who opens his eyes: the same, each around its own joint and as large as in his face.
    public static Vector3 EyeAt(float side) => V(side * Eye.x, Eye.y, Eye.z - Deep) * Size;

    public static Sculpt LooseBall()
    {
        var s = new Sculpt();
        AddBall(s, 26, 34);
        s.Move(0, Vector3.zero, Quaternion.identity, Size);
        return s;
    }

    public static Sculpt LooseLid(bool isUpper)
    {
        var s = new Sculpt();
        AddLid(s, isUpper);
        s.Move(0, Vector3.zero, Quaternion.identity, Size);
        return s;
    }

    // One of his teeth, 0 to 31: the root in the origin, the end along +y, one high.
    public static Sculpt OneTooth(int number, Color tint)
    {
        Load();
        int[] root = Enumerable.Range(0, points.Length).ToArray();
        int Top(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
        var own = triangles.Select((c, i) => (c, i)).GroupBy(e => e.i / 3, e => e.c).Select(g => g.ToArray()).Where(t => t[0] >= Teeth).ToArray();
        foreach (int[] t in own) (root[Top(t[0])], root[Top(t[1])]) = (Top(t[1]), Top(t[2]));
        int[] all = Enumerable.Range(Teeth, points.Length - Teeth).GroupBy(Top).ElementAt(number).ToArray();
        float high = all.Max(i => points[i].y), low = all.Min(i => points[i].y);
        Vector3 middle = all.Aggregate(Vector3.zero, (sum, i) => sum + points[i]) / all.Length;
        bool isUpper = number < 16;
        Quaternion turn = isUpper ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
        var place = all.Select((i, n) => (i, n)).ToDictionary(e => e.i, e => e.n);
        var corners = own.Where(t => place.ContainsKey(t[0])).SelectMany(t => t.Select(i => place[i])).ToList();
        var at = all.Select(i => turn * (points[i] - V(middle.x, isUpper ? high : low, middle.z)) / (high - low)).ToList();
        Vector3[] normals = NormalsOf(at, corners);
        var s = new Sculpt();
        for (int i = 0; i < at.Count; i++) s.Add(at[i], normals[i], Tooth);
        for (int i = 0; i < corners.Count; i += 3) s.Exactly(corners[i], corners[i + 1], corners[i + 2]);
        s.Shade(0, (p, n, c) => Color.Lerp(Color.Lerp(tint, Flesh.Of("#a8803c"), Flesh.Noise(p + Vector3.one * number, 3f)), Flesh.Of("#2a1206"), 0.9f * Flesh.Step(0.6f, 0.15f, p.y + 0.3f * (Flesh.Noise(p, 5f) - 0.5f))));
        return s;
    }
}
