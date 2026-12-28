using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

// Plays the trip in the scene Trip from one second to another, with a picture every 3 s, what every act costs, and whether everything is as it was.
// acts: a bit for each act that this trip shows, by TripWhat. try-trip.sh [from] [to] [acts]
public static class TryTrip
{
    const float PictureEvery = 3f, Before = 3f;
    // Making a picture holds up this many frames, and that is not the trip.
    const int Held = 4;

    class Cost
    {
        public readonly List<float> Frames = new List<float>(), Gpu = new List<float>();
        public readonly List<long> Garbage = new List<long>(), Draws = new List<long>(), Triangles = new List<long>();
    }

    public static async Task<string> Run(float from, float to, int acts)
    {
        var log = new StringBuilder();
        var errors = new List<string>();
        void Hear(string words, string where, LogType kind) { if (kind != LogType.Log && kind != LogType.Warning) errors.Add(words + "  " + where.Split('\n')[0]); }
        TripTry trial = UnityEngine.Object.FindAnyObjectByType<TripTry>();
        Tripping trip = trial.Plan.Trip;
        int vsync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        Application.logMessageReceived += Hear;
        using ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"), draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"), triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        var costs = new Dictionary<string, Cost>();
        var timing = new FrameTiming[1];
        string[] was = null, first = Everything(trial);
        try
        {
            int held = 0;
            async Task Measure(string name, Func<bool> goesOn, Action<float> each)
            {
                for (float begun = Time.time; goesOn(); )
                {
                    await Task.Yield();
                    if (!goesOn()) break;
                    if (held-- > 0) continue;
                    string now = name ?? NameAt(trial, trip.Seconds);
                    if (!costs.TryGetValue(now, out Cost cost)) costs.Add(now, cost = new Cost());
                    FrameTimingManager.CaptureFrameTimings();
                    cost.Frames.Add(Time.unscaledDeltaTime * 1000f);
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0) cost.Gpu.Add((float)timing[0].gpuFrameTime);
                    cost.Garbage.Add(garbage.LastValue);
                    cost.Draws.Add(draws.LastValue);
                    cost.Triangles.Add(triangles.LastValue);
                    each?.Invoke(Time.time - begun);
                }
            }
            float start = Time.time;
            await Measure("sober", () => Time.time - start < Before, null);
            was = Everything(trial);
            trial.Begin(acts, from);
            float next = from;
            await Measure(null, () => trip.IsOn && trip.Seconds < to, _ =>
            {
                if (trip.Seconds < next) return;
                ScreenCapture.CaptureScreenshot($"Temp/Shots/game_trip_{trip.Seconds:000}.png");
                (next, held) = (next + PictureEvery, Held);
            });
            trial.Plan.Stop();
            for (int i = 0; i < 3; i++) await Task.Yield();
            string[] now = Everything(trial);
            // Flames move by themselves, also before it began.
            string[] wrong = was.Except(now).Intersect(first).Select(w => "was   " + w).Concat(now.Except(was).Where(n => !first.Except(was).Any(f => f.Split(' ')[0] == n.Split(' ')[0])).Select(n => "now   " + n)).OrderBy(w => w.Substring(6), StringComparer.Ordinal).ToArray();
            log.AppendLine(was.Length == now.Length && wrong.Length == 0 ? $"RESTORED: {was.Length} things are as they were" : $"NOT RESTORED: {wrong.Length} differ, {was.Length} things before and {now.Length} after");
            foreach (string one in wrong.Take(12)) log.AppendLine("   " + one);
        }
        finally
        {
            Application.logMessageReceived -= Hear;
            QualitySettings.vSyncCount = vsync;
        }
        log.AppendLine($"{"",-26}{"frames",7}{"ms",7}{"worst",7}{"gpu ms",8}{"draws",7}{"triangles",11}{"bytes",8}{"most",9}");
        foreach ((string name, Cost cost) in costs)
            log.AppendLine($"{name,-26}{cost.Frames.Count,7}{Middle(cost.Frames),7:0.0}{cost.Frames.Max(),7:0.0}{(cost.Gpu.Count == 0 ? 0f : Middle(cost.Gpu)),8:0.0}{Middle(cost.Draws),7}{Middle(cost.Triangles),11}{Middle(cost.Garbage),8}{cost.Garbage.Max(),9}");
        log.AppendLine($"{Screen.width} x {Screen.height}, {errors.Count} errors");
        foreach (string error in errors.Distinct().Take(8)) log.AppendLine("   " + error);
        File.WriteAllText("Temp/Shots/game_trip.txt", log.ToString());
        return log.ToString();
    }

    static T Middle<T>(List<T> all) => all.OrderBy(a => a).ElementAt(all.Count / 2);

    static string NameAt(TripTry trial, float at)
    {
        foreach (Tripping.Part part in trial.Plan.Trip.Parts) if (at >= part.From && at < part.From + part.Length) return part.Act.GetType().Name;
        return "nothing";
    }

    // Everything a trip may touch, as words to compare. Friends walk on, so of them only what they look like.
    static string[] Everything(TripTry trial)
    {
        Camera view = trial.Plan.Trip.View;
        var all = new List<string>
        {
            $"camera {view.fieldOfView:0.00} {view.nearClipPlane} {view.farClipPlane} {view.clearFlags} {view.backgroundColor} {view.cullingMask} {view.transform.localPosition:0.000} {view.transform.localRotation:0.000} {view.transform.parent.name}",
            $"fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogDensity:0.0000} {RenderSettings.fogStartDistance} {RenderSettings.fogEndDistance}",
            $"ambient {RenderSettings.ambientMode} {RenderSettings.ambientSkyColor} {RenderSettings.ambientEquatorColor} {RenderSettings.ambientGroundColor} {RenderSettings.reflectionIntensity}",
            $"control {trial.Player.HasControl}, time {Time.timeScale}, shadows {QualitySettings.shadowDistance}, volume {AudioListener.volume}",
        };
        foreach (Air air in UnityEngine.Object.FindObjectsByType<Air>()) all.Add($"air {air.Density:0.0000} {air.Mist} {air.Glow} {air.Floor} {air.Height}");
        foreach (UnityEngine.Rendering.Volume volume in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>()) all.Add($"volume {volume.name} {volume.enabled} {volume.weight:0.000}");
        bool IsPerson(Component thing) => thing.GetComponentInParent<Walker>(true) != null;
        // What the acts keep for themselves may stay, as long as nobody sees or hears it.
        bool IsOwn(Component thing) => thing.transform.IsChildOf(trial.Plan.Trip.transform) && !thing.gameObject.activeInHierarchy;
        IEnumerable<T> Sorted<T>() where T : Component => UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).Where(c => !IsOwn(c)).OrderBy(PathOf, StringComparer.Ordinal);
        foreach (Renderer look in Sorted<Renderer>())
        {
            var blend = look as SkinnedMeshRenderer;
            Mesh mesh = blend != null ? blend.sharedMesh : look.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            string place = IsPerson(look) ? "" : $"{look.transform.position:0.000} {look.transform.lossyScale:0.000}";
            all.Add($"{PathOf(look)} {look.gameObject.activeInHierarchy} {look.enabled} {look.forceRenderingOff} {look.shadowCastingMode} {look.HasPropertyBlock()} {look.gameObject.layer} {(look.sharedMaterial == null ? "" : look.sharedMaterial.name)} {(mesh == null ? "" : mesh.name)} {place}");
        }
        foreach (Light lamp in Sorted<Light>()) all.Add($"{PathOf(lamp)} {lamp.enabled} {lamp.gameObject.activeInHierarchy} {lamp.color}");
        foreach (Collider solid in Sorted<Collider>()) all.Add($"{PathOf(solid)} {solid.enabled} {solid.gameObject.activeInHierarchy}");
        foreach (AudioSource source in Sorted<AudioSource>().Where(IsPerson)) all.Add($"{PathOf(source)} pitch {source.pitch:0.000}");
        return all.ToArray();
    }

    static string PathOf(Component thing)
    {
        var words = new StringBuilder();
        for (Transform at = thing.transform; at != null; at = at.parent) words.Insert(0, $"/{at.name}#{at.GetSiblingIndex()}");
        return words.ToString();
    }
}
