using System;
using UnityEngine;

// What eating does to the stone around the Glutton: a lump goes down through his gullet, and light creeps out along the cracks.
[Serializable]
public class GluttonStone
{
    // Of the mesh of the gullet, in this order.
    public const int Rows = 28, Columns = 9;
    const float Lump = 0.2f, Long = 0.13f, Wider = 0.35f, Edge = 0.22f, Hot = 0.9f, Bright = 9f;
    static readonly Color Cold = new Color(0.012f, 0.006f, 0.005f), Ember = new Color(0.3f, 0.015f, 0.004f), Heat = new Color(0.8f, 0.09f, 0.008f);

    public MeshFilter Gullet, Cracks;
    // For every point of the cracks how far from his mouth it is, from 0 to 1. Below 0 for the stone beside them.
    public float[] Along;
    public Light Lamp;

    Mesh gullet, cracks;
    Vector3[] rest, now;
    Color[] colors;
    Vector4[] surfaces;
    float shownLump = -1f, shownShare = -1f;

    static Mesh Own(MeshFilter filter)
    {
        Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
        mesh.MarkDynamic();
        return filter.sharedMesh = mesh;
    }

    // Part: from 0 at his mouth to 1 in the floor. Below 0 there is nothing in it.
    public void Swallow(float part, float size)
    {
        if (part < 0f && shownLump < 0f) return;
        shownLump = part;
        if (gullet == null)
        {
            gullet = Own(Gullet);
            (rest, now) = (gullet.vertices, new Vector3[Rows * Columns]);
        }
        // It comes out of his throat and is gone in the floor.
        float at = Mathf.Lerp(-Long, 1f + Long, part);
        for (int r = 0; r < Rows; r++)
        {
            float much = part < 0f ? 0f : size * Mathf.Exp(-Mathf.Pow((r / (Rows - 1f) - at) / Long, 2f));
            Vector3 middle = (rest[r * Columns] + rest[r * Columns + Columns - 1]) / 2f;
            for (int c = 0; c < Columns; c++)
            {
                int i = r * Columns + c;
                float high = Mathf.Cos((2f * c / (Columns - 1f) - 1f) * Mathf.PI / 2f);
                now[i] = rest[i] + (rest[i] - middle) * (Wider * much) + Vector3.forward * (Lump * much * high);
            }
        }
        gullet.SetVertices(now);
        gullet.RecalculateNormals();
        gullet.RecalculateBounds();
    }

    // Share: how much he has had of what he needs. Beat only moves the lamp.
    public void Glow(float share, float beat)
    {
        Lamp.intensity = Bright * share * share * (0.85f + 0.15f * beat);
        if (Lamp.enabled != share > 0f) Lamp.enabled = share > 0f;
        if (Mathf.Abs(share - shownShare) < 0.002f && share != 0f && share != 1f || share == shownShare) return;
        shownShare = share;
        if (cracks == null)
        {
            cracks = Own(Cracks);
            var given = new System.Collections.Generic.List<Vector4>();
            cracks.GetUVs(0, given);
            (colors, surfaces) = (cracks.colors, given.ToArray());
        }
        for (int i = 0; i < Along.Length; i++)
        {
            if (Along[i] < 0f) continue;
            float hot = share == 0f ? 0f : Mathf.Clamp01((share * (1f + Edge) - Along[i]) / Edge) * (0.3f + 0.7f * share);
            colors[i] = Color.Lerp(Cold, Color.Lerp(Ember, Heat, hot * hot), Mathf.Clamp01(hot * 3f));
            surfaces[i].z = Hot * hot;
        }
        cracks.SetColors(colors);
        cracks.SetUVs(0, surfaces);
    }

    public void Forget()
    {
        UnityEngine.Object.Destroy(gullet);
        UnityEngine.Object.Destroy(cracks);
    }
}
