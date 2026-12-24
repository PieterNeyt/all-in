using System.Threading.Tasks;
using UnityEngine;

// The first look at him in the hall, alone in the scene Night: a picture every 0.7 s. trial.sh Night TryStare TryStare.Run "[]" 90
public static class TryStare
{
    public static async Task<string> Run()
    {
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        Night.Now.State.HasKey = true;
        House.Now.Open(NightRing.Bedroom, Night.Now.DoorOut, true);
        for (float until = Time.realtimeSinceStartup + 10f; Night.Now.State.Phase != NightPhase.Stare; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "He does not come: " + Night.Now.State.Phase;
        float begun = Time.realtimeSinceStartup;
        for (int i = 0; i < 12; i++)
        {
            while (Time.realtimeSinceStartup - begun < 0.6f + i * 0.7f) await Task.Yield();
            ScreenCapture.CaptureScreenshot($"Temp/Shots/stare_{i:00}.png");
        }
        for (float until = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < until; await Task.Yield()) { }
        return $"now {Night.Now.State.Phase}, control {Crew.Now.Mine.HasControl}";
    }
}
