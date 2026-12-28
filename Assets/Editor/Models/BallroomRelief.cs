using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// What stands out from the walls of the ballroom: mouldings, half columns, frames, swags. Round where somebody walks past it, plain where it is high.
public static class BallroomRelief
{
    // A moulding: x across it, y how far it stands out. The first end is on the right of the way the path goes.
    public static readonly Vector2[] Fine = { H(-0.022f, 0f), H(-0.02f, 0.01f), H(-0.011f, 0.014f), H(-0.004f, 0.022f), H(0.006f, 0.024f), H(0.014f, 0.017f), H(0.018f, 0.007f), H(0.022f, 0f) };
    public static readonly Vector2[] Rail = { H(-0.075f, 0f), H(-0.07f, 0.02f), H(-0.05f, 0.026f), H(-0.034f, 0.042f), H(-0.012f, 0.05f), H(0.006f, 0.062f), H(0.026f, 0.064f), H(0.038f, 0.052f), H(0.042f, 0f) };
    public static readonly Vector2[] Skirting = { H(-0.1f, 0.036f), H(0.05f, 0.036f), H(0.058f, 0.03f), H(0.066f, 0.018f), H(0.08f, 0.014f), H(0.09f, 0f) };
    public static readonly Vector2[] Cornice = { H(-0.2f, 0f), H(-0.19f, 0.03f), H(-0.14f, 0.04f), H(-0.12f, 0.07f), H(-0.03f, 0.075f), H(-0.02f, 0.13f), H(0.04f, 0.15f), H(0.09f, 0.2f), H(0.13f, 0.26f), H(0.19f, 0.28f), H(0.2f, 0f) };
    public static readonly Vector2[] Frame = { H(-0.085f, 0f), H(-0.082f, 0.028f), H(-0.066f, 0.042f), H(-0.05f, 0.036f), H(-0.036f, 0.05f), H(-0.008f, 0.07f), H(0.02f, 0.066f), H(0.04f, 0.045f), H(0.05f, 0.05f), H(0.06f, 0.044f), H(0.066f, 0.015f) };

    // Along a path on the wall. Sharp corners are mitred, and where the path bends a little it is round.
    public static void Run(Sculpt s, Paint paint, WallFace f, Vector2[] path, bool isClosed, Vector2[] profile)
    {
        int count = isClosed ? path.Length : path.Length - 1, wide = profile.Length;
        Vector2 Aside(int i)
        {
            Vector2 a = path[i % path.Length], b = path[(i + 1) % path.Length], way = H(b.x - a.x, b.y - a.y).normalized;
            return H(-way.y, way.x);
        }
        // The next or the one before, and at an open end itself.
        int Beside(int i, int by) => isClosed ? (i + by + count) % count : i + by < 0 || i + by >= count ? i : i + by;
        for (int i = 0; i < count; i++)
        {
            int first = s.Count;
            foreach (int end in new[] { 0, 1 })
            {
                Vector2 own = Aside(i), other = Aside(Beside(i, end * 2 - 1)), at = path[(i + end) % path.Length];
                float dot = Vector2.Dot(own, other);
                Vector2 mitre = (own + other) / (1f + dot), looks = dot > 0.8f ? (own + other).normalized : own;
                for (int k = 0; k < wide; k++)
                {
                    Vector2 along = profile[Mathf.Min(k + 1, wide - 1)] - profile[Mathf.Max(k - 1, 0)], normal = H(-along.y, along.x).normalized;
                    Vector2 place = at + mitre * profile[k].x;
                    s.Add(f.At(place.x, place.y, profile[k].y), (f.Right * looks.x * normal.x + f.Up * looks.y * normal.x + f.Out * normal.y).normalized, paint);
                }
            }
            for (int k = 0; k < wide - 1; k++)
            {
                s.Triangle(first + k, first + wide + k, first + wide + k + 1);
                s.Triangle(first + k, first + wide + k + 1, first + k + 1);
            }
        }
    }

    public static Vector2[] Box(float u0, float u1, float v0, float v1) => new[] { H(u0, v0), H(u1, v0), H(u1, v1), H(u0, v1) };

    // From the left foot over a round head to the right one.
    public static Vector2[] Arched(float u, float half, float low, float spring, float rise, int steps) =>
        Enumerable.Range(0, steps + 1).Select(i => Mathf.PI * (1f - i / (float)steps)).Select(a => H(u + half * Mathf.Cos(a), spring + rise * Mathf.Sin(a))).Prepend(H(u - half, low)).Append(H(u + half, low)).ToArray();

    // A raised field with a slope around it, in a fine frame.
    public static void Panel(Sculpt s, Paint wood, Paint edge, WallFace f, float u0, float u1, float v0, float v1)
    {
        Run(s, edge, f, Box(u0, u1, v0, v1), true, Fine);
        const float slope = 0.045f, gap = 0.05f, high = 0.018f;
        Vector2[] low = Box(u0 + gap, u1 - gap, v0 + gap, v1 - gap), top = Box(u0 + gap + slope, u1 - gap - slope, v0 + gap + slope, v1 - gap - slope);
        Flat(s, wood, f.Out, top.Select(p => f.At(p.x, p.y, high)).ToArray());
        for (int i = 0; i < 4; i++)
        {
            int k = (i + 1) % 4;
            Vector3 way = f.Out * 2.4f + (i % 2 == 0 ? f.Up * (i - 1) : f.Right * (2 - i));
            Flat(s, wood, way, f.At(low[i].x, low[i].y), f.At(low[k].x, low[k].y), f.At(top[k].x, top[k].y, high), f.At(top[i].x, top[i].y, high));
        }
    }

    // A half round column with grooves, on a foot, below a capital with leaves. From: how much of its plaster fell off, or 0.
    public static void Column(Sculpt s, Paint stone, Paint gilt, Paint bare, WallFace f, float u, float low, float top, bool isBroken)
    {
        const float wide = 0.165f;
        const int flutes = 11, per = 6;
        float foot = low + 0.46f, neck = top - 0.5f;
        Vector3 At(float a, float far, float v) => f.At(u - far * Mathf.Cos(a), v, far * Mathf.Sin(a) + 0.02f);
        Vector3 Way(float a) => f.Out * Mathf.Sin(a) - f.Right * Mathf.Cos(a);
        // Where it broke, the plaster is gone down to the brick.
        float Gone(float a, float v) => isBroken ? Mathf.SmoothStep(0f, 1f, (0.42f - Mathf.Abs(v - low - 2.55f) - 0.24f * Mathf.Abs(a - 1.1f) + 0.35f * (Field(V(a, v, u), 0.23f, 771) - 0.5f)) / 0.02f) : 0f;
        // Most rows lie where it broke.
        float High(float r) => !isBroken ? Mathf.Lerp(foot, neck, r) : r < 0.06f ? Mathf.Lerp(foot, low + 1.75f, r / 0.06f) : r > 0.94f ? Mathf.Lerp(low + 3.3f, neck, (r - 0.94f) / 0.06f) : Mathf.Lerp(low + 1.75f, low + 3.3f, (r - 0.06f) / 0.88f);
        int first = s.Count;
        s.Sheet(stone, (r, c) =>
        {
            float a = c * Mathf.PI, v = High(r), groove = Mathf.Pow(Mathf.Abs(Mathf.Sin(c * flutes * Mathf.PI)), 0.7f), swell = 1f - 0.13f * Mathf.Pow((v - foot) / (neck - foot), 2f);
            float slope = Mathf.Cos(c * flutes * Mathf.PI) * 0.75f * (Mathf.Sin(c * flutes * Mathf.PI) > 0f ? 1f : -1f) * groove;
            float gone = Gone(a, v), far = Mathf.Lerp((wide - 0.017f * groove) * swell, wide * 0.72f + 0.014f * Own(V(Mathf.Round(a * 7f), Mathf.Round(v * 13f), 0f), 772), gone);
            Vector3 aside = f.Out * Mathf.Cos(a) + f.Right * Mathf.Sin(a);
            return (At(a, far, v), (Way(a) + aside * slope * (1f - gone)).normalized);
        }, isBroken ? 51 : 7, flutes * per + 1);
        if (isBroken) s.Shade(first, (at, way, color) =>
        {
            Vector3 own = at - f.At(u, 0f, 0.02f);
            float a = Mathf.Atan2(Vector3.Dot(own, f.Out), -Vector3.Dot(own, f.Right)), gone = Gone(a, at.y);
            bool isJoint = Mathf.Repeat(at.y, 0.085f) < 0.02f;
            return Color.Lerp(color, (isJoint ? bare.Times(0.45f) : bare).Color, gone);
        });
        Turned(s, stone, f, u, low, 28, H(0.24f, 0f), H(0.24f, 0.16f), H(0.225f, 0.17f), H(0.232f, 0.2f), H(0.226f, 0.235f), H(0.2f, 0.25f), H(0.186f, 0.275f), H(0.188f, 0.3f), H(0.204f, 0.315f), H(0.212f, 0.345f), H(0.202f, 0.375f), H(0.178f, 0.385f), H(0.172f, 0.41f), H(wide, 0.47f));
        Turned(s, gilt, f, u, neck, 28, H(0.146f, -0.02f), H(0.162f, -0.01f), H(0.166f, 0.012f), H(0.158f, 0.032f), H(0.142f, 0.036f), H(0.142f, 0.13f), H(0.15f, 0.24f), H(0.176f, 0.33f), H(0.21f, 0.37f), H(0.215f, 0.4f));
        Block(s, gilt, f, u - 0.25f, u + 0.25f, neck + 0.4f, neck + 0.5f, 0f, 0.26f, 0.02f);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 5 - row; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / (5 - row);
                Leaf(s, gilt, At(a, 0.146f + 0.004f * row, neck + 0.035f), Way(a), 0.18f + 0.13f * row, 0.052f);
            }
        foreach (float side in Sides) Scroll(s, gilt, f.At(u + side * 0.2f, neck + 0.345f, 0.17f), f.Right * side, f.Up, 0.052f, 0.016f, 12, 7);
    }

    // As a lathe, but only the half that comes out of the wall.
    static void Turned(Sculpt s, Paint paint, WallFace f, float u, float v, int sides, params Vector2[] profile)
    {
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1];
            Vector2 Slope(int k) => H(profile[k + 1].y - profile[k].y, profile[k].x - profile[k + 1].x).normalized;
            Vector2 Near(int k, int other) => other >= 0 && other < profile.Length - 1 && Vector2.Dot(Slope(k), Slope(other)) > 0.6f ? (Slope(k) + Slope(other)).normalized : Slope(k);
            Vector2 low = Near(i, i - 1), high = Near(i, i + 1);
            s.Sheet(paint, (r, c) =>
            {
                float angle = c * Mathf.PI;
                Vector2 p = r < 0.5f ? a : b, n = r < 0.5f ? low : high;
                Vector3 way = f.Out * Mathf.Sin(angle) - f.Right * Mathf.Cos(angle);
                return (f.At(u, v + p.y, 0.02f) + way * p.x, way * n.x + f.Up * n.y);
            }, 2, sides / 2 + 1);
        }
    }

    // It grows up along the thing it is on and bows over at its tip.
    public static void Leaf(Sculpt s, Paint paint, Vector3 foot, Vector3 outward, float high, float wide)
    {
        Vector3 aside = Vector3.Cross(Vector3.up, outward).normalized;
        s.Sheet(paint, (r, c) =>
        {
            float x = c * 2f - 1f, over = Mathf.Clamp01((r - 0.6f) / 0.4f);
            float w = wide * Mathf.Sin(Mathf.Pow(r * 0.94f + 0.06f, 0.7f) * Mathf.PI) * (1f + 0.16f * Mathf.Sin(r * 21f));
            Vector3 at = foot + Vector3.up * (high * (Mathf.Min(r, 0.8f) - 0.28f * over * over * 0.5f)) + outward * (0.012f + 0.1f * high + 0.3f * high * over * over + 0.012f * (1f - x * x) - 0.006f * Mathf.Cos(x * 9f)) + aside * w * x;
            return (at, (outward + aside * x * 0.7f + Vector3.up * (over * 1.6f - 0.1f)).normalized);
        }, 9, 7);
    }

    // A volute: from its outside to its eye.
    public static void Scroll(Sculpt s, Paint paint, Vector3 middle, Vector3 right, Vector3 up, float size, float thick, int steps, int sides, float turns = 1.6f, float begin = 1.57f)
    {
        Vector3[] path = Enumerable.Range(0, steps + 1).Select(i => i / (float)steps).Select(t => middle + (right * Mathf.Cos(begin - t * turns * 2f * Mathf.PI) + up * Mathf.Sin(begin - t * turns * 2f * Mathf.PI)) * size * Mathf.Lerp(1f, 0.16f, t)).ToArray();
        Lean.Cord(s, paint, path, t => thick * Mathf.Lerp(1f, 0.55f, t), sides);
        DrugParts.Egg(s, paint, middle, Vector3.one * thick * 1.25f, null, 5, 8);
    }

    // A shell between two scrolls and leaves, on top of a frame or over a door.
    public static void Crest(Sculpt s, Paint paint, WallFace f, float u, float v, float d, float size)
    {
        s.Sheet(paint, (r, c) =>
        {
            float a = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, c), rib = Mathf.Abs(Mathf.Sin(c * 7f * Mathf.PI)), far = size * r * (0.86f + 0.14f * rib);
            float stands = d + size * (0.12f + 0.3f * Mathf.Sin(r * Mathf.PI * 0.62f) + 0.07f * rib * r);
            Vector3 way = f.Right * Mathf.Cos(a) + f.Up * Mathf.Sin(a);
            return (f.At(u, v, stands) + way * far, (f.Out + way * (r - 0.45f) * 0.9f + Vector3.Cross(way, f.Out) * 0.5f * Mathf.Cos(c * 7f * Mathf.PI) * r).normalized);
        }, 6, 36);
        DrugParts.Egg(s, paint, f.At(u, v - size * 0.08f, d + size * 0.2f), Vector3.one * size * 0.2f, null, 7, 12);
        foreach (float side in Sides)
        {
            Scroll(s, paint, f.At(u + side * size * 1.25f, v + size * 0.02f, d + size * 0.14f), f.Right * side, f.Up, size * 0.42f, size * 0.11f, 20, 8);
            Vector3[] vine = Enumerable.Range(0, 9).Select(i => i / 8f).Select(t => f.At(u + side * size * (1.3f + 1.7f * t), v + size * (-0.36f - 0.5f * t + 0.22f * Mathf.Sin(t * 5.5f)), d + size * 0.1f)).ToArray();
            Lean.Cord(s, paint, vine, t => size * Mathf.Lerp(0.09f, 0.02f, t), 7);
            for (int i = 2; i < 8; i += 2) DrugParts.Egg(s, paint, vine[i] + f.Up * size * (i % 4 == 0 ? 0.14f : -0.13f), V(size * 0.13f, size * 0.09f, size * 0.09f), null, 5, 8);
        }
    }

    // Cloth that hangs between two places, in folds that run from the one to the other.
    public static void Swag(Sculpt s, Paint cloth, Vector3 from, Vector3 to, Vector3 outward, float falls, int seed)
    {
        Vector3 At(float r, float c)
        {
            float bow = Mathf.Max(0f, Mathf.Sin(c * Mathf.PI)), ply = Mathf.Sin(r * 6f * Mathf.PI + 0.7f * Mathf.Sin(c * 5f + seed)) * 0.055f * (0.35f + 0.65f * bow);
            return Vector3.Lerp(from, to, c) + Vector3.down * (r * (0.16f + falls * Mathf.Pow(bow, 0.8f)) + 0.06f * bow) + outward * (0.05f + 0.12f * bow * Mathf.Sin(r * Mathf.PI * 0.85f) + ply);
        }
        HallFurniture.Soft(s, cloth, 25, 17, At, (r, c) => 0.72f + 0.35f * Mathf.Sin(r * 6f * Mathf.PI + 0.7f * Mathf.Sin(c * 5f + seed)));
        HallFurniture.Soft(s, cloth.Times(0.4f), 9, 9, (r, c) => At(r, 1f - c) - outward * 0.012f, (r, c) => 1f);
    }

    // A heavy curtain from its rail to the floor, held together by a cord. Held: how high the cord is.
    public static void Drape(Sculpt s, Paint cloth, Paint cord, Vector3 top, Vector3 right, Vector3 outward, float wide, float high, float held, float to, int seed)
    {
        const int folds = 9;
        Vector3 At(float r, float c)
        {
            float down = r * high, near = Mathf.Exp(-Mathf.Pow((high - down - held) / 0.62f, 2f)), size = wide * Mathf.Lerp(1f, 0.3f, near), shift = to * wide * 0.36f * near;
            float a = c * folds * 2f * Mathf.PI + 0.5f * Mathf.Sin(r * 5f + seed), deep = Mathf.Lerp(0.085f, 0.05f, near) * (0.75f + 0.25f * Mathf.Sin(c * 23f + seed));
            // The hem lies on the floor in one place and is torn off in the other.
            float torn = r > 0.9f ? (r - 0.9f) * 10f * 0.22f * Own(V(Mathf.Round(c * 40f), seed, 0f), 773) : 0f;
            return top + right * ((c - 0.5f) * size + shift + 0.018f * Mathf.Cos(a)) + Vector3.down * (down - torn) + outward * (0.09f + deep * Mathf.Sin(a) + 0.05f * near * Mathf.Sin(c * Mathf.PI));
        }
        int first = s.Count;
        HallFurniture.Soft(s, cloth, 23, folds * 8 + 1, At, (r, c) => 0.62f + 0.42f * Mathf.Sin(c * folds * 2f * Mathf.PI + 0.5f * Mathf.Sin(r * 5f + seed)));
        HallFurniture.Soft(s, cloth.Times(0.35f), 9, folds * 4 + 1, (r, c) => At(r, 1f - c) - outward * 0.008f, (r, c) => 1f);
        s.Shade(first, (at, way, color) => Color.Lerp(color, new Color(0.03f, 0.026f, 0.021f), 0.7f * Mathf.Clamp01(1f - at.y / 1.1f) * (0.4f + Field(at, 0.3f, 774))));
        Vector3 middle = top + Vector3.down * (high - held) + right * (to * wide * 0.36f) + outward * 0.1f;
        for (int k = 0; k < 2; k++)
            Lean.Cord(s, cord, Enumerable.Range(0, 25).Select(i => i * Mathf.PI / 12f).Select(a => middle + right * Mathf.Cos(a) * wide * 0.185f + outward * Mathf.Sin(a) * 0.15f + Vector3.up * (0.028f * k + 0.03f * Mathf.Cos(a))).ToArray(), _ => 0.015f, 7);
        // A tassel.
        Vector3 hangs = middle + outward * 0.16f;
        s.Lathe(cord, hangs + Vector3.down * 0.36f, Vector3.up, 14, H(0f, 0f), H(0.034f, 0.002f), H(0.028f, 0.12f), H(0.018f, 0.17f), H(0.03f, 0.19f), H(0.034f, 0.215f), H(0.022f, 0.245f), H(0.009f, 0.255f), H(0.009f, 0.36f));
    }
}
