using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// What holds the picture of the night back: in the hall and in one ring room one thing off at a time, with the milliseconds of the frame, the graphics card and the processor. Table: Temp/Shots/night_cost.txt.
//   bash AgentScripts/trial.sh Night NightCost NightCost.Run "[6, 1]" 420      room 6 (see NightRing), level 1 (Medium)
// Keep the Game view in front, and let nothing else work on the computer meanwhile.
public static class NightCost
{
    const string Log = "Temp/Shots/night_cost.txt", ClayPath = "Assets/Shaders/Clay.shader", DoorwayPath = "Assets/Shaders/Doorway.hlsl";
    const float Settles = 0.3f, Looks = 0.45f, Turns = 2f, FromDoor = 1.4f, MostSeconds = 300f, MostCompiling = 25f;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    struct Cost
    {
        public float Frame, Gpu, Main, Render;
        public static Cost operator -(Cost a, Cost b) => new Cost { Frame = a.Frame - b.Frame, Gpu = a.Gpu - b.Gpu, Main = a.Main - b.Main, Render = a.Render - b.Render };
        public static Cost Middle(Cost a, Cost b) => new Cost { Frame = (a.Frame + b.Frame) / 2f, Gpu = (a.Gpu + b.Gpu) / 2f, Main = (a.Main + b.Main) / 2f, Render = (a.Render + b.Render) / 2f };
    }

    class Switch
    {
        public string Name;
        public Action Off, On;
        public readonly List<Cost> Saves = new List<Cost>();
    }

    static float begun;
    static Player Mine => Crew.Now.Mine;
    static Camera View => Crew.Now.View;
    static bool IsLate => Time.realtimeSinceStartup - begun > MostSeconds;

    public static async Task<string> Run(int ringRoom, int level)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        begun = Time.realtimeSinceStartup;
        int levelBefore = QualitySettings.GetQualityLevel();
        try
        {
            while (!NightHands.IsPlaying || !Mine.HasControl)
            {
                if (Time.realtimeSinceStartup - begun > 40f) throw new TimeoutException("The game did not begin in 40 s.");
                await Task.Yield();
            }
            Settings.SetLevel(level);
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            Mine.HasControl = false;
            Tell($"{Screen.width}x{Screen.height}, {QualitySettings.names[level]}, scale {UniversalRenderPipeline.asset.renderScale}, {((UniversalRenderPipeline)RenderPipelineManager.currentPipeline).activeUpscalerName}, vsync {QualitySettings.vSyncCount}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}");
            await Look(NightRing.Hall, NightRing.Left);
            await Look(ringRoom, NightRing.Front(ringRoom));
            await LookThroughDoor(ringRoom);
            Tell("COST DONE");
        }
        catch (Exception e) { Tell($"STOPPED {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}"); }
        finally { Settings.SetLevel(levelBefore); }
        return "\n" + File.ReadAllText(Log);
    }

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    // ---- Measuring

    static async Task Frame()
    {
        int now = Time.frameCount;
        while (Time.frameCount == now) await Task.Yield();
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) await Frame();
    }

    // The middle one of all frames, so that a hitch does not count; the frame itself is the average.
    static async Task<Cost> Measure(float seconds = Looks, float turning = 0f)
    {
        await Wait(Settles);
        var one = new FrameTiming[1];
        List<float> gpu = new List<float>(), main = new List<float>(), render = new List<float>();
        float from = Time.realtimeSinceStartup;
        int frames = Time.frameCount;
        while (Time.realtimeSinceStartup - from < seconds)
        {
            if (turning != 0f) Mine.Look(new Vector2(turning * Time.unscaledDeltaTime, 0f));
            FrameTimingManager.CaptureFrameTimings();
            await Frame();
            if (FrameTimingManager.GetLatestTimings(1, one) == 0) continue;
            gpu.Add((float)one[0].gpuFrameTime);
            main.Add((float)one[0].cpuMainThreadFrameTime);
            render.Add((float)one[0].cpuRenderThreadFrameTime);
        }
        return new Cost { Frame = (Time.realtimeSinceStartup - from) * 1000f / (Time.frameCount - frames), Gpu = Middle(gpu), Main = Middle(main), Render = Middle(render) };
    }

    static float Middle(List<float> all) => all.Count == 0 ? 0f : all.OrderBy(v => v).ElementAt(all.Count / 2);

    static string Of(Cost c) => $"frame {c.Frame,5:0.0}   graphics {c.Gpu,5:0.0}   main {c.Main,5:0.0}   render {c.Render,5:0.0}";

    static async Task Compare(List<Switch> all)
    {
        var plain = new List<Cost> { await Measure() };
        for (int round = 0; round < 2; round++)
            foreach (Switch one in all)
            {
                if (round > 0 && IsLate) break;
                Cost without;
                one.Off();
                try { without = await Measure(); }
                finally { one.On(); }
                plain.Add(await Measure());
                one.Saves.Add(Cost.Middle(plain[plain.Count - 2], plain[plain.Count - 1]) - without);
            }
        Tell($"   everything on: {Of(new Cost { Frame = plain.Average(c => c.Frame), Gpu = plain.Average(c => c.Gpu), Main = plain.Average(c => c.Main), Render = plain.Average(c => c.Render) })}, graphics from {plain.Min(c => c.Gpu):0.0} to {plain.Max(c => c.Gpu):0.0}");
        Tell("   saves, in ms:                       graphics (each time)        frame   main render");
        foreach (Switch one in all.OrderByDescending(s => s.Saves.Average(c => c.Gpu)))
            Tell($"   {one.Name,-34} {one.Saves.Average(c => c.Gpu),6:0.0}   ({string.Join(" ", one.Saves.Select(c => c.Gpu.ToString("0.0"))),-10})  {one.Saves.Average(c => c.Frame),6:0.0} {one.Saves.Average(c => c.Main),6:0.0} {one.Saves.Average(c => c.Render),6:0.0}");
    }

    // ---- Places

    // At a door, with the back to it.
    static async Task Stand(int room, int port)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * FromDoor, door.Turn + 180f));
        // The old lamps let go of their shadow, and doors fall shut.
        await Wait(2.5f);
    }

    static async Task Look(int room, int port)
    {
        await Stand(room, port);
        var chooser = Object.FindAnyObjectByType<LampShadows>();
        chooser.enabled = false;
        try
        {
            Room[] rooms = House.Now.Rooms.Where(r => r != null).ToArray();
            Tell($"\n{House.Now.Rooms[room].Name}, back to a door. Rooms that stand here {rooms.Count(r => House.Now.IsPlaced(Array.IndexOf(House.Now.Rooms, r)))}, seen {rooms.Count(r => r.IsShown)}, draws {UnityStats.drawCalls}, triangles {UnityStats.triangles / 1000}k, lamps {Lamps().Length} with shadow {Lamps().Count(l => l.shadows != LightShadows.None)}");
            await Passes();
            await Processor();
            await Compare(await Switches());
        }
        finally { chooser.enabled = true; }
    }

    // The test of the loop walks in and turns around at once, while the door behind him is still open.
    static async Task LookThroughDoor(int room)
    {
        int port = Enumerable.Range(0, House.Ports(room)).OrderBy(p => p == NightRing.ToHall ? 0 : 1).First(p => House.Now.Behind(room, p, out _) != NightRing.Stone && !House.Now.IsLocked(room, p));
        await Stand(room, port);
        Tell($"\n{House.Now.Rooms[room].Name}, turning around beside the door to {House.Now.Rooms[House.Now.Behind(room, port, out _)].Name}");
        for (int round = 0; round < 2; round++)
        {
            Tell($"   door shut                     {Of(await Measure(Turns, 180f))}");
            House.Now.Open(room, port, true);
            await Wait(1.5f);
            Room[] others = House.Now.Rooms.Where((r, i) => r != null && i != room && r.IsShown).ToArray();
            Tell($"   door open, {others.Length} more seen        {Of(await Measure(Turns, 180f))}, shadow of {Lamps().Count(l => l.shadows != LightShadows.None)} lamps");
            Light[] lamps = others.SelectMany(r => r.Lamps).Where(l => l.enabled).ToArray();
            foreach (Light lamp in lamps) lamp.enabled = false;
            await Wait(0.5f);
            Tell($"   open, without its lamps       {Of(await Measure(Turns, 180f))}");
            foreach (Light lamp in lamps) lamp.enabled = true;
            Renderer[] parts = others.SelectMany(r => r.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
            foreach (Renderer part in parts) part.enabled = false;
            Tell($"   open, lamps but nothing drawn {Of(await Measure(Turns, 180f))}");
            foreach (Renderer part in parts) if (part != null) part.enabled = true;
            House.Now.Open(room, port, false);
            await Wait(1.5f);
        }
    }

    static Light[] Lamps() => Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled).ToArray();

    // ---- What can be asked straight away

    static async Task Passes()
    {
        Type list = typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.URPProfilingSamplers", true);
        ProfilingSampler[] all = list.GetFields(Hidden).Where(f => f.FieldType == typeof(ProfilingSampler)).Select(f => (ProfilingSampler)f.GetValue(null)).Where(s => s != null).ToArray();
        foreach (ProfilingSampler pass in all) pass.enableRecording = true;
        await Wait(Settles);
        List<float>[] times = Array.ConvertAll(all, _ => new List<float>());
        for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until; await Frame())
            for (int i = 0; i < all.Length; i++) times[i].Add(all[i].gpuElapsedTime);
        foreach (ProfilingSampler pass in all) pass.enableRecording = false;
        var told = all.Select((pass, i) => (pass.name, time: Middle(times[i]))).Where(p => p.time > 0.02f).OrderByDescending(p => p.time).ToArray();
        Tell("   passes on the graphics card: " + (told.Length == 0 ? "it does not say" : string.Join(", ", told.Select(p => $"{p.name} {p.time:0.00}"))));
    }

    static async Task Processor()
    {
        var names = new List<string> { "PlayerLoop", "EditorLoop", "BehaviourUpdate", "LateBehaviourUpdate", "Physics.Processing", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForRenderThread" };
        foreach (Type type in Scripts().Select(s => s.GetType()).Distinct())
            foreach (string when in new[] { "Update", "LateUpdate" }) names.Add($"{type.Name}.{when}() [Invoke]");
        ProfilerRecorder[] all = names.Select(n => new ProfilerRecorder(n, 1, ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.StartImmediately)).ToArray();
        List<float>[] times = Array.ConvertAll(all, _ => new List<float>());
        for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until; await Frame())
            for (int i = 0; i < all.Length; i++) if (all[i].Valid) times[i].Add(all[i].LastValue / 1e6f);
        foreach (ProfilerRecorder one in all) one.Dispose();
        var told = names.Select((name, i) => (name, time: Middle(times[i]))).Where(p => p.time > 0.03f).OrderByDescending(p => p.time).Take(14).ToArray();
        Tell("   on the processor: " + (told.Length == 0 ? "it does not say" : string.Join(", ", told.Select(p => $"{p.name} {p.time:0.00}"))));
    }

    static MonoBehaviour[] Scripts() => Object.FindObjectsByType<MonoBehaviour>().Where(m => m.isActiveAndEnabled && m.GetType().Assembly == typeof(House).Assembly).ToArray();

    // ---- What can be switched off

    static async Task<List<Switch>> Switches()
    {
        var all = new List<Switch>();
        void Add(string name, Action off, Action on) => all.Add(new Switch { Name = name, Off = off, On = on });

        UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
        var renderer = (UniversalRendererData)pipeline.rendererDataList[0];
        UniversalAdditionalCameraData data = View.GetUniversalAdditionalCameraData();
        ScriptableRendererFeature shade = renderer.rendererFeatures.First(f => f.name.Contains("Occlusion"));
        bool hasShade = shade.isActive;
        AntialiasingMode smooth = data.antialiasing;
        DepthPrimingMode priming = renderer.depthPrimingMode;
        int mask = View.cullingMask;

        // URP asks the volumes how the shade is made and no longer the renderer, so a volume that wins changes it. It starts as what is on now.
        void ShadeAs(string name, Action<ScreenSpaceAmbientOcclusionVolumeOverride> change)
        {
            var now = VolumeManager.instance.stack.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
            Over<ScreenSpaceAmbientOcclusionVolumeOverride>(name, own =>
            {
                (own.mode, own.quality, own.method, own.intensity, own.radius, own.directLightingStrength, own.falloffDistance) = (now.mode, ScreenSpaceAmbientOcclusionQuality.Custom, now.method, now.intensity, now.radius, now.directLightingStrength, now.falloffDistance);
                (own.sampleCount, own.downsample, own.afterOpaque, own.blurQuality, own.depthSource, own.normalQuality) = (now.sampleCount, now.downsample, now.afterOpaque, now.blurQuality, now.depthSource, now.normalQuality);
                own.SetAllOverridesTo(true);
                change(own);
            });
        }

        void Over<T>(string name, Action<T> change) where T : VolumeComponent
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            change(profile.Add<T>());
            GameObject holder = null;
            Add(name, () =>
            {
                holder = new GameObject("Night cost");
                var volume = holder.AddComponent<UnityEngine.Rendering.Volume>();
                (volume.isGlobal, volume.priority, volume.sharedProfile) = (true, 1000f, profile);
            }, () => Object.DestroyImmediate(holder));
        }

        void Enlarge(string name, string upscaler)
        {
            var now = (UniversalRenderPipeline)RenderPipelineManager.currentPipeline;
            Add(name, () => { if (!now.SetUpscaler(upscaler)) throw new Exception("No upscaler " + upscaler); }, () => now.SetUpscaler("amd.fsr1"));
        }

        Add("camera off: what is left, the Editor", () => View.enabled = false, () => View.enabled = true);
        Add("nothing drawn", () => View.cullingMask = 0, () => View.cullingMask = mask);
        Add("nothing drawn, no post, no shade", () => { View.cullingMask = 0; data.renderPostProcessing = false; shade.SetActive(false); }, () => { View.cullingMask = mask; data.renderPostProcessing = true; shade.SetActive(hasShade); });
        foreach (float scale in new[] { 0.67f, 0.5f }) Add($"size {scale:0.00}", () => pipeline.renderScale = scale, () => pipeline.renderScale = 1f);

        Add("no post and no smoothing", () => data.renderPostProcessing = false, () => data.renderPostProcessing = true);
        Add("no smoothing (TAA)", () => data.antialiasing = AntialiasingMode.None, () => data.antialiasing = smooth);
        foreach (UnityEngine.Rendering.Volume volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>().Where(v => v.isActiveAndEnabled && v.weight > 0f))
            foreach (VolumeComponent effect in volume.profile.components.Where(c => c.active)) Add($"no {effect.GetType().Name}", () => effect.active = false, () => effect.active = true);
        if (hasShade)
        {
            Add("no shade in corners (SSAO)", () => shade.SetActive(false), () => shade.SetActive(true));
            var made = VolumeManager.instance.stack.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>();
            Tell($"   shade in corners: {made.mode}, {made.sampleCount} samples, half size {made.downsample}, blur {made.blurQuality}, from {made.depthSource}, strength {made.intensity}");
            ShadeAs("shade at the full size", s => s.downsample = false);
            ShadeAs("shade with half the samples", s => s.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Low);
            ShadeAs("shade with the cheapest blur", s => s.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.Low);
            ShadeAs("shade from depth alone", s => (s.depthSource, s.normalQuality) = (ScreenSpaceAmbientOcclusionDepthSource.Depth, ScreenSpaceAmbientOcclusionNormalQuality.Low));
        }
        Add("no shade, everything drawn once", () => { shade.SetActive(false); renderer.depthPrimingMode = DepthPrimingMode.Disabled; }, () => { shade.SetActive(hasShade); renderer.depthPrimingMode = priming; });
        if (priming == DepthPrimingMode.Disabled) Add("depth first, then the colours", () => renderer.depthPrimingMode = DepthPrimingMode.Forced, () => renderer.depthPrimingMode = priming);
        TemporalAAQuality fine = data.taaSettings.quality;
        Add("smoothing (TAA) one step lower", () => data.taaSettings.quality = TemporalAAQuality.Medium, () => data.taaSettings.quality = fine);
        // At the full size FSR still enlarges and sharpens.
        Enlarge("no FSR", "unity.bilinear");
        Enlarge("STP in place of FSR and TAA", "unity.stp");
        Over<Bloom>("glow from a quarter of the size", b => { b.downscale.Override(BloomDownscaleMode.Quarter); b.maxIterations.Override(5); });
        Add("no copy of the picture for water", () => pipeline.supportsCameraOpaqueTexture = false, () => pipeline.supportsCameraOpaqueTexture = true);
        Vector4 air = Shader.GetGlobalVector("_AirShape");
        Add("no mist", () => Shader.SetGlobalVector("_AirShape", Vector4.zero), () => Shader.SetGlobalVector("_AirShape", air));

        Light[] lamps = Lamps();
        LightShadows[] shadows = Array.ConvertAll(lamps, l => l.shadows);
        float[] ranges = Array.ConvertAll(lamps, l => l.range);
        void Shadows(Func<Light, LightShadows, LightShadows> of) { for (int i = 0; i < lamps.Length; i++) lamps[i].shadows = of(lamps[i], shadows[i]); }
        void Lit(bool isOn) { foreach (Light lamp in lamps) lamp.enabled = isOn; }
        void Reach(float share) { for (int i = 0; i < lamps.Length; i++) lamps[i].range = ranges[i] * share; }
        Add($"all {lamps.Length} lamps off", () => Lit(false), () => Lit(true));
        Add("lamps reach half as far", () => Reach(0.5f), () => Reach(1f));
        Add("no shadows", () => Shadows((l, s) => LightShadows.None), () => Shadows((l, s) => s));
        Add("no shadow of the lamp all around", () => Shadows((l, s) => l.type == LightType.Point ? LightShadows.None : s), () => Shadows((l, s) => s));
        Add("hard shadows", () => Shadows((l, s) => s == LightShadows.None ? s : LightShadows.Hard), () => Shadows((l, s) => s));

        // A room that is not seen only lost its picture; its colliders and scripts go on.
        Room[] unseen = House.Now.Rooms.Where(r => r != null && !r.IsShown).ToArray();
        Renderer[] parts = unseen.SelectMany(r => r.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
        Add($"{unseen.Length} unseen rooms: their parts too", () => { foreach (Renderer part in parts) part.enabled = false; }, () => { foreach (Renderer part in parts) if (part != null) part.enabled = true; });
        // Not those that do something when they stop.
        MonoBehaviour[] working = Scripts().Where(s => !HasOwn(s.GetType(), "OnEnable") && !HasOwn(s.GetType(), "OnDisable")).ToArray();
        Add($"{working.Length} of {Scripts().Length} scripts stopped", () => { foreach (MonoBehaviour one in working) one.enabled = false; }, () => { foreach (MonoBehaviour one in working) if (one != null) one.enabled = true; });

        Add("no detail from nearby (_Plain)", () => Shader.SetGlobalFloat("_Plain", 1f), () => Settings.SetLevel(QualitySettings.GetQualityLevel()));
        foreach (var (name, material) in Paints())
        {
            Renderer[] clay = Object.FindObjectsByType<Renderer>().Where(r => r.enabled && !r.forceRenderingOff && r.sharedMaterial != null && r.sharedMaterial.shader.name == "All In/Clay").ToArray();
            Material[][] old = Array.ConvertAll(clay, r => r.sharedMaterials);
            void Paint() { for (int i = 0; i < clay.Length; i++) clay[i].sharedMaterials = Array.ConvertAll(old[i], _ => material); }
            void Back() { for (int i = 0; i < clay.Length; i++) if (clay[i] != null) clay[i].sharedMaterials = old[i]; }
            Paint();
            float since = Time.realtimeSinceStartup;
            // Until it is compiled the Editor draws something else.
            do await Wait(0.5f);
            while (ShaderUtil.anythingCompiling && Time.realtimeSinceStartup - since < MostCompiling);
            bool isReady = !ShaderUtil.anythingCompiling && !ShaderUtil.ShaderHasError(material.shader);
            Back();
            if (isReady) Add(name, Paint, Back);
            else Tell($"   {name}: not measured, the shader was not ready after {MostCompiling:0} s or has a mistake");
        }
        return all;
    }

    static bool HasOwn(Type type, string method)
    {
        for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType) if (type.GetMethod(method, Hidden | BindingFlags.DeclaredOnly) != null) return true;
        return false;
    }

    // The clay of the game with one thing taken out, and a plain colour to know what all of it costs.
    static IEnumerable<(string, Material)> Paints()
    {
        yield return ("one flat colour, no light at all", new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.grey });
        yield return ("clay without the cut of doorways", Clay(("struct DoorwayCut { float4 first : SV_ClipDistance0; float4 second : SV_ClipDistance1; };", "struct DoorwayCut { float4 first : TEXCOORD8; float4 second : TEXCOORD9; };")));
        yield return ("clay without its patterns", Clay(("                Draw(look, pattern,", "                if (false) Draw(look, pattern,")));
        yield return ("clay without the light of rooms", Clay(("float covered = FromRooms(input.positionWS, smoothNormal, normal, away, brdf.perceptualRoughness, roomLight, roomMirror);", "float covered = 1.0; roomLight = 0.03; roomMirror = 0.03;")));
    }

    static Material Clay((string old, string now) change)
    {
        string source = File.ReadAllText(ClayPath).Replace("\r", "").Replace("\"All In/Clay\"", "\"Hidden/Night cost\"")
            .Replace("#include \"Doorway.hlsl\"", File.ReadAllText(DoorwayPath).Replace("\r", ""))
            .Replace("#include \"Air.hlsl\"", "#include \"Assets/Shaders/Air.hlsl\"").Replace("#include \"Indoors.hlsl\"", "#include \"Assets/Shaders/Indoors.hlsl\"");
        if (!source.Contains(change.old)) throw new Exception($"The clay has no \"{change.old}\" any more: change NightCost.");
        Material clay = Object.FindObjectsByType<Renderer>().First(r => r.sharedMaterial != null && r.sharedMaterial.shader.name == "All In/Clay").sharedMaterial;
        return new Material(clay) { shader = ShaderUtil.CreateShaderAsset(source.Replace(change.old, change.now), false) };
    }
}
