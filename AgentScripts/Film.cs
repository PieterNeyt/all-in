using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Pictures and a film of the opening. The film is made frame by frame in Play Mode, so none is ever dropped.
public static class Film
{
    const int Width = 1920, Height = 1080, Frames = 60;

    static Opening Find() => Object.FindAnyObjectByType<Opening>();

    // Nobody waits for a film: far and fine shadows, only while it is made.
    static Action Finest()
    {
        // Whoever plays on this computer may have chosen less.
        int level = QualitySettings.GetQualityLevel();
        QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, "High"), true);
        var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
        (float distance, int size, float scale, float bias) = (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias);
        (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias) = (190f, 8192, 1f, 8f);
        return () =>
        {
            (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution, pipeline.renderScale, QualitySettings.lodBias) = (distance, size, scale, bias);
            QualitySettings.SetQualityLevel(level, true);
        };
    }

    static Material over;

    // The words get their own see-through picture while filming, and go back to their place on top afterwards.
    static void Words(Opening opening, RenderTexture target)
    {
        Camera words = opening.Words.canvas.worldCamera;
        words.targetTexture = target;
        words.clearFlags = CameraClearFlags.SolidColor;
        words.backgroundColor = Color.clear;
        words.allowHDR = false;
        words.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderType = target != null ? UnityEngine.Rendering.Universal.CameraRenderType.Base : UnityEngine.Rendering.Universal.CameraRenderType.Overlay;
        over = new Material(Shader.Find("Hidden/All In/Over"));
        Canvas.ForceUpdateCanvases();
    }

    static void Look(Opening opening, float at, RenderTexture large, RenderTexture small)
    {
        opening.Show(at);
        opening.Eye.targetTexture = large;
        Canvas.ForceUpdateCanvases();
        opening.Eye.Render();
        // Twice as large and back: smooth edges.
        Graphics.Blit(large, small);
        // A camera that is asked for one picture skips the camera on top of it, so the words are drawn and laid over here.
        Camera words = opening.Words.canvas.worldCamera;
        words.Render();
        Graphics.Blit(words.targetTexture, small, over);
    }

    static (RenderTexture, RenderTexture) Targets() =>
        (new RenderTexture(Width * 2, Height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear }, new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));

    static void Read(RenderTexture small, Texture2D image)
    {
        RenderTexture.active = small;
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = null;
    }

    // The drive of the game with only some in the van. In Edit Mode; the scene is not saved. Film.Drive("drive_2", "1 2", "6 12 20 30")
    public static string Drive(string name, string crew, string moments)
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Start.unity");
        Find().Take(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(crew.Split(' '), int.Parse)));
        return Sheet(name, moments);
    }

    // A sheet of moments, two in a row.
    public static string Sheet(string name, string moments)
    {
        Opening opening = Find();
        Action back = Finest();
        Words(opening, new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 });
        (RenderTexture large, RenderTexture small) = Targets();
        string[] all = moments.Split(' ');
        int rows = (all.Length + 1) / 2;
        var sheet = new Texture2D(Width, Height / 2 * rows, TextureFormat.RGB24, false);
        var half = new RenderTexture(Width / 2, Height / 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        for (int i = 0; i < all.Length; i++)
        {
            float at = float.Parse(all[i], System.Globalization.CultureInfo.InvariantCulture);
            Look(opening, at, large, small);
            Look(opening, at, large, small);
            Graphics.Blit(small, half);
            RenderTexture.active = half;
            sheet.ReadPixels(new Rect(0, 0, Width / 2, Height / 2), i % 2 * Width / 2, (rows - 1 - i / 2) * Height / 2);
        }
        RenderTexture.active = null;
        opening.Eye.targetTexture = null;
        Words(opening, null);
        back();
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        return name;
    }

    // Every shot is a file of its own, named after its number and its frames. Makes the first one that has no file, so no call lasts long: film.sh asks until it says "complete".
    // The sound and the size follow in film.sh.
    public static async Task<string> Record(string ffmpeg, string folder)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Start Play Mode first.");
        Opening opening = Find();
        opening.enabled = false;
        opening.World.Stop();
        foreach (AudioSource voice in opening.Voices) voice.Stop();
        opening.Eye.enabled = false;
        (RenderTexture large, RenderTexture small) = Targets();
        var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        Directory.CreateDirectory(folder);
        string list = "";
        int total = Mathf.RoundToInt(Plan.Duration * Frames);
        Action back = Finest();
        Words(opening, new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 });
        Time.captureDeltaTime = 1f / Frames;
        try
        {
            for (int first = 0, end; first < total; first = end)
            {
                int shot = Plan.ShotIndex(first / (float)Frames);
                for (end = first; end < total && Plan.ShotIndex(end / (float)Frames) == shot; end++) { }
                string name = $"{shot + 1:00} {first:0000}-{end - 1:0000}.mp4", path = Path.Combine(folder, name);
                list += $"file '{name}'\n";
                if (File.Exists(path)) continue;
                // Only a finished shot gets its real name.
                string busy = Path.Combine(folder, "busy.mp4");
                using Process film = Process.Start(new ProcessStartInfo(ffmpeg, $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {Width}x{Height} -r {Frames} -i - -vf \"vflip,scale=out_color_matrix=bt709:out_range=tv,format=yuv444p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv\" -c:v libx264 -preset veryfast -crf 8 \"{busy}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
                try
                {
                    for (int i = first; i < end; i++)
                    {
                        int frame = Time.frameCount;
                        while (Time.frameCount == frame) await Task.Yield();
                        Look(opening, i / (float)Frames, large, small);
                        Read(small, image);
                        byte[] pixels = image.GetRawTextureData();
                        film.StandardInput.BaseStream.Write(pixels, 0, pixels.Length);
                    }
                }
                finally
                {
                    film.StandardInput.Close();
                }
                film.WaitForExit();
                if (film.ExitCode != 0) throw new InvalidOperationException($"ffmpeg stopped with {film.ExitCode} at shot {shot + 1}.");
                foreach (string old in Directory.GetFiles(folder, $"{shot + 1:00} *.mp4")) File.Delete(old);
                File.Move(busy, path);
                return $"shot {shot + 1}: {end - first} frames";
            }
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            back();
            opening.Eye.targetTexture = null;
            RenderTexture words = opening.Words.canvas.worldCamera.targetTexture;
            Words(opening, null);
            foreach (RenderTexture target in new[] { large, small, words }) target.Release();
            Object.Destroy(image);
        }
        File.WriteAllText(Path.Combine(folder, "list.txt"), list);
        return "complete";
    }
}
