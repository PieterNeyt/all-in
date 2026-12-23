using System.Collections.Generic;
using UnityEngine;

// The hills, the winding road and the castle hill in the middle (at 0, 0). The road comes from -z.
public static class Land
{
    public const float Top = 50f;
    const float Plateau = 58f, HillFoot = 175f, Cell = 6f, RoadHalf = 2.7f;
    const int Chunk = 16;
    static readonly Vector2 Low = new Vector2(-432f, -540f), High = new Vector2(432f, 324f);

    static readonly Vector2[] Bends =
    {
        new Vector2(0f, -500f), new Vector2(0f, -460f), new Vector2(0f, -400f), new Vector2(-4f, -345f), new Vector2(-34f, -297f), new Vector2(-30f, -245f), new Vector2(18f, -208f), new Vector2(62f, -170f),
        new Vector2(48f, -128f), new Vector2(-6f, -116f), new Vector2(-60f, -106f), new Vector2(-82f, -76f), new Vector2(-54f, -58f), new Vector2(-16f, -66f), new Vector2(0f, -52f), new Vector2(0f, -40f), new Vector2(0f, -25f),
    };

    static Vector3[] road;

    // A point every two metres.
    public static Vector3[] Road => road ??= MakeRoad();

    static Vector3[] MakeRoad()
    {
        var fine = new List<Vector2>();
        for (int i = 0; i < Bends.Length - 1; i++)
        {
            Vector2 a = Bends[Mathf.Max(i - 1, 0)], b = Bends[i], c = Bends[i + 1], d = Bends[Mathf.Min(i + 2, Bends.Length - 1)];
            for (int k = 0; k < 60; k++)
            {
                float t = k / 60f;
                fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
            }
        }
        fine.Add(Bends[Bends.Length - 1]);

        var even = new List<Vector2> { fine[0] };
        foreach (Vector2 point in fine)
            while ((point - even[even.Count - 1]).magnitude >= 2f) even.Add(Vector2.MoveTowards(even[even.Count - 1], point, 2f));

        // The road climbs evenly, it does not follow every bump.
        var points = new Vector3[even.Count];
        for (int i = 0; i < points.Length; i++)
        {
            float sum = 0f, weight = 0f;
            for (int k = -34; k <= 34; k++)
            {
                Vector2 near = even[Mathf.Clamp(i + k, 0, even.Count - 1)];
                float w = 35f - Mathf.Abs(k);
                sum += Hills(near.x, near.y) * w;
                weight += w;
            }
            points[i] = new Vector3(even[i].x, sum / weight, even[i].y);
        }
        return points;
    }

    static float Hills(float x, float z)
    {
        float Hill(float cx, float cz, float height, float size) => height * Mathf.Exp(-((x - cx) * (x - cx) + (z - cz) * (z - cz)) / (size * size));
        float away = Mathf.Sqrt(x * x + z * z);
        float rolling = Mathf.PerlinNoise(x * 0.012f + 40f, z * 0.012f + 40f) * 11f + Mathf.PerlinNoise(x * 0.05f + 9f, z * 0.05f + 9f) * 2.2f;
        float sides = Hill(-215f, -150f, 44f, 95f) + Hill(235f, -120f, 50f, 105f) + Hill(-330f, 90f, 70f, 120f) + Hill(320f, 140f, 78f, 130f) + Hill(0f, 300f, 40f, 120f) + Hill(160f, -330f, 22f, 80f) + Hill(-190f, -390f, 26f, 90f);
        return Mathf.Lerp(Top, rolling + sides, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Plateau, HillFoot, away)));
    }

    public static float ToRoad(float x, float z, out float height)
    {
        float nearest = float.MaxValue;
        height = 0f;
        foreach (Vector3 point in Road)
        {
            float distance = (point.x - x) * (point.x - x) + (point.z - z) * (point.z - z);
            if (distance >= nearest) continue;
            nearest = distance;
            height = point.y;
        }
        return Mathf.Sqrt(nearest);
    }

    public static float Height(float x, float z)
    {
        float distance = ToRoad(x, z, out float height);
        return Mathf.Lerp(height - 0.25f, Hills(x, z), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.5f, 24f, distance)));
    }

    public static GameObject Build()
    {
        Paint grass = Paint.Of("#7d7335", 0.05f), forest = Paint.Of("#7a4a22", 0.05f), rock = Paint.Of("#5b5550", 0.15f), track = Paint.Of("#b08f68", 0.08f), edge = Paint.Of("#8d6a42", 0.05f);
        var model = new Model("Land");
        int width = Mathf.RoundToInt((High.x - Low.x) / Cell), depth = Mathf.RoundToInt((High.y - Low.y) / Cell);
        var heights = new float[width + 3, depth + 3];
        for (int x = 0; x < width + 3; x++)
            for (int z = 0; z < depth + 3; z++) heights[x, z] = Height(Low.x + (x - 1) * Cell, Low.y + (z - 1) * Cell);

        // Pieces small enough to skip when they are out of sight.
        for (int cx = 0; cx < width; cx += Chunk)
            for (int cz = 0; cz < depth; cz += Chunk)
            {
                var piece = new Sculpt();
                int columns = Chunk + 1;
                for (int x = cx; x <= cx + Chunk; x++)
                    for (int z = cz; z <= cz + Chunk; z++)
                    {
                        var point = new Vector3(Low.x + x * Cell, heights[x + 1, z + 1], Low.y + z * Cell);
                        Vector3 normal = new Vector3(heights[x, z + 1] - heights[x + 2, z + 1], 2f * Cell, heights[x + 1, z] - heights[x + 1, z + 2]).normalized;
                        float away = new Vector2(point.x, point.z).magnitude;
                        Paint paint = normal.y < 0.8f ? rock : away < Plateau + 8f || ToRoad(point.x, point.z, out _) < 9f ? grass : forest;
                        piece.Add(point, normal, paint.Times(0.8f + 0.4f * Mathf.PerlinNoise(point.x * 0.09f + 5f, point.z * 0.09f + 5f)));
                    }
                for (int x = 0; x < Chunk; x++)
                    for (int z = 0; z < Chunk; z++)
                    {
                        int a = x * columns + z;
                        piece.Triangle(a, a + columns, a + columns + 1);
                        piece.Triangle(a, a + columns + 1, a + 1);
                    }
                model.Part($"Ground {cx / Chunk} {cz / Chunk}", null, Vector3.zero, piece);
            }

        // The road lies on top, with two worn tracks.
        (float x, float y, Paint paint)[] profile = { (-RoadHalf - 1.4f, -0.3f, grass), (-RoadHalf, 0f, edge), (-1f, -0.05f, track), (0f, 0.05f, edge), (1f, -0.05f, track), (RoadHalf, 0f, edge), (RoadHalf + 1.4f, -0.3f, grass) };
        const int length = 48;
        for (int start = 0; start < Road.Length - 1; start += length)
        {
            var piece = new Sculpt();
            int rows = Mathf.Min(length, Road.Length - 1 - start) + 1;
            for (int r = 0; r < rows; r++)
            {
                int i = start + r;
                Vector3 ahead = (Road[Mathf.Min(i + 1, Road.Length - 1)] - Road[Mathf.Max(i - 1, 0)]).normalized, right = Vector3.Cross(Vector3.up, ahead).normalized;
                foreach ((float x, float y, Paint paint) in profile) piece.Add(Road[i] + right * (x + Mathf.Sin(i * 0.7f + x) * 0.18f) + Vector3.up * y, Vector3.Cross(ahead, right), paint);
            }
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < profile.Length - 1; c++)
                {
                    int a = r * profile.Length + c;
                    piece.Triangle(a, a + profile.Length, a + profile.Length + 1);
                    piece.Triangle(a, a + profile.Length + 1, a + 1);
                }
            model.Part("Road " + start / length, null, Vector3.zero, piece);
        }

        // Mountains that are only an outline in the mist.
        foreach ((float away, float high, float seed) in new[] { (620f, 120f, 3f), (820f, 210f, 11f) })
        {
            var ridge = new Sculpt();
            ridge.Sheet(Paint.Of("#3b4450", 0.05f), (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, rough = Mathf.PerlinNoise(seed + Mathf.Cos(angle) * 3f + 5f, seed + Mathf.Sin(angle) * 3f + 5f) * 0.75f + Mathf.PerlinNoise(seed + Mathf.Cos(angle) * 14f + 20f, Mathf.Sin(angle) * 14f + 20f) * 0.4f;
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                return (outward * away + Vector3.up * (r < 0.5f ? -40f : high * rough), (Vector3.up * 0.4f - outward).normalized);
            }, 2, 150);
            model.Part("Ridge " + away, null, Vector3.zero, ridge);
        }
        return model.Save();
    }
}
