using System.Linq;
using UnityEngine;
using static Stonework;

// Frames, cornices, rails and beams: one profile drawn along a line on a face.
public static class Moulding
{
    // A corner sharper than this, as a cosine, keeps its edge.
    const float Smooth = 0.86f;

    // Line: in u and v of the face. Profile: x to the left of the way the line goes, y out of the face, walked so that its outside is on the left as well.
    public static void Along(Sculpt s, Paint paint, WallFace f, Vector2[] line, Vector2[] profile, bool isClosed = false)
    {
        int count = line.Length, pieces = isClosed ? count : count - 1;
        Vector2 Way(int i) => (line[(i + 1) % count] - line[i % count]).normalized;
        Vector2 Left(Vector2 way) => H(-way.y, way.x);
        // Where two pieces meet both reach as far as their corner.
        Vector2 Corner(Vector2 one, Vector2 other)
        {
            Vector2 middle = (Left(one) + Left(other)).normalized;
            return middle * (1f / Mathf.Max(0.3f, Vector2.Dot(middle, Left(one))));
        }
        Vector2 Turned(Vector2 one, Vector2 other) => Vector2.Dot(one, other) > Smooth ? (Left(one) + Left(other)).normalized : Left(one);
        Vector2 Side(int k)
        {
            Vector2 along = profile[k + 1] - profile[k];
            return H(-along.y, along.x).normalized;
        }
        for (int i = 0; i < pieces; i++)
        {
            Vector2 way = Way(i), before = isClosed || i > 0 ? Way((i + count - 1) % count) : way, after = isClosed || i < pieces - 1 ? Way(i + 1) : way;
            Vector2[] at = { line[i], line[(i + 1) % count] }, across = { Corner(before, way), Corner(way, after) }, seen = { Turned(way, before), Turned(way, after) };
            for (int k = 0; k < profile.Length - 1; k++)
            {
                int first = s.Count;
                for (int end = 0; end < 2; end++)
                    for (int edge = 0; edge < 2; edge++)
                    {
                        Vector2 p = profile[k + edge], place = at[end] + across[end] * p.x, side = Side(k);
                        int beside = k + edge * 2 - 1;
                        if (beside >= 0 && beside < profile.Length - 1 && Vector2.Dot(side, Side(beside)) > 0.7f) side = (side + Side(beside)).normalized;
                        Vector2 aside = seen[end] * side.x;
                        s.Add(f.At(place.x, place.y, p.y), (f.Right * aside.x + f.Up * aside.y + f.Out * side.y).normalized, paint);
                    }
                s.Triangle(first, first + 1, first + 3);
                s.Triangle(first, first + 3, first + 2);
            }
        }
    }

    // A closed profile with rounded corners, for boards and beams: half as wide, from this depth to that one.
    public static Vector2[] Rounded(float half, float low, float high, float round, int steps = 3)
    {
        Vector2[] centers = { H(-half + round, high - round), H(half - round, high - round), H(half - round, low + round), H(-half + round, low + round) };
        var points = centers.SelectMany((c, i) => Enumerable.Range(0, steps + 1).Select(n => (270f + 90f * i + 90f * n / steps) * Mathf.Deg2Rad).Select(a => c + H(Mathf.Sin(a), Mathf.Cos(a)) * round)).ToList();
        points.Add(points[0]);
        return points.ToArray();
    }
}
