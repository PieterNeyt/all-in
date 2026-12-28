using System;
using UnityEngine;
using UnityEngine.Rendering;

// A cloud of flat puffs that always look at the camera: fire, smoke or dust. Whoever has it says where each of them is.
public class Puffs
{
    static readonly int Strength = Shader.PropertyToID("_Strength");
    static Mesh square;

    readonly Matrix4x4[] places;
    readonly float[] strengths;
    readonly Material haze;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    public Puffs(int count, Color color, float thick)
    {
        (places, strengths) = (new Matrix4x4[count], new float[count]);
        haze = new Material(Shader.Find("All In/Haze")) { name = "Puffs", enableInstancing = true };
        haze.SetColor("_Color", color);
        haze.SetFloat("_Thick", thick);
        if (square == null) square = new Mesh
        {
            name = "Puff", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 },
        };
    }

    public void Gone() => UnityEngine.Object.Destroy(haze);

    // Room: the number of the room it is drawn in, -1 for everywhere.
    public void Draw(Camera view, int room, Func<int, (Vector3 at, float size, float strength)> puff)
    {
        Vector3 eye = view.transform.position;
        var all = new Bounds(eye, Vector3.one);
        for (int i = 0; i < places.Length; i++)
        {
            (Vector3 at, float size, float strength) = puff(i);
            Vector3 way = at - eye;
            places[i] = strength <= 0f || way.sqrMagnitude < 0.01f ? Matrix4x4.zero : Matrix4x4.TRS(at, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, i * 67f), Vector3.one * size);
            strengths[i] = strength;
            all.Encapsulate(at);
        }
        block.SetFloatArray(Strength, strengths);
        all.Expand(10f);
        Graphics.RenderMeshInstanced(new RenderParams(haze) { rendererShaderUserValue = (uint)(room + 1), camera = view, shadowCastingMode = ShadowCastingMode.Off, matProps = block, worldBounds = all }, square, 0, places);
    }
}
