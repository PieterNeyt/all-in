using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Somebody real, drawn once more in the dollhouse: every part as it moves now on his own body. No copies of objects and no second animation.
public class FinaleFolk
{
    // From this far away an eyelid is less than a pixel, and nothing needs its finest shape. In metres.
    const float Whole = 9f, Small = 0.15f;

    readonly Transform root, head;
    readonly (Mesh mesh, Material material, Transform at, bool isHead, bool isSmall)[] parts;

    public FinaleFolk(Transform root, Transform head)
    {
        (this.root, this.head) = (root, head);
        MeshRenderer[] all = Array.FindAll(root.GetComponentsInChildren<MeshRenderer>(), r => r.name != "Shadow");
        parts = Array.ConvertAll(all, r => (r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial, r.transform, r.transform.IsChildOf(head), r.bounds.size.magnitude < Small));
    }

    public string Counted(float far) => $"{parts.Count(p => far < Whole || !p.isSmall)} draws, {parts.Where(p => far < Whole || !p.isSmall).Sum(p => (long)p.mesh.GetLod(0, Level(p.mesh, far)).indexCount / 3):N0} triangles";

    static int Level(Mesh mesh, float far) => Mathf.Clamp((int)Mathf.Log(Mathf.Max(1f, far / 2.5f), 2f), 0, mesh.lodCount - 1);

    // Feet at a place in the world. Back: degrees that the head lies in the neck.
    public void Draw(Camera view, Vector3 feet, Quaternion turn, float back = 0f)
    {
        float far = (view.transform.position - feet).magnitude;
        Matrix4x4 to = Matrix4x4.TRS(feet, turn, Vector3.one) * Matrix4x4.TRS(root.position, root.rotation, Vector3.one).inverse;
        Matrix4x4 bent = to * Matrix4x4.Translate(head.position) * Matrix4x4.Rotate(Quaternion.AngleAxis(-back, root.right)) * Matrix4x4.Translate(-head.position);
        foreach ((Mesh mesh, Material material, Transform at, bool isHead, bool isSmall) in parts)
            if (far < Whole || !isSmall)
                Graphics.RenderMesh(new RenderParams(material) { camera = view, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, forceMeshLod = Level(mesh, far) }, mesh, 0, (isHead ? bent : to) * at.localToWorldMatrix);
    }
}
