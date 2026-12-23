using System.Threading.Tasks;
using UnityEngine;

// Average frame time over three seconds of play, and how far the van is.
public static class Speed
{
    public static async Task<string> Now()
    {
        int frame = Time.frameCount;
        float time = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - time < 3f) await Task.Yield();
        float each = (Time.realtimeSinceStartup - time) * 1000f / (Time.frameCount - frame);
        return $"playing {Application.isPlaying}, {each:F1} ms per frame, vsync {QualitySettings.vSyncCount}, screen {Screen.width}x{Screen.height}, van {GameObject.Find("Van").transform.position}, triangles {UnityEditor.UnityStats.triangles}";
    }
}
