using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What stands and hangs in the entrance hall. Everything looks along +z; what hangs has its origin on the wall or the ceiling.
public static partial class HallFurniture
{
    // The hook without a key, counted from the top left as you look at the board.
    const int EmptyHook = 7;

    static readonly Paint Wood = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#2c1d14", 1f), WoodDark = Paint.Of("#291d16", 0.3f).With(Pattern.Wood, "#1b120d", 1f), WoodLight = Paint.Of("#5a4231", 0.26f).With(Pattern.Wood, "#3f2d21", 1f),
        // The grain of what lies instead of stands.
        Lying = Paint.Of("#432d20", 0.3f).With(Pattern.Wood, "#2c1d14", -1f), LyingDark = Paint.Of("#291d16", 0.3f).With(Pattern.Wood, "#1b120d", -1f), LyingLight = Paint.Of("#5a4231", 0.26f).With(Pattern.Wood, "#3f2d21", -1f),
        Brass = Paint.Of("#87703f", 0.55f, 0.8f).With(Pattern.Metal, "#5f4f2d", 2f), OldBrass = Paint.Of("#5c5138", 0.45f, 0.7f).With(Pattern.Metal, "#433b28", 2f),
        Gold = Paint.Of("#8c723b", 0.5f, 0.75f).With(Pattern.Metal, "#66532b", 2f), GoldDark = Paint.Of("#4f4229", 0.4f, 0.7f).With(Pattern.Metal, "#3b311f", 2f),
        Leather = Paint.Of("#523a2e", 0.42f).With(Pattern.Leather, "#35251d", 1f), Velvet = Paint.Of("#543a49", 0.1f).With(Pattern.Cloth, "#3d2a35", 3f), Plum = Paint.Of("#633349", 0.1f).With(Pattern.Cloth, "#482536", 3f),
        Hollow = Paint.Of("#0b0706", 0.1f), Marble = Paint.Of("#25312e", 0.5f), Ivory = Paint.Of("#bfb394", 0.25f), Ink = Paint.Of("#120d0c", 0.35f),
        Paper = Paint.Of("#b5a67f", 0.1f), Ribbon = Paint.Of("#5c2024", 0.15f).With(Pattern.Cloth, "#43171a", 3f), Vessel = Paint.Of("#2c5b59", 0.65f), Crystal = Paint.Of("#a39c88", 0.75f, 0.1f, 0.1f),
        Shade = Paint.Of("#b98544", 0.05f, 0f, 1.4f).With(Pattern.Cloth, "#9a6e37", 3f), Bulb = Paint.Of("#ffb35c", 0.3f, 0f, 4f), Web = Paint.Of("#b8b5aa", 0.1f, 0f, 0.06f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject[] All() => new[]
    {
        Armchair(), Sofa(), SideTable(), FloorLamp(), GrandfatherClock(), Cabinet(), Vase(), ReceptionDesk(), DeskBell(), KeyBoard(), WallLamp(),
        Portrait1(), Portrait2(), Portrait3(), Portrait4(), Chandelier(),
        Fireplace(), LowTable(), HallRug(), LuggageTrolley(), CloakStand(), TiredPlant(), TableLamp(),
    };

    // A bent sheet with its own light at every point: dark in the folds, pale where it is worn. Faces rows x columns.
    public static void Soft(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<float, float, float> light)
    {
        const float e = 0.004f;
        int first = s.Count;
        var normals = new Vector3[rows, columns];
        for (int i = 0; i < rows; i++)
            for (int k = 0; k < columns; k++)
            {
                float r = i / (rows - 1f), c = k / (columns - 1f);
                normals[i, k] = Vector3.Cross((at(r + e, c) - at(r - e, c)) * 1000f, (at(r, c + e) - at(r, c - e)) * 1000f).normalized;
                s.Add(at(r, c), normals[i, k], paint.Times(light(r, c)));
            }
        for (int i = 0; i < rows - 1; i++)
            for (int k = 0; k < columns - 1; k++)
            {
                int a = first + i * columns + k, b = a + columns;
                // Cut along a fold and never across it, or the fold gets teeth.
                if (Vector3.Dot(normals[i, k], normals[i + 1, k + 1]) >= Vector3.Dot(normals[i + 1, k], normals[i, k + 1]))
                {
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
                else
                {
                    s.Triangle(a, b, a + 1);
                    s.Triangle(b, b + 1, a + 1);
                }
            }
    }

    // A smooth line through all the given points.
    static Vector3[] Curve(Vector3[] path, int pieces)
    {
        return Enumerable.Range(0, (path.Length - 1) * pieces + 1).Select(n =>
        {
            int i = Mathf.Min(n / pieces, path.Length - 2);
            float t = n / (float)pieces - i;
            Vector3 before = path[Mathf.Max(i - 1, 0)], from = path[i], to = path[i + 1], after = path[Mathf.Min(i + 2, path.Length - 1)];
            return 0.5f * (2f * from + (to - before) * t + (2f * before - 5f * from + 4f * to - after) * (t * t) + (3f * from - before - 3f * to + after) * (t * t * t));
        }).ToArray();
    }

    public static void Cord(Sculpt s, Paint paint, Vector3[] path, Func<float, float> radius, int sides) => s.Tube(paint, Curve(path, 3), radius, sides);

    // The same outline with every corner worn round.
    static Vector2[] Rounded(Vector2[] profile)
    {
        // What closes on the axis closes round.
        IEnumerable<Vector2> Tip(Vector2 end, Vector2 beside)
        {
            Vector2 from = Vector2.Lerp(end, beside, 0.5f), corner = H(from.x * 0.6f, end.y);
            return Enumerable.Range(0, 3).Select(k => Vector2.Lerp(Vector2.Lerp(end, corner, k / 3f), Vector2.Lerp(corner, from, k / 3f), k / 3f));
        }
        int last = profile.Length - 1;
        var worn = new List<Vector2>(profile[0].x == 0f ? Tip(profile[0], profile[1]) : new[] { profile[0] });
        for (int i = 1; i < last; i++)
        {
            Vector2 corner = profile[i], back = profile[i - 1] - corner, on = profile[i + 1] - corner;
            Vector2 from = corner + back.normalized * Mathf.Min(back.magnitude * 0.45f, 0.018f), to = corner + on.normalized * Mathf.Min(on.magnitude * 0.45f, 0.018f);
            int steps = (to - from).magnitude < 0.011f ? 1 : 3;
            for (int k = 0; k <= steps; k++) worn.Add(Vector2.Lerp(Vector2.Lerp(from, corner, k / (float)steps), Vector2.Lerp(corner, to, k / (float)steps), k / (float)steps));
        }
        worn.AddRange(profile[last].x == 0f ? Tip(profile[last], profile[last - 1]).Reverse() : new[] { profile[last] });
        return worn.ToArray();
    }

    // Round enough for its size, whatever that is.
    public static void Round(Sculpt s, Paint paint, Vector3 origin, Vector3 axis, params Vector2[] profile)
    {
        float radius = profile.Max(p => p.x);
        s.Lathe(paint, origin, axis, 4 + Mathf.RoundToInt(60f * Mathf.Sqrt(radius)), radius < 0.021f ? profile : Rounded(profile));
    }

    // Around a rectangle with round corners, four steps to a corner.
    static Vector2 Outline(float turn, Vector2 half, float round)
    {
        Vector2 Point(int i)
        {
            int corner = i / 4 % 4;
            float angle = (corner + i % 4 / 3f) * Mathf.PI / 2f;
            return H((corner == 0 || corner == 3 ? 1f : -1f) * (half.x - round) + Mathf.Cos(angle) * round, (corner < 2 ? 1f : -1f) * (half.y - round) + Mathf.Sin(angle) * round);
        }
        float at = (turn + 1f) % 1f * 16f;
        return Vector2.Lerp(Point((int)at), Point((int)at + 1), at - (int)at);
    }

    // A block that may narrow or shift towards the top, with worn edges. Half sizes: x across, y deep.
    static void Tapered(Sculpt s, Paint paint, Vector3 foot, Vector2 footHalf, Vector3 top, Vector2 topHalf, float round, Quaternion? turn = null)
    {
        Quaternion rotation = turn ?? Quaternion.identity;
        Vector3 rise = top - foot;
        float edge = round / rise.magnitude;
        // How far up, and how much of the width is worn away there.
        var rows = new[] { H(0f, round), H(edge * 0.13f, round * 0.5f), H(edge * 0.5f, round * 0.13f), H(edge, 0f), H(1f - edge, 0f), H(1f - edge * 0.5f, round * 0.13f), H(1f - edge * 0.13f, round * 0.5f), H(1f, round) };
        Soft(s, paint, rows.Length, 17, (r, c) =>
        {
            float at = Mathf.Clamp01(r) * (rows.Length - 1);
            int i = Mathf.Min((int)at, rows.Length - 2);
            Vector2 row = Vector2.Lerp(rows[i], rows[i + 1], at - i), half = Vector2.Lerp(footHalf, topHalf, row.x);
            half = H(Mathf.Max(half.x - row.y, 0.0003f), Mathf.Max(half.y - row.y, 0.0003f));
            Vector2 p = Outline(c, half, Mathf.Min(round, Mathf.Min(half.x, half.y)));
            return foot + rotation * (rise * row.x + V(p.x, 0f, p.y));
        }, (r, c) => 1f);
        foreach (bool isTop in new[] { false, true })
        {
            Vector3 middle = foot + rotation * (isTop ? rise : Vector3.zero), way = rotation * (isTop ? Vector3.up : Vector3.down);
            Vector2 half = (isTop ? topHalf : footHalf) - H(round, round);
            half = H(Mathf.Max(half.x, 0.0003f), Mathf.Max(half.y, 0.0003f));
            int center = s.Add(middle, way, paint);
            for (int i = 0; i < 17; i++)
            {
                Vector2 p = Outline(i / 16f, half, Mathf.Min(round, Mathf.Min(half.x, half.y)));
                int corner = s.Add(middle + rotation * V(p.x, 0f, p.y), way, paint);
                if (i > 0) s.Triangle(center, corner - 1, corner);
            }
        }
    }

    // The sewn cord along the edge of a cushion, lying flat.
    static void Piping(Sculpt s, Paint paint, Vector3 center, Vector2 half)
    {
        Vector3[] seam = Enumerable.Range(0, 17).Select(i => Outline(i / 16f, half, 0.05f)).Select(p => center + V(p.x, 0f, p.y)).ToArray();
        s.Tube(paint, seam, t => 0.0075f, 8);
    }

    // A handle that hangs between two brass eyes and looks along forward.
    static void Handle(Sculpt s, Vector3 middle, float half, Vector3 forward)
    {
        foreach (float side in Sides) Round(s, Brass, middle + V(side * half, 0f, 0f), forward, H(0.018f, 0f), H(0.016f, 0.005f), H(0.008f, 0.007f), H(0.008f, 0.016f), H(0f, 0.019f));
        Cord(s, Brass, new[] { middle + V(-half, 0f, 0f) + forward * 0.012f, middle + V(-half * 0.95f, -0.025f, 0f) + forward * 0.018f, middle + V(-half * 0.4f, -0.04f, 0f) + forward * 0.02f, middle + V(half * 0.4f, -0.04f, 0f) + forward * 0.02f, middle + V(half * 0.95f, -0.025f, 0f) + forward * 0.018f, middle + V(half, 0f, 0f) + forward * 0.012f },
            t => 0.0045f + 0.003f * Mathf.Sin(t * Mathf.PI), 10);
    }

    // A row of pearls around a frame.
    static void Pearls(Sculpt s, Paint paint, Vector3 center, Vector2 half, float size, int across, int up)
    {
        void Row(Vector3 from, Vector3 to, int count)
        {
            for (int i = 0; i < count; i++) Round(s, paint, center + Vector3.Lerp(from, to, i / (float)count), Vector3.forward, H(size, 0f), H(size * 0.85f, size * 0.8f), H(0f, size));
        }
        Row(V(-half.x, half.y, 0f), V(half.x, half.y, 0f), across);
        Row(V(half.x, half.y, 0f), V(half.x, -half.y, 0f), up);
        Row(V(half.x, -half.y, 0f), V(-half.x, -half.y, 0f), across);
        Row(V(-half.x, -half.y, 0f), V(-half.x, half.y, 0f), up);
    }

    // Half melted: the rim has slumped to one side and the wax ran down to its foot.
    public static void Candle(Sculpt s, Vector3 foot, float high, float thick, int seed)
    {
        Vector3 Side(float r, float c)
        {
            float angle = c * 2f * Mathf.PI, up = Mathf.Clamp01(r), low = Mathf.Pow(1f - up, 7f), run = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(angle * 4f + seed + 0.8f * Mathf.Sin(up * 5f + seed))), 4f);
            float wide = 1f + 0.7f * low * (1f + 0.3f * Mathf.Sin(angle * 3f + seed)) + 0.05f * Mathf.Sin(angle * 2f + seed) + 0.1f * run * up;
            return foot + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (thick * wide) + Vector3.up * (r * high + thick * 0.25f * Mathf.Sin(angle + seed * 2f) * up);
        }
        int around = thick > 0.04f ? 33 : 13;
        Vector3 pool = foot + Vector3.up * (high - thick * 0.35f);
        Soft(s, Castle.Wax, 9, around, Side, (r, c) => 0.7f + 0.38f * r);
        // Over the round rim and down into the pool.
        Soft(s, Castle.Wax, 6, around, (r, c) =>
        {
            Vector3 rim = Side(1f, c);
            float t = Mathf.Clamp(r, 0f, 0.998f);
            return Vector3.Lerp(rim, V(pool.x, rim.y, pool.z), t) + Vector3.up * (thick * 0.1f * Mathf.Sin(Mathf.Min(t * 5f, 1f) * Mathf.PI) + Mathf.SmoothStep(0f, 1f, t * 2.2f) * (pool.y - rim.y));
        }, (r, c) => 1.12f);
        for (int k = 0; k < 3; k++)
        {
            float turn = seed * 0.21f + k * 0.35f, length = 0.3f + 0.17f * k;
            Vector3 On(float t)
            {
                Vector3 p = Side(1f - length * t, turn % 1f), away = V(p.x - foot.x, 0f, p.z - foot.z).normalized;
                return p + away * (thick * 0.02f);
            }
            s.Tube(Castle.Wax, Enumerable.Range(0, 5).Select(i => On(0.04f + i * 0.24f)).ToArray(), t => thick * (0.09f + 0.09f * t * t), 6);
        }
        Cord(s, Ink, new[] { pool + Vector3.down * 0.004f, pool + V(0.001f, thick * 0.2f, 0f), foot + Vector3.up * (high + 0.004f) }, t => 0.0032f, 5);
    }

    public static void Flame(Sculpt s, Vector3 wick) =>
        Turned(s, Castle.Light.Times(1.6f), wick, 11, 12, H(0f, -0.004f), H(0.019f, 0.012f), H(0.027f, 0.04f), H(0.018f, 0.08f), H(0.007f, 0.12f), H(0.0004f, 0.15f));

    // Flicker turns and scales every flame around its own origin, so each is a part of its own on its wick.
    public static void Burn(Model model, Sculpt flame, List<Vector3> wicks)
    {
        Transform first = model.Part("Candle", null, wicks[0], flame);
        foreach (Vector3 wick in wicks.Skip(1)) model.Copy(first, wick);
    }

    // One dusty thread of a cobweb, hanging through between two points.
    public static void Thread(Sculpt s, Vector3 from, Vector3 to, float sag, float thick, int pieces)
    {
        Vector3 along = (to - from).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, up = Vector3.Cross(along, side);
        // A flat ribbon that turns a quarter on its way, so that it never quite disappears from the side.
        int last = -1;
        for (int i = 0; i <= pieces; i++)
        {
            float t = i / (float)pieces, angle = t * Mathf.PI / 2f;
            Vector3 middle = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)), across = (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * (thick * 1.3f), normal = Vector3.Cross(across, along).normalized;
            int next = s.Add(middle - across, normal, Web);
            s.Add(middle + across, normal, Web);
            if (last >= 0)
            {
                s.BothSides(last, last + 1, next + 1);
                s.BothSides(last, next + 1, next);
            }
            last = next;
        }
    }

    // Turned on a lathe with a smooth curve through the given radius and height, from bottom to top.
    static void Turned(Sculpt s, Paint paint, Vector3 foot, int rows, int sides, params Vector2[] profile) => Turned(s, paint, foot, rows, sides, Quaternion.identity, profile);

    static void Turned(Sculpt s, Paint paint, Vector3 foot, int rows, int sides, Quaternion turn, params Vector2[] profile)
    {
        Soft(s, paint, rows, sides + 1, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (profile.Length - 1), angle = c * 2f * Mathf.PI;
            int i = Mathf.Min((int)t, profile.Length - 2);
            t -= i;
            Vector2 before = profile[Mathf.Max(i - 1, 0)], from = profile[i], to = profile[i + 1], after = profile[Mathf.Min(i + 2, profile.Length - 1)];
            // What closes at an end closes round.
            if (i == 0 && from.x == 0f) before = H(-to.x, to.y);
            if (i == profile.Length - 2 && to.x == 0f) after = H(-from.x, from.y);
            Vector2 p = 0.5f * (2f * from + (to - before) * t + (2f * before - 5f * from + 4f * to - after) * (t * t) + (3f * from - before - 3f * to + after) * (t * t * t));
            float radius = Mathf.Max(p.x, 0.0002f);
            return foot + turn * V(Mathf.Cos(angle) * radius, p.y, Mathf.Sin(angle) * radius);
        }, (r, c) => 1f);
    }

    // A turned column with twelve grooves cut into it.
    static void Fluted(Sculpt s, Paint paint, Vector3 foot, int rows, int columns, params Vector2[] profile)
    {
        Soft(s, paint, rows, columns, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (profile.Length - 1), angle = c * 2f * Mathf.PI;
            int i = Mathf.Min((int)t, profile.Length - 2);
            Vector2 p = Vector2.Lerp(profile[i], profile[i + 1], Mathf.SmoothStep(0f, 1f, t - i));
            // The grooves stop before the head and the foot.
            float groove = Mathf.SmoothStep(0f, 1f, (t - 1.6f) * 2f) * Mathf.SmoothStep(0f, 1f, (profile.Length - 2.6f - t) * 2f);
            return foot + V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (p.x * (1f - 0.09f * groove * Mathf.Pow(Mathf.Sin(angle * 6f), 4f))) + Vector3.up * p.y;
        }, (r, c) => 1f);
    }

    static void Twisted(Sculpt s, Paint paint, Vector3 foot, float high, float radius, float turns, int rows)
    {
        Soft(s, paint, rows * 2, 21, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, thick = radius * (1f + 0.3f * Mathf.Cos(2f * angle + r * turns * 4f * Mathf.PI));
            return foot + V(Mathf.Cos(angle) * thick, r * high, Mathf.Sin(angle) * thick);
        }, (r, c) => 0.8f + 0.3f * Mathf.Cos(2f * c * 2f * Mathf.PI + r * turns * 4f * Mathf.PI));
    }

    // Upholstery pulled back by buttons. Turn points its front; across and up count the buttons. The loose one hangs on its thread.
    static void Tufted(Sculpt s, Paint paint, Vector3 center, Quaternion turn, Vector2 half, int across, int up, int fine, float deep, int loose)
    {
        float Puff(float r, float c) => Mathf.Pow(Mathf.Abs(Mathf.Sin((r * across + c * up) * Mathf.PI / 2f) * Mathf.Sin((r * across - c * up) * Mathf.PI / 2f)), 0.4f);
        Soft(s, paint, across * fine * 2 + 1, up * fine * 2 + 1, (r, c) =>
        {
            float u = r * 2f - 1f, v = c * 2f - 1f, flat = (1f - Mathf.Pow(u, 8f)) * (1f - Mathf.Pow(v, 8f));
            return center + turn * V(u * half.x, v * half.y, deep * Puff(r, c) * flat - 0.05f * (1f - flat));
        }, (r, c) => Mathf.Lerp(0.4f, 1.2f, Puff(r, c)));
        for (int x = 1; x < across; x++)
            for (int y = 1; y < up; y++)
            {
                if ((x + y) % 2 != 0) continue;
                Vector3 button = center + turn * V((2f * x / across - 1f) * half.x, (2f * y / up - 1f) * half.y, 0f);
                if (loose-- == 0)
                {
                    Vector3 hanging = button + turn * V(0.012f, -0.05f, deep + 0.006f);
                    s.Tube(Ink, 0.0018f, 8, button, button + turn * V(0.002f, -0.012f, deep * 0.8f), hanging);
                    button = hanging;
                }
                Round(s, paint.Times(0.75f), button, turn * Vector3.forward, H(0.014f, -0.004f), H(0.0165f, 0.003f), H(0.013f, 0.01f), H(0f, 0.013f));
            }
    }

    // Dent is where somebody sat, and how deep.
    static void Cushion(Sculpt s, Paint paint, Vector3 center, Vector3 half, Vector3 dent)
    {
        s.Box(paint, center, half, 0.05f, null, 4);
        float Sat(float x, float z) => Mathf.Exp(-(new Vector2(x - dent.x, z - dent.z) / 0.13f).sqrMagnitude);
        // Little folds where the cover is sewn, and wider ones towards the dent.
        float Folds(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)), angle = Mathf.Atan2(z, x);
            return 0.004f * Mathf.Sin(angle * 31f) * Mathf.Exp(-Mathf.Pow((edge - 0.86f) / 0.1f, 2f)) + 0.0035f * Mathf.Sin(angle * 9f + 1f) * Mathf.Exp(-Mathf.Pow((edge - 0.5f) / 0.16f, 2f));
        }
        Soft(s, paint, 25, 25, (r, c) =>
        {
            float x = (c * 2f - 1f) * 0.94f, z = (r * 2f - 1f) * 0.94f, crown = (1f - Mathf.Pow(x, 4f)) * (1f - Mathf.Pow(z, 4f));
            return center + V(x * half.x, half.y - 0.02f + crown * (0.065f - dent.y * Sat(x * half.x, z * half.z)) + Folds(x, z), z * half.z);
        }, (r, c) => 0.95f + 0.45f * Sat((c * 2f - 1f) * half.x, (r * 2f - 1f) * half.z) + 0.08f * Mathf.Sin(r * 9f + c * 5f) + 25f * Folds((c * 2f - 1f) * 0.94f, (r * 2f - 1f) * 0.94f));
        foreach (float side in Sides) Piping(s, paint.Times(0.7f), center + V(0f, side * (half.y - 0.012f), 0f), H(half.x - 0.004f, half.z - 0.004f));
    }

    static void Nails(Sculpt s, Vector3 from, Vector3 to, int count)
    {
        for (int i = 0; i < count; i++) Round(s, OldBrass, Vector3.Lerp(from, to, i / (count - 1f)), Vector3.forward, H(0.009f, 0f), H(0.007f, 0.007f), H(0f, 0.01f));
    }

    // A carved curl in the plane of the front.
    static void Curl(Sculpt s, Paint paint, Vector3 center, float size, float turns, float side, float thick, float start)
    {
        var path = new Vector3[Mathf.RoundToInt(turns * 11f) + 1];
        for (int i = 0; i < path.Length; i++)
        {
            float t = i / (path.Length - 1f), angle = start * Mathf.Deg2Rad + t * turns * 2f * Mathf.PI, radius = size * (1f - 0.85f * t);
            path[i] = center + V(side * Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }
        // Ends in a round eye.
        s.Tube(paint, path, t => thick * (1f - 0.55f * t + 0.5f * Mathf.Exp(-Mathf.Pow((t - 1f) / 0.07f, 2f))), 6);
    }

    static void Rosette(Sculpt s, Paint paint, Vector3 center, float size, int petals)
    {
        for (int i = 0; i < petals; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 0f, i * 360f / petals) * Vector3.up;
            Round(s, paint, center, way, H(0f, size * 0.15f), H(size * 0.2f, size * 0.55f), H(size * 0.18f, size * 0.75f), H(0f, size));
        }
        Round(s, paint, center, Vector3.forward, H(size * 0.3f, 0f), H(size * 0.24f, size * 0.22f), H(0f, size * 0.3f));
    }

    // A frame with mitred corners. Profile: x = outwards from the given half size, y = forward, walked from the outer back to the inner back.
    static void Moulding(Sculpt s, Paint paint, Vector3 center, Vector2 half, params Vector2[] profile)
    {
        profile = Rounded(profile);
        Vector2 Slope(int i)
        {
            Vector2 step = profile[i + 1] - profile[i];
            return H(step.y, -step.x).normalized;
        }
        // Steps that nearly line up are one round surface.
        Vector2 Blend(int i, int beside) => beside >= 0 && beside < profile.Length - 1 && Vector2.Dot(Slope(i), Slope(beside)) > 0.8f ? (Slope(i) + Slope(beside)).normalized : Slope(i);
        for (int side = 0; side < 4; side++)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, side * 90f);
            float along = side % 2 == 0 ? half.x : half.y, away = side % 2 == 0 ? half.y : half.x;
            for (int i = 0; i < profile.Length - 1; i++)
            {
                int Corner(float end, Vector2 p, Vector2 slope) => s.Add(center + turn * V(end * (along + p.x), away + p.x, p.y), turn * V(0f, slope.x, slope.y), paint);
                Vector2 low = Blend(i, i - 1), high = Blend(i, i + 1);
                int a = Corner(-1f, profile[i], low), b = Corner(1f, profile[i], low), c = Corner(1f, profile[i + 1], high), d = Corner(-1f, profile[i + 1], high);
                s.Triangle(a, b, c);
                s.Triangle(a, c, d);
            }
        }
    }

    static void RaisedPanel(Sculpt s, Paint paint, Vector3 center, Vector2 half)
    {
        Moulding(s, paint, center, half, H(0f, -0.005f), H(0f, 0.024f), H(-0.02f, 0.028f), H(-0.035f, 0.011f), H(-0.05f, 0.011f), H(-0.08f, 0.024f));
        Vector3 foot = center - Vector3.forward * 0.004f;
        s.Prism(paint, foot, half - H(0.08f, 0.08f), foot + Vector3.up * 0.028f, half - H(0.08f, 0.08f), Quaternion.Euler(90f, 0f, 0f));
    }

    public static GameObject Armchair()
    {
        var model = new Model("Armchair");
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(-8f, 0f, 0f);
        Vector3 back = V(0f, 0.76f, -0.3f);
        var body = new Volume().Block(V(0f, 0.28f, 0f), V(0.34f, 0.09f, 0.33f), 0.04f).Block(back, V(0.34f, 0.4f, 0.07f), 0.06f, 0.03f, lean)
            .Limb(back + lean * V(-0.27f, 0.39f, 0f), back + lean * V(0.27f, 0.39f, 0f), 0.065f, 0.065f, 0.03f).Ball(back + lean * V(0f, 0.42f, 0f), V(0.17f, 0.07f, 0.07f), 0.05f);
        foreach (float side in Sides)
            body.Block(V(side * 0.37f, 0.4f, 0f), V(0.05f, 0.19f, 0.32f), 0.045f).Limb(V(side * 0.385f, 0.6f, -0.26f), V(side * 0.4f, 0.59f, 0.3f), 0.065f, 0.075f, 0.03f)
                .Block(V(side * 0.385f, 0.89f, -0.2f), V(0.04f, 0.24f, 0.15f), 0.038f, 0.05f, Quaternion.Euler(-8f, side * 8f, 0f)).Ball(V(side * 0.4f, 0.98f, -0.1f), V(0.045f, 0.14f, 0.09f), 0.05f);
        body.Skin(s, Leather, 0.045f);
        Tufted(s, Leather, back + lean * V(0f, 0.05f, 0.068f), lean, H(0.3f, 0.37f), 5, 6, 5, 0.045f, 6);
        Cushion(s, Leather, V(0f, 0.42f, 0.05f), V(0.305f, 0.07f, 0.32f), V(0.03f, 0.05f, 0.02f));
        foreach (float side in Sides)
        {
            Curl(s, Leather.Times(1.2f), V(side * 0.4f, 0.59f, 0.365f), 0.055f, 1.5f, side, 0.014f, 200f);
            Nails(s, V(side * 0.4f, 0.24f, 0.316f), V(side * 0.4f, 0.48f, 0.316f), 7);
            Turned(s, WoodDark, V(side * 0.32f, 0f, 0.26f), 18, 18, H(0.022f, 0f), H(0.032f, 0.03f), H(0.02f, 0.06f), H(0.042f, 0.13f), H(0.045f, 0.22f));
            Tapered(s, WoodDark, V(side * 0.32f, 0f, -0.36f), H(0.022f, 0.022f), V(side * 0.3f, 0.22f, -0.28f), H(0.032f, 0.032f), 0.007f);
            // The cord around the end of the arm.
            s.Tube(Leather.Times(0.7f), Enumerable.Range(0, 33).Select(i => i * Mathf.PI / 16f).Select(angle => V(side * 0.4f + Mathf.Cos(angle) * 0.066f, 0.59f + Mathf.Sin(angle) * 0.066f, 0.337f)).ToArray(), t => 0.0065f, 8);
        }
        Nails(s, V(-0.32f, 0.235f, 0.328f), V(0.32f, 0.235f, 0.328f), 15);
        model.Part("Chair", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject Sofa()
    {
        var model = new Model("Sofa");
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(-10f, 0f, 0f);
        Vector3 back = V(0f, 0.64f, -0.31f);
        var body = new Volume().Block(V(0f, 0.27f, 0f), V(0.98f, 0.08f, 0.36f), 0.05f).Block(back, V(0.95f, 0.27f, 0.08f), 0.06f, 0.03f, lean);
        foreach (float side in Sides)
            body.Limb(back + lean * V(side * 0.95f, 0.22f, 0f), back + lean * V(side * 0.4f, 0.3f, 0f), 0.075f, 0.075f, 0.04f).Limb(back + lean * V(side * 0.4f, 0.3f, 0f), back + lean * V(0f, 0.36f, 0f), 0.075f, 0.08f, 0.04f)
                .Block(V(side * 1f, 0.42f, 0f), V(0.05f, 0.19f, 0.34f), 0.045f).Limb(V(side * 1.03f, 0.62f, -0.28f), V(side * 1.05f, 0.61f, 0.32f), 0.085f, 0.09f, 0.03f);
        body.Skin(s, Velvet, 0.08f);
        Tufted(s, Velvet, back + lean * V(0f, 0.065f, 0.078f), lean, H(0.89f, 0.2f), 14, 4, 3, 0.045f, -1);
        // The middle one has been sat on for years.
        for (int i = -1; i <= 1; i++) Cushion(s, Velvet.Times(i == 0 ? 1.12f : 1f), V(i * 0.622f, i == 0 ? 0.375f : 0.4f, 0.06f), V(0.305f, 0.075f, 0.34f), V(i * -0.05f, i == 0 ? 0.095f : 0.03f, 0.03f));
        s.Box(Lying, V(0f, 0.185f, 0.01f), V(1.03f, 0.035f, 0.37f), 0.015f, null, 2);
        foreach (float side in Sides)
        {
            Curl(s, Wood, V(side * 1.05f, 0.61f, 0.4f), 0.075f, 1.6f, side, 0.018f, 200f);
            Cord(s, Wood, new[] { V(side * 0.99f, 0.58f, 0.39f), V(side * 0.98f, 0.44f, 0.36f), V(side * 1.01f, 0.3f, 0.36f), V(side * 1f, 0.2f, 0.37f) }, t => 0.022f, 14);
            foreach (float z in new[] { 0.3f, -0.3f }) Turned(s, WoodDark, V(side * 0.95f, 0f, z), 16, 18, H(0.025f, 0f), H(0.036f, 0.03f), H(0.022f, 0.06f), H(0.048f, 0.12f), H(0.05f, 0.17f));
        }
        model.Part("Sofa", null, Vector3.zero, s);

        var pillow = new Sculpt();
        new Volume().Ball(Vector3.zero, V(0.19f, 0.19f, 0.075f)).Block(Vector3.zero, V(0.2f, 0.2f, 0.03f), 0.028f, 0.05f).CarveBall(V(0f, 0.02f, 0.12f), V(0.1f, 0.08f, 0.06f), 0.04f).Skin(pillow, Plum, 0.032f);
        Vector3[] seam = Enumerable.Range(0, 17).Select(i => Outline(i / 16f, H(0.198f, 0.198f), 0.05f)).Select(p => V(p.x, p.y, 0f)).ToArray();
        pillow.Tube(OldBrass, seam, t => 0.007f, 8);
        foreach (float x in Sides)
            foreach (float y in Sides) Round(pillow, OldBrass, V(x * 0.185f, y * 0.185f, 0f), V(x, y, 0f), H(0.006f, 0f), H(0.011f, 0.01f), H(0.008f, 0.018f), H(0.014f, 0.036f), H(0f, 0.04f));
        model.Part("Pillow", null, V(0.7f, 0.7f, -0.08f), pillow, Quaternion.Euler(-24f, -14f, 9f));
        return model.Save();
    }

    public static GameObject SideTable()
    {
        var model = new Model("Side table");
        var s = new Sculpt();
        Turned(s, Lying, V(0f, 0.62f, 0f), 18, 64, H(0f, 0f), H(0.27f, 0.002f), H(0.31f, 0.02f), H(0.3f, 0.038f), H(0.28f, 0.044f));
        Round(s, LyingLight, V(0f, 0.62f, 0f), Vector3.up, H(0.285f, 0.042f), H(0f, 0.043f));
        Round(s, Brass, V(0f, 0.655f, 0f), Vector3.up, H(0.31f, 0f), H(0.312f, 0.022f), H(0.3f, 0.024f), H(0.298f, 0f));
        Turned(s, Wood, V(0f, 0.17f, 0f), 36, 26, H(0.03f, 0f), H(0.055f, 0.03f), H(0.03f, 0.08f), H(0.026f, 0.14f), H(0.06f, 0.22f), H(0.05f, 0.28f), H(0.025f, 0.34f), H(0.03f, 0.4f), H(0.12f, 0.46f));
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 120f, 0f);
            s.Tube(Wood, Enumerable.Range(0, 9).Select(k => turn * V(0f, Mathf.SmoothStep(0.26f, 0.045f, k / 8f), Mathf.Lerp(0.02f, 0.29f, k / 8f))).ToArray(), t => Mathf.Lerp(0.036f, 0.022f, t), 9);
            Round(s, OldBrass, turn * V(0f, 0f, 0.275f), Vector3.up, H(0.022f, 0f), H(0.03f, 0.014f), H(0.02f, 0.03f));
        }
        for (int i = 0; i < 3; i++) Thread(s, Quaternion.Euler(0f, 120f, 0f) * V(0f, 0.2f - i * 0.03f, 0.13f + i * 0.03f), Quaternion.Euler(0f, 240f, 0f) * V(0f, 0.2f - i * 0.03f, 0.13f + i * 0.03f), 0.02f, 0.0012f, 8);
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    public static GameObject FloorLamp()
    {
        var model = new Model("Floor lamp");
        var s = new Sculpt();
        Turned(s, Brass, Vector3.zero, 24, 40, H(0.17f, 0f), H(0.175f, 0.015f), H(0.13f, 0.035f), H(0.05f, 0.055f), H(0.03f, 0.1f), H(0.018f, 0.14f));
        Twisted(s, WoodDark, V(0f, 0.13f, 0f), 0.72f, 0.025f, 3f, 24);
        Turned(s, Brass, V(0f, 0.83f, 0f), 18, 26, H(0.02f, 0f), H(0.042f, 0.03f), H(0.02f, 0.06f), H(0.014f, 0.1f));
        s.Tube(Brass, 0.012f, 14, V(0f, 0.92f, 0f), V(0f, 1.68f, 0f));
        Turned(s, Brass, V(0f, 1.67f, 0f), 14, 26, H(0.012f, 0f), H(0.026f, 0.02f), H(0.012f, 0.04f), H(0.018f, 0.055f), H(0f, 0.075f));
        for (int i = 0; i < 3; i++) s.Tube(OldBrass, 0.004f, 8, V(0f, 1.655f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 1.655f, 0.17f));
        s.Tube(OldBrass, 0.003f, 8, V(0.05f, 1.33f, 0.05f), V(0.05f, 1.16f, 0.05f));
        Round(s, Brass, V(0.05f, 1.135f, 0.05f), Vector3.up, H(0f, 0f), H(0.011f, 0.012f), H(0f, 0.03f));
        model.Part("Stand", null, Vector3.zero, s);

        var shade = new Sculpt();
        // It has slipped a little and nobody put it straight.
        Quaternion slip = Quaternion.Euler(2f, 0f, -5f);
        Vector3 ring = V(0f, 1.655f, 0f);
        Vector3 Cloth(float t, float c, float inset)
        {
            float angle = c * 2f * Mathf.PI, radius = Mathf.Lerp(0.255f, 0.17f, t) + 0.006f * Mathf.Cos(angle * 20f) - inset;
            return ring + slip * V(Mathf.Cos(angle) * radius, (t - 1f) * 0.39f, Mathf.Sin(angle) * radius);
        }
        // Old stains between the pleats.
        float Warm(float t, float c) => Mathf.Lerp(1.05f, 0.55f, t) * (0.87f + 0.13f * Mathf.Cos(c * 40f * Mathf.PI) + 0.1f * Mathf.Sin(c * 12f * Mathf.PI + t * 5f));
        Soft(shade, Shade, 13, 201, (r, c) => Cloth(r, c, 0f), Warm);
        Soft(shade, Shade, 4, 101, (r, c) => Cloth(1f - r, c, 0.018f), (r, c) => 1.1f);
        foreach ((float radius, float y) in new[] { (0.256f, -0.394f), (0.171f, -0.005f) }) Round(shade, Ribbon, ring + slip * V(0f, y, 0f), slip * Vector3.up, H(radius - 0.026f, 0f), H(radius + 0.008f, 0f), H(radius + 0.01f, 0.018f), H(radius - 0.026f, 0.02f));
        Round(shade, Bulb, V(0f, 1.36f, 0f), Vector3.up, H(0.015f, 0f), H(0.045f, 0.04f), H(0.05f, 0.08f), H(0.03f, 0.12f), H(0.012f, 0.13f));
        // A fringe, with here and there a thread gone.
        for (int i = 0; i < 72; i++)
        {
            if (i % 17 == 5) continue;
            Vector3 top = Cloth(0f, i / 72f, 0.002f);
            shade.Tube(Ribbon, 0.0022f, 5, top, top + V(0.002f * Mathf.Sin(i * 2f), -0.032f - 0.004f * Mathf.Sin(i * 5f), 0f));
        }
        model.Part("Shade", null, Vector3.zero, shade);
        return model.Save();
    }

    // Twelve is up on both hands. Seen from the front a hand goes clockwise when its local z angle grows.
    public static GameObject GrandfatherClock()
    {
        var model = new Model("Grandfather clock");
        var s = new Sculpt();
        s.Box(LyingDark, V(0f, 0.06f, 0f), V(0.3f, 0.06f, 0.19f), 0.015f, null, 2);
        s.Box(Wood, V(0f, 0.32f, 0f), V(0.26f, 0.21f, 0.15f), 0.01f, null, 2);
        RaisedPanel(s, WoodLight, V(0f, 0.32f, 0.151f), H(0.2f, 0.15f));
        s.Box(LyingDark, V(0f, 0.55f, 0f), V(0.29f, 0.03f, 0.175f), 0.018f, null, 2);
        s.Box(Hollow, V(0f, 1.06f, -0.12f), V(0.2f, 0.49f, 0.015f), 0.004f, null, 2);
        foreach (float side in Sides)
        {
            s.Box(Wood, V(side * 0.2f, 1.06f, 0f), V(0.022f, 0.49f, 0.125f), 0.006f, null, 2);
            s.Box(Wood, V(side * 0.178f, 1.06f, 0.125f), V(0.035f, 0.485f, 0.018f), 0.008f, null, 2);
            Twisted(s, WoodLight, V(side * 0.225f, 0.6f, 0.145f), 0.92f, 0.018f, 4f, 25);
            Round(s, Brass, V(side * 0.09f, side < 0f ? 1.02f : 1.12f, -0.055f), Vector3.up, H(0f, 0f), H(0.026f, 0.004f), H(0.026f, 0.17f), H(0f, 0.176f));
            s.Tube(OldBrass, 0.004f, 8, V(side * 0.09f, side < 0f ? 1.19f : 1.29f, -0.055f), V(side * 0.09f, 1.55f, -0.055f));
        }
        s.Box(Lying, V(0f, 0.62f, 0.122f), V(0.15f, 0.045f, 0.014f), 0.006f, null, 2);
        s.Box(Lying, V(0f, 1.5f, 0.122f), V(0.15f, 0.045f, 0.014f), 0.006f, null, 2);
        Moulding(s, Brass, V(0f, 1.06f, 0.13f), H(0.143f, 0.395f), H(0.012f, 0f), H(0.012f, 0.024f), H(0f, 0.028f), H(-0.006f, 0f));

        s.Box(LyingDark, V(0f, 1.575f, 0f), V(0.3f, 0.035f, 0.19f), 0.018f, null, 2);
        s.Box(Wood, V(0f, 1.86f, -0.015f), V(0.25f, 0.26f, 0.15f), 0.01f, null, 2);
        s.Box(LyingDark, V(0f, 2.135f, 0f), V(0.31f, 0.035f, 0.2f), 0.02f, null, 2);
        foreach (float side in Sides)
        {
            Twisted(s, WoodLight, V(side * 0.262f, 1.6f, 0.15f), 0.51f, 0.02f, 2f, 14);
            Cord(s, Wood, new[] { V(side * 0.29f, 2.18f, 0.1f), V(side * 0.21f, 2.22f, 0.1f), V(side * 0.14f, 2.31f, 0.1f), V(side * 0.12f, 2.36f, 0.1f) }, t => Mathf.Lerp(0.032f, 0.022f, t), 14);
            Curl(s, Wood, V(side * 0.09f, 2.35f, 0.1f), 0.045f, 1.4f, side, 0.02f, 0f);
            foreach (float y in Sides) Rosette(s, OldBrass, V(side * 0.19f, 1.86f + y * 0.19f, 0.14f), 0.032f, 5);
        }
        Tapered(s, Lying, V(0f, 2.16f, 0.07f), H(0.25f, 0.02f), V(0f, 2.3f, 0.07f), H(0.06f, 0.02f), 0.007f);
        foreach (float y in new[] { 0.78f, 1.34f }) Round(s, OldBrass, V(0.156f, y - 0.03f, 0.152f), Vector3.up, H(0f, -0.008f), H(0.006f, -0.003f), H(0.0075f, 0.002f), H(0.0075f, 0.058f), H(0.006f, 0.063f), H(0f, 0.068f));
        Pearls(s, OldBrass, V(0f, 0.32f, 0.158f), H(0.205f, 0.155f), 0.0055f, 22, 17);
        Turned(s, Brass, V(0f, 2.29f, 0.07f), 22, 26, H(0.02f, 0f), H(0.035f, 0.02f), H(0.015f, 0.04f), H(0.042f, 0.08f), H(0.03f, 0.115f), H(0f, 0.17f));

        Round(s, Brass, V(0f, 1.86f, 0.13f), Vector3.forward, H(0.196f, 0f), H(0.193f, 0.03f), H(0.178f, 0.026f), H(0.174f, 0.01f));
        Round(s, Ivory, V(0f, 1.86f, 0.13f), Vector3.forward, H(0.18f, 0.016f), H(0f, 0.018f));
        string[] numerals = { "XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI" };
        // The seven has come loose.
        for (int hour = 0; hour < 12; hour++) Numeral(s, numerals[hour], V(0f, hour == 7 ? 1.853f : 1.86f, 0.152f) + Quaternion.Euler(0f, 0f, hour * 30f) * V(0f, 0.147f, 0f), Quaternion.Euler(0f, 0f, hour * 30f + (hour == 7 ? 4f : 0f)));
        for (int minute = 0; minute < 60; minute++) Round(s, Ink, V(0f, 1.86f, 0.146f) + Quaternion.Euler(0f, 0f, minute * 6f) * V(0f, 0.1f, 0f), Vector3.forward, H(minute % 5 == 0 ? 0.0036f : 0.0018f, 0f), H(0f, 0.012f));
        for (int i = 0; i < 3; i++) Thread(s, V(-0.295f + i * 0.02f, 2.1f, 0.18f), V(-0.262f, 1.98f - i * 0.05f, 0.172f), 0.01f, 0.0012f, 8);
        model.Part("Case", null, Vector3.zero, s);

        model.Part("Hour hand", null, V(0f, 1.86f, 0.168f), Hand(0.09f, 0.0085f));
        model.Part("Minute hand", null, V(0f, 1.86f, 0.182f), Hand(0.14f, 0.006f));
        var pendulum = new Sculpt();
        pendulum.Tube(Brass, 0.006f, 7, Vector3.zero, V(0f, -0.68f, 0f));
        Round(pendulum, Brass, V(0f, -0.7f, -0.012f), Vector3.forward, H(0f, 0f), H(0.055f, 0.004f), H(0.066f, 0.012f), H(0.055f, 0.02f), H(0.04f, 0.022f), H(0f, 0.032f));
        model.Part("Pendulum", null, V(0f, 1.53f, 0.03f), pendulum);
        return model.Save();
    }

    static void Numeral(Sculpt s, string text, Vector3 middle, Quaternion turn)
    {
        const float high = 0.019f;
        float Wide(char letter) => letter == 'I' ? 0.011f : 0.024f;
        float x = -text.Sum(Wide) / 2f;
        foreach (char letter in text)
        {
            float half = Wide(letter) / 2f - 0.003f, center = x + Wide(letter) / 2f;
            // Who looks at the clock has +x on the left.
            void Stroke(float from, float to)
            {
                s.Beam(Ink, middle + turn * V(-(center + from), -high, 0f), middle + turn * V(-(center + to), high, 0f), 0.0022f, 0.006f);
                foreach ((float foot, float y) in new[] { (from, -high), (to, high) }) s.Beam(Ink, middle + turn * V(-(center + foot) - 0.0046f, y, 0f), middle + turn * V(-(center + foot) + 0.0046f, y, 0f), 0.0012f, 0.0057f);
            }
            if (letter == 'I') Stroke(0f, 0f);
            else if (letter == 'V')
            {
                Stroke(0f, -half);
                Stroke(0f, half);
            }
            else
            {
                Stroke(half, -half);
                Stroke(-half, half);
            }
            x += Wide(letter);
        }
    }

    static Sculpt Hand(float length, float wide)
    {
        var s = new Sculpt();
        Cord(s, Ink, new[] { V(0f, -0.03f, 0f), V(0f, length * 0.4f, 0f), V(0f, length * 0.62f, 0f), V(0f, length * 0.75f, 0f), V(0f, length, 0f) }, t => t > 0.4f && t < 0.6f ? wide * 1.5f : Mathf.Lerp(wide * 0.8f, 0.0015f, t * t), 14);
        Round(s, Brass, V(0f, 0f, -0.004f), Vector3.forward, H(0.013f, 0f), H(0.012f, 0.011f), H(0f, 0.014f));
        return s;
    }

    public static GameObject Cabinet()
    {
        var model = new Model("Cabinet");
        var s = new Sculpt();
        s.Box(LyingDark, V(0f, 0.15f, 0f), V(0.68f, 0.05f, 0.25f), 0.02f, null, 2);
        s.Box(Wood, V(0f, 0.8f, -0.03f), V(0.63f, 0.62f, 0.19f), 0.01f, null, 2);
        s.Prism(Hollow, V(0f, 0.2f, 0.165f), H(0.565f, 0.012f), V(0f, 1.4f, 0.165f), H(0.565f, 0.012f));
        s.Box(LyingDark, V(0f, 1.43f, 0f), V(0.7f, 0.04f, 0.26f), 0.025f, null, 2);
        s.Box(Lying, V(0f, 1.5f, -0.02f), V(0.62f, 0.05f, 0.21f), 0.02f, null, 2);
        foreach (float side in Sides)
        {
            Tapered(s, Wood, V(side * 0.598f, 0.19f, 0.18f), H(0.032f, 0.024f), V(side * 0.598f, 1.41f, 0.18f), H(0.032f, 0.024f), 0.005f);
            foreach (float z in Sides) Turned(s, WoodDark, V(side * 0.6f, 0f, z * 0.18f), 14, 26, H(0.03f, 0f), H(0.055f, 0.03f), H(0.055f, 0.07f), H(0.03f, 0.11f));
            Twisted(s, WoodLight, V(side * 0.625f, 0.19f, 0.205f), 1.21f, 0.033f, 4f, 28);
            Curl(s, WoodLight, V(side * 0.22f, 1.49f, 0.2f), 0.045f, 1.3f, side, 0.016f, 180f);
            Curl(s, WoodLight, V(side * 0.35f, 1.49f, 0.2f), 0.04f, 1.3f, -side, 0.014f, 180f);
        }
        // Somebody carved a face between the leaves, with its eyes shut.
        var face = new Volume().Ball(V(0f, 1.53f, 0.19f), V(0.085f, 0.11f, 0.055f)).Limb(V(0f, 1.56f, 0.245f), V(0f, 1.52f, 0.257f), 0.01f, 0.016f, 0.015f).CarveBall(V(0f, 1.475f, 0.245f), V(0.024f, 0.017f, 0.025f), 0.008f);
        foreach (float side in Sides)
        {
            face.CarveBall(V(side * 0.036f, 1.553f, 0.247f), V(0.026f, 0.016f, 0.022f), 0.01f).Limb(V(side * 0.018f, 1.55f, 0.232f), V(side * 0.053f, 1.55f, 0.222f), 0.009f, 0.007f, 0.006f);
            for (int i = 0; i < 3; i++) face.Limb(V(side * 0.05f, 1.6f - i * 0.05f, 0.2f), V(side * (0.14f - i * 0.012f), 1.65f - i * 0.075f, 0.2f), 0.026f, 0.008f, 0.012f);
        }
        face.Skin(s, WoodLight, 0.0125f);
        for (int i = 0; i < 3; i++) Thread(s, V(-0.68f, 1.39f, 0.21f - i * 0.02f), V(-0.62f + i * 0.07f, 1.24f + i * 0.05f, 0.243f), 0.015f, 0.0012f, 8);
        model.Part("Cabinet", null, Vector3.zero, s);

        model.Part("Cabinet door L", null, V(-0.565f, 0.8f, 0.21f), CabinetDoor(1f));
        // Three centimetres open, however often you close it.
        model.Part("Cabinet door R", null, V(0.565f, 0.8f, 0.21f), CabinetDoor(-1f), Quaternion.Euler(0f, 3.2f, 0f));
        return model.Save();
    }

    // The hinge is at x = 0, way is where the door goes from there.
    static Sculpt CabinetDoor(float way)
    {
        var s = new Sculpt();
        Vector3 door = V(way * 0.278f, 0f, 0f);
        s.Box(Wood, door, V(0.275f, 0.57f, 0.02f), 0.008f, null, 3);
        RaisedPanel(s, WoodLight, door + V(0f, 0.17f, 0.021f), H(0.225f, 0.35f));
        RaisedPanel(s, WoodLight, door + V(0f, -0.38f, 0.021f), H(0.225f, 0.15f));
        Rosette(s, Wood, door + V(0f, 0.17f, 0.055f), 0.085f, 8);
        foreach (float up in Sides)
            foreach (float x in Sides) Curl(s, Wood, door + V(x * 0.055f, 0.17f + up * 0.165f, 0.052f), 0.05f, 1.3f, x, 0.013f, up * -90f);
        // The keyhole in its brass plate, and the knob above it.
        s.Box(OldBrass, V(way * 0.525f, 0.02f, 0.021f), V(0.018f, 0.075f, 0.005f), 0.004f, null, 3);
        Round(s, Hollow, V(way * 0.525f, -0.02f, 0.026f), Vector3.forward, H(0.007f, 0f), H(0.006f, 0.002f), H(0f, 0.0025f));
        Tapered(s, Hollow, V(way * 0.525f, -0.042f, 0.026f), H(0.0045f, 0.002f), V(way * 0.525f, -0.02f, 0.026f), H(0.0025f, 0.002f), 0.0005f);
        Round(s, Brass, V(way * 0.525f, 0.06f, 0.024f), Vector3.forward, H(0.017f, 0f), H(0.015f, 0.006f), H(0.008f, 0.009f), H(0.009f, 0.018f), H(0.021f, 0.026f), H(0.017f, 0.04f), H(0f, 0.044f));
        foreach (float y in new[] { -0.42f, 0.42f })
        {
            Round(s, OldBrass, V(0f, y - 0.05f, 0.022f), Vector3.up, H(0f, -0.014f), H(0.007f, -0.008f), H(0.005f, 0f), H(0.009f, 0.003f), H(0.009f, 0.097f), H(0.005f, 0.1f), H(0.007f, 0.108f), H(0f, 0.114f));
        }
        return s;
    }

    public static GameObject Vase()
    {
        var model = new Model("Vase");
        var s = new Sculpt();
        Round(s, OldBrass, Vector3.zero, Vector3.up, H(0.1f, 0f), H(0.105f, 0.012f), H(0.085f, 0.025f));
        Turned(s, Vessel.With(Pattern.Flowers, "#7fc0ae", 11f), V(0f, 0.02f, 0f), 44, 64, H(0.082f, 0f), H(0.09f, 0.04f), H(0.14f, 0.15f), H(0.178f, 0.27f), H(0.165f, 0.37f), H(0.1f, 0.43f), H(0.078f, 0.46f));
        Round(s, Gold, V(0f, 0.475f, 0f), Vector3.up, H(0.082f, 0f), H(0.09f, 0.008f), H(0.082f, 0.016f));
        Turned(s, Vessel, V(0f, 0.488f, 0f), 24, 64, H(0.076f, 0f), H(0.094f, 0.008f), H(0.09f, 0.03f), H(0.05f, 0.055f), H(0.016f, 0.065f));
        Turned(s, Gold, V(0f, 0.55f, 0f), 18, 26, H(0.014f, 0f), H(0.012f, 0.012f), H(0.026f, 0.035f), H(0f, 0.062f));
        // Pale leaves that climb up from the foot.
        for (int i = 0; i < 12; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 30f, 0f);
            Cord(s, Paint.Of("#9fd0bd", 0.85f), new[] { turn * V(0f, 0.045f, 0.082f), turn * V(0f, 0.1f, 0.104f), turn * V(0f, 0.155f, 0.132f), turn * V(0f, 0.2f, 0.15f) }, t => 0.004f + 0.012f * Mathf.Sin(t * Mathf.PI), 10);
        }
        Vector3 Crack(float degrees, float y, float radius) => Quaternion.Euler(0f, degrees, 0f) * V(0f, y, radius);
        Cord(s, Ink, new[] { Crack(20f, 0.45f, 0.101f), Crack(27f, 0.43f, 0.1214f), Crack(31f, 0.41f, 0.1466f), Crack(25f, 0.385f, 0.1675f), Crack(23f, 0.35f, 0.1774f), Crack(32f, 0.3f, 0.18f) }, t => 0.0035f - 0.0025f * t, 8);
        model.Part("Vase", null, Vector3.zero, s);
        return model.Save();
    }

    // Guests stand at +z, the reception stands behind it.
    public static GameObject ReceptionDesk()
    {
        var model = new Model("Reception desk");
        var s = new Sculpt();
        s.Box(LyingDark, V(0f, 0.06f, 0.3f), V(1.47f, 0.06f, 0.07f), 0.015f, null, 2);
        s.Box(Wood, V(0f, 0.53f, 0.27f), V(1.42f, 0.44f, 0.04f), 0.01f, null, 2);
        foreach (float side in Sides)
        {
            s.Box(LyingDark, V(side * 1.4f, 0.06f, -0.07f), V(0.06f, 0.06f, 0.3f), 0.015f, null, 2);
            s.Box(Wood, V(side * 1.4f, 0.53f, -0.06f), V(0.035f, 0.44f, 0.3f), 0.01f, null, 2);
            Fluted(s, WoodLight, V(side * 1.43f, 0.11f, 0.3f), 25, 73, H(0.055f, 0f), H(0.062f, 0.04f), H(0.045f, 0.09f), H(0.052f, 0.4f), H(0.045f, 0.72f), H(0.062f, 0.79f), H(0.06f, 0.86f));

            // Drawers on the side of the staff.
            s.Box(Wood, V(side * 1f, 0.5f, -0.1f), V(0.31f, 0.41f, 0.25f), 0.01f, null, 2);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.24f + i * 0.26f;
                // One drawer never shuts all the way.
                float open = side > 0f && i == 2 ? 0.014f : 0f;
                s.Box(LyingLight, V(side * 1f, y, -0.35f - open), V(0.27f, 0.115f, 0.016f), 0.008f, null, 2);
                Handle(s, V(side * 1f, y + 0.015f, -0.366f - open), 0.055f, Vector3.back);
            }
        }
        s.Box(LyingLight, V(0f, 0.7f, -0.05f), V(0.69f, 0.018f, 0.27f), 0.006f, null, 2);
        s.Box(OldBrass, V(0f, 0.97f, 0f), V(1.5f, 0.014f, 0.385f), 0.006f, null, 2);
        s.Box(Marble, V(0f, 1.015f, 0f), V(1.55f, 0.035f, 0.43f), 0.02f, null, 4);

        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 0.545f;
            RaisedPanel(s, WoodLight, V(x, 0.53f, 0.311f), H(0.225f, 0.33f));
            Rosette(s, i == 2 ? Brass : Wood, V(x, 0.53f, 0.342f), i == 2 ? 0.1f : 0.07f, i == 2 ? 10 : 7);
            if (i == 4) continue;
            s.Box(WoodDark, V(x + 0.2725f, 0.53f, 0.315f), V(0.03f, 0.41f, 0.02f), 0.01f, null, 2);
            Round(s, Brass, V(x + 0.2725f, 0.87f, 0.333f), Vector3.forward, H(0.022f, 0f), H(0.018f, 0.012f), H(0f, 0.016f));
        }
        s.Tube(Brass, 0.02f, 18, V(-1.4f, 0.17f, 0.45f), V(1.4f, 0.17f, 0.45f));
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.86f;
            Cord(s, OldBrass, new[] { V(x, 0.06f, 0.35f), V(x, 0.07f, 0.42f), V(x, 0.15f, 0.45f) }, t => 0.013f, 14);
        }
        for (int i = 0; i < 3; i++) Thread(s, V(1.5f - i * 0.05f, 0.96f, 0.38f), V(1.44f, 0.84f - i * 0.05f, 0.355f), 0.015f, 0.0012f, 8);
        model.Part("Desk", null, Vector3.zero, s);

        model.Part("Guest book", null, V(0.35f, 1.05f, 0.14f), GuestBook(), Quaternion.Euler(0f, -7f, 0f));

        var pen = new Sculpt();
        Cord(pen, Ink, new[] { V(0f, 0f, -0.08f), V(0f, 0f, -0.03f), V(0f, 0f, 0.045f), V(0f, 0f, 0.06f) }, t => Mathf.Lerp(0.0045f, 0.0085f, Mathf.Sin(t * 2.4f)), 18);
        Cord(pen, Brass, new[] { V(0f, 0f, 0.058f), V(0f, -0.001f, 0.09f) }, t => Mathf.Lerp(0.006f, 0.001f, t), 14);
        model.Part("Pen", null, V(0.035f, 1.0605f, 0.16f), pen, Quaternion.Euler(0f, 24f, 0f));
        return model.Save();
    }

    // The left page is full of names. On the right one a few lines are still free.
    static Sculpt GuestBook()
    {
        var s = new Sculpt();
        s.Box(Ribbon, V(0f, 0.009f, 0f), V(0.225f, 0.009f, 0.165f), 0.006f, null, 2);
        foreach (float side in Sides)
        {
            s.Box(Paper.Times(0.7f), V(side * 0.108f, 0.027f, 0f), V(0.102f, 0.014f, 0.15f), 0.004f, null, 2);
            bool isFull = side > 0f;
            Soft(s, Paper, 57, 21, (r, c) =>
            {
                float x = c * 2f - 1f, away = side > 0f ? c : 1f - c, edge = Mathf.Pow(x, 10f) + Mathf.Pow(r * 2f - 1f, 10f);
                return V(side * 0.108f + x * 0.101f, 0.052f + 0.014f * Mathf.Sin(Mathf.Clamp01(away) * Mathf.PI * 0.85f + 0.35f) - 0.014f * edge, (r * 2f - 1f) * 0.149f);
            }, (r, c) =>
            {
                // The reader stands at +z and reads from +x to -x.
                int row = Mathf.RoundToInt(r * 56f) / 2;
                float along = 1f - c, end = 0.55f + 0.33f * Mathf.Abs(Mathf.Sin(row * 5.3f + side));
                bool isWritten = row % 2 == 1 && row > 1 && row < 27 && (isFull || row < 14);
                return isWritten && along > 0.1f && along < end ? 0.12f + 0.2f * Mathf.Abs(Mathf.Sin(c * 60f + row)) : 1f;
            });
        }
        Cord(s, Ribbon, new[] { V(0f, 0.052f, -0.15f), V(0.002f, 0.056f, 0f), V(-0.004f, 0.052f, 0.15f), V(-0.01f, 0.02f, 0.178f), V(-0.02f, 0.006f, 0.21f) }, t => 0.005f, 10);
        return s;
    }

    public static GameObject DeskBell()
    {
        var model = new Model("Desk bell");
        var s = new Sculpt();
        Turned(s, WoodDark, Vector3.zero, 14, 64, H(0.066f, 0f), H(0.069f, 0.006f), H(0.064f, 0.015f), H(0.03f, 0.018f));
        Round(s, OldBrass, V(0f, 0.012f, 0f), Vector3.up, H(0.012f, 0f), H(0.012f, 0.02f));
        Turned(s, Brass, V(0f, 0.026f, 0f), 30, 64, H(0.058f, 0f), H(0.06f, 0.004f), H(0.055f, 0.014f), H(0.044f, 0.032f), H(0.024f, 0.042f), H(0.011f, 0.044f));
        Round(s, Hollow, V(0f, 0.027f, 0f), Vector3.up, H(0f, 0f), H(0.056f, 0f));
        Round(s, OldBrass, V(0f, 0.069f, 0f), Vector3.up, H(0.013f, 0f), H(0.013f, 0.005f), H(0.0055f, 0.007f));
        model.Part("Bell", null, Vector3.zero, s);

        var button = new Sculpt();
        Turned(button, Brass, Vector3.zero, 20, 26, H(0.005f, -0.006f), H(0.005f, 0.006f), H(0.012f, 0.009f), H(0.011f, 0.015f), H(0f, 0.018f));
        model.Part("Button", null, V(0f, 0.078f, 0f), button);
        return model.Save();
    }

    public static GameObject KeyBoard()
    {
        var model = new Model("Key board");
        var s = new Sculpt();
        s.Box(WoodDark, V(0f, 0f, 0.012f), V(0.46f, 0.38f, 0.012f), 0.004f, null, 2);
        Moulding(s, Wood, Vector3.zero, H(0.42f, 0.34f), H(0.05f, 0f), H(0.05f, 0.03f), H(0.03f, 0.05f), H(0.01f, 0.042f), H(0f, 0.02f));
        foreach (float side in Sides) Curl(s, Wood, V(side * 0.07f, 0.42f, 0.03f), 0.06f, 1.4f, side, 0.02f, 180f);
        Round(s, Brass, V(0f, 0.42f, 0.02f), Vector3.forward, H(0.035f, 0f), H(0.03f, 0.022f), H(0f, 0.032f));
        Pearls(s, OldBrass, V(0f, 0f, 0.0395f), H(0.434f, 0.354f), 0.006f, 24, 20);
        string[] numerals = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
        var keys = new Sculpt();
        for (int number = 1; number <= 12; number++)
        {
            int column = (number - 1) % 4, row = (number - 1) / 4;
            // Number one is at the top left of who looks at it, and that is +x.
            Vector3 hook = V((1.5f - column) * 0.195f, 0.21f - row * 0.215f, 0.024f);
            s.Box(Ivory, hook + V(0f, 0.065f, 0.005f), V(0.048f, 0.032f, 0.007f), 0.004f, null, 1);
            Numeral(s, numerals[number - 1], hook + V(0f, 0.065f, 0.016f), Quaternion.identity);
            foreach (float side in Sides) Round(s, OldBrass, hook + V(side * 0.041f, 0.065f, 0.01f), Vector3.forward, H(0.0035f, 0f), H(0f, 0.005f));
            Round(s, OldBrass, hook - V(0f, 0f, 0.002f), Vector3.forward, H(0.014f, 0f), H(0.011f, 0.007f), H(0f, 0.01f));
            Cord(s, OldBrass, new[] { hook, hook + V(0f, -0.006f, 0.03f), hook + V(0f, 0.002f, 0.042f), hook + V(0f, 0.016f, 0.044f) }, t => 0.0045f, 8);
            if (number != EmptyHook) Key(keys, hook + V(0f, -0.001f, 0.026f), Quaternion.Euler(0f, 0f, Mathf.Sin(number * 2.3f) * 5f), number);
        }
        for (int i = 0; i < 3; i++) Thread(s, V(-0.43f, 0.3f - i * 0.045f, 0.046f), V(-0.4f + i * 0.05f, 0.35f, 0.046f), 0.01f, 0.0012f, 8);
        model.Part("Board", null, Vector3.zero, s);
        model.Part("Keys", null, Vector3.zero, keys);
        return model.Save();
    }

    static void Key(Sculpt s, Vector3 hook, Quaternion turn, int number)
    {
        Vector3 At(float x, float y) => hook + turn * V(x, y, 0f);
        // A ring, a clover of three or a clover of four.
        int leaves = 2 + number % 3;
        float lobes = leaves == 2 ? 0f : 0.24f;
        Vector3[] bow = Enumerable.Range(0, 25).Select(i => i * Mathf.PI / 12f).Select(angle => At(Mathf.Sin(angle) * 0.021f * (1f + lobes * Mathf.Cos(leaves * angle)), -0.02f + Mathf.Cos(angle) * 0.021f * (1f + lobes * Mathf.Cos(leaves * angle)))).ToArray();
        s.Tube(Brass, bow, t => 0.0046f, 7);
        Turned(s, Brass, At(0f, -0.13f), 21, 9, turn, H(0f, 0f), H(0.0052f, 0.002f), H(0.005f, 0.01f), H(0.0048f, 0.05f), H(0.005f, 0.064f), H(0.0095f, 0.068f), H(0.0055f, 0.072f), H(0.0085f, 0.076f), H(0.005f, 0.08f), H(0.006f, 0.088f), H(0f, 0.091f));
        // Every key has its own teeth on one plate.
        s.Box(Brass, At(-0.009f, -0.112f), V(0.006f, 0.014f, 0.0025f), 0.0012f, turn, 1);
        for (int i = 0; i < 3; i++)
        {
            float wide = 0.004f + (number * (i + 3) % 4) * 0.0018f;
            s.Box(Brass, At(-0.0135f - wide, -0.1225f + i * 0.0105f), V(wide, 0.0033f, 0.0025f), 0.0012f, turn, 1);
        }
    }

    // The lanterns of the front door, but small.
    public static GameObject WallLamp()
    {
        var model = new Model("Wall lamp");
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(1f, 0f, 2f);
        Vector3 lantern = V(0f, -0.2f, 0.25f);
        Vector3 At(float x, float y, float z) => lantern + lean * V(x, y, z);
        Tapered(s, Castle.Iron, V(0f, -0.3f, 0.015f), H(0.05f, 0.014f), V(0f, 0.385f, 0.015f), H(0.062f, 0.014f), 0.005f);
        Tapered(s, Castle.Iron, V(0f, 0.375f, 0.015f), H(0.062f, 0.014f), V(0f, 0.46f, 0.015f), H(0.006f, 0.014f), 0.004f);
        foreach (float y in new[] { -0.255f, -0.16f, 0.24f, 0.33f }) Round(s, Castle.Iron, V(0.032f * Mathf.Sin(y * 90f), y, 0.026f), Vector3.forward, H(0.013f, 0f), H(0.011f, 0.008f), H(0f, 0.012f));
        Cord(s, Castle.Iron, new[] { V(0f, 0.33f, 0.02f), V(0f, 0.385f, 0.05f), V(0f, 0.412f, 0.12f), V(0f, 0.4f, 0.19f), V(0f, 0.34f, 0.235f), At(0f, 0.43f, 0f) }, t => 0.017f - 0.004f * t, 14);
        // Under the arm the iron rolls up like a fern.
        Vector3[] fern = Enumerable.Range(0, 46).Select(i => i / 45f).Select(t => V(0f, 0.305f + Mathf.Sin(t * 9f - 1.2f) * 0.055f * (1f - 0.8f * t), 0.095f - Mathf.Cos(t * 9f - 1.2f) * 0.055f * (1f - 0.8f * t))).ToArray();
        s.Tube(Castle.Iron, fern, t => 0.009f - 0.003f * t + 0.005f * Mathf.Exp(-Mathf.Pow((t - 1f) / 0.06f, 2f)), 10);
        Cord(s, Castle.Iron, new[] { V(0f, 0.06f, 0.02f), V(0f, 0.12f, 0.05f), V(0f, 0.2f, 0.06f), fern[0] }, t => 0.011f - 0.002f * t, 12);

        // The roof swings out at the eaves, like the hats of the towers.
        Tapered(s, Castle.Iron, At(0f, 0.308f, 0f), H(0.155f, 0.155f), At(0f, 0.33f, 0f), H(0.153f, 0.153f), 0.007f, lean);
        const int slopes = 9;
        for (int side = 0; side < 4; side++)
        {
            Quaternion turn = lean * Quaternion.Euler(0f, side * 90f, 0f);
            float Half(float t) => Mathf.Lerp(0.016f, 0.143f, Mathf.Pow(1f - t, 1.45f));
            Soft(s, Castle.Iron, 5, slopes, (r, c) => At(0f, 0f, 0f) + turn * V((r * 2f - 1f) * Half(Mathf.Clamp01(c)), 0.327f + 0.125f * c, Half(Mathf.Clamp01(c))), (r, c) => 1f);
            s.Tube(Castle.Iron, Enumerable.Range(0, slopes).Select(i => i / (slopes - 1f)).Select(t => At(0f, 0f, 0f) + turn * V(Half(t), 0.327f + 0.125f * t, Half(t))).ToArray(), t => 0.0065f, 8);
        }
        Turned(s, Castle.Iron, At(0f, 0.44f, 0f), 13, 18, lean, H(0.02f, 0f), H(0.024f, 0.008f), H(0.011f, 0.017f), H(0.016f, 0.028f), H(0f, 0.04f));
        Tapered(s, Castle.Iron, At(0f, -0.04f, 0f), H(0.092f, 0.092f), At(0f, 0.002f, 0f), H(0.097f, 0.097f), 0.008f, lean);
        Turned(s, Castle.Iron, At(0f, -0.09f, 0f), 17, 24, lean, H(0f, 0f), H(0.013f, 0.008f), H(0.008f, 0.02f), H(0.035f, 0.032f), H(0.066f, 0.052f));
        foreach (float x in Sides)
            foreach (float z in Sides)
            {
                s.Tube(Castle.Iron, 0.0105f, 12, At(x * 0.078f, -0.01f, z * 0.078f), At(x * 0.114f, 0.32f, z * 0.114f));
                Round(s, Castle.Iron, At(x * 0.086f, -0.002f, z * 0.086f), lean * Vector3.up, H(0.015f, 0f), H(0.014f, 0.012f), H(0.009f, 0.02f));
            }
        for (int i = 0; i < 4; i++) Thread(s, V(0.05f, 0.03f + i * 0.08f, 0.03f), At(0.13f, 0.32f, -0.13f + i * 0.045f), 0.02f, 0.0012f, 8);

        // Bright where the candle stands behind it, sooty towards the edges.
        var glass = new Sculpt();
        for (int side = 0; side < 4; side++)
        {
            Quaternion turn = lean * Quaternion.Euler(0f, side * 90f, 0f);
            Vector3 Pane(float x, float y, float lift)
            {
                float half = Mathf.Lerp(0.076f, 0.112f, y);
                return At(0f, 0f, 0f) + turn * V((x * 2f - 1f) * half, y * 0.32f, half + lift);
            }
            Soft(glass, Castle.Light, 15, 19, (x, y) => Pane(x, y, 0.0015f * Mathf.Sin(x * 7f + y * 5f + side)), (x, y) => 0.3f + 0.75f * Mathf.Exp(-(H(x - 0.5f, (y - 0.36f) * 0.9f) / 0.36f).sqrMagnitude));
            // Leaded in crooked diamonds.
            foreach (float way in Sides)
                foreach (float shift in new[] { -0.5f, 0f, 0.5f })
                {
                    float X(float y) => 0.5f + way * (y - 0.5f + shift);
                    float low = Mathf.Max(0f, -shift), high = Mathf.Min(1f, 1f - shift);
                    s.Tube(Castle.Iron, 0.0028f, 6, Pane(X(low), low, 0.002f), Pane(X((low + high) / 2f), (low + high) / 2f, 0.002f), Pane(X(high), high, 0.002f));
                }
        }
        model.Part("Holder", null, Vector3.zero, Spare.Rough(s));
        model.Part("Tube", null, Vector3.zero, glass);
        return model.Save();
    }

    struct Sitter
    {
        public Volume Face;
        public Paint Skin, Hairline;
        public Vector2[] Eyes;
        public float EyeSize, Cell;
    }

    // The pupils sit in one joint at zero: its local place is how far they look away.
    static GameObject Portrait(string name, string backdrop, float tilt, Func<Sculpt, Sitter> sit)
    {
        var model = new Model(name);
        var s = new Sculpt();
        Soft(s, Paint.Of(backdrop, 0.3f), 15, 19, (r, c) => V((r * 2f - 1f) * 0.336f, (c * 2f - 1f) * 0.436f, 0.027f), (r, c) => Mathf.Lerp(1.25f, 0.2f, (new Vector2(r, c) - H(0.5f, 0.58f)).magnitude * 1.7f) * (0.96f + 0.05f * Mathf.Sin(r * 31f + 6f * Mathf.Sin(c * 9f)) * Mathf.Sin(c * 23f + r * 7f)));
        Moulding(s, Gold, Vector3.zero, H(0.33f, 0.43f), H(0.15f, 0f), H(0.15f, 0.03f), H(0.125f, 0.065f), H(0.105f, 0.05f), H(0.06f, 0.075f), H(0.045f, 0.095f), H(0.03f, 0.09f));
        Moulding(s, GoldDark, Vector3.zero, H(0.33f, 0.43f), H(0.03f, 0.09f), H(0.018f, 0.055f), H(0f, 0.05f), H(-0.004f, 0.01f));
        Pearls(s, Gold, V(0f, 0f, 0.078f), H(0.352f, 0.452f), 0.0085f, 12, 15);
        foreach (float x in Sides)
        {
            foreach (float y in Sides)
            {
                Vector3 corner = V(x * 0.415f, y * 0.515f, 0.075f);
                Curl(s, Gold, corner + V(x * -0.07f, y * 0.02f, 0f), 0.045f, 1.2f, x, 0.017f, 0f);
                Curl(s, Gold, corner + V(x * 0.02f, y * -0.07f, 0f), 0.045f, 1.2f, x, 0.017f, y * 90f);
                // Three leaves that point into the corner.
                for (int i = -1; i <= 1; i++) Round(s, Gold, corner + V(x * 0.01f, y * 0.01f, 0f), Quaternion.Euler(0f, 0f, i * 32f) * V(x, y, 0.25f), H(0.004f, 0f), H(0.0128f, 0.022f), H(0.01f, 0.043f), H(0f, 0.06f));
                Round(s, Gold, corner, Vector3.forward, H(0.04f, -0.01f), H(0.034f, 0.02f), H(0f, 0.035f));
            }
            Curl(s, Gold, V(x * 0.065f, 0.565f, 0.06f), 0.055f, 1.3f, x, 0.02f, 180f);
            Rosette(s, Gold, V(x * 0.42f, 0f, 0.065f), 0.05f, 6);
        }
        Round(s, Gold, V(0f, 0.57f, 0.05f), Vector3.forward, H(0.04f, 0f), H(0.034f, 0.03f), H(0f, 0.045f));
        s.Box(Brass, V(0f, -0.52f, 0.075f), V(0.11f, 0.026f, 0.02f), 0.008f, null, 3);
        foreach (float x in Sides) Round(s, OldBrass, V(x * 0.095f, -0.52f, 0.094f), Vector3.forward, H(0.005f, 0f), H(0f, 0.004f));
        for (int i = 1; i < 8; i++) s.Tube(Ink, 0.0018f, 5, V((i - 4) * 0.017f - 0.005f, -0.529f, 0.095f), V((i - 4) * 0.017f + 0.004f * Mathf.Sin(i * 4f), -0.511f, 0.095f));

        Sitter sitter = sit(s);
        Vector3[] fronts = sitter.Eyes.Select(eye => sitter.Face.Touch(V(eye.x, eye.y, 0.5f), Vector3.back)).ToArray();
        foreach (Vector3 front in fronts) sitter.Face.CarveBall(front + V(0f, 0f, 0.004f), V(sitter.EyeSize * 1.25f, sitter.EyeSize * 1.1f, 0.036f), 0.01f);
        Apply(s, sitter.Face, sitter.Skin.Times(0.8f), sitter.Cell);
        var pupils = new Sculpt();
        foreach (Vector2 eye in sitter.Eyes)
        {
            Vector3 floor = sitter.Face.Touch(V(eye.x, eye.y, 0.5f), Vector3.back);
            Round(s, Hollow, floor, Vector3.forward, H(sitter.EyeSize * 1.15f, 0.004f), H(sitter.EyeSize * 0.6f, 0.012f), H(0f, 0.014f));
            Round(pupils, Paint.Of("#e9dcae", 0.8f, 0f, 0.35f), floor + V(0f, 0f, 0.012f), Vector3.forward, H(sitter.EyeSize * 0.36f, 0f), H(sitter.EyeSize * 0.3f, 0.009f), H(0f, 0.012f));
            Round(pupils, Ink, floor + V(0f, 0f, 0.021f), Vector3.forward, H(sitter.EyeSize * 0.13f, 0f), H(sitter.EyeSize * 0.1f, 0.005f), H(0f, 0.006f));
            Round(pupils, Ivory.Times(1.6f), floor + V(sitter.EyeSize * 0.13f, sitter.EyeSize * 0.14f, 0.021f), Vector3.forward, H(sitter.EyeSize * 0.06f, 0f), H(0f, 0.004f));
        }
        // Heavy lids, with lashes above, and a little bag below.
        foreach (Vector2 eye in sitter.Eyes)
            foreach ((float from, float to, float thick, Paint paint) in new[] { (8f, 172f, 0.2f, sitter.Skin.Times(0.68f)), (20f, 160f, 0.07f, sitter.Hairline.Times(0.5f)), (205f, 335f, 0.13f, sitter.Skin.Times(0.6f)) })
            {
                float reach = thick < 0.1f ? 1.02f : 1.22f;
                Vector2[] rim = Enumerable.Range(0, 5).Select(i => Mathf.Lerp(from, to, i / 4f) * Mathf.Deg2Rad).Select(angle => eye + H(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * 0.86f) * sitter.EyeSize).ToArray();
                s.Tube(paint, OnFace(sitter.Face, thick < 0.1f ? 0.008f : 0.001f, rim), t => sitter.EyeSize * thick * (0.35f + 0.65f * Mathf.Sin(t * Mathf.PI)), 6);
            }
        Quaternion hang = Quaternion.Euler(0f, 0f, tilt);
        model.Part("Painting", null, Vector3.zero, s, hang);
        model.Part("Eyes", null, Vector3.zero, pupils, hang);
        return model.Save();
    }

    // Flat behind, so that nothing comes out on the other side of the wall.
    static void Apply(Sculpt s, Volume shape, Paint paint, float cell) => shape.Cut(V(0f, 0f, 0.004f), Vector3.back).Skin(s, paint, cell);

    static void Coat(Sculpt s, Volume chest, Paint paint, float cell)
    {
        chest.Cut(V(0f, -0.44f, 0f), Vector3.down);
        Paint cloth = paint.With(Pattern.Cloth, "#0a0a0c", 4f);
        // Two lapels that meet low on the chest.
        foreach (float side in Sides) s.Tube(cloth.Times(0.75f), OnFace(chest, 0.001f, H(side * 0.085f, -0.335f), H(side * 0.06f, -0.375f), H(side * 0.012f, -0.425f)), t => 0.004f + 0.006f * Mathf.Sin(t * Mathf.PI), 9);
        Apply(s, chest, cloth, cell);
    }

    static void Lips(Sculpt s, Volume face, Vector2 middle, float half, float rise, Paint paint)
    {
        Vector2 On(float u, float up) => middle + H(u * half, rise * u * u + up * (1f - u * u));
        foreach ((float up, float thick) in new[] { (half * 0.14f, 0.12f), (half * -0.16f, 0.17f) })
            s.Tube(paint.Times(up > 0f ? 0.85f : 1.15f), OnFace(face, -half * 0.03f, On(-1f, up), On(-0.5f, up), On(0f, up * 0.85f), On(0.5f, up), On(1f, up)), t => half * (0.02f + thick * Mathf.Sin(t * Mathf.PI)), 10);
        s.Tube(Ink, OnFace(face, half * 0.07f, On(-1f, 0f), On(-0.5f, 0f), On(0f, 0f), On(0.5f, 0f), On(1f, 0f)), t => half * 0.045f, 7);
    }

    // Turned like on a lathe, but oval: a round hat would stick through the wall.
    static void Hat(Sculpt s, Paint paint, Vector3 foot, float tilt, params Vector2[] profile)
    {
        profile = Rounded(profile);
        Quaternion turn = Quaternion.Euler(0f, 0f, tilt);
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 low = profile[i], high = profile[i + 1];
            Soft(s, paint, 2, 31, (r, c) =>
            {
                Vector2 p = low + (high - low) * r;
                float angle = c * 2f * Mathf.PI, radius = Mathf.Max(p.x, 0.0002f);
                return foot + turn * V(Mathf.Cos(angle) * radius, p.y, Mathf.Sin(angle) * radius * 0.38f);
            }, (r, c) => 1f);
        }
    }

    static Vector3[] OnFace(Volume face, float lift, params Vector2[] spots) => Curve(spots.Select(p => V(p.x, p.y, 0f)).ToArray(), 3).Select(p => face.Touch(V(p.x, p.y, 0.5f), Vector3.back) + Vector3.forward * lift).ToArray();

    // A great-aunt who kept growing.
    public static GameObject Portrait1() => Portrait("Portrait 1", "#3b4a3a", -3.5f, s =>
    {
        Paint skin = Paint.Of("#b9a58c", 0.25f), hair = Paint.Of("#8d8a86", 0.2f);
        Coat(s, new Volume().Ball(V(0f, -0.43f, 0.03f), V(0.23f, 0.12f, 0.05f)), Paint.Of("#33223d", 0.2f), 0.026f);
        var face = new Volume().Limb(V(0f, -0.35f, 0.03f), V(0f, -0.2f, 0.03f), 0.034f, 0.03f).Ball(V(0f, -0.02f, 0.03f), V(0.088f, 0.23f, 0.06f), 0.02f).Ball(V(0f, -0.225f, 0.05f), V(0.028f, 0.03f, 0.03f), 0.03f)
            .Limb(V(0f, 0.03f, 0.09f), V(0.004f, -0.09f, 0.1f), 0.007f, 0.013f, 0.02f);
        foreach (float side in Sides)
            face.Ball(V(side * 0.05f, -0.02f, 0.072f), V(0.022f, 0.02f, 0.016f), 0.025f).CarveBall(V(side * 0.05f, -0.105f, 0.09f), V(0.016f, 0.06f, 0.015f), 0.025f).Ball(V(0.004f + side * 0.011f, -0.092f, 0.097f), V(0.008f, 0.007f, 0.009f), 0.006f)
                .CarveBall(V(0.004f + side * 0.008f, -0.103f, 0.103f), V(0.004f, 0.004f, 0.006f), 0.002f).Limb(V(side * 0.012f, -0.24f, 0.052f), V(side * 0.02f, -0.34f, 0.055f), 0.006f, 0.007f, 0.012f);
        // Combed up strand by strand, every morning.
        var wig = new Volume().Ball(V(0f, 0.27f, 0.03f), V(0.12f, 0.12f, 0.055f)).Ball(V(0f, 0.36f, 0.03f), V(0.075f, 0.055f, 0.045f), 0.03f).Ball(V(-0.09f, 0.15f, 0.03f), V(0.035f, 0.075f, 0.04f), 0.02f).Ball(V(0.09f, 0.15f, 0.03f), V(0.035f, 0.075f, 0.04f), 0.02f)
            .CarveBall(V(0f, 0.09f, 0.085f), V(0.074f, 0.115f, 0.05f), 0.012f);
        for (int i = 0; i < 11; i++)
        {
            float u = i / 5f - 1f;
            s.Tube(hair.Times(0.8f + 0.35f * (i % 3) / 2f), OnFace(wig, -0.002f, H(u * 0.078f, 0.215f), H(u * 0.1f, 0.27f), H(u * 0.066f, 0.345f), H(u * 0.03f, 0.392f)), t => 0.0035f + 0.006f * Mathf.Sin(t * Mathf.PI), 8);
        }
        foreach (float side in Sides)
            for (int i = 0; i < 3; i++) Round(s, hair.Times(1.05f - 0.1f * i), V(side * 0.093f, 0.17f - i * 0.036f, 0.066f), V(side * 0.35f, 0f, 1f), H(0.024f, -0.015f), H(0.025f, 0.002f), H(0.017f, 0.008f), H(0.011f, 0.002f), H(0.006f, 0.008f), H(0f, 0.009f));
        Apply(s, wig, hair, 0.022f);
        // A mouth that has said nothing kind in ninety years.
        Lips(s, face, H(0f, -0.147f), 0.019f, -0.007f, Paint.Of("#5c1418", 0.5f));
        foreach (float side in Sides)
        {
            s.Tube(hair, OnFace(face, 0.001f, H(side * 0.012f, 0.112f), H(side * 0.035f, 0.135f), H(side * 0.06f, 0.118f)), t => 0.0015f + 0.0025f * Mathf.Sin(t * Mathf.PI), 8);
            s.Tube(skin.Times(0.5f), OnFace(face, -0.001f, H(side * 0.018f, -0.105f), H(side * 0.028f, -0.13f), H(side * 0.029f, -0.16f)), t => 0.0016f, 6);
            Round(s, Gold, V(side * 0.09f, -0.03f, 0.055f), Vector3.forward, H(0.009f, -0.01f), H(0.008f, 0.005f), H(0f, 0.008f));
        }
        for (int i = 0; i < 3; i++) s.Tube(skin.Times(0.55f), OnFace(face, -0.0012f, H(-0.03f, 0.148f + i * 0.011f), H(0f, 0.143f + i * 0.011f), H(0.03f, 0.149f + i * 0.011f)), t => 0.0014f, 5);
        for (int i = 0; i < 17; i++)
        {
            float t = (i / 16f - 0.5f) * 2.5f;
            Round(s, Ivory, V(Mathf.Sin(t) * 0.085f, -0.31f - Mathf.Cos(t) * 0.06f, 0.072f), Vector3.forward, H(0.0085f, -0.006f), H(0.0088f, 0.003f), H(0.006f, 0.0095f), H(0f, 0.011f));
        }
        return new Sitter { Face = face, Skin = skin, Hairline = hair, Eyes = new[] { H(-0.036f, 0.066f), H(0.036f, 0.06f) }, EyeSize = 0.026f, Cell = 0.0195f };
    });

    // The baron: more cheek than man, and his eyes have drifted apart.
    public static GameObject Portrait2() => Portrait("Portrait 2", "#4a3020", 0f, s =>
    {
        Paint skin = Paint.Of("#b0725a", 0.3f), hair = Paint.Of("#7a3d1a", 0.2f), coat = Paint.Of("#1d2f4d", 0.2f);
        Coat(s, new Volume().Ball(V(0f, -0.4f, 0.03f), V(0.3f, 0.17f, 0.06f)), coat, 0.042f);
        var face = new Volume().Ball(V(0f, 0.02f, 0.03f), V(0.165f, 0.16f, 0.065f)).Ball(V(-0.09f, -0.1f, 0.035f), V(0.105f, 0.095f, 0.06f), 0.04f).Ball(V(0.09f, -0.1f, 0.035f), V(0.105f, 0.095f, 0.06f), 0.04f)
            .Ball(V(0f, -0.2f, 0.035f), V(0.12f, 0.055f, 0.055f), 0.02f).Ball(V(0f, -0.155f, 0.075f), V(0.035f, 0.022f, 0.022f), 0.015f).Ball(V(0.003f, -0.035f, 0.1f), V(0.028f, 0.024f, 0.028f), 0.012f);
        foreach (float side in Sides)
        {
            face.Ball(V(0.003f + side * 0.024f, -0.042f, 0.094f), V(0.013f, 0.011f, 0.014f), 0.007f).Ball(V(side * 0.18f, 0f, 0.03f), V(0.022f, 0.036f, 0.016f), 0.01f).CarveBall(V(side * 0.186f, 0.002f, 0.048f), V(0.01f, 0.02f, 0.011f), 0.006f);
            // The left half of the moustache is longer, and he knows.
            float far = side < 0f ? 1f : 1.22f;
            for (int i = 0; i < 4; i++)
            {
                float fan = i * 0.006f, thick = i == 0 ? 0.022f : 0.0085f;
                Vector3 Lift(float x, float y, float z) => V(side * x, y + (i == 0 ? 0f : 0.013f * (i - 2)), z + (i == 0 ? 0f : 0.014f - 0.004f * Mathf.Abs(i - 2)));
                Cord(s, hair.Times(i == 0 ? 0.85f : 1f + 0.12f * i), new[] { Lift(0.004f, -0.074f, 0.108f), Lift(0.06f, -0.092f, 0.115f), Lift(0.12f * far, -0.075f, 0.1f), V(side * 0.165f * far, -0.02f + fan, 0.085f), V(side * 0.15f * far, 0.02f + fan, 0.085f), V(side * 0.13f * far, fan, 0.09f) }, t => Mathf.Lerp(thick, 0.004f, t), i == 0 ? 10 : 6);
            }
            var tuft = new Volume().Ball(V(side * 0.17f, 0.085f, 0.03f), V(0.03f, 0.05f, 0.035f));
            Apply(s, tuft, hair, 0.02f);
            for (int i = 0; i < 4; i++) Cord(s, hair.Times(0.85f + 0.12f * i), new[] { V(side * (0.15f + i * 0.007f), 0.05f, 0.062f), V(side * (0.158f + i * 0.01f), 0.09f, 0.068f - i * 0.003f), V(side * (0.17f + i * 0.013f), 0.13f - i * 0.004f, 0.05f) }, t => 0.0065f - 0.004f * t, 7);
            Moulding(s, Gold, V(side * 0.23f, -0.32f, 0.055f), H(0.045f, 0.008f), H(0.012f, -0.03f), H(0.012f, 0.016f), H(-0.008f, 0.02f));
            for (int i = 0; i < 9; i++) Cord(s, Gold, new[] { V(side * (0.183f + i * 0.0118f), -0.335f, 0.066f), V(side * (0.183f + i * 0.0118f), -0.355f, 0.075f), V(side * (0.183f + i * 0.0118f), -0.372f - 0.004f * Mathf.Sin(i * 2f), 0.066f) }, t => 0.0045f, 5);
        }
        Lips(s, face, H(0f, -0.126f), 0.036f, -0.008f, Paint.Of("#6b2f2a", 0.4f));
        Hat(s, Ink, V(0.03f, 0.165f, 0.065f), -12f, H(0.001f, 0f), H(0.075f, 0f), H(0.078f, 0.01f), H(0.046f, 0.012f), H(0.043f, 0.05f), H(0.028f, 0.066f), H(0.001f, 0.07f));
        s.Tube(hair, OnFace(face, 0.002f, H(-0.145f, 0.088f), H(-0.105f, 0.105f), H(-0.065f, 0.088f)), t => 0.003f + 0.007f * Mathf.Sin(t * Mathf.PI), 10);
        s.Tube(hair, OnFace(face, 0.002f, H(0.065f, 0.052f), H(0.1f, 0.068f), H(0.135f, 0.045f)), t => 0.003f + 0.007f * Mathf.Sin(t * Mathf.PI), 10);
        foreach ((float x, string color) in new[] { (0.095f, "#7a1720"), (0.133f, "#1d6a68"), (0.171f, "#7a1720") })
        {
            s.Box(Paint.Of(color, 0.2f), V(x, -0.315f, 0.085f), V(0.012f, 0.022f, 0.012f), 0.003f, null, 2);
            Round(s, Gold, V(x, -0.352f, 0.075f), Vector3.forward, H(0.018f, 0f), H(0.018f, 0.016f), H(0.013f, 0.019f), H(0.011f, 0.015f), H(0f, 0.022f));
        }
        for (int i = 0; i < 3; i++) Round(s, Gold, V(-0.03f, -0.3f - i * 0.045f, 0.083f), Vector3.forward, H(0.011f, -0.01f), H(0.01f, 0.008f), H(0f, 0.012f));
        return new Sitter { Face = face, Skin = skin, Hairline = hair, Eyes = new[] { H(-0.105f, 0.045f), H(0.1f, 0.008f) }, EyeSize = 0.028f, Cell = 0.024f };
    });

    // A child of about seven, or of about seventy.
    public static GameObject Portrait3() => Portrait("Portrait 3", "#4b2a30", 0f, s =>
    {
        Paint skin = Paint.Of("#c7b79d", 0.3f), hair = Paint.Of("#1f1714", 0.35f);
        Coat(s, new Volume().Ball(V(0f, -0.42f, 0.02f), V(0.27f, 0.21f, 0.05f)), Paint.Of("#4a1218", 0.2f), 0.038f);
        // A collar as wide as the shoulders.
        Vector3 Ruff(float r, float c)
        {
            float angle = c * 2f * Mathf.PI, radius = Mathf.Lerp(0.05f, 0.215f, r);
            return V(Mathf.Cos(angle) * radius, -0.2f + Mathf.Sin(angle) * radius * 0.42f, 0.08f + r * 0.017f * Mathf.Cos(angle * 14f));
        }
        Soft(s, Ivory, 5, 141, Ruff, (r, c) => 0.85f + 0.25f * r * Mathf.Cos(c * 28f * Mathf.PI));
        s.Tube(Ivory.Times(1.1f), Enumerable.Range(0, 113).Select(i => Ruff(1f, i / 112f)).ToArray(), t => 0.0032f, 6);
        var face = new Volume().Ball(V(0f, 0.05f, 0.04f), V(0.135f, 0.16f, 0.07f)).Ball(V(0f, -0.085f, 0.06f), V(0.105f, 0.075f, 0.055f), 0.05f).Limb(V(0f, -0.23f, 0.035f), V(0f, -0.13f, 0.045f), 0.06f, 0.05f, 0.02f).Limb(V(0f, 0.05f, 0.105f), V(0f, 0.012f, 0.115f), 0.007f, 0.012f, 0.012f);
        foreach (float side in Sides) face.Ball(V(side * 0.14f, 0.03f, 0.03f), V(0.018f, 0.03f, 0.014f), 0.01f).Ball(V(side * 0.085f, -0.005f, 0.085f), V(0.026f, 0.022f, 0.016f), 0.025f).Ball(V(side * 0.01f, 0.01f, 0.113f), V(0.007f, 0.007f, 0.008f), 0.005f);
        var cap = new Volume().Ball(V(0f, 0.12f, 0.035f), V(0.155f, 0.135f, 0.075f)).CarveBall(V(0f, -0.02f, 0.11f), V(0.122f, 0.165f, 0.07f), 0.006f).Cut(V(0f, 0.04f, 0f), Vector3.down);
        // Combed flat with water, from one side to the other.
        for (int i = 0; i < 15; i++)
        {
            float u = i / 7f - 1f;
            s.Tube(hair.Times(0.8f + 0.5f * (i % 3)), OnFace(cap, -0.0015f, H(0.03f + u * 0.02f, 0.243f), H(0.01f + u * 0.075f, 0.215f), H(u * 0.108f, 0.17f)), t => 0.0035f + 0.0045f * Mathf.Sin(t * 2.6f), 7);
        }
        Apply(s, cap, hair, 0.025f);
        Grin.On(s, (x, y) =>
        {
            Vector3 point = face.Touch(V(x, y, 0.5f), Vector3.back);
            return (point, face.Normal(point));
        }, 0.092f, -0.115f, 0.05f, 0.04f, 7, "#d9cb9c", 5);
        for (int i = 0; i < 3; i++) s.Tube(skin.Times(0.55f), OnFace(face, -0.001f, H(-0.055f, 0.125f + i * 0.012f), H(0f, 0.119f + i * 0.012f), H(0.055f, 0.125f + i * 0.012f)), t => 0.0018f, 6);
        foreach (float side in Sides)
        {
            s.Tube(hair, OnFace(face, 0.001f, H(side * 0.022f, 0.108f), H(side * 0.055f, 0.117f), H(side * 0.09f, 0.1f)), t => 0.0015f + 0.0025f * Mathf.Sin(t * Mathf.PI), 8);
            s.Tube(skin.Times(0.55f), OnFace(face, -0.001f, H(side * 0.03f, 0f), H(side * 0.07f, -0.03f), H(side * 0.103f, -0.045f)), t => 0.0018f, 6);
        }
        return new Sitter { Face = face, Skin = skin, Hairline = hair, Eyes = new[] { H(-0.055f, 0.062f), H(0.055f, 0.062f) }, EyeSize = 0.034f, Cell = 0.024f };
    });

    // He has been waiting for one minute past twelve since he sat down.
    public static GameObject Portrait4() => Portrait("Portrait 4", "#26394a", 0f, s =>
    {
        Paint skin = Paint.Of("#8f9a86", 0.3f), hair = Paint.Of("#2a1d15", 0.2f);
        Coat(s, new Volume().Ball(V(0f, -0.42f, 0.02f), V(0.25f, 0.17f, 0.045f)), Paint.Of("#1b1e24", 0.2f), 0.036f);
        foreach (float side in Sides) Tapered(s, Ivory, V(side * 0.045f, -0.28f, 0.055f), H(0.037f, 0.02f), V(side * 0.052f, -0.18f, 0.045f), H(0.022f, 0.018f), 0.006f, Quaternion.Euler(0f, 0f, side * -8f));
        // A neckcloth, tied too tight.
        foreach (float side in Sides) Apply(s, new Volume().Limb(V(side * 0.012f, -0.262f, 0.085f), V(side * 0.05f, -0.262f + side * 0.006f, 0.08f), 0.01f, 0.02f), Ribbon, 0.012f);
        Apply(s, new Volume().Ball(V(0f, -0.262f, 0.09f), V(0.015f, 0.017f, 0.015f)).Limb(V(0f, -0.27f, 0.085f), V(0.004f, -0.315f, 0.075f), 0.01f, 0.02f), Ribbon, 0.012f);
        var face = new Volume().Limb(V(0f, -0.26f, 0.03f), V(0f, -0.12f, 0.03f), 0.045f, 0.045f).Ball(V(0f, 0.02f, 0.03f), V(0.105f, 0.135f, 0.065f), 0.03f).Ball(V(0f, -0.12f, 0.045f), V(0.075f, 0.085f, 0.05f), 0.05f)
            .Limb(V(0f, 0.045f, 0.09f), V(0f, 0f, 0.13f), 0.011f, 0.018f, 0.015f).Limb(V(0f, 0f, 0.13f), V(0.01f, -0.045f, 0.122f), 0.018f, 0.015f, 0.012f).Ball(V(0f, -0.175f, 0.075f), V(0.028f, 0.022f, 0.02f), 0.02f);
        foreach (float side in Sides)
            face.Ball(V(side * 0.112f, 0f, 0.03f), V(0.022f, 0.038f, 0.016f), 0.01f).CarveBall(V(side * 0.119f, 0.002f, 0.05f), V(0.01f, 0.022f, 0.012f), 0.006f)
                .Ball(V(side * 0.062f, -0.025f, 0.08f), V(0.024f, 0.017f, 0.016f), 0.025f).CarveBall(V(side * 0.066f, -0.075f, 0.1f), V(0.018f, 0.034f, 0.016f), 0.02f).Ball(V(0.008f + side * 0.014f, -0.043f, 0.118f), V(0.01f, 0.009f, 0.01f), 0.008f);
        // The moustache is thin and waxed, the mouth does not say a word.
        foreach (float side in Sides)
        {
            s.Tube(hair, OnFace(face, 0.003f, H(side * 0.006f, -0.078f), H(side * 0.028f, -0.082f), H(side * 0.05f, -0.09f), H(side * 0.062f, -0.083f)), t => Mathf.Lerp(0.0065f, 0.0018f, t), 10);
            s.Tube(hair, OnFace(face, 0.002f, H(side * 0.018f, 0.082f), H(side * 0.045f, 0.092f), H(side * 0.078f, 0.075f)), t => 0.003f + 0.004f * Mathf.Sin(t * Mathf.PI), 10);
            for (int i = 0; i < 3; i++) Cord(s, hair.Times(0.8f + 0.3f * i), new[] { V(side * (0.097f - i * 0.006f), 0.1f, 0.055f + i * 0.004f), V(side * (0.104f - i * 0.009f), 0.03f, 0.064f + i * 0.004f), V(side * (0.092f - i * 0.009f), -0.045f, 0.075f + i * 0.003f), V(side * (0.078f - i * 0.006f), -0.08f - i * 0.006f, 0.08f) }, t => 0.0035f + 0.006f * Mathf.Sin(t * 2.6f), 8);
        }
        Lips(s, face, H(0f, -0.118f), 0.028f, -0.005f, Paint.Of("#4d3a3a", 0.4f));
        Hat(s, Ink, V(0f, 0.12f, 0.075f), 3f, H(0.001f, 0f), H(0.165f, 0f), H(0.168f, 0.012f), H(0.108f, 0.016f), H(0.1f, 0.13f), H(0.115f, 0.25f), H(0.001f, 0.252f));
        Hat(s, Ribbon, V(0f, 0.12f, 0.075f), 3f, H(0.1f, 0.016f), H(0.12f, 0.018f), H(0.117f, 0.055f), H(0.1f, 0.057f));
        // The eyeglass, with its chain.
        Vector2[] glass = Enumerable.Range(0, 9).Select(i => i * Mathf.PI / 4f).Select(angle => H(-0.048f + Mathf.Sin(angle) * 0.039f, 0.042f - Mathf.Cos(angle) * 0.039f)).ToArray();
        Vector3[] rim = OnFace(face, 0.005f, glass);
        s.Tube(Gold, rim, t => 0.0042f, 9);
        Cord(s, Gold, new[] { rim[0], V(-0.075f, -0.06f, 0.115f), V(-0.09f, -0.16f, 0.1f), V(-0.075f, -0.27f, 0.09f) }, t => 0.002f, 6);

        // One hand holds up his watch.
        Vector3 watch = V(0.03f, -0.372f, 0.085f);
        Round(s, Gold, watch, Vector3.forward, H(0.044f, -0.03f), H(0.05f, -0.01f), H(0.05f, 0.006f), H(0.042f, 0.012f), H(0.04f, 0.004f));
        Round(s, Ivory, watch, Vector3.forward, H(0.043f, 0.002f), H(0f, 0.004f));
        for (int i = 0; i < 12; i++) s.Tube(Ink, 0.0012f, 5, watch + Quaternion.Euler(0f, 0f, i * 30f) * V(0f, 0.031f, 0.005f), watch + Quaternion.Euler(0f, 0f, i * 30f) * V(0f, 0.036f, 0.005f));
        s.Tube(Ink, 0.0022f, 6, watch + V(0f, -0.006f, 0.008f), watch + V(0f, 0.029f, 0.008f));
        Round(s, Gold, watch + V(0f, 0.048f, 0f), Vector3.up, H(0.006f, 0f), H(0.009f, 0.005f), H(0.007f, 0.013f), H(0f, 0.015f));
        var hand = new Volume().Ball(V(-0.105f, -0.375f, 0.078f), V(0.046f, 0.034f, 0.022f)).Limb(V(-0.2f, -0.41f, 0.05f), V(-0.12f, -0.38f, 0.07f), 0.026f, 0.024f, 0.02f);
        for (int i = 0; i < 4; i++) hand.Limb(V(-0.085f, -0.395f + i * 0.013f, 0.088f), V(-0.045f, -0.402f + i * 0.0165f, 0.107f), 0.0088f, 0.0085f, 0.004f).Limb(V(-0.045f, -0.402f + i * 0.0165f, 0.107f), V(-0.012f + 0.004f * Mathf.Sin(i * 2f), -0.4f + i * 0.0155f, 0.102f), 0.0085f, 0.007f, 0.003f);
        Apply(s, hand.Limb(V(-0.095f, -0.35f, 0.085f), V(-0.04f, -0.325f, 0.095f), 0.011f, 0.008f, 0.008f), skin.Times(0.85f), 0.015f);
        Apply(s, new Volume().Limb(V(-0.21f, -0.413f, 0.045f), V(-0.158f, -0.393f, 0.062f), 0.033f, 0.031f), Ivory, 0.013f);
        return new Sitter { Face = face, Skin = skin, Hairline = hair, Eyes = new[] { H(-0.048f, 0.042f), H(0.048f, 0.042f) }, EyeSize = 0.028f, Cell = 0.0235f };
    });

    // The origin is where it hangs from the ceiling, so it swings as one.
    public static GameObject Chandelier()
    {
        const float chainEnd = -3.05f;
        var model = new Model("Chandelier");
        Sculpt s = new Sculpt(), bulbs = new Sculpt();
        Turned(s, OldBrass, V(0f, -0.14f, 0f), 16, 40, H(0.02f, 0f), H(0.05f, 0.03f), H(0.14f, 0.09f), H(0.17f, 0.14f));
        const int links = 16;
        for (int i = 0; i < links; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i % 2 * 90f, 0f);
            float middle = Mathf.Lerp(-0.2f, chainEnd, i / (links - 1f));
            var link = new Vector3[13];
            for (int k = 0; k < link.Length; k++) link[k] = turn * V(Mathf.Cos(k * Mathf.PI / 6f) * 0.045f, middle + Mathf.Sin(k * Mathf.PI / 6f) * 0.115f, 0f);
            s.Tube(Castle.Iron, link, t => 0.014f, 6);
        }
        Turned(s, Brass, V(0f, -5f, 0f), 68, 40, H(0f, 0f), H(0.04f, 0.04f), H(0.02f, 0.08f), H(0.12f, 0.17f), H(0.19f, 0.3f), H(0.15f, 0.42f), H(0.05f, 0.52f), H(0.04f, 0.72f), H(0.1f, 0.86f), H(0.08f, 1f), H(0.035f, 1.1f), H(0.03f, 1.35f), H(0.1f, 1.46f), H(0.06f, 1.56f), H(0.025f, 1.66f), H(0.03f, 1.84f));

        // Every arm has sunk a little in its own way. One candle is out.
        Vector3[] Tier(int arms, float from, float reach, float height, float dip, float thick, float offset, int candleOut)
        {
            var cups = new Vector3[arms];
            for (int i = 0; i < arms; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, (i + offset) * 360f / arms, 0f);
                float sunk = 0.035f + 0.035f * Mathf.Sin(i * 2.7f + arms);
                Vector3 At(float t, float up) => turn * V(0f, height + up - sunk * t * t * t, Mathf.Lerp(from, reach, t));
                Cord(s, Castle.Iron, new[] { At(0f, 0f), At(0.25f, -dip * 0.8f), At(0.5f, -dip), At(0.78f, -dip * 0.5f), At(0.97f, dip * 0.4f), At(1f, dip) }, t => Mathf.Lerp(thick, thick * 0.65f, t), 7);
                Vector3 cup = cups[i] = At(1f, dip);
                float high = 0.12f + 0.04f * Mathf.Sin(i * 1.9f);
                Round(s, Brass, cup, Vector3.up, H(0.015f, -0.02f), H(0.075f, 0.012f), H(0.08f, 0.024f), H(0.03f, 0.016f));
                Candle(s, cup + Vector3.up * 0.014f, high - 0.014f, 0.027f, i + arms);
                // A collar halfway, where the arm was forged together.
                Round(s, Brass, At(0.5f, -dip), turn * Vector3.forward, H(thick * 0.8f, -0.024f), H(thick * 1.4f, 0f), H(thick * 0.8f, 0.024f));
                Vector3 edge = cup + Quaternion.Euler(0f, i * 77f, 0f) * V(0f, 0.018f, 0.074f);
                float drip = 0.06f + 0.03f * Mathf.Sin(i * 3.1f);
                Round(s, Castle.Wax, edge + Vector3.down * drip, Vector3.up, H(0f, 0f), H(0.009f, 0.012f), H(0.006f, drip * 0.6f), H(0.014f, drip), H(0f, drip + 0.008f));
                foreach (Vector3 top in new[] { cup + Vector3.down * 0.03f, At(0.5f, -dip - thick) }) Drop(s, top, 0.13f);
                if (i != candleOut) Flame(bulbs, cup + Vector3.up * high);
            }
            return cups;
        }
        Vector3[] low = Tier(12, 0.14f, 1.3f, -4.62f, 0.2f, 0.034f, 0f, 8), high = Tier(6, 0.07f, 0.72f, -3.6f, 0.15f, 0.028f, 0.5f, -1);
        Vector3 hub = V(0f, -4.6f, 0f);
        foreach (int i in new[] { 1, 2, 6, 10 })
            for (int k = 0; k < 4; k++) Thread(s, Vector3.Lerp(hub, low[i], 0.97f - k * 0.08f), Vector3.Lerp(hub, low[i + 1], 0.97f - k * 0.08f), 0.08f - k * 0.008f, 0.0014f, 10);
        foreach (int i in new[] { 0, 2, 3, 5 }) Thread(s, low[i * 2], high[i], 0.12f, 0.0014f, 12);
        // Strings of glass between the low candles.
        for (int i = 0; i < low.Length; i++)
            for (int k = 1; k < 7; k++)
            {
                float t = k / 7f, size = 0.01f + 0.005f * Mathf.Sin(t * Mathf.PI);
                Round(s, Crystal, Vector3.Lerp(low[i], low[(i + 1) % low.Length], t) + Vector3.down * (0.03f + 0.56f * t * (1f - t) + size), Vector3.up, H(0f, 0f), H(size, size * 0.5f), H(size, size * 1.5f), H(0f, size * 2f));
            }
        foreach ((float radius, float y, int count) in new[] { (0.72f, -4.82f, 61), (0.4f, -3.75f, 41) })
        {
            var hoop = new Vector3[count];
            for (int i = 0; i < count; i++) hoop[i] = Quaternion.Euler(0f, i * 360f / (count - 1f), 0f) * V(0f, y, radius);
            s.Tube(Castle.Iron, hoop, t => 0.026f, 8);
        }
        for (int i = 0; i < 24; i++) Drop(s, Quaternion.Euler(0f, i * 15f + 7.5f, 0f) * V(0f, -4.84f, 0.72f), i % 2 == 0 ? 0.17f : 0.11f);
        model.Part("Frame", null, Vector3.zero, s);
        model.Part("Bulbs", null, Vector3.zero, bulbs);
        return model.Save();
    }

    // Cut glass keeps its edges.
    static void Drop(Sculpt s, Vector3 top, float length)
    {
        s.Lathe(Crystal, top + Vector3.down * length, Vector3.up, 8, H(0f, 0f), H(length * 0.12f, length * 0.14f), H(length * 0.17f, length * 0.3f), H(length * 0.07f, length * 0.62f), H(0.003f, length * 0.8f));
        Round(s, Crystal, top + Vector3.down * length * 0.8f, Vector3.up, H(0f, 0f), H(length * 0.07f, length * 0.05f), H(length * 0.07f, length * 0.12f), H(0f, length * 0.17f));
        s.Tube(OldBrass, 0.0015f, 4, top + Vector3.down * length * 0.65f, top);
    }
}
