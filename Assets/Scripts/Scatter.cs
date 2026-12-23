using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Hundreds of the same thing (trees, grass) without an object each. Drawn per patch, so what is out of sight costs nothing.
[ExecuteAlways]
public class Scatter : MonoBehaviour
{
    const float Patch = 60f;

    public Mesh Mesh;
    public Material Material;
    public Vector4[] Spots; // place, size
    public bool Shadows;

    readonly List<(Matrix4x4[] places, Bounds bounds)> patches = new List<(Matrix4x4[], Bounds)>();

    void OnEnable()
    {
        Sort();
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

    public void Sort()
    {
        patches.Clear();
        if (Spots == null || Mesh == null) return;
        foreach (var patch in Spots.GroupBy(s => (Mathf.FloorToInt(s.x / Patch), Mathf.FloorToInt(s.z / Patch))))
        {
            Matrix4x4[] places = patch.Select(s => Matrix4x4.TRS(s, Quaternion.Euler(0f, s.x * 77f + s.z * 131f, 0f), Vector3.one * s.w)).ToArray();
            var bounds = new Bounds(patch.First(), Vector3.zero);
            foreach (Vector4 spot in patch) bounds.Encapsulate(new Bounds((Vector3)spot + Mesh.bounds.center * spot.w, Mesh.bounds.size * spot.w * 1.5f));
            patches.Add((places, bounds));
        }
    }

    void Draw(ScriptableRenderContext context, Camera camera)
    {
        foreach ((Matrix4x4[] places, Bounds bounds) in patches)
        {
            var look = new RenderParams(Material) { camera = camera, worldBounds = bounds, receiveShadows = true, shadowCastingMode = Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(look, Mesh, 0, places);
        }
    }
}
