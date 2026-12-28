using UnityEngine;
using UnityEngine.UI;

// Around the middle of the view: how long the key still has to stay down.
[RequireComponent(typeof(CanvasRenderer))]
public class EatRing : MaskableGraphic
{
    const int Corners = 40;
    const float Inner = 15f, Outer = 19f, Faint = 0.25f;

    float done;

    public static EatRing Add()
    {
        var ring = new GameObject("Ring").AddComponent<EatRing>();
        ring.rectTransform.SetParent(Paper.Screen("Eating", 3).transform, false);
        ring.raycastTarget = false;
        return ring;
    }

    // From 0 to 1, and not there at 0.
    public void Show(float now)
    {
        if (now == done) return;
        done = now;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (done <= 0f) return;
        for (int i = 0; i <= Corners; i++)
        {
            float turn = i * 2f * Mathf.PI / Corners;
            var way = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
            Color light = Paper.Sheet;
            light.a = i <= done * Corners ? 0.95f : Faint;
            mesh.AddVert(way * Inner, light, Vector4.zero);
            mesh.AddVert(way * Outer, light, Vector4.zero);
            if (i == 0) continue;
            mesh.AddTriangle(i * 2 - 2, i * 2 - 1, i * 2 + 1);
            mesh.AddTriangle(i * 2 - 2, i * 2 + 1, i * 2);
        }
    }
}
