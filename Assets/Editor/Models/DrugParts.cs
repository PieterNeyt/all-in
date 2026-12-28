using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// What everything in the drug room is made of: its colours, glass, mushrooms, hands, threads and handwriting.
public static class DrugParts
{
    public static readonly Paint Wood = Paint.Of("#35281d", 0.16f).With(Pattern.Wood, "#120c08", 1f), Pale = Paint.Of("#4c3c2c", 0.12f).With(Pattern.Wood, "#1d140d", 1f), Dark = Paint.Of("#060504", 0.02f), Iron = Paint.Of("#1d1a19", 0.24f, 0.5f), Rust = Paint.Of("#38210f", 0.08f),
        Copper = Paint.Of("#74452b", 0.4f, 0.55f).With(Pattern.Metal, "#2b1a14", 2f), OldCopper = Paint.Of("#434a3e", 0.14f, 0.15f).With(Pattern.Metal, "#4f3122", 2f), Brass = Paint.Of("#77602f", 0.35f, 0.45f), Steel = Paint.Of("#4d4f4d", 0.3f, 0.45f).With(Pattern.Metal, "#2a2320", 2f),
        Blown = Paint.Of("#2f3631", 0.88f), Milk = Paint.Of("#77766a", 0.8f), Wax = Paint.Of("#57503f", 0.3f), Cork = Paint.Of("#5a4531", 0.05f), Powder = Paint.Of("#8b8472", 0.02f), Card = Paint.Of("#83785f", 0.04f), Rubber = Paint.Of("#332018", 0.42f), Leather = Paint.Of("#3a2718", 0.2f).With(Pattern.Leather, "#1a100a", 4f),
        Linen = Paint.Of("#665d4b", 0.03f).With(Pattern.Cloth, "#383023", 1f), Skin = Paint.Of("#6f6a58", 0.24f).With(Pattern.Skin, "#33331f", 1f), Bone = Paint.Of("#8b8062", 0.25f), Ember = Paint.Of("#ff6a1e", 0.2f, 0f, 2.2f), HostInk = Paint.Of("#4a0f10", 0.05f), Thread = Paint.Of("#6f6d59", 0.05f);
    // The only thing in the room that has a colour.
    public static readonly Paint Cap = Paint.Of("#7d8950", 0.35f, 0f, 0.1f), Gills = Paint.Of("#a9c65a", 0.1f, 0f, 0.7f), Stem = Paint.Of("#8f8c74", 0.15f, 0f, 0.07f), Dried = Paint.Of("#6b5539", 0.04f), DriedGills = Paint.Of("#40301f", 0.02f);
    public static readonly Paint[] Murks = { Paint.Of("#3d351d", 0.8f), Paint.Of("#2a2a1a", 0.8f), Paint.Of("#41301c", 0.8f), Paint.Of("#57513a", 0.75f), Paint.Of("#22201a", 0.85f), Paint.Of("#4a3a24", 0.8f) };

    public static WallFace Front(float z) => new WallFace(V(0f, 0f, z), Vector3.right, Vector3.forward);
    public static WallFace Top(float y) => new WallFace(V(0f, y, 0f), Vector3.right, Vector3.forward, Vector3.up);

    public static RoomPlan.Box Solid(string name, float x0, float x1, float y0, float y1, float z0, float z1) => new RoomPlan.Box(name, V((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), V(x1 - x0, y1 - y0, z1 - z0));

    public static RoomPlan.Piece Piece(string model, Vector3 at, float turn, RoomPlan.Box[] solid, params RoomPlan.Loot[] loots)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        return new RoomPlan.Piece
        {
            Things = new[] { new RoomPlan.Spot(model, at, turn) },
            Solid = solid.Select(b => new RoomPlan.Box(b.Name, at + way * b.Middle, b.Size, V(b.Turn.x, b.Turn.y + turn, b.Turn.z))).ToArray(),
            Loots = loots.Select(l => l.Moved(at + way * l.At, turn + l.Turn)).ToArray(),
        };
    }

    public static void Egg(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion? turn = null, int rows = 6, int sides = 9)
    {
        Quaternion way = turn ?? Quaternion.identity;
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(around), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(around));
            return (middle + way * Vector3.Scale(n, half), way * V(n.x / half.x, n.y / half.y, n.z / half.z).normalized);
        }, rows, sides + 1);
    }

    // A bent hose through all points, in even steps.
    public static void Hose(Sculpt s, Paint paint, float radius, int steps, int sides, params Vector3[] path) => Lean.Cord(s, paint, Enumerable.Range(0, steps + 1).Select(i => Flesh.Bent(path, i / (float)steps)).ToArray(), _ => radius, sides);

    // Blown glass that is too dirty to see through: what is in it reaches to the level. Profile as for a lathe, from the foot up.
    public static void Vessel(Sculpt s, Paint murk, float level, Vector3 foot, Vector3 up, int sides, params Vector2[] profile)
    {
        var low = new List<Vector2> { profile[0] };
        var high = new List<Vector2>();
        for (int i = 1; i < profile.Length; i++)
        {
            Vector2 a = profile[i - 1], b = profile[i];
            if (a.y <= level && b.y > level)
            {
                Vector2 line = Vector2.Lerp(a, b, (level - a.y) / (b.y - a.y));
                low.Add(line);
                high.Add(line);
            }
            (b.y <= level && high.Count == 0 ? low : high).Add(b);
        }
        s.Lathe(murk, foot, up, sides, low.ToArray());
        if (high.Count < 2) return;
        s.Lathe(Blown, foot, up, sides, high.ToArray());
        Vector2 rim = profile[profile.Length - 1];
        s.Lathe(Dark, foot, up, sides, H(rim.x * 0.98f, rim.y - 0.001f), H(0f, rim.y - 0.004f));
    }

    public static void RoundFlask(Sculpt s, Paint murk, float level, Vector3 foot, float r, float neck, Vector3? up = null) =>
        Vessel(s, murk, level * r * 2f, foot, up ?? Vector3.up, 22, H(0f, 0f), H(r * 0.45f, r * 0.1f), H(r * 0.86f, r * 0.45f), H(r, r), H(r * 0.86f, r * 1.52f), H(r * 0.5f, r * 1.86f), H(r * 0.27f, r * 2.1f), H(r * 0.24f, r * 2f + neck), H(r * 0.34f, r * 2f + neck + 0.008f));

    // The flame below shines through what is in it, and through nothing else.
    public static void Lit(Sculpt s, Vector3 foot, float r)
    {
        s.Lathe(Paint.Of("#8a4312", 0.7f, 0f, 0.75f), foot, Vector3.up, 22, H(0f, -0.002f), H(r * 0.46f, r * 0.1f - 0.002f));
        s.Lathe(Paint.Of("#6b3512", 0.7f, 0f, 0.35f), foot, Vector3.up, 22, H(r * 0.46f, r * 0.1f - 0.002f), H(r * 0.87f + 0.001f, r * 0.45f));
    }

    public static void Cone(Sculpt s, Paint murk, float level, Vector3 foot, float r, float high) =>
        Vessel(s, murk, level * high, foot, Vector3.up, 20, H(0f, 0f), H(r * 0.92f, 0f), H(r, high * 0.06f), H(r * 0.62f, high * 0.45f), H(r * 0.3f, high * 0.74f), H(r * 0.27f, high * 0.95f), H(r * 0.36f, high));

    public static void Bottle(Sculpt s, Paint murk, float level, Vector3 foot, float r, float high)
    {
        Vessel(s, murk, level * high, foot, Vector3.up, 10, H(0f, 0f), H(r, 0f), H(r, high * 0.58f), H(r * 0.75f, high * 0.7f), H(r * 0.3f, high * 0.78f), H(r * 0.3f, high * 0.94f), H(r * 0.4f, high * 0.95f));
        s.Lathe(Cork, foot, Vector3.up, 7, H(r * 0.26f, high * 0.95f), H(r * 0.3f, high * 1.04f), H(0f, high * 1.04f));
    }

    // ---- What grows

    // Way: where it grows to at first; then it looks for the top. Cap: its radius.
    public static void Mushroom(Sculpt s, Vector3 foot, Vector3 way, float high, float cap, int seed, int sides = 9, bool isDried = false)
    {
        way = way.normalized;
        float own = Own(V(seed, 0f, 0f), 201), other = Own(V(seed, 0f, 0f), 202);
        Vector3 aim = isDried ? way : (way * 0.5f + Vector3.up * 0.7f + V(own - 0.5f, 0f, other - 0.5f) * 0.5f).normalized, middle = foot + way * high * 0.5f, end = middle + (way * 0.4f + aim).normalized * high * 0.5f;
        (Paint top, Paint gills, Paint stem) = isDried ? (Dried.Times(0.7f + 0.7f * own), DriedGills, Dried.Times(1.1f)) : (Cap.Times(0.75f + 0.4f * own), Gills.Times(0.7f + 0.4f * other), Stem);
        Lean.Cord(s, stem, new[] { foot - way * high * 0.05f, middle, end + aim * cap * 0.15f }, t => cap * Mathf.Lerp(0.2f, 0.12f, t), sides < 8 ? 4 : 6);
        float flat = 0.55f + 0.4f * other;
        s.Lathe(gills, end, aim, sides, H(cap * 0.1f, cap * 0.2f), H(cap * 0.95f, -cap * 0.08f));
        s.Lathe(top, end, aim, sides, H(cap * 0.95f, -cap * 0.08f), H(cap, cap * 0.05f), H(cap * 0.8f, cap * 0.42f * flat), H(cap * 0.42f, cap * 0.72f * flat), H(0f, cap * 0.82f * flat));
    }

    // Many together, the tallest in the heart. Around: how far their feet stand apart.
    public static void Cluster(Sculpt s, WallFace f, float u, float v, float around, float high, float cap, int count, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            float far = Mathf.Sqrt((i + 0.5f) / count), a = i * 2.39996f + seed, size = Mathf.Lerp(1f, 0.38f, far) * Mathf.Lerp(0.75f, 1.2f, Own(V(i, seed, 0f), 203));
            Vector3 aside = f.Right * Mathf.Cos(a) + f.Up * Mathf.Sin(a);
            Mushroom(s, f.At(u, v) + aside * far * around, f.Out + aside * far * 0.8f, high * size, cap * size, seed * 100 + i, size > 0.6f ? 16 : 9);
        }
    }

    // Shelves of fungus on something that stands: half round, one above the other.
    public static void Bracket(Sculpt s, WallFace f, float u, float v, float size, int seed)
    {
        for (int i = 0; i < 4; i++)
        {
            float wide = size * Mathf.Lerp(1f, 0.45f, i / 3f), at = v + i * size * 0.55f, side = u + size * 0.5f * (Own(V(seed, i, 0f), 204) - 0.5f);
            Vector3 On(float a, float far, float up) => f.At(side + Mathf.Cos(a) * wide * far, at + up, Mathf.Sin(a) * wide * 0.8f * far);
            const int points = 9;
            Vector3[] rim = Enumerable.Range(0, points).Select(k => On(k * Mathf.PI / (points - 1f), 1f + 0.06f * Mathf.Sin(k * 2.3f + seed), 0f)).ToArray();
            for (int k = 0; k < points - 1; k++)
            {
                float a = k * Mathf.PI / (points - 1f), b = (k + 1) * Mathf.PI / (points - 1f);
                Flat(s, Cap.Times(0.42f), Vector3.up + f.Out * 0.4f, rim[k], rim[k + 1], On(b, 0.6f, wide * 0.24f), On(a, 0.6f, wide * 0.24f));
                Flat(s, Cap.Times(0.3f), Vector3.up + f.Out * 0.2f, On(a, 0.6f, wide * 0.24f), On(b, 0.6f, wide * 0.24f), On(b, 0f, wide * 0.36f));
                Flat(s, Gills.Times(0.45f), Vector3.down, rim[k], rim[k + 1], On(b, 0f, -wide * 0.12f));
            }
        }
    }

    // White threads that crawl over a surface and split. From and to in degrees.
    public static void Threads(Sculpt s, WallFace f, float u, float v, float d, int count, float length, float from, float to, int seed)
    {
        const float step = 0.09f;
        void Crawl(Vector2 at, float way, float left, float half, int key, int depth)
        {
            int steps = Mathf.CeilToInt(left / step);
            for (int i = 0; i < steps; i++)
            {
                way += (Own(V(key, i, seed), 205) - 0.5f) * 1.1f;
                Vector2 next = at + H(Mathf.Cos(way), Mathf.Sin(way)) * step;
                float thin = half * (1f - i / (float)steps) + 0.0009f;
                Lean.Stroke(s, Thread.Times(0.55f + 0.5f * Own(V(key, i, seed), 206)), f.At(at.x, at.y, d), f.At(next.x, next.y, d), f.Out, thin);
                at = next;
                if (depth < 2 && Own(V(key, i, seed), 207) < 0.3f) Crawl(at, way + (Own(V(key, i, seed), 208) < 0.5f ? 0.8f : -0.8f), left * 0.45f, thin * 0.7f, key * 7 + i + 1, depth + 1);
            }
        }
        for (int i = 0; i < count; i++) Crawl(H(u, v), Mathf.Lerp(from, to, (i + 0.5f) / count) * Mathf.Deg2Rad, length * Mathf.Lerp(0.5f, 1f, Own(V(i, seed, 0f), 209)), 0.0055f, i + 1, 0);
    }

    // ---- Hands and words

    public static void Hand(Sculpt s, Paint skin, Vector3 wrist, Vector3 along, Vector3 palm, float curl, float side)
    {
        along = along.normalized;
        Vector3 across = Vector3.Cross(along, palm).normalized * side;
        palm = Vector3.ProjectOnPlane(palm, along).normalized;
        Egg(s, skin, wrist + along * 0.045f, V(0.05f, 0.016f, 0.056f), Quaternion.LookRotation(along, palm), 6, 10);
        for (int i = 0; i < 5; i++)
        {
            float spread = (i - 2f) * 0.018f, length = new[] { 0.05f, 0.082f, 0.092f, 0.085f, 0.062f }[i];
            Vector3 root = wrist + along * (i == 0 ? 0.024f : 0.07f) + across * (spread * 1.25f), one = root + (along + palm * (curl * 0.5f) + across * (i == 0 ? -0.7f : spread * 4f)).normalized * (length * 0.5f), two = one + (along * (1f - curl * 0.6f) + palm * curl).normalized * (length * 0.33f), tip = two + (along * (1f - curl) + palm * curl * 1.2f).normalized * (length * 0.3f);
            // Knuckles are thicker than what lies between them.
            Lean.Cord(s, skin, new[] { root, Vector3.Lerp(root, one, 0.55f), one, Vector3.Lerp(one, two, 0.5f), two, tip }, t => new[] { 0.0095f, 0.0072f, 0.0092f, 0.0068f, 0.0078f, 0.0012f }[Mathf.RoundToInt(t * 5f)], 6);
        }
    }

    // F.Right has to be to the right of whoever reads it. U, v: the middle.
    public static void Words(Sculpt s, Paint ink, Pen pen, string words, WallFace f, float u, float v, float d, float size, float wide)
    {
        var written = new Ink(words.Length + 1);
        written.Write(pen, words, H(-wide / 2f, Ink.LineHigh * size * Ink.Lines(words, wide / size).Count / 2f), size, wide, true);
        Lay(s, ink, written, f, u, v, d);
    }

    public static void Lay(Sculpt s, Paint paint, Ink written, WallFace f, float u, float v, float d)
    {
        int first = s.Count;
        foreach (Vector3 p in written.Points) s.Add(f.At(u + p.x, v + p.y, d), f.Out, paint);
        for (int i = 0; i < written.Triangles.Count; i += 3) s.Triangle(first + written.Triangles[i], first + written.Triangles[i + 1], first + written.Triangles[i + 2]);
    }
}
