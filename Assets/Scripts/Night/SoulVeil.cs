using System;
using UnityEngine;

// The ribbons of mist and the sparks behind a soul, as one mesh that is made again every frame. In places of the world, because in flight they lie on the way that was flown.
[Serializable]
public class SoulVeil
{
    public const int Points = 26;
    const int Ribbons = 11, Sparks = 46, PerRibbon = Points * 2, All = Ribbons * PerRibbon + Sparks * 4;

    public MeshFilter Filter;

    Mesh mesh;
    readonly Vector3[] places = new Vector3[All];
    readonly Vector4[] wheres = new Vector4[All];

    static float Chance(int which, float of) => Mathf.Repeat(Mathf.Sin(which * 127.1f + of * 311.7f) * 43758.55f, 1f);

    void Make()
    {
        mesh = new Mesh { name = "Soul veil" };
        mesh.MarkDynamic();
        var corners = new int[Ribbons * (Points - 1) * 6 + Sparks * 6];
        int at = 0;
        void Quad(int a, int b, int c, int d)
        {
            (corners[at], corners[at + 1], corners[at + 2], corners[at + 3], corners[at + 4], corners[at + 5]) = (a, b, c, c, b, d);
            at += 6;
        }
        for (int i = 0; i < Ribbons; i++) for (int k = 0; k < Points - 1; k++) Quad(i * PerRibbon + k * 2, i * PerRibbon + k * 2 + 1, i * PerRibbon + k * 2 + 2, i * PerRibbon + k * 2 + 3);
        for (int i = 0; i < Sparks; i++) Quad(Ribbons * PerRibbon + i * 4, Ribbons * PerRibbon + i * 4 + 1, Ribbons * PerRibbon + i * 4 + 2, Ribbons * PerRibbon + i * 4 + 3);
        mesh.SetVertices(places);
        mesh.triangles = corners;
        Filter.sharedMesh = mesh;
    }

    // Spine goes from the hips backwards, Points places. Wide is how far the ribbons are from it, at the hips and at their end.
    public void Show(Vector3[] spine, Vector3 right, float size, Vector2 wide, float time, Vector3 eye, float strength)
    {
        if (mesh == null) Make();
        Filter.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        for (int k = 0; k < Points; k++)
        {
            float along = k / (Points - 1f);
            Vector3 way = Way(spine, k), side = Vector3.ProjectOnPlane(right, way).normalized, other = Vector3.Cross(way, side);
            for (int i = 0; i < Ribbons; i++)
            {
                float own = i * 2.4f, turn = own + along * (1.6f + 1.4f * Chance(i, 1f)) + time * (0.35f + 0.2f * Chance(i, 2f)), sways = Mathf.Sin(time * (1.1f + 0.5f * Chance(i, 3f)) - along * 6f + own);
                float far = Mathf.Lerp(wide.x, wide.y, along) * (0.45f + 0.75f * Chance(i, 4f)) * size + 0.05f * sways * along * size;
                Vector3 middle = spine[k] + (side * Mathf.Cos(turn) + other * Mathf.Sin(turn)) * far;
                float half = Mathf.Lerp(0.1f, 0.045f, along) * (0.6f + 0.8f * Chance(i, 5f)) * size;
                // Always its broad side to whoever looks.
                Vector3 aside = Vector3.Cross(way, eye - middle).normalized * half;
                int at = i * PerRibbon + k * 2;
                (places[at], places[at + 1]) = (middle - aside, middle + aside);
                (wheres[at], wheres[at + 1]) = (new Vector4(-1f, along, strength, i * 0.37f), new Vector4(1f, along, strength, i * 0.37f));
            }
        }
        for (int i = 0; i < Sparks; i++) Spark(i, spine, size, wide, time, eye, strength);
        mesh.SetVertices(places);
        mesh.SetUVs(0, wheres);
        mesh.RecalculateBounds();
    }

    static Vector3 Way(Vector3[] spine, int k)
    {
        Vector3 way = spine[Mathf.Min(k + 1, Points - 1)] - spine[Mathf.Max(k - 1, 0)];
        return way.sqrMagnitude < 1e-8f ? Vector3.down : way.normalized;
    }

    // It is born at the hips, stays behind and goes out.
    void Spark(int i, Vector3[] spine, float size, Vector2 wide, float time, Vector3 eye, float strength)
    {
        float lives = 1.4f + 1.8f * Chance(i, 6f), life = Mathf.Repeat(time / lives + Chance(i, 7f), 1f), at = life * (Points - 1.001f);
        int k = (int)at;
        Vector3 middle = Vector3.Lerp(spine[k], spine[k + 1], at - k), off = new Vector3(Chance(i, 8f) - 0.5f, Chance(i, 9f) - 0.4f, Chance(i, 10f) - 0.5f);
        middle += off * (2.6f * size * (Mathf.Lerp(wide.x, wide.y, life) + 0.12f)) + new Vector3(Mathf.Sin(time * 1.7f + i), Mathf.Sin(time * 1.3f + i * 2f), Mathf.Cos(time * 1.9f + i)) * (0.03f * size);
        float half = (0.007f + 0.011f * Chance(i, 11f)) * size, much = strength * Mathf.Sin(life * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(time * (3f + 2f * Chance(i, 12f)) + i));
        Vector3 to = (eye - middle).normalized, right = Vector3.Cross(Vector3.up, to).normalized * half, up = Vector3.Cross(to, right.normalized) * half;
        int first = Ribbons * PerRibbon + i * 4;
        for (int c = 0; c < 4; c++)
        {
            float x = c % 2 * 2f - 1f, y = c / 2 * 2f - 1f;
            places[first + c] = middle + right * x + up * y;
            // Below 0 along is a spark, with its middle at -2.
            wheres[first + c] = new Vector4(x, y - 2f, much, 0f);
        }
    }
}
