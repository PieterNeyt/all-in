using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws things that glow in the dark, also behind furniture, and makes the rest darker. For the glow of the loot, of a task and of the trip.
public class Focus : MonoBehaviour
{
    const int VeilQueue = 3900;
    static readonly int Power = Shader.PropertyToID("_Power"), Test = Shader.PropertyToID("_Test"), Dark = Shader.PropertyToID("_FocusDark");

    public struct Part
    {
        public MeshRenderer Look;
        public Mesh Mesh;
        public int First, Count;
    }

    static Focus here;
    Material veil;
    Mesh screen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Focus").AddComponent<Focus>().gameObject);

    void Awake()
    {
        here = this;
        veil = new Material(Resources.Load<Shader>("Focus/FocusVeil")) { renderQueue = VeilQueue };
        screen = new Mesh { name = "Screen", vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 3f), new Vector3(3f, -1f) }, triangles = new[] { 0, 1, 2 } };
    }

    public static Material Glow(Shader shader, CompareFunction test, float power, int queue)
    {
        var material = new Material(shader) { renderQueue = queue };
        material.SetFloat(Test, (float)test);
        material.SetFloat(Power, power);
        return material;
    }

    public static Part[] PartsIn(MeshRenderer[] looks)
    {
        var parts = new List<Part>();
        foreach (MeshRenderer look in looks)
        {
            Material material = look.sharedMaterial;
            // Flames, water and blood are no things.
            if (material == null || material.renderQueue > (int)RenderQueue.GeometryLast || !look.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
            // Unity puts still things together in one large mesh.
            int first = look.isPartOfStaticBatch ? look.subMeshStartIndex : 0;
            parts.Add(new Part { Look = look, Mesh = filter.sharedMesh, First = first, Count = Mathf.Min(look.sharedMaterials.Length, filter.sharedMesh.subMeshCount - first) });
        }
        return parts.ToArray();
    }

    // Everything but what is drawn after it in this frame.
    public static void Darken(Camera view, float much)
    {
        Shader.SetGlobalFloat(Dark, much);
        Vector3 eye = view.transform.position;
        Graphics.RenderMesh(Way(here.veil, view, new Bounds(eye, Vector3.one)), here.screen, 0, Matrix4x4.Translate(eye));
    }

    public static void Draw(Part part, Material with, Camera view)
    {
        MeshRenderer look = part.Look;
        if (look == null || !look.enabled || look.forceRenderingOff || look.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !look.gameObject.activeInHierarchy) return;
        for (int i = 0; i < part.Count; i++) Graphics.RenderMesh(Way(with, view, look.bounds), part.Mesh, part.First + i, look.localToWorldMatrix);
    }

    public static RenderParams Way(Material material, Camera view, Bounds bounds) => new RenderParams(material) { camera = view, worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off };
}
