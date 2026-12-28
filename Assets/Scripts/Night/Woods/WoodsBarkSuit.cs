using System.Linq;
using UnityEngine;

// Bark on one figure: on every joint the piece that was made for it. It is drawn wherever the skin below it is drawn.
public class WoodsBarkSuit
{
    static readonly int GrownId = Shader.PropertyToID("_Grown");

    readonly (MeshRenderer bark, MeshRenderer skin)[] parts;
    readonly Material own;

    // Bark: a prefab of WoodsBarkModel for whoever this is. Only the pieces whose joint this figure has.
    public WoodsBarkSuit(GameObject bark, Transform figure, bool isArmsOnly)
    {
        MeshRenderer[] pieces = bark.GetComponentsInChildren<MeshRenderer>(true).Where(p => !isArmsOnly || p.name != "Face" && p.name != "Body").ToArray();
        own = new Material(pieces[0].sharedMaterial);
        parts = pieces.Select(p => (piece: p, joint: JointOf(figure, p.name))).Where(p => p.joint != null).Select(p =>
        {
            MeshRenderer made = Object.Instantiate(p.piece, p.joint, false);
            made.sharedMaterial = own;
            return (made, p.joint.GetComponent<MeshRenderer>());
        }).ToArray();
        Show(0f);
    }

    // The dead are one mesh and have no hands of their own.
    static Transform JointOf(Transform figure, string name)
    {
        bool isFist = name.StartsWith("Fist");
        string hand = name.Replace("Fist", "Hand");
        return System.Array.Find(figure.GetComponentsInChildren<Transform>(true), t => isFist ? t.name == "Fist" && t.parent.name == hand : t.name == name);
    }

    public void Show(float grown)
    {
        own.SetFloat(GrownId, grown);
        foreach ((MeshRenderer bark, MeshRenderer skin) in parts)
        {
            (bark.enabled, bark.forceRenderingOff) = (skin.enabled && grown > 0f, skin.forceRenderingOff);
            if (bark.GetShaderUserValue() != skin.GetShaderUserValue()) bark.SetShaderUserValue(skin.GetShaderUserValue());
        }
    }

    public void TakeOff()
    {
        foreach ((MeshRenderer bark, _) in parts) Object.Destroy(bark.gameObject);
        Object.Destroy(own);
    }
}
