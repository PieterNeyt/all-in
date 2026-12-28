using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// Draws a TripLook: hands the surfaces their part of it, and does the whole picture itself. Before bloom and tonemapping, so what stays glows as well.
public class TripPass : ScriptableRenderPass, IDisposable
{
    // Lines of what stays of the last frames: few, because it is soft anyway. The same at every size of the picture, so that AutoQuality does not wipe it.
    const int Lines = 400;
    // Seconds that something stays, and what happens to it every second.
    const float Shortest = 0.12f, Longest = 0.6f, Grows = 0.22f, Turns = 0.1f, Hue = -1.3f;

    static readonly int BreathId = Shader.PropertyToID("_Breath"), MeltId = Shader.PropertyToID("_Melt"), ColoredId = Shader.PropertyToID("_Colored"), SecondsId = Shader.PropertyToID("_TripSeconds"), EyeId = Shader.PropertyToID("_TripEye"),
        ScreenId = Shader.PropertyToID("_TripScreen"), TrailId = Shader.PropertyToID("_TripTrail"), ClockId = Shader.PropertyToID("_TripClock"), BeforeId = Shader.PropertyToID("_Before"), PictureId = Shader.PropertyToID("_BlitTexture"), PlaceId = Shader.PropertyToID("_BlitScaleBias");

    class Data
    {
        public TextureHandle Picture, Before;
        public Material Material;
        public MaterialPropertyBlock Own;
    }

    readonly Material material;
    // A material is only read when the frame is drawn, and then the first pass would read what it writes. A block is copied at once.
    readonly MaterialPropertyBlock own = new MaterialPropertyBlock();
    readonly RTHandle[] trails = new RTHandle[2];
    int newest, lastFrame = -9;
    TripLook look;
    float step;

    public TripPass()
    {
        renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        requiresIntermediateTexture = true;
        material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("Trip/TripScreen"));
    }

    public void Dispose()
    {
        CoreUtils.Destroy(material);
        foreach (RTHandle trail in trails) trail?.Release();
        Sober();
    }

    public static void Sober()
    {
        Shader.SetGlobalFloat(BreathId, 0f);
        Shader.SetGlobalFloat(MeltId, 0f);
        Shader.SetGlobalFloat(ColoredId, 0f);
    }

    // The next picture starts without a trail.
    public void Forget() => lastFrame = -9;

    // For this camera, just before it draws. Seconds is any clock, step how long the last frame took.
    public void Prepare(Camera camera, TripLook now, float seconds, float frame)
    {
        (look, step) = (now, frame);
        Shader.SetGlobalFloat(BreathId, now.Breath);
        Shader.SetGlobalFloat(MeltId, now.Melt);
        Shader.SetGlobalFloat(ColoredId, now.Color);
        Shader.SetGlobalFloat(SecondsId, seconds);
        Shader.SetGlobalVector(EyeId, camera.transform.position);
        material.SetFloat(ClockId, seconds);
        if (now.Trails > 0f || now.Split > 0f || now.Swirl > 0f) camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
    {
        var resources = frame.Get<UniversalResourceData>();
        Camera camera = frame.Get<UniversalCameraData>().camera;
        TextureHandle picture = resources.cameraColor, before = TextureHandle.nullHandle;
        material.SetVector(ScreenId, new Vector4(look.Trails, look.Split, look.Swirl, camera.aspect));

        if (look.Trails > 0f)
        {
            var size = new RenderTextureDescriptor(Mathf.RoundToInt(Lines * camera.aspect), Lines, GraphicsFormat.B10G11R11_UFloatPack32, 0);
            bool isNew = Time.frameCount - lastFrame > 1;
            for (int i = 0; i < 2; i++) isNew |= RenderingUtils.ReAllocateHandleIfNeeded(ref trails[i], size, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "Trip trail");
            lastFrame = Time.frameCount;
            float stays = isNew ? 0f : Mathf.Exp(-step / Mathf.Lerp(Shortest, Longest, look.Trails));
            material.SetVector(TrailId, new Vector4(stays, 1f - Grows * step, Turns * step, Hue * step));
            TextureHandle old = graph.ImportTexture(trails[newest]);
            newest = 1 - newest;
            before = graph.ImportTexture(trails[newest]);
            Draw(graph, "Trip trail", 0, picture, old, before);
        }

        TextureDesc description = graph.GetTextureDesc(picture);
        (description.name, description.clearBuffer) = ("Trip picture", false);
        TextureHandle result = graph.CreateTexture(description);
        Draw(graph, "Trip picture", 1, picture, before, result);
        resources.cameraColor = result;
    }

    void Draw(RenderGraph graph, string name, int pass, TextureHandle picture, TextureHandle before, TextureHandle into)
    {
        using IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass(name, out Data data);
        (data.Picture, data.Before, data.Material, data.Own) = (picture, before, material, own);
        builder.UseTexture(picture);
        if (before.IsValid()) builder.UseTexture(before);
        builder.SetRenderAttachment(into, 0);
        if (pass == 0) builder.SetRenderFunc(static (Data d, RasterGraphContext context) => Blit(d, context, 0));
        else builder.SetRenderFunc(static (Data d, RasterGraphContext context) => Blit(d, context, 1));
    }

    static void Blit(Data data, RasterGraphContext context, int pass)
    {
        data.Own.Clear();
        data.Own.SetTexture(PictureId, data.Picture);
        data.Own.SetVector(PlaceId, new Vector4(1f, 1f, 0f, 0f));
        if (data.Before.IsValid()) data.Own.SetTexture(BeforeId, data.Before);
        context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, pass, MeshTopology.Triangles, 3, 1, data.Own);
    }
}
