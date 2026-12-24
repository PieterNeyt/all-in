using System.Threading.Tasks;
using UnityEngine;

// The film of his change, alone in the scene Night. trial.sh Night TryTurn TryTurn.Run "[]" 90
public static class TryTurn
{
    public static async Task<string> Run()
    {
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        House.Now.Bring(new RoomSpot(NightRing.Hall, House.Now.PortOf(NightRing.Hall, NightRing.Left).At, 0f));
        Night.Now.State.Turning = 8.4f;
        for (float until = Time.realtimeSinceStartup + 15f; !Night.Now.IsTurning; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The film did not come.";
        float begun = Time.realtimeSinceStartup;
        float[] moments = { 0.8f, 2f, 3.2f, 4.4f, 5.6f, 6.6f, 7.4f };
        for (int i = 0; i < moments.Length; i++)
        {
            while (Time.realtimeSinceStartup - begun < moments[i]) await Task.Yield();
            ScreenCapture.CaptureScreenshot($"Temp/Shots/turn_{i}.png");
        }
        while (Night.Now.IsTurning) await Task.Yield();
        for (float until = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < until; await Task.Yield()) { }
        ScreenCapture.CaptureScreenshot("Temp/Shots/turn_7.png");
        for (float until = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < until; await Task.Yield()) { }
        return $"film of {Time.realtimeSinceStartup - begun:0.0} s, now {Night.Now.State.Phase}, control {Crew.Now.Mine.HasControl}";
    }
}
