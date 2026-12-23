using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class Listen2
{
    static float Peak(AudioSource s) { var d = new float[1024]; if (s == null) AudioListener.GetOutputData(d, 0); else s.GetOutputData(d, 0); return d.Max(x => Mathf.Abs(x)); }

    static async Task<string> Most(string name)
    {
        float all = 0f, tick = 0f;
        var clock = Object.FindObjectsByType<AudioSource>().First(a => a.name == "Tick");
        for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime) { all = Mathf.Max(all, Peak(null)); tick = Mathf.Max(tick, Peak(clock)); await Task.Yield(); }
        return $"{name}: listener {all:0.00000}, clock {tick:0.00000}, mute {EditorUtility.audioMasterMute}, scenario mute {AudioListener.volume}\n";
    }

    public static async Task<string> All()
    {
        string log = await Most("as it is");
        bool was = EditorUtility.audioMasterMute;
        EditorUtility.audioMasterMute = false;
        log += await Most("not muted");
        Ears[] ears = Object.FindObjectsByType<Ears>();
        foreach (Ears e in ears) e.enabled = false;
        log += await Most("without ears");
        foreach (Ears e in ears) e.enabled = true;
        var bare = new GameObject("bare").AddComponent<AudioSource>();
        bare.clip = Mixer.Here.Clips.First(c => c.name == "Music calm"); bare.volume = 0.3f; bare.Play();
        await Task.Delay(500);
        log += $"bare source {Peak(bare):0.00000}, clip loaded {bare.clip.loadState}, length {bare.clip.length:0}\n" + await Most("with bare");
        Object.Destroy(bare.gameObject);
        EditorUtility.audioMasterMute = was;
        return log;
    }
}
