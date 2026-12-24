using System;
using System.Linq;
using UnityEngine;
using static Stonework;

// What the rooms tell without words: somebody was pulled over the floor, and who did it.
public static class Dragged
{
    static readonly Paint Blood = Paint.Of("#1c0504", 0.14f);

    // Three ragged streaks along a line on the floor, wide where it begins and thin where it ends. Height: how high the floor lies there.
    public static void Trail(Sculpt s, float half, Func<Vector2, float> height, params Vector2[] line)
    {
        const int steps = 4;
        Vector2 On(float t)
        {
            float at = Mathf.Clamp(t, 0f, line.Length - 1.001f);
            int i = (int)at;
            float part = Mathf.SmoothStep(0f, 1f, at - i);
            return Vector2.Lerp(line[i], line[i + 1], Mathf.Lerp(at - i, part, 0.5f));
        }
        int pieces = (line.Length - 1) * steps;
        foreach ((float aside, float wide, int what) in new[] { (-0.15f, 0.62f, 1), (0.72f, 0.14f, 2), (-0.95f, 0.1f, 3) })
        {
            (Vector3 left, Vector3 right) Edge(int i)
            {
                float t = i / (float)steps, thin = 1f - 0.6f * i / pieces;
                Vector2 at = On(t), along = (On(t + 0.2f) - On(t - 0.2f)).normalized, across = H(along.y, -along.x);
                float Ragged(int side) => 0.45f + 0.75f * Own(V(at.x, side, at.y), 40 + what);
                Vector2 a = at + across * (half * thin * (aside - wide * Ragged(0))), b = at + across * (half * thin * (aside + wide * Ragged(1)));
                if (i == pieces) a = b = at + across * (half * thin * aside);
                return (V(a.x, height(a), a.y), V(b.x, height(b), b.y));
            }
            for (int i = 0; i < pieces; i++)
            {
                (Vector3 a, Vector3 b) = Edge(i);
                (Vector3 c, Vector3 d) = Edge(i + 1);
                // The thin ones let go now and then.
                if (what > 1 && Own(a, 45) < 0.4f) continue;
                Paint paint = Blood.Times(0.75f + 0.5f * Own(a, 44));
                if (i == pieces - 1) Flat(s, paint, Vector3.up, a, b, c);
                else Flat(s, paint, Vector3.up, a, b, d, c);
            }
        }
    }

    // Him, in flat pieces: one high without his horns, the origin between his feet.
    public static readonly Vector2[][] Horned = new[]
    {
        new[] { H(0.02f, 0f), H(0.075f, 0f), H(0.075f, 0.5f), H(0.005f, 0.5f) },
        new[] { H(0.13f, 0.82f), H(0.09f, 0.76f), H(0.15f, 0.5f), H(0.18f, 0.5f) },
        new[] { H(0.15f, 0.5f), H(0.18f, 0.5f), H(0.19f, 0.4f), H(0.165f, 0.33f) },
        new[] { H(0.02f, 0.98f), H(0.065f, 0.95f), H(0.11f, 1.05f), H(0.075f, 1.04f) },
        new[] { H(0.075f, 1.04f), H(0.11f, 1.05f), H(0.085f, 1.18f) },
    }.SelectMany(p => new[] { p, p.Select(c => H(-c.x, c.y)).ToArray() }).Concat(new[]
    {
        new[] { H(-0.07f, 0.46f), H(0.07f, 0.46f), H(0.13f, 0.82f), H(0.05f, 0.86f), H(-0.05f, 0.86f), H(-0.13f, 0.82f) },
        new[] { H(-0.045f, 0.84f), H(0.045f, 0.84f), H(0.07f, 0.93f), H(0.045f, 1f), H(-0.045f, 1f), H(-0.07f, 0.93f) },
    }).ToArray();
}
