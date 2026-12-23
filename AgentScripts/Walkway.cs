using System.Threading.Tasks;
using UnityEngine;

// Puts the player at a chapter and measures the frames there.
public static class Walkway
{
    public static async Task<string> At(string chapter, float wait, float turn)
    {
        var story = Object.FindAnyObjectByType<Story>();
        story.Jump((Chapter)System.Enum.Parse(typeof(Chapter), chapter));
        float end = Time.realtimeSinceStartup + wait;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
        story.Players[0].Look(new Vector2(turn, 0f));
        for (int i = 0; i < 20; i++) await Task.Yield();
        int frames = 0; float from = Time.realtimeSinceStartup, worst = 0f;
        while (Time.realtimeSinceStartup < from + 3f) { await Task.Yield(); frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
        return $"{chapter}: {frames / 3f:0} frames a second, slowest {worst * 1000f:0} ms, at {Screen.width} x {Screen.height}, triangles {UnityEditor.UnityStats.triangles / 1000}k, vsync {QualitySettings.vSyncCount}";
    }
}
