using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The face of the man in the tree, from ICT-FaceKit (MIT, see Face/ICT-FaceKit LICENSE.txt), starved and half overgrown. It can become the face of each of the friends.
// In metres of a man, +z out of his face; his neck comes in at Neck.
public class WoodsTrunkFace
{
    // Shapes of the mesh, in this order: WoodsTrunk moves them. After these comes the face of every friend.
    public static readonly string[] Shapes = { "Jaw", "Stretch", "Upper", "Sneer", "Press", "Shut", "Plead" };
    public static readonly Vector3 Neck = V(0f, -0.1f, 0.015f);
    const string Source = "Assets/Editor/Models/Face/ICT face.bytes";
    // Where the parts begin in the file, and which of its shapes are used.
    const int Socket = 6706, Gums = 8752, Teeth = 11729;
    static readonly int[] used = { 0, 2, 3, 5, 8 };
    public const float Ball = 0.0126f;
    // How much of a friend of the game goes in a man, whose eyes and mouth are closer to each other.
    const float Friend = 0.7f;

    readonly Vector3[] rest;
    readonly Vector3[][] moves;
    readonly int[] triangles;
    readonly int[][] beside;
    public readonly Vector3[] Eyes = new Vector3[2];

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public WoodsTrunkFace()
    {
        using var file = new BinaryReader(File.OpenRead(Source));
        int count = file.ReadInt32(), corners = file.ReadInt32(), shapes = file.ReadInt32();
        Vector3[] Read() => Enumerable.Range(0, count).Select(_ => V(file.ReadSingle(), file.ReadSingle(), file.ReadSingle()) * 0.01f).ToArray();
        rest = Read();
        Vector3[][] all = Enumerable.Range(0, shapes).Select(_ => Read()).ToArray();
        triangles = Enumerable.Range(0, corners).Select(_ => file.ReadInt32()).ToArray();
        var near = new HashSet<int>[count];
        for (int i = 0; i < count; i++) near[i] = new HashSet<int>();
        for (int i = 0; i < corners; i += 3) for (int k = 0; k < 3; k++) { near[triangles[i + k]].Add(triangles[i + (k + 1) % 3]); near[triangles[i + (k + 1) % 3]].Add(triangles[i + k]); }
        beside = Array.ConvertAll(near, n => n.ToArray());
        Vector3[][] lids = FindEyes();
        moves = used.Select(u => all[u]).Append(Shut(lids)).Append(Plead()).ToArray();
        // Wider than a man can scream.
        for (int i = 0; i < count; i++) moves[0][i] *= 1.25f;
        Starve();
    }

    // The holes in the face behind which his eyes are: the edges that only one triangle has.
    Vector3[][] FindEyes()
    {
        var edges = new HashSet<(int, int)>();
        for (int i = 0; i < triangles.Length; i += 3) for (int k = 0; k < 3; k++) edges.Add((triangles[i + k], triangles[i + (k + 1) % 3]));
        var rims = new Vector3[2][];
        for (int side = 0; side < 2; side++)
        {
            float way = side == 0 ? -1f : 1f;
            rims[side] = edges.Where(e => e.Item1 < Socket && !edges.Contains((e.Item2, e.Item1))).Select(e => rest[e.Item1]).Where(p => p.x * way > 0.012f && p.x * way < 0.052f && p.y > 0.015f && p.y < 0.05f && p.z > 0.05f).ToArray();
            Eyes[side] = rims[side].Aggregate(Vector3.zero, (a, b) => a + b) / rims[side].Length + V(way * -0.0005f, 0f, -Ball * 0.78f);
        }
        return rims;
    }

    // The upper lid slides down over the ball until it meets the lower one.
    Vector3[] Shut(Vector3[][] rims)
    {
        var move = new Vector3[rest.Length];
        for (int side = 0; side < 2; side++)
        {
            Vector3 middle = Eyes[side];
            float Up(Vector3 d) => Mathf.Atan2(d.y, d.z);
            float Edge(float x, bool isUpper)
            {
                float sum = 0f, all = 0f;
                foreach (Vector3 p in rims[side])
                {
                    Vector3 d = p - middle;
                    if (d.y > 0f != isUpper) continue;
                    float much = Flesh.Bell(d.x - x, 0.0022f) + 1e-6f;
                    (sum, all) = (sum + Up(d) * much, all + much);
                }
                return all > 0f ? sum / all : 0f;
            }
            float half = rims[side].Max(p => Mathf.Abs(p.x - middle.x));
            for (int i = 0; i < Socket; i++)
            {
                Vector3 d = rest[i] - middle;
                if (d.magnitude > 0.032f || d.z < 0f || d.y < 0f || Mathf.Abs(d.x) > half * 1.12f) continue;
                float at = Up(d), upper = Edge(d.x, true), lower = Edge(d.x, false) + 0.04f, far = (at - upper) / 0.75f;
                if (far > 1f) continue;
                float to = Mathf.Lerp(lower, at, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(far))), round = Mathf.Max(new Vector2(d.y, d.z).magnitude, Mathf.Sqrt(Mathf.Max(0f, Ball * Ball - d.x * d.x)) + 0.0011f);
                move[i] = Vector3.Lerp(V(d.x, Mathf.Sin(to) * round, Mathf.Cos(to) * round) - d, Vector3.zero, Flesh.Step(half * 0.92f, half * 1.12f, Mathf.Abs(d.x)));
            }
        }
        return move;
    }

    // Brows pulled up in the middle and folds between them: he begs.
    Vector3[] Plead() => rest.Select((p, i) => i >= Socket ? Vector3.zero : V(-Mathf.Sign(p.x) * 0.0022f * Flesh.Bell(Mathf.Abs(p.x) - 0.018f, 0.013f), 0.0075f * Flesh.Bell(p.x, 0.021f) - 0.0025f * Flesh.Bell(Mathf.Abs(p.x) - 0.05f, 0.014f), 0.0012f * Flesh.Bell(p.x, 0.012f)) * Flesh.Bell(p.y - 0.056f, 0.017f)).ToArray();

    // Skin on bone: cheeks and temples fallen in, eyes deep, folds that a life has made.
    void Starve()
    {
        for (int i = 0; i < Socket; i++)
        {
            Vector3 p = rest[i], q = V(Mathf.Abs(p.x), p.y, p.z);
            float Dent(float x, float y, float wide, float high) => Mathf.Exp(-Mathf.Pow((q.x - x) / wide, 2f) - Mathf.Pow((q.y - y) / high, 2f));
            float cheek = Dent(0.05f, -0.024f, 0.017f, 0.026f), temple = Dent(0.07f, 0.055f, 0.012f, 0.028f), bone = Dent(0.052f, 0.012f, 0.018f, 0.008f), bag = Dent(0.031f, 0.016f, 0.017f, 0.006f), brow = Dent(0.03f, 0.052f, 0.022f, 0.007f);
            Vector3 inward = V(-Mathf.Sign(p.x) * 0.75f, 0f, -0.66f);
            rest[i] += inward * (0.0105f * cheek + 0.008f * temple - 0.003f * bone) + V(0f, 0f, -0.0042f * bag + 0.0025f * brow);
            // From the nose down past the mouth, and across the forehead.
            float fold = Mathf.Exp(-Mathf.Pow((q.x - Mathf.Lerp(0.034f, 0.02f, Mathf.InverseLerp(-0.045f, 0f, p.y))) / 0.0035f, 2f)) * Flesh.Step(-0.055f, -0.035f, p.y) * Flesh.Step(0.002f, -0.008f, p.y);
            float line = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((p.y + 0.004f * Mathf.Cos(p.x * 60f)) / 0.0105f * 6.283f), 5f) * Flesh.Step(0.058f, 0.066f, p.y) * Flesh.Step(0.092f, 0.082f, p.y) * Flesh.Step(0.055f, 0.03f, q.x);
            rest[i] += V(0f, 0f, -0.003f * fold - 0.0013f * line);
        }
    }

    // ---- Bark

    // 1 at the edge of the face, where he goes over into the tree. One side is further gone than the other.
    static float Tree(Vector3 p)
    {
        float aside = p.x > 0f ? p.x / 0.052f : -p.x / 0.077f, edge = Mathf.Max(aside, Mathf.Max((p.y + 0.2f * Mathf.Abs(p.x)) / 0.098f, (-p.y - 0.4f * p.z + 0.012f) / 0.092f)), crack = WoodsTrunkShape.Crack(p, 0.0085f, out float own);
        return Flesh.Step(0.42f, 0.66f, Flesh.Step(0.62f, 1.02f, edge) + 0.5f * (Flesh.Noise(p, 38f) - 0.5f) + 0.22f * (own - 0.5f) + 0.12f * Flesh.Step(0.16f, 0f, crack));
    }

    static readonly Color Pale = Flesh.Of("#ab9a84"), Sick = Flesh.Of("#7d7757"), Bruise = Flesh.Of("#432a38"), Sore = Flesh.Of("#5b1a18"), Lips = Flesh.Of("#583032"), BarkHigh = Flesh.Of("#5b4a3b"), BarkLow = Flesh.Of("#120c09"), Dry = Flesh.Of("#26080a");

    static (Color color, float gloss, float glow) SkinAt(Vector3 p, Vector3 n)
    {
        float crack = WoodsTrunkShape.Crack(p, 0.0085f, out float own), tree = Tree(p), fine = Flesh.Noise(p, 150f), x = Mathf.Abs(p.x);
        Color now = Color.Lerp(Pale, Sick, 0.6f * Flesh.Step(0.35f, 0.7f, Flesh.Noise(p, 27f)));
        float eye = Mathf.Exp(-Mathf.Pow((x - 0.032f) / 0.021f, 2f) - Mathf.Pow((p.y - 0.03f) / 0.017f, 2f)), lip = Mathf.Exp(-Mathf.Pow(x / 0.025f, 4f) - Mathf.Pow((p.y + 0.0315f) / 0.0085f, 4f));
        now = Color.Lerp(now, Bruise, 0.75f * eye + 0.35f * Flesh.Step(0.55f, 0.75f, Flesh.Noise(p + V(2f, 0f, 0f), 45f)));
        now = Color.Lerp(now, Lips, 0.75f * lip);
        now = Color.Lerp(now, Dry, 0.7f * lip * Flesh.Step(0.55f, 0.7f, Flesh.Noise(V(p.x * 5f, p.y, p.z), 60f)));
        // Tears that have been red for a long time.
        float tear = Flesh.Step(0.02f, 0.005f, p.y) * Flesh.Step(-0.07f, -0.02f, p.y) * Flesh.Bell(x - 0.031f - 0.08f * (0.02f - p.y) * (Flesh.Noise(p, 30f) - 0.3f), 0.0035f);
        now = Color.Lerp(now, Dry, 0.65f * tear);
        now = Color.Lerp(now, Sore, 0.6f * Flesh.Step(0f, 0.4f, tree));
        Color bark = Color.Lerp(BarkLow, BarkHigh * (0.6f + 0.7f * own), Flesh.Step(0.02f, 0.3f, crack));
        return (Color.Lerp(now, bark, tree) * (0.75f + 0.4f * fine), Mathf.Lerp(0.5f + 0.25f * eye + 0.2f * tear, 0.24f, tree), 0f);
    }

    // ---- The faces of the friends

    static Vector3 ToFriend(Vector3 p) => V(p.x / Friend, (p.y - 0.034f) / Friend + 0.181f, (p.z - 0.072f) / Friend + 0.088f);
    static Vector3 FromFriend(Vector3 q) => V(q.x * Friend, (q.y - 0.181f) * Friend + 0.034f, (q.z - 0.088f) * Friend + 0.072f);
    public static Vector3 EyeOf(Person who, int side) => FromFriend(PersonHead.EyeAt(who, side == 0 ? -1f : 1f));

    // How every point has to go for his face to have the shape of a friend's head. Lips and lids go along as they are.
    Vector3[] Like(Person who)
    {
        Volume head = PersonHead.Shape(who);
        var move = new Vector3[rest.Length];
        var isFree = new bool[rest.Length];
        System.Threading.Tasks.Parallel.For(0, Socket, i =>
        {
            Vector3 p = rest[i], q = ToFriend(p), axis = V(0f, q.y, 0.01f), way = V(q.x, 0f, q.z - 0.01f).normalized;
            bool isEye = Mathf.Min((p - Eyes[0]).magnitude, (p - Eyes[1]).magnitude) < 0.021f, isMouth = Mathf.Abs(p.x) < 0.03f && Mathf.Abs(p.y + 0.031f) < 0.011f;
            isFree[i] = !isEye && !isMouth && q.y > 0.045f && q.y < 0.3f;
            if (!isFree[i]) return;
            Vector3 to = head.Touch(axis + way * 0.35f, -way);
            move[i] = FromFriend(to) - p;
            // Behind his chin there is wood.
            if (p.y < -0.03f) move[i].z = Mathf.Max(move[i].z, -0.004f);
            // A ray that missed his chin or met his neck.
            if (move[i].magnitude > 0.032f) (isFree[i], move[i]) = (false, Vector3.zero);
        });
        // Everything that has no place of its own goes along with what is beside it.
        for (int pass = 0; pass < 60; pass++)
        {
            Vector3[] now = move.ToArray();
            for (int i = 0; i < Socket; i++)
            {
                if (isFree[i] && pass % 20 != 0 || beside[i].Length == 0) continue;
                Vector3 sum = Vector3.zero;
                foreach (int n in beside[i]) sum += now[n];
                move[i] = Vector3.Lerp(now[i], sum / beside[i].Length, isFree[i] ? 0.6f : 1f);
            }
        }
        // Gums and teeth stay behind the skin before them.
        int[] front = Enumerable.Range(0, Socket).Where(i => Mathf.Abs(rest[i].x) < 0.045f && rest[i].y < -0.002f && rest[i].y > -0.075f).ToArray();
        System.Threading.Tasks.Parallel.For(Socket, rest.Length, i =>
        {
            Vector3 p = rest[i], sum = Vector3.zero;
            float all = 1e-9f, back = 0f;
            foreach (int k in front)
            {
                float much = Flesh.Bell(rest[k].x - p.x, 0.007f) * Flesh.Bell(rest[k].y - p.y, 0.007f);
                (sum, all) = (sum + move[k] * much, all + much);
                if (much > 0.3f) back = Mathf.Min(back, move[k].z);
            }
            move[i] = p.y > 0f ? Vector3.zero : V(sum.x / all * 0.5f, sum.y / all, back - 0.002f);
        });
        return move;
    }

    // ---- The mesh

    Vector3[] Normals(Vector3[] at)
    {
        var sum = new Vector3[at.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 n = Vector3.Cross(at[triangles[i + 1]] - at[triangles[i]], at[triangles[i + 2]] - at[triangles[i]]) * 1e6f;
            for (int k = 0; k < 3; k++) sum[triangles[i + k]] += n;
        }
        return Array.ConvertAll(sum, n => n.normalized);
    }

    // The face at rest, and after it all its shapes.
    public Sculpt[] Build(IEnumerable<Person> friends)
    {
        Vector3[][] every = moves.Concat(friends.Select(Like)).ToArray();
        Vector3[] normals = Normals(rest), rough = rest.ToArray();
        for (int i = 0; i < Socket; i++)
        {
            float crack = WoodsTrunkShape.Crack(rest[i], 0.0085f, out float own), tree = Tree(rest[i]);
            rough[i] += normals[i] * (tree * (0.0032f * (Flesh.Step(0f, 0.3f, crack) - 0.5f) + 0.003f * own) + 0.0008f * (Flesh.Noise(rest[i], 90f) - 0.5f));
        }
        Sculpt Of(Vector3[] at)
        {
            Vector3[] soft = Normals(at);
            var s = new Sculpt();
            for (int i = 0; i < at.Length; i++) s.Add(at[i], soft[i], Sculpt.Living);
            return s;
        }
        Sculpt first = Of(rough);
        for (int i = 0; i < triangles.Length; i += 3) first.Exactly(triangles[i], triangles[i + 1], triangles[i + 2]);
        Sculpt[] shapes = every.Select(m => Of(rough.Select((p, i) => p + m[i]).ToArray())).ToArray();
        // What is behind his lips is seen when he screams.
        Vector3[] widest = rough.Select((p, i) => p + every[0][i] + every[2][i] + every[3][i]).ToArray();
        (Color color, float gloss, float glow)[] paint = rest.Select((p, i) =>
        {
            float own = Flesh.Noise(p, 60f);
            if (i < Socket) return SkinAt(p, normals[i]);
            if (i < Gums) return (Color.Lerp(Flesh.Of("#521014"), Flesh.Of("#0c0203"), Flesh.Step(0.075f, 0.045f, p.z)) * (0.7f + 0.6f * own), 0.9f, 0f);
            if (i < Teeth) return (Color.Lerp(Flesh.Of("#6b2a2c"), Flesh.Of("#2f0b10"), own), 0.9f, 0f);
            return (Color.Lerp(Flesh.Of("#9a8350"), Flesh.Of("#3d230e"), Flesh.Step(0.3f, 0.75f, Flesh.Noise(p, 210f))), 0.75f, 0f);
        }).ToArray();
        first.Coat(paint);
        first.WithoutUnseen(Vector3.forward, shapes.Select(s => s.Points.ToArray()).Append(first.Points.ToArray()).Append(widest).ToArray());
        return shapes.Prepend(first).ToArray();
    }

    // ---- What is behind the face

    // The back of his head is wood already: burls, branches out of his crown, and strings that hold him to the tree. Reach: how far behind him the wood of the tree is.
    public static Sculpt Skull(float reach)
    {
        var v = new Volume().Ball(V(0f, 0.022f, 0.0f), V(0.073f, 0.096f, 0.088f)).Limb(V(0f, -0.15f, -0.008f), V(0f, -0.03f, 0.008f), 0.043f, 0.046f, 0.03f);
        // Under the jaw.
        v.Ball(V(0f, -0.062f, 0.05f), V(0.03f, 0.018f, 0.02f), 0.02f);
        v.Fold(p =>
        {
            float crack = Flesh.Step(0f, 0.3f, WoodsTrunkShape.Crack(p, 0.0105f, out float own));
            return (0.0035f * (0.5f - crack) - 0.003f * (own - 0.5f)) * Flesh.Step(-0.1f, -0.06f, p.y);
        });
        var s = new Sculpt();
        v.Skin(s, Sculpt.Living, 0.0085f);
        Crown(s, reach);
        s.Coat(0, (p, n) =>
        {
            float crack = Flesh.Step(0.02f, 0.3f, WoodsTrunkShape.Crack(p, 0.0105f, out float own)), neck = Flesh.Step(-0.07f, -0.1f, p.y) * Flesh.Step(-0.03f, 0.02f, p.z);
            Color bark = Color.Lerp(BarkLow, BarkHigh * (0.6f + 0.6f * own), crack) * Mathf.Clamp(Mathf.Lerp(0.25f, 1f, v.At(p + n * 0.02f) / 0.02f), 0.2f, 1f);
            return (Color.Lerp(bark, Color.Lerp(Pale, Sick, Flesh.Noise(p, 40f)) * 0.7f, 0.8f * neck), 0.25f, 0f);
        });
        return s;
    }

    // Roots around his face from one ear over the crown to the other, bent back into the tree, and dead twigs between them.
    static void Crown(Sculpt s, float reach)
    {
        for (int i = 0; i < 34; i++)
        {
            float own = Flesh.Noise(V(i * 3.1f, 5f, 2f), 1f), other = Flesh.Noise(V(i * 5.3f, 1f, 8f), 1f), angle = Mathf.Lerp(-34f, 214f, (i + 0.7f * other) / 34f) * Mathf.Deg2Rad, thick = Mathf.Lerp(0.004f, 0.0155f, own * own * 1.6f);
            Vector3 way = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f), aside = V(-way.y, way.x, 0f) * (0.09f * (other - 0.5f));
            Vector3[] path = { V(way.x * 0.05f, 0.02f + way.y * 0.065f, 0.045f - 0.05f * other), V(way.x * 0.078f, 0.022f + way.y * 0.1f, 0.03f - 0.05f * other), V(way.x * 0.115f, 0.026f + way.y * 0.14f, -0.02f - 0.02f * own) + aside * 0.5f, V(way.x * (0.16f + 0.09f * own), 0.03f + way.y * (0.19f + 0.13f * own), -0.45f * reach) + aside * 1.4f, V(way.x * (0.21f + 0.2f * own), 0.04f + way.y * (0.24f + 0.26f * own), -reach) + aside * 3f };
            Branch(s, path, thick, thick * 0.8f, 20, 8, i);
        }
        for (int i = 0; i < 13; i++)
        {
            float own = Flesh.Noise(V(i * 5.7f, 1f, 9f), 1f), angle = Mathf.Lerp(20f, 160f, (i + 0.5f) / 13f) * Mathf.Deg2Rad;
            Vector3 way = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f), root = V(way.x * 0.06f, 0.03f + way.y * 0.07f, 0.01f), bend = root + way * (0.06f + 0.06f * own) + V(0.05f * (own - 0.5f), 0f, 0.03f * own), end = bend + V(way.x * 0.05f - 0.05f * (own - 0.5f), 0.05f + 0.1f * own, 0.02f - 0.05f * own);
            Branch(s, new[] { root, bend, end }, 0.0065f, 0.0012f, 12, 6, i + 50);
            Branch(s, new[] { bend, bend + V(way.x * 0.05f + 0.02f, 0.02f, 0.02f), bend + V(way.x * 0.08f + 0.03f, 0.06f * own, 0.01f) }, 0.0035f, 0.0008f, 7, 5, i + 90);
        }
    }

    // A root with a grain that winds around it, knots and dents.
    public static void Branch(Sculpt s, Vector3[] path, float from, float to, int rows, int sides, int seed)
    {
        s.Cord(Sculpt.Living, rows, sides, t => Flesh.Bent(path, t), (r, c) =>
        {
            float turn = (c + r * 0.5f) * 2f * Mathf.PI, ridge = Mathf.Abs(Mathf.Sin(turn * 1.5f + seed)) + 0.5f * Mathf.Abs(Mathf.Sin(turn * 2f + seed * 2f));
            return Mathf.Lerp(from, to, r) * (0.62f + 0.28f * ridge + 0.4f * Flesh.Noise(V(r * path.Length * 2.2f, seed * 3.7f, 1f), 1f));
        }, V(0.13f, 0.99f, 0.05f), (p, n, r, c) => Color.white);
    }

    // Looks at who comes with eyes that went blind and see everything.
    public static Sculpt Eye() => PersonHead.Eye(Ball, Paint.Of("#a39c80", 0.92f), Paint.Of("#8b9583", 0.95f), Paint.Of("#1a1c1a", 0.95f), 28f, 9f, 0.85f);

    // What makes that face the friend's own: hair, brows, ears, and what he wears on it.
    public static Sculpt Own(Person who)
    {
        Volume head = PersonHead.Shape(who);
        var s = new Sculpt();
        head.Skin(s, PersonHead.Hide(who).Times(0.75f), 0.0165f);
        s.Keep(p => Mathf.Abs(p.x) > 0.112f && p.y > 0.11f && p.y < 0.205f && p.z > -0.05f && p.z < 0.035f);
        PersonHead.TeethOn(s, head, who);
        foreach (float side in new[] { -1f, 1f }) PersonHead.Brow(s, head, who, side);
        PersonHead.HairOn(s, head, who);
        if (who.Role == Role.Nerd) PersonHead.GlassesOn(s);
        s.Reshape(0, s.Count, (p, n) => (FromFriend(p), n));
        return s;
    }
}
