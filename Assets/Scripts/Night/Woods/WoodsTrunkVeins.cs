using System;
using System.Collections.Generic;
using UnityEngine;

// The blood vessels over the whole sawn face: every beat goes through them from his heart outward.
[Serializable]
public class WoodsTrunkVeins
{
    // Metres between two beats, how much of that is lit, and how far a vessel swells.
    const float Wave = 3.4f, Wide = 0.16f, Swells = 0.011f, Glows = 0.55f;
    static readonly Color Hot = new Color(0.62f, 0.035f, 0.02f);

    public MeshFilter Filter;
    // The middle of the rings.
    public Vector3 From;

    Mesh mesh;
    Vector3[] rest, now, outward;
    Color[] cold, colors;
    Vector4[] surfaces;
    float[] far;

    void Begin()
    {
        mesh = UnityEngine.Object.Instantiate(Filter.sharedMesh);
        mesh.MarkDynamic();
        Filter.sharedMesh = mesh;
        (rest, outward, cold) = (mesh.vertices, mesh.normals, mesh.colors);
        (now, colors) = ((Vector3[])rest.Clone(), (Color[])cold.Clone());
        var given = new List<Vector4>();
        mesh.GetUVs(0, given);
        surfaces = given.ToArray();
        far = Array.ConvertAll(rest, p => new Vector2(p.x - From.x, p.y - From.y).magnitude);
    }

    // Beats: how many there have been. Much: how strong they are.
    public void Pulse(float beats, float much)
    {
        if (mesh == null) Begin();
        for (int i = 0; i < rest.Length; i++)
        {
            float at = Mathf.Repeat(far[i] / Wave - beats + 0.5f, 1f) - 0.5f, hot = Mathf.Max(0f, 1f - Mathf.Abs(at) / Wide);
            hot *= hot * much * Mathf.Clamp01(1.25f - far[i] * 0.09f);
            now[i] = rest[i] + outward[i] * (Swells * hot);
            colors[i] = Color.Lerp(cold[i], Hot, hot);
            surfaces[i].z = Glows * hot;
        }
        mesh.SetVertices(now);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
    }
}
