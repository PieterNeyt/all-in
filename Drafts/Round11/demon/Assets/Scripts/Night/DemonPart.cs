using System;
using UnityEngine;

// A piece of him that changes shape: the same points in four stages, each with the mouth shut and with the mouth open. Costs nothing while he stays as he is.
[Serializable]
public class DemonPart
{
    // The danger that belongs to every stage.
    public static readonly float[] Stages = { 0f, 0.5f, 0.8f, 1f };
    const float Least = 0.004f;

    public MeshFilter Filter;
    // Open is empty for what has nothing to do with the mouth.
    public Mesh[] Shut, Open;

    Mesh mesh;
    Vector3[][] points, normals;
    Color[][] colors;
    Vector3[] point, normal;
    Color[] color;
    float shownDanger = -1f, shownOpen = -1f;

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
        (point, normal, color) = (new Vector3[points[0].Length], new Vector3[points[0].Length], new Color[points[0].Length]);
    }

    public void Show(float danger, float open)
    {
        if (Open.Length == 0) open = 0f;
        if (Mathf.Abs(danger - shownDanger) < Least && Mathf.Abs(open - shownOpen) < Least) return;
        if (mesh == null) Prepare();
        (shownDanger, shownOpen) = (danger, open);
        int k = danger < Stages[1] ? 0 : danger < Stages[2] ? 1 : 2, half = Stages.Length;
        float t = Mathf.InverseLerp(Stages[k], Stages[k + 1], danger), a = (1f - t) * (1f - open), b = t * (1f - open), c = (1f - t) * open, d = t * open;
        Array.Clear(point, 0, point.Length);
        Array.Clear(normal, 0, normal.Length);
        Array.Clear(color, 0, color.Length);
        Mix(k, a);
        Mix(k + 1, b);
        Mix(k + half, c);
        Mix(k + 1 + half, d);
        mesh.SetVertices(point);
        mesh.SetNormals(normal);
        mesh.SetColors(color);
    }

    void Mix(int stage, float much)
    {
        if (much == 0f) return;
        Vector3[] p = points[stage], n = normals[stage];
        Color[] c = colors[stage];
        for (int i = 0; i < p.Length; i++)
        {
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
