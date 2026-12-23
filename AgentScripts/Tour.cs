using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Presses every jump button of a part one after the other, looks around for a while, and takes a picture of each.
public static class Tour
{
    public static async Task<string> Go(string prefix, string name, float seconds)
    {
        var log = new StringBuilder();
        for (float t = Time.realtimeSinceStartup + 25f; !Tune.Entries.Any(e => e.Name.StartsWith(prefix)) && Time.realtimeSinceStartup < t;) await Task.Yield();
        for (float t = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < t;) await Task.Yield();
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        int n = 0;
        foreach (string step in Tune.Entries.Where(e => e.Name.StartsWith(prefix) && e.Kind == Tune.Kind.Button).Select(e => e.Name).ToArray())
        {
            Tune.Entry entry = Tune.Entries.FirstOrDefault(e => e.Name == step);
            if (entry == null || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != scene) break;
            try { entry.Press(); } catch (System.Exception e) { log.AppendLine($"{step}: {e.GetType().Name} {e.Message}"); }
            float begun = Time.realtimeSinceStartup, frames = Time.frameCount;
            while (Time.realtimeSinceStartup - begun < seconds) await Task.Yield();
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - begun);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != scene) { log.AppendLine($"{step}: on to {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}"); break; }
            ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{n++:00}.png");
            await Task.Delay(300);
            Player me = NetStage.Now == null ? null : NetStage.Now.Me;
            log.AppendLine($"{step,-34} {fps,4:0} fps, me {(me == null ? "?" : me.transform.position.ToString("F1") + " control " + me.HasControl)}");
        }
        return log.ToString();
    }
}
