using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// One sound at a time around the head, everything else quiet.
public static class Listen3
{
    public static async Task<string> All()
    {
        bool was = EditorUtility.audioMasterMute;
        EditorUtility.audioMasterMute = false;
        string log = "";
        Transform ear = Object.FindAnyObjectByType<AudioListener>().transform;
        var at = new GameObject("test").transform;
        AudioSource sound = Mixer.Here.Loop("Cutlery", at, 1f);
        foreach (Echoes e in Object.FindObjectsByType<Echoes>()) e.enabled = false;
        foreach ((string name, Vector3 side) in new[] { ("left", Vector3.left), ("right", Vector3.right), ("ahead", Vector3.forward), ("behind", Vector3.back), ("left 10 m", Vector3.left * 5f) })
        {
            var a = new float[1024]; var b = new float[1024];
            double l = 0, r = 0;
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                foreach (AudioSource s in Object.FindObjectsByType<AudioSource>()) s.mute = s != sound;
                at.position = ear.position + Quaternion.Euler(0f, ear.eulerAngles.y, 0f) * side * 2f;
                AudioListener.GetOutputData(a, 0); AudioListener.GetOutputData(b, 1);
                if (t > 1f) { l += a.Average(x => x * x); r += b.Average(x => x * x); }
                await Task.Yield();
            }
            log += $"{name,-10} left ear {Math.Sqrt(l):0.0000}, right ear {Math.Sqrt(r):0.0000}, left is {10 * Math.Log10(l / r):+0.0;-0.0} dB louder\n";
        }
        EditorUtility.audioMasterMute = was;
        return $"{(sound == null ? "no source" : sound.name + " blend " + sound.spatialBlend + " ears " + (sound.GetComponent<Ears>() != null))}\n{log}";
    }
}
