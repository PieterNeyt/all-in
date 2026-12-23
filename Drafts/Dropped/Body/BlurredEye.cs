using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// Blurs the half of a lost eye, before bloom and colour. Cameras without LostEye, or with both eyes, get no pass at all.
public class BlurredEye : ScriptableRendererFeature
{
    const int Smaller = 4;
    static readonly int LostId = Shader.PropertyToID("_Lost"), FigureId = Shader.PropertyToID("_Figure");
    static readonly int BlitId = Shader.PropertyToID("_BlitTexture"), ScaleId = Shader.PropertyToID("_BlitScaleBias");
    static readonly int SoftId = Shader.PropertyToID("_SoftTexture"), HeavyId = Shader.PropertyToID("_HeavyTexture");

    public Shader Shader;

    Material material;
    BlurPass pass;

    public override void Create()
    {
        CoreUtils.Destroy(material);
        // Just added, it has no shader yet; Create runs again when it gets one.
        material = Shader == null ? null : CoreUtils.CreateEngineMaterial(Shader);
        pass = new BlurPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true };
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!renderingData.cameraData.camera.TryGetComponent(out LostEye eye) || eye.Blur == Vector2.zero) return;
        material.SetVector(LostId, eye.Blur);
        material.SetVector(FigureId, eye.Figure);
        pass.Material = material;
        renderer.EnqueuePass(pass);
    }

    class BlurPass : ScriptableRenderPass
    {
        public Material Material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        class Data
        {
            public Material Material;
            public MaterialPropertyBlock Block;
            public TextureHandle Sharp, Soft, Heavy;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            RenderTextureDescriptor screen = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
            TextureHandle sharp = resources.cameraColor;

            var full = new TextureDesc(screen.width, screen.height)
            {
                format = graph.GetTextureDesc(sharp).format, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Eye picture"
            };
            TextureDesc small = full;
            (small.width, small.height) = (Mathf.Max(1, screen.width / Smaller), Mathf.Max(1, screen.height / Smaller));

            TextureHandle Blur(TextureHandle from, int step, string name)
            {
                small.name = name;
                TextureHandle to = graph.CreateTexture(small);
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(from, to, Material, step), name);
                return to;
            }
            TextureHandle little = Blur(sharp, 0, "Eye small");
            TextureHandle soft = Blur(Blur(little, 1, "Eye soft across"), 2, "Eye soft");
            TextureHandle heavy = Blur(Blur(soft, 3, "Eye heavy across"), 4, "Eye heavy");

            TextureHandle picture = graph.CreateTexture(full);
            using (var builder = graph.AddRasterRenderPass<Data>("Eye together", out Data data))
            {
                (data.Material, data.Block, data.Sharp, data.Soft, data.Heavy) = (Material, block, sharp, soft, heavy);
                builder.UseTexture(sharp);
                builder.UseTexture(soft);
                builder.UseTexture(heavy);
                builder.SetRenderAttachment(picture, 0, AccessFlags.WriteAll);
                builder.SetRenderFunc(static (Data data, RasterGraphContext context) =>
                {
                    data.Block.SetTexture(BlitId, data.Sharp);
                    data.Block.SetTexture(SoftId, data.Soft);
                    data.Block.SetTexture(HeavyId, data.Heavy);
                    data.Block.SetVector(ScaleId, new Vector4(1f, 1f, 0f, 0f));
                    context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 5, MeshTopology.Triangles, 3, 1, data.Block);
                });
            }
            // Everything after this goes on with the new picture; nothing is copied back.
            resources.cameraColor = picture;
        }
    }
}
