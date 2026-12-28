using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The moon behind the windows of the throne room: tells the shaders where it stands (Glass.hlsl), and draws the shafts and the dust in it. No lamp, and it moves and turns with its room.
public class ThroneLight : MonoBehaviour
{
    const int Grains = 700;
    // Of whoever stands in the light, and of him.
    const float BodyHigh = 1.72f, CrouchedHigh = 1.05f, HisHigh = 2.35f;
    // A cloud now and then, very slowly.
    const float Cloud = 0.16f, CloudPace = 0.045f;

    static readonly int Colors = Shader.PropertyToID("_GlassColors"), Depths = Shader.PropertyToID("_GlassDepths"), Into = Shader.PropertyToID("_GlassInto"), Way = Shader.PropertyToID("_GlassWay"), FaceId = Shader.PropertyToID("_GlassFace"), Behind = Shader.PropertyToID("_GlassZ"), Number = Shader.PropertyToID("_GlassRoom"), BodiesId = Shader.PropertyToID("_GlassBodies"),
        Thick = Shader.PropertyToID("_Thick"), FromRoom = Shader.PropertyToID("_FromRoom"), DustLow = Shader.PropertyToID("_DustLow"), DustSize = Shader.PropertyToID("_DustSize"), DustBright = Shader.PropertyToID("_DustBright");

    public Room Room;
    public Texture2D Windows, Shadow;
    public Material Shafts, Dust;
    // In the room: to the moon, the low corner and size of the wall with the windows, and how deep in the wall the glass stands.
    public Vector3 ToMoon;
    public Rect Face;
    public float GlassZ;
    // Where there is air.
    public Bounds Air;
    public float Bright = 5f, AirThick = 0.012f, GrainBright = 3f;

    readonly Vector4[] bodies = new Vector4[Crew.Most + 1];
    Mesh box, grains;
    MaterialPropertyBlock shafts, dust;

    void Awake() => (box, grains, shafts, dust) = (Box(), Build(), new MaterialPropertyBlock(), new MaterialPropertyBlock());

    void OnDestroy()
    {
        Destroy(box);
        Destroy(grains);
    }

    void OnEnable() => RenderPipelineManager.beginContextRendering += Send;

    void OnDisable()
    {
        RenderPipelineManager.beginContextRendering -= Send;
        Shader.SetGlobalFloat(Number, 0f);
    }

    // Right before drawing, because the castle may still have moved the room.
    void Send(ScriptableRenderContext context, List<Camera> cameras)
    {
        Shader.SetGlobalFloat(Number, Room.IsShown ? NightRing.Throne + 1 : 0f);
        if (!Room.IsShown) return;
        for (int i = 0; i < Crew.Most; i++) bodies[i] = Body(i);
        Vector3 him = transform.InverseTransformPoint(House.Now.Him.transform.position);
        bodies[Crew.Most] = new Vector4(him.x, him.y, him.z, HisHigh);
        Shader.SetGlobalVectorArray(BodiesId, bodies);
        Shader.SetGlobalTexture(Colors, Windows);
        Shader.SetGlobalTexture(Depths, Shadow);
        Shader.SetGlobalMatrix(Into, transform.worldToLocalMatrix);
        Shader.SetGlobalVector(Way, new Vector4(ToMoon.x, ToMoon.y, ToMoon.z, Bright * (1f - Cloud + Cloud * Mathf.Sin(Time.time * CloudPace * 2f * Mathf.PI))));
        Shader.SetGlobalVector(FaceId, new Vector4(Face.xMin, Face.yMin, 1f / Face.width, 1f / Face.height));
        Shader.SetGlobalFloat(Behind, GlassZ);
    }

    // Height 0 throws no shadow.
    static Vector4 Body(int body)
    {
        if (!Crew.Now.IsPlaying(body) || Crew.Now.IsGone(body)) return new Vector4(0f, -100f, 0f, 0f);
        RoomSpot spot = Crew.Now.At(body);
        return spot.Room == NightRing.Throne ? new Vector4(spot.At.x, spot.At.y, spot.At.z, Mathf.Lerp(BodyHigh, CrouchedHigh, Crew.Now.StateOf(body).Crouched)) : new Vector4(0f, -100f, 0f, 0f);
    }

    void LateUpdate()
    {
        if (!Room.IsShown) return;
        shafts.SetFloat(Thick, AirThick);
        Vector3 middle = transform.TransformPoint(Air.center);
        var around = new Bounds(middle, Vector3.one * Air.size.magnitude);
        RenderParams Look(Material material, MaterialPropertyBlock block) => new RenderParams(material) { rendererShaderUserValue = NightRing.Throne + 1, matProps = block, shadowCastingMode = ShadowCastingMode.Off, worldBounds = around };
        Graphics.RenderMesh(Look(Shafts, shafts), box, 0, transform.localToWorldMatrix * Matrix4x4.TRS(Air.center, Quaternion.identity, Air.size));
        dust.SetMatrix(FromRoom, transform.localToWorldMatrix);
        dust.SetVector(DustLow, Air.min);
        dust.SetVector(DustSize, Air.size);
        dust.SetFloat(DustBright, GrainBright);
        Graphics.RenderMesh(Look(Dust, dust), grains, 0, Matrix4x4.identity);
    }

    static Mesh Box()
    {
        var corners = new Vector3[8];
        for (int i = 0; i < 8; i++) corners[i] = new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f);
        return new Mesh { name = "Glass air", vertices = corners, triangles = new[] { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3 } };
    }

    // Every corner knows its grain: four numbers from 0 to 1 that say where it is and what it looks like.
    static Mesh Build()
    {
        var random = new System.Random(9);
        float Next() => (float)random.NextDouble();
        var corners = new Vector3[Grains * 4];
        var starts = new Vector4[Grains * 4];
        var triangles = new int[Grains * 6];
        int[] order = { 0, 1, 2, 0, 2, 3 };
        for (int i = 0; i < Grains; i++)
        {
            var start = new Vector4(Next(), Next(), Next(), Next());
            for (int k = 0; k < 4; k++) (corners[i * 4 + k], starts[i * 4 + k]) = (new Vector3(k is 0 or 3 ? -1f : 1f, k < 2 ? -1f : 1f), start);
            for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + order[k];
        }
        var mesh = new Mesh { name = "Glass dust", vertices = corners, triangles = triangles };
        mesh.SetUVs(0, starts);
        return mesh;
    }
}
