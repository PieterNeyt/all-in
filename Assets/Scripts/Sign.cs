using UnityEngine;
using UnityEngine.UI;

public enum SignKind : byte { Tick, Plus, Left, Right, Copy, Gear, Bomb, Person, Diamond }

// A small sign for on the picture itself: light strokes with a dark edge, so that it needs no paper behind it.
[RequireComponent(typeof(CanvasRenderer))]
public class Sign : MaskableGraphic
{
    // Outside the strokes, where they fade away: no picture on the screen is smoothed.
    const float Soft = 0.8f, Edge = 1.8f;
    const int Round = 14;
    static readonly Color Dark = new Color32(14, 8, 10, 225);

    SignKind kind;
    float size, wide;

    public static Sign Add(Transform parent, SignKind kind, Vector2 place, float size, Color color)
    {
        var sign = new GameObject("Sign " + kind).AddComponent<Sign>();
        sign.rectTransform.SetParent(parent, false);
        (sign.rectTransform.anchoredPosition, sign.rectTransform.sizeDelta) = (place, Vector2.one * size);
        (sign.kind, sign.size, sign.wide, sign.color, sign.raycastTarget) = (kind, size, Mathf.Max(1.6f, size * 0.1f), color, false);
        return sign;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Draw(mesh, Edge, new Color(Dark.r, Dark.g, Dark.b, Dark.a * color.a));
        Draw(mesh, 0f, color);
    }

    void Draw(VertexHelper mesh, float more, Color colour)
    {
        void Path(params float[] at)
        {
            for (int i = 0; i + 3 < at.Length; i += 2) Stroke(mesh, new Vector2(at[i], at[i + 1]) * size, new Vector2(at[i + 2], at[i + 3]) * size, wide / 2f + more, colour);
        }
        void Dot(float x, float y, float far) => Disc(mesh, new Vector2(x, y) * size, far * size + more, colour);
        switch (kind)
        {
            case SignKind.Tick: Path(-0.34f, 0f, -0.08f, -0.28f, 0.36f, 0.32f); break;
            case SignKind.Plus:
                Path(-0.4f, 0f, 0.4f, 0f);
                Path(0f, -0.4f, 0f, 0.4f);
                break;
            case SignKind.Left: Path(0.2f, 0.36f, -0.22f, 0f, 0.2f, -0.36f); break;
            case SignKind.Right: Path(-0.2f, 0.36f, 0.22f, 0f, -0.2f, -0.36f); break;
            case SignKind.Copy:
                Path(-0.12f, 0.4f, 0.38f, 0.4f, 0.38f, -0.2f, -0.12f, -0.2f, -0.12f, 0.4f);
                Path(-0.12f, 0.18f, -0.36f, 0.18f, -0.36f, -0.42f, 0.14f, -0.42f, 0.14f, -0.2f);
                break;
            case SignKind.Gear:
                for (int i = 0; i < 8; i++)
                {
                    Vector2 a = Way(i / 8f), b = Way((i + 1) / 8f);
                    Path(a.x * 0.25f, a.y * 0.25f, b.x * 0.25f, b.y * 0.25f);
                    Path(a.x * 0.3f, a.y * 0.3f, a.x * 0.42f, a.y * 0.42f);
                }
                break;
            case SignKind.Bomb:
                Dot(-0.06f, -0.1f, 0.3f);
                Path(0.12f, 0.12f, 0.24f, 0.3f, 0.4f, 0.36f);
                break;
            case SignKind.Person:
                Dot(0f, 0.24f, 0.17f);
                Dot(0f, -0.16f, 0.22f);
                Path(-0.17f, -0.36f, 0.17f, -0.36f);
                break;
            case SignKind.Diamond: Path(0f, 0.42f, 0.32f, 0f, 0f, -0.42f, -0.32f, 0f, 0f, 0.42f); break;
        }
    }

    static Vector2 Way(float part) => new Vector2(Mathf.Cos(part * Mathf.PI * 2f), Mathf.Sin(part * Mathf.PI * 2f));

    static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float half, Color colour)
    {
        Vector2 way = (b - a).normalized, across = new Vector2(-way.y, way.x);
        a -= way * half * 0.7f;
        b += way * half * 0.7f;
        int first = mesh.currentVertCount;
        Color none = new Color(colour.r, colour.g, colour.b, 0f);
        foreach (Vector2 at in new[] { a, b })
        {
            mesh.AddVert(at - across * (half + Soft), none, Vector4.zero);
            mesh.AddVert(at - across * half, colour, Vector4.zero);
            mesh.AddVert(at + across * half, colour, Vector4.zero);
            mesh.AddVert(at + across * (half + Soft), none, Vector4.zero);
        }
        for (int i = first; i < first + 3; i++)
        {
            mesh.AddTriangle(i, i + 1, i + 5);
            mesh.AddTriangle(i, i + 5, i + 4);
        }
    }

    static void Disc(VertexHelper mesh, Vector2 middle, float far, Color colour)
    {
        int first = mesh.currentVertCount;
        Color none = new Color(colour.r, colour.g, colour.b, 0f);
        mesh.AddVert(middle, colour, Vector4.zero);
        for (int i = 0; i < Round; i++)
        {
            mesh.AddVert(middle + Way(i / (float)Round) * far, colour, Vector4.zero);
            mesh.AddVert(middle + Way(i / (float)Round) * (far + Soft), none, Vector4.zero);
        }
        for (int i = 0; i < Round; i++)
        {
            int a = first + 1 + i * 2, b = first + 1 + (i + 1) % Round * 2;
            mesh.AddTriangle(first, a, b);
            mesh.AddTriangle(a, a + 1, b + 1);
            mesh.AddTriangle(a, b + 1, b);
        }
    }
}
