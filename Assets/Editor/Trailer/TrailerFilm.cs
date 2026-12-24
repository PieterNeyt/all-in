using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Pictures of the trailer, one shot in a call and one frame after the other, so none is ever dropped. The words, the cards and the sound follow in trailer.sh.
public static class TrailerFilm
{
    const int SheetWidth = 640, SheetHeight = 360;
    const float Step = 1f / TrailerPlan.Rate;
    // In every so many pictures it is measured where everybody is.
    const int Measures = 3;

    // Three moments of the first shot of this scene that has no sheet yet, or "complete".
    public static Task<string> Sheet(string folder) => Next(folder, "png", SheetWidth, SheetHeight, 2f, async (stage, shot, picture, busy) =>
    {
        var sheet = new Texture2D(SheetWidth * 3, SheetHeight, TextureFormat.RGB24, false);
        int[] moments = { Mathf.RoundToInt(shot.Frames * 0.06f), shot.Frames / 2, Mathf.RoundToInt(shot.Frames * 0.94f) };
        await Run(stage, shot, i =>
        {
            int place = Array.IndexOf(moments, i);
            if (place >= 0) Read(picture(), sheet, place * SheetWidth);
        });
        File.WriteAllBytes(busy, sheet.EncodeToPNG());
        Object.Destroy(sheet);
    });

    // Finer: drawn this many times as large in both directions and made smaller again.
    public static Task<string> Record(string ffmpeg, string folder, int width, int height, float finer) => Next(folder, "mp4", width, height, finer, async (stage, shot, picture, busy) =>
    {
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var moments = new List<string>();
        const string colours = "vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv";
        using Process film = Process.Start(new ProcessStartInfo(ffmpeg, $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {width}x{height} -r {TrailerPlan.Rate} -i - -vf \"{colours}\" -c:v libx264 -preset veryfast -crf 10 -bf 0 -r {TrailerPlan.Rate} -video_track_timescale 60000 \"{busy}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
        try
        {
            await Run(stage, shot, i =>
            {
                Read(picture(), image, 0);
                if (i % Measures == 0 || i == shot.Frames - 1) moments.Add(stage.Boxes(i));
                byte[] pixels = image.GetRawTextureData();
                film.StandardInput.BaseStream.Write(pixels, 0, pixels.Length);
            });
        }
        finally
        {
            film.StandardInput.Close();
            Object.Destroy(image);
        }
        film.WaitForExit();
        if (film.ExitCode != 0) throw new InvalidOperationException($"ffmpeg stopped with {film.ExitCode} at {shot.name}.");
        File.WriteAllText(Path.Combine(folder, shot.name + ".json"), $"{{\"moments\":[{string.Join(",\n", moments)}]}}");
    });

    static void Read(RenderTexture from, Texture2D to, int x)
    {
        RenderTexture.active = from;
        to.ReadPixels(new Rect(0, 0, from.width, from.height), x, 0);
        RenderTexture.active = null;
    }

    static async Task Run(TrailerStage stage, TrailerPlan.Shot shot, Action<int> each)
    {
        for (int i = -Mathf.RoundToInt(TrailerStage.Before * TrailerPlan.Rate); i < shot.Frames; i++)
        {
            int frame = Time.frameCount;
            while (Time.frameCount == frame) await Task.Yield();
            stage.Show(i * Step, Step);
            if (i >= 0) each(i);
        }
    }

    static async Task<string> Next(string folder, string kind, int width, int height, float finer, Func<TrailerStage, TrailerPlan.Shot, Func<RenderTexture>, string, Task> make)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Start Play Mode first.");
        string set = SceneManager.GetActiveScene().name;
        TrailerPlan plan = TrailerPlan.Read("AgentScripts/trailer/plan.json");
        string PathOf(TrailerPlan.Shot s) => Path.Combine(folder, $"{s.name}.{kind}");
        TrailerPlan.Shot shot = plan.shots.Find(s => s.set == set && !File.Exists(PathOf(s)));
        if (shot == null) return "complete";

        Directory.CreateDirectory(folder);
        Clear();
        var clock = Stopwatch.StartNew();
        // Only a finished shot gets its real name.
        string busy = Path.Combine(folder, "busy." + kind);
        RenderTexture large = Target(Mathf.RoundToInt(width * finer), Mathf.RoundToInt(height * finer), 24), small = Target(width, height, 0);
        Action back = Finest();
        Time.captureDeltaTime = Step;
        TrailerStage stage = null;
        try
        {
            stage = new TrailerStage(plan, shot);
            await make(stage, shot, () =>
            {
                stage.Eye.targetTexture = large;
                stage.Eye.Render();
                stage.Eye.targetTexture = null;
                Graphics.Blit(large, small);
                return small;
            }, busy);
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            stage?.Remove();
            back();
            large.Release();
            small.Release();
        }
        File.Move(busy, PathOf(shot));
        return $"{shot.name}: {shot.Frames} frames in {clock.Elapsed.TotalSeconds:0} s";
    }

    static RenderTexture Target(int width, int height, int depth)
    {
        var target = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear };
        if (!target.Create()) throw new InvalidOperationException($"The graphics card has no room for {width}x{height}.");
        return target;
    }

    // What the game puts in every scene by itself: counters, menus, the guide.
    static void Clear()
    {
        AudioListener.volume = 0f;
        var probe = new GameObject("Trailer probe");
        Object.DontDestroyOnLoad(probe);
        foreach (GameObject root in probe.scene.GetRootGameObjects())
            if (root.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m.GetType().Namespace == null)) root.SetActive(false);
        Object.Destroy(probe);
    }

    // Nobody waits for a trailer: far and fine shadows, only while it is made. As in Film.
    static Action Finest()
    {
        int level = QualitySettings.GetQualityLevel();
        QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "High"), true);
        var pipeline = (UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        (float distance, int size, float scale, float bias) = (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias);
        (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias) = (190f, 8192, 1f, 8f);
        return () =>
        {
            (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias) = (distance, size, scale, bias);
            QualitySettings.SetQualityLevel(level, true);
        };
    }
}
