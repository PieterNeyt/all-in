using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Skips the drive after a few seconds and takes a picture every few moments until he lies in bed.
// bash AgentScripts/trial.sh Start TryIntroSkip TryIntroSkip.Run '[8]' 120. Pictures: Temp/Shots/skip_*.png
public static class TryIntroSkip
{
    public static async Task<string> Run(float after)
    {
        float begun = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup < begun + after) await Task.Yield();
        var intro = Object.FindAnyObjectByType<Intro>();
        if (intro == null) return "NOT OK: no intro";
        Shoot(0);
        intro.Skip();
        float skipped = Time.realtimeSinceStartup, there = 0f;
        for (int i = 1; i < 26; i++)
        {
            for (float t = Time.realtimeSinceStartup + (i < 16 ? 0.12f : 1f); Time.realtimeSinceStartup < t;) await Task.Yield();
            Shoot(i);
            if (there == 0f && Crew.Now != null && Crew.Now.IsIn && !Passage.IsShut) there = Time.realtimeSinceStartup - skipped;
        }
        return $"{(there > 0f ? "SKIP OK" : "SKIP NOT OK")}: in {SceneManager.GetActiveScene().name}, the doors open after {there:0.0} s";
    }

    static void Shoot(int i) => ScreenCapture.CaptureScreenshot($"Temp/Shots/skip_{i:00}.png");
}
