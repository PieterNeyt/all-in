using UnityEngine;

// How a sound gets from its place to the ear: straight, past a corner, or through the doorways of the castle.
public static class Ways
{
    // The hole between two rooms. Middle is on the floor.
    public struct Gap
    {
        public int A, B;
        public Vector3 Middle, Right;
        public float Wide, High;
        // 0 is open, 1 is shut.
        public float Shut;
    }

    public struct Way
    {
        // Where it seems to come from, and how far it went.
        public Vector3 From;
        public float Length;
        // 0 is in the open, 1 is behind a shut door.
        public float Behind;
    }

    public const float Corner = 0.4f, Wall = 1.6f, Bends = 0.6f;
    // Metres that somebody would rather walk around than go through a shut door.
    const float ShutCost = 8f;

    static readonly float[] cost = new float[64];
    static readonly int[] through = new int[64];
    static readonly Vector3[] points = new Vector3[66];

    // Only for a sound that is not in plain sight. Here and there are rooms, below 0 when nobody knows.
    // Left is what one time Behind leaves of the loudness.
    public static Way Find(Vector3 ear, int here, Vector3 place, int there, Gap[] gaps, int rooms, float left)
    {
        float straight = (place - ear).magnitude;
        if (here < 0 || there < 0) return new Way { From = place, Length = straight, Behind = 1f };
        if (here == there) return new Way { From = place, Length = straight, Behind = Corner };
        var wall = new Way { From = place, Length = straight, Behind = Wall };
        if (!Walk(ear, here, place, there, gaps, rooms)) return wall;

        // From the ear to the sound, every time through the nearest point of the opening.
        int count = 1;
        points[0] = ear;
        float shut = 0f;
        for (int room = here; room != there; count++)
        {
            Gap gap = gaps[through[room]];
            room = gap.A == room ? gap.B : gap.A;
            points[count] = room == there ? place : Centre(gaps[through[room]]);
            points[count] = Nearest(gap, points[count - 1], points[count]);
            shut += gap.Shut;
        }
        points[count] = place;
        float length = 0f, turned = 0f;
        for (int i = 1; i <= count; i++)
        {
            length += (points[i] - points[i - 1]).magnitude;
            if (i < count) turned += Vector3.Angle(points[i] - points[i - 1], points[i + 1] - points[i]);
        }
        // In the doorway itself you hear what is behind it.
        Vector3 from = Vector3.Lerp(points[2], points[1], (points[1] - ear).magnitude / 0.7f);
        var way = new Way { From = from, Length = length, Behind = shut + turned / 180f * Bends };
        return Loud(way, left) > Loud(wall, left) ? way : wall;
    }

    static float Loud(Way way, float left) => Mathf.Pow(left, way.Behind) / Mathf.Max(1f, way.Length);

    static Vector3 Centre(Gap gap) => gap.Middle + Vector3.up * (gap.High / 2f);

    // From the sound back to the ear, so that every room knows which gap is its next.
    static bool Walk(Vector3 ear, int here, Vector3 place, int there, Gap[] gaps, int rooms)
    {
        for (int i = 0; i < rooms; i++) (cost[i], through[i]) = (float.PositiveInfinity, -1);
        cost[there] = 0f;
        for (bool isBetter = true; isBetter;)
        {
            isBetter = false;
            for (int g = 0; g < gaps.Length; g++)
                for (int side = 0; side < 2; side++)
                {
                    int from = side == 0 ? gaps[g].A : gaps[g].B, to = side == 0 ? gaps[g].B : gaps[g].A;
                    if (from < 0 || to < 0 || float.IsInfinity(cost[from])) continue;
                    Vector3 middle = Centre(gaps[g]);
                    float next = cost[from] + (middle - (from == there ? place : Centre(gaps[through[from]]))).magnitude + gaps[g].Shut * ShutCost + (to == here ? (middle - ear).magnitude : 0f);
                    if (next >= cost[to] - 0.001f) continue;
                    (cost[to], through[to], isBetter) = (next, g, true);
                }
        }
        return through[here] >= 0;
    }

    static Vector3 Nearest(Gap gap, Vector3 from, Vector3 to)
    {
        const float Edge = 0.2f;
        Vector3 outward = Vector3.Cross(Vector3.up, gap.Right), way = to - from;
        float along = Vector3.Dot(way, outward), t = Mathf.Abs(along) < 0.001f ? 0.5f : Mathf.Clamp01(Vector3.Dot(gap.Middle - from, outward) / along);
        Vector3 off = from + way * t - gap.Middle;
        float half = gap.Wide / 2f - Edge;
        return gap.Middle + gap.Right * Mathf.Clamp(Vector3.Dot(off, gap.Right), -half, half) + Vector3.up * Mathf.Clamp(off.y, Edge, gap.High - Edge);
    }
}
