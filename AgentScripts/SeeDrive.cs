using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The drive in Play Mode with every group: a sheet with one row for each, at the same moments. bash AgentScripts/trial.sh Start SeeDrive SeeDrive.Run '["9.8,13,25.8,30,41,55,62"]' 200
public static class SeeDrive
{
    public static async Task<string> Run(string moments)
    {
        float[] at = moments.Split(',').Select(m => float.Parse(m, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Opening film = Object.FindAnyObjectByType<Opening>();
        Object.FindAnyObjectByType<Intro>().StopAllCoroutines();
        film.enabled = false;
        const int wide = 480, high = 270;
        var driver = film.Seated.Select(s => s.transform.localPosition).ToArray();
        var turns = film.Seated.Select(s => s.GetComponentsInChildren<Transform>(true).Select(t => (t, t.localRotation)).ToArray()).ToArray();
        for (int page = 0; page < 3; page++)
        {
            var sheet = new Texture2D(wide * at.Length, high * 5, TextureFormat.RGB24, false);
            for (int row = 0; row < 5; row++)
            {
                int mask = page * 5 + row + 1;
                for (int i = 0; i < driver.Length; i++)
                {
                    film.Seated[i].transform.localPosition = driver[i];
                    foreach ((Transform t, Quaternion turn) in turns[i]) t.localRotation = turn;
                }
                film.Take(Enumerable.Range(0, 4).Where(i => (mask >> i & 1) != 0).ToArray());
                for (int k = 0; k < at.Length; k++)
                {
                    film.Show(at[k]);
                    await Awaitable.EndOfFrameAsync();
                    film.Show(at[k]);
                    await Awaitable.EndOfFrameAsync();
                    var screen = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
                    var small = RenderTexture.GetTemporary(wide, high, 0);
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
                    Graphics.Blit(screen, small, new Vector2(1f, -1f), new Vector2(0f, 1f));
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0f, 0f, wide, high), wide * k, high * (4 - row));
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(screen);
                    RenderTexture.ReleaseTemporary(small);
                }
            }
            sheet.Apply();
            File.WriteAllBytes($"Temp/Shots/drive_groups_{page}.jpg", sheet.EncodeToJPG(85));
        }
        return "three sheets";
    }
}
