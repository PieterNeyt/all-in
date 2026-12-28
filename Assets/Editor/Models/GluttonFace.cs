using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static LootModels;

// The living part of the Glutton: lips, throat, gums, tongue and teeth in one skin, with the shapes of its mouth. From ICT-FaceKit (MIT, see Face/ICT-FaceKit LICENSE.txt), made old, sick and as high as a door.
public class GluttonFace
{
    const float Size = 0.11f;
    const string Source = "Assets/Editor/Models/Face/ICT face.bytes";
    // Where the parts begin in the file.
    const int Socket = 6706, Gums = 8752, Teeth = 11729;
    // Of the teeth, counted from his upper left to his lower right.
    const int Gone = 4, HalfUpper = 7, HalfLower = 21, FirstLower = 16;
    static readonly Vector3 Off = V(0f, 1.72f, 0.16f - 6.3f * Size);

    static readonly Paint
        Skin = Paint.Of("#a88a80", 0.5f).With(Pattern.Skin, "#99685f", 5f), Lip = Paint.Of("#8a4a48", 0.72f).With(Pattern.Skin, "#6b3032", 4f),
        Raw = Paint.Of("#8e1d1c", 0.9f).With(Pattern.Skin, "#4a0a0c", 5f),
        Thread = Paint.Of("#1d0a0a", 0.75f),
        Inside = Paint.Of("#7d2832", 0.92f).With(Pattern.Meat, "#2c070e", 1f), Gum = Paint.Of("#a04a4c", 0.92f).With(Pattern.Meat, "#4a1218", 1f), Tooth = Paint.Of("#c39a4c", 0.86f).With(Pattern.Enamel, "#5a3410", 1f);

    class OneTooth { public int Number; public int[] Points; public float Root, Tip; }

    readonly List<Vector3> points;
    readonly List<List<Vector3>> moves;
    Vector3[] rough, normals;
    int threadsFrom = int.MaxValue;
    readonly Dictionary<int, OneTooth> toothOf = new Dictionary<int, OneTooth>();
    readonly OneTooth[] teeth;
    readonly int faceEnd;
    readonly float mouthY;
    List<int> triangles = new List<int>();

    public GluttonFace()
    {
        using var file = new BinaryReader(File.OpenRead(Source));
        int count = file.ReadInt32(), corners = file.ReadInt32(), shapes = file.ReadInt32();
        List<Vector3> Read(Vector3 off) => Enumerable.Range(0, count).Select(_ => V(file.ReadSingle(), file.ReadSingle(), file.ReadSingle()) * Size + off).ToList();
        points = Read(Off);
        moves = Enumerable.Range(0, shapes).Select(_ => Read(Vector3.zero)).ToList();
        // Further open than a man can.
        for (int i = 0; i < count; i++) moves[(int)GluttonMouth.Shape.Jaw][i] *= 1.15f;
        for (int i = 0; i < corners; i++) triangles.Add(file.ReadInt32());
        teeth = Dentist(Islands(count));
        mouthY = teeth.Average(t => t.Tip);
        // His whole head leans back and comes out of the wall.
        Vector3 neck = V(0f, 1.9f, -0.35f);
        moves.Add(points.Select(p => neck + Quaternion.Euler(-8f, 0f, 0f) * (p - neck) + V(0f, 0f, 0.05f) - p).ToList());
        moves.Add(Gape());
        // No eyes and no crown: those stay in the wall.
        Keep(t => t[0] >= Socket ? !toothOf.TryGetValue(t[0], out OneTooth tooth) || tooth.Number != Gone : t.All(i => Under(points[i]) > 0.06f));
        faceEnd = Finer();
        Grow();
        // Lumps, folds and swollen veins, which a scan of a young face does not have.
        rough = points.ToArray();
        normals = Normals(points);
        foreach (int i in triangles.Distinct()) if (IsFace(i)) rough[i] += normals[i] * (0.01f * (Flesh.Noise(points[i], 13f) - 0.5f) + 0.006f * (Flesh.Noise(points[i], 37f) - 0.5f) + 0.007f * Vein(points[i]) + Worn(points[i]));
        normals = Normals(rough);
        Sew();
    }

    // On top of a jaw that is all the way down: his chin sinks into the floor and his cheeks give, until somebody can walk in between his teeth.
    List<Vector3> Gape()
    {
        const float drop = 0.78f, wider = 0.75f;
        List<Vector3> jaw = moves[(int)GluttonMouth.Shape.Jaw];
        float most = jaw.Max(m => -m.y);
        return points.Select((p, i) =>
        {
            float hangs = Mathf.Clamp01(-jaw[i].y / most), x = p.x / 0.62f, y = (p.y - mouthY) / 0.75f, near = Flesh.Step(1f, 0.35f, Mathf.Sqrt(x * x + y * y));
            return V(p.x * wider * Mathf.Max(near, hangs), -drop * hangs, 0f);
        }).ToList();
    }

    IEnumerable<int[]> Triples()
    {
        for (int i = 0; i < triangles.Count; i += 3) yield return new[] { triangles[i], triangles[i + 1], triangles[i + 2] };
    }

    void Keep(System.Func<int[], bool> isKept) => triangles = Triples().Where(isKept).SelectMany(t => t).ToList();

    // How far below the place where his forehead goes into the wall.
    static float Under(Vector3 p) => 2.68f - 0.7f * p.x * p.x - p.y;

    int[] Islands(int count)
    {
        int[] of = Enumerable.Range(0, count).ToArray();
        int Top(int i)
        {
            while (of[i] != i) i = of[i] = of[of[i]];
            return i;
        }
        foreach (int[] t in Triples())
        {
            of[Top(t[0])] = Top(t[1]);
            of[Top(t[1])] = Top(t[2]);
        }
        return Enumerable.Range(0, count).Select(Top).ToArray();
    }

    // Bad teeth: crooked and worn, one gone and two broken off.
    OneTooth[] Dentist(int[] island)
    {
        OneTooth[] all = Enumerable.Range(Teeth, points.Count - Teeth).GroupBy(i => island[i]).Select((g, n) => new OneTooth { Number = n, Points = g.ToArray() }).ToArray();
        foreach (OneTooth tooth in all)
        {
            bool isUpper = tooth.Number < FirstLower;
            Vector3 middle = tooth.Points.Aggregate(Vector3.zero, (sum, i) => sum + points[i]) / tooth.Points.Length;
            float high = tooth.Points.Max(i => points[i].y), low = tooth.Points.Min(i => points[i].y), length = high - low, own = Own(tooth.Number, 1), left = tooth.Number == HalfUpper ? 0.62f : tooth.Number == HalfLower ? 0.7f : 9f;
            tooth.Root = isUpper ? high : low;
            Quaternion crooked = Quaternion.Euler(12f * (Own(tooth.Number, 2) - 0.5f), 26f * (Own(tooth.Number, 3) - 0.5f), 17f * (Own(tooth.Number, 4) - 0.5f));
            Vector3 aside = V(0.014f * (Own(tooth.Number, 5) - 0.5f), 0f, -0.012f - 0.012f * Own(tooth.Number, 6)), gum = V(middle.x, tooth.Root, middle.z);
            foreach (int i in tooth.Points)
            {
                Vector3 p = points[i];
                // Slanting and splintered where it broke.
                float most = left + 0.22f * (Flesh.Noise(p, 38f) - 0.5f) + 1.6f * (p.x - middle.x);
                if (Mathf.Abs(p.y - tooth.Root) / length > most) p.y = tooth.Root + (isUpper ? -1f : 1f) * most * length;
                points[i] = V(0.89f * gum.x, gum.y, gum.z) + crooked * V(p.x - gum.x, (p.y - gum.y) * Mathf.Lerp(0.9f, 1.13f, own), p.z - gum.z) + aside;
                toothOf[i] = tooth;
            }
            tooth.Tip = isUpper ? tooth.Points.Min(i => points[i].y) : tooth.Points.Max(i => points[i].y);
        }
        return all;
    }

    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 5.5f), 1f);

    // Every triangle of the face becomes four, bent along with its corners. Gives how many points there were before.
    int Finer()
    {
        int old = points.Count;
        Vector3[] normals = Normals(points);
        var middle = new Dictionary<(int, int), int>();
        int Half(int a, int b)
        {
            var key = (Mathf.Min(a, b), Mathf.Max(a, b));
            if (middle.TryGetValue(key, out int at)) return at;
            Vector3 way = points[b] - points[a];
            points.Add((points[a] + points[b]) * 0.5f + (normals[a] * Vector3.Dot(normals[a], way) - normals[b] * Vector3.Dot(normals[b], way)) * 0.125f);
            foreach (List<Vector3> move in moves) move.Add((move[a] + move[b]) * 0.5f);
            return middle[key] = points.Count - 1;
        }
        var finer = new List<int>();
        foreach (int[] t in Triples())
        {
            if (t[0] >= Socket)
            {
                finer.AddRange(t);
                continue;
            }
            int a = Half(t[0], t[1]), b = Half(t[1], t[2]), c = Half(t[2], t[0]);
            finer.AddRange(new[] { t[0], a, c, a, t[1], b, c, b, t[2], a, b, c });
        }
        triangles = finer;
        return old;
    }

    // His skin goes on from its edge to the stones of the hole: in rolls, stretched, and still where the wall is.
    void Grow()
    {
        const int Rings = 11;
        var edges = new HashSet<(int, int)>();
        foreach (int[] t in Triples()) if (IsFace(t[0])) for (int k = 0; k < 3; k++) edges.Add((t[k], t[(k + 1) % 3]));
        (int from, int to)[] open = edges.Where(e => !edges.Contains((e.Item2, e.Item1))).ToArray();
        // Not the edge of his mouth or his nostrils: only the one that comes furthest out.
        ILookup<int, int> next = open.ToLookup(e => e.from, e => e.to);
        var outer = new HashSet<int>();
        var walk = new Stack<int>(new[] { open.OrderByDescending(e => points[e.from].x).First().from });
        while (walk.Count > 0)
        {
            int i = walk.Pop();
            if (outer.Add(i)) foreach (int n in next[i]) walk.Push(n);
        }
        var rows = new Dictionary<int, int[]>();
        foreach (int i in outer)
        {
            Vector3 p = points[i];
            float angle = Mathf.Atan2((p.y - 1.45f) / 1.15f, p.x / 0.76f), up = Mathf.Sin(angle), fat = Flesh.Step(0.35f, -0.5f, up);
            Vector3 end = V(Mathf.Cos(angle) * 0.86f, 1.45f + up * (up > 0f ? 1.66f : 1.2f), -0.03f);
            rows[i] = new int[Rings + 1];
            rows[i][0] = i;
            for (int r = 1; r <= Rings; r++)
            {
                float t = r / (float)Rings;
                Vector3 at = Vector3.Lerp(p, end, t);
                at.z = Mathf.Lerp(p.z, end.z, Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.7f));
                float roll = Mathf.Abs(Mathf.Sin((2.5f * t + 0.5f * Flesh.Noise(p, 3f)) * Mathf.PI));
                points.Add(at + V(Mathf.Cos(angle) * 0.4f, up * 0.4f, 1f) * ((0.07f * (Flesh.Noise(at, 7f) - 0.5f) + fat * (0.11f * roll - 0.02f)) * Mathf.Sin(t * Mathf.PI)));
                foreach (List<Vector3> move in moves) move.Add(move[i] * ((1f - t) * (1f - t)));
                rows[i][r] = points.Count - 1;
            }
        }
        foreach ((int from, int to) in open)
        {
            if (!outer.Contains(from) || !outer.Contains(to)) continue;
            for (int r = 0; r < Rings; r++) triangles.AddRange(new[] { rows[to][r], rows[from][r], rows[from][r + 1], rows[to][r], rows[from][r + 1], rows[to][r + 1] });
        }
        foreach (float side in new[] { -1f, 1f }) Shut(open.Where(e => !outer.Contains(e.from) && points[e.from].y > 1.95f && points[e.from].x * side > 0f).ToArray());
    }

    // Flesh where an eye was, sunken in.
    void Shut((int from, int to)[] edge)
    {
        const int Rings = 4;
        int[] rim = edge.Select(e => e.from).Distinct().ToArray();
        int Add(Vector3 at, System.Func<List<Vector3>, Vector3> how)
        {
            points.Add(at);
            foreach (List<Vector3> move in moves) move.Add(how(move));
            return points.Count - 1;
        }
        Vector3 Mean(List<Vector3> of) => rim.Aggregate(Vector3.zero, (sum, i) => sum + of[i]) / rim.Length;
        Vector3 middle = Mean(points) + V(0f, 0f, -0.02f);
        int center = Add(middle, Mean);
        var rows = rim.ToDictionary(i => i, i => Enumerable.Range(0, Rings).Select(r => r == 0 ? i : Add(Vector3.Lerp(points[i], middle, r / (float)Rings), move => Vector3.Lerp(move[i], move[center], r / (float)Rings))).ToArray());
        foreach ((int from, int to) in edge)
        {
            for (int r = 0; r < Rings - 1; r++) triangles.AddRange(new[] { rows[to][r], rows[from][r], rows[from][r + 1], rows[to][r], rows[from][r + 1], rows[to][r + 1] });
            triangles.AddRange(new[] { rows[to][Rings - 1], rows[from][Rings - 1], center });
        }
    }

    Vector3[] Normals(IReadOnlyList<Vector3> at)
    {
        var sum = new Vector3[at.Count];
        for (int i = 0; i < triangles.Count; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Vector3 n = Vector3.Cross(at[b] - at[a], at[c] - at[a]) * 1e6f;
            (sum[a], sum[b], sum[c]) = (sum[a] + n, sum[b] + n, sum[c] + n);
        }
        return sum.Select(n => n.normalized).ToArray();
    }

    // Worth is how fine he stays, see Sculpt.Lighten.
    public Mesh ToMesh(string name, float worth)
    {
        // Only the points that a triangle still uses.
        int[] used = triangles.Distinct().OrderBy(i => i).ToArray();
        var to = new Dictionary<int, int>();
        foreach (int i in used) to[i] = to.Count;
        var s = new Sculpt();
        foreach (int i in used) s.Add(rough[i], normals[i], i >= threadsFrom ? Thread : IsFace(i) ? Open(points[i]) > 0.5f ? Raw : RedOf(points[i]) > 0.5f ? Lip : Skin : i < Gums ? Inside : i < Teeth ? Gum : Tooth);
        int next = 0;
        s.Shade(0, (p, n, now) => Tint(used[next++], p, n, now));
        foreach (int[] t in Triples()) s.Exactly(to[t[0]], to[t[1]], to[t[2]]);
        Vector3[] still = s.Points.ToArray();
        var poses = new List<Sculpt>();
        for (int m = 0; m < moves.Count; m++)
        {
            Vector3[] moved = rough.Select((p, i) => p + moves[m][i]).ToArray(), turned = Normals(moved);
            var pose = new Sculpt();
            foreach (int i in used) pose.Add(moved[i], turned[i], Skin);
            poses.Add(pose);
        }
        // As far open as he goes, with everything at once.
        Vector3[] widest = used.Select(i => rough[i] + new[] { GluttonMouth.Shape.Jaw, GluttonMouth.Shape.Upper, GluttonMouth.Shape.Lower, GluttonMouth.Shape.Sneer, GluttonMouth.Shape.Rear }.Aggregate(Vector3.zero, (sum, shape) => sum + moves[(int)shape][i])).ToArray();
        Vector3[] way = widest.Select((p, k) => p + moves[(int)GluttonMouth.Shape.Gape][used[k]]).ToArray();
        s.WithoutUnseen(Vector3.forward, poses.Select(p => p.Points.ToArray()).Append(still).Append(widest).Append(way).ToArray());
        Sculpt.Lighten(worth, poses.Prepend(s).ToArray());
        Mesh mesh = s.ToMesh(name);
        for (int m = 0; m < moves.Count; m++)
            mesh.AddBlendShapeFrame($"{(GluttonMouth.Shape)m}", 100f, poses[m].Points.Select((p, i) => p - s.Points[i]).ToArray(), poses[m].Normals.Select((n, i) => n - s.Normals[i]).ToArray(), null);
        Slim.Levels(mesh, worth, poses.Select(p => p.Points.ToArray()).ToArray());
        return mesh;
    }

    bool IsFace(int i) => i < Socket || i >= faceEnd && i < threadsFrom;

    float RedOf(Vector3 p)
    {
        float x = p.x / 0.3f, y = (p.y - mouthY) / 0.105f;
        return Flesh.Step(1.25f, 0.85f, Mathf.Sqrt(x * x + y * y) + 0.15f * (Flesh.Noise(p, 20f) - 0.5f));
    }

    // Torn open, from one place to another and how wide. The first two go on from the corners of his mouth.
    static readonly (Vector2 from, Vector2 to, float wide)[] wounds =
    {
        (new Vector2(0.27f, 1.36f), new Vector2(0.52f, 1.6f), 0.034f), (new Vector2(-0.27f, 1.36f), new Vector2(-0.47f, 1.49f), 0.028f),
        // Where his eyes were: hacked out, more than once.
        (new Vector2(0.17f, 2.07f), new Vector2(0.56f, 2.12f), 0.062f), (new Vector2(-0.16f, 2.08f), new Vector2(-0.56f, 2.1f), 0.068f),
        (new Vector2(0.54f, 2.18f), new Vector2(0.16f, 2.02f), 0.018f), (new Vector2(-0.12f, 2.03f), new Vector2(-0.6f, 2.15f), 0.02f), (new Vector2(0.28f, 2.22f), new Vector2(0.44f, 1.93f), 0.018f), (new Vector2(-0.42f, 2.22f), new Vector2(-0.31f, 1.92f), 0.02f),
        (new Vector2(-0.32f, 1.7f), new Vector2(-0.52f, 1.52f), 0.026f),
        (new Vector2(0.1f, 1.98f), new Vector2(-0.09f, 1.87f), 0.018f), (new Vector2(0.16f, 1.12f), new Vector2(0.3f, 0.86f), 0.03f), (new Vector2(-0.22f, 0.98f), new Vector2(-0.12f, 0.92f), 0.045f), (new Vector2(0.44f, 1.62f), new Vector2(0.47f, 1.59f), 0.035f),
    };

    // How far from the middle of the nearest wound, as a part of its width there.
    static float FromWound(Vector3 p)
    {
        float nearest = 9f;
        Vector2 at = new Vector2(p.x, p.y) + 0.03f * new Vector2(Flesh.Noise(p, 17f) - 0.5f, Flesh.Noise(p + Vector3.one, 17f) - 0.5f);
        foreach (var (from, to, wide) in wounds)
        {
            Vector2 way = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(at - from, way) / way.sqrMagnitude);
            nearest = Mathf.Min(nearest, (at - from - way * t).magnitude / (wide * (1f - 0.6f * t)));
        }
        return nearest;
    }

    // 1 where an eye should be.
    static float Eye(Vector3 p)
    {
        float x = (Mathf.Abs(p.x) - 0.35f) / 0.19f, y = (p.y - 2.09f) / 0.11f;
        return Mathf.Exp(-x * x - y * y);
    }

    // Thread, pulled criss-cross through what is left of his eyes. It lies on the skin and goes along with it.
    void Sew()
    {
        const int pieces = 10, around = 3;
        int[] near = triangles.Distinct().Where(i => IsFace(i) && Eye(points[i]) > 0.002f && normals[i].z > 0f).ToArray();
        var at = new List<Vector3>();
        threadsFrom = points.Count;
        foreach (float side in new[] { -1f, 1f }) for (int n = 0; n < 13; n++)
        {
            int seed = n + (side > 0f ? 40 : 0);
            // Most go across, a few run along the slit, and every third has a loose end.
            bool isAlong = n >= 9, isLoose = n % 3 == 0;
            float x = Mathf.Lerp(0.18f, 0.53f, (n + 0.7f * Own(seed, 21)) / 9f), middle = 2.09f, up = 0.06f + 0.09f * Own(seed, 22), down = 0.06f + 0.12f * Own(seed, 23), slant = 0.24f * (Own(seed, 24) - 0.5f);
            Vector2 from = isAlong ? new Vector2(0.13f + 0.05f * Own(seed, 25), 2.07f + 0.09f * (Own(seed, 26) - 0.5f)) : new Vector2(x - slant, middle + up), to = isAlong ? new Vector2(0.52f + 0.06f * Own(seed, 27), 2.1f + 0.09f * (Own(seed, 28) - 0.5f)) : new Vector2(x + slant, middle - down);
            var path = new Vector3[pieces + 1];
            var pulls = new Vector3[pieces + 1][];
            for (int k = 0; k <= pieces; k++)
            {
                float t = k / (float)pieces, end = isLoose ? Mathf.Max(0f, t - 0.6f) : 0f;
                Vector2 on = Vector2.Lerp(from, to, t) + 0.05f * new Vector2(Flesh.Noise(V(t * 3f, seed, 0f), 1f) - 0.5f, Flesh.Noise(V(t * 3f, seed, 7f), 1f) - 0.5f);
                on.x *= side;
                (float far, int i)[] three = near.Select(i => ((new Vector2(points[i].x, points[i].y) - on).sqrMagnitude + 1e-6f, i)).OrderBy(e => e.Item1).Take(3).ToArray();
                float all = three.Sum(e => 1f / e.far);
                Vector3 Mean(System.Func<int, Vector3> of) => three.Aggregate(Vector3.zero, (sum, e) => sum + of(e.i) / (e.far * all));
                // In the skin at its ends, tight over the slit, and hanging where it is loose.
                Vector3 skin = Mean(i => rough[i]), outward = Mean(i => normals[i]).normalized;
                float high = (k == 0 || k == pieces && !isLoose ? -0.006f : 0.006f) + 0.028f * Open(V(on.x, on.y, skin.z));
                path[k] = skin + outward * high + V(0.05f * side * end * (Own(seed, 29) - 0.5f), -0.1f * end * end, 0.16f * end);
                pulls[k] = moves.Select(m => Mean(i => m[i])).ToArray();
            }
            int first = points.Count;
            float thick = Mathf.Lerp(0.004f, 0.0075f, Own(seed, 30));
            for (int k = 0; k <= pieces; k++)
            {
                Vector3 way = (path[Mathf.Min(k + 1, pieces)] - path[Mathf.Max(k - 1, 0)]).normalized, a = Vector3.Cross(way, Vector3.forward).normalized, b = Vector3.Cross(way, a);
                for (int c = 0; c < around; c++)
                {
                    float angle = c * 2f * Mathf.PI / around;
                    Vector3 p = path[k] + (a * Mathf.Cos(angle) + b * Mathf.Sin(angle)) * thick;
                    points.Add(p);
                    at.Add(p);
                    for (int m = 0; m < moves.Count; m++) moves[m].Add(pulls[k][m]);
                    if (k == pieces) continue;
                    int here = first + k * around + c, next = first + k * around + (c + 1) % around;
                    triangles.AddRange(new[] { here, next, here + around, next, next + around, here + around });
                }
            }
        }
        rough = rough.Concat(at).ToArray();
        normals = Normals(rough);
        // Drawn the wrong way around: then all of them are.
        Vector3 inside = Enumerable.Range(threadsFrom, around).Aggregate(Vector3.zero, (sum, i) => sum + rough[i]) / around;
        if (Vector3.Dot(normals[threadsFrom], rough[threadsFrom] - inside) > 0f) return;
        int begin = triangles.FindIndex(i => i >= threadsFrom);
        for (int i = begin; i < triangles.Count; i += 3) (triangles[i], triangles[i + 1]) = (triangles[i + 1], triangles[i]);
        normals = Normals(rough);
    }

    static float Open(Vector3 p) => 1f - Flesh.Step(0.7f, 1.05f, FromWound(p));

    // Wounds with a swollen edge, not deep at his teeth, hollow cheeks and folds from the nose down.
    static float Worn(Vector3 p)
    {
        float far = FromWound(p), x = Mathf.Abs(p.x) - 0.4f, y = p.y - 1.42f;
        return -0.035f * Eye(p) - 0.03f * Open(p) * Mathf.Max(Flesh.Step(0.3f, 0.42f, Mathf.Abs(p.x)), Flesh.Step(0.22f, 0.34f, Mathf.Abs(p.y - 1.4f))) + 0.014f * Flesh.Bell(far - 1.35f, 0.4f) - 0.075f * Mathf.Exp(-x * x / 0.012f - y * y / 0.05f) - 0.012f * Flesh.Bell(Flesh.Noise(V(p.x * 1.6f, p.y * 0.7f, 3f), 11f) - 0.5f, 0.05f);
    }

    static float Vein(Vector3 p)
    {
        Vector3 q = p + 0.05f * V(Flesh.Noise(p, 9f), Flesh.Noise(p + Vector3.one, 9f), 0f);
        float edge = Flesh.Step(0.25f, 0.6f, Mathf.Sqrt(p.x * p.x + 0.7f * (p.y - 1.45f) * (p.y - 1.45f)));
        return Flesh.Bell(Flesh.Noise(q, 4.3f) - 0.5f, 0.035f) * edge;
    }

    Color Tint(int i, Vector3 p, Vector3 n, Color now)
    {
        float rough = Flesh.Noise(p, 16f);
        if (i >= threadsFrom) return now * (0.5f + rough);
        if (IsFace(i)) return SkinTint(p, now) * (0.82f + 0.32f * rough);
        if (i < Gums) return Color.Lerp(now, Color.black, 0.9f * Flesh.Step(0.25f, -0.15f, p.z)) * (0.8f + 0.4f * rough);
        if (i < Teeth)
        {
            now = Color.Lerp(now, Flesh.Of("#b59d5a"), 0.5f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p, 19f)) * Mathf.Max(0f, n.y));
            return Color.Lerp(now, Flesh.Of("#4a0d16"), 0.6f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p + Vector3.one, 11f))) * (0.8f + 0.4f * rough);
        }
        OneTooth tooth = toothOf[i];
        float along = Mathf.InverseLerp(tooth.Root, tooth.Tip, p.y), own = Own(tooth.Number, 7);
        now = Color.Lerp(Flesh.Of("#d3b065"), Flesh.Of("#a8742a"), own);
        // Brown along the gum, and spots.
        now = Color.Lerp(now, Flesh.Of("#5d3410"), 0.85f * Flesh.Step(0.62f, 0.3f, along + 0.35f * (Flesh.Noise(p, 45f) - 0.5f)));
        now = Color.Lerp(now, Flesh.Of("#4a2508"), 0.8f * Flesh.Step(0.6f, 0.76f, Flesh.Noise(p + V(own * 9f, 0f, 0f), 32f)));
        return Color.Lerp(now, Flesh.Of("#e2cd92"), 0.4f * Flesh.Step(0.85f, 1f, along));
    }

    Color SkinTint(Vector3 p, Color now)
    {
        float red = RedOf(p), edge = Flesh.Step(0.5f, 0.78f, Mathf.Sqrt(p.x * p.x + 0.55f * (p.y - 1.35f) * (p.y - 1.35f))), down = Under(p);
        now = Color.Lerp(now, Flesh.Of("#7b4a6b"), 0.6f * Flesh.Step(0.48f, 0.72f, Flesh.Noise(p + V(2f, 7f, 1f), 4f)) * (1f - red));
        now = Color.Lerp(now, Flesh.Of("#8f8a4a"), 0.45f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p + V(9f, 3f, 4f), 5f)) * (1f - red));
        now = Color.Lerp(now, Flesh.Of("#7a6b70"), 0.75f * edge);
        now = Color.Lerp(now, Flesh.Of("#4b1a3c"), 0.8f * Vein(p));
        // Cracked lips, and blood that ran out of the wall over his cheeks.
        now = Color.Lerp(now, Flesh.Of("#3c0a10"), 0.7f * red * Flesh.Step(0.6f, 0.75f, Flesh.Noise(V(p.x * 5f, p.y, p.z), 13f)));
        float tears = Flesh.Step(0.55f, 0.75f, Flesh.Noise(V(p.x, p.y * 0.07f, 2f), 14f)) * (1f - Flesh.Step(0.1f, 0.75f, down)) * Flesh.Step(0.1f, 0.2f, Mathf.Abs(p.x));
        now = Color.Lerp(now, Flesh.Of("#4a1226"), 0.7f * Mathf.Min(1f, 1.3f * Eye(p)));
        // Inflamed around a wound, raw and wet in it, black in the middle, and it runs down.
        float far = FromWound(p), runs = 0f;
        for (int k = 1; k < 6; k++) runs = Mathf.Max(runs, Open(p + V(0f, 0.045f * k, 0f)) * (1f - 0.16f * k));
        now = Color.Lerp(now, Flesh.Of("#8c2f2c"), 0.75f * (1f - Flesh.Step(1f, 2.8f, far)));
        now = Color.Lerp(now, Flesh.Of("#b8a65a"), 0.7f * Flesh.Bell(far - 1.2f, 0.18f) * Flesh.Step(0.45f, 0.65f, Flesh.Noise(p, 23f)));
        now = Color.Lerp(now, Flesh.Of("#4e0608"), 0.85f * runs * Flesh.Step(0.42f, 0.6f, Flesh.Noise(V(p.x, p.y * 0.1f, 4f), 26f)));
        now = Color.Lerp(now, Color.Lerp(Flesh.Of("#2a0306"), Flesh.Of("#8e1d1c"), Flesh.Step(0.1f, 0.8f, far)), Open(p));
        now = Color.Lerp(now, Flesh.Of("#560608"), 0.9f * tears);
        // Dirt from the wall, and at his edge he is half stone himself.
        now = Color.Lerp(now, Flesh.Of("#2b2018"), 0.55f * Flesh.Step(0.5f, 0.72f, Flesh.Noise(V(p.x, p.y * 0.4f, p.z), 6f)));
        float stone = Flesh.Step(0.66f, 0.92f, Glutton.Out(p) + 0.3f * (Flesh.Noise(p, 5f) - 0.5f));
        return Color.Lerp(now, Glutton.Rock(p, Vector3.forward, Glutton.Stone.Color), stone);
    }

    // A place that goes along with every shape of the mouth.
    GluttonMouth.Place At(int i) => new GluttonMouth.Place { At = rough[i] + normals[i] * (IsFace(i) ? 0.004f : 0f), Moves = moves.Select(m => m[i]).ToArray() };

    // Threads of slime, each from the edge of an upper tooth to a lower one.
    public GluttonMouth.Place[] Ends(int threads)
    {
        int[] Tips(bool isUpper) => teeth.Where(t => t.Number < FirstLower == isUpper && t.Number != Gone).Select(t => t.Points.OrderBy(i => Mathf.Abs(points[i].y - t.Tip)).First()).OrderBy(i => points[i].x).ToArray();
        int[] up = Tips(true), low = Tips(false);
        return Enumerable.Range(0, threads).SelectMany(i =>
        {
            float t = Mathf.Lerp(0.12f, 0.88f, (i + 0.8f * Own(i, 8)) / threads);
            return new[] { At(up[(int)(t * up.Length)]), At(low[Mathf.Clamp((int)(t * low.Length) + i % 3 - 1, 0, low.Length - 1)]) };
        }).ToArray();
    }

    static readonly float[] lipAt = { -0.14f, 0.015f, 0.085f };

    // From his lower lip over the skin to under his chin.
    public GluttonMouth.Place[] Runs() => Enumerable.Range(0, lipAt.Length).SelectMany(d => Enumerable.Range(0, GluttonSlime.Skin).Select(k =>
    {
        float t = k / (GluttonSlime.Skin - 1f), x = lipAt[d] * (1f - 0.35f * t) + 0.02f * (Flesh.Noise(V(t * 3f, d, 0f), 1f) - 0.5f), y = Mathf.Lerp(mouthY - 0.035f, 0.8f, t);
        return At(triangles.Distinct().Where(IsFace).OrderBy(i => Mathf.Abs(points[i].x - x) + Mathf.Abs(points[i].y - y) - 0.5f * points[i].z).First());
    })).ToArray();
}
