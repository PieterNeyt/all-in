using UnityEngine;
using UnityEngine.UI;

// A drawing in ink on paper that lives: the same thing drawn a few times by a hand that is never still.
[RequireComponent(typeof(CanvasRenderer))]
public class Sketch : MaskableGraphic
{
    const float Every = 0.32f;

    Ink[] frames;
    int now;
    float since;

    public static Sketch Add(Transform paper, Vector2 place, Ink[] frames)
    {
        var sketch = new GameObject("Sketch").AddComponent<Sketch>();
        sketch.rectTransform.SetParent(paper, false);
        sketch.rectTransform.anchoredPosition = place;
        (sketch.frames, sketch.raycastTarget) = (frames, false);
        return sketch;
    }

    void Update()
    {
        since += Time.unscaledDeltaTime;
        if (since < Every) return;
        (since, now) = (0f, (now + 1) % frames.Length);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        // The first time Unity asks before there is a drawing.
        if (frames == null) return;
        Ink ink = frames[now];
        for (int i = 0; i < ink.Points.Count; i++) mesh.AddVert(ink.Points[i], ink.Colors[i] * color, Vector4.zero);
        for (int i = 0; i < ink.Triangles.Count; i += 3) mesh.AddTriangle(ink.Triangles[i], ink.Triangles[i + 1], ink.Triangles[i + 2]);
    }
}
