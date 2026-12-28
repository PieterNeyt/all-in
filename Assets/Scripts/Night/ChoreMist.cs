using UnityEngine;
using UnityEngine.Rendering;

// Steam that shoots out of a place and hangs there. Every puff is a sheet that looks at the eye.
public class ChoreMist
{
    static readonly int Strength = Shader.PropertyToID("_Strength"), Colour = Shader.PropertyToID("_Color");

    readonly Material material;
    readonly Matrix4x4[] puffs;
    readonly float[] strengths;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    readonly Mesh sheet;

    public ChoreMist(Material material, int count)
    {
        (this.material, puffs, strengths) = (material, new Matrix4x4[count], new float[count]);
        sheet = new Mesh { name = "Mist", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
    }

    public void Gone() => Object.Destroy(sheet);

    // Every frame. All in the world; much is from 0 to 1.
    public void Show(int room, Vector3 from, Vector3 way, float size, float much, Color colour)
    {
        if (much <= 0.01f) return;
        Vector3 eye = Crew.Now.View.transform.position;
        for (int i = 0; i < puffs.Length; i++)
        {
            float own = i * 0.618f % 1f, part = Mathf.Repeat(Time.time * (0.5f + 0.35f * own) + own * 7f, 1f), aside = i * 2.4f;
            Vector3 at = from + way * (1f - (1f - part) * (1f - part)) + new Vector3(Mathf.Sin(aside) * 0.35f * part, 0.55f * part * part, Mathf.Cos(aside) * 0.35f * part) * size;
            puffs[i] = Matrix4x4.TRS(at, Quaternion.LookRotation(at - eye), Vector3.one * (size * Mathf.Lerp(0.25f, 1f, part)));
            strengths[i] = much * Mathf.Sin(part * Mathf.PI);
        }
        block.SetFloatArray(Strength, strengths);
        block.SetColor(Colour, colour);
        Graphics.RenderMeshInstanced(new RenderParams(material) { rendererShaderUserValue = (uint)room + 1, matProps = block, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(from, Vector3.one * 6f) }, sheet, 0, puffs);
    }
}
