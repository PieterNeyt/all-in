using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// What comes out of the speakers in both ears, and what the sound costs.
public static class Listen
{
    static (float, float) Both()
    {
        var a = new float[1024]; var b = new float[1024];
        AudioListener.GetOutputData(a, 0); AudioListener.GetOutputData(b, 1);
        return (Mathf.Sqrt(a.Average(x => x * x)), Mathf.Sqrt(b.Average(x => x * x)));
    }

    public static async Task<string> All()
    {
        string log = $"sources {UnityEngine.Object.FindObjectsByType<AudioSource>().Count(s => s.isPlaying)} playing, listeners {UnityEngine.Object.FindObjectsByType<AudioListener>().Length}, volume {AudioListener.volume}\n";
        Transform ear = UnityEngine.Object.FindAnyObjectByType<AudioListener>().transform;
        foreach ((string name, Vector3 side) in new[] { ("left", Vector3.left), ("right", Vector3.right), ("ahead", Vector3.forward), ("behind", Vector3.back) })
        {
            Mixer.Here.Hold(1.5f);
            await Task.Delay(1300);
            var quiet = Both();
            Mixer.Here.Play("Wood knock", ear.position + Quaternion.Euler(0f, ear.eulerAngles.y, 0f) * side * 2f);
            float left = 0f, right = 0f;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { var (l, r) = Both(); left = Mathf.Max(left, l); right = Mathf.Max(right, r); await Task.Yield(); }
            log += $"{name,-7} left ear {left:0.0000} right ear {right:0.0000}   before {quiet.Item1:0.0000} {quiet.Item2:0.0000}\n";
        }
        return log + $"microphones {Microphone.devices.Length}";
    }
}
