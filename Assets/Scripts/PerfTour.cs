#if ALLIN_TOUR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Only in the test build: what each part of the picture costs, in milliseconds, one after the other in the same view.
public static class PerfTour
{
    const float Settles = 0.35f, Looks = 0.7f;

    public static bool IsAsked => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PERF"));

    public static IEnumerator Look(string scene)
    {
        AutoQuality.IsHeld = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        var pipeline = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        Camera eye = Camera.main;
        var data = eye.GetUniversalAdditionalCameraData();
        Light[] lamps = UnityEngine.Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        LightShadows[] shadows = lamps.Select(l => l.shadows).ToArray();
        // It would switch the shadows on again halfway through a measurement.
        foreach (LampShadows chooser in UnityEngine.Object.FindObjectsByType<LampShadows>()) chooser.enabled = false;
        Renderer[] drawn = UnityEngine.Object.FindObjectsByType<Renderer>().Where(r => r.enabled).ToArray();
        MonoBehaviour[] scripts = UnityEngine.Object.FindObjectsByType<MonoBehaviour>().Where(m => m.enabled && m.GetType().Namespace == null && !(m is ExeTour)).ToArray();
        float scale = pipeline.renderScale = 1f;
        AntialiasingMode smooth = data.antialiasing;
        ScriptableRendererFeature shade = pipeline.rendererDataList[0].rendererFeatures.FirstOrDefault(f => f != null && f.name.Contains("Occlusion"));
        if (drawn.Length == 0) yield break;
        Say($"{scene} view {eye.transform.position:0.0} turned {eye.transform.eulerAngles:0}, {Screen.width}x{Screen.height} scale {scale:0.00}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, lights {lamps.Length}, with shadow {shadows.Count(s => s != LightShadows.None)}, renderers {drawn.Length} seen {drawn.Count(r => r.isVisible)}, scripts {scripts.Length}");

        int Triangles(Renderer r)
        {
            Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            int count = 0;
            for (int i = 0; mesh != null && i < mesh.subMeshCount; i++) count += (int)mesh.GetIndexCount(i) / 3;
            return count;
        }
        var seen = drawn.Where(r => r.isVisible).Select(r => (r.name, count: Triangles(r))).OrderByDescending(r => r.count).ToArray();
        Say($"{scene} triangles seen {seen.Sum(r => (long)r.count)}: " + string.Join(", ", seen.Take(14).Select(r => $"{r.name} {r.count / 1000}k")));
        Say($"{scene} lamps: " + string.Join(", ", lamps.OrderByDescending(l => l.range).Take(40).Select(l => $"{l.name} {l.range:0}m{(l.shadows != LightShadows.None ? "S" : "")}{(l.bakingOutput.isBaked ? "B" : "")}")));

        object inside = shade == null ? null : shade.GetType().GetField("m_Settings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(shade);
        void Shade(string name, object value) => inside.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(inside, value);
        float[] ranges = lamps.Select(l => l.range).ToArray();
        void Range(float part) { for (int i = 0; i < lamps.Length; i++) lamps[i].range = ranges[i] * part; }
        void Off(Func<Light, bool> which, bool isOn) { foreach (Light lamp in lamps.Where(which)) lamp.enabled = isOn; }
        void Soft(int quality) { foreach (Light lamp in lamps) if (lamp.TryGetComponent(out UniversalAdditionalLightData more)) more.softShadowQuality = (SoftShadowQuality)quality; }
        var bias = QualitySettings.lodBias;
        var small = new HashSet<Renderer>(drawn.Where(r => r.bounds.size.magnitude < 0.6f));

        yield return Against(scene, "size 0.67", () => pipeline.renderScale = 0.67f, () => pipeline.renderScale = scale);
        yield return Against(scene, "size 0.5", () => pipeline.renderScale = 0.5f, () => pipeline.renderScale = scale);
        yield return Against(scene, "size 0.1", () => pipeline.renderScale = 0.1f, () => pipeline.renderScale = scale);
        yield return Against(scene, "no lights", () => Off(l => true, false), () => Off(l => true, true));
        yield return Against(scene, "no sun", () => Off(l => l.type == LightType.Directional, false), () => Off(l => l.type == LightType.Directional, true));
        yield return Against(scene, "lamps reach half", () => Range(0.5f), () => Range(1f));
        yield return Against(scene, "no shadows", () => { foreach (Light l in lamps) l.shadows = LightShadows.None; }, () => { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = shadows[i]; });
        void Shadows(Func<Light, bool> stays) { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = stays(lamps[i]) ? shadows[i] : LightShadows.None; }
        yield return Against(scene, "no shadow all around", () => Shadows(l => l.type != LightType.Point), () => Shadows(l => true));
        yield return Against(scene, "no shadow of spots", () => Shadows(l => l.type != LightType.Spot), () => Shadows(l => true));
        Renderer[] shapes = drawn.Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray();
        ShadowCastingMode[] modes = shapes.Select(r => r.shadowCastingMode).ToArray();
        // What is left then is only the reading of the maps.
        yield return Against(scene, "nothing throws a shadow", () => { foreach (Renderer r in shapes) if (r.shadowCastingMode == ShadowCastingMode.On) r.shadowCastingMode = ShadowCastingMode.Off; else r.enabled = false; }, () => { for (int i = 0; i < shapes.Length; i++) (shapes[i].shadowCastingMode, shapes[i].enabled) = (modes[i], true); });
        yield return Against(scene, "soft shadows high", () => Soft(3), () => Soft(0));
        yield return Against(scene, "hard shadows", () => { foreach (Light l in lamps) if (l.shadows != LightShadows.None) l.shadows = LightShadows.Hard; }, () => { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = shadows[i]; });
        yield return Against(scene, "soft shadows low", () => Soft(1), () => Soft(0));
        yield return Against(scene, "no post", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true);
        yield return Against(scene, "soft shadows medium", () => Soft(2), () => Soft(0));
        yield return Against(scene, "no smoothing", () => data.antialiasing = AntialiasingMode.None, () => data.antialiasing = smooth);
        var renderer = (UniversalRendererData)pipeline.rendererDataList[0];
        void Once(bool isOnce) { renderer.depthPrimingMode = isOnce ? DepthPrimingMode.Disabled : DepthPrimingMode.Auto; shade.SetActive(!isOnce); }
        void Enlarge(string upscaler) => ((UniversalRenderPipeline)RenderPipelineManager.currentPipeline).SetUpscaler(upscaler);
        var glow = new GameObject("Glow").AddComponent<Volume>();
        (glow.enabled, glow.priority, glow.sharedProfile) = (false, 1000f, ScriptableObject.CreateInstance<VolumeProfile>());
        var bloom = glow.sharedProfile.Add<Bloom>();
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);
        foreach (float share in new[] { 1f, 0.61f })
        {
            pipeline.renderScale = share;
            Enlarge("amd.fsr1");
            yield return Against(scene, $"STP at {share:0.00}", () => Enlarge("unity.stp"), () => Enlarge("amd.fsr1"));
            yield return Against(scene, $"STP, glow 1/4 at {share:0.00}", () => { Enlarge("unity.stp"); glow.enabled = true; }, () => { Enlarge("amd.fsr1"); glow.enabled = false; });
            yield return Against(scene, $"drawn once at {share:0.00}", () => Once(true), () => Once(false));
        }
        pipeline.renderScale = scale;
        UnityEngine.Object.Destroy(glow.gameObject);
        if (shade != null)
        {
            yield return Against(scene, "no occlusion", () => shade.SetActive(false), () => shade.SetActive(true));
            yield return Against(scene, "occlusion half size", () => Shade("Downsample", true), () => Shade("Downsample", false));
        }
        yield return Against(scene, "no opaque copy", () => pipeline.supportsCameraOpaqueTexture = false, () => pipeline.supportsCameraOpaqueTexture = true);
        yield return Against(scene, "lod bias 1", () => QualitySettings.lodBias = 1f, () => QualitySettings.lodBias = bias);
        yield return Against(scene, "small shadow maps", () => pipeline.mainLightShadowmapResolution = 1024, () => pipeline.mainLightShadowmapResolution = 2048);
        yield return Against(scene, "no small things", () => { foreach (Renderer r in small) if (r != null) r.enabled = false; }, () => { foreach (Renderer r in small) if (r != null) r.enabled = true; });
        foreach (string name in seen.Take(400).Select(r => r.name).Distinct().Take(6).ToArray())
        {
            Renderer[] these = drawn.Where(r => r != null && r.name == name).ToArray();
            yield return Against(scene, "without " + name, () => { foreach (Renderer r in these) r.enabled = false; }, () => { foreach (Renderer r in these) r.enabled = true; });
        }
        yield return Against(scene, "nothing drawn", () => { foreach (Renderer r in drawn) if (r != null) r.enabled = false; }, () => { foreach (Renderer r in drawn) if (r != null) r.enabled = true; });
    }

    // With and without in turns, because a laptop gets warm and slower in between.
    static IEnumerator Against(string scene, string what, Action change, Action back)
    {
        const int Turns = 3;
        var plain = new List<double>();
        var other = new List<double>();
        for (int i = 0; i < Turns; i++)
        {
            yield return Time_(plain);
            change();
            yield return Time_(other);
            back();
        }
        double was = plain.Average(), now = other.Average();
        Say($"{scene,-7} {what,-22} {was,6:0.0} ms -> {now,6:0.0} ms   {now - was,6:+0.0;-0.0}   ({string.Join(" ", plain.Select(v => v.ToString("0.0")))} | {string.Join(" ", other.Select(v => v.ToString("0.0")))})");
    }

    static IEnumerator Time_(List<double> into)
    {
        yield return new WaitForSecondsRealtime(Settles);
        var one = new FrameTiming[1];
        var all = new List<double>();
        float begun = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - begun < Looks)
        {
            FrameTimingManager.CaptureFrameTimings();
            yield return null;
            if (FrameTimingManager.GetLatestTimings(1, one) == 1) all.Add(one[0].gpuFrameTime);
        }
        into.Add(all.OrderBy(v => v).ElementAt(all.Count / 5));
    }

    static void Say(string words) => Debug.Log("PERF " + words);
}
#endif
