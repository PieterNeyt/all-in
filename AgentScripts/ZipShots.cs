using System.Threading.Tasks;
using UnityEngine;

// The end of ZipperAct in the scene Trip, frame by frame: time stands still for every picture. Temp/Shots/zip_*.png. zip-shots.sh [gore 0 or 1] [scares 0 or 1]
public static class ZipShots
{
    static readonly float[] Moments = { 3.6f, 5.2f, 5.9f, 6.3f, 6.9f, 7.4f, 8.1f, 8.45f, 8.52f, 8.56f, 8.6f, 8.66f, 8.75f, 8.9f, 9.2f, 9.7f, 10.2f, 10.45f };

    public static async Task<string> Run(int gore, int scares)
    {
        TripTry trial = Object.FindAnyObjectByType<TripTry>();
        Tripping trip = trial.Plan.Trip;
        (int wasGore, int wasScares) = (Settings.Gore.Value, Settings.JumpScares.Value);
        (Settings.Gore.Value, Settings.JumpScares.Value) = (gore, scares);
        Shader.SetGlobalFloat("_LessGore", 1f - gore);
        try
        {
            // Once before it, or the editor still makes shaders and shows them in blue.
            trial.Begin(1 << (int)TripWhat.Zipper, 0f);
            while (trip.Seconds < trip.Parts[0].From + trip.Parts[0].Length) await Task.Yield();
            trial.Plan.Stop();
            await Task.Yield();
            trial.Begin(1 << (int)TripWhat.Zipper, 0f);
            while (trip.Seconds < 7.5f) await Task.Yield();
            float from = trip.Parts[0].From;
            foreach (float moment in Moments)
            {
                while (trip.Seconds < from + moment) { Time.timeScale = Mathf.Clamp((from + moment - trip.Seconds) / 0.1f, 0.1f, 1f); await Task.Yield(); }
                Time.timeScale = 0f;
                await Task.Yield();
                ScreenCapture.CaptureScreenshot($"Temp/Shots/zip_{moment * 100f:0000}.png");
                for (int i = 0; i < 4; i++) await Task.Yield();
                Time.timeScale = 1f;
            }
        }
        finally
        {
            Time.timeScale = 1f;
            trial.Plan.Stop();
            (Settings.Gore.Value, Settings.JumpScares.Value) = (wasGore, wasScares);
            Shader.SetGlobalFloat("_LessGore", 1f - wasGore);
        }
        return "done";
    }
}
