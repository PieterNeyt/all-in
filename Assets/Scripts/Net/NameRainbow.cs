using UnityEngine;
using UnityEngine.UI;

// All colours run through the letters, from left to right.
public class NameRainbow : BaseMeshEffect
{
    const float Wide = 150f, Fast = 0.35f, Soft = 0.65f;

    void Update() => graphic.SetVerticesDirty();

    public override void ModifyMesh(VertexHelper letters)
    {
        if (!IsActive()) return;
        UIVertex corner = default;
        for (int i = 0; i < letters.currentVertCount; i++)
        {
            letters.PopulateUIVertex(ref corner, i);
            Color colour = Color.HSVToRGB(Mathf.Repeat(corner.position.x / Wide - Time.unscaledTime * Fast, 1f), Soft, 1f);
            colour.a = corner.color.a / 255f;
            corner.color = colour;
            letters.SetUIVertex(corner, i);
        }
    }
}
