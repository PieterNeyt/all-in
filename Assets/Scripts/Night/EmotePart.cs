using UnityEngine;
using UnityEngine.UI;

// One part of the wheel: a piece of paper with an edge, and a little man in ink that does it. Part -1 is the round middle, without a man.
[RequireComponent(typeof(CanvasRenderer))]
public class EmotePart : MaskableGraphic
{
    const float Gap = 3f, Edge = 2.5f, ManAt = 160f, Size = 32f, Pen = 1.5f;
    const int Steps = 48;

    // Lines from point to point, x and y in turn, from -1 to 1. The first one is the head: its middle and how big.
    static readonly float[][][] Drawings =
    {
        new[] { new[] { 0f, 0f, 0f }, new[] { -0.4f, -0.8f, -0.4f, 0.1f, 0.4f, 0.1f, 0.4f, -0.8f, -0.4f, -0.8f }, new[] { -0.13f, 0.1f, -0.13f, 0.95f, 0.13f, 0.95f, 0.13f, 0.1f }, new[] { -0.4f, -0.2f, -0.65f, -0.1f, -0.65f, -0.45f, -0.4f, -0.6f } },
        new[] { new[] { 0f, 0.6f, 0.2f }, new[] { 0f, 0.4f, 0f, -0.25f }, new[] { -0.65f, -0.8f, -0.5f, -0.1f, 0f, -0.25f, 0.5f, -0.1f, 0.65f, -0.8f }, new[] { -0.17f, -0.6f, -0.2f, 0.25f, 0.2f, 0.25f, 0.17f, -0.6f }, new[] { -0.85f, 0.7f, -0.85f, 0.15f }, new[] { -1f, 0.3f, -0.85f, 0.15f, -0.7f, 0.3f }, new[] { 0.85f, 0.15f, 0.85f, 0.7f }, new[] { 0.7f, 0.55f, 0.85f, 0.7f, 1f, 0.55f } },
        new[] { new[] { -0.7f, -0.45f, 0.2f }, new[] { -0.5f, -0.5f, 0.2f, -0.5f, 0.9f, -0.3f }, new[] { 0.2f, -0.5f, 0.9f, -0.6f }, new[] { -0.3f, -0.5f, -0.3f, 0.3f }, new[] { -0.42f, 0.3f, -0.18f, 0.3f }, new[] { -0.95f, -0.75f, 0.95f, -0.75f } },
        new[] { new[] { 0f, 0.25f, 0.2f }, new[] { 0f, 0.05f, 0f, -0.4f, -0.25f, -0.8f }, new[] { 0f, -0.4f, 0.25f, -0.8f }, new[] { -0.6f, 0.15f, 0f, -0.1f, 0.6f, 0.15f }, new[] { -0.7f, -0.8f, -0.7f, 0.75f, 0.7f, 0.75f, 0.7f, -0.8f, -0.7f, -0.8f } },
        new[] { new[] { -0.65f, 0.35f, 0.2f }, new[] { -0.6f, 0.15f, -0.4f, -0.35f, -0.05f, -0.8f }, new[] { -0.4f, -0.35f, -0.5f, -0.8f }, new[] { -0.55f, 0f, -0.15f, 0.05f }, new[] { -0.25f, -0.05f, 0.45f, 0.75f, 0.75f, 0.4f, 0.75f, -0.3f }, new[] { 0.6f, -0.3f, 0.9f, -0.3f, 0.75f, -0.7f, 0.6f, -0.3f } },
        new[] { new[] { 0.05f, 0.55f, 0.2f }, new[] { 0f, 0.35f, -0.15f, -0.2f, 0.35f, -0.15f, 0.35f, -0.8f }, new[] { -0.02f, 0.2f, 0.35f, -0.1f }, new[] { -0.7f, 0.3f, -0.5f, 0.3f, -0.5f, -0.3f, 0.1f, -0.3f, -0.1f, -0.8f, -0.45f, -0.8f, -0.5f, -0.3f } },
    };

    int part, parts;
    float near, far;
    bool isLit;

    public static EmotePart Add(Transform parent, int part, int parts, float near, float far)
    {
        var made = new GameObject("Part").AddComponent<EmotePart>();
        made.rectTransform.SetParent(parent, false);
        made.rectTransform.sizeDelta = Vector2.one * far * 2f;
        (made.part, made.parts, made.near, made.far, made.raycastTarget) = (part, parts, near, far, false);
        return made;
    }

    public void Light(bool isLit)
    {
        this.isLit = isLit;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Ring(mesh, near, far, 0f, Paper.Edge);
        Ring(mesh, near == 0f ? 0f : near + Edge, far - Edge, Edge, isLit ? Paper.Red : Paper.Sheet);
        if (part < 0) return;
        float turn = part * 2f * Mathf.PI / parts;
        Vector2 middle = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * ManAt + Vector2.up * 17f;
        Color ink = isLit ? Paper.Sheet : Paper.Ink;
        float[][] lines = Drawings[part];
        for (int i = 1; i < lines.Length; i++)
            for (int k = 0; k + 3 < lines[i].Length; k += 2) Stroke(mesh, middle + new Vector2(lines[i][k], lines[i][k + 1]) * Size, middle + new Vector2(lines[i][k + 2], lines[i][k + 3]) * Size, ink);
        for (int i = 0; i < 16 && lines[0][2] > 0f; i++) Stroke(mesh, middle + Head(lines[0], i), middle + Head(lines[0], i + 1), ink);
    }

    static Vector2 Head(float[] head, int i) => (new Vector2(head[0], head[1]) + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * head[2]) * Size;

    // The sides stay as far from the next part near the middle as at the edge.
    void Ring(VertexHelper mesh, float from, float to, float within, Color colour)
    {
        float half = Mathf.PI / parts, middle = Mathf.Max(0, part) * 2f * half;
        int first = mesh.currentVertCount;
        for (int i = 0; i <= Steps; i++)
            foreach (float at in new[] { from, to })
            {
                float wide = parts == 1 ? Mathf.PI : half - (Gap / 2f + within) / Mathf.Max(1f, at), turn = middle + Mathf.Lerp(-wide, wide, i / (float)Steps);
                mesh.AddVert(new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * at, colour, Vector4.zero);
            }
        for (int i = first; i < first + Steps * 2; i += 2)
        {
            mesh.AddTriangle(i, i + 1, i + 3);
            mesh.AddTriangle(i, i + 3, i + 2);
        }
    }

    static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, Color colour)
    {
        Vector2 way = (b - a).normalized * Pen, across = new Vector2(-way.y, way.x);
        int first = mesh.currentVertCount;
        foreach (Vector2 at in new[] { a - way * 0.6f - across, a - way * 0.6f + across, b + way * 0.6f + across, b + way * 0.6f - across }) mesh.AddVert(at, colour, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
