using UnityEngine;
using UnityEngine.Rendering;

// Falling leaves around the camera. The graphics card moves them all in one draw; nothing is kept or updated here.
[ExecuteAlways]
public class Leaves : MonoBehaviour
{
    const int Count = 2200;
    static readonly string[] Colors = { "#c9641d", "#a93c18", "#d99a2b", "#8a4a1c" };

    public Material Material;

    Mesh mesh;

    void OnEnable()
    {
        mesh = Build();
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Draw;
        DestroyImmediate(mesh);
    }

    void Draw(ScriptableRenderContext context, Camera camera)
    {
        if (Material == null) return;
        var look = new RenderParams(Material) { camera = camera, worldBounds = new Bounds(camera.transform.position, Vector3.one * 100f), shadowCastingMode = ShadowCastingMode.Off };
        Graphics.RenderMesh(look, mesh, 0, Matrix4x4.identity);
    }

    // Every corner knows its leaf: where it starts (0 to 1) and how it tumbles.
    static Mesh Build()
    {
        var random = new System.Random(2);
        float Next() => (float)random.NextDouble();
        var corners = new Vector3[Count * 4];
        var starts = new Vector4[Count * 4];
        var colors = new Color[Count * 4];
        var triangles = new int[Count * 6];
        Vector3[] shape = { new Vector3(1f, 0f, 0f), new Vector3(0f, 0.12f, 0.6f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0.12f, -0.6f) };
        for (int i = 0; i < Count; i++)
        {
            var start = new Vector4(Next(), Next(), Next(), Next());
            ColorUtility.TryParseHtmlString(Colors[random.Next(Colors.Length)], out Color color);
            for (int k = 0; k < 4; k++)
            {
                corners[i * 4 + k] = shape[k];
                starts[i * 4 + k] = start;
                colors[i * 4 + k] = color.linear;
            }
            int[] order = { 0, 1, 2, 0, 2, 3 };
            for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + order[k];
        }
        var mesh = new Mesh { name = "Leaves", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = corners;
        mesh.SetUVs(0, starts);
        mesh.colors = colors;
        mesh.triangles = triangles;
        return mesh;
    }
}
