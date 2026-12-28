using System;
using UnityEngine;

// The head of a friend as rubber: swells, talks and bursts. Moves its own points, only while something changes.
public class Balloon
{
    // How big a full one is against the head it was, and how much of its light comes through the skin.
    public const float Full = 1.85f;
    const float Shine = 0.3f, Glossy = 0.86f;

    public readonly Mesh Mesh;
    readonly TripSkins.Head from;
    readonly Vector3[] rest, normals, swell, swellNormals, open, openSwollen, points, turned;
    readonly Color[] colors, tints;
    readonly Vector4[] surfaces, shown, plain, seconds;
    readonly Matrix4x4[] flies;
    float swollenNow = -1f, openNow = -1f, paintedNow = -1f;

    static Vector3[] Moved(Mesh mesh, int shape, Vector3[] normals = null)
    {
        var moved = new Vector3[mesh.vertexCount];
        mesh.GetBlendShapeFrameVertices(shape, 0, moved, normals, null);
        return moved;
    }

    public Balloon(Speaker who)
    {
        from = TripSkins.Now.Heads[(int)who];
        (rest, normals, colors) = (from.Mesh.vertices, from.Mesh.normals, from.Mesh.colors);
        swellNormals = new Vector3[rest.Length];
        (swell, open, openSwollen) = (Moved(from.Mesh, 0, swellNormals), Moved(from.Mesh, 1), Moved(from.Mesh, 2));
        (points, turned, tints) = (new Vector3[rest.Length], new Vector3[rest.Length], new Color[rest.Length]);
        var read = new System.Collections.Generic.List<Vector4>();
        from.Mesh.GetUVs(0, read);
        surfaces = read.ToArray();
        from.Mesh.GetUVs(2, read);
        seconds = read.ToArray();
        (shown, plain) = (new Vector4[rest.Length], new Vector4[rest.Length]);
        flies = new Matrix4x4[from.Middles.Length];
        Mesh = new Mesh { name = "Trip balloon", vertices = rest, normals = normals, colors = colors, bounds = new Bounds(Vector3.up * 0.17f, Vector3.one * 6f) };
        Mesh.SetUVs(0, surfaces);
        Mesh.SetUVs(2, seconds);
        Mesh.SetTriangles(from.Mesh.triangles, 0, false);
        Mesh.MarkDynamic();
    }

    // Swollen: 0 is a head, 1 is full, and more is too much. Thin rubber is pale, bright and lets light through.
    public void Show(float swollen, float mouth)
    {
        float k = Mathf.Clamp01(swollen);
        bool isMoved = IsOther(k, Mathf.Clamp01(swollenNow), 0.012f) || Mathf.Abs(mouth - openNow) > 0.03f, isPainted = IsOther(swollen, paintedNow, 0.03f);
        if (isMoved) Move(k, mouth);
        else if (isPainted) Dye(k, swollen);
        if (isMoved) swollenNow = swollen;
    }

    // Too little to see is not worth a frame, but the ends are always exact.
    static bool IsOther(float a, float b, float least) => Mathf.Abs(a - b) > least || a != b && (a == 0f || a == 1f);

    void Move(float k, float mouth)
    {
        openNow = mouth;
        for (int i = 0; i < rest.Length; i++) points[i] = rest[i] + swell[i] * k + Vector3.LerpUnclamped(open[i], openSwollen[i], k) * mouth;
        Mesh.SetVertices(points);
    }

    void Dye(float k, float swollen)
    {
        paintedNow = swollen;
        float thin = Mathf.SmoothStep(0f, 1f, k), more = Mathf.Max(0f, swollen - 1f);
        for (int i = 0; i < rest.Length; i++)
        {
            turned[i] = normals[i] + swellNormals[i] * k;
            Color c = colors[i];
            // Dark things on it are pulled apart, so they get lighter too.
            float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) + 0.012f, bright = 1f + thin * (1.5f + 2.2f * more);
            tints[i] = new Color(c.r * bright + 0.05f * thin * most * 4f, c.g * bright * (1f - 0.1f * thin), c.b * bright * (1f - 0.05f * thin), 1f);
            shown[i] = new Vector4(Mathf.Lerp(surfaces[i].x, Glossy, thin), surfaces[i].y * (1f - thin), surfaces[i].z + (Shine + more) * thin * k, surfaces[i].w);
            // The grain of leather is gone as soon as it is stretched.
            plain[i] = new Vector4(seconds[i].x, seconds[i].y, seconds[i].z, k > 0.12f ? 0f : seconds[i].w);
        }
        Mesh.SetNormals(turned);
        Mesh.SetColors(tints);
        Mesh.SetUVs(0, shown);
        Mesh.SetUVs(2, plain);
    }

    // Since it burst: every shred snaps together, flies off and falls. Down is which way that is, in the balloon itself.
    public void Burst(float since, Vector3 down, float floor)
    {
        if (openNow != -2f) Show(1f, 0f);
        openNow = -2f;
        for (int s = 0; s < flies.Length; s++)
        {
            Vector3 middle = from.Middles[s], way = (middle - Vector3.up * 0.17f).normalized;
            float own = 0.6f + 0.8f * Mathf.Repeat(s * 0.618f, 1f), slows = (1f - Mathf.Exp(-5f * since)) / 5f;
            Vector3 at = middle + way * (2.3f * own * slows) + down * (1.3f * since * since);
            float deep = Vector3.Dot(at, down);
            if (deep > floor) at += down * (floor - deep);
            float small = Mathf.Lerp(1.15f, 0.5f, 1f - Mathf.Exp(-26f * since));
            Quaternion turn = Quaternion.AngleAxis(Mathf.Min(since, 0.9f) * 900f * own, Vector3.Cross(way, new Vector3(own, 0.4f, -0.7f)).normalized);
            flies[s] = Matrix4x4.TRS(at, turn, new Vector3(small, small, small * 0.6f)) * Matrix4x4.Translate(-middle);
        }
        for (int i = 0; i < rest.Length; i++) points[i] = flies[from.Patch[i]].MultiplyPoint3x4(rest[i] + swell[i]);
        Mesh.SetVertices(points);
    }

    public void Gone()
    {
        TripCast.Remove(Mesh);
    }
}
