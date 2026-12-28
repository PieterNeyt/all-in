using System;
using System.Collections.Generic;
using UnityEngine;

// A piece of him that changes shape: the same points in four stages, each with the mouth shut and with the mouth open. His left side can be further than his right (DemonHalf). Costs nothing while he stays as he is.
[Serializable]
public class DemonPart
{
    // The danger that belongs to every stage.
    public static readonly float[] Stages = { 0f, 0.5f, 0.8f, 1f };
    const float Least = 0.004f;
    // How much more has to flow before a stain has dried and before a run is as long as it gets.
    const float Dries = 0.4f, Flows = 0.3f, FreshGloss = 0.93f, OldGloss = 0.2f;
    static readonly Color Fresh = new Color(0.125f, 0.0015f, 0.002f), Old = new Color(0.03f, 0.0032f, 0.0024f);

    public MeshFilter Filter;
    // Open is empty for what has nothing to do with the mouth.
    public Mesh[] Shut, Open;
    // Only the face and the mouth of the host: his smile, much too wide.
    public Mesh Grin;
    // How much blood there has to be on him before it is on this point.
    public float[] Late;
    // The last points are runs of blood. Each grows out of the point that is its root.
    public int[] Roots;

    Mesh mesh;
    Vector3[][] points, normals;
    Color[][] colors;
    Vector3[] grinPoints, grinNormals;
    Color[] grinColors;
    Vector3[] point, normal;
    Color[] color;
    Vector4[] surface;
    float[] gloss;
    // How much every point goes with his left side.
    float[] share;
    float shownRight = -1f, shownLeft = -1f, shownOpen = -1f, shownBlood = -1f, shownGrins;

    // From 0 to about 1.5. Set before Show.
    [NonSerialized] public float Blood;
    // From 0 to 1, only at the beginning of a night. Set before Show.
    [NonSerialized] public float Grins;

    // Where a point is now, on the joint it hangs on.
    public Vector3 At(int i) => point[i];
    public int Count => point.Length;

    void Prepare()
    {
        mesh = UnityEngine.Object.Instantiate(Filter.sharedMesh);
        mesh.MarkDynamic();
        Filter.sharedMesh = mesh;
        int half = Stages.Length;
        (points, normals, colors) = (new Vector3[half * 2][], new Vector3[half * 2][], new Color[half * 2][]);
        for (int i = 0; i < half * 2; i++)
        {
            Mesh from = i < half ? Shut[i] : Open.Length > 0 ? Open[i - half] : null;
            if (from != null) (points[i], normals[i], colors[i]) = (from.vertices, from.normals, from.colors);
        }
        if (Grin != null) (grinPoints, grinNormals, grinColors) = (Grin.vertices, Grin.normals, Grin.colors);
        var before = new List<Vector4>();
        mesh.GetUVs(0, before);
        (surface, gloss) = (before.ToArray(), before.ConvertAll(s => s.x).ToArray());
        (point, normal, color) = (new Vector3[points[0].Length], new Vector3[points[0].Length], new Color[points[0].Length]);
        // By the host, so that both sides of a stage agree on it.
        share = Array.ConvertAll(points[0], at => DemonHalf.IsSplit(Filter.name) ? DemonHalf.ShareAt(at) : DemonHalf.Share(Filter.name));
    }

    public void Show(float danger, float open) => Show(danger, danger, open);

    public void Show(float right, float left, float open)
    {
        if (Open.Length == 0) open = 0f;
        if (Mathf.Abs(right - shownRight) < Least && Mathf.Abs(left - shownLeft) < Least && Mathf.Abs(open - shownOpen) < Least && Mathf.Abs(Blood - shownBlood) < Least && Grins == shownGrins) return;
        if (mesh == null) Prepare();
        bool isBleeding = Blood != shownBlood;
        (shownRight, shownLeft, shownOpen, shownBlood, shownGrins) = (right, left, open, Blood, Grins);
        Array.Clear(point, 0, point.Length);
        Array.Clear(normal, 0, normal.Length);
        Array.Clear(color, 0, color.Length);
        if (right == left) Grow(right, open, 1f, 0f);
        else
        {
            Grow(right, open, 1f, -1f);
            Grow(left, open, 0f, 1f);
        }
        if (Grins > 0f && Grin != null) Smile();
        Stain();
        Run();
        if (isBleeding) mesh.SetUVs(0, surface);
        mesh.SetVertices(point);
        mesh.SetNormals(normal);
        mesh.SetColors(color);
    }

    // Every point counts for always, and for each more or less with how far it goes with the left side.
    void Grow(float danger, float open, float always, float each)
    {
        int k = danger < Stages[1] ? 0 : danger < Stages[2] ? 1 : 2, half = Stages.Length;
        float t = Mathf.InverseLerp(Stages[k], Stages[k + 1], danger);
        Mix(k, (1f - t) * (1f - open), always, each);
        Mix(k + 1, t * (1f - open), always, each);
        Mix(k + half, (1f - t) * open, always, each);
        Mix(k + 1 + half, t * open, always, each);
    }

    void Smile()
    {
        for (int i = 0; i < point.Length; i++)
        {
            point[i] += (grinPoints[i] - points[0][i]) * Grins;
            normal[i] += (grinNormals[i] - normals[0][i]) * Grins;
            color[i] += (grinColors[i] - colors[0][i]) * Grins;
        }
    }

    // The youngest blood is red and shines, the oldest is a dull crust.
    void Stain()
    {
        for (int i = 0; i < point.Length - Roots.Length; i++)
        {
            float past = Blood - Late[i], much = Mathf.Clamp01(past * 12f), dry = Mathf.Clamp01(past / Dries);
            surface[i].x = Mathf.Lerp(gloss[i], Mathf.Lerp(FreshGloss, OldGloss, dry), much);
            // Folds stay dark under it.
            if (much > 0f) color[i] = Color.Lerp(color[i], Color.Lerp(Fresh, Old, dry) * Mathf.Min(1.4f, 0.2f + 11f * color[i].r), much * 0.92f);
        }
    }

    void Run()
    {
        int first = point.Length - Roots.Length;
        for (int i = 0; i < Roots.Length; i++)
        {
            float grown = Mathf.Clamp01((Blood - Late[first + i]) / Flows);
            // A root is the first point of its run, so it is still where it was.
            if (grown < 1f) point[first + i] = Vector3.Lerp(point[Roots[i]], point[first + i], grown);
        }
    }

    void Mix(int stage, float whole, float always, float each)
    {
        if (whole == 0f) return;
        Vector3[] p = points[stage], n = normals[stage];
        Color[] c = colors[stage];
        for (int i = 0; i < p.Length; i++)
        {
            float much = whole * (always + each * share[i]);
            if (much == 0f) continue;
            point[i].x += p[i].x * much;
            point[i].y += p[i].y * much;
            point[i].z += p[i].z * much;
            normal[i].x += n[i].x * much;
            normal[i].y += n[i].y * much;
            normal[i].z += n[i].z * much;
            color[i].r += c[i].r * much;
            color[i].g += c[i].g * much;
            color[i].b += c[i].b * much;
        }
    }
}
