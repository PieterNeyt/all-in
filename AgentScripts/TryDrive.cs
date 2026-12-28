using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// The drive as the game plays it: how bright every frame is, to find what flickers. bash AgentScripts/trial.sh Start TryDrive TryDrive.Run "[36,\"0,1\"]" 90
public static class TryDrive
{
    public static async Task<string> Run(float until, string crew)
    {
        Opening film = UnityEngine.Object.FindAnyObjectByType<Opening>();
        film.Take(crew.Split(',').Select(int.Parse).ToArray());
        const int wide = 32, high = 18;
        var small = new Texture2D(wide, high, TextureFormat.RGBA32, false);
        var tiny = RenderTexture.GetTemporary(wide, high, 0);
        float[] before = null, last = null;
        var told = new StringBuilder("\n");
        int shots = 0, frames = 0;
        float sum = 0f;
        while (film != null && film.At < until)
        {
            await Awaitable.EndOfFrameAsync();
            if (film == null) break;
            var screen = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
            var middle = RenderTexture.GetTemporary(256, 144, 0);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
            Graphics.Blit(screen, middle);
            Graphics.Blit(middle, tiny);
            RenderTexture.active = tiny;
            small.ReadPixels(new Rect(0f, 0f, wide, high), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(middle);
            float[] now = small.GetPixels32().Select(c => (c.r + c.g + c.b) / 3f).ToArray();
            frames++;
            // There and back again within two frames is what an eye calls flicker.
            if (last != null && before != null)
            {
                float back = Enumerable.Range(0, now.Length).Average(i => (last[i] - before[i]) * (last[i] - now[i]) > 0f ? Mathf.Min(Mathf.Abs(last[i] - before[i]), Mathf.Abs(last[i] - now[i])) : 0f);
                sum += back;
                if (back > 2.5f)
                {
                    told.AppendLine($"{film.At:0.00} s, shot {Plan.ShotIndex(film.At)}, flickers {back:0.0}, mean {before.Average():0} {last.Average():0} {now.Average():0}, {Time.unscaledDeltaTime * 1000f:0} ms");
                    if (shots < 24)
                    {
                        var whole = new Texture2D(screen.width, screen.height, TextureFormat.RGB24, false);
                        RenderTexture.active = screen;
                        whole.ReadPixels(new Rect(0f, 0f, screen.width, screen.height), 0, 0);
                        RenderTexture.active = null;
                        File.WriteAllBytes($"Temp/Shots/drive_{shots++:00}_{film.At:00.00}.png", whole.EncodeToPNG());
                        UnityEngine.Object.Destroy(whole);
                    }
                }
            }
            RenderTexture.ReleaseTemporary(screen);
            (before, last) = (last, now);
        }
        return $"{frames} frames, flicker on average {sum / Mathf.Max(1, frames):0.00}" + told;
    }
}
