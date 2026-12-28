using UnityEngine;
using UnityEngine.UI;

// A name in its colour and style, with the title small below it. NameInk.shader draws the edge, the letters and what moves, so the letters are only
// made again when the words or the choice change, and all names on a page are one material.
public class NameInk : BaseMeshEffect
{
    const float TitleSmall = 0.66f, Unit = 20f;
    static readonly int calm = Shader.PropertyToID("_NameCalm");
    static readonly Color32 titleColour = new Color32(222, 208, 180, 255);
    static Material ink;

    // Behind a name on paper: the colours are made for the dark.
    public static readonly Color Dark = new Color32(30, 23, 28, 255);

    NameInk title;
    NameLook look;

    public Text Words { get; private set; }
    public Text Title => title.Words;

    public static NameInk Write(Transform parent, int size, Vector2 place, Vector2 room, TextAnchor side)
    {
        NameInk name = One(parent, size, place, room, side);
        int small = Mathf.RoundToInt(size * TitleSmall);
        name.title = One(name.transform, small, new Vector2(0f, -size * 0.92f), new Vector2(room.x, small * 1.5f), side);
        name.Title.color = titleColour;
        return name;
    }

    static NameInk One(Transform parent, int size, Vector2 place, Vector2 room, TextAnchor side)
    {
        if (ink == null) ink = new Material(Resources.Load<Shader>("Names/NameInk"));
        Text words = Paper.Write(parent, "", size, place, room, side, Color.white);
        words.supportRichText = false;
        // Fourteen times a W is written smaller.
        (words.resizeTextForBestFit, words.resizeTextMinSize, words.resizeTextMaxSize) = (true, 8, size);
        words.material = ink;
        words.GetComponentInParent<Canvas>(true).rootCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
        NameInk made = words.gameObject.AddComponent<NameInk>();
        made.Words = words;
        return made;
    }

    // Can be called every frame.
    public void Show(string called, NameLook wanted)
    {
        Words.text = called;
        Title.text = wanted.TitleWords;
        if (look.Colour == wanted.Colour && look.Style == wanted.Style) return;
        look = wanted;
        Words.SetVerticesDirty();
    }

    // Only the colour, for words that are no name.
    public void Paint(int colour)
    {
        if (look.Colour == colour) return;
        look.Colour = (byte)colour;
        Words.SetVerticesDirty();
    }

    void Update() => Shader.SetGlobalFloat(calm, Settings.FewFlashes.IsOn ? 1f : 0f);

    // Every letter twice, first all that is behind and then all the ink, with room around it for what the shader draws there.
    public override void ModifyMesh(VertexHelper letters)
    {
        int count = letters.currentVertCount / 4;
        if (!IsActive() || count == 0) return;
        var corners = new UIVertex[count * 4];
        Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
        for (int i = 0; i < corners.Length; i++)
        {
            letters.PopulateUIVertex(ref corners[i], i);
            low = Vector2.Min(low, corners[i].position);
            high = Vector2.Max(high, corners[i].position);
        }
        letters.Clear();
        // The shader measures in letters of 20.
        float unit = Words.fontSize / Unit, wide = look.Style == 0 ? 3f : 6f, tall = look.Style == 0 ? 3f : 14f;
        bool isTitle = title == null;
        int kind = look.Style * 2 + (look.Colour == NameColour.Rainbow ? 32 : 0);
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < count; i++)
            {
                UIVertex topLeft = corners[i * 4], topRight = corners[i * 4 + 1], bottomRight = corners[i * 4 + 2], bottomLeft = corners[i * 4 + 3];
                Vector2 size = (topRight.position - bottomLeft.position) / unit;
                // A space.
                if (size.x <= 0f || size.y <= 0f) continue;
                Vector2 right = (bottomRight.uv0 - bottomLeft.uv0) / size.x, up = (topLeft.uv0 - bottomLeft.uv0) / size.y;
                Vector2 from = ((Vector2)bottomLeft.position - low) / unit;
                float bottom = -from.y - tall, top = (high.y - low.y) / unit - from.y + tall;
                int first = letters.currentVertCount;
                for (int corner = 0; corner < 4; corner++)
                {
                    var at = new Vector2(corner is 0 or 3 ? -wide : size.x + wide, corner < 2 ? top : bottom);
                    UIVertex made = bottomLeft;
                    made.position += (Vector3)(at * unit);
                    if (!isTitle) made.color = NameColour.At(look.Colour, Mathf.InverseLerp(low.x, high.x, made.position.x));
                    made.uv0 = at;
                    made.uv1 = new Vector4(bottomLeft.uv0.x, bottomLeft.uv0.y, right.x, right.y);
                    made.uv2 = new Vector4(up.x, up.y, size.x, size.y);
                    made.uv3 = new Vector4(from.x + at.x, from.y + at.y, kind + layer, (high.y - low.y) / unit);
                    letters.AddVert(made);
                }
                letters.AddTriangle(first, first + 1, first + 2);
                letters.AddTriangle(first + 2, first + 3, first);
            }
    }
}
