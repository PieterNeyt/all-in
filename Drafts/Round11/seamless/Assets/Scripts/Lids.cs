using UnityEngine;
using UnityEngine.UI;

// Two eyelids over the whole screen, round and with a soft edge. Shut they are dark red, as behind real ones, and never black.
public class Lids : MaskableGraphic
{
    const int Columns = 24;
    // In parts of half the screen: how far they go to be out of sight, how round they are, and how much lower than the middle they meet.
    const float Gone = 2.9f, Round = 0.6f, Low = 0.1f, Soft = 60f;
    static readonly Color32 Skin = new Color32(38, 13, 11, 255), Edge = new Color32(58, 20, 15, 255), Nothing = new Color32(58, 20, 15, 0);

    float shut;

    // 0 is open, 1 shut.
    public void Show(float now)
    {
        if (now == shut) return;
        shut = now;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (shut <= 0f) return;
        Rect all = rectTransform.rect;
        float high = all.height / 2f, wide = all.width / 2f;
        // A calm picture has nothing that moves over it.
        bool isCalm = Settings.CalmCamera.IsOn;
        float gap = isCalm ? 0f : Gone * high * (1f - shut) * (1f - shut);
        for (int side = 0; side < 2; side++)
        {
            float up = side == 0 ? 1f : -1f;
            for (int i = 0; i <= Columns; i++)
            {
                float x = i * 2f / Columns - 1f, edge = up * gap * (1f - Round * x * x) - Low * high;
                Vert(mesh, x * wide, up * Mathf.Max(high * 1.2f, up * edge), Skin, isCalm);
                Vert(mesh, x * wide, edge, Edge, isCalm);
                Vert(mesh, x * wide, edge - up * (isCalm ? 0f : Soft), Nothing, isCalm);
                if (i == 0) continue;
                int now = mesh.currentVertCount - 3;
                for (int row = 0; row < 2; row++)
                {
                    mesh.AddTriangle(now + row, now + row + 1, now + row - 3);
                    mesh.AddTriangle(now + row + 1, now + row - 2, now + row - 3);
                }
            }
        }
    }

    void Vert(VertexHelper mesh, float x, float y, Color32 skin, bool isCalm)
    {
        if (isCalm) skin.a = (byte)(skin.a * Mathf.SmoothStep(0f, 1f, shut));
        mesh.AddVert(new Vector3(x, y), skin, Vector4.zero);
    }
}
