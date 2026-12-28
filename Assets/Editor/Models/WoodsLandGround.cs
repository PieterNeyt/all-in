using System.Collections.Generic;
using UnityEngine;
using static WoodsLandBark;

// The ground of the woods: mud where everybody walked, wet leaves beside it, roots across. What is under your feet is nearly flat, at 0.
public static class WoodsLandGround
{
    // The same sixteen metres lie there three times. Their origin is a ring of WoodsMap; the others have the mouth as theirs.
    public const string Mouth = "Woods ground mouth", Ring = "Woods ground ring", Wall = "Woods ground wall", Far = "Woods ground far";
    // From where to where they go along z.
    const float First = -14f, RingsFrom = 2f, RingsTo = 50f, FarFrom = 82f, Last = 142f, Half = 13f;

    static readonly Paint[] Leaves = { Paint.Of("#57290f", 0.95f), Paint.Of("#3d1c0f", 0.95f), Paint.Of("#2a170e", 0.95f), Paint.Of("#6b2413", 0.95f), Paint.Of("#43331b", 0.6f) };
    // Beside a ring: x, z along the way from that ring, and how large. Behind the wall: x and z from the mouth.
    public static readonly Vector3[] RingPools = { V(0.55f, -5.4f, 0.95f), V(-0.55f, 2.7f, 1.15f), V(0.95f, 6.7f, 0.7f) }, FarPools = { V(0.2f, 54f, 1.3f), V(0.3f, 72.5f, 0.9f), V(1.9f, 79f, 1.2f), V(4.4f, 90.5f, 1f), V(5.2f, 102f, 1.25f), V(3.2f, 109.5f, 0.9f) };

    public static void All()
    {
        Piece(Mouth, 0f, First, RingsFrom, 4);
        Piece(Ring, WoodsMap.Rings[1], WoodsMap.Rings[1] - WoodsMap.RingLong / 2f, WoodsMap.Rings[1] + WoodsMap.RingLong / 2f, 1);
        Piece(Wall, 0f, RingsTo, FarFrom, 2);
        Piece(Far, 0f, FarFrom, Last, 3);
    }

    // The middle of the path.
    public static float Middle(float z)
    {
        Vector3[] path = WoodsMap.Path;
        if (z <= path[0].z) return 0f;
        for (int i = 1; i < path.Length; i++) if (z < path[i].z) return Mathf.Lerp(path[i - 1].x, path[i].x, Mathf.SmoothStep(0f, 1f, (z - path[i - 1].z) / (path[i].z - path[i - 1].z)));
        return path[path.Length - 1].x;
    }

    // Metres from the edge of where somebody can walk, below 0 inside it.
    public static float Beside(float x, float z)
    {
        float path = Mathf.Abs(x - Middle(z)) - WoodsMap.PathWide / 2f;
        path = Mathf.Min(path, new Vector2(x - WoodsMap.Rim.x, z - WoodsMap.Rim.z).magnitude - WoodsMap.RimClearing);
        return Mathf.Min(path, new Vector2(x - WoodsMap.Trunk.x, z - WoodsMap.Trunk.z).magnitude - WoodsMap.TrunkClearing);
    }

    // Where the ground is torn off, on the left behind the wall. Past it is hell.
    public static float Edge(float z) => Mathf.Lerp(Mathf.Lerp(-9.5f, WoodsMap.RimX - 1.2f, Mathf.SmoothStep(0f, 1f, (z - 71f) / 11f)), -11.5f, Mathf.SmoothStep(0f, 1f, (z - 101f) / 12f)) + 1.3f * (Flesh.Noise(V(3f, 0f, z), 0.7f) - 0.5f) + 0.7f * (Flesh.Noise(V(9f, 0f, z), 2.3f) - 0.5f);

    // The same again after every ring, so that all pieces fit each other.
    static Vector3 Again(float x, float z)
    {
        float turn = 2f * Mathf.PI * z / WoodsMap.RingLong, round = WoodsMap.RingLong / (2f * Mathf.PI);
        return V(x, Mathf.Cos(turn) * round, Mathf.Sin(turn) * round);
    }

    static float Pool(float x, float z)
    {
        bool isRing = z > RingsFrom && z < RingsTo;
        float deep = 0f, along = isRing ? Mathf.Repeat(z - RingsFrom, WoodsMap.RingLong) - WoodsMap.RingLong / 2f : z;
        foreach (Vector3 p in isRing ? RingPools : FarPools) deep = Mathf.Max(deep, Flesh.Step(1.15f, 0.55f, new Vector2(x - p.x, along - p.y).magnitude / p.z));
        return deep;
    }

    public static float High(float x, float z)
    {
        Vector3 p = Again(x, z);
        float beside = Beside(x, z), wild = Flesh.Step(-0.4f, 2.5f, beside);
        float high = 0.05f * (Flesh.Noise(p, 1.9f) - 0.5f) + 0.035f * (Flesh.Noise(p, 5f) - 0.5f) + wild * (0.16f * (Flesh.Noise(p, 0.9f) - 0.35f) + 0.07f * (Flesh.Noise(p, 3.1f) - 0.5f));
        high += 0.9f * Flesh.Step(6.5f, 12f, beside) - 0.07f * Pool(x, z);
        if (z < WoodsMap.HolesTo) return high;
        float past = Edge(z) - x;
        return Mathf.Lerp(high, -0.05f, Flesh.Step(-4f, 0f, past)) - (past > 0f ? 2.2f * past : 0f);
    }

    static Vector3 Up(float x, float z)
    {
        const float e = 0.06f;
        return V(High(x - e, z) - High(x + e, z), 2f * e, High(x, z - e) - High(x, z + e)).normalized;
    }

    static void Piece(string name, float origin, float from, float to, int seed)
    {
        var random = new System.Random(seed * 17);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var model = new Model(name);
        // Fine where somebody looks down, coarse at the sides.
        var across = new List<float>();
        bool isFar = from >= FarFrom;
        for (float x = isFar ? -26f : from >= RingsTo ? -24.8f : -Half; x <= (isFar ? 28f : Half) + 0.01f; x += x > -3f && x < (isFar ? 10f : 3f) ? 0.3f : 0.9f) across.Add(x);
        int rows = Mathf.CeilToInt((to - from) / 0.35f) + 1;
        var ground = new Sculpt();
        for (int r = 0; r < rows; r++)
        {
            float z = Mathf.Lerp(from, to, r / (rows - 1f));
            foreach (float x in across)
            {
                float wet = Flesh.Step(1.6f, -0.6f, Beside(x, z) + 1.6f * (Flesh.Noise(Again(x, z), 1.1f) - 0.5f)), old = 0.55f + 0.8f * Flesh.Noise(Again(x, z), 2.7f);
                Paint paint = Paint.Of("#1b120d", Mathf.Lerp(0.55f, 0.97f, wet)).Times(old * Mathf.Lerp(1.4f, 0.85f, wet) * (1f - 0.5f * Pool(x, z)));
                ground.Add(V(x, High(x, z), z - origin), Up(x, z), paint);
            }
        }
        for (int r = 0; r < rows - 1; r++)
            for (int c = 0; c < across.Count - 1; c++)
            {
                int a = r * across.Count + c, b = a + across.Count;
                float middle = Mathf.Lerp(from, to, (r + 0.5f) / (rows - 1f));
                if (middle > WoodsMap.HolesTo && across[c + 1] < Edge(middle) - 1.8f || middle <= WoodsMap.HolesTo && across[c] < -Half) continue;
                ground.Triangle(a, b, b + 1);
                ground.Triangle(a, b + 1, a + 1);
            }
        model.Spread("Ground", null, Vector3.zero, ground);

        var litter = new Sculpt();
        int fallen = Mathf.RoundToInt((to - from) * 115f);
        for (int i = 0; i < fallen; i++)
        {
            float z = R(from, to), side = R(-1f, 1f), x = Middle(z) + Mathf.Sign(side) * Mathf.Lerp(0.2f, 6f, Mathf.Pow(Mathf.Abs(side), 0.8f));
            // They lie in heaps, and none on the water.
            if (Flesh.Noise(Again(x, z), 1.3f) < R(0.3f, 0.7f) || Pool(x, z) > 0.4f) continue;
            Leaf(litter, V(x, High(x, z) + 0.006f, z - origin), Up(x, z), R(0f, 6.28f), R(0.03f, 0.062f), R(0.1f, 0.55f), Leaves[random.Next(Leaves.Length)].Times(R(0.6f, 1.25f)));
        }
        model.Spread("Leaves", null, Vector3.zero, litter);

        var roots = new Sculpt();
        for (float at = from + 0.8f; at < to - 0.8f; at += R(1.1f, 2.3f))
        {
            float begin = at, side = random.Next(2) * 2f - 1f, reach = R(1.8f, 4.4f), thick = R(0.035f, 0.085f), own = R(0f, 9f), slant = R(-0.9f, 0.9f), start = R(1.2f, 2.8f);
            Vector3 On(float t)
            {
                float z = begin + slant * t + 0.22f * Mathf.Sin(t * 6f + own), x = Middle(z) + side * (start - reach * t);
                return V(x, High(x, z) + thick * (0.35f - 1.5f * t * t - 1.9f * Mathf.Exp(-t * 14f) + 0.35f * Mathf.Sin(t * 13f + own)), z - origin);
            }
            Stem(roots, Root, On, t => thick * Mathf.Lerp(1f, 0.3f, t) * Mathf.Min(1f, 0.25f + 6f * t), 30, 9, own, 0.01f, 0f, (0.3f, 0.35f), (0.6f, 0.35f));
        }
        model.Spread("Roots", null, Vector3.zero, roots);
        model.Save();
    }

    // Lies nearly flat, its rim curled up, with a fold in the middle.
    static void Leaf(Sculpt s, Vector3 at, Vector3 up, float turn, float size, float curl, Paint paint)
    {
        Vector3 along = Vector3.Cross(V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), up).normalized, wide = Vector3.Cross(up, along);
        int Point(float ahead, float aside, float lift, float light) => s.Add(at + (along * ahead + wide * aside + up * (lift * curl)) * size, (up - wide * (aside * curl)).normalized, paint.Times(light));
        int tail = Point(-1.1f, 0f, 0f, 0.6f), heart = Point(0f, 0f, 0f, 0.55f), tip = Point(1.25f, 0.1f, 1.1f, 1f);
        foreach (float side in new[] { 1f, -1f })
        {
            int low = Point(-0.45f, side * 0.55f, 0.5f, 1f), high = Point(0.4f, side * 0.5f, 0.9f, 1.2f);
            if (side > 0f) { s.Triangle(tail, low, heart); s.Triangle(low, high, heart); s.Triangle(high, tip, heart); }
            else { s.Triangle(tail, heart, low); s.Triangle(low, heart, high); s.Triangle(high, heart, tip); }
        }
    }
}
