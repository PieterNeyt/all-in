using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The real room as a part of the dollhouse: below the saw it stays as it is, above it everything goes along with the lid. Nothing of the room itself is moved.
public class SawnRoom
{
    // Whatever hangs from a ceiling, and what a room is built of; as DollCastle knows them.
    static readonly string[] overhead = { "Vault", "Ceiling", "Dome", "Hull", "Frames", "Beam head", "Skylights", "Chandelier", "Dining hall chandelier", "Crypt bells", "Drug hood", "Pendulum", "Roots", "Ritual censer", "Ritual chimes" }, built = { "Shell", "Ports" };
    static readonly int sides = Shader.PropertyToID("_DoorwaySides");
    // A number of Doorway.hlsl that no room has: what is above the saw.
    const uint Above = 8;
    // What begins higher than this above the floor hangs. The last of the planes of a room is always free.
    const float Hangs = 1.2f;
    // Nothing may hang this near over whoever is lifted.
    const float Clear = 2.5f;
    const int Last = Sightlines.PerRoom - 1;

    readonly Transform room, lid;
    readonly float saw;
    readonly GameObject copies;
    readonly List<Renderer> hanging = new List<Renderer>();
    readonly List<MeshRenderer> whole = new List<MeshRenderer>();
    readonly List<Vector4> planes = new List<Vector4>();
    readonly uint number;
    Vector4 wasBelow, wasAbove;
    bool isSawn;

    // The lid lies on it now.
    public SawnRoom(Room room, bool isHall, float saw, Vector3 eye, Transform lid)
    {
        (this.room, this.lid, this.saw) = (room.transform, lid, saw);
        copies = new GameObject("Above the saw");
        copies.transform.SetParent(lid, false);
        copies.SetActive(false);
        foreach (MeshRenderer part in room.GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled || !part.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
            if (number == 0) number = part.GetShaderUserValue();
            float low = this.room.InverseTransformPoint(part.bounds.min).y, high = this.room.InverseTransformPoint(part.bounds.max).y;
            bool isShell = isHall ? Belongs(part.transform, "Hall") : Belongs(part.transform, built) || part.GetComponentInParent<Door>() != null;
            Vector3 aside = part.bounds.ClosestPoint(eye) - eye;
            bool isOverhead = Belongs(part.transform, overhead) || (!isShell && part.bounds.min.y > eye.y && aside.x * aside.x + aside.z * aside.z < Clear * Clear);
            if (high < saw && !isOverhead) continue;
            bool isHanging = isOverhead || low > Hangs, isBuilt = isHall || isShell;
            // What only casts a shadow goes with what it belongs to.
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
            {
                if (isHanging) hanging.Add(part);
                continue;
            }
            if (!isHanging && !isBuilt)
            {
                whole.Add(part);
                continue;
            }
            var copy = new GameObject(part.name).AddComponent<MeshRenderer>();
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            copy.sharedMaterials = part.sharedMaterials;
            copy.shadowCastingMode = ShadowCastingMode.Off;
            // Its shape in the world, also under a parent that was stretched.
            copy.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
            copy.transform.localScale = part.transform.lossyScale;
            copy.transform.SetParent(copies.transform, true);
            copy.SetShaderUserValue(isHanging ? 0 : Above);
            if (isHanging) hanging.Add(part);
        }
    }

    bool Belongs(Transform part, params string[] names)
    {
        for (Transform t = part; t != null && t != room; t = t.parent) if (names.Contains(t.name)) return true;
        return false;
    }

    public void Saw()
    {
        if (isSawn) return;
        isSawn = true;
        copies.SetActive(true);
        foreach (Renderer part in hanging) part.forceRenderingOff = true;
        foreach (MeshRenderer part in whole) part.SetShaderUserValue(0);
        Shader.GetGlobalVectorArray(sides, planes);
        (wasBelow, wasAbove) = (planes[Slot(number)], planes[Slot(Above)]);
        // After House, which fills them for every camera.
        RenderPipelineManager.beginCameraRendering += Cut;
    }

    static int Slot(uint number) => (int)number * Sightlines.PerRoom + Last;

    void Cut(ScriptableRenderContext context, Camera camera)
    {
        Shader.GetGlobalVectorArray(sides, planes);
        planes[Slot(number)] = new Vector4(0f, -1f, 0f, room.position.y + saw);
        Vector3 up = lid.up;
        planes[Slot(Above)] = new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, lid.TransformPoint(Vector3.up * saw)));
        Shader.SetGlobalVectorArray(sides, planes);
    }

    // As it was.
    public void Mend()
    {
        UnityEngine.Object.DestroyImmediate(copies);
        if (!isSawn) return;
        isSawn = false;
        RenderPipelineManager.beginCameraRendering -= Cut;
        (planes[Slot(number)], planes[Slot(Above)]) = (wasBelow, wasAbove);
        Shader.SetGlobalVectorArray(sides, planes);
        foreach (Renderer part in hanging) if (part != null) part.forceRenderingOff = false;
        foreach (MeshRenderer part in whole) if (part != null) part.SetShaderUserValue(number);
    }
}
