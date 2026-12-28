using System;
using System.Collections.Generic;
using UnityEngine;

// A shape of hell with movement in its corners, and the people in it. A person here is a few dozen triangles: they are seen from forty metres, and there are hundreds. All of them are grown.
public class HellShape
{
    public enum Way { Still, Swings, Wheels, Hoisted, Writhes, Falls, Strikes, Walks }

    public readonly Sculpt S = new Sculpt();
    readonly List<Vector4> moves = new List<Vector4>();

    // Everything that was made since the last time.
    public void Moves(Way way, Vector3 around, float own)
    {
        while (moves.Count < S.Count) moves.Add(new Vector4(around.x, around.y, around.z, (int)way + Mathf.Repeat(own, 0.99f)));
    }

    public Mesh ToMesh(string name)
    {
        Moves(Way.Still, Vector3.zero, 0f);
        Mesh mesh = S.ToMesh(name);
        mesh.SetUVs(3, moves);
        // What falls or is hoisted goes out of what it was measured by.
        Bounds box = mesh.bounds;
        box.Expand(12f);
        mesh.bounds = box;
        return mesh;
    }

    // ---- People

    public class Body
    {
        public Vector3 Hip, Chest, Neck, Head;
        public Vector3[] Elbow = new Vector3[2], Hand = new Vector3[2], Knee = new Vector3[2], Foot = new Vector3[2];
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Body Of(Vector3 hip, Vector3 chest, Vector3 neck, Vector3 head, Vector3 elbow, Vector3 hand, Vector3 knee, Vector3 foot)
    {
        var one = new Body { Hip = hip, Chest = chest, Neck = neck, Head = head };
        for (int k = 0; k < 2; k++)
        {
            Vector3 side = V(k == 0 ? -1f : 1f, 1f, 1f);
            (one.Elbow[k], one.Hand[k], one.Knee[k], one.Foot[k]) = (Vector3.Scale(elbow, side), Vector3.Scale(hand, side), Vector3.Scale(knee, side), Vector3.Scale(foot, side));
        }
        return one;
    }

    // From their feet, or from what they hang on.
    public static Body ByHands => Of(V(0f, -1.2f, 0f), V(0f, -0.78f, 0f), V(0f, -0.6f, 0f), V(0.05f, -0.46f, 0.12f), V(0.2f, -0.32f, 0f), V(0.05f, 0f, 0f), V(0.1f, -1.62f, 0.1f), V(0.08f, -2.05f, -0.02f));
    public static Body ByFeet => Of(V(0f, -0.9f, 0f), V(0f, -1.3f, 0.02f), V(0f, -1.48f, 0.05f), V(0f, -1.66f, 0.08f), V(0.3f, -1.65f, 0.05f), V(0.24f, -2.05f, 0.12f), V(0.1f, -0.45f, 0.06f), V(0.06f, 0f, 0f));
    public static Body Spread => Of(V(0f, -0.12f, 0f), V(0f, 0.3f, 0.03f), V(0f, 0.47f, 0.05f), V(0.04f, 0.62f, 0.12f), V(0.48f, 0.48f, 0f), V(0.78f, 0.72f, 0f), V(0.3f, -0.52f, 0.05f), V(0.5f, -0.95f, 0f));
    public static Body Kneels => Of(V(0f, 0.42f, -0.05f), V(0f, 0.82f, 0.05f), V(0f, 0.98f, 0.1f), V(0f, 1.12f, 0.2f), V(0.32f, 1.15f, 0.2f), V(0.22f, 1.5f, 0.28f), V(0.14f, 0.05f, 0.2f), V(0.14f, 0.05f, -0.3f));
    public static Body Begs => Of(V(0f, 0.92f, 0f), V(0f, 1.33f, 0.04f), V(0f, 1.5f, 0.05f), V(0f, 1.66f, -0.02f), V(0.34f, 1.62f, 0.12f), V(0.3f, 2.02f, 0.25f), V(0.12f, 0.48f, 0.08f), V(0.13f, 0.02f, 0f));
    public static Body Stoops => Of(V(0f, 0.86f, -0.05f), V(0f, 1.18f, 0.2f), V(0f, 1.28f, 0.36f), V(0f, 1.26f, 0.54f), V(0.26f, 0.92f, 0.3f), V(0.14f, 0.72f, 0.52f), V(0.12f, 0.46f, 0.12f), V(0.12f, 0.02f, -0.12f));
    public static Body OnStake => Of(V(0f, 0f, 0f), V(0f, 0.12f, -0.4f), V(0f, 0.02f, -0.57f), V(0f, -0.14f, -0.7f), V(0.38f, -0.18f, -0.5f), V(0.44f, -0.52f, -0.62f), V(0.16f, -0.12f, 0.42f), V(0.22f, -0.58f, 0.5f));
    public static Body Curled => Of(V(0f, 0.2f, 0f), V(0f, 0.34f, 0.36f), V(0f, 0.38f, 0.52f), V(0f, 0.32f, 0.68f), V(0.3f, 0.24f, 0.5f), V(0.12f, 0.3f, 0.78f), V(0.16f, 0.42f, 0.34f), V(0.14f, 0.05f, 0.12f));

    public void Person(Body one, Paint skin, Vector3 at, Quaternion turn, float size, int sides = 5)
    {
        Vector3 P(Vector3 p) => at + turn * (p * size);
        void Tube(Vector3[] path, float[] thick, int around) => Thin(skin, Array.ConvertAll(path, P), t => size * At(thick, t), around);
        Vector3 up = (one.Neck - one.Chest).normalized;
        Tube(new[] { one.Hip - (one.Chest - one.Hip) * 0.22f, one.Hip, Vector3.Lerp(one.Hip, one.Chest, 0.5f), one.Chest, one.Neck }, new[] { 0.06f, 0.15f, 0.12f, 0.17f, 0.05f }, sides + 1);
        Vector3 crown = one.Head + (one.Head - one.Neck).normalized * 0.12f;
        Tube(new[] { one.Neck, Vector3.Lerp(one.Neck, one.Head, 0.6f), one.Head, crown }, new[] { 0.05f, 0.085f, 0.105f, 0.03f }, sides);
        for (int k = 0; k < 2; k++)
        {
            Vector3 aside = V(k == 0 ? -0.18f : 0.18f, 0f, 0f), shoulder = one.Chest + up * 0.07f + aside, hip = one.Hip + aside * 0.5f;
            Tube(new[] { shoulder, one.Elbow[k], one.Hand[k] }, new[] { 0.058f, 0.042f, 0.026f }, sides - 1);
            Tube(new[] { hip, one.Knee[k], one.Foot[k] }, new[] { 0.09f, 0.058f, 0.034f }, sides - 1);
        }
    }

    // A tube without ends: those are inside something, or too thin to see.
    public void Thin(Paint paint, Vector3[] path, Func<float, float> radius, int sides)
    {
        int first = S.Count;
        Vector3 side = Vector3.Cross(path[1] - path[0], Mathf.Abs((path[1] - path[0]).normalized.y) > 0.9f ? Vector3.right : Vector3.up);
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            side = Vector3.ProjectOnPlane(side, along).normalized;
            for (int k = 0; k <= sides; k++)
            {
                Vector3 outward = Quaternion.AngleAxis(360f * k / sides, along) * side;
                S.Add(path[i] + outward * radius(i / (path.Length - 1f)), outward, paint);
                if (i == 0 || k == 0) continue;
                int a = first + (i - 1) * (sides + 1) + k - 1, b = a + sides + 1;
                S.Triangle(a, b, b + 1);
                S.Triangle(a, b + 1, a + 1);
            }
        }
    }

    static float At(float[] thick, float t)
    {
        float at = t * (thick.Length - 1);
        int i = Mathf.Min((int)at, thick.Length - 2);
        return Mathf.Lerp(thick[i], thick[i + 1], at - i);
    }

    // An arm or a leg as large as a tree, with a hand at its end.
    public void Limb(Paint skin, Vector3 from, Vector3 elbow, Vector3 wrist, float thick, float open)
    {
        S.Tube(skin, new[] { from, Vector3.Lerp(from, elbow, 0.5f), elbow, Vector3.Lerp(elbow, wrist, 0.35f), wrist }, t => thick * (t < 0.12f ? 0.8f : t < 0.4f ? 1.15f : t < 0.55f ? 0.82f : Mathf.Lerp(0.95f, 0.5f, (t - 0.55f) / 0.45f)), 9);
        Vector3 along = (wrist - elbow).normalized, side = Vector3.Cross(along, Vector3.up + 0.2f * Vector3.right).normalized, palm = Vector3.Cross(side, along);
        S.Tube(skin, new[] { wrist - along * thick * 0.2f, wrist + along * thick * 1.1f }, t => thick * Mathf.Lerp(0.55f, 0.72f, t), 7);
        for (int f = 0; f < 5; f++)
        {
            float across = f == 4 ? 1.1f : (f - 1.5f) * 0.42f, length = f == 4 ? 1.5f : 2.2f - 0.25f * Mathf.Abs(f - 1.3f);
            Vector3 root = wrist + along * thick * (f == 4 ? 0.3f : 1.1f) + side * (across * thick), way = (along + side * (across * 0.5f)).normalized;
            Vector3 middle = root + way * (length * 0.45f * thick), tip = middle + (way * open + palm * (1f - open)).normalized * (length * 0.55f * thick);
            S.Tube(skin, new[] { root, middle, tip }, t => thick * Mathf.Lerp(0.24f, 0.08f, t), 5);
        }
    }
}
