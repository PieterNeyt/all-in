using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// From the scene Menu: a new game, the whole film, and awake in the bedroom. "skip": the film is skipped after five seconds. Every scene and the time it was there.
public static class TryStart
{
    const string Log = "Temp/Shots/game_start.txt";

    public static async Task<string> Run(string how)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, $"{Time.realtimeSinceStartup:0.0}  {line}\n");
        async Task Until(string what, Func<bool> isSo, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!isSo())
            {
                if (Time.realtimeSinceStartup > end) throw new TimeoutException("waited for " + what + " in " + SceneManager.GetActiveScene().name);
                await Awaitable.NextFrameAsync();
            }
            Tell(what);
        }
        void Shoot(string name) => ScreenCapture.CaptureScreenshot($"Temp/Shots/game_start_{how}_{name}.png");
        try
        {
            Menu menu = null;
            await Until("the menu", () => (menu = UnityEngine.Object.FindAnyObjectByType<Menu>()) != null && !Passage.IsShut, 30f);
            await Awaitable.WaitForSecondsAsync(1f);
            Shoot("0_menu");
            typeof(Menu).GetMethod("Begin", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(menu, null);
            Intro intro = null;
            await Until("the film", () => (intro = UnityEngine.Object.FindAnyObjectByType<Intro>()) != null && intro.Film.At > 0.3f, 40f);
            int frames = Time.frameCount;
            await Awaitable.WaitForSecondsAsync(5f);
            Shoot("1_film");
            Tell($"mean {5f / Mathf.Max(1, Time.frameCount - frames):0.000} s a picture, {UnityEditor.UnityStats.triangles / 1000}k triangles");
            await Awaitable.NextFrameAsync();
            Tell($"film at {intro.Film.At:0.0} s");
            if (how == "skip") intro.Skip();
            else
            {
                for (int i = 0; intro != null && intro.Film.At < 64f; i++) { Tell($"{intro.Film.At:0.0} s: {UnityEditor.UnityStats.triangles / 1000}k triangles"); await Awaitable.WaitForSecondsAsync(6f); }
                await Until("the end of the film", () => intro == null || intro.Film.At > 66f, 80f);
                Shoot("2_last");
            }
            await Until("the castle", () => SceneManager.GetActiveScene().name == NightSave.Scene, 90f);
            await Until("up and walking", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            await Awaitable.WaitForSecondsAsync(1f);
            Shoot("3_castle");
            await Awaitable.NextFrameAsync();
            Tell($"in {NightHands.Name(NightHands.Here)}, night {NightHands.State.Number}, {NightHands.State.Money} coins");
            Tell("START OK");
        }
        catch (Exception e) { Tell("WRONG " + e.Message); }
        return "\n" + File.ReadAllText(Log);
    }
}
