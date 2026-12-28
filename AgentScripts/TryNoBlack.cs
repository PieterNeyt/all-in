using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Looks for black pictures from waking up, through the film of midnight, to the last picture of the game. trial.sh Night TryNoBlack TryNoBlack.Run "[]" 170
public static class TryNoBlack
{
    static string said = "";

    // A picture as often as it can, and how many of a hundred points are black.
    static async Task Watch(string name, Func<bool> isGoing, float most)
    {
        float begun = Time.realtimeSinceStartup, next = 0f;
        int count = 0;
        var black = new System.Collections.Generic.List<string>();
        while (isGoing() && Time.realtimeSinceStartup - begun < most)
        {
            await Awaitable.EndOfFrameAsync();
            float at = Time.realtimeSinceStartup - begun;
            if (at < next) continue;
            next = at + 0.15f;
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            Color32[] points = shot.GetPixels32();
            int dark = 0, all = 0;
            for (int i = 0; i < points.Length; i += 97, all++) if (points[i].r + points[i].g + points[i].b < 15) dark++;
            if (dark * 100 / all > 90) black.Add($"{at:0.0}");
            System.IO.File.WriteAllBytes($"Temp/Shots/black_{name}_{count++:00}.jpg", shot.EncodeToJPG(60));
            UnityEngine.Object.Destroy(shot);
        }
        said += $"{name}: {count} pictures, black at [{string.Join(" ", black)}]\n";
    }

    public static async Task<string> Run()
    {
        said = "";
        foreach (string old in System.IO.Directory.GetFiles("Temp/Shots", "black_*")) System.IO.File.Delete(old);
        while (Crew.Now == null || NightEyes.Now == null || !Crew.Now.IsIn) await Awaitable.NextFrameAsync();
        NightEyes.Now.WakeUp();
        await Watch("wake", () => true, 6f);
        House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(2f, 0f, 8f), 0f));
        await Awaitable.WaitForSecondsAsync(1f);
        Night.Now.State.Turning = DemonTurn.Ends;
        await Watch("turn", () => true, 9.5f);
        said += $"turning {Night.Now.IsTurning}, control {Crew.Now.Mine.HasControl}\n";
        await Watch("end", () => true, 3f);
        return said;
    }
}
