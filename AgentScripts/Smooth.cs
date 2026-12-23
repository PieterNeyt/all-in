using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The same view with time running, once for every way of smoothing.
public static class Smooth
{
    public static async Task<string> All()
    {
        var pipe = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        string kept = EditorJsonUtility.ToJson(pipe), log = $"filter {pipe.upscalingFilter} scale {pipe.renderScale}\n";
        var eye = Camera.main.GetUniversalAdditionalCameraData();
        var player = UnityEngine.Object.FindObjectsByType<Player>().First(p => p.HasControl);
        player.HasControl = false;
        player.Place(new Vector3(0f, 0f, 1.1f), 0f, 0f);
        QualitySettings.vSyncCount = 0;
        async Task Try(string name, AntialiasingMode mode, UpscalingFilterSelection filter, float scale, int msaa)
        {
            (eye.antialiasing, eye.antialiasingQuality, pipe.upscalingFilter, pipe.renderScale, pipe.msaaSampleCount) = (mode, AntialiasingQuality.High, filter, scale, msaa);
            await Task.Delay(1500);
            int frames = 0; float from = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < from + 2f) { await Task.Yield(); frames++; }
            log += $"{name}: {2000f / frames:0.0} ms, taa {eye.taaSettings.quality}, hdr {pipe.supportsHDR}, stack {eye.cameraStack.Count}, camera msaa {Camera.main.allowMSAA}\n";
            ScreenCapture.CaptureScreenshot($"Temp/Shots/smooth {name}.png");
            await Task.Delay(400);
        }
        try
        {
            await Try("none", AntialiasingMode.None, UpscalingFilterSelection.Auto, 1f, 1);
            await Try("smaa", AntialiasingMode.SubpixelMorphologicalAntiAliasing, UpscalingFilterSelection.Auto, 1f, 1);
            await Try("taa", AntialiasingMode.TemporalAntiAliasing, UpscalingFilterSelection.Auto, 1f, 1);
            await Try("stp100", AntialiasingMode.TemporalAntiAliasing, UpscalingFilterSelection.STP, 1f, 1);
            await Try("stp75", AntialiasingMode.TemporalAntiAliasing, UpscalingFilterSelection.STP, 0.75f, 1);
            await Try("msaa4", AntialiasingMode.None, UpscalingFilterSelection.Auto, 1f, 4);
        }
        finally { EditorJsonUtility.FromJsonOverwrite(kept, pipe); player.HasControl = true; }
        return log;
    }
}
