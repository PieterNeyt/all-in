using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The same frozen picture with other settings: milliseconds a frame, and a photo of each. Puts everything back.
public static class Compare
{
    public static async Task<string> All(string chapter, float wait, float turn)
    {
        PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Full HD");
        var story = UnityEngine.Object.FindAnyObjectByType<Story>();
        story.Jump((Chapter)Enum.Parse(typeof(Chapter), chapter));
        float until = Time.realtimeSinceStartup + wait;
        while (Time.realtimeSinceStartup < until) await Task.Yield();
        story.Players[0].Look(new Vector2(turn, 0f));
        await Task.Delay(300);
        Time.timeScale = 0f;
        var pipe = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        string kept = EditorJsonUtility.ToJson(pipe);
        int vsync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        var eye = Camera.main.GetUniversalAdditionalCameraData();
        var smooth = eye.antialiasing;
        Light[] lamps = UnityEngine.Object.FindObjectsByType<Light>().Where(l => l.shadows != LightShadows.None).ToArray();
        LightShadows[] were = lamps.Select(l => l.shadows).ToArray();
        var log = new StringBuilder($"{chapter}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, camera {eye.antialiasing}, {Screen.width} x {Screen.height}\n");
        async Task Try(string name, Action set)
        {
            set();
            for (int i = 0; i < 40; i++) await Task.Yield();
            int frames = 0; float from = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < from + 2f) { await Task.Yield(); frames++; }
            log.AppendLine($"{name,-34} {2000f / frames,5:0.0} ms  {UnityStats.triangles / 1000}k triangles");
            ScreenCapture.CaptureScreenshot($"Temp/Shots/cmp {chapter} {name}.png");
            await Task.Delay(400);
            EditorJsonUtility.FromJsonOverwrite(kept, pipe);
            eye.antialiasing = smooth;
            for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = were[i];
        }
        void Scale(UpscalingFilterSelection how, float scale) => (pipe.upscalingFilter, pipe.renderScale) = (how, scale);
        try
        {
            await Try("now", () => { });
            await Try("no shadows", () => { foreach (Light l in lamps) l.shadows = LightShadows.None; });

            await Try("full resolution, no smoothing", () => { Scale(UpscalingFilterSelection.Auto, 1f); eye.antialiasing = AntialiasingMode.None; });
            await Try("full resolution, SMAA", () => { Scale(UpscalingFilterSelection.Auto, 1f); eye.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; });
            await Try("full resolution, 4x MSAA", () => { Scale(UpscalingFilterSelection.Auto, 1f); pipe.msaaSampleCount = 4; });
            foreach (float s in new[] { 0.6f, 0.75f, 0.85f }) await Try($"STP {s * 100:0}", () => Scale(UpscalingFilterSelection.STP, s));
        }
        finally
        {
            Time.timeScale = 1f;
            QualitySettings.vSyncCount = vsync;
        }
        return log.ToString();
    }
}
