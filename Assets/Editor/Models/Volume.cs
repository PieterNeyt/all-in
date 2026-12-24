using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Soft volumes that melt together like clay and then get one smooth skin.
public class Volume
{
    enum Way { Join, Carve, Cut, Fold }

    readonly List<(Func<Vector3, float> distance, float melt, Way way)> parts = new List<(Func<Vector3, float>, float, Way)>();
    float softest;
    Vector3 min = Vector3.one * 100f, max = Vector3.one * -100f;

    void Grow(Vector3 point, float radius)
    {
        min = Vector3.Min(min, point - Vector3.one * radius);
        max = Vector3.Max(max, point + Vector3.one * radius);
    }

    public Volume Limb(Vector3 a, Vector3 b, float ra, float rb, float melt = 0.02f)
    {
        Grow(a, ra);
        Grow(b, rb);
        parts.Add((LimbShape(a, b, ra, rb), melt, Way.Join));
        return this;
    }

    public Volume Ball(Vector3 center, Vector3 radii, float melt = 0.02f, Quaternion? turn = null)
    {
        Grow(center, Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z)));
        parts.Add((BallShape(center, radii, turn), melt, Way.Join));
        return this;
    }

    public Volume Block(Vector3 center, Vector3 half, float round, float melt = 0.02f, Quaternion? turn = null)
    {
        Grow(center, half.magnitude);
        Quaternion back = Quaternion.Inverse(turn ?? Quaternion.identity);
        Vector3 inner = half - Vector3.one * round;
        parts.Add((p =>
        {
            Vector3 q = back * (p - center);
            q = new Vector3(Mathf.Abs(q.x), Mathf.Abs(q.y), Mathf.Abs(q.z)) - inner;
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - round;
        }, melt, Way.Join));
        return this;
    }

    // An oval ring around the y axis.
    public Volume Ring(Vector3 center, float x, float z, float thick, float melt = 0.02f, float flat = 1f)
    {
        Grow(center, Mathf.Max(x, z) + thick);
        parts.Add((p =>
        {
            Vector3 q = p - center;
            float around = new Vector2(q.x / x, q.z / z).magnitude;
            float away = around < 1e-4f ? Mathf.Min(x, z) : (around - 1f) * new Vector2(q.x, q.z).magnitude / around;
            return new Vector2(away, q.y / flat).magnitude - thick;
        }, melt, Way.Join));
        return this;
    }

    public Volume CarveBall(Vector3 center, Vector3 radii, float melt = 0.01f, Quaternion? turn = null)
    {
        parts.Add((BallShape(center, radii, turn), melt, Way.Carve));
        return this;
    }

    public Volume CarveLimb(Vector3 a, Vector3 b, float ra, float rb, float melt = 0.01f)
    {
        parts.Add((LimbShape(a, b, ra, rb), melt, Way.Carve));
        return this;
    }

    // Takes away everything on the side the arrow points to.
    public Volume Cut(Vector3 point, Vector3 away, float melt = 0.004f)
    {
        away.Normalize();
        parts.Add((p => Vector3.Dot(p - point, away), melt, Way.Cut));
        return this;
    }

    // Pushes the surface in by this many metres, or out below zero. Only for less than the cells of the skin.
    public Volume Fold(Func<Vector3, float> deep)
    {
        parts.Add((deep, 0f, Way.Fold));
        return this;
    }

    static Func<Vector3, float> LimbShape(Vector3 a, Vector3 b, float ra, float rb)
    {
        Vector3 along = b - a;
        float length = Mathf.Max(along.sqrMagnitude, 1e-9f);
        return p =>
        {
            float t = Mathf.Clamp01(Vector3.Dot(p - a, along) / length);
            return (p - a - along * t).magnitude - Mathf.Lerp(ra, rb, t);
        };
    }

    static Func<Vector3, float> BallShape(Vector3 center, Vector3 radii, Quaternion? turn)
    {
        Quaternion back = Quaternion.Inverse(turn ?? Quaternion.identity);
        return p =>
        {
            Vector3 q = back * (p - center);
            var a = new Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z);
            var b = new Vector3(a.x / radii.x, a.y / radii.y, a.z / radii.z);
            float outside = a.magnitude, slope = b.magnitude;
            return slope < 1e-5f ? -Mathf.Min(radii.x, Mathf.Min(radii.y, radii.z)) : outside * (outside - 1f) / slope;
        };
    }

    static float Melt(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (a - b) / k);
        return Mathf.Lerp(a, b, h) - k * h * (1f - h);
    }

    public float At(Vector3 p)
    {
        float distance = parts[0].distance(p);
        for (int i = 1; i < parts.Count; i++)
        {
            float other = parts[i].distance(p);
            distance = parts[i].way switch
            {
                Way.Join => Melt(distance, other, parts[i].melt),
                Way.Carve => -Melt(-distance, other, parts[i].melt),
                Way.Fold => distance + other,
                _ => -Melt(-distance, -other, Mathf.Max(parts[i].melt, softest)),
            };
        }
        return distance;
    }

    public Vector3 Normal(Vector3 p)
    {
        const float e = 0.0015f;
        return new Vector3(
            At(p + Vector3.right * e) - At(p - Vector3.right * e),
            At(p + Vector3.up * e) - At(p - Vector3.up * e),
            At(p + Vector3.forward * e) - At(p - Vector3.forward * e)).normalized;
    }

    // Where a ray first touches the surface: to put eyes, mouths and buttons on it.
    public Vector3 Touch(Vector3 from, Vector3 direction)
    {
        direction.Normalize();
        float travelled = 0f;
        for (int i = 0; i < 800 && travelled < 3f; i++)
        {
            float distance = At(from + direction * travelled);
            if (distance < 0.0004f) return from + direction * travelled;
            travelled += Mathf.Max(distance * 0.6f, 0.0003f);
        }
        throw new InvalidOperationException($"Nothing to touch from {from} towards {direction}.");
    }

    // Surface nets: one vertex in every cell the surface passes through. Place and turn move the finished skin.
    public void Skin(Sculpt sculpt, Paint paint, float cell, Vector3 place = default, Quaternion? turn = null)
    {
        cell *= Model.ForFilm ? 0.5f : 0.65f;
        softest = cell;
        Quaternion rotation = turn ?? Quaternion.identity;
        Vector3 low = min - Vector3.one * cell * 2.5f, size = max - min + Vector3.one * cell * 5f;
        int nx = Mathf.CeilToInt(size.x / cell) + 1, ny = Mathf.CeilToInt(size.y / cell) + 1, nz = Mathf.CeilToInt(size.z / cell) + 1;
        Vector3 Corner(int x, int y, int z) => low + new Vector3(x, y, z) * cell;
        var field = new float[nx, ny, nz];
        Parallel.For(0, nx, x =>
        {
            for (int y = 0; y < ny; y++)
                for (int z = 0; z < nz; z++) field[x, y, z] = At(Corner(x, y, z));
        });

        var index = new int[nx, ny, nz];
        for (int x = 0; x < nx - 1; x++)
            for (int y = 0; y < ny - 1; y++)
                for (int z = 0; z < nz - 1; z++)
                {
                    Vector3 sum = Vector3.zero;
                    int crossings = 0;
                    void Edge(int ax, int ay, int az, int bx, int by, int bz)
                    {
                        float a = field[x + ax, y + ay, z + az], b = field[x + bx, y + by, z + bz];
                        if (a < 0f == b < 0f) return;
                        sum += Vector3.Lerp(Corner(x + ax, y + ay, z + az), Corner(x + bx, y + by, z + bz), a / (a - b));
                        crossings++;
                    }
                    for (int u = 0; u < 2; u++)
                        for (int v = 0; v < 2; v++)
                        {
                            Edge(0, u, v, 1, u, v);
                            Edge(u, 0, v, u, 1, v);
                            Edge(u, v, 0, u, v, 1);
                        }
                    index[x, y, z] = crossings == 0 ? -1 : sculpt.Add(place + rotation * (sum / crossings), rotation * Normal(sum / crossings), paint);
                }

        void Face(int a, int b, int c, int d)
        {
            sculpt.Triangle(a, b, c);
            sculpt.Triangle(a, c, d);
        }
        for (int x = 1; x < nx - 1; x++)
            for (int y = 1; y < ny - 1; y++)
                for (int z = 1; z < nz - 1; z++)
                {
                    bool inside = field[x, y, z] < 0f;
                    if (inside != field[x + 1, y, z] < 0f) Face(index[x, y, z], index[x, y - 1, z], index[x, y - 1, z - 1], index[x, y, z - 1]);
                    if (inside != field[x, y + 1, z] < 0f) Face(index[x, y, z], index[x - 1, y, z], index[x - 1, y, z - 1], index[x, y, z - 1]);
                    if (inside != field[x, y, z + 1] < 0f) Face(index[x, y, z], index[x - 1, y, z], index[x - 1, y - 1, z], index[x, y - 1, z]);
                }
    }
}
