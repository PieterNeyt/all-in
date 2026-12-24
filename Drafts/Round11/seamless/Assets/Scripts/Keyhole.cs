using UnityEngine;
using UnityEngine.UI;

// A picture with a keyhole in the middle of it. Through the hole you see whatever is behind.
public class Keyhole : MaskableGraphic
{
    const int Rays = 90;
    // Below the round hole: how far down it goes, and half its width at the top and at the bottom. The hole itself is 1.
    const float Deep = 2.5f, Narrow = 0.42f, Wide = 0.72f;
    static readonly Color32 Iron = new Color32(26, 22, 24, 255), Worn = new Color32(120, 112, 110, 255);

    public Texture Picture;

    float size, near = 1f;

    public override Texture mainTexture => Picture != null ? Picture : s_WhiteTexture;

    // Size is that of the hole on the canvas, near how much larger the picture is than it was.
    public void Show(float size, float near)
    {
        (this.size, this.near) = (size, near);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect all = rectTransform.rect;
        // Outside every corner.
        float far = all.width + all.height;
        for (int i = 0; i <= Rays; i++)
        {
            float turn = i * 2f * Mathf.PI / Rays;
            var way = new Vector2(Mathf.Sin(turn), -Mathf.Cos(turn));
            float hole = Hole(way) * size;
            Vert(mesh, way * Mathf.Min(hole, far), all, Iron);
            Vert(mesh, way * Mathf.Min(hole + size * 0.14f, far), all, Iron);
            Vert(mesh, way * Mathf.Min(hole + size * 0.5f, far), all, Worn);
            Vert(mesh, way * Mathf.Min(hole + size * 1.1f, far), all, Color.white);
            Vert(mesh, way * far, all, Color.white);
            if (i == 0) continue;
            int now = mesh.currentVertCount - 5;
            for (int ring = 0; ring < 4; ring++)
            {
                mesh.AddTriangle(now + ring, now + ring + 1, now + ring - 5);
                mesh.AddTriangle(now + ring + 1, now + ring - 4, now + ring - 5);
            }
        }
    }

    // From the middle of the round part to the edge, in this direction.
    static float Hole(Vector2 way)
    {
        float down = -way.y, aside = Mathf.Abs(way.x);
        if (down <= 0f) return 1f;
        float bottom = Deep / down, slant = (Wide - Narrow) / Deep;
        float side = aside - slant * down > 0.001f ? Narrow / (aside - slant * down) : bottom;
        return Mathf.Max(1f, Mathf.Min(bottom, side));
    }

    void Vert(VertexHelper mesh, Vector2 at, Rect all, Color32 shade)
    {
        var from = new Vector2(at.x / (near * all.width) + 0.5f, at.y / (near * all.height) + 0.5f);
        // Such a picture is upside down where textures begin at the top.
        if (SystemInfo.graphicsUVStartsAtTop) from.y = 1f - from.y;
        mesh.AddVert(at, shade, from);
    }
}
