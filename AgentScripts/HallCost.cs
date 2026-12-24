using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// What the hall costs, one kind of thing hidden at a time. bash AgentScripts/trial.sh Night HallCost HallCost.Run "[1]" 290   table: Temp/Shots/hall_cost.txt
public static class HallCost
{
    const string Log = "Temp/Shots/hall_cost.txt";

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) await Task.Yield();
    }

    static async Task<float> Graphics()
    {
        await Wait(0.3f);
        var one = new FrameTiming[1];
        var all = new List<float>();
        for (float until = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < until;)
        {
            FrameTimingManager.CaptureFrameTimings();
            int now = Time.frameCount;
            while (Time.frameCount == now) await Task.Yield();
            if (FrameTimingManager.GetLatestTimings(1, one) > 0) all.Add((float)one[0].gpuFrameTime);
        }
        return all.Count == 0 ? 0f : all.OrderBy(v => v).ElementAt(all.Count / 2);
    }

    static long Triangles(Renderer part)
    {
        Mesh mesh = part.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        if (mesh == null) return 0;
        long count = 0;
        for (int i = 0; i < mesh.subMeshCount; i++) count += mesh.GetIndexCount(i) / 3;
        return count;
    }

    static string Kind(Renderer part, Transform room)
    {
        Transform at = part.transform;
        while (at.parent != null && at.parent != room && at.parent.parent != room) at = at.parent;
        return Regex.Replace(at.name, @"[\s\(\)\d]+$", "");
    }

    public static async Task<string> Run(int level)
    {
        File.WriteAllText(Log, "");
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        int before = QualitySettings.GetQualityLevel();
        Settings.SetLevel(level);
        // It would change the size of the picture while this measures.
        foreach (AutoQuality auto in Object.FindObjectsByType<AutoQuality>()) auto.enabled = false;
        ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).renderScale = 1f;
        Hunter.Now.enabled = false;
        Crew.Now.Mine.HasControl = false;
        RoomSpot door = House.Now.PortOf(NightRing.Hall, NightRing.Left);
        House.Now.Bring(new RoomSpot(NightRing.Hall, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.4f, door.Turn + 180f));
        await Wait(3f);
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        Renderer[] all = hall.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        float plain = await Graphics();
        Tell($"{Screen.width}x{Screen.height}, level {level}, graphics {plain:0.0} ms, {all.Length} parts, {all.Sum(Triangles):N0} triangles in all levels");
        async Task Without(string name, Renderer[] parts)
        {
            float on = await Graphics();
            foreach (Renderer part in parts) part.forceRenderingOff = true;
            float off = await Graphics();
            foreach (Renderer part in parts) part.forceRenderingOff = false;
            float again = await Graphics();
            Tell($"{(on + again) / 2f - off,6:0.00} ms  {name,-34} {parts.Length,4} parts {parts.Sum(Triangles),10:N0} triangles");
        }
        await Without("everything of the hall", all);
        Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        LightShadows[] shadows = lamps.Select(l => l.shadows).ToArray();
        foreach (Light lamp in lamps) lamp.shadows = LightShadows.None;
        float bare = await Graphics();
        for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = shadows[i];
        float back = await Graphics();
        Tell($"{(plain + back) / 2f - bare,6:0.00} ms  shadows of {shadows.Count(s => s != LightShadows.None)} of {lamps.Length} lamps");
        foreach (Light lamp in lamps) lamp.enabled = false;
        bare = await Graphics();
        foreach (Light lamp in lamps) lamp.enabled = true;
        Tell($"{back - bare,6:0.00} ms  all {lamps.Length} lamps");
        foreach (var kind in all.GroupBy(r => Kind(r, hall)).OrderByDescending(g => g.Sum(Triangles)).Take(45)) await Without(kind.Key, kind.ToArray());
        Settings.SetLevel(before);
        Tell("HALL DONE");
        return "\n" + File.ReadAllText(Log);
    }

    // The same, but each suspect twelve times off and on, and the middle of the differences: for small amounts. HallCost.Pairs "[1]"
    public static async Task<string> Pairs(int level)
    {
        File.WriteAllText(Log, "");
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        int before = QualitySettings.GetQualityLevel();
        Settings.SetLevel(level);
        // It would change the size of the picture while this measures.
        foreach (AutoQuality auto in Object.FindObjectsByType<AutoQuality>()) auto.enabled = false;
        ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).renderScale = 1f;
        Hunter.Now.enabled = false;
        Crew.Now.Mine.HasControl = false;
        RoomSpot door = House.Now.PortOf(NightRing.Hall, NightRing.Left);
        House.Now.Bring(new RoomSpot(NightRing.Hall, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.4f, door.Turn + 180f));
        await Wait(3f);
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        Renderer[] all = hall.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        Tell($"{Screen.width}x{Screen.height}, level {level}, graphics {await Graphics():0.0} ms, {lamps.Length} lamps");
        async Task Pair(string name, Action<bool> show)
        {
            var apart = new List<float>();
            for (int i = 0; i < 6; i++)
            {
                show(true);
                float on = await Graphics();
                show(false);
                apart.Add(on - await Graphics());
            }
            show(true);
            float[] order = apart.OrderBy(v => v).ToArray();
            Tell($"{(order[2] + order[3]) / 2f,6:0.00} ms  {name}   (between {order[1]:0.0} and {order[4]:0.0})");
        }
        Action<bool> Parts(string pattern) => isOn => { foreach (Renderer part in all.Where(r => Regex.IsMatch(Kind(r, hall), pattern))) part.forceRenderingOff = !isOn; };
        Action<bool> Lamps(Func<Light, int, bool> which) => isOn => { for (int i = 0; i < lamps.Length; i++) if (which(lamps[i], i)) lamps[i].enabled = isOn; };
        await Pair("nothing (how sure this is)", _ => { });
        await Pair("everything of the hall", Parts("."));
        await Pair("paintings and frames", Parts("^(Painting|Frame)$"));
        await Pair("spider webs and strands", Parts("^(Web|Strands)$"));
        await Pair("chairs, sofas, tables, vases, cabinets, luggage", Parts("^(Chair|Sofa|Table|Vase|Cabinet|Luggage|Rack|Stand|Case|Rug)$"));
        await Pair("gallery and railings", Parts("^(Gallery|Railings|Railings upstairs|Arches)$"));
        await Pair("all lamps", Lamps((_, _) => true));
        await Pair("every second lamp", Lamps((_, i) => i % 2 == 1));
        await Pair("lamps above 3.5 m", Lamps((l, _) => l.transform.position.y - hall.position.y > 3.5f));
        await Pair("lamps weaker than 3", Lamps((l, _) => l.intensity < 3f));
        await Pair("shadows of the lamps", isOn => { foreach (Light lamp in lamps.Where(l => l.name != "")) lamp.shadowStrength = isOn ? 1f : 0f; });
        foreach (Light lamp in lamps.OrderByDescending(l => l.range)) Tell($"   {lamp.name,-26} {lamp.type,-6} range {lamp.range,5:0.0}  strength {lamp.intensity,5:0.0}  high {lamp.transform.position.y - hall.position.y,5:0.0}  {lamp.shadows}  {lamp.renderMode}");
        Settings.SetLevel(before);
        Tell("HALL DONE");
        return "\n" + File.ReadAllText(Log);
    }

    // What is drawn over the whole screen, whatever the room is. HallCost.Whole "[1]"
    public static async Task<string> Whole(int level)
    {
        File.WriteAllText(Log, "");
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        int before = QualitySettings.GetQualityLevel();
        Settings.SetLevel(level);
        // It would change the size of the picture while this measures.
        foreach (AutoQuality auto in Object.FindObjectsByType<AutoQuality>()) auto.enabled = false;
        ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).renderScale = 1f;
        Hunter.Now.enabled = false;
        Crew.Now.Mine.HasControl = false;
        RoomSpot door = House.Now.PortOf(NightRing.Hall, NightRing.Left);
        House.Now.Bring(new RoomSpot(NightRing.Hall, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.4f, door.Turn + 180f));
        await Wait(3f);
        var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var eye = Crew.Now.View.GetUniversalAdditionalCameraData();
        Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        Bloom[] blooms = Object.FindObjectsByType<UnityEngine.Rendering.Volume>().Where(v => v.isActiveAndEnabled).Select(v => v.profile.TryGet(out Bloom b) ? b : null).Where(b => b != null && b.active).ToArray();
        Tell($"{Screen.width}x{Screen.height}, level {level} {pipeline.name}, scale {pipeline.renderScale}, graphics {await Graphics():0.0} ms, card {SystemInfo.graphicsDeviceName}");
        async Task Pair(string name, Action<bool> show)
        {
            var apart = new List<float>();
            for (int i = 0; i < 8; i++)
            {
                show(true);
                float on = await Graphics();
                show(false);
                float off = await Graphics();
                show(true);
                apart.Add((on + await Graphics()) / 2f - off);
            }
            float[] order = apart.OrderBy(v => v).ToArray();
            Tell($"{(order[3] + order[4]) / 2f,6:0.00} ms  {name}   (between {order[1]:0.0} and {order[6]:0.0})");
        }
        await Pair("nothing (how sure this is)", _ => { });
        foreach (ScriptableRendererFeature part in pipeline.rendererDataList[0].rendererFeatures.Where(f => f != null && f.isActive).ToArray()) await Pair("feature " + part.name, part.SetActive);
        await Pair("bloom", isOn => { foreach (Bloom bloom in blooms) bloom.active = isOn; });
        await Pair("all post effects", isOn => eye.renderPostProcessing = isOn);
        await Pair("copy of the picture (opaque texture)", isOn => eye.requiresColorTexture = isOn);
        await Pair("copy of the depth", isOn => eye.requiresDepthTexture = isOn);
        AntialiasingMode smooth = eye.antialiasing;
        await Pair("smoothing of the edges " + smooth, isOn => eye.antialiasing = isOn ? smooth : AntialiasingMode.None);
        await Pair("every second lamp", isOn => { for (int i = 1; i < lamps.Length; i += 2) lamps[i].enabled = isOn; });
        float scale = pipeline.renderScale;
        await Pair("a picture of 100% instead of 77%", isOn => pipeline.renderScale = isOn ? 1f : 0.77f);
        pipeline.renderScale = scale;
        Settings.SetLevel(before);
        Tell("HALL DONE");
        return "\n" + File.ReadAllText(Log);
    }

    // Which of the post effects costs the time. HallCost.Post "[1]"
    public static async Task<string> Post(int level)
    {
        File.WriteAllText(Log, "");
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        int before = QualitySettings.GetQualityLevel();
        Settings.SetLevel(level);
        // It would change the size of the picture while this measures.
        foreach (AutoQuality auto in Object.FindObjectsByType<AutoQuality>()) auto.enabled = false;
        ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).renderScale = 1f;
        Hunter.Now.enabled = false;
        Crew.Now.Mine.HasControl = false;
        RoomSpot door = House.Now.PortOf(NightRing.Hall, NightRing.Left);
        House.Now.Bring(new RoomSpot(NightRing.Hall, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.4f, door.Turn + 180f));
        await Wait(3f);
        var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var eye = Crew.Now.View.GetUniversalAdditionalCameraData();
        Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();
        Bloom[] blooms = Object.FindObjectsByType<UnityEngine.Rendering.Volume>().Where(v => v.isActiveAndEnabled).Select(v => v.profile.TryGet(out Bloom b) ? b : null).Where(b => b != null && b.active).ToArray();
        Tell($"{Screen.width}x{Screen.height}, level {level} {pipeline.name}, scale {pipeline.renderScale}, graphics {await Graphics():0.0} ms, card {SystemInfo.graphicsDeviceName}");
        async Task Pair(string name, Action<bool> show)
        {
            var apart = new List<float>();
            for (int i = 0; i < 20; i++)
            {
                show(true);
                float on = await Graphics();
                show(false);
                float off = await Graphics();
                show(true);
                apart.Add((on + await Graphics()) / 2f - off);
            }
            float[] order = apart.OrderBy(v => v).ToArray();
            Tell($"{(order[9] + order[10]) / 2f,6:0.00} ms  {name}   (between {order[3]:0.0} and {order[16]:0.0})");
        }
        await Pair("nothing (how sure this is)", _ => { });
        VolumeComponent[] effects = Object.FindObjectsByType<UnityEngine.Rendering.Volume>().Where(v => v.isActiveAndEnabled && v.weight > 0f).SelectMany(v => v.profile.components).Where(c => c.active).ToArray();
        Tell("on: " + string.Join(", ", effects.Select(c => c.GetType().Name)) + "; upscaler " + pipeline.upscalingFilter + ", smoothing " + eye.antialiasingQuality);
        var drawing = (UniversalRenderPipeline)RenderPipelineManager.currentPipeline;
        await Pair("FSR at the full size (change 1)", isOn => { drawing.SetUpscaler(isOn ? "amd.fsr1" : "unity.bilinear"); eye.taaSettings.contrastAdaptiveSharpening = isOn ? 0f : 0.92f; });
        drawing.SetUpscaler("amd.fsr1");
        Bloom[] glows = effects.OfType<Bloom>().ToArray();
        await Pair("glow from half instead of a quarter (change 2)", isOn => { foreach (Bloom one in glows) { one.downscale.Override(isOn ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter); one.maxIterations.Override(isOn ? 6 : 5); } });
        pipeline.renderScale = 0.77f;
        await Pair("FSR at 77%", isOn => { drawing.SetUpscaler(isOn ? "amd.fsr1" : "unity.bilinear"); eye.taaSettings.contrastAdaptiveSharpening = isOn ? 0f : 0.92f; });
        drawing.SetUpscaler("amd.fsr1");
        pipeline.renderScale = 1f;
        Settings.SetLevel(before);
        Tell("HALL DONE");
        return "\n" + File.ReadAllText(Log);
    }
}
